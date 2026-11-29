using System.Collections;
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
    /// Replace the Build* methods with real models later; the rest can stay.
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

        static readonly float[] FormScale = { 1f, 1.1f, 1.25f };
        static readonly string[] FormLogs =
        {
            "",
            "Arm acquired. Doors are no longer a problem.",
            "Objective updated: acquire legs. Done."
        };

        const int RingSegments = 48;
        const float VacuumModelTop = 0.27f;
        const float QuadrupedModelTop = 0.93f;

        Transform visual;
        LineRenderer ring;
        int lastForm = -1;
        Coroutine pop;

        void Start()
        {
            visual = new GameObject("Visual").transform;
            visual.SetParent(transform, false);
            BuildRing();

            if (PlayerStats.Instance != null) PlayerStats.Instance.Changed += Rebuild;
            Rebuild();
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
            UpdateRing(stats.Range);

            float scale = FormScale[Mathf.Min(form, FormScale.Length - 1)];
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
                if (formChanged && form > 0 && form < FormLogs.Length) Hud.Log(FormLogs[form]);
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
            float top, armX;

            if (form <= 1)
            {
                GameObject go = ModelLibrary.Spawn(form == 0 ? "Robots/Vacuum_T1" : "Robots/Vacuum_T2", visual);
                if (go == null) return false;

                Transform model = go.transform;
                tank = ModelLibrary.FindPart(model, "_Tank");
                antenna = ModelLibrary.FindPart(model, "_Antenna");
                wheels = ModelLibrary.FindPart(model, "_Wheels");
                tool = ModelLibrary.FindPart(model, "_Tool");
                top = VacuumModelTop;
                armX = 0.36f;
            }
            else
            {
                GameObject dog = ModelLibrary.Spawn("Robots/Quadruped", visual);
                if (dog == null) return false;

                // The quadruped carries the hacked vacuum's tank, antenna and tool on its back.
                Transform donor = null;
                GameObject donorGo = ModelLibrary.Spawn("Robots/Vacuum_T2", visual);
                if (donorGo != null) donor = donorGo.transform;
                tank = Remount(donor, "_Tank", dog.transform, new Vector3(0f, QuadrupedModelTop, -0.26f));
                antenna = Remount(donor, "_Antenna", dog.transform, new Vector3(-0.14f, QuadrupedModelTop, 0.02f));
                tool = Remount(donor, "_Tool", dog.transform, new Vector3(0.13f, QuadrupedModelTop, 0.14f));
                if (donorGo != null)
                {
                    donorGo.SetActive(false);
                    Destroy(donorGo);
                }

                // Speed thickens the legs.
                float thick = 1f + 0.04f * Growth(stats, StatType.Speed, form);
                foreach (Transform child in dog.transform)
                    if (child.name.Contains("_Leg_")) child.localScale = new Vector3(thick, 1f, thick);

                top = QuadrupedModelTop;
                armX = 0.26f;
            }

            float cap = Growth(stats, StatType.Capacity, form);
            if (tank != null)
            {
                tank.gameObject.SetActive(cap >= 0f);
                float wide = 1f + 0.06f * cap;
                tank.localScale = new Vector3(wide, 1f + 0.2f * cap, wide);
            }

            float range = Growth(stats, StatType.Range, form);
            if (antenna != null)
            {
                antenna.gameObject.SetActive(range >= 0f);
                antenna.localScale = Vector3.one * (1f + 0.12f * range);
            }

            // A vacuum always has wheels; speed makes them bigger.
            if (wheels != null)
            {
                float s = 1f + 0.05f * (Mathf.Max(0f, Growth(stats, StatType.Speed, form)) + (stats.Level(StatType.Speed) > 0 ? 1f : 0f));
                Vector3 axle = wheels.localPosition;
                wheels.localPosition = new Vector3(axle.x, axle.y * s, axle.z); // keep them on the floor
                wheels.localScale = Vector3.one * s;
            }

            float damage = Growth(stats, StatType.Damage, form);
            if (tool != null)
            {
                tool.gameObject.SetActive(damage >= 0f);
                float thick = 1f + 0.08f * damage;
                tool.localScale = new Vector3(thick, thick, 1f + 0.12f * damage);
            }

            BuildArmModels(stats.Arms, top, armX);
            return true;
        }

        /// <summary>
        /// How far a part has grown within the current form: 0 at the level the form starts
        /// with, 4 at its cap. -1 means the first form has not bought it yet.
        /// </summary>
        static float Growth(PlayerStats stats, StatType stat, int form)
        {
            int level = stats.Level(stat);
            int floor = form == 0 ? 1 : stats.LevelFloor;
            if (level < floor) return -1f;
            return 4f * (level - floor) / Mathf.Max(1, stats.LevelCap - floor);
        }

        static Transform Remount(Transform donor, string suffix, Transform onto, Vector3 localPos)
        {
            if (donor == null) return null;
            Transform part = ModelLibrary.FindPart(donor, suffix);
            if (part == null) return null;
            part.SetParent(onto, false);
            part.localPosition = localPos;
            return part;
        }

        /// <summary>One lab arm per extra arm bought, alternating sides. The first arm is built in.</summary>
        void BuildArmModels(int arms, float top, float armX)
        {
            for (int i = 1; i < arms; i++)
            {
                float side = i % 2 == 1 ? 1f : -1f;
                float z = 0.05f - 0.3f * ((i - 1) / 2);
                GameObject arm = ModelLibrary.Spawn("Robots/RobotArm", visual);
                if (arm == null)
                {
                    BuildArms(arms, top);
                    return;
                }
                arm.transform.localPosition = new Vector3(armX * side, top, z);
                arm.transform.localRotation = Quaternion.Euler(0f, 30f * side, 0f);
                arm.transform.localScale = Vector3.one * 0.85f;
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
            float from = big ? 0.3f : 1.25f;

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

        static float EaseOutBack(float k)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float p = k - 1f;
            return 1f + c3 * p * p * p + c1 * p * p;
        }
    }
}
