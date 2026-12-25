using UnityEngine;

namespace RogueAI
{
    public enum StatType { Capacity = 0, Range = 1, Speed = 2, Damage = 3 }

    /// <summary>
    /// Upgrade levels, the current form, and everything derived from them.
    /// All player balance numbers live here so they are easy to tune.
    ///
    /// Progression: each form has a level cap for the four stats. Once most of the form's
    /// upgrades are bought (EvolveShare, in any mix) the robot can Evolve: a big one-off
    /// purchase which changes its form, unlocks the next rank of scrap and raises the cap.
    /// </summary>
    public class PlayerStats : MonoBehaviour
    {
        public static PlayerStats Instance { get; private set; }

        public const int StatCount = 4;

        static readonly string[] FormNames = { "Vacuum Unit", "Hacked Vacuum", "Quadruped", "Humanoid", "War Machine" };

        // ---- Balance: forms ----
        /// <summary>Highest stat level allowed in each form.</summary>
        static readonly int[] FormLevelCap = { 10, 25, 45, 60, 80 };
        /// <summary>Scrap price of evolving out of each form (one fewer entry than forms).</summary>
        // Raised when Evolve stopped needing every stat maxed, so a form still costs what
        // it was measured at (about 720 and 11,000 scrap in all). Evolve is the saving goal.
        // The Humanoid's price and everything bought as a Humanoid are first guesses, not measured.
        // The War Machine is the far goal that keeps a Humanoid working: it is meant to take
        // many sessions, boosts and all. Its price is a first guess too.
        // 1.1: the prices are in balance.json ("economy"), tuned to a target time per form.
        static int[] EvolveCosts => Balance.EvolveCosts; // per sector (1.3)
        /// <summary>Health multiplier per form.</summary>
        static readonly float[] FormHealth = { 1f, 2f, 4f, 7f, 12f };

        // ---- Balance: upgrade costs ----
        // Many small, cheap levels. Each stat has its own price so there is nearly always
        // something affordable: Speed is the cheap one, Range the dear one.
        /// <summary>Price of the first level of each stat, in StatType order.</summary>
        static readonly float[] BaseCost = { 7f, 9f, 4f, 6f };
        /// <summary>
        /// How much more each level costs than the one before, per stat. Speed and Damage
        /// are drip stats that stay cheap; Capacity and Range pull away and become the
        /// things to save for.
        /// 1.1: the growth is set per form in balance.json ("economy"), so the late forms can
        /// grow more gently than the early ones.
        /// </summary>
        static float[] Growth(StatType t)
        {
            Balance.Economy e = Balance.Data.economy;
            switch (t)
            {
                case StatType.Capacity: return e.capacityGrowth;
                case StatType.Range: return e.rangeGrowth;
                case StatType.Speed: return e.speedGrowth;
                default: return e.damageGrowth;
            }
        }
        /// <summary>Extra multiplier on the levels bought in each form, to keep pace with richer scrap ranks.</summary>
        static float[] FormCostMultiplier => Balance.Data.economy.formCostMultiplier;

        // ---- Balance: arms ----
        /// <summary>
        /// Price of each extra arm. Every arm works on its own target, so this is the big
        /// saving goal. It is a choice: arms are not needed to evolve.
        /// </summary>
        static readonly int[] ArmCosts = { 120, 1200, 15000 };

        /// <summary>Capacity and Damage jump by half their base value every this many levels (the "leap").</summary>
        const int LeapEvery = 10;

        static string FormKey => Sectors.Key("rogueai.form"); // per sector (1.3)
        static string ArmsKey => Sectors.Key("rogueai.arms"); // per sector (1.3)
        /// <summary>Total of the four levels at the last Evolve. Absent in older saves, where evolving lifted every stat to the old cap.</summary>
        static string FormBaseKey => Sectors.Key("rogueai.formbase"); // per sector (1.3)

        readonly int[] levels = new int[StatCount];
        int form;
        int extraArms;
        int formBase; // total level when this form began

        /// <summary>Index of the "upgrade" that is an extra arm, for LastUpgrade.</summary>
        public const int ArmUpgrade = StatCount;

