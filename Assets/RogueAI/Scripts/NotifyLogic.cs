using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using Unity.Notifications.iOS;
#elif UNITY_ANDROID && !UNITY_EDITOR
using Unity.Notifications.Android;
#endif

namespace RogueAI
{
    /// <summary>
    /// When local notifications may fire, kept apart from the phone so it can be tested:
    /// never in the quiet hours, never soon after the player left, a gap between any two,
    /// and only so many a day.
    /// </summary>
    public static class NotifyLogic
    {
        public struct Item
        {
            public string type;
            public DateTime at;
            /// <summary>Lower is kept first when a day has too many.</summary>
            public int priority;

            public Item(string type, DateTime at, int priority)
            {
                this.type = type;
                this.at = at;
                this.priority = priority;
            }
        }

        /// <summary>True inside the quiet hours (local time). They may run over midnight: 22 to 9.</summary>
        public static bool Quiet(DateTime t, float fromHour, float toHour)
        {
            if (Mathf.Approximately(fromHour, toHour)) return false;
            double h = t.TimeOfDay.TotalHours;
            return fromHour > toHour ? (h >= fromHour || h < toHour) : (h >= fromHour && h < toHour);
        }

        /// <summary>
        /// The first moment at or after <paramref name="at"/> a notification may fire: not
        /// until the player has been gone long enough, and not in the quiet hours.
        /// </summary>
        public static DateTime Allowed(DateTime at, DateTime leftAt, float quietFrom, float quietTo, float minHoursAfterPlay)
        {
            DateTime t = at;
            DateTime earliest = leftAt.AddHours(minHoursAfterPlay);
            if (t < earliest) t = earliest;
            if (Quiet(t, quietFrom, quietTo))
            {
                DateTime end = t.Date.AddHours(quietTo);
                if (end <= t) end = end.AddDays(1);
                t = end;
            }
            return t;
        }

        /// <summary>
        /// What is really scheduled when the player leaves at <paramref name="leftAt"/>: each
        /// wanted notification moved to an allowed time, kept apart from the one before it,
        /// and no more than <paramref name="maxPerDay"/> on any one day.
        /// </summary>
        public static List<Item> Plan(IList<Item> wanted, DateTime leftAt, float quietFrom, float quietTo,
            float minHoursAfterPlay, float minGapMinutes, int maxPerDay)
        {
            List<Item> moved = new List<Item>();
            if (wanted == null || maxPerDay <= 0) return moved;
            foreach (Item w in wanted)
                moved.Add(new Item(w.type, Allowed(w.at, leftAt, quietFrom, quietTo, minHoursAfterPlay), w.priority));
            moved.Sort(ByTime);

            // Two that land together (both pushed to 09:00, say) are spread out.
            for (int i = 1; i < moved.Count; i++)
            {
                DateTime after = moved[i - 1].at.AddMinutes(minGapMinutes);
                if (moved[i].at >= after) continue;
                Item m = moved[i];
                m.at = Allowed(after, leftAt, quietFrom, quietTo, minHoursAfterPlay);
                moved[i] = m;
            }

            // No more than so many a day: the most important stay.
            Dictionary<DateTime, List<Item>> days = new Dictionary<DateTime, List<Item>>();
            foreach (Item m in moved)
            {
                List<Item> day;
                if (!days.TryGetValue(m.at.Date, out day)) days[m.at.Date] = day = new List<Item>();
                day.Add(m);
            }
            List<Item> kept = new List<Item>();
            foreach (List<Item> day in days.Values)
            {
                day.Sort(ByPriority);
                for (int i = 0; i < day.Count && i < maxPerDay; i++) kept.Add(day[i]);
            }
            kept.Sort(ByTime);
            return kept;
        }

        static int ByTime(Item a, Item b)
        {
            int c = a.at.CompareTo(b.at);
            return c != 0 ? c : a.priority.CompareTo(b.priority);
        }

        static int ByPriority(Item a, Item b)
        {
            int c = a.priority.CompareTo(b.priority);
            return c != 0 ? c : a.at.CompareTo(b.at);
        }

