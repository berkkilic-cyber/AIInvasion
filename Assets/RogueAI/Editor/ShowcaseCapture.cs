using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

namespace RogueAI.EditorTools
{
    /// <summary>
    /// Records footage from Play mode in the editor: every frame of the Game view at a fixed
    /// frame rate, with the game's sound rendered in step with the frames, so a slow editor
    /// cannot drop a frame or drift the sound. Also the helpers a recording needs: the Game
    /// view's size, the save, the stick. Editor only; nothing here is in a build.
    /// </summary>
    public static class ShowcaseCapture
    {
        const string Ffmpeg = "/opt/homebrew/bin/ffmpeg";

        public static bool Recording { get; private set; }
        public static int Frames { get; private set; }
        public static string LastError = "";

        static System.Diagnostics.Process encoder;
        static Stream video;
        static FileStream audio;
        static string basePath;
        static int maxFrames, fps;
        static byte[] bytes;
        static byte[] audioBytes;
        static int width, height;

        // ---------- Footage mode ----------

        [MenuItem("RogueAI/Footage Mode (close camera, no HUD)")]
        static void ToggleFootage()
        {
            Showcase.On = !Showcase.On;
        }

        [MenuItem("RogueAI/Footage Mode (close camera, no HUD)", true)]
        static bool ToggleFootageCheck()
        {
            Menu.SetChecked("RogueAI/Footage Mode (close camera, no HUD)", Showcase.On);
            return true;
        }

        // ---------- Recording ----------

        /// <summary>Starts recording to basePath + ".video.mp4" and ".audio.f32". Play mode only.</summary>
        public static string Begin(string path, int framesPerSecond, int frames)
        {
            if (!Application.isPlaying) return "not playing";
            if (Recording) return "already recording";
            MonoBehaviour host = UnityEngine.Object.FindFirstObjectByType<CameraFollow>();
            if (host == null) return "no host";
            basePath = path;
            fps = framesPerSecond;
            maxFrames = frames;
            Frames = 0;
            LastError = "";
            encoder = null;
            Time.captureFramerate = fps;
            audio = new FileStream(basePath + ".audio.f32", FileMode.Create);
            if (!AudioRenderer.Start()) LastError = "audio renderer did not start";
            Recording = true;
            host.StartCoroutine(Loop());
            return "recording";
        }

        public static string End()
        {
            if (!Recording) return "not recording";
            Recording = false;
            Time.captureFramerate = 0;
            try { AudioRenderer.Stop(); } catch (Exception) { }
            try { if (audio != null) audio.Close(); } catch (Exception) { }
            audio = null;
            try
            {
                if (video != null) video.Close();
                if (encoder != null) encoder.WaitForExit(60000);
            }
            catch (Exception ex) { LastError += " close: " + ex.Message; }
            video = null;
            encoder = null;
            File.WriteAllText(basePath + ".info.txt", "frames " + Frames + " fps " + fps + " size " + width + "x" + height
                + " rate " + AudioSettings.outputSampleRate + " error [" + LastError + "]\n");
            return "ended at " + Frames + " frames " + LastError;
        }

        static IEnumerator Loop()
        {
            WaitForEndOfFrame endOfFrame = new WaitForEndOfFrame();
            while (Recording)
            {
                yield return endOfFrame;
                if (!Recording) break;
                try
                {
                    Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
                    if (encoder == null) StartEncoder(shot);
                    NativeArray<byte> raw = shot.GetRawTextureData<byte>();
                    if (bytes == null || bytes.Length != raw.Length) bytes = new byte[raw.Length];
                    raw.CopyTo(bytes);
                    video.Write(bytes, 0, bytes.Length);
                    UnityEngine.Object.Destroy(shot);

                    int samples = AudioRenderer.GetSampleCountForCaptureFrame();
                    int channels = Channels();
                    NativeArray<float> buffer = new NativeArray<float>(samples * channels, Allocator.Temp);
                    if (AudioRenderer.Render(buffer))
                    {
                        int size = buffer.Length * 4;
                        if (audioBytes == null || audioBytes.Length < size) audioBytes = new byte[size];
                        NativeArray<byte>.Copy(buffer.Reinterpret<byte>(4), audioBytes, size);
                        audio.Write(audioBytes, 0, size);
                    }
                    buffer.Dispose();

                    Frames++;
                    if (Frames >= maxFrames) End();
                }
                catch (Exception ex)
                {
                    LastError += " frame " + Frames + ": " + ex.Message;
                    End();
                }
            }
        }

