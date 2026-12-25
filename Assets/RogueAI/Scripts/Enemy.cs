using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// Stats for one kind of target. All target balance lives in <see cref="All"/>.
    ///
    /// Three kinds: passive lab objects, which stand still and are the main source of
    /// scrap; neutral runners, which go about their own business and run from the robot;
    /// and hostile machines, which come for it and pay more. Rank decides where a target lives
    /// (which rooms), how big it looks and what rank of scrap it drops. Nothing
    /// is locked: a low-rank robot may attack anything, it is just slow or deadly.
    ///
    /// Kiting: a hostile machine hits whenever the robot is inside its attackRange, and it
    /// keeps moving while it does. Only a robot whose Range beats that reach, and which
    /// keeps backing away, can hit it without being hit.
    /// </summary>
    [System.Serializable]
    public class EnemyDef
    {
        public string name;
        public bool passive;           // true: never attacks. A lab object, or a runner if it also flees.
        public bool flees;             // passive only: wanders by itself and runs away from the robot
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
        public int count;              // how many the spawner keeps alive (ignored for kinds with fixed places in Territory)
        public float minDockDistance;  // a roaming kind's home is at least this far from the dock
        public float respawnDelay = 20f;
        public Color color;

        // ---- Added in 1.1. The machines that use these are listed in Resources/Balance/balance.json. ----
        /// <summary>Compared with the robot's level to decide how much damage lands. 0: no level (lab objects).</summary>
        public int level;
        /// <summary>"boss", "vault", "warden", or empty for an ordinary target.</summary>
        public string kind = "";
        /// <summary>Scrap paid straight into the wallet when it is destroyed.</summary>
        public int reward;
        /// <summary>Its prefab under Resources/Models, and how tall that model is before scaling.</summary>
        public string model = "";
        public float modelHeight;
        public bool spinAroundX;
        /// <summary>Degrees a second it can turn. 0: turns as fast as it likes.</summary>
        public float turnRate;
        /// <summary>Hits from inside this arc ahead of it only do frontShare of their damage.</summary>
        public float frontArc;
        public float frontShare = 1f;
        /// <summary>Hits from inside this arc behind it do rearTimes their damage: the weak point.</summary>
        public float rearArc;
        public float rearTimes = 1f;
        /// <summary>True: a hit on the weak point is not reduced by the level gap, so skill beats it early.</summary>
        public bool rearIgnoresGap;
        /// <summary>It can only attack what stands inside this arc ahead of it. 0: any direction.</summary>
        public float attackArc;
        /// <summary>How far from home it follows the robot. 0: the usual distance.</summary>
        public float leash;
        /// <summary>Seconds out of combat before it repairs itself, and the share of its health a second. 0: the usual.</summary>
        public float regenDelay;
        public float regenPerSecond;

        /// <summary>Set on the copies the Frenzy Room makes: they fight only inside it, never mend, and pay in full every time.</summary>
        [System.NonSerialized] public bool frenzy;

        public EnemyDef Clone() => (EnemyDef)MemberwiseClone();

        public bool IsBoss => kind == "boss";
        public bool IsVault => kind == "vault";
        public bool IsWarden => kind == "warden";

        // Passive objects wear the colour of the scrap they drop.
        static readonly Color Rank1Object = new Color(0.62f, 0.64f, 0.68f);
        static readonly Color Rank2Object = new Color(0.25f, 0.5f, 0.95f);
        static readonly Color Rank3Object = new Color(0.95f, 0.35f, 0.7f);

        public static EnemyDef Find(string name)
        {
            foreach (EnemyDef def in All)
                if (def.name == name) return def;
            return null;
        }

        static EnemyDef[] all;

        /// <summary>Every kind of target: the ones below, then the ones in balance.json.</summary>
        public static EnemyDef[] All
        {
            get
            {
                if (all == null)
                {
                    var list = new List<EnemyDef>(BuiltIn);
                    foreach (EnemyDef def in BuiltIn) def.level = Balance.LevelOf(def.name);
                    list.AddRange(Balance.Data.enemies);
                    all = list.ToArray();
                }
                return all;
            }
        }

        static readonly EnemyDef[] BuiltIn =
        {
            // Hostile machines come first so they get their widely spaced homes before the
            // objects fill in around them.

            // ---- Rank 1: around the dock ----
            new EnemyDef
            {
                name = "Sweeper", rank = 1, size = 1f,
                maxHealth = 24f, damage = 6f, attackInterval = 0.9f, attackRange = 1.3f, ranged = false,
                speed = 3.2f, aggroRadius = 6f, dropBatteries = 1, dropPieces = 2,
                count = 6, minDockDistance = 8f,
                color = new Color(0.55f, 0.16f, 0.14f)
            },
            new EnemyDef
            {
                name = "Sentry", rank = 1, size = 1f,
                maxHealth = 90f, damage = 10f, attackInterval = 1.2f, attackRange = 3.3f, ranged = true,
                speed = 2.2f, aggroRadius = 6.5f, dropBatteries = 3, dropPieces = 5,
                count = 2, minDockDistance = 11f,
                color = new Color(0.4f, 0.12f, 0.45f)
            },

            // ---- Rank 2: the middle ring ----
            new EnemyDef
            {
                name = "Enforcer", rank = 2, size = 1.35f,
                maxHealth = 220f, damage = 22f, attackInterval = 0.9f, attackRange = 1.6f, ranged = false,
                speed = 3.6f, aggroRadius = 7f, dropBatteries = 1, dropPieces = 3,
                count = 6, minDockDistance = 0f,
                color = new Color(0.8f, 0.35f, 0.1f)
            },
            new EnemyDef
            {
                name = "Turret Mk2", rank = 2, size = 1.35f,
                maxHealth = 600f, damage = 34f, attackInterval = 1.2f, attackRange = 4.8f, ranged = true,
                speed = 2.4f, aggroRadius = 7.5f, dropBatteries = 3, dropPieces = 5,
                count = 3, minDockDistance = 0f,
                color = new Color(0.2f, 0.2f, 0.6f)
            },

            // ---- Rank 3: the edges ----
            new EnemyDef
            {
                name = "Crusher", rank = 3, size = 1.8f,
                maxHealth = 1400f, damage = 70f, attackInterval = 0.9f, attackRange = 2f, ranged = false,
                speed = 4f, aggroRadius = 8f, dropBatteries = 1, dropPieces = 3,
                count = 6, minDockDistance = 0f,
                color = new Color(0.35f, 0.05f, 0.1f)
            },
            new EnemyDef
            {
                name = "Siege Unit", rank = 3, size = 1.8f,
                maxHealth = 3600f, damage = 110f, attackInterval = 1.2f, attackRange = 6f, ranged = true,
                speed = 2.6f, aggroRadius = 8.5f, dropBatteries = 3, dropPieces = 5,
                count = 3, minDockDistance = 0f,
                color = new Color(0.1f, 0.3f, 0.25f)
            },

            // ---- Passive lab objects: the main income ----
            new EnemyDef
            {
                name = "Workstation", passive = true, rank = 1, size = 1f,
                maxHealth = 12f, dropBatteries = 0, dropPieces = 4,
                count = 9, minDockDistance = 5f, respawnDelay = 8f,
                color = Rank1Object
            },
            new EnemyDef
            {
                name = "Courier Bot", passive = true, flees = true, rank = 1, size = 0.8f,
                maxHealth = 10f, speed = 2.6f, dropBatteries = 0, dropPieces = 3,
                count = 5, minDockDistance = 6f, respawnDelay = 10f,
                color = Rank1Object
            },
            new EnemyDef
            {
                name = "Vending Machine", passive = true, rank = 1, size = 1.25f,
                maxHealth = 50f, dropBatteries = 2, dropPieces = 3,
                count = 3, minDockDistance = 8f, respawnDelay = 15f,
                color = Rank1Object
            },
            new EnemyDef
            {
                name = "Server Rack", passive = true, rank = 2, size = 1.35f,
                maxHealth = 70f, dropBatteries = 0, dropPieces = 5,
                count = 14, minDockDistance = 0f, respawnDelay = 9f,
                color = Rank2Object
            },
            new EnemyDef
            {
                name = "Lab Drone", passive = true, flees = true, rank = 2, size = 1.1f,
                maxHealth = 60f, speed = 3f, dropBatteries = 0, dropPieces = 4,
                count = 5, minDockDistance = 0f, respawnDelay = 10f,
                color = Rank2Object
            },
            new EnemyDef
            {
                name = "Test Walker", passive = true, flees = true, rank = 3, size = 1.4f,
                maxHealth = 350f, speed = 3.4f, dropBatteries = 0, dropPieces = 4,
                count = 5, minDockDistance = 0f, respawnDelay = 10f,
                color = Rank3Object
            },
            new EnemyDef
            {
                name = "Prototype Rig", passive = true, rank = 3, size = 1.7f,
                maxHealth = 420f, dropBatteries = 0, dropPieces = 5,
                count = 16, minDockDistance = 0f, respawnDelay = 9f,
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
        const float RunnerLeash = 7f;        // a runner stays this close to its home, so it can be cornered
        const float RunnerAlarmMargin = 2f;  // it bolts when the robot's ring is this close
        const float GiveUpTime = 3f;
        const float BladeSpinIdle = 360f;     // degrees per second
        const float BladeSpinChasing = 1100f;
        const float LegSwing = 28f;           // degrees either way
        const float LegStride = 4.5f;         // how fast the legs cycle per metre covered
        const float WheelRadius = 0.125f;     // of the Courier Bot model, before scaling
        const float RegenDelay = 5f;         // seconds out of combat before it repairs itself
        const float RegenPerSecond = 0.1f;   // fraction of max health
        const float LootLifetime = 90f;

        static readonly Color EyeColor = new Color(1f, 0.85f, 0.2f);
        static readonly Color BarBackColor = new Color(0.08f, 0.08f, 0.08f);
        static readonly Color BarFillColor = new Color(0.9f, 0.2f, 0.15f);
        static readonly Color FlashColor = Color.white;
        static readonly Color AlarmColor = new Color(1f, 0.8f, 0.1f);

        /// <summary>The name shown on screen: the factory renames the lab's machines (1.3).</summary>
        public string ShownName => Balance.ShownName(Def.name);

        public EnemyDef Def { get; private set; }
        public float Health { get; private set; }

        /// <summary>When the robot last hit this target; the HUD shows progress on fresh hits.</summary>
        public float LastHitTime { get; private set; } = -100f;
        /// <summary>How much of it has been consumed, 0 to 1.</summary>
        public float Consumed => Def == null ? 0f : 1f - Mathf.Clamp01(Health / Def.maxHealth);
        /// <summary>Scrap value of everything it drops.</summary>
        public int Payout => Def == null ? 0
            : Def.dropPieces * Pickup.ValueOf(Def.rank, false) + Def.dropBatteries * Pickup.ValueOf(Def.rank, true);
        /// <summary>World height of the body, for placing labels above it.</summary>
        public float Height => height;
        public bool IsDead => dead;

        /// <summary>Its level, or 0 if it has none.</summary>
        public int Level => Def == null ? 0 : Def.level;
        /// <summary>How many levels it is above the robot. 0 or less: an even fight or easier.</summary>
        public int Gap => Def == null || Def.level <= 0 ? 0 : Def.level - Balance.RobotLevel;
        /// <summary>True while it is fighting the robot or was hit a moment ago: the HUD shows a boss's bar.</summary>
        public bool Engaged => !dead && (chasing || Time.time - LastHitTime < 4f);
        /// <summary>The last hit landed on the weak point.</summary>
        public bool LastHitWeak { get; private set; }
        /// <summary>Share of the last hit's damage that landed, after the level gap and armour.</summary>
        public float LastHitShare { get; private set; } = 1f;
        /// <summary>What destroying it pays into the wallet right now: a boss pays less after the first time.</summary>
        public int RewardNow
        {
            get
            {
                if (Def == null || Def.reward <= 0) return 0;
                if (Def.frenzy) return Def.reward; // sized in reward tanks, so Double Scrap is in it already
                float twice = Streak.Factor * Shop.DoubleFactor;   // the daily streak adds to a prize, and Double Scrap doubles it
                twice *= Balance.IncomeScale; // the sector's scale (1.3)
                if (Def.IsBoss && Balance.BossDefeats(Def.name) > 0) return Mathf.RoundToInt(Def.reward * Balance.Data.bossRepeatShare * twice);
                return Mathf.RoundToInt(Def.reward * twice);
            }
        }

        public event System.Action<Enemy> Died;

        // A machine far too strong says so once per kind each session.
        static readonly HashSet<string> warned = new HashSet<string>();
        bool fighting;          // from the first blow until it has repaired itself
        float fightStart;
        float rearDamage, allDamage;
        Transform cone;
        Material coneMaterial;
        float coneFlashUntil;

        CharacterController cc;
        Vector3 home;
        Vector3 wanderTarget;
        float nextWander;
        float nextAttack;
        float ignoreUntil;
        int flashUntilFrame = -1;
        // A hit squashes the body for a moment.
        Vector3 restScale = Vector3.one;
        float squashAt = -10f;
        float beamUntil;
        float lastCombatTime;
        bool chasing;
        bool dead;
        float height;
        bool flashing;

        Transform body;
        // Moving parts of the model: saw blades spin on their own, wheels roll with the ground covered.
        readonly List<Transform> spinParts = new List<Transform>();
        readonly List<Transform> legParts = new List<Transform>();
        Transform wheelsPart, muzzlePart;
        bool spinAroundX;
        float walkPhase;
        Vector3 lastPos;
        Renderer[] bodyRenderers;
        Material[][] bodyMaterials;
        Material[][] flashMaterials;
        Transform bar;
        Transform barFill;
        Transform alarm;
        LineRenderer beam;

        void OnEnable() { Active.Add(this); }
        void OnDisable() { Active.Remove(this); }

        /// <summary>Frenzy Room: start at a share of full health, as it was left on the last visit.</summary>
        public void SetHealthShare(float share)
        {
            if (Def == null) return;
            Health = Mathf.Clamp(Def.maxHealth * share, 1f, Def.maxHealth);
            UpdateBar();
        }

        public float HealthShare => Def == null || Def.maxHealth <= 0f ? 0f : Mathf.Clamp01(Health / Def.maxHealth);

        public static Enemy Spawn(EnemyDef def, Vector3 home, float yaw = 0f)
        {
            var go = new GameObject(def.name);
            go.transform.position = new Vector3(home.x, 0.05f, home.z);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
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
            if (def.passive) BuildAlarm();
            if (def.ranged) BuildBeam();
            if (def.attackArc > 0f) BuildCone();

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

            SetFlash(Time.frameCount <= flashUntilFrame);
            Squash();
            if (Def.passive)
            {
                if (Def.flees) Roam();
                else React();
                return;
            }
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
                // The Frenzy Room's machines stay in it: a robot outside the door is left alone.
                if (Def.frenzy && !FrenzyRoom.Contains(player.transform.position)) playerSafe = true;
            }

            Vector3 fromHome = pos - home;
            fromHome.y = 0f;

            if (chasing)
            {
                bool tooFar = fromHome.magnitude > (Def.leash > 0f ? Def.leash : LeashRadius) || dist > Def.aggroRadius * 2f;
                if (playerSafe || tooFar) GiveUp();
            }
            else if (!playerSafe && dist < Def.aggroRadius && Time.time >= ignoreUntil && !Territory.Sealed(Def.rank))
            {
                StartChase();
            }

            Vector3 move = Vector3.zero;
            Vector3 face = Vector3.zero;
            bool mobile = Def.speed > 0f;
            if (chasing)
            {
                lastCombatTime = Time.time;
                face = toPlayer;

                // Keeps closing in while it attacks; there is no pause to exploit.
                if (mobile && dist > Def.attackRange * 0.85f && dist > 0.01f) move = toPlayer / dist;
                // One that only strikes ahead of itself can be dodged by getting round it.
                bool inArc = Def.attackArc <= 0f || Vector3.Angle(transform.forward, toPlayer) <= Def.attackArc * 0.5f;
                // A wall protects both ways: it cannot hit through one either.
                if (dist <= Def.attackRange && inArc && Time.time >= nextAttack && !Territory.WallBetween(pos, player.transform.position)) Attack(player);
            }
            else
            {
                if (mobile)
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

                float delay = Def.regenDelay > 0f ? Def.regenDelay : RegenDelay;
                if (!Def.frenzy && Health < Def.maxHealth && Time.time - lastCombatTime > delay)
                {
                    float rate = Def.regenPerSecond > 0f ? Def.regenPerSecond : RegenPerSecond;
                    Health = Mathf.Min(Def.maxHealth, Health + Def.maxHealth * rate * Time.deltaTime);
                    UpdateBar();
                }
                // Repaired: the next blow starts a new fight.
                if (fighting && Health >= Def.maxHealth) fighting = false;
            }

            cc.Move((move * Def.speed + Vector3.down * 9f) * Time.deltaTime);

            if (face.sqrMagnitude > 0.01f)
            {
                Quaternion look = Quaternion.LookRotation(face);
                transform.rotation = Def.turnRate > 0f
                    ? Quaternion.RotateTowards(transform.rotation, look, Def.turnRate * Time.deltaTime)
                    : Quaternion.Slerp(transform.rotation, look, 10f * Time.deltaTime);
            }

            if (cone != null)
            {
                if (cone.gameObject.activeSelf != chasing) cone.gameObject.SetActive(chasing);
                if (chasing && coneMaterial != null)
                {
                    // Brightens as the next strike comes due, and flashes when it lands.
                    float charge = Mathf.Clamp01(1f - (nextAttack - Time.time) / Mathf.Max(0.1f, Def.attackInterval));
                    float alpha = Time.time < coneFlashUntil ? 0.75f : Mathf.Lerp(0.14f, 0.38f, charge);
                    coneMaterial.color = new Color(1f, 0.22f, 0.15f, alpha);
                }
            }
        }

        /// <summary>It has noticed the robot. The first time in a fight, it says so.</summary>
        void StartChase()
        {
            if (chasing) return;
            chasing = true;
            if (fighting) return;

            fighting = true;
            fightStart = Time.time;
            rearDamage = allDamage = 0f;
            if (Def.IsBoss) StoryScenes.BossMet(Def.name); // its entrance, the first time (1.3)
            if (WarnTooStrong()) return;
            if (Def.IsBoss)
            {
                Hud.Log(ShownName + " online. Level " + Def.level + " boss.");
                Telemetry.BossStarted(Balance.Id(Def.name), Territory.RoomAt(home).name, Balance.RobotLevel,
                    PlayerStats.Instance != null ? PlayerStats.Instance.Form : 0);
            }
            else if (Def.IsVault) Hud.Log(ShownName + ". Armoured in front: get behind it.");
        }

        /// <summary>The "too strong" hint, once per kind of machine each session. True if it was shown.</summary>
        bool WarnTooStrong()
        {
            if (Gap < Balance.Data.levelGap.dangerGap || warned.Contains(Def.name)) return false;
            warned.Add(Def.name);
            Hud.Log(Def.IsVault
                ? ShownName + " is level " + Def.level + ": too strong head on. Its back is the weak point."
                : ShownName + " is level " + Def.level + ": too strong for now. Grab the scrap and run.");
            return true;
        }

        /// <summary>
        /// A passive object cannot run, but it notices: once the robot's ring reaches it,
        /// it rattles on the spot under a warning mark.
        /// </summary>
        void React()
        {
            PlayerStats stats = PlayerStats.Instance;
            PlayerHealth player = PlayerHealth.Instance;
            bool alarmed = false;
            if (stats != null && player != null)
            {
                Vector3 d = player.transform.position - transform.position;
                d.y = 0f;
                alarmed = d.sqrMagnitude <= stats.Range * stats.Range;
            }

            // Once it is being consumed, the HUD's progress label takes the mark's place.
            bool showMark = alarmed && Time.time - LastHitTime > 0.7f;
            if (alarm != null && alarm.gameObject.activeSelf != showMark) alarm.gameObject.SetActive(showMark);
            if (body == null) return;

            if (alarmed)
            {
                float t = Time.time * 38f + home.x * 7f; // offset so neighbours do not rattle in step
                body.localRotation = Quaternion.Euler(Mathf.Sin(t) * 3f, 0f, Mathf.Cos(t * 1.3f) * 4f);
                if (alarm != null) alarm.localPosition = new Vector3(0f, height + 0.75f + Mathf.Abs(Mathf.Sin(Time.time * 9f)) * 0.15f, 0f);
            }
            else
            {
                body.localRotation = Quaternion.identity;
            }
        }

        /// <summary>
        /// A runner minds its own business near its home and bolts when the robot gets
        /// close. It is slower than the robot and will not leave its patch, so it can
        /// always be caught.
        /// </summary>
        void Roam()
        {
            PlayerStats stats = PlayerStats.Instance;
            PlayerHealth player = PlayerHealth.Instance;
            Vector3 pos = transform.position;
            Vector3 move = Vector3.zero;
            bool scared = false;

            if (stats != null && player != null)
            {
                Vector3 away = pos - player.transform.position;
                away.y = 0f;
                float dist = away.magnitude;
                if (dist < stats.Range + RunnerAlarmMargin && dist > 0.01f)
                {
                    scared = true;
                    move = away / dist;
                }
            }

            if (!scared)
            {
                if (Time.time >= nextWander)
                {
                    Vector2 r = Random.insideUnitCircle * (RunnerLeash * 0.7f);
                    wanderTarget = home + new Vector3(r.x, 0f, r.y);
                    nextWander = Time.time + Random.Range(2f, 5f);
                }
                Vector3 toWander = wanderTarget - pos;
                toWander.y = 0f;
                if (toWander.magnitude > 0.3f) move = toWander.normalized * 0.5f;
            }

            // At the edge of its patch it can only slide along the edge, never further out.
            Vector3 fromHome = pos - home;
            fromHome.y = 0f;
            if (fromHome.magnitude >= RunnerLeash)
            {
                Vector3 outward = fromHome.normalized;
                float push = Vector3.Dot(move, outward);
                if (push > 0f) move -= outward * push;
            }

            cc.Move((move * Def.speed + Vector3.down * 9f) * Time.deltaTime);
            if (move.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(move), 10f * Time.deltaTime);

            // Waddles as it rolls, faster when it is running for it.
            if (body != null)
            {
                float sway = move.sqrMagnitude > 0.01f ? (scared ? 9f : 4f) : 0f;
                body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * (scared ? 22f : 9f) + home.x) * sway);
            }

            bool showMark = scared && Time.time - LastHitTime > 0.7f;
            if (alarm != null)
            {
                if (alarm.gameObject.activeSelf != showMark) alarm.gameObject.SetActive(showMark);
                alarm.rotation = Quaternion.identity;
                alarm.localPosition = new Vector3(0f, height + 0.75f + Mathf.Abs(Mathf.Sin(Time.time * 9f)) * 0.15f, 0f);
            }
        }

        void BuildAlarm()
        {
            alarm = new GameObject("Alarm").transform;
            alarm.SetParent(transform, false);
            alarm.localScale = Vector3.one * Mathf.Max(1f, Def.size * 0.8f);
            // An exclamation mark: a bar over a dot.
            MaterialFactory.Prim(PrimitiveType.Cube, alarm, new Vector3(0f, 0.3f, 0f), new Vector3(0.12f, 0.38f, 0.12f), AlarmColor);
            MaterialFactory.Prim(PrimitiveType.Sphere, alarm, Vector3.zero, Vector3.one * 0.14f, AlarmColor);
            alarm.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            // Keep the health bar level instead of turning with the body.
            if (bar != null)
            {
                bar.rotation = Quaternion.identity;
                bar.localScale = Vector3.one * (Def.size * CameraFollow.ExtraZoom); // the size it had on screen before the camera moved back
            }

            float dt = Time.deltaTime;
            if (dead || dt <= 0f) return;

            float spinSpeed = chasing ? BladeSpinChasing : BladeSpinIdle;
            for (int i = 0; i < spinParts.Count; i++)
            {
                if (spinParts[i] == null) continue;
                float turn = (i % 2 == 0 || spinAroundX ? spinSpeed : -spinSpeed) * dt; // rollers turn the same way, blades opposite
                if (spinAroundX) spinParts[i].Rotate(turn, 0f, 0f, Space.Self);
                else spinParts[i].Rotate(0f, turn, 0f, Space.Self);
            }

            Vector3 moved = transform.position - lastPos;
            moved.y = 0f;
            lastPos = transform.position;
            if (wheelsPart != null)
                wheelsPart.Rotate(moved.magnitude / (WheelRadius * Def.size) * Mathf.Rad2Deg, 0f, 0f, Space.Self);

            // Legs swing from the hip, one forward as the other goes back, and settle when it stops.
            if (legParts.Count > 0)
            {
                float speed = moved.magnitude / dt;
                walkPhase += speed * LegStride * dt / Mathf.Max(0.5f, Def.size);
                float swing = Mathf.Sin(walkPhase) * LegSwing * Mathf.Clamp01(speed / 0.5f);
                for (int i = 0; i < legParts.Count; i++)
                    if (legParts[i] != null) legParts[i].localRotation = Quaternion.Euler(i % 2 == 0 ? swing : -swing, 0f, 0f);
            }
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
                beam.SetPosition(0, muzzlePart != null ? muzzlePart.position : transform.position + Vector3.up * (height * 0.8f));
                beam.SetPosition(1, player.transform.position + Vector3.up * 0.4f);
                beam.enabled = true;
                beamUntil = Time.time + 0.12f;
            }
            if (cone != null)
            {
                coneFlashUntil = Time.time + 0.15f;
                Fx.Burst(player.transform.position + Vector3.up * 0.4f, new Color(1f, 0.35f, 0.2f), 8);
            }
            player.TakeDamage(Def.damage, Def.name, Level);
        }

        /// <summary>
        /// A hit from the robot. How much of it lands depends on the level gap (a machine
        /// well above the robot shrugs most of it off) and on where it comes from: armour
        /// in front, a weak point behind.
        /// </summary>
        public void TakeHit(float amount, Vector3 from)
        {
            if (dead || Def == null) return;
            Sfx.PlayVaried(Sfx.Id.Hit, Balance.Data.feel.hitPitchSpread);

            float gapShare = Def.level > 0 ? Balance.DamageShare(Gap) : 1f;
            Vector3 toAttacker = from - transform.position;
            toAttacker.y = 0f;
            float angle = toAttacker.sqrMagnitude > 0.0001f ? Vector3.Angle(transform.forward, toAttacker) : 0f; // 0: dead ahead

            bool rear = Def.rearTimes > 1f && angle >= 180f - Def.rearArc * 0.5f;
            bool front = Def.frontShare < 1f && angle <= Def.frontArc * 0.5f;
            float share = rear
                ? Def.rearTimes * Memory.WeakPoint * (Def.rearIgnoresGap ? 1f : gapShare) // Weak Point Scanner (MEMORY)
                : gapShare * (front ? Def.frontShare : 1f);

            LastHitWeak = rear;
            LastHitShare = share;
            allDamage += amount * share;
            if (rear) rearDamage += amount * share;
            if (!Def.passive && !rear) WarnTooStrong();
            TakeDamage(amount * share);
        }

        public void TakeDamage(float amount)
        {
            if (dead) return;

            Health -= amount;
            LastHitTime = Time.time;
            Balance.FeelConfig feel = Balance.Data.feel;
            flashUntilFrame = Time.frameCount + Mathf.Max(1, feel.hitFlashFrames); // white for a frame or two
            squashAt = Time.time;
            lastCombatTime = Time.time;
            UpdateBar();

            // Being shot always gets its attention, even from outside the aggro radius.
            PlayerHealth player = PlayerHealth.Instance;
            if (!Def.passive && player != null && !HomeDock.IsSafe(player.transform.position) && Time.time >= ignoreUntil
                && !(Def.frenzy && !FrenzyRoom.Contains(player.transform.position)))
                StartChase();

            // A passive object visibly shrinks as it is consumed.
            if (Def.passive && body != null)
                restScale = Vector3.one * Def.size * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(Health / Def.maxHealth));

            if (Health <= 0f) Die();
        }

        void Die()
        {
            dead = true;
            Balance.FeelConfig feel = Balance.Data.feel;
            Sfx.PlayVaried(Sfx.Id.Destroy, feel.killPitchSpread);
            Haptics.Light();
            Fx.Burst(transform.position + Vector3.up * (height * 0.5f), Def.color, 16);

            // The killing blow throws pieces of the machine about. Nothing is knocked back.
            Fx.Debris(transform.position + Vector3.up * (height * 0.5f), Vector3.zero, Def.color, feel.debrisPieces, Def.size);
            // The Frenzy Room's machines drop richer scrap, in gold.
            Pickup.Drop(transform.position, Def.rank, Def.dropBatteries, Def.dropPieces, 0.9f * Def.size, LootLifetime,
                Def.frenzy ? Mathf.Max(1f, Balance.Data.frenzy.dropFactor) : 1f);
            PayReward();
            Missions.Count(Def.passive ? "objects" : "machines");
            if (Def.IsWarden) Missions.Count("wardens");
            Died?.Invoke(this);
            Destroy(gameObject);
        }

        /// <summary>A boss or a vault pays straight into the wallet, so the prize cannot be lost on the way home.</summary>
        void PayReward()
        {
            if (Def.reward <= 0) return;

            int paid = RewardNow;
            string room = Territory.RoomAt(home).name;
            if (Wallet.Instance != null) Wallet.Instance.Add(paid);
            Earnings.Record(Mathf.RoundToInt(paid / (Streak.Factor * Shop.DoubleFactor))); // the record is kept without the daily streak and Double Scrap; the crate gets both at the end
            Sfx.Play(Sfx.Id.Supply);
            Haptics.Success();
            Fx.Burst(transform.position + Vector3.up * (height * 0.6f), new Color(1f, 0.82f, 0.15f), 30);

            if (Def.IsBoss)
            {
                bool first = Balance.BossDefeats(Def.name) == 0;
                Balance.CountBossDefeat(Def.name);
                Hud.Log(ShownName + " destroyed. +" + paid.ToString("N0") + " scrap.");
                if (Sectors.InLab) Telemetry.BossDefeated(Balance.Id(Def.name), room, Balance.RobotLevel, Mathf.RoundToInt(Time.time - fightStart), first, paid);
                else Telemetry.SectorBossDefeated(Sectors.Current, Balance.Id(Def.name), first, Balance.RobotLevel);
                Missions.Count("bosses");
                Missions.Reach("boss_" + Balance.Id(Def.name), 1);
                Rating.HighPoint("boss_defeat");
                if (first && Sectors.InLab && Def.name == "Core Guardian") StoryScenes.GuardianBeaten();
            }
            else
            {
                Hud.Log(ShownName + " cracked. +" + paid.ToString("N0") + " scrap.");
                string method = allDamage > 0f && rearDamage / allDamage > 0.5f ? "weak_point" : "damage";
                Telemetry.ToughTargetDestroyed(Balance.Id(Def.name), room, Balance.RobotLevel, method, paid);
                Missions.Count("vaults");
            }
        }

        // ---------- Visuals ----------

        /// <summary>The floor in front of a machine that only strikes ahead: stay out of the red.</summary>
        void BuildCone()
        {
            const int segments = 14;
            var go = new GameObject("StrikeZone");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.03f, 0f);

            float half = Def.attackArc * 0.5f * Mathf.Deg2Rad;
            var verts = new Vector3[segments + 2];
            var tris = new int[segments * 3];
            verts[0] = Vector3.zero;
            for (int i = 0; i <= segments; i++)
            {
                float a = Mathf.Lerp(-half, half, i / (float)segments);
                verts[i + 1] = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * Def.attackRange;
            }
            for (int i = 0; i < segments; i++)
            {
                tris[i * 3] = 0;
                tris[i * 3 + 1] = i + 1;
                tris[i * 3 + 2] = i + 2;
            }
            var mesh = new Mesh { vertices = verts, triangles = tris };
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;

            var renderer = go.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                coneMaterial = new Material(shader) { color = new Color(1f, 0.22f, 0.15f, 0.2f) };
                renderer.sharedMaterial = coneMaterial;
            }
            cone = go.transform;
            go.SetActive(false);
        }

        void OnDestroy()
        {
            if (coneMaterial != null) Destroy(coneMaterial);
        }

        void BuildBody()
        {
            body = new GameObject("Body").transform;
            body.SetParent(transform, false);
            body.localScale = Vector3.one * Def.size;
            restScale = body.localScale;

            bool modelled = BuildModel();
            if (modelled)
            {
                // Built from a Blender model; the primitives below are the fallback.
            }
            else if (Def.flees)
            {
                // Small wheeled helper: round body, head with two eyes. Looks alive, unlike the boxes.
                height = 0.9f * Def.size;
                MaterialFactory.Prim(PrimitiveType.Cylinder, body, new Vector3(0f, 0.3f, 0f), new Vector3(0.6f, 0.3f, 0.6f), Def.color);
                MaterialFactory.Prim(PrimitiveType.Sphere, body, new Vector3(0f, 0.72f, 0f), Vector3.one * 0.45f, Def.color);
                MaterialFactory.Prim(PrimitiveType.Sphere, body, new Vector3(0.1f, 0.76f, 0.19f), Vector3.one * 0.1f, BarBackColor);
                MaterialFactory.Prim(PrimitiveType.Sphere, body, new Vector3(-0.1f, 0.76f, 0.19f), Vector3.one * 0.1f, BarBackColor);
            }
            else if (Def.passive)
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
            // Only the primitive fallback needs them: every modelled rank has its own shape.
            for (int i = 1; i < Def.rank && !Def.passive && !modelled; i++)
            {
                float y = Def.ranged ? 0.45f + 0.22f * i : 0.56f + 0.06f * i;
                float w = Def.ranged ? 0.5f : 0.42f - 0.08f * i;
                if (modelled && Def.ranged) { y = 0.66f + 0.07f * i; w = 0.3f; }   // collars on the column
                else if (modelled) { y = 0.5f + 0.05f * i; w = 0.36f - 0.07f * i; } // plates on the head
                MaterialFactory.Prim(PrimitiveType.Cube, body, new Vector3(0f, y, modelled && !Def.ranged ? 0.13f : 0f),
                    new Vector3(w, 0.05f, w), EyeColor);
            }

            // A model's renderer carries several materials, so remember and flash all of them.
            bodyRenderers = body.GetComponentsInChildren<Renderer>();
            bodyMaterials = new Material[bodyRenderers.Length][];
            flashMaterials = new Material[bodyRenderers.Length][];
            Material flash = MaterialFactory.Get(FlashColor);
            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                bodyMaterials[i] = bodyRenderers[i].sharedMaterials;
                flashMaterials[i] = new Material[bodyMaterials[i].Length];
                for (int m = 0; m < flashMaterials[i].Length; m++) flashMaterials[i][m] = flash;
            }
        }

        /// <summary>Puts the Blender model for this kind of target under the body. False if it is missing.</summary>
        bool BuildModel()
        {
            // Each kind has its own model; height is where the health bar goes.
            string model;
            float modelHeight;
            if (!string.IsNullOrEmpty(Def.model))
            {
                // A 1.1 machine names its model in balance.json.
                model = Def.model;
                modelHeight = Def.modelHeight;
                spinAroundX = Def.spinAroundX;
            }
            else switch (Def.name)
            {
                case "Sweeper": model = "Sweeper"; modelHeight = 0.52f; break;
                case "Sentry": model = "Sentry"; modelHeight = 1.4f; break;
                case "Enforcer": model = "Enforcer"; modelHeight = 0.54f; break;
                case "Turret Mk2": model = "TurretMk2"; modelHeight = 1.2f; break;
                case "Crusher": model = "Crusher"; modelHeight = 0.62f; spinAroundX = true; break; // its rollers turn on an axle
                case "Siege Unit": model = "SiegeUnit"; modelHeight = 1.8f; break;
                case "Courier Bot": model = "CourierBot"; modelHeight = 1.07f; break;
                case "Lab Drone": model = "LabDrone"; modelHeight = 1.02f; break;     // it hovers 0.3 above the floor
                case "Test Walker": model = "TestWalker"; modelHeight = 1.4f; break;
                case "Vending Machine": model = "VendingMachine"; modelHeight = 1.34f; break;
                case "Server Rack": model = "ServerRack"; modelHeight = 1.48f; break;
                case "Prototype Rig": model = "PrototypeRig"; modelHeight = 1.39f; break;
                default: model = "Workstation"; modelHeight = 1.31f; break;
            }

            Balance.Remodel remodel = Balance.ModelIn(Def.name); // the factory's own scrap sources (1.3)
            if (remodel != null && Resources.Load<GameObject>("Models/" + remodel.model) != null)
            {
                model = remodel.model;
                modelHeight = remodel.height;
            }

            GameObject spawned = ModelLibrary.Spawn("Models/" + model, body, Def.color);
            if (spawned == null) return false;
            ModelLibrary.Repaint(spawned, Balance.SectorPaint); // factory colours; the rank tint stays (1.3)
            height = modelHeight * Def.size;

            foreach (Transform part in spawned.GetComponentsInChildren<Transform>(true))
            {
                if (part.name.Contains("_Spin")) spinParts.Add(part);
                else if (part.name.Contains("_Leg_")) legParts.Add(part);
                else if (part.name.EndsWith("_Muzzle")) muzzlePart = part;
            }
            wheelsPart = ModelLibrary.FindPart(spawned.transform, "_Wheels");
            lastPos = transform.position;
            return true;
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

        /// <summary>
        /// The hit reaction: the body is pressed down by about a tenth and springs back,
        /// overshooting once. The body only; the machine itself does not move, so a target
        /// never slides out of range.
        /// </summary>
        void Squash()
        {
            if (body == null) return;
            Balance.FeelConfig feel = Balance.Data.feel;
            float t = feel.squashSeconds > 0f ? (Time.time - squashAt) / feel.squashSeconds : 1f;
            if (t >= 1f || feel.squash <= 0f)
            {
                if (body.localScale != restScale) body.localScale = restScale;
                return;
            }
            float s = feel.squash * (1f - t) * Mathf.Cos(t * Mathf.PI * 1.5f); // down, back past rest, settle
            body.localScale = new Vector3(restScale.x * (1f + s * 0.5f), restScale.y * (1f - s), restScale.z * (1f + s * 0.5f));
        }

        void SetFlash(bool wanted)
        {
            if (wanted == flashing || bodyRenderers == null) return;
            flashing = wanted;

            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                if (bodyRenderers[i] == null) continue;
                bodyRenderers[i].sharedMaterials = wanted ? flashMaterials[i] : bodyMaterials[i];
            }
        }
    }
}
