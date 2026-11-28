using UnityEngine;

namespace RogueAI
{
    /// <summary>Top-down follow camera that pulls back as the robot grows.</summary>
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(0f, 13f, -9f);
        public float zoomPerForm = 0.12f;
        public float smooth = 6f;

        void Start()
        {
            if (target == null) return;
            transform.position = target.position + offset;
            transform.rotation = Quaternion.LookRotation(-offset);
        }

        void LateUpdate()
        {
            if (target == null) return;

            int form = PlayerStats.Instance != null ? PlayerStats.Instance.Form : 0;
            Vector3 want = target.position + offset * (1f + zoomPerForm * form);

            transform.position = Vector3.Lerp(transform.position, want, smooth * Time.deltaTime);
            transform.rotation = Quaternion.LookRotation(-offset);
        }
    }
}
