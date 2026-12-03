using System.Collections.Generic;
using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// A pad of scrap worth several times the ordinary kind, with a warden standing over
    /// it that the robot cannot beat until late in its form. The scrap can be taken at any
    /// time: dart in, fill the tank, get out. Destroyed on the way home and the load is
    /// lost like any other. The pad refills a few minutes after the first piece goes.
    /// The numbers are in Resources/Balance/balance.json.
    /// </summary>
    public class GuardedCache : MonoBehaviour
    {
        public static readonly List<GuardedCache> Active = new List<GuardedCache>();

        const float PadRadius = 1.25f;
        const float NoRefillNearPlayer = 9f;

        public Balance.Cache Def { get; private set; }
        /// <summary>Pieces still lying on the pad.</summary>
        public int Left => pieces.Count;
        public float RefillSecondsLeft => refillAt < 0f ? 0f : Mathf.Max(0f, refillAt - Time.time);

        readonly List<Pickup> pieces = new List<Pickup>();
        float refillAt = -1f;
        bool reported; // the first piece of this fill has been taken

        void OnEnable() { Active.Add(this); }
        void OnDisable() { Active.Remove(this); }

        public static GuardedCache Create(Balance.Cache def, Transform parent)
        {
            var go = new GameObject("Guarded cache " + def.room);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(def.x, 0f, def.z);
            GuardedCache cache = go.AddComponent<GuardedCache>();
            cache.Def = def;
            cache.BuildPad();
            cache.Fill();
            return cache;
        }

        void BuildPad()
        {
            GameObject model = ModelLibrary.Spawn("Models/Props/CachePad", transform, Balance.Data.guardedColor);
            if (model != null)
            {
                model.transform.localPosition = new Vector3(0f, 0.012f, 0f);
                return;
            }
            // Without the model: a flat disc in the prize's colour.
            Color c = Balance.Data.guardedColor * 0.55f;
            c.a = 1f;
            GameObject disc = MaterialFactory.Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.02f, 0f),
                new Vector3(PadRadius * 2f, 0.012f, PadRadius * 2f), c);
            disc.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>Tops the pad up to its full count: a ring of pieces round one in the middle.</summary>
        void Fill()
        {
            int missing = Def.pieces - pieces.Count;
            for (int i = 0; i < missing; i++)
            {
                int slot = pieces.Count;
                Vector3 p = Vector3.zero;
                if (slot > 0)
                {
                    float a = (slot - 1) * Mathf.PI * 2f / Mathf.Max(1, Def.pieces - 1);
                    p = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (PadRadius * 0.68f);
                }
                pieces.Add(Pickup.CreateGuarded(transform, p, Def.rank, Def.valueTimes, this));
            }
            refillAt = -1f;
            reported = false;
        }

        void Update()
        {
            pieces.RemoveAll(p => p == null);
            if (refillAt < 0f || Time.time < refillAt) return;

            // Never refills under the robot's nose.
            Collector robot = Collector.Instance;
            if (robot != null && (robot.transform.position - transform.position).magnitude < NoRefillNearPlayer) return;
            Fill();
        }

        /// <summary>Called by the robot as a piece from this pad goes into the tank.</summary>
        public void Took(Pickup piece)
        {
            pieces.Remove(piece);
            if (refillAt < 0f) refillAt = Time.time + Def.refillSeconds;
            Missions.Count("guarded");
            if (reported) return;
            reported = true;

            Enemy guard = Guard();
            EnemyDef guardDef = EnemyDef.Find(Def.guard);
            Telemetry.GuardedScrapTaken(Def.room, Balance.RobotLevel, guardDef != null ? guardDef.level : 0, guard != null);
            Hud.Log("Guarded scrap: x" + Def.valueTimes.ToString("0.#") + " value. Bank it before something takes it back.");
        }

        /// <summary>The warden standing over this pad, if it is alive.</summary>
        Enemy Guard()
        {
            for (int i = 0; i < Enemy.Active.Count; i++)
            {
                Enemy e = Enemy.Active[i];
                if (e.IsDead || e.Def == null || e.Def.name != Def.guard) continue;
                if ((e.transform.position - transform.position).magnitude < 16f) return e;
            }
            return null;
        }
    }
}
