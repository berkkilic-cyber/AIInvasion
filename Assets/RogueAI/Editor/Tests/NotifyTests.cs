using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace RogueAI.Tests
{
    /// <summary>The free first drone, and when local notifications may fire (NotifyLogic).</summary>
    public class NotifyTests
    {
        static readonly DateTime Noon = new DateTime(2026, 12, 7, 12, 0, 0);

        static List<NotifyLogic.Item> Plan(DateTime left, params NotifyLogic.Item[] wanted)
        {
            return NotifyLogic.Plan(wanted, left, 22f, 9f, 2f, 60f, 2);
        }

        [Test]
        public void FreeDroneIsGrantedOnce()
        {
            Assert.IsFalse(DroneLogic.GrantsFree(0, 0, false), "not before the first evolution");
            Assert.IsTrue(DroneLogic.GrantsFree(1, 0, false), "at the first evolution");
            Assert.IsTrue(DroneLogic.GrantsFree(3, 0, false), "an existing player past it with no drone");
            Assert.IsFalse(DroneLogic.GrantsFree(1, 0, true), "never a second time");
            Assert.IsFalse(DroneLogic.GrantsFree(2, 1, false), "a player who owns drones keeps them, no more");
            Assert.IsFalse(DroneLogic.GrantsFree(2, 2, false));
        }

        [Test]
        public void NothingInTheQuietHours()
        {
            // Wanted at 23:30 and at 03:00: both wait for 09:00.
            Assert.AreEqual(Noon.Date.AddDays(1).AddHours(9), NotifyLogic.Allowed(Noon.Date.AddHours(23.5), Noon, 22f, 9f, 2f));
            Assert.AreEqual(Noon.Date.AddDays(1).AddHours(9), NotifyLogic.Allowed(Noon.Date.AddDays(1).AddHours(3), Noon, 22f, 9f, 2f));
            // 21:59 and 09:00 are fine as they are.
            DateTime late = Noon.Date.AddHours(21).AddMinutes(59);
            Assert.AreEqual(late, NotifyLogic.Allowed(late, Noon, 22f, 9f, 2f));
            Assert.IsFalse(NotifyLogic.Quiet(Noon.Date.AddHours(9), 22f, 9f));
            Assert.IsTrue(NotifyLogic.Quiet(Noon.Date.AddHours(22), 22f, 9f));

            var random = new Random(3);
            for (int i = 0; i < 300; i++)
            {
                DateTime left = Noon.AddMinutes(random.Next(0, 3000));
                var wanted = new List<NotifyLogic.Item>();
                for (int n = 0; n < 5; n++) wanted.Add(new NotifyLogic.Item("t" + n, left.AddMinutes(random.Next(0, 6000)), n));
                foreach (NotifyLogic.Item item in NotifyLogic.Plan(wanted, left, 22f, 9f, 2f, 60f, 2))
                    Assert.IsFalse(NotifyLogic.Quiet(item.at, 22f, 9f), item.at.ToString());
            }
        }

        [Test]
        public void NothingWithinTwoHoursOfPlaying()
        {
            var plan = Plan(Noon, new NotifyLogic.Item("storage_full", Noon.AddMinutes(10), 0));
            Assert.AreEqual(1, plan.Count);
            Assert.AreEqual(Noon.AddHours(2), plan[0].at);
        }

        [Test]
        public void AtMostTwoADayAndTheImportantOnesStay()
        {
            var plan = Plan(Noon,
                new NotifyLogic.Item("missions_reset", Noon.AddHours(3), 3),
                new NotifyLogic.Item("frenzy_ready", Noon.AddHours(4), 2),
                new NotifyLogic.Item("storage_full", Noon.AddHours(6), 0),
                new NotifyLogic.Item("comeback_24h", Noon.AddHours(24), 1));
            var perDay = new Dictionary<DateTime, int>();
            foreach (NotifyLogic.Item item in plan)
            {
                int n;
                perDay.TryGetValue(item.at.Date, out n);
                perDay[item.at.Date] = n + 1;
            }
            foreach (int n in perDay.Values) Assert.LessOrEqual(n, 2);
            Assert.IsTrue(plan.Exists(i => i.type == "storage_full"), "the most important of the day is kept");
            Assert.IsTrue(plan.Exists(i => i.type == "frenzy_ready"));
            Assert.IsFalse(plan.Exists(i => i.type == "missions_reset"), "the least important of three is dropped");
            Assert.IsTrue(plan.Exists(i => i.type == "comeback_24h"), "the next day has room");
        }

        [Test]
        public void TwoPushedToTheMorningAreKeptApart()
        {
            DateTime evening = Noon.Date.AddHours(21);
            var plan = Plan(evening,
                new NotifyLogic.Item("storage_full", evening.AddHours(3), 0),
                new NotifyLogic.Item("missions_reset", evening.Date.AddDays(1), 3));
            Assert.AreEqual(2, plan.Count);
            Assert.AreEqual(evening.Date.AddDays(1).AddHours(9), plan[0].at);
            Assert.GreaterOrEqual((plan[1].at - plan[0].at).TotalMinutes, 60.0);
        }

        [Test]
        public void ComebackGiftNeedsADayAway()
        {
            float[] hours = { 24f, 72f };
            Assert.AreEqual(-1, NotifyLogic.ComebackGift(23.9 * 3600, hours));
            Assert.AreEqual(0, NotifyLogic.ComebackGift(24 * 3600, hours));
            Assert.AreEqual(0, NotifyLogic.ComebackGift(71 * 3600, hours));
            Assert.AreEqual(1, NotifyLogic.ComebackGift(100 * 3600, hours));
        }

        [Test]
        public void EveryNotificationLineIsInTheStringsTable()
        {
            foreach (string type in new[] { Notifier.StorageFull, Notifier.MissionsReset, Notifier.FrenzyReady, Notifier.Comeback24, Notifier.Comeback3d })
            {
                Assert.IsTrue(Strings.Has("notify." + type + ".title"), type);
                Assert.IsTrue(Strings.Has("notify." + type + ".body"), type);
            }
            foreach (string key in new[] { "gift.title", "gift.line", "gift.ok", "storage.label", "storage.full", "comeback.gift",
                "notify.ask.title", "notify.ask.line", "notify.ask.yes", "notify.ask.no",
                "settings.notify.name", "settings.notify.on", "settings.notify.off", "settings.notify.blocked" })
                Assert.IsTrue(Strings.Has(key), key);
        }
    }
}
