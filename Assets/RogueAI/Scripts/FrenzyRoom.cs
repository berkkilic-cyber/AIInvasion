using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// The Frenzy Room: one room north of the Server Hall, packed with machines, vaults and
    /// a boss, all built at the room's level from kinds that exist elsewhere.
    ///
    /// Its door is shut. Walking up to it shows a card with the room's level against the
    /// robot's and the stake: destroyed inside, the scrap on board is lost for good. The
    /// robot can walk out at any time. Nothing comes back until the room is cleared: what was
    /// destroyed stays destroyed, and the vaults and the boss keep their damage, between
    /// visits and between launches. Clearing it pays scrap and a golden crate, then the room
    /// fills again one level higher with the next boss in the rotation.
    ///
    /// Two numbers, never both called "level": the STAGE counts clears (stage 1 is the first
    /// room), and the machines' LEVEL is what their tags show. The level follows the robot:
    /// while nothing in the room has been destroyed it is one below the robot's, set again at
    /// every entry; once a fight is under way it stays; after a clear the next room is the
    /// higher of one more than the last and one below the robot's.
    ///
    /// The numbers are in Resources/Balance/balance.json ("frenzy").
    /// </summary>
    public class FrenzyRoom : MonoBehaviour
    {
        public static FrenzyRoom Instance { get; private set; }

        static string LevelKey => Sectors.Key("rogueai.frenzy.level"); // per sector (1.3)     // the room's level; 0 until the robot first comes near
        static string BestKey => Sectors.Key("rogueai.frenzy.best"); // per sector (1.3)       // the highest level cleared (statistics only)
        static string BestStageKey => Sectors.Key("rogueai.frenzy.beststage"); // per sector (1.3) // the highest stage cleared
        static string ClearsKey => Sectors.Key("rogueai.frenzy.clears"); // per sector (1.3)   // times cleared: picks the boss
        static string StateKey => Sectors.Key("rogueai.frenzy.state"); // per sector (1.3)     // each machine's share of health left, in order
        static string VisitsKey => Sectors.Key("rogueai.frenzy.visits"); // per sector (1.3)   // times entered at this level
        static string SecondsKey => Sectors.Key("rogueai.frenzy.seconds"); // per sector (1.3) // time spent inside at this level

        const float CardDistance = 3.4f;   // the card comes up this close to the shut door
        const float CloseAgain = 7f;       // opened but not entered: it shuts when the robot is this far off
        const float WakeDistance = 24f;    // the machines exist only while the robot is this near the door
        const float SleepDistance = 36f;
        const float RefillDistance = 10f;  // a cleared room fills again once the robot is this far outside
        const float DoorClear = 7f;        // nothing stands this close to the door inside
        const float BarrierHeight = 1.5f;

        class Unit
        {
            public EnemyDef def;
            public Vector3 home;
            public float yaw;
            public bool keepsDamage; // vaults and the boss
            public float share = 1f; // health left: 1 untouched, 0 destroyed
            public Enemy enemy;
        }

        readonly List<Unit> units = new List<Unit>();
        Territory.Room room;
        Territory.Door door;
        GameObject barrier;

        bool awake;      // the machines are in the scene
        bool open;       // the door is unlocked
        bool inside;
        bool declined;   // "not now": no card until the robot has stepped away
        bool cleared;    // waiting for the robot to leave before the next level moves in
        bool frozen;
        float scaleBefore = 1f;
        string leaveReason;
        int scrapLost;

        // This visit, and the frame rate while inside (for the statistics).
        float visitStart;
        int visitKills;
        int frames, secondFrames, slowestSecond;
        float frameTime, secondTime;

        // ---------- What the HUD and the rest of the game ask ----------

        /// <summary>True for a point on the Frenzy Room's floor.</summary>
        public static bool Contains(Vector3 p)
        {
            Territory.Room r = Territory.FrenzyRoom;
            return r != null && r.Contains(p);
        }

        /// <summary>The entry card is on screen and the game is waiting for an answer.</summary>
        public bool CardUp { get; private set; }
        public bool Inside => inside;
        public bool Cleared => cleared;
        public int Level => PlayerPrefs.GetInt(LevelKey, 0);
        public static int Best => PlayerPrefs.GetInt(BestKey, 0);
        /// <summary>The stage on offer: 1 for a room never cleared, one more after each clear.</summary>
        public static int Stage => PlayerPrefs.GetInt(ClearsKey, 0) + 1;
        /// <summary>The highest stage cleared. A save from before stages has cleared as many as its clears.</summary>
        public static int BestStage => Mathf.Max(PlayerPrefs.GetInt(BestStageKey, 0), PlayerPrefs.GetInt(ClearsKey, 0));

        // ---- The card shown when the room is cleared ----
        public bool ClearCardUp { get; private set; }
        public int ClearedStage { get; private set; }
        public int ClearReward { get; private set; }   // scrap and golden crate together, already paid
        public int NextLevel { get; private set; }
        public bool ClearDoubled { get; private set; }

        /// <summary>What clearing the room pays right now: the scrap and the golden crate together.</summary>
        public static int RewardOnOffer
        {
            get
            {
                PlayerStats stats = PlayerStats.Instance;
                Balance.Frenzy cfg = Balance.Data.frenzy;
                int tank = stats != null ? stats.RewardTankValue : 0;
                return Mathf.Max(Balance.Data.missionMinScrap, Mathf.RoundToInt(tank * cfg.clearTanks * Memory.FrenzyPay)) + SupplyDrop.GoldenAmount(cfg.crateTanks * Memory.FrenzyPay);
            }
        }

        public void CloseClearCard()
        {
            if (!ClearCardUp) return;
            ClearCardUp = false;
            HideCard();
        }

        /// <summary>The clear reward once more, for an ad (or at once with the Ad-Free Pass).</summary>
        public void DoubleClear()
        {
            if (!ClearCardUp || ClearDoubled || Ads.Instance == null || !Ads.Available) return;
            int amount = ClearReward;
            ClearCardUp = false;
            HideCard();
            Ads.Instance.Watch(() =>
            {
                ClearDoubled = true;
                if (Wallet.Instance != null) Wallet.Instance.Add(amount);
                Hud.Log("Frenzy reward doubled. +" + amount.ToString("N0") + " scrap.");
            }, "frenzy_clear");
        }
        public string BossName
        {
            get
            {
                string[] bosses = Balance.FrenzyBosses; // per sector (1.3)
                return bosses.Length == 0 ? "" : bosses[PlayerPrefs.GetInt(ClearsKey, 0) % bosses.Length];
            }
        }
        public int Total => units.Count;
        /// <summary>The boss still stands (false once it is destroyed, until the room is cleared and refilled).</summary>
        public bool BossLeft
        {
            get
            {
                for (int i = 0; i < units.Count; i++)
                    if (units[i].def != null && units[i].def.IsBoss && units[i].share > 0f) return true;
                return false;
            }
        }
        public int Left
        {
            get
            {
                int n = 0;
                for (int i = 0; i < units.Count; i++)
                    if (units[i].share > 0f) n++;
                return n;
            }
        }

        public void Accept()
        {
            HideCard();
            open = true;
            Sfx.Play(Sfx.Id.Evolve);
        }

        public void Decline()
        {
            HideCard();
            declined = true;
        }

        /// <summary>Told by the robot when it is destroyed inside, with what its tank was worth.</summary>
        /// <summary>Second Chance (MEMORY) gets the robot up once in each visit.</summary>
        public static bool SecondChanceUsed;
        /// <summary>"Watch ad to keep your load" is offered once in each visit.</summary>
        public static bool KeepLoadUsed;

        public static void Destroyed(int lost)
        {
            if (Instance == null) return;
            Instance.leaveReason = "destroyed";
            Instance.scrapLost = lost;
        }

        /// <summary>Erase Progress (a testing tool): back to a room nobody has seen.</summary>
        public static void ResetProgress()
        {
            foreach (string key in new[] { LevelKey, BestKey, BestStageKey, ClearsKey, StateKey, VisitsKey, SecondsKey }) PlayerPrefs.DeleteKey(key);
            if (Instance != null) Instance.Sleep(false);
        }

        // ---------- Life ----------

        void Awake()
        {
            Instance = this;
            room = Territory.FrenzyRoom;
            door = Territory.FrenzyDoor;
        }

        void Start()
        {
            if (room == null || door == null)
            {
                enabled = false;
                return;
            }
            BuildBarrier();
            if (PlayerHealth.Instance != null) PlayerHealth.Instance.Died += () => { if (inside && leaveReason == null) leaveReason = "destroyed"; };
        }

        void OnDestroy()
        {
            if (frozen) Time.timeScale = scaleBefore;
            if (door != null) door.locked = false;
            if (Instance == this) Instance = null;
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) Save();
        }

        void OnApplicationQuit()
        {
            Save();
        }

        void BuildBarrier()
        {
            float span = door.InWallAlongX ? door.xMax - door.xMin : door.zMax - door.zMin;
            Color accent = Territory.ZoneOf(door.rank).accent;

            barrier = new GameObject("Frenzy gate");
            barrier.transform.SetParent(transform, false);
            barrier.transform.position = door.Center;
            barrier.transform.rotation = Quaternion.Euler(0f, door.InWallAlongX ? 0f : 90f, 0f);
            var box = barrier.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, BarrierHeight * 0.5f, 0f);
            box.size = new Vector3(span, BarrierHeight, 0.6f);

            int cells = Mathf.RoundToInt(span);
            for (int i = 0; i < cells; i++)
            {
                float x = i + 0.5f - cells * 0.5f;
                GameObject panel = ModelLibrary.Spawn("Models/Building/GatePanel", barrier.transform, accent);
                if (panel != null)
                {
                    panel.transform.localPosition = new Vector3(x, 0f, 0f);
                    continue;
                }
                MaterialFactory.Prim(PrimitiveType.Cube, barrier.transform, new Vector3(x, BarrierHeight * 0.5f, 0f),
                    new Vector3(0.92f, BarrierHeight, 0.18f), new Color(0.2f, 0.21f, 0.25f));
                MaterialFactory.Prim(PrimitiveType.Cube, barrier.transform, new Vector3(x, BarrierHeight * 0.62f, 0f),
                    new Vector3(0.94f, 0.16f, 0.22f), accent);
            }
            door.locked = true;
        }

        void Update()
        {
            Collector robot = Collector.Instance;
            PlayerStats stats = PlayerStats.Instance;
            if (robot == null || stats == null) return;

            Vector3 p = robot.transform.position;
            Vector3 toDoor = door.Center - p;
            toDoor.y = 0f;
            float distance = toDoor.magnitude;
            bool onFloor = room.Contains(p);

            // The machines are only in the scene while the robot is about.
            if (!awake && (onFloor || distance < WakeDistance)) Wake(stats);
            else if (awake && !onFloor && !inside && distance > SleepDistance) Sleep(true);

            // In and out. A step into the doorway and back is not a visit.
            if (!inside && onFloor && p.z > room.zMin + 0.6f) Enter(stats);
            else if (inside && !onFloor && (p.z < door.zMin - 0.4f || distance > CloseAgain)) Leave(stats);

            if (inside) CountFrame();

            // A cleared room fills again behind the robot's back.
            if (cleared && !inside && distance > RefillDistance)
            {
                cleared = false;
                if (awake) Wake(stats);
            }

            // The door: shut unless the player chose to go in, and open for as long as the robot is inside.
            if (inside) open = true;
            else if (open && distance > CloseAgain) open = false;
            if (declined && distance > CardDistance + 2.5f) declined = false;

            door.locked = !open;
            if (barrier.activeSelf != door.locked) barrier.SetActive(door.locked);

            if (ClearCardUp) return; // the clear card is up: it closes itself by its buttons

            bool wanted = !open && !inside && !declined && awake && distance < CardDistance && p.z < door.zMin + 0.1f
                && (Ads.Instance == null || !Ads.Instance.Modal) && PlayerHealth.Instance != null && !PlayerHealth.Instance.Down;
            if (wanted && !CardUp)
            {
                // An untouched room meets the robot as it is now, not as it was when it first passed the door.
                if (SettleLevel(stats)) Wake(stats);
                ShowCard();
            }
            else if (!wanted && CardUp) HideCard();
        }

        void ShowCard()
        {
            CardUp = true;
            if (!frozen)
            {
                frozen = true;
                scaleBefore = Time.timeScale > 0f ? Time.timeScale : 1f;
                Time.timeScale = 0f;
            }
        }

        void HideCard()
        {
            CardUp = false;
            if (frozen)
            {
                frozen = false;
                Time.timeScale = scaleBefore;
            }
        }

        // ---------- The machines ----------

        /// <summary>Puts the room's machines in the scene as they were left.</summary>
        void Wake(PlayerStats stats)
        {
            RemoveMachines();
            awake = true;

            SettleLevel(stats);
            BuildUnits(stats);
            LoadState();
            for (int i = 0; i < units.Count; i++)
                if (units[i].share > 0f) SpawnUnit(units[i]);
        }

        /// <summary>
        /// The level rule for a room where nothing has been destroyed yet: one below the
        /// robot's. A room with a fight under way keeps its level. Returns true if it changed.
        /// This also puts right a save whose room was fixed at a low level the first time
        /// the robot walked past its door.
        /// </summary>
        bool SettleLevel(PlayerStats stats)
        {
            if (inside || cleared) return false;
            // A room with no level on record cannot have a fight under way, whatever its state says.
            if (Level > 0 && !Untouched) return false;
            int wanted = Mathf.Max(1, stats.RobotLevel - Mathf.Max(0, Balance.Data.frenzy.startBelowRobot));
            if (wanted == Level) return false;
            PlayerPrefs.SetInt(LevelKey, wanted);
            PlayerPrefs.DeleteKey(StateKey); // any dents in a vault belong to the old level
            PlayerPrefs.DeleteKey(VisitsKey);
            PlayerPrefs.DeleteKey(SecondsKey);
            PlayerPrefs.Save();
            return true;
        }

        /// <summary>True while every machine of this stage still stands.</summary>
        bool Untouched
        {
            get
            {
                foreach (string part in PlayerPrefs.GetString(StateKey, "").Split(','))
                    if (float.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out float share) && share <= 0f) return false;
                for (int i = 0; i < units.Count; i++)
                    if (units[i].share <= 0f) return false;
                return true;
            }
        }

        /// <summary>Takes the machines out of the scene, remembering how each one stands.</summary>
        void Sleep(bool keep)
        {
            if (keep) Save();
            RemoveMachines();
            units.Clear();
            awake = false;
            cleared = false;
        }

        void RemoveMachines()
        {
            for (int i = 0; i < units.Count; i++)
            {
                if (units[i].enemy != null) Destroy(units[i].enemy.gameObject);
                units[i].enemy = null;
            }
        }

        /// <summary>
        /// The list for the room's level: the same machines in the same places every time it
        /// is built at that level, so what was destroyed can be told apart from what was not.
        /// </summary>
        void BuildUnits(PlayerStats stats)
        {
            units.Clear();
            Balance.Frenzy cfg = Balance.Data.frenzy;
            int level = Level;
            int clears = PlayerPrefs.GetInt(ClearsKey, 0);
            var random = new System.Random(level * 7919 + clears * 104729);
            int tank = Mathf.Max(1, stats.RewardTankValue);
            int vaults = 0;

            foreach (Balance.FrenzyUnit u in cfg.units)
            {
                bool boss = u.role == "boss";
                bool vault = u.role == "vault";
                EnemyDef source = EnemyDef.Find(boss ? BossName : u.def);
                if (source == null) continue;

                // One copy of the kind, rebuilt at the room's level. Its scrap is the robot's own rank.
                EnemyDef def = source.Clone();
                def.frenzy = true;
                def.level = Mathf.Max(1, level - u.levelBelow);
                def.rank = stats.Rank;
                def.maxHealth = Mathf.Max(5f, Mathf.Round(u.seconds * 2f * PlayerStats.DamageAt(def.level)));
                def.damage = Mathf.Max(1f, Mathf.Round(u.hitShare * PlayerStats.HealthAtLevel(def.level)));
                def.reward = u.rewardTanks > 0f ? Mathf.Max(Balance.Data.missionMinScrap, Mathf.RoundToInt(tank * u.rewardTanks * Memory.FrenzyPay)) : 0;
                def.leash = 60f; // the whole room is its patch; it never follows the robot out (see Enemy)
                def.count = 0;

                for (int i = 0; i < Mathf.Max(1, u.count); i++)
                {
                    var unit = new Unit { def = def, keepsDamage = boss || vault };
                    if (boss)
                    {
                        unit.home = new Vector3(room.Center.x, 0f, room.zMax - 5f);
                        unit.yaw = 180f;
                    }
                    else if (vault && vaults < 2)
                    {
                        unit.home = vaults == 0 ? new Vector3(room.xMin + 4.5f, 0f, room.zMin + 7f) : new Vector3(room.xMax - 4.5f, 0f, room.zMax - 6f);
                        unit.yaw = vaults == 0 ? 90f : 270f;
                        vaults++;
                    }
                    else
                    {
                        unit.home = FreeSpot(random);
                        unit.yaw = (float)random.NextDouble() * 360f;
                    }
                    units.Add(unit);
                }
            }
        }

        Vector3 FreeSpot(System.Random random)
        {
            Vector3 best = room.Center;
            for (int tries = 0; tries < 80; tries++)
            {
                var p = new Vector3(Mathf.Lerp(room.xMin + 1.6f, room.xMax - 1.6f, (float)random.NextDouble()), 0f,
                    Mathf.Lerp(room.zMin + 1.6f, room.zMax - 1.6f, (float)random.NextDouble()));
                best = p;
                if ((p - door.Center).magnitude < DoorClear) continue;
                float spacing = tries < 50 ? 2.8f : 1.8f;
                bool crowded = false;
                for (int i = 0; i < units.Count; i++)
                    if ((units[i].home - p).magnitude < (units[i].keepsDamage ? 4.5f : spacing)) { crowded = true; break; }
                if (!crowded) return p;
            }
            return best;
        }

        void SpawnUnit(Unit unit)
        {
            Enemy enemy = Enemy.Spawn(unit.def, unit.home, unit.yaw);
            enemy.transform.SetParent(transform, true);
            if (unit.share < 1f) enemy.SetHealthShare(unit.share);
            unit.enemy = enemy;
            enemy.Died += e =>
            {
                unit.enemy = null;
                unit.share = 0f;
                visitKills++;
                Save();
                if (Left == 0) Clear();
            };
        }

        // ---------- Kept between visits ----------

        void LoadState()
        {
            string[] parts = PlayerPrefs.GetString(StateKey, "").Split(',');
            if (parts.Length != units.Count) return; // nothing saved for this level: everything is whole
            for (int i = 0; i < units.Count; i++)
            {
                if (!float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out float share)) share = 1f;
                units[i].share = Mathf.Clamp01(share);
                if (units[i].share > 0f && !units[i].keepsDamage) units[i].share = 1f;
            }
        }

        void Save()
        {
            if (!awake || units.Count == 0 || cleared) return;
            var parts = new string[units.Count];
            for (int i = 0; i < units.Count; i++)
            {
                Unit u = units[i];
                if (u.enemy != null && u.keepsDamage) u.share = Mathf.Max(0.01f, u.enemy.HealthShare);
                parts[i] = u.share.ToString("0.###", CultureInfo.InvariantCulture);
            }
            PlayerPrefs.SetString(StateKey, string.Join(",", parts));
            PlayerPrefs.Save();
        }

        // ---------- Visits ----------

        void Enter(PlayerStats stats)
        {
            inside = true;
            SecondChanceUsed = false;
            KeepLoadUsed = false;
            leaveReason = null;
            scrapLost = 0;
            visitStart = Time.time;
            visitKills = 0;
            frames = secondFrames = 0;
            frameTime = secondTime = 0f;
            slowestSecond = int.MaxValue;
            if (cleared) return; // wandered back into the empty room

            // Walked in through a door left open: the same rule as at the card.
            if (SettleLevel(stats)) Wake(stats);

            int visit = PlayerPrefs.GetInt(VisitsKey, 0) + 1;
            PlayerPrefs.SetInt(VisitsKey, visit);
            Hud.Log("Frenzy Room, stage " + Stage + ". " + Left + " machines. Walk out whenever you like.");
            Telemetry.FrenzyEntered(Level, Stage, stats.RobotLevel, stats.Form, Balance.Id(BossName), visit, Left);
        }

        void Leave(PlayerStats stats)
        {
            inside = false;
            open = false;
            declined = true; // no card in the robot's face as it steps out
            if (cleared) return; // the visit ended when the room was cleared

            int seconds = Mathf.RoundToInt(Time.time - visitStart);
            PlayerPrefs.SetInt(SecondsKey, PlayerPrefs.GetInt(SecondsKey, 0) + seconds);
            Save();
            Fps(out int fps, out int low);
            Debug.Log("Frenzy Room: left (" + (leaveReason ?? "walked_out") + ") after " + seconds + " s, " + visitKills + " destroyed, " + Left + " left. Frame rate " + fps + " average, " + low + " in the slowest second.");
            Telemetry.FrenzyLeft(Level, Stage, stats.RobotLevel, leaveReason ?? "walked_out", visitKills, Left, seconds, scrapLost, fps, low);
            leaveReason = null;
        }

        void Clear()
        {
            PlayerStats stats = PlayerStats.Instance;
            Balance.Frenzy cfg = Balance.Data.frenzy;
            int level = Level;
            int stage = Stage;
            string boss = BossName;
            int best = Mathf.Max(Best, level);
            bool newStage = stage > BestStage;
            int visits = Mathf.Max(1, PlayerPrefs.GetInt(VisitsKey, 0));
            int seconds = PlayerPrefs.GetInt(SecondsKey, 0) + (inside ? Mathf.RoundToInt(Time.time - visitStart) : 0);

            // Always the same number of full tanks of the robot's present form, whatever the room's level.
            int reward = Mathf.Max(Balance.Data.missionMinScrap, Mathf.RoundToInt((stats != null ? stats.RewardTankValue : 0) * cfg.clearTanks * Memory.FrenzyPay)); // Salvage Rights (MEMORY)
            if (Wallet.Instance != null) Wallet.Instance.Add(reward);
            int crate = SupplyDrop.GrantGolden(cfg.crateTanks * Memory.FrenzyPay);
            Hud.Log("Frenzy Room stage " + stage + " cleared. +" + reward.ToString("N0") + " scrap and a golden crate, +" + crate.ToString("N0") + ".");
            Haptics.Success();

            Fps(out int fps, out int low);
            Debug.Log("Frenzy Room: level " + level + " cleared in " + seconds + " s over " + visits + " visits. Frame rate " + fps + " average, " + low + " in the slowest second.");
            Telemetry.FrenzyCleared(level, stage, stats != null ? stats.RobotLevel : 0, stats != null ? stats.Form : 0, Balance.Id(boss),
                visits, seconds, reward + crate, best, fps, low);

            // The next stage: the next boss and a clean slate, at the higher of one level up and one
            // below the robot's. The machines move in once the robot has left.
            int next = Mathf.Max(level + Mathf.Max(1, cfg.levelStep), (stats != null ? stats.RobotLevel : 0) - Mathf.Max(0, cfg.startBelowRobot));
            PlayerPrefs.SetInt(BestKey, best);
            PlayerPrefs.SetInt(BestStageKey, Mathf.Max(BestStage, stage));
            PlayerPrefs.SetInt(LevelKey, next);
            PlayerPrefs.SetInt(ClearsKey, PlayerPrefs.GetInt(ClearsKey, 0) + 1);
            PlayerPrefs.DeleteKey(StateKey);
            PlayerPrefs.DeleteKey(VisitsKey);
            PlayerPrefs.DeleteKey(SecondsKey);
            PlayerPrefs.Save();
            cleared = true;
            StageCleared?.Invoke(stage, newStage);

            // The clear screen: what it paid, and what comes back.
            ClearedStage = stage;
            ClearReward = reward + crate;
            NextLevel = next;
            ClearDoubled = false;
            StartCoroutine(ShowClearCard());
        }

        /// <summary>A moment for the last machine to fall apart, then the clear screen.</summary>
        System.Collections.IEnumerator ShowClearCard()
        {
            yield return new WaitForSeconds(1.2f);
            while ((Ads.Instance != null && Ads.Instance.Modal) || (PlayerHealth.Instance != null && PlayerHealth.Instance.Down)) yield return null;
            ClearCardUp = true;
            ShowCard();
        }

        /// <summary>Raised when a stage is cleared: its number, and whether it is the first time this stage fell.</summary>
        public static event System.Action<int, bool> StageCleared;

        // ---------- Frame rate, watched while the room is busy ----------

        void CountFrame()
        {
            float dt = Time.unscaledDeltaTime;
            if (Time.timeScale <= 0f || dt <= 0f || dt > 1f) return; // a prompt or an ad is up
            frames++;
            frameTime += dt;
            secondFrames++;
            secondTime += dt;
            if (secondTime < 1f) return;
            slowestSecond = Mathf.Min(slowestSecond, Mathf.RoundToInt(secondFrames / secondTime));
            secondFrames = 0;
            secondTime = 0f;
        }

        void Fps(out int average, out int low)
        {
            average = frameTime > 0f ? Mathf.RoundToInt(frames / frameTime) : 0;
            low = slowestSecond == int.MaxValue ? average : slowestSecond;
        }
    }
}
