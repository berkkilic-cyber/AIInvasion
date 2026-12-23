using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// The floor plan of the lab: rooms joined by doorways, grouped into one zone per rank.
    /// Everything that needs to know where things are (arena builder, spawners, combat,
    /// HUD) reads it from here.
    ///
    /// Rooms sit on a 1 m grid with a 1 m wall between neighbours. Walls are not listed:
    /// any cell that is not floor but touches floor is wall, so a new room or doorway is
    /// one line in the tables below.
    /// </summary>
    public static class Territory
    {
        public class Zone
        {
            public string name;
            public int rank;
            /// <summary>The rank colour, used on the doorways that lead into the zone.</summary>
            public Color accent;
        }

        public class Room
        {
            public string name;
            public int rank;
            public float xMin, xMax, zMin, zMax;
            public Color floor;
            /// <summary>Side of one floor tile in metres.</summary>
            public float tile = 2f;
            /// <summary>What the floor is made of: 0 the lab's tiles; in the factory (1.3) 1 concrete slabs, 2 steel tread plate, 3 sealed epoxy.</summary>
            public int finish;

            public float Width => xMax - xMin;
            public float Depth => zMax - zMin;
            public float Area => Width * Depth;
            public Vector3 Center => new Vector3((xMin + xMax) * 0.5f, 0f, (zMin + zMax) * 0.5f);
            public bool Contains(Vector3 p) => p.x >= xMin && p.x <= xMax && p.z >= zMin && p.z <= zMax;

            /// <summary>How far a point is outside the room; 0 inside.</summary>
            public float Distance(Vector3 p)
            {
                float dx = Mathf.Max(0f, Mathf.Max(xMin - p.x, p.x - xMax));
                float dz = Mathf.Max(0f, Mathf.Max(zMin - p.z, p.z - zMax));
                return Mathf.Sqrt(dx * dx + dz * dz);
            }
        }

        /// <summary>A gap in a wall, as the block of wall cells it removes.</summary>
        public class Door
        {
            public float xMin, xMax, zMin, zMax;
            /// <summary>Rank of the zone it leads into; decides its colour.</summary>
            public int rank;
            /// <summary>True: a gate keeps it shut until the robot has the rank (see RankGate).</summary>
            public bool gated;
            /// <summary>True: the way into the Frenzy Room, shut until the player chooses to go in (see FrenzyRoom).</summary>
            public bool frenzy;
            /// <summary>Set by its gate while it is shut: it then counts as wall.</summary>
            public bool locked;

            public bool Contains(float x, float z) => x > xMin && x < xMax && z > zMin && z < zMax;

            /// <summary>True if the wall it sits in runs along X (so the robot passes through along Z).</summary>
            public bool InWallAlongX => xMax - xMin > zMax - zMin;
            public Vector3 Center => new Vector3((xMin + xMax) * 0.5f, 0f, (zMin + zMax) * 0.5f);
        }

        /// <summary>A fixed spot for a target, so equipment stands in rows instead of at random.</summary>
        public class Placement
        {
            public string def;
            public Vector3 position;
            public float yaw;
        }

        static readonly Zone[] LabZones =
        {
            new Zone { name = "Robotics Lab", rank = 1, accent = new Color(0.62f, 0.64f, 0.68f) },
            new Zone { name = "Server Wing", rank = 2, accent = new Color(0.25f, 0.5f, 0.95f) },
            new Zone { name = "Prototype Hangar", rank = 3, accent = new Color(0.95f, 0.35f, 0.7f) },
            new Zone { name = "Foundry", rank = 4, accent = new Color(1f, 0.5f, 0.1f) },
            // Not a rank of scrap: the Frenzy Room is a zone of its own, so nothing else makes its home there.
            new Zone { name = "Frenzy Room", rank = FrenzyRank, accent = new Color(0.95f, 0.15f, 0.2f) }
        };

        /// <summary>The Frenzy Room's own zone number. Its machines and scrap take the robot's rank (see FrenzyRoom).</summary>
        public const int FrenzyRank = 9;

        // ---- The floor plan. The dock is at the origin, in the Assembly Lab. ----
        static readonly Room[] LabRooms =
        {
            new Room { name = "Assembly Lab", rank = 1, xMin = -12, xMax = 12, zMin = -9, zMax = 9,
                floor = new Color(0.84f, 0.83f, 0.8f) },
            new Room { name = "Workshop", rank = 1, xMin = -26, xMax = -13, zMin = -9, zMax = 9,
                floor = new Color(0.66f, 0.67f, 0.68f) },
            new Room { name = "Storage", rank = 1, xMin = -12, xMax = 12, zMin = -21, zMax = -10,
                floor = new Color(0.74f, 0.7f, 0.62f) },
            new Room { name = "Main Corridor", rank = 1, xMin = -26, xMax = 12, zMin = 10, zMax = 15,
                floor = new Color(0.8f, 0.82f, 0.84f), tile = 1f },
            new Room { name = "Server Hall", rank = 2, xMin = -34, xMax = -2, zMin = 16, zMax = 38,
                floor = new Color(0.5f, 0.57f, 0.68f), tile = 1f },
            new Room { name = "Cooling Plant", rank = 2, xMin = -1, xMax = 12, zMin = 16, zMax = 38,
                floor = new Color(0.52f, 0.68f, 0.7f) },
            new Room { name = "Prototype Hangar", rank = 3, xMin = 13, xMax = 43, zMin = -21, zMax = 38,
                floor = new Color(0.6f, 0.56f, 0.6f), tile = 3f },
            // Added in 1.1, north of the Hangar behind a gate.
            new Room { name = "Foundry", rank = 4, xMin = 13, xMax = 43, zMin = 39, zMax = 59,
                floor = new Color(0.47f, 0.38f, 0.33f), tile = 2f },
            // Added in 1.1, north of the Server Hall behind its own door (see FrenzyRoom).
            new Room { name = "Frenzy Room", rank = FrenzyRank, xMin = -30, xMax = -4, zMin = 39, zMax = 57,
                floor = new Color(0.4f, 0.27f, 0.3f), tile = 2f }
        };

        static readonly Door[] LabDoors =
        {
            new Door { rank = 1, xMin = -2, xMax = 2, zMin = 9, zMax = 10 },      // Assembly Lab - Corridor
            new Door { rank = 1, xMin = -13, xMax = -12, zMin = -2, zMax = 2 },   // Assembly Lab - Workshop
            new Door { rank = 1, xMin = -2, xMax = 2, zMin = -10, zMax = -9 },    // Assembly Lab - Storage
            new Door { rank = 1, xMin = -21, xMax = -17, zMin = 9, zMax = 10 },   // Workshop - Corridor
            new Door { rank = 2, xMin = -12, xMax = -8, zMin = 15, zMax = 16 },   // Corridor - Server Hall
            new Door { rank = 2, xMin = -2, xMax = -1, zMin = 25, zMax = 29 },    // Server Hall - Cooling Plant
            new Door { rank = 3, xMin = 12, xMax = 13, zMin = 10, zMax = 15 },    // Corridor - Hangar
            new Door { rank = 3, xMin = 12, xMax = 13, zMin = 25, zMax = 29 },    // Cooling Plant - Hangar
            new Door { rank = 4, xMin = 26, xMax = 30, zMin = 38, zMax = 39, gated = true }, // Hangar - Foundry
            new Door { rank = FrenzyRank, xMin = -15, xMax = -11, zMin = 38, zMax = 39, frenzy = true } // Server Hall - Frenzy Room
        };

        // ---- The factory (1.3, sector 2). The dock is at the origin, in the Loading Bay. ----
        static readonly Zone[] FactoryZones =
        {
            new Zone { name = "Loading Dock", rank = 1, accent = new Color(0.62f, 0.64f, 0.68f) },
            new Zone { name = "Paint Shop", rank = 2, accent = new Color(0.25f, 0.5f, 0.95f) },
            new Zone { name = "Press Hall", rank = 3, accent = new Color(0.95f, 0.35f, 0.7f) },
            new Zone { name = "Assembly Floor", rank = 4, accent = new Color(1f, 0.5f, 0.1f) },
            new Zone { name = "Frenzy Room", rank = FrenzyRank, accent = new Color(0.95f, 0.15f, 0.2f) }
        };

        // The factory's plan (1.3): not the lab's. A wide dock in the middle, a long conveyor hall
        // running west to the paint shop (the Frenzy Room behind it), the press hall across the
        // north, and one tall assembly floor down the whole east side with the sealed exit at its end.
        static readonly Room[] FactoryRooms =
        {
            new Room { name = "Loading Bay", rank = 1, xMin = -13, xMax = 13, zMin = -9, zMax = 8,
                floor = new Color(0.62f, 0.6f, 0.56f), tile = 4f, finish = 1 },
            new Room { name = "Conveyor Line", rank = 1, xMin = -54, xMax = -14, zMin = -6, zMax = 4,
                floor = new Color(0.56f, 0.58f, 0.6f), tile = 1f, finish = 2 },
            new Room { name = "Paint Shop", rank = 2, xMin = -54, xMax = -31, zMin = 5, zMax = 29,
                floor = new Color(0.6f, 0.58f, 0.54f), tile = 6f, finish = 3 },
            new Room { name = "Press Hall", rank = 3, xMin = -30, xMax = 13, zMin = 9, zMax = 34,
                floor = new Color(0.55f, 0.53f, 0.5f), tile = 5f, finish = 1 },
            new Room { name = "Assembly Floor", rank = 4, xMin = 14, xMax = 50, zMin = -9, zMax = 46,
                floor = new Color(0.46f, 0.56f, 0.5f), tile = 6f, finish = 3 },
            new Room { name = "Frenzy Room", rank = FrenzyRank, xMin = -54, xMax = -31, zMin = 30, zMax = 47,
                floor = new Color(0.4f, 0.27f, 0.3f), tile = 1f, finish = 2 }
        };

        static readonly Door[] FactoryDoors =
        {
            new Door { rank = 1, xMin = -14, xMax = -13, zMin = -3, zMax = 1 },   // Loading Bay - Conveyor Line
            new Door { rank = 2, xMin = -46, xMax = -41, zMin = 4, zMax = 5 },    // Conveyor Line - Paint Shop
            new Door { rank = 3, xMin = -31, xMax = -30, zMin = 15, zMax = 20 },  // Paint Shop - Press Hall
            new Door { rank = 4, xMin = 13, xMax = 14, zMin = 25, zMax = 30, gated = true }, // Press Hall - Assembly Floor
            new Door { rank = FrenzyRank, xMin = -45, xMax = -41, zMin = 29, zMax = 30, frenzy = true } // Paint Shop - Frenzy Room
        };

        /// <summary>The sector whose floor plan is loaded (see Load).</summary>
        public static int Sector { get; private set; }

        public static Zone[] Zones = LabZones;
        public static Room[] Rooms = LabRooms;
        public static Door[] Doors = LabDoors;

        public static Room FrenzyRoom => System.Array.Find(Rooms, r => r.rank == FrenzyRank);
        public static Door FrenzyDoor => System.Array.Find(Doors, d => d.frenzy);

        public static readonly List<Placement> Placements = new List<Placement>();

        public const float WallThickness = 1f;

        // ---- Grid ----
        const int Margin = 2;
        static int originX, originZ, cellsX, cellsZ;
        static bool[,] floorCell;
        static bool[,] wallCell;

        public static float MinX => originX;
        public static float MaxX => originX + cellsX;
        public static float MinZ => originZ;
        public static float MaxZ => originZ + cellsZ;

        static Territory()
        {
            Load(Sectors.Current);
        }

        /// <summary>
        /// Loads one sector's floor plan: the lab's (1) or the factory's (2). The map is rebuilt
        /// on every travel, so the bootstrap calls this before it builds anything.
        /// </summary>
        public static void Load(int sector)
        {
            Sector = sector == Sectors.Lab ? Sectors.Lab : Sectors.Factory;
            bool lab = Sector == Sectors.Lab;
            Zones = lab ? LabZones : FactoryZones;
            Rooms = lab ? LabRooms : FactoryRooms;
            Doors = lab ? LabDoors : FactoryDoors;
            GatedDoors = System.Array.FindAll(Doors, d => d.gated || d.frenzy);
            foreach (Door d in Doors) d.locked = false;
            Placements.Clear();

            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            foreach (Room r in Rooms)
            {
                minX = Mathf.Min(minX, r.xMin); maxX = Mathf.Max(maxX, r.xMax);
                minZ = Mathf.Min(minZ, r.zMin); maxZ = Mathf.Max(maxZ, r.zMax);
            }
            originX = Mathf.FloorToInt(minX) - Margin;
            originZ = Mathf.FloorToInt(minZ) - Margin;
            cellsX = Mathf.CeilToInt(maxX) + Margin - originX;
            cellsZ = Mathf.CeilToInt(maxZ) + Margin - originZ;

            floorCell = new bool[cellsX, cellsZ];
            wallCell = new bool[cellsX, cellsZ];
            for (int i = 0; i < cellsX; i++)
            {
                for (int j = 0; j < cellsZ; j++)
                {
                    float cx = originX + i + 0.5f;
                    float cz = originZ + j + 0.5f;
                    foreach (Room r in Rooms)
                        if (cx > r.xMin && cx < r.xMax && cz > r.zMin && cz < r.zMax) floorCell[i, j] = true;
                    foreach (Door d in Doors)
                        if (cx > d.xMin && cx < d.xMax && cz > d.zMin && cz < d.zMax) floorCell[i, j] = true;
                }
            }
            for (int i = 0; i < cellsX; i++)
                for (int j = 0; j < cellsZ; j++)
                    wallCell[i, j] = !floorCell[i, j] && TouchesFloor(i, j);

            if (lab) BuildPlacements();
            else BuildFactoryPlacements();
        }

        static bool TouchesFloor(int i, int j)
        {
            for (int di = -1; di <= 1; di++)
            {
                for (int dj = -1; dj <= 1; dj++)
                {
                    int a = i + di, b = j + dj;
                    if (a >= 0 && b >= 0 && a < cellsX && b < cellsZ && floorCell[a, b]) return true;
                }
            }
            return false;
        }

        /// <summary>Equipment in rows: benches in the workshop, rack aisles, hangar bays.</summary>
        static void BuildPlacements()
        {
            // Assembly Lab: a few terminals along the north wall, either side of the door.
            foreach (float x in new[] { -9f, -6f, 6f, 9f }) Place("Workstation", x, 7.8f, 180f);

            // Workshop: two bench rows facing each other across an aisle.
            foreach (float x in new[] { -23f, -19.5f, -16f })
            {
                Place("Workstation", x, 3.5f, 180f);
                Place("Workstation", x, -3.5f, 0f);
            }

            // Corridor: vending machines against the north wall.
            Place("Vending Machine", -24f, 14.1f, 180f);
            Place("Vending Machine", -21.5f, 14.1f, 180f);
            Place("Vending Machine", 5f, 14.1f, 180f);

            // Server Hall: three rack rows with aisles between, open floor to the east.
            foreach (float z in new[] { 22f, 27f, 32f })
                foreach (float x in new[] { -31f, -28f, -25f, -22f })
                    Place("Server Rack", x, z, 180f);

            // Hangar: test rigs in bays down both long walls, clear of the two doorways,
            // and two at the far end.
            foreach (float z in new[] { -17f, -10f, -3f, 4f, 20f, 33f }) Place("Prototype Rig", 17.5f, z, 90f);
            foreach (float z in new[] { -17f, -10f, -3f, 4f, 11f, 18f, 25f, 32f }) Place("Prototype Rig", 38.5f, z, 270f);
            // The two at the far end stand clear of the Foundry gate between them.
            Place("Prototype Rig", 22.5f, 35f, 180f);
            Place("Prototype Rig", 33.5f, 35f, 180f);
        }

        /// <summary>The factory's equipment rows: dock terminals, rack rows in the Paint Shop, press bays.</summary>
        static void BuildFactoryPlacements()
        {
            // Loading Bay: the dispatch office's terminals on the north wall.
            foreach (float x in new[] { -9f, -6f, 6f, 9f }) Place("Workstation", x, 7.2f, 180f);

            // Conveyor Line: snack machines in the break corner by the dock door.
            Place("Vending Machine", -17f, 3.2f, 180f);
            Place("Vending Machine", -19.5f, 3.2f, 180f);
            Place("Vending Machine", -51f, 3.2f, 180f);

            // Paint Shop: paint stores (control cabinets) in two rows down the west side.
            foreach (float z in new[] { 10f, 14f, 18f, 22f })
                foreach (float x in new[] { -52f, -48.5f })
                    Place("Server Rack", x, z, 90f);

            // Press Hall: robot frames in bays along the north wall and between the presses.
            foreach (float x in new[] { -19f, -12f, -5f, 2f, 9f }) Place("Prototype Rig", x, 31f, 180f);
            foreach (float x in new[] { -22.5f, -15.5f, -8.5f, -1.5f, 5.5f }) Place("Prototype Rig", x, 12.5f, 0f);
        }

        static void Place(string def, float x, float z, float yaw)
        {
            Placements.Add(new Placement { def = def, position = new Vector3(x, 0f, z), yaw = yaw });
        }

        // ---- Queries ----

        public static bool IsWall(float x, float z)
        {
            int i = Mathf.FloorToInt(x) - originX;
            int j = Mathf.FloorToInt(z) - originZ;
            if (i >= 0 && j >= 0 && i < cellsX && j < cellsZ && wallCell[i, j]) return true;
            for (int d = 0; d < GatedDoors.Length; d++)
                if (GatedDoors[d].locked && GatedDoors[d].Contains(x, z)) return true;
            return false;
        }

        static Door[] GatedDoors = new Door[0];

        /// <summary>True while the zone of this rank is shut behind its gate: its machines then leave the robot alone.</summary>
        public static bool Sealed(int rank)
        {
            for (int d = 0; d < GatedDoors.Length; d++)
                if (GatedDoors[d].rank == rank && GatedDoors[d].locked) return true;
            return false;
        }

        /// <summary>
        /// How far a point is from the nearest way into the zone of this rank from a lower one
        /// (its gate, or an open doorway); a long way if there is none.
        /// </summary>
        public static float EntryDistance(int rank, Vector3 p)
        {
            float best = float.MaxValue;
            for (int d = 0; d < Doors.Length; d++)
                if (Doors[d].rank == rank && LeadsUp(Doors[d])) best = Mathf.Min(best, (Doors[d].Center - p).magnitude);
            return best;
        }

        /// <summary>True if one side of the door is a room of a lower rank than the zone it leads into.</summary>
        static bool LeadsUp(Door door)
        {
            Vector3 step = door.InWallAlongX ? new Vector3(0f, 0f, 1.2f) : new Vector3(1.2f, 0f, 0f);
            foreach (Room r in Rooms)
                if (r.rank < door.rank && (r.Contains(door.Center + step) || r.Contains(door.Center - step))) return true;
            return false;
        }

        /// <summary>
        /// True if a wall stands between two points. Doorways are open, so a shot through
        /// one still lands. Used to stop anything attacking through a wall.
        /// </summary>
        public static bool WallBetween(Vector3 a, Vector3 b)
        {
            float dx = b.x - a.x, dz = b.z - a.z;
            int steps = Mathf.CeilToInt(Mathf.Sqrt(dx * dx + dz * dz) / 0.25f);
            for (int s = 1; s < steps; s++)
            {
                float t = (float)s / steps;
                if (IsWall(a.x + dx * t, a.z + dz * t)) return true;
            }
            return false;
        }

        /// <summary>The room a point is in, or the nearest one when it stands in a doorway.</summary>
        public static Room RoomAt(Vector3 p)
        {
            Room best = Rooms[0];
            float bestDist = float.MaxValue;
            foreach (Room r in Rooms)
            {
                float d = r.Distance(p);
                if (d < bestDist) { bestDist = d; best = r; }
            }
            return best;
        }

        public static Zone ZoneOf(int rank)
        {
            foreach (Zone z in Zones)
                if (z.rank == rank) return z;
            return Zones[Zones.Length - 1];
        }

        public static Zone ZoneAt(Vector3 p) => ZoneOf(RoomAt(p).rank);

        /// <summary>A random floor point in one of a rank's rooms, kept off the walls. Bigger rooms get more.</summary>
        public static Vector3 RandomPoint(int rank, float wallMargin)
        {
            float total = 0f;
            foreach (Room r in Rooms)
                if (r.rank == rank) total += r.Area;

            float pick = Random.value * total;
            Room room = null;
            foreach (Room r in Rooms)
            {
                if (r.rank != rank) continue;
                room = r;
                pick -= r.Area;
                if (pick <= 0f) break;
            }
            if (room == null) room = Rooms[0];

            return new Vector3(Random.Range(room.xMin + wallMargin, room.xMax - wallMargin), 0f,
                Random.Range(room.zMin + wallMargin, room.zMax - wallMargin));
        }

        /// <summary>One wall cell and which of its four sides continue as wall.</summary>
        public struct WallCell
        {
            public Vector3 center;
            public bool east, west, north, south; // +X, -X, +Z, -Z
        }

        /// <summary>Every wall cell, for the arena builder to dress with a wall piece each.</summary>
        public static List<WallCell> WallCells()
        {
            var cells = new List<WallCell>();
            for (int i = 0; i < cellsX; i++)
            {
                for (int j = 0; j < cellsZ; j++)
                {
                    if (!wallCell[i, j]) continue;
                    cells.Add(new WallCell
                    {
                        center = new Vector3(originX + i + 0.5f, 0f, originZ + j + 0.5f),
                        east = i + 1 < cellsX && wallCell[i + 1, j],
                        west = i > 0 && wallCell[i - 1, j],
                        north = j + 1 < cellsZ && wallCell[i, j + 1],
                        south = j > 0 && wallCell[i, j - 1]
                    });
                }
            }
            return cells;
        }

        /// <summary>The walls as a small number of boxes (x, z, width, depth), for the arena builder.</summary>
        public static List<Rect> WallBlocks()
        {
            var blocks = new List<Rect>();
            var used = new bool[cellsX, cellsZ];
            for (int j = 0; j < cellsZ; j++)
            {
                for (int i = 0; i < cellsX; i++)
                {
                    if (!wallCell[i, j] || used[i, j]) continue;

                    int w = 1;
                    while (i + w < cellsX && wallCell[i + w, j] && !used[i + w, j]) w++;

                    int h = 1;
                    while (j + h < cellsZ && RowIsFreeWall(used, i, w, j + h)) h++;

                    for (int a = 0; a < w; a++)
                        for (int b = 0; b < h; b++)
                            used[i + a, j + b] = true;
                    blocks.Add(new Rect(originX + i, originZ + j, w, h));
                }
            }
            return blocks;
        }

        static bool RowIsFreeWall(bool[,] used, int i, int w, int j)
        {
            for (int a = 0; a < w; a++)
                if (!wallCell[i + a, j] || used[i + a, j]) return false;
            return true;
        }
    }
}