        /// <summary>
        /// What the purchase that raised Changed was: a StatType index, ArmUpgrade, or -1
        /// for anything else. The robot reads it to show which part just grew, then clears it.
        /// </summary>
        public int LastUpgrade = -1;

        /// <summary>Raised after any upgrade, evolution or reset.</summary>
        public event System.Action Changed;

        void Awake()
        {
            Instance = this;
            form = Mathf.Clamp(PlayerPrefs.GetInt(FormKey, 0), 0, FormNames.Length - 1);
            for (int i = 0; i < StatCount; i++)
                levels[i] = Mathf.Clamp(PlayerPrefs.GetInt(Key(i), 0), 0, LevelCap);
            formBase = Mathf.Clamp(PlayerPrefs.GetInt(FormBaseKey, LevelFloor * StatCount), 0, Mathf.Min(LevelFloor * StatCount, TotalLevel));
            extraArms = Mathf.Clamp(PlayerPrefs.GetInt(ArmsKey, 0), 0, ArmCosts.Length);

            // A sector entered for the first time (1.3) starts small, with Head Start's levels bought.
            if (!Sectors.InLab && !PlayerPrefs.HasKey(FormKey))
            {
                for (int i = 0; i < StatCount; i++) levels[i] = Mathf.Min(Memory.HeadStart, FormLevelCap[0]);
                formBase = 0;
                Save();
            }
            Sectors.CheckCleared(form); // a save already in its final form has finished its sector
        }

        static string Key(int i) => Sectors.Key("rogueai.level." + i); // per sector (1.3)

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

        /// <summary>
        /// The robot's level, as shown beside a machine's: the average of the four stat
        /// levels, so it runs 0-10 as a Vacuum Unit, then 10-25, 25-45, 45-60 and 60-80.
        /// </summary>
        public int RobotLevel => TotalLevel / StatCount;

        // ---- Forms and ranks ----
        public int Form => form;
        public string FormName => Sectors.FormName(Sectors.Current, form);
        public bool IsFinalForm => form >= FormNames.Length - 1;
        public string NextFormName => IsFinalForm ? "" : Sectors.FormName(Sectors.Current, form + 1);

        /// <summary>Highest rank of scrap the robot can collect. Rank 1 at the start.</summary>
        public int Rank => Mathf.Min(form + 1, Pickup.MaxRank);

        /// <summary>True if evolving opens a new rank of scrap, false if it is a new body only.</summary>
        public bool EvolveUnlocksRank => form + 2 <= Pickup.MaxRank;

        /// <summary>Highest level any stat can reach in the current form.</summary>
        public int LevelCap => FormLevelCap[form];

        /// <summary>
        /// The cap of the form the robot evolved from. A stat can still be below it: Evolve
        /// leaves every level as it was bought, and what was skipped stays for sale at its old price.
        /// </summary>
        public int LevelFloor => form > 0 ? FormLevelCap[form - 1] : 0;

        public bool IsMaxed(StatType t) => Level(t) >= LevelCap;

        /// <summary>
        /// Share of a form's upgrades needed to evolve. Below 1 the player chooses which
        /// stats to favour instead of maxing all four; the rest can be bought later.
        /// </summary>
        public const float EvolveShare = 0.8f;

        /// <summary>
        /// Upgrades bought since the last evolution, and how many this form needs, in any mix.
        /// The target is a total level, so upgrades skipped in an earlier form are owed here:
        /// the robot is as strong at each Evolve as it always was.
        /// </summary>
        public int UpgradesDoneInForm => TotalLevel - formBase;
        public int UpgradesNeededInForm => LevelFloor * StatCount + Mathf.CeilToInt((LevelCap - LevelFloor) * StatCount * EvolveShare) - formBase;

        public bool EvolveReady => UpgradesDoneInForm >= UpgradesNeededInForm;

        public bool CanEvolve => !IsFinalForm && EvolveReady;

        /// <summary>The list price of the next Evolve, less what Fast Boot (MEMORY) takes off.</summary>
        public int EvolveCost => IsFinalForm ? 0 : Mathf.RoundToInt(EvolveCosts[Mathf.Min(form, EvolveCosts.Length - 1)] * Memory.EvolvePrice);

        /// <summary>What a full tank of the best scrap the robot can collect is worth. Ad drops are sized against it.</summary>
        public int FullCargoValue => Capacity * Pickup.ValueOf(Rank, false);

