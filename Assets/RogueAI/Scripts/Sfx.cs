using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// Sound effects. Every sound is synthesised here in code the first time one is needed:
    /// there are no audio files, so there is nothing to license (source: this file).
    /// Tuning is by ear: change the notes in Build() and the levels in Gain.
    /// </summary>
    public static class Sfx
    {
        public enum Id { Collect, Bank, Buy, Evolve, Hit, Destroy, Supply, Tap, Hurt, Down, Shot,
            // The story scenes' own (1.3).
            Flicker, ScreenOn, RobotTalk, BossTalk, Gulp, Step, Lunge, Crunch, Whoosh, Boom, Click, Spark }

        const string OffKey = "rogueai.sfx.off";
        const int Rate = 44100;
        const int Voices = 6;
        const float Master = 0.55f;

        const int Sine = 0, Triangle = 1, Square = 2;

        // Per sound, in Id order: its level, and the shortest gap between two plays so a
        // burst of pickups or hits does not turn into a buzz.
        static readonly float[] Gain = { 0.5f, 0.8f, 0.7f, 0.9f, 0.45f, 0.75f, 0.85f, 0.4f, 0.6f, 0.9f, 0.4f,
            0.4f, 0.8f, 0.22f, 0.5f, 0.7f, 0.3f, 0.5f, 1f, 0.6f, 1f, 0.3f, 0.35f };
        static readonly float[] MinGap = { 0.045f, 0f, 0f, 0f, 0.08f, 0.06f, 0f, 0.03f, 0.2f, 0f, 0.07f,
            0.03f, 0f, 0.03f, 0.04f, 0f, 0.05f, 0f, 0f, 0f, 0f, 0.03f, 0.03f };

        static bool loaded, off;
        static AudioSource[] voices;
        static AudioClip[] clips;
        static float[] lastPlayed;
        static int nextVoice;

        public static bool Enabled
        {
            get
            {
                if (!loaded) { off = PlayerPrefs.GetInt(OffKey, 0) == 1; loaded = true; }
                return !off;
            }
            set
            {
                off = !value;
                loaded = true;
                PlayerPrefs.SetInt(OffKey, off ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        static float[] lastPitch;

        /// <summary>
        /// The same sound, never quite the same twice: the pitch wanders by up to
        /// <paramref name="spread"/> either way and is never the one played last.
        /// </summary>
        public static void PlayVaried(Id id, float spread)
        {
            int count = System.Enum.GetValues(typeof(Id)).Length;
            if (lastPitch == null || lastPitch.Length != count) lastPitch = new float[count];
            float pitch = 1f + Random.Range(-spread, spread);
            if (Mathf.Abs(pitch - lastPitch[(int)id]) < spread * 0.25f) pitch += pitch > 1f ? -spread * 0.5f : spread * 0.5f;
            lastPitch[(int)id] = pitch;
            Play(id, pitch);
        }

        public static void Play(Id id, float pitch = 1f)
        {
            if (!Application.isPlaying || !Enabled) return;
            Ensure();

            int i = (int)id;
            if (Time.unscaledTime - lastPlayed[i] < MinGap[i]) return;
            lastPlayed[i] = Time.unscaledTime;

            AudioSource voice = voices[nextVoice];
            nextVoice = (nextVoice + 1) % Voices;
            voice.clip = clips[i];
            voice.pitch = pitch;
            voice.volume = Gain[i] * Master;
            voice.Play();
        }

        static void Ensure()
        {
            if (voices != null && voices[0] != null) return;

            var go = new GameObject("Sfx");
            Object.DontDestroyOnLoad(go);
            voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                voices[i] = go.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
                voices[i].spatialBlend = 0f;
            }

            int count = System.Enum.GetValues(typeof(Id)).Length;
            lastPlayed = new float[count];
            for (int i = 0; i < count; i++) lastPlayed[i] = -10f;
            clips = new AudioClip[count];
            for (int i = 0; i < count; i++) clips[i] = Build((Id)i);
        }

        // ---------- The sounds ----------

        static AudioClip Build(Id id)
        {
            float[] b;
            switch (id)
            {
                case Id.Collect: // a quick rising blip
                    b = Buffer(0.08f);
                    Tone(b, 0f, 0.07f, 900f, 1500f, 0.6f, Sine);
                    break;
                case Id.Bank: // three coins going up
                    b = Buffer(0.34f);
                    Tone(b, 0f, 0.16f, 660f, 660f, 0.5f, Triangle);
                    Tone(b, 0.07f, 0.16f, 880f, 880f, 0.5f, Triangle);
                    Tone(b, 0.14f, 0.2f, 1320f, 1320f, 0.5f, Triangle);
                    break;
                case Id.Buy: // two notes, the second higher
                    b = Buffer(0.28f);
                    Tone(b, 0f, 0.1f, 520f, 520f, 0.5f, Triangle);
                    Tone(b, 0.08f, 0.2f, 780f, 780f, 0.55f, Triangle);
                    break;
                case Id.Evolve: // a sweep up into a chord
                    b = Buffer(1.2f);
                    Tone(b, 0f, 0.5f, 220f, 880f, 0.45f, Sine);
                    Noise(b, 0f, 0.45f, 0.12f, 0.2f, 11);
                    Tone(b, 0.45f, 0.75f, 523.25f, 523.25f, 0.3f, Triangle);
                    Tone(b, 0.45f, 0.75f, 659.25f, 659.25f, 0.3f, Triangle);
                    Tone(b, 0.45f, 0.75f, 783.99f, 783.99f, 0.3f, Triangle);
                    Tone(b, 0.5f, 0.7f, 1046.5f, 1046.5f, 0.25f, Sine);
                    break;
                case Id.Hit: // a short zap
                    b = Buffer(0.07f);
                    Tone(b, 0f, 0.06f, 700f, 240f, 0.45f, Square);
                    Noise(b, 0f, 0.04f, 0.3f, 0.5f, 3);
                    break;
                case Id.Destroy: // a crunch that drops away
                    b = Buffer(0.32f);
                    Noise(b, 0f, 0.3f, 0.7f, 0.25f, 5);
                    Tone(b, 0f, 0.28f, 240f, 50f, 0.6f, Sine);
                    break;
                case Id.Supply: // a bright four-note fanfare
                    b = Buffer(0.56f);
                    Tone(b, 0f, 0.2f, 783.99f, 783.99f, 0.45f, Triangle);
                    Tone(b, 0.08f, 0.2f, 987.77f, 987.77f, 0.45f, Triangle);
                    Tone(b, 0.16f, 0.2f, 1174.66f, 1174.66f, 0.45f, Triangle);
                    Tone(b, 0.24f, 0.3f, 1567.98f, 1567.98f, 0.5f, Triangle);
                    break;
                case Id.Tap: // a soft click
                    b = Buffer(0.03f);
                    Tone(b, 0f, 0.025f, 1200f, 900f, 0.5f, Sine);
                    break;
                case Id.Hurt: // a low buzz
                    b = Buffer(0.14f);
                    Tone(b, 0f, 0.13f, 300f, 150f, 0.4f, Square);
                    break;
                case Id.Shot: // a dry crack with a thump under it; played low for the cannon
                    b = Buffer(0.09f);
                    Noise(b, 0f, 0.07f, 0.7f, 0.8f, 13);
                    Tone(b, 0f, 0.06f, 260f, 90f, 0.5f, Sine);
                    break;
                case Id.Flicker: // a lamp that catches, buzzes and stops
                    b = Buffer(0.12f);
                    Noise(b, 0f, 0.07f, 0.8f, 0.9f, 21);
                    Tone(b, 0f, 0.11f, 120f, 90f, 0.6f, Square);
                    break;
                case Id.ScreenOn: // a big screen waking up: hiss, then a low hum that swells away
                    b = Buffer(1.5f);
                    Noise(b, 0f, 0.3f, 0.5f, 0.8f, 22);
                    Tone(b, 0f, 1.4f, 60f, 45f, 0.7f, Triangle);
                    Tone(b, 0f, 1.4f, 121f, 90f, 0.35f, Sine);
                    break;
                case Id.RobotTalk: // one letter of the robot's voice
                    b = Buffer(0.06f);
                    Tone(b, 0f, 0.055f, 620f, 650f, 0.5f, Triangle);
                    break;
                case Id.BossTalk: // one letter of OVERSEER's voice
                    b = Buffer(0.08f);
                    Tone(b, 0f, 0.075f, 155f, 145f, 0.6f, Square);
                    Tone(b, 0f, 0.075f, 310f, 290f, 0.3f, Sine);
                    break;
                case Id.Gulp: // up into the mouth, and down
                    b = Buffer(0.5f);
                    Tone(b, 0f, 0.24f, 250f, 900f, 0.4f, Sine);
                    Noise(b, 0.22f, 0.12f, 0.5f, 0.4f, 23);
                    Tone(b, 0.25f, 0.22f, 300f, 90f, 0.6f, Sine);
                    break;
                case Id.Step: // a small metal foot
                    b = Buffer(0.05f);
                    Noise(b, 0f, 0.04f, 0.6f, 0.7f, 24);
                    break;
                case Id.Lunge: // a motor winding up
                    b = Buffer(0.5f);
                    Tone(b, 0f, 0.48f, 110f, 640f, 0.5f, Triangle);
                    break;
                case Id.Crunch: // the bite, heard in the dark
                    b = Buffer(1f);
                    Noise(b, 0f, 0.5f, 0.9f, 0.5f, 25);
                    Tone(b, 0f, 0.6f, 95f, 35f, 0.9f, Sine);
                    Tone(b, 0.01f, 0.9f, 211f, 205f, 0.2f, Triangle);
                    Tone(b, 0.03f, 0.9f, 337f, 327f, 0.2f, Triangle);
                    Tone(b, 0.02f, 0.8f, 811f, 787f, 0.15f, Triangle);
                    break;
                case Id.Whoosh: // the camera takes off
                    b = Buffer(1.15f);
                    for (int i = 0; i < 8; i++) Noise(b, i * 0.12f, 0.3f, 0.08f + 0.09f * i, 0.12f + 0.04f * i, 30 + i);
                    break;
                case Id.Boom: // the title lands, a door slams
                    b = Buffer(1.3f);
                    Tone(b, 0f, 1.2f, 70f, 38f, 1f, Sine);
                    Tone(b, 0f, 0.9f, 140f, 76f, 0.4f, Triangle);
                    Noise(b, 0f, 0.35f, 0.6f, 0.5f, 26);
                    break;
                case Id.Click: // an eye lights up
                    b = Buffer(0.08f);
                    Tone(b, 0f, 0.07f, 460f, 430f, 0.5f, Triangle);
                    break;
                case Id.Spark: // a bit of metal landing
                    b = Buffer(0.12f);
                    Tone(b, 0f, 0.11f, 2300f, 2100f, 0.4f, Sine);
                    break;
                default: // Down: a long fall
                    b = Buffer(0.8f);
                    Tone(b, 0f, 0.75f, 440f, 60f, 0.55f, Triangle);
                    Noise(b, 0f, 0.35f, 0.35f, 0.2f, 7);
                    break;
            }

            Normalise(b);
            AudioClip clip = AudioClip.Create("Sfx_" + id, b.Length, 1, Rate, false);
            clip.SetData(b, 0);
            return clip;
        }

        /// <summary>The quiet hum of an empty building at night, made to loop. For the story scenes.</summary>
        public static AudioClip Hum()
        {
            if (hum != null) return hum;
            const int seconds = 4; // whole periods of every note below, so the loop has no seam
            var b = new float[Rate * seconds];
            var random = new System.Random(41);
            float smooth = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float x = i * 2f * Mathf.PI / Rate;
                smooth += ((float)random.NextDouble() * 2f - 1f - smooth) * 0.02f;
                float edge = Mathf.Min(1f, Mathf.Min(i, b.Length - i) / (0.05f * Rate)); // only the hiss needs fading at the seam
                b[i] = Mathf.Sin(x * 50f) * 0.5f + Mathf.Sin(x * 100.25f) * 0.25f + Mathf.Sin(x * 149f) * 0.15f + smooth * 1.6f * edge;
            }
            Normalise(b);
            hum = AudioClip.Create("Sfx_Hum", b.Length, 1, Rate, false);
            hum.SetData(b, 0);
            return hum;
        }

        static AudioClip hum;

        static float[] Buffer(float seconds) => new float[Mathf.CeilToInt(seconds * Rate)];

        /// <summary>Adds a note that glides from one pitch to another, with a quick attack and a fading tail.</summary>
        static void Tone(float[] b, float start, float length, float fromHz, float toHz, float level, int wave)
        {
            int first = Mathf.RoundToInt(start * Rate);
            int n = Mathf.RoundToInt(length * Rate);
            float phase = 0f;
            for (int i = 0; i < n && first + i < b.Length; i++)
            {
                float k = (float)i / n;
                phase += Mathf.Lerp(fromHz, toHz, k) / Rate;
                phase -= Mathf.Floor(phase);

                float s;
                if (wave == Sine) s = Mathf.Sin(phase * 2f * Mathf.PI);
                else if (wave == Triangle) s = 4f * Mathf.Abs(phase - 0.5f) - 1f;
                else s = phase < 0.5f ? 0.6f : -0.6f;

                float attack = Mathf.Clamp01(i / (0.004f * Rate));
                float tail = Mathf.Exp(-4.5f * k) * (1f - k);
                b[first + i] += s * level * attack * tail;
            }
        }

        /// <summary>Adds a burst of hiss. A smaller <paramref name="brightness"/> makes it duller.</summary>
        static void Noise(float[] b, float start, float length, float level, float brightness, int seed)
        {
            var random = new System.Random(seed);
            int first = Mathf.RoundToInt(start * Rate);
            int n = Mathf.RoundToInt(length * Rate);
            float smooth = 0f;
            for (int i = 0; i < n && first + i < b.Length; i++)
            {
                float k = (float)i / n;
                float white = (float)random.NextDouble() * 2f - 1f;
                smooth += (white - smooth) * brightness;
                b[first + i] += smooth * level * Mathf.Exp(-5f * k) * (1f - k) * 2f;
            }
        }

        static void Normalise(float[] b)
        {
            float peak = 0f;
            for (int i = 0; i < b.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(b[i]));
            if (peak <= 0f) return;
            float scale = 0.9f / peak;
            for (int i = 0; i < b.Length; i++) b[i] *= scale;
        }
    }
}
