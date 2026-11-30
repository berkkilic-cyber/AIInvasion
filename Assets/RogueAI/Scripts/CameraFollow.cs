using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// Top-down follow camera. In the field it sits close while the collect ring is small
    /// and pulls back as Range grows, so the ring always just fits the screen. On the dock
    /// it swoops in low and close, with the robot held in the upper part of the screen
    /// above the upgrade panel, so every purchase can be watched.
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

        /// <summary>Camera position relative to the robot while it is parked on the dock.</summary>
        public Vector3 workshopOffset = new Vector3(0f, 3.1f, -3.9f);
        /// <summary>Bigger forms need the camera further back.</summary>
        public float workshopZoomPerForm = 0.22f;
        /// <summary>How far above the middle of the screen the robot sits, as a fraction of half the screen height.</summary>
        public float workshopLift = 0.42f;

        /// <summary>How tall each form stands, so the dock view frames the whole body, head included.</summary>
        static readonly float[] FormHeight = { 0.3f, 0.3f, 1f, 1.95f, 3.4f };
        /// <summary>Extra distance for the War Machine, on top of the per-form zoom.</summary>
        public float workshopZoomWarMachine = 0.5f;

        Camera cam;

        void Start()
        {
            cam = GetComponent<Camera>();
            if (target == null) return;
            transform.position = target.position + offset * Zoom();
            transform.rotation = Quaternion.LookRotation(-offset);
        }

        void LateUpdate()
        {
            if (target == null) return;

            Vector3 wantPos;
            Quaternion wantRot;
            if (HomeDock.PlayerInRange)
            {
                int form = PlayerStats.Instance != null ? PlayerStats.Instance.Form : 0;
                float height = FormHeight[Mathf.Clamp(form, 0, FormHeight.Length - 1)];
                Vector3 off = workshopOffset * (1f + workshopZoomPerForm * form + (form >= 4 ? workshopZoomWarMachine : 0f));
                wantRot = Quaternion.LookRotation(-off);

                // Slide the camera down its own up axis, which moves the robot up the screen.
                bool portrait = Screen.height > Screen.width;
                float fov = cam != null ? cam.fieldOfView : 60f;
                // Aim at the middle of the body and lift a tall one less, or its head ends up under the status bars.
                float liftShare = Mathf.Max(0.2f, workshopLift - 0.03f * height);
                float lift = off.magnitude * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * (portrait ? liftShare : liftShare * 0.4f);
                wantPos = target.position + Vector3.up * Mathf.Max(0.4f, height * 0.5f) + off - (wantRot * Vector3.up) * lift;
            }
            else
            {
                wantPos = target.position + offset * Zoom();
                wantRot = Quaternion.LookRotation(-offset);
            }

            float k = smooth * Time.deltaTime;
            transform.position = Vector3.Lerp(transform.position, wantPos, k);
            transform.rotation = Quaternion.Slerp(transform.rotation, wantRot, k);
        }

        float Zoom()
        {
            float range = PlayerStats.Instance != null ? PlayerStats.Instance.Range : 2f;
            float perMetre = Screen.height > Screen.width ? portraitZoomPerMetre : landscapeZoomPerMetre;
            return Mathf.Max(minZoom, range * perMetre);
        }
    }
}
