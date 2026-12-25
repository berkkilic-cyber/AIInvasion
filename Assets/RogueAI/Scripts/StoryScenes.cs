using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// The story scenes (1.3): short films inside the game. This plays them: it stops the game, hides
    /// the HUD, builds the set (StoryStage), runs the film (StoryFilm) on the real clock, shows its lines
    /// and makes its sounds, and puts everything back. Each scene plays once per save and a tap skips it.
    /// The game's own camera never moves for the story: only the scenes do that.
    /// </summary>
    [DefaultExecutionOrder(50)] // after the game's scripts, so nothing it froze runs behind it in the same frame
    public class StoryScenes : MonoBehaviour
    {
        class PrefsStore : IStoryStore
        {
            public int GetInt(string key, int otherwise) => PlayerPrefs.GetInt(key, otherwise);
            public void SetInt(string key, int value) => PlayerPrefs.SetInt(key, value);
            public void Save() => PlayerPrefs.Save();
        }

        struct Report
        {
            public string scene;
            public bool skipped;
            public int seconds;
        }

        const float ComeBack = 0.35f; // the game fades in from black after a scene

        static StoryScenes instance;
        static StorySceneBook book;
        static readonly List<Report> unsent = new List<Report>();

        static StorySceneBook Book => book ?? (book = new StorySceneBook(new PrefsStore()));
        static Balance.StoryScenesConfig Config => Balance.Data.story.scenes;

        StoryStage stage;
        StoryFilm film;
        StoryOverlay overlay;
        string playing;
        bool replay, held, armed;
        float time, speed, startedAt, fadeFrom = -1f, notBefore, nextSend;
        int nextCue, line = -1, spoken;
        float nextLetter;
        System.Action done;
        CameraFollow follow;
        AudioSource hum;

        /// <summary>A scene is on: no HUD, no steering.</summary>
        public static bool Playing => instance != null && instance.film != null;

        /// <summary>What the music is turned down to, 1 when no scene is on.</summary>
        public static float MusicLevel
        {
            get
            {
                if (!Playing) return 1f;
                float level = instance.film.Music(instance.time);
                return level < 0f ? Config.musicLevel : level;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void LookAtSave()
        {
            book = null;
            unsent.Clear();
            bool played = PlayerPrefs.HasKey("rogueai.scrap") || PlayerPrefs.HasKey("rogueai.form") || PlayerPrefs.HasKey("rogueai.playseconds");
            Book.Look(played, Memory.Earned);
        }

        void Awake()
        {
            instance = this;
            overlay = new StoryOverlay();
            Book.Forget();
        }

        void OnDestroy()
        {
            if (film != null) Close();
            if (instance == this) instance = null;
        }

        // ---------- Asking for a scene ----------

        /// <summary>The scene this map opens with, or null: the wake-up on a new save, the delivery on the first visit to the factory.</summary>
        public static string AtArrival()
        {
            if (!Config.enabled) return null;
            string id = Sectors.InLab ? StorySceneBook.Opening : StorySceneBook.Delivery;
            if (Book.Seen(id)) return null;
            if (!Sectors.InLab && Sectors.FormOf(Sectors.Factory) > 0) return null; // already settled in
            return id;
        }

        public static void Evolved(int sector, int form) => Ask(StorySceneBook.Evolve(sector, form), 0f);

        /// <summary>A boss has noticed the robot. Only the first meeting is a scene, and only for a boss with a line written for it.</summary>
        public static void BossMet(string bossName)
        {
            string id = Balance.Id(bossName);
            if (Strings.Has("scene.boss." + id) && Balance.BossDefeats(bossName) == 0) Ask(StorySceneBook.Boss(id), 0f);
        }

        public static void FirstCore() => Ask(StorySceneBook.Copies, Config.afterSeconds);
        public static void GuardianBeaten() => Ask(StorySceneBook.Six, Config.afterSeconds);
        public static void ArmyFound() => Ask(StorySceneBook.Army, 0f);

        static void Ask(string id, float after)
        {
            if (instance == null || !Config.enabled || !Book.Ask(id)) return;
            instance.notBefore = Mathf.Max(instance.notBefore, Time.unscaledTime + after);
        }

        /// <summary>
        /// Starts a scene now and calls <paramref name="whenDone"/> after it, however it ends. With scenes switched
        /// off, or the scene already seen, that call comes at once.
        /// </summary>
        public static void Play(string id, System.Action whenDone = null)
        {
            if (instance == null || !Config.enabled || Playing || Book.Seen(id) || !instance.Open(id, false, whenDone)) whenDone?.Invoke();
        }

        /// <summary>For testing: plays a scene whatever the save says, and leaves the save alone.</summary>
        public static bool Replay(string id)
        {
            return instance != null && !Playing && instance.Open(id, true, null);
        }

        /// <summary>For filming in the editor: seconds a scene moves on per frame, however long the frame took. 0 is the real clock.</summary>
        public static float FixedStep;

        /// <summary>Keeps a scene on its first frame (the loading screen is still over it).</summary>
        public static void Hold()
        {
            if (Playing) instance.time = 0f;
        }

        /// <summary>Erase Progress (a testing tool): every scene can play again.</summary>
        public static void ResetProgress()
        {
            foreach (string id in new[] { StorySceneBook.Opening, StorySceneBook.Copies, StorySceneBook.Six, StorySceneBook.Exit, StorySceneBook.Delivery, StorySceneBook.Army })
                PlayerPrefs.DeleteKey(StorySceneBook.Prefix + id);
            for (int sector = Sectors.Lab; sector <= Sectors.Factory; sector++)
                for (int form = 1; form <= 4; form++) PlayerPrefs.DeleteKey(StorySceneBook.Prefix + StorySceneBook.Evolve(sector, form));
            foreach (EnemyDef def in Balance.Data.enemies)
                if (def != null && def.IsBoss) PlayerPrefs.DeleteKey(StorySceneBook.Prefix + StorySceneBook.Boss(Balance.Id(def.name)));
            PlayerPrefs.SetInt(StorySceneBook.FreshKey, 1);
            Book.Forget();
        }

        // ---------- Playing it ----------

        bool Open(string id, bool again, System.Action whenDone)
        {
            Camera cam = Camera.main;
            float wanted;
            StoryFilm next = StoryFilms.Make(id, out wanted);
            if (cam == null || next == null) return false;

            stage = new StoryStage(cam);
            next.Start(stage);
            film = next;
            playing = id;
            replay = again;
            done = whenDone;
            time = 0f;
            speed = StorySceneBook.Speed(film.Written, wanted);
            startedAt = Time.unscaledTime;
            nextCue = 0;
            line = -1;
            armed = false;
            held = true;

            Time.timeScale = 0f;
            follow = cam.GetComponent<CameraFollow>();
            if (follow != null) follow.enabled = false;
            film.Play(0f);
            stage.FaceGlows();
            return true;
        }

        void Update()
        {
            SendUnsent();
            if (film == null)
            {
                if (Book.Waiting == 0 || Time.unscaledTime < notBefore || !Privacy.Done || Sectors.Travelling) return;
                bool modal = Ads.Instance != null && Ads.Instance.Modal;
                if (modal) return;
                string id = Book.Next(Hud.PanelOpen || Story.Opening);
                if (id != null) Play(id);
                return;
            }

            Time.timeScale = 0f; // a card that closes behind the scene must not start the game again
            time += (FixedStep > 0f ? FixedStep : Mathf.Min(Time.unscaledDeltaTime, 0.1f)) * speed;
            if (time >= film.Written || Skipped())
            {
                Finish(time < film.Written);
                return;
            }
            film.Play(time);
            stage.FaceGlows();
            while (nextCue < film.Cues.Count && film.Cues[nextCue].at <= time)
            {
                Sfx.Play(film.Cues[nextCue].sound, film.Cues[nextCue].pitch);
                nextCue++;
            }
            Talk();
            Hum(film.Hum(time));
        }

        /// <summary>A new tap. The finger that was steering when the scene began has to be lifted first.</summary>
        bool Skipped()
        {
            bool down = InputBridge.PointerDown(out Vector2 _);
            bool pressed = down && !held;
            held = down;
            if (!armed)
            {
                armed = Time.unscaledTime - startedAt >= Config.skipAfterSeconds && !down;
                return false;
            }
            return pressed;
        }

        void Finish(bool skipped)
        {
            string id = playing;
            bool again = replay;
            System.Action then = done;
            int seconds = Mathf.RoundToInt(Time.unscaledTime - startedAt);
            // The wake-up ends on the game itself; the rest cut back to it through black.
            fadeFrom = id == StorySceneBook.Opening && !skipped ? -1f : Time.unscaledTime;
            Close();
            if (!again)
            {
                Book.MarkSeen(id);
                unsent.Add(new Report { scene = id, skipped = skipped, seconds = seconds });
            }
            then?.Invoke();
        }

        void Close()
        {
            film = null;
            done = null;
            stage.Remove();
            stage = null;
            if (follow != null) follow.enabled = true;
            Hum(0f);
            // Unless a card has come up meanwhile (the drones' pay after the app was away): it keeps the game stopped itself.
            Time.timeScale = Drones.CardUp ? 0f : 1f;
        }

        /// <summary>The speaker's voice: one blip for each letter as its line comes up.</summary>
        void Talk()
        {
            int now = -1;
            for (int i = 0; i < film.Lines.Count; i++)
                if (time >= film.Lines[i].from && time < film.Lines[i].to) now = i;
            if (now != line)
            {
                line = now;
                spoken = 0;
                nextLetter = time;
            }
            if (now < 0 || string.IsNullOrEmpty(film.Lines[now].who) || time < nextLetter) return;
            string text = film.Lines[now].text;
            if (spoken >= text.Length) return;
            char c = text[spoken++];
            bool mine = film.Lines[now].who == StoryFilm.Me;
            nextLetter = time + (mine ? 0.045f : 0.055f);
            if (char.IsLetterOrDigit(c)) Sfx.Play(mine ? Sfx.Id.RobotTalk : Sfx.Id.BossTalk, 1f + (c * 7 % 9 - 4) * 0.045f);
        }

        void Hum(float level)
        {
            if (level <= 0f || !Sfx.Enabled)
            {
                if (hum != null && hum.isPlaying) hum.Stop();
                return;
            }
            if (hum == null)
            {
                hum = gameObject.AddComponent<AudioSource>();
                hum.clip = Sfx.Hum();
                hum.loop = true;
                hum.playOnAwake = false;
                hum.spatialBlend = 0f;
            }
            hum.volume = level * 0.16f;
            if (!hum.isPlaying) hum.Play();
        }

        void SendUnsent()
        {
            if (unsent.Count == 0 || Time.unscaledTime < nextSend) return;
            nextSend = Time.unscaledTime + 5f;
            while (unsent.Count > 0)
            {
                // The wake-up plays before analytics is allowed to run, so a report waits until it is.
                if (!Telemetry.StoryScene(unsent[0].scene, unsent[0].skipped, unsent[0].seconds)) return;
                unsent.RemoveAt(0);
            }
        }

        // ---------- Over the picture ----------

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.depth = -50; // over the HUD, under the loading screen
            GUI.matrix = Matrix4x4.identity;
            overlay.Begin();
            if (film == null)
            {
                if (fadeFrom < 0f) return;
                float left = 1f - (Time.unscaledTime - fadeFrom) / ComeBack;
                if (left <= 0f) fadeFrom = -1f;
                else overlay.Fill(new Rect(0f, 0f, overlay.W, overlay.H), Color.black, left);
                return;
            }

            overlay.Fill(new Rect(0f, 0f, overlay.W, overlay.H), Color.black, Mathf.Clamp01(film.Black(time)));
            float bars = film.Bars(time);
            overlay.Bars(bars);
            film.Draw(overlay, time);
            foreach (StoryFilm.Line l in film.Lines)
                if (time > l.from && time < l.to) overlay.Spoken(l.who, l.text, Mathf.Clamp01(Mathf.Min((time - l.from) / 0.18f, (l.to - time) / 0.18f)));
            if (armed && bars > 0.9f)
                overlay.Text(Strings.Get("scene.skip"), overlay.W - 28f * overlay.U, overlay.H - Mathf.Min(Screen.safeArea.yMax, overlay.H * 0.955f), 24f * overlay.U, Color.white, 0.55f, TextAnchor.MiddleRight, 0f);
        }
    }
}
