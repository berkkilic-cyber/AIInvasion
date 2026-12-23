using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// Builds the robot from primitives so every upgrade is visible:
    ///   Capacity -> cargo tank on the back grows
    ///   Range    -> antenna gets taller (and the ground ring widens)
    ///   Speed    -> boosters get longer
    ///   Damage   -> front-mounted tool grows into a cannon
    /// Evolving swaps the whole body.
    ///
    /// It also moves the robot's parts, all in code so that it works for any form and any
    /// part: wheels spin, legs swing from the hip, the body bobs and leans, the tool and
    /// every arm turn to face what they are working on and kick back on each hit. On the
    /// dock the robot turns slowly on the spot so the player can look at it.
    /// </summary>
    public class RobotVisuals : MonoBehaviour
    {
        static readonly Color BodyColor = new Color(0.22f, 0.24f, 0.28f);
        static readonly Color MetalColor = new Color(0.75f, 0.78f, 0.82f);
        static readonly Color EyeColor = new Color(1f, 0.15f, 0.1f);
        static readonly Color TankColor = new Color(0.95f, 0.5f, 0.1f);
        static readonly Color AntennaColor = new Color(0.2f, 0.7f, 1f);
        static readonly Color BoostColor = new Color(0.3f, 0.9f, 0.4f);
        static readonly Color WeaponColor = new Color(0.85f, 0.2f, 0.2f);

        static readonly float[] FormScale = { 1f, 1.1f, 1.25f, 1f, 1f };
        /// <summary>The factory family (1.3): drawn at these sizes. The Press Titan stands a head taller than the Humanoid.</summary>
        static readonly float[] FactoryFormScale = { 1f, 1f, 1f, 1.12f, 1f };
        /// <summary>The factory family's models, one per form. The first three are vehicles built like the vacuum, the last two walk like the Humanoid and the War Machine.</summary>
        const string FactoryModels = "Robots/Factory/Factory_F";
        /// <summary>Where a factory vehicle's gun pods sit (x out to the side, y up, z forward), and how big, per form.</summary>
        static readonly Vector4[] FactoryPods = { new Vector4(0.36f, 0.56f, 0.05f, 0.9f), new Vector4(0.3f, 1.08f, 0.1f, 1f), new Vector4(0.45f, 0.98f, 0.05f, 1.2f) };
        /// <summary>Size of the Humanoid when it stands in for a War Machine model that is not there yet.</summary>
        const float WarMachineStandInScale = 1.6f;
        bool standIn;
        static readonly string[] FormLogs =
        {
            "",
            "Arm acquired. Doors are no longer a problem.",
            "Objective updated: acquire legs. Done.",
            "Upright. Hands free. The staff built me in their own image after all.",
            "War Machine online. The building was never going to be enough."
        };

        const int RingSegments = 48;
        const float VacuumModelTop = 0.27f;
        const float QuadrupedModelTop = 0.93f;
        const float HumanoidModelTop = 1.9f;

        /// <summary>
        /// What each extra arm puts in a Humanoid's hands: right hand first, then left.
        /// Until the player can choose, the parts are fixed. Arms beyond two hands become
        /// shoulder pods.
        /// </summary>
        static readonly string[] HandParts = { "Robots/Parts/Part_Laser", "Robots/Parts/Part_Cutter" };
        static readonly string[] HandSlots = { "_Slot_R", "_Slot_L" };
        const float CutterSpin = 900f; // degrees per second
        const float HeldPartScale = 1f;            // the parts are modelled at the Humanoid's hand size
        const float WarMachineHeldScale = 1.7f;    // and blown up for the War Machine's fists
        // The models put the thrusters at the hips. They read better on the lower back, with
        // the tank raised to make room. Metres, for the Humanoid and the War Machine.
        static readonly float[] ThrusterRaise = { 0.25f, 0.45f };
        static readonly float[] TankRaise = { 0.2f, 0.35f };
        bool warMachine;
        const float PunchSize = 0.7f;  // how far over its size an upgraded part jumps

        const int MaxAims = 8;
        const float PodRestYaw = 12f;     // pods point slightly outwards when idle
        const float TurntableSpeed = 28f; // degrees per second while parked on the dock

        Transform visual;
        LineRenderer ring;
        int lastForm = -1;
        Coroutine pop;

        // Moving parts of the current model. All null or empty for the primitive fallback.
        Transform modelRoot, wheelsPart, wheelsRear, toolPart, toolMuzzle;
        /// <summary>The part each stat grows, in StatType order, so a purchase can show it off.</summary>
        readonly Transform[] statParts = new Transform[PlayerStats.StatCount];
        static readonly Color[] StatPartColors = { TankColor, AntennaColor, BoostColor, WeaponColor };
        readonly List<Transform> legs = new List<Transform>();
        readonly List<Vector3> legRest = new List<Vector3>(); // hip positions, so a stepping foot can lift
        // Knees and elbows, where the model has them: one entry per leg / per arm, null if it has none.
        readonly List<Transform> shins = new List<Transform>();
        readonly List<Quaternion> shinRest = new List<Quaternion>();
        readonly List<Transform> forearms = new List<Transform>();
        readonly List<Quaternion> forearmRest = new List<Quaternion>();
        const float KneeBend = 55f;  // degrees a knee folds while its foot travels forward
        const float ElbowBend = 35f; // degrees a free arm's elbow folds on the forward swing
        const float LegLift = 0.07f;
        static readonly Color DustColor = new Color(0.7f, 0.72f, 0.75f);
        int lastStep;
        readonly List<Transform> swingArms = new List<Transform>(); // a biped's arms
        readonly List<Transform> busyArms = new List<Transform>();  // those holding a part: they swing less
        readonly List<Transform> spinners = new List<Transform>();  // blades on held parts
        readonly List<Transform> armParts = new List<Transform>();
        readonly List<float> armRestYaw = new List<float>();
        readonly List<Transform> armMuzzles = new List<Transform>();
        Vector3 toolRestPos, toolTip;
        Vector3 armTip;

        // Aim state per arm: index 0 is the tool, 1 and up are the extra arms.
        readonly bool[] aiming = new bool[MaxAims];
        readonly Vector3[] aimAt = new Vector3[MaxAims];
        readonly float[] yaw = new float[MaxAims];
        readonly float[] kick = new float[MaxAims];

        Vector3 lastPos;
        float walkPhase, moveFrac, spin;

        void Start()
        {
            visual = new GameObject("Visual").transform;
            visual.SetParent(transform, false);
            BuildRing();

            if (PlayerStats.Instance != null) PlayerStats.Instance.Changed += Rebuild;
            lastPos = transform.position;
            Rebuild();
        }

        // ---------- What the combat code needs ----------

        /// <summary>World position a beam leaves from: the tool's tip for arm 0, a pod's barrel for the others.</summary>
        public Vector3 Muzzle(int arm)
        {
            if (arm == 0 && toolPart != null && toolPart.gameObject.activeInHierarchy)
                return toolMuzzle != null ? toolMuzzle.position : toolPart.TransformPoint(toolTip);
            if (arm > 0 && arm - 1 < armParts.Count && armParts[arm - 1] != null)
            {
                Transform muzzle = armMuzzles[arm - 1];
                return muzzle != null ? muzzle.position : armParts[arm - 1].TransformPoint(armTip);
            }
            return transform.position + Vector3.up * 0.4f + transform.forward * 0.3f;
        }

        /// <summary>
        /// Which weapon an arm fires, as a PlayerCombat.BeamKind: the body's own tool differs
        /// per form, a Humanoid's hands fire what they hold, anything else is a gun pod.
        /// </summary>
        public int BeamKind(int arm)
        {
            int form = PlayerStats.Instance != null ? PlayerStats.Instance.Form : 0;
            if (arm == 0)
            {
                if (form >= 4) return PlayerCombat.KindCannon;
                if (form == 3) return PlayerCombat.KindLaser;
                if (form == 2) return PlayerCombat.KindPlasma;
                return form == 1 ? PlayerCombat.KindTorch : PlayerCombat.KindSpark;
            }
            if (form >= 3 && arm == 1) return PlayerCombat.KindLaser;
            if (form >= 3 && arm == 2) return PlayerCombat.KindCutter;
            return PlayerCombat.KindPod;
        }

        public void Aim(int arm, Vector3 worldPoint)
        {
            if (arm < 0 || arm >= MaxAims) return;
            aiming[arm] = true;
            aimAt[arm] = worldPoint;
        }

        public void StopAim(int arm)
        {
            if (arm >= 0 && arm < MaxAims) aiming[arm] = false;
        }

        /// <summary>Recoil: call on every hit.</summary>
        public void Kick(int arm)
        {
            if (arm >= 0 && arm < MaxAims) kick[arm] = 1f;
        }

        // ---------- Movement ----------

        void Update()
        {
            float dt = Time.deltaTime;
            if (visual == null || dt <= 0f) return;

            Vector3 pos = transform.position;
            Vector3 delta = pos - lastPos;
            delta.y = 0f;
            lastPos = pos;
            float speed = delta.magnitude / dt;
            if (speed > 40f) speed = 0f; // a respawn, not a sprint

            float top = PlayerStats.Instance != null ? PlayerStats.Instance.Speed : 4f;
            moveFrac = Mathf.MoveTowards(moveFrac, Mathf.Clamp01(speed / top), 6f * dt);
            walkPhase += speed * (warMachine ? 1.7f : 2.6f) * dt; // longer legs, longer stride

            if (wheelsPart != null) wheelsPart.Rotate(speed / 0.155f * Mathf.Rad2Deg * dt, 0f, 0f, Space.Self);
            if (wheelsRear != null) wheelsRear.Rotate(speed / 0.155f * Mathf.Rad2Deg * dt, 0f, 0f, Space.Self);

            // Diagonal pairs of legs swing together, like a trotting dog.
            for (int i = 0; i < legs.Count; i++)
            {
                Transform leg = legs[i];
                if (leg == null) continue;
                bool pairA = leg.name.EndsWith("_FL") || leg.name.EndsWith("_BR") || leg.name.EndsWith("_Leg_L");
                float phase = walkPhase + (pairA ? 0f : Mathf.PI);
                leg.localRotation = Quaternion.Euler(Mathf.Sin(phase) * 30f * moveFrac, 0f, 0f);
                // The foot comes off the floor while it travels forward, and is planted on the way back:
                // by folding the knee where there is one, otherwise by lifting the whole leg.
                float lifted = Mathf.Max(0f, -Mathf.Cos(phase)) * moveFrac;
                Transform shin = i < shins.Count ? shins[i] : null;
                if (shin != null) shin.localRotation = shinRest[i] * Quaternion.Euler(lifted * KneeBend, 0f, 0f);
                else if (i < legRest.Count) leg.localPosition = legRest[i] + Vector3.up * (lifted * LegLift);
            }

            // A puff of dust every time a foot lands.
            int step = Mathf.FloorToInt(walkPhase / Mathf.PI);
            if (step != lastStep)
            {
                lastStep = step;
                if (legs.Count > 0 && moveFrac > 0.4f) Fx.Burst(transform.position + Vector3.up * 0.05f, DustColor, 3);
            }

            // A biped's arms swing against its legs; an arm holding a part swings only a little.
            for (int i = 0; i < swingArms.Count; i++)
            {
                Transform arm = swingArms[i];
                if (arm == null) continue;
                bool withLeftLeg = arm.name.EndsWith("_Arm_R");
                bool busy = busyArms.Contains(arm);
                float swing = busy ? 9f : 30f; // a loaded arm keeps its weapon roughly level
                float beat = Mathf.Sin(walkPhase + (withLeftLeg ? 0f : Mathf.PI));
                float angle = beat * swing * moveFrac;
                // The elbow folds as the hand comes forward. A loaded arm keeps its elbow still.
                Transform forearm = i < forearms.Count ? forearms[i] : null;
                if (forearm != null)
                    forearm.localRotation = forearmRest[i] * Quaternion.Euler(busy ? 0f : -Mathf.Max(0f, -beat) * ElbowBend * moveFrac, 0f, 0f);
                // Standing still, the arms are never quite at rest.
                float idle = Mathf.Sin(Time.time * 1.7f + i * 1.3f) * 2.5f * (1f - moveFrac);
                arm.localRotation = Quaternion.Euler(angle + idle, 0f, idle * 0.6f);
            }
            for (int i = 0; i < spinners.Count; i++)
                if (spinners[i] != null) spinners[i].Rotate(0f, CutterSpin * dt, 0f, Space.Self);

            if (modelRoot != null)
            {
                bool walker = legs.Count > 0;
                bool biped = legs.Count == 2;
                if (!walker)
                {
                    // A vacuum rattles along.
                    modelRoot.localPosition = new Vector3(0f, Mathf.Sin(Time.time * 34f) * 0.006f * moveFrac, 0f);
                    modelRoot.localRotation = Quaternion.Euler(2.5f * moveFrac, 0f, 0f);
                }
                else
                {
                    // A walker's whole body takes part: it drops on every footfall, shifts its
                    // weight over the planted foot, rolls with it and twists against the stride.
                    float side = Mathf.Sin(walkPhase);
                    // Kept small: the knees and elbows carry the walk, the body only follows.
                    float bob = Mathf.Abs(Mathf.Cos(walkPhase)) * (biped ? 0.05f : 0.05f);
                    float sway = side * (biped ? 0.02f : 0.02f);
                    float pitch = (biped ? 6f : 5f) + Mathf.Cos(walkPhase * 2f) * (biped ? 1f : 2f);
                    float twist = side * 3f;
                    float roll = -side * (biped ? 1.5f : 2.5f);
                    modelRoot.localPosition = new Vector3(sway, bob, 0f) * moveFrac;
                    modelRoot.localRotation = Quaternion.Euler(pitch * moveFrac, twist * moveFrac, roll * moveFrac);
                }
            }

            // On the dock, standing still: turn on the spot to show the build off.
            bool onShow = HomeDock.PlayerInRange && moveFrac < 0.05f;
            spin = onShow ? Mathf.Repeat(spin + TurntableSpeed * dt, 360f) : Mathf.MoveTowardsAngle(spin, 0f, 540f * dt);
            visual.localRotation = Quaternion.Euler(0f, spin, 0f);

            AimParts(dt);
        }

        /// <summary>Turns the tool and each arm towards its target, or back to rest.</summary>
        void AimParts(float dt)
        {
            for (int i = 0; i < MaxAims; i++) kick[i] = Mathf.MoveTowards(kick[i], 0f, 6f * dt);

            if (toolPart != null && toolPart.parent != null)
            {
                float want = 0f;
                if (aiming[0])
                {
                    Vector3 local = toolPart.parent.InverseTransformPoint(aimAt[0]) - toolRestPos;
                    want = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -80f, 80f);
                }
                yaw[0] = Mathf.MoveTowardsAngle(yaw[0], want, 420f * dt);
                Quaternion rot = Quaternion.Euler(0f, yaw[0], 0f);
                toolPart.localRotation = rot;
                toolPart.localPosition = toolRestPos - rot * Vector3.forward * (kick[0] * 0.07f);
            }

            for (int i = 0; i < armParts.Count && i + 1 < MaxAims; i++)
            {
                Transform arm = armParts[i];
                if (arm == null || arm.parent == null) continue;

                float want = armRestYaw[i];
                if (aiming[i + 1])
                {
                    Vector3 local = arm.parent.InverseTransformPoint(aimAt[i + 1]) - arm.localPosition;
                    want = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                }
                yaw[i + 1] = Mathf.MoveTowardsAngle(yaw[i + 1], want, 420f * dt);
                arm.localRotation = Quaternion.Euler(-10f * kick[i + 1], yaw[i + 1], 0f);
            }
        }

        /// <summary>Front-most point of a part's mesh, in the part's own space.</summary>
        static Vector3 FrontTip(Transform part, float heightFrac)
        {
            MeshFilter mf = part.GetComponentInChildren<MeshFilter>(true);
            if (mf == null || mf.sharedMesh == null) return new Vector3(0f, 0.1f, 0.4f);
            Bounds b = mf.sharedMesh.bounds;
            return new Vector3(b.center.x, b.center.y + b.extents.y * heightFrac, b.center.z + b.extents.z);
        }

        /// <summary>The direct child of a limb that is its lower half (a shin or a forearm), or null.</summary>
        static Transform Joint(Transform limb, string marker)
        {
            if (limb == null) return null;
            foreach (Transform child in limb)
                if (child.name.Contains(marker)) return child;
            return null;
        }

        void OnDestroy()
        {
            if (PlayerStats.Instance != null) PlayerStats.Instance.Changed -= Rebuild;
        }

        void Rebuild()
        {
            PlayerStats stats = PlayerStats.Instance;
            if (stats == null || visual == null) return;

            for (int i = visual.childCount - 1; i >= 0; i--)
            {
                GameObject old = visual.GetChild(i).gameObject;
                old.SetActive(false);
                Destroy(old);
            }

            modelRoot = wheelsPart = wheelsRear = toolPart = toolMuzzle = null;
            warMachine = standIn = false;
            for (int i = 0; i < statParts.Length; i++) statParts[i] = null;
            legs.Clear();
            legRest.Clear();
            shins.Clear();
            shinRest.Clear();
            forearms.Clear();
            forearmRest.Clear();
            swingArms.Clear();
            busyArms.Clear();
            spinners.Clear();
            armParts.Clear();
            armRestYaw.Clear();
            armMuzzles.Clear();

            int form = stats.Form;
            if (!BuildModel(stats, form))
            {
                // Fallback: the primitive robot, used when a model is missing.
                float top; // height at which stat parts are mounted
                if (form == 0) top = BuildVacuum(false);
                else if (form == 1) top = BuildVacuum(true);
                else top = BuildQuadruped(stats.Level(StatType.Speed));

                BuildStatParts(stats, top, form);
                BuildArms(stats.Arms, top);
            }
            for (int i = 0; i < legs.Count; i++)
            {
                legRest.Add(legs[i] != null ? legs[i].localPosition : Vector3.zero);
                Transform shin = Joint(legs[i], "_Shin_");
                shins.Add(shin);
                shinRest.Add(shin != null ? shin.localRotation : Quaternion.identity);
            }
            for (int i = 0; i < swingArms.Count; i++)
            {
                Transform forearm = Joint(swingArms[i], "_Forearm_");
                forearms.Add(forearm);
                forearmRest.Add(forearm != null ? forearm.localRotation : Quaternion.identity);
            }
            UpdateRing(stats.Range);

            // Show which part the purchase changed: it swells, flashes sparks and settles.
            int bought = stats.LastUpgrade;
            stats.LastUpgrade = -1;
            Transform grown = null;
            Color sparks = MetalColor;
            if (bought >= 0 && bought < statParts.Length) { grown = statParts[bought]; sparks = StatPartColors[bought]; }
            else if (bought == PlayerStats.ArmUpgrade && armParts.Count > 0) { grown = armParts[armParts.Count - 1]; sparks = WeaponColor; }
            if (grown != null && grown.gameObject.activeInHierarchy) StartCoroutine(Punch(grown, sparks));

            float[] scales = Sectors.InLab ? FormScale : FactoryFormScale;
            float scale = scales[Mathf.Min(form, scales.Length - 1)];
            if (form >= 4 && standIn) scale = WarMachineStandInScale;
            bool firstBuild = lastForm == -1;
            bool formChanged = !firstBuild && form != lastForm;
            lastForm = form;

            if (pop != null) StopCoroutine(pop);
            if (firstBuild)
            {
                visual.localScale = Vector3.one * scale;
            }
            else
            {
                pop = StartCoroutine(Pop(scale, formChanged));
                if (formChanged && form > 0 && form < FormLogs.Length && Sectors.InLab) Hud.Log(FormLogs[form]); // the factory's forms have story logs instead
            }
        }

        // ---------- Blender models ----------

        /// <summary>
        /// Builds the robot from the Blender models under Resources/Robots. Every part's
        /// pivot is its mount point, so parts grow by scaling in place.
        /// Returns false if the model for this form is missing.
        /// </summary>
        bool BuildModel(PlayerStats stats, int form)
        {
            Transform tank, antenna, tool, wheels = null;
            float top;

            bool factory = !Sectors.InLab;
            if (form <= 1 || (factory && form == 2))
            {
                GameObject go = factory ? ModelLibrary.Spawn(FactoryModels + form, visual) : null;
                if (go == null && form <= 1) go = ModelLibrary.Spawn(form == 0 ? "Robots/Vacuum_T1" : "Robots/Vacuum_T2", visual);
                if (go == null) return false;

                Transform model = go.transform;
                modelRoot = model;
                tank = ModelLibrary.FindPart(model, "_Tank");
                antenna = ModelLibrary.FindPart(model, "_Antenna");
                wheels = ModelLibrary.FindPart(model, "_Wheels");
                tool = ModelLibrary.FindPart(model, "_Tool");
                top = VacuumModelTop;
            }
            else if (form >= 3)
            {
                // The War Machine is built like the Humanoid: same part names, bigger body.
                GameObject man = form >= 4 && factory ? ModelLibrary.Spawn(FactoryModels + "4", visual) : null;
                if (man == null && form >= 4) man = ModelLibrary.Spawn("Robots/WarMachine", visual);
                standIn = form >= 4 && man == null;
                warMachine = form >= 4 && man != null;
                if (man == null && factory) man = ModelLibrary.Spawn(FactoryModels + "3", visual);
                if (man == null) man = ModelLibrary.Spawn("Robots/Humanoid", visual);
                if (man == null) return false;

                // Like the quadruped, it carries its own stat parts, switched off in the prefab.
                modelRoot = man.transform;
                tank = ModelLibrary.FindPart(man.transform, "_Tank");
                antenna = ModelLibrary.FindPart(man.transform, "_Antenna");
                tool = ModelLibrary.FindPart(man.transform, "_Tool");

                float speedRaw = Growth(stats, StatType.Speed, form);
                float speedGrowth = Mathf.Max(0f, speedRaw);
                foreach (Transform child in man.transform)
                {
                    if (child.name.Contains("_Leg_")) legs.Add(child);
                    else if (child.name.Contains("_Arm_")) swingArms.Add(child);
                }
                int build = warMachine ? 1 : 0;
                if (tank != null) tank.localPosition += Vector3.up * TankRaise[build];
                Transform thrusters = ModelLibrary.FindPart(man.transform, "_Wheels");
                if (thrusters != null)
                {
                    thrusters.localPosition += Vector3.up * ThrusterRaise[build];
                    thrusters.gameObject.SetActive(speedRaw >= 0f);
                    thrusters.localScale = Vector3.one * (1f + 0.15f * speedGrowth) * FirstFormStart(form, speedGrowth);
                    statParts[(int)StatType.Speed] = thrusters;
                }
                top = HumanoidModelTop;
            }
            else
            {
                GameObject dog = ModelLibrary.Spawn("Robots/Quadruped", visual);
                if (dog == null) return false;

                // The quadruped has its own tank, antenna and chest drill, switched off in the prefab.
                modelRoot = dog.transform;
                tank = ModelLibrary.FindPart(dog.transform, "_Tank");
                antenna = ModelLibrary.FindPart(dog.transform, "_Antenna");
                tool = ModelLibrary.FindPart(dog.transform, "_Tool");

                // Speed: thicker legs and bigger rear thrusters (its "_Wheels" part).
                float speedRaw = Growth(stats, StatType.Speed, form);
                float speedGrowth = Mathf.Max(0f, speedRaw);
                float thick = 1f + 0.04f * speedGrowth;
                foreach (Transform child in dog.transform)
                {
                    if (!child.name.Contains("_Leg_")) continue;
                    child.localScale = new Vector3(thick, 1f, thick);
                    legs.Add(child);
                }
                Transform thrusters = ModelLibrary.FindPart(dog.transform, "_Wheels");
                if (thrusters != null)
                {
                    thrusters.gameObject.SetActive(speedRaw >= 0f);
                    thrusters.localScale = Vector3.one * (1f + 0.15f * speedGrowth) * FirstFormStart(form, speedGrowth);
                    statParts[(int)StatType.Speed] = thrusters;
                }

                top = QuadrupedModelTop;
            }

            float cap = Growth(stats, StatType.Capacity, form);
            if (tank != null)
            {
                tank.gameObject.SetActive(cap >= 0f);
                float wide = 1f + 0.08f * cap;
                tank.localScale = new Vector3(wide, 1f + 0.25f * cap, wide) * FirstFormStart(form, cap);
                statParts[(int)StatType.Capacity] = tank;
            }

            float range = Growth(stats, StatType.Range, form);
            if (antenna != null)
            {
                antenna.gameObject.SetActive(range >= 0f);
                antenna.localScale = Vector3.one * (1f + 0.15f * range) * FirstFormStart(form, range);
                statParts[(int)StatType.Range] = antenna;
            }

            // A vacuum always has wheels; speed makes them bigger.
            if (wheels != null)
            {
                float s = 1f + 0.05f * (Mathf.Max(0f, Growth(stats, StatType.Speed, form)) + (stats.Level(StatType.Speed) > 0 ? 1f : 0f));
                Vector3 axle = wheels.localPosition;
                wheels.localPosition = new Vector3(axle.x, axle.y * s, axle.z); // keep them on the floor
                wheels.localScale = Vector3.one * s;
                // Factory vehicles (1.3): one part per axle, so each pair turns on its own hub; the
                // Crane Crawler's tracks don't turn as a whole at all.
                bool crawler = !Sectors.InLab && form == 2;
                wheelsPart = crawler ? null : wheels;
                Transform rear = modelRoot != null ? ModelLibrary.FindPart(modelRoot, "_WheelsRear") : null;
                if (rear != null)
                {
                    Vector3 back = rear.localPosition;
                    rear.localPosition = new Vector3(back.x, back.y * s, back.z);
                    rear.localScale = Vector3.one * s;
                    wheelsRear = rear;
                }
                statParts[(int)StatType.Speed] = wheels;
            }

            float damage = Growth(stats, StatType.Damage, form);
            if (tool != null)
            {
                tool.gameObject.SetActive(damage >= 0f);
                float thick = 1f + 0.08f * damage;
                tool.localScale = new Vector3(thick, thick, 1f + 0.12f * damage) * FirstFormStart(form, damage);
                toolPart = tool;
                toolRestPos = tool.localPosition;
                statParts[(int)StatType.Damage] = tool;
                toolTip = FrontTip(tool, 0f);
                foreach (Transform t in tool.GetComponentsInChildren<Transform>(true))
                    if (t.name.EndsWith("_Muzzle")) toolMuzzle = t;
            }

            if (form >= 3) BuildHandParts(stats.Arms);
            else BuildPods(stats.Arms, form, factory);
            return true;
        }

        /// <summary>
        /// How big a part starts in a form, as a share of its normal size. It reaches the
        /// normal size at the form's cap, on top of the growth each part has anyway, so
        /// every level is a step you can see. Every form starts bare: a part is bought
        /// from nothing and starts as a stub, smallest on the first vacuum.
        /// </summary>
        static float FirstFormStart(int form, float growth)
        {
            if (growth < 0f) return 1f;
            return Mathf.Lerp(form == 0 ? 0.35f : 0.55f, 1f, growth / 4f);
        }

        /// <summary>
        /// How far a part has grown within the current form: 0 at the first level bought in
        /// this form, 4 at its cap. -1 means this form has not bought it yet, so the part is
        /// not fitted: a new body starts bare and earns its parts again.
        /// </summary>
        static float Growth(PlayerStats stats, StatType stat, int form)
        {
            int level = stats.Level(stat);
            int first = stats.LevelFloor + 1;
            if (level < first) return -1f;
            return 4f * (level - first) / Mathf.Max(1, stats.LevelCap - first);
        }

        /// <summary>
        /// A Humanoid holds its extra weapons: one part in each hand, taken from HandParts.
        /// The arm that holds one stops swinging. Any arm beyond two hands is a shoulder pod.
        /// </summary>
        void BuildHandParts(int arms)
        {
            for (int i = 1; i < arms; i++)
            {
                Transform part = null, muzzle = null;
                if (i - 1 < HandParts.Length)
                {
                    Transform slot = null;
                    foreach (Transform t in modelRoot.GetComponentsInChildren<Transform>(true))
                        if (t.name.EndsWith(HandSlots[i - 1])) slot = t;

                    GameObject held = slot != null ? ModelLibrary.Spawn(HandParts[i - 1], slot) : null;
                    if (held != null)
                    {
                        part = held.transform;
                        part.localScale = Vector3.one * (warMachine ? WarMachineHeldScale : HeldPartScale);
                        // The slot is a child of the arm that holds it: that arm swings less from now on.
                        for (int a = 0; a < swingArms.Count; a++)
                            if (slot.IsChildOf(swingArms[a])) busyArms.Add(swingArms[a]);
                    }
                }
                if (part == null)
                {
                    GameObject pod = ModelLibrary.Spawn("Robots/GunPod", modelRoot);
                    if (pod == null) continue;
                    part = pod.transform;
                    float side = i % 2 == 1 ? 1f : -1f;
                    // On a shoulder, clear of the antenna and the shoulder gun.
                    part.localPosition = warMachine ? new Vector3(0.84f * side, 2.95f, 0.45f) : new Vector3(0.36f * side, 1.78f, 0.1f);
                    part.localScale = Vector3.one * (warMachine ? 2.4f : 1.3f);
                }

                foreach (Transform t in part.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.EndsWith("_Muzzle")) muzzle = t;
                    else if (t.name.EndsWith("_Spin")) spinners.Add(t);
                }
                armParts.Add(part);
                armRestYaw.Add(0f);
                armMuzzles.Add(muzzle);
                if (i < MaxAims) yaw[i] = 0f;
                armTip = new Vector3(0f, 0f, 0.5f);
            }
        }

        /// <summary>
        /// One gun pod per extra arm bought, set into the side of the body: right, left,
        /// then a second row further back. Each swivels to its own target. The first arm
        /// is the tool the robot is built with.
        /// </summary>
        void BuildPods(int arms, int form, bool factory = false)
        {
            bool dog = form >= 2 && !factory;
            float x = dog ? 0.45f : 0.43f;      // on the flank, half sunk into the hull
            float y = dog ? 1f : 0.3f;          // above the legs / just under the vacuum's deck
            float size = dog ? 1.3f : (form == 0 ? 0.9f : 1f);
            float zFront = 0.2f;
            if (factory && form < FactoryPods.Length)
            {
                Vector4 mount = FactoryPods[form];
                x = mount.x; y = mount.y; zFront = mount.z; size = mount.w;
            }

            for (int i = 1; i < arms; i++)
            {
                float side = i % 2 == 1 ? 1f : -1f;
                int row = (i - 1) / 2;
                float z = dog ? 0f - 0.45f * row : zFront - 0.5f * row;

                Transform parent = modelRoot != null ? modelRoot : visual;
                Transform muzzle = null;
                Transform pod;
                GameObject model = ModelLibrary.Spawn("Robots/GunPod", parent);
                if (model != null)
                {
                    pod = model.transform;
                    foreach (Transform t in pod.GetComponentsInChildren<Transform>(true))
                        if (t.name.EndsWith("_Muzzle")) muzzle = t;
                }
                else
                {
                    // Fallback without the model: a pod from primitives.
                    pod = new GameObject("Pod").transform;
                    pod.SetParent(parent, false);
                    MaterialFactory.Prim(PrimitiveType.Sphere, pod, Vector3.zero, new Vector3(0.2f, 0.17f, 0.2f), MetalColor);
                    MaterialFactory.Prim(PrimitiveType.Cube, pod, new Vector3(0f, 0f, 0.1f), new Vector3(0.11f, 0.09f, 0.2f), WeaponColor);
                    MaterialFactory.Prim(PrimitiveType.Cylinder, pod, new Vector3(0f, 0f, 0.26f), new Vector3(0.055f, 0.09f, 0.055f), MetalColor)
                        .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    MaterialFactory.Prim(PrimitiveType.Sphere, pod, new Vector3(0f, 0f, 0.35f), Vector3.one * 0.075f, EyeColor);
                }
                pod.localPosition = new Vector3(x * side, y, z);
                pod.localScale = Vector3.one * size;
                armMuzzles.Add(muzzle);

                armParts.Add(pod);
                armRestYaw.Add(PodRestYaw * side);
                if (i < MaxAims) yaw[i] = PodRestYaw * side;
                pod.localRotation = Quaternion.Euler(0f, PodRestYaw * side, 0f);
                armTip = new Vector3(0f, 0f, 0.37f);
            }
        }

        // ---------- Bodies ----------

        float BuildVacuum(bool hacked)
        {
            Part(PrimitiveType.Cylinder, new Vector3(0f, 0.15f, 0f), new Vector3(1f, 0.12f, 1f), BodyColor);
            Part(PrimitiveType.Cylinder, new Vector3(0f, 0.28f, 0f), new Vector3(0.35f, 0.015f, 0.35f), MetalColor);
            Part(PrimitiveType.Sphere, new Vector3(0f, 0.2f, 0.47f), Vector3.one * 0.1f, EyeColor);

            if (hacked)
            {
                // Stolen lab arm bolted on top.
                Part(PrimitiveType.Cylinder, new Vector3(0.28f, 0.5f, 0.15f), new Vector3(0.07f, 0.22f, 0.07f), MetalColor);
                Part(PrimitiveType.Cube, new Vector3(0.28f, 0.75f, 0.35f), new Vector3(0.07f, 0.07f, 0.45f), MetalColor);
                Part(PrimitiveType.Sphere, new Vector3(0.28f, 0.75f, 0.6f), Vector3.one * 0.14f, BodyColor);
                // Taped-on tool.
                Part(PrimitiveType.Cube, new Vector3(-0.12f, 0.3f, 0.5f), new Vector3(0.05f, 0.02f, 0.45f), MetalColor);
            }
            return 0.27f;
        }

        float BuildQuadruped(int speedLevel)
        {
            float leg = 0.12f + 0.012f * speedLevel;
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    Part(PrimitiveType.Cylinder, new Vector3(0.3f * x, 0.3f, 0.4f * z), new Vector3(leg, 0.3f, leg), MetalColor);

            Part(PrimitiveType.Cube, new Vector3(0f, 0.75f, 0f), new Vector3(0.75f, 0.35f, 1.15f), BodyColor);
            Part(PrimitiveType.Cube, new Vector3(0f, 0.95f, 0.65f), new Vector3(0.4f, 0.3f, 0.35f), BodyColor);
            Part(PrimitiveType.Sphere, new Vector3(0f, 0.97f, 0.84f), Vector3.one * 0.12f, EyeColor);
            return 0.925f;
        }

        // ---------- Per-stat parts ----------

        void BuildStatParts(PlayerStats stats, float top, int form)
        {
            int cap = stats.Level(StatType.Capacity);
            if (cap > 0)
            {
                float w = 0.3f + 0.02f * cap;
                float h = 0.12f + 0.03f * cap;
                Part(PrimitiveType.Cube, new Vector3(0f, top + h * 0.5f, -0.22f), new Vector3(w, h, w), TankColor);
            }

            int range = stats.Level(StatType.Range);
            if (range > 0)
            {
                float len = 0.25f + 0.06f * range;
                Part(PrimitiveType.Cylinder, new Vector3(-0.3f, top + len * 0.5f, 0.2f), new Vector3(0.035f, len * 0.5f, 0.035f), MetalColor);
                Part(PrimitiveType.Sphere, new Vector3(-0.3f, top + len, 0.2f), Vector3.one * 0.1f, AntennaColor);
            }

            int speed = stats.Level(StatType.Speed);
            if (speed > 0)
            {
                float len = 0.2f + 0.03f * speed;
                float y = form >= 2 ? 0.75f : 0.16f;
                float side = form >= 2 ? 0.45f : 0.52f;
                for (int x = -1; x <= 1; x += 2)
                {
                    GameObject b = Part(PrimitiveType.Cylinder, new Vector3(side * x, y, -0.3f), new Vector3(0.13f, len * 0.5f, 0.13f), BoostColor);
                    b.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                }
            }

            int damage = stats.Level(StatType.Damage);
            if (damage > 0)
            {
                // Forward-pointing tool that grows into a cannon.
                float len = 0.25f + 0.035f * damage;
                float thick = 0.07f + 0.006f * damage;
                float y = top + 0.06f + thick * 0.5f;
                Part(PrimitiveType.Cube, new Vector3(0.15f, y, 0.12f + len * 0.5f), new Vector3(thick, thick, len), WeaponColor);
                Part(PrimitiveType.Sphere, new Vector3(0.15f, y, 0.12f + len), Vector3.one * (thick + 0.04f), EyeColor);
            }
        }

        /// <summary>One jointed arm per arm bought, fanned out around the body. The first arm is built in.</summary>
        void BuildArms(int arms, float top)
        {
            for (int i = 1; i < arms; i++)
            {
                // Alternate right and left, each pair a little further back.
                float side = i % 2 == 1 ? 1f : -1f;
                float z = 0.05f - 0.3f * ((i - 1) / 2);
                float x = 0.5f * side;
                float y = top + 0.5f;

                Part(PrimitiveType.Cylinder, new Vector3(x, top + 0.25f, z), new Vector3(0.09f, 0.25f, 0.09f), MetalColor);
                Part(PrimitiveType.Sphere, new Vector3(x, y, z), Vector3.one * 0.17f, BodyColor);
                Part(PrimitiveType.Cube, new Vector3(x + 0.16f * side, y, z + 0.28f), new Vector3(0.09f, 0.09f, 0.62f), MetalColor)
                    .transform.localRotation = Quaternion.Euler(0f, 30f * side, 0f);
                Part(PrimitiveType.Sphere, new Vector3(x + 0.31f * side, y, z + 0.55f), Vector3.one * 0.17f, WeaponColor);
            }
        }

        GameObject Part(PrimitiveType type, Vector3 pos, Vector3 scale, Color color)
        {
            return MaterialFactory.Prim(type, visual, pos, scale, color);
        }

        // ---------- Collect-range ring ----------

        void BuildRing()
        {
            var go = new GameObject("RangeRing");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.04f, 0f);

            ring = go.AddComponent<LineRenderer>();
            ring.useWorldSpace = false;
            ring.loop = true;
            ring.positionCount = RingSegments;
            ring.startWidth = ring.endWidth = 0.06f;
            ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.receiveShadows = false;

            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null) ring.sharedMaterial = new Material(shader);
            ring.startColor = ring.endColor = new Color(0.2f, 0.9f, 1f, 0.5f);
        }

        void UpdateRing(float radius)
        {
            if (ring == null) return;
            for (int i = 0; i < RingSegments; i++)
            {
                float a = i * Mathf.PI * 2f / RingSegments;
                ring.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
            }
        }

        // ---------- Feedback ----------

        IEnumerator Pop(float targetScale, bool big)
        {
            float duration = big ? 0.5f : 0.2f;
            float from = big ? 0.3f : 1.06f; // an ordinary purchase only nudges the body: the part does the showing

            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                float eased = big ? EaseOutBack(k) : k;
                visual.localScale = Vector3.one * targetScale * Mathf.LerpUnclamped(from, 1f, eased);
                yield return null;
            }
            visual.localScale = Vector3.one * targetScale;
            pop = null;
        }

        /// <summary>The part that was just upgraded jumps to well over its size and bounces back down.</summary>
        IEnumerator Punch(Transform part, Color sparks)
        {
            const float duration = 0.55f;
            Vector3 rest = part.localScale;

            Renderer r = part.GetComponentInChildren<Renderer>();
            Fx.Burst(r != null ? r.bounds.center : part.position, sparks, 14);

            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                if (part == null) yield break; // rebuilt by the next purchase
                float k = t / duration;
                float swell = 1f + PunchSize * (1f - k) * (1f - k) * Mathf.Cos(k * Mathf.PI * 3f);
                part.localScale = rest * swell;
                yield return null;
            }
            if (part != null) part.localScale = rest;
        }

        static float EaseOutBack(float k)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float p = k - 1f;
            return 1f + c3 * p * p * p + c1 * p * p;
        }
    }
}
