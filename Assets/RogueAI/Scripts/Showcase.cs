#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// Footage mode, for recording clips: the camera closer and lower so the robot fills
    /// more of the frame, and the screen HUD hidden. Only exists in the editor and in
    /// development builds; a release build has none of it.
    /// </summary>
    public static class Showcase
    {
        /// <summary>Camera closer and lower.</summary>
        public static bool Camera;
        /// <summary>Hide the screen HUD (bars, buttons, panels). Numbers over things in the world stay.</summary>
        public static bool HideHud;
        /// <summary>Hide the numbers over things in the world too.</summary>
        public static bool HideWorldLabels;

        /// <summary>Distance from the robot, as a share of the game camera's distance.</summary>
        public static float Closer = 0.5f;
        /// <summary>Degrees the camera looks down (the game camera looks down about 55).</summary>
        public static float Pitch = 40f;
        /// <summary>How far above the middle of the screen the robot sits, as a share of half the screen height (negative: below).</summary>
        public static float Lift = 0.05f;
        /// <summary>The same, while the robot is parked on the dock.</summary>
        public static float DockLift = -0.2f;

        public static bool On
        {
            get { return Camera && HideHud; }
            set { Camera = HideHud = value; }
        }
    }
}
#endif
