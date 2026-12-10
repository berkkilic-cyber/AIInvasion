using UnityEngine;
using UnityEngine.SceneManagement;

namespace RogueAI
{
    /// <summary>
    /// The rules behind sectors (1.3), kept apart from the scene so they can be tested: where
    /// each sector keeps its progress, and the bonus finished sectors give.
    /// </summary>
    public static class SectorLogic
    {
        public const string Root = "rogueai.";

        /// <summary>
        /// The save key for a piece of per-sector progress. The lab (sector 1) keeps the keys it
        /// always had, so a save from before sectors loads untouched; sector N puts "sN." after
        /// "rogueai.": rogueai.scrap is the lab's scrap, rogueai.s2.scrap the factory's.
        /// </summary>
        public static string KeyFor(int sector, string labKey)
        {
            if (sector <= 1 || string.IsNullOrEmpty(labKey) || !labKey.StartsWith(Root)) return labKey;
            return Root + "s" + sector + "." + labKey.Substring(Root.Length);
        }

        /// <summary>The scrap bonus from finished sectors, in percent: each finished sector adds the same.</summary>
        public static int ClearedBonusPercent(int clearedSectors, int percentEach)
        {
            return Mathf.Max(0, clearedSectors) * Mathf.Max(0, percentEach);
        }

        /// <summary>The robot's level as the HUD shows it: the average of the four stat levels.</summary>
        public static int RobotLevel(int[] levels)
        {
            if (levels == null || levels.Length == 0) return 0;
            int sum = 0;
            foreach (int l in levels) sum += l;
            return sum / levels.Length;
        }
    }

    /// <summary>
    /// Sectors (1.3): each is its own map with its own five forms, its own scrap, levels,
    /// bosses and Frenzy Room; memory cores, drones, purchases, the streak, missions and the
    /// story are shared. The lab is sector 1, the factory sector 2. Travelling saves, shows
    /// the loading screen and builds the other map.
    /// </summary>
    public static class Sectors
    {
        public const int Lab = 1, Factory = 2;
        public const int Count = 2;

        const string CurrentKey = "rogueai.sector";
        const string UnlockedKey = "rogueai.sector.unlocked.";
        const string ClearedKey = "rogueai.sector.cleared.";
        const string VisitedKey = "rogueai.sector.visited.";
        const string SecondsKey = "rogueai.sector.seconds."; // play time in each sector, for analytics

        static float unsavedSeconds;

        /// <summary>The sector being played.</summary>
        public static int Current => Mathf.Clamp(PlayerPrefs.GetInt(CurrentKey, Lab), Lab, Count);

        public static bool InLab => Current == Lab;

        /// <summary>The save key for per-sector progress, in the sector being played.</summary>
        public static string Key(string labKey) => SectorLogic.KeyFor(Current, labKey);

        public static bool IsUnlocked(int sector) => sector == Lab || (sector > Lab && sector <= Count && PlayerPrefs.GetInt(UnlockedKey + sector, 0) == 1);

        /// <summary>A second sector is open: the dock lists TRAVEL.</summary>
        public static bool CanTravel => IsUnlocked(Factory);

        public static string Name(int sector) => Strings.Get("sector." + sector + ".name");

        /// <summary>A form's name in a sector, 0 = the first.</summary>
        public static string FormName(int sector, int form)
        {
            form = Mathf.Clamp(form, 0, 4);
            return Strings.Get("sector." + sector + ".form." + form);
        }

        /// <summary>The form saved for a sector.</summary>
        public static int FormOf(int sector) => Mathf.Clamp(PlayerPrefs.GetInt(SectorLogic.KeyFor(sector, "rogueai.form"), 0), 0, 4);

        /// <summary>The robot level saved for a sector.</summary>
        public static int LevelOf(int sector)
        {
            var levels = new int[PlayerStats.StatCount];
            for (int i = 0; i < levels.Length; i++) levels[i] = PlayerPrefs.GetInt(SectorLogic.KeyFor(sector, "rogueai.level." + i), 0);
            return SectorLogic.RobotLevel(levels);
        }

