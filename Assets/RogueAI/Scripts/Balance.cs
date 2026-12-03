using System;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// The numbers added in 1.1, read from Resources/Balance/balance.json so they can be
    /// tuned without touching code: the level gap rule, the levels of the old machines, the
    /// new machines (bosses, vaults, wardens and the rest), where they stand, and the
    /// guarded caches.
    /// </summary>
    public static class Balance
    {
        [Serializable]
        public class LevelGap
        {
            /// <summary>Bands of "target level minus robot level", each with the share of damage that lands.</summary>
            public int[] gapAtLeast = { 0, 3, 6, 10, 15 };
            public float[] damageShare = { 1f, 0.7f, 0.4f, 0.15f, 0.05f };
            /// <summary>From this gap the level tag turns yellow, and from dangerGap red.</summary>
            public int stretchGap = 3;
            public int dangerGap = 10;
            /// <summary>Level tags show on machines within this many metres of the robot.</summary>
            public float tagDistance = 11f;
        }

        [Serializable]
        public class NamedLevel
        {
            public string name;
            public int level;
        }

        [Serializable]
        public class Place
        {
            public string def;
            public float x, z, yaw;
        }

        [Serializable]
        public class Cache
        {
            public string room;
            public float x, z;
            public int rank = 1;
            public int pieces = 10;
            public float valueTimes = 4f;
            public float refillSeconds = 180f;
            public string guard;
        }

        [Serializable]
        public class RoomZoom
        {
            public string room;
            public float zoom = 1f;
        }

        /// <summary>The field camera (the dock has its own close view, set in CameraFollow).</summary>
        [Serializable]
        public class CameraView
        {
            /// <summary>How far back the camera stands, as a multiple of the 1.0 view. 1 is the 1.0 view; 1.05 would be 5% further out.</summary>
            public float zoom = 1f;
            /// <summary>Further out again for each form, vacuum first, so a bigger body leaves as much floor in view.</summary>
            public float[] formZoom = { 1f, 1f, 1f, 1f, 1f };
            /// <summary>How far below the middle of the screen the robot sits, as a share of half the screen height.</summary>
            public float belowCentre = 0f;
            /// <summary>About how long any change of zoom takes.</summary>
            public float smoothSeconds = 0.5f;
            /// <summary>Rooms seen from further out (or closer in) than the rest.</summary>
            public RoomZoom[] rooms = new RoomZoom[0];
        }

        [Serializable]
        public class Root
        {
            public CameraView camera = new CameraView();
            public LevelGap levelGap = new LevelGap();
            public NamedLevel[] levels = new NamedLevel[0];
            /// <summary>A boss pays its reward in full the first time and this share of it after that.</summary>
            public float bossRepeatShare = 0.25f;
            /// <summary>
            /// Nothing hostile makes its home within this many metres of a way into its zone from a
            /// lower one, so a doorway is a place to look in from and back out of, and the machines
            /// of the next zone do not come through it at a robot that has not gone in.
            /// </summary>
            public float entryClear = 12f;
            /// <summary>A goal a player had already passed before goals existed is marked done for this share of its reward.</summary>
            public float goalCatchUpShare = 0.1f;
            public Color guardedColor = new Color(0.2f, 0.95f, 0.6f);
            public EnemyDef[] enemies = new EnemyDef[0];
            public Place[] places = new Place[0];
            public Cache[] caches = new Cache[0];
            /// <summary>A mission's golden crate is worth this many times its plain scrap; no reward is below the minimum.</summary>
            public float missionGoldenTimes = 2f;
            public int missionMinScrap = 25;
            public Missions.Def[] dailies = new Missions.Def[0];
            public Missions.Def[] goals = new Missions.Def[0];
        }

        static Root data;

        public static Root Data
        {
            get
            {
                if (data == null) Load();
                return data;
            }
        }

        static void Load()
        {
            TextAsset text = Resources.Load<TextAsset>("Balance/balance");
            if (text != null)
            {
                try
                {
                    data = JsonUtility.FromJson<Root>(text.text);
                }
                catch (Exception e)
                {
                    Debug.LogError("balance.json could not be read: " + e.Message);
                }
            }
            else Debug.LogError("Resources/Balance/balance.json is missing.");

            if (data == null) data = new Root();
            if (data.levelGap == null) data.levelGap = new LevelGap();
            if (data.levels == null) data.levels = new NamedLevel[0];
            if (data.enemies == null) data.enemies = new EnemyDef[0];
            if (data.places == null) data.places = new Place[0];
            if (data.caches == null) data.caches = new Cache[0];
            if (data.dailies == null) data.dailies = new Missions.Def[0];
            if (data.goals == null) data.goals = new Missions.Def[0];

            foreach (EnemyDef def in data.enemies)
            {
                // A share or multiplier left out of the file means "no effect", not zero.
                if (def.frontShare <= 0f) def.frontShare = 1f;
                if (def.rearTimes <= 0f) def.rearTimes = 1f;
                if (def.size <= 0f) def.size = 1f;
                if (def.respawnDelay <= 0f) def.respawnDelay = 20f;
                if (def.kind == null) def.kind = "";
                if (def.model == null) def.model = "";
            }
        }

        /// <summary>The robot's level: the average of its four stat levels.</summary>
        public static int RobotLevel => PlayerStats.Instance != null ? PlayerStats.Instance.RobotLevel : 0;

        /// <summary>How much of the robot's damage lands on a target this many levels above it.</summary>
        public static float DamageShare(int gap)
        {
            LevelGap g = Data.levelGap;
            float share = 1f;
            for (int i = 0; i < g.gapAtLeast.Length && i < g.damageShare.Length; i++)
                if (gap >= g.gapAtLeast[i]) share = g.damageShare[i];
            return share;
        }

        public static int LevelOf(string name)
        {
            foreach (NamedLevel l in Data.levels)
                if (l.name == name) return l.level;
            return 0;
        }

        /// <summary>A name as it is written in save keys and statistics: lowercase, underscores.</summary>
        public static string Id(string name)
        {
            return name.ToLowerInvariant().Replace(' ', '_');
        }

        // ---- What has been beaten, kept between runs ----

        const string BossKey = "rogueai.boss.";

        public static int BossDefeats(string name) => PlayerPrefs.GetInt(BossKey + Id(name), 0);

        public static void CountBossDefeat(string name)
        {
            PlayerPrefs.SetInt(BossKey + Id(name), BossDefeats(name) + 1);
            PlayerPrefs.Save();
        }

        /// <summary>Erase Progress (a testing tool) clears these along with the rest.</summary>
        public static void ResetProgress()
        {
            foreach (EnemyDef def in Data.enemies)
                if (def.IsBoss) PlayerPrefs.DeleteKey(BossKey + Id(def.name));
            Missions.ResetAll();
            PlayerPrefs.Save();
        }
    }
}
