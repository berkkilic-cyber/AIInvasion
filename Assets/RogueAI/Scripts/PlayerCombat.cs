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

        // ---- Weapons: every tool has its own beam ----
        public const int KindSpark = 0, KindTorch = 1, KindPlasma = 2, KindLaser = 3, KindCutter = 4, KindPod = 5, KindCannon = 6;

        class BeamStyle
        {
            public Color glow, core;
            public float width;  // multiplier on the beam's thickness
            public float jitter; // metres the beam crackles sideways: 0 is a straight ray
            public BeamStyle(Color glow, Color core, float width, float jitter)
            { this.glow = glow; this.core = core; this.width = width; this.jitter = jitter; }
        }

        static readonly BeamStyle[] Styles =
        {
            new BeamStyle(new Color(0.35f, 0.75f, 1f, 0.6f), new Color(0.85f, 0.95f, 1f), 0.55f, 0.07f),  // spark: the vacuum's thin crackling arc
            new BeamStyle(new Color(1f, 0.45f, 0.12f, 0.6f), new Color(1f, 0.95f, 0.8f), 0.9f, 0f),       // torch: the hacked arm's cutting flame
            new BeamStyle(new Color(0.3f, 1f, 0.35f, 0.6f), new Color(0.85f, 1f, 0.85f), 1.3f, 0f),       // plasma: the quadruped's fat green ray
            new BeamStyle(new Color(1f, 0.12f, 0.1f, 0.7f), new Color(1f, 0.8f, 0.75f), 0.7f, 0f),        // laser: thin, hard, red
            new BeamStyle(new Color(1f, 0.85f, 0.2f, 0.6f), new Color(1f, 1f, 0.85f), 0.8f, 0.13f),       // cutter: a jagged yellow arc
            new BeamStyle(new Color(1f, 0.55f, 0.15f, 0.55f), new Color(1f, 0.95f, 0.8f), 0.6f, 0f),      // gun pod: a light orange tracer
            new BeamStyle(new Color(0.8f, 0.25f, 1f, 0.7f), new Color(1f, 0.9f, 1f), 1.9f, 0.04f)         // cannon: the War Machine's main gun
        };
        const int BeamPoints = 6;

        BeamStyle Style(int arm)
        {
            int kind = visuals != null ? visuals.BeamKind(arm) : KindTorch;
            return Styles[Mathf.Clamp(kind, 0, Styles.Length - 1)];
        }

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
            Sfx.Play(Sfx.Id.Hit);
            for (int i = 0; i < targets.Count; i++)
            {
                Beam(i).pulse = 1f;
                if (visuals != null) visuals.Kick(i);
                Color sparks = Style(i).glow;
                sparks.a = 1f;
                Fx.Burst(HitPoint(targets[i]), sparks, 5);
                targets[i].TakeHit(stats.Damage * SupplyDrop.DamageMultiplier, transform.position);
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
                BeamStyle style = Style(i);
                beam.glow.startColor = beam.glow.endColor = style.glow;
                beam.core.startColor = beam.core.endColor = style.core;
                beam.glow.startWidth = Mathf.Lerp(0.18f, 0.5f, swell) * style.width;
                beam.glow.endWidth = Mathf.Lerp(0.12f, 0.34f, swell) * style.width;
                beam.core.startWidth = Mathf.Lerp(0.06f, 0.16f, swell) * style.width;
                beam.core.endWidth = Mathf.Lerp(0.04f, 0.1f, swell) * style.width;

                // A crackling beam is redrawn with new kinks every frame; the ends stay put.
                for (int p = 0; p < BeamPoints; p++)
                {
                    Vector3 point = Vector3.Lerp(from, to, p / (float)(BeamPoints - 1));
                    if (style.jitter > 0f && p > 0 && p < BeamPoints - 1) point += Random.insideUnitSphere * style.jitter;
                    beam.glow.SetPosition(p, point);
                    beam.core.SetPosition(p, point);
                }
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
                    glow = Line("BeamGlow", Styles[KindTorch].glow),
                    core = Line("BeamCore", Styles[KindTorch].core)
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
            line.positionCount = BeamPoints;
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
                // The Frenzy Room's machines can only be fought from inside it, where they fight back.
                if (e.Def.frenzy && !FrenzyRoom.Contains(pos)) continue;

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
