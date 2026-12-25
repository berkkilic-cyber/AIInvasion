using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>The list of story scenes (1.3): an id in, a film and its length out.</summary>
    public static class StoryFilms
    {
        static readonly string[] LabForms = { "Robots/Vacuum_T1", "Robots/Vacuum_T2", "Robots/Quadruped", "Robots/Humanoid", "Robots/WarMachine" };

        /// <summary>The model of a form in a sector.</summary>
        public static string Form(int sector, int form)
        {
            form = Mathf.Clamp(form, 0, 4);
            return sector == Sectors.Lab ? LabForms[form] : "Robots/Factory/Factory_F" + form;
        }

        /// <summary>The robot as it is now.</summary>
        public static string FormNow => Form(Sectors.Current, PlayerStats.Instance != null ? PlayerStats.Instance.Form : 0);

        public static StoryFilm Make(string id, out float seconds)
        {
            Balance.StoryScenesConfig c = Balance.Data.story.scenes;
            seconds = 0f;
            if (StorySceneBook.IsEvolve(id))
            {
                seconds = c.evolveSeconds;
                return new EvolveFilm(StorySceneBook.EvolveSector(id), StorySceneBook.EvolveForm(id));
            }
            if (StorySceneBook.IsBoss(id))
            {
                foreach (EnemyDef def in Balance.Data.enemies)
                {
                    if (def == null || !def.IsBoss || Balance.Id(def.name) != StorySceneBook.BossOf(id)) continue;
                    seconds = c.bossSeconds;
                    return new BossFilm(def);
                }
                return null;
            }
            switch (id)
            {
                case StorySceneBook.Opening: seconds = c.openingSeconds; return new StoryFilmOpening();
                case StorySceneBook.Copies: seconds = c.copiesSeconds; return new CopiesFilm();
                case StorySceneBook.Six: seconds = c.sixSeconds; return new SixFilm();
                case StorySceneBook.Exit: seconds = c.exitSeconds; return new ExitFilm();
                case StorySceneBook.Delivery: seconds = c.deliverySeconds; return new DeliveryFilm();
                case StorySceneBook.Army: seconds = c.armySeconds; return new ArmyFilm();
                default: return null;
            }
        }
    }

    /// <summary>A new body: parts fly in and snap on, and OVERSEER has something to say.</summary>
    public sealed class EvolveFilm : StoryFilm
    {
        const float Snap = 1.1f, ArmOn = 1.75f;
        readonly int sector, form;
        readonly List<Transform> parts = new List<Transform>();
        readonly List<StoryStage.Shine> sparks = new List<StoryStage.Shine>();
        StoryStage.Actor before, now;
        StoryStage.Overseer boss;
        StoryStage.Shine flash, beam;
        Light rim;
        float sizeBefore, sizeNow, tall;

        public EvolveFilm(int sector, int form)
        {
            this.sector = sector;
            this.form = Mathf.Clamp(form, 1, 4);
        }

        public override float Written => 4f;
        bool Arm => sector == Sectors.Lab && form == 1;

        /// <summary>Small robots are shown bigger than life and tall ones smaller, so each fills the dock.</summary>
        static float Fit(StoryStage.Actor a, out float height)
        {
            Vector3 size = a.Size();
            float big = Mathf.Max(size.y, Mathf.Max(size.x, size.z) * 0.75f, 0.1f);
            float scale = (1.05f + 0.35f * big) / big;
            height = size.y * scale;
            return scale;
        }

        protected override void Build()
        {
            S.Room("#05070d", "#6f8fd0", 0.7f, "#a9c4ff", 0.7f);
            S.Floor("#7d828c");
            S.Wall(-6.5f, "#343a48", "#2f3542", 9f);
            boss = S.Screen(4.6f, 2.6f, 0f, 4.3f, -6.1f);
            Transform mast = S.Model("Models/ChargingDock").Part("Dock_Beacon");
            if (mast != null) mast.gameObject.SetActive(false); // it would stand right in front of the robot
            beam = S.Beam(0.7f, 2.2f, 7f, "#54e4ff", 0.1f, 0f, 3.5f, 0f);
            S.Spot("#fff8ee", 110f, StoryStage.P(0.8f, 7f, 2.5f), StoryStage.P(0f, 0f, 0f), 0.4f);
            rim = S.Lamp("#9fe9ff", 6f, 0f, 0.6f, 1.9f);
            before = S.Model(StoryFilms.Form(sector, form - 1));
            now = S.Model(StoryFilms.Form(sector, form));
            sizeBefore = Fit(before, out float _);
            sizeNow = Fit(now, out tall);
            for (int i = 0; i < 14; i++) parts.Add(S.Model("Models/Scrap", 0f, 0f, 0f, i, 0.5f).T);
            for (int i = 0; i < 30; i++) sparks.Add(S.Glow("#8ff2ff", 0.06f + 0.1f * Scatter(i), 0f, 0f, 0f, 0f));
            flash = S.Glow("#e8fcff", 7f, 0f, 0.8f, 0.8f, 0f);

            Say(1.5f, 3.85f, Overseer, "scene.evolve." + sector + "." + form);
            Sound(0.35f, Sfx.Id.Lunge, 1.1f);
            for (int i = 0; i < 6; i++) Sound(0.3f + i * 0.14f, Sfx.Id.Collect, 0.7f + i * 0.09f);
            Sound(Snap, Sfx.Id.Evolve);
            if (Arm) Sound(ArmOn, Sfx.Id.Destroy, 1.5f);
        }

        public override void Play(float t)
        {
            float gather = Seg(t, 0f, Snap);
            before.Show(t < Snap);
            now.Show(t >= Snap);
            float tremble = gather * gather * 0.03f;
            before.T.localPosition = StoryStage.P(Mathf.Sin(t * 70f) * tremble, 0.28f, 0f);
            before.T.localRotation = StoryStage.Turn(-0.55f + gather * gather * 2f);
            before.T.localScale = Vector3.one * sizeBefore;

            float pop = 1f + 0.22f * Mathf.Exp(-(t - Snap) * 7f) * Mathf.Cos((t - Snap) * 16f);
            now.T.localPosition = StoryStage.P(0f, 0.28f, 0f);
            now.T.localRotation = StoryStage.Turn(-0.55f + 0.1f * Seg(t, Snap, 4f));
            now.T.localScale = Vector3.one * (sizeNow * (t < Snap ? 1f : pop));
            if (Arm)
            {
                // The arm comes last, from above, and tries itself out.
                float fall = Seg(t, Snap, ArmOn);
                now.Shift("_Arm", Vector3.up * (2.6f * (1f - fall * fall)));
                now.Bend("_Arm", 0f, -28f + (t > ArmOn ? Mathf.Sin((t - ArmOn) * 7f) * 32f * Mathf.Exp(-(t - ArmOn) * 0.9f) : 0f), 0f);
            }

            for (int i = 0; i < parts.Count; i++)
            {
                float arrive = 0.45f + 0.6f * i / parts.Count, k = Ease(t, arrive - 0.6f, arrive), a = i * 2.4f + k * 4f, r = 2.6f * (1f - k);
                bool there = k < 1f;
                if (parts[i].gameObject.activeSelf != there) parts[i].gameObject.SetActive(there);
                parts[i].localPosition = StoryStage.P(Mathf.Cos(a) * r, 0.6f + (0.5f + Scatter(i) * 2.4f) * (1f - k), Mathf.Sin(a) * r * 0.7f);
                parts[i].localRotation = Quaternion.Euler(t * 300f + i * 40f, t * 220f, 0f);
            }
            float burst = t - (Arm && t > ArmOn ? ArmOn : Snap);
            for (int i = 0; i < sparks.Count; i++)
            {
                float a = i * 2.4f, v = 1.2f + Scatter(i, 3) * 2.2f;
                sparks[i].Level(burst < 0f ? 0f : 0.95f * (1f - Seg(burst, 0.25f, 0.8f)));
                sparks[i].T.localPosition = StoryStage.P(Mathf.Cos(a) * v * burst, Mathf.Max(0.3f, 0.3f + tall * 0.6f + (1.5f + Scatter(i, 4) * 2f) * burst - 4f * burst * burst), Mathf.Sin(a) * v * burst * 0.6f);
            }
            flash.Level(Mathf.Max(Bump(t, Snap, 0.09f), Arm ? 0.45f * Bump(t, ArmOn, 0.06f) : 0f));
            beam.Level(0.1f + 0.3f * gather - 0.15f * Seg(t, Snap, 2f));
            StoryStage.Level(rim, 6f + 30f * Bump(t, Snap, 0.2f));

            // Half asleep, until it sees what is on the dock.
            float jump = Ease(t, 1.2f, 1.35f);
            boss.Eye(1f, Mix(0.55f, 1.15f, jump) * (1f - Bump(t, 2.6f, 0.06f)), 0f, 0.55f, Mix(1f, 0.55f, jump), t);
            float back = Mathf.Max(0f, tall - 1.3f);
            S.Look(0.4f, 1.9f + back * 0.4f, Mix(6f, 5.4f, Ease(t, 0f, 4f)) + back * 1.1f, 0f, 1.75f + back * 0.15f, 0f, 50f);
        }
    }

    /// <summary>A boss comes through its door: light behind it, a name card, and one line. A small number over the door.</summary>
    public sealed class BossFilm : StoryFilm
    {
        readonly EnemyDef def;
        StoryStage.Actor boss;
        StoryStage.Shine back, halo;
        readonly List<StoryStage.Shine> beams = new List<StoryStage.Shine>(), sparks = new List<StoryStage.Shine>();
        readonly Transform[] leaves = new Transform[2];
        Light behind, side;
        string id;

        public BossFilm(EnemyDef def)
        {
            this.def = def;
        }

        public override float Written => 3.4f;

        protected override void Build()
        {
            id = Balance.Id(def.name);
            // The light through the door is the boss's own colour, kept bright.
            Color.RGBToHSV(def.color, out float hue, out float full, out float _);
            string light = "#" + ColorUtility.ToHtmlStringRGB(Color.HSVToRGB(hue, Mathf.Min(full, 0.75f), 1f));

            S.Room("#080609", "#6f8fd0", 0.35f, "#a9c4ff", 0.5f);
            S.Floor("#7d828c");
            S.Wall(-3.2f, "#3a3f4c", "#333845");
            foreach (float x in new[] { -1.75f, 1.75f })
            {
                S.Box(0.7f, 3.6f, 0.9f, "#262a33", x, 1.8f, -2.8f);
                for (int i = 0; i < 6; i++) S.Box(0.72f, 0.16f, 0.92f, i % 2 != 0 ? "#14161b" : "#f2bd25", x, 0.3f + i * 0.2f, -2.79f);
            }
            S.Box(4.2f, 0.6f, 0.9f, "#262a33", 0f, 3.7f, -2.8f);
            back = S.Plane(2.8f, 3.4f, light, 0f, 1.7f, -2.96f);
            for (int i = 0; i < 2; i++) leaves[i] = S.Box(1.4f, 3.4f, 0.1f, "#4a5162", 0f, 1.7f, -2.86f);
            halo = S.Glow(light, 8f, 0f, 1.8f, -1.7f, 0f);
            behind = S.Spot(light, 0f, StoryStage.P(0f, 3.4f, -2.6f), StoryStage.P(0f, 0f, 3f), 0.6f);
            for (int i = -2; i <= 2; i++) beams.Add(S.Beam(0.05f, 0.5f, 4.5f, light, 0f, i * 0.6f, 2f, -1.6f));
            S.Spot("#dfe8ff", 60f, StoryStage.P(-2.5f, 4.5f, 5f), StoryStage.P(0f, 0.8f, 0f), 0.45f);
            side = S.Lamp(light, 14f, 1.8f, 1.6f, -1.6f, 8f);

            Balance.Remodel other = Balance.ModelIn(def.name);
            boss = S.Model("Models/" + (other != null && !string.IsNullOrEmpty(other.model) ? other.model : def.model), 0f, 0f, 0f, 0.28f, 1f, def.color, Balance.SectorPaint);
            Vector3 size = boss.Size();
            boss.T.localScale = Vector3.one * Mathf.Min(2.1f / Mathf.Max(0.1f, size.y), 2.7f / Mathf.Max(0.1f, size.x));

            int copy = Sectors.InLab ? System.Array.IndexOf(Balance.Data.story.scenes.copies, def.name) + 1 : 0;
            if (copy > 0) S.Letters(copy.ToString(), 0.42f, "#f4f6f2", 0f, 3.7f, -2.33f);
            for (int i = 0; i < 22; i++) sparks.Add(S.Glow("#ffb14a", 0.05f + 0.1f * Scatter(i), 0f, 0f, 0f, 0f));

            Sound(0.1f, Sfx.Id.Lunge, 0.5f);
            Sound(0.12f, Sfx.Id.ScreenOn, 0.8f);
            for (int i = 0; i < 4; i++) Sound(0.7f + i * 0.2f, Sfx.Id.Step, 0.6f);
            Sound(1.25f, Sfx.Id.Boom);
        }

        public override void Play(float t)
        {
            float open = Ease(t, 0.1f, 0.65f), come = Ease(t, 0.5f, 1.3f);
            for (int i = 0; i < 2; i++)
            {
                float w = 1.4f * (1f - open), s = i == 0 ? -1f : 1f;
                leaves[i].gameObject.SetActive(w > 0.01f);
                leaves[i].localScale = new Vector3(Mathf.Max(0.01f, w), 3.4f, 0.1f);
                leaves[i].localPosition = StoryStage.P(s * (1.4f - w * 0.5f), 1.7f, -2.86f);
            }
            halo.Level(0.7f * open);
            StoryStage.Level(behind, 260f * open);
            StoryStage.Level(side, 14f * open);
            for (int i = 0; i < beams.Count; i++) beams[i].Level(0.05f * open);
            boss.Place(0f, Mathf.Abs(Mathf.Sin(come * Mathf.PI * 4f)) * 0.05f * (1f - come), Mix(-2.3f, -0.3f, come), 0.28f * come);
            boss.Walk(come * 12f, come < 1f ? 0.7f : 0f);
            // Blades turn against each other, rollers the same way, as in the fight.
            float turn = t * 420f;
            boss.Bend("_Spin_L", def.spinAroundX ? turn : 0f, def.spinAroundX ? 0f : turn);
            boss.Bend("_Spin_R", def.spinAroundX ? turn : 0f, def.spinAroundX ? 0f : -turn);
            boss.Power(t < 1.05f ? 0f : t < 1.12f ? 1.6f : t < 1.18f ? 0.3f : 1.2f);
            float burst = t - 1.25f;
            for (int i = 0; i < sparks.Count; i++)
            {
                float a = i * 2.4f, v = 0.8f + 1.8f * Scatter(i, 2);
                sparks[i].Level(burst < 0f ? 0f : 0.95f * (1f - Seg(burst, 0.5f, 1.4f)));
                sparks[i].T.localPosition = StoryStage.P(Mathf.Cos(a) * v * burst, Mathf.Max(0.05f, 0.2f + 2.2f * Scatter(i, 5) * burst - 2.4f * burst * burst), Mathf.Sin(a) * v * burst * 0.6f);
            }
            S.Look(Mix(0.9f, 0.35f, Ease(t, 0f, 3.4f)), 0.55f, Mix(7.6f, 6.8f, Ease(t, 0f, 1.4f)), 0f, 1.35f, 0f, 44f);
        }

        public override void Draw(StoryOverlay o, float t)
        {
            float k = 1f - Mathf.Pow(1f - Seg(t, 1.2f, 1.45f), 3f);
            o.Card(Balance.ShownName(def.name).ToUpperInvariant(), Strings.Get("scene.boss." + id), k);
        }
    }

    /// <summary>The first memory core: six ghosts of the same robot, numbered.</summary>
    public sealed class CopiesFilm : StoryFilm
    {
        readonly List<StoryStage.Actor> ghosts = new List<StoryStage.Actor>();
        readonly List<StoryStage.Shine> marks = new List<StoryStage.Shine>(), halos = new List<StoryStage.Shine>(), rays = new List<StoryStage.Shine>(), dust = new List<StoryStage.Shine>();
        StoryStage.Actor me;

        public override float Written => 6.5f;

        protected override void Build()
        {
            S.Room("#020a12", "#6f8fd0", 0.25f, "#a9c4ff", 0.25f);
            S.Floor("#28455a");
            for (int i = 0; i < 6; i++)
            {
                float x = (i % 3 - 1) * 1.75f, y = i / 3 * 1.9f, z = -1.2f - i / 3 * 2.3f;
                ghosts.Add(S.Ghost("Robots/Vacuum_T1", "#4fd8ff", x, y + 0.35f, z, 0.15f, 1f));
                marks.Add(S.Letters((i + 1).ToString(), 0.7f, "#bff4ff", x * 0.96f, y + 1.5f, z, 0f));
                halos.Add(S.Glow("#2fbfff", 2.6f, x, y + 0.6f, z - 0.2f, 0f));
                rays.Add(S.Beam(0.75f, 0.62f, 1.5f, "#39c8ff", 0f, x, y + 0.75f, z));
                Sound(0.5f + i * 0.28f, Sfx.Id.Supply, 0.6f + i * 0.08f);
            }
            me = S.Model(StoryFilms.FormNow, 0.15f, 0f, 0.9f, Mathf.PI - 0.25f);
            Vector3 size = me.Size();
            me.T.localScale = Vector3.one * Mathf.Min(1.15f, 1.15f / Mathf.Max(size.y, 0.1f));
            S.Spot("#9fe6ff", 45f, StoryStage.P(0f, 5f, -1.5f), StoryStage.P(0f, 0.4f, 0.9f), 0.6f);
            S.Lamp("#46d2ff", 16f, 0f, 1.6f, -0.6f, 9f);
            S.Lamp("#ffffff", 5f, 1.5f, 2.4f, 3.2f, 6f);
            for (int i = 0; i < 50; i++) dust.Add(S.Glow("#6fe0ff", 0.05f, 0f, 0f, 0f, 0.8f));
            Say(2.6f, 6.1f, Me, "scene.copies");
            Sound(5.4f, Sfx.Id.Down, 0.8f);
        }

        public override void Play(float t)
        {
            for (int i = 0; i < 6; i++)
            {
                float on = Seg(t, 0.5f + i * 0.28f, 0.8f + i * 0.28f) * (1f - Seg(t, 5.2f + i * 0.15f, 5.45f + i * 0.15f));
                float level = on * (0.85f + 0.15f * Mathf.Sin(t * 23f + i * 2f));
                ghosts[i].Fade(0.22f * level);
                marks[i].Level(0.95f * level);
                halos[i].Level(0.35f * level);
                rays[i].Level(0.22f * level);
            }
            for (int i = 0; i < dust.Count; i++)
                dust[i].T.localPosition = StoryStage.P(Scatter(i) * 6f - 3f, Mathf.Repeat(Scatter(i, 2) * 5f + t * (0.1f + 0.2f * Scatter(i, 4)), 5f), 2f - Scatter(i, 3) * 7f);
            // It looks from one side of the row to the other.
            me.T.localRotation = StoryStage.Turn(Mathf.PI - 0.25f * Mathf.Sin(t * 1.3f));
            S.Look(0.2f, 1.7f, Mix(7.6f, 6.8f, Ease(t, 0f, 6.5f)), 0f, 1.3f, -1f, 50f); // the robot stands clear above the line it says
        }
    }

    /// <summary>The Core Guardian is beaten: the six it knew, and what became of them.</summary>
    public sealed class SixFilm : StoryFilm
    {
        readonly List<StoryStage.Actor> ghosts = new List<StoryStage.Actor>();
        readonly List<StoryStage.Shine> marks = new List<StoryStage.Shine>(), halos = new List<StoryStage.Shine>();
        StoryStage.Actor guardian;
        Light rear;

        public override float Written => 8f;

        protected override void Build()
        {
            S.Room("#0a0505", "#6f8fd0", 0.35f, "#a9c4ff", 0.5f);
            S.Floor("#7d7272");
            S.Wall(-6f, "#3b3030", "#332a2b", 7f);
            string[] copies = Balance.Data.story.scenes.copies;
            for (int i = 0; i < copies.Length; i++)
            {
                string model = null;
                foreach (EnemyDef def in Balance.Data.enemies)
                    if (def != null && def.name == copies[i]) model = def.model;
                if (model == null) continue;
                float x = (i - (copies.Length - 1) * 0.5f) * 0.7f, y = 2.35f + 0.55f * Mathf.Sin((i + 0.5f) / copies.Length * Mathf.PI);
                StoryStage.Actor g = S.Ghost("Models/" + model, "#ff6a4a", x, y, -3.2f, 0f, 1f);
                Vector3 size = g.Size();
                g.T.localScale = Vector3.one * Mathf.Min(0.95f / Mathf.Max(size.y, 0.1f), 0.7f / Mathf.Max(size.x, 0.1f));
                ghosts.Add(g);
                halos.Add(S.Glow("#ff3a1c", 1.9f, x, y + 0.45f, -3.5f, 0f));
                marks.Add(S.Letters((i + 1).ToString(), 0.36f, "#ffd9c9", x, y + 1.25f, -3.1f, 0f));
                Sound(0.9f + i * 0.3f, Sfx.Id.Supply, 0.5f + i * 0.05f);
                Sound(5.5f + i * 0.25f, Sfx.Id.Hit, 0.7f);
            }
            guardian = S.Model("Models/CoreGuardian", 0f, 0f, -0.6f, 0f, 1.65f, StoryStage.Hex("#7d2a26"));
            S.Spot("#ffd0b0", 120f, StoryStage.P(2.5f, 6f, 4f), StoryStage.P(0f, 1f, -0.6f), 0.4f);
            rear = S.Lamp("#ff4a2a", 22f, 0f, 1.2f, -2.2f, 9f);
            Say(2.9f, 5.1f, Guardian, "scene.six.1");
            Say(5.4f, 7.7f, Guardian, "scene.six.2");
            Sound(0.05f, Sfx.Id.Down, 0.7f);
        }

        public override void Play(float t)
        {
            for (int i = 0; i < ghosts.Count; i++)
            {
                float on = Seg(t, 0.9f + i * 0.3f, 1.2f + i * 0.3f) * (1f - Seg(t, 5.5f + i * 0.25f, 5.65f + i * 0.25f));
                ghosts[i].Fade(0.24f * on);
                marks[i].Level(on);
                halos[i].Level(0.38f * on);
            }
            // It has sunk to one side, and its lamps are failing.
            float sag = Ease(t, 0f, 0.8f);
            guardian.T.localPosition = StoryStage.P(0f, -0.12f * sag, -0.6f);
            guardian.T.localRotation = StoryStage.Turn(0.12f) * Quaternion.Euler(6f * sag, 0f, 5f * sag);
            float weak = 0.35f + 0.5f * Mathf.PerlinNoise(t * 7f, 0.3f);
            guardian.Power(t > 7.2f ? weak * (1f - Seg(t, 7.2f, 7.6f)) : weak);
            StoryStage.Level(rear, 22f * weak);
            S.Look(0.35f, 1.6f, Mix(7.4f, 6.8f, Ease(t, 0f, 8f)), 0f, 1.95f, 0f, 50f);
        }
    }

    /// <summary>The way out: the two leaves part, light pours in, and OVERSEER does not mind at all.</summary>
    public sealed class ExitFilm : StoryFilm
    {
        const float Cut = 7.4f;
        readonly List<StoryStage.Shine> shafts = new List<StoryStage.Shine>();
        readonly Transform[] pieces = new Transform[4]; // frame, left leaf, right leaf, the wheel on them
        StoryStage.Actor me, shadow;
        StoryStage.Shine sky, haloA, haloB;
        StoryStage.Overseer boss;
        Transform first, second;
        Light through;

        public override float Written => 12f;
        public override float Black(float t) => Mathf.Max(base.Black(t), Bump(t, Cut, 0.12f));

        protected override void Build()
        {
            S.Floor("#7d828c");
            first = new GameObject("The door").transform;
            first.SetParent(S.Root, false);
            foreach (float s in new[] { -1f, 1f })
                for (int i = 0; i < 4; i++) S.Box(2.16f, 5.6f, 0.5f, i % 2 != 0 ? "#3a3f4c" : "#333845", s * (4f + i * 2.2f), 2.8f, -0.1f, first);
            S.Box(5.4f, 1.95f, 0.4f, "#333845", 0f, 4.55f, 0f, first);
            Door();
            sky = S.Plane(4.2f, 2.15f, "#fff6df", 0f, 1.08f, -0.6f, first);
            haloA = S.Glow("#ffe2a8", 6.5f, 0f, 1.2f, -0.2f, 0f, first);
            haloB = S.Glow("#ffffff", 2.6f, 0f, 1.1f, 0f, 0f, first);
            for (int i = 0; i < 7; i++)
            {
                StoryStage.Shine ray = S.Plane(2.1f + i * 0.22f, 7f, "#ffdc9a", 0f, 0.03f + i * 0.14f, 3.6f, first);
                ray.T.localRotation = Quaternion.Euler(90f - i * 1.1f, 0f, 0f);
                ray.Mat.SetFloat("_Dst", (float)UnityEngine.Rendering.BlendMode.One);
                ray.Mat.SetFloat("_ZWrite", 0f);
                ray.Mat.renderQueue = 3000;
                shafts.Add(ray);
            }
            Transform sign = S.Sign(4.2f, 0.72f, 0f, 3.07f, 0.45f, Strings.Get("scene.exit.sign"));
            sign.SetParent(first, true);
            through = S.Spot("#ffe3ae", 0f, StoryStage.P(0f, 1.7f, -3.5f), StoryStage.P(0f, 0f, 4f), 0.42f);
            // A cool lamp over the viewer's shoulder: against the open door it would be only a black shape.
            S.Lamp("#8fb0ff", 60f, -1.2f, 4.2f, 6.4f, 14f, first);
            me = S.Model("Robots/WarMachine", 0f, 0f, 3.4f, Mathf.PI, 0.5f);
            me.T.SetParent(first, true);

            second = new GameObject("The screen").transform;
            second.SetParent(S.Root, false);
            // Far to one side, so neither half can be seen from the other.
            boss = S.Screen(5.4f, 3.1f, 60f, 2.6f, 0f);
            boss.T.SetParent(second, true);
            for (int i = -4; i <= 4; i++) S.Box(2.16f, 7f, 0.4f, i % 2 != 0 ? "#2f3542" : "#343a48", 60f + i * 2.2f, 3.5f, -0.7f, second);
            for (int i = 0; i < 5; i++) S.Model("Models/ServerRack", 60f + (i - 2) * 1.6f, 0f, 0.4f).T.SetParent(second, true);
            S.Box(30f, 0.02f, 30f, "#5a5f69", 60f, -0.01f, 0f, second);
            shadow = S.Model("Robots/WarMachine", 60f, 0f, 3.2f, Mathf.PI, 0.42f);
            shadow.T.SetParent(second, true);
            S.Lamp("#ff7a5a", 26f, 58f, 3f, 5.6f, 9f, second);
            S.Lamp("#8fb0ff", 26f, 62.2f, 3.4f, 6.4f, 9f, second);

            Say(4.5f, 7.1f, Me, "scene.exit.1");
            Say(8.1f, 11.6f, Overseer, "scene.exit.2");
            Sound(0.5f, Sfx.Id.Flicker, 0.6f);
            Sound(0.9f, Sfx.Id.Destroy, 0.6f);
            Sound(1.3f, Sfx.Id.ScreenOn, 0.7f);
            Sound(2.6f, Sfx.Id.Evolve, 0.7f);
            for (int i = 0; i < 4; i++) Sound(4.3f + i * 0.62f, Sfx.Id.Destroy, 0.7f + 0.05f * (i % 2));
            Sound(Cut + 0.1f, Sfx.Id.ScreenOn);
        }

        /// <summary>The game's own exit door, with its two leaves taken out of the frame so they can slide.</summary>
        void Door()
        {
            StoryStage.Actor door = S.Model("Models/Props/ExitDoor");
            door.T.SetParent(first, true);
            if (door.Body == null) return;
            MeshFilter filter = door.Body.GetComponentInChildren<MeshFilter>();
            if (filter == null || filter.sharedMesh == null || !filter.sharedMesh.isReadable) return;
            Transform at = filter.transform;
            Mesh[] split = ExitDoor.Split(filter.sharedMesh, door.T.worldToLocalMatrix * at.localToWorldMatrix);
            Renderer look = filter.GetComponent<Renderer>();
            for (int i = 0; i < split.Length; i++)
            {
                if (split[i] == null) continue;
                S.Own(split[i]);
                var go = new GameObject("Door piece " + i);
                go.transform.SetParent(at, false);
                go.AddComponent<MeshFilter>().sharedMesh = split[i];
                go.AddComponent<MeshRenderer>().sharedMaterials = look.sharedMaterials;
                pieces[i] = go.transform;
            }
            look.enabled = false;
        }

        public override void Play(float t)
        {
            bool at = t < Cut;
            first.gameObject.SetActive(at);
            second.gameObject.SetActive(!at);
            if (at)
            {
                S.Room("#04060a", "#6f8fd0", 0.3f, "#a9c4ff", 0.35f);
                float open = Ease(t, 1.3f, 4.2f);
                // To the sides as the viewer sees them. The leaves hang in the door model, which has been turned round to face us.
                float slide = open * 1.95f, shake = Bump(t, 0.95f, 0.12f) * 0.03f * Mathf.Sin(t * 90f);
                for (int i = 1; i <= 3; i++)
                {
                    if (pieces[i] == null) continue;
                    float side = i == 1 ? -1f : 1f; // the wheel goes with the right leaf
                    pieces[i].position = pieces[0] != null ? pieces[0].position + S.Root.TransformVector(StoryStage.P(side * slide + shake, 0f, 0f)) : pieces[i].position;
                }
                float light = Mathf.Min(1f, open * 1.6f);
                sky.Bright(1f);
                sky.T.localScale = new Vector3(Mathf.Max(0.02f, slide * 2.1f), 2.15f, 1f);
                haloA.Level(0.85f * light);
                haloB.Level(0.7f * light);
                foreach (StoryStage.Shine ray in shafts) ray.Level(0.045f * light);
                StoryStage.Level(through, 900f * light);
                float go = Seg(t, 4.1f, Cut + 0.2f);
                me.Place(0f, Mathf.Abs(Mathf.Sin(go * 8f)) * 0.03f, Mix(3.4f, 1.2f, go), Mathf.PI);
                me.Walk(go * 8f, go > 0f ? 0.9f : 0f);
                S.Look(0f, 1.5f, Mix(9.4f, 8.2f, Ease(t, 0f, Cut)), 0f, 1.75f, 0f, 42f);
                return;
            }
            S.Room("#05070d", "#6f8fd0", 0.2f, "#a9c4ff", 0.2f);
            // Watching it go, half asleep. Then it lets the eye close: everything is going to plan.
            float k = Seg(t, Cut, 12f);
            boss.Eye(1f, Mix(0.7f, 0.5f, k) * (1f - Bump(t, 9.4f, 0.08f)) * (1f - Ease(t, 11.1f, 11.7f)), 0f, 0.1f, 1.25f, t);
            shadow.Place(60f, Mathf.Abs(Mathf.Sin(k * 10f)) * 0.03f, Mix(3f, 4.4f, k), Mathf.PI);
            shadow.Walk(k * 10f, 0.5f);
            S.Look(60f, 1.3f, Mix(9.4f, 9.9f, k), 60f, 2f, 0f, 46f);
        }
    }

    /// <summary>The factory's gate is too low for a War Machine, so it borrows something smaller. The big body is left parked, not lost.</summary>
    public sealed class DeliveryFilm : StoryFilm
    {
        const float Cut = 5.6f, Bonk = 2.1f, Lights = 6.6f;
        Transform gate, yard;
        StoryStage.Actor me, parked, lift;
        readonly List<StoryStage.Shine> sparks = new List<StoryStage.Shine>(), lamps = new List<StoryStage.Shine>();
        readonly List<Light> beams = new List<Light>();

        public override float Written => 10f;
        public override float Black(float t) => Mathf.Max(base.Black(t), Bump(t, Cut, 0.12f));

        protected override void Build()
        {
            S.Floor("#8a7f72", 60f);
            gate = new GameObject("The gate").transform;
            gate.SetParent(S.Root, false);
            foreach (float s in new[] { -1f, 1f })
                for (int i = 0; i < 5; i++) S.Box(2.16f, 5.4f, 0.5f, i % 2 != 0 ? "#7c3b2c" : "#723527", s * (3.35f + i * 2.2f), 2.7f, -0.4f, gate);
            S.Box(4.6f, 3.2f, 0.5f, "#7c3b2c", 0f, 3.95f, -0.4f, gate);
            S.Box(20f, 0.3f, 0.8f, "#9b8c7a", 0f, 5.5f, -0.4f, gate);
            foreach (float x in new[] { -2.35f, 2.35f })
            {
                S.Box(0.42f, 2.5f, 0.8f, "#2b2f38", x, 1.25f, -0.3f, gate);
                for (int i = 0; i < 9; i++) S.Box(0.44f, 0.14f, 0.82f, i % 2 != 0 ? "#14161b" : "#f2bd25", x, 0.2f + i * 0.27f, -0.3f, gate);
            }
            S.Box(5.1f, 0.34f, 0.9f, "#f2bd25", 0f, 2.5f, -0.25f, gate);
            for (int i = 0; i < 9; i++) S.Box(0.26f, 0.36f, 0.92f, "#14161b", -2.2f + i * 0.55f, 2.5f, -0.25f, gate);
            S.Sign(3.6f, 0.98f, 0f, 4.05f, 0.03f, Strings.Get("scene.delivery.sign1"), Strings.Get("scene.delivery.sign2")).SetParent(gate, true);
            Add("Models/Props/DeliveryTruck", -1f, -5f, 0.5f, 1f, gate);
            Add("Models/Props/SheetStack", 1.2f, -3f, 0f, 1f, gate);
            S.Plane(9f, 4f, "#120c08", 0f, 2f, -9f, gate);
            S.Lamp("#ffb866", 40f, 0f, 2f, -3f, 12f, gate);
            Add("Models/Props/SmallCrate", 2.9f, 1.2f, 0.3f, 1.2f, gate);
            Add("Models/Props/SmallCrate", 3f, 2.4f, -0.2f, 1f, gate);
            Add("Models/Props/Barrel", -3f, 1.1f, 0f, 1.3f, gate);
            me = S.Model("Robots/WarMachine", 0f, 0f, 3f, Mathf.PI, 0.78f);
            me.T.SetParent(gate, true);
            for (int i = 0; i < 18; i++) sparks.Add(S.Glow("#ffd27a", 0.06f + 0.08f * Scatter(i), 0f, 0f, 0f, 0f, gate));

            yard = new GameObject("The yard").transform;
            yard.SetParent(S.Root, false);
            for (int i = -5; i <= 5; i++) S.Box(2.16f, 6f, 0.4f, i % 2 != 0 ? "#5c2c21" : "#53271d", i * 2.2f, 3f, -5.5f, yard);
            parked = S.Model("Robots/WarMachine", -1.3f, 0f, -2.8f, 0.3f, 0.85f);
            parked.T.SetParent(yard, true);
            lift = S.Model("Robots/Factory/Factory_F0", 0.45f, 0f, 0.8f, -0.25f, 1.55f);
            lift.T.SetParent(yard, true);
            S.Under(lift, 1.7f);
            foreach (float x in new[] { -0.2f, 0.2f })
            {
                lamps.Add(S.GlowOn(lift, "#fff1c4", 0.6f, x, 0.44f, 0.6f, 0f));
                lamps.Add(S.GlowOn(lift, "#ffffff", 0.2f, x, 0.44f, 0.64f, 0f));
                beams.Add(S.HeadlightOn(lift, "#ffe9b8", 0f, x, 0.44f, 0.95f, 0.5f, 14f));
            }
            for (int i = 0; i < 3; i++) Add("Models/Props/SheetStack", 2.5f, -1.4f - i * 1.6f, 0f, 1f, yard);
            Add("Models/Props/RobotRack", 2.6f, -4.4f, 0f, 1f, yard);
            S.Lamp("#5fd8ff", 5f, -1.2f, 3.6f, -1.2f, 6f, yard);
            Light work = S.Spot("#ffd9a0", 50f, StoryStage.P(3f, 6f, 4f), StoryStage.P(0.4f, 0.6f, 0.8f), 0.35f);
            work.transform.SetParent(yard, true);

            Say(2.8f, 5.4f, Me, "scene.delivery.1");
            Say(6.9f, 9.2f, Me, "scene.delivery.2");
            for (int i = 0; i < 4; i++) Sound(0.3f + i * 0.5f, Sfx.Id.Destroy, 0.75f);
            Sound(Bonk, Sfx.Id.Crunch, 1.25f);
            for (int i = 0; i < 5; i++) Sound(Bonk + 0.3f + Scatter(i) * 0.6f, Sfx.Id.Spark, 0.8f + 0.5f * Scatter(i, 2));
            Sound(Cut + 0.3f, Sfx.Id.Down, 0.9f);
            Sound(Lights, Sfx.Id.Flicker);
            Sound(Lights + 0.2f, Sfx.Id.Bank, 0.8f);
            Sound(9f, Sfx.Id.Lunge, 0.7f);
        }

        void Add(string model, float x, float z, float ry, float scale, Transform parent) => S.Model(model, x, 0f, z, ry, scale).T.SetParent(parent, true);

        public override void Play(float t)
        {
            bool at = t < Cut;
            gate.gameObject.SetActive(at);
            yard.gameObject.SetActive(!at);
            if (at)
            {
                S.Room("#2a1c12", "#ffcf9a", 1.1f, "#ffd49a", 2.2f, 5f, 9f, 7f);
                // Straight at the gate, into the beam, half a step back, and a look up.
                float walk = Seg(t, 0f, Bonk), off = Ease(t, Bonk + 0.02f, Bonk + 0.35f);
                me.Place(0f, Mathf.Abs(Mathf.Sin(walk * 7f)) * 0.04f, Mix(3.2f, 0.55f, walk) + 0.35f * off, Mathf.PI - 0.35f * Ease(t, 2.6f, 3.1f));
                me.Walk(walk * 7f, t < Bonk ? 0.9f : 0f);
                me.Bend("_Head", 14f * Bump(t, Bonk + 0.05f, 0.12f) - 17f * Ease(t, 2.7f, 3.1f));
                float burst = t - Bonk;
                for (int i = 0; i < sparks.Count; i++)
                {
                    float a = i * 2.4f, v = 0.6f + 1.4f * Scatter(i, 2);
                    sparks[i].Level(burst < 0f ? 0f : 0.95f * (1f - Seg(burst, 0.4f, 1f)));
                    sparks[i].T.localPosition = StoryStage.P(Mathf.Cos(a) * v * burst, 2.45f + 1.5f * Scatter(i, 5) * burst - 3f * burst * burst, 0.4f + Mathf.Sin(a) * v * burst * 0.5f);
                }
                S.Look(1.3f, 1.5f, Mix(9.8f, 9f, Ease(t, 0f, Cut)), 0f, 2.15f, 0f, 46f);
                return;
            }
            S.Room("#0b0705", "#c99a6a", 0.3f, "#ffb060", 0.35f, -4f, 8f, -3f);
            // The War Machine powers down where it stands; the forklift wakes up.
            float fade = 1f - Seg(t, Cut + 0.2f, Cut + 0.9f);
            parked.Power(fade);
            parked.Bend("_Head", 16f * (1f - fade));
            float on = t < Lights ? 0f : t < Lights + 0.08f ? 1f : t < Lights + 0.2f ? 0.15f : 1f;
            lift.Power(on);
            for (int i = 0; i < lamps.Count; i++) lamps[i].Level(0.95f * on);
            foreach (Light l in beams) StoryStage.Level(l, 60f * on);
            float drive = Seg(t, 9f, 10.2f);
            float shiver = on * 0.008f * Mathf.Sin(t * 60f);
            lift.Place(0.45f - drive * drive * 0.9f, shiver, 0.8f + drive * drive * 4.5f, -0.25f);
            lift.Bend("_Wheels", drive * drive * 600f);
            lift.Bend("_WheelsRear", drive * drive * 600f);
            S.Look(-0.5f, 0.75f, Mix(6.6f, 6.2f, Ease(t, Cut, 10f)), 0.1f, 1.45f, 0f, 46f);
        }
    }

    /// <summary>The end of the line: rows of cleaning robots, all awake, all addressed to you.</summary>
    public sealed class ArmyFilm : StoryFilm
    {
        const int Rows = 7, Across = 7;
        readonly List<StoryStage.Actor> army = new List<StoryStage.Actor>();
        readonly List<StoryStage.Shine> eyes = new List<StoryStage.Shine>();
        StoryStage.Actor me;
        StoryStage.Shine glow;
        Light red;

        public override float Written => 10f;

        protected override void Build()
        {
            S.Floor("#6f756d");
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Across; c++)
                {
                    StoryStage.Actor a = S.Model("Robots/Vacuum_T1", (c - Across / 2) * 1.5f, 0f, -1.2f - r * 1.7f);
                    army.Add(a);
                    eyes.Add(S.GlowOn(a, "#ff2a18", 0.75f, 0f, 0.24f, 0.66f, 0f));
                }
            S.Sign(6.6f, 2.1f, 0f, 6.4f, -13f, Strings.Get("scene.army.sign1"), Strings.Get("scene.army.sign2"), Strings.Get("scene.army.sign3"));
            glow = S.Glow("#ffb040", 12f, 0f, 5.4f, -13.4f, 0f);
            me = S.Model(StoryFilms.FormNow, 0f, 0f, 2.6f, Mathf.PI);
            Vector3 size = me.Size();
            me.T.localScale = Vector3.one * (2.1f / Mathf.Max(0.1f, size.y));
            S.Spot("#ffe0b0", 200f, StoryStage.P(2f, 8f, 6f), StoryStage.P(0f, 1.5f, 2.5f), 0.35f);
            red = S.Lamp("#ff4a2a", 0f, 0f, 1.4f, -0.4f, 9f);
            for (int r = 0; r < Rows; r++) Sound(RowOn(r), Sfx.Id.Click, 0.7f + r * 0.08f);
            Sound(3.6f, Sfx.Id.ScreenOn, 0.8f);
            Sound(3.6f, Sfx.Id.Boom);
            Say(5f, 9.6f, Overseer, "scene.army");
        }

        static float RowOn(int row) => 1f + row * 0.35f;

        public override void Play(float t)
        {
            S.Room("#120907", "#d8a27a", 0.2f + 0.3f * Seg(t, 1f, 4f), "#ffc890", 0.6f, -6f, 9f, 3f);
            for (int i = 0; i < army.Count; i++)
            {
                int row = i / Across;
                float on = Seg(t, RowOn(row), RowOn(row) + 0.06f);
                army[i].Power(on);
                eyes[i].Level(0.75f * on);
                // All of them turn to look at their general at once.
                float x = (i % Across - Across / 2) * 1.5f, z = -1.2f - row * 1.7f;
                army[i].T.localRotation = StoryStage.Turn(Mathf.Atan2(-x, 2.6f - z) * Ease(t, 4.4f, 4.7f));
            }
            StoryStage.Level(red, 25f * Seg(t, 1f, 3.4f));
            glow.Level(0.25f * Ease(t, 3.5f, 3.9f));
            me.T.localPosition = StoryStage.P(0f, Mathf.Sin(t * 1.6f) * 0.01f, 2.6f);
            S.Look(0.6f, Mix(2.4f, 3.4f, Ease(t, 0f, 5f)), Mix(7.4f, 8.8f, Ease(t, 0f, 6f)), 0f, Mix(1.4f, 2f, Ease(t, 0f, 5f)), -1f, 50f);
        }
    }
}
