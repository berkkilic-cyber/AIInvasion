using System;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// The numbers added in 1.1, read from Resources/Balance/balance.json so they can be
    /// tuned without touching code: the level gap rule, the levels of the old machines, the
    /// new machines (bosses, vaults, wardens and the rest), where they stand, and the
    /// guarded caches.
    /// </summary>
    public static class Balance
    {
        [Serializable]
        public class LevelGap
        {
            /// <summary>Bands of "target level minus robot level", each with the share of damage that lands.</summary>
            public int[] gapAtLeast = { 0, 3, 6, 10, 15 };
            public float[] damageShare = { 1f, 0.7f, 0.4f, 0.15f, 0.05f };
            /// <summary>From this gap the level tag turns yellow, and from dangerGap red.</summary>
            public int stretchGap = 3;
            public int dangerGap = 10;
            /// <summary>Level tags show on machines within this many metres of the robot.</summary>
            public float tagDistance = 11f;
        }

        [Serializable]
        public class NamedLevel
        {
            public string name;
            public int level;
        }

        [Serializable]
        public class Place
        {
            public string def;
            public float x, z, yaw;
        }

        [Serializable]
        public class Cache
        {
            public string room;
            public float x, z;
            public int rank = 1;
            public int pieces = 10;
            public float valueTimes = 4f;
            public float refillSeconds = 180f;
            public string guard;
        }

        [Serializable]
        public class RoomZoom
        {
            public string room;
            public float zoom = 1f;
        }

        /// <summary>The field camera (the dock has its own close view, set in CameraFollow).</summary>
        [Serializable]
        public class CameraView
        {
            /// <summary>How far back the camera stands, as a multiple of the 1.0 view. 1 is the 1.0 view; 1.05 would be 5% further out.</summary>
            public float zoom = 1f;
            /// <summary>Further out again for each form, vacuum first, so a bigger body leaves as much floor in view.</summary>
            public float[] formZoom = { 1f, 1f, 1f, 1f, 1f };
            /// <summary>How far below the middle of the screen the robot sits, as a share of half the screen height.</summary>
            public float belowCentre = 0f;
            /// <summary>About how long any change of zoom takes.</summary>
            public float smoothSeconds = 0.5f;
            /// <summary>On the dock with the upgrade panel folded down (1.3): how far above the middle the robot sits, as a share of half the screen. Distance is unchanged.</summary>
            public float dockFoldedLift = 0.08f;
            /// <summary>Rooms seen from further out (or closer in) than the rest.</summary>
            public RoomZoom[] rooms = new RoomZoom[0];
        }

        /// <summary>
        /// What upgrades and evolving cost. Every array has one entry per form, vacuum first.
        /// A level's price is the stat's first price, times the form's multiplier, times the
        /// growth of every level below it, each at the rate of the form it was bought in.
        /// </summary>
        [Serializable]
        public class Economy
        {
            /// <summary>How much more each Capacity level costs than the one before, while in each form.</summary>
            public float[] capacityGrowth = { 1.18f, 1.18f, 1.18f, 1.18f, 1.18f };
            public float[] rangeGrowth = { 1.18f, 1.18f, 1.18f, 1.18f, 1.18f };
            public float[] speedGrowth = { 1.08f, 1.08f, 1.08f, 1.08f, 1.08f };
            public float[] damageGrowth = { 1.08f, 1.08f, 1.08f, 1.08f, 1.08f };
            /// <summary>Extra multiplier on the levels bought in each form.</summary>
            public float[] formCostMultiplier = { 1f, 1.6f, 4f, 4f, 4f };
            /// <summary>Scrap price of evolving out of each form (one fewer entry than forms).</summary>
            public int[] evolveCosts = { 430, 7600, 90000, 5000000 };
            /// <summary>What one drone finds in an hour away, in minutes of unboosted play (a supply crate is one minute).</summary>
            public float awayMinutesPerHour = 1.5f;
            /// <summary>
            /// Full tanks of scrap in a supply pad crate, per form. A tank is seconds of play
            /// for a Vacuum Unit and minutes for a Humanoid, so one share for all forms paid
            /// the late forms half an hour of scrap per crate. These are about one minute of unboosted play each.
            /// </summary>
            public float[] dropTanks = { 5f, 2f, 0.5f, 0.4f, 0.4f };
            /// <summary>
            /// FORGE A CORE, the dock row of a War Machine with everything at MAX: scrap for the
            /// first memory core, and how much more each one after it costs than the one before.
            /// </summary>
            public int forgeCost = 2500000;
            public float forgeGrowth = 1.15f;
        }

        /// <summary>
        /// The collector drones. Each works by itself: out from the dock, pick up a hold of
        /// scrap, back to the dock, unload into the storage there. What a drone brings in is
        /// set here as scrap per minute, the same in play and while the game is shut.
        /// </summary>
        [Serializable]
        public class DronesConfig
        {
            /// <summary>Scrap one drone brings in per minute of work, per form, vacuum first (before the MEMORY drone upgrades).</summary>
            public float[] scrapPerMinute = { 12f, 50f, 500f, 1150f, 1150f };
            /// <summary>Scrap this close to the robot is the player's: drones leave it alone.</summary>
            public float skipRobotRadius = 7f;
            /// <summary>Metres a second in the air (DRONE SPEED in MEMORY makes them quicker).</summary>
            public float flightSpeed = 7f;
            /// <summary>Pieces a drone picks up before it turns for the dock (POD SIZE in MEMORY adds to it).</summary>
            public int holdPieces = 5;
            /// <summary>How high above the floor a drone flies.</summary>
            public float flightHeight = 2.3f;
            /// <summary>The dip down to a piece, and the pause over the dock while it empties.</summary>
            public float pickupSeconds = 0.35f;
            public float unloadSeconds = 0.8f;
            /// <summary>The dock storage holds this many hours of one drone's work...</summary>
            public float storageHours = 3f;
            /// <summary>...and this many more for each level of STORAGE in MEMORY.</summary>
            public float storageHoursPerLevel = 0.5f;
            /// <summary>The storage never holds more than this share of the next evolution's price, whatever the upgrades. 0 = no cap.</summary>
            public float maxStorageGoalShare = 0.35f;
            /// <summary>Each STORAGE level adds this much to that share, so the upgrade always makes room.</summary>
            public float maxStorageGoalSharePerLevel = 0.03f;
            /// <summary>Away for less than this, the game opens without the welcome-back card.</summary>
            public float awayCardMinSeconds = 600f;
        }

        [Serializable]
        public class KindCount
        {
            public string def;
            public int count;
        }

        /// <summary>
        /// How many hostile machines the ordinary rooms hold. A kind that is not listed keeps
        /// its usual number.
        /// </summary>
        [Serializable]
        public class DensityPreset
        {
            public string name;
            /// <summary>Kinds with random homes: how many of each.</summary>
            public KindCount[] roaming = new KindCount[0];
            /// <summary>Kinds with set spots in "places": how many of those spots are used, in the order listed.</summary>
            public KindCount[] placed = new KindCount[0];
        }

        [Serializable]
        public class Density
        {
            /// <summary>The preset every player gets. Test builds can switch in Settings.</summary>
            public string preset = "medium";
            public DensityPreset[] presets = new DensityPreset[0];
        }

        /// <summary>One kind of machine in the Frenzy Room, built from an existing kind at the room's level.</summary>
        [Serializable]
        public class FrenzyUnit
        {
            /// <summary>The kind it looks and behaves like. For "boss" this is ignored: the rotation decides.</summary>
            public string def;
            /// <summary>"", "vault" or "boss".</summary>
            public string role = "";
            public int count = 1;
            /// <summary>How many levels under the room's level it is.</summary>
            public int levelBelow;
            /// <summary>Seconds one arm of a robot of its level needs to destroy it (from the front, for a vault).</summary>
            public float seconds = 3f;
            /// <summary>Share of the health of a robot of its level that one of its hits takes.</summary>
            public float hitShare = 0.03f;
            /// <summary>Paid into the wallet when it is destroyed, in full tanks. 0: nothing.</summary>
            public float rewardTanks;
        }

        [Serializable]
        public class Frenzy
        {
            /// <summary>The room's first level is the robot's level less this, when the robot first reaches the door, and never below startLevel.</summary>
            public int startLevel = 12;
            public int startBelowRobot = 2;
            /// <summary>Levels added each time the room is cleared.</summary>
            public int levelStep = 1;
            public FrenzyUnit[] units = new FrenzyUnit[0];
            /// <summary>The bosses, in the order they take their turn.</summary>
            public string[] bosses = new string[0];
            /// <summary>Paid on clearing the room, in full tanks, and the golden crate that comes with it.</summary>
            public float clearTanks = 2f;
            public float crateTanks = 1f;
            /// <summary>
            /// What the scrap a machine drops in here is worth, against the same piece outside. It
            /// lies in gold, takes one slot each, and is carried, banked and lost like any other load.
            /// </summary>
            public float dropFactor = 1.1f;
        }

        [Serializable]
        /// <summary>
        /// The shop's switches and sizes. A product switched off here is not asked of the store
        /// and never shown; the game plays the same without it.
        /// </summary>
        public class ShopConfig
        {
            public bool doubleScrap = true;
            public bool coresSmall = true, coresMedium = true, coresLarge = true;
            public bool offerHackedVacuum = true, offerQuadruped = true, offerHumanoid = true;
            public bool vault = true;
            /// <summary>Memory cores in the small, medium and large pack.</summary>
            public int[] coresInPack = { 5, 15, 40 };
            /// <summary>Memory cores in the Hacked Vacuum, Quadruped and Humanoid offer.</summary>
            public int[] offerCores = { 3, 5, 8 };
            /// <summary>Scrap in the Hacked Vacuum, Quadruped and Humanoid offer, in minutes of unboosted play at the robot's form.</summary>
            public float[] offerScrapMinutes = { 30f, 60f, 120f };
            /// <summary>The share of every banked load (its plain value) that also goes into the vault.</summary>
            public float vaultShare = 0.25f;
            /// <summary>What the vault holds when full, in minutes of unboosted play.</summary>
            public float vaultMinutes = 90f;
        }

        /// <summary>
        /// What a supply drop's scrap crate pays: the scrap the player earned in their best
        /// recent stretch of play, so it keeps pace with them, and never less than a floor.
        /// </summary>
        [Serializable]
        public class SupplyDropConfig
        {
            /// <summary>The stretch of active play a drop is worth, in minutes: the best such stretch in the history pays.</summary>
            public int windowMinutes = 4;
            /// <summary>A drop never pays less than this many full tanks.</summary>
            public float floorTanks = 2f;
            /// <summary>How many minutes of active play "recent" covers.</summary>
            public int historyMinutes = 60;
            /// <summary>Above 0: a drop never pays more than this share of the next evolution's price (the floor still applies). 0 = no cap.</summary>
            public float maxGoalShare = 0.08f;
            /// <summary>The pad's first crate after a launch, when no wait is left over from the last one taken.</summary>
            public float padFirstSeconds = 60f;
            /// <summary>The pad's wait after a crate is taken. Carries over between launches, in real time.</summary>
            public float padWaitSeconds = 720f;
            /// <summary>The first flash offer after a launch, when no gap is left over: somewhere between these two.</summary>
            public float flashFirstMinSeconds = 150f, flashFirstMaxSeconds = 270f;
            /// <summary>The gap after a flash offer, somewhere between these two. Carries over between launches, in real time.</summary>
            public float flashMinGapSeconds = 600f, flashMaxGapSeconds = 900f;
        }

        /// <summary>The daily streak: a bonus on all scrap earned that grows with each day the game is opened. In percent.</summary>
        [Serializable]
        public class StreakConfig
        {
            /// <summary>What each day opened adds.</summary>
            public int percentPerDay = 1;
            /// <summary>The bonus never goes above this.</summary>
            public int maxPercent = 30;
            /// <summary>What each missed day takes away. The bonus never goes below 0.</summary>
            public int lossPerMissedDay = 3;
        }

        /// <summary>Sectors (1.3): what a finished sector gives in every sector.</summary>
        [Serializable]
        public class SectorsConfig
        {
            /// <summary>Each sector finished (final form reached) adds this much scrap, in percent, everywhere.</summary>
            public int clearedBonusPercent = 25;
            /// <summary>The factory's numbers (sector 2).</summary>
            public SectorEconomy factory = new SectorEconomy();
        }

        /// <summary>
        /// One sector's economy and map spots (1.3). Upgrade and arm prices are the lab's times
        /// costScale, scrap and prizes the lab's times incomeScale, so with both equal a sector
        /// plays at the lab's pace with bigger numbers.
        /// </summary>
        [Serializable]
        public class SectorEconomy
        {
            public float costScale = 8f;
            public float incomeScale = 8f;
            /// <summary>The Evolve prices in this sector. Empty: the lab's times costScale.</summary>
            public int[] evolveCosts = new int[0];
            /// <summary>Wardens and fixed machines, like the root "places" in the lab.</summary>
            public Place[] places = new Place[0];
            /// <summary>Guarded caches, like the root "caches" in the lab.</summary>
            public Cache[] caches = new Cache[0];
            /// <summary>The Frenzy Room's boss rotation in this sector, like frenzy.bosses in the lab.</summary>
            public string[] frenzyBosses = new string[0];
            /// <summary>What the lab's machines are called here (shown names only: saves and analytics keep the lab names).</summary>
            public Rename[] names = new Rename[0];
            /// <summary>Models the lab's machines wear here (1.3): the factory's own scrap sources in place of lab furniture.</summary>
            public Remodel[] models = new Remodel[0];
            /// <summary>Paint for the machines' shared materials here (1.3), so the lab's robots come in factory colours. Rank tints are kept.</summary>
            public Repaint[] paint = new Repaint[0];
        }

        [System.Serializable]
        public class Remodel
        {
            public string from;
            /// <summary>Path under Resources/Models.</summary>
            public string model;
            /// <summary>Where its health bar sits, in metres before the machine's size.</summary>
            public float height;
        }

        [System.Serializable]
        public class Repaint
        {
            /// <summary>A model material by name, e.g. RAI_Body.</summary>
            public string material;
            public Color color;
        }

        [System.Serializable]
        public class Rename
        {
            public string from;
            public string to;
        }

        /// <summary>One story log (1.3): its id (text is story.&lt;id&gt;.title/.text/.hint in Strings) and what unlocks it.</summary>
        [Serializable]
        public class StoryLogDef
        {
            public string id;
            /// <summary>The sector whose progress it follows: 1 (or 0, absent) the lab, 2 the factory (1.3).</summary>
            public int sector;
            /// <summary>"boot", "enter" (the sector reached), "form" (value: form index, 1 = Hacked Vacuum), "boss" (value: boss name), "cores" (value: cores earned), "exit".</summary>
            public string trigger;
            public string value;
        }

        /// <summary>Story logs and the exit door finale (1.3). Times in seconds.</summary>
        [Serializable]
        public class StoryConfig
        {
            /// <summary>How long a new log stays up.</summary>
            public float logSeconds = 7f;
            /// <summary>How long a plain story line (the exit lines, the recovered-memory line) stays up.</summary>
            public float lineSeconds = 4.5f;
            /// <summary>The pause between two queued lines.</summary>
            public float gapSeconds = 1.5f;
            /// <summary>The first log comes this long after the tracking and consent prompts are over.</summary>
            public float bootDelaySeconds = 3f;
            /// <summary>How long the exit door takes to open.</summary>
            public float doorOpenSeconds = 1.5f;
            /// <summary>False until the factory sector exists: the open door then says "next update".</summary>
            public bool factoryAvailable = false;
            /// <summary>False until the military base exists: the factory's exit stays shut and says "next update" (1.3).</summary>
            public bool militaryAvailable = false;
            /// <summary>The logs, in the order the LOGS list shows them.</summary>
            public StoryLogDef[] logs = new StoryLogDef[0];
            /// <summary>The short films (1.3).</summary>
            public StoryScenesConfig scenes = new StoryScenesConfig();
        }

        /// <summary>The story scenes (1.3): the wake-up, evolutions, boss entrances and so on. Each length is in seconds.</summary>
        [Serializable]
        public class StoryScenesConfig
        {
            /// <summary>False plays none of them: the game is then as it was before scenes.</summary>
            public bool enabled = true;
            public float openingSeconds = 26f, evolveSeconds = 4f, bossSeconds = 3.4f, copiesSeconds = 6.5f, sixSeconds = 8f, exitSeconds = 12f, deliverySeconds = 10f, armySeconds = 10f;
            /// <summary>A tap skips a scene, but not in its first moment, so the tap that started it doesn't.</summary>
            public float skipAfterSeconds = 0.6f;
            /// <summary>The pause between a boss falling (or the first core) and the scene about it.</summary>
            public float afterSeconds = 1.4f;
            /// <summary>How much of the music is left under a scene. The opening plays without any until the title.</summary>
            public float musicLevel = 0.3f;
            /// <summary>Copies 1 to 6, in order: the number over each boss's door.</summary>
            public string[] copies = { "Foreman", "Forklift", "Gatekeeper", "Mainframe", "Chiller", "Prototype Zero" };
        }

        /// <summary>How a hit and a kill feel. Looks and sound only: nothing here changes damage.</summary>
        [Serializable]
        public class FeelConfig
        {
            /// <summary>Frames a machine shows white when hit.</summary>
            public int hitFlashFrames = 2;
            /// <summary>How far a hit squashes a machine (0.1 = 10%), and how long it takes to spring back.</summary>
            public float squash = 0.1f;
            public float squashSeconds = 0.22f;
            /// <summary>The killing blow: how many pieces fly off.</summary>
            public int debrisPieces = 8;
            /// <summary>How far the pitch of a hit and of a kill wanders from play to play (0.12 = 12% either way).</summary>
            public float hitPitchSpread = 0.12f, killPitchSpread = 0.15f;
        }

        /// <summary>Local notifications: when they may fire, and what a player who comes back after a long time is given.</summary>
        [Serializable]
        public class NotificationsConfig
        {
            /// <summary>No more than this many on any one day.</summary>
            public int maxPerDay = 2;
            /// <summary>None from this hour to that hour, local time.</summary>
            public float quietFromHour = 22f, quietToHour = 9f;
            /// <summary>None until the player has been out of the game this long.</summary>
            public float minHoursAfterPlay = 2f;
            /// <summary>Two never closer together than this.</summary>
            public float minGapMinutes = 60f;
            /// <summary>The Frenzy Room calls after this long away (it has no clock of its own). 0 = never.</summary>
            public float frenzyHours = 0f;
            /// <summary>Hours away before each comeback notification, and the gift each brings, in full tanks.</summary>
            public float[] comebackHours = { 24f, 72f };
            public float[] comebackGiftTanks = { 1f, 3f };
        }

        [Serializable]
        public class Root
        {
            public ShopConfig shop = new ShopConfig();
            public Economy economy = new Economy();
            public DronesConfig drones = new DronesConfig();
            public SupplyDropConfig supplyDrop = new SupplyDropConfig();
            public StreakConfig streak = new StreakConfig();
            public StoryConfig story = new StoryConfig();
            public SectorsConfig sectors = new SectorsConfig();
            public NotificationsConfig notifications = new NotificationsConfig();
            public FeelConfig feel = new FeelConfig();
            public Density density = new Density();
            public Frenzy frenzy = new Frenzy();
            public CameraView camera = new CameraView();
            public LevelGap levelGap = new LevelGap();
            public NamedLevel[] levels = new NamedLevel[0];
            /// <summary>A boss pays its reward in full the first time and this share of it after that.</summary>
            public float bossRepeatShare = 0.25f;
            /// <summary>
            /// Nothing hostile makes its home within this many metres of a way into its zone from a
            /// lower one, so a doorway is a place to look in from and back out of, and the machines
            /// of the next zone do not come through it at a robot that has not gone in.
            /// </summary>
            public float entryClear = 12f;
            /// <summary>A goal a player had already passed before goals existed is marked done for this share of its reward.</summary>
            public float goalCatchUpShare = 0.1f;
            public Color guardedColor = new Color(0.2f, 0.95f, 0.6f);
            public EnemyDef[] enemies = new EnemyDef[0];
            public Place[] places = new Place[0];
            public Cache[] caches = new Cache[0];
            /// <summary>A mission's golden crate is worth this many times its plain scrap; no reward is below the minimum.</summary>
            public float missionGoldenTimes = 2f;
            public int missionMinScrap = 25;
            public Missions.Def[] dailies = new Missions.Def[0];
            public Missions.Def[] goals = new Missions.Def[0];
        }

        static Root data;

        /// <summary>The economy of the sector being played, or null in the lab.</summary>
        public static SectorEconomy SectorNumbers => Sectors.InLab ? null : Data.sectors.factory;
        /// <summary>Prices in this sector, against the lab's.</summary>
        public static float CostScale => SectorNumbers != null ? SectorNumbers.costScale : 1f;
        /// <summary>Scrap and prizes in this sector, against the lab's.</summary>
        public static float IncomeScale => SectorNumbers != null ? SectorNumbers.incomeScale : 1f;
        /// <summary>The fixed spots (wardens, smelters) of the map being played.</summary>
        public static Place[] Places => SectorNumbers != null ? SectorNumbers.places : Data.places;
        /// <summary>The guarded caches of the map being played.</summary>
        public static Cache[] Caches => SectorNumbers != null ? SectorNumbers.caches : Data.caches;
        /// <summary>A machine's name as shown in the sector being played (1.3): the factory renames the lab's machines.</summary>
        public static string ShownName(string name)
        {
            if (SectorNumbers == null || SectorNumbers.names == null) return name;
            foreach (Rename r in SectorNumbers.names)
                if (r != null && r.from == name && !string.IsNullOrEmpty(r.to)) return r.to;
            return name;
        }

        /// <summary>The model a machine wears in the sector being played (1.3), or null for its own.</summary>
        public static Remodel ModelIn(string name)
        {
            if (SectorNumbers == null || SectorNumbers.models == null) return null;
            foreach (Remodel r in SectorNumbers.models)
                if (r != null && r.from == name && !string.IsNullOrEmpty(r.model)) return r;
            return null;
        }

        /// <summary>The sector's paint for the machines' shared materials (1.3). Empty in the lab.</summary>
        public static Repaint[] SectorPaint => SectorNumbers != null && SectorNumbers.paint != null ? SectorNumbers.paint : new Repaint[0];

        /// <summary>The Frenzy Room's boss rotation in the sector being played.</summary>
        public static string[] FrenzyBosses => SectorNumbers != null && SectorNumbers.frenzyBosses != null && SectorNumbers.frenzyBosses.Length > 0
            ? SectorNumbers.frenzyBosses : Data.frenzy.bosses;
        /// <summary>The Evolve prices of the sector being played.</summary>
        public static int[] EvolveCosts
        {
            get
            {
                int[] lab = Data.economy.evolveCosts;
                SectorEconomy s = SectorNumbers;
                if (s == null) return lab;
                if (s.evolveCosts != null && s.evolveCosts.Length > 0) return s.evolveCosts;
                var scaled = new int[lab.Length];
                for (int i = 0; i < lab.Length; i++) scaled[i] = Mathf.RoundToInt(lab[i] * s.costScale);
                return scaled;
            }
        }

        public static Root Data
        {
            get
            {
                if (data == null) Load();
                return data;
            }
        }

        static void Load()
        {
            TextAsset text = Resources.Load<TextAsset>("Balance/balance");
            if (text != null)
            {
                try
                {
                    data = JsonUtility.FromJson<Root>(text.text);
                }
                catch (Exception e)
                {
                    Debug.LogError("balance.json could not be read: " + e.Message);
                }
            }
            else Debug.LogError("Resources/Balance/balance.json is missing.");

            if (data == null) data = new Root();
            if (data.levelGap == null) data.levelGap = new LevelGap();
            if (data.levels == null) data.levels = new NamedLevel[0];
            if (data.enemies == null) data.enemies = new EnemyDef[0];
            if (data.places == null) data.places = new Place[0];
            if (data.caches == null) data.caches = new Cache[0];
            if (data.dailies == null) data.dailies = new Missions.Def[0];
            if (data.goals == null) data.goals = new Missions.Def[0];
            if (data.economy == null) data.economy = new Economy();
            if (data.story == null) data.story = new StoryConfig();
            if (data.sectors == null) data.sectors = new SectorsConfig();
            if (data.story.logs == null) data.story.logs = new StoryLogDef[0];
            if (data.story.scenes == null) data.story.scenes = new StoryScenesConfig();
            if (data.story.scenes.copies == null) data.story.scenes.copies = new string[0];
            if (data.density == null) data.density = new Density();
            if (data.density.presets == null) data.density.presets = new DensityPreset[0];
            if (data.frenzy == null) data.frenzy = new Frenzy();
            if (data.frenzy.units == null) data.frenzy.units = new FrenzyUnit[0];
            if (data.frenzy.bosses == null) data.frenzy.bosses = new string[0];

            foreach (EnemyDef def in data.enemies)
            {
                // A share or multiplier left out of the file means "no effect", not zero.
                if (def.frontShare <= 0f) def.frontShare = 1f;
                if (def.rearTimes <= 0f) def.rearTimes = 1f;
                if (def.size <= 0f) def.size = 1f;
                if (def.respawnDelay <= 0f) def.respawnDelay = 20f;
                if (def.kind == null) def.kind = "";
                if (def.model == null) def.model = "";
            }
        }

        /// <summary>The robot's level: the average of its four stat levels.</summary>
        public static int RobotLevel => PlayerStats.Instance != null ? PlayerStats.Instance.RobotLevel : 0;

        /// <summary>How much of the robot's damage lands on a target this many levels above it.</summary>
        public static float DamageShare(int gap)
        {
            LevelGap g = Data.levelGap;
            float share = 1f;
            for (int i = 0; i < g.gapAtLeast.Length && i < g.damageShare.Length; i++)
                if (gap >= g.gapAtLeast[i]) share = g.damageShare[i];
            return share;
        }

        public static int LevelOf(string name)
        {
            foreach (NamedLevel l in Data.levels)
                if (l.name == name) return l.level;
            return 0;
        }

        /// <summary>A name as it is written in save keys and statistics: lowercase, underscores.</summary>
        public static string Id(string name)
        {
            return name.ToLowerInvariant().Replace(' ', '_');
        }

        // ---- How full the ordinary rooms are ----

        /// <summary>
        /// The density in use: the one named in balance.json, for everyone. (Builds before
        /// 1.1.0 (12) let a test build pick another in Settings; that switch is gone.)
        /// </summary>
        public static DensityPreset ActiveDensity
        {
            get
            {
                foreach (DensityPreset p in Data.density.presets)
                    if (p.name == Data.density.preset) return p;
                return new DensityPreset { name = "night" };
            }
        }

        static int CountIn(KindCount[] list, string def, int otherwise)
        {
            if (list != null)
                foreach (KindCount k in list)
                    if (k.def == def) return k.count;
            return otherwise;
        }

        /// <summary>How many random homes a kind gets under the active preset.</summary>
        public static int RoamingCount(EnemyDef def) => CountIn(ActiveDensity.roaming, def.name, def.count);

        /// <summary>How many of a kind's set spots are used under the active preset.</summary>
        public static int PlacedLimit(string def) => CountIn(ActiveDensity.placed, def, int.MaxValue);

        // ---- What has been beaten, kept between runs ----

        static string BossKey => Sectors.Key("rogueai.boss."); // per sector (1.3)

        public static int BossDefeats(string name) => PlayerPrefs.GetInt(BossKey + Id(name), 0);

        /// <summary>Defeats of a boss in a given sector, wherever the robot is now.</summary>
        public static int BossDefeatsIn(int sector, string name) => PlayerPrefs.GetInt(SectorLogic.KeyFor(sector, "rogueai.boss.") + Id(name), 0);

        public static void CountBossDefeat(string name)
        {
            PlayerPrefs.SetInt(BossKey + Id(name), BossDefeats(name) + 1);
            PlayerPrefs.Save();
        }

        /// <summary>Erase Progress (a testing tool) clears these along with the rest.</summary>
        public static void ResetProgress()
        {
            foreach (EnemyDef def in Data.enemies)
                if (def.IsBoss) PlayerPrefs.DeleteKey(BossKey + Id(def.name));
            Missions.ResetAll();
            FrenzyRoom.ResetProgress();
            Story.ResetProgress();
            PlayerPrefs.Save();
        }
    }
}
