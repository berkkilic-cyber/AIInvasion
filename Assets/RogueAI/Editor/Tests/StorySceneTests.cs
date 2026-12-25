using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace RogueAI.Tests
{
    /// <summary>The story scenes (1.3): which one plays and when, the lines they need, and the exit door coming apart.</summary>
    public class StorySceneTests
    {
        class MemoryStore : IStoryStore
        {
            public readonly Dictionary<string, int> Values = new Dictionary<string, int>();
            public int GetInt(string key, int otherwise) => Values.TryGetValue(key, out int v) ? v : otherwise;
            public void SetInt(string key, int value) => Values[key] = value;
            public void Save() { }
        }

        [Test]
        public void ANewSaveHasEverySceneAhead()
        {
            var book = new StorySceneBook(new MemoryStore());
            book.Look(false, 0);
            Assert.IsFalse(book.Seen(StorySceneBook.Opening));
            Assert.IsFalse(book.Seen(StorySceneBook.Copies));
        }

        [Test]
        public void ASaveUnderWayMissesOnlyWhatHasPassed()
        {
            var store = new MemoryStore();
            var book = new StorySceneBook(store);
            book.Look(true, 3);
            Assert.IsTrue(book.Seen(StorySceneBook.Opening));
            Assert.IsTrue(book.Seen(StorySceneBook.Copies));
            Assert.IsFalse(book.Seen(StorySceneBook.Exit));

            var other = new StorySceneBook(new MemoryStore());
            other.Look(true, 0);
            Assert.IsFalse(other.Seen(StorySceneBook.Copies), "no core yet: that scene is still to come");
        }

        [Test]
        public void AnOpeningThatWasCutShortPlaysAgain()
        {
            var store = new MemoryStore();
            new StorySceneBook(store).Look(false, 0);
            // The app was closed during it; by now the game has saved something, so the save looks played.
            var next = new StorySceneBook(store);
            next.Look(true, 0);
            Assert.IsFalse(next.Seen(StorySceneBook.Opening));
        }

        [Test]
        public void EachSceneIsAskedForOnce()
        {
            var book = new StorySceneBook(new MemoryStore());
            string foreman = StorySceneBook.Boss("foreman");
            Assert.IsTrue(book.Ask(foreman));
            Assert.IsFalse(book.Ask(foreman), "already waiting");
            Assert.AreEqual(foreman, book.Next(false));
            book.MarkSeen(foreman);
            Assert.IsFalse(book.Ask(foreman), "already seen");
            Assert.IsNull(book.Next(false));
        }

        [Test]
        public void ScenesWaitForCardsButAnEvolutionDoesNot()
        {
            var book = new StorySceneBook(new MemoryStore());
            book.Ask(StorySceneBook.Copies);
            Assert.IsNull(book.Next(true));
            Assert.AreEqual(StorySceneBook.Copies, book.Next(false));
            string arm = StorySceneBook.Evolve(1, 1);
            book.Ask(arm);
            Assert.AreEqual(arm, book.Next(true));
        }

        [Test]
        public void AnotherMapForgetsWhatWasWaiting()
        {
            var book = new StorySceneBook(new MemoryStore());
            book.Ask(StorySceneBook.Six);
            book.Forget();
            Assert.AreEqual(0, book.Waiting);
            Assert.IsTrue(book.Ask(StorySceneBook.Six), "not seen, so it can still be asked for");
        }

        [Test]
        public void IdsReadBack()
        {
            string id = StorySceneBook.Evolve(2, 3);
            Assert.IsTrue(StorySceneBook.IsEvolve(id));
            Assert.AreEqual(2, StorySceneBook.EvolveSector(id));
            Assert.AreEqual(3, StorySceneBook.EvolveForm(id));
            Assert.AreEqual("prototype_zero", StorySceneBook.BossOf(StorySceneBook.Boss("prototype_zero")));
        }

        [Test]
        public void SpeedFollowsTheConfiguredLength()
        {
            Assert.AreEqual(1f, StorySceneBook.Speed(26f, 26f));
            Assert.AreEqual(2f, StorySceneBook.Speed(26f, 13f));
            Assert.AreEqual(1f, StorySceneBook.Speed(26f, 0f), "no length in the config: as written");
        }

        [Test]
        public void EveryLineAndEveryLabBossHasItsText()
        {
            var keys = new List<string> { "scene.skip", "scene.title", "scene.who.overseer", "scene.who.guardian", "scene.copies", "scene.six.1", "scene.six.2",
                "scene.exit.sign", "scene.exit.1", "scene.exit.2", "scene.delivery.sign1", "scene.delivery.sign2", "scene.delivery.1", "scene.delivery.2",
                "scene.army", "scene.army.sign1", "scene.army.sign2", "scene.army.sign3" };
            for (int i = 1; i <= 9; i++) keys.Add("scene.open." + i);
            for (int sector = 1; sector <= 2; sector++)
                for (int form = 1; form <= 4; form++) keys.Add("scene.evolve." + sector + "." + form);
            foreach (string name in Balance.Data.story.scenes.copies) keys.Add("scene.boss." + Balance.Id(name));
            keys.Add("scene.boss.core_guardian");
            foreach (string key in keys) Assert.IsTrue(Strings.Has(key), key);
        }

        [Test]
        public void TheSixCopiesAreRealBosses()
        {
            string[] copies = Balance.Data.story.scenes.copies;
            Assert.AreEqual(6, copies.Length);
            foreach (string name in copies)
                Assert.IsTrue(System.Array.Exists(Balance.Data.enemies, d => d.name == name && d.IsBoss), name);
        }

        [Test]
        public void TheExitDoorComesApart()
        {
            var prefab = Resources.Load<GameObject>("Models/Props/ExitDoor");
            MeshFilter filter = prefab.GetComponentInChildren<MeshFilter>();
            Mesh door = filter.sharedMesh;
            Assert.IsTrue(door.isReadable, "the scene splits it at run time");
            Mesh[] parts = ExitDoor.Split(door, prefab.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix);
            Assert.IsNotNull(parts[0], "frame");
            Assert.IsNotNull(parts[1], "left leaf");
            Assert.IsNotNull(parts[2], "right leaf");
            long before = 0, after = 0;
            for (int s = 0; s < door.subMeshCount; s++) before += door.GetIndexCount(s);
            foreach (Mesh m in parts)
                if (m != null)
                {
                    for (int s = 0; s < m.subMeshCount; s++) after += m.GetIndexCount(s);
                    Object.DestroyImmediate(m);
                }
            Assert.AreEqual(before, after, "no triangle lost or doubled");
        }
    }
}
