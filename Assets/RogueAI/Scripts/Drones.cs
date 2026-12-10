using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// The collector drones (MEMORY at the dock). Each one works by itself, whatever the
    /// robot is doing: it leaves the dock, flies to the nearest loose scrap, picks pieces up
    /// until its hold is full, flies back, unloads into the storage at the dock and goes out
    /// again. The robot's tank has nothing to do with it. Drones do not fight, nothing can
    /// hit them, and they keep out of the Frenzy Room.
    ///
    /// What a drone brings in is a rate (Balance: drones.scrapPerMinute), earned for every
    /// second it is at work; the pieces it lifts are what that work looks like. The storage
    /// fills at that same rate while the game is shut, until it is full. A full storage
    /// stops the drones: they wait over the dock until the robot comes by and empties it.
    /// </summary>
    public class Drones : MonoBehaviour
    {
        public static Drones Instance { get; private set; }

        const float RotorSpeed = 1500f;    // degrees a second
        const string SeenKey = "rogueai.away.seen";
        static string StorageKey => Sectors.Key("rogueai.drone.storage"); // per sector (1.3)
        const string LegacyPendingKey = "rogueai.away.pending"; // 1.1 build 13 and earlier: a haul waiting on the away card
        const string LegacyHoursKey = "rogueai.away.hours";
        const float StampEvery = 15f;

        enum State { Seek, Pick, Home, Unload, Wait }

        class Unit
        {
            public Transform root;
            public Transform fill;
            public readonly List<Transform> rotors = new List<Transform>();
            public State state = State.Home;
            public Pickup target;
            public int pieces;        // in the hold
            public float carry;       // scrap earned since the last unload
            public float timer;
            public float nextSearch;
            public Vector3 velocity;
            public float shownFill;
            public float rotor = 1f;  // 1: flying, lower: idling over the dock
        }

        readonly List<Unit> units = new List<Unit>();
        readonly List<Vector3> spots = new List<Vector3>();
        readonly List<bool> taken = new List<bool>();
        float nextStamp;
        bool paused;
        float timeScaleBefore = 1f;
        bool watching;

        static float stored = -1f;
        static bool awayCard;
        static float awayHours;
        static bool fullReported;
        static bool giftCard;       // the free first drone has just arrived
        static bool freeChecked;
        const string FreeKey = "rogueai.drone.free"; // 0 not decided yet, 2 granted and its arrival not seen yet, 1 done

        // ---------- What the rest of the game asks ----------

        /// <summary>The free first drone's arrival is on screen.</summary>
        public static bool GiftUp => giftCard;
        /// <summary>Any of the drones' cards is up: what they found, the first drone, or the notifications question.</summary>
        public static bool CardUp => AwayCardUp || giftCard || Notifier.AskUp;

        /// <summary>The player has seen the new drone: now the one question about notifications.</summary>
        public static void DismissGift()
        {
            giftCard = false;
            PlayerPrefs.SetInt(FreeKey, 1);
            PlayerPrefs.Save();
            Notifier.OfferOnce();
        }

        public static int Count => Memory.Drones;

        /// <summary>Scrap one drone brings in per minute of work, with the MEMORY upgrades.</summary>
        public static float RatePerMinute
        {
            get
            {
                float[] rates = Balance.Data.drones.scrapPerMinute;
                if (rates == null || rates.Length == 0) return 0f;
                PlayerStats stats = PlayerStats.Instance;
                int form = Mathf.Clamp(stats != null ? stats.Form : 0, 0, rates.Length - 1);
                return rates[form] * Memory.DronePace * Memory.PodBonus * Streak.Factor * Shop.DoubleFactor; // the daily streak adds to drone scrap, and Double Scrap doubles it
            }
        }

        /// <summary>Pieces a drone lifts before it turns for the dock.</summary>
        public static int Hold => Mathf.Max(1, Balance.Data.drones.holdPieces + Memory.PodLevel);

        public static float StorageHours => Balance.Data.drones.storageHours + Balance.Data.drones.storageHoursPerLevel * Memory.StorageLevel;

        /// <summary>Scrap the dock storage holds.</summary>
        public static float StorageCapacity
        {
            get
            {
                PlayerStats stats = PlayerStats.Instance;
                return DroneLogic.CappedCapacity(DroneLogic.Capacity(RatePerMinute, StorageHours),
                    stats != null ? stats.GoalPrice : 0,
                    DroneLogic.StorageGoalShare(Balance.Data.drones.maxStorageGoalShare, Balance.Data.drones.maxStorageGoalSharePerLevel, Memory.StorageLevel));
            }
        }

        /// <summary>Scrap in the dock storage, waiting for the robot.</summary>
        public static float Stored
        {
            get
            {
                if (stored < 0f) stored = Mathf.Max(0f, PlayerPrefs.GetFloat(StorageKey, 0f));
                return stored;
            }
            private set
            {
                stored = Mathf.Max(0f, value);
                PlayerPrefs.SetFloat(StorageKey, stored);
            }
        }

        public static bool StorageFull => Count > 0 && Stored >= StorageCapacity - 0.5f;

        /// <summary>Drones waiting over the dock because the storage is full.</summary>
        public static int Waiting
        {
            get
            {
                if (Instance == null) return 0;
                int n = 0;
                foreach (Unit u in Instance.units) if (u.state == State.Wait) n++;
                return n;
            }
        }

        /// <summary>The robot is at the dock: the storage is emptied into the wallet.</summary>
        public static void CollectAtDock()
        {
            if (AwayCardUp || Stored < 1f || Wallet.Instance == null) return;
            int amount = TakeStorage();
            Wallet.Instance.Add(amount);
            Telemetry.DroneStorageCollected(amount, "dock");
            Sfx.Play(Sfx.Id.Bank, 1.15f);
            Hud.Log(Strings.Format("drone.storage.collected", amount.ToString("N0")));
        }

        static int TakeStorage()
        {
            int amount = Mathf.FloorToInt(Stored);
            Stored = 0f;
            fullReported = false;
            PlayerPrefs.Save();
            return amount;
        }

        /// <summary>Puts scrap in the storage, up to its capacity. Returns what did not fit.</summary>
        static float Store(float amount)
        {
            float room = Mathf.Max(0f, StorageCapacity - Stored);
            float fits = Mathf.Min(room, amount);
            if (fits > 0f) Stored = Stored + fits;
            ReportIfFull();
            return amount - fits;
        }

        static void ReportIfFull()
        {
            if (!StorageFull || fullReported) return;
            fullReported = true;
            Telemetry.DroneStorageFull(Mathf.RoundToInt(Stored), Count);
        }

        // ---------- Life ----------

        void Awake()
        {
            Instance = this;
            // Read afresh every time the game starts (the editor can keep statics between plays).
            stored = -1f;
            awayCard = false;
            awayHours = 0f;
            fullReported = false;
            giftCard = false;
            freeChecked = false;
        }

        /// <summary>
        /// The first drone is free. It arrives at the first evolution; a player already past
        /// it with no drone gets it at the next launch. Decided once, and kept.
        /// </summary>
        void CheckFreeDrone(PlayerStats stats)
        {
            if (freeChecked || stats.Form < 1) return;
            freeChecked = true;
            int decided = PlayerPrefs.GetInt(FreeKey, 0);
            if (decided == 0)
            {
                if (DroneLogic.GrantsFree(stats.Form, Count, false))
                {
                    Memory.GrantFreeDrone();
                    decided = 2;
                    Telemetry.DroneGrantedFree(Time.timeSinceLevelLoad < 5f ? "launch" : "evolution", stats.Form);
                    Sfx.Play(Sfx.Id.Evolve);
                }
                else decided = 1;
                PlayerPrefs.SetInt(FreeKey, decided);
                PlayerPrefs.Save();
            }
            // The arrival stays on screen until the player has seen it, even across a restart.
            if (decided == 2) giftCard = true;
            else if (Count > 0) Notifier.OfferOnce(); // has drones and was never asked about notifications
        }

        void Start()
        {
            CheckAway();
        }

        void OnDestroy()
        {
            foreach (Unit u in units) Remove(u);
            if (paused) Time.timeScale = timeScaleBefore;
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            UpdateAway();

            Notifier.Tick();
            PlayerStats stats = PlayerStats.Instance;
            if (stats == null) return;
            CheckFreeDrone(stats);

            // As many drones in the air as are owned.
            while (units.Count < Count) units.Add(Build(units.Count));
            while (units.Count > Count)
            {
                Remove(units[units.Count - 1]);
                units.RemoveAt(units.Count - 1);
            }

            float dt = Time.deltaTime;
            if (units.Count == 0 || dt <= 0f) return;

            Balance.DronesConfig cfg = Balance.Data.drones;
            float perSecond = RatePerMinute / 60f;
            float speed = cfg.flightSpeed * Mathf.Sqrt(Memory.DronePace);
            for (int n = 0; n < units.Count; n++) Work(units[n], n, stats, cfg, perSecond, speed, dt);
        }

        /// <summary>One drone, one frame of its loop.</summary>
        void Work(Unit u, int index, PlayerStats stats, Balance.DronesConfig cfg, float perSecond, float speed, float dt)
        {
            if (u.root == null) return;
            Vector3 dock = DockSpot(index);
            Vector3 goal = dock;
            float height = cfg.flightHeight;
            bool working = true;

            switch (u.state)
            {
                case State.Seek:
                    // A target that went (the robot got there first, it faded, it was taken) is replaced at once.
                    if (!Usable(u.target, u, stats)) Retarget(u, stats, cfg);
                    if (u.target == null)
                    {
                        // Nothing loose anywhere: what is on board goes home, an empty drone circles the dock and looks again.
                        if (u.pieces > 0) { u.state = State.Home; break; }
                        working = false;
                        goal = dock + new Vector3(Mathf.Cos(Time.time * 0.8f + index * 3.1f), 0f, Mathf.Sin(Time.time * 0.8f + index * 3.1f)) * 1.5f;
                        break;
                    }
                    goal = u.target.transform.position;
                    if (Flat(goal - u.root.position).sqrMagnitude < 0.25f)
                    {
                        Unit owner = u;
                        u.target.ReservedBy = null;
                        u.target.ClaimFor(u.root, piece => Took(owner));
                        u.target = null;
                        u.state = State.Pick;
                        u.timer = cfg.pickupSeconds;
                    }
                    break;

                case State.Pick:
                    // A quick dip to the floor and up again while the piece comes aboard.
                    goal = new Vector3(u.root.position.x, 0f, u.root.position.z);
                    float k = cfg.pickupSeconds > 0f ? 1f - Mathf.Clamp01(u.timer / cfg.pickupSeconds) : 1f;
                    height = cfg.flightHeight - Mathf.Sin(k * Mathf.PI) * (cfg.flightHeight - 0.9f);
                    u.timer -= dt;
                    if (u.timer <= 0f)
                    {
                        u.pieces++;
                        u.state = u.pieces >= Hold ? State.Home : State.Seek;
                    }
                    break;

                case State.Home:
                    if (Flat(dock - u.root.position).sqrMagnitude < 0.16f)
                    {
                        if (StorageFull) u.state = State.Wait;
                        else BeginUnload(u, cfg);
                    }
                    break;

                case State.Unload:
                    height = 1.5f;
                    u.timer -= dt;
                    if (u.timer <= 0f)
                    {
                        u.carry = Store(u.carry);
                        u.pieces = 0;
                        u.state = u.carry > 0.5f ? State.Wait : State.Seek; // what did not fit waits with the drone
                        u.nextSearch = 0f;
                    }
                    break;

                case State.Wait:
                    // Storage full: parked low over the dock, rotors idling, until the robot empties it.
                    working = false;
                    height = 1.15f;
                    if (!StorageFull) BeginUnload(u, cfg);
                    break;
            }

            if (working) u.carry += perSecond * dt;
            Fly(u, index, goal, height, speed, working, dt, stats);
        }

        void BeginUnload(Unit u, Balance.DronesConfig cfg)
        {
            u.state = State.Unload;
            u.timer = cfg.unloadSeconds;
            if (u.pieces <= 0 && u.carry < 0.5f) return;
            // The hold empties into the dock: a few pieces drop, a puff of gold.
            if (HomeDock.Instance != null) HomeDock.Instance.PourFrom(u.root, Mathf.Clamp(u.pieces, 2, 6));
            Fx.Burst(u.root.position + Vector3.down * 0.9f, Pickup.GoldenColor, 6);
            Sfx.Play(Sfx.Id.Collect, 0.7f);
        }

        void Took(Unit u)
        {
            Sfx.Play(Sfx.Id.Collect, 1.5f);
        }

        /// <summary>Ordinary floor scrap the robot could use, that nobody has, outside the Frenzy Room.</summary>
        static bool Usable(Pickup p, Unit forUnit, PlayerStats stats)
        {
            if (p == null || p.Claimed || p.Golden || p.Cache != null || p.IgnoreCapacity || p.Lifetime > 0f) return false;
            if (p.Rank < 1 || p.Rank > stats.Rank) return false;
            if (p.ReservedBy != null && p.ReservedBy != forUnit) return false;
            return !FrenzyRoom.Contains(p.transform.position);
        }

        void Retarget(Unit u, PlayerStats stats, Balance.DronesConfig cfg)
        {
            if (u.target != null && u.target.ReservedBy == u) u.target.ReservedBy = null;
            u.target = null;
            if (Time.time < u.nextSearch) return;

            List<Pickup> list = Pickup.Active;
            spots.Clear();
            taken.Clear();
            for (int i = 0; i < list.Count; i++)
            {
                spots.Add(list[i].transform.position);
                taken.Add(!Usable(list[i], u, stats));
            }
            int best = DroneLogic.Choose(u.root.position, spots, taken, transform.position, cfg.skipRobotRadius);
            if (best < 0)
            {
                u.nextSearch = Time.time + 0.5f; // the floor is bare: looking again every frame would find the same nothing
                return;
            }
            u.target = list[best];
            u.target.ReservedBy = u;
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        /// <summary>Where a drone unloads and waits: one off each side of the dock.</summary>
        static Vector3 DockSpot(int index)
        {
            Vector3 dock = HomeDock.Instance != null ? HomeDock.Instance.transform.position : Vector3.zero;
            return dock + new Vector3(index % 2 == 0 ? -1.5f : 1.5f, 0f, 1.2f + 0.9f * (index / 2));
        }

        // ---------- The drone in the air ----------

        Unit Build(int index)
        {
            var u = new Unit();
            GameObject model = ModelLibrary.Spawn("Models/ScrapDrone", null);
            if (model == null)
            {
                // No model: a plain box with a bin, so the game still plays.
                model = new GameObject("ScrapDrone");
                MaterialFactory.Prim(PrimitiveType.Cube, model.transform, new Vector3(0f, 0.12f, 0f), new Vector3(0.5f, 0.2f, 0.5f), new Color(0.9f, 0.45f, 0.1f));
                u.fill = MaterialFactory.Prim(PrimitiveType.Cube, model.transform, new Vector3(0f, 0.22f, 0f), new Vector3(0.36f, 0.16f, 0.36f), Color.gray).transform;
            }
            model.name = "Collector drone " + (index + 1);
            foreach (Collider c in model.GetComponentsInChildren<Collider>()) Destroy(c); // nothing can hit it
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.Contains("_Spin")) u.rotors.Add(t);
                else if (t.name.EndsWith("_Fill")) u.fill = t;
            }
            u.root = model.transform;
            u.root.position = DockSpot(index) + Vector3.up * Balance.Data.drones.flightHeight;
            u.root.localScale = Vector3.one * 1.25f;
            u.state = State.Seek; // straight out to work
            if (u.fill != null) u.fill.gameObject.SetActive(false);
            return u;
        }

        void Remove(Unit u)
        {
            if (u.target != null && u.target.ReservedBy == u) u.target.ReservedBy = null;
            u.target = null;
            if (u.root != null) Destroy(u.root.gameObject);
        }

        void Fly(Unit u, int index, Vector3 goal, float height, float speed, bool working, float dt, PlayerStats stats)
        {
            Vector3 pos = u.root.position;
            Vector3 flatGoal = new Vector3(goal.x, 0f, goal.z);
            Vector3 flatPos = new Vector3(pos.x, 0f, pos.z);

            // Up to speed and down again smoothly, never faster than its top speed.
            Vector3 want = flatGoal - flatPos;
            float dist = want.magnitude;
            Vector3 wantVelocity = dist > 0.001f ? want / dist * Mathf.Min(speed, dist * 4f) : Vector3.zero;
            u.velocity = Vector3.MoveTowards(u.velocity, wantVelocity, speed * 3f * dt);
            flatPos += u.velocity * dt;

            float bob = Mathf.Sin(Time.time * 2.1f + index * 1.7f) * 0.08f;
            float y = Mathf.Lerp(pos.y, height + bob, 1f - Mathf.Exp(-9f * dt));
            u.root.position = new Vector3(flatPos.x, y, flatPos.z);

            // It looks where it is going, and leans into it.
            Quaternion facing = u.velocity.sqrMagnitude > 0.25f ? Quaternion.LookRotation(u.velocity) : Quaternion.Euler(0f, u.root.eulerAngles.y, 0f);
            Quaternion lean = Quaternion.Euler(Mathf.Clamp(u.velocity.magnitude * 2.5f, 0f, 16f), 0f, 0f);
            u.root.rotation = Quaternion.Slerp(u.root.rotation, facing * lean, 6f * dt);

            u.rotor = Mathf.MoveTowards(u.rotor, working || u.state != State.Wait ? 1f : 0.25f, 1.5f * dt);
            for (int i = 0; i < u.rotors.Count; i++)
                if (u.rotors[i] != null) u.rotors[i].Rotate(0f, RotorSpeed * u.rotor * dt * (i % 2 == 0 ? 1f : -1f), 0f, Space.Self);

            // The heap in the hopper rises with what is in the hold, in the colour of the scrap.
            if (u.fill != null)
            {
                float share = u.state == State.Wait ? 1f : Mathf.Clamp01((float)u.pieces / Hold);
                u.shownFill = Mathf.MoveTowards(u.shownFill, share, 1.5f * dt);
                bool any = u.shownFill > 0.001f;
                if (u.fill.gameObject.activeSelf != any)
                {
                    u.fill.gameObject.SetActive(any);
                    if (any) ModelLibrary.Tint(u.fill.gameObject, Pickup.ColorOf(stats.Rank));
                }
                if (any) u.fill.localScale = new Vector3(1f, Mathf.Max(0.08f, u.shownFill), 1f);
            }
        }

        // ---------- Away: the storage keeps filling while the game is shut ----------

        /// <summary>Scrap on the welcome-back card, or 0.</summary>
        public static int AwayAmount => awayCard ? Mathf.FloorToInt(Stored) : 0;
        /// <summary>How long the game was shut, in hours.</summary>
        public static float AwayHours => awayHours;
        /// <summary>True while the welcome-back card should be on screen.</summary>
        public static bool AwayCardUp => Instance != null && AwayAmount > 0 && !Instance.watching;

        static double Now => (System.DateTime.UtcNow - new System.DateTime(1970, 1, 1)).TotalSeconds;

        /// <summary>Travel (1.3): the drones stop working for the sector being left at this moment.</summary>
        public static void StampNow()
        {
            Stamp();
            PlayerPrefs.Save();
        }

        static void Stamp()
        {
            PlayerPrefs.SetString(SeenKey, ((long)Now).ToString());
        }

        void CheckAway()
        {
            double seen;
            bool known = double.TryParse(PlayerPrefs.GetString(SeenKey, ""), out seen);
            double away = known ? Now - seen : 0;
            Stamp();

            // A haul left on the old away card (1.1 build 13 and earlier) moves into the storage as it is.
            int legacy = PlayerPrefs.GetInt(LegacyPendingKey, 0);
            if (legacy > 0)
            {
                Stored = Stored + legacy;
                PlayerPrefs.DeleteKey(LegacyPendingKey);
                PlayerPrefs.DeleteKey(LegacyHoursKey);
                awayCard = true;
            }

            if (Count > 0 && away > 0)
            {
                Stored = DroneLogic.Fill(Stored, StorageCapacity, RatePerMinute, Count, away);
                ReportIfFull();
                if (away >= Balance.Data.drones.awayCardMinSeconds && Stored >= 1f)
                {
                    awayCard = true;
                    awayHours = (float)(away / 3600.0);
                }
            }
            Notifier.Opened(away); // pending notifications go; a long absence brings its gift
            PlayerPrefs.Save();
        }

        void UpdateAway()
        {
            if (Time.unscaledTime >= nextStamp)
            {
                nextStamp = Time.unscaledTime + StampEvery;
                Stamp();
            }

            // An ad that was closed early or never loaded: the card comes back.
            if (watching && (Ads.Instance == null || !Ads.Instance.Modal)) watching = false;

            // The game waits under the card, so coming back mid-fight costs nothing.
            bool up = CardUp && (Ads.Instance == null || !Ads.Instance.Modal);
            if (up && !paused)
            {
                paused = true;
                timeScaleBefore = Time.timeScale > 0f ? Time.timeScale : 1f;
                Time.timeScale = 0f;
            }
            else if (!up && paused) Resume();
        }

        void Resume()
        {
            if (!paused) return;
            paused = false;
            Time.timeScale = timeScaleBefore;
        }

        /// <summary>COLLECT: the storage goes to the wallet as it is.</summary>
        public void Collect()
        {
            Pay(1);
        }

        /// <summary>WATCH AD: x2 (or at once with the Ad-Free Pass).</summary>
        public void CollectDouble()
        {
            if (AwayAmount <= 0 || Ads.Instance == null || !Ads.Available) return;
            Resume(); // the ad keeps its own pause
            watching = true;
            Ads.Instance.Watch(() => Pay(2), "away_collect");
        }

        void Pay(int times)
        {
            if (AwayAmount <= 0) return;
            float hours = awayHours;
            int amount = TakeStorage();
            awayCard = false;
            watching = false;
            if (Wallet.Instance != null) Wallet.Instance.Add(amount * times);
            Telemetry.AwayCollected(amount * times, hours, times > 1);
            Telemetry.DroneStorageCollected(amount * times, times > 1 ? "card_doubled" : "card");
            Sfx.Play(Sfx.Id.Bank);
            Haptics.Success();
            Hud.Log(Strings.Format("drone.storage.collected", (amount * times).ToString("N0")));
        }

        void OnApplicationPause(bool pausedNow)
        {
            if (pausedNow)
            {
                Stamp();
                PlayerPrefs.Save();
                Notifier.Schedule();
            }
            else CheckAway();
        }

        void OnApplicationQuit()
        {
            Stamp();
            PlayerPrefs.Save();
            Notifier.Schedule();
        }
    }
}
