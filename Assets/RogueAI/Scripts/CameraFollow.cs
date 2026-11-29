using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// Top-down follow camera. It sits close while the collect ring is small and pulls
    /// back as Range grows, so the ring always just fits the screen.
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(0f, 13f, -9f);
        /// <summary>Zoom per metre of Range. A tall phone screen sees a narrow strip, so it needs more.</summary>
        public float portraitZoomPerMetre = 0.28f;
        public float landscapeZoomPerMetre = 0.2f;
        public float minZoom = 0.8f;
        public float smooth = 6f;

        void Start()
        {
            if (target == null) return;
            transform.position = target.position + offset * Zoom();
            transform.rotation = Quaternion.LookRotation(-offset);
        }

        void LateUpdate()
        {
            if (target == null) return;

            Vector3 want = target.position + offset * Zoom();
            transform.position = Vector3.Lerp(transform.position, want, smooth * Time.deltaTime);
            transform.rotation = Quaternion.LookRotation(-offset);
        }

        float Zoom()
        {
            float range = PlayerStats.Instance != null ? PlayerStats.Instance.Range : 2f;
            float perMetre = Screen.height > Screen.width ? portraitZoomPerMetre : landscapeZoomPerMetre;
            return Mathf.Max(minZoom, range * perMetre);
        }
    }
}
