using UnityEngine;

namespace RogueAI
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMover : MonoBehaviour
    {
        CharacterController cc;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
        }

        void Update()
        {
            Vector2 d = VirtualJoystick.Direction;
            Vector3 move = new Vector3(d.x, 0f, d.y);
            float speed = PlayerStats.Instance != null ? PlayerStats.Instance.Speed : 4f;

            // Constant downward push keeps the controller on the floor.
            cc.Move((move * speed + Vector3.down * 9f) * Time.deltaTime);

            if (move.sqrMagnitude > 0.01f)
            {
                Quaternion look = Quaternion.LookRotation(move);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, 12f * Time.deltaTime);
            }
        }
    }
}
