using System;
using GoogleMobileAds.Api;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// The connection to Google AdMob: one rewarded ad kept loaded and shown on request.
    /// What an ad pays, and when one is offered, is decided in Ads.
    ///
    /// Only the App Store build asks for real ads. Development and TestFlight builds use
    /// Google's sample unit, because tapping your own live ads can get the AdMob account
    /// suspended.
    /// </summary>
    public static class AdNetwork
    {
#if UNITY_ANDROID
        /// <summary>
        /// AdMob: the Android app's rewarded unit. Empty until that app exists in AdMob; the
        /// store build refuses to start without it (see AndroidBuild). Its app ID goes in
        /// Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.
        /// </summary>
        public const string StoreUnit = "";
        const string TestUnit = "ca-app-pub-3940256099942544/5224354917";  // Google's sample rewarded unit for Android
#else
        public const string StoreUnit = "ca-app-pub-2761229802602660/5329057027"; // AdMob: Robovore (iOS) > Rewarded
        const string TestUnit = "ca-app-pub-3940256099942544/1712485313";  // Google's sample rewarded unit for iOS
#endif
        /// <summary>How long to wait after each failed load in a row; the last one repeats.</summary>
        static readonly float[] RetryAfter = { 5f, 15f, 30f, 60f };
        /// <summary>After an ad closes, how long to wait for a reward that arrives late.</summary>
        const float RewardGrace = 0.6f;

        static bool started, initialised, loading;
        static float retryAt;
        static int failures;
        static RewardedAd ad;

        /// <summary>AdMob's code for the last load or show that failed.</summary>
        public static int LastErrorCode { get; private set; }

        static Action<bool> onDone;
        static bool earned, closed;
        static float closedAt;

        /// <summary>True when an ad is loaded and can be shown this instant.</summary>
        public static bool Ready => ad != null && ad.CanShowAd();

        /// <summary>
        /// Called once the player has answered the launch questions and ads are allowed. The
        /// first ad starts loading here, so one is ready before the first offer.
        /// </summary>
        public static void Start()
        {
            if (started || Application.isEditor) return;
            started = true;
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            MobileAds.Initialize(status =>
            {
                initialised = true;
                Load();
            });
        }

        static void Load()
        {
            if (!initialised || loading || ad != null) return;
            loading = true;
            RewardedAd.Load(Privacy.StoreBuild ? StoreUnit : TestUnit, new AdRequest(), (loaded, error) =>
            {
                loading = false;
                if (error != null || loaded == null)
                {
                    LastErrorCode = error != null ? error.GetCode() : -1;
                    retryAt = Time.unscaledTime + RetryAfter[Mathf.Min(failures, RetryAfter.Length - 1)];
                    // The first failure of a run is reported; the retries that follow it are not.
                    if (failures == 0) Telemetry.AdLoadFailed("preload", LastErrorCode);
                    failures++;
                    return;
                }
                failures = 0;
                ad = loaded;
            });
        }

        /// <summary>
        /// Shows the loaded ad. <paramref name="done"/> runs once, after the ad has closed,
        /// with true if the player watched enough to earn the reward. Returns false, and
        /// does nothing, when no ad is ready.
        /// </summary>
        public static bool Show(Action<bool> done)
        {
            if (!Ready || onDone != null) return false;

            RewardedAd showing = ad;
            ad = null;
            onDone = done;
            earned = closed = false;

            showing.OnAdFullScreenContentClosed += () => { Close(showing); };
            showing.OnAdFullScreenContentFailed += error =>
            {
                if (error != null) LastErrorCode = error.GetCode();
                Close(showing);
            };
            showing.Show(reward => { earned = true; });
            Load(); // the next one starts loading at once, so it is ready when this one closes
            return true;
        }

        static void Close(RewardedAd shown)
        {
            if (closed) return;
            closed = true;
            closedAt = Time.unscaledTime;
            shown.Destroy();
        }

        /// <summary>Called every frame by Ads: finishes a shown ad and keeps the next one loading.</summary>
        public static void Tick()
        {
            if (onDone != null && closed && (earned || Time.unscaledTime - closedAt >= RewardGrace))
            {
                Action<bool> done = onDone;
                onDone = null;
                done(earned);
            }

            if (initialised && ad == null && !loading && Time.unscaledTime >= retryAt) Load();
        }
    }
}
