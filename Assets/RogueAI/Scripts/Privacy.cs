using System;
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
    /// Nothing here runs in the editor: there ads are a short stand-in and analytics is off.
    /// The consent form itself is set up in the AdMob dashboard (Privacy and messaging).
    /// </summary>
    public static class Privacy
    {
        const string RegionKey = "rogueai.consent.region"; // 1 = the consent form applies here

        /// <summary>True once the launch questions are over, whatever the answers were.</summary>
        public static bool Done { get; private set; }

        /// <summary>
        /// True in the build that players get from the App Store. False in the editor, in
        /// development builds and in TestFlight, which must only ever show Google's test ads.
        /// </summary>
        public static bool StoreBuild
        {
            get
            {
                if (Application.isEditor || Debug.isDebugBuild) return false;
#if UNITY_IOS && !UNITY_EDITOR
                return RobovoreIsSandbox() == 0;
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
            RequestTracking(UpdateConsent);
        }

        static void UpdateConsent()
        {
            try
            {
                ConsentInformation.Update(new ConsentRequestParameters(), updateError =>
                {
                    if (updateError != null)
                    {
                        Debug.LogWarning("Consent check failed: " + updateError.Message);
                        Finish();
                        return;
                    }
                    ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                    {
                        if (formError != null) Debug.LogWarning("Consent form failed: " + formError.Message);
                        Finish();
                    });
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning("Consent step failed: " + e.Message);
                Finish();
            }
        }

        static void Finish()
        {
            Done = true;
            bool canRequestAds = false;
            try { canRequestAds = ConsentInformation.CanRequestAds(); }
            catch (Exception e) { Debug.LogWarning("Consent state unreadable: " + e.Message); }

            if (canRequestAds) AdNetwork.Start();
            Telemetry.SetAllowed(AnalyticsAllowed());
        }

        /// <summary>
        /// Where the consent form applies, analytics needs the player's yes to storing
        /// information on the device and to improving the product (purposes 1 and 10 of
        /// the form). Elsewhere it is allowed, and the Settings switch still turns it off.
        /// </summary>
        static bool AnalyticsAllowed()
        {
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

            if (region < 0) return false; // never found out (first launch offline): stay quiet
            if (region == 0) return true;

            string purposes = DefaultsString("IABTCF_PurposeConsents");
            return purposes.Length >= 10 && purposes[0] == '1' && purposes[9] == '1';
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
            ConsentForm.ShowPrivacyOptionsForm(formError =>
            {
                if (formError != null) Debug.LogWarning("Privacy options failed: " + formError.Message);
                Finish();
            });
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

        static Action afterTracking;

        [AOT.MonoPInvokeCallback(typeof(TrackingCallback))]
        static void OnTracking(int status)
        {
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
#else
            return PlayerPrefs.GetString(key, "");
#endif
        }
    }
}
