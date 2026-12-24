using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RogueAI.EditorTools
{
    /// <summary>
    /// The four Android builds, from the menu or from the command line (-executeMethod).
    ///
    ///   Test APK:     to send to someone directly. Google's test ads, free test purchases and
    ///                 the development analytics. Installs on any phone.
    ///   Ad check APK: the test APK, but asking for our own ad unit, to see that it is set up
    ///                 right. It registers the phone as an AdMob test device. For the owner's
    ///                 phones only; do not send it to anyone.
    ///   Play test bundle: for Google Play's test tracks. Test ads and development analytics, but
    ///                 Google's own purchases (free for licence testers). Needs the upload key.
    ///   Store bundle: real ads and production analytics, signed with the upload key. It stops
    ///                 with a message while an ad ID or the key is missing.
    ///
    /// None of them uploads anything. A build made any other way counts as a test build.
    /// </summary>
    public static class AndroidBuild
    {
        const string Folder = "Builds/Android";
        const string StoreDefine = "ROBOVORE_STORE";
        const string AdCheckDefine = "ROBOVORE_AD_CHECK";
        const string FreeShopDefine = "ROBOVORE_FREE_SHOP";
        const string GoogleSample = "ca-app-pub-3940256099942544"; // Google's sample account: test ads only

        const string NoKey = "no upload key is chosen (Player Settings > Publishing Settings).";

        [MenuItem("Robovore/Android/Test APK")]
        public static void TestApk()
        {
            Build("test", false, FreeShopDefine);
        }

        [MenuItem("Robovore/Android/Ad check APK")]
        public static void AdCheckApk()
        {
            string missing = Missing(AndroidAppId(), AndroidStoreUnit(), true);
            if (missing != null) throw new BuildFailedException("Ad check APK not built: " + missing);
            Build("adcheck-own-phones-only", false, FreeShopDefine, AdCheckDefine);
        }

        [MenuItem("Robovore/Android/Play test bundle")]
        public static void PlayTestBundle()
        {
            if (!PlayerSettings.Android.useCustomKeystore) throw new BuildFailedException("Play test bundle not built: " + NoKey);
            Build("playtest", true);
        }

        [MenuItem("Robovore/Android/Store bundle")]
        public static void StoreBundle()
        {
            string missing = Missing(AndroidAppId(), AndroidStoreUnit(), PlayerSettings.Android.useCustomKeystore);
            if (missing != null) throw new BuildFailedException("Store bundle not built: " + missing);
            Build("store", true, StoreDefine);
        }

        /// <summary>What a store build still lacks, or null when it may go ahead.</summary>
        public static string Missing(string appId, string rewardedUnit, bool hasKey)
        {
            if (string.IsNullOrEmpty(appId) || appId.StartsWith(GoogleSample)) return "the AdMob Android app ID is not set (GoogleMobileAdsSettings).";
            if (string.IsNullOrEmpty(rewardedUnit) || rewardedUnit.StartsWith(GoogleSample)) return "the Android rewarded ad unit is not set (AdNetwork.StoreUnit).";
            if (!hasKey) return NoKey;
            return null;
        }

        static string AndroidAppId()
        {
            Object settings = Resources.Load("GoogleMobileAdsSettings");
            SerializedProperty id = settings != null ? new SerializedObject(settings).FindProperty("adMobAndroidAppId") : null;
            return id != null ? id.stringValue : "";
        }

        /// <summary>The constant is per platform, so it is only the Android one while Android is the active platform.</summary>
        static string AndroidStoreUnit()
        {
#if UNITY_ANDROID
            return AdNetwork.StoreUnit;
#else
            throw new BuildFailedException("Switch the platform to Android first (File > Build Profiles).");
#endif
        }

        static void Build(string kind, bool bundle, params string[] defines)
        {
            Directory.CreateDirectory(Folder);
            var scenes = new List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
                if (scene.enabled) scenes.Add(scene.path);

            string name = "Robovore-" + PlayerSettings.bundleVersion + "-" + PlayerSettings.Android.bundleVersionCode;
            bool bundleBefore = EditorUserBuildSettings.buildAppBundle;
            EditorUserBuildSettings.buildAppBundle = bundle;
            try
            {
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes.ToArray(),
                    locationPathName = Folder + "/" + name + "-" + kind + (bundle ? ".aab" : ".apk"),
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.None,
                    extraScriptingDefines = defines
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException("Android build " + report.summary.result + ", " + report.summary.totalErrors + " errors.");
                Debug.Log("Android build ready: " + report.summary.outputPath);
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = bundleBefore;
            }
        }
    }
}
