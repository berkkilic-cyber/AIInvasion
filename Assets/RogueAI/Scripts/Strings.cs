using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// The strings table: every line of text the player reads, by key. The text lives in
    /// Resources/Strings/en.txt, one "key = text" per line; {0}, {1}... are filled in by
    /// Format. A key that is missing shows as the key itself, so a gap is seen at once.
    /// English only for now: another language is another file.
    /// </summary>
    public static class Strings
    {
        static Dictionary<string, string> table;

        public static string Get(string key)
        {
            if (table == null) Load();
            string text;
            return table.TryGetValue(key, out text) ? text : key;
        }

        /// <summary>The Android wording ("key.android") on an Android phone, where there is one; else the usual line.</summary>
        public static string ForPhone(string key)
        {
            return Application.platform == RuntimePlatform.Android && Has(key + ".android") ? Get(key + ".android") : Get(key);
        }

        public static string Format(string key, params object[] args)
        {
            return string.Format(Get(key), args);
        }

        public static bool Has(string key)
        {
            if (table == null) Load();
            return table.ContainsKey(key);
        }

        /// <summary>Reads a table from text: used by Load, and by the tests.</summary>
        public static Dictionary<string, string> Parse(string text)
        {
            var result = new Dictionary<string, string>();
            if (string.IsNullOrEmpty(text)) return result;
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                result[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim().Replace("\\n", "\n");
            }
            return result;
        }

        static void Load()
        {
            TextAsset asset = Resources.Load<TextAsset>("Strings/en");
            table = Parse(asset != null ? asset.text : "");
        }
    }
}
