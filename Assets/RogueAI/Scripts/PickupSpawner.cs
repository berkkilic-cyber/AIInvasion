using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// Keeps a thin layer of loose scrap on the floor. Most scrap now comes from destroying
    /// objects and machines (see EnemyDef), so this is only the rank 1 litter near the dock
    /// that a vacuum would pick up. Must sit at the world origin.
    /// </summary>
    public class PickupSpawner : MonoBehaviour
    {
        [System.Serializable]
        public class Band
        {
            public int rank;
            public float minDockDistance;
            public float maxDockDistance;
            public int targetCount;
            [System.NonSerialized] public readonly List<Pickup> alive = new List<Pickup>();
        }

        // ---- Balance: where each rank spawns and how much of it ----
        public Band[] bands =
        {
            new Band { rank = 1, minDockDistance = 4f, maxDockDistance = 15f, targetCount = 25 }
        };

        public float halfSize = 37f;
        public float respawnInterval = 1.5f;
        [Range(0f, 1f)] public float batteryChance = 0.15f;

        float timer;

        void Start()
        {
            Physics.SyncTransforms(); // obstacles were created this frame
            foreach (Band band in bands)
                for (int i = 0; i < band.targetCount; i++) Spawn(band);
        }

        void Update()
        {
            timer += Time.deltaTime;
            if (timer < respawnInterval) return;
            timer = 0f;

            foreach (Band band in bands)
            {
                band.alive.RemoveAll(p => p == null);
                if (band.alive.Count < band.targetCount) Spawn(band);
            }
        }

        void Spawn(Band band)
        {
            for (int tries = 0; tries < 30; tries++)
            {
                Vector3 p = new Vector3(Random.Range(-halfSize, halfSize), 0f, Random.Range(-halfSize, halfSize));
                float dist = p.magnitude;
                if (dist < band.minDockDistance || dist > band.maxDockDistance) continue;
                if (Physics.CheckSphere(p + Vector3.up * 0.6f, 0.45f)) continue; // inside an obstacle

                bool battery = Random.value < batteryChance;
                band.alive.Add(Pickup.Create(transform, p, band.rank, battery));
                return;
            }
        }
    }
}
