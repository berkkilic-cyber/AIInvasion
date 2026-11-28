using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>A piece of scrap on the floor. Flies to the robot once claimed.</summary>
    public class Pickup : MonoBehaviour
    {
        public static readonly List<Pickup> Active = new List<Pickup>();

        public static readonly Color ScrapColor = new Color(0.62f, 0.64f, 0.68f);
        public static readonly Color BatteryColor = new Color(1f, 0.82f, 0.15f);

        /// <summary>Pieces worth this much or more use the battery shape.</summary>
        public const int BigValue = 5;

        public int Value = 1;
        /// <summary>Set on a load dropped at death: it can be picked up even with a full tank.</summary>
        public bool IgnoreCapacity;

        Collector target;
        float pullTime;
        Vector3 baseScale;

        public bool Claimed => target != null;

        void Awake() { baseScale = transform.localScale; }
        void OnEnable() { Active.Add(this); }
        void OnDisable() { Active.Remove(this); }

        /// <summary>Creates one pickup. <paramref name="ground"/> is in the parent's local space.</summary>
        public static Pickup Create(Transform parent, Vector3 ground, int value, Color color)
        {
            bool big = value >= BigValue;
            GameObject go = big
                ? MaterialFactory.Prim(PrimitiveType.Cylinder, parent, ground + Vector3.up * 0.2f,
                    new Vector3(0.26f, 0.2f, 0.26f), color)
                : MaterialFactory.Prim(PrimitiveType.Cube, parent, ground + Vector3.up * 0.14f,
                    Vector3.one * 0.28f, color);

            go.name = big ? "Battery" : "Scrap";
            go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            Pickup p = go.AddComponent<Pickup>();
            p.Value = value;
            return p;
        }

        /// <summary>Drops <paramref name="total"/> scrap as big and small pieces around a point.</summary>
        public static List<Pickup> Scatter(Transform parent, Vector3 center, int total, float radius,
            Color smallColor, Color bigColor)
        {
            var made = new List<Pickup>();
            while (total > 0)
            {
                int value = total >= BigValue ? BigValue : 1;
                total -= value;

                Vector2 r = Random.insideUnitCircle * radius;
                Vector3 ground = new Vector3(center.x + r.x, 0f, center.z + r.y);
                made.Add(Create(parent, ground, value, value >= BigValue ? bigColor : smallColor));
            }
            return made;
        }

        public void Claim(Collector collector)
        {
            target = collector;
        }

        public bool IsClaimedBy(Collector collector) => target == collector;

        /// <summary>Lets go of a claimed pickup so it can be collected again later.</summary>
        public void Release()
        {
            target = null;
            pullTime = 0f;
            transform.localScale = baseScale;
        }

        void Update()
        {
            if (target == null)
            {
                transform.Rotate(0f, 40f * Time.deltaTime, 0f, Space.World);
                return;
            }

            pullTime += Time.deltaTime;
            Vector3 goal = target.transform.position + Vector3.up * 0.4f;
            float speed = 6f + pullTime * 30f;

            transform.position = Vector3.MoveTowards(transform.position, goal, speed * Time.deltaTime);
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * 0.08f, 4f * Time.deltaTime);

            if ((transform.position - goal).sqrMagnitude < 0.04f)
            {
                target.Absorb(this);
                Destroy(gameObject);
            }
        }
    }
}
