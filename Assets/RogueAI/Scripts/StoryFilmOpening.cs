using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// "Wake up" (1.3): bay 7 at night. The cleaning robot wakes, OVERSEER sends it to work, it eats a
    /// member of staff, and dozens of red eyes light up in the dark. Ends on the game's own camera.
    /// </summary>
    public sealed class StoryFilmOpening : StoryFilm
    {
        /// <summary>When the picture cuts from the set to the game, on the title's hit.</summary>
        const float Title = 23.75f;

        struct Lamp { public StoryStage.Shine glow, bulb; public int bay; }
        struct Watcher { public StoryStage.Actor robot; public StoryStage.Shine glow, core; }

        readonly List<Lamp> lamps = new List<Lamp>();
        readonly List<Watcher> watchers = new List<Watcher>();
        readonly List<Transform> bits = new List<Transform>();
        Transform bays;
        StoryStage.Actor me, bolt, prey;
        StoryStage.Shine eye, wheelA, wheelB, beam;
        Light eyeLamp, dock, work;
        StoryStage.Overseer boss;
        bool inGame;
        Vector3 gameAt;
        Quaternion gameTurn;

        public override float Written => 26f;
        public override float Black(float t) => t < 1f ? 1f - Ease(t, 0f, 0.9f) : t > 17.83f && t < 18.08f ? 1f : 0f;
        public override float Bars(float t) => 1f - Ease(t, 24.2f, 24.9f);
        public override float Music(float t) => Seg(t, Title, Title + 0.4f);
        public override float Hum(float t) => t > 17.83f && t < 18.08f ? 0f : Seg(t, 0f, 1.2f) * (1f - Seg(t, 23.6f, 24.2f));

        protected override void Build()
        {
            S.Floor("#7d828c");

            // The wall of bays. Copies 1 to 6 are gone; 7 is still plugged in.
            bays = new GameObject("Bays").transform;
            bays.SetParent(S.Root, false);
            for (int i = -9; i < 9; i++)
            {
                S.Box(2.16f, 4.6f, 0.4f, i % 2 != 0 ? "#4a5162" : "#444b5b", i * 2.2f, 2.3f, -1.7f, bays);
                S.Box(0.14f, 4.6f, 0.5f, "#2b303b", i * 2.2f + 1.1f, 2.3f, -1.68f, bays);
            }
            S.Box(44f, 0.25f, 0.7f, "#cfd2d0", 0f, 2.35f, -1.6f, bays);
            S.Box(44f, 0.1f, 0.06f, "#e0b12a", 0f, 2.12f, -1.3f, bays);
            for (int n = 1; n <= 9; n++)
            {
                float x = (n - 7) * 2.2f;
                bool mine = n == 7;
                if (n > 7)
                {
                    S.Model(n == 8 ? "Models/Props/ShelfUnit" : "Models/ServerRack", x, 0f, -1f).T.SetParent(bays, true);
                    continue;
                }
                S.Box(1.7f, 0.09f, 1.6f, "#23272f", x, 0.045f, -0.2f, bays);
                if (mine) S.Strip(1.5f, 0.03f, 0.07f, "#36e0ff", x, 0.1f, 0.55f, bays);
                else S.Box(1.5f, 0.03f, 0.07f, "#3a1512", x, 0.1f, 0.55f, bays);
                foreach (float side in new[] { -0.92f, 0.92f }) S.Box(0.12f, 1.5f, 1.1f, "#2b303b", x + side, 0.75f, -0.9f, bays);
                S.Letters(n.ToString(), 0.95f, mine ? "#f4f6f2" : "#9aa1ad", x, 1.45f, -1.47f, mine ? 1f : 0.65f, false, bays);
                if (mine) continue;

                lamps.Add(new Lamp
                {
                    glow = S.Glow("#ff2a18", 0.55f, x + 0.62f, 1.95f, -1.4f, 0.9f, bays),
                    bulb = S.Strip(0.09f, 0.09f, 0.05f, "#ff3322", x + 0.62f, 1.95f, -1.45f, bays),
                    bay = n
                });
                // The cable it left behind, torn out of the wall.
                Vector3 last = StoryStage.P(x - 0.4f, 1.1f, -1.45f);
                foreach (Vector3 next in new[] { StoryStage.P(x - 0.35f, 0.5f, -1.1f), StoryStage.P(x - 0.1f - 0.05f * n, 0.14f, -0.6f), StoryStage.P(x + 0.25f, 0.13f, -0.1f + 0.05f * n) })
                {
                    Transform cable = S.Box(0.05f, 0.05f, (next - last).magnitude + 0.03f, "#14161b", 0f, 0f, 0f, bays);
                    cable.localPosition = (last + next) * 0.5f;
                    cable.localRotation = Quaternion.LookRotation(next - last);
                    last = next;
                }
            }
            S.Model("Models/Props/WetFloorSign", -3.4f, 0f, 0.95f, 0.5f).T.SetParent(bays, true);

            // The other side of the room: OVERSEER's screen and what runs it.
            for (int i = -6; i <= 6; i++) S.Box(2.2f, 5.4f, 0.4f, i % 2 != 0 ? "#343a48" : "#2f3542", i * 2.2f, 2.7f, 10f);
            foreach (float x in new[] { -3.6f, 3.6f })
            {
                S.Model("Models/ServerRack", x, 0f, 9.2f, Mathf.PI);
                S.Model("Models/Workstation", x * 0.6f, 0f, 9.1f, Mathf.PI);
            }
            boss = S.Screen(5f, 2.9f, 0f, 3.5f, 9.6f, Mathf.PI);

            dock = S.Lamp("#38dcff", 5f, 0f, 1.3f, -0.7f, 5f);
            work = S.Spot("#ffe9c4", 0f, StoryStage.P(0f, 6.5f, 2.2f), StoryStage.P(0f, 0f, 2.2f), 0.5f, 14f);
            beam = S.Beam(0.25f, 2.6f, 6.5f, "#ffe7bd", 0f, 0f, 3.25f, 2.2f);

            me = S.Model("Robots/Vacuum_T1");
            eye = S.GlowOn(me, "#ff2a18", 1.1f, 0f, 0.2f, 0.66f, 0f);
            eyeLamp = S.LampOn(me, "#ff3a22", 0f, 0f, 0.25f, 1f, 3f);
            wheelA = S.GlowOn(me, "#3adfff", 0.55f, 0.62f, 0.2f, 0f, 0f);
            wheelB = S.GlowOn(me, "#3adfff", 0.55f, -0.62f, 0.2f, 0f, 0f);
            bolt = S.Model("Models/Scrap", 0.05f, 0.12f, 2.75f, 0.5f, 0.9f);
            prey = S.Model("Models/Scuttler", 3f, 0f, 2.55f, -Mathf.PI * 0.5f, 1.15f, StoryStage.Hex("#a8c93a"));

            string[] colors = { "#a8c93a", "#9aa3b0", "#30353f", "#e8b52a" };
            for (int i = 0; i < 26; i++)
                bits.Add(i % 3 != 0 ? S.Box(0.07f + 0.05f * (i % 4), 0.05f, 0.09f, colors[i % 4], 0f, -9f, 0f) : S.Model("Models/Scrap", 0f, -9f, 0f, 0f, 0.55f).T);

            // The staff, watching from the dark.
            string[] staff = { "Models/Sweeper", "Models/Scuttler", "Models/CourierBot" };
            string[] coats = { "#b03a30", "#a8c93a", "#9aa6b5" };
            for (int i = 0; i < 20; i++)
            {
                float x = (-2 + i % 5) * 1.25f + (i * 37 % 10) * 0.05f - 0.2f, z = 5f + i / 5 * 1.15f + (i * 53 % 10) * 0.05f;
                float ry = Mathf.Atan2(-x, 2.5f - z);
                StoryStage.Actor a = S.Model(staff[i * 7 % 3], x, 0f, z, ry, 1f, StoryStage.Hex(coats[i * 7 % 3]));
                watchers.Add(new Watcher { robot = a, glow = S.GlowOn(a, "#ff2a18", 0.75f, 0f, 0.36f, 0.45f, 0f), core = S.GlowOn(a, "#ff8060", 0.2f, 0f, 0.36f, 0.47f, 0f) });
            }

            Say(1f, 3.4f, "", "scene.open.1");
            Say(4.95f, 6.25f, Me, "scene.open.2");
            Say(6.35f, 8.1f, Me, "scene.open.3");
            Say(9.5f, 11.5f, Overseer, "scene.open.4");
            Say(13.75f, 15.3f, Overseer, "scene.open.5");
            Say(15.75f, 17.4f, Overseer, "scene.open.6");
            Say(18.9f, 20.9f, Overseer, "scene.open.7");
            Say(22f, 23.5f, Me, "scene.open.8");
            Say(25f, 26.3f, "", "scene.open.9");

            Sound(4.5f, Sfx.Id.Flicker);
            Sound(4.85f, Sfx.Id.Flicker, 1.1f);
            Sound(5.05f, Sfx.Id.Flicker, 0.9f);
            Sound(5.2f, Sfx.Id.Bank, 0.8f);
            Sound(8.45f, Sfx.Id.ScreenOn);
            Sound(11.35f, Sfx.Id.Flicker, 0.7f);
            Sound(11.75f, Sfx.Id.Lunge, 0.55f);
            Sound(13.1f, Sfx.Id.Gulp);
            for (int i = 0; i < 9; i++) Sound(13.55f + i * 0.11f, Sfx.Id.Step, 1f + (i % 3) * 0.12f);
            Sound(16.25f, Sfx.Id.Tap, 1.5f);
            Sound(16.42f, Sfx.Id.Tap, 1.2f);
            Sound(17.1f, Sfx.Id.Lunge);
            Sound(17.84f, Sfx.Id.Crunch);
            for (int i = 0; i < 9; i++) Sound(18.55f + Scatter(i) * 1.2f, Sfx.Id.Spark, 0.8f + Scatter(i, 2) * 0.7f);
            for (int i = 0; i < 20; i++) Sound(21.35f + i * 13 % 20 * 0.06f, Sfx.Id.Click, 0.85f + i % 5 * 0.12f);
            Sound(22.6f, Sfx.Id.Whoosh);
            Sound(Title, Sfx.Id.Boom);
        }

        public override void Play(float t)
        {
            if (t >= Title)
            {
                if (!inGame)
                {
                    inGame = true;
                    S.ReturnLight();
                    gameAt = S.Cam.transform.position;
                    gameTurn = S.Cam.transform.rotation;
                }
                // The last of the climb is the game itself: down low behind the robot, up to where the camera always is.
                float up = 1f - Mathf.Pow(1f - Seg(t, Title, 25.4f), 3f);
                S.Cam.transform.SetPositionAndRotation(gameAt + gameTurn * new Vector3(0f, -1.2f, 6f) * (1f - up), gameTurn);
                return;
            }

            bool after = t > 20.95f;
            Rooms(t, after);
            Robots(t);
            Screen(t);
            Camera(t);
        }

        void Rooms(float t, bool after)
        {
            bays.gameObject.SetActive(!after);
            float fill = t < 3.7f ? 1.5f : after ? 0.2f + 0.3f * Seg(t, 22.6f, Title) : 0.5f;
            float key = t < 3.7f ? 2f : after ? 0.3f + 0.6f * Seg(t, 22.6f, Title) : 0.9f;
            S.Room("#05070d", "#6f8fd0", fill, "#a9c4ff", key);
            float lampOn = Ease(t, 11.3f, 11.6f);
            StoryStage.Level(work, 90f * lampOn * (t > 18f ? 0.6f : 1f));
            beam.Level(t > 18f ? 0f : 0.16f * lampOn);
            StoryStage.Level(dock, (5f + 3f * Ease(t, 5.1f, 6.2f)) * (after ? 0.3f : 1f));
            foreach (Lamp l in lamps)
            {
                float k = Mathf.Sin(t * 2.6f + l.bay * 1.7f) > 0.1f ? 1f : 0.12f;
                l.glow.Level(k * 0.8f);
                l.bulb.Bright(k);
            }
            for (int i = 0; i < watchers.Count; i++)
            {
                Watcher w = watchers[i];
                w.robot.Show(after);
                if (!after) continue;
                float on = t > 21.35f + i * 13 % 20 * 0.06f ? 1f : 0f;
                w.robot.Power(on * 1.2f);
                w.glow.Level(0.7f * on);
                w.core.Level(on);
            }
        }

        void Robots(float t)
        {
            // The robot wakes: the eye catches, goes out, catches again; then the wheels.
            float eyeOn = t < 4.5f ? 0f : t < 4.62f ? 1f : t < 4.85f ? 0f : t < 4.95f ? 0.8f : t < 5.05f ? 0.2f : 1f;
            float wake = Ease(t, 5.1f, 6.2f);
            me.Power(eyeOn, "Eye");
            me.Power(wake * 1.1f, "Signal");
            me.Power(wake * 1.1f, "Green");
            eye.Level(0.6f * eyeOn);
            StoryStage.Level(eyeLamp, 1.1f * eyeOn);
            wheelA.Level(0.45f * wake);
            wheelB.Level(0.45f * wake);

            // Out of the bay, over the bolt, round to the member of staff, and at it.
            float z = t < 8.15f ? 0f : Mix(1.05f, 2.25f, Ease(t, 11.7f, 13.3f)), y = t < 8.15f ? 0.09f : 0f;
            float turn = Ease(t, 14.5f, 15f), back = Ease(t, 17.1f, 17.45f), lunge = Seg(t, 17.5f, 17.85f);
            float x = -0.35f * back + lunge * lunge * 1.9f, ry = turn * Mathf.PI * 0.46f;
            z += 0.3f * turn;
            if (t > 20.9f) { x = 0f; z = 2.5f; ry = 0f; y = 0f; }
            float gulp = Bump(t, 13.35f, 0.1f);
            float shrug = Mathf.Sin(t * 9f) * 0.05f * (Seg(t, 6.3f, 6.4f) - Seg(t, 7.2f, 7.3f));
            me.T.localPosition = StoryStage.P(x, y + gulp * 0.12f, z);
            me.T.localRotation = StoryStage.Turn(ry + shrug) * Quaternion.Euler((-0.06f * Bump(t, 5.6f, 0.18f) - 0.12f * back * (1f - lunge)) * Mathf.Rad2Deg, 0f, 0f);
            me.T.localScale = new Vector3(1f + gulp * 0.12f, 1f - gulp * 0.1f, 1f + gulp * 0.1f);
            me.Bend("_Wheels", (z + x) * 4f * Mathf.Rad2Deg);
            if (t > 5.1f) me.Bend("_Antenna", 0f, 0f, 14f * Mathf.Sin(t * 14f) * Mathf.Exp(-(t - 5.1f) * 1.6f));
            Transform tank = me.Part("_Tank");
            if (tank != null) tank.localScale = Vector3.one * (t > 13.3f ? 1f + 0.14f * Mathf.Max(0f, Mathf.Sin((t - 13.3f) * 12f)) * Mathf.Exp(-(t - 13.3f) * 3f) : 1f);

            bolt.Show(t < 13.33f);
            float pull = Seg(t, 13.1f, 13.33f);
            bolt.T.localPosition = StoryStage.P(0.05f, 0.12f + pull * 0.1f, 2.75f - pull * 0.35f);
            bolt.T.localScale = Vector3.one * (0.9f * (1f - pull * 0.5f));

            // The member of staff walks in, stops, and has a bad feeling.
            float walk = Seg(t, 13.5f, 14.5f);
            prey.Show(t > 13.4f && t < 17.85f);
            float shake = t > 16.4f ? 0.02f * Mathf.Max(0f, Mathf.Sin(t * 50f)) : 0f;
            prey.T.localPosition = StoryStage.P(Mix(4.2f, 1.75f, walk) + 0.16f * Ease(t, 16.2f, 16.5f), (walk < 1f ? Mathf.Abs(Mathf.Sin(t * 20f)) * 0.03f : 0f) + shake, 2.55f);
            prey.Walk(t * 26f, walk < 1f ? 0.9f : 0f);

            float bite = t - 18f;
            for (int i = 0; i < bits.Count; i++)
            {
                bool there = bite > 0f;
                if (bits[i].gameObject.activeSelf != there) bits[i].gameObject.SetActive(there);
                if (!there) continue;
                float a = i * 2.4f, v = 1.3f + i % 5 * 0.45f, out1 = Mathf.Min(v * bite, v);
                float up = 0.4f + (3f + i % 4 * 0.7f) * bite - 4.6f * bite * bite;
                bits[i].localPosition = StoryStage.P(0.4f + Mathf.Cos(a) * out1, Mathf.Max(0.05f, up), 2.6f + Mathf.Sin(a) * out1);
                if (up > 0.05f) bits[i].localRotation = Quaternion.Euler((bite * 7f + i) * 57f, bite * 285f, i * 57f);
            }
        }

        void Screen(float t)
        {
            float on = t < 8.45f ? 0f : t < 8.6f ? 0.7f : t < 8.72f ? 0.1f : 1f;
            float open = Ease(t, 8.7f, 9.2f), pupil = 1f;
            // It looks round the room, then down at the only thing in it.
            float x = 0.5f * Ease(t, 9.2f, 9.35f) - 0.9f * Ease(t, 9.55f, 9.7f) + 0.4f * Ease(t, 9.9f, 10.05f), y = 0.55f * Ease(t, 9.9f, 10.1f);
            if (t > 18.3f)
            {
                y = 0.35f;
                pupil = Mix(1.35f, 0.62f, Ease(t, 18.7f, 18.95f));
                open = Mix(1.12f, 0.42f, Ease(t, 19.6f, 20f));
                x = 0.12f * Mathf.Sin(t * 1.5f);
                if (t > 20.95f) { x = 0f; y = 0.6f; open = 0.8f; pupil = 0.8f; }
            }
            boss.Eye(on, open * (1f - Bump(t, 10.9f, 0.07f)), x, y, pupil, t);
        }

        void Camera(float t)
        {
            if (t < 3.7f)
            {
                float k = t / 3.7f, x = Mix(-9.8f, -2.6f, k * 0.85f + 0.15f * Ease(k, 0f, 1f));
                S.Look(x - 0.7f, 0.75f, 3.9f, x + 0.6f, 1.12f, -1.4f, 54f);
            }
            else if (t < 8.15f)
            {
                float k = Ease(t, 3.7f, 8.15f);
                S.Look(0.75f - 0.2f * k, 0.62f, Mix(3.5f, 2.55f, k), 0f, 0.62f, -0.2f, 40f);
            }
            else if (t < 11.55f)
            {
                float k = Seg(t, 8.15f, 11.55f);
                S.Look(-0.35f + 0.1f * k, 1.55f + 0.08f * k, -1.2f, 0.05f, 1.75f, 5f, 64f);
            }
            else if (t < 13.55f)
            {
                float k = Seg(t, 11.55f, 13.55f);
                S.Look(2f, 0.7f, Mix(4.7f, 4.9f, k), 0.05f, 0.42f, Mix(1.7f, 2.45f, Ease(k, 0f, 1f)), 46f);
            }
            else if (t < 16f) S.Look(0.8f, 0.8f, Mix(7.6f, 7.2f, Seg(t, 13.55f, 16f)), 0.8f, 0.75f, 2.4f, 52f);
            else if (t < 17.5f) S.Look(-1.05f, 0.72f, Mix(3.6f, 3.5f, Seg(t, 16f, 17.5f)), 1.7f, 0.22f, 2.5f, 46f);
            else if (t < 18.05f) S.Look(3.25f, 0.95f, 3.35f, 0.5f, 0.3f, 2.45f, 48f);
            else if (t < 20.95f) S.Look(0f, 2.5f, Mix(4.7f, 5.5f, Seg(t, 18.05f, 20.95f)), 0f, 3.45f, 9.6f, 46f);
            else
            {
                float k = Seg(t, 22.6f, Title + 0.35f);
                k *= k;
                S.Look(Mix(0.35f, 0f, k), Mix(1.15f, 10.6f, k), Mix(-0.15f, -5.6f, k), 0f, Mix(0.75f, 0.2f, k), Mix(5.5f, 2.7f, k), Mix(58f, 54f, k));
            }
        }

        public override void Draw(StoryOverlay o, float t)
        {
            if (t < Title - 0.05f) return;
            float k = Seg(t, Title - 0.05f, Title + 0.15f), out1 = 1f - Ease(t, 25.55f, 25.95f);
            o.Text(Strings.Get("scene.title"), o.W * 0.5f, o.H * 0.27f, 128f * o.U * (1.5f - 0.5f * k * k * (3f - 2f * k)), StoryOverlay.Yellow, k * out1);
        }
    }
}
