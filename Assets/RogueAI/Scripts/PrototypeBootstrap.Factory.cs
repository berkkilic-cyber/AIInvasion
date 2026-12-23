using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// The factory's map (1.3, sector 2): its own floors, brick and steel walls, warm light, and the
    /// trucks, belts, booths, presses and racks in each hall. The floor plan is Territory's factory
    /// tables. Props face +Z, as in the lab.
    /// </summary>
    public partial class PrototypeBootstrap
    {
        /// <summary>Notches the factory dressing takes on the loading bar, one per room.</summary>
        const int FactorySteps = 6;

        /// <summary>The sealed way on to the military base: the middle of the Assembly Floor's north wall.</summary>
        static readonly Vector3 FactoryExitAt = new Vector3(32f, 0f, 45.6f);

        /// <summary>Outside the factory's walls: dark asphalt rather than the lab's blue-black.</summary>
        static readonly Color FactorySlabColor = new Color(0.12f, 0.115f, 0.11f);

        static readonly Color PaintRed = new Color(0.82f, 0.2f, 0.18f);
        static readonly Color PaintBlue = new Color(0.2f, 0.42f, 0.85f);
        static readonly Color PaintYellow = new Color(0.95f, 0.78f, 0.15f);
        static readonly Color OilColor = new Color(0.22f, 0.21f, 0.2f);
        static readonly Color LaneColor = new Color(0.9f, 0.9f, 0.86f);
        static readonly Color WalkwayGreen = new Color(0.25f, 0.52f, 0.33f);
        static readonly Color BayGrey = new Color(0.33f, 0.32f, 0.3f);

        // ---------- The look: floors, walls, light ----------

        static readonly Dictionary<int, Texture2D> factoryFloors = new Dictionary<int, Texture2D>();

        /// <summary>
        /// The factory's floor textures, one tile each, made once: 1 concrete slabs with saw-cut
        /// joints and wear, 2 steel tread plate, 3 sealed epoxy with a seam. The room colour tints them.
        /// </summary>
        static Texture2D FactoryFloorTexture(int finish)
        {
            if (factoryFloors.TryGetValue(finish, out Texture2D cached) && cached != null) return cached;
            int size = finish == 2 ? 128 : 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8, name = "FactoryFloor" + finish
            };
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size, v = (float)y / size;
                    int edge = Mathf.Min(Mathf.Min(x, y), Mathf.Min(size - 1 - x, size - 1 - y));
                    float value;
                    if (finish == 2)
                    {
                        // Tread plate: raised diamonds in alternating directions on a 4 x 4 grid.
                        float gx = u * 4f, gy = v * 4f;
                        int cx = Mathf.FloorToInt(gx), cy = Mathf.FloorToInt(gy);
                        float fx = gx - cx - 0.5f, fy = gy - cy - 0.5f;
                        bool turn = ((cx + cy) & 1) == 0;
                        float a = turn ? fx + fy : fx - fy, b = turn ? fx - fy : fx + fy;
                        bool bar = Mathf.Abs(a) < 0.11f && Mathf.Abs(b) < 0.42f;
                        value = bar ? 1f : 0.8f;
                        if (bar && (turn ? a : -a) > 0.05f) value = 0.88f;          // the bar's shaded side
                        value += (Noise(u, v, 12) - 0.5f) * 0.06f;
                        if (edge < 1) value = 0.6f;
                    }
                    else
                    {
                        float n = Noise(u, v, 6) * 0.5f + Noise(u, v, 17, 101) * 0.3f + Noise(u, v, 53, 211) * 0.2f;
                        float grain = Hash(x, y) - 0.5f;
                        if (finish == 1)
                        {
                            value = 0.86f + (n - 0.5f) * 0.16f + grain * 0.05f;
                            float stain = Noise(u, v, 3, 307);
                            if (stain > 0.68f) value -= (stain - 0.68f) * 0.6f;      // oil and tyre wear
                            if (edge < 2) value = 0.55f; else if (edge < 3) value = 0.75f; // the saw cut
                        }
                        else
                        {
                            value = 0.93f + (n - 0.5f) * 0.06f + grain * 0.015f;
                            if (edge < 1) value = 0.7f;
                        }
                    }
                    px[y * size + x] = new Color(value, value, value, 1f);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            factoryFloors[finish] = tex;
            return tex;
        }

        static float Hash(int x, int y)
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            return (h & 0xffff) / 65535f;
        }

        /// <summary>Smooth value noise over the tile, with the given number of cells across, that wraps so the tile repeats without seams.</summary>
        static float Noise(float u, float v, int cells, int seed = 0)
        {
            float x = u * cells, y = v * cells;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            int xa = ((x0 % cells) + cells) % cells, xb = (xa + 1) % cells;
            int ya = ((y0 % cells) + cells) % cells, yb = (ya + 1) % cells;
            float a = Hash(xa + seed, ya), b = Hash(xb + seed, ya), c = Hash(xa + seed, yb), d = Hash(xb + seed, yb);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        /// <summary>
        /// Brick walls with a steel coping, a steel column every few metres down long runs, and the
        /// cells beside each doorway left to its posts. False if the kit isn't in the build.
        /// </summary>
        static bool BuildFactoryWalls(Transform root)
        {
            if (Resources.Load<GameObject>("Models/Building/Factory/FactoryWall") == null) return false;

            var posts = new List<Vector3>();
            foreach (Territory.Door door in Territory.Doors)
            {
                posts.Add(PostPosition(door, -1));
                posts.Add(PostPosition(door, 1));
            }
            var walls = new GameObject("Walls").transform;
            walls.SetParent(root, false);
            foreach (Territory.WallCell cell in Territory.WallCells())
            {
                bool isPost = false;
                foreach (Vector3 post in posts)
                    if ((post - cell.center).sqrMagnitude < 0.01f) isPost = true;
                if (isPost) continue;

                bool alongX = cell.east && cell.west && !cell.north && !cell.south;
                bool alongZ = cell.north && cell.south && !cell.east && !cell.west;
                int step = Mathf.RoundToInt(alongX ? cell.center.x - 0.5f : cell.center.z - 0.5f);
                bool pillar = (alongX || alongZ) && ((step % 6) + 6) % 6 == 0;
                GameObject go = ModelLibrary.Spawn("Models/Building/Factory/" + (pillar ? "FactoryWallPillar" : "FactoryWall"), walls);
                if (go == null) continue;
                go.transform.localPosition = cell.center;
                go.transform.localRotation = Quaternion.Euler(0f, alongZ ? 90f : 0f, 0f);
            }
            return true;
        }

        /// <summary>Sodium-lamp warmth over the factory, and a dimmer, warmer fill.</summary>
        static void FactoryLight(Light sun)
        {
            sun.color = new Color(1f, 0.87f, 0.7f);
            sun.intensity = 1.15f;
            // Warm the scene's own fill once, from the values it was saved with, so a rebuild never compounds it.
            if (!ambientKept) { ambientKept = true; ambient = new[] { RenderSettings.ambientLight, RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor }; }
            Color warm = new Color(1f, 0.92f, 0.82f);
            RenderSettings.ambientLight = ambient[0] * warm;
            RenderSettings.ambientSkyColor = ambient[1] * warm;
            RenderSettings.ambientEquatorColor = ambient[2] * warm;
            RenderSettings.ambientGroundColor = ambient[3] * warm;
        }

        static bool ambientKept;
        static Color[] ambient;

        // ---------- The halls ----------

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

        /// <summary>The start: the dock in the middle, two truck bays on the south wall, the dispatch office on the north.</summary>
        void DressLoadingBay(Transform root)
        {
            Frame(root, 0f, 0f, 14f, 12f, 0.15f, DockColor * 0.8f);                   // the dock's bay
            Paint(root, 0f, 7.2f, 22f, 1.6f, BayGrey);                                 // the dispatch counter's mat

            // Two truck bays: a box truck backed into the west one, the east one being loaded.
            foreach (float x in new[] { -8.5f, 8.5f })
            {
                Paint(root, x, -5.6f, 4.2f, 6.8f, OilColor * 1.5f);
                Paint(root, x - 2.2f, -5.6f, 0.22f, 7f, HazardColor);
                Paint(root, x + 2.2f, -5.6f, 0.22f, 7f, HazardColor);
                for (int i = 0; i < 4; i++) Paint(root, x, -1.7f - i * 0.5f, 4f, 0.2f, i % 2 == 0 ? HazardColor : LaneColor);
                Paint(root, x, -8.7f, 3.6f, 0.4f, new Color(0.2f, 0.2f, 0.22f));         // the dock leveller
            }
            Solid(root, "DeliveryTruck", -8.5f, -5.8f, 0f, 2.6f, 6f, 3.2f);
            for (int i = 0; i < 3; i++) Solid(root, "Pallet", 7.1f + 1.4f * i, -7.8f, 0f, 1.2f, 1f, 0.9f);
            Solid(root, "SheetStack", 7.6f, -5.4f, 90f, 1.6f, 1.2f, 0.7f);
            Stack(root, 9.8f, -5f, 2f, true);

            // Pallet storage down the east wall, a walkway in green beside it.
            Paint(root, 10.2f, 2.5f, 0.2f, 9f, WalkwayGreen);
            foreach (float z in new[] { -0.5f, 2.5f, 5.5f })
            {
                Solid(root, "Pallet", 12f, z, 90f, 1.2f, 1f, 0.9f);
                Stack(root, 12f, z + 1.3f, 1.6f, z > 0f);
            }

            // The way to the Conveyor Line: arrows and a hazard edge at the west door.
            Prop(root, "FloorArrow", new Vector3(-9.5f, 0f, -1f), 270f, 1.4f);
            Prop(root, "FloorArrow", new Vector3(-6f, 0f, -1f), 270f, 1.4f);
            Paint(root, -12.4f, -1f, 0.25f, 5f, HazardColor);
            Stack(root, -11.8f, 4.5f, 2f, true);
            Stack(root, -11.8f, 6.4f, 1.6f, false);
            Solid(root, "Barrier", -3.5f, 5.6f, 0f, 2f, 0.3f, 0.9f);
            Solid(root, "Barrier", 3.5f, 5.6f, 0f, 2f, 0.3f, 0.9f);
            Prop(root, "WasteBin", new Vector3(-1.5f, 0f, 7.4f), 0f);
            foreach (float x in new[] { -12.4f, 12.4f }) Solid(root, "FloorLamp", x, -3.5f, x < 0f ? 90f : 270f, 0.45f, 0.4f, 1.6f);
        }

        /// <summary>The long hall west: two belt runs down its middle with sorting arms, a break corner by the dock door.</summary>
        void DressConveyorLine(Transform root)
        {
            const float beltZ = -1f;
            Paint(root, -34f, 0.4f, 39f, 0.14f, HazardColor);
            Paint(root, -34f, -2.4f, 39f, 0.14f, HazardColor);
            Paint(root, -34f, 2.4f, 39f, 0.9f, WalkwayGreen);                        // the walkway along the north wall

            foreach (var (from, to) in new[] { (-50f, -36f), (-32f, -18f) })
            {
                for (float x = from + 1f; x < to; x += 2f) Prop(root, "ConveyorBelt", new Vector3(x, 0f, beltZ), 0f);
                Solid(root, "ConveyorBelt collider", (from + to) * 0.5f, beltZ, 0f, to - from, 1.2f, 0.95f, false);
                FactoryMotion.Belt(from, to, beltZ, 5);
            }
            foreach (float x in new[] { -45f, -40f, -28f, -23f })
            {
                FactoryMotion.Arm(new Vector3(x, 0f, -3.3f), 0f);
                Solid(root, "Arm collider", x, -3.3f, 0f, 1.2f, 1.2f, 1.8f, false);
                Frame(root, x, -3.3f, 2.2f, 2.2f, 0.12f, HazardColor);
            }

            // The break corner by the dock door; parts bins at the far end.
            Paint(root, -20f, 2.8f, 8f, 2.2f, BayGrey);
            Solid(root, "WaterCooler", -22.5f, 3.4f, 180f, 0.4f, 0.4f, 1.1f);
            Solid(root, "NoticeBoard", -24.5f, 3.75f, 180f, 1.4f, 0.2f, 1.4f);
            Prop(root, "WasteBin", new Vector3(-15f, 0f, 3.3f), 0f);
            foreach (float z in new[] { -5.2f, -4.3f }) Solid(root, "PartsBin", -34f, z, 0f, 0.6f, 0.6f, 0.6f);
            Solid(root, "ShelfUnit", -53.4f, 1f, 90f, 2.4f, 0.7f, 1.6f);
            foreach (float x in new[] { -30f, -38f }) Solid(root, "FloorLamp", x, 3.5f, 180f, 0.45f, 0.4f, 1.6f);
        }

        /// <summary>Paint stores down the west side, three spray booths, overspray and drums.</summary>
        void DressPaintShop(Transform root)
        {
            foreach (float z in new[] { 10f, 14f, 18f, 22f })
                Paint(root, -50.25f, z, 6f, 2.4f, new Color(0.42f, 0.46f, 0.55f));  // a tray under each store row

            // Booths: two on the east wall either side of the Press Hall door, one on the north wall.
            var booths = new[] { (-32.75f, 9.5f, 270f, PaintRed), (-32.75f, 25f, 270f, PaintBlue), (-38.5f, 27.25f, 180f, PaintYellow) };
            foreach (var (x, z, yaw, colour) in booths)
            {
                Solid(root, "SprayBooth", x, z, yaw, 3.1f, 3.1f, 2.8f, false);
                BoothWalls(root, x, z, yaw);
                Vector3 front = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 2.8f;
                Paint(root, x + front.x, z + front.z, 2.4f, 2.4f, colour * 0.9f);
            }
            Paint(root, -44.5f, 16.5f, 1.4f, 1f, PaintRed);
            Paint(root, -40f, 10f, 1f, 1.6f, PaintBlue);
            Paint(root, -37f, 19.5f, 1.8f, 0.9f, PaintYellow);
            Paint(root, -46f, 26f, 1.2f, 0.8f, OilColor);

            // The way through: from the Conveyor Line door to the Press Hall door.
            Paint(root, -43.5f, 9.5f, 5f, 0.25f, HazardColor);
            Paint(root, -36.5f, 17.5f, 0.25f, 5f, HazardColor);

            // The mixing corner: drums inside a hazard frame, a shelf and a cabinet.
            Frame(root, -51.4f, 27f, 4.4f, 3.2f, 0.15f, HazardColor);
            foreach (Vector2 d in new[] { new Vector2(-53f, 28f), new Vector2(-52.2f, 28f), new Vector2(-51.4f, 28f), new Vector2(-53f, 27.2f), new Vector2(-52.2f, 27.2f) })
                Solid(root, "Barrel", d.x, d.y, 0f, 0.6f, 0.6f, 0.9f);
            Solid(root, "ToolCabinet", -53.4f, 6.5f, 90f, 1f, 0.5f, 1.6f);
            Prop(root, "WetFloorSign", new Vector3(-41f, 0f, 14f), 25f);
            foreach (float z in new[] { 13.5f, 21.5f }) Solid(root, "FloorLamp", -31.6f, z, 270f, 0.45f, 0.4f, 1.6f);
        }

        /// <summary>The press line across the hall, robot frames in bays along both long walls.</summary>
        void DressPressHall(Transform root)
        {
            foreach (Territory.Placement place in Territory.Placements)
            {
                if (place.def != "Prototype Rig") continue;
                Frame(root, place.position.x, place.position.z, 5f, 5f, 0.2f, HazardColor);
                Prop(root, "TestFrame", place.position, place.yaw);
            }

            foreach (float x in new[] { -15.5f, -1.5f, 9f })
            {
                Paint(root, x, 21.5f, 4.2f, 3.4f, SootColor);
                Frame(root, x, 21.5f, 4.6f, 3.8f, 0.18f, HazardColor);
                Solid(root, "HydraulicPress", x, 21.5f, 0f, 2.9f, 2.1f, 4.2f);
                FactoryMotion.Press(new Vector3(x, 0f, 21.5f), x * 0.37f);
                Solid(root, "SheetStack", x - 3.6f, 21f, 90f, 1.6f, 1.2f, 0.7f);
                if (x < 5f) Solid(root, "SheetStack", x + 3.6f, 22f, 90f, 1.6f, 1.2f, 0.7f);
            }

            // Forklift lanes either side of the press line.
            Paint(root, -8.5f, 16.2f, 41f, 0.25f, HazardColor);
            Paint(root, -8.5f, 27.6f, 41f, 0.25f, HazardColor);
            for (float x = -27f; x <= 9f; x += 4f) Paint(root, x, 25.4f, 1.6f, 0.2f, LaneColor);
            Stack(root, -28.8f, 10.5f, 2.2f, true);
            Solid(root, "BatteryCart", 11.5f, 10.8f, 0f, 1.4f, 0.9f, 1f);
            foreach (float x in new[] { -24f, -8.5f, 5.5f }) Solid(root, "FloorLamp", x, 33.4f, 180f, 0.45f, 0.4f, 1.6f);
        }

        /// <summary>The tall east hall: racks of half-built robots either side of the lane to the sealed exit.</summary>
        void DressAssemblyFloor(Transform root)
        {
            foreach (Balance.Place place in Balance.Places)
            {
                if (place.def != "Smelter") continue;
                Paint(root, place.x, place.z, 3.4f, 3.4f, SootColor);
                Frame(root, place.x, place.z, 3.8f, 3.8f, 0.18f, HazardColor);
            }

            foreach (float z in new[] { -4f, 4f, 12f, 20f })
            {
                foreach (float x in new[] { 21f, 24f, 27f }) Solid(root, "RobotRack", x, z, 0f, 2.2f, 1.1f, 2.4f);
                foreach (float x in new[] { 37f, 40f, 43f }) Solid(root, "RobotRack", x, z, 180f, 2.2f, 1.1f, 2.4f);
                Paint(root, 24f, z - 1.3f, 9.4f, 0.15f, HazardColor);
                Paint(root, 40f, z + 1.3f, 9.4f, 0.15f, HazardColor);
            }

            // The lane from the south end up to the exit, and the bay in front of it.
            Paint(root, 29.8f, 18f, 0.25f, 52f, HazardColor);
            Paint(root, 34.2f, 18f, 0.25f, 52f, HazardColor);
            for (float z = -7f; z <= 38f; z += 5f) Paint(root, 32f, z, 0.25f, 2f, LaneColor);
            Frame(root, 32f, 42.5f, 9f, 5f, 0.3f, MoltenColor);

            // The way in from the Press Hall door.
            Paint(root, 16.5f, 27.5f, 5f, 0.25f, HazardColor);

            // The feed belt bringing parts in along the north-west, an arm loading it.
            for (int i = 0; i < 4; i++) Prop(root, "ConveyorBelt", new Vector3(17f + 2f * i, 0f, 40f), 0f);
            Solid(root, "ConveyorBelt collider", 20f, 40f, 0f, 8f, 1.2f, 0.95f, false);
            FactoryMotion.Belt(16f, 24f, 40f, 3);
            FactoryMotion.Arm(new Vector3(18f, 0f, 38.2f), 0f);
            Solid(root, "Arm collider", 18f, 38.2f, 0f, 1.2f, 1.2f, 1.8f, false);

            for (int i = 0; i < 3; i++) Solid(root, "SheetStack", 37f + 1.8f * i, 38f, 0f, 1.6f, 1.2f, 0.7f);
            Solid(root, "CoolantTank", 15.4f, 44.4f, 90f, 1.4f, 1.4f, 1.7f);
            foreach (float x in new[] { 44.6f, 45.4f }) Solid(root, "Barrel", x, 35f, 0f, 0.6f, 0.6f, 0.9f);
            BuildExit(root);
            foreach (float z in new[] { 30f, 40f }) Solid(root, "FloorLamp", 49.4f, z, 270f, 0.45f, 0.4f, 1.6f);
            foreach (float z in new[] { -8f, 33f }) Solid(root, "FloorLamp", 14.6f, z, 90f, 0.45f, 0.4f, 1.6f);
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
