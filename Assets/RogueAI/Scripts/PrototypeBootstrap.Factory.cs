using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// The factory's map dressing (1.3, sector 2). The floor plan is Territory's factory tables;
    /// this puts the trucks, belts, booths, presses and racks in it. Props face +Z, as in the lab.
    /// </summary>
    public partial class PrototypeBootstrap
    {
        /// <summary>Notches the factory dressing takes on the loading bar, one per room.</summary>
        const int FactorySteps = 6;

        /// <summary>The sealed way on to the military base: the middle of the Assembly Floor's north wall.</summary>
        static readonly Vector3 FactoryExitAt = new Vector3(20f, 0f, 63.6f);

        static readonly Color PaintRed = new Color(0.82f, 0.2f, 0.18f);
        static readonly Color PaintBlue = new Color(0.2f, 0.42f, 0.85f);
        static readonly Color PaintYellow = new Color(0.95f, 0.78f, 0.15f);
        static readonly Color OilColor = new Color(0.22f, 0.21f, 0.2f);
        static readonly Color LaneColor = new Color(0.9f, 0.9f, 0.86f);

        IEnumerator DressFactory(Transform root, float steps, int step)
        {
            DressLoadingBay(root);
            loading.Progress = ++step / steps; yield return null;
            DressConveyorLine(root);
            loading.Progress = ++step / steps; yield return null;
            DressPaintShop(root);
            loading.Progress = ++step / steps; yield return null;
            DressPressHall(root);
            loading.Progress = ++step / steps; yield return null;
            DressAssemblyFloor(root);
            loading.Progress = ++step / steps; yield return null;
            DressFrenzyRoom(root);
            loading.Progress = ++step / steps; yield return null;
        }

        /// <summary>The start: the dock's bay, a box truck backed up to the south wall, pallets and crates, hazard lines.</summary>
        void DressLoadingBay(Transform root)
        {
            Frame(root, 0f, 0f, 14f, 12f, 0.15f, DockColor * 0.8f);                // the dock's bay
            Paint(root, -7.5f, 7.8f, 5.4f, 1.8f, MatColor);                         // under the dock office terminals
            Paint(root, 7.5f, 7.8f, 5.4f, 1.8f, MatColor);

            // The truck bay: hazard lines either side and chevrons where it reverses in.
            Paint(root, -8f, -5.2f, 4f, 7.2f, OilColor * 1.6f);
            Paint(root, -10.2f, -5.2f, 0.2f, 7.4f, HazardColor);
            Paint(root, -5.8f, -5.2f, 0.2f, 7.4f, HazardColor);
            for (int i = 0; i < 4; i++) Paint(root, -8f, -1.2f - i * 0.5f, 3.6f, 0.18f, i % 2 == 0 ? HazardColor : WallCapColor);
            Solid(root, "DeliveryTruck", -8f, -5.8f, 0f, 2.6f, 6f, 3.2f);

            // The other bay is empty: pallets waiting to go out.
            Frame(root, 8f, -5.5f, 5f, 6.4f, 0.18f, HazardColor);
            for (int i = 0; i < 3; i++) Solid(root, "Pallet", 6.6f + 1.4f * i, -7.6f, 0f, 1.2f, 1f, 0.9f);
            Solid(root, "SheetStack", 7.2f, -4.6f, 0f, 1.6f, 1.2f, 0.7f);
            Stack(root, 9.6f, -4.4f, 2f, true);
            Stack(root, 11f, -8f, 1.6f, false);

            // Along the walls: crates, a barrier by the office door, the usual bins.
            Stack(root, -11f, 2.5f, 2f, true);
            Stack(root, -11f, 4f, 1.6f, false);
            Solid(root, "Barrier", -3.2f, 8.4f, 0f, 2f, 0.3f, 0.9f);
            Solid(root, "Barrier", 3.2f, 8.4f, 0f, 2f, 0.3f, 0.9f);
            Solid(root, "ToolTrolley", 10.6f, 3.6f, 90f, 0.8f, 0.5f, 0.9f);
            Prop(root, "WasteBin", new Vector3(11.2f, 0f, 6.6f), 0f);
            Prop(root, "FloorArrow", new Vector3(0f, 0f, 6.8f), 0f, 1.4f);
            foreach (float x in new[] { -11.2f, 11.2f }) Prop(root, "FloorLamp", new Vector3(x, 0f, 8.3f), x < 0f ? 90f : 270f);
        }

        /// <summary>Two runs of belt down the long room, sorting arms beside them, crates riding them.</summary>
        void DressConveyorLine(Transform root)
        {
            const float beltZ = 13f;
            // A walkway line each side of the belts.
            Paint(root, -7f, 11.4f, 37.4f, 0.12f, HazardColor);
            Paint(root, -7f, 14.6f, 37.4f, 0.12f, HazardColor);

            // Belt runs: west of the Paint Shop door and east of the dock door, gaps to walk through.
            var belts = new List<Vector3>();
            for (int i = 0; i < 6; i++) belts.Add(new Vector3(-24f + 2f * i, 0f, beltZ));
            for (int i = 0; i < 3; i++) belts.Add(new Vector3(4f + 2f * i, 0f, beltZ));
            foreach (Vector3 b in belts) Prop(root, "ConveyorBelt", b, 0f);
            Solid(root, "ConveyorBelt collider", -19f, beltZ, 0f, 12f, 1.2f, 0.95f, false);
            Solid(root, "ConveyorBelt collider", 6f, beltZ, 0f, 6f, 1.2f, 0.95f, false);
            FactoryMotion.Belt(-25f, -13f, beltZ, 4);
            FactoryMotion.Belt(3f, 9f, beltZ, 2);

            // Sorting arms on the south side of the long run; they sweep (see FactoryMotion).
            FactoryMotion.Arm(new Vector3(-21f, 0f, 11.2f), 0f);
            FactoryMotion.Arm(new Vector3(-16f, 0f, 11.2f), 0f);
            Solid(root, "Arm collider", -21f, 11.2f, 0f, 1.2f, 1.2f, 1.8f, false);
            Solid(root, "Arm collider", -16f, 11.2f, 0f, 1.2f, 1.2f, 1.8f, false);

            // The break wall: a notice board, a water cooler, bins. Vending machines stand here too (Territory).
            Solid(root, "NoticeBoard", -14.5f, 17.7f, 180f, 1.4f, 0.2f, 1.4f);
            Solid(root, "WaterCooler", -19.6f, 17.5f, 180f, 0.4f, 0.4f, 1.1f);
            Solid(root, "PartsBin", 1.5f, 17.4f, 0f, 0.6f, 0.6f, 0.6f);
            Solid(root, "PartsBin", 2.4f, 17.4f, 0f, 0.6f, 0.6f, 0.6f);
            Prop(root, "WasteBin", new Vector3(-6.8f, 0f, 17.3f), 0f);
            Prop(root, "WasteBin", new Vector3(11.2f, 0f, 10.8f), 0f);
        }

        /// <summary>Paint stores in rows, three spray booths, drums and stains on the floor.</summary>
        void DressPaintShop(Transform root)
        {
            foreach (float z in new[] { 24f, 29f, 34f })
                Paint(root, -26.5f, z, 12f, 2.4f, new Color(0.42f, 0.46f, 0.55f));  // a tray under each store row

            // Spray booths: two on the east wall, one on the north wall clear of the Frenzy Room door.
            Solid(root, "SprayBooth", -3.75f, 22.5f, 270f, 3.1f, 3.1f, 2.8f, false);
            Solid(root, "SprayBooth", -3.75f, 27.5f, 270f, 3.1f, 3.1f, 2.8f, false);
            Solid(root, "SprayBooth", -19f, 36.25f, 180f, 3.1f, 3.1f, 2.8f, false);
            BoothWalls(root, -3.75f, 22.5f, 270f);
            BoothWalls(root, -3.75f, 27.5f, 270f);
            BoothWalls(root, -19f, 36.25f, 180f);

            // Overspray in front of each booth, and stains where drums have leaked.
            Paint(root, -6.6f, 22.5f, 2.2f, 2.6f, PaintRed * 0.9f);
            Paint(root, -6.6f, 27.5f, 2.2f, 2.6f, PaintBlue * 0.9f);
            Paint(root, -19f, 33.4f, 2.6f, 2.2f, PaintYellow * 0.9f);
            Paint(root, -15.5f, 23.5f, 1.4f, 1f, PaintRed);
            Paint(root, -12f, 30.2f, 1f, 1.6f, PaintBlue);
            Paint(root, -9.5f, 21.4f, 1.8f, 0.9f, PaintYellow);
            Paint(root, -27f, 20.4f, 1.2f, 0.8f, OilColor);

            // Paint drums in clusters, a hazard frame round the mixing corner.
            Frame(root, -31.4f, 36f, 4.4f, 3.2f, 0.15f, HazardColor);
            foreach (Vector2 d in new[] { new Vector2(-33f, 37f), new Vector2(-32.2f, 37f), new Vector2(-31.4f, 37f), new Vector2(-33f, 36.2f), new Vector2(-32.2f, 36.2f) })
                Solid(root, "Barrel", d.x, d.y, 0f, 0.6f, 0.6f, 0.9f);
            foreach (float x in new[] { -15f, -14.2f }) Solid(root, "Barrel", x, 19.7f, 0f, 0.6f, 0.6f, 0.9f);
            Solid(root, "ShelfUnit", -27f, 19.6f, 0f, 2.4f, 0.7f, 1.6f);
            Solid(root, "ToolCabinet", -33.4f, 30f, 90f, 1f, 0.5f, 1.6f);
            Prop(root, "WetFloorSign", new Vector3(-12.5f, 0f, 29f), 25f);
            foreach (float z in new[] { 21f, 32f }) Solid(root, "FloorLamp", -33.4f, z, 90f, 0.45f, 0.4f, 1.6f);
        }

        /// <summary>A booth is open at the front: only its back and side walls block.</summary>
        static void BoothWalls(Transform root, float x, float z, float yaw)
        {
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            var pieces = new[]
            {
                (new Vector3(0f, 0f, -1.45f), new Vector3(3.1f, 2.6f, 0.2f)),  // back (+Y in Blender is -Z in the game)
                (new Vector3(-1.45f, 0f, 0f), new Vector3(0.2f, 2.6f, 3.1f)),
                (new Vector3(1.45f, 0f, 0f), new Vector3(0.2f, 2.6f, 3.1f))
            };
            foreach (var (offset, size) in pieces)
            {
                var wall = new GameObject("SprayBooth wall");
                wall.transform.SetParent(root, false);
                wall.transform.localPosition = new Vector3(x, 1.3f, z) + turn * offset;
                wall.transform.localRotation = turn;
                wall.AddComponent<BoxCollider>().size = size;
            }
        }

        /// <summary>Presses down the middle with sheet stacks beside them, rigs in bays on the walls.</summary>
        void DressPressHall(Transform root)
        {
            // Bays round the rigs, as in the lab's hangar.
            foreach (Territory.Placement place in Territory.Placements)
            {
                if (place.def != "Prototype Rig") continue;
                Frame(root, place.position.x, place.position.z, 5f, 5f, 0.2f, HazardColor);
                Prop(root, "TestFrame", place.position, place.yaw);
            }

            // The press line: three presses on soot pads, each with its stack of sheet.
            foreach (float z in new[] { -4f, 6f, 16f })
            {
                Paint(root, 27f, z, 4.2f, 3.4f, SootColor);
                Frame(root, 27f, z, 4.6f, 3.8f, 0.18f, HazardColor);
                Solid(root, "HydraulicPress", 27f, z, 0f, 2.9f, 2.1f, 4.2f);
                FactoryMotion.Press(new Vector3(27f, 0f, z), z * 0.37f);
                Solid(root, "SheetStack", 23.2f, z + 0.8f, 90f, 1.6f, 1.2f, 0.7f);
                Solid(root, "SheetStack", 30.8f, z - 0.8f, 90f, 1.6f, 1.2f, 0.7f);
            }

            // The roadway from the Conveyor Line door to the Assembly Floor gate.
            Paint(root, 20.5f, 9f, 0.25f, 38f, HazardColor);
            Paint(root, 33.5f, 9f, 0.25f, 38f, HazardColor);
            for (float z = -9f; z <= 27f; z += 5f) Paint(root, 27f, z + 2.5f, 0.25f, 1.6f, LaneColor);
            Solid(root, "Barrier", 24.4f, 27.5f, 90f, 2f, 0.3f, 0.9f);
            Solid(root, "Barrier", 29.6f, 27.5f, 90f, 2f, 0.3f, 0.9f);
            Stack(root, 14.2f, 27f, 2.2f, true);
            Stack(root, 15.6f, 28.6f, 1.6f, false);
            Solid(root, "BatteryCart", 31f, -11f, 0f, 1.4f, 0.9f, 1f);
            foreach (float z in new[] { -10f, 2f, 18f }) Solid(root, "FloorLamp", 13.5f, z, 90f, 0.45f, 0.4f, 1.6f);
            foreach (float z in new[] { 9.5f, 23.5f }) Solid(root, "FloorLamp", 40.5f, z, 270f, 0.45f, 0.4f, 1.6f);
        }

        /// <summary>The biggest room: half-built robots on racks, a feed belt, smelters on the walls, the sealed exit.</summary>
        void DressAssemblyFloor(Transform root)
        {
            // Smelter pads, as in the lab's Foundry.
            foreach (Balance.Place place in Balance.Places)
            {
                if (place.def != "Smelter") continue;
                Paint(root, place.x, place.z, 3.4f, 3.4f, SootColor);
                Frame(root, place.x, place.z, 3.8f, 3.8f, 0.18f, HazardColor);
            }

            // Rack rows west and east of the lane from the gate to the exit.
            foreach (float z in new[] { 39.5f, 46.5f, 53.5f })
            {
                foreach (float x in new[] { 6f, 9f, 12f })
                {
                    Solid(root, "RobotRack", x, z, 0f, 2.2f, 1.1f, 2.4f);
                }
                foreach (float x in new[] { 32f, 35f })
                {
                    Solid(root, "RobotRack", x, z, 180f, 2.2f, 1.1f, 2.4f);
                }
                Paint(root, 9f, z - 1.3f, 9.4f, 0.15f, HazardColor);
                Paint(root, 33.5f, z + 1.3f, 6.4f, 0.15f, HazardColor);
            }

            // The lane: from the gate (x 27) up and across to the exit (x 20).
            Paint(root, 24.8f, 38f, 0.25f, 13f, HazardColor);
            Paint(root, 29.2f, 38f, 0.25f, 13f, HazardColor);
            Paint(root, 22f, 51f, 9.6f, 0.25f, LaneColor);
            Paint(root, 17.8f, 54.5f, 0.25f, 7f, HazardColor);
            Paint(root, 22.2f, 54.5f, 0.25f, 7f, HazardColor);
            Frame(root, 20f, 60.5f, 9f, 5f, 0.3f, MoltenColor);                     // in front of the exit

            // The feed belt bringing parts in along the north wall, west of the exit.
            for (int i = 0; i < 4; i++) Prop(root, "ConveyorBelt", new Vector3(3f + 2f * i, 0f, 59f), 0f);
            Solid(root, "ConveyorBelt collider", 6f, 59f, 0f, 8f, 1.2f, 0.95f, false);
            FactoryMotion.Belt(2f, 10f, 59f, 3);
            FactoryMotion.Arm(new Vector3(4f, 0f, 60.8f), 180f);
            Solid(root, "Arm collider", 4f, 60.8f, 0f, 1.2f, 1.2f, 1.8f, false);

            for (int i = 0; i < 3; i++) Solid(root, "SheetStack", 26f + 1.8f * i, 58.5f, 0f, 1.6f, 1.2f, 0.7f);
            Solid(root, "CoolantTank", 0.4f, 62.6f, 90f, 1.4f, 1.4f, 1.7f);
            foreach (float x in new[] { 34.6f, 35.4f }) Solid(root, "Barrel", x, 63.3f, 0f, 0.6f, 0.6f, 0.9f);
            BuildExit(root);
            foreach (float z in new[] { 36f, 58f }) Solid(root, "FloorLamp", -0.5f, z, 90f, 0.45f, 0.4f, 1.6f);
            foreach (float z in new[] { 35f, 57f }) Solid(root, "FloorLamp", 40.5f, z, 270f, 0.45f, 0.4f, 1.6f);
        }

        /// <summary>Like Solid, but with a box of the given footprint only (the model, if any, was put down already).</summary>
        static void Solid(Transform root, string name, float x, float z, float yaw, float width, float depth, float height, bool withModel)
        {
            if (withModel) { Solid(root, name, x, z, yaw, width, depth, height); return; }
            if (!name.EndsWith("collider")) Prop(root, name, new Vector3(x, 0f, z), yaw);
            else
            {
                bool turned = Mathf.Abs(Mathf.DeltaAngle(yaw, 90f)) < 1f || Mathf.Abs(Mathf.DeltaAngle(yaw, 270f)) < 1f;
                var solid = new GameObject(name);
                solid.transform.SetParent(root, false);
                solid.transform.localPosition = new Vector3(x, height * 0.5f, z);
                solid.AddComponent<BoxCollider>().size = turned ? new Vector3(depth, height, width) : new Vector3(width, height, depth);
            }
        }
    }

    /// <summary>
    /// What moves in the factory (1.3): press rams, crates riding the belts, sorting arms. Looks
    /// only: nothing here collides or changes play. Kept out of the building merge.
    /// </summary>
    public class FactoryMotion : MonoBehaviour
    {
        class PressPart { public Transform ram; public float phase; }
        class BeltPart { public float from, to, z; public List<Transform> crates = new List<Transform>(); }
        class ArmPart { public Transform arm; public float rest, phase; }

        static readonly List<(Vector3, float)> armSpots = new List<(Vector3, float)>();
        static readonly List<(Vector3, float)> pressSpots = new List<(Vector3, float)>();
        static readonly List<(float, float, float, int)> beltSpots = new List<(float, float, float, int)>();

        readonly List<PressPart> presses = new List<PressPart>();
        readonly List<BeltPart> belts = new List<BeltPart>();
        readonly List<ArmPart> arms = new List<ArmPart>();

        const float RamTop = 2.2f, RamBottom = 0.62f;   // the ram's foot, high and pressing, in metres
        const float PressCycle = 3.2f;
        const float BeltSpeed = 0.9f;
        const float BeltTop = 0.82f;

        public static void Press(Vector3 at, float phase) => pressSpots.Add((at, phase));
        public static void Belt(float fromX, float toX, float z, int crates) => beltSpots.Add((fromX, toX, z, crates));
        public static void Arm(Vector3 at, float yaw) => armSpots.Add((at, yaw));

        /// <summary>Builds the moving parts listed while the map was dressed.</summary>
        public static void Begin()
        {
            var go = new GameObject("Factory motion");
            FactoryMotion m = go.AddComponent<FactoryMotion>();
            foreach (var (at, phase) in pressSpots)
            {
                GameObject ram = ModelLibrary.Spawn("Models/Props/PressRam", go.transform);
                if (ram == null) continue;
                ram.transform.localPosition = at + Vector3.up * RamTop;
                m.presses.Add(new PressPart { ram = ram.transform, phase = phase });
            }
            foreach (var (from, to, z, count) in beltSpots)
            {
                var belt = new BeltPart { from = from, to = to, z = z };
                for (int i = 0; i < count; i++)
                {
                    GameObject crate = ModelLibrary.Spawn("Models/Props/SmallCrate", go.transform);
                    if (crate == null) continue;
                    crate.transform.localScale = Vector3.one * 0.9f;
                    crate.transform.localPosition = new Vector3(Mathf.Lerp(from, to, (i + 0.5f) / count), BeltTop, z);
                    crate.transform.localRotation = Quaternion.Euler(0f, i * 23f, 0f);
                    belt.crates.Add(crate.transform);
                }
                m.belts.Add(belt);
            }
            foreach (var (at, yaw) in armSpots)
            {
                GameObject arm = ModelLibrary.Spawn("Models/Props/AssemblyArm", go.transform);
                if (arm == null) continue;
                arm.transform.localPosition = at + Vector3.up * 0.007f;
                arm.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                m.arms.Add(new ArmPart { arm = arm.transform, rest = yaw, phase = at.x * 0.5f });
            }
            pressSpots.Clear();
            beltSpots.Clear();
            armSpots.Clear();
        }

        void Update()
        {
            float t = Time.time;
            foreach (PressPart p in presses)
            {
                // Rise slowly, drop fast, hold a moment on the sheet.
                float c = Mathf.Repeat(t / PressCycle + p.phase, 1f);
                float h = c < 0.7f ? Mathf.SmoothStep(0f, 1f, c / 0.7f) : c < 0.8f ? 1f - (c - 0.7f) / 0.1f : 0f;
                Vector3 pos = p.ram.localPosition;
                pos.y = Mathf.Lerp(RamBottom, RamTop, h);
                p.ram.localPosition = pos;
            }
            float dt = Time.deltaTime;
            foreach (BeltPart b in belts)
            {
                float span = b.to - b.from;
                foreach (Transform crate in b.crates)
                {
                    Vector3 pos = crate.localPosition;
                    pos.x += BeltSpeed * dt;
                    if (pos.x > b.to) pos.x -= span;
                    crate.localPosition = pos;
                }
            }
            foreach (ArmPart a in arms)
                a.arm.localRotation = Quaternion.Euler(0f, a.rest + 55f * Mathf.Sin(t * 0.9f + a.phase), 0f);
        }
    }
}
