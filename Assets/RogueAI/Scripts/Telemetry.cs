using System;
using Unity.Services.Analytics;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using UnityEngine;
using UnityEngine.UnityConsent;

namespace RogueAI
{
    /// <summary>
    /// Anonymous play statistics through Unity Analytics, to see how many players come
    /// back (retention) and how far they get. Sessions and new players are counted by
    /// the SDK itself; the events below add where players are in the game.
    ///
    /// Nothing is sent from the editor, so test runs do not pollute the numbers. Nothing
    /// is sent before the launch consent step either, and where the consent form applies
    /// only if the player agreed (see Privacy). The player can turn it off in Settings. Each event name and its parameters must also
    /// be defined in the Unity dashboard (Analytics > Event Manager) or it is discarded.
    /// </summary>
    public static class Telemetry
    {
        const string OffKey = "rogueai.analytics.off";

        /// <summary>The player's choice, kept between runs. On unless turned off.</summary>
        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(OffKey, 0) == 0;
            set
            {
                PlayerPrefs.SetInt(OffKey, value ? 0 : 1);
                PlayerPrefs.Save();
                ApplyConsent();
            }
        }

        static bool Live => !Application.isEditor && UnityServices.State == ServicesInitializationState.Initialized;

        /// <summary>What the launch consent step decided (see Privacy). Nothing starts before it has.</summary>
        static bool allowed;
        static bool starting;

        /// <summary>
        /// Called by Privacy when the launch questions are over, and again if the player
        /// changes their answer. The service is only started once analytics is allowed.
        /// Fails quietly: the game never waits on it.
        /// </summary>
        public static async void SetAllowed(bool value)
        {
            allowed = value;
            if (Application.isEditor) return;

            if (allowed && !starting && UnityServices.State == ServicesInitializationState.Uninitialized)
            {
                starting = true;
                try
                {
                    // Xcode, TestFlight and development installs report to their own environment,
                    // so test play and sandbox purchases never count as real players or revenue.
                    var options = new InitializationOptions();
                    options.SetEnvironmentName(Privacy.StoreBuild ? "production" : "development");
                    await UnityServices.InitializeAsync(options);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("Analytics did not start: " + e.Message);
                }
                starting = false;
            }
            ApplyConsent();
        }

        const float StartRetrySeconds = 30f;
        static float nextStartTry;

        /// <summary>
        /// If the service did not start at launch (no network at that moment), nothing would
        /// be recorded for the whole session. Tried again every half minute until it is up.
        /// </summary>
        static void StartIfNeeded()
        {
            if (!allowed || starting || Application.isEditor) return;
            if (UnityServices.State != ServicesInitializationState.Uninitialized) return;
            if (Time.unscaledTime < nextStartTry) return;
            nextStartTry = Time.unscaledTime + StartRetrySeconds;
            SetAllowed(true);
        }

        /// <summary>
        /// Uploads what has been recorded so far. The SDK uploads once a minute while the
        /// game is on screen, but when the app goes to the background it only writes the
        /// last events to disk, to be sent at the next launch: a player who never comes back
        /// would lose the end of their session. Called when the app is paused.
        /// </summary>
        public static void Flush()
        {
            if (!Live || !Enabled || !allowed) return;
            try
            {
                AnalyticsService.Instance.Flush();
            }
            catch (Exception e)
            {
                Debug.LogWarning("Analytics upload not started: " + e.Message);
            }
        }

        static void ApplyConsent()
        {
            if (!Live) return;
            try
            {
                ConsentState state = EndUserConsent.GetConsentState();
                state.AnalyticsIntent = Enabled && allowed ? ConsentStatus.Granted : ConsentStatus.Denied;
                EndUserConsent.SetConsentState(state);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Analytics consent not applied: " + e.Message);
            }
        }

        // ---------- Clocks the events read ----------