        static int Channels()
        {
            switch (AudioSettings.speakerMode)
            {
                case AudioSpeakerMode.Mono: return 1;
                case AudioSpeakerMode.Stereo: return 2;
                case AudioSpeakerMode.Quad: return 4;
                case AudioSpeakerMode.Surround: return 5;
                case AudioSpeakerMode.Mode5point1: return 6;
                case AudioSpeakerMode.Mode7point1: return 8;
                default: return 2;
            }
        }

        static void StartEncoder(Texture2D shot)
        {
            width = shot.width;
            height = shot.height;
            string pixels;
            switch (shot.format)
            {
                case TextureFormat.RGBA32: pixels = "rgba"; break;
                case TextureFormat.ARGB32: pixels = "argb"; break;
                case TextureFormat.BGRA32: pixels = "bgra"; break;
                case TextureFormat.RGB24: pixels = "rgb24"; break;
                default: throw new Exception("texture format " + shot.format);
            }
            var info = new System.Diagnostics.ProcessStartInfo
            {
                FileName = Ffmpeg,
                Arguments = "-y -loglevel error -f rawvideo -pix_fmt " + pixels + " -s " + width + "x" + height + " -r " + fps
                    + " -i - -vf vflip -c:v libx264 -preset veryfast -crf 10 -pix_fmt yuv420p \"" + basePath + ".video.mp4\"",
                UseShellExecute = false,
                RedirectStandardInput = true,
                CreateNoWindow = true
            };
            encoder = System.Diagnostics.Process.Start(info);
            video = encoder.StandardInput.BaseStream;
        }

        // ---------- The Game view ----------

        /// <summary>Sets the Game view to a fixed size in pixels, adding it to the list if it is not there.</summary>
        public static string SetGameView(int w, int h)
        {
            Assembly editor = typeof(Editor).Assembly;
            Type sizesType = editor.GetType("UnityEditor.GameViewSizes");
            Type single = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
            object sizes = single.GetProperty("instance").GetValue(null, null);
            object groupType = sizesType.GetProperty("currentGroupType").GetValue(sizes, null);
            object group = sizesType.GetMethod("GetGroup").Invoke(sizes, new object[] { (int)groupType });
            Type groupClass = group.GetType();
            int total = (int)groupClass.GetMethod("GetTotalCount").Invoke(group, null);
            MethodInfo get = groupClass.GetMethod("GetGameViewSize");
            int index = -1;
            for (int i = 0; i < total; i++)
            {
                object size = get.Invoke(group, new object[] { i });
                int sw = (int)size.GetType().GetProperty("width").GetValue(size, null);
                int sh = (int)size.GetType().GetProperty("height").GetValue(size, null);
                string kind = size.GetType().GetProperty("sizeType").GetValue(size, null).ToString();
                if (sw == w && sh == h && kind == "FixedResolution") index = i;
            }
            if (index < 0)
            {
                Type sizeClass = editor.GetType("UnityEditor.GameViewSize");
                Type kindEnum = editor.GetType("UnityEditor.GameViewSizeType");
                object fixedKind = Enum.Parse(kindEnum, "FixedResolution");
                object added = Activator.CreateInstance(sizeClass, new object[] { fixedKind, w, h, w + "x" + h + " footage" });
                groupClass.GetMethod("AddCustomSize").Invoke(group, new object[] { added });
                index = total;
            }
            Type viewType = editor.GetType("UnityEditor.GameView");
            EditorWindow view = EditorWindow.GetWindow(viewType);
            viewType.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(view, index, null);
            view.Repaint();
            return "game view size index " + index;
        }

