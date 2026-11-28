using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// Stats for one kind of enemy. All enemy balance lives in <see cref="All"/>.
    /// Higher ranks later are just more entries here (same code, bigger numbers, better drops).
    /// </summary>
    public class EnemyDef
    {
        public string name;
        public int rank;
        public float maxHealth;
        public float damage;
        public float attackInterval;
        public float attackRange;
        public bool ranged;          // true: hits from attackRange with a beam; false: melee
        public float speed;
        public float aggroRadius;
        public int scrapDrop;
        public int count;            // how many the spawner keeps alive
        public float minDockDistance;
        public float maxDockDistance;
        public Color color;

        public static readonly EnemyDef[] All =
        {
            new EnemyDef
            {
                name = "Sweeper", rank = 0,
                maxHealth = 24f, damage = 5f, attackInterval = 0.8f, attackRange = 1.3f, ranged = false,
                speed = 3.2f, aggroRadius = 6f, scrapDrop = 6,
                count = 8, minDockDistance = 9f, maxDockDistance = 18f,
                color = new Color(0.55f, 0.16f, 0.14f)
            },
            new EnemyDef
            {
                name = "Sentry", rank = 0,
                maxHealth = 90f, damage = 8f, attackInterval = 1f, attackRange = 4.5f, ranged = true,
                speed = 3f, aggroRadius = 7f, scrapDrop = 25,
                count = 4, minDockDistance = 18f, maxDockDistance = 26f,
                color = new Color(0.4f, 0.12f, 0.45f)
            }
        };
    }

    /// <summary>A hostile machine: wanders near its home, chases and attacks the robot, pops into scrap.</summary>
    public class Enemy : MonoBehaviour
    {
        public static readonly List<Enemy> Active = new List<Enemy>();

        const float LeashRadius = 14f;
        const float GiveUpTime = 4f;

        static readonly Color EyeColor = new Color(1f, 0.85f, 0.2f);
        static readonly Color BarBackColor = new Color(0.08f, 0.08f, 0.08f);
        static readonly Color BarFillColor = new Color(0.9f, 0.2f, 0.15f);
        static readonly Color FlashColor = Color.white;

        public EnemyDef Def { get; private set; }
        public float Health { get; private set; }

        public event System.Action<Enemy> Died;

        CharacterController cc;
        Vector3 home;
        Vector3 wanderTarget;
        float nextWander;
        float nextAttack;
        float ignoreUntil;
        float flashUntil;
        float beamUntil;
        bool chasing;
        bool flashing;
        bool dead;
        float height;

        Renderer[] bodyRenderers;
        Material[] bodyMaterials;
        Transform bar;
        Transform barFill;
        LineRenderer beam;

        void OnEnable() { Active.Add(this); }
        void OnDisable() { Active.Remove(this); }

        public static Enemy Spawn(EnemyDef def, Vector3 home)
        {
            var go = new GameObject(def.name);
            go.transform.position = new Vector3(home.x, 0.05f, home.z);
            Enemy e = go.AddComponent<Enemy>();
            e.Init(def, go.transform.position);
            return e;
        }

        void Init(EnemyDef def, Vector3 homePos)
        {
            Def = def;
            Health = def.maxHealth;
            home = homePos;
            wanderTarget = homePos;

            BuildBody();
            BuildBar();
            if (def.ranged) BuildBeam();

            float radius = 0.42f;
            cc = gameObject.AddComponent<CharacterController>();
            cc.radius = radius;
            cc.height = Mathf.Max(height, radius * 2f);
            cc.center = new Vector3(0f, cc.height * 0.5f, 0f);
            cc.stepOffset = 0.1f;
        }

        void Update()
        {
            if (dead || Def == null) return;

            PlayerHealth player = PlayerHealth.Instance;
            Vector3 pos = transform.position;
            Vector3 toPlayer = Vector3.zero;
            float dist = float.MaxValue;
            bool playerSafe = true;
            if (player != null)
            {
                toPlayer = player.transform.position - pos;
                toPlayer.y = 0f;
                dist = toPlayer.magnitude;
                playerSafe = player.Invulnerable || HomeDock.IsSafe(player.transform.position);
            }

            Vector3 fromHome = pos - home;
            fromHome.y = 0f;

            if (chasing)
            {
                bool tooFar = fromHome.magnitude > LeashRadius || dist > Def.aggroRadius * 2f;
                if (playerSafe || tooFar) GiveUp();
            }
            else if (!playerSafe && dist < Def.aggroRadius && Time.time >= ignoreUntil)
            {
                chasing = true;
            }

            Vector3 move = Vector3.zero;
            Vector3 face = Vector3.zero;
            if (chasing)
            {
                face = toPlayer;
                if (dist > Def.attackRange * 0.85f && dist > 0.01f) move = toPlayer / dist;
                if (dist <= Def.attackRange && Time.time >= nextAttack) Attack(player);
            }
            else
            {
                if (Time.time >= nextWander)
                {
                    Vector2 r = Random.insideUnitCircle * 3f;
                    wanderTarget = home + new Vector3(r.x, 0f, r.y);
                    nextWander = Time.time + Random.Range(2f, 5f);
                }
                Vector3 toWander = wanderTarget - pos;
                toWander.y = 0f;
                if (toWander.magnitude > 0.3f) move = toWander.normalized * 0.5f;
                face = move;
            }

            cc.Move((move * Def.speed + Vector3.down * 9f) * Time.deltaTime);

            if (face.sqrMagnitude > 0.01f)
            {
                Quaternion look = Quaternion.LookRotation(face);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, 10f * Time.deltaTime);
            }

            if (flashing && Time.time >= flashUntil) SetFlash(false);
            if (beam != null && beam.enabled && Time.time >= beamUntil) beam.enabled = false;
        }

        void LateUpdate()
        {
            // Keep the health bar level instead of turning with the body.
            if (bar != null) bar.rotation = Quaternion.identity;
        }

        void GiveUp()
        {
            chasing = false;
            ignoreUntil = Time.time + GiveUpTime;
            wanderTarget = home;
            nextWander = Time.time + GiveUpTime;
        }

        void Attack(PlayerHealth player)
        {
            nextAttack = Time.time + Def.attackInterval;
            if (player == null) return;

            if (beam != null)
            {
                beam.SetPosition(0, transform.position + Vector3.up * (height * 0.8f));
                beam.SetPosition(1, player.transform.position + Vector3.up * 0.4f);
                beam.enabled = true;
                beamUntil = Time.time + 0.12f;
            }
            player.TakeDamage(Def.damage);
        }

        public void TakeDamage(float amount)
        {
            if (dead) return;

            Health -= amount;
            SetFlash(true);
            flashUntil = Time.time + 0.08f;
            UpdateBar();

            // Being shot always gets its attention, even from outside the aggro radius.
            PlayerHealth player = PlayerHealth.Instance;
            if (player != null && !HomeDock.IsSafe(player.transform.position)) chasing = true;

            if (Health <= 0f) Die();
        }

        void Die()
        {
            dead = true;
            Pickup.Scatter(null, transform.position, Def.scrapDrop, 0.9f, Pickup.ScrapColor, Pickup.BatteryColor);
            Died?.Invoke(this);
            Destroy(gameObject);
        }

        // ---------- Visuals ----------

        void BuildBody()
        {
            var body = new GameObject("Body").transform;
            body.SetParent(transform, false);

            if (Def.ranged)
            {
                // Sentry: tall turret on a base.
                height = 1.3f;
                MaterialFactory.Prim(PrimitiveType.Cylinder, body, new Vector3(0f, 0.12f, 0f), new Vector3(0.8f, 0.12f, 0.8f), Def.color);
                MaterialFactory.Prim(PrimitiveType.Cube, body, new Vector3(0f, 0.7f, 0f), new Vector3(0.45f, 0.9f, 0.45f), Def.color);
                MaterialFactory.Prim(PrimitiveType.Cube, body, new Vector3(0f, 1.05f, 0.35f), new Vector3(0.14f, 0.14f, 0.5f), Def.color);
                MaterialFactory.Prim(PrimitiveType.Sphere, body, new Vector3(0f, 1.05f, 0.62f), Vector3.one * 0.16f, EyeColor);
            }
            else
            {
                // Sweeper: low floor drone.
                height = 0.6f;
                MaterialFactory.Prim(PrimitiveType.Cylinder, body, new Vector3(0f, 0.22f, 0f), new Vector3(0.85f, 0.18f, 0.85f), Def.color);
                MaterialFactory.Prim(PrimitiveType.Cube, body, new Vector3(0f, 0.45f, 0f), new Vector3(0.35f, 0.14f, 0.35f), Def.color);
                MaterialFactory.Prim(PrimitiveType.Sphere, body, new Vector3(0f, 0.3f, 0.4f), Vector3.one * 0.16f, EyeColor);
            }

            bodyRenderers = body.GetComponentsInChildren<Renderer>();
            bodyMaterials = new Material[bodyRenderers.Length];
            for (int i = 0; i < bodyRenderers.Length; i++) bodyMaterials[i] = bodyRenderers[i].sharedMaterial;
        }

        void BuildBar()
        {
            bar = new GameObject("HealthBar").transform;
            bar.SetParent(transform, false);
            bar.localPosition = new Vector3(0f, height + 0.45f, 0f);

            MaterialFactory.Prim(PrimitiveType.Cube, bar, Vector3.zero, new Vector3(0.94f, 0.05f, 0.16f), BarBackColor);
            barFill = MaterialFactory.Prim(PrimitiveType.Cube, bar, new Vector3(0f, 0.03f, 0f), new Vector3(0.9f, 0.05f, 0.12f), BarFillColor).transform;
            bar.gameObject.SetActive(false); // only shown once damaged
        }

        void UpdateBar()
        {
            if (bar == null) return;
            float frac = Mathf.Clamp01(Health / Def.maxHealth);
            bar.gameObject.SetActive(frac < 1f);
            barFill.localScale = new Vector3(0.9f * frac, 0.05f, 0.12f);
            barFill.localPosition = new Vector3(-0.45f * (1f - frac), 0.03f, 0f);
        }

        void BuildBeam()
        {
            var go = new GameObject("Beam");
            go.transform.SetParent(transform, false);
            beam = go.AddComponent<LineRenderer>();
            beam.useWorldSpace = true;
            beam.positionCount = 2;
            beam.startWidth = beam.endWidth = 0.07f;
            beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            beam.receiveShadows = false;
            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null) beam.sharedMaterial = new Material(shader);
            beam.startColor = beam.endColor = new Color(1f, 0.3f, 0.9f, 0.9f);
            beam.enabled = false;
        }

        void SetFlash(bool on)
        {
            flashing = on;
            if (bodyRenderers == null) return;
            Material white = on ? MaterialFactory.Get(FlashColor) : null;
            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                if (bodyRenderers[i] == null) continue;
                bodyRenderers[i].sharedMaterial = on ? white : bodyMaterials[i];
            }
        }
    }
}