        const string PlayKey = "rogueai.playseconds";
        const string FirstKey = "rogueai.first.";
        const float SaveEvery = 30f;
        const float RoomSettle = 1f; // a doorway brushed in passing is not a visit

        static float playSeconds = -1f, savedAt, runStart;
        static bool onDock = true;
        static string room, roomCandidate;
        static readonly System.Collections.Generic.HashSet<string> firstSent = new System.Collections.Generic.HashSet<string>();
        static float roomCandidateAt;

        /// <summary>Time actually played on this install, in seconds. Pauses and ads do not count.</summary>
        static float PlaySeconds
        {
            get
            {
                if (playSeconds < 0f) playSeconds = savedAt = PlayerPrefs.GetFloat(PlayKey, 0f);
                return playSeconds;
            }
        }

        static int MinutesPlayed => Mathf.FloorToInt(PlaySeconds / 60f);

        /// <summary>Whole minutes played on this install.</summary>
        public static int PlayMinutes => MinutesPlayed;

        /// <summary>
        /// Called every frame by the robot. Keeps the play clock, times each outing from
        /// the dock, and reports a room once the robot has settled in it.
        /// </summary>
        public static void Tick(Vector3 position, float deltaTime)
        {
            SendTrackingAnswer();
            SendStreak();
            StartIfNeeded();
            playSeconds = PlaySeconds + deltaTime;
            Sectors.AddPlayTime(deltaTime);
            if (playSeconds - savedAt >= SaveEvery)
            {
                savedAt = playSeconds;
                PlayerPrefs.SetFloat(PlayKey, playSeconds);
            }

            bool docked = HomeDock.PlayerInRange;
            if (onDock && !docked) runStart = playSeconds;
            onDock = docked;

            string here = Territory.RoomAt(position).name;
            if (room == null) room = here; // where the game starts is not an entry
            if (here == room) roomCandidate = null;
            else if (here != roomCandidate)
            {
                roomCandidate = here;
                roomCandidateAt = playSeconds;
            }
            else if (playSeconds - roomCandidateAt >= RoomSettle)
            {
                room = here;
                roomCandidate = null;
                PlayerStats stats = PlayerStats.Instance;
                Send(new CustomEvent("room_entered") { { "room", room }, { "form", stats != null ? stats.Form : 0 } });
            }
        }

        // ---------- What the game reports ----------
        // Names and parameters are lowercase with underscores. Nothing here identifies
        // a person: only what happened in the game.

        public static void UpgradeBought(string stat, int level, int scrapSpent, int form)
        {
            Send(new CustomEvent("upgrade_bought") { { "stat", stat }, { "level", level }, { "scrap_spent", scrapSpent }, { "form", form } });
            First("first_upgrade");
        }

        public static void ArmBought(int arms, int scrapSpent, int form)
        {
            Send(new CustomEvent("arm_bought") { { "arms", arms }, { "scrap_spent", scrapSpent }, { "form", form } });
            First("first_upgrade");
        }

        public static void FormReached(int form, string formName)
        {
            Send(new CustomEvent("form_reached") { { "form", form }, { "form_name", formName }, { "minutes_played", MinutesPlayed } });
        }

        public static void ScrapCollected()
        {
            First("first_scrap_collected");
        }

        public static void ScrapBanked(int amount)
        {
            Send(new CustomEvent("scrap_banked") { { "amount", amount }, { "run_seconds", Mathf.RoundToInt(PlaySeconds - runStart) } });
            First("first_bank");
        }

        /// <summary>Sent once the outcome is known, so the scrap lost is what really stayed behind.</summary>
        public static void RobotDestroyed(string room, string destroyedBy, int scrapLost, int form)
        {
            Send(new CustomEvent("robot_destroyed") { { "room", room }, { "destroyed_by", destroyedBy }, { "scrap_lost", scrapLost }, { "form", form } });
        }

        /// <summary>How a destruction ended. Method is "ad", "free" (Ad-Free Pass) or "none".</summary>
        public static void ReviveUsed(bool used, string method, bool offered)
        {
            Send(new CustomEvent("revive_used") { { "used", used }, { "method", method }, { "offered", offered } });
        }

