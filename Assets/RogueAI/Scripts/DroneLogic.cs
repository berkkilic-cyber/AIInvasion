using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// The collector drones' decisions and sums, kept apart from the scene so they can be
    /// tested: which piece a drone goes for, and how its storage at the dock fills.
    /// </summary>
    public static class DroneLogic
    {
        /// <summary>
        /// The piece a drone goes for: the nearest to the drone itself that nobody else has
        /// and that is not close to the robot (that scrap is the player's). -1 if there is none.
        /// </summary>
        /// <param name="taken">True for a piece that cannot be taken: reserved by another drone, claimed, golden, out of bounds.</param>
        public static int Choose(Vector3 drone, IList<Vector3> pieces, IList<bool> taken, Vector3 robot, float skipRadius)
        {
            int best = -1;
            float bestSqr = float.MaxValue;
            float skipSqr = skipRadius * skipRadius;
            for (int i = 0; i < pieces.Count; i++)
            {
                if (taken != null && i < taken.Count && taken[i]) continue;
                Vector3 toRobot = pieces[i] - robot;
                toRobot.y = 0f;
                if (toRobot.sqrMagnitude < skipSqr) continue;
                Vector3 d = pieces[i] - drone;
                d.y = 0f;
                if (d.sqrMagnitude >= bestSqr) continue;
                bestSqr = d.sqrMagnitude;
                best = i;
            }
            return best;
        }

        /// <summary>
        /// The free first drone: for a robot past its first evolution that has none, once.
        /// A player who already owns drones keeps them and is given nothing more.
        /// </summary>
        public static bool GrantsFree(int form, int drones, bool decidedBefore)
        {
            return !decidedBefore && form >= 1 && drones == 0;
        }

        /// <summary>Scrap the storage holds: so many hours of one drone's work.</summary>
        public static float Capacity(float scrapPerMinute, float hours)
        {
            return Mathf.Max(0f, scrapPerMinute * 60f * hours);
        }

        /// <summary>
        /// The storage never holds more than a share of what the player is saving for (the
        /// next evolution), however far the drones are upgraded. A share of 0 means no cap.
        /// </summary>
        /// <summary>The cap's share of the next evolution at a STORAGE level. A base share of 0 keeps the cap off.</summary>
        public static float StorageGoalShare(float baseShare, float perLevel, int level)
        {
            if (baseShare <= 0f) return 0f;
            return baseShare + perLevel * Mathf.Max(0, level);
        }

        public static float CappedCapacity(float capacity, int goalPrice, float maxGoalShare)
        {
            if (maxGoalShare <= 0f || goalPrice <= 0) return capacity;
            return Mathf.Min(capacity, goalPrice * maxGoalShare);
        }

        /// <summary>
        /// What is in the storage after the drones worked for a time, in play or away: it
        /// fills at the drones' rate and stops at its capacity. Storage that is already over
        /// its capacity (a carried-over haul) is left as it is.
        /// </summary>
        public static float Fill(float stored, float capacity, float scrapPerMinute, int drones, double seconds)
        {
            if (drones <= 0 || seconds <= 0 || stored >= capacity) return stored;
            double after = stored + scrapPerMinute * drones * (seconds / 60.0);
            return (float)System.Math.Min(after, capacity);
        }
    }
}
