using UnityEngine;

namespace RogueAI
{
    public enum StatType { Capacity = 0, Range = 1, Speed = 2, Damage = 3 }

    /// <summary>
    /// Upgrade levels, the current form, and everything derived from them.
    /// All player balance numbers live here so they are easy to tune.
    ///
    /// Progression: each form has a level cap for the four stats. Once all four are at the
    /// cap the robot can Evolve (a big one-off purchase), which changes its form, unlocks the
    /// next rank of scrap and raises the cap.
    /// </summary>
    public class PlayerStats : MonoBehaviour
    {
        public static PlayerStats Instance { get; private set; }

        public const int StatCount = 4;

        static readonly string[] FormNames = { "Vacuum Unit", "Hacked Vacuum", "Quadruped" };

        // ---- Balance: forms ----
        /// <summary>Highest stat level allowed in each form.</summary>
        static readonly int[] FormLevelCap = { 5, 10, 15 };
        /// <summary>Scrap price of evolving out of each form (one fewer entry than forms).</summary>
        static readonly int[] EvolveCosts = { 200, 2000 };
        /// <summary>Health multiplier per form.</summary>
        static readonly float[] FormHealth = { 1f, 2f, 4f };

        // ---- Balance: upgrade costs ----
        const float BaseCost = 10f;
        const float CostGrowth = 1.5f;
        /// <summary>Levels are priced in blocks of this size ...</summary>
        const int CostBlock = 5;
        /// <summary>... and each block is multiplied by this, to keep pace with richer scrap ranks.</summary>
        static readonly float[] CostBlockMultiplier = { 1f, 1.4f, 20f };

        /// <summary>Capacity and Damage double every this many levels (the "leap").</summary>
        const int LeapEvery = 10;

        const string FormKey = "rogueai.form";

        readonly int[] levels = new int[StatCount];
        int form;

        /// <summary>Raised after any upgrade, evolution or reset.</summary>
        public event System.Action Changed;

        void Awake()
        {
            Instance = this;
            form = Mathf.Clamp(PlayerPrefs.GetInt(FormKey, 0), 0, FormNames.Length - 1);
            for (int i = 0; i < StatCount; i++)
                levels[i] = Mathf.Clamp(PlayerPrefs.GetInt(Key(i), 0), 0, LevelCap);
        }

        static string Key(int i) => "rogueai.level." + i;

        public int Level(StatType t) => levels[(int)t];

        public int TotalLevel
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < StatCount; i++) sum += levels[i];
                return sum;
            }
        }

        // ---- Forms and ranks ----
        public int Form => form;
        public string FormName => FormNames[form];
        public bool IsFinalForm => form >= FormNames.Length - 1;
        public string NextFormName => IsFinalForm ? "" : FormNames[form + 1];

        /// <summary>Highest rank of scrap the robot can collect. Rank 1 at the start.</summary>
        public int Rank => form + 1;

        /// <summary>Highest level any stat can reach in the current form.</summary>
        public int LevelCap => FormLevelCap[form];

        public bool IsMaxed(StatType t) => Level(t) >= LevelCap;

        /// <summary>Upgrades that must all be bought before evolving.</summary>
        public int UpgradesNeededToEvolve => LevelCap * StatCount;

        public bool AllUpgradesComplete => TotalLevel >= UpgradesNeededToEvolve;

        public bool CanEvolve => !IsFinalForm && AllUpgradesComplete;

        public int EvolveCost => IsFinalForm ? 0 : EvolveCosts[form];

        // ---- Balance: stat values ----
        public static int CapacityAt(int level) => (10 + 2 * level) * Leap(level);
        public static float RangeAt(int level) => 2f + 0.3f * level;
        public static float SpeedAt(int level) => 4f + 0.25f * level;
        public static int DamageAt(int level) => (6 + 2 * level) * Leap(level);

        static int Leap(int level) => 1 << (level / LeapEvery);

        /// <summary>How many pieces of scrap fit on board, whatever they are worth.</summary>
        public int Capacity => CapacityAt(Level(StatType.Capacity));
        public float Range => RangeAt(Level(StatType.Range));
        public float Speed => SpeedAt(Level(StatType.Speed));
        /// <summary>Damage per auto-attack hit (PlayerCombat fires twice a second).</summary>
        public int Damage => DamageAt(Level(StatType.Damage));
        /// <summary>Every upgrade adds a little health; every form multiplies it.</summary>
        public int MaxHealth => Mathf.RoundToInt((60 + 6 * TotalLevel) * FormHealth[form]);

        public int Cost(StatType t)
        {
            int level = Level(t);
            int block = Mathf.Min(level / CostBlock, CostBlockMultiplier.Length - 1);
            return Mathf.RoundToInt(BaseCost * Mathf.Pow(CostGrowth, level) * CostBlockMultiplier[block]);
        }

        public bool TryUpgrade(StatType t)
        {
            if (IsMaxed(t)) return false;
            if (Wallet.Instance == null || !Wallet.Instance.TrySpend(Cost(t))) return false;

            levels[(int)t]++;
            Save();
            Changed?.Invoke();
            return true;
        }

        public bool TryEvolve()
        {
            if (!CanEvolve) return false;
            if (Wallet.Instance == null || !Wallet.Instance.TrySpend(EvolveCost)) return false;

            form++;
            Save();
            Changed?.Invoke();
            return true;
        }

        public void ResetAll()
        {
            form = 0;
            for (int i = 0; i < StatCount; i++) levels[i] = 0;
            Save();
            Changed?.Invoke();
        }

        void Save()
        {
            PlayerPrefs.SetInt(FormKey, form);
            for (int i = 0; i < StatCount; i++) PlayerPrefs.SetInt(Key(i), levels[i]);
            PlayerPrefs.Save();
        }
    }
}