        public static void AdOffered(string placement)
        {
            Send(new CustomEvent("ad_offered") { { "placement", placement } });
        }

        public static void AdWatched(string placement)
        {
            Send(new CustomEvent("ad_watched") { { "placement", placement } });
        }

        /// <summary>Reason is "declined", "expired", "closed_early" or "load_failed".</summary>
        public static void AdSkipped(string placement, string reason)
        {
            Send(new CustomEvent("ad_skipped") { { "placement", placement }, { "reason", reason } });
        }

        /// <summary>
        /// No ad could be loaded, with AdMob's error code. Placement is the offer that went
        /// without, or "preload" when the ad kept ready in the background failed to load.
        /// </summary>
        public static void AdLoadFailed(string placement, int errorCode)
        {
            Send(new CustomEvent("ad_skipped") { { "placement", placement }, { "reason", "load_failed" }, { "error_code", errorCode } });
        }

        /// <summary>A reward was paid out. Method is "ad", or "free" for owners of the Ad-Free Pass.</summary>
        public static void RewardClaimed(string placement, string method)
        {
            Send(new CustomEvent("reward_claimed") { { "placement", placement }, { "method", method } });
        }

        public static void ShopOpened()
        {
            Send(new CustomEvent("shop_opened"));
        }

        public static void PurchaseStarted(string productId)
        {
            Send(new CustomEvent("purchase_started") { { "product_id", productId } });
        }

        public static void PurchaseCompleted(string productId)
        {
            Send(new CustomEvent("purchase_completed") { { "product_id", productId } });
        }

        // ---------- 1.1 build 12: memory cores, drones, offers, the vault ----------

        /// <summary>A story log was unlocked (1.3). False if it could not be sent yet (analytics not running): try again later.</summary>
        public static bool StoryLogUnlocked(string log, int count, int form, bool backfill)
        {
            return Send(new CustomEvent("story_log_unlocked") { { "log", log }, { "count", count }, { "form", form }, { "backfill", backfill } });
        }

        /// <summary>A story scene ended (1.3): which one, whether it was skipped, and after how long. False if it could not be sent yet.</summary>
        public static bool StoryScene(string scene, bool skipped, int seconds)
        {
            return Send(new CustomEvent("story_scene") { { "scene", scene }, { "skipped", skipped }, { "seconds", seconds } });
        }

        // ---------- Sectors (1.3): new events only, the 1.1 ones keep their fields ----------

        public static void SectorEntered(int sector, bool first, int formInLab, int playMinutes)
        {
            Send(new CustomEvent("sector_entered") { { "sector", sector }, { "first", first }, { "form_in_lab", formInLab }, { "play_minutes", playMinutes } });
        }

        public static void SectorFormReached(int sector, int form, int minutesInSector)
        {
            Send(new CustomEvent("sector_form_reached") { { "sector", sector }, { "form", form }, { "minutes_in_sector", minutesInSector } });
        }

        public static void SectorBossDefeated(int sector, string boss, bool first, int robotLevel)
        {
            Send(new CustomEvent("sector_boss_defeated") { { "sector", sector }, { "boss", boss }, { "first", first }, { "robot_level", robotLevel } });
        }

        public static void SectorTravel(int from, int to)
        {
            Send(new CustomEvent("sector_travel") { { "from", from }, { "to", to } });
        }

        /// <summary>The exit door was opened (1.3).</summary>
        public static void ExitOpened(int form, int playMinutes)
        {
            Send(new CustomEvent("exit_opened") { { "form", form }, { "play_minutes", playMinutes } });
        }

        public static void CoreEarned(string source, int amount, int total)
        {
            Send(new CustomEvent("core_earned") { { "source", source }, { "amount", amount }, { "total", total } });
        }

