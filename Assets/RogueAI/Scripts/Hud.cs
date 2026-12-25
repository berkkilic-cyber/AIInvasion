using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// Prototype HUD drawn with IMGUI so the scene needs no Canvas setup.
    /// Laid out for a phone held upright (and still usable in a wide editor window):
    /// scrap and three small buttons at the top inside the safe area, the health bar
    /// under them with the form, level and room on it, the load bar low down near the thumb,
    /// the upgrade panel along the bottom while on the dock.
    /// All shapes are rounded rectangles tinted at draw time, so the look lives in the
    /// colour table below. Swap for a proper UI (uGUI / UI Toolkit) once the loop is fun.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        public static Hud Instance { get; private set; }

        const float PortraitRefWidth = 430f;   // virtual width when the screen is upright
        const float LandscapeRefHeight = 720f; // virtual height when it is wide
        const float RowHeight = 62f;
        const float HitLabelTime = 0.7f;       // how long a target's progress stays up after a hit
        const float BossBarHeight = 26f;       // room the boss bar takes under the status rows

        static readonly string[] StatLabels = { "CAPACITY", "RANGE", "SPEED", "DAMAGE" };
        // Each stat wears the colour of its part on the robot.
        static readonly Color[] StatColors =
        {
            new Color(0.95f, 0.5f, 0.1f),
            new Color(0.2f, 0.7f, 1f),
            new Color(0.3f, 0.8f, 0.4f),
            new Color(0.85f, 0.25f, 0.25f)
        };
        static readonly Color ArmsColor = new Color(0.6f, 0.62f, 0.7f);

        // ---- Look ----
        static readonly Color PanelColor = new Color(0.09f, 0.11f, 0.2f, 0.96f);
        static readonly Color HeaderColor = new Color(0.4f, 0.42f, 0.9f);
        static readonly Color CardColor = new Color(0.16f, 0.19f, 0.33f);
        static readonly Color PillColor = new Color(0.07f, 0.08f, 0.14f, 0.82f);
        static readonly Color BarBack = new Color(0.07f, 0.08f, 0.14f, 0.7f);
        static readonly Color BuyColor = new Color(0.3f, 0.82f, 0.38f);
        static readonly Color CannotBuyColor = new Color(0.3f, 0.42f, 0.38f);
        static readonly Color LoadColor = new Color(0.3f, 0.85f, 0.45f);
        static readonly Color GoalColor = new Color(1f, 0.8f, 0.25f);
        static readonly Color ScrapColor = new Color(1f, 0.82f, 0.15f);
        static readonly Color GainColor = new Color(0.55f, 1f, 0.65f);

        static readonly Color TextColor = new Color(0.97f, 0.97f, 1f);
        static readonly Color DimText = new Color(0.66f, 0.7f, 0.86f);
        static readonly Color OutlineColor = new Color(0.05f, 0.06f, 0.13f, 0.9f);

        GUIStyle tabSmall, countSmall; // the dock's tabs when LOGS leaves them little room (1.3)
        GUIStyle label, small, title, centered, barText, logText, round, buy, chip, header, priceText, bannerText;
        Texture2D roundTex;
        Material pictureMaterial;
        Texture scrapIcon;
        static readonly string[] IconNames = { "Icon_Capacity", "Icon_Range", "Icon_Speed", "Icon_Damage", "Icon_Arms" };
        readonly Texture[] icons = new Texture[5];
        Rect panelRect;
        /// <summary>The dock's upgrade panel folded down to one bar (1.3), so the robot can be seen. Opens again off the dock.</summary>
        public static bool DockPanelFolded { get; private set; }
        // Buttons on the upgrade panel that would act on a tap. Only these stop the joystick:
        // the rest of the panel sits where the thumb rests, so a drag from it steers.
        readonly System.Collections.Generic.List<Rect> panelButtons = new System.Collections.Generic.List<Rect>();
        Rect resetRect, shopRect, claimRect, flashRect;
        /// <summary>True while settings, the shop, missions, the rating card or the Frenzy card is open.</summary>
        public static bool PanelOpen { get; private set; }
        static readonly Color SurgeColor = new Color(0.9f, 0.25f, 0.2f);
        static readonly Color DangerColor = new Color(0.82f, 0.14f, 0.14f, 0.95f);
        const float BossBarReach = 14f; // metres from the robot within which a boss's bar shows
        static readonly Color BossColor = new Color(0.86f, 0.2f, 0.3f);
        Texture2D coreIcon;
        GUIStyle tileName, tilePrice, bigNumber, topButtonBig, wrapped;
        GUIStyle tagText, smallRight, tiny, tinyRight, tinyCentered, statusLeft, statusBar, topButton, scrapText, pillText;
        Texture2D warningIcon;
        float bossShift; // how far the log line and the surge pill move down while a boss bar shows
        bool settingsOpen;
        bool missionsOpen;
        bool logsOpen;              // the LOGS list (1.3)
        bool travelOpen;            // the TRAVEL list (1.3)
        float logsScroll;
        float hudBottom;  // level tags keep out of the status rows above this line
        float pillReserve = 120f; // room kept free at the right of the log line for the widest pill showing
        float safeLeft, safeRight; // labels that follow things in the world stay between these
        Enemy shownBoss;  // the boss or vault whose bar is up: it wears no tag of its own
        Rect lowRect;     // and off the load bar
        Rect missionsRect;
        float eraseArmedUntil = -1f; // the erase button has to be tapped twice
        string logLine;
        float logUntil;
        string streakToast;          // today's daily streak line, shown once
        float streakToastUntil;
        const float StreakToastSeconds = 4f;
        float shownScrap = -1f;

        static bool Portrait => Screen.height > Screen.width;
        static float Scale => Portrait ? Screen.width / PortraitRefWidth : Screen.height / LandscapeRefHeight;

        void Awake()
        {
            Instance = this;
        }

        /// <summary>
        /// A scrap amount that fits a button: exact up to 99,999, then 487K, 1.9M, 5M, 1.2B.
        /// </summary>
        public static string Short(int amount)
        {
            if (amount < 100000) return amount.ToString("N0");
            if (amount < 1000000) return (amount / 1000) + "K";
            if (amount < 1000000000) return (Mathf.Floor(amount / 100000f) / 10f).ToString("0.#") + "M";
            return (Mathf.Floor(amount / 100000000f) / 10f).ToString("0.#") + "B";
        }

        // ---------- Being hit ----------

        const float HurtFlashTime = 0.4f;
        const float HitNumberTime = 0.8f;
        const string TagHintKey = "rogueai.hint.tags";

        bool tagHintGiven;
        struct HitNumber { public float at; public float amount; }
        readonly System.Collections.Generic.List<HitNumber> hitNumbers = new System.Collections.Generic.List<HitNumber>();
        float lastRobotHit = -10f;
        static Texture2D hurtEdges;

        /// <summary>The robot took damage: the screen edges flash red and the number floats up from it.</summary>
        public static void RobotHit(float amount)
        {
            if (Instance == null) return;
            Instance.lastRobotHit = Time.unscaledTime;
            if (Instance.hitNumbers.Count >= 8) Instance.hitNumbers.RemoveAt(0);
            Instance.hitNumbers.Add(new HitNumber { at = Time.unscaledTime, amount = amount });
        }

        /// <summary>Clear in the middle, red towards the edges and corners.</summary>
        static Texture2D HurtEdges()
        {
            if (hurtEdges != null) return hurtEdges;
            const int size = 64;
            hurtEdges = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs((x + 0.5f) / size - 0.5f) * 2f;
                    float dy = Mathf.Abs((y + 0.5f) / size - 0.5f) * 2f;
                    float edge = Mathf.Max(dx, dy, Mathf.Sqrt(dx * dx + dy * dy) * 0.78f);
                    hurtEdges.SetPixel(x, y, new Color(1f, 0.12f, 0.1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.8f, 1.08f, edge))));
                }
            hurtEdges.Apply();
            return hurtEdges;
        }

        /// <summary>
        /// Red at the screen edges: a flash on every hit, and a slow pulse for as long as
        /// health is low away from the dock. Drawn under everything else on the HUD.
        /// </summary>
        void DrawHurt(float scale)
        {
            PlayerHealth health = PlayerHealth.Instance;
            float flash = Mathf.Clamp01(1f - (Time.unscaledTime - lastRobotHit) / HurtFlashTime) * 0.65f;
            float low = health != null && health.Low && !HomeDock.PlayerInRange ? 0.3f + 0.15f * Mathf.Sin(Time.unscaledTime * 5f) : 0f;
            float alpha = Mathf.Max(flash, low);
            if (alpha <= 0.01f) return;
            Color old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width / scale, Screen.height / scale), HurtEdges(), ScaleMode.StretchToFill);
            GUI.color = old;
        }

        /// <summary>What each hit took, floating up from the robot.</summary>
        void DrawHitNumbers(float scale)
        {
            Camera cam = Camera.main;
            Collector robot = Collector.Instance;
            if (cam == null || robot == null) return;
            Vector3 sp = cam.WorldToScreenPoint(robot.transform.position + Vector3.up * 1.4f);
            for (int i = hitNumbers.Count - 1; i >= 0; i--)
            {
                float t = (Time.unscaledTime - hitNumbers[i].at) / HitNumberTime;
                if (t >= 1f) { hitNumbers.RemoveAt(i); continue; }
                if (sp.z <= 0f) continue;
                float x = sp.x / scale + ((i % 3) - 1) * 16f;
                float y = (Screen.height - sp.y) / scale - 18f - 34f * t;
                GUI.contentColor = Tint(new Color(1f, 0.3f, 0.25f, 1f - t * t));
                Shadowed(new Rect(x - 60f, y - 12f, 120f, 24f), "-" + Mathf.Max(1, Mathf.RoundToInt(hitNumbers[i].amount)), barText);
                GUI.contentColor = Color.white;
            }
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
            if (Ads.Instance != null && Ads.Instance.Modal) return true;
            if (Shop.Instance != null && Shop.Instance.Open) return true;
            if (Instance.settingsOpen || Instance.missionsOpen || Instance.logsOpen || Rating.Showing != Rating.Stage.Hidden) return true;
            if (Story.DoorCardUp || Story.TravelCardUp || Instance.travelOpen) return true;
            if (FrenzyRoom.Instance != null && FrenzyRoom.Instance.CardUp) return true;
            if (Drones.CardUp || (Shop.Instance != null && Shop.Instance.OfferUp >= 0)) return true;
            if (Instance.resetRect.Contains(p) || Instance.shopRect.Contains(p) || Instance.missionsRect.Contains(p)) return true;
            if (Instance.claimRect.Contains(p) || Instance.flashRect.Contains(p)) return true;
            if (!HomeDock.PlayerInRange) return false;
            for (int i = 0; i < Instance.panelButtons.Count; i++)
                if (Instance.panelButtons[i].Contains(p)) return true;
            return false;
        }

        void OnGUI()
        {
            PlayerStats stats = PlayerStats.Instance;
            Wallet wallet = Wallet.Instance;
            Collector collector = Collector.Instance;
            if (stats == null || wallet == null || collector == null) return;
            Streak.Check();
            if (StoryScenes.Playing) return; // a story scene has the whole screen (1.3)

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
            safeLeft = left;
            safeRight = right;

            Ads ads = Ads.Instance;
            bool modal = ads != null && ads.Modal;

            Shop shop = Shop.Instance;
            if (modal) settingsOpen = false;
            if (settingsOpen && shop != null) shop.Open = false;
            bool shopOpen = shop != null && shop.Open && !modal;
            claimRect = flashRect = new Rect();

            Enemy boss = EngagedBoss();
            bossShift = boss != null ? BossBarHeight : 0f;
            Missions.Sync();
            Memory.Sync();
            Rating.Tick(modal || settingsOpen || shopOpen || missionsOpen);
            bool rating = Rating.Showing != Rating.Stage.Hidden && !modal;
            FrenzyRoom frenzy = FrenzyRoom.Instance;
            bool away = Drones.CardUp && !modal; // what the drones found while the game was shut: before anything else
            if (away) settingsOpen = missionsOpen = false;
            if (away && shop != null) shop.Open = false;
            shopOpen &= !away;
            rating &= !away;
            bool frenzyCard = frenzy != null && frenzy.CardUp && !modal && !rating && !away;
            // The one-time pack for a new body: a card of its own, at the moment of evolution.
            bool offer = shop != null && shop.OfferUp >= 0 && !modal && !away && !rating && !frenzyCard;
            if (offer) settingsOpen = missionsOpen = shop.Open = false;
            shopOpen &= !offer;
            // The exit door's card (1.3): the robot is at the door, so nothing else is open.
            bool doorCard = (Story.DoorCardUp || Story.TravelCardUp) && !modal && !away && !rating && !frenzyCard && !offer;
            if (doorCard) settingsOpen = missionsOpen = logsOpen = travelOpen = false;
            if (doorCard && shop != null) shop.Open = false;
            shopOpen &= !doorCard;
            if (modal || away || offer || rating || frenzyCard) logsOpen = travelOpen = false;
            if (!HomeDock.PlayerInRange) travelOpen = DockPanelFolded = false;
            bool panelOpen = settingsOpen || shopOpen || missionsOpen || rating || frenzyCard || away || offer || doorCard || logsOpen || travelOpen;
            PanelOpen = panelOpen;
            shownBoss = boss;
            float pillY = top + 92f + bossShift; // the row under the status: log line at the left, timers at the right
            hudBottom = pillY + 30f;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Showcase.HideHud)
            {
                // Footage mode: no bars, buttons or panels; what floats over things in the world stays.
                DrawHurt(scale);
                if (!Showcase.HideWorldLabels)
                {
                    DrawLevelTags(scale);
                    DrawHitNumbers(scale);
                    DrawTargetProgress(scale);
                    if (Drones.Count > 0 && !HomeDock.PlayerInRange) DrawStorage(scale);
                }
                return;
            }
