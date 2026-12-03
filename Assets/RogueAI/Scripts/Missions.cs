using System;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// Counts what the player does, for the daily missions and one-time goals.
    /// (The missions themselves are built on top of these counters.)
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
            /// <summary>"tanks" (scrap worth this many full tanks), "golden" or "surge".</summary>
            public string reward = "tanks";
            public float amount = 1f;
        }

        const string CountKey = "rogueai.count.";

        /// <summary>Raised whenever a counter moves.</summary>
        public static event Action Changed;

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

        public static void ResetAll()
        {
        }
    }
}
