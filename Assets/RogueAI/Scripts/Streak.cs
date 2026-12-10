using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// The sums behind the daily streak, kept apart from the scene so they can be tested.
    /// Each calendar day the game is opened adds to a scrap bonus, up to a cap; a missed
    /// day takes some of it away, and never all of it at once.
    /// </summary>
    public static class StreakLogic
    {
        public struct State
        {
            /// <summary>The last day the game was opened, as a count of local calendar days. 0 = never.</summary>
            public long lastDay;
            /// <summary>Days opened in a row, today included.</summary>
            public int days;
            /// <summary>The bonus, in percent.</summary>
            public int bonus;
        }

        public struct Result
        {
            public State state;
            /// <summary>False when nothing was counted: the same day again, or a clock set back.</summary>
            public bool updated;
            /// <summary>"up", "down", "max" or "same".</summary>
            public string change;
        }

        /// <summary>
        /// The game is opened on day <paramref name="today"/>. The same day again counts
        /// once. A day earlier than the last one recorded (a clock set back) changes
        /// nothing. The day after the last one adds <paramref name="perDay"/>. After missed
        /// days the bonus drops by <paramref name="loss"/> for each, never below 0, and the
        /// day of the return adds nothing, unless there was nothing left to lose: then the
        /// streak starts again.
        /// </summary>
        public static Result Open(State before, long today, int perDay, int max, int loss)
        {
            Result result = new Result { state = before, updated = false, change = "same" };
            if (before.lastDay > 0 && today <= before.lastDay) return result;

            State after = before;
            after.lastDay = today;
            long missed = before.lastDay > 0 ? today - before.lastDay - 1 : 0;
            if (before.lastDay <= 0 || (missed > 0 && before.bonus <= 0))
            {
                after.days = 1;
                after.bonus = perDay;
            }
            else if (missed > 0)
            {
                after.days = 1;
                after.bonus = (int)System.Math.Max(0L, before.bonus - (long)loss * missed);
            }
            else
            {
                after.days = before.days + 1;
                after.bonus = before.bonus + perDay;
            }
            after.bonus = Mathf.Clamp(after.bonus, 0, Mathf.Max(0, max));

            result.state = after;
            result.updated = true;
            if (after.bonus < before.bonus) result.change = "down";
            else if (max > 0 && after.bonus >= max) result.change = "max";
            else if (after.bonus > before.bonus) result.change = "up";
            return result;
        }

        /// <summary>A date as a count of calendar days.</summary>
        public static long DayNumber(System.DateTime date)
        {
            return date.Date.Ticks / System.TimeSpan.TicksPerDay;
        }
    }

    /// <summary>
    /// The player's daily streak: a bonus on all scrap earned that grows with each day the
    /// game is opened. The day is the device's local date. The numbers are in the balance
    /// file (streak).
    /// </summary>
    public static class Streak
    {
        const string DayKey = "rogueai.streak.day";
        const string DaysKey = "rogueai.streak.days";
        const string BonusKey = "rogueai.streak.bonus";
        const float CheckEvery = 10f; // how often a running game looks for midnight having passed

        static bool loaded;
        static StreakLogic.State state;
        static float nextCheck;
        static string toast;

        /// <summary>The bonus in percent, as the player reads it.</summary>
        public static int Percent
        {
            get
            {
                Load();
                return Mathf.Clamp(state.bonus, 0, Mathf.Max(0, Balance.Data.streak.maxPercent));
            }
        }

        /// <summary>
        /// The bonus as a part of the scrap multiplier: 0.07 for +7%. It is added to the other
        /// bonuses. Since 1.3 it also carries the finished-sector bonus (Sectors.ClearedBonus),
        /// which is paid everywhere the streak is, in the same additive way.
        /// </summary>
        public static float Bonus => Percent / 100f + Sectors.ClearedBonus;

        /// <summary>For a source with no other bonus: 1.07 for +7%.</summary>
        public static float Factor => 1f + Bonus;

        public static int Days
        {
            get
            {
                Load();
                return state.days;
            }
        }

        /// <summary>
        /// Counts today if it has not been counted yet. Called at launch and then now and
        /// again while the game runs, so a game left open over midnight counts too.
        /// </summary>
        public static void Check()
        {
            if (loaded && Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + CheckEvery;
            Load();

            Balance.StreakConfig cfg = Balance.Data.streak;
            StreakLogic.Result result = StreakLogic.Open(state, StreakLogic.DayNumber(System.DateTime.Now), cfg.percentPerDay, cfg.maxPercent, cfg.lossPerMissedDay);
            if (!result.updated) return;

            state = result.state;
            PlayerPrefs.SetString(DayKey, state.lastDay.ToString());
            PlayerPrefs.SetInt(DaysKey, state.days);
            PlayerPrefs.SetInt(BonusKey, state.bonus);
            PlayerPrefs.Save();

            if (result.change == "down") toast = Strings.Format("streak.toast.slipped", state.bonus);
            else if (result.change == "max") toast = Strings.Format("streak.toast.max", state.bonus);
            else toast = Strings.Format("streak.toast.day", state.days, state.bonus);
            Telemetry.DailyStreak(state.days, state.bonus, result.change);
        }

        /// <summary>The line for today's toast, once: null when there is none waiting.</summary>
        public static string TakeToast()
        {
            string line = toast;
            toast = null;
            return line;
        }

        public static void Reset()
        {
            state = new StreakLogic.State();
            loaded = true;
            toast = null;
            nextCheck = 0f;
            PlayerPrefs.DeleteKey(DayKey);
            PlayerPrefs.DeleteKey(DaysKey);
            PlayerPrefs.DeleteKey(BonusKey);
        }

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            long day;
            long.TryParse(PlayerPrefs.GetString(DayKey, "0"), out day);
            state = new StreakLogic.State
            {
                lastDay = day,
                days = PlayerPrefs.GetInt(DaysKey, 0),
                bonus = Mathf.Max(0, PlayerPrefs.GetInt(BonusKey, 0))
            };
        }
    }
}
