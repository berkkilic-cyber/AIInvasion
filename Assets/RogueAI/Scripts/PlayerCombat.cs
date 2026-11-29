using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// Auto-attack: every arm zaps its own target inside the collect ring. No button needed.
    /// Hostile machines are dealt with before passive objects, nearest first. Arms with no
    /// target of their own stay idle.
    /// </summary>
    public class PlayerCombat : MonoBehaviour
    {
        public float attackInterval = 0.5f;

        readonly List<LineRenderer> beams = new List<LineRenderer>();
        readonly List<Enemy> targets = new List<Enemy>();
        float nextAttack;
        float beamUntil;

        void Update()
        {
            if (Time.time >= beamUntil)
                for (int i = 0; i < beams.Count; i++) beams[i].enabled = false;
            if (Time.time < nextAttack) return;

            PlayerStats stats = PlayerStats.Instance;
            if (stats == null) return;

            targets.Clear();
            for (int arm = 0; arm < stats.Arms; arm++)
            {
                Enemy next = Nearest(stats.Range);
                if (next == null) break;
                targets.Add(next);
            }
            if (targets.Count == 0) return;

            nextAttack = Time.time + attackInterval;
            beamUntil = Time.time + 0.1f;

            Vector3 from = transform.position + Vector3.up * 0.45f;
            for (int i = 0; i < targets.Count; i++)
            {
                LineRenderer beam = Beam(i);
                beam.SetPosition(0, from);
                beam.SetPosition(1, targets[i].transform.position + Vector3.up * 0.4f);
                beam.enabled = true;

                targets[i].TakeDamage(stats.Damage);
            }
        }

        LineRenderer Beam(int index)
        {
            while (beams.Count <= index)
            {
                var go = new GameObject("AttackBeam");
                go.transform.SetParent(transform, false);
                LineRenderer beam = go.AddComponent<LineRenderer>();
                beam.useWorldSpace = true;
                beam.positionCount = 2;
                beam.startWidth = beam.endWidth = 0.09f;
                beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                beam.receiveShadows = false;
                Shader shader = Shader.Find("Sprites/Default");
                if (shader != null) beam.sharedMaterial = new Material(shader);
                beam.startColor = beam.endColor = new Color(1f, 0.35f, 0.2f, 0.95f);
                beam.enabled = false;
                beams.Add(beam);
            }
            return beams[index];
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
                if (targets.Contains(e)) continue;

                Vector3 d = e.transform.position - pos;
                d.y = 0f;
                float sqr = d.sqrMagnitude;
                if (sqr > rangeSqr) continue;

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