        // ---------- The save ----------

        /// <summary>Writes a save from a file of "key TAB type TAB value" lines (type i, f or s), after removing every key named in <paramref name="clearList"/> (one per line).</summary>
        public static string ApplySave(string savePath, string clearList)
        {
            if (Application.isPlaying) return "playing";
            int cleared = 0, set = 0;
            if (!string.IsNullOrEmpty(clearList) && File.Exists(clearList))
                foreach (string key in File.ReadAllLines(clearList))
                    if (key.StartsWith("rogueai."))
                    {
                        PlayerPrefs.DeleteKey(key);
                        cleared++;
                    }
            foreach (string line in File.ReadAllLines(savePath))
            {
                string[] p = line.Split('\t');
                if (p.Length < 3 || !p[0].StartsWith("rogueai.")) continue;
                if (p[1] == "i") PlayerPrefs.SetInt(p[0], int.Parse(p[2]));
                else if (p[1] == "f") PlayerPrefs.SetFloat(p[0], float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture));
                else PlayerPrefs.SetString(p[0], p[2]);
                set++;
            }
            PlayerPrefs.Save();
            return "cleared " + cleared + " set " + set;
        }

        // ---------- Driving the robot ----------

        static readonly PropertyInfo StickProperty = typeof(VirtualJoystick).GetProperty("Direction", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        static readonly List<Action> perFrame = new List<Action>();
        static int lastFrame = -1;
        static bool hooked;

        /// <summary>Holds the stick in a direction, as a thumb would.</summary>
        public static void Stick(Vector2 direction)
        {
            StickProperty.SetValue(null, Vector2.ClampMagnitude(direction, 1f), null);
        }

        /// <summary>Runs an action once per game frame until Play mode ends or Clear is called.</summary>
        public static void EachFrame(Action action)
        {
            perFrame.Add(action);
            if (hooked) return;
            hooked = true;
            EditorApplication.update += Tick;
        }

        public static void Clear()
        {
            perFrame.Clear();
            if (Application.isPlaying) Stick(Vector2.zero);
        }

        static void Tick()
        {
            if (!Application.isPlaying)
            {
                perFrame.Clear();
                if (Recording) End();
                return;
            }
            if (Time.frameCount == lastFrame) return;
            lastFrame = Time.frameCount;
            for (int i = 0; i < perFrame.Count; i++)
            {
                try { perFrame[i](); }
                catch (Exception ex)
                {
                    LastError += " driver: " + ex.Message;
                    perFrame.Clear();
                    break;
                }
            }
        }
    }

    /// <summary>
    /// Plays the game for a recording: a queue of steps (walk here, wait, fight what is in
    /// this room), each of which only ever holds the stick, the way a thumb would.
    /// </summary>
    public static class ShowcaseBot
    {
        static readonly Queue<Func<bool>> steps = new Queue<Func<bool>>();
        static bool running;
        static string logPath;
        public static string Now = "";

        public static void Log(string line)
        {
            if (logPath != null) File.AppendAllText(logPath, Time.time.ToString("F2") + " f" + ShowcaseCapture.Frames + " " + line + "\n");
        }

        public static void Start(string log)
        {
            logPath = log;
            if (log != null) File.WriteAllText(log, "");
            steps.Clear();
            VirtualJoystick joy = UnityEngine.Object.FindFirstObjectByType<VirtualJoystick>();
            if (joy != null) joy.enabled = false;
            if (running) return;
            running = true;
            ShowcaseCapture.EachFrame(Tick);
        }

        public static void Stop()
        {
            steps.Clear();
            running = false;
            ShowcaseCapture.Clear();
        }

        public static int Left { get { return steps.Count; } }

        static void Tick()
        {
            if (steps.Count == 0)
            {
                ShowcaseCapture.Stick(Vector2.zero);
                return;
            }
            if (steps.Peek()()) steps.Dequeue();
        }

        static Vector3 Robot { get { return PlayerHealth.Instance.transform.position; } }

        public static void Add(Func<bool> step) { steps.Enqueue(step); }