        public static void MemoryUpgradeBought(string upgrade, int level, int coresSpent)
        {
            Send(new CustomEvent("memory_upgrade_bought") { { "upgrade", upgrade }, { "level", level }, { "cores_spent", coresSpent } });
        }

        public static void DroneBought(int drones, int coresSpent)
        {
            Send(new CustomEvent("drone_purchased") { { "drones", drones }, { "cores_spent", coresSpent } });
        }

        /// <summary>The free first drone. How is "evolution" (it arrived at the first evolution) or "launch" (a player already past it).</summary>
        public static void DroneGrantedFree(string how, int form)
        {
            Send(new CustomEvent("drone_granted_free") { { "how", how }, { "form", form } });
        }

        /// <summary>Answer is "allowed", "declined_card" (our own card) or "declined_system" (the phone's prompt).</summary>
        public static void NotificationPermission(string answer)
        {
            Send(new CustomEvent("notification_permission") { { "answer", answer } });
        }

        /// <summary>The player came in by tapping a notification. Type is storage_full, missions_reset, frenzy_ready, comeback_24h or comeback_3d.</summary>
        public static void NotificationOpened(string type)
        {
            Send(new CustomEvent("notification_opened") { { "type", type } });
        }

        public static void OfferShown(string productId, int form)
        {
            Send(new CustomEvent("offer_shown") { { "product_id", productId }, { "form", form } });
        }

        public static void OfferBought(string productId, int form)
        {
            Send(new CustomEvent("offer_bought") { { "product_id", productId }, { "form", form } });
        }

        public static void VaultOpened(int amount)
        {
            Send(new CustomEvent("vault_opened") { { "amount", amount } });
        }

        /// <summary>The dock storage reached its capacity: the drones wait until it is emptied.</summary>
        public static void DroneStorageFull(int amount, int drones)
        {
            Send(new CustomEvent("drone_storage_full") { { "amount", amount }, { "drones", drones } });
        }

        /// <summary>How is "dock" (the robot came by), "card" or "card_doubled" (the welcome-back card).</summary>
        public static void DroneStorageCollected(int amount, string how)
        {
            Send(new CustomEvent("drone_storage_collected") { { "amount", amount }, { "how", how } });
        }

        const string AttKey = "rogueai.att.answer"; // 0 no answer yet, 1..3 an answer waiting to be sent, -1 sent

        /// <summary>
        /// Apple's tracking prompt has answered (1 restricted, 2 denied, 3 authorized). Kept
        /// until analytics is running, then sent once as att_answer.
        /// </summary>
        public static void TrackingAnswered(int status)
        {
            if (status < 1 || status > 3 || PlayerPrefs.GetInt(AttKey, 0) != 0) return;
            PlayerPrefs.SetInt(AttKey, status);
            PlayerPrefs.Save();
        }

        static float nextAttTry;

        static void SendTrackingAnswer()
        {
            if (Time.unscaledTime < nextAttTry) return;
            nextAttTry = Time.unscaledTime + 5f;
            int status = PlayerPrefs.GetInt(AttKey, 0);
            if (status < 1) return;
            string name = status == 3 ? "authorized" : status == 2 ? "denied" : "restricted";
            if (!Send(new CustomEvent("att_answer") { { "status", name } })) return;
            PlayerPrefs.SetInt(AttKey, -1);
            PlayerPrefs.Save();
        }

        const string StreakKey = "rogueai.streak.event"; // today's daily_streak event, waiting to be sent: "day|bonus|change"
        static float nextStreakTry;

        /// <summary>
        /// The daily streak was updated: once a day. Change is "up", "down", "max" or "same".
        /// The day starts before analytics does, so the event is kept until it can be sent.
        /// </summary>
        public static void DailyStreak(int day, int bonusPct, string change)
        {
            PlayerPrefs.SetString(StreakKey, day + "|" + bonusPct + "|" + change);
            PlayerPrefs.Save();
            nextStreakTry = 0f;
            SendStreak();
        }

