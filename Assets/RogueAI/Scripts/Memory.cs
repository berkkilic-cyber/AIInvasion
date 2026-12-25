using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// Memory cores: the currency that is never lost. One is earned for each evolution, for
    /// the first defeat of each boss and for each new Frenzy stage cleared; a few more come
    /// from the daily ad and the shop. They buy MEMORY upgrades at the dock, which stay for
    /// good: nothing here is touched when progress is erased.
    ///
    /// What has been awarded is kept as flags, and <see cref="Sync"/> hands out whatever is
    /// owed, so a save from before cores existed gets its evolutions and bosses the same way
    /// a new one does.
    /// </summary>
    public static class Memory
    {
        public enum Up
        {
            ScrapSense, DeepTank, Magnet, Overclock, Plating, WeakPoint, HeadStart, FastBoot, Salvage, SecondChance,
            Drones, PodSize, PickupSpeed, AwayHours
        }

        public const int Count = 14;

        static readonly string[] Ids =
        {
            "scrap_sense", "deep_tank", "magnet", "overclock", "plating", "weak_point", "head_start", "fast_boot", "salvage", "second_chance",
            "drones", "pod_size", "pickup_speed", "away_hours"
        };

        static readonly string[] Names =
        {
            "SCRAP SENSE", "DEEP TANK", "MAGNET", "OVERCLOCK", "PLATING", "WEAK POINT", "HEAD START", "FAST BOOT", "SALVAGE", "2ND CHANCE",
            "DRONE", "POD SIZE", "DRONE SPEED", "AWAY HOURS"
        };

        /// <summary>Five levels at 1, 2, 3, 5 and 8 cores: 19 in all for one upgrade.</summary>
        static readonly int[] Standard = { 1, 2, 3, 5, 8 };
        /// <summary>The two drones: 5 cores, then 15.</summary>
        static readonly int[] DroneCosts = { 5, 15 };
        /// <summary>Second Chance has one level only.</summary>
        static readonly int[] OnceCost = { 5 };

        const string CoresKey = "rogueai.cores";
        const string EarnedKey = "rogueai.cores.earned";
        const string LevelKey = "rogueai.mem.";
        const string FlagKey = "rogueai.core.";

        // ---- Tuning ----
        const float StepShare = 0.10f;       // Scrap Sense, Deep Tank, Magnet, Overclock, Plating: per level
        const float WeakPointShare = 0.15f;  // more damage into a weak point, per level
        const int HeadStartLevels = 2;       // levels of every stat a new game starts with, per level
        const float FastBootShare = 0.05f;   // off the Evolve price, per level
        const float SalvageShare = 0.15f;    // more from the Frenzy Room, per level
        const float PodShare = 0.15f, PodStep = 0.03f;     // POD SIZE: each level is PodStep / PodShare more drone scrap
        const float DroneRate = 0.10f, DroneRateStep = 0.02f; // DRONE SPEED: each level is DroneRateStep / DroneRate more drone scrap

        /// <summary>Raised when cores are earned or spent.</summary>
        public static event System.Action Changed;

        static float nextSync;

        // ---------- The wallet ----------

        public static int Cores => PlayerPrefs.GetInt(CoresKey, 0);
        /// <summary>Every core ever earned. The MEMORY tab appears once this is above zero.</summary>
        public static int Earned => PlayerPrefs.GetInt(EarnedKey, 0);
        public static bool Unlocked => Earned > 0;

        /// <summary>Adds cores. Source is "evolution", "boss", "frenzy_stage", "daily_ad", "purchase", "offer" or "forge".</summary>
        public static void Earn(int amount, string source, bool announce = true)
        {
            if (amount <= 0) return;
            PlayerPrefs.SetInt(CoresKey, Cores + amount);
            PlayerPrefs.SetInt(EarnedKey, Earned + amount);
            PlayerPrefs.Save();
            Telemetry.CoreEarned(source, amount, Cores);
            if (Earned == amount) StoryScenes.FirstCore(); // there were none before (1.3)
            if (announce) Announce(amount);
            Changed?.Invoke();
        }

        static void Announce(int amount)
        {
            Sfx.Play(Sfx.Id.Supply);
            Hud.Log(amount == 1 ? "Memory core earned. Spend it at the dock: MEMORY." : "+" + amount + " memory cores. Spend them at the dock: MEMORY.");
        }

        // ---------- Upgrades ----------

        static int[] Costs(Up up) => up == Up.Drones ? DroneCosts : up == Up.SecondChance ? OnceCost : Standard;

        public static string Id(Up up) => Ids[(int)up];
        public static string Name(Up up)
        {
            switch (up)
            {
                case Up.Drones: return Strings.Get(Level(up) == 0 ? "memory.drone.name.first" : "memory.drone.name.second");
                case Up.PodSize: return Strings.Get("memory.pod.name");
                case Up.PickupSpeed: return Strings.Get("memory.speed.name");
                case Up.AwayHours: return Strings.Get("memory.storage.name");
                default: return Names[(int)up];
            }
        }
        public static int Level(Up up) => Mathf.Clamp(PlayerPrefs.GetInt(LevelKey + Ids[(int)up], 0), 0, Costs(up).Length);
        public static int MaxLevel(Up up) => Costs(up).Length;
        public static bool Maxed(Up up) => Level(up) >= MaxLevel(up);
        /// <summary>Cores for the next level, or 0 when there is none.</summary>
        public static int Cost(Up up) => Maxed(up) ? 0 : Costs(up)[Level(up)];
        public static bool CanBuy(Up up) => !Maxed(up) && Cores >= Cost(up);

        /// <summary>
        /// Head Start only matters to a game that starts over, and nothing starts one until
        /// ESCAPE exists. Until then it is not listed, and a save that bought it gets its cores back.
        /// </summary>
        static readonly bool HeadStartOnSale = true; // 1.3: a new sector starts over, with these levels

        /// <summary>The drones' own upgrades are only listed once a drone is owned.</summary>
        public static bool Shown(Up up)
        {
            if (up == Up.HeadStart) return HeadStartOnSale;
            return (up != Up.PodSize && up != Up.PickupSpeed && up != Up.AwayHours) || Level(Up.Drones) > 0;
        }

        /// <summary>Gives back every core spent on Head Start and takes its levels away.</summary>
        static void RefundHeadStart()
        {
            string key = LevelKey + Ids[(int)Up.HeadStart];
            int level = Mathf.Clamp(PlayerPrefs.GetInt(key, 0), 0, Standard.Length);
            if (level <= 0) return;
            int refund = 0;
            for (int i = 0; i < level; i++) refund += Standard[i];
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.SetInt(CoresKey, Cores + refund);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        // ---------- Forging: scrap into cores, once there is nothing else to buy ----------

        const string ForgedKey = FlagKey + "forged";
        const int ForgeCostMax = 1000000000;

        /// <summary>Cores forged so far. Kept for good, like the cores themselves, so the price never falls back.</summary>
        public static int Forged => PlayerPrefs.GetInt(ForgedKey, 0);

        /// <summary>True for a War Machine with all four stats and its arms at MAX: scrap has nothing else to buy.</summary>
        public static bool ForgeOpen
        {
            get
            {
                PlayerStats stats = PlayerStats.Instance;
                if (stats == null || !stats.IsFinalForm || !stats.ArmsMaxed) return false;
                for (int i = 0; i < PlayerStats.StatCount; i++)
                    if (!stats.IsMaxed((StatType)i)) return false;
                return true;
            }
        }

        /// <summary>Scrap for the next forged core: large, and dearer each time (to the nearest 10,000).</summary>
        public static int ForgeCost
        {
            get
            {
                Balance.Economy e = Balance.Data.economy;
                double cost = e.forgeCost * System.Math.Pow(Mathf.Max(1f, e.forgeGrowth), Forged);
                cost = System.Math.Round(cost / 10000.0) * 10000.0;
                return (int)System.Math.Max(1.0, System.Math.Min(ForgeCostMax, cost));
            }
        }

        /// <summary>Turns scrap into one memory core.</summary>
        public static bool Forge()
        {
            if (!ForgeOpen) return false;
            if (Wallet.Instance == null || !Wallet.Instance.TrySpend(ForgeCost)) return false;
            PlayerPrefs.SetInt(ForgedKey, Forged + 1);
            Earn(1, "forge");
            Haptics.Success();
            return true;
        }

        /// <summary>The first drone is a gift: it arrives at the first evolution and costs nothing.</summary>
        public static void GrantFreeDrone()
        {
            if (Level(Up.Drones) > 0) return;
            PlayerPrefs.SetInt(LevelKey + Ids[(int)Up.Drones], 1);
            PlayerPrefs.Save();
            if (PlayerStats.Instance != null) PlayerStats.Instance.Refresh();
            Changed?.Invoke();
        }

        public static bool Buy(Up up)
        {
            if (!CanBuy(up)) return false;
            int cost = Cost(up);
            int level = Level(up) + 1;
            PlayerPrefs.SetInt(CoresKey, Cores - cost);
            PlayerPrefs.SetInt(LevelKey + Ids[(int)up], level);
            PlayerPrefs.Save();

            if (up == Up.Drones) Telemetry.DroneBought(level, cost);
            else Telemetry.MemoryUpgradeBought(Ids[(int)up], level, cost);
            // A head start is no use to a robot already past it, but a young one gets it on the spot.
            if (PlayerStats.Instance != null)
            {
                if (up == Up.HeadStart) PlayerStats.Instance.ApplyHeadStart();
                PlayerStats.Instance.Refresh();
            }
            Sfx.Play(Sfx.Id.Evolve);
            Haptics.Success();
            Changed?.Invoke();
            return true;
        }

        /// <summary>What the next level gives (or what the last one gave), in a few words for its tile.</summary>
        public static string Detail(Up up)
        {
            int level = Level(up);
            int shown = Maxed(up) ? level : level + 1;
            switch (up)
            {
                case Up.ScrapSense: return "+" + Percent(shown * StepShare) + " scrap value";
                case Up.DeepTank: return "+" + Percent(shown * StepShare) + " capacity";
                case Up.Magnet: return "+" + Percent(shown * StepShare) + " pickup range";
                case Up.Overclock: return "+" + Percent(shown * StepShare) + " damage";
                case Up.Plating: return "+" + Percent(shown * StepShare) + " health";
                case Up.WeakPoint: return "+" + Percent(shown * WeakPointShare) + " from behind";
                case Up.HeadStart: return "Start at level " + shown * HeadStartLevels;
                case Up.FastBoot: return "Evolve costs -" + Percent(shown * FastBootShare);
                case Up.Salvage: return "+" + Percent(shown * SalvageShare) + " Frenzy pay";
                case Up.SecondChance: return "Free Frenzy revive";
                case Up.Drones: return Strings.Get(level == 0 ? "memory.drone.first" : Maxed(up) ? "memory.drone.both" : "memory.drone.second");
                case Up.PodSize: return Strings.Format("memory.pod.detail", Percent(shown * PodStep / PodShare));
                case Up.PickupSpeed: return Strings.Format("memory.speed.detail", Percent(shown * DroneRateStep / DroneRate));
                default: return Strings.Format("memory.storage.detail", (Balance.Data.drones.storageHours + Balance.Data.drones.storageHoursPerLevel * shown).ToString("0.#"));
            }
        }

        static string Percent(float share) => Mathf.RoundToInt(share * 100f) + "%";

        // ---------- What the upgrades do ----------

        public static float ScrapValue => 1f + StepShare * Level(Up.ScrapSense);
        public static float Capacity => 1f + StepShare * Level(Up.DeepTank);
        public static float Range => 1f + StepShare * Level(Up.Magnet);
        public static float Damage => 1f + StepShare * Level(Up.Overclock);
        public static float Health => 1f + StepShare * Level(Up.Plating);
        /// <summary>Extra on a hit that lands in a vault's or a boss's weak point.</summary>
        public static float WeakPoint => 1f + WeakPointShare * Level(Up.WeakPoint);
        /// <summary>The level every stat has in a game that starts over.</summary>
        public static int HeadStart => HeadStartLevels * Level(Up.HeadStart);
        public static float EvolvePrice => 1f - FastBootShare * Level(Up.FastBoot);
        public static float FrenzyPay => 1f + SalvageShare * Level(Up.Salvage);
        public static bool SecondChance => Level(Up.SecondChance) > 0;

        public static int Drones => Level(Up.Drones);
        /// <summary>One drone's pod, as a share of the robot's tank.</summary>
        public static float PodShareOfTank => PodShare + PodStep * Level(Up.PodSize);
        /// <summary>One drone's pickups, as a share of what the robot itself collects.</summary>
        public static float DronePickupShare => DroneRate + DroneRateStep * Level(Up.PickupSpeed);
        /// <summary>How much faster the drones work than they did when bought.</summary>
        public static float DronePace => DronePickupShare / DroneRate;
        /// <summary>POD SIZE: a bigger hold, and that much more scrap from every drone.</summary>
        public static float PodBonus => PodShareOfTank / PodShare;
        public static int PodLevel => Level(Up.PodSize);
        /// <summary>STORAGE (the upgrade that was AWAY HOURS): levels of extra room in the dock storage.</summary>
        public static int StorageLevel => Level(Up.AwayHours);

        // ---------- Earning ----------

        /// <summary>The lab keeps its 1.1 flags; another sector's evolutions, bosses and stages pay their own cores (1.3).</summary>
        static string FlagName(string name) => Sectors.InLab ? name : "s" + Sectors.Current + "." + name;

        static bool Flag(string name) => PlayerPrefs.GetInt(FlagKey + FlagName(name), 0) != 0;

        /// <summary>
        /// Hands out every core that is owed and not yet given: one per form reached, one per
        /// boss ever beaten, one per Frenzy stage cleared. Called about once a second, so the
        /// same code pays a core at the moment it is earned and catches up an older save.
        /// </summary>
        public static void Sync()
        {
            if (Time.unscaledTime < nextSync) return;
            nextSync = Time.unscaledTime + 1f;
            if (!HeadStartOnSale) RefundHeadStart();
            PlayerStats stats = PlayerStats.Instance;
            if (stats == null) return;

            int evolutions = 0, bosses = 0, stages = 0;
            for (int form = 1; form <= stats.Form; form++)
                if (!Flag("evo." + form))
                {
                    PlayerPrefs.SetInt(FlagKey + FlagName("evo." + form), 1);
                    evolutions++;
                }
            foreach (EnemyDef def in Balance.Data.enemies)
                if (def.IsBoss && Balance.BossDefeats(def.name) > 0 && !Flag("boss." + Balance.Id(def.name)))
                {
                    PlayerPrefs.SetInt(FlagKey + FlagName("boss." + Balance.Id(def.name)), 1);
                    bosses++;
                }
            int paidStage = PlayerPrefs.GetInt(FlagKey + FlagName("stage"), 0);
            if (FrenzyRoom.BestStage > paidStage)
            {
                stages = FrenzyRoom.BestStage - paidStage;
                PlayerPrefs.SetInt(FlagKey + FlagName("stage"), FrenzyRoom.BestStage);
            }

            int total = evolutions + bosses + stages;
            if (total == 0) return;
            Earn(evolutions, "evolution", false);
            Earn(bosses, "boss", false);
            Earn(stages, "frenzy_stage", false);
            Announce(total);
        }

        // ---------- The daily core, for an ad ----------

        const string DailyKey = "rogueai.core.adday";

        static int Today
        {
            get
            {
                System.DateTime now = System.DateTime.Now;
                return now.Year * 10000 + now.Month * 100 + now.Day;
            }
        }

        /// <summary>True until today's free core has been taken.</summary>
        public static bool DailyCoreReady => PlayerPrefs.GetInt(DailyKey, 0) != Today;

        /// <summary>Once a day: one core for watching an ad (at once with the Ad-Free Pass).</summary>
        public static void WatchDailyCore()
        {
            if (!DailyCoreReady || Ads.Instance == null || !Ads.Available) return;
            Ads.Instance.Watch(() =>
            {
                if (!DailyCoreReady) return;
                PlayerPrefs.SetInt(DailyKey, Today);
                Earn(1, "daily_ad");
            }, "daily_core");
        }
    }
}
