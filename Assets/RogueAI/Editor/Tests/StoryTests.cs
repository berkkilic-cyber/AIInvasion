using System.Collections.Generic;
using NUnit.Framework;

namespace RogueAI.Tests
{
    /// <summary>Story logs and the exit door (1.3): StoryLogic and StoryBook, on a save kept in memory.</summary>
    public class StoryTests
    {
        class MemoryStore : IStoryStore
        {
            public readonly Dictionary<string, int> Values = new Dictionary<string, int>();
            public int GetInt(string key, int otherwise) => Values.TryGetValue(key, out int v) ? v : otherwise;
            public void SetInt(string key, int value) => Values[key] = value;
            public void Save() { }
        }

        static Balance.StoryConfig Config()
        {
            return new Balance.StoryConfig { logs = StoryLogic.DefaultLogs, logSeconds = 7f, lineSeconds = 4.5f, gapSeconds = 1.5f };
        }

        static StoryLogic.Facts Facts(int form = 0, bool booted = false, int cores = 0, bool exit = false, params string[] bosses)
        {
            var beaten = new HashSet<string>(bosses);
            return new StoryLogic.Facts
            {
                booted = booted,
                form = form,
                coresEarned = cores,
                exitOpen = exit,
                bossDefeats = name => beaten.Contains(name) ? 1 : 0
            };
        }

        static string Text(string key) => key;

        [Test]
        public void EachTriggerUnlocksItsLogOnce()
        {
            var book = new StoryBook(new MemoryStore(), Config());
            book.StartFresh();

            Assert.AreEqual(0, book.Check(Facts(), Text).Count);
            CollectionAssert.AreEqual(new[] { "boot" }, book.Check(Facts(booted: true), Text));
            CollectionAssert.AreEqual(new[] { "form2" }, book.Check(Facts(1, true), Text));
            CollectionAssert.AreEqual(new[] { "foreman" }, book.Check(Facts(1, true, 0, false, "Foreman"), Text));
            CollectionAssert.AreEqual(new[] { "core" }, book.Check(Facts(1, true, 1, false, "Foreman"), Text));
            CollectionAssert.AreEqual(new[] { "proto" }, book.Check(Facts(1, true, 1, false, "Foreman", "Prototype Zero"), Text));
            CollectionAssert.AreEqual(new[] { "exit" }, book.Check(Facts(1, true, 1, true, "Foreman", "Prototype Zero"), Text));

            // The same facts again, and more defeats of the same bosses: nothing new.
            Assert.AreEqual(0, book.Check(Facts(1, true, 5, true, "Foreman", "Prototype Zero"), Text).Count);
            Assert.IsFalse(book.Unlock("foreman", Text));
            Assert.AreEqual(6, book.UnlockedCount);
            Assert.AreEqual(14, book.Total);
            Assert.IsTrue(book.Unread);
            book.MarkRead();
            Assert.IsFalse(book.Unread);
        }

        [Test]
        public void EveryFormLogUnlocksAtItsForm()
        {
            var book = new StoryBook(new MemoryStore(), Config());
            book.StartFresh();
            CollectionAssert.AreEqual(new[] { "form2", "form3", "form4", "form5" }, book.Check(Facts(4), Text));
        }

        [Test]
        public void BackfillUnlocksQuietlyWithOneSummaryLine()
        {
            var store = new MemoryStore();
            var book = new StoryBook(store, Config());
            // A Humanoid with a memory core who has beaten the three rank 1 bosses and the Mainframe.
            StoryLogic.Facts facts = Facts(3, true, 2, false, "Foreman", "Forklift", "Gatekeeper", "Mainframe");

            List<string> ids = book.Backfill(facts, "Memory recovered: {0} logs. Check LOGS.");
            CollectionAssert.AreEqual(new[] { "boot", "form2", "foreman", "forklift", "gatekeeper", "form3", "mainframe", "core", "form4" }, ids);
            Assert.AreEqual(9, book.UnlockedCount);

            // One line in the queue, no NEW LOG toasts.
            Assert.AreEqual(1, book.Queue.Waiting);
            StoryLogic.Item shown = book.Queue.Tick(0.1f, false);
            Assert.IsFalse(shown.isLog);
            Assert.AreEqual("Memory recovered: 9 logs. Check LOGS.", shown.title);

            // A later check with the same facts finds nothing, and a second backfill does nothing.
            Assert.AreEqual(0, book.Check(facts, Text).Count);
            Assert.AreEqual(0, new StoryBook(store, Config()).Backfill(facts, "{0}").Count);
        }

        [Test]
        public void QueueShowsOneAtATimeAndNeverOverACard()
        {
            var queue = new StoryLogic.Queue { LogSeconds = 7f, LineSeconds = 4.5f, GapSeconds = 1.5f };
            queue.Add(new StoryLogic.Item { id = "a", isLog = true });
            queue.Add(new StoryLogic.Item { id = "b", isLog = true });
            queue.Add(new StoryLogic.Item { id = "c", isLog = true });

            // A card is up: nothing starts, however long it stays.
            for (int i = 0; i < 100; i++) Assert.IsNull(queue.Tick(0.1f, true));

            var order = new List<string>();
            string last = null;
            float t = 0f, firstShown = -1f;
            bool cardWhileShowing = false;
            while (t < 40f)
            {
                // A card comes up for two seconds in the middle of the second log.
                bool blocked = t >= 11f && t < 13f;
                StoryLogic.Item item = queue.Tick(0.05f, blocked);
                if (blocked && item != null) cardWhileShowing = true;
                string now = item != null ? item.id : null;
                if (now != null && now != last && (order.Count == 0 || order[order.Count - 1] != now)) order.Add(now);
                if (now == "a" && firstShown < 0f) firstShown = t;
                last = now;
                t += 0.05f;
            }
            CollectionAssert.AreEqual(new[] { "a", "b", "c" }, order);
            Assert.IsFalse(cardWhileShowing);
            Assert.AreEqual(0, queue.Waiting);
            Assert.IsNull(queue.Current);
        }

