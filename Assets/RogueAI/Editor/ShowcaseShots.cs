using System;
using UnityEngine;

namespace RogueAI.EditorTools
{
    /// <summary>
    /// The footage shots: for each, which save copy it starts from and what the bot does.
    /// Everything on screen is the game playing itself from that save; the bot only steers,
    /// and presses the same buttons a player would (Evolve, an upgrade, the Frenzy card).
    /// </summary>
    public static class ShowcaseShots
    {
        public static float Timeout = 240f;

        public static string SaveFor(string shot)
        {
            switch (shot)
            {
                case "wmfight": return "wm";
                case "frenzy": return "hum";
                case "drones": return "drn";
                case "dock": return "dck";
                default: return shot; // evo0..evo3, boss, vacA, vacB, new
            }
        }

        static void Go(float x, float z) { ShowcaseBot.Go(x, z, 0.7f, 14f); }

        public static void Script(string shot, bool footage)
        {
            PlayerStats stats = PlayerStats.Instance;
            Collector collector = Collector.Instance;
            Timeout = 240f;

            // A robot that goes down ends the take: logged, never hidden.
            ShowcaseCapture.EachFrame(() =>
            {
                if (Ads.Instance != null && Ads.Instance.DeathPrompt)
                {
                    ShowcaseBot.Log("DOWN");
                    Ads.Instance.DeclineRevive();
                }
            });

            if (shot.StartsWith("evo"))
            {
                // Onto the dock, a breath, Evolve, and the new body settling.
                ShowcaseBot.Wait(0.5f);
                ShowcaseBot.Rec(600);
                Go(0f, -0.4f);
                ShowcaseBot.Wait(1.6f);
                ShowcaseBot.Do("EVOLVE", () => ShowcaseBot.Log("evolved " + stats.TryEvolve() + " to " + stats.FormName));
                ShowcaseBot.Wait(3.5f);
                ShowcaseBot.Cut();
            }
            else if (shot == "wmfight")
            {
                Go(0f, 8f);
                Go(0f, 12.5f);
                Go(-10f, 12.5f);
                Go(-10f, 15.2f);
                ShowcaseBot.Rec(900);
                Go(-10f, 18f);
                ShowcaseBot.Hunt("Server Hall", 14f, 3.5f, 999, e => true);
                ShowcaseBot.Cut();
            }
            else if (shot == "boss" || shot == "frenzy")
            {
                FrenzyRoom frenzy = FrenzyRoom.Instance;
                Go(0f, 8f);
                Go(0f, 12.5f);
                Go(-10f, 12.5f);
                Go(-10f, 18f);
                Go(-13f, 30f);
                Go(-13f, 34.5f);
                ShowcaseBot.Rec(3600);
                ShowcaseBot.Add(() =>
                {
                    // Up to the gate until the card stops the clock.
                    ShowcaseCapture.Stick(new Vector2(0f, 1f));
                    return frenzy.CardUp || frenzy.Inside;
                });
                ShowcaseBot.WaitFrames(footage ? 2 : 50);
                ShowcaseBot.Do("ACCEPT boss " + frenzy.BossName + " level " + frenzy.Level + " left " + frenzy.Left, () => { if (frenzy.CardUp) frenzy.Accept(); });
                Go(-13f, 41.5f);
                ShowcaseBot.Do("INSIDE left " + frenzy.Left, () => { });
                if (shot == "boss")
                {
                    ShowcaseBot.Hunt("Frenzy Room", 150f, 4.5f, 999, e => e.Def.IsBoss);
                    ShowcaseBot.Wait(1.1f);
                }
                else
                {
                    ShowcaseBot.Hunt("Frenzy Room", 150f, 3.5f, 999, e => true);
                    ShowcaseBot.Collect(1.1f);
                    ShowcaseBot.WaitFrames(footage ? 2 : 70);
                }
                ShowcaseBot.Cut();
            }
            else if (shot == "vacA")
            {
                // The little vacuum comes up beside the Warden in the corridor, and thinks better of it.
                Go(0f, 8f);
                Go(0f, 12.5f);
                Go(-12f, 12.6f);
                ShowcaseBot.Rec(600);
                Go(-19.8f, 12.3f);
                ShowcaseBot.Wait(2.2f);
                Go(-12.5f, 12.6f);
                ShowcaseBot.Wait(0.5f);
                ShowcaseBot.Cut();
            }
            else if (shot == "vacB")
            {
                Go(0f, 8f);
                Go(0f, 12.5f);
                Go(-12f, 12.6f);
                ShowcaseBot.Rec(900);
                Go(-19.8f, 12.3f);
                ShowcaseBot.Hunt("Main Corridor", 10f, 2.5f, 999, e => e.Def.IsWarden);
                ShowcaseBot.Collect(2.5f);
                ShowcaseBot.Cut();
            }
            else if (shot == "drones")
            {
                // The robot idles beside the dock while its two drones work.
                Go(footage ? 2.6f : 3.2f, footage ? -2.6f : -4.2f);
                ShowcaseBot.Wait(20f);
                ShowcaseBot.Rec(3600);
                ShowcaseBot.Wait(59f);
                ShowcaseBot.Cut();
            }
            else if (shot == "dock")
            {
                // Fill the tank on the lab's equipment, then home: bank it and spend it.
                Timeout = 600f;
                for (int round = 0; round < 6; round++)
                {
                    ShowcaseBot.Collect(25f, () => collector.Filled >= stats.Capacity);
                    ShowcaseBot.Add(() => { ShowcaseBot.HuntStop = () => collector.Filled >= stats.Capacity; return true; });
                    ShowcaseBot.Hunt(null, 40f, 1.5f, 999, e => e.Level <= 8 && Territory.RoomAt(e.transform.position).rank == 1 && !e.Def.IsWarden);
                }
                ShowcaseBot.Add(() => { ShowcaseBot.HuntStop = null; return true; });
                Go(0f, 12.5f);
                Go(0f, 8f);
                ShowcaseBot.Do("FULL", () => { });
                Go(0f, -6.5f);
                ShowcaseBot.Rec(900);
                Go(0f, -0.4f);
                ShowcaseBot.Wait(2.2f);
                foreach (StatType type in new[] { StatType.Capacity, StatType.Damage, StatType.Speed, StatType.Range })
                {
                    StatType t = type;
                    ShowcaseBot.Do("BUY " + t, () => ShowcaseBot.Log("bought " + stats.TryUpgrade(t) + " scrap " + Wallet.Instance.Scrap));
                    ShowcaseBot.Wait(0.9f);
                }
                ShowcaseBot.Wait(1.5f);
                ShowcaseBot.Cut();
            }
            else if (shot == "new")
            {
                ShowcaseBot.Rec(900);
                ShowcaseBot.Collect(14f);
                ShowcaseBot.Cut();
            }
            else
            {
                ShowcaseBot.Log("unknown shot " + shot);
                ShowcaseDirector.TakeDone = true;
            }
        }
    }
}
