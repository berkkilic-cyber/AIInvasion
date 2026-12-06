using UnityEngine;

namespace RogueAI
{
    /// <summary>Small one-shot particle effects, all drawn by one shared particle system.</summary>
    public static class Fx
    {
        static ParticleSystem sparks, flashes, shells, chunks;

        /// <summary>Pieces of a destroyed machine, thrown about where it fell (or along a direction, if one is given).</summary>
        public static void Debris(Vector3 position, Vector3 direction, Color color, int count, float size)
        {
            if (count <= 0) return;
            if (chunks == null)
            {
                chunks = OneShot("FxDebris", 300, 0.7f, 0.2f, 2.6f, Color.white, 0.7f);
                var renderer = chunks.GetComponent<ParticleSystemRenderer>();
                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                renderer.renderMode = ParticleSystemRenderMode.Mesh;
                renderer.mesh = cube.GetComponent<MeshFilter>().sharedMesh;
                Object.Destroy(cube);
            }
            direction.y = 0f;
            direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.zero;
            var p = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                p.position = position + Random.insideUnitSphere * 0.25f * size;
                p.velocity = direction * Random.Range(1.5f, 4f) + Random.insideUnitSphere * 2f + Vector3.up * Random.Range(2f, 4.5f);
                p.startSize = Random.Range(0.1f, 0.22f) * Mathf.Sqrt(Mathf.Max(0.3f, size));
                p.startLifetime = Random.Range(0.45f, 0.75f);
                p.startColor = Color.Lerp(color, i % 3 == 0 ? Color.black : Color.white, i % 3 == 0 ? 0.55f : 0.12f);
                p.rotation3D = Random.insideUnitSphere * 360f;
                p.angularVelocity3D = Random.insideUnitSphere * 720f;
                chunks.Emit(p, 1);
            }
        }

        /// <summary>A burst of sparks: a few on every hit, more when something breaks.</summary>
        public static void Burst(Vector3 position, Color color, int count)
        {
            Ensure();
            sparks.transform.position = position;
            ParticleSystem.MainModule main = sparks.main;
            main.startColor = color;
            sparks.Emit(count);
        }

        /// <summary>A gun going off: a bright puff at the barrel and a few streaks thrown forward.</summary>
        public static void MuzzleFlash(Vector3 position, Vector3 direction, Color color, float size)
        {
            EnsureGuns();
            var p = new ParticleSystem.EmitParams();
            p.position = position;
            p.velocity = direction * 0.5f;
            p.startSize = 0.5f * size;
            p.startLifetime = 0.07f;
            p.startColor = Color.Lerp(color, Color.white, 0.3f);
            flashes.Emit(p, 1);

            p.startColor = color;
            for (int i = 0; i < 3; i++)
            {
                p.velocity = (direction + Random.insideUnitSphere * 0.35f) * (Random.Range(3f, 7f) * size);
                p.startSize = Random.Range(0.1f, 0.2f) * size;
                p.startLifetime = Random.Range(0.05f, 0.1f);
                flashes.Emit(p, 1);
            }
        }

        /// <summary>A spent shell thrown out of the gun's side, to drop on the floor.</summary>
        public static void Shell(Vector3 position, Vector3 side, float size)
        {
            EnsureGuns();
            var p = new ParticleSystem.EmitParams();
            p.position = position;
            p.velocity = side * Random.Range(1.2f, 2.2f) + Vector3.up * Random.Range(1.5f, 2.5f);
            p.startSize = 0.07f * Mathf.Sqrt(size);
            shells.Emit(p, 1);
        }

        static void EnsureGuns()
        {
            if (flashes != null && shells != null) return;

            flashes = OneShot("FxMuzzleFlash", 200, 0.07f, 0.3f, 0f, Color.white, 0.4f);
            shells = OneShot("FxShells", 200, 0.55f, 0.07f, 2.5f, new Color(0.9f, 0.68f, 0.22f), 0.75f);

            // A shell is a short brass rod, drawn along the way it tumbles.
            var renderer = shells.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0f;
            renderer.lengthScale = 2.4f;
        }

        /// <summary>A particle system that only ever emits what it is told to, at the place it is told.</summary>
        static ParticleSystem OneShot(string name, int max, float lifetime, float size, float gravity, Color color, float fadeFrom)
        {
            var go = new GameObject(name);
            ParticleSystem system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = system.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = lifetime;
            main.startSpeed = 0f;
            main.startSize = size;
            main.startColor = color;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;

            ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, fadeFrom), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null) renderer.sharedMaterial = new Material(shader);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return system;
        }

        static void Ensure()
        {
            if (sparks != null) return;

            var go = new GameObject("FxSparks");
            sparks = go.AddComponent<ParticleSystem>();
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = sparks.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            main.gravityModifier = 1.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 600;

            ParticleSystem.EmissionModule emission = sparks.emission;
            emission.enabled = false;

            ParticleSystem.ShapeModule shape = sparks.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.12f;

            ParticleSystem.ColorOverLifetimeModule fade = sparks.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null) renderer.sharedMaterial = new Material(shader);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
