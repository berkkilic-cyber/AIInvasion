using System.Collections;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// The lab's exit door (1.3). When OPEN is pressed the story scene "The exit" shows the two
    /// leaves parting, and the door in the room is open when it ends. With scenes switched off the
    /// whole blast door and its sign sink into the floor instead. Either way the dark way out
    /// behind it is left. The door's pieces are kept out of the building merge (StaticMerge skips
    /// this component) so they can move. Once open it stays open: a later launch builds it already open.
    /// </summary>
    public class ExitDoor : MonoBehaviour
    {
        /// <summary>The model and the sign: what sinks.</summary>
        public Transform Leaves;
        /// <summary>The dark opening behind the door.</summary>
        public GameObject Opening;
        /// <summary>How far the door sinks, metres.</summary>
        public float Drop = 4.5f;

        void OnEnable()
        {
            Story.DoorOpening += Play;
        }

        /// <summary>Call once the parts are set: a door opened in an earlier game is built open.</summary>
        public void Init()
        {
            if (Opening != null) Opening.SetActive(false);
            if (Story.ExitOpen && Sectors.InLab) ShowOpen(); // in the factory this door is the military exit: shut
        }

        void OnDisable()
        {
            Story.DoorOpening -= Play;
        }

        void ShowOpen()
        {
            if (Leaves != null) Leaves.gameObject.SetActive(false);
            if (Opening != null) Opening.SetActive(true);
        }

        void Play()
        {
            if (!Balance.Data.story.scenes.enabled)
            {
                StartCoroutine(Sink());
                return;
            }
            StoryScenes.Play(StorySceneBook.Exit, () =>
            {
                ShowOpen();
                Story.DoorOpened();
            });
        }

        /// <summary>
        /// The door model is one mesh with everything merged into it. Its moving pieces are still loose, so they can be
        /// taken out by where they are: 0 the frame, 1 the left leaf, 2 the right leaf (as seen from the front), 3 the wheel.
        /// <paramref name="upright"/> turns the mesh's own space into the door's: metres, y up, the door's face along x.
        /// </summary>
        public static Mesh[] Split(Mesh door, Matrix4x4 upright)
        {
            return MeshPieces.Split(door, 4, piece =>
            {
                Vector3 a = upright.MultiplyPoint3x4(piece.min), b = upright.MultiplyPoint3x4(piece.max);
                Vector3 low = Vector3.Min(a, b), high = Vector3.Max(a, b);
                float middle = (low.x + high.x) * 0.5f;
                if (Mathf.Abs(low.x + high.x) < 0.02f && low.y > 0.8f && high.y < 1.7f) return 3;
                bool leaf = low.x >= -2.105f && high.x <= 2.105f && high.y <= 2.105f && low.y >= 0.07f && high.z - low.z < 0.35f && high.x - low.x < 2.2f;
                // The front faces +z, so the viewer's left is the door's +x.
                return !leaf ? 0 : middle > 0f ? 1 : 2;
            });
        }

        IEnumerator Sink()
        {
            if (Opening != null) Opening.SetActive(true);
            float seconds = Mathf.Max(0.1f, Balance.Data.story.doorOpenSeconds);
            Vector3 start = Leaves != null ? Leaves.localPosition : Vector3.zero;
            Vector3 dust = transform.position + Vector3.up * 0.5f;
            Sfx.Play(Sfx.Id.Evolve);
            Haptics.Success();
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                if (Leaves != null) Leaves.localPosition = start + Vector3.down * (Drop * k);
                if (Random.value < 0.35f) Fx.Burst(dust + new Vector3(Random.Range(-3.5f, 3.5f), 0f, -1.2f), new Color(0.7f, 0.68f, 0.62f), 4);
                yield return null;
            }
            ShowOpen();
            Story.DoorOpened();
        }
    }
}
