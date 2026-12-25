using System.Collections.Generic;

namespace RogueAI
{
    /// <summary>
    /// Which story scene plays and when (1.3): each one once per save, never a scene whose moment had
    /// already passed before scenes existed, and one at a time. No Unity objects, so the tests can drive it.
    /// Keys start with rogueai.story.scene.
    /// </summary>
    public class StorySceneBook
    {
        public const string Prefix = "rogueai.story.scene.";
        /// <summary>1 = this save began with the scenes in the game, 0 = it was already being played.</summary>
        public const string FreshKey = Prefix + "fresh";

        public const string Opening = "open", Copies = "copies", Six = "six", Exit = "exit", Delivery = "delivery", Army = "army";
        const string EvolvePrefix = "evolve.", BossPrefix = "boss.";

        readonly IStoryStore store;
        readonly Queue<string> waiting = new Queue<string>();

        public StorySceneBook(IStoryStore store)
        {
            this.store = store;
        }

        /// <summary>The scene of an evolution: sector 1 or 2, form 1 to 4.</summary>
        public static string Evolve(int sector, int form) => EvolvePrefix + sector + "." + form;

        /// <summary>A boss's entrance, by the boss's id ("prototype_zero").</summary>
        public static string Boss(string bossId) => BossPrefix + bossId;

        public static bool IsEvolve(string id) => id.StartsWith(EvolvePrefix);
        public static bool IsBoss(string id) => id.StartsWith(BossPrefix);
        public static string BossOf(string id) => id.Substring(BossPrefix.Length);

        public static int EvolveSector(string id) => Number(id, 1);
        public static int EvolveForm(string id) => Number(id, 2);

        static int Number(string id, int at)
        {
            string[] bits = id.Split('.');
            return at < bits.Length && int.TryParse(bits[at], out int n) ? n : 0;
        }

        /// <summary>
        /// Once per launch, before anything is saved: a save that is already under way has missed the
        /// opening, and the memory scene too if it already has a core. Everything else is still ahead of it or
        /// is only ever asked for at its own moment.
        /// </summary>
        public void Look(bool playedBefore, int coresEarned)
        {
            if (store.GetInt(FreshKey, -1) >= 0) return;
            store.SetInt(FreshKey, playedBefore ? 0 : 1);
            if (playedBefore)
            {
                store.SetInt(Prefix + Opening, 1);
                if (coresEarned > 0) store.SetInt(Prefix + Copies, 1);
            }
            store.Save();
        }

        public bool Seen(string id) => store.GetInt(Prefix + id, 0) == 1;

        public void MarkSeen(string id)
        {
            store.SetInt(Prefix + id, 1);
            store.Save();
        }

        /// <summary>Asks for a scene. False if it has been seen or is already waiting.</summary>
        public bool Ask(string id)
        {
            if (Seen(id) || waiting.Contains(id)) return false;
            waiting.Enqueue(id);
            return true;
        }

        public int Waiting => waiting.Count;

        /// <summary>
        /// The next scene to start now, or null. <paramref name="blocked"/>: a card or panel is up. An evolution
        /// doesn't wait for those: the pack offer that comes with a new body opens after its scene.
        /// </summary>
        public string Next(bool blocked)
        {
            while (waiting.Count > 0)
            {
                string id = waiting.Peek();
                if (Seen(id)) { waiting.Dequeue(); continue; }
                if (blocked && !IsEvolve(id)) return null;
                return waiting.Dequeue();
            }
            return null;
        }

        /// <summary>Another map is being loaded: what was waiting belonged to the old one.</summary>
        public void Forget() => waiting.Clear();

        /// <summary>How fast a scene written to last <paramref name="written"/> seconds plays to last <paramref name="wanted"/>.</summary>
        public static float Speed(float written, float wanted)
        {
            if (wanted <= 0f || written <= 0f) return 1f;
            float s = written / wanted;
            return s < 0.25f ? 0.25f : s > 4f ? 4f : s;
        }
    }
}
