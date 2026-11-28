using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// Auto-attack: zaps the nearest target inside the collect ring. No button needed.
    /// Hostile machines are dealt with before passive objects.
    /// </summary>
    public class PlayerCombat : MonoBehaviour
    {
        public float attackInterval = 0.5f;

        LineRenderer beam;
        float nextAttack;
        float beamUntil;

        void Start()
        {
            var go = new GameObject("AttackBeam");
            go.transform.SetParent(transform, false);
            beam = go.AddComponent<LineRenderer>();
            beam.useWorldSpace = true;
            beam.positionCount = 2;
            beam.startWidth = beam.endWidth = 0.09f;
            beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            beam.receiveShadows = false;
            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null) beam.sharedMaterial = new Material(shader);
            beam.startColor = beam.endColor = new Color(1f, 0.35f, 0.2f, 0.95f);
            beam.enabled = false;
        }

        void Update()
        {
            if (beam.enabled && Time.time >= beamUntil) beam.enabled = false;
            if (Time.time < nextAttack) return;

            PlayerStats stats = PlayerStats.Instance;
            if (stats == null) return;

            Enemy target = Nearest(stats.Range);
            if (target == null) return;

            nextAttack = Time.time + attackInterval;

            beam.SetPosition(0, transform.position + Vector3.up * 0.45f);
            beam.SetPosition(1, target.transform.position + Vector3.up * 0.4f);
            beam.enabled = true;
            beamUntil = Time.time + 0.1f;

            target.TakeDamage(stats.Damage);
        }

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
