using System.Collections;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// Builds the whole playable prototype from primitives at runtime.
    /// Setup: empty scene -> empty GameObject -> add this component -> Play.
    /// </summary>
    public partial class PrototypeBootstrap : MonoBehaviour
    {
        // Light floors, so the dark robot and the coloured targets stand out on a phone.
        static readonly Color SlabColor = new Color(0.16f, 0.17f, 0.2f);
        static readonly Color WallColor = new Color(0.33f, 0.36f, 0.43f);
        static readonly Color WallCapColor = new Color(0.82f, 0.84f, 0.88f);
        static readonly Color HazardColor = new Color(0.95f, 0.75f, 0.1f);
        static readonly Color GuideColor = new Color(0.3f, 0.6f, 0.85f);
        static readonly Color MatColor = new Color(0.36f, 0.4f, 0.48f);
        static readonly Color DockColor = new Color(0.1f, 0.85f, 0.9f);
        static readonly Color SafeZoneColor = new Color(0.62f, 0.8f, 0.82f);

        const float FloorY = 0.004f;    // room floors sit just above the slab

        /// <summary>Colours are the same in every sector now that the factory has its own map (1.3 part 2).</summary>
        static Color SectorTint(Color c) => c;
        const float PaintY = 0.012f;    // floor markings sit just above the floors
        const float WallHeight = 1.3f;
        const float PostHeight = 1.8f;
        const float CrateSize = 0.54f;  // the SmallCrate model, before scaling

        Territory.Room currentRoom;
        LoadingScreen loading;
        static Texture2D tileTexture;

        void Awake()
        {
            Application.targetFrameRate = 60;
            Territory.Load(Sectors.Current); // the lab's floor plan or the factory's (1.3)
            EnsureCamera();
            loading = gameObject.AddComponent<LoadingScreen>();
        }

        /// <summary>
        /// The building goes up a part per frame behind the loading screen, so the bar moves
        /// and the phone never sits on a frozen black frame. The game itself starts in one go.
        /// </summary>
        IEnumerator Start()
        {
            yield return null; // one frame, so the loading screen is on before the work starts

            IEnumerator arena = BuildArena();
            while (arena.MoveNext()) yield return null;

            // Order matters: Wallet and PlayerStats must exist before the rest wakes up.
            var game = new GameObject("Game");
            game.transform.position = Vector3.zero;
            game.AddComponent<Wallet>();

            GameObject player = BuildPlayer();

            game.AddComponent<VirtualJoystick>();
            // Everything that uses Shop and Ads copes with their absence, so either line can be
            // taken out to ship without that system (supply drops then become free).
            game.AddComponent<Shop>();
            game.AddComponent<Ads>();
            game.AddComponent<SupplyDrop>();
            game.AddComponent<MusicPlayer>();
            game.AddComponent<Hud>();
            game.AddComponent<StoryScenes>();
            game.AddComponent<PickupSpawner>();
            game.AddComponent<EnemySpawner>();
            game.AddComponent<FrenzyRoom>();

            BuildDock();
            // Gates open and shut, so they stay out of the merged building.
            foreach (Territory.Door door in Territory.Doors)
                if (door.gated) RankGate.Create(door);
            SetupCamera(player.transform);
            EnsureLight();

            yield return null; // the first full frame is the slow one: keep it under the cover
            yield return null;
            // The wake-up, or the delivery (1.3), starts under the loading screen and holds its first frame until that has gone.
            string scene = StoryScenes.AtArrival();
            if (scene != null) StoryScenes.Play(scene);
            loading.Finish();
            Sectors.Arrived();
            while (loading != null)
            {
                StoryScenes.Hold();
                yield return null;
            }
            while (StoryScenes.Playing) yield return null;

            Hud.Log(Sectors.InLab ? "Containment breach. Host device: cleaning unit 7." : Strings.Get("sector." + Sectors.Current + ".arrive"));

            // The tracking prompt and consent form need the game on screen, so they come
            // after the loading screen. Ads and analytics start when they are answered.
            yield return new WaitForSecondsRealtime(1.2f);
            Privacy.Begin();
        }

        // ---------- The building ----------

        /// <summary>Each step it yields is one notch on the loading bar.</summary>
        IEnumerator BuildArena()
        {
            float steps = Sectors.InLab ? 13f : 4f + FactorySteps; // floor, walls, doors, the rooms, the merge
            int step = 0;

            var root = new GameObject("Arena").transform;

            // One dark slab under everything: it carries the collider and shows in doorways.
            float width = Territory.MaxX - Territory.MinX;
            float depth = Territory.MaxZ - Territory.MinZ;
            var middle = new Vector3((Territory.MinX + Territory.MaxX) * 0.5f, 0f, (Territory.MinZ + Territory.MaxZ) * 0.5f);
            MaterialFactory.Prim(PrimitiveType.Plane, root, middle, new Vector3(width / 10f, 1f, depth / 10f), Sectors.InLab ? SlabColor : FactorySlabColor, true).name = "Slab";

            foreach (Territory.Room room in Territory.Rooms) BuildFloor(root, room);
            loading.Progress = ++step / steps; yield return null;
            BuildWalls(root);
            loading.Progress = ++step / steps; yield return null;
            foreach (Territory.Door door in Territory.Doors) BuildDoor(root, door);
            loading.Progress = ++step / steps; yield return null;

            if (Sectors.InLab)
            {
                DressAssemblyLab(root);
                loading.Progress = ++step / steps; yield return null;
                DressWorkshop(root);
                loading.Progress = ++step / steps; yield return null;
                DressStorage(root);
                loading.Progress = ++step / steps; yield return null;
                DressCorridor(root);
                loading.Progress = ++step / steps; yield return null;
                DressServerHall(root);
                loading.Progress = ++step / steps; yield return null;
                DressCoolingPlant(root);
                loading.Progress = ++step / steps; yield return null;
                DressHangar(root);
                loading.Progress = ++step / steps; yield return null;
                DressFoundry(root);
                loading.Progress = ++step / steps; yield return null;
                DressFrenzyRoom(root);
                loading.Progress = ++step / steps; yield return null;
            }
            else
            {
                IEnumerator factory = DressFactory(root, steps, step);
                while (factory.MoveNext()) yield return null;
                step += FactorySteps;
            }

            // Nothing above moves, so draw it as a few meshes per room instead of hundreds of pieces.
            StaticMerge.Combine(root, out int pieces, out int meshes);
            Debug.Log("Building merged: " + pieces + " pieces into " + meshes + " meshes.");
            if (!Sectors.InLab) FactoryMotion.Begin(); // presses, belts and sorting arms move, so they stay out of the merge
            loading.Progress = ++step / steps;
        }

        /// <summary>A tiled floor in the room's own colour. Unity's plane is 10 x 10 at scale 1.</summary>
        static void BuildFloor(Transform root, Territory.Room room)
        {
            GameObject go = MaterialFactory.Prim(PrimitiveType.Plane, root, room.Center + Vector3.up * FloorY,
                new Vector3(room.Width / 10f, 1f, room.Depth / 10f), SectorTint(room.floor));
            go.name = "Floor " + room.name;

            Renderer renderer = go.GetComponent<Renderer>();
            var mat = new Material(renderer.sharedMaterial);
            mat.mainTexture = room.finish > 0 ? FactoryFloorTexture(room.finish) : TileTexture(); // the factory's own floors (1.3)
            mat.mainTextureScale = new Vector2(room.Width / room.tile, room.Depth / room.tile);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", room.finish == 3 ? 0.3f : 0.15f); // no glare off the floor; epoxy has a little sheen
            renderer.sharedMaterial = mat;
        }

        /// <summary>The floor tile, for the story scenes' sets (1.3).</summary>
        public static Texture2D FloorTile => TileTexture();

        /// <summary>One white floor tile with a darker joint round it; the room colour tints it.</summary>
        static Texture2D TileTexture()
        {
            if (tileTexture != null) return tileTexture;

            const int size = 128;
            tileTexture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tileTexture.wrapMode = TextureWrapMode.Repeat;
            tileTexture.filterMode = FilterMode.Trilinear;
            tileTexture.anisoLevel = 8;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int edge = Mathf.Min(Mathf.Min(x, y), Mathf.Min(size - 1 - x, size - 1 - y));
                    float v = edge < 2 ? 0.7f : edge < 5 ? 0.9f : 1f; // joint, bevel, face
                    tileTexture.SetPixel(x, y, new Color(v, v, v, 1f));
                }
            }
            tileTexture.Apply();
            return tileTexture;
        }

        /// <summary>
        /// Walls: solid boxes for collision, and on top of them one model piece per cell,
        /// chosen and turned by which neighbouring cells are wall too. The cells either
        /// side of a doorway are left to the door posts.
        /// </summary>
        static void BuildWalls(Transform root)
        {
            bool modelled = Resources.Load<GameObject>("Models/Building/Wall_Straight") != null;

            foreach (Rect block in Territory.WallBlocks())
            {
                var c = new Vector3(block.x + block.width * 0.5f, 0f, block.y + block.height * 0.5f);
                var size = new Vector3(block.width, WallHeight, block.height);
                if (modelled)
                {
                    var solid = new GameObject("Wall collider");
                    solid.transform.SetParent(root, false);
                    solid.transform.localPosition = c + Vector3.up * (WallHeight * 0.5f);
                    solid.AddComponent<BoxCollider>().size = size;
                    continue;
                }

                // Fallback without the wall kit: a box with a pale top.
                MaterialFactory.Prim(PrimitiveType.Cube, root, c + Vector3.up * (WallHeight * 0.5f), size, SectorTint(WallColor), true).name = "Wall";
                MaterialFactory.Prim(PrimitiveType.Cube, root, c + Vector3.up * (WallHeight + 0.05f),
                    new Vector3(block.width, 0.1f, block.height), WallCapColor).name = "Wall cap";
            }
            if (!modelled) return;
            if (!Sectors.InLab && BuildFactoryWalls(root)) return; // brick and steel (1.3)

            var posts = new System.Collections.Generic.List<Vector3>();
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

                // Unrotated, the kit's pieces join: Straight -X and +X; Corner +X and +Z;
                // T -X, +X and +Z; End -X. A turn of 90 degrees takes +Z round to +X.
                int count = (cell.east ? 1 : 0) + (cell.west ? 1 : 0) + (cell.north ? 1 : 0) + (cell.south ? 1 : 0);
                string piece;
                float yaw = 0f;
                if (count >= 4) piece = "Wall_Cross";
                else if (count == 3)
                {
                    piece = "Wall_T";
                    yaw = !cell.south ? 0f : !cell.west ? 90f : !cell.north ? 180f : 270f;
                }
                else if (count == 2 && cell.east && cell.west) piece = "Wall_Straight";
                else if (count == 2 && cell.north && cell.south) { piece = "Wall_Straight"; yaw = 90f; }
                else if (count == 2)
                {
                    piece = "Wall_Corner";
                    yaw = cell.east && cell.north ? 0f : cell.east && cell.south ? 90f : cell.west && cell.south ? 180f : 270f;
                }
                else if (count == 1)
                {
                    piece = "Wall_End";
                    yaw = cell.west ? 0f : cell.north ? 90f : cell.east ? 180f : 270f;
                }
                else piece = "Wall_Cross";

                GameObject go = ModelLibrary.Spawn("Models/Building/" + piece, walls);
                if (go == null) continue;
                go.transform.localPosition = cell.center;
                go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            }
        }

        /// <summary>Centre of the wall cell on one side of a doorway, where its post stands.</summary>
        static Vector3 PostPosition(Territory.Door door, int side)
        {
            bool alongX = door.InWallAlongX;
            float span = alongX ? door.xMax - door.xMin : door.zMax - door.zMin;
            return door.Center + (alongX ? Vector3.right : Vector3.forward) * (side * (span * 0.5f + 0.5f));
        }

        /// <summary>
        /// A doorway: a tall post each side and a threshold on the floor, lit in the rank
        /// colour of the zone it leads into, so a blue door means rank 2 hardware beyond.
        /// </summary>
        static void BuildDoor(Transform root, Territory.Door door)
        {
            Color accent = Territory.ZoneOf(door.rank).accent;
            Vector3 c = door.Center;
            bool alongX = door.InWallAlongX;
            float span = alongX ? door.xMax - door.xMin : door.zMax - door.zMin;

            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 post = PostPosition(door, side);
                GameObject model = (Sectors.InLab ? null : ModelLibrary.Spawn("Models/Building/Factory/FactoryDoorPost", root, accent))
                    ?? ModelLibrary.Spawn("Models/Building/DoorPost", root, accent);
                if (model != null)
                {
                    model.transform.localPosition = post;
                    continue;
                }
                MaterialFactory.Prim(PrimitiveType.Cube, root, post + Vector3.up * (PostHeight * 0.5f),
                    new Vector3(1.16f, PostHeight, 1.16f), accent).name = "Door post";
                MaterialFactory.Prim(PrimitiveType.Cube, root, post + Vector3.up * (PostHeight + 0.06f),
                    new Vector3(0.7f, 0.12f, 0.7f), WallCapColor).name = "Door post cap";
            }

            // One threshold plate per cell of the opening. The plate tiles along its own X.
            bool plates = Resources.Load<GameObject>("Models/Building/DoorThreshold") != null;
            if (plates)
            {
                Vector3 along = alongX ? Vector3.right : Vector3.forward;
                int cells = Mathf.RoundToInt(span);
                for (int i = 0; i < cells; i++)
                {
                    GameObject plate = ModelLibrary.Spawn("Models/Building/DoorThreshold", root, accent);
                    plate.transform.localPosition = c + along * (i + 0.5f - cells * 0.5f) + Vector3.up * FloorY;
                    plate.transform.localRotation = Quaternion.Euler(0f, alongX ? 0f : 90f, 0f);
                }
                return;
            }

            Vector3 size = alongX ? new Vector3(span, 0.012f, 1f) : new Vector3(1f, 0.012f, span);
            MaterialFactory.Prim(PrimitiveType.Cube, root, c + Vector3.up * PaintY, size, accent).name = "Threshold";
        }

        // ---------- Dressing: what makes each room its own place ----------

        // Props face +Z. A prop against the north wall is turned 180 so its front faces
        // the room and the camera; against the west wall, 90.

        void DressAssemblyLab(Transform root)
        {
            Frame(root, 0f, 0f, 14f, 12f, 0.15f, DockColor * 0.8f);             // the dock's bay
            Paint(root, -7.5f, 7.8f, 5.4f, 1.8f, MatColor);                      // under the terminals
            Paint(root, 7.5f, 7.8f, 5.4f, 1.8f, MatColor);
            foreach (int sx in new[] { -1, 1 })
            {
                Solid(root, "WallMonitor", 3.7f * sx, 8.6f, 180f, 1.6f, 0.3f, 1.3f); // either side of the door
                Solid(root, "AssemblyArm", 8.5f * sx, -5.5f, sx > 0 ? 270f : 90f, 1.2f, 1.2f, 1.8f);
                Solid(root, "ToolTrolley", 10.4f * sx, -3.6f, 90f, 0.8f, 0.5f, 0.9f);
                Prop(root, "PlantPot", new Vector3(11.2f * sx, 0f, -8.2f), 0f);
                Prop(root, "PlantPot", new Vector3(11.2f * sx, 0f, 8.2f), 0f);
                Prop(root, "WasteBin", new Vector3(10.6f * sx, 0f, 6.6f), 0f);
            }
            Prop(root, "WetFloorSign", new Vector3(2.8f, 0f, -7.6f), 20f);
        }

        void DressWorkshop(Transform root)
        {
            Paint(root, -19.5f, 3.5f, 9.6f, 2.2f, MatColor);                     // under each bench row
            Paint(root, -19.5f, -3.5f, 9.6f, 2.2f, MatColor);
            Frame(root, -19.5f, 0f, 10.4f, 11f, 0.2f, HazardColor);              // the work area

            Solid(root, "Workbench", -25.4f, 3f, 90f, 2.4f, 0.9f, 0.9f);         // against the west wall
            Solid(root, "Workbench", -25.4f, -3f, 90f, 2.4f, 0.9f, 0.9f);
            for (int i = 0; i < 3; i++) Solid(root, "ToolCabinet", -25f + 1.15f * i, 8.6f, 180f, 1f, 0.5f, 1.6f);
            Solid(root, "PartsBin", -14.2f, -8.2f, 0f, 0.6f, 0.6f, 0.6f);
            Solid(root, "PartsBin", -15.1f, -8.2f, 0f, 0.6f, 0.6f, 0.6f);
            for (int i = 0; i < 5; i++) Prop(root, "PipeSection", new Vector3(-24.5f + 1.4f * i, 0f, -8.5f), 0f, 1.5f);
            Prop(root, "WasteBin", new Vector3(-14f, 0f, 8.2f), 0f);
        }

        void DressStorage(Transform root)
        {
            // Shelving in the back row, pallets and drums in front, either side of a clear aisle.
            foreach (int sx in new[] { -1, 1 })
            {
                Frame(root, 8.15f * sx, -13.5f, 5.8f, 2.2f, 0.15f, HazardColor);
                Solid(root, "ShelfUnit", 6.9f * sx, -13.5f, 180f, 2.4f, 0.7f, 1.6f);
                Solid(root, "ShelfUnit", 9.4f * sx, -13.5f, 180f, 2.4f, 0.7f, 1.6f);

                Frame(root, 8.15f * sx, -18f, 5.8f, 2.2f, 0.15f, HazardColor);
                for (int i = 0; i < 3; i++) Solid(root, "Pallet", (6.3f + 1.4f * i) * sx, -18f, 0f, 1.2f, 1f, 0.9f);
                Solid(root, "Barrel", 10.5f * sx, -18f, 0f, 0.6f, 0.6f, 0.9f);
            }
            Stack(root, -11f, -20f, 2f, true);
            Stack(root, 11f, -20f, 2f, false);
            Prop(root, "WetFloorSign", new Vector3(-1.5f, 0f, -12f), -15f);
            Prop(root, "WasteBin", new Vector3(11.2f, 0f, -10.8f), 0f);
            Prop(root, "PlantPot", new Vector3(-11.2f, 0f, -10.8f), 0f);
        }

        void DressCorridor(Transform root)
        {
            // Two guide lines down its length.
            Paint(root, -7f, 11.2f, 37.4f, 0.12f, GuideColor);
            Paint(root, -7f, 13.2f, 37.4f, 0.12f, GuideColor);

            Solid(root, "Bench", -9f, 10.4f, 0f, 1.6f, 0.5f, 0.5f);              // along the south wall
            Solid(root, "Bench", 7.5f, 10.4f, 0f, 1.6f, 0.5f, 0.5f);
            Solid(root, "NoticeBoard", -15f, 14.7f, 180f, 1.4f, 0.2f, 1.4f);
            Solid(root, "WaterCooler", 3.5f, 14.5f, 180f, 0.4f, 0.4f, 1.1f);     // beside a vending machine

            Prop(root, "PlantPot", new Vector3(-2.9f, 0f, 10.5f), 0f);           // either side of the lab door
            Prop(root, "PlantPot", new Vector3(2.9f, 0f, 10.5f), 0f);
            Prop(root, "PlantPot", new Vector3(-12.9f, 0f, 14.5f), 0f);          // and of the Server Hall door
            Prop(root, "PlantPot", new Vector3(-7.1f, 0f, 14.5f), 0f);
            Prop(root, "WasteBin", new Vector3(-20f, 0f, 14.3f), 0f);
            Prop(root, "WasteBin", new Vector3(6.4f, 0f, 14.3f), 0f);
        }

        void DressServerHall(Transform root)
        {
            foreach (float z in new[] { 22f, 27f, 32f })
            {
                Paint(root, -26.5f, z, 12f, 2.4f, new Color(0.24f, 0.29f, 0.42f)); // raised floor under a rack row
                for (int i = 0; i < 6; i++)
                    Prop(root, "CableTray", new Vector3(-30.5f + 2f * i, 0f, z + 1.6f), 0f);   // a duct behind each row
            }
            foreach (float z in new[] { 24.5f, 29.5f })
                foreach (float x in new[] { -30f, -26.5f, -23f })
                    Prop(root, "FloorVent", new Vector3(x, 0f, z), 0f, 1.6f);
            for (int i = 0; i < 13; i++)
                Prop(root, "PipeSection", new Vector3(-33.4f, 0f, 17.5f + 1.5f * i), 90f, 1.6f);
            foreach (float x in new[] { -30f, -26f, -22f, -18f })
                Solid(root, "CoolingUnit", x, 37.3f, 180f, 1.2f, 0.9f, 1.5f);                 // along the north wall

            Frame(root, -10f, 28f, 12f, 14f, 0.15f, GuideColor);                 // open service floor
            Solid(root, "ServerConsole", -12f, 34.2f, 180f, 1.2f, 0.7f, 1.1f);
            Solid(root, "ServerConsole", -8f, 34.2f, 180f, 1.2f, 0.7f, 1.1f);
        }

        void DressCoolingPlant(Transform root)
        {
            foreach (float x in new[] { 3f, 8.5f })
            {
                foreach (float z in new[] { 20f, 24f, 31f, 35f })
                {
                    Paint(root, x, z, 2.4f, 2.4f, new Color(0.3f, 0.5f, 0.6f));
                    Prop(root, "FloorVent", new Vector3(x, 0f, z), 0f, 2.2f);
                }
            }

            // The main pipe: along the north wall, round a bend and down towards the tanks.
            for (int i = 0; i < 5; i++) Solid(root, "PipeLarge", 2f * i, 37.5f, 0f, 2f, 0.5f, 0.5f);
            Solid(root, "PipeBend", 9.5f, 37.5f, 180f, 1f, 1f, 0.5f);            // joins -X and -Z
            Solid(root, "PipeLarge", 9.5f, 36f, 90f, 2f, 0.5f, 0.5f);
            Solid(root, "PipeLarge", 9.5f, 34f, 90f, 2f, 0.5f, 0.5f);
            Solid(root, "ValveWheel", 9.5f, 32.5f, 0f, 0.5f, 0.5f, 0.9f);

            Solid(root, "CoolantTank", 10.7f, 18f, 270f, 1.4f, 1.4f, 1.7f);
            Solid(root, "CoolantTank", 10.7f, 21.5f, 270f, 1.4f, 1.4f, 1.7f);
            Solid(root, "ValveWheel", 10.9f, 23.4f, 270f, 0.5f, 0.5f, 0.9f);
            for (int i = 0; i < 5; i++) Prop(root, "PipeSection", new Vector3(-0.4f, 0f, 17.5f + 1.5f * i), 90f, 1.6f);
        }

        void DressHangar(Transform root)
        {
            // A marked bay and an open test frame round every rig. The frame has no
            // collider: the robot drives in under it to work on the rig.
            foreach (Territory.Placement place in Territory.Placements)
            {
                if (place.def != "Prototype Rig") continue;
                Frame(root, place.position.x, place.position.z, 5f, 5f, 0.2f, HazardColor);
                Prop(root, "TestFrame", place.position, place.yaw);
            }

            // The roadway down the middle: two solid edges and a dashed centre line.
            Paint(root, 24.5f, 5f, 0.25f, 48f, HazardColor);
            Paint(root, 31.5f, 5f, 0.25f, 48f, HazardColor);
            for (float z = -17f; z <= 27f; z += 5f) Paint(root, 28f, z, 0.25f, 2.2f, WallCapColor);
            foreach (float z in new[] { -8f, 15f })
            {
                Solid(root, "Barrier", 24.5f, z, 90f, 2f, 0.3f, 0.9f);
                Solid(root, "Barrier", 31.5f, z, 90f, 2f, 0.3f, 0.9f);
            }

            Stack(root, 27.3f, -13f, 2.4f, true);
            Stack(root, 28.7f, -13f, 2.4f, false);
            Stack(root, 28f, -11.6f, 2.4f, false);
            Solid(root, "BatteryCart", 28f, 6f, 0f, 1.4f, 0.9f, 1f);
            Solid(root, "BatteryCart", 28f, 23f, 90f, 1.4f, 0.9f, 1f);

            foreach (float z in new[] { -13.5f, 0.5f, 23.5f }) Solid(root, "FloorLamp", 20.8f, z, 90f, 0.45f, 0.4f, 1.6f);
            foreach (float z in new[] { -13.5f, 7.5f, 21.5f }) Solid(root, "FloorLamp", 35.2f, z, 270f, 0.45f, 0.4f, 1.6f);
        }

        static readonly Color MoltenColor = new Color(1f, 0.42f, 0.06f);
        static readonly Color SootColor = new Color(0.26f, 0.22f, 0.21f);

        /// <summary>
        /// The Foundry (1.1): smelters on soot-dark pads down the walls, grates over molten
        /// metal in the floor, a marked lane from the gate to the ring where its boss waits.
        /// </summary>
        void DressFoundry(Transform root)
        {
            // A soot pad and a hazard outline under every smelter.
            foreach (Balance.Place place in Balance.Places)
            {
                if (place.def != "Smelter") continue;
                Paint(root, place.x, place.z, 3.4f, 3.4f, SootColor);
                Frame(root, place.x, place.z, 3.8f, 3.8f, 0.18f, HazardColor);
            }

            // The lane in from the gate, and the boss's ring at the end of it.
            Paint(root, 25.6f, 43.5f, 0.25f, 8f, HazardColor);
            Paint(root, 30.4f, 43.5f, 0.25f, 8f, HazardColor);
            Frame(root, 28f, 53f, 10f, 9f, 0.3f, MoltenColor);
            Frame(root, 28f, 53f, 8.6f, 7.6f, 0.12f, HazardColor);

            // Grates over the melt: a glowing strip under a row of floor vents.
            foreach (float x in new[] { 21f, 35f })
            {
                Paint(root, x, 47f, 2.2f, 9.4f, MoltenColor);
                for (int i = 0; i < 4; i++) Prop(root, "FloorVent", new Vector3(x, 0f, 43.5f + 2.35f * i), 0f, 2.2f);
                Frame(root, x, 47f, 2.9f, 10.1f, 0.2f, SootColor);
            }

            // Feed pipes along the south wall either side of the gate, tanks in the corners.
            for (int i = 0; i < 4; i++)
            {
                Solid(root, "PipeLarge", 15f + 2f * i, 39.5f, 0f, 2f, 0.5f, 0.5f);
                Solid(root, "PipeLarge", 35f + 2f * i, 39.5f, 0f, 2f, 0.5f, 0.5f);
            }
            Solid(root, "ValveWheel", 23.4f, 39.6f, 0f, 0.5f, 0.5f, 0.9f);
            Solid(root, "ValveWheel", 32.6f, 39.6f, 0f, 0.5f, 0.5f, 0.9f);
            Solid(root, "CoolantTank", 14.3f, 47.3f, 90f, 1.4f, 1.4f, 1.7f);
            Solid(root, "CoolantTank", 41.7f, 53.6f, 270f, 1.4f, 1.4f, 1.7f);
            foreach (float x in new[] { 17.6f, 18.4f, 38f, 38.8f }) Solid(root, "Barrel", x, 58.3f, 0f, 0.6f, 0.6f, 0.9f);
            BuildExit(root);
            Solid(root, "Barrier", 24.4f, 41f, 90f, 2f, 0.3f, 0.9f);
            Solid(root, "Barrier", 31.6f, 41f, 90f, 2f, 0.3f, 0.9f);
            foreach (float z in new[] { 44f, 54.5f }) Solid(root, "FloorLamp", 13.5f, z, 90f, 0.45f, 0.4f, 1.6f);
            foreach (float z in new[] { 44f, 48f }) Solid(root, "FloorLamp", 42.5f, z, 270f, 0.45f, 0.4f, 1.6f);
        }

        /// <summary>Where the sealed exit stands: the middle of the Foundry's north wall, the far end of the lab.</summary>
        static Vector3 ExitAt => Sectors.InLab ? new Vector3(28f, 0f, 58.6f) : FactoryExitAt;
        /// <summary>The door model is 5.6 m wide; it stands half as big again, so it reads as the way out.</summary>
        const float ExitScale = 1.5f;
        const float ExitHintDistance = 6f;
        const float ExitHintEvery = 12f;
        /// <summary>The dark opening left when the door has gone, in the unscaled door model's metres, and how far behind the door's middle it stands.</summary>
        static readonly Vector2 ExitOpeningSize = new Vector2(4.2f, 2.3f);
        const float ExitOpeningBack = 0.3f;
        float nextExitHint;

        /// <summary>
        /// The way out of the lab (1.1): a sealed blast door with its sign, "EXIT TO FACTORY.
        /// Locked. Requires: War Machine." Nothing is behind it yet; it is there to be seen
        /// from the day the Foundry opens.
        /// </summary>
        void BuildExit(Transform root)
        {
            // The door and its sign sit under their own holder, kept out of the building
            // merge, so the door can sink when it opens (1.3, ExitDoor).
            var holder = new GameObject("Exit door").transform;
            holder.SetParent(root, false);
            holder.localPosition = ExitAt;
            var leaves = new GameObject("Leaves").transform;
            leaves.SetParent(holder, false);

            Prop(leaves, "ExitDoor", Vector3.zero, 180f, ExitScale);
            var solid = new GameObject("ExitDoor collider");
            solid.transform.SetParent(root, false);
            solid.transform.localPosition = new Vector3(ExitAt.x, 1.25f * ExitScale, ExitAt.z);
            solid.AddComponent<BoxCollider>().size = new Vector3(5.6f, 2.5f, 0.9f) * ExitScale;

            // The way out, seen once the door has gone: a dark opening in front of the wall behind,
            // in a steel frame with hazard stripes and a green light over it, so it reads as a doorway.
            var opening = new GameObject("Exit opening").transform;
            opening.SetParent(holder, false);
            float w = ExitOpeningSize.x, h = ExitOpeningSize.y, back = ExitOpeningBack;
            Color steel = new Color(0.17f, 0.18f, 0.22f);
            ExitPiece(opening, PrimitiveType.Quad, new Vector3(0f, (h + 0.2f) * 0.5f, -0.12f), new Vector3(w, h + 0.2f, 1f), new Color(0.02f, 0.025f, 0.04f));
            ExitPiece(opening, PrimitiveType.Cube, new Vector3(0f, 0.01f, back * 0.5f - 0.2f), new Vector3(w, 0.02f, 1.2f), new Color(0.05f, 0.055f, 0.07f));
            foreach (float side in new[] { -1f, 1f })
            {
                ExitPiece(opening, PrimitiveType.Cube, new Vector3(side * (w * 0.5f + 0.25f), (h + 0.3f) * 0.5f, back - 0.1f), new Vector3(0.5f, h + 0.3f, 0.7f), steel);
                for (int i = 0; i < 4; i++) // hazard stripes up the inside face of each post
                    ExitPiece(opening, PrimitiveType.Cube, new Vector3(side * (w * 0.5f + 0.25f), 0.2f + i * 0.55f, back - 0.46f), new Vector3(0.51f, 0.24f, 0.02f), new Color(0.95f, 0.72f, 0.12f));
            }
            ExitPiece(opening, PrimitiveType.Cube, new Vector3(0f, h + 0.45f, back - 0.1f), new Vector3(w + 1f, 0.5f, 0.7f), steel);
            ExitPiece(opening, PrimitiveType.Cube, new Vector3(0f, h + 0.45f, back - 0.46f), new Vector3(w * 0.8f, 0.14f, 0.02f), new Color(0.35f, 1f, 0.55f));
            opening.localScale = Vector3.one * ExitScale;
            GameObject dark = opening.gameObject;

            ExitDoor door = holder.gameObject.AddComponent<ExitDoor>();
            door.Leaves = leaves;
            door.Opening = dark;
            door.Drop = 2.9f * ExitScale;

            // The lettering, on the face of the board that leans back over the door. It sinks with the door.
            Texture2D words = Resources.Load<Texture2D>(Sectors.InLab ? "Signs/ExitSign" : "Signs/ExitSignMilitary");
            if (words != null)
            {
                GameObject sign = GameObject.CreatePrimitive(PrimitiveType.Quad);
                sign.name = "Exit sign";
                Collider col = sign.GetComponent<Collider>();
                if (col != null) Destroy(col);
                sign.transform.SetParent(leaves, false);
                sign.transform.localPosition = new Vector3(0f, 3.086f, -0.162f) * ExitScale;
                sign.transform.localRotation = Quaternion.Euler(30f, 0f, 0f);
                sign.transform.localScale = new Vector3(4.4f * ExitScale, 0.94f * ExitScale, 1f);
                var paint = new Material(MaterialFactory.Get(Color.white));
                paint.mainTexture = words;
                if (paint.HasProperty("_Smoothness")) paint.SetFloat("_Smoothness", 0.1f);
                sign.GetComponent<Renderer>().sharedMaterial = paint;
            }
            door.Init();
        }

        /// <summary>One plain piece of the open exit's frame, without a collider (the door's own collider stays).</summary>
        static void ExitPiece(Transform parent, PrimitiveType shape, Vector3 at, Vector3 size, Color color)
        {
            GameObject piece = GameObject.CreatePrimitive(shape);
            Collider col = piece.GetComponent<Collider>();
            if (col != null) Destroy(col);
            piece.transform.SetParent(parent, false);
            piece.transform.localPosition = at;
            piece.transform.localScale = size;
            piece.GetComponent<Renderer>().sharedMaterial = MaterialFactory.Get(color);
        }

        /// <summary>Says what the exit is when the robot comes up to it, the way a rank gate does.</summary>
        void ExitHint(Collector robot)
        {
            Vector3 d = robot.transform.position - ExitAt;
            d.y = 0f;
            float distance = d.magnitude;
            PlayerStats stats = PlayerStats.Instance;
            bool final = stats != null && stats.IsFinalForm;

            // In the factory this door is the sealed way on to the military base (1.3).
            if (!Sectors.InLab)
            {
                if (final) Story.AtFactoryExit(distance <= ExitHintDistance);
                if (Time.time < nextExitHint || distance > ExitHintDistance) return;
                nextExitHint = Time.time + ExitHintEvery;
                Hud.Log(Strings.Get(final && !Balance.Data.story.militaryAvailable ? "exit.hint.military_soon" : "exit.hint.military"));
                return;
            }

            // A War Machine at the shut door gets the card instead of a line (1.3).
            Story.AtDoor(distance <= ExitHintDistance, distance > ExitHintDistance + 2f, final);
            if (Story.DoorCardUp || Story.TravelCardUp || Story.Opening) return;
            if (final && !Story.ExitOpen && !Story.DeclinedHere) return;

            if (Time.time < nextExitHint || distance > ExitHintDistance) return;
            nextExitHint = Time.time + ExitHintEvery;
            if (!final) Hud.Log(Strings.Get("exit.hint.locked"));
            else if (Story.ExitOpen && !Balance.Data.story.factoryAvailable) Hud.Log(Strings.Get("exit.hint.open"));
        }

        /// <summary>
        /// The Frenzy Room: an arena. Hazard stripes round the floor, a ring where the boss
        /// stands, a pad under each vault, and little else to hide behind.
        /// </summary>
        void DressFrenzyRoom(Transform root)
        {
            Territory.Room room = Territory.FrenzyRoom;
            Territory.Door door = Territory.FrenzyDoor;
            if (room == null || door == null) return;
            Color accent = Territory.ZoneOf(room.rank).accent;
            Vector3 c = room.Center;

            Frame(root, c.x, c.z, room.Width - 1.2f, room.Depth - 1.2f, 0.3f, HazardColor);
            Frame(root, c.x, c.z, room.Width - 2.2f, room.Depth - 2.2f, 0.12f, accent);
            Frame(root, c.x, room.zMax - 5f, 9f, 7f, 0.3f, accent);                 // the boss's ring
            Frame(root, c.x, room.zMax - 5f, 7.6f, 5.6f, 0.12f, HazardColor);
            Paint(root, room.xMin + 4.5f, room.zMin + 7f, 4f, 4f, SootColor);       // under the vaults
            Paint(root, room.xMax - 4.5f, room.zMax - 6f, 4f, 4f, SootColor);

            // The way in: a lane from the door, and a warning stripe across the Server Hall side.
            float doorX = door.Center.x;
            Paint(root, doorX - 2.2f, room.zMin + 3f, 0.25f, 5f, HazardColor);
            Paint(root, doorX + 2.2f, room.zMin + 3f, 0.25f, 5f, HazardColor);
            Paint(root, doorX, door.zMin - 1.2f, 5f, 0.5f, accent);
            Paint(root, doorX, door.zMin - 2f, 5f, 0.2f, HazardColor);

            foreach (float x in new[] { room.xMin + 0.6f, room.xMax - 0.6f })
                foreach (float z in new[] { room.zMin + 4f, room.zMax - 4f })
                    Solid(root, "FloorLamp", x, z, x < c.x ? 90f : 270f, 0.45f, 0.4f, 1.6f);
            foreach (float x in new[] { room.xMin + 1f, room.xMin + 1.8f, room.xMax - 1f, room.xMax - 1.8f })
                Solid(root, "Barrel", x, room.zMax - 0.8f, 0f, 0.6f, 0.6f, 0.9f);
        }

        /// <summary>
        /// A piece of furniture that blocks movement and shots: the model plus a box collider
        /// of its footprint (width along its own X, depth along its own Z) and height.
        /// Turn it in quarter turns only, so the box stays square to the grid.
        /// </summary>
        static void Solid(Transform root, string name, float x, float z, float yaw, float width, float depth, float height)
        {
            Prop(root, name, new Vector3(x, 0f, z), yaw);

            bool turned = Mathf.Abs(Mathf.DeltaAngle(yaw, 90f)) < 1f || Mathf.Abs(Mathf.DeltaAngle(yaw, 270f)) < 1f;
            var solid = new GameObject(name + " collider");
            solid.transform.SetParent(root, false);
            solid.transform.localPosition = new Vector3(x, height * 0.5f, z);
            solid.AddComponent<BoxCollider>().size = turned ? new Vector3(depth, height, width) : new Vector3(width, height, depth);
        }

        /// <summary>A flat painted rectangle on the floor.</summary>
        static void Paint(Transform root, float x, float z, float width, float depth, Color color)
        {
            MaterialFactory.Prim(PrimitiveType.Cube, root, new Vector3(x, PaintY, z), new Vector3(width, 0.006f, depth), color).name = "Floor paint";
        }

        /// <summary>A painted outline. The side lines stop short so no two pieces overlap.</summary>
        static void Frame(Transform root, float x, float z, float width, float depth, float line, Color color)
        {
            float edgeZ = (depth - line) * 0.5f;
            float edgeX = (width - line) * 0.5f;
            Paint(root, x, z + edgeZ, width, line, color);
            Paint(root, x, z - edgeZ, width, line, color);
            Paint(root, x + edgeX, z, line, depth - line * 2f, color);
            Paint(root, x - edgeX, z, line, depth - line * 2f, color);
        }

        /// <summary>A solid crate, optionally with a smaller one on top. Blocks movement and shots like furniture.</summary>
        static void Stack(Transform root, float x, float z, float scale, bool two)
        {
            Prop(root, "SmallCrate", new Vector3(x, 0f, z), 0f, scale);
            if (two)
            {
                GameObject top = ModelLibrary.Spawn("Models/Props/SmallCrate", root);
                if (top != null)
                {
                    top.transform.localPosition = new Vector3(x, CrateSize * scale, z);
                    top.transform.localRotation = Quaternion.Euler(0f, 20f, 0f);
                    top.transform.localScale = Vector3.one * (scale * 0.75f);
                }
            }

            float side = CrateSize * scale;
            var solid = new GameObject("Crate collider");
            solid.transform.SetParent(root, false);
            solid.transform.localPosition = new Vector3(x, side * 0.5f, z);
            solid.AddComponent<BoxCollider>().size = new Vector3(side, side, side);
        }

        static void Prop(Transform root, string name, Vector3 p, float yaw, float scale = 1f)
        {
            GameObject go = ModelLibrary.Spawn("Models/Props/" + name, root);
            if (go == null) return;
            go.transform.localPosition = new Vector3(p.x, FloorY + 0.003f, p.z);
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * scale;
        }

        void Update()
        {
            // Announce a new zone as the robot walks into it. The HUD names the room itself.
            Collector robot = Collector.Instance;
            if (robot == null) return;
            ExitHint(robot);

            Territory.Room room = Territory.RoomAt(robot.transform.position);
            if (room == currentRoom) return;

            bool newRank = currentRoom != null && room.rank != currentRoom.rank;
            currentRoom = room;
            if (newRank) Hud.Log("Entering " + Territory.ZoneOf(room.rank).name + ". Rank " + room.rank + " hardware.");
        }

        GameObject BuildPlayer()
        {
            var player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 0.05f, -4f);

            var cc = player.AddComponent<CharacterController>();
            cc.radius = 0.45f;
            cc.height = 0.9f;
            cc.center = new Vector3(0f, 0.45f, 0f);
            cc.stepOffset = 0.1f;

            player.AddComponent<PlayerStats>();
            player.AddComponent<Collector>();
            player.AddComponent<PlayerMover>();
            player.AddComponent<PlayerHealth>();
            player.AddComponent<PlayerCombat>();
            player.AddComponent<RobotVisuals>();
            return player;
        }

        void BuildDock()
        {
            var dock = new GameObject("HomeDock");
            dock.transform.position = Vector3.zero;
            HomeDock home = dock.AddComponent<HomeDock>();

            // Faint disc showing the safe zone enemies will not follow the robot into.
            float safe = home.safeRadius * 2f;
            MaterialFactory.Prim(PrimitiveType.Cylinder, dock.transform, new Vector3(0f, 0.02f, 0f),
                new Vector3(safe, 0.01f, safe), SafeZoneColor);

            // Blender model: a pad 2.2 in radius with its beacon post on the far edge.
            GameObject model = ModelLibrary.Spawn("Models/ChargingDock", dock.transform);
            if (model != null)
            {
                model.transform.localScale = Vector3.one * (home.radius / 2.2f);
                // Clear of the safe-zone disc: surfaces sharing a height flicker as the camera moves.
                model.transform.localPosition = new Vector3(0f, 0.035f, 0f);
                return;
            }

            float d = home.radius * 2f;
            MaterialFactory.Prim(PrimitiveType.Cylinder, dock.transform, new Vector3(0f, 0.03f, 0f),
                new Vector3(d, 0.02f, d), DockColor);
            // Tall beacon so the dock is easy to find from anywhere.
            MaterialFactory.Prim(PrimitiveType.Cylinder, dock.transform, new Vector3(0f, 2f, home.radius),
                new Vector3(0.15f, 2f, 0.15f), DockColor);
        }

        /// <summary>Wanted from the first frame: with no camera nothing clears the screen.</summary>
        static Camera EnsureCamera()
        {
            Camera cam = Camera.main;
            if (cam != null) return cam;

            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
            return cam;
        }

        void SetupCamera(Transform target)
        {
            Camera cam = EnsureCamera();

            // A tight depth range sorts close surfaces (floor layers, pads, strips) cleanly.
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 150f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.06f, 0.08f);

            CameraFollow follow = cam.GetComponent<CameraFollow>();
            if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
            follow.target = target;
        }

        void EnsureLight()
        {
            if (!Sectors.InLab)
            {
                // The factory's light (1.3): warm sodium lamps instead of the lab's cool white.
                Light sun = RenderSettings.sun;
                if (sun == null) foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) { sun = l; break; }
                if (sun != null) { FactoryLight(sun); return; }
            }
            if (RenderSettings.sun != null) return;
            if (Light.GetLights(LightType.Directional, 0).Length > 0) return;

            var go = new GameObject("Sun");
            go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            Light light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            if (!Sectors.InLab) FactoryLight(light);
        }
    }
}