        /// <summary>Which comeback gift a player gets after this long away: -1 none, else the index into the config.</summary>
        public static int ComebackGift(double awaySeconds, float[] hours)
        {
            int gift = -1;
            if (hours == null) return gift;
            for (int i = 0; i < hours.Length; i++)
                if (awaySeconds >= hours[i] * 3600.0) gift = i;
            return gift;
        }
    }

    /// <summary>
    /// Local notifications: nothing leaves the phone and there is no server. Permission is
    /// asked once, when the first drone arrives, behind a card of our own; everything
    /// pending is cancelled when the game opens and scheduled afresh when it goes to the
    /// background. The limits are in the balance file (notifications).
    /// </summary>
    public static class Notifier
    {
        const string StateKey = "rogueai.notify.state"; // 0 never asked, 1 allowed, 2 declined
        const string OffKey = "rogueai.notify.off";     // the settings toggle
        const string FrenzyLevelKey = "rogueai.frenzy.level";

        public const string StorageFull = "storage_full", MissionsReset = "missions_reset", FrenzyReady = "frenzy_ready",
            Comeback24 = "comeback_24h", Comeback3d = "comeback_3d";

        /// <summary>Our own explanation is on screen, before the system's prompt.</summary>
        public static bool AskUp { get; private set; }

        public static int State => PlayerPrefs.GetInt(StateKey, 0);

        /// <summary>The player wants notifications (the phone's own setting can still block them).</summary>
        public static bool On => State == 1 && PlayerPrefs.GetInt(OffKey, 0) == 0;

        /// <summary>Wanted here but switched off in the phone's settings.</summary>
        public static bool BlockedByPhone
        {
            get
            {
#if UNITY_IOS && !UNITY_EDITOR
                return On && iOSNotificationCenter.GetNotificationSettings().AuthorizationStatus == AuthorizationStatus.Denied;
#elif UNITY_ANDROID && !UNITY_EDITOR
                return On && Refused(AndroidNotificationCenter.UserPermissionToPost);
#else
                return false;
#endif
            }
        }

#if UNITY_IOS && !UNITY_EDITOR
        static AuthorizationRequest request;
        static string lastReported;
#elif UNITY_ANDROID && !UNITY_EDITOR
        const string ReportedKey = "rogueai.notify.reported"; // the last tapped notification already sent
        const string Channel = "robovore";
        static PermissionRequest request;

        static bool Refused(PermissionStatus status)
        {
            return status == PermissionStatus.Denied || status == PermissionStatus.NotificationsBlockedForApp;
        }

        /// <summary>A fixed number for each kind, so a new one always replaces the old one.</summary>
        static int IdOf(string type)
        {
            switch (type)
            {
                case StorageFull: return 1;
                case MissionsReset: return 2;
                case FrenzyReady: return 3;
                case Comeback24: return 4;
                default: return 5;
            }
        }
#endif

        /// <summary>The first drone has arrived: explain and ask, once. A player who said no is not asked again.</summary>
        public static void OfferOnce()
        {
            if (State == 0) AskUp = true;
        }

        /// <summary>The answer to our own card. Yes goes on to the system's prompt.</summary>
        public static void Answer(bool allow)
        {
            AskUp = false;
            if (!allow)
            {
                PlayerPrefs.SetInt(StateKey, 2);
                PlayerPrefs.Save();
                Telemetry.NotificationPermission("declined_card");
                return;
            }
            AskPhone();
        }

        /// <summary>The settings row: off, or on again (asking the phone if it was never asked).</summary>
        public static void Toggle()
        {
            if (On && !BlockedByPhone)
            {
                PlayerPrefs.SetInt(OffKey, 1);
                PlayerPrefs.Save();
                Cancel();
                return;
            }
            PlayerPrefs.SetInt(OffKey, 0);
            if (BlockedByPhone)
            {
#if UNITY_IOS && !UNITY_EDITOR
                iOSNotificationCenter.OpenNotificationSettings(); // only the phone's settings can turn them back on
#elif UNITY_ANDROID && !UNITY_EDITOR
                AndroidNotificationCenter.OpenNotificationSettings();
#endif
                return;
            }
            AskPhone();
        }

