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
    
        [Test]
        public void ShippedConfigIsFourMinutesCappedAtEightPercent()
        {
            Assert.AreEqual(4, Balance.Data.supplyDrop.windowMinutes);
            Assert.AreEqual(0.08f, Balance.Data.supplyDrop.maxGoalShare, 0.0001f);
            // The three stages of the report: early capped, middle the window, late the floor.
            Assert.AreEqual(1600, DropLogic.Payout(4 * 1070, 304, 2f, 20000, 0.08f, 25));
            Assert.AreEqual(40800, DropLogic.Payout(4 * 10200, 12960, 2f, 1000000, 0.08f, 25));
            Assert.AreEqual(100800, DropLogic.Payout(4 * 23000, 50400, 2f, 1420000, 0.08f, 25));
        }

        [Test]
        public void TheEarningsRecordLeavesDoubleScrapOut()
        {
            // No boost, no Double Scrap: the load as it is.
            Assert.AreEqual(1000, DropLogic.RecordedLoad(1000, 1f, 1f));
            // Double Scrap alone pays x2 at the dock; the record keeps x1.
            Assert.AreEqual(1000, DropLogic.RecordedLoad(1000, 2f, 2f));
            // An ad boost of +0.5 with Double Scrap pays x2.5; the record keeps x1.5, the same as without it.
            Assert.AreEqual(1500, DropLogic.RecordedLoad(1000, 2.5f, 2f));
            Assert.AreEqual(1500, DropLogic.RecordedLoad(1000, 1.5f, 1f));
        }

        [Test]
        public void DoubleScrapLinesAreInTheStringsTableAndSayNoPlusOne()
        {
            foreach (string key in new[] { "shop.double.detail", "shop.starter.detail" })
            {
                Assert.IsTrue(Strings.Has(key), key);
                StringAssert.DoesNotContain("+1x", Strings.Get(key));
            }
            StringAssert.Contains("12K", Strings.Format("shop.starter.detail", "12K"));
        }
}
}
