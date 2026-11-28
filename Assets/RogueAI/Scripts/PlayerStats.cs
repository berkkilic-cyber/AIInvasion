using UnityEngine;

namespace RogueAI
{
    public enum StatType { Capacity = 0, Range = 1, Speed = 2, Damage = 3 }

    /// <summary>
    /// Upgrade levels and everything derived from them.
    /// All balance numbers live here so they are easy to tune.
    /// </summary>
    public class PlayerStats : MonoBehaviour
    {
        public static PlayerStats Instance { get; private set; }

        public const int StatCount = 4;
        public const int MaxLevel = 10;

        // Total upgrade levels needed to reach each form.
        static readonly int[] FormThresholds = { 0, 5, 12 };
        static readonly string[] FormNames = { "Vacuum Unit", "Hacked Vacuum", "Quadruped" };

        readonly int[] levels = new int[StatCount];

        /// <summary>Raised after any upgrade or reset.</summary>
        public event System.Action Changed;

        void Awake()
        {
            Instance = this;
            for (int i = 0; i < StatCount; i++)
                levels[i] = Mathf.Clamp(PlayerPrefs.GetInt(Key(i), 0), 0, MaxLevel);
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

        public int Form
        {
            get
            {
                int total = TotalLevel;
                int form = 0;
                for (int i = 0; i < FormThresholds.Length; i++)
                    if (total >= FormThresholds[i]) form = i;
                return form;
            }
        }

        public string FormName => FormNames[Form];

        /// <summary>Upgrades left until the next transformation, or 0 at the final form.</summary>
        public int UpgradesToNextForm
        {
            get
            {
                int next = Form + 1;
                return next < FormThresholds.Length ? FormThresholds[next] - TotalLevel : 0;
            }
        }

        // ---- Balance ----
        public int Capacity => 10 + 5 * Level(StatType.Capacity);
        public float Range => 2f + 0.35f * Level(StatType.Range);
        public float Speed => 4f + 0.4f * Level(StatType.Speed);
        /// <summary>Damage per auto-attack hit (PlayerCombat fires twice a second).</summary>
        public int Damage => 6 + 3 * Level(StatType.Damage);
        /// <summary>Every upgrade of any kind makes the robot a little tougher.</summary>
        public int MaxHealth => 60 + 6 * TotalLevel;

        public bool IsMaxed(StatType t) => Level(t) >= MaxLevel;

        public int Cost(StatType t) => Mathf.RoundToInt(10f * Mathf.Pow(1.45f, Level(t)));

        public bool TryUpgrade(StatType t)
        {
            if (IsMaxed(t)) return false;
            if (Wallet.Instance == null || !Wallet.Instance.TrySpend(Cost(t))) return false;

            levels[(int)t]++;
            Save();
            Changed?.Invoke();
            return true;
        }

        public void ResetAll()
        {
            for (int i = 0; i < StatCount; i++) levels[i] = 0;
            Save();
            Changed?.Invoke();
        }

        void Save()
        {
            for (int i = 0; i < StatCount; i++) PlayerPrefs.SetInt(Key(i), levels[i]);
            PlayerPrefs.Save();
        }
    }
}
