using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// The scene is built in code from primitives (spheres, cylinders, planes). A phone
    /// build strips engine parts no script mentions, and a primitive whose collider type
    /// was stripped fails to appear. Naming the types here keeps them in the build.
    /// Nothing uses this class.
    /// </summary>
    class BuildKeep : MonoBehaviour
    {
#pragma warning disable 0169
        BoxCollider box;
        SphereCollider sphere;
        CapsuleCollider capsule;
        MeshCollider mesh;
        MeshFilter filter;
        MeshRenderer meshRenderer;
#pragma warning restore 0169
    }
}
