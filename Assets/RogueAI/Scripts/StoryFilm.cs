using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// One story scene (1.3). A scene builds its set once, then is asked to show any moment of
    /// itself: everything is placed from the time alone, so a slow phone drops frames, not steps.
    /// Lines and sounds are listed up front and played by StoryScenes.
    /// </summary>
    public abstract class StoryFilm
    {
        public const string Me = "me", Overseer = "overseer", Guardian = "guardian";

        public struct Line
        {
            public float from, to;
            /// <summary>Who says it (scene.who.* in Strings), or empty for a plain caption.</summary>
            public string who, text;
        }

        public struct Cue
        {
            public float at, pitch;
            public Sfx.Id sound;
        }

        public readonly List<Line> Lines = new List<Line>();
        public readonly List<Cue> Cues = new List<Cue>();
        protected StoryStage S;

        /// <summary>How long it is as written. The length it plays at is in balance.json.</summary>
        public abstract float Written { get; }

        public void Start(StoryStage stage)
        {
            S = stage;
            Build();
            Cues.Sort((a, b) => a.at.CompareTo(b.at));
        }

        protected abstract void Build();
        public abstract void Play(float t);
        /// <summary>What it draws over the picture besides lines, bars and skip.</summary>
        public virtual void Draw(StoryOverlay o, float t) { }
        /// <summary>The black bars, 0 gone to 1 in place.</summary>
        public virtual float Bars(float t) => 1f;
        /// <summary>How black the screen is, 0 to 1.</summary>
        public virtual float Black(float t) => Mathf.Max(1f - t / 0.25f, 1f - (Written - t) / 0.25f);
        /// <summary>How much music is left under it, or below 0 for the usual level.</summary>
        public virtual float Music(float t) => -1f;
        /// <summary>The empty building's hum, 0 to 1.</summary>
        public virtual float Hum(float t) => 0f;

        protected void Say(float from, float to, string who, string key) => Lines.Add(new Line { from = from, to = to, who = who, text = Strings.Get(key) });
        protected void Sound(float at, Sfx.Id sound, float pitch = 1f) => Cues.Add(new Cue { at = at, sound = sound, pitch = pitch });

        // ---------- Time ----------

        /// <summary>0 before <paramref name="a"/>, 1 after <paramref name="b"/>, in a straight line between.</summary>
        protected static float Seg(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        /// <summary>The same, easing in and out.</summary>
        protected static float Ease(float t, float a, float b)
        {
            float k = Seg(t, a, b);
            return k * k * (3f - 2f * k);
        }
        /// <summary>A quick bump round one moment.</summary>
        protected static float Bump(float t, float at, float width) => Mathf.Exp(-Mathf.Pow((t - at) / width, 2f));
        protected static float Mix(float a, float b, float k) => Mathf.LerpUnclamped(a, b, k);
        /// <summary>A number from 0 to 1 that is always the same for the same n: scatter without randomness.</summary>
        protected static float Scatter(int n, int salt = 1)
        {
            float v = Mathf.Sin(n * 12.9898f + salt * 78.233f) * 43758.5453f;
            return v - Mathf.Floor(v);
        }
    }

    /// <summary>Everything drawn flat over a scene: lines, bars, name cards. IMGUI, like the HUD.</summary>
    public sealed class StoryOverlay
    {
        static readonly Color Ink = new Color(0.027f, 0.031f, 0.047f);
        public static readonly Color Yellow = new Color(1f, 0.84f, 0.04f), Mine = new Color(0.56f, 0.94f, 1f), Theirs = new Color(1f, 0.42f, 0.3f);

        GUIStyle style;

        /// <summary>Screen size in points, and one unit of a 720-wide phone.</summary>
        public float W, H, U;

        public void Begin()
        {
            W = Screen.width;
            H = Screen.height;
            U = Mathf.Min(W / 720f, H / 1280f);
            if (style != null) return;
            style = new GUIStyle(GUI.skin.label) { wordWrap = false, clipping = TextClipping.Overflow, padding = new RectOffset(), margin = new RectOffset() };
            Font font = Resources.Load<Font>("Fonts/LilitaOne-Regular");
            if (font != null) style.font = font;
        }

        public void Fill(Rect r, Color color, float alpha)
        {
            if (alpha <= 0f) return;
            // IMGUI brightens tints in a linear-colour project; converting first shows the colour as written.
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) color = color.linear;
            color.a = alpha;
            GUI.color = color;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        public float Width(string text, float size)
        {
            style.fontSize = Mathf.Max(1, Mathf.RoundToInt(size));
            return style.CalcSize(new GUIContent(text)).x;
        }

        /// <summary>One line of letters with a dark edge. <paramref name="x"/> is the middle, the left or the right, by <paramref name="anchor"/>.</summary>
        public void Text(string text, float x, float y, float size, Color color, float alpha = 1f, TextAnchor anchor = TextAnchor.MiddleCenter, float edge = 0.1f)
        {
            if (alpha <= 0f) return;
            style.fontSize = Mathf.Max(1, Mathf.RoundToInt(size));
            style.alignment = anchor;
            float w = W * 2f;
            float left = anchor == TextAnchor.MiddleLeft ? x : anchor == TextAnchor.MiddleRight ? x - w : x - w * 0.5f;
            var r = new Rect(left, y - size, w, size * 2f);
            if (edge > 0f)
            {
                style.normal.textColor = Ink;
                GUI.color = new Color(1f, 1f, 1f, alpha);
                float d = size * edge;
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.PI / 6f;
                    GUI.Label(new Rect(r.x + Mathf.Cos(a) * d, r.y + Mathf.Sin(a) * d, r.width, r.height), text, style);
                }
            }
            style.normal.textColor = color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.Label(r, text, style);
            GUI.color = Color.white;
        }

        /// <summary>A spoken line near the bottom, broken into rows of about the same length, with the speaker's name over it.</summary>
        public void Spoken(string who, string text, float alpha)
        {
            bool mine = who == StoryFilm.Me, plain = string.IsNullOrEmpty(who);
            float size = 46f * U, limit = Mathf.Min(W * 0.88f, 660f * U);
            List<string> rows = Rows(text, size, limit);
            if (rows.Count > 1) rows = Rows(text, size, Mathf.Min(limit, Width(text, size) / rows.Count * 1.22f));
            float y = H * 0.86f - (rows.Count - 1) * 27f * U;
            if (!mine && !plain) Text(Strings.Get("scene.who." + who), W * 0.5f, y - 50f * U, 27f * U, Theirs, alpha);
            foreach (string row in rows)
            {
                Text(row, W * 0.5f, y, size, mine ? Mine : Color.white, alpha);
                y += 54f * U;
            }
        }

        List<string> Rows(string text, float size, float limit)
        {
            var rows = new List<string>();
            string row = "";
            foreach (string word in text.Split(' '))
            {
                string longer = row.Length == 0 ? word : row + " " + word;
                if (row.Length > 0 && Width(longer, size) > limit)
                {
                    rows.Add(row);
                    row = word;
                }
                else row = longer;
            }
            rows.Add(row);
            return rows;
        }

        public void Bars(float k)
        {
            if (k <= 0f) return;
            Fill(new Rect(0f, 0f, W, Mathf.Max(H * 0.07f, H - Screen.safeArea.yMax) * k), Color.black, 1f);
            Fill(new Rect(0f, H - H * 0.045f * k, W, H * 0.05f), Color.black, 1f);
        }

        /// <summary>A name card that slides in from the left: the name big, one line under it. <paramref name="k"/> 0 off screen, 1 in place.</summary>
        public void Card(string name, string line, float k)
        {
            if (k <= 0f) return;
            Matrix4x4 before = GUI.matrix;
            float top = H * 0.78f, x = -W * (1f - k);
            GUIUtility.RotateAroundPivot(-3f, new Vector2(0f, top));
            Fill(new Rect(x - W * 0.2f, top, W * 1.4f, 190f * U), new Color(0.03f, 0.035f, 0.055f), 0.9f);
            Fill(new Rect(x - W * 0.2f, top, W * 1.4f, 9f * U), Yellow, 1f);
            float size = 104f * U, room = Mathf.Min(W, 720f * U) * 0.88f;
            size = Mathf.Min(size, size * room / Mathf.Max(1f, Width(name, size)));
            Text(name, x + 40f * U, top + 66f * U, size, Yellow, 1f, TextAnchor.MiddleLeft, 0.05f);
            float small = 36f * U;
            small = Mathf.Min(small, small * room / Mathf.Max(1f, Width(line, small)));
            Text(line, x + 42f * U, top + 146f * U, small, Color.white, 1f, TextAnchor.MiddleLeft, 0f);
            GUI.matrix = before;
        }
    }
}
