using System.Collections;
using UnityEngine;

namespace RogueAI
{
    /// <summary>The charging dock: banks carried scrap and opens the upgrade panel.</summary>
    public class HomeDock : MonoBehaviour
    {
        public static bool PlayerInRange { get; private set; }

        public static HomeDock Instance { get; private set; }

        public float radius = 2.2f;
        /// <summary>Enemies give up the chase once the robot is this close to the dock.</summary>
        public float safeRadius = 5f;

        const int MaxPourPieces = 24;
        static readonly Color PourColor = new Color(1f, 0.82f, 0.15f);

        void Awake()
        {
            Instance = this;
        }

        public static bool IsSafe(Vector3 position)
        {
            if (Instance == null) return false;
            Vector3 d = position - Instance.transform.position;
            d.y = 0f;
            return d.sqrMagnitude <= Instance.safeRadius * Instance.safeRadius;
        }

        void Update()
        {
            Collector collector = Collector.Instance;
            if (collector == null)
            {
                PlayerInRange = false;
                return;
            }

            Vector3 d = collector.transform.position - transform.position;
            d.y = 0f;
            PlayerInRange = d.sqrMagnitude <= radius * radius;

            // What the drones have brought in is handed over whenever the robot comes by.
            if (PlayerInRange) Drones.CollectAtDock();

            if (PlayerInRange && collector.Carried > 0 && Wallet.Instance != null)
            {
                int pieces = collector.Carried;
                int plain = Mathf.RoundToInt(collector.Unload() * Memory.ScrapValue); // Scrap Sense (MEMORY)
                int amount = plain;
                Ads ads = Ads.Instance;
                amount = Mathf.RoundToInt(amount * (ads != null ? ads.BankMultiplier : Streak.Factor)); // the player's live multiplier and the daily streak pay out here
                Wallet.Instance.Add(amount);
                // The rolling scrap-per-minute measure supply drops are sized by. Kept without
                // Double Scrap and the daily streak, which the crate itself gets at the end (not twice over).
                Earnings.Record(ads != null ? DropLogic.RecordedLoad(plain, ads.Multiplier, Shop.DoubleFactor) : plain);
                if (Shop.Instance != null) Shop.Instance.FillVault(plain); // a share goes into the Scrap Vault too
                Telemetry.ScrapBanked(amount);
                Missions.Count("banks");
                Sfx.Play(Sfx.Id.Bank);
                Haptics.Medium();
                StartCoroutine(Pour(collector.transform, pieces));
                Hud.Log("Banked " + amount + " scrap.");
                if (ads != null && PlayerStats.Instance != null) ads.OfferHaul(plain, pieces, PlayerStats.Instance.Capacity);
            }
        }

        /// <summary>A collector drone empties its hold over the dock.</summary>
        public void PourFrom(Transform from, int pieces)
        {
            StartCoroutine(Pour(from, pieces));
        }

        /// <summary>Shows the load leaving the robot: pieces arc out one after another and drop into the dock.</summary>
        IEnumerator Pour(Transform from, int pieces)
        {
            int count = Mathf.Min(pieces, MaxPourPieces);
            for (int i = 0; i < count; i++)
            {
                if (from == null) yield break;
                StartCoroutine(PourPiece(from.position + Vector3.up * 0.5f));
                yield return new WaitForSeconds(0.04f);
            }
        }

        IEnumerator PourPiece(Vector3 start)
        {
            Vector2 spread = Random.insideUnitCircle * radius * 0.5f;
            Vector3 end = transform.position + new Vector3(spread.x, 0.1f, spread.y);
            Transform piece = MaterialFactory.Prim(PrimitiveType.Cube, transform, Vector3.zero, Vector3.one * 0.16f, PourColor).transform;
            piece.position = start;
            piece.rotation = Random.rotation;

            const float duration = 0.45f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                Vector3 p = Vector3.Lerp(start, end, k);
                p.y += Mathf.Sin(k * Mathf.PI) * 1.4f;
                piece.position = p;
                piece.Rotate(0f, 500f * Time.deltaTime, 0f);
                yield return null;
            }
            Destroy(piece.gameObject);
        }

        void OnDisable()
        {
            PlayerInRange = false;
        }
    }
}
