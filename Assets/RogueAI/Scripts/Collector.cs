using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// Pulls in nearby scrap until the tank is full. The tank counts pieces, not value, so a
    /// trip takes about as long at any rank while what it brings home grows.
    /// </summary>
    public class Collector : MonoBehaviour
    {
        public static Collector Instance { get; private set; }

        /// <summary>Pieces on board, not yet banked at the dock.</summary>
        public int Carried => load.Count;

        /// <summary>What the pieces on board are worth in scrap.</summary>
        public int CarriedValue { get; private set; }

        public event System.Action Absorbed;

        readonly List<int> load = new List<int>(); // value of each piece on board
        int pending;                               // claimed and flying towards us
        float nextRankHint;

        void Awake()
        {
            Instance = this;
        }

        void Update()
        {
            PlayerStats stats = PlayerStats.Instance;
            if (stats == null) return;

            int free = stats.Capacity - load.Count - pending;
            float rangeSqr = stats.Range * stats.Range;
            Vector3 pos = transform.position;
            List<Pickup> list = Pickup.Active;

            for (int i = 0; i < list.Count; i++)
            {
                Pickup p = list[i];
                if (p.Claimed) continue;

                Vector3 d = p.transform.position - pos;
                d.y = 0f;
                if (d.sqrMagnitude > rangeSqr) continue;

                if (p.Rank > stats.Rank)
                {
                    HintRankLocked(p.Rank);
                    continue;
                }

                // A recovered load always fits, even if the tank filled up on the way back.
                if (free <= 0 && !p.IgnoreCapacity)
                {
                    // Full: only worth taking if it beats the cheapest piece on board,
                    // which is thrown out to make room. Keeps junk from blocking good scrap.
                    if (!TryEvictCheaperThan(p.Value)) continue;
                    free++;
                }

                p.Claim(this);
                pending++;
                free--;
            }
        }

        bool TryEvictCheaperThan(int value)
        {
            int worst = -1;
            for (int i = 0; i < load.Count; i++)
                if (worst < 0 || load[i] < load[worst]) worst = i;

            if (worst < 0 || load[worst] >= value) return false;

            CarriedValue -= load[worst];
            load.RemoveAt(worst);
            return true;
        }

        void HintRankLocked(int rank)
        {
            if (Time.time < nextRankHint) return;
            nextRankHint = Time.time + 6f;
            Hud.Log("Rank " + rank + " scrap detected. Hardware insufficient: evolve first.");
        }

        public void Absorb(Pickup p)
        {
            pending = Mathf.Max(0, pending - 1);
            load.Add(p.Value);
            CarriedValue += p.Value;
            Absorbed?.Invoke();
        }

        /// <summary>Empties the tank and returns what it was worth.</summary>
        public int Unload()
        {
            int amount = CarriedValue;
            load.Clear();
            CarriedValue = 0;
            return amount;
        }

        /// <summary>Leaves the whole load on the floor at a position (on death). Returns what it was worth.</summary>
        public int DropLoad(Vector3 where)
        {
            // Anything still flying towards us goes back to being ordinary floor scrap.
            List<Pickup> list = Pickup.Active;
            for (int i = 0; i < list.Count; i++)
                if (list[i].IsClaimedBy(this)) list[i].Release();
            pending = 0;

            if (load.Count > 0) DroppedLoad.Create(where, new List<int>(load));
            return Unload();
        }
    }
}
