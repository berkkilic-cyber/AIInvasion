using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// Prototype HUD drawn with IMGUI so the scene needs no Canvas setup.
    /// Laid out for a phone held upright (and still usable in a wide editor window):
    /// status at the top inside the safe area, the load bar low down near the thumb,
    /// the upgrade panel along the bottom while on the dock.
    /// Swap for a proper UI (uGUI / UI Toolkit) once the loop is fun.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        public static Hud Instance { get; private set; }

        const float PortraitRefWidth = 430f;   // virtual width when the screen is upright
        const float LandscapeRefHeight = 720f; // virtual height when it is wide
        const float RowHeight = 54f;
        const float HitLabelTime = 0.7f;       // how long a target's progress stays up after a hit

        static readonly string[] StatLabels = { "Capacity", "Range", "Speed", "Damage" };
        static readonly Color BarBack = new Color(0f, 0f, 0f, 0.55f);
        static readonly Color LoadColor = new Color(0.3f, 0.85f, 0.45f);
        static readonly Color GoalColor = new Color(1f, 0.85f, 0.3f);

        GUIStyle label, small, big, centered, barText, logText, button, box;
        Rect panelRect;
        Rect resetRect;
        string logLine;
        float logUntil;
        float shownScrap = -1f;

        static bool Portrait => Screen.height > Screen.width;
        static float Scale => Portrait ? Screen.width / PortraitRefWidth : Screen.height / LandscapeRefHeight;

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
            if (shownScrap < 0f) shownScrap = wallet.Scrap; // no count-up for the saved total at start
            float scale = Scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            // Virtual screen, shrunk to the safe area (notch, home indicator).
            Rect safe = Screen.safeArea;
            float left = safe.xMin / scale + 14f;
            float right = safe.xMax / scale - 14f;
            float top = (Screen.height - safe.yMax) / scale + 10f;
            float bottom = (Screen.height - safe.yMin) / scale - 12f;
            float width = right - left;

            DrawTargetProgress(scale);
            DrawStatus(stats, wallet, left, right, top, width);
            if (HomeDock.PlayerInRange) DrawUpgradePanel(stats, wallet, left, width, bottom);
            else DrawLoad(stats, collector, left, width, top, bottom);
        }

        // ---------- Top: scrap, form, health, goal ----------

        void DrawStatus(PlayerStats stats, Wallet wallet, float left, float right, float top, float width)
        {
            // Counts up to the banked total instead of jumping, so a big load feels big.
            if (shownScrap > wallet.Scrap) shownScrap = wallet.Scrap;
            else if (shownScrap < wallet.Scrap)
                shownScrap = Mathf.Min(wallet.Scrap, shownScrap + Mathf.Max(1f, (wallet.Scrap - shownScrap) * 6f * Time.unscaledDeltaTime));
            Shadowed(new Rect(left, top, width - 100f, 38f), "SCRAP  " + Mathf.FloorToInt(shownScrap), big);

            resetRect = new Rect(right - 84f, top + 2f, 84f, 34f);
            if (GUI.Button(resetRect, "Reset", button))
            {
                stats.ResetAll();
                wallet.ResetAll();
            }

            Shadowed(new Rect(left, top + 38f, width, 26f), stats.FormName + "   Rank " + stats.Rank, small);

            PlayerHealth health = PlayerHealth.Instance;
            if (health != null)
            {
                float frac = Mathf.Clamp01(health.Current / health.Max);
                Color fill = Color.Lerp(new Color(1f, 0.25f, 0.2f), new Color(0.3f, 0.9f, 0.4f), frac);
                DrawBar(new Rect(left, top + 68f, Mathf.Min(width, 260f), 22f), frac, fill,
                    "HP " + Mathf.CeilToInt(Mathf.Max(0f, health.Current)) + " / " + health.Max);
            }

            // The one goal the player is working towards.
            float goalFrac;
            string goal;
            if (stats.IsFinalForm)
            {
                goalFrac = 1f;
                goal = "Final form in this prototype";
            }
            else if (stats.CanEvolve)
            {
                goalFrac = 1f;
                goal = "Ready to evolve: return to the dock";
            }
            else
            {
                int done = stats.UpgradesDoneInForm;
                int needed = stats.UpgradesNeededInForm;
                goalFrac = needed > 0 ? (float)done / needed : 1f;
                goal = "Evolve into " + stats.NextFormName + ":  " + done + " / " + needed + " upgrades";
            }
            DrawBar(new Rect(left, top + 96f, width, 24f), goalFrac, GoalColor * 0.75f, goal);

            if (Time.time < logUntil && !string.IsNullOrEmpty(logLine))
                Shadowed(new Rect(left, top + 126f, width, 48f), "> " + logLine, logText);
        }

        // ---------- Low on the screen, near the thumb: the load ----------

        void DrawLoad(PlayerStats stats, Collector collector, float left, float width, float top, float bottom)
        {
            float barWidth = Mathf.Min(width, 300f);
            float y = Portrait ? top + (bottom - top) * 0.68f : bottom - 62f;
            Rect bar = new Rect(left + (width - barWidth) * 0.5f, y, barWidth, 30f);

            float frac = stats.Capacity > 0 ? Mathf.Clamp01((float)collector.Carried / stats.Capacity) : 0f;
            DrawBar(bar, frac, LoadColor, "LOAD  " + collector.Carried + " / " + stats.Capacity);

            if (collector.Carried > 0)
                Shadowed(new Rect(bar.x, bar.yMax + 2f, bar.width, 24f), "worth " + collector.CarriedValue + " scrap", centered);
        }

        // ---------- On the target being consumed: progress and what it will pay ----------

        void DrawTargetProgress(float scale)
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            for (int i = 0; i < Enemy.Active.Count; i++)
            {
                Enemy e = Enemy.Active[i];
                if (Time.time - e.LastHitTime > HitLabelTime) continue;

                Vector3 sp = cam.WorldToScreenPoint(e.transform.position + Vector3.up * (e.Height + 0.9f));
                if (sp.z <= 0f) continue;

                float x = sp.x / scale;
                float y = (Screen.height - sp.y) / scale;
                string text = Mathf.RoundToInt(e.Consumed * 100f) + "%   +" + e.Payout;
                Rect r = new Rect(x - 80f, y - 14f, 160f, 28f);

                GUI.color = new Color(0f, 0f, 0f, 0.8f);
                GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), text, barText);
                GUI.color = Color.white;
                GUI.Label(r, text, barText);
            }
        }

        // ---------- Bottom, on the dock: upgrades ----------

        void DrawUpgradePanel(PlayerStats stats, Wallet wallet, float left, float width, float bottom)
        {
            float pw = Mathf.Min(width, 620f);
            float ph = 44f + RowHeight * (PlayerStats.StatCount + 2) + 8f;
            panelRect = new Rect(left + (width - pw) * 0.5f, bottom - ph, pw, ph);

            GUI.Box(panelRect, "UPGRADE DOCK", box);

            const float buttonWidth = 116f;
            float textWidth = pw - buttonWidth - 36f;
            float y = panelRect.y + 40f;

            for (int i = 0; i < PlayerStats.StatCount; i++)
            {
                StatType type = (StatType)i;
                bool maxed = stats.IsMaxed(type);
                int cost = stats.Cost(type);

                GUI.Label(new Rect(panelRect.x + 14f, y + 2f, textWidth, 26f),
                    StatLabels[i] + "   " + stats.Level(type) + " / " + stats.LevelCap, label);
                GUI.color = new Color(0.6f, 1f, 0.7f);
                GUI.Label(new Rect(panelRect.x + 14f, y + 26f, textWidth, 24f), ValueText(stats, type, maxed), small);
                GUI.color = Color.white;

                GUI.enabled = !maxed && wallet.Scrap >= cost;
                Rect buttonRect = new Rect(panelRect.xMax - buttonWidth - 12f, y + 5f, buttonWidth, RowHeight - 10f);
                if (GUI.Button(buttonRect, maxed ? "MAX" : cost.ToString(), button))
                    stats.TryUpgrade(type);
                GUI.enabled = true;

                y += RowHeight;
            }

            DrawArmsRow(stats, wallet, y, textWidth, buttonWidth);
            DrawEvolveRow(stats, wallet, y + RowHeight, textWidth, buttonWidth);
        }

        /// <summary>The dear one: each arm works on its own target.</summary>
        void DrawArmsRow(PlayerStats stats, Wallet wallet, float y, float textWidth, float buttonWidth)
        {
            bool maxed = stats.ArmsMaxed;

            GUI.Label(new Rect(panelRect.x + 14f, y + 2f, textWidth, 26f),
                "Arms   " + stats.Arms + " / " + stats.MaxArms, label);
            GUI.color = new Color(0.6f, 1f, 0.7f);
            GUI.Label(new Rect(panelRect.x + 14f, y + 26f, textWidth, 24f),
                stats.Arms + (maxed ? "" : "  >  " + (stats.Arms + 1)) + " targets at once", small);
            GUI.color = Color.white;

            GUI.enabled = !maxed && wallet.Scrap >= stats.ArmCost;
            Rect buttonRect = new Rect(panelRect.xMax - buttonWidth - 12f, y + 5f, buttonWidth, RowHeight - 10f);
            if (GUI.Button(buttonRect, maxed ? "MAX" : stats.ArmCost.ToString(), button))
                stats.TryBuyArm();
            GUI.enabled = true;
        }

        void DrawEvolveRow(PlayerStats stats, Wallet wallet, float y, float textWidth, float buttonWidth)
        {
            string title;
            string detail;
            string buttonText;
            bool enabled = false;

            if (stats.IsFinalForm)
            {
                title = "EVOLVE";
                detail = "Final form in this prototype";
                buttonText = "MAX";
            }
            else if (!stats.AllUpgradesComplete)
            {
                title = "EVOLVE";
                detail = "Complete all upgrades first";
                buttonText = "LOCKED";
            }
            else
            {
                title = "EVOLVE: " + stats.NextFormName;
                detail = "Unlocks rank " + (stats.Rank + 1) + " scrap";
                buttonText = stats.EvolveCost.ToString();
                enabled = wallet.Scrap >= stats.EvolveCost;
            }

            GUI.color = GoalColor;
            GUI.Label(new Rect(panelRect.x + 14f, y + 2f, textWidth, 26f), title, label);
            GUI.Label(new Rect(panelRect.x + 14f, y + 26f, textWidth, 24f), detail, small);
            GUI.color = Color.white;

            GUI.enabled = enabled;
            Rect buttonRect = new Rect(panelRect.xMax - buttonWidth - 12f, y + 5f, buttonWidth, RowHeight - 10f);
            if (GUI.Button(buttonRect, buttonText, button))
                stats.TryEvolve();
            GUI.enabled = true;
        }

        /// <summary>Current value and what the next level gives, so a leap is visible before buying.</summary>
        static string ValueText(PlayerStats stats, StatType type, bool maxed)
        {
            int level = stats.Level(type);
            switch (type)
            {
                case StatType.Capacity:
                    return PlayerStats.CapacityAt(level) + (maxed ? " pieces" : "  >  " + PlayerStats.CapacityAt(level + 1) + " pieces");
                case StatType.Range:
                    return PlayerStats.RangeAt(level).ToString("0.00") + (maxed ? " m" : "  >  " + PlayerStats.RangeAt(level + 1).ToString("0.00") + " m");
                case StatType.Damage:
                    return PlayerStats.DamageAt(level) + (maxed ? " per hit" : "  >  " + PlayerStats.DamageAt(level + 1) + " per hit");
                default:
                    return PlayerStats.SpeedAt(level).ToString("0.0") + (maxed ? " m/s" : "  >  " + PlayerStats.SpeedAt(level + 1).ToString("0.0") + " m/s");
            }
        }

        // ---------- Helpers ----------

        /// <summary>Text with a dark copy behind it, readable on a light floor.</summary>
        static void Shadowed(Rect r, string text, GUIStyle style)
        {
            Color normal = style.normal.textColor;
            style.normal.textColor = new Color(0f, 0f, 0f, 0.85f);
            GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), text, style);
            GUI.Label(new Rect(r.x - 1f, r.y + 1.5f, r.width, r.height), text, style);
            style.normal.textColor = normal;
            GUI.Label(r, text, style);
        }

        void DrawBar(Rect r, float frac, Color fill, string text)
        {
            GUI.color = BarBack;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = fill;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(frac), r.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            if (!string.IsNullOrEmpty(text)) GUI.Label(r, text, barText);
        }

        void EnsureStyles()
        {
            if (label != null) return;

            label = new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = false };
            label.normal.textColor = Color.white;

            small = new GUIStyle(label) { fontSize = 16 };

            big = new GUIStyle(label) { fontSize = 28, fontStyle = FontStyle.Bold };

            centered = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter };

            barText = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };

            logText = new GUIStyle(small) { alignment = TextAnchor.UpperCenter, wordWrap = true };
            logText.normal.textColor = new Color(0.4f, 1f, 0.6f);

            button = new GUIStyle(GUI.skin.button) { fontSize = 20 };

            box = new GUIStyle(GUI.skin.box) { fontSize = 18, fontStyle = FontStyle.Bold };
            box.normal.textColor = Color.white;
        }
    }
}