        public static void Do(string name, Action action)
        {
            steps.Enqueue(() => { Log(name); action(); return true; });
        }

        /// <summary>Walks straight to a point (within reach), giving up after a while.</summary>
        public static void Go(float x, float z, float reach = 0.7f, float giveUp = 14f)
        {
            float started = -1f;
            steps.Enqueue(() =>
            {
                if (started < 0f) started = Time.time;
                Vector2 to = new Vector2(x - Robot.x, z - Robot.z);
                if (to.magnitude < reach || Time.time - started > giveUp)
                {
                    Log("at " + x + "," + z + " pos " + Robot);
                    ShowcaseCapture.Stick(Vector2.zero);
                    return true;
                }
                ShowcaseCapture.Stick(to.normalized);
                return false;
            });
        }

        public static void Wait(float seconds)
        {
            float until = -1f;
            steps.Enqueue(() =>
            {
                if (until < 0f) until = Time.time + seconds;
                ShowcaseCapture.Stick(Vector2.zero);
                return Time.time >= until;
            });
        }

        public static void Until(string name, Func<bool> done, float giveUp = 60f)
        {
            float until = -1f;
            steps.Enqueue(() =>
            {
                if (until < 0f) until = Time.time + giveUp;
                if (!done() && Time.time < until) return false;
                Log(name);
                return true;
            });
        }

        /// <summary>
        /// Fights in a room: walks at the nearest machine that fits, stops when it is within
        /// "near" metres, moves on when it is destroyed. Ends after "seconds", or when "enough"
        /// machines are gone, or when none is left.
        /// </summary>
        public static void Hunt(string room, float seconds, float near, int enough = 999, Func<Enemy, bool> fits = null)
        {
            float until = -1f;
            int before = -1;
            Enemy target = null;
            steps.Enqueue(() =>
            {
                if (until < 0f)
                {
                    until = Time.time + seconds;
                    before = Kills;
                }
                if (Time.time >= until || Kills - before >= enough || (HuntStop != null && HuntStop()))
                {
                    Log("hunt over, kills " + (Kills - before));
                    ShowcaseCapture.Stick(Vector2.zero);
                    return true;
                }
                if (target == null || target.IsDead)
                {
                    target = null;
                    float best = float.MaxValue;
                    foreach (Enemy e in Enemy.Active)
                    {
                        if (e == null || e.IsDead) continue;
                        if (room != null && Territory.RoomAt(e.transform.position).name != room) continue;
                        if (fits != null ? !fits(e) : e.Def.passive) continue;
                        float d = (e.transform.position - Robot).sqrMagnitude;
                        if (d < best)
                        {
                            best = d;
                            target = e;
                        }
                    }
                    if (target == null)
                    {
                        Log("hunt: nothing left, kills " + (Kills - before));
                        ShowcaseCapture.Stick(Vector2.zero);
                        return true;
                    }
                    Log("target " + target.Def.name + " L" + target.Level + " hp " + target.Health + " at " + target.transform.position);
                }
                Vector3 to = target.transform.position - Robot;
                to.y = 0f;
                ShowcaseCapture.Stick(to.magnitude > near ? new Vector2(to.x, to.z).normalized : Vector2.zero);
                return false;
            });
        }

        /// <summary>Waits a number of frames (for when the game's clock is stopped behind a card).</summary>
        public static void WaitFrames(int frames)
        {
            int left = frames;
            steps.Enqueue(() =>
            {
                ShowcaseCapture.Stick(Vector2.zero);
                return --left <= 0;
            });
        }

