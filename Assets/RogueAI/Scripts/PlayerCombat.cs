using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// Auto-attack: every arm works on its own target inside the collect ring. No button
    /// needed. Hostile machines are dealt with before passive objects, nearest first.
    /// Arms with no target of their own stay idle. A target behind a zone wall is out of
    /// reach until the robot goes round through a doorway.
    ///
    /// Damage lands in ticks, but the beam stays on between them: it runs from the tip of
    /// the tool (or the arm's claw) to the target, swells on every hit and thins out again.
    /// </summary>
    public class PlayerCombat : MonoBehaviour
    {
        public float attackInterval = 0.5f;

        static readonly Color GlowColor = new Color(1f, 0.45f, 0.12f, 0.6f);
        static readonly Color CoreColor = new Color(1f, 0.95f, 0.8f, 1f);
        static readonly Color SparkColor = new Color(1f, 0.75f, 0.25f);

        class ArmBeam
        {
            public LineRenderer glow;
            public LineRenderer core;
            public float pulse; // 1 right after a hit, fading to 0
        }

        readonly List<ArmBeam> beams = new List<ArmBeam>();
        readonly List<Enemy> targets = new List<Enemy>();
        RobotVisuals visuals;
        Material beamMaterial;
        float nextAttack;

        void Start()
        {
            visuals = GetComponent<RobotVisuals>();
        }

        void Update()
        {
            PlayerStats stats = PlayerStats.Instance;
            if (stats == null) return;

            if (Time.time >= nextAttack) Strike(stats);
            DrawBeams(stats);
        }

        /// <summary>Picks a target for every arm and hits them all.</summary>
        void Strike(PlayerStats stats)
        {
            targets.Clear();
            for (int arm = 0; arm < stats.Arms; arm++)
            {
                Enemy next = Nearest(stats.Range);
                if (next == null) break;
                targets.Add(next);
            }
            if (targets.Count == 0) return;

            nextAttack = Time.time + attackInterval;
            for (int i = 0; i < targets.Count; i++)
            {
                Beam(i).pulse = 1f;
                if (visuals != null) visuals.Kick(i);
                Fx.Burst(HitPoint(targets[i]), SparkColor, 5);
                targets[i].TakeDamage(stats.Damage);
            }
        }

        void DrawBeams(PlayerStats stats)
        {
            float reach = stats.Range * 1.15f; // a little slack, so the beam does not flicker at the edge
            int count = Mathf.Max(beams.Count, targets.Count);

            for (int i = 0; i < count; i++)
            {
                Enemy target = i < targets.Count ? targets[i] : null;
                bool live = target != null && !target.IsDead;
                if (live)
                {
                    Vector3 d = target.transform.position - transform.position;
                    d.y = 0f;
                    live = d.sqrMagnitude <= reach * reach && !Territory.WallBetween(transform.position, target.transform.position);
                }

                ArmBeam beam = Beam(i);
                beam.glow.enabled = beam.core.enabled = live;
                if (!live)
                {
                    if (visuals != null) visuals.StopAim(i);
                    continue;
                }

                Vector3 to = HitPoint(target);
                Vector3 from = visuals != null ? visuals.Muzzle(i) : transform.position + Vector3.up * 0.45f;
                if (visuals != null) visuals.Aim(i, to);

                beam.pulse = Mathf.MoveTowards(beam.pulse, 0f, Time.deltaTime / attackInterval);
                float swell = beam.pulse * beam.pulse;
                beam.glow.startWidth = Mathf.Lerp(0.18f, 0.5f, swell);
                beam.glow.endWidth = Mathf.Lerp(0.12f, 0.34f, swell);
                beam.core.startWidth = Mathf.Lerp(0.06f, 0.16f, swell);
                beam.core.endWidth = Mathf.Lerp(0.04f, 0.1f, swell);

                beam.glow.SetPosition(0, from);
                beam.glow.SetPosition(1, to);
                beam.core.SetPosition(0, from);
                beam.core.SetPosition(1, to);
            }
        }

        static Vector3 HitPoint(Enemy target)
        {
            return target.transform.position + Vector3.up * Mathf.Min(0.6f, target.Height * 0.5f);
        }

        ArmBeam Beam(int index)
        {
            while (beams.Count <= index)
            {
                beams.Add(new ArmBeam
                {
                    glow = Line("BeamGlow", GlowColor),
                    core = Line("BeamCore", CoreColor)
                });
            }
            return beams[index];
        }

        LineRenderer Line(string name, Color color)
        {
            if (beamMaterial == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader != null) beamMaterial = new Material(shader);
            }

            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            LineRenderer line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.numCapVertices = 4;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.sharedMaterial = beamMaterial;
            line.startColor = line.endColor = color;
            line.enabled = false;
            return line;
        }

        /// <summary>Best target in range that no other arm has taken this round.</summary>
        Enemy Nearest(float range)
        {
            Enemy best = null;
            bool bestHostile = false;
            float bestSqr = range * range;
            float rangeSqr = bestSqr;
            Vector3 pos = transform.position;

            for (int i = 0; i < Enemy.Active.Count; i++)
            {
                Enemy e = Enemy.Active[i];
                if (e.IsDead || targets.Contains(e)) continue;

                Vector3 d = e.transform.position - pos;
                d.y = 0f;
                float sqr = d.sqrMagnitude;
                if (sqr > rangeSqr) continue;
                if (Territory.WallBetween(pos, e.transform.position)) continue; // no working through walls

                bool hostile = !e.Def.passive;
                if (bestHostile && !hostile) continue;
                if (hostile == bestHostile && sqr > bestSqr) continue;

                bestSqr = sqr;
                bestHostile = hostile;
                best = e;
            }
            return best;
        }
    }
}