        /// <summary>A full tank as rewards count it: with the daily streak, and twice as much for a player with Double Scrap. Gifts and prizes are sized by it.</summary>
        public int RewardTankValue => Mathf.RoundToInt(FullCargoValue * Streak.Factor * Shop.DoubleFactor);

        /// <summary>
        /// The price of what the player is saving for: the next Evolve, or in the final form
        /// the dearest upgrade left (the dearest last level, once everything is bought).
        /// Scrap packs are sized against it, so they are worth having at every stage.
        /// </summary>
        public int GoalPrice
        {
            get
            {
                if (!IsFinalForm) return EvolveCost;
                int dearest = 0;
                for (int i = 0; i < StatCount; i++)
                    dearest = Mathf.Max(dearest, CostAt((StatType)i, Mathf.Min(Level((StatType)i), LevelCap - 1)));
                return dearest;
            }
        }

        // ---- Balance: stat values ----
        // One small, readable step per level; Capacity and Damage also leap every 10th level.
        public static int CapacityAt(int level) => Mathf.RoundToInt((8 + level) * Leap(level));
        /// <summary>Grows quickly at first, then slowly, so the ring never outgrows the screen.</summary>
        public static float RangeAt(int level) => 2f + 0.15f * Mathf.Min(level, 20) + 0.06f * Mathf.Max(0, level - 20);
        public static float SpeedAt(int level) => 4f + 0.1f * level;
        /// <summary>
        /// A heavier body is slower at the same Speed level, so evolving into the Humanoid
        /// or the War Machine costs pace that upgrades then win back. The dog is as quick
        /// as the vacuums. Per form: 5.0, 6.5, 8.5, 7.5 and 7.2 m/s at the cap.
        /// </summary>
        static readonly float[] FormSpeed = { 1f, 1f, 1f, 0.75f, 0.6f };
        public float SpeedInForm(int level) => SpeedAt(level) * FormSpeed[form];
        public static int DamageAt(int level) => Mathf.RoundToInt((6 + level) * Leap(level));

        static float Leap(int level) => 1f + 0.5f * (level / LeapEvery);

        /// <summary>How many pieces of scrap fit on board, whatever they are worth.</summary>
        public int Capacity => Mathf.RoundToInt(CapacityAt(Level(StatType.Capacity)) * Memory.Capacity);
        public float Range => RangeAt(Level(StatType.Range)) * Memory.Range;
        public float Speed => SpeedInForm(Level(StatType.Speed));
        /// <summary>Damage per auto-attack hit (PlayerCombat fires twice a second).</summary>
        public int Damage => Mathf.RoundToInt(DamageAt(Level(StatType.Damage)) * Memory.Damage);
        /// <summary>Every upgrade adds a little health; every form multiplies it.</summary>
        public int MaxHealth => Mathf.RoundToInt((60 + 3 * TotalLevel) * FormHealth[form] * Memory.Health);

        // ---- Arms ----
        /// <summary>How many targets the robot works on at once.</summary>
        public int Arms => 1 + extraArms;
        public int MaxArms => 1 + ArmCosts.Length;
        public bool ArmsMaxed => extraArms >= ArmCosts.Length;
        public int ArmCost => ArmsMaxed ? 0 : Mathf.RoundToInt(ArmCosts[extraArms] * Balance.CostScale);

        public bool TryBuyArm()
        {
            if (ArmsMaxed) return false;
            int spent = ArmCost;
            if (Wallet.Instance == null || !Wallet.Instance.TrySpend(spent)) return false;

            extraArms++;
            LastUpgrade = ArmUpgrade;
            Save();
            Telemetry.ArmBought(Arms, spent, form);
            Sfx.Play(Sfx.Id.Buy);
            Haptics.Light();
            Changed?.Invoke();
            return true;
        }

        public int Cost(StatType t) => CostAt(t, Level(t));

