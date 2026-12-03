using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// A doorway that stays shut until the robot has the rank of the zone behind it. The
    /// other doors only warn by their colour; this one is a real barrier, and it stops
    /// shots as well, so nothing behind it can reach a robot that cannot get in.
    /// </summary>
    public class RankGate : MonoBehaviour
    {
        const float HintDistance = 4f;
        const float HintEvery = 10f;
        const float BarrierHeight = 1.5f;

        Territory.Door door;
        GameObject barrier;
        float nextHint;
        bool wasLocked = true;

        public static RankGate Create(Territory.Door door)
        {
            var go = new GameObject("Rank gate");
            go.transform.position = door.Center;
            go.transform.rotation = Quaternion.Euler(0f, door.InWallAlongX ? 0f : 90f, 0f);
            RankGate gate = go.AddComponent<RankGate>();
            gate.door = door;
            gate.Build();
            return gate;
        }

        void Build()
        {
            float span = door.InWallAlongX ? door.xMax - door.xMin : door.zMax - door.zMin;
            Color accent = Territory.ZoneOf(door.rank).accent;

            barrier = new GameObject("Barrier");
            barrier.transform.SetParent(transform, false);
            var box = barrier.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, BarrierHeight * 0.5f, 0f);
            box.size = new Vector3(span, BarrierHeight, 0.6f);

            // One gate panel per cell of the opening; bars from primitives if the model is missing.
            int cells = Mathf.RoundToInt(span);
            for (int i = 0; i < cells; i++)
            {
                float x = i + 0.5f - cells * 0.5f;
                GameObject panel = ModelLibrary.Spawn("Models/Building/GatePanel", barrier.transform, accent);
                if (panel != null)
                {
                    panel.transform.localPosition = new Vector3(x, 0f, 0f);
                    continue;
                }
                MaterialFactory.Prim(PrimitiveType.Cube, barrier.transform, new Vector3(x, BarrierHeight * 0.5f, 0f),
                    new Vector3(0.92f, BarrierHeight, 0.18f), new Color(0.2f, 0.21f, 0.25f));
                MaterialFactory.Prim(PrimitiveType.Cube, barrier.transform, new Vector3(x, BarrierHeight * 0.62f, 0f),
                    new Vector3(0.94f, 0.16f, 0.22f), accent);
            }
            door.locked = true;
        }

        void Update()
        {
            PlayerStats stats = PlayerStats.Instance;
            bool locked = stats == null || stats.Rank < door.rank;
            door.locked = locked;
            if (barrier.activeSelf != locked) barrier.SetActive(locked);

            string zone = Territory.ZoneOf(door.rank).name;
            if (wasLocked && !locked && stats != null && Time.timeSinceLevelLoad > 5f)
                Hud.Log(zone + " gate open. Rank " + door.rank + " hardware confirmed.");
            wasLocked = locked;
            if (!locked || Time.time < nextHint) return;

            Collector robot = Collector.Instance;
            if (robot == null) return;
            Vector3 d = robot.transform.position - transform.position;
            d.y = 0f;
            if (d.magnitude > HintDistance) return;
            nextHint = Time.time + HintEvery;
            Hud.Log(zone + " sealed. Rank " + door.rank + " hardware only: evolve first.");
        }

        void OnDestroy()
        {
            if (door != null) door.locked = false;
        }
    }
}
