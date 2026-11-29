using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// Loads the Blender models (prefab variants under a Resources folder) and recolours them.
    /// Every caller keeps its primitive build as a fallback for when a model is missing.
    /// </summary>
    public static class ModelLibrary
    {
        /// <summary>Material the models use for the parts the game recolours per rank.</summary>
        const string TintMaterial = "RAI_Tint";

        static readonly Dictionary<string, GameObject> Cache = new Dictionary<string, GameObject>();

        /// <summary>Instantiates the model at a Resources path under a parent. Null if it does not exist.</summary>
        public static GameObject Spawn(string path, Transform parent)
        {
            if (!Cache.TryGetValue(path, out GameObject prefab) || prefab == null)
            {
                prefab = Resources.Load<GameObject>(path);
                Cache[path] = prefab;
            }
            if (prefab == null) return null;

            GameObject go = Object.Instantiate(prefab, parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            return go;
        }

        /// <summary>Same, with the tint parts painted in a colour.</summary>
        public static GameObject Spawn(string path, Transform parent, Color tint)
        {
            GameObject go = Spawn(path, parent);
            if (go != null) Tint(go, tint);
            return go;
        }

        /// <summary>
        /// Repaints every tint material on the model in a colour. The paint is a copy of the
        /// model's own material, so the baked shading and finish from Blender survive.
        /// </summary>
        public static void Tint(GameObject model, Color color)
        {
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || !mats[i].name.StartsWith(TintMaterial)) continue;
                    mats[i] = Painted(mats[i], color);
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        static readonly Dictionary<Material, Dictionary<Color, Material>> Paints = new Dictionary<Material, Dictionary<Color, Material>>();

        /// <summary>One shared copy of a material per colour, so tinting does not break batching.</summary>
        static Material Painted(Material source, Color color)
        {
            if (!Paints.TryGetValue(source, out Dictionary<Color, Material> byColor))
            {
                byColor = new Dictionary<Color, Material>();
                Paints[source] = byColor;
            }
            if (!byColor.TryGetValue(color, out Material paint) || paint == null)
            {
                paint = new Material(source) { color = color };
                byColor[color] = paint;
            }
            return paint;
        }

        /// <summary>Direct child whose name ends with a suffix, e.g. "_Tank".</summary>
        public static Transform FindPart(Transform model, string suffix)
        {
            foreach (Transform child in model)
                if (child.name.EndsWith(suffix)) return child;
            return null;
        }
    }
}