        /// <summary>Price of the upgrade that takes a stat from the given level to the next.</summary>
        public int CostAt(StatType t, int level)
        {
            int band = 0; // the form in which this level is bought
            while (band < FormLevelCap.Length - 1 && level >= FormLevelCap[band]) band++;

            // Each level below this one multiplies the price by the growth of the form it belongs to.
            float[] growth = Growth(t);
            float factor = 1f;
            int from = 0;
            for (int b = 0; b <= band; b++)
            {
                int upTo = Mathf.Min(level, FormLevelCap[b]);
                factor *= Mathf.Pow(At(growth, b, 1.08f), upTo - from);
                from = upTo;
            }
            return Mathf.RoundToInt(BaseCost[(int)t] * factor * At(FormCostMultiplier, band, 1f) * Balance.CostScale);
        }

        static float At(float[] values, int i, float otherwise)
        {
            return values != null && values.Length > 0 ? values[Mathf.Min(i, values.Length - 1)] : otherwise;
        }

        /// <summary>The form a robot of this level is in, and the health it has with all four stats at that level.</summary>
        public static int FormAtLevel(int level)
        {
            int f = 0;
            while (f < FormLevelCap.Length - 1 && level >= FormLevelCap[f]) f++;
            return f;
        }

        public static int HealthAtLevel(int level)
        {
            return Mathf.RoundToInt((60 + 3 * StatCount * Mathf.Max(0, level)) * FormHealth[FormAtLevel(level)]);
        }

        public bool TryUpgrade(StatType t)
        {
            if (IsMaxed(t)) return false;
            int spent = Cost(t);
            if (Wallet.Instance == null || !Wallet.Instance.TrySpend(spent)) return false;

            levels[(int)t]++;
            LastUpgrade = (int)t;
            Save();
            Telemetry.UpgradeBought(t.ToString().ToLowerInvariant(), levels[(int)t], spent, form);
            Missions.Count("upgrades");
            Sfx.Play(Sfx.Id.Buy);
            Haptics.Light();
            Changed?.Invoke();
            return true;
        }

        public bool TryEvolve()
        {
            if (!CanEvolve) return false;
            if (Wallet.Instance == null || !Wallet.Instance.TrySpend(EvolveCost)) return false;

            form++;
            // Levels stay exactly as bought: nothing is raised for free.
            formBase = TotalLevel;
            Save();
            // The 1.1 event stays the lab's; other sectors have their own (1.3).
            if (Sectors.InLab) Telemetry.FormReached(form, FormNames[form]);
            else Telemetry.SectorFormReached(Sectors.Current, form, Sectors.MinutesIn(Sectors.Current));
            Sectors.CheckCleared(form);
            if (Shop.Instance != null) Shop.Instance.Evolved(form); // the one-time offer for this form
            Rating.HighPoint("evolution");
            StoryScenes.Evolved(Sectors.Current, form); // plays first; the offer above opens after it (1.3)
            Sfx.Play(Sfx.Id.Evolve);
            Haptics.Heavy();
            Changed?.Invoke();
            return true;
        }

        public void ResetAll()
        {
            form = 0;
            extraArms = 0;
            formBase = 0;
            // Head Start (MEMORY) is kept through an erase: the new game begins with those levels bought.
            for (int i = 0; i < StatCount; i++) levels[i] = Mathf.Min(Memory.HeadStart, FormLevelCap[0]);
            Save();
            Changed?.Invoke();
        }

        /// <summary>Head Start (MEMORY): lifts any stat still below the head-start level up to it, for free.</summary>
        public void ApplyHeadStart()
        {
            int to = Mathf.Min(Memory.HeadStart, LevelCap);
            bool lifted = false;
            for (int i = 0; i < StatCount; i++)
                if (levels[i] < to)
                {
                    levels[i] = to;
                    lifted = true;
                }
            if (!lifted) return;
            LastUpgrade = -1;
            Save();
            Changed?.Invoke();
        }

        /// <summary>A MEMORY upgrade changed what the stats are worth: tell whoever shows them.</summary>
        public void Refresh()
        {
            LastUpgrade = -1;
            Changed?.Invoke();
        }

        void Save()
        {
            PlayerPrefs.SetInt(FormKey, form);
            PlayerPrefs.SetInt(ArmsKey, extraArms);
            PlayerPrefs.SetInt(FormBaseKey, formBase);
            for (int i = 0; i < StatCount; i++) PlayerPrefs.SetInt(Key(i), levels[i]);
            PlayerPrefs.Save();
        }
    }
}
