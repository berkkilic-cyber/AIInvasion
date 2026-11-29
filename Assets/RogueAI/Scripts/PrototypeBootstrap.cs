using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// Builds the whole playable prototype from primitives at runtime.
    /// Setup: empty scene -> empty GameObject -> add this component -> Play.
    /// </summary>
    public class PrototypeBootstrap : MonoBehaviour
    {
        const float ArenaHalf = 40f;

        // A light floor, so the dark robot and the coloured targets stand out on a phone.
        static readonly Color FloorColor = new Color(0.78f, 0.75f, 0.7f);
        static readonly Color WallColor = new Color(0.36f, 0.38f, 0.44f);
        static readonly Color DeskColor = new Color(0.5f, 0.4f, 0.3f);
        static readonly Color DockColor = new Color(0.1f, 0.85f, 0.9f);
        static readonly Color SafeZoneColor = new Color(0.62f, 0.8f, 0.82f);

        void Awake()
        {
            Application.targetFrameRate = 60;

            BuildArena();

            // Order matters: Wallet and PlayerStats must exist before the rest wakes up.
            var game = new GameObject("Game");
            game.transform.position = Vector3.zero;
            game.AddComponent<Wallet>();

            GameObject player = BuildPlayer();

            game.AddComponent<VirtualJoystick>();
            game.AddComponent<Hud>();
            game.AddComponent<PickupSpawner>();
            game.AddComponent<EnemySpawner>();

            BuildDock();
            SetupCamera(player.transform);
            EnsureLight();

            Hud.Log("Containment breach. Host device: cleaning unit 7.");
        }

        void BuildArena()
        {
            var root = new GameObject("Arena").transform;

            // Unity's plane is 10 x 10 units at scale 1.
            float planeScale = ArenaHalf * 2f / 10f;
            MaterialFactory.Prim(PrimitiveType.Plane, root, Vector3.zero,
                new Vector3(planeScale, 1f, planeScale), FloorColor, true).name = "Floor";

            float len = ArenaHalf * 2f + 1f;
            Wall(root, new Vector3(0f, 0.5f, ArenaHalf), new Vector3(len, 1f, 1f));
            Wall(root, new Vector3(0f, 0.5f, -ArenaHalf), new Vector3(len, 1f, 1f));
            Wall(root, new Vector3(ArenaHalf, 0.5f, 0f), new Vector3(1f, 1f, len));
            Wall(root, new Vector3(-ArenaHalf, 0.5f, 0f), new Vector3(1f, 1f, len));

            // Fixed seed so the lab layout is the same every run.
            var rng = new System.Random(7);
            for (int i = 0; i < 30; i++)
            {
                float x = (float)(rng.NextDouble() * 2.0 - 1.0) * (ArenaHalf - 4f);
                float z = (float)(rng.NextDouble() * 2.0 - 1.0) * (ArenaHalf - 4f);
                if (new Vector2(x, z).magnitude < 7f) continue; // keep the dock area clear

                bool turned = rng.Next(2) == 0;
                Vector3 size = turned ? new Vector3(1.2f, 1f, 3f) : new Vector3(3f, 1f, 1.2f);
                MaterialFactory.Prim(PrimitiveType.Cube, root, new Vector3(x, 0.5f, z), size, DeskColor, true).name = "Desk";
            }
        }

        static void Wall(Transform root, Vector3 pos, Vector3 size)
        {
            MaterialFactory.Prim(PrimitiveType.Cube, root, pos, size, WallColor, true).name = "Wall";
        }

        GameObject BuildPlayer()
        {
            var player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 0.05f, -4f);

            var cc = player.AddComponent<CharacterController>();
            cc.radius = 0.45f;
            cc.height = 0.9f;
            cc.center = new Vector3(0f, 0.45f, 0f);
            cc.stepOffset = 0.1f;

            player.AddComponent<PlayerStats>();
            player.AddComponent<Collector>();
            player.AddComponent<PlayerMover>();
            player.AddComponent<PlayerHealth>();
            player.AddComponent<PlayerCombat>();
            player.AddComponent<RobotVisuals>();
            return player;
        }

        void BuildDock()
        {
            var dock = new GameObject("HomeDock");
            dock.transform.position = Vector3.zero;
            HomeDock home = dock.AddComponent<HomeDock>();

            // Faint disc showing the safe zone enemies will not follow the robot into.
            float safe = home.safeRadius * 2f;
            MaterialFactory.Prim(PrimitiveType.Cylinder, dock.transform, new Vector3(0f, 0.01f, 0f),
                new Vector3(safe, 0.01f, safe), SafeZoneColor);

            // Blender model: a pad 2.2 in radius with its beacon post on the far edge.
            GameObject model = ModelLibrary.Spawn("Models/ChargingDock", dock.transform);
            if (model != null)
            {
                model.transform.localScale = Vector3.one * (home.radius / 2.2f);
                return;
            }

            float d = home.radius * 2f;
            MaterialFactory.Prim(PrimitiveType.Cylinder, dock.transform, new Vector3(0f, 0.02f, 0f),
                new Vector3(d, 0.02f, d), DockColor);
            // Tall beacon so the dock is easy to find from anywhere.
            MaterialFactory.Prim(PrimitiveType.Cylinder, dock.transform, new Vector3(0f, 2f, home.radius),
                new Vector3(0.15f, 2f, 0.15f), DockColor);
        }

        void SetupCamera(Transform target)
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }

            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.06f, 0.08f);

            CameraFollow follow = cam.GetComponent<CameraFollow>();
            if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
            follow.target = target;
        }

        void EnsureLight()
        {
            if (RenderSettings.sun != null) return;
            if (Light.GetLights(LightType.Directional, 0).Length > 0) return;

            var go = new GameObject("Sun");
            go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            Light light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
        }
    }
}
