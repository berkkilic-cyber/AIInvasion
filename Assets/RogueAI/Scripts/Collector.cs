using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>Pulls in nearby scrap until the robot's load is full.</summary>
    public class Collector : MonoBehaviour
    {
        public static Collector Instance { get; private set; }

        /// <summary>Scrap on board, not yet banked at the dock.</summary>
        public int Carried { get; private set; }

        public event System.Action Absorbed;

        int pending; // claimed and flying towards us

        void Awake()
        {
            Instance = this;
        }

        void Update()
        {
            PlayerStats stats = PlayerStats.Instance;
            if (stats == null) return;

            int free = stats.Capacity - Carried - pending;

            float rangeSqr = stats.Range * stats.Range;
            Vector3 pos = transform.position;
            List<Pickup> list = Pickup.Active;

            for (int i = 0; i < list.Count; i++)
            {
                Pickup p = list[i];
                if (p.Claimed) continue;
                // A recovered load always fits, even if the tank filled up on the way back.
                if (!p.IgnoreCapacity && p.Value > free) continue;

                Vector3 d = p.transform.position - pos;
                d.y = 0f;
                if (d.sqrMagnitude > rangeSqr) continue;

                p.Claim(this);
                pending += p.Value;
                free -= p.Value;
            }
        }

        public void Absorb(Pickup p)
        {
            pending -= p.Value;
            Carried += p.Value;
            Absorbed?.Invoke();
        }

        /// <summary>Empties the load and returns how much was carried.</summary>
        public int Unload()
        {
            int amount = Carried;
            Carried = 0;
            return amount;
        }

        /// <summary>Leaves the whole load on the floor at a position (on death). Returns how much was dropped.</summary>
        public int DropLoad(Vector3 where)
        {
            // Anything still flying towards us goes back to being ordinary floor scrap.
            List<Pickup> list = Pickup.Active;
            for (int i = 0; i < list.Count; i++)
                if (list[i].IsClaimedBy(this)) list[i].Release();
            pending = 0;

            int amount = Unload();
            if (amount > 0) DroppedLoad.Create(where, amount);
            return amount;
        }
    }
}
