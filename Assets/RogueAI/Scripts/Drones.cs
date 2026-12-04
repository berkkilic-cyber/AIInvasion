using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// The collector drones bought with memory cores (MEMORY at the dock). Each one hovers
    /// beside the robot, lifts loose scrap from just outside the robot's own reach and carries
    /// it in an open hopper that fills. The hoppers are extra capacity: they bank with the
    /// tank at the dock and are lost with it when the robot is destroyed. Drones do not
    /// fight and nothing can hit them.
    ///
    /// While the game is shut they keep collecting, slowly, for a few hours; what they found
    /// is offered on the way back in (see the away card in Hud).
    /// </summary>
    public class Drones : MonoBehaviour
    {
        public static Drones Instance { get; private set; }

        // ---- Tuning: in play ----
        const float FullTankRate = 4f;     // with a full tank a drone works alone: its share of this many pieces a second
        const float MaxCredit = 3f;        // pickups a drone can have saved up when nothing is in reach
        const float ReachBeyondRing = 1.5f; // how far past the robot's ring a drone reaches, in rings, plus:
        const float ReachExtra = 2f;
        const float RotorSpeed = 1500f;    // degrees a second

        // ---- Tuning: away ----
        /// <summary>Shorter absences than this are not worth a screen.</summary>
        const double MinAwaySeconds = 600;
        const string SeenKey = "rogueai.away.seen";
        const string PendingKey = "rogueai.away.pending";
        const string HoursKey = "rogueai.away.hours";
        const float StampEvery = 15f;

        class Unit
        {
            public Transform root;
            public Transform fill;
            public readonly List<Transform> rotors = new List<Transform>();
            public readonly List<int> load = new List<int>();
            public int pending;
            public float credit;
            public Vector3 velocity;
            public float shownFill;
        }

        readonly List<Unit> units = new List<Unit>();
        Collector collector;
        float nextStamp;
        bool paused;
        float timeScaleBefore = 1f;
        bool watching;

        // ---------- What the rest of the game asks ----------

        public static int Count => Memory.Drones;

        /// <summary>Pieces one hopper holds: a share of the robot's tank.</summary>
        public static int PodCapacity
        {
            get
            {
                PlayerStats stats = PlayerStats.Instance;
                return stats == null ? 0 : Mathf.Max(1, Mathf.RoundToInt(stats.Capacity * Memory.PodShareOfTank));
            }
        }

        /// <summary>Pieces all the hoppers hold together.</summary>
        public static int Capacity => PodCapacity * Count;

        /// <summary>Slots in use in the hoppers: on board and on the way up.</summary>
        public static int Filled
        {
            get
            {
                if (Instance == null) return 0;
                int n = 0;
                foreach (Unit u in Instance.units) n += u.load.Count + u.pending;
                return n;
            }
        }

        public static int Carried
        {
            get
            {
                if (Instance == null) return 0;
                int n = 0;
                foreach (Unit u in Instance.units) n += u.load.Count;
                return n;
            }
        }

        /// <summary>What the scrap in the hoppers is worth.</summary>
        public static int CarriedValue
        {
            get
            {
                if (Instance == null) return 0;
                int value = 0;
                foreach (Unit u in Instance.units)
                    for (int i = 0; i < u.load.Count; i++) value += u.load[i];
                return value;
            }
        }

        /// <summary>Empties every hopper and returns what was in them.</summary>
        public static int Unload()
        {
            int value = CarriedValue;
            if (Instance != null)
                foreach (Unit u in Instance.units) u.load.Clear();
            return value;
        }

        /// <summary>Empties every hopper into a list of pieces (a load left at a crash site).</summary>
        public static void TakePieces(List<int> into)
        {
            if (Instance == null) return;
            foreach (Unit u in Instance.units)
            {
                into.AddRange(u.load);
                u.load.Clear();
            }
        }

        /// <summary>Anything on its way up to a drone goes back to being floor scrap.</summary>
        public static void LetGo()
        {
            if (Instance == null) return;
            List<Pickup> list = Pickup.Active;
            foreach (Unit u in Instance.units)
            {
                for (int i = 0; i < list.Count; i++)
                    if (list[i].IsFlyingTo(u.root)) list[i].Release();
                u.pending = 0;
            }
        }

        // ---------- Life ----------

        void Awake()
        {
            Instance = this;
            collector = GetComponent<Collector>();
            if (collector != null) collector.Absorbed += OnAbsorbed;
        }

        void Start()
        {
            CheckAway();
        }

        void OnDestroy()
        {
            if (collector != null) collector.Absorbed -= OnAbsorbed;
            foreach (Unit u in units)
                if (u.root != null) Destroy(u.root.gameObject);
            if (paused) Time.timeScale = timeScaleBefore;
            if (Instance == this) Instance = null;
        }

        /// <summary>Every piece the robot takes in earns each drone a share of a pickup of its own.</summary>
        void OnAbsorbed()
        {
            float share = Memory.DronePickupShare;
            foreach (Unit u in units) u.credit = Mathf.Min(MaxCredit, u.credit + share);
        }

        void Update()
        {
            UpdateAway();

            PlayerStats stats = PlayerStats.Instance;
            if (stats == null) return;

            // As many drones in the air as have been bought.
            while (units.Count < Count) units.Add(Build(units.Count));
            while (units.Count > Count)
            {
                Unit last = units[units.Count - 1];
                if (last.root != null) Destroy(last.root.gameObject);
                units.RemoveAt(units.Count - 1);
            }
            if (units.Count == 0) return;

            List<Pickup> list = Pickup.Active;
            int pod = PodCapacity;
            bool down = PlayerHealth.Instance != null && PlayerHealth.Instance.Down;
            bool tankFull = collector != null && collector.Filled >= stats.Capacity;
            float reach = stats.Range * ReachBeyondRing + ReachExtra;
            Vector3 robot = transform.position;

            for (int n = 0; n < units.Count; n++)
            {
                Unit u = units[n];
                Fly(u, n, stats);

                // Counted afresh every frame, like the robot's own, so a lost piece never holds a slot.
                u.pending = 0;
                for (int i = 0; i < list.Count; i++)
                    if (list[i].IsFlyingTo(u.root)) u.pending++;

                if (down || HomeDock.PlayerInRange) continue;
                // With the tank full the drones carry on by themselves until their hoppers are full too.
                if (tankFull) u.credit = Mathf.Min(MaxCredit, u.credit + Memory.DronePickupShare * FullTankRate * Time.deltaTime);

                while (u.credit >= 1f && u.load.Count + u.pending < pod)
                {
                    Pickup best = null;
                    float bestSqr = reach * reach;
                    for (int i = 0; i < list.Count; i++)
                    {
                        Pickup p = list[i];
                        // Ordinary floor scrap of a rank the robot can use. A guarded cache and a
                        // dropped load are the robot's own business.
                        if (p.Claimed || p.Cache != null || p.IgnoreCapacity || p.Rank < 1 || p.Rank > stats.Rank) continue;
                        Vector3 d = p.transform.position - robot;
                        d.y = 0f;
                        if (d.sqrMagnitude >= bestSqr) continue;
                        bestSqr = d.sqrMagnitude;
                        best = p;
                    }
                    if (best == null) break;
                    Unit owner = u;
                    best.ClaimFor(u.root, piece => Took(owner, piece));
                    u.pending++;
                    u.credit -= 1f;
                }
            }
        }

        void Took(Unit u, Pickup piece)
        {
            u.load.Add(piece.Value);
            Sfx.Play(Sfx.Id.Collect, 1.5f);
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
            u.root.position = transform.position + Vector3.up * 1.5f;
            if (u.fill != null) u.fill.gameObject.SetActive(false);
            return u;
        }

        void Fly(Unit u, int index, PlayerStats stats)
        {
            if (u.root == null) return;
            // One off each shoulder, a little behind; higher and wider beside a bigger body.
            float side = (index == 0 ? -1f : 1f) * (1.3f + 0.25f * stats.Form);
            float height = 1.35f + 0.3f * stats.Form + Mathf.Sin(Time.time * 2.1f + index * 1.7f) * 0.08f;
            Vector3 goal = transform.position + transform.right * side - transform.forward * (0.7f + 0.15f * stats.Form) + Vector3.up * height;
            u.root.position = Vector3.SmoothDamp(u.root.position, goal, ref u.velocity, 0.28f, 30f, Time.deltaTime);

            // It looks where it is going, and leans into it a little.
            Vector3 flat = new Vector3(u.velocity.x, 0f, u.velocity.z);
            Quaternion facing = flat.sqrMagnitude > 0.25f ? Quaternion.LookRotation(flat) : Quaternion.LookRotation(transform.forward);
            Quaternion lean = Quaternion.Euler(Mathf.Clamp(flat.magnitude * 2.5f, 0f, 14f), 0f, 0f);
            u.root.rotation = Quaternion.Slerp(u.root.rotation, facing * lean, 6f * Time.deltaTime);

            float size = 1.2f + 0.1f * stats.Form;
            u.root.localScale = Vector3.one * size;

            for (int i = 0; i < u.rotors.Count; i++)
                if (u.rotors[i] != null) u.rotors[i].Rotate(0f, RotorSpeed * Time.deltaTime * (i % 2 == 0 ? 1f : -1f), 0f, Space.Self);

            // The heap in the hopper rises with what is on board, in the colour of the scrap.
            if (u.fill != null)
            {
                int pod = PodCapacity;
                float share = pod > 0 ? Mathf.Clamp01((float)u.load.Count / pod) : 0f;
                u.shownFill = Mathf.MoveTowards(u.shownFill, share, 1.5f * Time.deltaTime);
                bool any = u.shownFill > 0.001f;
                if (u.fill.gameObject.activeSelf != any)
                {
                    u.fill.gameObject.SetActive(any);
                    if (any) ModelLibrary.Tint(u.fill.gameObject, Pickup.ColorOf(stats.Rank));
                }
                if (any) u.fill.localScale = new Vector3(1f, Mathf.Max(0.08f, u.shownFill), 1f);
            }
        }

        // ---------- Away: what the drones found while the game was shut ----------

        /// <summary>Scrap waiting to be collected on the away card, or 0.</summary>
        public static int AwayAmount => PlayerPrefs.GetInt(PendingKey, 0);
        /// <summary>How long the drones were out for it, in hours (already capped).</summary>
        public static float AwayHours => PlayerPrefs.GetFloat(HoursKey, 0f);
        /// <summary>True while the away card should be on screen.</summary>
        public static bool AwayCardUp => Instance != null && AwayAmount > 0 && !Instance.watching;

        static double Now => (System.DateTime.UtcNow - new System.DateTime(1970, 1, 1)).TotalSeconds;

        static void Stamp()
        {
            PlayerPrefs.SetString(SeenKey, ((long)Now).ToString());
        }

        /// <summary>
        /// One drone, one hour away, finds what this many minutes of unboosted play would,
        /// at the robot's present form. Drone Speed (MEMORY) raises it with the drones' pace.
        /// </summary>
        public static int AwayPerDroneHour
        {
            get
            {
                PlayerStats stats = PlayerStats.Instance;
                if (stats == null) return 0;
                float minute = SupplyDrop.PadShare * stats.FullCargoValue; // a supply crate is one minute of play
                return Mathf.RoundToInt(minute * Balance.Data.economy.awayMinutesPerHour * Memory.DronePace);
            }
        }

        void CheckAway()
        {
            double seen;
            bool known = double.TryParse(PlayerPrefs.GetString(SeenKey, ""), out seen);
            double away = known ? Now - seen : 0;
            Stamp();
            if (Count <= 0 || away < MinAwaySeconds) return;

            float hours = Mathf.Min((float)(away / 3600.0), Memory.AwayHoursMax);
            int found = Mathf.RoundToInt(AwayPerDroneHour * Count * hours);
            if (found <= 0) return;
            // Something still uncollected from last time: the new find goes on top, and the card shows the longer trip.
            int waiting = AwayAmount;
            PlayerPrefs.SetInt(PendingKey, waiting + found);
            PlayerPrefs.SetFloat(HoursKey, waiting > 0 ? Mathf.Max(hours, AwayHours) : hours);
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
            bool up = AwayCardUp && (Ads.Instance == null || !Ads.Instance.Modal);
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

        /// <summary>COLLECT: the find goes to the wallet as it is.</summary>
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
            int amount = AwayAmount;
            float hours = AwayHours;
            if (amount <= 0) return;
            PlayerPrefs.DeleteKey(PendingKey);
            PlayerPrefs.DeleteKey(HoursKey);
            PlayerPrefs.Save();
            watching = false;
            if (Wallet.Instance != null) Wallet.Instance.Add(amount * times);
            Telemetry.AwayCollected(amount * times, hours, times > 1);
            Sfx.Play(Sfx.Id.Bank);
            Haptics.Success();
            Hud.Log("Drone haul collected. +" + (amount * times).ToString("N0") + " scrap.");
        }

        void OnApplicationPause(bool pausedNow)
        {
            if (pausedNow)
            {
                Stamp();
                PlayerPrefs.Save();
            }
            else CheckAway();
        }

        void OnApplicationQuit()
        {
            Stamp();
            PlayerPrefs.Save();
        }
    }
}
