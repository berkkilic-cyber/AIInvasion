using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// Takes a model that was exported as one mesh apart again (1.3). The exit door's two leaves
    /// are merged into its frame in the file, but they do not touch it, so they can be found:
    /// triangles that share corners belong together, and the caller says which group each piece goes in.
    /// </summary>
    public static class MeshPieces
    {
        /// <summary>
        /// Groups a mesh's loose pieces. <paramref name="groupOf"/> gets a piece's bounds, in the mesh's own
        /// space, and answers with a group from 0 up. The result has one mesh per group (null if it is empty),
        /// with the same materials in the same order.
        /// </summary>
        public static Mesh[] Split(Mesh source, int groups, System.Func<Bounds, int> groupOf)
        {
            Vector3[] v = source.vertices;
            var parent = new int[v.Length];
            var first = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < v.Length; i++)
            {
                parent[i] = i;
                // The importer splits a corner wherever the faces round it differ, so corners are matched by place.
                var place = Vector3Int.RoundToInt(v[i] * 20000f);
                if (first.TryGetValue(place, out int same)) parent[i] = same;
                else first[place] = i;
            }

            var triangles = new int[source.subMeshCount][];
            for (int s = 0; s < triangles.Length; s++)
            {
                triangles[s] = source.GetTriangles(s);
                for (int t = 0; t < triangles[s].Length; t += 3)
                {
                    Join(parent, triangles[s][t], triangles[s][t + 1]);
                    Join(parent, triangles[s][t], triangles[s][t + 2]);
                }
            }

            var bounds = new Dictionary<int, Bounds>();
            for (int i = 0; i < v.Length; i++)
            {
                int root = Find(parent, i);
                if (bounds.TryGetValue(root, out Bounds b)) b.Encapsulate(v[i]);
                else b = new Bounds(v[i], Vector3.zero);
                bounds[root] = b;
            }
            var group = new Dictionary<int, int>();
            foreach (KeyValuePair<int, Bounds> piece in bounds) group[piece.Key] = Mathf.Clamp(groupOf(piece.Value), 0, groups - 1);

            var result = new Mesh[groups];
            for (int g = 0; g < groups; g++)
            {
                bool any = false;
                var lists = new List<int>[triangles.Length];
                for (int s = 0; s < triangles.Length; s++)
                {
                    lists[s] = new List<int>();
                    for (int t = 0; t < triangles[s].Length; t += 3)
                    {
                        if (group[Find(parent, triangles[s][t])] != g) continue;
                        lists[s].Add(triangles[s][t]);
                        lists[s].Add(triangles[s][t + 1]);
                        lists[s].Add(triangles[s][t + 2]);
                        any = true;
                    }
                }
                if (!any) continue;
                Mesh mesh = Object.Instantiate(source); // keeps normals, colours and the rest
                mesh.name = source.name + " " + g;
                for (int s = 0; s < lists.Length; s++) mesh.SetTriangles(lists[s], s);
                mesh.RecalculateBounds();
                result[g] = mesh;
            }
            return result;
        }

        static int Find(int[] parent, int i)
        {
            while (parent[i] != i)
            {
                parent[i] = parent[parent[i]];
                i = parent[i];
            }
            return i;
        }

        static void Join(int[] parent, int a, int b)
        {
            a = Find(parent, a);
            b = Find(parent, b);
            if (a != b) parent[b] = a;
        }
    }
}
