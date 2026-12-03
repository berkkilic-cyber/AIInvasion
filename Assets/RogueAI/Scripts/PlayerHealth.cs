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

        float invulnerableUntil;
        string destroyedBy = "unknown";
        bool reviveOffered;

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

            Telemetry.Tick(transform.position, Time.deltaTime);
        }

        /// <param name="source">What dealt the damage, for the statistics: an enemy's name.</param>
        public void TakeDamage(float amount, string source = null)
        {
            if (Invulnerable || amount <= 0f) return;
            if (source != null) destroyedBy = source;

            Current -= amount;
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

        void Die()
        {
            // One chance per outing to get up on the spot for an ad; otherwise back to the dock.
            reviveOffered = Ads.Instance != null && Ads.Instance.OfferRevive(Revive, Respawn);
            if (reviveOffered)
            {
                Current = 0f;
                return;
            }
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
            Report(0);
            Telemetry.ReviveUsed(true, Ads.Skipped ? "free" : "ad", true);
            Current = Max;
            invulnerableUntil = Time.time + (Ads.Instance != null ? Ads.Instance.ReviveShield : respawnInvulnerability);
            Hud.Log("Emergency reboot. Load intact.");
        }

        void Respawn()
        {
            Vector3 where = transform.position;

            Collector collector = GetComponent<Collector>();
            int lost = collector != null ? collector.DropLoad(where) : 0;
            Report(lost);
            Telemetry.ReviveUsed(false, "none", reviveOffered);

            // A CharacterController ignores direct position changes while enabled.
            CharacterController cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            transform.position = respawnPoint;
            if (cc != null) cc.enabled = true;

            Current = Max;
            invulnerableUntil = Time.time + respawnInvulnerability;

            Hud.Log(lost > 0
                ? "Unit destroyed. Restored from backup. " + lost + " scrap left at crash site."
                : "Unit destroyed. Restored from backup.");
            Died?.Invoke();
        }
    }
}
