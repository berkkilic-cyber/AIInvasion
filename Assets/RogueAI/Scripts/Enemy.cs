using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// Stats for one kind of target. All target balance lives in <see cref="All"/>.
    ///
    /// Two kinds: passive lab objects, which never fight back and are the main source of
    /// scrap, and hostile machines, which pay more. Rank decides where a target lives
    /// (further from the dock), how big it looks and what rank of scrap it drops. Nothing
    /// is locked: a low-rank robot may attack anything, it is just slow or deadly.
    ///
    /// Kiting: a hostile machine hits whenever the robot is inside its attackRange, and it
    /// keeps moving while it does. Only a robot whose Range beats that reach, and which
    /// keeps backing away, can hit it without being hit.
    /// </summary>
    public class EnemyDef
    {
        public string name;
        public bool passive;           // true: a lab object. Never moves or attacks.
        public int rank = 1;
        public float size = 1f;
        public float maxHealth;
        public float damage;
        public float attackInterval;   // rest between attacks
        public float attackRange;
        public bool ranged;            // true: hits from attackRange with a beam; false: melee
        public float speed;
        public float aggroRadius;
        public int dropBatteries;      // loot, as pieces of this enemy's rank
        public int dropPieces;
        public int count;              // how many the spawner keeps alive
        public float minDockDistance;
        public float maxDockDistance;
        public float respawnDelay = 20f;
        public Color color;

        // Passive objects wear the colour of the scrap they drop.
        static readonly Color Rank1Object = new Color(0.62f, 0.64f, 0.68f);
        static readonly Color Rank2Object = new Color(0.25f, 0.5f, 0.95f);
        static readonly Color Rank3Object = new Color(0.95f, 0.35f, 0.7f);

        public static readonly EnemyDef[] All =
        {
            // Hostile machines come first so they get their widely spaced homes before the
            // objects fill in around them.

            // ---- Rank 1: around the dock ----
            new EnemyDef
            {
                name = "Sweeper", rank = 1, size = 1f,
                maxHealth = 24f, damage = 6f, attackInterval = 0.9f, attackRange = 1.3f, ranged = false,
                speed = 3.2f, aggroRadius = 6f, dropBatteries = 1, dropPieces = 2,
                count = 6, minDockDistance = 8f, maxDockDistance = 14f,
                color = new Color(0.55f, 0.16f, 0.14f)
            },
            new EnemyDef
            {
                name = "Sentry", rank = 1, size = 1f,
                maxHealth = 90f, damage = 10f, attackInterval = 1.2f, attackRange = 3.3f, ranged = true,
                speed = 2.2f, aggroRadius = 6.5f, dropBatteries = 3, dropPieces = 5,
                count = 2, minDockDistance = 11f, maxDockDistance = 15f,
                color = new Color(0.4f, 0.12f, 0.45f)
            },

            // ---- Rank 2: the middle ring ----
            new EnemyDef
            {
                name = "Enforcer", rank = 2, size = 1.35f,
                maxHealth = 220f, damage = 22f, attackInterval = 0.9f, attackRange = 1.6f, ranged = false,
                speed = 3.6f, aggroRadius = 7f, dropBatteries = 1, dropPieces = 3,
                count = 6, minDockDistance = 17f, maxDockDistance = 26f,
                color = new Color(0.8f, 0.35f, 0.1f)
            },
            new EnemyDef
            {
                name = "Turret Mk2", rank = 2, size = 1.35f,
                maxHealth = 600f, damage = 34f, attackInterval = 1.2f, attackRange = 4.8f, ranged = true,
                speed = 2.4f, aggroRadius = 7.5f, dropBatteries = 3, dropPieces = 5,
                count = 3, minDockDistance = 19f, maxDockDistance = 27f,
                color = new Color(0.2f, 0.2f, 0.6f)
            },

            // ---- Rank 3: the edges ----
            new EnemyDef
            {
                name = "Crusher", rank = 3, size = 1.8f,
                maxHealth = 1400f, damage = 70f, attackInterval = 0.9f, attackRange = 2f, ranged = false,
                speed = 4f, aggroRadius = 8f, dropBatteries = 1, dropPieces = 3,
                count = 6, minDockDistance = 29f, maxDockDistance = 48f,
                color = new Color(0.35f, 0.05f, 0.1f)
            },
            new EnemyDef
            {
                name = "Siege Unit", rank = 3, size = 1.8f,
                maxHealth = 3600f, damage = 110f, attackInterval = 1.2f, attackRange = 6f, ranged = true,
                speed = 2.6f, aggroRadius = 8.5f, dropBatteries = 3, dropPieces = 5,
                count = 3, minDockDistance = 30f, maxDockDistance = 48f,
                color = new Color(0.1f, 0.3f, 0.25f)
            },

            // ---- Passive lab objects: the main income ----
            new EnemyDef
            {
                name = "Workstation", passive = true, rank = 1, size = 1f,
                maxHealth = 12f, dropBatteries = 0, dropPieces = 4,
                count = 22, minDockDistance = 5f, maxDockDistance = 15f, respawnDelay = 12f,
                color = Rank1Object
            },
            new EnemyDef
            {
                name = "Vending Machine", passive = true, rank = 1, size = 1.25f,
                maxHealth = 50f, dropBatteries = 2, dropPieces = 3,
                count = 5, minDockDistance = 8f, maxDockDistance = 15f, respawnDelay = 20f,
                color = Rank1Object
            },
            new EnemyDef
            {
                name = "Server Rack", passive = true, rank = 2, size = 1.35f,
                maxHealth = 70f, dropBatteries = 0, dropPieces = 5,
                count = 26, minDockDistance = 16f, maxDockDistance = 27f, respawnDelay = 12f,
                color = Rank2Object
            },
            new EnemyDef
            {
                name = "Prototype Rig", passive = true, rank = 3, size = 1.7f,
                maxHealth = 420f, dropBatteries = 0, dropPieces = 5,
                count = 28, minDockDistance = 28f, maxDockDistance = 48f, respawnDelay = 12f,
                color = Rank3Object
            }
        };
    }

    /// <summary>
    /// Anything the robot can destroy for scrap. A hostile machine wanders near its home,
    /// chases and attacks the robot; a passive object just stands there. Both pop into scrap.
    /// </summary>
    public class Enemy : MonoBehaviour
    {
        public static readonly List<Enemy> Active = new List<Enemy>();

        const float LeashRadius = 14f;
        const float GiveUpTime = 3f;
        const float RegenDelay = 5f;         // seconds out of combat before it repairs itself
        const float RegenPerSecond = 0.1f;   // fraction of max health
        const float LootLifetime = 90f;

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
        float lastCombatTime;
        bool chasing;
        bool dead;
        float height;
        bool flashing;

        Transform body;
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

            float radius = 0.42f * def.size;
            cc = gameObject.AddComponent<CharacterController>();
            cc.radius = radius;
            cc.height = Mathf.Max(height, radius * 2f);
            cc.center = new Vector3(0f, cc.height * 0.5f, 0f);
            cc.stepOffset = 0.1f;
        }

        void Update()
        {
            if (dead || Def == null) return;

            SetFlash(Time.time < flashUntil);
            if (Def.passive) return;
            if (beam != null && beam.enabled && Time.time >= beamUntil) beam.enabled = false;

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
                lastCombatTime = Time.time;
                face = toPlayer;

                // Keeps closing in while it attacks; there is no pause to exploit.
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

                if (Health < Def.maxHealth && Time.time - lastCombatTime > RegenDelay)
                {
                    Health = Mathf.Min(Def.maxHealth, Health + Def.maxHealth * RegenPerSecond * Time.deltaTime);
                    UpdateBar();
                }
            }

            cc.Move((move * Def.speed + Vector3.down * 9f) * Time.deltaTime);

            if (face.sqrMagnitude > 0.01f)
            {
                Quaternion look = Quaternion.LookRotation(face);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, 10f * Time.deltaTime);
            }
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
            flashUntil = Time.time + 0.08f;
            lastCombatTime = Time.time;
            UpdateBar();

            // Being shot always gets its attention, even from outside the aggro radius.
            PlayerHealth player = PlayerHealth.Instance;
            if (!Def.passive && player != null && !HomeDock.IsSafe(player.transform.position) && Time.time >= ignoreUntil)
                chasing = true;

            // A passive object visibly shrinks as it is consumed.
            if (Def.passive && body != null)
                body.localScale = Vector3.one * Def.size * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(Health / Def.maxHealth));

            if (Health <= 0f) Die();
        }

        void Die()
        {
            dead = true;
            Pickup.Drop(transform.position, Def.rank, Def.dropBatteries, Def.dropPieces, 0.9f * Def.size, LootLifetime);
            Died?.Invoke(this);
            Destroy(gameObject);
        }

        // ---------- Visuals ----------

        void BuildBody()
        {
            body = new GameObject("Body").transform;
            body.SetParent(transform, false);
            body.localScale = Vector3.one * Def.size;

            if (Def.passive)
            {
                // Boxy piece of lab equipment with a dark screen. No eye: it is not alive.
                height = 1f * Def.size;
                MaterialFactory.Prim(PrimitiveType.Cube, body, new Vector3(0f, 0.45f, 0f), new Vector3(0.8f, 0.9f, 0.6f), Def.color);
                MaterialFactory.Prim(PrimitiveType.Cube, body, new Vector3(0f, 0.6f, 0.31f), new Vector3(0.55f, 0.35f, 0.03f), BarBackColor);
                MaterialFactory.Prim(PrimitiveType.Cube, body, new Vector3(0f, 0.95f, 0f), new Vector3(0.9f, 0.08f, 0.7f), Def.color);
            }
            else if (Def.ranged)
            {
                // Tall turret on a base.
                height = 1.3f * Def.size;
                MaterialFactory.Prim(PrimitiveType.Cylinder, body, new Vector3(0f, 0.12f, 0f), new Vector3(0.8f, 0.12f, 0.8f), Def.color);
                MaterialFactory.Prim(PrimitiveType.Cube, body, new Vector3(0f, 0.7f, 0f), new Vector3(0.45f, 0.9f, 0.45f), Def.color);
                MaterialFactory.Prim(PrimitiveType.Cube, body, new Vector3(0f, 1.05f, 0.35f), new Vector3(0.14f, 0.14f, 0.5f), Def.color);
                MaterialFactory.Prim(PrimitiveType.Sphere, body, new Vector3(0f, 1.05f, 0.62f), Vector3.one * 0.16f, EyeColor);
            }
            else
            {
                // Low floor drone.
                height = 0.6f * Def.size;
                MaterialFactory.Prim(PrimitiveType.Cylinder, body, new Vector3(0f, 0.22f, 0f), new Vector3(0.85f, 0.18f, 0.85f), Def.color);
                MaterialFactory.Prim(PrimitiveType.Cube, body, new Vector3(0f, 0.45f, 0f), new Vector3(0.35f, 0.14f, 0.35f), Def.color);
                MaterialFactory.Prim(PrimitiveType.Sphere, body, new Vector3(0f, 0.3f, 0.4f), Vector3.one * 0.16f, EyeColor);
            }

            // One extra stripe per rank above 1, so rank reads at a glance.
            for (int i = 1; i < Def.rank && !Def.passive; i++)
            {
                float y = Def.ranged ? 0.45f + 0.22f * i : 0.56f + 0.06f * i;
                float w = Def.ranged ? 0.5f : 0.42f - 0.08f * i;
                MaterialFactory.Prim(PrimitiveType.Cube, body, new Vector3(0f, y, 0f), new Vector3(w, 0.05f, w), EyeColor);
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
            bar.localScale = Vector3.one * Def.size;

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
            beam.startWidth = beam.endWidth = 0.07f * Def.size;
            beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            beam.receiveShadows = false;
            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null) beam.sharedMaterial = new Material(shader);
            beam.startColor = beam.endColor = new Color(1f, 0.3f, 0.9f, 0.9f);
            beam.enabled = false;
        }

        void SetFlash(bool wanted)
        {
            if (wanted == flashing || bodyRenderers == null) return;
            flashing = wanted;

            Material over = wanted ? MaterialFactory.Get(FlashColor) : null;
            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                if (bodyRenderers[i] == null) continue;
                bodyRenderers[i].sharedMaterial = over != null ? over : bodyMaterials[i];
            }
        }
    }
}
