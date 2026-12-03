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
            public bool fixedPlace; // stands where balance.json puts it
        }

        readonly List<Slot> slots = new List<Slot>();
        bool loggedFirstKill;
        bool loggedFirstObject;

        public static EnemySpawner Instance { get; private set; }

        void Awake() { Instance = this; }

        void Start()
        {
            Physics.SyncTransforms(); // obstacles were created this frame
            Populate();
        }

        /// <summary>
        /// Test builds: clear the rooms and fill them again, after the density preset changed.
        /// The Frenzy Room keeps its own machines (see FrenzyRoom).
        /// </summary>
        public void Rebuild()
        {
            foreach (Slot slot in slots)
                if (slot.enemy != null) Destroy(slot.enemy.gameObject);
            slots.Clear();
            foreach (GuardedCache cache in new List<GuardedCache>(GuardedCache.Active)) Destroy(cache.gameObject);
            Populate();
            Debug.Log("Enemy density: " + Balance.ActiveDensity.name + ", " + HostileCount + " hostile machines in " + slots.Count + " places.");
        }

        /// <summary>How many hostile machines the ordinary rooms hold when all are alive.</summary>
        public int HostileCount
        {
            get
            {
                int n = 0;
                foreach (Slot slot in slots)
                    if (!slot.def.passive) n++;
                return n;
            }
        }

        void Populate()
        {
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

            // Wardens and the other 1.1 machines with a set spot. Unlike the equipment above, a
            // kind placed here still gets its random homes as well. The density preset says how
            // many of a kind's spots are used.
            var used = new Dictionary<string, int>();
            foreach (Balance.Place place in Balance.Data.places)
            {
                EnemyDef def = EnemyDef.Find(place.def);
                if (def == null || !HasRoom(def.rank)) continue;
                used.TryGetValue(def.name, out int already);
                if (already >= Balance.PlacedLimit(def.name)) continue;
                used[def.name] = already + 1;
                var slot = new Slot { def = def, home = new Vector3(place.x, 0f, place.z), yaw = place.yaw, fixedPlace = true };
                slots.Add(slot);
                SpawnInto(slot);
            }
            foreach (Balance.Cache cache in Balance.Data.caches)
                if (HasRoom(cache.rank)) GuardedCache.Create(cache, transform);

            foreach (EnemyDef def in EnemyDef.All)
            {
                if (placed.Contains(def.name) || !HasRoom(def.rank)) continue;
                int count = def.passive ? def.count : Balance.RoamingCount(def);
                for (int i = 0; i < count; i++)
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

        /// <summary>True if the floor plan has a room of this rank, so nothing is put down for a room that is not there.</summary>
        static bool HasRoom(int rank)
        {
            foreach (Territory.Room room in Territory.Rooms)
                if (room.rank == rank) return true;
            return false;
        }

        bool TryFindHome(EnemyDef def, out Vector3 home)
        {
            // When a room is too full for the usual spacing, a second pass settles for less
            // rather than leaving the kind out.
            for (int tries = 0; tries < 160; tries++)
            {
                float ease = tries < 80 ? 1f : 0.6f;
                Vector3 p = Territory.RandomPoint(def.rank, 1.5f);
                if (p.magnitude < def.minDockDistance) continue;
                if (!def.passive && Territory.EntryDistance(def.rank, p) < Balance.Data.entryClear) continue;
                if (Physics.CheckSphere(p + Vector3.up * 1f, 0.8f)) continue; // inside an obstacle

                bool crowded = false;
                for (int i = 0; i < slots.Count; i++)
                {
                    // A machine with a set spot only needs elbow room, or the rooms near the dock would fill up.
                    float spacing = def.passive || slots[i].def.passive || slots[i].fixedPlace ? objectSpacing : minHomeSpacing;
                    if ((slots[i].home - p).magnitude < spacing * ease) { crowded = true; break; }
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