        /// <summary>"LAB · War Machine LV 62": a sector as the TRAVEL list shows it.</summary>
        public static string Line(int sector)
        {
            return Strings.Format("sector.line", Name(sector).ToUpper(), FormName(sector, FormOf(sector)), LevelOf(sector));
        }

        // ---------- Finished sectors ----------

        public static bool Cleared(int sector) => PlayerPrefs.GetInt(ClearedKey + sector, 0) == 1;

        public static int ClearedCount
        {
            get
            {
                int n = 0;
                for (int s = Lab; s <= Count; s++) if (Cleared(s)) n++;
                return n;
            }
        }

        /// <summary>The scrap bonus from finished sectors, in percent, in every sector.</summary>
        public static int ClearedBonusPercent => SectorLogic.ClearedBonusPercent(ClearedCount, Balance.Data.sectors.clearedBonusPercent);

        /// <summary>The same as a part of the scrap multiplier: 0.25 for +25%.</summary>
        public static float ClearedBonus => ClearedBonusPercent / 100f;

        /// <summary>The robot is in its final form here: this sector is finished, for good. Also catches up a save that was already there.</summary>
        public static void CheckCleared(int form)
        {
            if (form < 4 || Cleared(Current)) return;
            PlayerPrefs.SetInt(ClearedKey + Current, 1);
            PlayerPrefs.Save();
        }

        // ---------- Travel ----------

        /// <summary>Called by the open exit door when the factory is available: opens the factory and goes there.</summary>
        public static void EnterFactory()
        {
            if (!IsUnlocked(Factory))
            {
                PlayerPrefs.SetInt(UnlockedKey + Factory, 1);
                PlayerPrefs.Save();
            }
            Travel(Factory);
        }

        /// <summary>True while the other map is loading.</summary>
        public static bool Travelling { get; private set; }

        /// <summary>Saves, then builds the other sector's map behind the loading screen.</summary>
        public static void Travel(int to)
        {
            if (Travelling || to == Current || !IsUnlocked(to)) return;
            int from = Current;
            Telemetry.SectorTravel(from, to);

            // Close the books of the sector being left: the drones stop working for it now,
            // and its earnings record stays its own.
            Drones.StampNow();
            Earnings.Forget();
            SaveSeconds();
            PlayerPrefs.SetInt(CurrentKey, to);
            PlayerPrefs.Save();

            Travelling = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>Once the map is built: counts the visit and reports it.</summary>
        public static void Arrived()
        {
            Travelling = false;
            int sector = Current;
            if (sector == Lab && PlayerPrefs.GetInt(VisitedKey + Lab, 0) == 1) return; // the lab at an ordinary launch is not news
            bool first = PlayerPrefs.GetInt(VisitedKey + sector, 0) == 0;
            PlayerPrefs.SetInt(VisitedKey + sector, 1);
            PlayerPrefs.Save();
            if (sector != Lab) Telemetry.SectorEntered(sector, first, FormOf(Lab), Telemetry.PlayMinutes);
        }

        /// <summary>Play time in the sector being played, from the robot's clock.</summary>
        public static void AddPlayTime(float deltaTime)
        {
            unsavedSeconds += deltaTime;
            if (unsavedSeconds >= 30f) SaveSeconds();
        }

        static void SaveSeconds()
        {
            if (unsavedSeconds <= 0f) return;
            PlayerPrefs.SetFloat(SecondsKey + Current, PlayerPrefs.GetFloat(SecondsKey + Current, 0f) + unsavedSeconds);
            unsavedSeconds = 0f;
        }

        public static int MinutesIn(int sector)
        {
            float seconds = PlayerPrefs.GetFloat(SecondsKey + sector, 0f) + (sector == Current ? unsavedSeconds : 0f);
            return Mathf.FloorToInt(seconds / 60f);
        }
    }
}
