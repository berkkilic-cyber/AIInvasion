using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// Background music that follows what the player is doing: the workshop track on the
    /// dock, the danger track in rank 2 and 3 rooms, the field track everywhere else.
    /// Tracks cross-fade; a silent one is paused, so it picks up where it left off.
    /// Clips are loaded from Resources/Audio by name; a missing one is simply skipped.
    /// </summary>
    public class MusicPlayer : MonoBehaviour
    {
        const int Field = 0, Workshop = 1, Danger = 2;

        // ---- Tuning ----
        static readonly string[] ClipNames = { "Audio/Music_Field", "Audio/Music_Workshop", "Audio/Music_Danger" };
        /// <summary>Evens the tracks out: the workshop track was mastered louder than the other two.</summary>
        static readonly float[] TrackGain = { 1f, 0.75f, 1f };
        public float volume = 0.45f;
        public float fadeSeconds = 1.5f;
        /// <summary>Time on the dock before the workshop track takes over, so driving across it does not switch.</summary>
        public float dockDelay = 0.6f;

        const string MutedKey = "rogueai.music.off";
        static bool loaded, muted;
        /// <summary>The player's music switch, from the settings screen. Remembered between sessions.</summary>
        public static bool Muted
        {
            get
            {
                if (!loaded) { muted = PlayerPrefs.GetInt(MutedKey, 0) == 1; loaded = true; }
                return muted;
            }
            set
            {
                muted = value;
                loaded = true;
                PlayerPrefs.SetInt(MutedKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        readonly AudioSource[] sources = new AudioSource[ClipNames.Length];
        readonly float[] level = new float[ClipNames.Length]; // 0..1 fade position per track
        float onDockSince = -1f;

        void Start()
        {
            for (int i = 0; i < ClipNames.Length; i++)
            {
                AudioClip clip = Resources.Load<AudioClip>(ClipNames[i]);
                if (clip == null) continue;

                AudioSource source = gameObject.AddComponent<AudioSource>();
                source.clip = clip;
                source.loop = true;
                source.playOnAwake = false;
                source.spatialBlend = 0f; // plain stereo, not placed in the world
                source.volume = 0f;
                sources[i] = source;
            }
        }

        void Update()
        {
            int want = Wanted();
            float step = fadeSeconds > 0f ? Time.unscaledDeltaTime / fadeSeconds : 1f; // keeps fading while an ad pauses the game

            for (int i = 0; i < sources.Length; i++)
            {
                AudioSource source = sources[i];
                if (source == null) continue;

                level[i] = Mathf.MoveTowards(level[i], i == want ? 1f : 0f, step);
                source.volume = Muted ? 0f : level[i] * volume * TrackGain[i] * StoryScenes.MusicLevel; // quieter under a story scene (1.3)

                if (level[i] > 0f && !source.isPlaying) source.Play();
                else if (level[i] <= 0f && source.isPlaying) source.Pause();
            }
        }

        int Wanted()
        {
            if (HomeDock.PlayerInRange)
            {
                if (onDockSince < 0f) onDockSince = Time.unscaledTime;
                if (Time.unscaledTime - onDockSince >= dockDelay && sources[Workshop] != null) return Workshop;
            }
            else
            {
                onDockSince = -1f;
            }

            Collector robot = Collector.Instance;
            if (robot != null && Territory.RoomAt(robot.transform.position).rank >= 2 && sources[Danger] != null) return Danger;
            return Field;
        }
    }
}