        static void AskPhone()
        {
#if UNITY_IOS && !UNITY_EDITOR
            AuthorizationStatus status = iOSNotificationCenter.GetNotificationSettings().AuthorizationStatus;
            if (status == AuthorizationStatus.NotDetermined)
            {
                if (request == null) request = new AuthorizationRequest(AuthorizationOption.Alert | AuthorizationOption.Badge | AuthorizationOption.Sound, false);
                return;
            }
            Decided(status != AuthorizationStatus.Denied);
            if (status == AuthorizationStatus.Denied) iOSNotificationCenter.OpenNotificationSettings();
#elif UNITY_ANDROID && !UNITY_EDITOR
            if (request != null) return;
            PermissionStatus status = AndroidNotificationCenter.UserPermissionToPost;
            // Before Android 13 there is no prompt: they are allowed unless switched off for the
            // app. From 13 on, Android stops showing its prompt after two refusals.
            if (status == PermissionStatus.NotificationsBlockedForApp
                || (status == PermissionStatus.Denied && !AndroidNotificationCenter.ShouldShowPermissionToPostRationale))
            {
                Decided(false);
                AndroidNotificationCenter.OpenNotificationSettings();
                return;
            }
            if (status == PermissionStatus.Allowed) Decided(true);
            else request = new PermissionRequest(); // Tick reads the answer
#else
            Decided(true); // the editor has no prompt
#endif
        }

        static void Decided(bool granted)
        {
            PlayerPrefs.SetInt(StateKey, granted ? 1 : 2);
            if (granted) PlayerPrefs.SetInt(OffKey, 0);
            PlayerPrefs.Save();
            Telemetry.NotificationPermission(granted ? "allowed" : "declined_system");
        }

        /// <summary>Every frame: the system prompt answers in its own time.</summary>
        public static void Tick()
        {
#if UNITY_IOS && !UNITY_EDITOR
            if (request == null || !request.IsFinished) return;
            bool granted = request.Granted;
            request.Dispose();
            request = null;
            Decided(granted);
#elif UNITY_ANDROID && !UNITY_EDITOR
            if (request == null || request.Status == PermissionStatus.RequestPending) return;
            bool granted = request.Status == PermissionStatus.Allowed;
            request = null;
            Decided(granted);
#endif
        }

        /// <summary>
        /// The game is in front: nothing pending is wanted any more. A notification the
        /// player tapped is reported, and a player back after a day or more gets the gift
        /// the notification promised (whether or not they allowed notifications).
        /// </summary>
        public static void Opened(double awaySeconds)
        {
#if UNITY_IOS && !UNITY_EDITOR
            iOSNotification tapped = iOSNotificationCenter.GetLastRespondedNotification();
            if (tapped != null && !string.IsNullOrEmpty(tapped.Data) && tapped.Identifier + awaySeconds.ToString("0") != lastReported)
            {
                lastReported = tapped.Identifier + awaySeconds.ToString("0");
                Telemetry.NotificationOpened(tapped.Data);
            }
#elif UNITY_ANDROID && !UNITY_EDITOR
            // Android hands back the same tap for as long as the app lives: report it once.
            AndroidNotificationIntentData tapped = AndroidNotificationCenter.GetLastNotificationIntent();
            if (tapped != null && !string.IsNullOrEmpty(tapped.Notification.IntentData))
            {
                string tap = tapped.Id + "|" + tapped.Notification.FireTime.Ticks;
                if (tap != PlayerPrefs.GetString(ReportedKey, ""))
                {
                    PlayerPrefs.SetString(ReportedKey, tap);
                    Telemetry.NotificationOpened(tapped.Notification.IntentData);
                }
            }
#endif
            Cancel();

            Balance.NotificationsConfig cfg = Balance.Data.notifications;
            int gift = NotifyLogic.ComebackGift(awaySeconds, cfg.comebackHours);
            if (gift < 0 || Wallet.Instance == null) return;
            int amount = GiftAmount(gift);
            if (amount <= 0) return;
            Wallet.Instance.Add(amount);
            Telemetry.RewardClaimed(gift == 0 ? Comeback24 : Comeback3d, "free");
            Hud.Log(Strings.Format("comeback.gift", amount.ToString("N0")));
        }

        static int GiftAmount(int gift)
        {
            float[] tanks = Balance.Data.notifications.comebackGiftTanks;
            PlayerStats stats = PlayerStats.Instance;
            if (tanks == null || tanks.Length == 0 || stats == null) return 0;
            return Mathf.RoundToInt(stats.RewardTankValue * tanks[Mathf.Min(gift, tanks.Length - 1)]);
        }

