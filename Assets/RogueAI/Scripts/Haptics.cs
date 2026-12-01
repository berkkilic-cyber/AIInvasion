using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace RogueAI
{
    /// <summary>
    /// Short taps from the phone's haptic engine on the moments that matter. iPhone only
    /// for now (see Plugins/iOS/RobovoreHaptics.mm); silent everywhere else.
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
#endif

        static void Fire(int style)
        {
            if (!Enabled || Time.unscaledTime - last < MinGap) return;
            last = Time.unscaledTime;
#if UNITY_IOS && !UNITY_EDITOR
            RobovoreHaptic(style);
#endif
        }
    }
}
