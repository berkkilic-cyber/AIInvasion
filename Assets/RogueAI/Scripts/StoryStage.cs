using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// The set a story scene is filmed on (1.3): walls, props, robots, lights and letters, built
    /// in code far away from the map and removed when the scene ends. The game's own camera and
    /// sun are borrowed, and given back exactly as they were.
    ///
    /// The scenes were laid out in a film kit where the camera looks along -z, so every position
    /// here is written that way (z towards the viewer) and turned round in P() and Turn().
    /// </summary>
    public sealed class StoryStage
    {
        /// <summary>Far outside every map, so no room, robot or pickup is in the shot.</summary>
        static readonly Vector3 At = new Vector3(0f, 0f, -1000f);
        /// <summary>The kit's light units to the game's.</summary>
        const float LightUnit = 0.42f;

        public readonly Transform Root;
        public readonly Camera Cam;

        readonly List<Object> owned = new List<Object>();
        readonly Light sun;
        static Shader glowShader, eyeShader;
        static Font font;

        // What was borrowed.
        readonly Vector3 camPos;
        readonly Quaternion camRot, sunRot;
        readonly float camFov, camNear, sunIntensity, sunShadow, reflections;
        readonly Color camBack, sunColor, ambient;
        readonly UnityEngine.Rendering.AmbientMode ambientMode;

        public StoryStage(Camera cam)
        {
            Cam = cam;
            Root = new GameObject("Story stage").transform;
            Root.position = At;

            camPos = cam.transform.position;
            camRot = cam.transform.rotation;
            camFov = cam.fieldOfView;
            camNear = cam.nearClipPlane;
            camBack = cam.backgroundColor;
            cam.nearClipPlane = 0.05f;

            sun = RenderSettings.sun;
            if (sun == null)
                foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (l.type == LightType.Directional) { sun = l; break; }
            if (sun != null)
            {
                sunRot = sun.transform.rotation;
                sunIntensity = sun.intensity;
                sunColor = sun.color;
                sunShadow = sun.shadowStrength;
            }
            ambientMode = RenderSettings.ambientMode;
            ambient = RenderSettings.ambientLight;
            reflections = RenderSettings.reflectionIntensity;
            if (glowShader == null) glowShader = Resources.Load<Shader>("Shaders/StoryGlow");
            if (eyeShader == null) eyeShader = Resources.Load<Shader>("Shaders/StoryEye");
            if (font == null) font = Resources.Load<Font>("Fonts/LilitaOne-Regular");
        }

        /// <summary>Gives the game its camera and light back, and leaves the set standing (the last shot of a scene can be the game itself).</summary>
        public void ReturnLight()
        {
            RenderSettings.ambientMode = ambientMode;
            RenderSettings.ambientLight = ambient;
            RenderSettings.reflectionIntensity = reflections;
            if (sun != null)
            {
                sun.transform.rotation = sunRot;
                sun.intensity = sunIntensity;
                sun.color = sunColor;
                sun.shadowStrength = sunShadow;
            }
            if (Cam != null)
            {
                Cam.transform.SetPositionAndRotation(camPos, camRot);
                Cam.fieldOfView = camFov;
                Cam.nearClipPlane = camNear;
                Cam.backgroundColor = camBack;
            }
        }

        public void Remove()
        {
            ReturnLight();
            if (Root != null)
            {
                Root.gameObject.SetActive(false);
                Object.Destroy(Root.gameObject);
            }
            foreach (Object o in owned)
                if (o != null) Object.Destroy(o);
            owned.Clear();
        }

        /// <summary>Something made for this set, to be thrown away with it.</summary>
        public void Own(Object o) => owned.Add(o);

        // ---------- Places ----------

        public static Vector3 P(float x, float y, float z) => new Vector3(x, y, -z);

        /// <summary>A turn on the spot, in radians, written the kit's way: 0 faces the viewer.</summary>
        public static Quaternion Turn(float ry) => Quaternion.Euler(0f, 180f - ry * Mathf.Rad2Deg, 0f);

        /// <summary>Points the camera. The field of view is for a 9:16 phone; a narrower screen gets more, so nothing is cut off at the sides.</summary>
        public void Look(Vector3 from, Vector3 to, float fov = 48f)
        {
            Vector3 eye = Root.position + from;
            Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(Root.position + to - eye));
            const float phone = 9f / 16f;
            if (Cam.aspect < phone)
                fov = 2f * Mathf.Atan(Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * phone / Cam.aspect) * Mathf.Rad2Deg;
            Cam.fieldOfView = fov;
        }

        public void Look(float x, float y, float z, float tx, float ty, float tz, float fov = 48f) => Look(P(x, y, z), P(tx, ty, tz), fov);

        // ---------- Light ----------

        /// <summary>The room's light: its darkness, the fill from everywhere, and one far lamp that casts the shadows.</summary>
        public void Room(string back, string fill, float fillLevel, string key, float keyLevel, float x = -5f, float y = 9f, float z = 6f)
        {
            Cam.backgroundColor = Hex(back);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Hex(fill) * (fillLevel * 0.62f);
            RenderSettings.reflectionIntensity = Mathf.Clamp01(fillLevel * 0.45f);
            if (sun == null) return;
            sun.transform.rotation = Quaternion.LookRotation(-P(x, y, z));
            sun.color = Hex(key);
            sun.intensity = keyLevel * 0.5f;
            sun.shadowStrength = 0.85f;
        }

        public Light Lamp(string color, float level, float x, float y, float z, float range = 12f, Transform parent = null)
        {
            var go = new GameObject("Lamp");
            go.transform.SetParent(parent != null ? parent : Root, false);
            go.transform.localPosition = P(x, y, z);
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = Hex(color);
            l.range = range;
            l.shadows = LightShadows.None;
            Level(l, level);
            return l;
        }

        /// <summary>A spotlight from one place to another. <paramref name="half"/> is half its angle in radians.</summary>
        public Light Spot(string color, float level, Vector3 from, Vector3 to, float half, float range = 30f)
        {
            Light l = Lamp(color, level, 0f, 0f, 0f, range);
            l.type = LightType.Spot;
            l.transform.localPosition = from;
            l.transform.localRotation = Quaternion.LookRotation(to - from);
            l.spotAngle = half * 2f * Mathf.Rad2Deg;
            l.innerSpotAngle = l.spotAngle * 0.4f;
            return l;
        }

        public static void Level(Light l, float level)
        {
            l.intensity = level * LightUnit;
            l.enabled = level > 0.001f;
        }

        // ---------- Plain pieces ----------

        public static Color Hex(string s)
        {
            Color c;
            return ColorUtility.TryParseHtmlString(s, out c) ? c : Color.magenta;
        }

        public Transform Box(float w, float h, float d, string color, float x, float y, float z, Transform parent = null)
        {
            GameObject go = MaterialFactory.Prim(PrimitiveType.Cube, parent != null ? parent : Root, P(x, y, z), new Vector3(w, h, d), Hex(color));
            return go.transform;
        }

        /// <summary>A tiled floor. The game's own tile, in the room's colour.</summary>
        public void Floor(string color, float size = 60f, float tile = 1.6f)
        {
            GameObject go = MaterialFactory.Prim(PrimitiveType.Plane, Root, Vector3.zero, new Vector3(size / 10f, 1f, size / 10f), Hex(color));
            var mat = new Material(go.GetComponent<Renderer>().sharedMaterial) { mainTexture = PrototypeBootstrap.FloorTile, mainTextureScale = Vector2.one * (size / tile) };
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.35f);
            owned.Add(mat);
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        /// <summary>A wall of panels in two shades, side by side along x.</summary>
        public void Wall(float z, string a, string b, float height = 5f, int from = -7, int to = 7)
        {
            for (int i = from; i <= to; i++) Box(2.16f, height, 0.4f, i % 2 != 0 ? a : b, i * 2.2f, height * 0.5f, z);
        }

        /// <summary>A piece that shines by itself: a plain plane, a lamp strip.</summary>
        public Shine Plane(float w, float h, string color, float x, float y, float z, Transform parent = null)
        {
            return MakeShine(PrimitiveType.Quad, parent, P(x, y, z), new Vector3(w, h, 1f), Hex(color), 0, 1f, false, false);
        }

        public Shine Strip(float w, float h, float d, string color, float x, float y, float z, Transform parent = null)
        {
            return MakeShine(PrimitiveType.Cube, parent, P(x, y, z), new Vector3(w, h, d), Hex(color), 0, 1f, false, false);
        }

        /// <summary>A soft round glow that always faces the camera.</summary>
        public Shine Glow(string color, float size, float x, float y, float z, float level = 1f, Transform parent = null)
        {
            Shine s = MakeShine(PrimitiveType.Quad, parent, P(x, y, z), Vector3.one * size, Hex(color), 1, level, true, true);
            glows.Add(s);
            return s;
        }

        /// <summary>A glow carried by a robot: x to its own left as the viewer sees it from the front, z out of its face.</summary>
        public Shine GlowOn(Actor a, string color, float size, float x, float y, float z, float level = 1f) => Glow(color, size, -x, y, -z, level, a.T);

        /// <summary>A lamp carried by a robot.</summary>
        public Light LampOn(Actor a, string color, float level, float x, float y, float z, float range) => Lamp(color, level, -x, y, -z, range, a.T);

        /// <summary>A headlight: it shines out of the robot's face.</summary>
        public Light HeadlightOn(Actor a, string color, float level, float x, float y, float z, float half, float range)
        {
            Light l = LampOn(a, color, level, x, y, z, range);
            l.type = LightType.Spot;
            l.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
            l.spotAngle = half * 2f * Mathf.Rad2Deg;
            l.innerSpotAngle = l.spotAngle * 0.4f;
            return l;
        }

        /// <summary>The soft dark patch under something that stands on the floor.</summary>
        public Shine Under(Actor a, float size)
        {
            Shine s = MakeShine(PrimitiveType.Quad, a.T, new Vector3(0f, 0.03f, 0f), Vector3.one * size, Color.black, 4, 0.75f, false, true);
            s.T.localRotation = Quaternion.Euler(90f, 0f, 0f);
            return s;
        }

        /// <summary>A beam of light standing on the floor, wider at the bottom.</summary>
        public Shine Beam(float top, float bottom, float height, string color, float level, float x, float y, float z)
        {
            Shine s = MakeShine(PrimitiveType.Quad, null, P(x, y, z), Vector3.one, Hex(color), 2, level, true, false);
            Mesh mesh = ConeMesh(top, bottom, height);
            owned.Add(mesh);
            s.T.GetComponent<MeshFilter>().sharedMesh = mesh;
            return s;
        }

        /// <summary>Letters in the world, in the game's own font.</summary>
        public Shine Letters(string text, float height, string color, float x, float y, float z, float level = 1f, bool add = false, Transform parent = null)
        {
            var go = new GameObject("Letters");
            go.transform.SetParent(parent != null ? parent : Root, false);
            go.transform.localPosition = P(x, y, z);
            TextMesh words = go.AddComponent<TextMesh>();
            if (font != null) words.font = font;
            words.fontSize = 96;
            words.characterSize = height * 10f / 96f;
            words.anchor = TextAnchor.MiddleCenter;
            words.alignment = TextAlignment.Center;
            words.text = text;
            var s = new Shine { T = go.transform, Look = go.GetComponent<MeshRenderer>(), Base = Hex(color) };
            s.Mat = NewShine(3, add, false);
            if (words.font != null) s.Mat.mainTexture = words.font.material.mainTexture;
            s.Look.sharedMaterial = s.Mat;
            s.Level(level);
            return s;
        }

        /// <summary>A sign board: a dark plate, a yellow edge and lines of text (each line's height is a share of the board's).</summary>
        public Transform Sign(float w, float h, float x, float y, float z, params string[] lines)
        {
            var board = new GameObject("Sign").transform;
            board.SetParent(Root, false);
            board.localPosition = P(x, y, z);
            Plane(w, h, "#ffd60a", 0f, 0f, 0f, board);
            Plane(w - 0.09f, h - 0.09f, "#15171d", 0f, 0f, 0.01f, board);
            float row = (h - 0.16f) / lines.Length;
            for (int i = 0; i < lines.Length; i++)
            {
                // As tall as its row allows, or narrower so that a long line stays on the board.
                float size = Mathf.Min(row * 0.72f, (w - 0.3f) / Mathf.Max(1, lines[i].Length) * 1.75f);
                Letters(lines[i], size, "#ffd60a", 0f, h * 0.5f - 0.08f - row * (i + 0.5f), 0.02f, 1f, false, board);
            }
            return board;
        }

        readonly List<Shine> glows = new List<Shine>();

        /// <summary>Once a frame, after the camera has moved: the glows turn to it.</summary>
        public void FaceGlows()
        {
            Quaternion face = Cam.transform.rotation;
            foreach (Shine s in glows)
                if (s.T != null) s.T.rotation = face;
        }

        Shine MakeShine(PrimitiveType shape, Transform parent, Vector3 at, Vector3 size, Color color, int kind, float level, bool add, bool through)
        {
            GameObject go = MaterialFactory.Prim(shape, parent != null ? parent : Root, at, size, Color.white);
            var s = new Shine { T = go.transform, Look = go.GetComponent<Renderer>(), Base = color, Mat = NewShine(kind, add, kind == 0) };
            s.Look.sharedMaterial = s.Mat;
            s.Look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            s.Level(level);
            return s;
        }

        Material NewShine(int kind, bool add, bool solid)
        {
            var mat = new Material(glowShader != null ? glowShader : Shader.Find("Sprites/Default"));
            mat.SetFloat("_Shape", kind);
            mat.SetFloat("_Src", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_Dst", (float)(add ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            mat.SetFloat("_ZWrite", solid ? 1f : 0f);
            if (solid) mat.renderQueue = 2450; // drawn before the glows, so they can lie over it
            owned.Add(mat);
            return mat;
        }

        static Mesh ConeMesh(float top, float bottom, float height)
        {
            const int n = 32;
            var v = new Vector3[(n + 1) * 2];
            var normals = new Vector3[v.Length];
            var uv = new Vector2[v.Length];
            var tris = new int[n * 6];
            for (int i = 0; i <= n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                v[i * 2] = dir * bottom + Vector3.down * (height * 0.5f);
                v[i * 2 + 1] = dir * top + Vector3.up * (height * 0.5f);
                normals[i * 2] = normals[i * 2 + 1] = dir;
                uv[i * 2 + 1] = Vector2.up;
                if (i == n) break;
                int t = i * 6, b = i * 2;
                tris[t] = b; tris[t + 1] = b + 1; tris[t + 2] = b + 2;
                tris[t + 3] = b + 2; tris[t + 4] = b + 1; tris[t + 5] = b + 3;
            }
            return new Mesh { name = "Beam", vertices = v, normals = normals, uv = uv, triangles = tris };
        }

        // ---------- Models ----------

        /// <summary>A model on the set. Never null: a missing model is an empty actor, so a scene still plays.</summary>
        public Actor Model(string path, float x = 0f, float y = 0f, float z = 0f, float ry = 0f, float scale = 1f, Color? tint = null, Balance.Repaint[] paint = null)
        {
            var actor = new Actor();
            var holder = new GameObject("Actor " + path).transform;
            holder.SetParent(Root, false);
            holder.localPosition = P(x, y, z);
            holder.localRotation = Turn(ry);
            holder.localScale = Vector3.one * scale;
            actor.T = holder;
            GameObject go = tint.HasValue ? ModelLibrary.Spawn(path, holder, tint.Value) : ModelLibrary.Spawn(path, holder);
            if (go == null) return actor;
            ModelLibrary.Repaint(go, paint);
            actor.Body = go.transform;
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            actor.Read(owned);
            return actor;
        }

        /// <summary>The robot as a glowing see-through memory of itself.</summary>
        public Actor Ghost(string path, string color, float x, float y, float z, float ry, float scale)
        {
            Actor a = Model(path, x, y, z, ry, scale);
            a.Ghostly = NewShine(0, true, false);
            a.GhostColor = Hex(color);
            if (a.Body != null)
                foreach (Renderer r in a.Body.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = new Material[r.sharedMaterials.Length];
                    for (int i = 0; i < mats.Length; i++) mats[i] = a.Ghostly;
                    r.sharedMaterials = mats;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            return a;
        }

        public Overseer Screen(float w, float h, float x, float y, float z, float ry = 0f)
        {
            var o = new Overseer { T = new GameObject("OVERSEER").transform };
            o.T.SetParent(Root, false);
            o.T.localPosition = P(x, y, z);
            // Turned like the plain planes: its face is towards the viewer at 0.
            o.T.localRotation = Quaternion.Euler(0f, -ry * Mathf.Rad2Deg, 0f);
            Box(w + 0.35f, h + 0.35f, 0.3f, "#23262e", 0f, 0f, -0.17f, o.T);
            GameObject face = MaterialFactory.Prim(PrimitiveType.Quad, o.T, Vector3.zero, new Vector3(w, h, 1f), Color.black);
            o.Mat = new Material(eyeShader != null ? eyeShader : glowShader);
            owned.Add(o.Mat);
            o.Mat.SetFloat("_Aspect", w / h);
            face.GetComponent<Renderer>().sharedMaterial = o.Mat;
            o.Lamp = Lamp("#ff3018", 0f, 0f, 0f, 1.6f, 22f, o.T);
            // Flat behind the glass, so it lights the wall and never cuts through it.
            o.Halo = Glow("#ff2a14", w * 2.1f, 0f, 0f, -0.1f, 0f, o.T);
            glows.Remove(o.Halo);
            o.Eye(0f);
            return o;
        }

        // ---------- What the scenes hold on to ----------

        /// <summary>A piece that shines by itself.</summary>
        public sealed class Shine
        {
            public Transform T;
            public Renderer Look;
            public Material Mat;
            public Color Base;

            public void Level(float level)
            {
                Color c = Base;
                c.a = Mathf.Clamp01(level);
                Mat.color = c;
                Look.enabled = level > 0.002f;
            }

            /// <summary>For the solid ones: how bright, 0 black, 1 as written.</summary>
            public void Bright(float level)
            {
                Mat.color = new Color(Base.r * level, Base.g * level, Base.b * level, 1f);
            }
        }

        /// <summary>The eye on the wall.</summary>
        public sealed class Overseer
        {
            public Transform T;
            public Material Mat;
            public Light Lamp;
            public Shine Halo;

            public void Eye(float on, float open = 1f, float x = 0f, float y = 0f, float pupil = 1f, float clock = 0f)
            {
                Mat.SetFloat("_On", on);
                Mat.SetFloat("_Open", open);
                Mat.SetVector("_Look", new Vector4(x, y, 0f, 0f));
                Mat.SetFloat("_Iris", pupil);
                Mat.SetFloat("_Clock", clock);
                Level(Lamp, 30f * on * (0.3f + 0.7f * Mathf.Clamp01(open)));
                Halo.Level(0.3f * on);
            }
        }

        /// <summary>A robot or a prop on the set.</summary>
        public sealed class Actor
        {
            struct Glower
            {
                public Material mat;
                public Color emission;
                public float own;
                public string name;
            }

            public Transform T, Body;
            public Material Ghostly;
            public Color GhostColor;
            readonly List<Glower> glowers = new List<Glower>();
            readonly Dictionary<Transform, KeyValuePair<Vector3, Quaternion>> rest = new Dictionary<Transform, KeyValuePair<Vector3, Quaternion>>();
            readonly Dictionary<string, Transform> parts = new Dictionary<string, Transform>();

            /// <summary>Its own copy of every material that glows, so its eyes and lamps can go dark without touching the rest of the game.</summary>
            public void Read(List<Object> owned)
            {
                var copies = new Dictionary<Material, Material>();
                foreach (Renderer r in Body.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] mats = r.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        Material m = mats[i];
                        if (m == null || !m.HasProperty("_EmissionColor") || !m.HasProperty("_GlowFromColor")) continue;
                        Color e = m.GetColor("_EmissionColor");
                        float own = m.GetFloat("_GlowFromColor");
                        if (e.maxColorComponent <= 0.001f && own <= 0.001f) continue;
                        if (!copies.TryGetValue(m, out Material copy))
                        {
                            copy = new Material(m);
                            copies[m] = copy;
                            owned.Add(copy);
                            glowers.Add(new Glower { mat = copy, emission = e, own = own, name = m.name });
                        }
                        mats[i] = copy;
                        changed = true;
                    }
                    if (changed) r.sharedMaterials = mats;
                }
            }

            /// <summary>How bright its lamps are: 0 dark, 1 as in the game. <paramref name="only"/>: just the materials with this in their name.</summary>
            public void Power(float level, string only = null)
            {
                foreach (Glower g in glowers)
                {
                    if (only != null && !g.name.Contains(only)) continue;
                    g.mat.SetColor("_EmissionColor", g.emission * level);
                    g.mat.SetFloat("_GlowFromColor", g.own * level);
                }
            }

            public void Fade(float level)
            {
                if (Ghostly == null) return;
                Color c = GhostColor;
                c.a = level;
                Ghostly.color = c;
                Show(level > 0.002f);
            }

            public void Show(bool on)
            {
                if (T.gameObject.activeSelf != on) T.gameObject.SetActive(on);
            }

            public void Place(float x, float y, float z, float ry)
            {
                T.localPosition = P(x, y, z);
                T.localRotation = Turn(ry);
            }

            public Transform Part(string suffix)
            {
                if (parts.TryGetValue(suffix, out Transform found)) return found;
                if (Body != null)
                    foreach (Transform t in Body.GetComponentsInChildren<Transform>(true))
                        if (t.name.EndsWith(suffix)) { found = t; break; }
                parts[suffix] = found;
                if (found != null) rest[found] = new KeyValuePair<Vector3, Quaternion>(found.localPosition, found.localRotation);
                return found;
            }

            /// <summary>Turns a part from how it rests, in degrees; a model without that part does nothing.</summary>
            public void Bend(string suffix, float x, float y = 0f, float z = 0f)
            {
                Transform t = Part(suffix);
                if (t != null) t.localRotation = rest[t].Value * Quaternion.Euler(x, y, z);
            }

            /// <summary>Moves a part from where it rests, in the model's own metres.</summary>
            public void Shift(string suffix, Vector3 by)
            {
                Transform t = Part(suffix);
                if (t != null) t.localPosition = rest[t].Key + by;
            }

            /// <summary>One step of a walk, for anything on two or four legs. <paramref name="amount"/> 0 stands still.</summary>
            public void Walk(float phase, float amount)
            {
                float s = Mathf.Sin(phase) * 26f * amount;
                Bend("_Leg_L", s);
                Bend("_Leg_R", -s);
                Bend("_Shin_L", Mathf.Max(0f, Mathf.Cos(phase)) * 30f * amount);
                Bend("_Shin_R", Mathf.Max(0f, -Mathf.Cos(phase)) * 30f * amount);
                Bend("_Arm_L", -s * 0.6f);
                Bend("_Arm_R", s * 0.6f);
                Bend("_Leg_FL", s);
                Bend("_Leg_BR", s);
                Bend("_Leg_FR", -s);
                Bend("_Leg_BL", -s);
            }

            /// <summary>How big the model is in its own metres (width, height, depth), before the actor's scale.</summary>
            public Vector3 Size()
            {
                if (Body == null) return Vector3.one;
                bool any = false;
                var all = new Bounds();
                foreach (Renderer r in Body.GetComponentsInChildren<Renderer>())
                {
                    if (!any) all = r.bounds; else all.Encapsulate(r.bounds);
                    any = true;
                }
                return any ? all.size / Mathf.Max(0.001f, T.lossyScale.y) : Vector3.one;
            }
        }
    }
}
