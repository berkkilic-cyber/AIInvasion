using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>The load left behind where the robot died: a beacon plus the scrap, until it is all recovered.</summary>
    public class DroppedLoad : MonoBehaviour
    {
        static readonly Color LoadColor = new Color(1f, 0.5f, 0.1f);

        List<Pickup> pieces;

        public static DroppedLoad Create(Vector3 where, int amount)
        {
            var go = new GameObject("DroppedLoad");
            go.transform.position = new Vector3(where.x, 0f, where.z);

            // Tall marker so the crash site is easy to find again.
            MaterialFactory.Prim(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 1.5f, 0f),
                new Vector3(0.1f, 1.5f, 0.1f), LoadColor);

            DroppedLoad load = go.AddComponent<DroppedLoad>();
            load.pieces = Pickup.Scatter(go.transform, Vector3.zero, amount, 1.1f, LoadColor, LoadColor);
            foreach (Pickup piece in load.pieces) piece.IgnoreCapacity = true;
            return load;
        }

        void Update()
        {
            if (pieces == null) return;
            for (int i = 0; i < pieces.Count; i++)
                if (pieces[i] != null) return;

            Hud.Log("Load recovered.");
            Destroy(gameObject);
        }
    }
}
