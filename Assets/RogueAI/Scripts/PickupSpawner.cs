using UnityEngine;

namespace RogueAI
{
    /// <summary>Keeps the arena stocked with scrap. Must sit at the world origin.</summary>
    public class PickupSpawner : MonoBehaviour
    {
        public int targetCount = 140;
        public float halfSize = 27f;
        public float dockClearRadius = 4f;
        public float respawnInterval = 0.3f;
        [Range(0f, 1f)] public float batteryChance = 0.15f;

        float timer;

        void Start()
        {
            Physics.SyncTransforms(); // obstacles were created this frame
            for (int i = 0; i < targetCount; i++) Spawn();
        }

        void Update()
        {
            timer += Time.deltaTime;
            if (timer < respawnInterval) return;
            timer = 0f;
            if (Pickup.Active.Count < targetCount) Spawn();
        }

        void Spawn()
        {
            for (int tries = 0; tries < 12; tries++)
            {
                Vector3 p = new Vector3(Random.Range(-halfSize, halfSize), 0f, Random.Range(-halfSize, halfSize));
                if (p.magnitude < dockClearRadius) continue;
                if (Physics.CheckSphere(p + Vector3.up * 0.6f, 0.45f)) continue; // inside an obstacle

                Create(p);
                return;
            }
        }

        void Create(Vector3 p)
        {
            bool battery = Random.value < batteryChance;
            Pickup.Create(transform, p, battery ? Pickup.BigValue : 1,
                battery ? Pickup.BatteryColor : Pickup.ScrapColor);
        }
    }
}