        static void SendStreak()
        {
            if (Time.unscaledTime < nextStreakTry) return;
            nextStreakTry = Time.unscaledTime + 5f;
            string[] parts = PlayerPrefs.GetString(StreakKey, "").Split('|');
            int day, bonus;
            if (parts.Length != 3 || !int.TryParse(parts[0], out day) || !int.TryParse(parts[1], out bonus)) return;
            if (!Send(new CustomEvent("daily_streak") { { "day", day }, { "bonus_pct", bonus }, { "change", parts[2] } })) return;
            PlayerPrefs.DeleteKey(StreakKey);
            PlayerPrefs.Save();
        }

        /// <summary>A supply drop was put in front of the player. Kind is "pad" or "flash"; reward "scrap", "golden" or "surge" (amount 0).</summary>
        public static void SupplyDropOffered(string kind, string reward, int amount)
        {
            Send(new CustomEvent("supply_drop_offered") { { "kind", kind }, { "reward_kind", reward }, { "amount", amount }, { "form", PlayerStats.Instance != null ? PlayerStats.Instance.Form : 0 } });
        }

        public static void SupplyDropClaimed(string kind, string reward, int amount)
        {
            Send(new CustomEvent("supply_drop_claimed") { { "kind", kind }, { "reward_kind", reward }, { "amount", amount }, { "form", PlayerStats.Instance != null ? PlayerStats.Instance.Form : 0 } });
        }

        public static void AwayCollected(int amount, float hours, bool doubled)
        {
            Send(new CustomEvent("away_collected") { { "amount", amount }, { "hours", Mathf.Round(hours * 10f) / 10f }, { "doubled", doubled } });
        }

        // ---------- 1.1: bosses, tough targets, guarded scrap, missions ----------

        public static void BossStarted(string boss, string room, int robotLevel, int form)
        {
            Send(new CustomEvent("boss_started") { { "boss", boss }, { "room", room }, { "robot_level", robotLevel }, { "form", form } });
        }

        /// <summary>First is true the first time this boss is beaten on this install.</summary>
        public static void BossDefeated(string boss, string room, int robotLevel, int fightSeconds, bool first, int reward)
        {
            Send(new CustomEvent("boss_defeated") { { "boss", boss }, { "room", room }, { "robot_level", robotLevel },
                { "fight_seconds", fightSeconds }, { "first", first }, { "reward", reward } });
        }

        /// <summary>Method is "weak_point" when most of the damage went into the weak point, else "damage".</summary>
        public static void ToughTargetDestroyed(string target, string room, int robotLevel, string method, int reward)
        {
            Send(new CustomEvent("tough_target_destroyed") { { "target", target }, { "room", room }, { "robot_level", robotLevel },
                { "method", method }, { "reward", reward } });
        }

        /// <summary>Sent on the first piece taken from a cache each time it has refilled.</summary>
        public static void GuardedScrapTaken(string room, int robotLevel, int guardLevel, bool guardAlive)
        {
            Send(new CustomEvent("guarded_scrap_taken") { { "room", room }, { "robot_level", robotLevel },
                { "guard_level", guardLevel }, { "guard_alive", guardAlive } });
        }

        /// <summary>Kind is "daily" or "goal".</summary>
        public static void MissionCompleted(string mission, string kind, string reward)
        {
            Send(new CustomEvent("mission_completed") { { "mission", mission }, { "kind", kind }, { "reward_kind", reward } });
        }

        /// <summary>Method is "ad", or "free" for owners of the Ad-Free Pass.</summary>
        public static void MissionRewardDoubled(string mission, string method)
        {
            Send(new CustomEvent("mission_reward_doubled") { { "mission", mission }, { "method", method } });
        }

        /// <summary>Trigger is "evolution", "boss_defeat" or "mission_reward".</summary>
        public static void RatingCardShown(string trigger)
        {
            Send(new CustomEvent("rating_card_shown") { { "trigger", trigger } });
        }

