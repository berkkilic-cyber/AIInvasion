using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RogueAI
{
    /// <summary>Placeholder art helpers: coloured primitives that work in URP and Built-in.</summary>
    public static class MaterialFactory
    {
        static readonly Dictionary<Color, Material> Cache = new Dictionary<Color, Material>();
        static Shader lit;

        public static Material Get(Color color)
        {
            if (Cache.TryGetValue(color, out Material cached) && cached != null) return cached;

            if (lit == null)
            {
                if (GraphicsSettings.currentRenderPipeline != null)
                    lit = Shader.Find("Universal Render Pipeline/Lit");
                if (lit == null) lit = Shader.Find("Standard");
                if (lit == null) lit = Shader.Find("Sprites/Default");
            }

            var mat = new Material(lit);
            mat.color = color;
            Cache[color] = mat;
            return mat;
        }

        public static GameObject Prim(PrimitiveType type, Transform parent, Vector3 localPos,
            Vector3 localScale, Color color, bool keepCollider = false)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = Get(color);

            if (!keepCollider)
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null)
                {
                    col.enabled = false;
                    Object.Destroy(col);
                }
            }
            return go;
        }
    }
}
