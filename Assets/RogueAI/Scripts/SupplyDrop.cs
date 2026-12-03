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
    /// Rewards differ so a drop is worth a look every time: scrap worth about one minute
    /// of play, a golden crate worth twice that, or a power surge. Scrap from a
    /// drop goes straight to the wallet, so it cannot be lost on the way home.
    /// </summary>
    public class SupplyDrop : MonoBehaviour
    {
        public static SupplyDrop Instance { get; private set; }

        public enum Reward { Scrap, Golden, Surge }

        // ---- Tuning ----
        public static readonly Vector3 PadPosition = new Vector3(-6f, 0f, 12.5f); // Main Corridor, left of the lab door
        const float PadRadius = 1.7f;
        const float FirstDropAfter = 60f;
        const float PadCooldown = 240f;
        /// <summary>A scrap crate is worth this many full tanks, set per form in the balance file; a golden one twice that.</summary>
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

        const float FlashMinGap = 150f, FlashMaxGap = 270f;
        const float FlashSeconds = 20f;
        /// <summary>The flash offer comes to the player, so it pays less than the walk to the pad.</summary>
        static float FlashShare => PadShare * 0.7f;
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
        public string PadLabel => Label(padReward, PadShare);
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
        public string FlashLabel => Label(flashReward, FlashShare);
        public Reward FlashReward => flashReward;
        /// <summary>The reward in a few characters, for a small button: "+67K" or "DMG x3".</summary>
        public string FlashShort => ShortLabel(flashReward, FlashShare);
        public string PadShort => ShortLabel(padReward, PadShare);
        public Color FlashColor => Colour(flashReward);

        void Awake()
        {
            Instance = this;
            surgeUntil = -1f;
        }

        void Start()
        {
            padReadyAt = Time.time + FirstDropAfter;
            padReward = Roll(GoldenChance, SurgeChance);
            flashAt = Time.time + Random.Range(FlashMinGap, FlashMaxGap);
            BuildPad();
        }

        void Update()
        {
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
                    flashAt = flashUntil + Random.Range(FlashMinGap, FlashMaxGap);
                    flashOpen = !Ads.Skipped;
                    if (flashOpen) Telemetry.AdOffered("supply_flash");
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
                if (onOffer && !padOpen) Telemetry.AdOffered("supply_pad");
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
                    Hud.Log("Supply drone inbound. Pad in the Main Corridor.");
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
            padOpen = false;
            AfterAd("supply_pad", () =>
            {
                Pay(reward, PadShare);
                padReadyAt = Time.time + PadCooldown;
                padReward = Roll(GoldenChance, SurgeChance);
                Fx.Burst(PadPosition + Vector3.up * 0.6f, Colour(reward), 24);
            });
        }

        public void ClaimFlash()
        {
            if (!FlashActive) return;
            Reward reward = flashReward;
            flashUntil = -1f;
            flashOpen = false;
            AfterAd("supply_flash", () => Pay(reward, FlashShare));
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
            int cargo = stats != null ? stats.FullCargoValue : 0;
            // The scrap multiplier (ad boost, shop double) does not apply: a crate is a fixed gift.
            int amount = Mathf.Max(MinScrap, Mathf.RoundToInt(cargo * share));
            return reward == Reward.Golden ? amount * GoldenTimes : amount;
        }

        static string ShortLabel(Reward reward, float share)
        {
            if (reward == Reward.Surge) return "DMG x" + SurgeDamage.ToString("0");
            return "+" + Hud.Short(Amount(reward, share));
        }

        static string Label(Reward reward, float share)
        {
            if (reward == Reward.Surge) return "POWER SURGE  x" + SurgeDamage.ToString("0") + " DAMAGE";
            string amount = "+" + Hud.Short(Amount(reward, share)) + " SCRAP";
            return reward == Reward.Golden ? "GOLDEN CRATE  " + amount : amount;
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

        static void Pay(Reward reward, float share)
        {
            Sfx.Play(Sfx.Id.Supply);
            Haptics.Success();
            Missions.Count("crates");
            if (reward == Reward.Surge)
            {
                surgeUntil = Time.time + SurgeSeconds;
                Hud.Log("Power surge. Damage x" + SurgeDamage.ToString("0") + " for one minute.");
                return;
            }
            int amount = Amount(reward, share);
            if (Wallet.Instance != null) Wallet.Instance.Add(amount);
            Hud.Log((reward == Reward.Golden ? "Golden crate opened. +" : "Supplies received. +") + amount.ToString("N0") + " scrap.");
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
