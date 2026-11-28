using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// Prototype HUD drawn with IMGUI so the scene needs no Canvas setup.
    /// Swap for a proper UI (uGUI / UI Toolkit) once the loop is fun.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        public static Hud Instance { get; private set; }

        const float RefHeight = 720f;
        const float PanelHeight = 310f;

        static readonly string[] StatLabels = { "Capacity", "Range", "Speed", "Damage" };

        GUIStyle label, big, centered, button, box;
        Rect panelRect;
        Rect resetRect;
        string logLine;
        float logUntil;

        static float Scale => Screen.height / RefHeight;
        static float VirtualWidth => Screen.width / Scale;

        void Awake()
        {
            Instance = this;
        }

        /// <summary>Shows a short system-log line, the game's storytelling voice.</summary>
        public static void Log(string line)
        {
            if (Instance == null) return;
            Instance.logLine = line;
            Instance.logUntil = Time.time + 5f;
        }

        /// <summary>True if a screen position is on a button or panel, so the joystick ignores it.</summary>
        public static bool IsOverUI(Vector2 screenPos)
        {
            if (Instance == null) return false;
            Vector2 p = new Vector2(screenPos.x / Scale, (Screen.height - screenPos.y) / Scale);
            if (Instance.resetRect.Contains(p)) return true;
            return HomeDock.PlayerInRange && Instance.panelRect.Contains(p);
        }

        void OnGUI()
        {
            PlayerStats stats = PlayerStats.Instance;
            Wallet wallet = Wallet.Instance;
            Collector collector = Collector.Instance;
            if (stats == null || wallet == null || collector == null) return;

            EnsureStyles();
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1f));
            float w = VirtualWidth;

            GUI.Label(new Rect(20f, 14f, 500f, 40f), "SCRAP  " + wallet.Scrap, big);

            bool full = collector.Carried >= stats.Capacity;
            GUI.color = full ? new Color(1f, 0.45f, 0.35f) : Color.white;
            GUI.Label(new Rect(20f, 54f, 600f, 30f),
                "Load " + collector.Carried + " / " + stats.Capacity + (full ? "   FULL - return to dock" : ""), label);
            GUI.color = Color.white;

            int toNext = stats.UpgradesToNextForm;
            GUI.Label(new Rect(20f, 84f, 600f, 30f),
                stats.FormName + (toNext > 0 ? "   (next form in " + toNext + " upgrades)" : "   (final prototype form)"), label);

            PlayerHealth health = PlayerHealth.Instance;
            if (health != null)
            {
                float frac = Mathf.Clamp01(health.Current / health.Max);
                Rect bar = new Rect(20f, 124f, 240f, 18f);
                GUI.color = new Color(0f, 0f, 0f, 0.55f);
                GUI.DrawTexture(bar, Texture2D.whiteTexture);
                GUI.color = Color.Lerp(new Color(1f, 0.25f, 0.2f), new Color(0.3f, 0.9f, 0.4f), frac);
                GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * frac, bar.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(272f, 116f, 300f, 30f),
                    "HP " + Mathf.CeilToInt(Mathf.Max(0f, health.Current)) + " / " + health.Max, label);
            }

            resetRect = new Rect(w - 130f, 14f, 110f, 40f);
            if (GUI.Button(resetRect, "Reset", button))
            {
                stats.ResetAll();
                wallet.ResetAll();
            }

            if (Time.time < logUntil && !string.IsNullOrEmpty(logLine))
                GUI.Label(new Rect(0f, 162f, w, 34f), "> " + logLine, centered);

            if (HomeDock.PlayerInRange) DrawUpgradePanel(stats, wallet, w);
        }

        void DrawUpgradePanel(PlayerStats stats, Wallet wallet, float w)
        {
            float pw = Mathf.Min(w - 40f, 640f);
            panelRect = new Rect((w - pw) * 0.5f, RefHeight - PanelHeight - 20f, pw, PanelHeight);

            GUI.Box(panelRect, "UPGRADE DOCK", box);

            float rowH = 58f;
            float y = panelRect.y + 48f;
            for (int i = 0; i < PlayerStats.StatCount; i++)
            {
                StatType type = (StatType)i;
                bool maxed = stats.IsMaxed(type);
                int cost = stats.Cost(type);

                GUI.Label(new Rect(panelRect.x + 20f, y + 12f, pw * 0.55f, 34f),
                    StatLabels[i] + "   Lv " + stats.Level(type) + "   " + ValueText(stats, type), label);

                GUI.enabled = !maxed && wallet.Scrap >= cost;
                Rect buttonRect = new Rect(panelRect.xMax - 200f, y + 4f, 180f, rowH - 10f);
                if (GUI.Button(buttonRect, maxed ? "MAX" : cost + " scrap", button))
                    stats.TryUpgrade(type);
                GUI.enabled = true;

                y += rowH;
            }
        }

        static string ValueText(PlayerStats stats, StatType type)
        {
            switch (type)
            {
                case StatType.Capacity: return "(" + stats.Capacity + ")";
                case StatType.Range: return "(" + stats.Range.ToString("0.0") + " m)";
                case StatType.Damage: return "(" + stats.Damage + " per hit)";
                default: return "(" + stats.Speed.ToString("0.0") + " m/s)";
            }
        }

        void EnsureStyles()
        {
            if (label != null) return;

            label = new GUIStyle(GUI.skin.label) { fontSize = 22 };
            label.normal.textColor = Color.white;

            big = new GUIStyle(label) { fontSize = 30, fontStyle = FontStyle.Bold };

            centered = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
            centered.normal.textColor = new Color(0.4f, 1f, 0.6f);

            button = new GUIStyle(GUI.skin.button) { fontSize = 22 };

            box = new GUIStyle(GUI.skin.box) { fontSize = 22, fontStyle = FontStyle.Bold };
            box.normal.textColor = Color.white;
        }
    }
}