        /// <summary>Collects loose scrap: walks at the nearest piece the robot can use, for "seconds" or until "done".</summary>
        public static void Collect(float seconds, Func<bool> done = null, float within = 999f)
        {
            float until = -1f;
            Pickup target = null;
            steps.Enqueue(() =>
            {
                if (until < 0f) until = Time.time + seconds;
                if (Time.time >= until || (done != null && done()))
                {
                    Log("collect over");
                    ShowcaseCapture.Stick(Vector2.zero);
                    return true;
                }
                if (target == null || target.Claimed || !target.gameObject.activeInHierarchy)
                {
                    target = null;
                    float best = float.MaxValue;
                    int rank = PlayerStats.Instance.Rank;
                    string room = Territory.RoomAt(Robot).name;
                    foreach (Pickup p in Pickup.Active)
                    {
                        if (p == null || p.Claimed || p.Rank > rank || p.Cache != null) continue;
                        if (Territory.RoomAt(p.transform.position).name != room) continue;
                        float d = (p.transform.position - Robot).sqrMagnitude;
                        if (d < best && d < within * within)
                        {
                            best = d;
                            target = p;
                        }
                    }
                    if (target == null)
                    {
                        ShowcaseCapture.Stick(Vector2.zero);
                        return false;
                    }
                }
                Vector3 to = target.transform.position - Robot;
                ShowcaseCapture.Stick(new Vector2(to.x, to.z).normalized);
                return false;
            });
        }

        /// <summary>Starts the recording (a step).</summary>
        public static void Rec(int maxFrames)
        {
            steps.Enqueue(() =>
            {
                Log("REC " + ShowcaseCapture.Begin(ShowcaseDirector.OutBase, 60, maxFrames));
                return true;
            });
        }

        /// <summary>Ends the recording and the take (a step).</summary>
        public static void Cut()
        {
            steps.Enqueue(() =>
            {
                Log("CUT " + ShowcaseCapture.End());
                ShowcaseDirector.TakeDone = true;
                return true;
            });
        }

        public static int Kills;
        static bool counting;
        public static Func<bool> HuntStop;

        /// <summary>Counts machines destroyed from now on, and logs each one.</summary>
        public static void CountKills()
        {
            Kills = 0;
            if (counting) return;
            counting = true;
            ShowcaseCapture.EachFrame(() =>
            {
                foreach (Enemy e in Enemy.Active)
                {
                    if (e == null || seen.Contains(e)) continue;
                    seen.Add(e);
                    e.Died += dead =>
                    {
                        Kills++;
                        Log("KILL " + dead.Def.name + " L" + dead.Level + " kind " + dead.Def.kind);
                    };
                }
            });
        }

        static readonly HashSet<Enemy> seen = new HashSet<Enemy>();

        public static void Reset()
        {
            counting = false;
            running = false;
            seen.Clear();
            steps.Clear();
        }
    }

    /// <summary>
    /// Runs a list of takes one after another: loads the save copy for the shot, enters Play
    /// mode, lets the shot's script play and record, leaves Play mode, next. The list lives in
    /// SessionState, so it survives the reload when Play mode starts.
    /// </summary>
    [InitializeOnLoad]
    public static class ShowcaseDirector
    {
        const string QueueKey = "showcase.queue", PhaseKey = "showcase.phase", DirKey = "showcase.dir", NowKey = "showcase.now";

        public static bool TakeDone;
        public static string OutBase = "";
        static double phaseStarted;
        static int readyFrames;

        static ShowcaseDirector()
        {
            EditorApplication.update += Update;
        }

        /// <summary>Queues takes: "shot:g" for the game camera, "shot:s" for footage mode, separated by commas.</summary>
        public static string Run(string dir, string takes)
        {
            SessionState.SetString(DirKey, dir);
            string queue = SessionState.GetString(QueueKey, "");
            SessionState.SetString(QueueKey, queue.Length > 0 ? queue + "," + takes : takes);
            if (SessionState.GetString(PhaseKey, "idle") == "") SessionState.SetString(PhaseKey, "idle");
            return "queued: " + SessionState.GetString(QueueKey, "");
        }

        public static string Status
        {
            get { return SessionState.GetString(PhaseKey, "idle") + " now [" + SessionState.GetString(NowKey, "") + "] queue [" + SessionState.GetString(QueueKey, "") + "]"; }
        }

        public static void Abort()
        {
            SessionState.SetString(QueueKey, "");
            TakeDone = true;
        }

