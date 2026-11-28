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

            if (PlayerInRange && collector.Carried > 0 && Wallet.Instance != null)
            {
                int amount = collector.Unload();
                Wallet.Instance.Add(amount);
                Hud.Log("Banked " + amount + " scrap.");
            }
        }

        void OnDisable()
        {
            PlayerInRange = false;
        }
    }
}
