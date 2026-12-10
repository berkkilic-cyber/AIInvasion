using System.Collections.Generic;
using NUnit.Framework;

namespace RogueAI.Tests
{
    /// <summary>Sectors (1.3): where each sector keeps its progress, and the finished-sector bonus.</summary>
    public class SectorTests
    {
        /// <summary>Every per-sector key the game uses, as the lab has always written it.</summary>
        static readonly string[] PerSector =
        {
            "rogueai.scrap", "rogueai.form", "rogueai.arms", "rogueai.formbase",
            "rogueai.level.0", "rogueai.level.1", "rogueai.level.2", "rogueai.level.3",
            "rogueai.boss.foreman", "rogueai.frenzy.level", "rogueai.frenzy.best", "rogueai.frenzy.beststage",
            "rogueai.frenzy.clears", "rogueai.frenzy.state", "rogueai.frenzy.visits", "rogueai.frenzy.seconds",
            "rogueai.earn.minutes", "rogueai.drone.storage"
        };

        [Test]
        public void TheLabKeepsItsOldKeys()
        {
            foreach (string key in PerSector) Assert.AreEqual(key, SectorLogic.KeyFor(1, key));
        }

        [Test]
        public void TheFactoryHasKeysOfItsOwn()
        {
            Assert.AreEqual("rogueai.s2.scrap", SectorLogic.KeyFor(2, "rogueai.scrap"));
            Assert.AreEqual("rogueai.s2.level.3", SectorLogic.KeyFor(2, "rogueai.level.3"));
            Assert.AreEqual("rogueai.s2.boss.core_guardian", SectorLogic.KeyFor(2, "rogueai.boss.") + "core_guardian");
            var seen = new HashSet<string>();
            foreach (string key in PerSector)
            {
                string factory = SectorLogic.KeyFor(2, key);
                Assert.AreNotEqual(key, factory);
                Assert.IsTrue(seen.Add(factory));
                Assert.IsFalse(System.Array.IndexOf(PerSector, factory) >= 0, "a factory key must never be a lab key");
            }
        }

        [Test]
        public void TravelBackAndForthKeepsBothSectors()
        {
            // An old 1.2 save: a War Machine at level 62 with 5M scrap, as the lab wrote it.
            var save = new Dictionary<string, int>
            {
                { "rogueai.scrap", 5000000 }, { "rogueai.form", 4 }, { "rogueai.cores", 12 },
                { "rogueai.level.0", 62 }, { "rogueai.level.1", 62 }, { "rogueai.level.2", 62 }, { "rogueai.level.3", 62 }
            };
            int Read(int sector, string key) => save.TryGetValue(SectorLogic.KeyFor(sector, key), out int v) ? v : 0;
            void Write(int sector, string key, int value) => save[SectorLogic.KeyFor(sector, key)] = value;

            // In the factory: everything per sector starts from nothing, the global cores are there.
            Assert.AreEqual(0, Read(2, "rogueai.scrap"));
            Assert.AreEqual(0, Read(2, "rogueai.form"));
            Assert.AreEqual(12, save["rogueai.cores"]);

            Write(2, "rogueai.scrap", 900);
            Write(2, "rogueai.form", 1);
            for (int i = 0; i < 4; i++) Write(2, "rogueai.level." + i, 9);

            // Back in the lab, nothing of it has changed; and the factory's is still there.
            Assert.AreEqual(5000000, Read(1, "rogueai.scrap"));
            Assert.AreEqual(4, Read(1, "rogueai.form"));
            Assert.AreEqual(62, SectorLogic.RobotLevel(new[] { Read(1, "rogueai.level.0"), Read(1, "rogueai.level.1"), Read(1, "rogueai.level.2"), Read(1, "rogueai.level.3") }));
            Assert.AreEqual(900, Read(2, "rogueai.scrap"));
            Assert.AreEqual(9, SectorLogic.RobotLevel(new[] { Read(2, "rogueai.level.0"), Read(2, "rogueai.level.1"), Read(2, "rogueai.level.2"), Read(2, "rogueai.level.3") }));
        }

        [Test]
        public void EachFinishedSectorAddsTheSameBonus()
        {
            Assert.AreEqual(0, SectorLogic.ClearedBonusPercent(0, 25));
            Assert.AreEqual(25, SectorLogic.ClearedBonusPercent(1, 25));
            Assert.AreEqual(50, SectorLogic.ClearedBonusPercent(2, 25));
            Assert.AreEqual(25, Balance.Data.sectors.clearedBonusPercent);
        }

        [Test]
        public void EverySectorHasItsNamesAndFiveForms()
        {
            for (int s = 1; s <= Sectors.Count; s++)
            {
                Assert.IsTrue(Strings.Has("sector." + s + ".name"));
                for (int f = 0; f < 5; f++) Assert.IsTrue(Strings.Has("sector." + s + ".form." + f), "sector." + s + ".form." + f);
            }
            Assert.AreEqual("War Machine", Strings.Get("sector.1.form.4"));
            Assert.AreEqual("Hacked Forklift", Strings.Get("sector.2.form.0"));
        }
    }
}
