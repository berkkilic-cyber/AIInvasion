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

        /// <summary>
        /// Slots in use: the pieces on board plus those already flying in. This is what the
        /// load bar shows, so the number on screen always agrees with whether more fits.
        /// </summary>
        public int Filled => load.Count + pending;

        /// <summary>What the pieces on board are worth in scrap.</summary>
        public int CarriedValue { get; private set; }

        public event System.Action Absorbed;

        readonly List<int> load = new List<int>(); // value of each piece on board
        int pending;                               // claimed and flying towards us
        float nextRankHint;
        PlayerHealth health;

        void Awake()
        {
            Instance = this;
            // The collector drones (MEMORY) fly with whatever collects.
            if (GetComponent<Drones>() == null) gameObject.AddComponent<Drones>();
        }

        void Update()
        {
            PlayerStats stats = PlayerStats.Instance;
            if (stats == null) return;

            List<Pickup> list = Pickup.Active;

            // Counted afresh every frame, so a piece that vanishes on its way in can never
            // leave a slot reserved for good.
            pending = 0;
            for (int i = 0; i < list.Count; i++)
                if (list[i].IsClaimedBy(this)) pending++;

            // A destroyed robot picks nothing up while the revive choice is on screen. Time
            // stands still then, so the pieces could not arrive and the load bar would climb
            // with scrap that is not on board.
            if (health == null) health = GetComponent<PlayerHealth>();
            if (health != null && health.Down) return;

            int free = stats.Capacity - load.Count - pending;
            float rangeSqr = stats.Range * stats.Range;
            Vector3 pos = transform.position;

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

                // Full is full: nothing more comes in until the load is banked. The one
                // exception is a recovered load, which always fits, even if the tank filled
                // up on the way back.
                if (free <= 0 && !p.IgnoreCapacity) continue;

                p.Claim(this);
                pending++;
                free--;
            }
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
            p.Release(); // it is on board now: no longer counted as flying in
            load.Add(p.Value);
            CarriedValue += p.Value;
            // The blip climbs as the tank fills, so a full tank can be heard coming.
            PlayerStats stats = PlayerStats.Instance;
            float fill = stats != null && stats.Capacity > 0 ? Mathf.Clamp01((float)load.Count / stats.Capacity) : 0f;
            Sfx.Play(Sfx.Id.Collect, 0.85f + 0.5f * fill);
            Telemetry.ScrapCollected();
            if (p.Cache != null) p.Cache.Took(p);
            Missions.Count("pieces");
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

        /// <summary>The load is gone for good (destroyed in the Frenzy Room). Returns what it was worth.</summary>
        public int LoseLoad()
        {
            List<Pickup> list = Pickup.Active;
            for (int i = 0; i < list.Count; i++)
                if (list[i].IsClaimedBy(this)) list[i].Release();
            pending = 0;
            Drones.LetGo();
            return Unload() + Drones.Unload(); // the drones' hoppers go with the load
        }

        /// <summary>Leaves the whole load on the floor at a position (on death). Returns what it was worth.</summary>
        public int DropLoad(Vector3 where)
        {
            // Anything still flying towards us goes back to being ordinary floor scrap.
            List<Pickup> list = Pickup.Active;
            for (int i = 0; i < list.Count; i++)
                if (list[i].IsClaimedBy(this)) list[i].Release();
            pending = 0;

            // The drones' hoppers are part of the load: they are left with it.
            Drones.LetGo();
            var pieces = new List<int>(load);
            int pods = Drones.CarriedValue;
            Drones.TakePieces(pieces);
            if (pieces.Count > 0) DroppedLoad.Create(where, pieces);
            return Unload() + pods;
        }
    }
}
