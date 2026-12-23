using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace RogueAI
{
    /// <summary>
    /// Short taps from the phone's haptic engine on the moments that matter: iPhone (see
    /// Plugins/iOS/RobovoreHaptics.mm) and Android (the system's own click effects from
    /// Android 10, a very short buzz before that). Silent everywhere else.
    /// </summary>
    public static class Haptics
    {
        const string OffKey = "rogueai.haptics.off";
        const float MinGap = 0.06f;

        static bool loaded, off;
        static float last = -10f;

        public static bool Enabled
        {
            get
            {
                if (!loaded) { off = PlayerPrefs.GetInt(OffKey, 0) == 1; loaded = true; }
                return !off;
            }
            set
            {
                off = !value;
                loaded = true;
                PlayerPrefs.SetInt(OffKey, off ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static void Light() { Fire(0); }
        public static void Medium() { Fire(1); }
        public static void Heavy() { Fire(2); }
        /// <summary>The double tap iOS uses for "that worked".</summary>
        public static void Success() { Fire(3); }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        static extern void RobovoreHaptic(int style);
#elif UNITY_ANDROID && !UNITY_EDITOR
        // By style: light, medium, heavy, success.
        static readonly int[] Effects = { 2, 0, 5, 1 };            // VibrationEffect: TICK, CLICK, HEAVY_CLICK, DOUBLE_CLICK
        static readonly long[] Milliseconds = { 8, 14, 24, 30 };   // before Android 10
        static AndroidJavaObject vibrator;
        static AndroidJavaClass effectClass;
        static int api;
        static bool vibratorFailed;

        static void Vibrate(int style)
        {
            if (vibratorFailed) return;
            try
            {
                if (vibrator == null)
                {
                    using (var version = new AndroidJavaClass("android.os.Build$VERSION")) api = version.GetStatic<int>("SDK_INT");
                    using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                        vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    if (vibrator == null || !vibrator.Call<bool>("hasVibrator"))
                    {
                        vibratorFailed = true;
                        return;
                    }
                    if (api >= 26) effectClass = new AndroidJavaClass("android.os.VibrationEffect");
                }
                if (api < 26)
                {
                    vibrator.Call("vibrate", Milliseconds[style]);
                    return;
                }
                using (AndroidJavaObject effect = api >= 29
                    ? effectClass.CallStatic<AndroidJavaObject>("createPredefined", Effects[style])
                    : effectClass.CallStatic<AndroidJavaObject>("createOneShot", Milliseconds[style], -1)) // -1: the phone's default strength
                    vibrator.Call("vibrate", effect);
            }
            catch (System.Exception e)
            {
                vibratorFailed = true; // never let a buzz get in the way of the game
                Debug.LogWarning("Haptics off: " + e.Message);
            }
        }
#endif

        static void Fire(int style)
        {
            if (!Enabled || Time.unscaledTime - last < MinGap) return;
            last = Time.unscaledTime;
#if UNITY_IOS && !UNITY_EDITOR
            RobovoreHaptic(style);
#elif UNITY_ANDROID && !UNITY_EDITOR
            Vibrate(style);
#endif
        }
    }
}
