using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// Asking for a rating, once per app version and only at a high point: right after an
    /// evolution, a boss defeat or a large mission reward. The game asks its own question
    /// first, on the dock where nothing is at stake. "Yes" hands over to Apple's rating
    /// prompt (on Android, to the game's Google Play page); "Not really" offers an email to
    /// support instead. Settings has the same two ways out (the store's review page and the
    /// email) for anyone who goes looking.
    /// </summary>
    public static class Rating
    {
        /// <summary>Where feedback goes. While it is empty the email buttons are left out.</summary>
        public static readonly string SupportEmail = "bk.personal.projects@gmail.com";
#if UNITY_ANDROID
        static string ReviewPage => "https://play.google.com/store/apps/details?id=" + Application.identifier;
#else
        const string ReviewPage = "https://apps.apple.com/app/id6840931589?action=write-review";
#endif

        const string ShownKey = "rogueai.rating.shown";   // the app version the card was last shown in
        const string SessionsKey = "rogueai.sessions";    // how many times the game has been started

        public enum Stage { Hidden, Ask, Fix }

        /// <summary>Which card is up, if any.</summary>
        public static Stage Showing { get; private set; }

        public static bool CanEmail => !string.IsNullOrEmpty(SupportEmail);

        static string pending;   // the high point waiting for the robot to be back on the dock
        static int session;      // this launch's number, from 1

        /// <summary>Something good just happened: "evolution", "boss_defeat" or "mission_reward".</summary>
        public static void HighPoint(string trigger)
        {
            if (pending == null && Showing == Stage.Hidden) pending = trigger;
        }

        /// <summary>
        /// Called every frame by the HUD. Shows the card once the robot stands on the dock
        /// with nothing else on screen and nothing after it. Never in the first session,
        /// never before the first evolution, and once per app version.
        /// </summary>
        public static void Tick(bool screenBusy)
        {
            if (session == 0)
            {
                session = PlayerPrefs.GetInt(SessionsKey, 0) + 1;
                PlayerPrefs.SetInt(SessionsKey, session);
                PlayerPrefs.Save();
            }
            if (pending == null || Showing != Stage.Hidden) return;

            PlayerStats stats = PlayerStats.Instance;
            if (session < 2 || stats == null || stats.Form < 1 || PlayerPrefs.GetString(ShownKey, "") == Application.version)
            {
                pending = null; // not this time; a later high point may ask
                return;
            }
            if (screenBusy || !HomeDock.PlayerInRange || Fighting()) return;

            Showing = Stage.Ask;
            PlayerPrefs.SetString(ShownKey, Application.version);
            PlayerPrefs.Save();
            Telemetry.RatingCardShown(pending);
            pending = null;
        }

        static bool Fighting()
        {
            for (int i = 0; i < Enemy.Active.Count; i++)
                if (!Enemy.Active[i].Def.passive && Enemy.Active[i].Engaged) return true;
            return false;
        }

        public static void Answer(bool yes)
        {
            if (Showing != Stage.Ask) return;
            Telemetry.RatingCardAnswer(yes ? "yes" : "not_really");
            if (!yes)
            {
                Showing = Stage.Fix;
                return;
            }
            Showing = Stage.Hidden;
            Telemetry.RatingPromptRequested();
#if UNITY_IOS && !UNITY_EDITOR
            // Apple decides whether its prompt really appears (at most three times a year).
            UnityEngine.iOS.Device.RequestStoreReview();
#elif UNITY_ANDROID && !UNITY_EDITOR
            Application.OpenURL(ReviewPage);
#endif
        }

        public static void Close()
        {
            Showing = Stage.Hidden;
        }

        /// <summary>Settings, "Rate Robovore": the store page (on iPhone, opened on writing a review).</summary>
        public static void OpenReviewPage()
        {
            Telemetry.RateLinkTapped();
            Application.OpenURL(ReviewPage);
        }

        /// <summary>An email to support, with the version in the subject so a reply can start from it.</summary>
        public static void SendFeedback()
        {
            if (!CanEmail) return;
            Telemetry.FeedbackOpened();
            Application.OpenURL("mailto:" + SupportEmail + "?subject=" + System.Uri.EscapeDataString("Robovore feedback (v" + Application.version + ")"));
        }
    }
}