        [Test]
        public void QueueLeavesAGapBetweenLines()
        {
            var queue = new StoryLogic.Queue { LogSeconds = 7f, LineSeconds = 4.5f, GapSeconds = 1.5f };
            queue.Add(new StoryLogic.Item { id = "a", isLog = true });
            queue.Add(new StoryLogic.Item { id = "b", isLog = true });
            Assert.AreEqual("a", queue.Tick(0.1f, false).id);
            float t = 0f;
            while (queue.Tick(0.1f, false) != null) t += 0.1f;
            float gap = 0f;
            while (queue.Tick(0.1f, false) == null) gap += 0.1f;
            Assert.AreEqual(7f, t, 0.15f);
            Assert.AreEqual(1.5f, gap, 0.15f);
            Assert.AreEqual("b", queue.Current.id);
        }

        [Test]
        public void DoorCardOnlyForAWarMachineAtAShutDoor()
        {
            Assert.IsTrue(StoryLogic.ShowDoorCard(true, true, false, false, false));
            Assert.IsFalse(StoryLogic.ShowDoorCard(false, true, false, false, false), "not a War Machine");
            Assert.IsFalse(StoryLogic.ShowDoorCard(true, false, false, false, false), "not at the door");
            Assert.IsFalse(StoryLogic.ShowDoorCard(true, true, true, false, false), "already open");
            Assert.IsFalse(StoryLogic.ShowDoorCard(true, true, false, true, false), "opening now");
            Assert.IsFalse(StoryLogic.ShowDoorCard(true, true, false, false, true), "said NOT YET and stayed");
        }

        [Test]
        public void TheDoorStaysOpenAfterARelaunch()
        {
            var store = new MemoryStore();
            var book = new StoryBook(store, Config());
            Assert.IsFalse(book.ExitOpen);
            book.SetExitOpen();
            var relaunched = new StoryBook(store, Config());
            Assert.IsTrue(relaunched.ExitOpen);
            Assert.IsFalse(StoryLogic.ShowDoorCard(true, true, relaunched.ExitOpen, false, false));
        }

        [Test]
        public void FactoryLogsFollowTheFactoryOnly()
        {
            var enter = new Balance.StoryLogDef { id = "f_enter", sector = Sectors.Factory, trigger = "enter" };
            var loader = new Balance.StoryLogDef { id = "f_form2", sector = Sectors.Factory, trigger = "form", value = "1" };
            var press = new Balance.StoryLogDef { id = "f_press", sector = Sectors.Factory, trigger = "boss", value = "The Press" };
            var exit = new Balance.StoryLogDef { id = "f_exit", sector = Sectors.Factory, trigger = "exit" };

            // Lab progress, however far, unlocks no factory log.
            StoryLogic.Facts lab = Facts(4, true, 9, true, "The Press");
            foreach (var def in new[] { enter, loader, press, exit }) Assert.IsFalse(StoryLogic.Met(def, lab), def.id);

            StoryLogic.Facts factory = Facts();
            factory.factoryEntered = true;
            factory.factoryForm = 1;
            factory.factoryBossDefeats = name => name == "The Press" ? 1 : 0;
            Assert.IsTrue(StoryLogic.Met(enter, factory));
            Assert.IsTrue(StoryLogic.Met(loader, factory));
            Assert.IsTrue(StoryLogic.Met(press, factory));
            Assert.IsFalse(StoryLogic.Met(exit, factory));
            factory.factoryExitReached = true;
            Assert.IsTrue(StoryLogic.Met(exit, factory));
        }

        [Test]
        public void TheShippedListAndTextsAreComplete()
        {
            Balance.StoryConfig story = Balance.Data.story;
            Assert.AreEqual(26, story.logs.Length); // 14 lab logs, 12 factory logs (1.3)
            int factory = 0;
            foreach (Balance.StoryLogDef def in story.logs) if (def.sector == Sectors.Factory) factory++;
            Assert.AreEqual(12, factory);
            var ids = new HashSet<string>();
            foreach (Balance.StoryLogDef def in story.logs)
            {
                Assert.IsTrue(ids.Add(def.id), "repeated id " + def.id);
                foreach (string part in new[] { "title", "text", "hint" })
                    Assert.IsTrue(Strings.Has("story." + def.id + "." + part), "missing story." + def.id + "." + part);
            }
            Assert.AreEqual("FACTORY: next update", Strings.Get("dock.factory.name"));
            Assert.AreEqual("The factory is being built. Next update.", Strings.Get("story.exit.factory_soon"));
            for (int i = 1; i <= 3; i++) Assert.IsTrue(Strings.Has("story.exit." + i));
        }
    }
}
