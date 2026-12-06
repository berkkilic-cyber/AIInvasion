using System.Collections.Generic;
using NUnit.Framework;

namespace RogueAI.Tests
{
    /// <summary>The supply drop formula (DropLogic) and the rolling earnings record behind it.</summary>
    public class DropTests
    {
        [Test]
        public void BestWindowIsTheBestRunOfMinutes()
        {
            var minutes = new List<int> { 100, 100, 900, 900, 900, 100, 100 };
            Assert.AreEqual(2700, DropLogic.BestWindow(minutes, 3));
            Assert.AreEqual(900, DropLogic.BestWindow(minutes, 1));
        }

        [Test]
        public void ShortHistoryPaysWhatThereIs()
        {
            Assert.AreEqual(300, DropLogic.BestWindow(new List<int> { 100, 200 }, 10));
            Assert.AreEqual(0, DropLogic.BestWindow(new List<int>(), 10));
        }

        [Test]
        public void PaysTheBestTenMinutes()
        {
            var minutes = new List<int>();
            for (int i = 0; i < 30; i++) minutes.Add(i < 10 ? 2300 : 1800); // a good spell, then a slower one
            long best = DropLogic.BestWindow(minutes, 10);
            Assert.AreEqual(23000, best);
            Assert.AreEqual(23000, DropLogic.Payout(best, 5000, 2f, 0, 0f, 25));
        }

        [Test]
        public void NeverLessThanTheFloorInTanks()
        {
            // A new or idle player has earned nothing lately: the floor of two full tanks pays.
            Assert.AreEqual(10000, DropLogic.Payout(0, 5000, 2f, 0, 0f, 25));
            Assert.AreEqual(10000, DropLogic.Payout(9999, 5000, 2f, 0, 0f, 25));
            Assert.AreEqual(25, DropLogic.Payout(0, 0, 2f, 0, 0f, 25));
        }

        [Test]
        public void TheCapIsOffAtZeroAndNeverBeatsTheFloor()
        {
            Assert.AreEqual(230000, DropLogic.Payout(230000, 50400, 2f, 1420000, 0f, 25));
            Assert.AreEqual(113600, DropLogic.Payout(230000, 50400, 2f, 1420000, 0.08f, 25));
            Assert.AreEqual(100800, DropLogic.Payout(230000, 50400, 2f, 1000000, 0.05f, 25));
        }

        [Test]
        public void TheRecordSurvivesBeingSaved()
        {
            var minutes = new List<int> { 0, 12, 340000, 7 };
            CollectionAssert.AreEqual(minutes, Earnings.Parse(Earnings.Join(minutes)));
            Assert.AreEqual(0, Earnings.Parse("").Count);
            CollectionAssert.AreEqual(new List<int> { 5 }, Earnings.Parse("x,5,-3"));
        }

        [Test]
        public void EveryDropLineIsInTheStringsTable()
        {
            foreach (string key in new[] { "drop.inbound", "drop.next", "drop.label.scrap", "drop.label.golden", "drop.label.surge",
                "drop.short.scrap", "drop.short.surge", "drop.log.scrap", "drop.log.golden", "drop.log.surge",
                "drop.verb.claim", "drop.verb.ad", "drop.loading" })
                Assert.IsTrue(Strings.Has(key), key);
        }
    }
}
