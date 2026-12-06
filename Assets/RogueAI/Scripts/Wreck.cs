using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// What is left of a machine after the killing blow: its body, thrown away from the
    /// robot, tumbling and gone in a moment. Looks only: it has no collider and no health.
    /// </summary>
    public class Wreck : MonoBehaviour
    {
        Vector3 velocity;
        Vector3 spin;
        float life, age;
        Vector3 startScale;
        float floor;

        /// <summary>Takes a destroyed machine's body and throws it along <paramref name="direction"/>.</summary>
        public static void Throw(Transform body, Vector3 direction, float speed, float seconds)
        {
            if (body == null || seconds <= 0f) return;
            body.SetParent(null, true);
            foreach (Collider c in body.GetComponentsInChildren<Collider>()) Destroy(c);
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) direction = Random.insideUnitSphere;
            direction.y = 0f;
            direction.Normalize();

            Wreck w = body.gameObject.AddComponent<Wreck>();
            w.velocity = direction * speed + Vector3.up * speed * 0.6f;
            w.spin = new Vector3(Random.Range(-1f, 1f), Random.Range(-0.4f, 0.4f), Random.Range(-1f, 1f)) * 300f;
            w.life = seconds;
            w.startScale = body.localScale;
            w.floor = body.position.y;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            if (age >= life)
            {
                Destroy(gameObject);
                return;
            }
            velocity += Vector3.down * 22f * dt;
            Vector3 p = transform.position + velocity * dt;
            if (p.y < floor && velocity.y < 0f)
            {
                p.y = floor;
                velocity = new Vector3(velocity.x * 0.55f, -velocity.y * 0.3f, velocity.z * 0.55f);
                spin *= 0.5f;
            }
            transform.position = p;
            transform.Rotate(spin * dt, Space.World);
            // Gone by shrinking over the last part of its flight, not by popping out.
            float t = age / life;
            transform.localScale = startScale * (t < 0.55f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.55f) / 0.45f));
        }
    }
}
