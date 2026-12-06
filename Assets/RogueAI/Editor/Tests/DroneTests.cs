using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace RogueAI.Tests
{
    /// <summary>The collector drones' decisions and the dock storage's sums (DroneLogic).</summary>
    public class DroneTests
    {
        static readonly Vector3 FarRobot = new Vector3(100f, 0f, 100f);

        [Test]
        public void ChoosesNearestToTheDroneNotTheRobot()
        {
            var pieces = new List<Vector3> { new Vector3(10f, 0f, 0f), new Vector3(2f, 0f, 0f), new Vector3(30f, 0f, 0f) };
            var taken = new List<bool> { false, false, false };
            // The robot stands next to the far piece: the old drones would have gone for that one.
            Assert.AreEqual(1, DroneLogic.Choose(Vector3.zero, pieces, taken, new Vector3(38f, 0f, 0f), 7f));
        }

        [Test]
        public void CollectsWithTheRobotsTankFull()
        {
            // The choice takes no tank, load or capacity at all: a full tank cannot stop it.
            var pieces = new List<Vector3> { new Vector3(5f, 0f, 5f) };
            Assert.AreEqual(0, DroneLogic.Choose(Vector3.zero, pieces, new List<bool> { false }, FarRobot, 7f));
        }

        [Test]
        public void SkipsScrapNearTheRobot()
        {
            var pieces = new List<Vector3> { new Vector3(1f, 0f, 0f), new Vector3(20f, 0f, 0f) };
            var taken = new List<bool> { false, false };
            Assert.AreEqual(1, DroneLogic.Choose(Vector3.zero, pieces, taken, new Vector3(2f, 0f, 0f), 7f));
            Assert.AreEqual(-1, DroneLogic.Choose(Vector3.zero, new List<Vector3> { new Vector3(1f, 0f, 0f) }, new List<bool> { false }, new Vector3(2f, 0f, 0f), 7f));
        }

        [Test]
        public void TwoDronesNeverShareATarget()
        {
            var random = new System.Random(7);
            for (int round = 0; round < 200; round++)
            {
                var pieces = new List<Vector3>();
                var taken = new List<bool>();
                int n = random.Next(1, 12);
                for (int i = 0; i < n; i++)
                {
                    pieces.Add(new Vector3((float)random.NextDouble() * 40f - 20f, 0f, (float)random.NextDouble() * 40f - 20f));
                    taken.Add(false);
                }
                // Both drones start at the same spot: the worst case for picking the same piece.
                int first = DroneLogic.Choose(Vector3.zero, pieces, taken, FarRobot, 7f);
                Assert.GreaterOrEqual(first, 0);
                taken[first] = true; // the first drone's reservation
                int second = DroneLogic.Choose(Vector3.zero, pieces, taken, FarRobot, 7f);
                Assert.AreNotEqual(first, second);
                if (n == 1) Assert.AreEqual(-1, second);
            }
        }

        [Test]
        public void ATargetThatDisappearsIsReplacedAtOnce()
        {
            var pieces = new List<Vector3> { new Vector3(2f, 0f, 0f), new Vector3(6f, 0f, 0f) };
            var taken = new List<bool> { false, false };
            Assert.AreEqual(0, DroneLogic.Choose(Vector3.zero, pieces, taken, FarRobot, 7f));
            taken[0] = true; // gone: the robot got there first
            Assert.AreEqual(1, DroneLogic.Choose(Vector3.zero, pieces, taken, FarRobot, 7f));
        }

        [Test]
        public void StorageFillsAtTheRateAndStopsAtCapacityOnline()
        {
            float capacity = DroneLogic.Capacity(500f, 3f); // 90,000
            Assert.AreEqual(90000f, capacity, 0.01f);
            float stored = 0f;
            // A frame at a time for an hour with two drones: 60,000.
            for (int i = 0; i < 3600; i++) stored = DroneLogic.Fill(stored, capacity, 500f, 2, 1.0);
            Assert.AreEqual(60000f, stored, 5f);
            for (int i = 0; i < 3600; i++) stored = DroneLogic.Fill(stored, capacity, 500f, 2, 1.0);
            Assert.AreEqual(capacity, stored, 0.01f);
        }

        [Test]
        public void StorageStopsAtCapacityOffline()
        {
            float capacity = DroneLogic.Capacity(500f, 3f);
            // One drone, exactly three hours: full. A week away: still exactly full.
            Assert.AreEqual(capacity, DroneLogic.Fill(0f, capacity, 500f, 1, 3 * 3600.0), 0.01f);
            Assert.AreEqual(capacity, DroneLogic.Fill(0f, capacity, 500f, 1, 7 * 24 * 3600.0), 0.01f);
            // The same hour gives the same scrap in play and away.
            Assert.AreEqual(30000f, DroneLogic.Fill(0f, capacity, 500f, 1, 3600.0), 0.01f);
        }

        [Test]
        public void NoDronesNoScrapAndACarriedOverHaulIsKept()
        {
            Assert.AreEqual(10f, DroneLogic.Fill(10f, 1000f, 500f, 0, 3600.0));
            Assert.AreEqual(5000f, DroneLogic.Fill(5000f, 1000f, 500f, 2, 3600.0)); // over capacity from an older build: left alone
        }

        [Test]
        public void StorageNeverHoldsMoreThanItsShareOfTheNextEvolution()
        {
            // An upgraded early drone: 66,000 by the hours, 7,000 by the cap (35% of 20,000).
            Assert.AreEqual(7000f, DroneLogic.CappedCapacity(66000f, 20000, 0.35f), 0.01f);
            // Under the cap nothing changes.
            Assert.AreEqual(90000f, DroneLogic.CappedCapacity(90000f, 1000000, 0.35f), 0.01f);
            // A share of 0 turns the cap off; no goal (the last form) leaves it alone too.
            Assert.AreEqual(66000f, DroneLogic.CappedCapacity(66000f, 20000, 0f), 0.01f);
            Assert.AreEqual(66000f, DroneLogic.CappedCapacity(66000f, 0, 0.35f), 0.01f);
            // What the shipped config says.
            Assert.AreEqual(0.35f, Balance.Data.drones.maxStorageGoalShare, 0.0001f);
            // Filling stops at the capped figure.
            Assert.AreEqual(7000f, DroneLogic.Fill(0f, DroneLogic.CappedCapacity(66000f, 20000, 0.35f), 200f, 1, 36000.0), 0.01f);
        }

        [Test]
        public void TheStorageCapGrowsWithTheStorageUpgrade()
        {
            Balance.DronesConfig cfg = Balance.Data.drones;
            Assert.AreEqual(0.03f, cfg.maxStorageGoalSharePerLevel, 0.0001f);
            Assert.AreEqual(0.35f, DroneLogic.StorageGoalShare(cfg.maxStorageGoalShare, cfg.maxStorageGoalSharePerLevel, 0), 0.0001f);
            Assert.AreEqual(0.50f, DroneLogic.StorageGoalShare(cfg.maxStorageGoalShare, cfg.maxStorageGoalSharePerLevel, 5), 0.0001f);
            Assert.AreEqual(0f, DroneLogic.StorageGoalShare(0f, 0.03f, 5)); // a cap that is off stays off
            // Every level makes room, even for a drone far over the cap.
            float last = 0f;
            for (int level = 0; level <= 5; level++)
            {
                float capacity = DroneLogic.CappedCapacity(1518000f, 1420000, DroneLogic.StorageGoalShare(0.35f, 0.03f, level));
                Assert.Greater(capacity, last);
                last = capacity;
            }
            Assert.AreEqual(710000f, last, 1f); // half of the 1,420,000 evolution at level 5
        }

        [Test]
        public void StringsTableHasEveryDroneLine()
        {
            foreach (string key in new[] { "drone.storage.collected", "away.title", "away.collected", "away.while", "away.storage.full",
                "away.storage.part", "memory.storage.name", "memory.storage.detail", "memory.pod.detail", "memory.speed.detail" })
                Assert.IsTrue(Strings.Has(key), key);
            Assert.AreEqual("a b", Strings.Parse("# note\nx = a b\n")["x"]);
        }
    }
}
