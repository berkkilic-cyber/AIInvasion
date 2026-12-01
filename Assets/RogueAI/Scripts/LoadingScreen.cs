using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// Covers the screen while the building is put together: the app picture, the name
    /// and a bar that fills as each part is built. Fades away once the game is ready.
    /// </summary>
    public class LoadingScreen : MonoBehaviour
    {
        const float FadeTime = 0.35f;
        const float MinShown = 1f; // a fast device still shows it long enough to read, not as a flicker

        // The app icon's own backdrop, so the picture has no visible edge.
        static readonly Color Backdrop = new Color(0.102f, 0.129f, 0.314f);
        static readonly Color BarBack = new Color(0.05f, 0.06f, 0.16f);
        static readonly Color BarFill = new Color(0.1f, 0.85f, 0.9f);
        static readonly Color TextColor = new Color(0.97f, 0.97f, 1f);

        /// <summary>How much is built, 0 to 1.</summary>
        public float Progress;

        Texture logo;
        Material logoMaterial;
        GUIStyle title, note;
        float shown;          // the bar eases towards Progress
        float fadeStart = -1f;
        float born;
        bool finishing;

        void Awake()
        {
            born = Time.unscaledTime;
            Sprite sprite = Resources.Load<Sprite>("Loading/Logo");
            logo = sprite != null ? sprite.texture : Resources.Load<Texture>("Loading/Logo");

            // IMGUI washes a texture out in a linear-colour project, so the picture has its own shader.
            Shader shader = Resources.Load<Shader>("Shaders/HudPicture");
            if (shader != null) logoMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }

        void OnDestroy()
        {
            if (logoMaterial != null) Destroy(logoMaterial);
        }

        /// <summary>Fills the bar, then fades the screen out and removes it.</summary>
        public void Finish()
        {
            Progress = 1f;
            finishing = true;
        }

        void Update()
        {
            shown = Mathf.MoveTowards(shown, Progress, Time.unscaledDeltaTime * 2.5f);
            // The fade waits for the bar to reach the end.
            if (finishing && fadeStart < 0f && shown >= 1f && Time.unscaledTime - born >= MinShown) fadeStart = Time.unscaledTime;
            if (fadeStart >= 0f && Time.unscaledTime - fadeStart >= FadeTime) Destroy(this);
        }

        void OnGUI()
        {
            GUI.depth = -100; // over everything
            EnsureStyles();

            float alpha = fadeStart < 0f ? 1f : 1f - Mathf.Clamp01((Time.unscaledTime - fadeStart) / FadeTime);
            float w = Screen.width, h = Screen.height;
            float unit = Mathf.Min(w, h);

            Draw(new Rect(0f, 0f, w, h), Backdrop, alpha);

            float size = unit * 0.62f;
            Rect picture = new Rect((w - size) * 0.5f, h * 0.44f - size * 0.62f, size, size);
            if (logo != null && logoMaterial != null)
            {
                if (Event.current.type == EventType.Repaint)
                {
                    logoMaterial.SetColor("_Color", new Color(1f, 1f, 1f, alpha));
                    Graphics.DrawTexture(picture, logo, logoMaterial);
                }
            }
            else if (logo != null)
            {
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.DrawTexture(picture, logo, ScaleMode.ScaleToFit, true);
            }

            title.fontSize = Mathf.RoundToInt(unit * 0.13f);
            note.fontSize = Mathf.RoundToInt(unit * 0.04f);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            Rect name = new Rect(0f, picture.yMax + unit * 0.01f, w, unit * 0.16f);
            GUI.Label(name, "ROBOVORE", title);

            float barWidth = unit * 0.6f, barHeight = Mathf.Max(6f, unit * 0.022f);
            Rect bar = new Rect((w - barWidth) * 0.5f, name.yMax + unit * 0.05f, barWidth, barHeight);
            Draw(bar, BarBack, alpha);
            Draw(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(shown), bar.height), BarFill, alpha);

            GUI.color = new Color(1f, 1f, 1f, alpha * 0.75f);
            GUI.Label(new Rect(0f, bar.yMax + unit * 0.015f, w, unit * 0.07f), "LOADING", note);
            GUI.color = Color.white;
        }

        static void Draw(Rect r, Color color, float alpha)
        {
            // IMGUI brightens tints in a linear-colour project; converting first shows the colour as written.
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) color = color.linear;
            color.a = alpha;
            GUI.color = color;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void EnsureStyles()
        {
            if (title != null) return;
            Font font = Resources.Load<Font>("Fonts/LilitaOne-Regular");
            title = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
            if (font != null) title.font = font;
            else title.fontStyle = FontStyle.Bold;
            title.normal.textColor = TextColor;
            note = new GUIStyle(title);
        }
    }
}
