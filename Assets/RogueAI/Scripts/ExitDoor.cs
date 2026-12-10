using System.Collections;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// The lab's exit door (1.3). The door model is one mesh (its two leaves are merged in
    /// the model), so it cannot part in the middle: when OPEN is pressed the whole blast door
    /// and its sign sink into the floor, and the dark way out behind it is left. The door's
    /// pieces are kept out of the building merge (StaticMerge skips this component) so they
    /// can move. Once open it stays open: a later launch builds it already open.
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
            StartCoroutine(Sink());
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
