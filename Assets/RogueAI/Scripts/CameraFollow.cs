using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// Top-down follow camera. In the field it sits close while the collect ring is small
    /// and pulls back as Range grows, so the ring always just fits the screen; on top of
    /// that come the tunable view settings in balance.json ("camera": overall zoom, a step
    /// per form, a step for named rooms, and the robot held a little below the middle of
    /// the screen because the status bars cover the top). On the dock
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

        /// <summary>
        /// How much further out the camera stands than it did in 1.0, eased like the camera
        /// itself. Health bars and beacons in the world grow by it, so they keep the size
        /// they had on screen.
        /// </summary>
        public static float ExtraZoom { get; private set; } = 1f;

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
            ExtraZoom = WantedExtraZoom();
            transform.rotation = Quaternion.LookRotation(-offset);
            transform.position = FieldPosition(transform.rotation, ExtraZoom);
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
                if (Hud.DockPanelFolded) liftShare = Balance.Data.camera.dockFoldedLift; // the panel is down (1.3): the whole robot, just above the middle
                float lift = off.magnitude * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * (portrait ? liftShare : liftShare * 0.4f);
                wantPos = target.position + Vector3.up * Mathf.Max(0.4f, height * 0.5f) + off - (wantRot * Vector3.up) * lift;
            }
            else
            {
                wantRot = Quaternion.LookRotation(-offset);
                wantPos = FieldPosition(wantRot, WantedExtraZoom());
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Showcase.Camera)
            {
                // Footage mode: closer and lower, aimed at the middle of the body.
                int form = PlayerStats.Instance != null ? PlayerStats.Instance.Form : 0;
                float height = FormHeight[Mathf.Clamp(form, 0, FormHeight.Length - 1)];
                float distance = HomeDock.PlayerInRange
                    ? (workshopOffset * (1f + workshopZoomPerForm * form + (form >= 4 ? workshopZoomWarMachine : 0f))).magnitude * 0.85f
                    : (offset * (Zoom() * WantedExtraZoom())).magnitude * Showcase.Closer;
                wantRot = Quaternion.Euler(HomeDock.PlayerInRange ? Mathf.Min(Showcase.Pitch, 36f) : Showcase.Pitch, 0f, 0f);
                float fov = cam != null ? cam.fieldOfView : 60f;
                float lift = distance * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * (HomeDock.PlayerInRange ? Showcase.DockLift : Showcase.Lift);
                wantPos = target.position + Vector3.up * Mathf.Max(0.3f, height * 0.5f) - (wantRot * Vector3.forward) * distance - (wantRot * Vector3.up) * lift;
            }
#endif

            // Every change (a new form, a longer Range, another room, on and off the dock) eases
            // in: 95% of the way after smoothSeconds.
            float k = Mathf.Clamp01(3f / Mathf.Max(0.05f, Balance.Data.camera.smoothSeconds) * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, wantPos, k);
            transform.rotation = Quaternion.Slerp(transform.rotation, wantRot, k);
            ExtraZoom = Mathf.Lerp(ExtraZoom, WantedExtraZoom(), k);
        }

        /// <summary>Where the camera stands in the field: back along its offset, and raised so the robot sits below the middle.</summary>
        Vector3 FieldPosition(Quaternion rotation, float extraZoom)
        {
            Vector3 off = offset * (Zoom() * extraZoom);
            float fov = cam != null ? cam.fieldOfView : 60f;
            float lift = off.magnitude * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * Balance.Data.camera.belowCentre;
            return target.position + off + (rotation * Vector3.up) * lift;
        }

        /// <summary>The view settings multiplied together: overall, this form's, this room's.</summary>
        float WantedExtraZoom()
        {
            Balance.CameraView view = Balance.Data.camera;
            float zoom = view.zoom;
            if (PlayerStats.Instance != null && view.formZoom.Length > 0)
                zoom *= view.formZoom[Mathf.Clamp(PlayerStats.Instance.Form, 0, view.formZoom.Length - 1)];
            if (target != null && view.rooms.Length > 0)
            {
                string room = Territory.RoomAt(target.position).name;
                for (int i = 0; i < view.rooms.Length; i++)
                    if (view.rooms[i].room == room) zoom *= view.rooms[i].zoom;
            }
            return Mathf.Max(0.1f, zoom);
        }

        float Zoom()
        {
            float range = PlayerStats.Instance != null ? PlayerStats.Instance.Range : 2f;
            float perMetre = Screen.height > Screen.width ? portraitZoomPerMetre : landscapeZoomPerMetre;
            return Mathf.Max(minZoom, range * perMetre);
        }
    }
}
