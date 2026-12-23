using System;
using System.Threading;
using GoogleMobileAds.Ump.Api;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace RogueAI
{
    /// <summary>
    /// What the player is asked at launch, in this order:
    ///   1. Apple's "allow tracking?" prompt.
    ///   2. Google's consent form, only where the law asks for one (EEA, UK, Switzerland).
    ///   3. Then ads and analytics start, each only as far as the answers allow.
    ///
    /// If Google's check fails it is tried again three times, and at every launch. Until it
    /// has answered once on this install, the device's region setting stands in for it.
    ///
    /// Nothing here runs in the editor: there ads are a short stand-in and analytics is off.
    /// The consent form itself is set up in the AdMob dashboard (Privacy and messaging).
    /// </summary>
    public static class Privacy
    {
        const string RegionKey = "rogueai.consent.region"; // 1 = the consent form applies here

        /// <summary>True once the launch questions are over, whatever the answers were.</summary>
        public static bool Done { get; private set; }

        /// <summary>
        /// True in the build that players get from the store. False in the editor, in
        /// development builds and in TestFlight, which must only ever show Google's test ads.
        ///
        /// An Android app cannot tell a test install from a store install, so there it is
        /// decided when the build is made: only the menu Robovore > Android > Store bundle
        /// sets ROBOVORE_STORE. Any other Android build is a test build.
        /// </summary>
        public static bool StoreBuild
        {
            get
            {
                if (Application.isEditor || Debug.isDebugBuild) return false;
#if UNITY_IOS && !UNITY_EDITOR
                return RobovoreIsSandbox() == 0;
#elif UNITY_ANDROID && !ROBOVORE_STORE
                return false;
#else
                return true;
#endif
            }
        }

        /// <summary>Call once, after the loading screen: the prompts need the app on screen.</summary>
        public static void Begin()
        {
            if (Done) return;
            if (Application.isEditor)
            {
                Done = true;
                return;
            }
            unityThread = SynchronizationContext.Current;
            RequestTracking(UpdateConsent);
        }

        static SynchronizationContext unityThread;

        /// <summary>
        /// Google's consent kit answers on a thread of its own on Android, where Unity's saves,
        /// ads and analytics may not be touched. Every answer is handled on Unity's thread.
        /// </summary>
        static void OnUnityThread(Action then)
        {
            if (unityThread == null || SynchronizationContext.Current == unityThread) then();
            else unityThread.Post(_ => then(), null);
        }

        /// <summary>How often a failed consent check is tried again in one launch, and how far apart.</summary>
        const int Retries = 3;
        const float RetrySeconds = 4f;

        /// <summary>
        /// Regions where Google's consent form applies: the EEA, the UK and Switzerland, with
        /// the EU's outlying territories and the Crown dependencies counted in to be safe.
        /// </summary>
        static readonly System.Collections.Generic.HashSet<string> ConsentRegions = new System.Collections.Generic.HashSet<string>
        {
            "AT", "BE", "BG", "HR", "CY", "CZ", "DK", "EE", "FI", "FR", "DE", "GR", "HU", "IE", "IT", "LV", "LT", "LU",
            "MT", "NL", "PL", "PT", "RO", "SK", "SI", "ES", "SE", "IS", "LI", "NO", "GB", "CH",
            "AX", "GF", "GP", "MQ", "RE", "YT", "MF", "GI", "JE", "GG", "IM"
        };

        static int attempt;

        static void UpdateConsent()
        {
            attempt = 0;
            TryUpdate();
        }

        static void TryUpdate()
        {
            try
            {
                ConsentInformation.Update(new ConsentRequestParameters(), updateError => OnUnityThread(() =>
                {
                    if (updateError != null)
                    {
                        Failed("Consent check failed: " + updateError.Message);
                        return;
                    }
                    ConsentForm.LoadAndShowConsentFormIfRequired(formError => OnUnityThread(() =>
                    {
                        if (formError != null) Debug.LogWarning("Consent form failed: " + formError.Message);
                        Finish();
                    }));
                }));
            }
            catch (Exception e)
            {
                Failed("Consent step failed: " + e.Message);
            }
        }

        /// <summary>
        /// One failed check must never silence the game. Start what can be started with what
        /// is known now, then ask again a few times. The check also runs at every launch.
        /// </summary>
        static async void Failed(string why)
        {
            Debug.LogWarning(why + " (attempt " + (attempt + 1) + " of " + (Retries + 1) + ")");
            Finish();
            if (attempt >= Retries) return;
            attempt++;
            await System.Threading.Tasks.Task.Delay(Mathf.RoundToInt(RetrySeconds * 1000f));
            TryUpdate();
        }

        static void Finish()
        {
            Done = true;
            bool canRequestAds = false;
            try { canRequestAds = ConsentInformation.CanRequestAds(); }
            catch (Exception e) { Debug.LogWarning("Consent state unreadable: " + e.Message); }

            int region = PlayerPrefs.GetInt(RegionKey, -1);
            try
            {
                PrivacyOptionsRequirementStatus status = ConsentInformation.PrivacyOptionsRequirementStatus;
                if (status != PrivacyOptionsRequirementStatus.Unknown)
                {
                    region = status == PrivacyOptionsRequirementStatus.Required ? 1 : 0;
                    PlayerPrefs.SetInt(RegionKey, region);
                    PlayerPrefs.Save();
                }
            }
            catch (Exception e) { Debug.LogWarning("Consent region unreadable: " + e.Message); }

            string path = Decide(region, DeviceRegion(), canRequestAds, DefaultsString("IABTCF_PurposeConsents"),
                out bool ads, out bool analytics);
            if (path != lastPath) Debug.Log("Privacy: " + path + ". Ads " + (ads ? "on" : "off") + ", analytics " + (analytics ? "on" : "off") + ".");
            lastPath = path;

            if (ads) AdNetwork.Start();
            Telemetry.SetAllowed(analytics);
        }

        static string lastPath;

        /// <summary>
        /// What may start, and a line for the log saying why.
        ///
        /// Region is what Google's check said: 1 where the consent form applies, 0 where it
        /// does not, -1 if it has never answered on this install. Only then does the device's
        /// own region setting decide: outside the EEA, the UK and Switzerland both start;
        /// inside (or with no readable region) both wait for the form.
        ///
        /// Where the form applies, analytics needs the player's yes to storing information on
        /// the device and to improving the product (purposes 1 and 10). The Settings switch
        /// still turns analytics off everywhere.
        /// </summary>
        public static string Decide(int region, string deviceRegion, bool canRequestAds, string purposes, out bool ads, out bool analytics)
        {
            if (region == 0)
            {
                ads = true; // Google has said so on this install; a failed check today does not undo it
                analytics = true;
                return "Google says no consent form is needed here";
            }
            if (region == 1)
            {
                ads = canRequestAds;
                analytics = purposes != null && purposes.Length >= 10 && purposes[0] == '1' && purposes[9] == '1';
                return "Google says the consent form applies here, the player's answers decide";
            }

            string code = (deviceRegion ?? "").Trim().ToUpperInvariant();
            if (code.Length == 2 && !ConsentRegions.Contains(code))
            {
                ads = true;
                analytics = true;
                return "Google's consent check has not answered, device region " + code + " is outside the EEA, UK and Switzerland";
            }
            ads = canRequestAds;
            analytics = false;
            return "Google's consent check has not answered, device region " + (code.Length == 2 ? code : "unknown") + " needs consent, waiting";
        }

        // ---------- Settings: "Privacy choices" ----------

        /// <summary>True for players who were shown the consent form and may change their answer.</summary>
        public static bool CanReopen
        {
            get
            {
                if (Application.isEditor || !Done) return false;
                try { return ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required; }
                catch (Exception) { return false; }
            }
        }

        public static void Reopen()
        {
            if (!CanReopen) return;
            ConsentForm.ShowPrivacyOptionsForm(formError => OnUnityThread(() =>
            {
                if (formError != null) Debug.LogWarning("Privacy options failed: " + formError.Message);
                Finish();
            }));
        }

        // ---------- iOS (see Plugins/iOS/RobovoreNative.mm) ----------

#if UNITY_IOS && !UNITY_EDITOR
        delegate void TrackingCallback(int status);

        [DllImport("__Internal")]
        static extern void RobovoreRequestTracking(TrackingCallback callback);

        [DllImport("__Internal")]
        static extern int RobovoreIsSandbox();

        [DllImport("__Internal")]
        static extern string RobovoreDefaultsString(string key);

        [DllImport("__Internal")]
        static extern string RobovoreRegion();

        static Action afterTracking;

        [AOT.MonoPInvokeCallback(typeof(TrackingCallback))]
        static void OnTracking(int status)
        {
            Telemetry.TrackingAnswered(status);
            Action next = afterTracking;
            afterTracking = null;
            if (next != null) next();
        }
#endif

        static void RequestTracking(Action then)
        {
#if UNITY_IOS && !UNITY_EDITOR
            afterTracking = then;
            RobovoreRequestTracking(OnTracking);
#else
            then();
#endif
        }

        static string DefaultsString(string key)
        {
#if UNITY_IOS && !UNITY_EDITOR
            return RobovoreDefaultsString(key) ?? "";
#elif UNITY_ANDROID && !UNITY_EDITOR
            // Google's form saves its answers in the app's default preferences, not in Unity's.
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var prefs = activity.Call<AndroidJavaObject>("getSharedPreferences", activity.Call<string>("getPackageName") + "_preferences", 0))
                    return prefs.Call<string>("getString", key, "") ?? "";
            }
            catch (Exception e)
            {
                Debug.LogWarning("Consent answers unreadable: " + e.Message);
                return "";
            }
#else
            return PlayerPrefs.GetString(key, "");
#endif
        }

        /// <summary>The region set on the device (Settings > General > Language and Region), as two letters.</summary>
        static string DeviceRegion()
        {
#if UNITY_IOS && !UNITY_EDITOR
            try { return RobovoreRegion() ?? ""; }
            catch (Exception) { return ""; }
#elif UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var locale = new AndroidJavaClass("java.util.Locale"))
                using (var current = locale.CallStatic<AndroidJavaObject>("getDefault"))
                    return current.Call<string>("getCountry") ?? "";
            }
            catch (Exception) { return ""; }
#else
            return "";
#endif
        }
    }
}