#endif
            DrawHurt(scale);
            if (!modal && !panelOpen) DrawLevelTags(scale);
            if (!modal && !panelOpen) DrawHitNumbers(scale);
            lowRect = new Rect();
            DrawTargetProgress(scale);
            pillReserve = frenzy != null && frenzy.Inside ? 140f : 120f;
            // Today's streak line waits for a free screen, so a card at launch does not hide it.
            if (streakToast == null && !modal && !panelOpen)
            {
                streakToast = Streak.TakeToast();
                if (streakToast != null) streakToastUntil = Time.unscaledTime + StreakToastSeconds;
            }
            // Story logs wait for a free screen too, and for the streak line to finish.
            if (Event.current.type == EventType.Layout) Story.Tick(modal || panelOpen || streakToast != null || HomeDock.PlayerInRange); // on the dock the upgrade panel and its banner fill that space (1.3)
            DrawStatus(stats, wallet, collector, left, right, top, width);
            if (boss != null) DrawBossBar(boss, left, top + 92f, width);
            if (ads != null && ads.Multiplier > 1f)
            {
                DrawBoostPill(ads, right, pillY);
                pillY += 28f;
            }
            if (Streak.Percent > 0)
            {
                DrawStreakPill(right, pillY);
                pillY += 28f;
            }
            if (SupplyDrop.SurgeActive)
            {
                DrawSurgePill(right, pillY);
                pillY += 28f;
            }
            if (frenzy != null && frenzy.Inside) DrawFrenzyPill(frenzy, right, pillY);
            if (SupplyDrop.Instance != null && !modal && !panelOpen) DrawSupply(SupplyDrop.Instance, scale, left, width, top, bottom);
            if (Drones.Count > 0 && !modal && !panelOpen && !HomeDock.PlayerInRange) DrawStorage(scale);

            if (modal) DrawModal(ads, collector, Screen.width / scale, Screen.height / scale);
            else if (away)
            {
                if (Drones.AwayCardUp) DrawAway(Screen.width / scale, Screen.height / scale);
                else if (Drones.GiftUp) DrawDroneGift(Screen.width / scale, Screen.height / scale);
                else DrawNotifyAsk(Screen.width / scale, Screen.height / scale);
            }
            else if (rating) DrawRating(Screen.width / scale, Screen.height / scale); // alone: nothing under it to tap by mistake
            else if (frenzyCard) DrawFrenzyCard(frenzy, stats, collector, Screen.width / scale, Screen.height / scale);
            else if (offer) DrawOffer(shop, Screen.width / scale, Screen.height / scale);
            else if (doorCard && Story.TravelCardUp) DrawDoorTravelCard(Screen.width / scale, Screen.height / scale);
            else if (doorCard) DrawExitCard(Screen.width / scale, Screen.height / scale);
            else if (travelOpen) DrawTravel(Screen.width / scale, Screen.height / scale);
            else if (logsOpen) DrawLogs(Screen.width / scale, Screen.height / scale);
            else if (settingsOpen) DrawSettings(stats, wallet, Screen.width / scale, Screen.height / scale);
            else if (shopOpen) DrawShop(shop, Screen.width / scale, Screen.height / scale);
            else if (missionsOpen) DrawMissions(Screen.width / scale, Screen.height / scale);
            else if (HomeDock.PlayerInRange) DrawUpgradePanel(stats, wallet, left, width, bottom);
            else DrawLoad(stats, collector, left, width, top, bottom);
        }

        // ---------- Top: scrap, form, health, goal ----------

        void DrawStatus(PlayerStats stats, Wallet wallet, Collector collector, float left, float right, float top, float width)
        {
            // Counts up to the banked total instead of jumping, so a big load feels big.
            if (shownScrap > wallet.Scrap) shownScrap = wallet.Scrap;
            else if (shownScrap < wallet.Scrap)
                shownScrap = Mathf.Min(wallet.Scrap, shownScrap + Mathf.Max(1f, (wallet.Scrap - shownScrap) * 6f * Time.unscaledDeltaTime));

            // Top row: scrap at the left, the three buttons small at the right.
            const float buttonHeight = 26f;
            bool free = (Ads.Instance == null || !Ads.Instance.Modal) && (Shop.Instance == null || !Shop.Instance.Open) && !settingsOpen && !missionsOpen && !logsOpen && !travelOpen && !Story.DoorCardUp && !Story.TravelCardUp
                && Rating.Showing == Rating.Stage.Hidden && (FrenzyRoom.Instance == null || !FrenzyRoom.Instance.CardUp) && !Drones.CardUp
                && (Shop.Instance == null || Shop.Instance.OfferUp < 0);
            resetRect = new Rect(right - 78f, top + 2f, 78f, buttonHeight);
            GUI.backgroundColor = Tint(PillColor);
            if (Press(resetRect, "SETTINGS", topButton) && free)
            {
                settingsOpen = true;
                eraseArmedUntil = -1f;
            }
            float nextX = resetRect.x;
            shopRect = new Rect();
            if (Shop.Instance != null)
            {
                shopRect = new Rect(nextX - 6f - 50f, resetRect.y, 50f, buttonHeight);
                nextX = shopRect.x;
                GUI.backgroundColor = Tint(GoalColor * 0.85f);
                if (Press(shopRect, "SHOP", topButton) && free)
                {
                    Shop.Instance.Open = true;
                    Telemetry.ShopOpened();
                }
            }

            // Missions: green, with the number of rewards waiting on its corner.
            missionsRect = new Rect(nextX - 6f - 80f, resetRect.y, 80f, buttonHeight);
            int waiting = Missions.ClaimableCount;
            GUI.backgroundColor = Tint(waiting > 0 ? BuyColor : PillColor);
            if (Press(missionsRect, "MISSIONS", topButton) && free) missionsOpen = true;
            GUI.backgroundColor = Color.white;
            if (waiting > 0)
            {
                Rect badge = new Rect(missionsRect.x - 7f, missionsRect.y - 6f, 18f, 18f);
                Fill(badge, DangerColor);
                GUI.Label(badge, waiting.ToString(), tinyCentered);
            }

            // Scrap: a dark pill with a piece of scrap (a hex nut), not a coin.
            Rect pill = new Rect(left, top, Mathf.Min(150f, missionsRect.x - 10f - left), 30f);
            Fill(pill, PillColor);
            Picture(new Rect(pill.x + 7f, pill.y + 5f, 20f, 20f), scrapIcon);
            GUI.Label(new Rect(pill.x + 33f, pill.y, pill.width - 37f, pill.height), shownScrap >= 10000000f ? Short(Mathf.FloorToInt(shownScrap)) : Mathf.FloorToInt(shownScrap).ToString("N0"), scrapText);

            // Health, the biggest thing up here: who the robot is on the bar, where it is small at the right.
            PlayerHealth health = PlayerHealth.Instance;
            Rect bar = new Rect(left, top + 36f, Mathf.Min(width, 520f), 34f);
            float frac = health != null ? Mathf.Clamp01(health.Current / health.Max) : 1f;
            Fill(bar, BarBack);
            if (frac > 0f) Fill(new Rect(bar.x, bar.y, Mathf.Max(bar.height, bar.width * frac), bar.height), Color.Lerp(new Color(1f, 0.25f, 0.2f), new Color(0.3f, 0.85f, 0.4f), frac));

            if (health != null && health.Low) // in trouble: the bar itself pulses
                Fill(bar, new Color(1f, 0.15f, 0.1f, 0.25f + 0.25f * Mathf.Sin(Time.unscaledTime * 8f)));

            string who = (stats.FormName + "  LV " + stats.RobotLevel).ToUpper();
            string where = Territory.RoomAt(collector.transform.position).name.ToUpper();
            float whoWidth = statusLeft.CalcSize(new GUIContent(who)).x;
            float whereWidth = tinyRight.CalcSize(new GUIContent(where)).x;
            Shadowed(new Rect(bar.x + 10f, bar.y, whoWidth + 4f, bar.height), who, statusLeft);
            Shadowed(new Rect(bar.xMax - 10f - whereWidth - 4f, bar.y, whereWidth + 4f, bar.height), where, tinyRight);
            if (health != null)
            {
                // The numbers take the room between the two; on a narrow screen the maximum goes first.
                Rect middle = new Rect(bar.x + 10f + whoWidth + 8f, bar.y, bar.width - 36f - whoWidth - whereWidth, bar.height);
                string now = Mathf.CeilToInt(Mathf.Max(0f, health.Current)).ToString("N0");
                string hp = now + " / " + health.Max.ToString("N0");
                if (statusBar.CalcSize(new GUIContent(hp)).x > middle.width) hp = now;
                if (statusBar.CalcSize(new GUIContent(hp)).x <= middle.width) Shadowed(middle, hp, statusBar);
            }

            // The one goal the player is working towards: a thin strip under the health bar.
            float goalFrac;
            string goal;
            if (stats.IsFinalForm)
            {
                goalFrac = 1f;
                goal = "FINAL FORM";
            }
            else if (stats.CanEvolve)
            {
                goalFrac = 1f;
                goal = "READY TO EVOLVE: RETURN TO DOCK";
            }
            else
            {
                int done = stats.UpgradesDoneInForm;
                int needed = stats.UpgradesNeededInForm;
                done = Mathf.Min(done, needed);
                goalFrac = needed > 0 ? (float)done / needed : 1f;
                goal = "NEXT: " + stats.NextFormName.ToUpper() + "  " + done + " / " + needed;
            }
            float goalWidth = tiny.CalcSize(new GUIContent(goal)).x;
            Shadowed(new Rect(bar.x + 2f, top + 73f, goalWidth + 4f, 16f), goal, tiny);
            Rect strip = new Rect(bar.x + goalWidth + 12f, top + 77f, bar.width - goalWidth - 12f, 8f);
            Flat(strip, BarBack);
            Flat(new Rect(strip.x, strip.y, strip.width * Mathf.Clamp01(goalFrac), strip.height), GoalColor * 0.9f);

            // The daily streak toast: under the scrap counter's column, in the log line's place while it is up.
            if (streakToast != null && Time.unscaledTime >= streakToastUntil) streakToast = null;
            if (streakToast != null)
            {
                float toastWidth = Mathf.Min(width - pillReserve, pillText.CalcSize(new GUIContent(streakToast)).x + 20f);
                Rect toastRect = new Rect(left, top + 94f + bossShift, toastWidth, 24f);
                Fill(toastRect, StreakColor);
                Shadowed(toastRect, streakToast, pillText);
            }
            else if (Story.Showing != null && !HomeDock.PlayerInRange) DrawStoryLine(Story.Showing, left, top + 94f + bossShift, width - pillReserve);
            else if (Time.time < logUntil && !string.IsNullOrEmpty(logLine))
                Shadowed(new Rect(left, top + 94f + bossShift, width - pillReserve, 44f), "> " + logLine, logText); // clear of the pills at the right
        }

        // ---------- Low on the screen, near the thumb: the load ----------

        void DrawLoad(PlayerStats stats, Collector collector, float left, float width, float top, float bottom)
        {
            float barWidth = Mathf.Min(width, 290f);
            float y = Portrait ? top + (bottom - top) * 0.68f : bottom - 62f;
            Rect whole = new Rect(left + (width - barWidth) * 0.5f, y, barWidth, 34f);
            Rect bar = whole;
            lowRect = new Rect(whole.x - 4f, whole.y - 4f, whole.width + 8f, 66f);

            float frac = stats.Capacity > 0 ? Mathf.Clamp01((float)collector.Filled / stats.Capacity) : 0f;
            Fill(bar, BarBack);
            if (frac > 0f) Fill(new Rect(bar.x, bar.y, Mathf.Max(bar.height, bar.width * frac), bar.height), LoadColor);
            Shadowed(bar, "LOAD  " + collector.Filled + " / " + stats.Capacity, statusBar);

            if (collector.Carried > 0)
            {
                float boost = Ads.Instance != null ? Ads.Instance.BankMultiplier : Streak.Factor;
                Shadowed(new Rect(whole.x, whole.yMax + 2f, whole.width, 24f),
                    "WORTH " + Mathf.RoundToInt(collector.CarriedValue * boost * Memory.ScrapValue).ToString("N0") + " SCRAP", centered);
            }
        }

        // ---------- On the target being consumed: what it will pay, or why the hit did less (or more) than usual ----------

        void DrawTargetProgress(float scale)
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            for (int i = 0; i < Enemy.Active.Count; i++)
            {
                Enemy e = Enemy.Active[i];
                if (Time.time - e.LastHitTime > HitLabelTime) continue;

                // A machine with a level wears its tag just above it; the progress goes above that.
                bool tagged = e.Level > 0 && !e.Def.passive;
                Vector3 sp = cam.WorldToScreenPoint(e.transform.position + Vector3.up * (e.Height + (tagged ? 1.75f : 1.3f)));
                if (sp.z <= 0f) continue;

                float x = sp.x / scale;
                float y = (Screen.height - sp.y) / scale;
                // How much is left is on the bar over the machine (and at the top for a boss), so it is not repeated here.
                string text;
                if (e.LastHitWeak) text = "WEAK POINT x" + e.Def.rearTimes.ToString("0.#");
                else if (e.LastHitShare < 0.99f) text = "DAMAGE CUT TO " + Mathf.RoundToInt(e.LastHitShare * 100f) + "%";
                else text = "+" + Short(e.Payout + e.RewardNow) + " SCRAP";
                // Kept inside the safe area: a target at the edge would otherwise lose half its label.
                float half = barText.CalcSize(new GUIContent(text)).x * 0.5f + 6f;
                x = Mathf.Clamp(x, safeLeft + half, Mathf.Max(safeLeft + half, safeRight - half));
                Shadowed(new Rect(x - 130f, y - 14f, 260f, 28f), text, barText);
            }
        }

        // ---------- 1.1: levels, danger, bosses ----------

        /// <summary>The boss or vault the robot is fighting, if any: the one hit most recently.</summary>
        static Enemy EngagedBoss()
        {
            Enemy best = null;
            if (PlayerHealth.Instance != null && PlayerHealth.Instance.Current <= 0f) return null; // the fight is over
            for (int i = 0; i < Enemy.Active.Count; i++)
            {
                Enemy e = Enemy.Active[i];
                if (e.Def == null || !(e.Def.IsBoss || e.Def.IsVault) || !e.Engaged) continue;
                // Walked away from it: the bar goes, though the machine may still be mending.
                if (Collector.Instance != null && (e.transform.position - Collector.Instance.transform.position).sqrMagnitude > BossBarReach * BossBarReach) continue;
                if (best == null || e.LastHitTime > best.LastHitTime) best = e;
            }
            return best;
        }

        /// <summary>Under the status rows while the fight lasts: whose health it is, its level, and what is left.</summary>
        void DrawBossBar(Enemy boss, float left, float y, float width)
        {
            float frac = Mathf.Clamp01(boss.Health / boss.Def.maxHealth);
            Rect r = new Rect(left, y, Mathf.Min(width, 520f), 22f);
            Fill(r, BarBack);
            if (frac > 0f) Fill(new Rect(r.x, r.y, Mathf.Max(r.height, r.width * frac), r.height), BossColor);
            Shadowed(r, boss.ShownName.ToUpper() + "   LV " + boss.Level + "   " + Short(Mathf.CeilToInt(Mathf.Max(0f, boss.Health))), pillText);
        }

        /// <summary>
        /// A level tag over every machine near the robot, so the gap is seen before the
        /// fight: white is fair, yellow a stretch, red with a warning sign out of reach for
        /// now. Guarded caches say what their scrap is worth.
        /// </summary>
        void DrawLevelTags(float scale)
        {
            Camera cam = Camera.main;
            Collector robot = Collector.Instance;
            if (cam == null || robot == null) return;

            Balance.LevelGap rule = Balance.Data.levelGap;
            float reachSqr = rule.tagDistance * rule.tagDistance;
            Vector3 pos = robot.transform.position;

            for (int i = 0; i < Enemy.Active.Count; i++)
            {
                Enemy e = Enemy.Active[i];
                if (e.Def == null || e.Def.passive || e.Level <= 0 || e.IsDead) continue;
                if (e == shownBoss) continue; // its name and level are on the bar at the top
                Vector3 d = e.transform.position - pos;
                d.y = 0f;
                if (d.sqrMagnitude > reachSqr) continue;
                Vector3 sp = cam.WorldToScreenPoint(e.transform.position + Vector3.up * (e.Height + 0.95f));
                if (sp.z <= 0f || sp.x < 0f || sp.x > Screen.width) continue; // off the side: no tag piled up at the edge

                int gap = e.Gap;
                bool danger = gap >= rule.dangerGap;
                if (!tagHintGiven && gap >= rule.stretchGap)
                {
                    // Once per install, the first time a coloured tag is on screen: what the colours mean.
                    tagHintGiven = true;
                    if (PlayerPrefs.GetInt(TagHintKey, 0) == 0)
                    {
                        PlayerPrefs.SetInt(TagHintKey, 1);
                        Log(danger ? "Red level tag: too strong for now. Upgrade first." : "Yellow level tag: a tough fight. Red means too strong.");
                    }
                }
                string text = "LV " + e.Level;
                float iconRoom = danger ? 19f : 0f;
                float w = tagText.CalcSize(new GUIContent(text)).x + 16f + iconRoom;
                Rect r = new Rect(Mathf.Clamp(sp.x / scale - w * 0.5f, safeLeft, Mathf.Max(safeLeft, safeRight - w)), (Screen.height - sp.y) / scale - 11f, w, 22f);
                if (r.y < hudBottom || r.Overlaps(lowRect)) continue;
                Fill(r, danger ? DangerColor : PillColor);
                if (danger) Picture(new Rect(r.x + 6f, r.y + 3f, 16f, 16f), warningIcon);
                GUI.contentColor = Tint(danger ? Color.white : gap >= rule.stretchGap ? GoalColor : TextColor);
                GUI.Label(new Rect(r.x + iconRoom, r.y, r.width - iconRoom, r.height), text, tagText);
                GUI.contentColor = Color.white;
            }

            for (int i = 0; i < GuardedCache.Active.Count; i++)
            {
                GuardedCache cache = GuardedCache.Active[i];
                Vector3 d = cache.transform.position - pos;
                d.y = 0f;
                if (d.sqrMagnitude > reachSqr) continue;
                Vector3 sp = cam.WorldToScreenPoint(cache.transform.position + Vector3.up * 1.5f);
                if (sp.z <= 0f) continue;

                bool full = cache.Left > 0;
                string text = full ? "GUARDED SCRAP  x" + cache.Def.valueTimes.ToString("0.#") : "REFILL  " + Clock(cache.RefillSecondsLeft);
                float w = tagText.CalcSize(new GUIContent(text)).x + 16f;
                Rect r = new Rect(Mathf.Clamp(sp.x / scale - w * 0.5f, safeLeft, Mathf.Max(safeLeft, safeRight - w)), (Screen.height - sp.y) / scale - 11f, w, 22f);
                if (r.y < hudBottom || r.Overlaps(lowRect)) continue;
                Fill(r, PillColor);
                GUI.contentColor = Tint(full ? Balance.Data.guardedColor : DimText);
                GUI.Label(r, text, tagText);
                GUI.contentColor = Color.white;
            }
        }

        /// <summary>A yellow warning triangle, for the tag of a machine far above the robot's level.</summary>
        static Texture2D MakeWarning(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color fill = new Color(1f, 0.85f, 0.2f);
            Color mark = new Color(0.3f, 0.06f, 0.06f);
            float px = 2f / size;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) * px - 1f;
                    float v = (y + 0.5f) * px - 1f; // up
                    float halfWidth = (0.92f - v) / 1.8f; // the sides close in towards the top
                    float inside = Mathf.Min(Mathf.Min(halfWidth - Mathf.Abs(u), v + 0.88f), 0.92f - v);
                    bool onMark = (Mathf.Abs(u) < 0.13f && v > -0.2f && v < 0.42f) || (Mathf.Abs(u) < 0.14f && v > -0.62f && v < -0.36f);
                    Color c = onMark ? mark : fill;
                    c.a = Mathf.Clamp01(inside / px);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        // ---------- Bottom, on the dock: upgrades ----------

        void DrawUpgradePanel(PlayerStats stats, Wallet wallet, float left, float width, float bottom)
        {
            const float headerHeight = 40f;
            const float bannerHeight = 46f;
            const float bannerGap = 6f;
            float pw = Mathf.Min(width, 620f);
            // MEMORY appears beside UPGRADES once the first core has been earned.
            bool tabs = Memory.Unlocked;
            if (!tabs) memoryTab = false;
            int tiles = 0;
            for (int i = 0; i < Memory.Count; i++)
                if (Memory.Shown((Memory.Up)i)) tiles++;
            float ph = memoryTab
                ? headerHeight + MemoryNoteHeight + TileHeight * ((tiles + 1) / 2) + 6f
                : headerHeight + 8f + RowHeight * (PlayerStats.StatCount + 2 + (Memory.ForgeOpen ? 1 : 0) + (Sectors.CanTravel ? 1 : 0)) + 4f;
            Rect body = new Rect(left + (width - pw) * 0.5f, bottom - ph, pw, ph);

            // Folded down (1.3), the panel is one bar at the foot of the screen, so a tall robot shows on the dock.
            panelButtons.Clear();
            if (DockPanelFolded)
            {
                Rect bar = new Rect(body.x, bottom - headerHeight, pw, headerHeight);
                panelRect = bar;
                panelButtons.Add(bar);
                Fill(bar, HeaderColor);
                if (Press(bar, Strings.Get("dock.panel.show"), header)) DockPanelFolded = false;
                return;
            }

            // The ad offer sits on top of the panel.
            Ads ads = Ads.Instance;
            float extra = ads != null ? bannerHeight + bannerGap : 0f;
            panelRect = new Rect(body.x, body.y - extra, pw, ph + extra);
            if (ads != null) DrawAdBanner(ads, new Rect(body.x, panelRect.y, pw, bannerHeight));

            // A handle on top of the panel folds it down (1.3).
            Rect handle = new Rect(body.center.x - 40f, panelRect.y - 30f, 80f, 28f);
            panelButtons.Add(handle);
            Fill(handle, HeaderColor);
            if (Press(handle, Strings.Get("dock.panel.hide"), pillText)) DockPanelFolded = true;

            Fill(body, PanelColor);
            // LOGS (1.3): a button at the right end of the header from the first log on.
            float logsWidth = Story.Count > 0 ? Mathf.Max(104f, small.CalcSize(new GUIContent(Strings.Format("story.button", Story.Count, Story.Total))).x + 30f) : 0f;
            float tabsWidth = pw - logsWidth;
            if (logsWidth > 0f) DrawLogsButton(new Rect(body.x + tabsWidth, body.y, logsWidth, headerHeight));
            if (!tabs)
            {
                Fill(new Rect(body.x, body.y, tabsWidth, headerHeight), HeaderColor);
                GUI.Label(new Rect(body.x, body.y, tabsWidth, headerHeight), "UPGRADES", header);
            }
            else
            {
                // Two tabs: the one in front carries the header colour, the other sits back.
                // Each tab as wide as its words need (1.3): with LOGS beside them the halves no longer fit.
                string cores = Memory.Cores.ToString();
                GUIStyle tabText = header, countText = priceText;
                float labelWidth = 0f, countWidth = 0f, memoryNeeds = 0f, upgradesNeeds = 0f;
                for (int pass = 0; pass < 2; pass++)
                {
                    labelWidth = tabText.CalcSize(new GUIContent("MEMORY")).x;
                    countWidth = countText.CalcSize(new GUIContent(cores)).x;
                    memoryNeeds = labelWidth + 34f + countWidth + 18f;
                    upgradesNeeds = tabText.CalcSize(new GUIContent("UPGRADES")).x + 18f;
                    if (memoryNeeds + upgradesNeeds <= tabsWidth) break;
                    if (tabSmall == null) tabSmall = new GUIStyle(header) { fontSize = 19 };
                    if (countSmall == null) countSmall = new GUIStyle(priceText) { fontSize = Mathf.Max(14, priceText.fontSize - 4) };
                    tabText = tabSmall;
                    countText = countSmall;
                }
                float upgradesWidth = Mathf.Clamp(tabsWidth * 0.5f, upgradesNeeds, Mathf.Max(upgradesNeeds, tabsWidth - memoryNeeds));
                Rect upgradesTab = new Rect(body.x, body.y, upgradesWidth, headerHeight);
                Rect memoryRect = new Rect(body.x + upgradesWidth, body.y, tabsWidth - upgradesWidth, headerHeight);
                Fill(upgradesTab, memoryTab ? CardColor : HeaderColor);
                Fill(memoryRect, memoryTab ? HeaderColor : CardColor);
                panelButtons.Add(upgradesTab);
                panelButtons.Add(memoryRect);
                GUI.contentColor = Tint(memoryTab ? DimText : TextColor);
                if (Press(upgradesTab, "UPGRADES", tabText)) memoryTab = false;
                GUI.contentColor = Tint(memoryTab ? TextColor : DimText);
                float startX = memoryRect.center.x - (labelWidth + 10f + 20f + 4f + countWidth) * 0.5f;
                if (Press(memoryRect, "", tabText)) memoryTab = true;
                GUI.Label(new Rect(startX, memoryRect.y, labelWidth + 4f, headerHeight), "MEMORY", tabText);
                GUI.contentColor = Color.white;
                Picture(new Rect(startX + labelWidth + 10f, memoryRect.center.y - 10f, 20f, 20f), coreIcon);
                GUI.contentColor = Tint(CoreColor);
                GUI.Label(new Rect(startX + labelWidth + 34f, memoryRect.y, countWidth + 6f, headerHeight), cores, countText);
                GUI.contentColor = Color.white;
            }
            if (memoryTab)
            {
                DrawMemory(body, headerHeight);
                return;
            }

            float y = body.y + headerHeight + 8f;
            for (int i = 0; i < PlayerStats.StatCount; i++)
            {
                StatType type = (StatType)i;
                bool maxed = stats.IsMaxed(type);
                int cost = stats.Cost(type);

                if (DrawRow(y, StatColors[i], icons[i], stats.Level(type).ToString(),
                        StatLabels[i], stats.Level(type) + " / " + stats.LevelCap, ValueText(stats, type, maxed), GainColor,
                        maxed ? "MAX" : Short(cost), !maxed && wallet.Scrap >= cost))
                    stats.TryUpgrade(type);
                y += RowHeight;
            }

            // The dear one: each arm works on its own target.
            bool armsMaxed = stats.ArmsMaxed;
            if (DrawRow(y, ArmsColor, icons[4], stats.Arms.ToString(), "ARMS", stats.Arms + " / " + stats.MaxArms,
                    stats.Arms + (armsMaxed ? "" : "  >  " + (stats.Arms + 1)) + " targets at once", GainColor,
                    armsMaxed ? "MAX" : Short(stats.ArmCost), !armsMaxed && wallet.Scrap >= stats.ArmCost))
                stats.TryBuyArm();
            y += RowHeight;

            // A War Machine with everything at MAX: its scrap forges memory cores, dearer each time.
            if (Memory.ForgeOpen)
            {
                int price = Memory.ForgeCost;
                if (DrawRow(y, ForgeChipColor, coreIcon, "", "FORGE A CORE", Memory.Forged > 0 ? Memory.Forged + " forged" : "",
                        "+1 memory core, price rises", CoreColor, Short(price), wallet.Scrap >= price))
                    Memory.Forge();
                y += RowHeight;
            }

            DrawEvolveRow(stats, wallet, y);
            y += RowHeight;

            // TRAVEL (1.3): once a second sector is open, the other sector and a way there.
            if (Sectors.CanTravel)
            {
                int other = Sectors.Current == Sectors.Lab ? Sectors.Factory : Sectors.Lab;
                if (DrawRow(y, CoreColor, travelIcon, "", Strings.Get("sector.travel.name"), "", Sectors.Line(other), CoreColor, Strings.Get("sector.travel.button"), true))
                    travelOpen = true;
            }
        }

        // ---------- Back from a break: what the drones collected ----------

        Texture droneIcon, travelIcon;

        /// <summary>
        /// The away card. One clear number, the drones that earned it, how long they were out
        /// against how long they can stay out, and two buttons: double it for an ad, or take it.
        /// </summary>
        /// <summary>Over the dock, in the world: what the drones have put in the storage, and when it is full.</summary>
        void DrawStorage(float scale)
        {
            Camera cam = Camera.main;
            if (cam == null || HomeDock.Instance == null) return;
            Vector3 sp = cam.WorldToScreenPoint(HomeDock.Instance.transform.position + Vector3.up * 3.6f);
            if (sp.z <= 0f) return;
            bool full = Drones.StorageFull;
            int stored = Mathf.FloorToInt(Drones.Stored);
            string text = full ? Strings.Format("storage.full", Short(stored))
                : Strings.Format("storage.label", Short(stored), Short(Mathf.RoundToInt(Drones.StorageCapacity)));
            float w = Mathf.Min(barText.CalcSize(new GUIContent(text)).x + 24f, safeRight - safeLeft);
            Rect r = new Rect(Mathf.Clamp(sp.x / scale - w * 0.5f, safeLeft, safeRight - w), (Screen.height - sp.y) / scale - 14f, w, 28f);
            if (r.y < hudBottom || r.Overlaps(lowRect)) return;
            Fill(r, full ? GoalColor * 0.8f : PillColor);
            Shadowed(r, text, barText);
        }

        /// <summary>The free first drone arrives: one picture, one line, one button.</summary>
        void DrawDroneGift(float screenWidth, float screenHeight)
        {
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(0f, 0f, screenWidth, screenHeight), Texture2D.whiteTexture);
            GUI.color = old;

            float w = Mathf.Min(screenWidth - 28f, 380f);
            const float h = 318f;
            Rect card = new Rect((screenWidth - w) * 0.5f, (screenHeight - h) * 0.5f, w, h);
            Fill(card, new Color(PanelColor.r, PanelColor.g, PanelColor.b, 1f));
            Fill(new Rect(card.x, card.y, w, 46f), HeaderColor);
            GUI.Label(new Rect(card.x, card.y, w, 46f), Strings.Get("gift.title"), header);

            Rect stage = new Rect(card.x + 14f, card.y + 56f, w - 28f, 124f);
            Fill(stage, CardColor);
            const float pic = 116f;
            float bob = Mathf.Sin(Time.unscaledTime * 2.2f) * 3f;
            Picture(new Rect(stage.center.x - pic * 0.5f, stage.y + 4f + bob, pic, pic), droneIcon);

            GUI.contentColor = Tint(TextColor);
            GUI.Label(new Rect(card.x + 16f, card.y + 188f, w - 32f, 48f), Strings.Get("gift.line"), wrapped);
            GUI.contentColor = Color.white;

            GUI.backgroundColor = Tint(BuyColor);
            if (Press(new Rect(card.x + 18f, card.y + 246f, w - 36f, 56f), Strings.Get("gift.ok"), buy)) Drones.DismissGift();
            GUI.backgroundColor = Color.white;
        }

        /// <summary>Our own word about notifications, before the phone's prompt. No is final: it is not asked again.</summary>
        void DrawNotifyAsk(float screenWidth, float screenHeight)
        {
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(0f, 0f, screenWidth, screenHeight), Texture2D.whiteTexture);
            GUI.color = old;

            float w = Mathf.Min(screenWidth - 28f, 380f);
            const float h = 286f;
            Rect card = new Rect((screenWidth - w) * 0.5f, (screenHeight - h) * 0.5f, w, h);
            Fill(card, new Color(PanelColor.r, PanelColor.g, PanelColor.b, 1f));
            Fill(new Rect(card.x, card.y, w, 46f), HeaderColor);
            GUI.Label(new Rect(card.x, card.y, w, 46f), Strings.Get("notify.ask.title"), header);

            GUI.contentColor = Tint(TextColor);
            GUI.Label(new Rect(card.x + 16f, card.y + 58f, w - 32f, 96f), Strings.Get("notify.ask.line"), wrapped);
            GUI.contentColor = Color.white;

            GUI.backgroundColor = Tint(BuyColor);
            if (Press(new Rect(card.x + 18f, card.y + 162f, w - 36f, 56f), Strings.Get("notify.ask.yes"), buy)) Notifier.Answer(true);
            GUI.backgroundColor = Tint(CardColor);
            if (Press(new Rect(card.x + 18f, card.y + 226f, w - 36f, 44f), Strings.Get("notify.ask.no"), buy)) Notifier.Answer(false);
            GUI.backgroundColor = Color.white;
        }

        void DrawAway(float screenWidth, float screenHeight)
        {
            Drones drones = Drones.Instance;
            if (drones == null) return;
            int amount = Drones.AwayAmount;
            float capacity = Drones.StorageCapacity;
            float share = capacity > 0f ? Mathf.Clamp01(amount / capacity) : 1f;
            bool full = Drones.StorageFull || share >= 0.995f;

            Fill(new Rect(0f, 0f, screenWidth, screenHeight), new Color(0f, 0f, 0f, 0.72f));
            float w = Mathf.Min(screenWidth - 28f, 380f);
            const float h = 468f;
            Rect card = new Rect((screenWidth - w) * 0.5f, (screenHeight - h) * 0.5f, w, h);
            Fill(card, new Color(PanelColor.r, PanelColor.g, PanelColor.b, 1f));
            Fill(new Rect(card.x, card.y, w, 46f), HeaderColor);
            GUI.Label(new Rect(card.x, card.y, w, 46f), Strings.Get("away.title"), header);

            // The drones themselves, on a lit panel.
            Rect stage = new Rect(card.x + 14f, card.y + 56f, w - 28f, 124f);
            Fill(stage, CardColor);
            int count = Mathf.Max(1, Drones.Count);
            const float pic = 116f;
            float picsWidth = pic * count + 10f * (count - 1);
            for (int i = 0; i < count; i++)
            {
                float bob = Mathf.Sin(Time.unscaledTime * 2.2f + i * 1.9f) * 3f;
                Picture(new Rect(stage.center.x - picsWidth * 0.5f + i * (pic + 10f), stage.y + 4f + bob, pic, pic), droneIcon);
            }

            GUI.contentColor = Tint(TextColor);
            GUI.Label(new Rect(card.x, card.y + 188f, w, 24f), Strings.Get("away.collected"), centered);
            // The number, with the scrap icon, as big as anything in the game.
            string number = amount.ToString("N0");
            float numberWidth = bigNumber.CalcSize(new GUIContent(number)).x;
            const float nut = 38f;
            float startX = card.center.x - (nut + 8f + numberWidth) * 0.5f;
            Picture(new Rect(startX, card.y + 219f, nut, nut), scrapIcon);
            GUI.contentColor = Tint(GoalColor);
            GUI.Label(new Rect(startX + nut + 8f, card.y + 212f, numberWidth + 6f, 52f), number, bigNumber);
            GUI.contentColor = Tint(TextColor);
            GUI.Label(new Rect(card.x, card.y + 264f, w, 24f), Strings.Get("away.while"), centered);

            // How long they were out, against how long they can stay out.
            Rect timeBar = new Rect(card.x + 30f, card.y + 298f, w - 60f, 10f);
            Fill(timeBar, BarBack);
            Fill(new Rect(timeBar.x, timeBar.y, Mathf.Max(timeBar.height, timeBar.width * share), timeBar.height), full ? GoalColor : PodColor);
            GUI.contentColor = Tint(full ? GoalColor : DimText);
            GUI.Label(new Rect(card.x, card.y + 311f, w, 20f),
                full ? Strings.Get("away.storage.full") : Strings.Format("away.storage.part", Mathf.RoundToInt(share * 100f) + "%"), tinyCentered);
            GUI.contentColor = Color.white;

            // Double it: the button the eye lands on.
            bool canDouble = Ads.Instance != null && Ads.Available;
            GUI.enabled = canDouble;
            GUI.backgroundColor = Tint(canDouble ? BuyColor : CannotBuyColor);
            Rect twice = new Rect(card.x + 18f, card.y + 342f, w - 36f, 62f);
            if (Press(twice, canDouble ? (Ads.Skipped ? "CLAIM: x2   +" : "WATCH AD: x2   +") + Short(amount * 2) : "LOADING AD...", buy)) drones.CollectDouble();
            GUI.enabled = true;
            GUI.backgroundColor = Tint(CardColor);
            if (Press(new Rect(card.x + 18f, card.y + 412f, w - 36f, 44f), "COLLECT  +" + Short(amount), buy)) drones.Collect();
            GUI.backgroundColor = Color.white;
        }

        static string HoursText(float hours)
        {
            int minutes = Mathf.RoundToInt(hours * 60f);
            if (minutes < 60) return minutes + " min";
            return minutes % 60 == 0 ? (minutes / 60) + " h" : (minutes / 60) + " h " + (minutes % 60) + " min";
        }

        // ---------- On the dock: MEMORY, what cores buy ----------

        const float MemoryNoteHeight = 38f;
        const float TileHeight = 54f;
        static readonly Color CoreColor = new Color(0.35f, 0.9f, 1f);
        /// <summary>Behind the core on the FORGE A CORE row: dark, so the bright chip stands out.</summary>
        static readonly Color ForgeChipColor = new Color(0.05f, 0.3f, 0.42f);
        static readonly Color PodColor = new Color(0.2f, 0.7f, 0.85f);
        bool memoryTab;

        /// <summary>The MEMORY tab: one line saying what it is, then a tile for each upgrade, two across.</summary>
        void DrawMemory(Rect body, float headerHeight)
        {
            Rect note = new Rect(body.x + 10f, body.y + headerHeight, body.width - 20f, MemoryNoteHeight);
            GUI.contentColor = Tint(CoreColor);
            // Finished sectors (1.3): their bonus is permanent, so it is listed here.
            int cleared = Sectors.ClearedBonusPercent;
            GUI.Label(note, cleared > 0 ? Strings.Format("memory.cleared", cleared) : "These stay with you forever.", small);
            GUI.contentColor = Color.white;

            // Once a day: a core for an ad.
            if (Memory.DailyCoreReady)
            {
                string text = (Ads.Skipped ? "CLAIM" : "WATCH AD") + ": +1 CORE";
                float bw = topButton.CalcSize(new GUIContent(text)).x + 20f;
                Rect button = new Rect(note.xMax - bw, note.y + 5f, bw, note.height - 10f);
                bool available = Ads.Available;
                if (available) panelButtons.Add(button);
                GUI.enabled = available;
                GUI.backgroundColor = Tint(available ? HeaderColor : CannotBuyColor);
                if (Press(button, available ? text : "LOADING AD...", topButton)) Memory.WatchDailyCore();
                GUI.backgroundColor = Color.white;
                GUI.enabled = true;
            }

            const float gap = 6f;
            float tileWidth = (body.width - 16f - gap) * 0.5f;
            float top = body.y + headerHeight + MemoryNoteHeight;
            int slot = 0;
            for (int i = 0; i < Memory.Count; i++)
            {
                Memory.Up up = (Memory.Up)i;
                if (!Memory.Shown(up)) continue;
                Rect tile = new Rect(body.x + 8f + (slot % 2) * (tileWidth + gap), top + (slot / 2) * TileHeight, tileWidth, TileHeight - 6f);
                slot++;
                if (DrawMemoryTile(tile, up)) Memory.Buy(up);
            }
        }

        /// <summary>One MEMORY upgrade: name, what the next level gives, a pip for each level and the price in cores.</summary>
        bool DrawMemoryTile(Rect tile, Memory.Up up)
        {
            const float buttonWidth = 56f;
            Fill(tile, CardColor);
            bool maxed = Memory.Maxed(up);
            bool canBuy = Memory.CanBuy(up);
            float textWidth = tile.width - buttonWidth - 16f;

            GUI.Label(new Rect(tile.x + 8f, tile.y + 2f, textWidth, 20f), Memory.Name(up), tileName);
            GUI.contentColor = Tint(maxed ? DimText : GainColor);
            GUI.Label(new Rect(tile.x + 8f, tile.y + 18f, textWidth, 20f), Memory.Detail(up), tiny);
            GUI.contentColor = Color.white;

            // A pip for each level: lit when bought.
            int levels = Memory.MaxLevel(up);
            int level = Memory.Level(up);
            // (Plain rectangles: the rounded fill cannot be drawn this small.)
            if (Event.current.type == EventType.Repaint)
            {
                for (int i = 0; i < levels; i++)
                {
                    GUI.color = Tint(i < level ? CoreColor : CannotBuyColor);
                    GUI.DrawTexture(new Rect(tile.x + 8f + i * 15f, tile.yMax - 8f, 12f, 4f), Texture2D.whiteTexture);
                }
                GUI.color = Color.white;
            }

            Rect button = new Rect(tile.xMax - buttonWidth - 5f, tile.y + 5f, buttonWidth, tile.height - 10f);
            if (canBuy) panelButtons.Add(button);
            GUI.enabled = canBuy;
            GUI.backgroundColor = Tint(canBuy ? BuyColor : CannotBuyColor);
            bool pressed = Press(button, maxed ? "MAX" : "", topButton);
            GUI.backgroundColor = Color.white;
            if (!maxed)
            {
                string cost = Memory.Cost(up).ToString();
                float costWidth = tilePrice.CalcSize(new GUIContent(cost)).x;
                float startX = button.center.x - (16f + 4f + costWidth) * 0.5f;
                Picture(new Rect(startX, button.center.y - 8f, 16f, 16f), coreIcon);
                GUI.Label(new Rect(startX + 20f, button.y, costWidth + 4f, button.height), cost, tilePrice);
            }
            GUI.enabled = true;
            return pressed;
        }

        /// <summary>A memory core: a bright chip stood on its corner, so it never reads as scrap.</summary>
        static Texture2D MakeCore(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color rim = new Color(0.05f, 0.3f, 0.42f);
            Color face = new Color(0.2f, 0.8f, 0.95f);
            Color shine = new Color(0.8f, 1f, 1f);
            float px = 2f / size;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) * px - 1f;
                    float v = (y + 0.5f) * px - 1f;
                    float d = Mathf.Abs(u) + Mathf.Abs(v); // a square on its corner
                    Color c = Color.Lerp(face, shine, Mathf.Clamp01(v * 0.8f + 0.25f)); // lit from above
                    if (d > 0.74f) c = rim;
                    else if (d > 0.3f && d < 0.42f) c = rim;      // the etched ring
                    else if (d <= 0.3f) c = Color.white;          // the lit heart
                    c.a = Mathf.Clamp01((0.96f - d) / px);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        // ---------- Rewarded ads: always an offer, never an interruption ----------

        /// <summary>One line above the upgrades: double the load just banked, or start / climb the boost.</summary>
        void DrawAdBanner(Ads ads, Rect r)
        {
            Fill(r, PanelColor);

            int haul = ads.HaulOffer;
            string text;
            string verb = Ads.Skipped ? "CLAIM" : "WATCH AD";
            string button = verb;
            // The button says what the ad does to the player's own total: "x2.5 > x3".
            string step = "x" + ads.Multiplier.ToString("0.#") + " > x" + ads.NextMultiplier.ToString("0.#");
            if (haul > 0)
            {
                // The offer runs out: its backing shrinks away.
                Fill(new Rect(r.x, r.y, Mathf.Max(r.height, r.width * ads.HaulOfferFraction), r.height), GoalColor * 0.45f);
                text = "BONUS HAUL  +" + Short(haul);
            }
            else if (ads.BoostActive)
            {
                text = "BOOST  " + Clock(ads.BoostSecondsLeft);
                button = ads.BoostAtTop ? "REFILL" : verb + ": " + step;
            }
            else
            {
                text = "BOOST  5:00";
                button = verb + ": " + step;
            }
            float buttonWidth = Mathf.Max(118f, buy.CalcSize(new GUIContent(button)).x + 22f);

            GUI.contentColor = Tint(GoalColor);
            GUI.Label(new Rect(r.x + 14f, r.y, r.width - buttonWidth - 24f, r.height), text, bannerText);
            GUI.contentColor = Color.white;

            GUI.backgroundColor = Tint(HeaderColor);
            Rect buttonRect = new Rect(r.xMax - buttonWidth - 6f, r.y + 6f, buttonWidth, r.height - 12f);
            // No ad loaded: the button stays but cannot be pressed, and the thumb passes through it.
            bool available = Ads.Available;
            if (available) panelButtons.Add(buttonRect);
            else
            {
                // It waits, greyed out, and comes alive when an ad has loaded.
                button = "LOADING AD...";
                GUI.backgroundColor = Tint(CannotBuyColor);
            }
            GUI.enabled = available;
            bool pressed = Press(buttonRect, button, available ? buy : topButton);
            GUI.enabled = true;
            GUI.backgroundColor = Color.white;
            if (!pressed) return;

            if (haul > 0) ads.WatchHaul();
            else ads.WatchBoost();
        }

        /// <summary>Beside the scrap counter while a boost runs.</summary>
        /// <summary>One colour per rung of the boost ladder, cool to hot, so a climb is seen at a glance.</summary>
        static readonly Color[] BoostColors =
        {
            new Color(0.25f, 0.7f, 0.4f),   // +0.5: green
            new Color(0.2f, 0.55f, 0.95f),  // +1: blue
            new Color(0.6f, 0.4f, 0.95f),   // +1.5: violet
            new Color(1f, 0.45f, 0.15f)     // +2: hot orange
        };

        /// <summary>Under the status rows at the right while a boost runs.</summary>
        void DrawBoostPill(Ads ads, float right, float y)
        {
            // The player's live total. With a boost running it carries the timer.
            string text = "SCRAP x" + ads.Multiplier.ToString("0.#") + (ads.BoostActive ? "  " + Clock(ads.BoostSecondsLeft) : "");
            float w = ads.BoostActive ? 112f : 76f;
            Rect r = new Rect(right - w, y, w, 24f);
            Fill(r, ads.BoostActive ? BoostColors[Mathf.Clamp(ads.BoostLevel, 0, BoostColors.Length - 1)] : new Color(0.3f, 0.36f, 0.46f));
            Shadowed(r, text, pillText);
        }

        static readonly Color StreakColor = new Color(0.62f, 0.47f, 0.12f);

        /// <summary>The daily streak bonus, always a percentage: under the multiplier at the right.</summary>
        void DrawStreakPill(float right, float y)
        {
            Rect r = new Rect(right - 52f, y, 52f, 24f);
            Fill(r, StreakColor);
            Shadowed(r, Strings.Format("streak.label", Streak.Percent), pillText);
        }

        /// <summary>The same place, or under the boost when both run.</summary>
        void DrawSurgePill(float right, float y)
        {
            Rect r = new Rect(right - 104f, y, 104f, 24f);
            Fill(r, SurgeColor);
            Shadowed(r, "DMG x3  " + Clock(SupplyDrop.SurgeSecondsLeft), pillText);
        }

        /// <summary>While the robot is in the Frenzy Room: its level and how many machines are left.</summary>
        void DrawFrenzyPill(FrenzyRoom frenzy, float right, float y)
        {
            Rect r = new Rect(right - 132f, y, 132f, 24f);
            Fill(r, BossColor);
            Shadowed(r, frenzy.Cleared ? "STAGE CLEARED" : "STAGE " + FrenzyRoom.Stage + "   " + frenzy.Left + " LEFT", pillText);
        }

        /// <summary>
        /// At the Frenzy Room's door: the room's level against the robot's, what is inside and
        /// what is at stake. The game waits while it is up.
        /// </summary>
        void DrawFrenzyCard(FrenzyRoom frenzy, PlayerStats stats, Collector collector, float screenWidth, float screenHeight)
        {
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(0f, 0f, screenWidth, screenHeight), Texture2D.whiteTexture);
            GUI.color = old;

            float w = Mathf.Min(screenWidth - 40f, 360f);
            if (frenzy.ClearCardUp)
            {
                DrawFrenzyClear(frenzy, new Rect((screenWidth - w) * 0.5f, screenHeight * 0.5f - 150f, w, 300f));
                return;
            }
            Rect card = new Rect((screenWidth - w) * 0.5f, screenHeight * 0.5f - 211f, w, 422f);
            Fill(card, new Color(PanelColor.r, PanelColor.g, PanelColor.b, 1f));
            Fill(new Rect(card.x, card.y, w, 46f), BossColor);
            GUI.Label(new Rect(card.x, card.y, w, 46f), "FRENZY ROOM   STAGE " + FrenzyRoom.Stage, header);

            // The two levels side by side, the room's in the colour its tags will wear.
            int gap = frenzy.Level - stats.RobotLevel;
            Balance.LevelGap rule = Balance.Data.levelGap;
            Color roomColor = gap >= rule.dangerGap ? new Color(1f, 0.35f, 0.3f) : gap >= rule.stretchGap ? GoalColor : TextColor;
            float half = (w - 52f) * 0.5f;
            Rect roomBox = new Rect(card.x + 20f, card.y + 58f, half, 64f);
            Rect youBox = new Rect(roomBox.xMax + 12f, roomBox.y, half, 64f);
            Fill(roomBox, CardColor);
            Fill(youBox, CardColor);
            GUI.contentColor = Tint(DimText);
            GUI.Label(new Rect(roomBox.x, roomBox.y + 4f, half, 20f), "MACHINES", centered);
            GUI.Label(new Rect(youBox.x, youBox.y + 4f, half, 20f), "YOU", centered);
            GUI.contentColor = Tint(roomColor);
            GUI.Label(new Rect(roomBox.x, roomBox.y + 22f, half, 38f), "LEVEL " + frenzy.Level, header);
            GUI.contentColor = Tint(TextColor);
            GUI.Label(new Rect(youBox.x, youBox.y + 22f, half, 38f), "LEVEL " + stats.RobotLevel, header);

            string verdict = gap >= rule.dangerGap ? "Far too strong for now" : gap >= rule.stretchGap ? "A hard fight" : "A fair fight";
            GUI.contentColor = Tint(roomColor);
            GUI.Label(new Rect(card.x, card.y + 128f, w, 22f), verdict, centered);
            GUI.contentColor = Tint(DimText);
            GUI.Label(new Rect(card.x, card.y + 152f, w, 22f), frenzy.Left + " MACHINES LEFT   " + (frenzy.BossLeft ? "BOSS: " + frenzy.BossName.ToUpper() : "BOSS DESTROYED"), centered);

            // What a clear pays, and what comes back after it.
            GUI.contentColor = Tint(GoalColor);
            GUI.Label(new Rect(card.x, card.y + 178f, w, 22f), "CLEAR REWARD  +" + Short(FrenzyRoom.RewardOnOffer) + " SCRAP", centered);
            // The scrap in here is richer, and lies in gold: said in that gold.
            float dropFactor = Balance.Data.frenzy.dropFactor;
            if (dropFactor > 1.001f)
            {
                GUI.contentColor = Tint(Pickup.GoldenColor);
                GUI.Label(new Rect(card.x + 12f, card.y + 200f, w - 24f, 22f),
                    Mathf.Abs(dropFactor - 2f) < 0.01f ? "Machines here drop double scrap."
                        : "Machines here drop " + Mathf.RoundToInt((dropFactor - 1f) * 100f) + "% richer scrap.", centered);
            }
            GUI.contentColor = Tint(DimText);
            GUI.Label(new Rect(card.x + 12f, card.y + 222f, w - 24f, 22f), "Clear it and it comes back one level stronger.", centered);
            if (FrenzyRoom.BestStage > 0)
                GUI.Label(new Rect(card.x, card.y + 244f, w, 20f), "BEST: STAGE " + FrenzyRoom.BestStage + " CLEARED", tinyCentered);

            // The stake, in the colour of a warning, with what is in the tank right now.
            GUI.contentColor = Tint(new Color(1f, 0.45f, 0.4f));
            GUI.Label(new Rect(card.x + 12f, card.y + 268f, w - 24f, 22f), "Destroyed inside, the scrap you carry is lost.", centered);
            GUI.contentColor = Tint(DimText);
            GUI.Label(new Rect(card.x, card.y + 290f, w, 22f),
                collector.Carried > 0 ? "You carry " + collector.CarriedValue.ToString("N0") + " scrap. You can leave at any time." : "Your tank is empty. You can leave at any time.", centered);
            GUI.contentColor = Color.white;

            GUI.backgroundColor = Tint(BuyColor);
            if (Press(new Rect(card.x + 20f, card.y + 320f, w - 40f, 44f), "ENTER", buy)) frenzy.Accept();
            GUI.backgroundColor = Tint(CardColor);
            if (Press(new Rect(card.x + 20f, card.y + 370f, w - 40f, 40f), "NOT NOW", buy)) frenzy.Decline();
            GUI.backgroundColor = Color.white;
        }

        /// <summary>The room is cleared: what it paid, the offer to take it again for an ad, and the stage that comes back.</summary>
        void DrawFrenzyClear(FrenzyRoom frenzy, Rect card)
        {
            float w = card.width;
            Fill(card, new Color(PanelColor.r, PanelColor.g, PanelColor.b, 1f));
            Fill(new Rect(card.x, card.y, w, 46f), BossColor);
            GUI.Label(new Rect(card.x, card.y, w, 46f), "STAGE " + frenzy.ClearedStage + " CLEARED", header);

            GUI.contentColor = Tint(GoalColor);
            GUI.Label(new Rect(card.x, card.y + 58f, w, 38f), "+" + frenzy.ClearReward.ToString("N0") + " SCRAP", header);
            GUI.contentColor = Tint(DimText);
            GUI.Label(new Rect(card.x, card.y + 96f, w, 22f), "Scrap and a golden crate, paid into your wallet.", centered);
            GUI.contentColor = Tint(TextColor);
            GUI.Label(new Rect(card.x, card.y + 128f, w, 24f), "NEXT: STAGE " + FrenzyRoom.Stage + "   MACHINES LEVEL " + frenzy.NextLevel, centered);
            GUI.contentColor = Tint(DimText);
            GUI.Label(new Rect(card.x, card.y + 152f, w, 20f), "It moves in when you have left the room.", tinyCentered);
            GUI.contentColor = Color.white;

            bool canDouble = Ads.Instance != null && Ads.Available && !frenzy.ClearDoubled;
            GUI.backgroundColor = Tint(canDouble ? BuyColor : CannotBuyColor);
            GUI.enabled = canDouble;
            if (Press(new Rect(card.x + 20f, card.y + 182f, w - 40f, 52f), (Ads.Skipped ? "CLAIM: x2 REWARD" : "WATCH AD: x2 REWARD"), buy)) frenzy.DoubleClear();
            GUI.enabled = true;
            GUI.backgroundColor = Tint(CardColor);
            if (Press(new Rect(card.x + 20f, card.y + 242f, w - 40f, 44f), "CONTINUE", buy)) frenzy.CloseClearCard();
            GUI.backgroundColor = Color.white;
        }

        /// <summary>
        /// The offers that turn up in the field: the timer or reward over the supply pad, the
        /// one button that appears while the robot stands on a loaded pad, and the flash
        /// offer at the left edge.
        /// </summary>
        void DrawSupply(SupplyDrop drop, float scale, float left, float width, float top, float bottom)
        {
            string verb = Strings.Get(Ads.Skipped ? "drop.verb.claim" : "drop.verb.ad");

            // Over the pad, in the world: what is waiting, or how long until the next drone.
            Camera cam = Camera.main;
            if (cam != null)
            {
                Vector3 sp = cam.WorldToScreenPoint(SupplyDrop.PadPosition + Vector3.up * 3.2f);
                if (sp.z > 0f)
                {
                    bool ready = drop.PadReady;
                    string text = ready ? drop.PadLabel : Strings.Format("drop.next", Clock(drop.PadSecondsLeft));
                    // As wide as its words, and never off the side of the screen.
                    float w = Mathf.Min(barText.CalcSize(new GUIContent(text)).x + 24f, safeRight - safeLeft);
                    Rect r = new Rect(Mathf.Clamp(sp.x / scale - w * 0.5f, safeLeft, safeRight - w), (Screen.height - sp.y) / scale - 14f, w, 28f);
                    if (r.y >= hudBottom && !r.Overlaps(lowRect))
                    {
                        Fill(r, ready ? drop.PadColor * 0.75f : PillColor);
                        Shadowed(r, text, barText);
                    }
                }
            }

            // Standing on a loaded pad: one button, just above the load bar.
            if (drop.PadReady && drop.PlayerOnPad)
            {
                float w = Mathf.Min(width, 220f);
                float y = (Portrait ? top + (bottom - top) * 0.68f : bottom - 62f) - 62f;
                Rect button = new Rect(left + (width - w) * 0.5f, y, w, 48f);
                if (Ads.Available)
                {
                    claimRect = button;
                    GUI.backgroundColor = Tint(drop.PadColor * 0.9f);
                    if (Press(claimRect, verb + "   " + drop.PadShort, buy)) drop.ClaimPad();
                }
                else
                {
                    // No ad loaded yet: the button waits, greyed out, and the thumb passes through it.
                    GUI.backgroundColor = Tint(CannotBuyColor);
                    GUI.enabled = false;
                    GUI.Button(button, Strings.Get("drop.loading"), buy);
                    GUI.enabled = true;
                }
                GUI.backgroundColor = Color.white;
            }

            // The flash offer: a small card on the left that runs out.
            if (drop.FlashActive && !HomeDock.PlayerInRange && Ads.Available)
            {
                // A small square with the reward's icon that swells and shrinks to catch the eye,
                // the amount under it and a line that runs out.
                const float size = 56f;
                flashRect = new Rect(left, top + (bottom - top) * 0.36f, size + 16f, size + 40f);
                float beat = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 6f);
                Vector2 mid = new Vector2(flashRect.x + flashRect.width * 0.5f, flashRect.y + 8f + size * 0.5f);
                Rect button = new Rect(mid.x - size * beat * 0.5f, mid.y - size * beat * 0.5f, size * beat, size * beat);
                GUI.backgroundColor = Tint(drop.FlashColor * 0.9f);
                if (Press(button, GUIContent.none, buy)) drop.ClaimFlash();
                GUI.backgroundColor = Color.white;

                Texture picture = drop.FlashReward == SupplyDrop.Reward.Surge ? icons[(int)StatType.Damage] : scrapIcon;
                float inner = size * beat * 0.62f;
                if (picture != null)
                    Picture(new Rect(mid.x - inner * 0.5f, mid.y - inner * 0.5f, inner, inner), picture);

                Shadowed(new Rect(flashRect.x, flashRect.y + size + 12f, flashRect.width, 20f), drop.FlashShort, pillText);
                Fill(new Rect(flashRect.x + 8f, flashRect.yMax - 6f, Mathf.Max(6f, size * drop.FlashFraction), 5f), drop.FlashColor);
            }
        }

        /// <summary>
        /// Settings: music, restoring purchases, and erasing the save. Erasing takes two
        /// taps, so a thumb cannot wipe hours of play by accident.
        /// </summary>
        void DrawSettings(PlayerStats stats, Wallet wallet, float screenWidth, float screenHeight)
        {
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(0f, 0f, screenWidth, screenHeight), Texture2D.whiteTexture);
            GUI.color = old;

            const float rowHeight = 64f;
            float w = Mathf.Min(screenWidth - 24f, 430f);
            // Erasing the save is a testing tool: it is in the editor and in development builds only.
            bool testing = Application.isEditor || Debug.isDebugBuild;
            bool store = Shop.Instance != null;
            bool choices = Privacy.CanReopen;
            float h = 46f + 12f + rowHeight * (6 + (Rating.CanEmail ? 1 : 0) + (store ? 1 : 0) + (choices ? 1 : 0) + (testing ? 1 : 0)) + 30f + 64f;
            Rect card = new Rect((screenWidth - w) * 0.5f, (screenHeight - h) * 0.5f, w, h);
            Fill(card, PanelColor);
            Fill(new Rect(card.x, card.y, w, 46f), HeaderColor);
            GUI.Label(new Rect(card.x, card.y, w, 46f), "SETTINGS", header);

            float y = card.y + 58f;

            bool musicOn = !MusicPlayer.Muted;
            if (SettingsRow(card, y, "MUSIC", musicOn ? "Playing" : "Off", musicOn ? "ON" : "OFF", musicOn ? BuyColor : CannotBuyColor))
                MusicPlayer.Muted = musicOn;
            y += rowHeight;

            bool soundOn = Sfx.Enabled;
            if (SettingsRow(card, y, "SOUND", soundOn ? "Effects on" : "Off", soundOn ? "ON" : "OFF", soundOn ? BuyColor : CannotBuyColor))
                Sfx.Enabled = !soundOn;
            y += rowHeight;

            bool hapticsOn = Haptics.Enabled;
            if (SettingsRow(card, y, "HAPTICS", hapticsOn ? "Taps you can feel" : "Off", hapticsOn ? "ON" : "OFF", hapticsOn ? BuyColor : CannotBuyColor))
            {
                Haptics.Enabled = !hapticsOn;
                Haptics.Medium();
            }
            y += rowHeight;

            if (store)
            {
                if (SettingsRow(card, y, "PURCHASES", "Get back what you bought before", "RESTORE", HeaderColor))
                    Shop.Instance.Restore();
                y += rowHeight;
            }

            bool notifyOn = Notifier.On && !Notifier.BlockedByPhone;
            if (SettingsRow(card, y, Strings.Get("settings.notify.name"),
                    Strings.Get(Notifier.BlockedByPhone ? "settings.notify.blocked" : notifyOn ? "settings.notify.on" : "settings.notify.off"),
                    notifyOn ? "ON" : "OFF", notifyOn ? BuyColor : CannotBuyColor))
                Notifier.Toggle();
            y += rowHeight;

            bool statsOn = Telemetry.Enabled;
            if (SettingsRow(card, y, "PLAY STATISTICS", statsOn ? "Anonymous, helps improve the game" : "Nothing is sent", statsOn ? "ON" : "OFF", statsOn ? BuyColor : CannotBuyColor))
                Telemetry.Enabled = !statsOn;
            y += rowHeight;

            // Only for players who were shown Google's consent form: lets them change their answer.
            if (choices)
            {
                if (SettingsRow(card, y, "PRIVACY CHOICES", "Change your ad and data consent", "OPEN", HeaderColor))
                {
                    settingsOpen = false;
                    Privacy.Reopen();
                }
                y += rowHeight;
            }

            if (SettingsRow(card, y, "RATE ROBOVORE", "Write a review on the App Store", "RATE", HeaderColor))
                Rating.OpenReviewPage();
            y += rowHeight;

            if (Rating.CanEmail)
            {
                if (SettingsRow(card, y, "SEND FEEDBACK", "Email us what to fix", "EMAIL", HeaderColor))
                    Rating.SendFeedback();
                y += rowHeight;
            }

            bool armed = Time.unscaledTime < eraseArmedUntil;
            if (testing && SettingsRow(card, y, "ERASE PROGRESS", armed ? "Tap again to erase everything" : "Start again from the first vacuum",
                    armed ? "SURE?" : "ERASE", new Color(0.8f, 0.25f, 0.25f)))
            {
                if (armed)
                {
                    stats.ResetAll();
                    wallet.ResetAll();
                    Earnings.Reset();
                    Streak.Reset();
                    SupplyDrop.ResetWaits();
                    if (Shop.Instance != null) Shop.Instance.ResetAll();
                    Balance.ResetProgress();
                    eraseArmedUntil = -1f;
                    settingsOpen = false;
                }
                else eraseArmedUntil = Time.unscaledTime + 4f;
            }
            if (testing) y += rowHeight;

            GUI.contentColor = Tint(DimText);
            GUI.Label(new Rect(card.x, y, w, 22f), "ROBOVORE   v" + Application.version, centered);
            GUI.contentColor = Color.white;

            GUI.backgroundColor = Tint(CardColor);
            if (Press(new Rect(card.x + 20f, y + 30f, w - 40f, 46f), "CLOSE", buy)) settingsOpen = false;
            GUI.backgroundColor = Color.white;
        }

        /// <summary>One line of the settings card: a name, a note under it and a button. True when the button is pressed.</summary>
        /// <summary>Every button on the HUD goes through here, so each press makes the same soft click.</summary>
        static bool Press(Rect r, string text, GUIStyle style)
        {
            if (!GUI.Button(r, text, style)) return false;
            Sfx.Play(Sfx.Id.Tap);
            return true;
        }

        static bool Press(Rect r, GUIContent content, GUIStyle style)
        {
            if (!GUI.Button(r, content, style)) return false;
            Sfx.Play(Sfx.Id.Tap);
            return true;
        }

        bool SettingsRow(Rect card, float y, string name, string note, string button, Color buttonColor)
        {
            Rect row = new Rect(card.x + 8f, y, card.width - 16f, 58f);
            Fill(row, CardColor);
            GUI.Label(new Rect(row.x + 12f, row.y + 4f, row.width - 130f, 26f), name, label);
            GUI.contentColor = Tint(DimText);
            GUI.Label(new Rect(row.x + 12f, row.y + 30f, row.width - 130f, 22f), note, small);
            GUI.contentColor = Color.white;

            GUI.backgroundColor = Tint(buttonColor);
            bool pressed = Press(new Rect(row.xMax - 114f, row.y + 8f, 106f, row.height - 16f), button, buy);
            GUI.backgroundColor = Color.white;
            return pressed;
        }

        /// <summary>
        /// "Enjoying Robovore?", and after a "Not really" the one line that asks what to fix.
        /// A small card in the middle of the screen; the rest is dimmed and takes no taps.
        /// </summary>
        void DrawRating(float screenWidth, float screenHeight)
        {
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(0f, 0f, screenWidth, screenHeight), Texture2D.whiteTexture);
            GUI.color = old;

            bool asking = Rating.Showing == Rating.Stage.Ask;
            float w = Mathf.Min(screenWidth - 40f, 340f);
            Rect card = new Rect((screenWidth - w) * 0.5f, screenHeight * 0.5f - 70f, w, 140f);
            Fill(card, new Color(PanelColor.r, PanelColor.g, PanelColor.b, 1f));
            Fill(new Rect(card.x, card.y, w, 46f), HeaderColor);
            GUI.Label(new Rect(card.x, card.y, w, 46f), asking ? "Enjoying Robovore?" : "Tell us what to fix", header);

            float half = (w - 52f) * 0.5f;
            Rect first = new Rect(card.x + 20f, card.y + 66f, half, 54f);
            Rect second = new Rect(first.xMax + 12f, first.y, half, 54f);
            if (asking)
            {
                GUI.backgroundColor = Tint(BuyColor);
                if (Press(first, "YES", buy)) Rating.Answer(true);
                GUI.backgroundColor = Tint(CardColor);
                if (Press(second, "NOT REALLY", buy)) Rating.Answer(false);
            }
            else
            {
                // With no support address set there is only the way out.
                if (Rating.CanEmail)
                {
                    GUI.backgroundColor = Tint(BuyColor);
                    if (Press(first, "SEND EMAIL", buy)) Rating.SendFeedback();
                }
                GUI.backgroundColor = Tint(CardColor);
                if (Press(Rating.CanEmail ? second : new Rect(first.x, first.y, w - 40f, 54f), "CLOSE", buy)) Rating.Close();
            }
            GUI.backgroundColor = Color.white;
        }

        /// <summary>
        /// Missions: today's three, then the goals nearest to done. A finished one is claimed
        /// with one tap; after that the same button offers the reward again for an ad.
        /// </summary>
        void DrawMissions(float screenWidth, float screenHeight)
        {
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(0f, 0f, screenWidth, screenHeight), Texture2D.whiteTexture);
            GUI.color = old;

            const float rowHeight = 64f;
            System.Collections.Generic.List<Missions.Entry> dailies = Missions.Dailies;
            System.Collections.Generic.List<Missions.Entry> goals = Missions.ShownGoals(4);
            float w = Mathf.Min(screenWidth - 24f, 430f);
            float h = 46f + 10f + 26f + rowHeight * dailies.Count + 4f + (goals.Count > 0 ? 26f + rowHeight * goals.Count : 0f) + 8f + 46f + 14f;
            Rect card = new Rect((screenWidth - w) * 0.5f, (screenHeight - h) * 0.5f, w, h);
            Fill(card, PanelColor);
            Fill(new Rect(card.x, card.y, w, 46f), HeaderColor);
            GUI.Label(new Rect(card.x, card.y, w, 46f), "MISSIONS", header);

            float y = card.y + 56f;
            MissionHeading(card, y, "TODAY", "NEW IN " + LongClock(Missions.SecondsToMidnight));
            y += 26f;
            for (int i = 0; i < dailies.Count; i++, y += rowHeight) MissionRow(card, y, dailies[i]);
            y += 4f;

            if (goals.Count > 0)
            {
                MissionHeading(card, y, "GOALS", Missions.GoalsClaimed + " / " + Missions.Goals.Count + " DONE");
                y += 26f;
                for (int i = 0; i < goals.Count; i++, y += rowHeight) MissionRow(card, y, goals[i]);
            }

            GUI.backgroundColor = Tint(CardColor);
            if (Press(new Rect(card.x + 20f, y + 8f, w - 40f, 46f), "CLOSE", buy))
            {
                missionsOpen = false;
                Missions.Closed();
            }
            GUI.backgroundColor = Color.white;
        }

        void MissionHeading(Rect card, float y, string name, string note)
        {
            GUI.Label(new Rect(card.x + 20f, y, card.width - 40f, 24f), name, small);
            GUI.contentColor = Tint(DimText);
            GUI.Label(new Rect(card.x + 20f, y, card.width - 40f, 24f), note, smallRight);
            GUI.contentColor = Color.white;
        }

        void MissionRow(Rect card, float y, Missions.Entry e)
        {
            Rect row = new Rect(card.x + 8f, y, card.width - 16f, 58f);
            Fill(row, CardColor);
            int done = Missions.Progress(e);
            GUI.Label(new Rect(row.x + 12f, row.y + 5f, row.width - 134f, 24f), e.def.text, small);
            GUI.contentColor = Tint(DimText);
            GUI.Label(new Rect(row.x + 12f, row.y + 29f, row.width - 134f, 24f),
                Short(done) + " / " + Short(e.def.target) + "    " + Missions.RewardLabel(e.def), small);
            GUI.contentColor = Color.white;

            Rect button = new Rect(row.xMax - 114f, row.y + 8f, 106f, row.height - 16f);
            if (Missions.Claimable(e))
            {
                GUI.backgroundColor = Tint(BuyColor);
                if (Press(button, Ads.Skipped ? "CLAIM x2" : "CLAIM", buy)) Missions.Claim(e);
            }
            else if (Missions.CanDouble(e))
            {
                if (Ads.Available)
                {
                    GUI.backgroundColor = Tint(GoalColor * 0.85f);
                    if (Press(button, "x2  AD", buy)) Missions.Double(e);
                }
                else
                {
                    GUI.backgroundColor = Tint(CannotBuyColor);
                    GUI.enabled = false;
                    GUI.Button(button, "LOADING AD...", topButton);
                    GUI.enabled = true;
                }
            }
            else
            {
                // Not a button: how far along it is, or that it is done.
                Fill(button, CannotBuyColor);
                GUI.contentColor = Tint(DimText);
                GUI.Label(button, Missions.IsClaimed(e) ? "DONE" : Mathf.FloorToInt(100f * done / e.def.target) + "%", chip);
                GUI.contentColor = Color.white;
            }
            GUI.backgroundColor = Color.white;
        }

        static string LongClock(float seconds)
        {
            int minutes = Mathf.CeilToInt(seconds / 60f);
            return minutes >= 60 ? (minutes / 60) + "H " + (minutes % 60) + "M" : minutes + "M";
        }

        /// <summary>The shop: a card over the game. Only what is on sale is listed, at the store's own price.</summary>
        void DrawShop(Shop shop, float screenWidth, float screenHeight)
        {
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(0f, 0f, screenWidth, screenHeight), Texture2D.whiteTexture);
            GUI.color = old;

            const float rowHeight = 64f;
            const float coresHeight = 132f;
            const float vaultHeight = 84f;

            // What is on the shelf today, top to bottom: a live offer, the things bought once, cores, the vault.
            int rows = 0;
            for (int i = Shop.OfferHacked; i <= Shop.OfferHumanoid; i++)
                if (shop.Available(i)) rows++;
            if (shop.Listed(Shop.Starter) && shop.Available(Shop.Starter)) rows++;
            if (shop.Listed(Shop.NoAdsPass)) rows++;
            if (shop.Listed(Shop.Double)) rows++;
            bool cores = shop.Listed(Shop.CoresSmall) || shop.Listed(Shop.CoresMedium) || shop.Listed(Shop.CoresLarge);
            bool vault = shop.Listed(Shop.Vault);

            float w = Mathf.Min(screenWidth - 24f, 430f);
            float h = 46f + 8f + rows * rowHeight + (cores ? coresHeight : 0f) + (vault ? vaultHeight : 0f) + 58f;
            Rect card = new Rect((screenWidth - w) * 0.5f, Mathf.Max(8f, (screenHeight - h) * 0.5f), w, h);
            Fill(card, PanelColor);
            Fill(new Rect(card.x, card.y, w, 46f), HeaderColor);
            GUI.Label(new Rect(card.x, card.y, w, 46f), "SHOP", header);

            float y = card.y + 56f;
            for (int i = Shop.OfferHacked; i <= Shop.OfferHumanoid; i++)
            {
                if (!shop.Available(i)) continue;
                DrawShopRow(shop, i, new Rect(card.x + 8f, y, w - 16f, rowHeight - 6f), "ONE-TIME OFFER   " + LeftText(shop.OfferSecondsLeft(i)));
                y += rowHeight;
            }
            foreach (int i in new[] { Shop.Starter, Shop.NoAdsPass, Shop.Double })
            {
                if (!shop.Listed(i) || (i == Shop.Starter && !shop.Available(i))) continue;
                DrawShopRow(shop, i, new Rect(card.x + 8f, y, w - 16f, rowHeight - 6f), null);
                y += rowHeight;
            }

            if (cores)
            {
                // Memory cores: three packs side by side, and the day's free one.
                Rect head = new Rect(card.x + 12f, y, w - 24f, 30f);
                GUI.contentColor = Tint(CoreColor);
                GUI.Label(head, "MEMORY CORES", title);
                GUI.contentColor = Tint(DimText);
                float titleWidth = title.CalcSize(new GUIContent("MEMORY CORES")).x;
                GUI.Label(new Rect(head.x + titleWidth + 10f, head.y + 2f, 120f, 28f), "You have " + Memory.Cores, small);
                GUI.contentColor = Color.white;
                if (Memory.DailyCoreReady)
                {
                    string text = (Ads.Skipped ? "CLAIM" : "WATCH AD") + ": +1 CORE";
                    float bw = topButton.CalcSize(new GUIContent(text)).x + 18f;
                    bool adReady = Ads.Available;
                    GUI.enabled = adReady;
                    GUI.backgroundColor = Tint(adReady ? HeaderColor : CannotBuyColor);
                    if (Press(new Rect(head.xMax - bw, head.y + 2f, bw, 26f), adReady ? text : "LOADING AD...", topButton)) Memory.WatchDailyCore();
                    GUI.backgroundColor = Color.white;
                    GUI.enabled = true;
                }

                const float gap = 6f;
                float tileWidth = (w - 16f - gap * 2f) / 3f;
                for (int k = 0; k < 3; k++)
                {
                    int product = Shop.CoresSmall + k;
                    if (!shop.Listed(product)) continue;
                    Rect tile = new Rect(card.x + 8f + k * (tileWidth + gap), y + 32f, tileWidth, coresHeight - 38f);
                    Fill(tile, CardColor);
                    string amount = "+" + shop.Cores(product);
                    float amountWidth = priceText.CalcSize(new GUIContent(amount)).x;
                    float startX = tile.center.x - (22f + 6f + amountWidth) * 0.5f;
                    Picture(new Rect(startX, tile.y + 9f, 22f, 22f), coreIcon);
                    GUI.contentColor = Tint(CoreColor);
                    GUI.Label(new Rect(startX + 28f, tile.y + 5f, amountWidth + 6f, 30f), amount, priceText);
                    GUI.contentColor = Tint(DimText);
                    GUI.Label(new Rect(tile.x, tile.y + 34f, tile.width, 18f), shop.Name(product), tinyCentered);
                    GUI.contentColor = Color.white;

                    string price = shop.Price(product);
                    bool ready = price.Length > 0 && !shop.Busy;
                    GUI.backgroundColor = Tint(ready ? BuyColor : CannotBuyColor);
                    if (Press(new Rect(tile.x + 6f, tile.yMax - 38f, tile.width - 12f, 32f), price.Length > 0 ? price : "...", topButtonBig) && ready) shop.Buy(product);
                    GUI.backgroundColor = Color.white;
                }
                y += coresHeight;
            }

            if (vault)
            {
                // The vault shows what is in it: the bar is the reason to open it.
                Rect row = new Rect(card.x + 8f, y, w - 16f, vaultHeight - 6f);
                Fill(row, CardColor);
                int held = shop.VaultScrap;
                int room = Mathf.Max(1, shop.VaultCapacity);
                bool available = shop.Available(Shop.Vault);
                GUI.Label(new Rect(row.x + 12f, row.y + 4f, row.width - 120f, 26f), shop.VaultFull ? "SCRAP VAULT: FULL" : "SCRAP VAULT", label);
                Rect bar = new Rect(row.x + 12f, row.y + 32f, row.width - 128f, 20f);
                Fill(bar, BarBack);
                float frac = Mathf.Clamp01((float)held / room);
                if (frac > 0f) Fill(new Rect(bar.x, bar.y, Mathf.Max(bar.height, bar.width * frac), bar.height), GoalColor);
                Shadowed(bar, Short(held) + " / " + Short(room), barText);
                GUI.contentColor = Tint(DimText);
                GUI.Label(new Rect(row.x + 12f, row.y + 54f, row.width - 120f, 20f), available ? "Open it to take the lot. Then it fills again." : "Fills as you bank scrap at the dock.", tiny);
                GUI.contentColor = Color.white;

                string price = shop.Price(Shop.Vault);
                bool ready = available && price.Length > 0 && !shop.Busy;
                GUI.backgroundColor = Tint(ready ? BuyColor : CannotBuyColor);
                if (Press(new Rect(row.xMax - 104f, row.y + 10f, 96f, row.height - 20f), !available ? "FILLING" : (price.Length > 0 ? price : "..."), buy) && ready)
                    shop.Buy(Shop.Vault);
                GUI.backgroundColor = Color.white;
                y += vaultHeight;
            }

            GUI.backgroundColor = Tint(CardColor);
            if (Press(new Rect(card.x + 20f, y + 6f, w - 40f, 46f), "CLOSE", buy)) shop.Open = false;
            GUI.backgroundColor = Color.white;
        }

        /// <summary>One product of the shop: its name, what it gives and the store's price ("..." until the store has answered).</summary>
        void DrawShopRow(Shop shop, int product, Rect row, string flag)
        {
            bool available = shop.Available(product);
            // No price yet means the store has not answered: nothing can be bought.
            string price = shop.Price(product);
            bool ready = available && price.Length > 0 && !shop.Busy;

            Fill(row, flag != null ? Color.Lerp(CardColor, GoalColor, 0.22f) : CardColor);
            GUI.Label(new Rect(row.x + 12f, row.y + 4f, row.width - 120f, 26f), shop.Name(product), label);
            GUI.contentColor = Tint(flag != null ? TextColor : DimText);
            GUI.Label(new Rect(row.x + 12f, row.y + 30f, row.width - 120f, 22f), shop.Detail(product), small);
            if (flag != null)
            {
                GUI.contentColor = Tint(GoalColor);
                GUI.Label(new Rect(row.x + 12f, row.y - 1f, row.width - 22f, 14f), flag, tinyRight);
            }
            GUI.contentColor = Color.white;

            GUI.backgroundColor = Tint(ready ? BuyColor : CannotBuyColor);
            if (Press(new Rect(row.xMax - 104f, row.y + (flag != null ? 14f : 8f), 96f, row.height - (flag != null ? 20f : 16f)), !available ? "OWNED" : (price.Length > 0 ? price : "..."), buy) && ready)
                shop.Buy(product);
            GUI.backgroundColor = Color.white;
        }

        static string LeftText(double seconds)
        {
            int minutes = Mathf.CeilToInt((float)(seconds / 60.0));
            return minutes >= 60 ? (minutes / 60) + " h " + (minutes % 60) + " min left" : minutes + " min left";
        }

        /// <summary>
        /// The one-time pack for the form the robot has just become. Shown once, at the moment
        /// of evolution; NOT NOW closes it and it waits in the shop for a day.
        /// </summary>
        void DrawOffer(Shop shop, float screenWidth, float screenHeight)
        {
            int product = shop.OfferUp;
            Fill(new Rect(0f, 0f, screenWidth, screenHeight), new Color(0f, 0f, 0f, 0.72f));
            float w = Mathf.Min(screenWidth - 28f, 380f);
            const float h = 390f;
            Rect card = new Rect((screenWidth - w) * 0.5f, (screenHeight - h) * 0.5f, w, h);
            Fill(card, new Color(PanelColor.r, PanelColor.g, PanelColor.b, 1f));
            Fill(new Rect(card.x, card.y, w, 46f), GoalColor);
            GUI.contentColor = Tint(new Color(0.12f, 0.1f, 0.05f));
            GUI.Label(new Rect(card.x, card.y, w, 46f), shop.Name(product), header);
            GUI.contentColor = Tint(GoalColor);
            GUI.Label(new Rect(card.x, card.y + 52f, w, 22f), "ONE-TIME OFFER FOR YOUR NEW BODY", tinyCentered);
            GUI.contentColor = Color.white;

            // What is in it, one line each.
            float y = card.y + 82f;
            OfferLine(card, y, scrapIcon, "+" + shop.Scrap(product).ToString("N0") + " scrap", "about " + PlayTimeText(Shop.OfferMinutes(product)) + " of collecting");
            OfferLine(card, y + 56f, scrapIcon, "A golden crate", "+" + SupplyDrop.GoldenAmount(SupplyDrop.PadShare).ToString("N0") + " scrap on top");
            OfferLine(card, y + 112f, coreIcon, "+" + shop.Cores(product) + " memory cores", "for MEMORY upgrades that stay forever");

            string price = shop.Price(product);
            bool ready = shop.Available(product) && price.Length > 0 && !shop.Busy;
            GUI.backgroundColor = Tint(ready ? BuyColor : CannotBuyColor);
            if (Press(new Rect(card.x + 18f, card.y + 256f, w - 36f, 58f), price.Length > 0 ? "GET IT   " + price : "...", buy) && ready) shop.Buy(product);
            GUI.backgroundColor = Tint(CardColor);
            if (Press(new Rect(card.x + 18f, card.y + 322f, w - 36f, 40f), "NOT NOW", buy)) shop.CloseOffer();
            GUI.backgroundColor = Color.white;
            GUI.contentColor = Tint(DimText);
            GUI.Label(new Rect(card.x, card.y + 364f, w, 20f), "It stays in the shop for 24 hours.", tinyCentered);
            GUI.contentColor = Color.white;
        }

        /// <summary>A length of play in words: "30 minutes", "an hour", "2 hours".</summary>
        static string PlayTimeText(float minutes)
        {
            int m = Mathf.RoundToInt(minutes);
            if (m < 60 || m % 60 != 0) return m + " minutes";
            return m == 60 ? "an hour" : (m / 60) + " hours";
        }

        void OfferLine(Rect card, float y, Texture icon, string what, string note)
        {
            Rect line = new Rect(card.x + 14f, y, card.width - 28f, 50f);
            Fill(line, CardColor);
            Picture(new Rect(line.x + 10f, line.y + 11f, 28f, 28f), icon);
            GUI.Label(new Rect(line.x + 48f, line.y, line.width - 54f, 30f), what, title);
            GUI.contentColor = Tint(DimText);
            GUI.Label(new Rect(line.x + 48f, line.y + 26f, line.width - 54f, 22f), note, tiny);
            GUI.contentColor = Color.white;
        }

        static string Clock(float seconds)
        {
            int s = Mathf.CeilToInt(seconds);
            return (s / 60) + ":" + (s % 60).ToString("00");
        }

        /// <summary>The destroyed-unit choice, or the placeholder ad itself. Covers the whole screen.</summary>
        void DrawModal(Ads ads, Collector collector, float screenWidth, float screenHeight)
        {
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(0f, 0f, screenWidth, screenHeight), Texture2D.whiteTexture);
            GUI.color = old;

            float w = Mathf.Min(screenWidth - 40f, 360f);
            if (ads.KeepPrompt)
            {
                DrawKeepPrompt(ads, new Rect((screenWidth - w) * 0.5f, screenHeight * 0.5f - 118f, w, 236f));
                return;
            }
            PlayerHealth fallen = PlayerHealth.Instance;
            string by = !ads.Playing && fallen != null ? fallen.DestroyedBy : null;
            float extra = by != null ? 50f : 0f; // room for what did it
            Rect card = new Rect((screenWidth - w) * 0.5f, screenHeight * 0.5f - 130f - extra * 0.5f, w, 260f + extra);
            Fill(card, PanelColor);

            if (ads.Playing)
            {
                // On a phone the real ad covers this. In the editor it is the stand-in.
                GUI.Label(new Rect(card.x, card.y + 50f, w, 40f), "AD", header);
                if (Application.isEditor)
                {
                    GUI.contentColor = Tint(DimText);
                    GUI.Label(new Rect(card.x, card.y + 92f, w, 26f), "EDITOR STAND-IN", centered);
                    GUI.contentColor = Color.white;
                    DrawBar(new Rect(card.x + 30f, card.y + 150f, w - 60f, 22f), ads.PlayingFraction, HeaderColor, "");
                }
                return;
            }

            Fill(new Rect(card.x, card.y, w, 46f), new Color(0.8f, 0.25f, 0.25f));
            GUI.Label(new Rect(card.x, card.y, w, 46f), "UNIT DESTROYED", header);

            string loss = collector.Carried > 0
                ? collector.CarriedValue.ToString("N0") + " SCRAP IN THE TANK"
                : "THE TANK IS EMPTY";
            if (by != null)
            {
                // What did it, and how the two compare: the answer to "why did I die?"
                GUI.Label(new Rect(card.x, card.y + 54f, w, 24f), "BY " + by.ToUpper(), centered);
                GUI.contentColor = Tint(GoalColor);
                GUI.Label(new Rect(card.x, card.y + 78f, w, 22f), "YOU ARE LEVEL " + (PlayerStats.Instance != null ? PlayerStats.Instance.RobotLevel : 0), centered);
                GUI.contentColor = Color.white;
            }
            GUI.contentColor = Tint(DimText);
            GUI.Label(new Rect(card.x, card.y + 56f + extra, w, 26f), loss, centered);
            GUI.contentColor = Color.white;

            GUI.backgroundColor = Tint(BuyColor);
            if (Press(new Rect(card.x + 20f, card.y + 96f + extra, w - 40f, 62f), ads.KeepLoadOffer ? (Ads.Skipped ? "KEEP YOUR LOAD" : "WATCH AD: KEEP YOUR LOAD") : (Ads.Skipped ? "REVIVE HERE" : "REVIVE HERE   (WATCH AD)"), buy)) ads.AcceptRevive();
            GUI.backgroundColor = Tint(CardColor);
            if (Press(new Rect(card.x + 20f, card.y + 172f + extra, w - 40f, 62f), ads.KeepLoadOffer ? "LOSE IT" : "BACK TO THE DOCK", buy)) ads.DeclineRevive();
            GUI.backgroundColor = Color.white;
        }

        /// <summary>
        /// The boost has just run out: five seconds to take the same multiplier back for an
        /// ad, or say no. Left alone it closes itself and play goes on.
        /// </summary>
        void DrawKeepPrompt(Ads ads, Rect card)
        {
            float w = card.width;
            Color colour = BoostColors[Mathf.Clamp(ads.BoostLevel, 0, BoostColors.Length - 1)];
            string times = "x" + ads.KeepMultiplier.ToString("0.#");
            Fill(card, PanelColor);
            Fill(new Rect(card.x, card.y, w, 46f), colour);
            GUI.Label(new Rect(card.x, card.y, w, 46f), "DON'T LOSE YOUR MULTIPLIER", header);

            GUI.contentColor = Tint(DimText);
            GUI.Label(new Rect(card.x, card.y + 52f, w, 24f), "YOUR SCRAP " + times + " HAS RUN OUT", centered);
            GUI.contentColor = Color.white;
            // The five seconds, running out.
            DrawBar(new Rect(card.x + 20f, card.y + 80f, w - 40f, 10f), ads.KeepPromptFraction, colour, "");

            GUI.backgroundColor = Tint(BuyColor);
            if (Press(new Rect(card.x + 20f, card.y + 100f, w - 40f, 62f), "GET " + times + (Ads.Skipped ? "" : "   (WATCH AD)"), buy)) ads.AcceptKeep();
            GUI.backgroundColor = Tint(CardColor);
            if (Press(new Rect(card.x + 20f, card.y + 172f, w - 40f, 48f), "CANCEL   " + Mathf.CeilToInt(ads.KeepPromptSecondsLeft), buy)) ads.DeclineKeep();
            GUI.backgroundColor = Color.white;
        }

        // ---------- Story (1.3): the log line, LOGS, the exit door ----------

        static readonly Color StoryTagColor = new Color(0.2f, 0.62f, 0.38f);

        /// <summary>A story log in the log line: a small NEW LOG tag, then its two lines. A plain story line has no tag.</summary>
        void DrawStoryLine(StoryLogic.Item item, float x, float y, float w)
        {
            if (item.isLog)
            {
                string tag = Strings.Get("story.tag");
                float tagWidth = tinyCentered.CalcSize(new GUIContent(tag)).x + 12f;
                Rect tagRect = new Rect(x, y, tagWidth, 18f);
                Fill(tagRect, StoryTagColor);
                GUI.Label(tagRect, tag, tinyCentered);
                y += 21f;
            }
            string body = "> " + item.title + (string.IsNullOrEmpty(item.text) ? "" : "\n" + item.text);
            float h = logText.CalcHeight(new GUIContent(body), w - 16f);
            // A dark backing so the log reads over the floor and the scrap pop-ups behind it.
            Fill(new Rect(x - 4f, y - 2f, w + 4f, h + 8f), PillColor);
            Shadowed(new Rect(x + 4f, y, w - 16f, h + 4f), body, logText);
        }

        void DrawLogsButton(Rect r)
        {
            panelButtons.Add(r);
            Fill(r, CardColor);
            GUI.contentColor = Tint(TextColor);
            if (Press(r, Strings.Format("story.button", Story.Count, Story.Total), small))
            {
                logsOpen = true;
                logsScroll = 0f;
                Story.MarkRead();
            }
            GUI.contentColor = Color.white;
            if (Story.Unread) Fill(new Rect(r.xMax - 14f, r.y + 6f, 9f, 9f), DangerColor);
        }

        /// <summary>
        /// The LOGS list: every log in order. Found ones show their two lines, locked ones
        /// "???" and what unlocks them, so the player sees how many are still out there.
        /// Dragged with a finger, like a list on the phone.
        /// </summary>
        void DrawLogs(float screenWidth, float screenHeight)
        {
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(0f, 0f, screenWidth, screenHeight), Texture2D.whiteTexture);
            GUI.color = old;

            float w = Mathf.Min(screenWidth - 24f, 430f);
            float h = Mathf.Min(screenHeight - 140f, 720f);
            Rect card = new Rect((screenWidth - w) * 0.5f, (screenHeight - h) * 0.5f, w, h);
            Fill(card, PanelColor);
            Fill(new Rect(card.x, card.y, w, 46f), HeaderColor);
            GUI.Label(new Rect(card.x, card.y, w, 46f), Strings.Get("story.list.title") + "  " + Story.Count + " / " + Story.Total, header);

            Rect view = new Rect(card.x + 8f, card.y + 54f, w - 16f, h - 54f - 68f);
            Balance.StoryLogDef[] logs = Story.Shown;
            float textWidth = view.width - 24f;
            var heights = new float[logs.Length];
            float total = 0f;
            for (int i = 0; i < logs.Length; i++)
            {
                heights[i] = LogRowHeight(logs[i], textWidth);
                total += heights[i] + 6f;
            }

            Event e = Event.current;
            if (e.type == EventType.MouseDrag && view.Contains(e.mousePosition))
            {
                logsScroll -= e.delta.y;
                e.Use();
            }
            else if (e.type == EventType.ScrollWheel && view.Contains(e.mousePosition))
            {
                logsScroll += e.delta.y * 20f;
                e.Use();
            }
            logsScroll = Mathf.Clamp(logsScroll, 0f, Mathf.Max(0f, total - view.height));

            GUI.BeginGroup(view);
            float y = -logsScroll;
            for (int i = 0; i < logs.Length; i++)
            {
                if (y + heights[i] > 0f && y < view.height) DrawLogRow(logs[i], new Rect(0f, y, view.width, heights[i]), textWidth);
                y += heights[i] + 6f;
            }
            GUI.EndGroup();

            GUI.backgroundColor = Tint(CardColor);
            if (Press(new Rect(card.x + 20f, card.yMax - 60f, w - 40f, 46f), Strings.Get("story.list.close"), buy)) logsOpen = false;
            GUI.backgroundColor = Color.white;
        }

        float LogRowHeight(Balance.StoryLogDef def, float textWidth)
        {
            if (def == null || !Story.Book.IsUnlocked(def.id)) return 56f;
            return 16f + small.CalcHeight(new GUIContent(Strings.Get("story." + def.id + ".title")), textWidth)
                + logText.CalcHeight(new GUIContent(Strings.Get("story." + def.id + ".text")), textWidth);
        }

        void DrawLogRow(Balance.StoryLogDef def, Rect row, float textWidth)
        {
            Fill(row, CardColor);
            if (def != null && Story.Book.IsUnlocked(def.id))
            {
                string head = Strings.Get("story." + def.id + ".title");
                float headHeight = small.CalcHeight(new GUIContent(head), textWidth);
                GUI.Label(new Rect(row.x + 12f, row.y + 6f, textWidth, headHeight), head, small);
                string line = Strings.Get("story." + def.id + ".text");
                GUI.Label(new Rect(row.x + 12f, row.y + 8f + headHeight, textWidth, row.height - headHeight - 8f), line, logText);
            }
            else
            {
                GUI.contentColor = Tint(DimText);
                GUI.Label(new Rect(row.x + 12f, row.y + 5f, textWidth, 24f), Strings.Get("story.list.locked"), small);
                string hint = def != null ? Strings.Get("story." + def.id + ".hint") : "";
                GUI.Label(new Rect(row.x + 12f, row.y + 28f, textWidth, 22f), hint, tiny);
                GUI.contentColor = Color.white;
            }
        }

        /// <summary>The TRAVEL list (1.3): every open sector with its form and level, and GO for the others.</summary>
        void DrawTravel(float screenWidth, float screenHeight)
        {
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(0f, 0f, screenWidth, screenHeight), Texture2D.whiteTexture);
            GUI.color = old;

            const float rowHeight = 64f;
            float w = Mathf.Min(screenWidth - 24f, 430f);
            float h = 46f + 10f + rowHeight * Sectors.Count + 8f + 46f + 14f;
            Rect card = new Rect((screenWidth - w) * 0.5f, (screenHeight - h) * 0.5f, w, h);
            Fill(card, PanelColor);
            Fill(new Rect(card.x, card.y, w, 46f), HeaderColor);
            GUI.Label(new Rect(card.x, card.y, w, 46f), Strings.Get("sector.travel.title"), header);

            float y = card.y + 56f;
            for (int s = Sectors.Lab; s <= Sectors.Count; s++, y += rowHeight)
            {
                Rect row = new Rect(card.x + 8f, y, w - 16f, 58f);
                Fill(row, CardColor);
                bool open = Sectors.IsUnlocked(s);
                GUI.contentColor = Tint(open ? TextColor : DimText);
                GUI.Label(new Rect(row.x + 12f, row.y + 5f, row.width - 134f, 24f), Sectors.Name(s).ToUpper(), small);
                GUI.contentColor = Tint(DimText);
                GUI.Label(new Rect(row.x + 12f, row.y + 29f, row.width - 134f, 24f),
                    open ? Sectors.FormName(s, Sectors.FormOf(s)) + "  LV " + Sectors.LevelOf(s) : Strings.Get("sector.locked"), small);
                GUI.contentColor = Color.white;

                Rect button = new Rect(row.xMax - 114f, row.y + 8f, 106f, row.height - 16f);
                if (s == Sectors.Current)
                {
                    Fill(button, CannotBuyColor);
                    GUI.contentColor = Tint(DimText);
                    GUI.Label(button, Strings.Get("sector.here"), chip);
                    GUI.contentColor = Color.white;
                }
                else if (open)
                {
                    GUI.backgroundColor = Tint(BuyColor);
                    if (Press(button, Strings.Get("sector.travel.button"), buy))
                    {
                        travelOpen = false;
                        Sectors.Travel(s);
                    }
                    GUI.backgroundColor = Color.white;
                }
            }

            GUI.backgroundColor = Tint(CardColor);
            if (Press(new Rect(card.x + 20f, y + 8f, w - 40f, 46f), Strings.Get("story.list.close"), buy)) travelOpen = false;
            GUI.backgroundColor = Color.white;
        }

        /// <summary>The lab's open exit door, once the factory exists: GO takes the robot through.</summary>
        void DrawDoorTravelCard(float screenWidth, float screenHeight)
        {
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(0f, 0f, screenWidth, screenHeight), Texture2D.whiteTexture);
            GUI.color = old;

            float w = Mathf.Min(screenWidth - 40f, 360f);
            Rect card = new Rect((screenWidth - w) * 0.5f, screenHeight * 0.5f - 118f, w, 236f);
            Fill(card, PanelColor);
            Fill(new Rect(card.x, card.y, w, 46f), GoalColor * 0.8f);
            GUI.Label(new Rect(card.x, card.y, w, 46f), Strings.Get("exit.travel.title"), header);
            GUI.Label(new Rect(card.x, card.y + 58f, w, 28f), Strings.Get("exit.travel.line"), centered);

            GUI.backgroundColor = Tint(BuyColor);
            if (Press(new Rect(card.x + 20f, card.y + 98f, w - 40f, 58f), Strings.Get("sector.travel.button"), buy)) Story.GoThroughDoor();
            GUI.backgroundColor = Tint(CardColor);
            if (Press(new Rect(card.x + 20f, card.y + 166f, w - 40f, 54f), Strings.Get("exit.card.later"), buy)) Story.NotYet();
            GUI.backgroundColor = Color.white;
        }

        /// <summary>A War Machine at the exit door: "EXIT UNSEALED. Leave the lab?" with OPEN and NOT YET.</summary>
        void DrawExitCard(float screenWidth, float screenHeight)
        {
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(0f, 0f, screenWidth, screenHeight), Texture2D.whiteTexture);
            GUI.color = old;

            float w = Mathf.Min(screenWidth - 40f, 360f);
            Rect card = new Rect((screenWidth - w) * 0.5f, screenHeight * 0.5f - 118f, w, 236f);
            Fill(card, PanelColor);
            Fill(new Rect(card.x, card.y, w, 46f), GoalColor * 0.8f);
            GUI.Label(new Rect(card.x, card.y, w, 46f), Strings.Get("exit.card.title"), header);
            GUI.Label(new Rect(card.x, card.y + 58f, w, 28f), Strings.Get("exit.card.line"), centered);

            GUI.backgroundColor = Tint(BuyColor);
            if (Press(new Rect(card.x + 20f, card.y + 98f, w - 40f, 58f), Strings.Get("exit.card.open"), buy)) Story.Open();
            GUI.backgroundColor = Tint(CardColor);
            if (Press(new Rect(card.x + 20f, card.y + 166f, w - 40f, 54f), Strings.Get("exit.card.later"), buy)) Story.NotYet();
            GUI.backgroundColor = Color.white;
        }

        void DrawEvolveRow(PlayerStats stats, Wallet wallet, float y)
        {
            string name;
            string detail;
            string buttonText;
            bool enabled = false;

            if (stats.IsFinalForm)
            {
                // Nothing is left to evolve into: the row points at the sealed exit in the Foundry.
                // Once the door is open (1.3) it points at the factory instead; in the factory, at the military base.
                if (!Sectors.InLab)
                {
                    name = Strings.Get("dock.military.name");
                    detail = Strings.Get("dock.military.detail");
                    buttonText = Strings.Get("dock.escape.button");
                }
                else if (Story.ExitOpen && Balance.Data.story.factoryAvailable)
                {
                    name = Strings.Get("dock.factory.go.name");
                    detail = Strings.Get("dock.factory.go.detail");
                    buttonText = Strings.Get("sector.travel.button");
                    enabled = true;
                    if (DrawRow(y, GoalColor, null, (stats.Form + 1).ToString(), name, "", detail, GoalColor, buttonText, enabled))
                        Sectors.EnterFactory();
                    return;
                }
                else
                {
                    bool open = Story.ExitOpen;
                    name = Strings.Get(open ? "dock.factory.name" : "dock.escape.name");
                    detail = Strings.Get(open ? "dock.factory.detail" : "dock.escape.detail");
                    buttonText = Strings.Get("dock.escape.button");
                }
            }
            else if (!stats.EvolveReady)
            {
                name = "EVOLVE";
                detail = (stats.UpgradesNeededInForm - stats.UpgradesDoneInForm) + " more upgrades, any stat";
                buttonText = "LOCKED";
            }
            else
            {
                name = "EVOLVE: " + stats.NextFormName.ToUpper();
                detail = stats.EvolveUnlocksRank ? "Unlocks rank " + (stats.Rank + 1) + " scrap" : (stats.Form >= 3 ? "The final body" : "A new body with hands for weapons");
                buttonText = Short(stats.EvolveCost);
                enabled = wallet.Scrap >= stats.EvolveCost;
            }

            if (DrawRow(y, GoalColor, null, (stats.Form + 1).ToString(), name, "", detail, GoalColor, buttonText, enabled))
                stats.TryEvolve();
        }

        /// <summary>
        /// One upgrade card: a coloured chip with the part's icon (or a number when there is
        /// none), a name, a detail line and a price button that is green only when it can
        /// be bought. Returns true when pressed.
        /// </summary>
        bool DrawRow(float y, Color chipColor, Texture icon, string chipText, string name, string level, string detail, Color detailColor, string buttonText, bool canBuy)
        {
            const float buttonWidth = 112f;
            Rect card = new Rect(panelRect.x + 8f, y, panelRect.width - 16f, RowHeight - 6f);
            Fill(card, CardColor);

            Rect chipRect = new Rect(card.x + 7f, card.y + 7f, card.height - 14f, card.height - 14f);
            Fill(chipRect, chipColor);
            if (icon != null) Picture(new Rect(chipRect.x + 3f, chipRect.y + 3f, chipRect.width - 6f, chipRect.height - 6f), icon);
            else GUI.Label(chipRect, chipText, chip);

            float textX = chipRect.xMax + 10f;
            float textWidth = card.xMax - buttonWidth - 14f - textX;
            GUI.Label(new Rect(textX, card.y + 5f, textWidth, 30f), name, title); // room for a descender
            if (!string.IsNullOrEmpty(level))
            {
                // The level sits beside the name, quieter, so the name reads first.
                float nameWidth = title.CalcSize(new GUIContent(name)).x;
                GUI.contentColor = Tint(DimText);
                GUI.Label(new Rect(textX + nameWidth + 8f, card.y + 7f, textWidth - nameWidth - 8f, 22f), level, small);
            }
            GUI.contentColor = Tint(detailColor);
            GUI.Label(new Rect(textX, card.y + 28f, textWidth, 22f), detail, small);
            GUI.contentColor = Color.white;

            Rect buttonRect = new Rect(card.xMax - buttonWidth - 7f, card.y + 7f, buttonWidth, card.height - 14f);
            if (canBuy) panelButtons.Add(buttonRect);
            GUI.enabled = canBuy;
            GUI.backgroundColor = Tint(canBuy ? BuyColor : CannotBuyColor);
            // A price carries the scrap icon, so it is clear what is being spent.
            bool isPrice = buttonText.Length > 0 && char.IsDigit(buttonText[0]);
            bool pressed = Press(buttonRect, isPrice ? "" : buttonText, buy);
            GUI.backgroundColor = Color.white;
            if (isPrice)
            {
                const float iconSize = 20f;
                float textWidth2 = buy.CalcSize(new GUIContent(buttonText)).x;
                float startX = buttonRect.center.x - (iconSize + 5f + textWidth2) * 0.5f;
                Picture(new Rect(startX, buttonRect.center.y - iconSize * 0.5f, iconSize, iconSize), scrapIcon);
                GUI.Label(new Rect(startX + iconSize + 5f, buttonRect.y, textWidth2 + 4f, buttonRect.height), buttonText, priceText);
            }
            GUI.enabled = true;
            return pressed;
        }

        /// <summary>Current value and what the next level gives, so a leap is visible before buying.</summary>
        static string ValueText(PlayerStats stats, StatType type, bool maxed)
        {
            int level = stats.Level(type);
            switch (type)
            {
                case StatType.Capacity:
                    return Mathf.RoundToInt(PlayerStats.CapacityAt(level) * Memory.Capacity) + (maxed ? " pieces" : "  >  " + Mathf.RoundToInt(PlayerStats.CapacityAt(level + 1) * Memory.Capacity) + " pieces");
                case StatType.Range:
                    return (PlayerStats.RangeAt(level) * Memory.Range).ToString("0.00") + (maxed ? " m" : "  >  " + (PlayerStats.RangeAt(level + 1) * Memory.Range).ToString("0.00") + " m");
                case StatType.Damage:
                    return Mathf.RoundToInt(PlayerStats.DamageAt(level) * Memory.Damage) + (maxed ? " per hit" : "  >  " + Mathf.RoundToInt(PlayerStats.DamageAt(level + 1) * Memory.Damage) + " per hit");
                default:
                    return stats.SpeedInForm(level).ToString("0.0") + (maxed ? " m/s" : "  >  " + stats.SpeedInForm(level + 1).ToString("0.0") + " m/s");
            }
        }

        // ---------- Helpers ----------

        /// <summary>
        /// In a linear-colour project IMGUI brightens tints, which washes every colour out
        /// to pastel. Converting first makes the screen show the colour as written.
        /// </summary>
        static Color Tint(Color c)
        {
            if (QualitySettings.activeColorSpace != ColorSpace.Linear) return c;
            Color lin = c.linear;
            lin.a = c.a;
            return lin;
        }

        /// <summary>
        /// An icon, fitted inside the rectangle, in the colours it was painted in. IMGUI's own
        /// texture drawing washes pictures out in a linear-colour project, so they go through
        /// a shader of their own. Fades like IMGUI does on a disabled control.
        /// </summary>
        void Picture(Rect r, Texture tex)
        {
            if (tex == null) return;
            if (pictureMaterial == null)
            {
                GUI.DrawTexture(r, tex, ScaleMode.ScaleToFit, true);
                return;
            }
            if (Event.current.type != EventType.Repaint) return;

            float aspect = (float)tex.width / tex.height;
            if (r.width / r.height > aspect)
            {
                float w = r.height * aspect;
                r = new Rect(r.x + (r.width - w) * 0.5f, r.y, w, r.height);
            }
            else
            {
                float h = r.width / aspect;
                r = new Rect(r.x, r.y + (r.height - h) * 0.5f, r.width, h);
            }

            pictureMaterial.SetColor("_Color", new Color(1f, 1f, 1f, GUI.color.a * (GUI.enabled ? 1f : 0.5f)));
            Graphics.DrawTexture(r, tex, pictureMaterial);
        }

        /// <summary>A rounded rectangle in one colour.</summary>
        void Fill(Rect r, Color color)
        {
            Color old = GUI.backgroundColor;
            GUI.backgroundColor = Tint(color);
            GUI.Box(r, GUIContent.none, round);
            GUI.backgroundColor = old;
        }

        /// <summary>A plain rectangle, for strips too thin to round.</summary>
        static void Flat(Rect r, Color color)
        {
            if (r.width <= 0f || Event.current.type != EventType.Repaint) return;
            Color old = GUI.color;
            GUI.color = Tint(color);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        /// <summary>Text with a dark outline all round, readable on any floor.</summary>
        static void Shadowed(Rect r, string text, GUIStyle style)
        {
            Color normal = style.normal.textColor;
            style.normal.textColor = OutlineColor;
            for (int i = 0; i < OutlineOffsets.Length; i++)
                GUI.Label(new Rect(r.x + OutlineOffsets[i].x, r.y + OutlineOffsets[i].y, r.width, r.height), text, style);
            style.normal.textColor = normal;
            GUI.Label(r, text, style);
        }

        static readonly Vector2[] OutlineOffsets =
        {
            new Vector2(-1.2f, 0f), new Vector2(1.2f, 0f), new Vector2(0f, -1.2f), new Vector2(0f, 1.2f),
            new Vector2(-0.9f, 2f), new Vector2(0.9f, 2f), new Vector2(0f, 2.4f) // heavier below: a soft drop
        };

        void DrawBar(Rect r, float frac, Color fill, string text)
        {
            Fill(r, BarBack);
            frac = Mathf.Clamp01(frac);
            if (frac > 0f) Fill(new Rect(r.x, r.y, Mathf.Max(r.height, r.width * frac), r.height), fill);
            if (!string.IsNullOrEmpty(text)) Shadowed(r, text, barText);
        }

        /// <summary>White rounded square, stretched by its borders and tinted when drawn.</summary>
        static Texture2D MakeRound(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(radius - (x + 0.5f), (x + 0.5f) - (size - radius)));
                    float dy = Mathf.Max(0f, Mathf.Max(radius - (y + 0.5f), (y + 0.5f) - (size - radius)));
                    float alpha = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return tex;
        }

        /// <summary>
        /// A brass hex nut: the game's currency is scrap, so the icon is a part, not a coin.
        /// Drawn here so the HUD needs no art file; an Icons/Icon_Scrap sprite replaces it.
        /// </summary>
        static Texture2D MakeNut(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color rim = new Color(0.55f, 0.36f, 0.05f);
            Color face = new Color(1f, 0.8f, 0.2f);
            Color shine = new Color(1f, 0.93f, 0.55f);
            float px = 2f / size; // one pixel, in the -1..1 space used below
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) * px - 1f;
                    float v = (y + 0.5f) * px - 1f;
                    float hex = Mathf.Max(Mathf.Abs(u) * 0.866f + Mathf.Abs(v) * 0.5f, Mathf.Abs(v)); // pointy sides left and right
                    float r = Mathf.Sqrt(u * u + v * v);

                    Color c = Color.Lerp(face, shine, Mathf.Clamp01(v * 0.9f + 0.1f)); // lit from above
                    if (hex > 0.72f || r < 0.47f) c = rim;                                // outer edge and the hole's wall
                    float alpha = Mathf.Clamp01((0.9f - hex) / px) * Mathf.Clamp01((r - 0.34f) / px);
                    c.a = alpha;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        void EnsureStyles()
        {
            if (label != null && roundTex != null) return;

            const int radius = 10;
            roundTex = MakeRound(32, radius);

            Shader pictureShader = Resources.Load<Shader>("Shaders/HudPicture");
            if (pictureShader != null && pictureMaterial == null)
                pictureMaterial = new Material(pictureShader) { hideFlags = HideFlags.HideAndDontSave };

            for (int i = 0; i < icons.Length; i++)
            {
                Sprite sprite = Resources.Load<Sprite>("Icons/" + IconNames[i]);
                icons[i] = sprite != null ? sprite.texture : null;
            }

            Sprite scrapSprite = Resources.Load<Sprite>("Icons/Icon_Scrap");
            scrapIcon = scrapSprite != null ? scrapSprite.texture : (Texture)MakeNut(64);

            // A rounded display face. It is heavy already, so no bold on top of it.
            Font font = Resources.Load<Font>("Fonts/LilitaOne-Regular");
            FontStyle bold = font != null ? FontStyle.Normal : FontStyle.Bold;

            label = new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = false };
            if (font != null) label.font = font;
            label.normal.textColor = TextColor;

            small = new GUIStyle(label) { fontSize = 16 };
            title = new GUIStyle(label) { fontSize = 20, fontStyle = bold };
            centered = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter };
            wrapped = new GUIStyle(centered) { fontSize = 17, wordWrap = true, alignment = TextAnchor.UpperCenter };
            // Size ranks things: health and load at 20, labels in the world at 16, everything else at 14 or less.
            barText = new GUIStyle(small) { fontSize = 16, alignment = TextAnchor.MiddleCenter, fontStyle = bold };
            tagText = new GUIStyle(small) { fontSize = 14, alignment = TextAnchor.MiddleCenter, fontStyle = bold };
            statusBar = new GUIStyle(small) { fontSize = 20, alignment = TextAnchor.MiddleCenter, fontStyle = bold };
            statusLeft = new GUIStyle(statusBar) { fontSize = 17, alignment = TextAnchor.MiddleLeft };
            scrapText = new GUIStyle(statusBar) { fontSize = 19, alignment = TextAnchor.MiddleLeft };
            pillText = new GUIStyle(small) { fontSize = 14, alignment = TextAnchor.MiddleCenter, fontStyle = bold };
            tiny = new GUIStyle(small) { fontSize = 13, alignment = TextAnchor.MiddleLeft };
            tileName = new GUIStyle(small) { fontSize = 15, fontStyle = bold, alignment = TextAnchor.MiddleLeft };
            tilePrice = new GUIStyle(small) { fontSize = 18, fontStyle = bold, alignment = TextAnchor.MiddleLeft };
            coreIcon = MakeCore(64);
            bigNumber = new GUIStyle(label) { fontSize = 44, fontStyle = bold, alignment = TextAnchor.MiddleLeft };
            Sprite droneSprite = Resources.Load<Sprite>("Icons/Icon_Drone");
            droneIcon = droneSprite != null ? droneSprite.texture : Resources.Load<Texture>("Icons/Icon_Drone");
            travelIcon = Resources.Load<Texture>("Icons/Icon_Travel");
            tinyRight = new GUIStyle(tiny) { fontSize = 12, alignment = TextAnchor.MiddleRight };
            tinyCentered = new GUIStyle(tiny) { fontSize = 12, alignment = TextAnchor.MiddleCenter };
            warningIcon = MakeWarning(48);
            chip = new GUIStyle(label) { fontSize = 22, fontStyle = bold, alignment = TextAnchor.MiddleCenter };
            header = new GUIStyle(label) { fontSize = 24, fontStyle = bold, alignment = TextAnchor.MiddleCenter };
            bannerText = new GUIStyle(label) { fontSize = 18, fontStyle = bold, alignment = TextAnchor.MiddleLeft };
            priceText = new GUIStyle(label) { fontSize = 21, fontStyle = bold, alignment = TextAnchor.MiddleLeft };

            logText = new GUIStyle(small) { fontSize = 14, alignment = TextAnchor.UpperLeft, wordWrap = true };
            logText.normal.textColor = new Color(0.45f, 1f, 0.65f);

            round = new GUIStyle();
            round.normal.background = roundTex;
            round.border = new RectOffset(radius, radius, radius, radius);

            buy = new GUIStyle(round) { fontSize = 21, fontStyle = bold, alignment = TextAnchor.MiddleCenter };
            if (font != null) buy.font = font;
            buy.normal.textColor = TextColor;
            buy.hover.background = buy.active.background = buy.focused.background = roundTex;
            buy.hover.textColor = buy.focused.textColor = Color.white;
            buy.active.textColor = new Color(1f, 1f, 1f, 0.7f);
            smallRight = new GUIStyle(small) { alignment = TextAnchor.UpperRight };
            topButton = new GUIStyle(buy) { fontSize = 14 };
            topButtonBig = new GUIStyle(buy) { fontSize = 17 };
        }
    }
}
