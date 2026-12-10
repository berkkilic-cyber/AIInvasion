using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RogueAI
{
    /// <summary>
    /// Turns the building's hundreds of separate pieces (wall cells, props, floor paint)
    /// into a few meshes: one per room and material. Nothing in the building moves, so it
    /// looks the same and costs a phone far fewer draw calls. Merging per room keeps
    /// off-screen rooms from being drawn.
    ///
    /// A mesh can only be merged if it is readable (Read/Write on in its import settings);
    /// one that is not is simply left as it was.
    /// </summary>
    public static class StaticMerge
    {
        class Group
        {
            public Material material;
            public int room;
            public readonly List<CombineInstance> parts = new List<CombineInstance>();
            public int vertices;
            public ShadowCastingMode shadows = ShadowCastingMode.Off;
        }

        /// <summary>Merges every mesh under the root. Returns how many separate pieces went into how many meshes.</summary>
        public static void Combine(Transform root, out int pieces, out int meshes)
        {
            pieces = 0;
            meshes = 0;
            var groups = new Dictionary<long, Group>();
            Matrix4x4 toRoot = root.worldToLocalMatrix;

            foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(false))
            {
                MeshFilter filter = renderer.GetComponent<MeshFilter>();
                Mesh mesh = filter != null ? filter.sharedMesh : null;
                if (mesh == null || !mesh.isReadable || !renderer.enabled) continue;
                if (renderer.GetComponentInParent<ExitDoor>() != null) continue; // the exit door moves (1.3)

                Material[] materials = renderer.sharedMaterials;
                int room = RoomIndex(renderer.bounds.center);
                Matrix4x4 matrix = toRoot * renderer.transform.localToWorldMatrix;
                bool used = false;

                for (int sub = 0; sub < mesh.subMeshCount && sub < materials.Length; sub++)
                {
                    Material material = materials[sub];
                    if (material == null) continue;

                    long key = ((long)room << 32) ^ (uint)material.GetInstanceID();
                    if (!groups.TryGetValue(key, out Group group))
                    {
                        group = new Group { material = material, room = room };
                        groups[key] = group;
                    }
                    group.parts.Add(new CombineInstance { mesh = mesh, subMeshIndex = sub, transform = matrix });
                    group.vertices += mesh.vertexCount;
                    if (renderer.shadowCastingMode != ShadowCastingMode.Off) group.shadows = ShadowCastingMode.On;
                    used = true;
                }

                if (!used) continue;
                renderer.enabled = false;
                pieces++;
            }

            var holder = new GameObject("Merged").transform;
            holder.SetParent(root, false);
            foreach (Group group in groups.Values)
            {
                var mesh = new Mesh { name = "Merged " + group.material.name };
                if (group.vertices > 65000) mesh.indexFormat = IndexFormat.UInt32;
                mesh.CombineMeshes(group.parts.ToArray(), true, true);

                var go = new GameObject("Room " + group.room + " " + group.material.name);
                go.transform.SetParent(holder, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer merged = go.AddComponent<MeshRenderer>();
                merged.sharedMaterial = group.material;
                merged.shadowCastingMode = group.shadows;
                meshes++;
            }
        }

        static int RoomIndex(Vector3 position)
        {
            Territory.Room room = Territory.RoomAt(position);
            for (int i = 0; i < Territory.Rooms.Length; i++)
                if (Territory.Rooms[i] == room) return i;
            return 0;
        }
    }
}
