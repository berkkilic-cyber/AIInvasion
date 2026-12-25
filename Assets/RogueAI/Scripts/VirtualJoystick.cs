using UnityEngine;

namespace RogueAI
{
    /// <summary>Floating joystick: touch anywhere, drag to steer. WASD also works.</summary>
    public class VirtualJoystick : MonoBehaviour
    {
        public static Vector2 Direction { get; private set; }

        bool active;
        bool wasDown;
        Vector2 origin;
        Vector2 current;
        Texture2D circle;

        static float Radius => Screen.height * 0.09f;

        void Awake()
        {
            circle = MakeCircle(64);
        }

        void Update()
        {
            bool down = InputBridge.PointerDown(out Vector2 pos) && !StoryScenes.Playing; // a tap that skips a scene must not steer (1.3)

            if (down && !wasDown)
            {
                active = !Hud.IsOverUI(pos);
                origin = pos;
            }
            if (!down) active = false;
            wasDown = down;

            Vector2 dir = Vector2.zero;
            if (active)
            {
                current = pos;
                dir = Vector2.ClampMagnitude((pos - origin) / Radius, 1f);
                if (dir.magnitude < 0.15f) dir = Vector2.zero;
            }

            Vector2 keys = InputBridge.KeyboardAxis();
            if (keys.sqrMagnitude > 0.01f) dir = keys.normalized;

            Direction = dir;
        }

        void OnDisable()
        {
            Direction = Vector2.zero;
        }

        void OnGUI()
        {
            if (!active || circle == null || StoryScenes.Playing) return;
            GUI.depth = -10; // over the HUD: the stick can start on the upgrade panel

            float r = Radius;
            Vector2 knob = origin + Vector2.ClampMagnitude(current - origin, r);

            GUI.color = new Color(1f, 1f, 1f, 0.2f);
            GUI.DrawTexture(new Rect(origin.x - r, Screen.height - origin.y - r, r * 2f, r * 2f), circle);

            float k = r * 0.45f;
            GUI.color = new Color(1f, 1f, 1f, 0.55f);
            GUI.DrawTexture(new Rect(knob.x - k, Screen.height - knob.y - k, k * 2f, k * 2f), circle);
            GUI.color = Color.white;
        }

        static Texture2D MakeCircle(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half));
                    float a = Mathf.Clamp01(half - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
