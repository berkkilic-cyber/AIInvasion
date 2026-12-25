using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>Where the story keeps what it has unlocked: PlayerPrefs in the game, a dictionary in the tests.</summary>
    public interface IStoryStore
    {
        int GetInt(string key, int otherwise);
        void SetInt(string key, int value);
        void Save();
    }

    /// <summary>
    /// A save's story: which logs are unlocked, the unread dot, the exit door, and the queue
    /// that shows new logs. No scene, no Unity clock: the game and the tests drive it.
    /// Keys start with rogueai.story.
    /// </summary>
    public class StoryBook
    {
        public const string Prefix = "rogueai.story.";
        public const string StartedKey = Prefix + "started";
        public const string UnreadKey = Prefix + "unread";
        public const string ExitKey = Prefix + "exit_open";
        const string LogKey = Prefix + "log.";

        readonly IStoryStore store;
        readonly Balance.StoryConfig config;

        public readonly StoryLogic.Queue Queue = new StoryLogic.Queue();

        public StoryBook(IStoryStore store, Balance.StoryConfig config)
        {
            this.store = store;
            this.config = config ?? new Balance.StoryConfig();
            Queue.LogSeconds = this.config.logSeconds;
            Queue.LineSeconds = this.config.lineSeconds;
            Queue.GapSeconds = this.config.gapSeconds;
        }

        /// <summary>The logs in list order: balance.json's, or the built-in sector 1 list if it has none.</summary>
        public Balance.StoryLogDef[] Logs => config.logs != null && config.logs.Length > 0 ? config.logs : StoryLogic.DefaultLogs;

        public int Total => Logs.Length;

        public bool IsUnlocked(string id) => store.GetInt(LogKey + id, 0) == 1;

        public int UnlockedCount
        {
            get
            {
                int n = 0;
                foreach (Balance.StoryLogDef def in Logs)
                    if (def != null && IsUnlocked(def.id)) n++;
                return n;
            }
        }

        /// <summary>True once this save has been through the story's first launch (a backfill, or a new game).</summary>
        public bool Started => store.GetInt(StartedKey, 0) == 1;

        /// <summary>A log is waiting to be read in the LOGS list: the dot on its button.</summary>
        public bool Unread => store.GetInt(UnreadKey, 0) == 1;

        public void MarkRead()
        {
            store.SetInt(UnreadKey, 0);
            store.Save();
        }

        public bool ExitOpen => store.GetInt(ExitKey, 0) == 1;

        public void SetExitOpen()
        {
            store.SetInt(ExitKey, 1);
            store.Save();
        }

        /// <summary>
        /// The first launch of a save that was already played before logs existed: every log
        /// it has already earned is unlocked quietly, and one line says how many. Returns
        /// their ids. Does nothing the second time.
        /// </summary>
        public List<string> Backfill(StoryLogic.Facts facts, string summaryFormat)
        {
            var ids = new List<string>();
            if (Started) return ids;
            foreach (Balance.StoryLogDef def in StoryLogic.NewlyMet(Logs, facts, IsUnlocked))
            {
                store.SetInt(LogKey + def.id, 1);
                ids.Add(def.id);
            }
            store.SetInt(StartedKey, 1);
            if (ids.Count > 0)
            {
                store.SetInt(UnreadKey, 1);
                Queue.Add(new StoryLogic.Item { title = string.Format(summaryFormat ?? "{0}", ids.Count) });
            }
            store.Save();
            return ids;
        }

        /// <summary>The first launch of a new game: nothing to recover, the logs come as they are earned.</summary>
        public void StartFresh()
        {
            if (Started) return;
            store.SetInt(StartedKey, 1);
            store.Save();
        }

        /// <summary>Unlocks every log whose trigger is now met and queues each one. Returns their ids.</summary>
        public List<string> Check(StoryLogic.Facts facts, System.Func<string, string> text)
        {
            var ids = new List<string>();
            foreach (Balance.StoryLogDef def in StoryLogic.NewlyMet(Logs, facts, IsUnlocked))
            {
                Unlock(def.id, text);
                ids.Add(def.id);
            }
            return ids;
        }

        /// <summary>Unlocks one log and queues it. False if it was already unlocked.</summary>
        public bool Unlock(string id, System.Func<string, string> text)
        {
            if (string.IsNullOrEmpty(id) || IsUnlocked(id)) return false;
            store.SetInt(LogKey + id, 1);
            store.SetInt(UnreadKey, 1);
            store.Save();
            Queue.Add(new StoryLogic.Item
            {
                id = id,
                isLog = true,
                title = text != null ? text("story." + id + ".title") : id,
                text = text != null ? text("story." + id + ".text") : null
            });
            return true;
        }

        /// <summary>A plain line in the queue (the exit lines).</summary>
        public void Say(string line)
        {
            Queue.Add(new StoryLogic.Item { title = line });
        }
    }

    /// <summary>
    /// The story in the running game (1.3): short lab logs unlocked by progress, shown in the
    /// log line one at a time, listed in LOGS, and the exit door's finale. The numbers and the
    /// list are in balance.json (story), the text in Strings (story.*).
    /// </summary>
    public static class Story
    {
        class PrefsStore : IStoryStore
        {
            public int GetInt(string key, int otherwise) => PlayerPrefs.GetInt(key, otherwise);
            public void SetInt(string key, int value) => PlayerPrefs.SetInt(key, value);
            public void Save() => PlayerPrefs.Save();
        }

        struct Pending
        {
            public string log;
            public int count, form;
            public bool backfill;
        }

        static StoryBook book;
        static bool oldSave, began;
        static float readyAt = -1f;
        static int lastFrame = -1;
        static float nextCheck;
        static readonly List<Pending> unsent = new List<Pending>();
        static float nextSend;
        static bool goToFactory;

        public static StoryBook Book
        {
            get
            {
                if (book == null) book = new StoryBook(new PrefsStore(), Balance.Data.story);
                return book;
            }
        }

        /// <summary>What a save from before 1.3 looks like: it has scrap, a form or play time saved, and no story yet.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void LookAtSave()
        {
            book = null;
            began = false;
            readyAt = -1f;
            lastFrame = -1;
            unsent.Clear();
            oldSave = PlayerPrefs.GetInt(StoryBook.StartedKey, 0) == 0
                && (PlayerPrefs.HasKey("rogueai.scrap") || PlayerPrefs.HasKey("rogueai.form") || PlayerPrefs.HasKey("rogueai.playseconds"));
        }

        public static bool Unread => Book.Unread;
        public static int Count => Book.UnlockedCount;
        public static int Total => Shown.Length;

        /// <summary>The LOGS list: the factory's logs (1.3) only once the factory is open, so a lab player isn't shown its hints.</summary>
        public static Balance.StoryLogDef[] Shown
        {
            get
            {
                Balance.StoryLogDef[] all = Book.Logs;
                if (Sectors.IsUnlocked(Sectors.Factory)) return all;
                var lab = new System.Collections.Generic.List<Balance.StoryLogDef>();
                foreach (Balance.StoryLogDef def in all)
                    if (def != null && def.sector != Sectors.Factory) lab.Add(def);
                return lab.ToArray();
            }
        }
        public static bool ExitOpen => Book.ExitOpen;

        /// <summary>The line to draw this frame, or null. Set by Tick.</summary>
        public static StoryLogic.Item Showing { get; private set; }

        /// <summary>
        /// Once a frame, from the HUD. <paramref name="blocked"/>: a card, panel or toast is up,
        /// so no line starts and the one up waits.
        /// </summary>
        public static void Tick(bool blocked)
        {
            if (Time.frameCount == lastFrame) return;
            lastFrame = Time.frameCount;
            SendUnsent();

            // Nothing before the launch questions are over: the first log is timed from them,
            // and the backfill's events need analytics running.
            if (!Privacy.Done)
            {
                Showing = null;
                return;
            }
            if (readyAt < 0f) readyAt = Time.unscaledTime;
            PlayerStats stats = PlayerStats.Instance;
            if (stats == null)
            {
                Showing = null;
                return;
            }

            if (!began)
            {
                began = true;
                if (!Book.Started)
                {
                    if (oldSave)
                    {
                        StoryLogic.Facts facts = Facts(stats);
                        facts.booted = true; // an old save has had its first launch
                        List<string> ids = Book.Backfill(facts, Strings.Get("story.backfill"));
                        int n = 0;
                        foreach (string id in ids) Record(id, ++n, stats.Form, true);
                    }
                    else Book.StartFresh();
                }
            }

            if (Time.unscaledTime >= nextCheck)
            {
                nextCheck = Time.unscaledTime + 0.5f;
                CheckNow(stats);
            }

            Showing = Book.Queue.Tick(Time.unscaledDeltaTime, blocked || DoorCardUp || TravelCardUp);
            if (goToFactory && Showing == null && Book.Queue.Waiting == 0)
            {
                goToFactory = false;
                Sectors.EnterFactory();
            }
        }

        static void CheckNow(PlayerStats stats)
        {
            int before = Book.UnlockedCount;
            List<string> ids = Book.Check(Facts(stats), Strings.Get);
            for (int i = 0; i < ids.Count; i++) Record(ids[i], before + i + 1, stats.Form, false);
        }

        static StoryLogic.Facts Facts(PlayerStats stats)
        {
            return new StoryLogic.Facts
            {
                booted = readyAt >= 0f && Time.unscaledTime - readyAt >= Balance.Data.story.bootDelaySeconds,
                // The sector 1 logs follow the lab's progress, wherever the robot is (1.3).
                form = Sectors.InLab ? stats.Form : Sectors.FormOf(Sectors.Lab),
                coresEarned = Memory.Earned,
                exitOpen = Book.ExitOpen,
                bossDefeats = name => Balance.BossDefeatsIn(Sectors.Lab, name),
                factoryEntered = !Sectors.InLab || PlayerPrefs.GetInt("rogueai.sector.visited." + Sectors.Factory, 0) == 1,
                factoryForm = Sectors.InLab ? Sectors.FormOf(Sectors.Factory) : stats.Form,
                factoryExitReached = factoryExitReached,
                factoryBossDefeats = name => Balance.BossDefeatsIn(Sectors.Factory, name)
            };
        }

        public static void MarkRead() => Book.MarkRead();

        static bool factoryExitReached;

        /// <summary>From the arena: a Megafoundry has come up to the factory's sealed exit (its log, 1.3).</summary>
        public static void AtFactoryExit(bool atDoor)
        {
            if (!atDoor) return;
            factoryExitReached = true;
            StoryScenes.ArmyFound();
        }

        // ---------- Analytics, retried until analytics is running ----------

        static void Record(string log, int count, int form, bool backfill)
        {
            unsent.Add(new Pending { log = log, count = count, form = form, backfill = backfill });
            nextSend = 0f;
            SendUnsent();
        }

        static void SendUnsent()
        {
            if (unsent.Count == 0 || Time.unscaledTime < nextSend) return;
            nextSend = Time.unscaledTime + 5f;
            while (unsent.Count > 0)
            {
                Pending p = unsent[0];
                if (!Telemetry.StoryLogUnlocked(p.log, p.count, p.form, p.backfill)) return;
                unsent.RemoveAt(0);
            }
        }

        // ---------- The exit door ----------

        /// <summary>The "Leave the lab?" card is up.</summary>
        public static bool DoorCardUp { get; private set; }

        /// <summary>The door is opening now (the leaves are moving).</summary>
        public static bool Opening { get; private set; }

        /// <summary>The player said NOT YET and has not walked away from the door since.</summary>
        public static bool DeclinedHere { get; private set; }

        /// <summary>Raised when OPEN is pressed: the arena plays the door, then calls DoorOpened.</summary>
        public static event System.Action DoorOpening;

        /// <summary>The open door's card, once the factory exists: "Go to the factory?" (1.3).</summary>
        public static bool TravelCardUp { get; private set; }

        /// <summary>From the arena, each time the robot is checked at the lab's exit door.</summary>
        public static void AtDoor(bool atDoor, bool farFromDoor, bool finalForm)
        {
            if (farFromDoor) DeclinedHere = false;
            bool show = StoryLogic.ShowDoorCard(finalForm, atDoor, ExitOpen, Opening, DeclinedHere);
            if (show) DoorCardUp = true;
            else if (!atDoor) DoorCardUp = false;

            bool travel = atDoor && ExitOpen && !Opening && !DeclinedHere && Balance.Data.story.factoryAvailable && !Sectors.Travelling;
            if (travel) TravelCardUp = true;
            else if (!atDoor) TravelCardUp = false;
        }

        public static void NotYet()
        {
            DoorCardUp = false;
            TravelCardUp = false;
            DeclinedHere = true;
        }

        /// <summary>GO on the open door's card.</summary>
        public static void GoThroughDoor()
        {
            TravelCardUp = false;
            Sectors.EnterFactory();
        }

        public static void Open()
        {
            if (Opening || ExitOpen) return;
            DoorCardUp = false;
            Opening = true;
            PlayerStats stats = PlayerStats.Instance;
            Telemetry.ExitOpened(stats != null ? stats.Form : 0, Telemetry.PlayMinutes);
            if (DoorOpening != null) DoorOpening();
            else DoorOpened(); // no door in the scene to play: carry on
        }

        /// <summary>The door has finished opening: the exit log, the three lines, then the factory or "next update".</summary>
        public static void DoorOpened()
        {
            Opening = false;
            if (ExitOpen) return;
            Book.SetExitOpen();
            PlayerStats stats = PlayerStats.Instance;
            if (Book.Unlock("exit", Strings.Get)) Record("exit", Book.UnlockedCount, stats != null ? stats.Form : 0, false);
            if (Balance.Data.story.scenes.enabled && Balance.Data.story.factoryAvailable)
            {
                // The film has said it all, and it ends walking out: straight on to the factory. The log shows there.
                Sectors.EnterFactory();
                return;
            }
            Book.Say(Strings.Get("story.exit.1"));
            Book.Say(Strings.Get("story.exit.2"));
            Book.Say(Strings.Get("story.exit.3"));
            if (Balance.Data.story.factoryAvailable) goToFactory = true; // once the lines have been read
            else Book.Say(Strings.Get("story.exit.factory_soon"));
        }

        /// <summary>Erase Progress (a testing tool): forget every log and close the door.</summary>
        public static void ResetProgress()
        {
            PlayerPrefs.DeleteKey(StoryBook.StartedKey);
            PlayerPrefs.DeleteKey(StoryBook.UnreadKey);
            PlayerPrefs.DeleteKey(StoryBook.ExitKey);
            foreach (Balance.StoryLogDef def in Book.Logs)
                if (def != null) PlayerPrefs.DeleteKey(StoryBook.Prefix + "log." + def.id);
            Book.Queue.Clear();
            began = false;
            oldSave = false;
            DoorCardUp = TravelCardUp = Opening = DeclinedHere = false;
            StoryScenes.ResetProgress();
        }
    }
}