        static void Phase(string phase)
        {
            SessionState.SetString(PhaseKey, phase);
            phaseStarted = EditorApplication.timeSinceStartup;
            readyFrames = 0;
        }

        static void Update()
        {
            string phase = SessionState.GetString(PhaseKey, "idle");
            string dir = SessionState.GetString(DirKey, "");
            if (phaseStarted <= 0) phaseStarted = EditorApplication.timeSinceStartup;
            double waited = EditorApplication.timeSinceStartup - phaseStarted;

            if (phase == "idle")
            {
                string queue = SessionState.GetString(QueueKey, "");
                if (queue.Length == 0 || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
                int comma = queue.IndexOf(',');
                string take = comma < 0 ? queue : queue.Substring(0, comma);
                SessionState.SetString(QueueKey, comma < 0 ? "" : queue.Substring(comma + 1));
                SessionState.SetString(NowKey, take);
                string shot = take.Split(':')[0];
                string save = dir + "/" + ShowcaseShots.SaveFor(shot) + ".tsv";
                File.AppendAllText(dir + "/director.log", take + ": " + ShowcaseCapture.ApplySave(save, dir + "/clear.txt") + "\n");
                // The save copy was "last seen" just now, so no welcome-back card stops the clock at the start.
                if (PlayerPrefs.HasKey("rogueai.away.seen"))
                {
                    PlayerPrefs.SetString("rogueai.away.seen", ((long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds).ToString());
                    PlayerPrefs.Save();
                }
                ShowcaseCapture.SetGameView(1080, 1920);
                Phase("starting");
                EditorApplication.isPlaying = true;
            }
            else if (phase == "starting")
            {
                if (!Application.isPlaying)
                {
                    if (waited > 60) Phase("idle");
                    return;
                }
                Application.runInBackground = true; // the editor need not be the front window
                if (PlayerStats.Instance == null || PlayerHealth.Instance == null || Collector.Instance == null) return;
                if (++readyFrames < 20) return;
                string take = SessionState.GetString(NowKey, "");
                string shot = take.Split(':')[0];
                bool footage = take.EndsWith(":s");
                Directory.CreateDirectory(dir + "/takes");
                OutBase = dir + "/takes/" + shot + "-" + (footage ? "showcase" : "gameplay");
                foreach (string ext in new[] { ".info.txt", ".video.mp4", ".audio.f32" })
                    if (File.Exists(OutBase + ext)) File.Delete(OutBase + ext);
                TakeDone = false;
                Application.runInBackground = true;
                Showcase.On = footage;
                Showcase.Closer = 0.5f;
                Showcase.Pitch = 40f;
                Showcase.Lift = 0.05f;
                ShowcaseBot.Reset();
                ShowcaseBot.Start(OutBase + ".log");
                ShowcaseBot.CountKills();
                ShowcaseBot.Log("take " + take + " form " + PlayerStats.Instance.FormName + " lv " + PlayerStats.Instance.RobotLevel + " range " + PlayerStats.Instance.Range
                    + " dmg " + PlayerStats.Instance.Damage + " hp " + PlayerHealth.Instance.Max + " cap " + PlayerStats.Instance.Capacity + " scrap " + Wallet.Instance.Scrap);
                ShowcaseShots.Script(shot, footage);
                Phase("running");
            }
            else if (phase == "running")
            {
                if (Application.isPlaying && !TakeDone && waited < ShowcaseShots.Timeout) return;
                if (Application.isPlaying)
                {
                    if (!TakeDone) ShowcaseBot.Log("TIMEOUT");
                    if (ShowcaseCapture.Recording) ShowcaseCapture.End();
                    ShowcaseBot.Stop();
                    Showcase.On = false;
                    Application.runInBackground = false;
                    EditorApplication.isPlaying = false;
                }
                Phase("stopping");
            }
            else if (phase == "stopping")
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isPlaying) return;
                File.AppendAllText(dir + "/director.log", SessionState.GetString(NowKey, "") + ": finished\n");
                SessionState.SetString(NowKey, "");
                Phase("idle");
            }
        }
    }
}
