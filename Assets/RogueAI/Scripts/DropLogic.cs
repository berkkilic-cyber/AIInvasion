using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// The sums behind a supply drop, kept apart from the scene so they can be tested: a
    /// drop pays what the player earned in the best stretch of recent play, and never less
    /// than a few full tanks.
    /// </summary>
    public static class DropLogic
    {
        /// <summary>
        /// The most scrap earned in any run of <paramref name="window"/> minutes in a row.
        /// With less history than that, all of it.
        /// </summary>
        public static long BestWindow(IList<int> minutes, int window)
        {
            if (minutes == null || minutes.Count == 0 || window <= 0) return 0;
            long sum = 0, best = 0;
            for (int i = 0; i < minutes.Count; i++)
            {
                sum += minutes[i];
                if (i >= window) sum -= minutes[i - window];
                if (sum > best) best = sum;
            }
            return best;
        }

        /// <summary>
        /// What a plain scrap drop pays: the best window, or the floor in full tanks if that
        /// is more. <paramref name="maxGoalShare"/> above 0 caps it at that share of what the
        /// player is saving for (0 = no cap); the floor still wins over the cap.
        /// </summary>
        public static int Payout(long bestWindow, int tankValue, float floorTanks, int goalPrice, float maxGoalShare, int least)
        {
            double floor = (double)tankValue * floorTanks;
            double amount = bestWindow;
            if (maxGoalShare > 0f && goalPrice > 0) amount = System.Math.Min(amount, (double)goalPrice * maxGoalShare);
            amount = System.Math.Max(amount, floor);
            amount = System.Math.Max(amount, least);
            return (int)System.Math.Min(System.Math.Round(amount), int.MaxValue);
        }

        /// <summary>
        /// How long a drop is still away when the game starts. <paramref name="dueTicks"/> is
        /// the moment (UTC ticks) the wait set by the last drop ends; 0 = there never was one.
        /// What is left of that wait carries over, counted in real time while the app was
        /// closed. Only when it has fully passed does the short first wait apply. A clock set
        /// back never makes the wait longer than one full interval.
        /// </summary>
        public static float WaitAtLaunch(long dueTicks, long nowTicks, float interval, float first)
        {
            if (dueTicks <= 0) return first;
            double left = (dueTicks - nowTicks) / (double)System.TimeSpan.TicksPerSecond;
            if (left <= 0.0) return first;
            return (float)System.Math.Min(left, interval);
        }

        /// <summary>The moment (UTC ticks) a wait of <paramref name="seconds"/> starting now ends.</summary>
        public static long DueTicks(long nowTicks, float seconds)
        {
            return nowTicks + (long)(seconds * (double)System.TimeSpan.TicksPerSecond);
        }

        /// <summary>
        /// A banked load as the earnings record counts it: with the ad boost that was
        /// running, without Double Scrap. Double Scrap doubles the crate itself at the end,
        /// so leaving it out here keeps it from counting twice.
        /// </summary>
        public static int RecordedLoad(int plain, float bankMultiplier, float doubleFactor)
        {
            float multiplier = Mathf.Max(1f, bankMultiplier - (doubleFactor - 1f));
            return Mathf.RoundToInt(plain * multiplier);
        }
    }

    /// <summary>
    /// The rolling scrap-per-minute measure: what the player banked in each of the last
    /// minutes of active play. Only the player's own income is recorded (loads banked at the
    /// dock, boss and vault prizes); gifts are not, so a drop cannot feed the next drop.
    /// </summary>
    public static class Earnings
    {
        static string Key => Sectors.Key("rogueai.earn.minutes"); // per sector (1.3)

        static List<int> minutes;   // closed minutes, oldest first
        static int current;         // the minute now running
        static float seconds;

        static List<int> Minutes
        {
            get
            {
                if (minutes == null) minutes = Parse(PlayerPrefs.GetString(Key, ""));
                return minutes;
            }
        }

        /// <summary>Scrap the player just earned by playing.</summary>
        public static void Record(int amount)
        {
            if (amount > 0) current += amount;
        }

        /// <summary>Game time passing while the player plays. A paused game adds nothing.</summary>
        public static void Tick(float deltaTime)
        {
            seconds += deltaTime;
            if (seconds < 60f) return;
            seconds -= 60f;
            List<int> list = Minutes;
            list.Add(current);
            current = 0;
            int keep = Mathf.Max(1, Balance.Data.supplyDrop.historyMinutes);
            if (list.Count > keep) list.RemoveRange(0, list.Count - keep);
            PlayerPrefs.SetString(Key, Join(list));
        }

        /// <summary>The most earned in any <paramref name="window"/> minutes in a row of recent play, the running minute included.</summary>
        public static long Best(int window)
        {
            List<int> list = new List<int>(Minutes);
            list.Add(current);
            return DropLogic.BestWindow(list, window);
        }

        /// <summary>Travel (1.3): the next sector's record is read from its own key.</summary>
        public static void Forget()
        {
            minutes = null;
            current = 0;
            seconds = 0f;
        }

        public static void Reset()
        {
            minutes = new List<int>();
            current = 0;
            seconds = 0f;
            PlayerPrefs.DeleteKey(Key);
        }

        public static List<int> Parse(string text)
        {
            List<int> list = new List<int>();
            if (string.IsNullOrEmpty(text)) return list;
            foreach (string part in text.Split(','))
            {
                int value;
                if (int.TryParse(part, out value) && value >= 0) list.Add(value);
            }
            return list;
        }

        public static string Join(IList<int> list)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 0; i < list.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(list[i]);
            }
            return sb.ToString();
        }
    }
}
