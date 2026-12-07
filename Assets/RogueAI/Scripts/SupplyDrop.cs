using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// Ad offers that turn up on their own, out in the field:
    ///   - The supply pad: a fixed landing pad in the Main Corridor. A drone delivers a crate
    ///     there every few minutes and waits; a timer over the pad counts down to the next
    ///     one. Drive onto the pad and a single button offers the reward for an ad.
    ///   - The flash offer: now and then a button slides in at the left edge of the screen
    ///     for a short while, wherever the robot is.
    ///
    /// Rewards differ so a drop is worth a look every time: scrap worth the player's best
    /// recent ten minutes of play (never less than two full tanks; both in the balance
    /// file, supplyDrop), a golden crate worth twice that, or a power surge. Scrap from a
    /// drop goes straight to the wallet, so it cannot be lost on the way home.
    /// </summary>
    public class SupplyDrop : MonoBehaviour
    {
        public static SupplyDrop Instance { get; private set; }

        public enum Reward { Scrap, Golden, Surge }

        // ---- Tuning ----
        public static readonly Vector3 PadPosition = new Vector3(-6f, 0f, 12.5f); // Main Corridor, left of the lab door
        const float PadRadius = 1.7f;
        // When the pad's wait and the flash offer's gap end, in real time (UTC ticks), so they hold across launches.
        const string PadDueKey = "rogueai.drop.pad.due", FlashDueKey = "rogueai.drop.flash.due";
        /// <summary>
        /// About a minute of play in full tanks, per form (balance file). The pad and the flash
        /// offer no longer pay by it (see <see cref="DropAmount"/>); the shop's offers still size their scrap with it.
        /// </summary>
        public static float PadShare
        {
            get
            {
                float[] tanks = Balance.Data.economy.dropTanks;
                if (tanks == null || tanks.Length == 0) return 1f;
                int form = PlayerStats.Instance != null ? PlayerStats.Instance.Form : 0;
                return tanks[Mathf.Min(form, tanks.Length - 1)];
            }
        }
        const int GoldenTimes = 2;
        const float GoldenChance = 0.2f;
        const float SurgeChance = 0.3f;

        const float FlashSeconds = 20f;
        /// <summary>The flash offer comes to the player, so it pays less than the walk to the pad.</summary>
        const float FlashShare = 0.7f;
        const float FlashSurgeChance = 0.35f;

        const float SurgeSeconds = 60f;
        const float SurgeDamage = 3f;
        const int MinScrap = 25;

        static readonly Color ScrapColor = new Color(0.25f, 0.75f, 1f);
        static readonly Color GoldenColor = new Color(1f, 0.8f, 0.15f);
        static readonly Color SurgeColor = new Color(1f, 0.25f, 0.2f);
        static readonly Color IdleColor = new Color(0.25f, 0.28f, 0.34f);

        float padReadyAt;
        Reward padReward;
        float flashAt, flashUntil = -1f;
        bool flashOpen, padOpen; // an ad offer is on screen, for the statistics
        Reward flashReward;
        static float surgeUntil = -1f;

        Transform drone, droneSpin, crate;
        Renderer padRenderer;
        Material padMaterial;
        bool shownReady;

        // ---- Power surge ----
        public static bool SurgeActive => Time.time < surgeUntil;
        public static float SurgeSecondsLeft => Mathf.Max(0f, surgeUntil - Time.time);
        /// <summary>Multiplies every hit the player lands while a surge runs.</summary>
        public static float DamageMultiplier => SurgeActive ? SurgeDamage : 1f;

        /// <summary>A surge from somewhere other than a crate (a mission reward). It adds to one that is running.</summary>
        public static void GrantSurge(int times = 1)
        {
            surgeUntil = Mathf.Max(Time.time, surgeUntil) + SurgeSeconds * Mathf.Max(1, times);
        }

        // ---- The pad ----
        public bool PadReady => Time.time >= padReadyAt;
        public float PadSecondsLeft => Mathf.Max(0f, padReadyAt - Time.time);
        public Reward PadReward => padReward;
        public string PadLabel => Label(padReward, DropAmount(padReward, false));
        public Color PadColor => Colour(padReward);
        public bool PlayerOnPad
        {
            get
            {
                Collector robot = Collector.Instance;
                if (robot == null) return false;
                Vector3 d = robot.transform.position - PadPosition;
                d.y = 0f;
                return d.sqrMagnitude <= PadRadius * PadRadius;
            }
        }

        // ---- The flash offer ----
        public bool FlashActive => Time.time < flashUntil;
        public float FlashFraction => Mathf.Clamp01((flashUntil - Time.time) / FlashSeconds);
        public string FlashLabel => Label(flashReward, DropAmount(flashReward, true));
        public Reward FlashReward => flashReward;
        /// <summary>The reward in a few characters, for a small button: "+67K" or "DMG x3".</summary>
        public string FlashShort => ShortLabel(flashReward, DropAmount(flashReward, true));
        public string PadShort => ShortLabel(padReward, DropAmount(padReward, false));
        public Color FlashColor => Colour(flashReward);

        void Awake()
        {
            Instance = this;
            surgeUntil = -1f;
        }

        void Start()
        {
            // What is left of the last wait carries over (real time while the app was closed);
            // the short first wait applies only once it has fully passed.
            Balance.SupplyDropConfig cfg = Balance.Data.supplyDrop;
            long now = System.DateTime.UtcNow.Ticks;
            padReadyAt = Time.time + DropLogic.WaitAtLaunch(Due(PadDueKey), now, cfg.padWaitSeconds, cfg.padFirstSeconds);
            padReward = Roll(GoldenChance, SurgeChance);
            flashAt = Time.time + DropLogic.WaitAtLaunch(Due(FlashDueKey), now, cfg.flashMaxGapSeconds + FlashSeconds,
                Random.Range(cfg.flashFirstMinSeconds, cfg.flashFirstMaxSeconds));
            BuildPad();
        }

        void Update()
        {
            Earnings.Tick(Time.deltaTime); // the rolling scrap-per-minute measure the drops are sized by

            // The flash offer comes and goes on its own clock, but never on the dock (the
            // upgrade panel is there) and never on top of another offer.
            if (!FlashActive && Time.time >= flashAt)
            {
                // ...and never while there is no ad to show for it.
                bool busy = HomeDock.PlayerInRange || PlayerOnPad || !Ads.Available || (Ads.Instance != null && Ads.Instance.Modal);
                if (busy) flashAt = Time.time + 5f;
                else
                {
                    flashReward = Random.value < FlashSurgeChance && !SurgeActive ? Reward.Surge : Reward.Scrap;
                    flashUntil = Time.time + FlashSeconds;
                    float gap = FlashSeconds + Random.Range(Balance.Data.supplyDrop.flashMinGapSeconds, Balance.Data.supplyDrop.flashMaxGapSeconds);
                    flashAt = Time.time + gap;
                    SetDue(FlashDueKey, gap);
                    flashOpen = !Ads.Skipped;
                    if (flashOpen) Telemetry.AdOffered("supply_flash");
                    Telemetry.SupplyDropOffered("flash", Name(flashReward), DropAmount(flashReward, true));
                }
            }
            if (flashOpen && !FlashActive)
            {
                flashOpen = false;
                Telemetry.AdSkipped("supply_flash", "expired");
            }

            // The pad's offer is made when the robot stands on a ready pad, and turned
            // down when it walks off again.
            if (Ads.Instance == null || !Ads.Instance.Modal) // an ad on screen changes nothing
            {
                bool onOffer = PadReady && PlayerOnPad && Ads.Available && !Ads.Skipped;
                if (onOffer && !padOpen)
                {
                    Telemetry.AdOffered("supply_pad");
                    Telemetry.SupplyDropOffered("pad", Name(padReward), DropAmount(padReward, false));
                }
                else if (!onOffer && padOpen) Telemetry.AdSkipped("supply_pad", "declined");
                padOpen = onOffer;
            }

            bool ready = PadReady;
            if (ready != shownReady)
            {
                shownReady = ready;
                if (drone != null) drone.gameObject.SetActive(ready);
                if (crate != null) crate.gameObject.SetActive(ready);
                if (ready)
                {
                    Hud.Log(Strings.Get("drop.inbound"));
                    Fx.Burst(PadPosition + Vector3.up * 0.4f, PadColor, 14);
                }
            }

            if (padMaterial != null)
            {
                Color c = ready ? PadColor * (0.75f + 0.25f * Mathf.Sin(Time.time * 4f)) : IdleColor;
                c.a = 1f;
                padMaterial.color = c;
            }
            if (ready && drone != null)
            {
                drone.localPosition = new Vector3(0f, 1.9f + Mathf.Sin(Time.time * 2.2f) * 0.12f, 0f);
                drone.Rotate(0f, 25f * Time.deltaTime, 0f, Space.World);
                if (droneSpin != null) droneSpin.Rotate(0f, 1400f * Time.deltaTime, 0f, Space.Self);
            }
        }

        /// <summary>The player took the pad's offer: an ad if there are ads, then the crate's contents.</summary>
        public void ClaimPad()
        {
            if (!PadReady || !PlayerOnPad) return;
            Reward reward = padReward;
            int amount = DropAmount(reward, false); // what the card showed is what is paid, whatever is earned during the ad
            padOpen = false;
            AfterAd("supply_pad", () =>
            {
                PayDrop("pad", reward, amount);
                padReadyAt = Time.time + Balance.Data.supplyDrop.padWaitSeconds;
                SetDue(PadDueKey, Balance.Data.supplyDrop.padWaitSeconds);
                padReward = Roll(GoldenChance, SurgeChance);
                Fx.Burst(PadPosition + Vector3.up * 0.6f, Colour(reward), 24);
            });
        }

        public void ClaimFlash()
        {
            if (!FlashActive) return;
            Reward reward = flashReward;
            int amount = DropAmount(reward, true);
            flashUntil = -1f;
            flashOpen = false;
            AfterAd("supply_flash", () => PayDrop("flash", reward, amount));
        }

        static long Due(string key)
        {
            long ticks;
            return long.TryParse(PlayerPrefs.GetString(key, ""), out ticks) ? ticks : 0;
        }

        static void SetDue(string key, float seconds)
        {
            PlayerPrefs.SetString(key, DropLogic.DueTicks(System.DateTime.UtcNow.Ticks, seconds).ToString());
            PlayerPrefs.Save();
        }

        /// <summary>A wiped save starts its drops afresh.</summary>
        public static void ResetWaits()
        {
            PlayerPrefs.DeleteKey(PadDueKey);
            PlayerPrefs.DeleteKey(FlashDueKey);
        }

        /// <summary>Without an ad system the reward is simply free.</summary>
        static void AfterAd(string placement, System.Action reward)
        {
            if (Ads.Instance != null) Ads.Instance.Watch(reward, placement);
            else reward();
        }

        static Reward Roll(float golden, float surge)
        {
            float r = Random.value;
            if (r < golden) return Reward.Golden;
            return r < golden + surge ? Reward.Surge : Reward.Scrap;
        }

        static int Amount(Reward reward, float share)
        {
            PlayerStats stats = PlayerStats.Instance;
            int cargo = stats != null ? stats.RewardTankValue : 0; // twice as much with Double Scrap
            // The ad boost does not apply: a crate is a fixed gift. Double Scrap is in the tank value.
            int amount = Mathf.Max(MinScrap, Mathf.RoundToInt(cargo * share));
            return reward == Reward.Golden ? amount * GoldenTimes : amount;
        }

        /// <summary>
        /// The scrap in a pad or flash crate right now: what the player earned in their best
        /// recent stretch of play, never less than the floor in full tanks (balance file,
        /// supplyDrop). A golden crate holds twice that, a flash crate a little less.
        /// The ad boost does not apply; Double Scrap doubles it.
        /// </summary>
        public static int DropAmount(Reward reward, bool flash)
        {
            if (reward == Reward.Surge) return 0;
            Balance.SupplyDropConfig cfg = Balance.Data.supplyDrop;
            PlayerStats stats = PlayerStats.Instance;
            int tank = stats != null ? stats.FullCargoValue : 0;
            int goal = stats != null ? stats.GoalPrice : 0;
            double amount = DropLogic.Payout(Earnings.Best(cfg.windowMinutes), tank, cfg.floorTanks, goal, cfg.maxGoalShare, MinScrap);
            amount *= Streak.Factor * Shop.DoubleFactor; // the daily streak and Double Scrap apply to a crate too (the record behind it is kept without them)
            if (flash) amount *= FlashShare;
            if (reward == Reward.Golden) amount *= GoldenTimes;
            return (int)System.Math.Min(System.Math.Round(amount), int.MaxValue);
        }

        static string Name(Reward reward)
        {
            return reward == Reward.Golden ? "golden" : (reward == Reward.Surge ? "surge" : "scrap");
        }

        static string ShortLabel(Reward reward, int amount)
        {
            if (reward == Reward.Surge) return Strings.Format("drop.short.surge", SurgeDamage.ToString("0"));
            return Strings.Format("drop.short.scrap", Hud.Short(amount));
        }

        static string Label(Reward reward, int amount)
        {
            if (reward == Reward.Surge) return Strings.Format("drop.label.surge", SurgeDamage.ToString("0"));
            return Strings.Format(reward == Reward.Golden ? "drop.label.golden" : "drop.label.scrap", Hud.Short(amount));
        }

        static Color Colour(Reward reward)
        {
            return reward == Reward.Golden ? GoldenColor : (reward == Reward.Surge ? SurgeColor : ScrapColor);
        }

        /// <summary>A golden crate handed over on the spot, worth this many full tanks before it is doubled. Returns the scrap paid.</summary>
        /// <summary>What a golden crate of this many tanks would pay right now.</summary>
        public static int GoldenAmount(float share) => Amount(Reward.Golden, share);

        public static int GrantGolden(float share)
        {
            int amount = Amount(Reward.Golden, share);
            Pay(Reward.Golden, share);
            return amount;
        }

        /// <summary>A crate sized in full tanks: the Frenzy Room's and the shop offers'.</summary>
        static void Pay(Reward reward, float share)
        {
            Hand(reward, Amount(reward, share));
        }

        /// <summary>The pad's or the flash offer's crate, paying the amount its card showed.</summary>
        static void PayDrop(string kind, Reward reward, int amount)
        {
            Hand(reward, amount);
            Telemetry.SupplyDropClaimed(kind, Name(reward), amount);
        }

        static void Hand(Reward reward, int amount)
        {
            Sfx.Play(Sfx.Id.Supply);
            Haptics.Success();
            Missions.Count("crates");
            if (reward == Reward.Surge)
            {
                surgeUntil = Time.time + SurgeSeconds;
                Hud.Log(Strings.Format("drop.log.surge", SurgeDamage.ToString("0")));
                return;
            }
            if (Wallet.Instance != null) Wallet.Instance.Add(amount);
            Hud.Log(Strings.Format(reward == Reward.Golden ? "drop.log.golden" : "drop.log.scrap", amount.ToString("N0")));
        }

        void BuildPad()
        {
            Transform root = new GameObject("SupplyPad").transform;
            root.SetParent(transform, false);
            root.position = PadPosition;

            // The pad itself: a flat disc that glows in the colour of what is waiting on it.
            GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "Pad";
            Destroy(disc.GetComponent<Collider>());
            disc.transform.SetParent(root, false);
            disc.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            disc.transform.localScale = new Vector3(PadRadius * 2f, 0.012f, PadRadius * 2f);
            padRenderer = disc.GetComponent<Renderer>();
            padMaterial = new Material(MaterialFactory.Get(IdleColor));
            padRenderer.sharedMaterial = padMaterial;
            padRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            GameObject box = ModelLibrary.Spawn("Models/Props/SmallCrate", root);
            if (box != null)
            {
                crate = box.transform;
                crate.localScale = Vector3.one * 1.5f;
                crate.gameObject.SetActive(false);
            }

            GameObject flyer = ModelLibrary.Spawn("Robots/Drone", root);
            if (flyer != null)
            {
                drone = flyer.transform;
                drone.localScale = Vector3.one * 3.5f;
                foreach (Transform t in drone.GetComponentsInChildren<Transform>(true))
                    if (t.name.EndsWith("_Spin")) droneSpin = t;
                drone.gameObject.SetActive(false);
            }
        }
    }
}
