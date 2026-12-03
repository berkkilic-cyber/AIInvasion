using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>The load left behind where the robot died: a beacon plus the scrap, until it is all recovered.</summary>
    public class DroppedLoad : MonoBehaviour
    {
        static readonly Color LoadColor = new Color(1f, 0.5f, 0.1f);

        readonly List<Pickup> pieces = new List<Pickup>();

        /// <param name="values">What each piece that was on board is worth.</param>
        public static DroppedLoad Create(Vector3 where, List<int> values)
        {
            var go = new GameObject("DroppedLoad");
            go.transform.position = new Vector3(where.x, 0f, where.z);

            // Tall marker so the crash site is easy to find again.
            Transform beacon = MaterialFactory.Prim(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 1.5f, 0f),
                new Vector3(0.1f, 1.5f, 0.1f), LoadColor).transform;

            DroppedLoad load = go.AddComponent<DroppedLoad>();
            load.beacon = beacon;
            float radius = 0.8f + 0.15f * Mathf.Sqrt(values.Count);
            for (int i = 0; i < values.Count; i++)
            {
                Vector2 r = Random.insideUnitCircle * radius;
                load.pieces.Add(Pickup.CreateLoadPiece(go.transform, new Vector3(r.x, 0f, r.y), values[i], LoadColor));
            }
            return load;
        }

        Transform beacon;

        void Update()
        {
            // As thick on screen as it was before the camera moved back.
            if (beacon != null) beacon.localScale = new Vector3(0.1f * CameraFollow.ExtraZoom, 1.5f, 0.1f * CameraFollow.ExtraZoom);

            for (int i = 0; i < pieces.Count; i++)
                if (pieces[i] != null) return;

            Hud.Log("Load recovered.");
            Destroy(gameObject);
        }
    }
}
