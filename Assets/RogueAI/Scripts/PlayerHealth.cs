using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// The robot's health. Recharges on the dock. On death the unbanked load is left at the
    /// crash site and the robot restarts at the dock for free, unless the player takes
    /// the one revive per outing that Ads offers.
    /// </summary>
    public class PlayerHealth : MonoBehaviour
    {
        public static PlayerHealth Instance { get; private set; }

        public float dockHealPerSecond = 0.35f;   // fraction of max health
        public float respawnInvulnerability = 2f;
        public Vector3 respawnPoint = new Vector3(0f, 0.05f, 0f);

        public float Current { get; private set; }
        public int Max => PlayerStats.Instance != null ? PlayerStats.Instance.MaxHealth : 60;
        public bool Invulnerable => Time.time < invulnerableUntil;

        public event System.Action Died;

        /// <summary>Below this share of its health the robot is in trouble, and the HUD says so.</summary>
        public const float LowShare = 0.35f;
        public bool Low => Current > 0f && Current < Max * LowShare;

        /// <summary>What landed the last hit, for the "destroyed by" line: "Sentry (level 8)", or null.</summary>
        public string DestroyedBy => destroyedBy == "unknown" ? null : destroyedBy + (destroyedByLevel > 0 ? " (level " + destroyedByLevel + ")" : "");

        float invulnerableUntil;
        string destroyedBy = "unknown";
        int destroyedByLevel;
        bool reviveOffered;
        bool warnedLow;
        bool down; // destroyed, and the revive prompt is up
        bool keepLoad; // this trip back to the dock takes the load with it (the Frenzy Room ad)

        void Awake()
        {
            Instance = this;
            Current = Max;
        }

        void Update()
        {
            if (HomeDock.PlayerInRange && Current < Max)
                Current = Mathf.Min(Max, Current + Max * dockHealPerSecond * Time.deltaTime);

            if (Current > Max) Current = Max; // after a reset
            if (Current > Max * 0.5f) warnedLow = false; // recovered: the next slide gets its warning again

            Telemetry.Tick(transform.position, Time.deltaTime);
        }

        /// <summary>Leaving the app: send what the session has recorded now, not at the next launch.</summary>
        void OnApplicationPause(bool paused)
        {
            if (paused) Telemetry.Flush();
        }

        /// <param name="source">What dealt the damage: an enemy's name, for the statistics and the "destroyed by" line.</param>
        /// <param name="level">That enemy's level, or 0.</param>
        public void TakeDamage(float amount, string source = null, int level = 0)
        {
            if (Invulnerable || amount <= 0f) return;
            // Down and waiting on the revive choice: a second hit in the same frame used to
            // count as a second death and send the robot to the dock behind the prompt.
            if (down) return;
            if (source != null)
            {
                destroyedBy = source;
                destroyedByLevel = level;
            }

            Current -= amount;
            Hud.RobotHit(amount);
            if (Low && !warnedLow)
            {
                warnedLow = true;
                Hud.Log("Low health. Get back to the dock to recharge.");
            }
            if (Current <= 0f)
            {
                Sfx.Play(Sfx.Id.Down);
                Haptics.Heavy();
                Die();
            }
            else
            {
                Sfx.Play(Sfx.Id.Hurt);
                Haptics.Medium();
            }
        }

        /// <summary>Destroyed and waiting on the revive choice: nothing new is collected until that is settled.</summary>
        public bool Down => down;

        void Die()
        {
            // Second Chance (MEMORY): once in each Frenzy visit the robot gets straight back up, load and all.
            if (Memory.SecondChance && !FrenzyRoom.SecondChanceUsed && FrenzyRoom.Contains(transform.position))
            {
                FrenzyRoom.SecondChanceUsed = true;
                Report(0);
                Telemetry.ReviveUsed(true, "second_chance", false);
                Current = Max;
                invulnerableUntil = Time.time + (Ads.Instance != null ? Ads.Instance.ReviveShield : respawnInvulnerability);
                Hud.Log("Second Chance. Back on your feet, load intact.");
                return;
            }

            // One chance per outing to get up on the spot for an ad; otherwise back to the dock.
            reviveOffered = Ads.Instance != null && Ads.Instance.OfferRevive(Revive, Respawn);
            if (reviveOffered)
            {
                Current = 0f;
                down = true;
                return;
            }
            // In the Frenzy Room the load is the stake. Once in each visit an ad saves it:
            // the robot still goes back to the dock, with the load on board.
            Collector collector = GetComponent<Collector>();
            if (FrenzyRoom.Contains(transform.position) && !FrenzyRoom.KeepLoadUsed && Ads.Instance != null
                && collector != null && collector.Carried + Drones.Carried > 0
                && Ads.Instance.OfferKeepLoad(RespawnWithLoad, Respawn))
            {
                FrenzyRoom.KeepLoadUsed = true;
                Current = 0f;
                down = true;
                return;
            }
            Respawn();
        }

        void RespawnWithLoad()
        {
            keepLoad = true;
            Respawn();
        }

        /// <summary>Tells the statistics how this destruction ended, wherever the robot still lies.</summary>
        void Report(int scrapLost)
        {
            Telemetry.RobotDestroyed(Territory.RoomAt(transform.position).name, destroyedBy, scrapLost,
                PlayerStats.Instance != null ? PlayerStats.Instance.Form : 0);
        }

        void Revive()
        {
            down = false;
            Report(0);
            Telemetry.ReviveUsed(true, Ads.Skipped ? "free" : "ad", true);
            Current = Max;
            invulnerableUntil = Time.time + (Ads.Instance != null ? Ads.Instance.ReviveShield : respawnInvulnerability);
            Hud.Log("Emergency reboot. Load intact.");
        }

        void Respawn()
        {
            down = false;
            Vector3 where = transform.position;

            Collector collector = GetComponent<Collector>();
            // In the Frenzy Room the load is the stake: it does not wait at the crash site.
            bool gone = FrenzyRoom.Contains(where);
            bool kept = keepLoad;
            keepLoad = false;
            int lost = collector == null || kept ? 0 : gone ? collector.LoseLoad() : collector.DropLoad(where);
            if (gone) FrenzyRoom.Destroyed(lost);
            Report(lost);
            Telemetry.ReviveUsed(kept, kept ? "keep_load" : "none", reviveOffered || kept);

            // A CharacterController ignores direct position changes while enabled.
            CharacterController cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            transform.position = respawnPoint;
            if (cc != null) cc.enabled = true;

            Current = Max;
            invulnerableUntil = Time.time + respawnInvulnerability;

            // Say what did it and how the two compare, so the next outing can go differently.
            string by = DestroyedBy != null ? "Destroyed by " + DestroyedBy + "." : "Unit destroyed.";
            if (destroyedByLevel > 0 && PlayerStats.Instance != null) by += " You are level " + PlayerStats.Instance.RobotLevel + ".";
            if (kept) Hud.Log(by + " Load kept: back at the dock with it.");
            else Hud.Log(lost > 0 ? by + " " + lost.ToString("N0") + (gone ? " scrap lost in the Frenzy Room." : " scrap left at crash site.") : by + " Restored at the dock.");
            Died?.Invoke();
        }
    }
}
