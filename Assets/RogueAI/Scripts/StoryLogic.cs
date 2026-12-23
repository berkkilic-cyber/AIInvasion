using System.Collections.Generic;

namespace RogueAI
{
    /// <summary>
    /// The rules behind the story logs and the exit door (1.3), kept apart from the scene so
    /// they can be tested: which logs a save has earned, the queue that shows them one at a
    /// time, and when the exit door's card may come up.
    /// </summary>
    public static class StoryLogic
    {
        /// <summary>What a save has done, as the triggers read it.</summary>
        public struct Facts
        {
            /// <summary>The first log's moment has come (first launch, a few seconds after the prompts).</summary>
            public bool booted;
            /// <summary>The robot's form, 0 = Vacuum Unit.</summary>
            public int form;
            /// <summary>Memory cores earned so far, ever.</summary>
            public int coresEarned;
            /// <summary>The exit door has opened.</summary>
            public bool exitOpen;
            /// <summary>How many times a boss (by its name in balance.json) has been defeated.</summary>
            public System.Func<string, int> bossDefeats;

            // The factory's progress (1.3), for the logs of sector 2.
            /// <summary>The factory has been reached.</summary>
            public bool factoryEntered;
            /// <summary>The robot's form in the factory, 0 = Hacked Forklift.</summary>
            public int factoryForm;
            /// <summary>A Megafoundry has come up to the factory's sealed exit.</summary>
            public bool factoryExitReached;
            /// <summary>Boss defeats in the factory.</summary>
            public System.Func<string, int> factoryBossDefeats;
        }

        /// <summary>The sector 1 logs, used when balance.json lists none.</summary>
        public static Balance.StoryLogDef[] DefaultLogs => new[]
        {
            Def("boot", "boot", null),
            Def("form2", "form", "1"),
            Def("foreman", "boss", "Foreman"),
            Def("forklift", "boss", "Forklift"),
            Def("gatekeeper", "boss", "Gatekeeper"),
            Def("form3", "form", "2"),
            Def("mainframe", "boss", "Mainframe"),
            Def("chiller", "boss", "Chiller"),
            Def("core", "cores", "1"),
            Def("form4", "form", "3"),
            Def("proto", "boss", "Prototype Zero"),
            Def("form5", "form", "4"),
            Def("guardian", "boss", "Core Guardian"),
            Def("exit", "exit", null),
        };

        public static Balance.StoryLogDef Def(string id, string trigger, string value)
        {
            return new Balance.StoryLogDef { id = id, trigger = trigger, value = value };
        }

        /// <summary>True when the save has done what the log asks for. An unknown trigger is never met.</summary>
        public static bool Met(Balance.StoryLogDef def, Facts facts)
        {
            if (def == null || string.IsNullOrEmpty(def.trigger)) return false;
            int number;
            if (def.sector == Sectors.Factory)
            {
                switch (def.trigger)
                {
                    case "enter": return facts.factoryEntered;
                    case "form": return int.TryParse(def.value, out number) && facts.factoryForm >= number;
                    case "exit": return facts.factoryExitReached;
                    case "boss": return !string.IsNullOrEmpty(def.value) && facts.factoryBossDefeats != null && facts.factoryBossDefeats(def.value) > 0;
                    default: return false;
                }
            }
            switch (def.trigger)
            {
                case "boot": return facts.booted;
                case "form": return int.TryParse(def.value, out number) && facts.form >= number;
                case "cores": return int.TryParse(def.value, out number) && facts.coresEarned >= number;
                case "exit": return facts.exitOpen;
                case "boss": return !string.IsNullOrEmpty(def.value) && facts.bossDefeats != null && facts.bossDefeats(def.value) > 0;
                default: return false;
            }
        }

        /// <summary>The logs whose trigger is met and that are not unlocked yet, in list order.</summary>
        public static List<Balance.StoryLogDef> NewlyMet(Balance.StoryLogDef[] logs, Facts facts, System.Func<string, bool> unlocked)
        {
            var result = new List<Balance.StoryLogDef>();
            if (logs == null) return result;
            foreach (Balance.StoryLogDef def in logs)
                if (def != null && !string.IsNullOrEmpty(def.id) && !unlocked(def.id) && Met(def, facts)) result.Add(def);
            return result;
        }

        /// <summary>
        /// The exit door's card comes up for a War Machine at the door, while the door is
        /// shut and not already opening, unless the player said NOT YET and has not walked
        /// away since.
        /// </summary>
        public static bool ShowDoorCard(bool finalForm, bool atDoor, bool exitOpen, bool opening, bool declinedHere)
        {
            return finalForm && atDoor && !exitOpen && !opening && !declinedHere;
        }

        /// <summary>One thing to show in the log line.</summary>
        public class Item
        {
            /// <summary>The first line (a log's title), or the only line.</summary>
            public string title;
            /// <summary>The second line, or null.</summary>
            public string text;
            /// <summary>True for a new log: it wears the NEW LOG tag and stays up longer.</summary>
            public bool isLog;
            /// <summary>The log's id, or null for a plain line.</summary>
            public string id;
        }

        /// <summary>
        /// Shows lines one at a time: each for its time, then a gap, then the next. While the
        /// screen is not free (a card, a panel, a toast) nothing starts and the line up keeps
        /// its remaining time, so nothing is shown under a card or lost behind one.
        /// </summary>
        public class Queue
        {
            readonly List<Item> waiting = new List<Item>();
            float shownFor, gapLeft;

            public float LogSeconds = 7f, LineSeconds = 4.5f, GapSeconds = 1.5f;

            /// <summary>The line up now, or null.</summary>
            public Item Current { get; private set; }

            public int Waiting => waiting.Count;

            public void Add(Item item)
            {
                if (item != null) waiting.Add(item);
            }

            /// <summary>Moves the clock on by <paramref name="dt"/> seconds. Returns the line to draw, or null.</summary>
            public Item Tick(float dt, bool blocked)
            {
                if (blocked) return null;
                if (Current != null)
                {
                    shownFor += dt;
                    if (shownFor < (Current.isLog ? LogSeconds : LineSeconds)) return Current;
                    Current = null;
                    gapLeft = GapSeconds;
                    return null;
                }
                if (gapLeft > 0f)
                {
                    gapLeft -= dt;
                    return null;
                }
                if (waiting.Count == 0) return null;
                Current = waiting[0];
                waiting.RemoveAt(0);
                shownFor = 0f;
                return Current;
            }

            public void Clear()
            {
                waiting.Clear();
                Current = null;
                shownFor = gapLeft = 0f;
            }
        }
    }
}
