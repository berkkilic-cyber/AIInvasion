# Build 12 night report (1.1.0)

Working notes, filled in part by part. The summary at the top is written last.

## Before the work order: changes already in build 12

- Evolve keeps levels as bought (nothing lifted for free); skipped upgrades are owed before the next Evolve.
- Speed and Damage price growth 1.08 -> 1.11.
- Supply drops sized per form and no longer scaled by the multiplier.
- "DON'T LOSE YOUR MULTIPLIER" popup: five seconds, GET xN (WATCH AD) or CANCEL, game paused under it.
- A boost left to run out starts the ad ladder again at its first step.

## Part A: economy

Done.

1. Multipliers add. Total = 1 + Double Scrap (+1) + ad boost. Code: `Ads.Multiplier`, `Shop.Bonus`.
2. Ladder steps +0.5, +1, +1.5, +2: x1.5, x2, x2.5, x3 without Double Scrap; x2.5, x3, x3.5, x4 with it.
3. HUD pill shows the live total ("SCRAP x3.5  4:12"; with Double Scrap and no boost it shows "SCRAP x2").
   Dock button: "WATCH AD: x2.5 > x3", "REFILL" at the top step. The keep popup says "GET x3.5".
4. Prices re-solved with the model (`docs/night-1.1/economy/retune13.py`), unboosted:

| Form | Build 11 target | Build 12 unboosted (x1) | x3 | x4 |
|---|---|---|---|---|
| Vacuum Unit | 5 min | 5 min | 2 min | 1 min |
| Hacked Vacuum | 30 min | 45 min | 15 min | 11 min |
| Quadruped | 90 min | 3.25 h | 65 min | 49 min |
| Humanoid | 4 h | 11.9 h | 4.0 h | 3.0 h |
| **Reach the final form** | 6.1 h | **16.0 h** | 5.3 h | **4.0 h** |
| War Machine (max everything) | 10 h | 20 h | 6.7 h | 5 h |

Prices:

| | Build 11 | Build 12 |
|---|---|---|
| Capacity, Range growth per form | 1.18, 1.18, 1.18, 1.16, 1.06 | 1.18, 1.18, 1.18, 1.05, 1.03 |
| Speed, Damage growth per form | 1.08 x5 | 1.11, 1.11, 1.11, 1.11, 1.06 |
| Form multiplier | 0.28, 1.6, 4, 4, 1.37 | 0.28, 2.24, 8, 17.75, 11.42 |
| Evolve | 120, 8,900, 404,000, 1,210,000 | 120, 12,600, 781,000, 1,420,000 |

Price of the last level in each form (Capacity / Range / Speed / Damage):
Vacuum 9 / 11 / 3 / 4; Hacked 833 / 1,071 / 110 / 164; Quadruped 81,470 / 104,747 / 3,158 / 4,736;
Humanoid 422,315 / 542,977 / 33,521 / 50,281; War Machine 500,266 / 643,199 / 72,430 / 108,644.

5. Other rewards re-sized:
   - Supply pad crate: about one minute of unboosted play per form (`economy.dropTanks` 3, 0.8, 0.25, 0.2, 0.2 tanks); golden x2; flash offer 0.7 of it. Not multiplied.
   - Haul ad: was "double the banked amount" (multiplier included). Now "BONUS HAUL": the load once more at its plain value, offered at most every four minutes.
   - Frenzy: clear 0.5 tank, golden crate 0.3 tank, boss 0.2, each vault 0.1: about 1.2 tanks a clear (was about 6).
   - Missions: left as they were (0.3 to 1 tank, a few a day, never multiplied).

Decisions made for you in Part A:
- The two ranges only just fit together: x4 against x1 is a ratio of 4, and 16 h / 4 = 4 h. I put the unboosted player at the top of the range (16 h) so the fully boosted one lands at 4 h. Every extra reward (drops, bonus haul, Frenzy) pushes a perfect ad-watcher slightly under 4 h; a real player misses boosts, so I kept the extras small rather than remove them.
- The Evolve to War Machine stays at your 1,420,000; the Humanoid upgrades carry the rest of the time.
- The War Machine form is 20 h unboosted so that prices do not fall below the Humanoid's. The first War Machine levels are still about a third cheaper than the last Humanoid ones, then pass them.
- All times are from the model (bot gather rates x 0.6 for an average player). See "Measured runs" for the scripted games.

## Part B: Frenzy Room

Done.

6. **Why level 12 in the final form.** The room's level was fixed the first time the robot came within 24 m of the door, and never looked at again until a clear. You walked past it early (a robot below level 14 gets the floor of 12) and it stayed there. New rule, in `FrenzyRoom.SettleLevel`: while nothing in the room has been destroyed, the level is set to one below the robot's every time the card comes up or the robot walks in; a room with a kill in it keeps its level; after a clear the next is the higher of (last + 1) and (robot - 1). Existing saves are put right by the same rule, with no migration step. Tested: a save with the room at 12 and a level 38 robot showed level 37 at the card.
7. Rewards are in full tanks of the robot's present form, so a clear is worth the same number of tanks at any level: clear 0.5 + golden crate 0.3 + boss 0.2 + two vaults 0.1 each = about 1.2 tanks.
8. "STAGE n" counts clears (stage 1 is the first room). Machines keep "LV n" on their tags. The pill reads "STAGE 2   14 LEFT". A save from before stages has cleared as many stages as it has clears.
9. Entry card: stage in the title, machines' level against yours, the verdict, machines left and boss, clear reward, "Clear it and it comes back one level stronger.", best stage cleared, the lost-scrap warning. New clear screen: "STAGE n CLEARED", what it paid, "NEXT: STAGE n+1  MACHINES LEVEL m", WATCH AD: x2 REWARD and CONTINUE. The pill no longer overlaps the log line (the log line now stops short of the widest pill). The old "BEST" label that overflowed is gone; best is its own line on the card.

Decisions: the x2 clear ad (Part E item 19) was built here with the clear screen, placement `frenzy_clear`. The frenzy events gained a `stage` parameter. Screenshots: `b12-frenzy-card.png`, `b12-frenzy-clear.png`, `b12-frenzy-inside.png`.