        /// <summary>Answer is "yes" or "not_really".</summary>
        public static void RatingCardAnswer(string answer)
        {
            Send(new CustomEvent("rating_card_answer") { { "answer", answer } });
        }

        public static void RatingPromptRequested()
        {
            Send(new CustomEvent("rating_prompt_requested"));
        }

        public static void RateLinkTapped()
        {
            Send(new CustomEvent("rate_link_tapped"));
        }

        public static void FeedbackOpened()
        {
            Send(new CustomEvent("feedback_opened"));
        }

        // ---------- 1.1: the Frenzy Room ----------

        /// <summary>Visit counts the times the robot has gone in at this level, from 1.</summary>
        public static void FrenzyEntered(int level, int stage, int robotLevel, int form, string boss, int visit, int machinesLeft)
        {
            Send(new CustomEvent("frenzy_entered") { { "level", level }, { "stage", stage }, { "robot_level", robotLevel }, { "form", form },
                { "boss", boss }, { "visit", visit }, { "machines_left", machinesLeft } });
        }

        /// <summary>
        /// Reason is "walked_out" or "destroyed". Seconds is this visit; fps is the average
        /// frame rate while inside and fps_low the average over its slowest second.
        /// </summary>
        public static void FrenzyLeft(int level, int stage, int robotLevel, string reason, int kills, int machinesLeft, int seconds, int scrapLost, int fps, int fpsLow)
        {
            Send(new CustomEvent("frenzy_left") { { "level", level }, { "stage", stage }, { "robot_level", robotLevel }, { "reason", reason },
                { "kills", kills }, { "machines_left", machinesLeft }, { "seconds", seconds }, { "scrap_lost", scrapLost },
                { "fps", fps }, { "fps_low", fpsLow } });
        }

        /// <summary>Seconds is all the time spent inside at this level, over every visit. Best is the highest level cleared so far.</summary>
        public static void FrenzyCleared(int level, int stage, int robotLevel, int form, string boss, int visits, int seconds, int reward, int best, int fps, int fpsLow)
        {
            Send(new CustomEvent("frenzy_cleared") { { "level", level }, { "stage", stage }, { "robot_level", robotLevel }, { "form", form },
                { "boss", boss }, { "visits", visits }, { "seconds", seconds }, { "reward", reward }, { "best_level", best },
                { "fps", fps }, { "fps_low", fpsLow } });
        }

        /// <summary>
        /// A first-session step, reported once per install. A player who already had
        /// progress when these events arrived (an update from 1.0) is not a first session.
        /// </summary>
        static void First(string step)
        {
            if (firstSent.Contains(step) || !Live || !Enabled || !allowed) return;
            if (PlayerPrefs.GetInt(FirstKey + "checked", 0) == 0)
            {
                PlayerPrefs.SetInt(FirstKey + "checked", 1);
                PlayerStats stats = PlayerStats.Instance;
                bool veteran = (stats != null && (stats.Form > 0 || stats.TotalLevel > 0 || stats.Arms > 1))
                    || (Wallet.Instance != null && Wallet.Instance.Scrap > 0);
                if (veteran)
                    foreach (string s in new[] { "first_scrap_collected", "first_bank", "first_upgrade" })
                        PlayerPrefs.SetInt(FirstKey + s, 1);
            }

            if (PlayerPrefs.GetInt(FirstKey + step, 0) == 1)
            {
                firstSent.Add(step);
                return;
            }
            if (!Send(new CustomEvent(step) { { "seconds_played", Mathf.RoundToInt(PlaySeconds) } })) return;
            PlayerPrefs.SetInt(FirstKey + step, 1); // only once it has really gone out
            firstSent.Add(step);
        }

        static bool Send(CustomEvent e)
        {
            if (!Live || !Enabled || !allowed) return false;
            try
            {
                AnalyticsService.Instance.RecordEvent(e);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Analytics event dropped: " + ex.Message);
                return false;
            }
        }
    }
}
