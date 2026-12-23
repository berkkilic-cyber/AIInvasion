using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// A piece of scrap on the floor. Flies to the robot once claimed.
    /// Every piece takes one slot in the tank; its rank decides what it is worth and
    /// whether the robot is evolved enough to collect it.
    /// </summary>
    public class Pickup : MonoBehaviour
    {
        public static readonly List<Pickup> Active = new List<Pickup>();

        public const int MaxRank = 4;

        // ---- Balance: what one piece is worth per rank ----
        // Rank 4 is twice rank 3, not the 8x and 15x of the earlier steps: upgrade prices from the
        // Humanoid on were set against rank 3 income, and everything sized to a full tank follows this.
        static readonly int[] RankValue = { 1, 8, 120, 240 };
        /// <summary>A battery is worth this many ordinary pieces of its rank.</summary>
        public const int BatteryMultiplier = 5;

        static readonly Color[] ScrapColors =
        {
            new Color(0.62f, 0.64f, 0.68f),   // rank 1: grey
            new Color(0.3f, 0.55f, 1f),       // rank 2: blue
            new Color(1f, 0.35f, 0.75f),      // rank 3: pink
            new Color(1f, 0.5f, 0.1f)         // rank 4: molten orange (the Foundry)
        };
        static readonly Color[] BatteryColors =
        {
            new Color(1f, 0.82f, 0.15f),
            new Color(0.55f, 0.85f, 1f),
            new Color(1f, 0.7f, 0.92f),
            new Color(1f, 0.78f, 0.45f)
        };
        static readonly float[] RankSize = { 1f, 1.45f, 2f, 2.2f };

        public int Value = 1;
        /// <summary>1..MaxRank. 0 means no rank requirement.</summary>
        public int Rank = 1;
        /// <summary>Set on a load dropped at death: collectable with a full tank and at any rank.</summary>
        public bool IgnoreCapacity;
        /// <summary>Seconds before an unclaimed piece disappears. 0 = stays forever.</summary>
        public float Lifetime;
        /// <summary>The guarded cache this piece lies in, if any.</summary>
        public GuardedCache Cache;

        Collector target;
        Transform flyTo;                    // a collector drone that has claimed it, instead of the robot
        System.Action<Pickup> arrived;
        float pullTime;
        float age;
        Vector3 baseScale;

        public bool Claimed => target != null || flyTo != null;

        /// <summary>
        /// The collector drone on its way to this piece, so no second drone goes for it. The
        /// robot does not care: a piece it reaches first is the robot's.
        /// </summary>
        public object ReservedBy;
        /// <summary>Golden Frenzy Room scrap: the robot's only, drones leave it.</summary>
        public bool Golden;

        void Awake() { baseScale = transform.localScale; }
        void OnEnable() { Active.Add(this); }
        void OnDisable() { Active.Remove(this); }

        public static int ValueOf(int rank, bool battery)
        {
            int v = Mathf.RoundToInt(RankValue[Mathf.Clamp(rank, 1, MaxRank) - 1] * Balance.IncomeScale); // the sector's scale (1.3)
            return battery ? v * BatteryMultiplier : v;
        }

        /// <summary>Creates one ranked piece. <paramref name="ground"/> is in the parent's local space.</summary>
        public static Pickup Create(Transform parent, Vector3 ground, int rank, bool battery)
        {
            rank = Mathf.Clamp(rank, 1, MaxRank);
            Color color = battery ? BatteryColors[rank - 1] : ScrapColors[rank - 1];
            Pickup p = Build(parent, ground, battery, RankSize[rank - 1], color);
            p.Rank = rank;
            p.Value = ValueOf(rank, battery);
            p.name = (battery ? "Battery" : "Scrap") + " R" + rank;
            return p;
        }

        /// <summary>
        /// Creates a piece of guarded scrap: the room's rank, worth several ordinary pieces,
        /// in a colour of its own so it reads as the prize.
        /// </summary>
        public static Pickup CreateGuarded(Transform parent, Vector3 ground, int rank, float valueTimes, GuardedCache cache)
        {
            rank = Mathf.Clamp(rank, 1, MaxRank);
            Pickup p = Build(parent, ground, false, RankSize[rank - 1] * 1.2f, Balance.Data.guardedColor);
            p.Rank = rank;
            p.Value = Mathf.RoundToInt(ValueOf(rank, false) * valueTimes);
            p.Cache = cache;
            p.name = "Guarded scrap R" + rank;
            return p;
        }

        /// <summary>Creates a piece of a dropped load: fixed value, no rank requirement.</summary>
        public static Pickup CreateLoadPiece(Transform parent, Vector3 ground, int value, Color color)
        {
            Pickup p = Build(parent, ground, value > ValueOf(1, false), 1.1f, color);
            p.Rank = 0;
            p.Value = value;
            p.IgnoreCapacity = true;
            p.name = "Dropped scrap";
            return p;
        }

        /// <summary>Loot from a destroyed enemy: ranked pieces around a point that fade after a while.</summary>
        public static void Drop(Vector3 center, int rank, int batteries, int pieces, float radius, float lifetime, float valueTimes = 1f)
        {
            bool rich = valueTimes > 1.001f;
            for (int i = 0; i < batteries + pieces; i++)
            {
                Vector2 r = Random.insideUnitCircle * radius;
                Vector3 ground = new Vector3(center.x + r.x, 0f, center.z + r.y);
                Pickup p = rich ? CreateRich(null, ground, rank, i < batteries, valueTimes) : Create(null, ground, rank, i < batteries);
                p.Lifetime = lifetime;
            }
        }

        /// <summary>The gold of a golden crate: scrap in this colour is worth more than its rank's.</summary>
        public static readonly Color GoldenColor = new Color(1f, 0.8f, 0.15f);

        /// <summary>
        /// Frenzy Room loot: a piece of its rank worth several, in gold so it reads as richer.
        /// It takes one slot in the tank and is carried, banked and lost like any other piece.
        /// </summary>
        public static Pickup CreateRich(Transform parent, Vector3 ground, int rank, bool battery, float valueTimes)
        {
            rank = Mathf.Clamp(rank, 1, MaxRank);
            Pickup p = Build(parent, ground, battery, RankSize[rank - 1], GoldenColor);
            p.Rank = rank;
            p.Value = Mathf.Max(1, Mathf.RoundToInt(ValueOf(rank, battery) * valueTimes));
            p.name = (battery ? "Golden battery" : "Golden scrap") + " R" + rank;
            p.Golden = true;
            return p;
        }

        static Pickup Build(Transform parent, Vector3 ground, bool cylinder, float size, Color color)
        {
            // Blender model first: a battery or a gear, pivot at its centre. Primitives are the fallback.
            GameObject model = ModelLibrary.Spawn(cylinder ? "Models/Battery" : "Models/Scrap", parent, color);
            if (model != null)
            {
                model.transform.localPosition = ground + Vector3.up * (cylinder ? 0.22f : 0.14f) * size;
                model.transform.localScale = Vector3.one * size;
                model.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                return model.AddComponent<Pickup>();
            }

            GameObject go = cylinder
                ? MaterialFactory.Prim(PrimitiveType.Cylinder, parent, ground + Vector3.up * 0.2f * size,
                    new Vector3(0.26f, 0.2f, 0.26f) * size, color)
                : MaterialFactory.Prim(PrimitiveType.Cube, parent, ground + Vector3.up * 0.14f * size,
                    Vector3.one * 0.28f * size, color);

            go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            return go.AddComponent<Pickup>();
        }

        public void Claim(Collector collector)
        {
            target = collector;
        }

        public bool IsClaimedBy(Collector collector) => target == collector;

        /// <summary>A collector drone takes it: it flies there and is handed over on arrival.</summary>
        public void ClaimFor(Transform to, System.Action<Pickup> then)
        {
            flyTo = to;
            arrived = then;
        }

        public bool IsFlyingTo(Transform to) => to != null && flyTo == to;

        /// <summary>The colour of ordinary scrap of a rank.</summary>
        public static Color ColorOf(int rank) => ScrapColors[Mathf.Clamp(rank, 1, MaxRank) - 1];

        /// <summary>Lets go of a claimed pickup so it can be collected again later.</summary>
        public void Release()
        {
            target = null;
            flyTo = null;
            arrived = null;
            pullTime = 0f;
            transform.localScale = baseScale;
        }

        void Update()
        {
            if (target == null && flyTo == null)
            {
                if (arrived != null) Release(); // the drone it was flying to is gone
                transform.Rotate(0f, 40f * Time.deltaTime, 0f, Space.World);
                if (Lifetime > 0f)
                {
                    age += Time.deltaTime;
                    if (age >= Lifetime) Destroy(gameObject);
                }
                return;
            }

            pullTime += Time.deltaTime;
            Vector3 goal = target != null ? target.transform.position + Vector3.up * 0.4f : flyTo.position + Vector3.up * 0.15f;
            float speed = 6f + pullTime * 30f;

            transform.position = Vector3.MoveTowards(transform.position, goal, speed * Time.deltaTime);
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * 0.08f, 4f * Time.deltaTime);

            if ((transform.position - goal).sqrMagnitude < 0.04f)
            {
                if (target != null) target.Absorb(this);
                else if (arrived != null) arrived(this);
                Destroy(gameObject);
            }
        }
    }
}
