using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// The bullets the robot's guns fire. Each one flies to the machine it was shot at,
    /// follows it if it moves, and does its damage when it lands, in a burst of sparks.
    /// A bullet whose target is gone before it arrives flies on to where it stood and hits
    /// nothing. Every bullet is a pooled tracer, and all of them are moved from here.
    /// </summary>
    public class Bullets : MonoBehaviour
    {
        class Bullet
        {
            public LineRenderer line;
            public bool live;
            public Enemy target;
            public Transform shooter;
            public Vector3 start, pos, aim;
            public float speed, damage, length, travelled;
            public Color sparkColor;
            public int sparks;
        }

        static Bullets instance;

        readonly List<Bullet> pool = new List<Bullet>();
        Material material;

        /// <summary>
        /// Fires one bullet. <paramref name="maxFlight"/> caps its time in the air: a far
        /// target gets a faster bullet, so the damage always lands before the next attack.
        /// </summary>
        public static void Fire(Transform shooter, Vector3 from, Enemy target, float damage, float speed, float maxFlight,
            float size, Color glow, int sparks)
        {
            if (target == null || !Application.isPlaying) return;
            if (instance == null) instance = new GameObject("Bullets").AddComponent<Bullets>();
            instance.Launch(shooter, from, target, damage, speed, maxFlight, size, glow, sparks);
        }

        void Launch(Transform shooter, Vector3 from, Enemy target, float damage, float speed, float maxFlight,
            float size, Color glow, int sparks)
        {
            Bullet b = Free();
            b.live = true;
            b.target = target;
            b.shooter = shooter;
            b.start = b.pos = from;
            b.aim = PlayerCombat.HitPoint(target);
            b.speed = Mathf.Max(speed, Vector3.Distance(from, b.aim) / Mathf.Max(0.02f, maxFlight));
            b.damage = damage;
            b.length = 0.3f + 0.6f * Mathf.Sqrt(size);
            b.travelled = 0f;
            b.sparkColor = glow;
            b.sparks = sparks;

            // A tracer: the gun's own colour, solid and thick at the head, fading to nothing
            // behind it. (A pale core would vanish against the light floors.)
            Color tail = glow;
            tail.a = 0f;
            b.line.startColor = tail;
            b.line.endColor = glow;
            b.line.startWidth = 0.05f * size;
            b.line.endWidth = 0.17f * size;
            b.line.SetPosition(0, from);
            b.line.SetPosition(1, from);
            b.line.enabled = true;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            for (int i = 0; i < pool.Count; i++)
            {
                Bullet b = pool[i];
                if (!b.live) continue;

                if (b.target != null && !b.target.IsDead) b.aim = PlayerCombat.HitPoint(b.target);

                Vector3 to = b.aim - b.pos;
                float step = b.speed * dt;
                if (to.sqrMagnitude <= step * step)
                {
                    Land(b);
                    continue;
                }

                Vector3 dir = to.normalized;
                b.pos += dir * step;
                b.travelled += step;
                b.line.SetPosition(0, b.pos - dir * Mathf.Min(b.length, b.travelled));
                b.line.SetPosition(1, b.pos);
            }
        }

        void Land(Bullet b)
        {
            b.live = false;
            b.line.enabled = false;
            Fx.Burst(b.aim, b.sparkColor, b.sparks);
            if (b.target != null && !b.target.IsDead)
                b.target.TakeHit(b.damage, b.shooter != null ? b.shooter.position : b.start);
            b.target = null;
        }

        Bullet Free()
        {
            for (int i = 0; i < pool.Count; i++)
                if (!pool[i].live) return pool[i];

            if (material == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader != null) material = new Material(shader);
            }

            var go = new GameObject("Bullet");
            go.transform.SetParent(transform, false);
            LineRenderer line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.numCapVertices = 3;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.sharedMaterial = material;
            line.enabled = false;

            var bullet = new Bullet { line = line };
            pool.Add(bullet);
            return bullet;
        }
    }
}
