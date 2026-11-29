using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// Places every target and respawns it at its home after its delay. Equipment stands
    /// where the floor plan says (Territory.Placements: bench rows, rack aisles, hangar
    /// bays); everything that moves gets a random home in a room of its own rank.
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        public float minHomeSpacing = 8f;    // between two hostile machines
        public float objectSpacing = 4.5f;   // when either one is a passive object
        public float noRespawnNearPlayer = 9f;

        class Slot
        {
            public EnemyDef def;
            public Vector3 home;
            public float yaw;
            public Enemy enemy;
            public float respawnAt;
        }

        readonly List<Slot> slots = new List<Slot>();
        bool loggedFirstKill;
        bool loggedFirstObject;

        void Start()
        {
            Physics.SyncTransforms(); // obstacles were created this frame

            // Placed equipment first, so the roaming kinds fit in around it.
            var placed = new List<string>();
            foreach (Territory.Placement place in Territory.Placements)
            {
                EnemyDef def = EnemyDef.Find(place.def);
                if (def == null) continue;
                placed.Add(def.name);
                var slot = new Slot { def = def, home = place.position, yaw = place.yaw };
                slots.Add(slot);
                SpawnInto(slot);
            }

            foreach (EnemyDef def in EnemyDef.All)
            {
                if (placed.Contains(def.name)) continue;
                for (int i = 0; i < def.count; i++)
                {
                    if (!TryFindHome(def, out Vector3 home)) continue;
                    var slot = new Slot { def = def, home = home };
                    slots.Add(slot);
                    SpawnInto(slot);
                }
            }
        }

        void Update()
        {
            PlayerHealth player = PlayerHealth.Instance;
            for (int i = 0; i < slots.Count; i++)
            {
                Slot slot = slots[i];
                if (slot.enemy != null || Time.time < slot.respawnAt) continue;

                // Never pop in next to the robot.
                if (player != null && (player.transform.position - slot.home).magnitude < noRespawnNearPlayer) continue;
                SpawnInto(slot);
            }
        }

        void SpawnInto(Slot slot)
        {
            Enemy enemy = Enemy.Spawn(slot.def, slot.home, slot.yaw);
            enemy.transform.SetParent(transform, true);
            slot.enemy = enemy;
            enemy.Died += e =>
            {
                slot.enemy = null;
                slot.respawnAt = Time.time + slot.def.respawnDelay;
                if (slot.def.passive && !loggedFirstObject)
                {
                    loggedFirstObject = true;
                    Hud.Log("Lab equipment reclassified as raw material.");
                }
                else if (!slot.def.passive && !loggedFirstKill)
                {
                    loggedFirstKill = true;
                    Hud.Log("Hostile hardware recycled. Parts are parts.");
                }
            };
        }

        bool TryFindHome(EnemyDef def, out Vector3 home)
        {
            for (int tries = 0; tries < 80; tries++)
            {
                Vector3 p = Territory.RandomPoint(def.rank, 1.5f);
                if (p.magnitude < def.minDockDistance) continue;
                if (Physics.CheckSphere(p + Vector3.up * 1f, 0.8f)) continue; // inside an obstacle

                bool crowded = false;
                for (int i = 0; i < slots.Count; i++)
                {
                    float spacing = def.passive || slots[i].def.passive ? objectSpacing : minHomeSpacing;
                    if ((slots[i].home - p).magnitude < spacing) { crowded = true; break; }
                }
                if (crowded) continue;

                home = p;
                return true;
            }

            home = Vector3.zero;
            return false;
        }
    }
}