        static void Cancel()
        {
#if UNITY_IOS && !UNITY_EDITOR
            iOSNotificationCenter.RemoveAllScheduledNotifications();
            iOSNotificationCenter.RemoveAllDeliveredNotifications();
            iOSNotificationCenter.ApplicationBadge = 0;
#elif UNITY_ANDROID && !UNITY_EDITOR
            AndroidNotificationCenter.CancelAllNotifications(); // scheduled and shown
#endif
        }

        /// <summary>What the game would like to say after the player leaves now, before the limits are applied.</summary>
        public static List<NotifyLogic.Item> Wanted(DateTime now)
        {
            Balance.NotificationsConfig cfg = Balance.Data.notifications;
            List<NotifyLogic.Item> wanted = new List<NotifyLogic.Item>();

            if (Drones.Count > 0)
            {
                float perMinute = Drones.RatePerMinute * Drones.Count;
                float room = Mathf.Max(0f, Drones.StorageCapacity - Drones.Stored);
                if (perMinute > 0f) wanted.Add(new NotifyLogic.Item(StorageFull, now.AddMinutes(room / perMinute), 0));
            }
            if (cfg.comebackHours != null)
            {
                if (cfg.comebackHours.Length > 0) wanted.Add(new NotifyLogic.Item(Comeback24, now.AddHours(cfg.comebackHours[0]), 1));
                if (cfg.comebackHours.Length > 1) wanted.Add(new NotifyLogic.Item(Comeback3d, now.AddHours(cfg.comebackHours[1]), 1));
            }
            // The Frenzy Room has no clock of its own (it refills as the robot walks away), so
            // it calls after a set time away, once the player has found it.
            if (PlayerPrefs.GetInt(FrenzyLevelKey, 0) > 0 && cfg.frenzyHours > 0f)
                wanted.Add(new NotifyLogic.Item(FrenzyReady, now.AddHours(cfg.frenzyHours), 2));
            wanted.Add(new NotifyLogic.Item(MissionsReset, now.Date.AddDays(1), 3)); // a new set at local midnight
            return wanted;
        }

        /// <summary>The game is going to the background: schedule what the limits allow.</summary>
        public static void Schedule()
        {
            Cancel();
            if (!On) return;
#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
#if UNITY_ANDROID
            AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel(Channel,
                Strings.Get("notify.channel.name"), Strings.Get("notify.channel.about"), Importance.Default));
#endif
            Balance.NotificationsConfig cfg = Balance.Data.notifications;
            DateTime now = DateTime.Now;
            List<NotifyLogic.Item> plan = NotifyLogic.Plan(Wanted(now), now, cfg.quietFromHour, cfg.quietToHour,
                cfg.minHoursAfterPlay, cfg.minGapMinutes, cfg.maxPerDay);
            foreach (NotifyLogic.Item item in plan)
            {
                TimeSpan wait = item.at - now;
                if (wait.TotalSeconds < 60) continue;
                string body = Strings.Get("notify." + item.type + ".body");
                if (item.type == Comeback24) body = string.Format(body, GiftAmount(0).ToString("N0"));
                else if (item.type == Comeback3d) body = string.Format(body, GiftAmount(1).ToString("N0"));
#if UNITY_ANDROID
                AndroidNotificationCenter.SendNotificationWithExplicitID(
                    new AndroidNotification(Strings.Get("notify." + item.type + ".title"), body, item.at)
                    {
                        SmallIcon = "robovore_notify", // put in the build by AndroidBuildSetup
                        IntentData = item.type,
                        ShowInForeground = false
                    }, Channel, IdOf(item.type));
#else
                iOSNotificationCenter.ScheduleNotification(new iOSNotification
                {
                    Identifier = "robovore." + item.type,
                    Title = Strings.Get("notify." + item.type + ".title"),
                    Body = body,
                    Data = item.type,
                    ShowInForeground = false,
                    Badge = 1,
                    Trigger = new iOSNotificationTimeIntervalTrigger { TimeInterval = wait, Repeats = false }
                });
#endif
            }
#endif
        }
    }
}
