using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// The three rewarded-ad offers, all of them the player's own choice:
    ///   - Boost: at the dock, raises the scrap multiplier for five minutes. Each ad
    ///     climbs one step up the ladder and refills the timer. Multipliers add, they never
    ///     multiply: the total is 1, plus 1 with Double Scrap, plus the step of the ladder. A boost left to run out
    ///     starts the ladder again at the first step.
    ///     When the timer runs out, a five-second popup offers the same multiplier back for one ad.
    ///   - Bonus haul: for a few seconds after banking a big load, the same load once more
    ///     at its plain value. Not more often than every few minutes.
    ///   - Revive: on destruction, get up on the spot with the load, once per outing.
    ///
    /// The ads themselves come from AdNetwork (Google AdMob). In the editor "watching" is
    /// a short stand-in screen, so the offers can be tried without a phone; a build never
    /// shows that stand-in. When no ad is loaded the offers are hidden (see Available).
    /// The ladder lasts for the session; the daily reset comes with saving it.
    /// </summary>
    public class Ads : MonoBehaviour
    {
        public static Ads Instance { get; private set; }

        // ---- Balance ----
        /// <summary>What each rung of the ladder adds to the scrap multiplier.</summary>
        static readonly float[] BoostSteps = { 0.5f, 1f, 1.5f, 2f };
        const float HaulOfferEvery = 240f;     // at most one bonus haul offer in this long
        public const float BoostDuration = 300f;
        const float KeepPromptSeconds = 5f;    // how long the "don't lose your multiplier" popup stays up
        const float KeepPendingSeconds = 30f;  // how long it waits for a free screen before giving up
        const float HaulOfferSeconds = 8f;
        const float HaulOfferMinFill = 0.7f;   // only a load at least this full is worth an ad
        const float ReviveInvulnerability = 3f;
        const float PlaceholderAdSeconds = 1.5f;

        int boostsWatched;
        int boostStep;
        float boostUntil = -1f;
        bool boostWasActive;
        float keepPendingUntil = -1f;
        int keepWatched;   // the rung the ladder was on when the boost ran out, for the popup to restore
        float keepPromptUntil;

        int haulOffer;
        float haulOfferUntil;
        float nextHaulOffer;

        bool reviveUsed;
        System.Action onRevive, onDecline;

        System.Action reward, fallback;
        string placement;   // which offer the running ad belongs to, for the statistics
        bool realAd;        // false when the Ad-Free Pass paid out without one
        bool loadFailed;    // the ad network had nothing to show
        bool editorAd;
        float adEnds;
        float timeScaleBefore = 1f;

        // ---- Boost ----
        public bool BoostActive => Time.time < boostUntil;
        /// <summary>What the ad boost adds right now: 0 with no boost running.</summary>
        public float AdBonus => BoostActive ? BoostSteps[boostStep] : 0f;
        static float Base => 1f + (Shop.Instance != null ? Shop.Instance.Bonus : 0f);
        /// <summary>
        /// The player's live scrap multiplier, as shown on the HUD and paid at the dock:
        /// 1, plus Double Scrap, plus the ad boost. Never a product of the parts.
        /// </summary>
        public float Multiplier => Base + AdBonus;
        public float BankMultiplier => Multiplier;
        /// <summary>The total with no ad boost, for a HUD that has no Ads to ask.</summary>
        public static float Standing => Base;
        /// <summary>True once the Ad-Free Pass is owned: offers pay out at once.</summary>
        public static bool Skipped => Instance == null || (Shop.Instance != null && Shop.Instance.NoAds);
        /// <summary>
        /// True when an ad offer can be honoured right now: an ad is loaded, or none is
        /// needed. The HUD hides its offers while this is false.
        /// </summary>
        public static bool Available => Skipped || (Application.isEditor && !EditorNoAd) || AdNetwork.Ready;
        /// <summary>Nothing in the game sets it: a test in the editor uses it to see the offers with no ad loaded.</summary>
        internal static bool EditorNoAd { get; set; }
        /// <summary>Which rung of the ladder the running boost is on, from 0.</summary>
        public int BoostLevel => boostStep;
        public float BoostSecondsLeft => Mathf.Max(0f, boostUntil - Time.time);
        /// <summary>The total the next ad gives.</summary>
        public float NextMultiplier => Base + BoostSteps[Mathf.Min(boostsWatched, BoostSteps.Length - 1)];
        public bool BoostAtTop => BoostActive && boostStep >= BoostSteps.Length - 1;

        // ---- Keep the multiplier ----
        /// <summary>True while the "don't lose your multiplier" popup is up. The game is paused under it.</summary>
        public bool KeepPrompt { get; private set; }
        public float KeepPromptFraction => Mathf.Clamp01((keepPromptUntil - Time.unscaledTime) / KeepPromptSeconds);
        public float KeepPromptSecondsLeft => Mathf.Max(0f, keepPromptUntil - Time.unscaledTime);
        /// <summary>The multiplier that just ran out, and that the popup restores.</summary>
        public float KeepMultiplier => Base + BoostSteps[boostStep];

        // ---- Double the haul ----
        /// <summary>Scrap on offer for doubling the last load banked, or 0.</summary>
        public int HaulOffer => Time.time < haulOfferUntil && HomeDock.PlayerInRange ? haulOffer : 0;
        public float HaulOfferFraction => Mathf.Clamp01((haulOfferUntil - Time.time) / HaulOfferSeconds);

        // ---- Screens that take over ----
        public bool DeathPrompt { get; private set; }
        public bool Playing { get; private set; }
        public float PlayingFraction => 1f - Mathf.Clamp01((adEnds - Time.unscaledTime) / PlaceholderAdSeconds);
        /// <summary>True while a prompt or an ad covers the screen, so nothing else takes input.</summary>
        public bool Modal => DeathPrompt || KeepPrompt || Playing;

        void Awake()
        {
            Instance = this;
        }

        void Update()
        {
            if (HomeDock.PlayerInRange) reviveUsed = false; // a fresh outing

            // An offer left to run out counts as skipped.
            if (haulOffer > 0 && Time.time >= haulOfferUntil)
            {
                haulOffer = 0;
                if (!Skipped) Telemetry.AdSkipped("haul", "expired");
            }

            // The boost has just run out: ask once, in a popup that closes itself.
            bool boostNow = BoostActive;
            if (boostWasActive && !boostNow)
            {
                keepPendingUntil = Time.time + KeepPendingSeconds;
                // A boost that runs out starts the ladder again: the dock offers x2 next.
                // Only the popup brings the old rung back.
                keepWatched = boostsWatched;
                boostsWatched = 0;
            }
            boostWasActive = boostNow;
            if (boostNow) keepPendingUntil = -1f;
            // It waits for a free screen: never over another prompt, an ad or an open panel.
            if (keepPendingUntil > 0f && !Modal && !Hud.PanelOpen)
            {
                bool open = Time.time < keepPendingUntil && Available;
                keepPendingUntil = -1f;
                if (open)
                {
                    KeepPrompt = true;
                    timeScaleBefore = Time.timeScale;
                    Time.timeScale = 0f;
                    keepPromptUntil = Time.unscaledTime + KeepPromptSeconds;
                    if (!Skipped) Telemetry.AdOffered("boost_keep");
                }
            }
            else if (KeepPrompt && Time.unscaledTime >= keepPromptUntil) DeclineKeep("expired");

            AdNetwork.Tick();
            if (Playing && editorAd && Time.unscaledTime >= adEnds) Finish(true);
        }

        /// <summary>The ad is over: the game resumes and the reward is paid if it was earned.</summary>
        void Finish(bool earned)
        {
            Playing = false;
            Time.timeScale = timeScaleBefore;
            if (realAd)
            {
                if (earned) Telemetry.AdWatched(placement);
                else if (loadFailed) Telemetry.AdLoadFailed(placement, AdNetwork.LastErrorCode);
                else Telemetry.AdSkipped(placement, "closed_early");
            }
            // Every reward paid out, with or without an ad in front of it.
            if (earned) Telemetry.RewardClaimed(placement, realAd ? "ad" : "free");
            realAd = loadFailed = false;
            System.Action next = earned ? reward : fallback;
            reward = fallback = null;
            if (next != null) next();
        }

        public void WatchBoost()
        {
            Show(() =>
            {
                boostStep = Mathf.Min(boostsWatched, BoostSteps.Length - 1);
                boostsWatched++;
                boostUntil = Time.time + BoostDuration;
                keepPendingUntil = -1f;
                Hud.Log("Overclock engaged. Scrap x" + Multiplier.ToString("0.#") + " for five minutes.");
            }, "boost");
        }

        /// <summary>The popup's yes: the multiplier that just ran out is back for another five minutes.</summary>
        public void AcceptKeep()
        {
            if (!KeepPrompt) return;
            KeepPrompt = false;
            // The pause carries straight on into the ad, as with a revive.
            Show(() =>
            {
                boostUntil = Time.time + BoostDuration;
                boostsWatched = keepWatched; // the climb carries on from where it was
                Hud.Log("Multiplier kept. Scrap x" + Multiplier.ToString("0.#") + " for five minutes.");
            }, "boost_keep", null, true);
        }

        /// <summary>The popup's no, or its five seconds running out.</summary>
        public void DeclineKeep(string reason = "declined")
        {
            if (!KeepPrompt) return;
            KeepPrompt = false;
            Time.timeScale = timeScaleBefore;
            if (!Skipped) Telemetry.AdSkipped("boost_keep", reason);
        }

        /// <summary>Called by the dock after a load is banked, with the load's plain value (no multiplier).</summary>
        public void OfferHaul(int amount, int pieces, int capacity)
        {
            if (amount <= 0 || pieces < capacity * HaulOfferMinFill || Time.time < nextHaulOffer) return;
            nextHaulOffer = Time.time + HaulOfferEvery;
            haulOffer = Mathf.RoundToInt(amount * Shop.DoubleFactor); // a second load, doubled like the first for Double Scrap
            haulOfferUntil = Time.time + HaulOfferSeconds;
            if (!Skipped) Telemetry.AdOffered("haul");
        }

        public void WatchHaul()
        {
            int amount = HaulOffer;
            if (amount <= 0) return;
            haulOffer = 0;
            Show(() =>
            {
                if (Wallet.Instance != null) Wallet.Instance.Add(amount);
                Hud.Log("Bonus haul. +" + amount.ToString("N0") + " scrap.");
            }, "haul");
        }

        /// <summary>
        /// Called when the robot is destroyed. Returns false if no revive is on offer, and
        /// the caller respawns as usual. Otherwise the game pauses on a choice and one of
        /// the two callbacks runs.
        /// </summary>
        public bool OfferRevive(System.Action revive, System.Action decline)
        {
            if (reviveUsed || Modal || !Available) return false;
            KeepLoadOffer = false;
            onRevive = revive;
            onDecline = decline;
            DeathPrompt = true;
            timeScaleBefore = Time.timeScale;
            Time.timeScale = 0f;
            if (!Skipped) Telemetry.AdOffered("revive");
            return true;
        }

        /// <summary>True while the destroyed prompt offers to keep the load, not a revive (Frenzy Room).</summary>
        public bool KeepLoadOffer { get; private set; }

        /// <summary>
        /// Destroyed in the Frenzy Room with a load on board: the robot goes back to the dock
        /// either way, and for an ad the load goes with it. The same prompt as the revive.
        /// </summary>
        public bool OfferKeepLoad(System.Action keep, System.Action decline)
        {
            if (Modal || !Available) return false;
            KeepLoadOffer = true;
            onRevive = keep;
            onDecline = decline;
            DeathPrompt = true;
            timeScaleBefore = Time.timeScale;
            Time.timeScale = 0f;
            if (!Skipped) Telemetry.AdOffered("frenzy_keep_load");
            return true;
        }

        public void AcceptRevive()
        {
            if (!DeathPrompt) return;
            DeathPrompt = false;
            bool keepLoad = KeepLoadOffer;
            KeepLoadOffer = false;
            if (!keepLoad) reviveUsed = true;
            // The pause carries straight on into the ad. An ad that fails or is closed
            // early counts as declining.
            Show(onRevive, keepLoad ? "frenzy_keep_load" : "revive", onDecline, true);
        }

        public void DeclineRevive()
        {
            if (!DeathPrompt) return;
            DeathPrompt = false;
            Time.timeScale = timeScaleBefore;
            if (!Skipped) Telemetry.AdSkipped(KeepLoadOffer ? "frenzy_keep_load" : "revive", "declined");
            KeepLoadOffer = false;
            if (onDecline != null) onDecline();
        }

        public float ReviveShield => ReviveInvulnerability;

        /// <summary>Any other offer: shows an ad, then runs the reward.</summary>
        public void Watch(System.Action then, string placement)
        {
            Show(then, placement);
        }

        /// <summary>
        /// Pauses the game, shows a rewarded ad and then runs <paramref name="then"/> if the
        /// reward was earned, or <paramref name="otherwise"/> if not. With the Ad-Free Pass it
        /// pays at once. <paramref name="paused"/> says the game is paused already.
        /// </summary>
        void Show(System.Action then, string where, System.Action otherwise = null, bool paused = false)
        {
            if (Modal) return;
            if (!paused) timeScaleBefore = Time.timeScale;
            reward = then;
            fallback = otherwise;
            placement = where;
            realAd = !Skipped;

            if (Skipped)
            {
                Finish(true);
                return;
            }

            Time.timeScale = 0f;
            Playing = true;
            editorAd = Application.isEditor;
            if (editorAd) adEnds = Time.unscaledTime + PlaceholderAdSeconds;
            else if (!AdNetwork.Show(Finish))
            {
                loadFailed = true;
                Finish(false);
            }
        }
    }
}
