using System;
using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// Daily missions and one-time goals. Everything the player does is counted (pieces,
    /// machines, bosses and so on); a mission watches one counter. Three dailies are drawn
    /// from the pool at local midnight; goals are claimed once and stay claimed. The pool,
    /// the goals and their rewards are in Resources/Balance/balance.json.
    /// </summary>
    public static class Missions
    {
        [Serializable]
        public class Def
        {
            public string id;
            public string text;
            /// <summary>The counter it watches: "machines", "objects", "pieces", "banks", "upgrades" and so on.</summary>
            public string stat;
            public int target;
            /// <summary>"tanks" (scrap worth this many full tanks), "golden" (a golden crate: the same, doubled) or "surge".</summary>
            public string reward = "tanks";
            public float amount = 1f;
        }

        /// <summary>A mission on the list: a daily in one of the three slots, or a goal.</summary>
        public class Entry
        {
            public Def def;
            public bool daily;
            public int slot;
        }

        public const int DailyCount = 3;

        const string CountKey = "rogueai.count.";
        const string DayKey = "rogueai.mission.day";
        const string DailyKey = "rogueai.mission.daily.";
        const string GoalKey = "rogueai.mission.goal.";
        const string CatchUpKey = "rogueai.mission.catchup";

        // What a mission's saved state means.
        const int Open = 0, Claimed = 1, Doubled = 2;

        static readonly List<Entry> dailies = new List<Entry>();
        static readonly List<Entry> goals = new List<Entry>();
        /// <summary>Goals claimed since the list was opened: they stay on it, with the offer to double, until it closes.</summary>
        static readonly List<string> justClaimed = new List<string>();
        static int loadedDay = -1;
        static float nextSync;

        /// <summary>Raised whenever a counter moves or a mission is claimed.</summary>
        public static event Action Changed;

        // ---------- Counters ----------

        /// <summary>Lifetime total of a counter.</summary>
        public static int Total(string stat) => PlayerPrefs.GetInt(CountKey + stat, 0);

        /// <summary>Adds to a counter.</summary>
        public static void Count(string stat, int amount = 1)
        {
            if (amount <= 0) return;
            PlayerPrefs.SetInt(CountKey + stat, Total(stat) + amount);
            Changed?.Invoke();
        }

        /// <summary>Raises a counter to a value it has reached, never lowers it.</summary>
        public static void Reach(string stat, int value)
        {
            if (value <= Total(stat)) return;
            PlayerPrefs.SetInt(CountKey + stat, value);
            Changed?.Invoke();
        }

        /// <summary>Notes how far the robot has come (form, level, arms), about once a second.</summary>
        public static void Sync()
        {
            if (Time.unscaledTime < nextSync) return;
            nextSync = Time.unscaledTime + 1f;
            PlayerStats stats = PlayerStats.Instance;
            if (stats == null) return;
            Reach("form", stats.Form);
            Reach("level", stats.RobotLevel);
            Reach("arms", stats.Arms);
            CatchUp();
        }

        /// <summary>
        /// Once, the first time missions run on a save: the goals a player from before
        /// missions existed has already passed are marked done, for a small share of their
        /// rewards in one payment instead of a row of full ones to claim.
        /// </summary>
        static void CatchUp()
        {
            if (PlayerPrefs.GetInt(CatchUpKey, 0) != 0 || Wallet.Instance == null) return;
            PlayerPrefs.SetInt(CatchUpKey, 1);

            int passed = 0, scrap = 0;
            foreach (Entry e in Goals)
            {
                if (!Claimable(e)) continue;
                PlayerPrefs.SetInt(StateKey(e), Doubled); // done, with nothing further on offer
                if (e.def.reward != "surge") scrap += Mathf.RoundToInt(Scrap(e.def) * Balance.Data.goalCatchUpShare);
                passed++;
            }
            PlayerPrefs.Save();
            if (passed == 0) return;

            if (scrap > 0) Wallet.Instance.Add(scrap);
            Hud.Log(passed + (passed == 1 ? " goal" : " goals") + " already reached. +" + scrap.ToString("N0") + " scrap.");
            Changed?.Invoke();
        }

        // ---------- The lists ----------

        /// <summary>Added to the clock. Nothing in the game sets it: a test moves it to cross midnight.</summary>
        internal static TimeSpan ClockShift { get; set; }

        /// <summary>The player's own clock: a new set at local midnight.</summary>
        static DateTime Now => DateTime.Now + ClockShift;

        static int Today
        {
            get
            {
                DateTime now = Now;
                return now.Year * 10000 + now.Month * 100 + now.Day;
            }
        }

        public static float SecondsToMidnight => (float)(Now.Date.AddDays(1) - Now).TotalSeconds;

        /// <summary>Today's three missions.</summary>
        public static List<Entry> Dailies
        {
            get
            {
                Roll();
                return dailies;
            }
        }

        public static List<Entry> Goals
        {
            get
            {
                if (goals.Count == 0)
                    foreach (Def def in Balance.Data.goals)
                        if (Valid(def)) goals.Add(new Entry { def = def });
                return goals;
            }
        }

        static bool Valid(Def def)
        {
            return def != null && !string.IsNullOrEmpty(def.id) && !string.IsNullOrEmpty(def.stat) && def.target > 0;
        }

        /// <summary>Draws a new set when the date has changed, and loads the set that is saved.</summary>
        static void Roll()
        {
            int today = Today;
            if (loadedDay == today) return;
            loadedDay = today;
            dailies.Clear();

            Def[] pool = Balance.Data.dailies;
            if (pool.Length == 0) return;

            if (PlayerPrefs.GetInt(DayKey, 0) != today)
            {
                // The same three for everybody on the same date, never two that count the same thing.
                var random = new System.Random(today);
                var picks = new List<Def>();
                for (int tries = 0; tries < 200 && picks.Count < DailyCount; tries++)
                {
                    Def pick = pool[random.Next(pool.Length)];
                    if (!Valid(pick)) continue;
                    bool clash = false;
                    foreach (Def other in picks)
                        if (other.stat == pick.stat) clash = true;
                    if (!clash) picks.Add(pick);
                }
                for (int slot = 0; slot < DailyCount; slot++)
                {
                    bool filled = slot < picks.Count;
                    PlayerPrefs.SetString(DailyKey + slot + ".id", filled ? picks[slot].id : "");
                    PlayerPrefs.SetInt(DailyKey + slot + ".base", filled ? Total(picks[slot].stat) : 0);
                    PlayerPrefs.SetInt(DailyKey + slot + ".state", Open);
                }
                PlayerPrefs.SetInt(DayKey, today);
                PlayerPrefs.Save();
            }

            for (int slot = 0; slot < DailyCount; slot++)
            {
                string id = PlayerPrefs.GetString(DailyKey + slot + ".id", "");
                foreach (Def def in pool)
                    if (Valid(def) && def.id == id)
                    {
                        dailies.Add(new Entry { def = def, daily = true, slot = slot });
                        break;
                    }
            }
        }

        // ---------- One mission ----------

        static string StateKey(Entry e) => e.daily ? DailyKey + e.slot + ".state" : GoalKey + e.def.id;

        static int State(Entry e) => PlayerPrefs.GetInt(StateKey(e), Open);

        public static int Progress(Entry e)
        {
            int done = Total(e.def.stat);
            if (e.daily) done -= PlayerPrefs.GetInt(DailyKey + e.slot + ".base", 0);
            return Mathf.Clamp(done, 0, e.def.target);
        }

        public static bool Claimable(Entry e) => State(e) == Open && Progress(e) >= e.def.target;

        public static bool IsClaimed(Entry e) => State(e) != Open;

        /// <summary>
        /// Claimed, and the offer to take the reward again for an ad is still up. The button
        /// waits greyed out while no ad is loaded (see Ads.Available).
        /// </summary>
        public static bool CanDouble(Entry e)
        {
            return State(e) == Claimed && Ads.Instance != null && (e.daily || justClaimed.Contains(e.def.id));
        }

        /// <summary>How many rewards are waiting: the number on the MISSIONS button.</summary>
        public static int ClaimableCount
        {
            get
            {
                int n = 0;
                foreach (Entry e in Dailies) if (Claimable(e)) n++;
                foreach (Entry e in Goals) if (Claimable(e)) n++;
                return n;
            }
        }

        public static int GoalsClaimed
        {
            get
            {
                int n = 0;
                foreach (Entry e in Goals) if (IsClaimed(e)) n++;
                return n;
            }
        }

        /// <summary>The goals to show: rewards waiting first, then the nearest to done, as many as fit.</summary>
        public static List<Entry> ShownGoals(int max)
        {
            var shown = new List<Entry>();
            foreach (Entry e in Goals) if (shown.Count < max && (Claimable(e) || CanDouble(e))) shown.Add(e);
            var rest = new List<Entry>();
            foreach (Entry e in Goals) if (!IsClaimed(e) && !shown.Contains(e)) rest.Add(e);
            rest.Sort((a, b) => ((float)Progress(b) / b.def.target).CompareTo((float)Progress(a) / a.def.target));
            foreach (Entry e in rest) if (shown.Count < max) shown.Add(e);
            return shown;
        }

        /// <summary>The list has been closed: goals already claimed leave it.</summary>
        public static void Closed()
        {
            justClaimed.Clear();
        }

        // ---------- Rewards ----------

        static int Scrap(Def def)
        {
            PlayerStats stats = PlayerStats.Instance;
            int cargo = stats != null ? stats.RewardTankValue : 0;
            float times = def.reward == "golden" ? Balance.Data.missionGoldenTimes : 1f;
            return Mathf.Max(Balance.Data.missionMinScrap, Mathf.RoundToInt(cargo * def.amount * times));
        }

        /// <summary>What a mission pays, as written on its row.</summary>
        public static string RewardLabel(Def def)
        {
            if (def.reward == "surge") return "POWER SURGE";
            return (def.reward == "golden" ? "GOLDEN CRATE  +" : "+") + Hud.Short(Scrap(def)) + (def.reward == "golden" ? "" : " SCRAP");
        }

        static void Pay(Def def, int times)
        {
            Sfx.Play(Sfx.Id.Supply);
            Haptics.Success();
            if (def.reward == "surge")
            {
                SupplyDrop.GrantSurge(times);
                Hud.Log("Mission reward: power surge.");
                return;
            }
            int amount = Scrap(def) * times;
            if (Wallet.Instance != null) Wallet.Instance.Add(amount);
            Hud.Log("Mission reward: +" + amount.ToString("N0") + " scrap.");
        }

        /// <summary>Takes a finished mission's reward. Owners of the Ad-Free Pass get it doubled at once.</summary>
        public static void Claim(Entry e)
        {
            if (!Claimable(e)) return;
            bool free = Ads.Skipped;
            Pay(e.def, free ? 2 : 1);
            PlayerPrefs.SetInt(StateKey(e), free ? Doubled : Claimed);
            if (!e.daily) justClaimed.Add(e.def.id);
            PlayerPrefs.Save();
            Telemetry.MissionCompleted(e.def.id, e.daily ? "daily" : "goal", e.def.reward);
            if (free) Telemetry.MissionRewardDoubled(e.def.id, "free");
            if (e.def.reward == "golden" || (e.def.reward == "tanks" && e.def.amount >= 1f)) Rating.HighPoint("mission_reward");
            Changed?.Invoke();
        }

        /// <summary>The same reward again, for watching an ad.</summary>
        public static void Double(Entry e)
        {
            if (!CanDouble(e) || !Ads.Available) return;
            Ads.Instance.Watch(() =>
            {
                if (State(e) != Claimed) return;
                Pay(e.def, 1);
                PlayerPrefs.SetInt(StateKey(e), Doubled);
                PlayerPrefs.Save();
                Telemetry.MissionRewardDoubled(e.def.id, "ad");
                Changed?.Invoke();
            }, "mission");
        }

        /// <summary>Erase Progress (a testing tool): counters, today's set and every claimed goal.</summary>
        public static void ResetAll()
        {
            var stats = new List<string> { "pieces", "guarded", "machines", "objects", "bosses", "vaults", "wardens", "banks", "upgrades", "crates", "form", "level", "arms" };
            foreach (Def def in Balance.Data.dailies) if (Valid(def) && !stats.Contains(def.stat)) stats.Add(def.stat);
            foreach (Def def in Balance.Data.goals)
            {
                if (!Valid(def)) continue;
                if (!stats.Contains(def.stat)) stats.Add(def.stat);
                PlayerPrefs.DeleteKey(GoalKey + def.id);
            }
            foreach (EnemyDef def in Balance.Data.enemies)
                if (def.IsBoss) stats.Add("boss_" + Balance.Id(def.name));
            foreach (string stat in stats) PlayerPrefs.DeleteKey(CountKey + stat);

            PlayerPrefs.DeleteKey(DayKey);
            for (int slot = 0; slot < DailyCount; slot++)
            {
                PlayerPrefs.DeleteKey(DailyKey + slot + ".id");
                PlayerPrefs.DeleteKey(DailyKey + slot + ".base");
                PlayerPrefs.DeleteKey(DailyKey + slot + ".state");
            }
            justClaimed.Clear();
            loadedDay = -1;
            nextSync = 0f;
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
