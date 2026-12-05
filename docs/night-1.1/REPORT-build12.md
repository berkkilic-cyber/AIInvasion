# Build 12 night report (1.1.0)

## Summary

- **Build 13 supersedes build 12** (archive `Builds/Robovore-13.xcarchive`). What changed, the Frenzy scrap factor that was chosen and why, and what was cut short are in "Build 13" at the end of this report. Where that section disagrees with the parts above (core packs, offers, Head Start, the "nothing to spend on at MAX" gap, the drones, the store screenshots), build 13 is right.
- **Build number 12**, version 1.1.0, bundle `com.bullgrinder.rogueai`, branch `v1.1`, one commit per part. Archive: `Builds/Robovore-12.xcarchive`, made 4 December 07:29 from the final prices, with the Ad-Free Pass name (item 26) in it.
- **Nothing was uploaded, submitted, published or pushed.** Ad unit IDs, the two existing product IDs, signing and bundle settings are untouched.
- **Purchasing is in the archive:** `UnityFramework` links `StoreKit.framework`, Unity IAP's code is in the build, and all ten product IDs are in it.
- **Parts A to G are all done.** Nothing was skipped. What could only be partly proven without a phone, a store or a dashboard is listed under "Partly done, skipped, not verified".
- **The economy was set twice.** Part A solved prices from a model. Two scripted games, played start to finish, then showed the game was still about half as long as you asked (final form in 88 minutes of play with every boost, 8 hours with none), so the middle three forms were raised by 1.65. On the final prices the every-boost game was played again and reached the final form in **2.2 hours of play, 3.4 hours with its 142 ads**; the no-boost game is projected at **14.3 hours** (not replayed). A player at 85% of the script's pace takes 4.0 and 16.9. The two ranges you gave cannot both be hit by one player, and why is explained with the tables. Both tables, the measured times and how to change the pace with one command are under "Scripted games and the final prices".
- **Your editor save** was backed up before the night (`docs/night-1.1/save-backup/`), checked on the final prices (Quadruped, levels 35/30/45/45, 11,693 scrap, 4 arms, 5 cores paid on load, no errors or warnings) and put back exactly as it was.
- **Three things only you can do before submitting:** create the eight new products in App Store Connect or switch off the ones you do not want (Part E); define the events in Event Manager (Part G, item 24); play it on a phone in the order under "What to test first on your phone".
- **One gap left open on purpose:** a War Machine with everything at MAX has nothing to spend scrap on. It is described, with the smallest fix, under "Never a point with nothing to spend on or aim for".

Where things are in this report: every decision made for you is listed at the end of its own part ("Decisions made for you in Part X") and, for the prices, under "Scripted games and the final prices". Product IDs, types and suggested prices: Part E. The full event list: Part G, item 24.

## Before the work order: changes already in build 12

- Evolve keeps levels as bought (nothing lifted for free); skipped upgrades are owed before the next Evolve.
- Speed and Damage price growth 1.08 -> 1.11.
- Supply drops sized per form and no longer scaled by the multiplier.
- "DON'T LOSE YOUR MULTIPLIER" popup: five seconds, GET xN (WATCH AD) or CANCEL, game paused under it.
- A boost left to run out starts the ad ladder again at its first step.

## Part A: economy

Done. The prices and times in item 4 are the first pass, solved from a model; the scripted games showed they were too low, and the prices in the build are the ones under "Scripted games and the final prices". Items 1 to 3 and 5 stand as written.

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
- All times in this part are from the model (bot gather rates x 0.6 for an average player). They did not survive the scripted games; see "Scripted games and the final prices".

## Part B: Frenzy Room

Done.

6. **Why level 12 in the final form.** The room's level was fixed the first time the robot came within 24 m of the door, and never looked at again until a clear. You walked past it early (a robot below level 14 gets the floor of 12) and it stayed there. New rule, in `FrenzyRoom.SettleLevel`: while nothing in the room has been destroyed, the level is set to one below the robot's every time the card comes up or the robot walks in; a room with a kill in it keeps its level; after a clear the next is the higher of (last + 1) and (robot - 1). Existing saves are put right by the same rule, with no migration step. Tested: a save with the room at 12 and a level 38 robot showed level 37 at the card.
7. Rewards are in full tanks of the robot's present form, so a clear is worth the same number of tanks at any level: clear 0.5 + golden crate 0.3 + boss 0.2 + two vaults 0.1 each = about 1.2 tanks.
8. "STAGE n" counts clears (stage 1 is the first room). Machines keep "LV n" on their tags. The pill reads "STAGE 2   14 LEFT". A save from before stages has cleared as many stages as it has clears.
9. Entry card: stage in the title, machines' level against yours, the verdict, machines left and boss, clear reward, "Clear it and it comes back one level stronger.", best stage cleared, the lost-scrap warning. New clear screen: "STAGE n CLEARED", what it paid, "NEXT: STAGE n+1  MACHINES LEVEL m", WATCH AD: x2 REWARD and CONTINUE. The pill no longer overlaps the log line (the log line now stops short of the widest pill). The old "BEST" label that overflowed is gone; best is its own line on the card.

Decisions: the x2 clear ad (Part E item 19) was built here with the clear screen, placement `frenzy_clear`. The frenzy events gained a `stage` parameter. Screenshots: `b12-frenzy-card.png`, `b12-frenzy-clear.png`, `b12-frenzy-inside.png`.

## Part C: memory cores

Done.

10. Memory cores are a second, permanent currency (`Memory.cs`). One per evolution, one for the first defeat of each boss, one per new Frenzy stage cleared. What has been paid is kept as flags and `Memory.Sync` pays whatever is owed once a second, so an existing save gets its cores for evolutions and bosses already done the first time it runs (the owner's editor save, a Quadruped, got 5 at once: 2 evolutions and 3 different bosses). ERASE PROGRESS does not touch cores, MEMORY levels or the flags, so a core cannot be earned twice by erasing.
11. The dock panel has two tabs, UPGRADES and MEMORY, once the first core is earned (a brand-new player sees the old single header until the first Evolve, about five minutes in). MEMORY shows the core count in its tab and the line "These stay with you forever."
12. MEMORY upgrades, five levels each at 1, 2, 3, 5, 8 cores (19 cores to max one):

| Upgrade | Per level | At level 5 |
|---|---|---|
| Scrap Sense | +10% scrap value (applied to the load when banked, before the multiplier) | +50% |
| Deep Tank | +10% capacity | +50% |
| Magnet | +10% pickup range | +50% |
| Overclock | +10% damage | +50% |
| Plating | +10% health | +50% |
| Weak Point | +15% damage into the weak point of vaults and bosses (from behind) | +75% |
| Head Start | a game that starts over begins with every stat 2 levels higher | level 10 |
| Fast Boot | Evolve costs 5% less | -25% |
| Salvage | +15% Frenzy rewards (clear, crate, boss, vaults) | +75% |
| 2nd Chance | one level only, 5 cores: one free revive in each Frenzy visit, load kept | |

Decisions made for you in Part C:
- "Second Chance ... at level 1 only" I read as: this upgrade has a single level. It costs 5 cores.
- Head Start has little use today because the game never restarts except by ERASE; I built it for ESCAPE (Part F), which will. Buying it lifts any stat that is still below the head-start level on the spot, so it is never a wasted purchase for a young robot.
- Scrap Sense multiplies the load's plain value, so it stacks with the scrap multiplier (x4 with Scrap Sense 5 banks x6). This is the one place something multiplies; adding it to the multiplier would have made a 50% upgrade worth only 12% to a boosted player.
- Deep Tank raises the tank, so everything sized in tanks (drops, Frenzy rewards, missions) grows with it.
- Total core supply without buying: 4 evolutions + 7 bosses + Frenzy stages (unlimited, one each) + one a day from the ad. Maxing everything costs 9 x 19 + 5 + 20 (drones) + 57 (drone upgrades) = 253 cores, so there is always something to aim for.
- New events: `core_earned` (source, amount, total), `memory_upgrade_bought` (upgrade, level, cores_spent), `drone_bought` (drones, cores_spent). The daily core ad uses placement `daily_core`.

Screenshot: `b12-memory-tab.png`.

## Part D: drones

Done.

13. Two identical drones in MEMORY: DRONE 1 for 5 cores, DRONE 2 for 15 (one tile that changes its name).
14. In play each drone hovers off one of the robot's shoulders, lifts loose scrap from just outside the robot's own ring and carries it in an open hopper; the heap in the hopper rises as it fills and takes the colour of the scrap's rank. The load bar has a second segment: "35 / 130" then "+ 4 / 40". Tank and hoppers bank together at the dock; the hoppers go with the load when the robot is destroyed (left at the crash site outside the Frenzy Room, lost inside it, the same as the tank). Drones have no colliders: they do not fight and nothing can hit them.
    - Pace: every piece the robot takes in earns each drone 10% of a pickup of its own (DRONE SPEED: +2% a level, 20% at level 5). With the tank full the drones carry on alone, slowly, until the hoppers are full too, so the hoppers really are extra capacity.
    - Hopper size: 15% of the tank each (POD SIZE: +3% a level, 30% at level 5).
    - They take ordinary floor scrap only; a guarded cache and a dropped load are left to the robot.
15. Away: the game stamps the time every 15 seconds and when it is put away. On the way back in, after ten minutes or more, each drone has found 1.5 minutes of unboosted play per hour away (`economy.awayMinutesPerHour` in balance.json; a supply crate is the game's "one minute of play"), up to 2 hours. The card reads "Your drones collected N scrap while you were away" around one big number, shows the drones, a bar of time out against the time they can stay out, and two buttons: WATCH AD: x2 +N (the big green one) and COLLECT +N. The game is paused under it. An ad closed early brings the card back; quitting with the card up keeps the scrap for next time. Placement `away_collect`, event `away_collected` (amount, hours, doubled).
16. MEMORY levels for drones, shown once a drone is owned: POD SIZE, DRONE SPEED (pickup speed; it also raises the away rate), AWAY HOURS (+1 hour a level, 7 hours at level 5).
17. One model, `ScrapDrone` (collection in `Art/RogueAI_Models_1.1.blend`, recipe in `docs/night-1.1/blender/rai_b12.py` and as the text block `rai_b12`): a quadcopter around an orange open hopper, built with the project's own builder and finish pass (panel lines, baked shading, the shared RAI materials). 1,016 triangles in six objects: the body, four rotors that spin, and the heap. Preview: `Art/Previews/ScrapDrone.png`.

Decisions made for you in Part D:
- Away size. Two drones for the full two hours bring 6 minutes of unboosted play (12 with the ad); at seven hours 21 minutes (42 with the ad). It is not multiplied by the scrap multiplier, like the supply crates. One number to change if you want it stronger.
- The away find is sized to the robot's form when the player comes back.
- "Pods lost with the load": outside the Frenzy Room the load is not lost today, it waits at the crash site, so the hoppers wait there with it.
- Your Blender had another project open (Overheat/robots.blend). I did not touch it: the model was built by a second Blender running in the background on this project's file.

Screenshots: `b12-drones-a.png`, `b12-away.png`.

## Part E: shop and ads

Done in code and tested in the editor (where there is no store: a purchase applies at once and the price reads TEST). Real purchases need the products created in App Store Connect and a TestFlight build.

18. New products, all through Unity IAP, each with its own switch in `Assets/RogueAI/Resources/Balance/balance.json` under `"shop"` (set one to `false` and the product is not asked of the store and never shown):

| Product ID | Type | What it is | In the pack | Suggested price | Switch |
|---|---|---|---|---|---|
| `com.bullgrinder.rogueai.doublescrap` | Non-consumable | Double Scrap: all scrap +1x forever | | $4.99 (tier 5) | `doubleScrap` |
| `com.bullgrinder.rogueai.cores_small` | Consumable | Core Chip | 10 cores | $1.99 (tier 2) | `coresSmall` |
| `com.bullgrinder.rogueai.cores_medium` | Consumable | Core Stack | 30 cores | $4.99 (tier 5) | `coresMedium` |
| `com.bullgrinder.rogueai.cores_large` | Consumable | Core Bank | 80 cores | $9.99 (tier 10) | `coresLarge` |
| `com.bullgrinder.rogueai.offer_hackedvacuum` | Non-consumable | Hacked Vacuum Pack | 2 h of scrap, golden crate, 3 cores | $1.99 (tier 2) | `offerHackedVacuum` |
| `com.bullgrinder.rogueai.offer_quadruped` | Non-consumable | Quadruped Pack | 2 h of scrap, golden crate, 5 cores | $3.99 (tier 4) | `offerQuadruped` |
| `com.bullgrinder.rogueai.offer_humanoid` | Non-consumable | Humanoid Pack | 2 h of scrap, golden crate, 8 cores | $6.99 (tier 7) | `offerHumanoid` |
| `com.bullgrinder.rogueai.vault` | Consumable | Scrap Vault | whatever it holds | $2.99 (tier 3) | `vault` |

The two existing IDs (`...removeads`, `...starterpack`) are unchanged.

- **Evolution offers.** At the moment the robot becomes a Hacked Vacuum, a Quadruped or a Humanoid a card comes up once: the pack's name, its three contents, GET IT with the store's price, NOT NOW. Dismissed, it sits at the top of the shop with a countdown for 24 hours, then it is gone. A save already past a form never sees that form's offer. "2 hours of scrap" is 120 times the game's minute of unboosted play at the robot's form when it is bought.
- **Scrap Vault.** A quarter of every load's plain value also goes into the vault when it is banked. It holds 90 minutes of unboosted play at the robot's present form, shows "107K / 351K" on a bar in the shop, and can be opened from one fifth full. Opening it pays the lot and empties it. About 70 minutes of play to the first opening, six hours to full.
- **Restore Purchases** (in SETTINGS, as before) brings back the Ad-Free Pass (Remove Ads in 1.0), Double Scrap, the Starter Pack and the three evolution offers. Core packs and the vault are consumables and are handed over only at the moment they are paid for.
- If the store cannot fetch the new IDs at all (not created, not approved), the shop asks once more for the two 1.0 products alone, so the Ad-Free Pass and the Starter Pack keep working whatever happens to the new ones.

19. Rewarded ad placements. Every one is optional, pays at once for Ad-Free Pass owners, and sends `reward_claimed` (placement, method):

| Placement | Where | Rule |
|---|---|---|
| `away_collect` | the away card, WATCH AD: x2 | every return of 10 minutes or more |
| `daily_core` | MEMORY tab and the shop, WATCH AD: +1 CORE | once a day (the device's date) |
| `frenzy_keep_load` | destroyed in the Frenzy Room with a load: WATCH AD: KEEP YOUR LOAD / LOSE IT | once per visit; the robot still goes back to the dock, with the load |
| `frenzy_clear` | the clear screen, WATCH AD: x2 REWARD | once per clear (built in Part B) |

Existing placements are unchanged: `boost`, `boost_keep`, `haul`, `revive`, `supply_flash`, `mission`.

20. Shop layout, top to bottom: any live one-time offer (highlighted, with its countdown), Starter Pack while it is on offer, Ad-Free Pass, Double Scrap, MEMORY CORES (three packs side by side, your core count, the day's free core), the Scrap Vault with its bar, CLOSE. Every price is the store's own text; "..." until the store has answered, and nothing can be bought while it reads "...".

Decisions made for you in Part E:
- Destroyed in the Frenzy Room, in this order: Second Chance if owned (free, on the spot), then the usual REVIVE HERE ad (once per outing, as in 1.0), then KEEP YOUR LOAD (once per visit).
- Core pack sizes 10 / 30 / 80 against a total of 253 cores to max everything; a first drone is 5.
- The Hacked Vacuum Pack's two hours of scrap is more than that whole form costs unboosted (45 minutes). I kept your "about 2 hours" for all three; if that feels like too much for the first one, `shop.offerScrapMinutes` is one number for all three (say so if you want it per form).
- The offers are non-consumables so that Restore can return them. On a new phone a restored offer pays its contents again once (the old save is gone with the old phone). ERASE PROGRESS does not clear the offers, so erasing cannot be used to collect their cores twice.
- The Starter Pack and Double Scrap overlap (the pack includes Double Scrap). The pack is hidden once Double Scrap is owned, as before.
- **Before you submit:** create the eight products in App Store Connect, or switch off the ones you do not create. A product that is on in the game and missing in the store shows "..." for ever.

Screenshots: `b12-shop.png`, `b12-offer.png`, `b12-keep-load.png`.

## Part F: the exit

Done, played in the editor.

21. **The door.** A sealed blast door stands in the middle of the Foundry's north wall, the far end of the lab, straight ahead of the Foundry gate behind the boss's ring. It is a new model built with the project's own Blender builder and materials (two pillars with hazard chevrons and red lamps, two ribbed leaves with interlocking teeth on the seam, a lock wheel with a bar out to each pillar, a status panel, the Foundry's orange on the lintel). 3,690 triangles, one static piece merged with the room like every other prop. A board leans back over it so the camera reads it: **EXIT TO FACTORY** in yellow, a red **LOCKED** plate, **REQUIRES: WAR MACHINE**, in the game's own font.
   - Walking up to it logs "Exit to the factory: locked. Requires: War Machine." (as a rank gate does), or, as a War Machine, "Exit to the factory: sealed. Escape is coming soon."
   - Nothing is behind it. It does not open for anyone yet.
   - At the dock, when fully evolved, the EVOLVE row reads **ESCAPE: coming soon**, "Factory exit sealed, for now", with a grey SOON button. (It read "EVOLVE / Fully evolved / MAX".)

Decisions made for you in Part F:
- "The far end of the lab" is the Foundry's north wall: it is the last room a player opens, and the door is the first thing seen through the Foundry gate.
- The model is 5.6 m wide and stands at 1.5 times that (8.4 m wide, 5.3 m to the top of the board) so it reads as the way out and the sign is legible on a phone. Four barrels that stood on that wall moved along it; nothing else in the Foundry changed.
- The sign's lettering is a 1024 x 256 picture drawn with the game's font, not live text: live 3D text in Unity draws through everything in front of it.
- The row keeps your exact wording, lower case and all. The title line got 6 points more height so the "g" is not cut (this helps every row).

New files: `Assets/RogueAI/Models/Props/ExitDoor.fbx`, `Resources/Models/Props/ExitDoor.prefab`, `Resources/Signs/ExitSign.png`, the builder in `docs/night-1.1/blender/rai_b12.py` (also saved in the project's .blend), preview `Art/Previews/ExitDoor.png`.

Screenshots: `b12-exit-door.png`, `b12-exit-door-warmachine.png`, `b12-escape-row.png`.

## Part G: submission items

Done, with one thing only you can check (item 23 on a real phone).

22. **TEST: ENEMY DENSITY is gone**: the row in SETTINGS, the saved test choice and the code that rebuilt the machines for it. The density is whatever `balance.json` names, which is "medium". Counted in play: 38 hostile machines. Screenshot: `b12-settings.png`.

23. **The 1.0.0 session with no gameRunning and no custom events.** I read the Analytics SDK (6.3.0) and the 1.0.0 code rather than guess:
   - Mid-session upload works. The SDK uploads what it has every 60 seconds while the game is on screen. The `transactionFailed` you saw at 16:52 is itself an event uploaded twelve minutes into that session.
   - `gameRunning` is not a steady heartbeat. The SDK records it once a minute **only if nothing else was recorded in that minute**. A player who buys an upgrade or is destroyed at least once a minute never produces one.
   - 1.0.0 sends four custom events, in camelCase: `upgradeBought` (stat, level, form), `armBought` (arms, form), `evolved` (form, formName), `unitDestroyed` (form, room, carried). An event that is not defined in Event Manager under exactly that name, with exactly those parameters, is thrown away by the service and never shows. If those four were not defined (or were defined under other names), the session looks exactly like yours: `sdkStart`, then nothing until the store's own `transactionFailed`, because the discarded events still silenced `gameRunning`.
   - So the most likely cause is on the dashboard, not in the app. **To do: define the events below in Event Manager before 1.1.0 goes out.** If you also want the players still on 1.0.0, define those four camelCase names as well.
   - Two real gaps I did find and fixed for 1.1:
     1. When the app goes to the background the SDK only writes the last events to disk and sends them at the next launch. A player who never comes back loses the end of the session. The game now uploads at once when it is put away (`Telemetry.Flush`, called from `PlayerHealth.OnApplicationPause`).
     2. If the service failed to start at launch (no network in that second), nothing was recorded for the whole session. It is now tried again every 30 seconds until it is up.
   - **Not verified:** nothing is ever sent from the editor, so I could not watch an upload happen. On your phone: play two minutes, put the app away, and look in the dashboard's Event Browser; the custom events should be there within a few minutes without reopening the game.

24. **Events.** Every name below is sent by build 12. Types are Event Manager's: String, Integer, Float, Boolean. All parameters optional = off (they are always sent), except `error_code`.

New in build 12:

| Event | Parameters |
|---|---|
| `core_earned` | `source` String (evolution, boss, frenzy_stage, daily_ad, purchase, offer), `amount` Integer, `total` Integer |
| `memory_upgrade_bought` | `upgrade` String (scrap_sense, deep_tank, magnet, overclock, plating, weak_point, head_start, fast_boot, salvage, second_chance, pod_size, pickup_speed, away_hours), `level` Integer, `cores_spent` Integer |
| `drone_bought` | `drones` Integer (1 or 2), `cores_spent` Integer |
| `away_collected` | `amount` Integer (scrap paid, after doubling), `hours` Float (one decimal), `doubled` Boolean |
| `offer_shown` | `product_id` String, `form` Integer |
| `offer_bought` | `product_id` String, `form` Integer |
| `vault_opened` | `amount` Integer |

Purchases, for all ten products (the two old and the eight new), told apart by `product_id`:

| Event | Parameters |
|---|---|
| `shop_opened` | none |
| `purchase_started` | `product_id` String |
| `purchase_completed` | `product_id` String |

`product_id` is one of: `com.bullgrinder.rogueai.removeads`, `.starterpack`, `.doublescrap`, `.cores_small`, `.cores_medium`, `.cores_large`, `.offer_hackedvacuum`, `.offer_quadruped`, `.offer_humanoid`, `.vault`. Real money is also reported by Unity IAP itself as the standard `transaction` and `transactionFailed` events; those need no definition.

Already in 1.1 before tonight (define these too if they are not there yet):

| Event | Parameters |
|---|---|
| `first_scrap_collected` | `seconds_played` Integer |
| `first_bank` | `seconds_played` Integer |
| `first_upgrade` | `seconds_played` Integer |
| `room_entered` | `room` String, `form` Integer |
| `upgrade_bought` | `stat` String, `level` Integer, `scrap_spent` Integer, `form` Integer |
| `arm_bought` | `arms` Integer, `scrap_spent` Integer, `form` Integer |
| `form_reached` | `form` Integer, `form_name` String, `minutes_played` Integer |
| `scrap_banked` | `amount` Integer, `run_seconds` Integer |
| `robot_destroyed` | `room` String, `destroyed_by` String, `scrap_lost` Integer, `form` Integer |
| `revive_used` | `used` Boolean, `method` String (ad, free, none), `offered` Boolean |
| `ad_offered` | `placement` String |
| `ad_watched` | `placement` String |
| `ad_skipped` | `placement` String, `reason` String (declined, expired, closed_early, load_failed), `error_code` Integer (optional: only with load_failed) |
| `reward_claimed` | `placement` String, `method` String (ad, free) |
| `boss_started` | `boss` String, `room` String, `robot_level` Integer, `form` Integer |
| `boss_defeated` | `boss` String, `room` String, `robot_level` Integer, `fight_seconds` Integer, `first` Boolean, `reward` Integer |
| `tough_target_destroyed` | `target` String, `room` String, `robot_level` Integer, `method` String (weak_point, damage), `reward` Integer |
| `guarded_scrap_taken` | `room` String, `robot_level` Integer, `guard_level` Integer, `guard_alive` Boolean |
| `mission_completed` | `mission` String, `kind` String (daily, goal), `reward` String |
| `mission_reward_doubled` | `mission` String, `method` String (ad, free) |
| `rating_card_shown` | `trigger` String (evolution, boss_defeat, mission_reward) |
| `rating_card_answer` | `answer` String (yes, not_really) |
| `rating_prompt_requested` | none |
| `rate_link_tapped` | none |
| `feedback_opened` | none |
| `frenzy_entered` | `level` Integer, `stage` Integer, `robot_level` Integer, `form` Integer, `boss` String, `visit` Integer, `machines_left` Integer |
| `frenzy_left` | `level` Integer, `stage` Integer, `robot_level` Integer, `reason` String (walked_out, destroyed), `kills` Integer, `machines_left` Integer, `seconds` Integer, `scrap_lost` Integer, `fps` Integer, `fps_low` Integer |
| `frenzy_cleared` | `level` Integer, `stage` Integer, `robot_level` Integer, `form` Integer, `boss` String, `visits` Integer, `seconds` Integer, `reward` Integer, `best_level` Integer, `fps` Integer, `fps_low` Integer |

`placement` is one of: boost, boost_keep, haul, revive, supply_flash, mission, away_collect, daily_core, frenzy_keep_load, frenzy_clear (and "preload" on `ad_skipped` when the ad kept ready in the background failed to load).

That is 38 custom events: 7 new tonight, 3 for purchases, 28 others. Sent by the SDK on its own, nothing to define: `sdkStart`, `clientDevice`, `gameStarted`, `newPlayer`, `gameRunning`, `gameEnded`, `transaction`, `transactionFailed`.

25. **Six screenshots**, 1284 x 2778, no debug UI, in `StoreScreenshots/1.1.0/`:

| File | Shows |
|---|---|
| `01-frenzy-boss.png` | the Frenzy Room boss fight: the Foreman with its health bar, two Enforcers, the War Machine and both drones |
| `02-vault.png` | a Data Vault under the beam, with its weak-point marker |
| `03-drones.png` | the Quadruped in the Server Hall with both drones' hoppers full ("+ 36 / 40") and scrap flying in |
| `04-memory.png` | the MEMORY tab at the dock |
| `05-missions.png` | the missions card |
| `06-foundry.png` | the War Machine in the Foundry, the sealed exit door behind the fight |

Decisions made for you in Part G:
- The shots were staged in the editor (time slowed, levels and hoppers set by hand) so each one shows its subject clearly; nothing was drawn on them afterwards. `05-missions.png` reads "WAR MACHINE LV 38", a level a real War Machine is past; say if you want it retaken.
- No texts or frames were added to the shots; they are plain game screens at the size you asked for.
- A small safety change in the Frenzy Room: a room with no level on record now always takes the robot's level, even if a stale state says a fight is under way (this could only come from an interrupted save; I hit it in my own test state).

Small-phone check (640 x 1136, the smallest iPhone screen): UPGRADES with the ESCAPE row, MEMORY with all fourteen tiles, missions, shop and settings all fit with nothing clipped or overlapping. Large phone (1284 x 2778): the six shots above.

## Item 26: Remove Ads is now the Ad-Free Pass

Done after the night's parts, in the same build 12.

- The shop row reads **AD-FREE PASS** with the line **"No ads. Every ad reward free."** The purchase message reads "Purchased: AD-FREE PASS." Those were the only two places the game showed the old name; nothing else in the game named it.
- The product ID is still `com.bullgrinder.rogueai.removeads`, the save key is unchanged, and Restore Purchases returns it as before. A 1.0 owner of Remove Ads owns the pass.
- **Behaviour with the pass, checked in the code and in play:** nothing pays out or starts by itself. Every reward still has its button, with CLAIM in place of WATCH AD (multiplier boost, the keep popup, bonus haul, supply crate, flash crate, revive, KEEP YOUR LOAD, x2 on the Frenzy clear, x2 on the away card, the daily core). A boost still lasts five minutes, still climbs one step per tap and still runs out; tested: buying the pass started no boost, one tap gave x1.5 for 5:00 with no ad.
- **One thing to know, left as it was:** with the pass a finished mission has a single button, CLAIM x2, that pays the reward and its double in one tap. Without the pass it is two taps (CLAIM, then x2 AD). It is still a tap for the reward and no ad, so I did not split it into two taps. You confirmed this afterwards: keep one tap.
- **For you to do:** the name players see on the App Store's purchase sheet comes from App Store Connect (the product's display name and description), not from the game. Change it there to match.
- Screenshots: `b12-shop-adfree-small.png` (640 x 1136, not owned), `b12-shop-adfree-owned.png`. The line is shorter than the one it replaced, so it fits wherever that did. No new errors or warnings.

## Scripted games and the final prices

A script played the game from an empty save twice, start to finish, on the Part A prices: once with Double Scrap and every ad the game offered, once with nothing. Then I set the final prices from what it measured. Logs: `docs/night-1.1/economy/run-boosted-b12.log`, `run-unboosted-b12.log`.

### What the script does, and its limits

It walks to the nearest scrap of its own rank, fights machines of its rank that are at most two levels above it, keeps clear of bosses and wardens, goes home when the tank is full or health is under 40%, and at the dock buys the cheapest level first, an arm when it is cheap, and Evolve the moment it opens. It never enters the Frenzy Room and never stands still. With every boost it also takes every multiplier ad (and the keep popup), every supply crate and flash crate, every bonus haul, every mission doubling and the daily core.

- The Mac's screen was locked all night, so the editor ran at about 10 frames a second with game time at x3.2. Steering was coarser than a thumb's. All times below are **game minutes**, not the minutes the runs took (37 minutes and 2 h 34 min).
- An ad in the editor is a 1.5 second stand-in. Where a column says "with ads" I added 30 seconds for each ad the script took.
- It is one player, an efficient one. It is not an average of anybody.

### Measured, on the Part A prices

| Form | Every boost | No boost |
|---|---|---|
| Vacuum Unit | 0.4 min | 1.9 min |
| Hacked Vacuum | 4.0 min | 17.2 min |
| Quadruped | 16.0 min | 109.5 min |
| Humanoid | 67.7 min | 354.6 min |
| **Reached the final form** | **88.1 min of play** (98 ads: 2 h 17 min with them) | **483.1 min (8.1 h)** |
| Destroyed | 0 times | 2 times |
| War Machine income, first minutes | 187,000 scrap a minute | 17,400 scrap a minute |

Ads the every-boost game took before the final form: 28 multiplier, 21 supply crates, 23 flash crates, 14 bonus hauls, 11 mission doublings, 1 daily core.

**So the Part A prices missed both of your ranges.** The model behind them was right about the first forms and wrong about the Humanoid, where the robot earns twice what the model assumed. Two things the runs showed that the model did not have:

- **Late in a form, income is what the lab respawns.** A robot that stays in a form for hours empties the standing scrap and then lives on respawning machines. The no-boost game fell from 31,600 scrap a minute early in the Humanoid to about 18,000 for its last three hours.
- **Every boost is worth more than x4.** At the same levels the every-boost game banked 5.7 times what the no-boost one did late in the Humanoid, and more as a War Machine. My reading (not measured source by source): the rewards that are not multiplied (the bonus haul above all, then crates and flash crates) are sized in tanks, and late in the game one tank is several minutes of unboosted income. That is good for "reasons to watch ads"; it also means the two players are further apart than your two ranges assume (5.5 times in play time, 3.5 times once the ads' own time is counted).

### Final prices (in the build)

Each of the three middle forms now costs the scripted player 1.65 times the scrap it did. The Vacuum Unit is untouched (the first two minutes should stay quick). Your Evolve to War Machine stays 1,420,000.

| | Part A (measured above) | **Final** |
|---|---|---|
| Form multiplier | 0.28, 2.24, 8, 17.75, 11.42 | **0.28, 4.32, 20.02, 29.76, 13.7** |
| Evolve | 120, 12,600, 781,000, 1,420,000 | **120, 20,000, 1,000,000, 1,420,000** |
| Growth per level | unchanged | Capacity, Range 1.18, 1.18, 1.18, 1.05, 1.03; Speed, Damage 1.11, 1.11, 1.11, 1.11, 1.06 |

| Form | First level (Capacity / Range / Speed / Damage) | Last level | Evolve | Scrap the scripted player spends in it |
|---|---|---|---|---|
| Vacuum Unit | 2 / 3 / 1 / 2 | 9 / 11 / 3 / 4 | 120 | 329 |
| Hacked Vacuum | 158 / 203 / 49 / 74 | 1,606 / 2,065 / 211 / 317 | 20,000 | 32,325 (was 19,598) |
| Quadruped | 8,782 / 11,292 / 1,088 / 1,632 | 203,878 / 262,129 / 7,902 / 11,853 | 1,000,000 | 1,900,307 (was 1,151,582) |
| Humanoid | 357,620 / 459,797 / 13,038 / 19,558 | 708,062 / 910,366 / 56,202 / 84,302 | 1,420,000 | 13,609,198 (was 8,247,621) |
| War Machine | 342,254 / 440,041 / 28,718 / 43,078 | 600,144 / 771,614 / 86,890 / 130,335 | | 32,480,494 to MAX (was 24,983,686) |

### Time table 1: a player using every boost (Double Scrap and every ad)

Measured: the script played this game on the final prices (`economy/run-boosted-final-b12.log`).

| Form | Play | Ads taken | With ads at 30 s each |
|---|---|---|---|
| Vacuum Unit | 0.5 min | 8 | 4.5 min |
| Hacked Vacuum | 5.4 min | 10 | 10 min |
| Quadruped | 35.6 min | 36 | 54 min |
| Humanoid | 93.2 min | 88 | 2 h 17 min |
| **Reach the final form** | **134.6 min (2.2 h)** | **142** | **3.4 h** |
| War Machine, everything MAX | + 2.9 h (30.5 million scrap left at 177,000 a minute) | | + about 4.2 h |

Destroyed once (a Crusher in the Quadruped form; revived with an ad).

### Time table 2: a player using no boost

Projected from the measured no-boost game (not replayed: it is four to five hours of editor time).

| Form | Scripted player |
|---|---|
| Vacuum Unit | 2 min |
| Hacked Vacuum | 26 min |
| Quadruped | 3.1 h |
| Humanoid | 10.8 h |
| **Reach the final form** | **14.3 h** |
| War Machine, everything MAX | + about 31 h |

How table 2 was made: the measured time in each form, plus the extra scrap the form now costs divided by the rate the script was banking in the last 40% of that form (`economy/measured.py`). The same method put the every-boost game at 2.5 h of play; played for real it took 2.2 h, with single forms off by up to a third in either direction (see "Check run" below). Read table 2 as 13 to 15 hours.

The same two numbers for players slower than the script:

| Pace against the script | Every boost, with ads | No boost |
|---|---|---|
| the script itself | 3.4 h | 14.3 h |
| 90% | 3.8 h | 15.9 h |
| 85% | 4.0 h | 16.9 h |
| 70% | 4.9 h | 20.5 h |
| 60% | 5.7 h | 23.9 h |

Decisions made for you here:
- **Whose 4 to 5 hours.** Your ranges do not say how good the player is, and the price that fits depends on it entirely. I aimed at a player a little slower than the script. Where it landed: with no boost the script and anyone down to 90% of its pace are inside 12 to 16 hours; with every boost the script itself is under your range (3.4 h) and players at 70 to 85% of its pace are inside it. My reason for not aiming at a slow player: by my rough estimate your own 55 minutes on build 11 is about what the script would have done there, so you play close to its pace; and since late income is limited by respawn, an attentive player cannot be far below it either.
- **"Hours of play" with every boost includes watching the ads**, as your 55 minutes did. In pure play the every-boost game is 2.5 h.
- **The two ranges cannot both be met by one player.** 12 to 16 against 4 to 5 is about 3 to 1; the game as built is about 4 to 1 (14.3 h against 3.4 h). Prices move both together. I left the every-boost player a little under its range and the no-boost one inside its own, rather than push the no-boost player past 16 hours or weaken the bonus haul and the crates, which you asked for as they are. **This is the one call in the report I would ask you to look at first:** if the every-boost time matters more to you, a higher K lengthens both (see the command below); if you would rather close the gap between the two players, the bonus haul is the reward to shrink. **You decided afterwards: keep the prices as they are.**
- **Evolve to Humanoid is 1,000,000, not 781,000 x 1.65.** Scaled it would have passed your 1,420,000 for the War Machine. The Quadruped's upgrades carry the rest, which also shortens the stretch where the no-boost player has nothing to buy and only saves for Evolve (it was 76 of the 109 minutes).
- **The War Machine's levels went up by a fifth** (multiplier 11.42 to 13.7) so they do not fall too far under the Humanoid's dearer ones. Its first Capacity level is still about half the price of the Humanoid's last, as before it was two thirds.
- **An unboosted War Machine needs about 31 hours more to MAX everything.** That is the tail you asked for after "nothing to spend on", but it is long. One number if you want it shorter: the last value of `formCostMultiplier` (13.7; at 11.42 it is about 27 hours).
- The other rewards (crates, flash crates, bonus haul, missions, Frenzy, the vault, the packs' "2 hours of scrap") are sized in tanks or in minutes of collecting, not in prices, so none of them needed re-sizing for this pass.

**To change the pace yourself:** `python3 docs/night-1.1/economy/measured.py docs/night-1.1/economy/run-boosted-b12.log docs/night-1.1/economy/run-unboosted-b12.log K 120,20000,1000000,1420000 1.2` prints the multipliers and both projected times for any K (tonight's K is 1.65). For reference, as projected: K 1.5 gives 3.6 h and 12.9 h; K 1.7 gives 4.1 h and 14.8 h; K 2.0 gives 4.8 h and 17.7 h. The every-boost game came in about an eighth under its projection when played (3.4 h against 3.9 h at tonight's K), so take an eighth off the first number of each pair. Put the printed multipliers into `economy.formCostMultiplier` in `balance.json`; nothing else changes and saves are not affected.

### Check run on the final prices

After the final prices went into the build, the every-boost game was played again from an empty save (`economy/run-boosted-final-b12.log`, 49 minutes of editor time at x2.9).

| Form | Projected | Played |
|---|---|---|
| Vacuum Unit | 0.4 min | 0.5 min |
| Hacked Vacuum | 6.1 min | 5.4 min |
| Quadruped | 26.2 min | 35.6 min |
| Humanoid | 118.6 min | 93.2 min |
| Reach the final form | 151.3 min, 168 ads, 3.9 h with ads | **134.6 min, 142 ads, 3.4 h with ads** |

- The total came out 11% under the projection. The Quadruped took a third longer than projected (the robot was destroyed once and spent longer saving for the 1,000,000 Evolve), the Humanoid a fifth less. Two games by the same script differ by this much; none of the numbers in this report is better than about 15% either way.
- Compared with the same game on the Part A prices: 88.1 minutes then, 134.6 now (x1.53 in play time for x1.65 in scrap).
- The prices were **not** changed again after this run. The archive holds the prices this run was played on.

## Quality checks

### Never a point with nothing to spend on or aim for

Walked through form by form, on the final prices:

| Stage | Scrap goes on | Cores go on | What to aim for |
|---|---|---|---|
| Vacuum Unit (first minutes) | upgrades, first arm, Evolve | none yet | the first Evolve; the first missions |
| Hacked Vacuum | upgrades, arm, Evolve | first MEMORY levels (the tab opens with the first core) | Server Hall gate, first boss, the one-time pack, daily missions |
| Quadruped | upgrades, last arm, Evolve | MEMORY, the first drone (5 cores) | Hangar, bosses, Frenzy stages (a core for each new stage), the vault filling |
| Humanoid | upgrades, Evolve (1,420,000) | MEMORY, second drone, drone levels | Foundry, the last bosses, higher Frenzy stages |
| War Machine, not maxed | 80 levels in four stats (about 32 million scrap from the moment of the last Evolve) | the same | MAX on every row, the Frenzy best stage, the sealed exit |
| War Machine, everything MAX | **nothing** (see below) | MEMORY until all 253 cores are spent | Frenzy stages without end (one core each), the daily core, ESCAPE |

- Cores never run out of uses before the player runs out of cores: evolutions and bosses give 11 in a whole game, everything in MEMORY costs 253. After the last boss the supply is one core per new Frenzy stage and one a day from the ad (or the packs), so MEMORY outlasts the scrap game by weeks.
- **The one gap I found and did not close:** a War Machine with every stat at MAX has no use for scrap. Collecting still feeds the Frenzy Room and the missions, but the multiplier ad, Double Scrap, the supply crates and the vault lose their point at that moment. With tonight's prices that moment is many hours later than the 55 minutes of build 11 (see the tables above), and cores give a reason to keep playing past it, but the scrap itself is dead. I did not build a sink for it: it is a new system you did not ask for, and it could not be compiled or tested while the scripted games held the editor. The smallest fix, if you want one before ESCAPE exists: a last row at the dock for a maxed War Machine, "FORGE A CORE", that turns a large, rising amount of scrap into one memory core. It keeps every scrap ad and Double Scrap useful for ever and needs no new art.
- Head Start (MEMORY) buys nothing useful today for a robot past its first levels; it waits for ESCAPE. Noted in Part C.

### Console, saves

- Console after the last compile and after both scripted games: 0 errors. Three warnings, all there before tonight (AdNetwork CS0618, RobotVisuals CS0219, PrototypeBootstrap CS0618).
- Prices live in `balance.json`; a save stores levels, not scrap spent, so changing prices cannot damage a save.

## Partly done, skipped, not verified

Nothing in the work order was skipped. What is only partly proven:

| What | State | Why |
|---|---|---|
| Real purchases (Part E) | built, tested with the editor's stand-in store | the eight new products do not exist in App Store Connect yet; a real purchase needs them and a TestFlight build |
| Real ads on the four new placements (Part E) | built, tested with the editor's placeholder ad | the rule is that I never tap a live ad |
| Analytics upload when the app is put away (item 23) | built, not seen working | nothing is sent from the editor; needs a phone and the dashboard |
| The 1.0.0 missing events (item 23) | diagnosed from the SDK's code, not proven | the likely cause is on the dashboard (events not defined), which I cannot see |
| Scripted games | both played start to end at the first-pass prices; the every-boost game played again on the final prices; the no-boost game on the final prices is scaled from its measured run, not replayed | a no-boost game on the final prices is four to five hours of editor time |
| Speed of the scripted games | about 10 frames a second, game time x3.2 | the Mac's screen was locked, and Unity slows an editor that is not in front. Movement and steering were coarser than on a phone; the measured times are in game minutes |
| A use for scrap after everything is MAX | found, not built | see "Never a point with nothing to spend on" |
| `05-missions.png` | reads "WAR MACHINE LV 38" | staged shot; say if you want it retaken |

## What to test first on your phone

1. **Your save.** Open the game on the phone that has your 1.0 or build 11 progress. Form, levels, scrap and arms must be as you left them; within a second the MEMORY tab appears at the dock with the cores owed for the evolutions and bosses you already have.
2. **The Frenzy Room card** on that same save: the machines should be one level below your robot, not level 12, and the card should say STAGE.
3. **Purchases, in the sandbox.** Create the eight products first (table in Part E). In the shop every price must be the store's own text, none left at "...". Buy Double Scrap: the pill reads SCRAP x2 at once. Buy a core pack: the count goes up. Then SETTINGS, Restore Purchases, on a second install.
4. **The ad ladder with Double Scrap:** x2.5, x3, x3.5, x4, then REFILL; let it run out and take the five-second popup once.
5. **The new ad placements, one each:** the away card (put the game away for ten minutes with a drone owned), the daily core, KEEP YOUR LOAD in the Frenzy Room, x2 REWARD on the clear screen.
6. **Drones:** buy DRONE 1 for 5 cores, watch the hopper fill and the second segment of the load bar, bank at the dock.
7. **Pace.** Start a fresh game with every boost and note the minute you become a Quadruped and a Humanoid. Compare with the "scripted player" column of the final table; the rule under that table turns the difference into one multiplication if you want it longer or shorter.
8. **Analytics:** play two minutes, put the app away, look in the Event Browser a few minutes later without reopening the game.
9. **The exit door** at the far end of the Foundry and the ESCAPE row at the dock as a War Machine.

## Build 13

Six changes and the drone's new look, on top of build 12. Nothing uploaded, submitted, published or pushed; ad unit IDs, the two existing product IDs, signing and bundle settings untouched.

### The archive

- `Builds/Robovore-13.xcarchive`, made 4 December from the committed code: version 1.1.0, build 13, bundle `com.bullgrinder.rogueai`. Not uploaded.
- **Purchasing is in it:** `UnityFramework` links `StoreKit.framework`, Unity IAP's code is in the build, and all ten product IDs are in it.
- The balance file inside the archive holds `dropFactor` 1.1, core packs 5/15/40, offer minutes 30/60/120 and the forge price 2,500,000 x1.15.

### What was done

1. **FORGE A CORE.** A War Machine with all four stats and its arms at MAX gets one more dock row, between ARMS and ESCAPE. It turns scrap into one memory core: 2,500,000 for the first, x1.15 for each one after, rounded to 10,000 (`economy.forgeCost`, `economy.forgeGrowth`). The row shows how many were forged, greys out when scrap is short, and sends `core_earned` with source `forge`. Seen in the editor: the row appears only for a maxed War Machine, seven rows fit on the smallest screen, three forges went 2.50M, 2.87M, 3.31M.

   | Forge | Price | Forge | Price |
   |---|---|---|---|
   | 1st | 2.50M | 10th | 8.79M |
   | 2nd | 2.87M | 15th | 17.69M |
   | 3rd | 3.31M | 20th | 35.58M |
   | 5th | 4.37M | 30th | 143.9M |

2. **Head Start is hidden** from the MEMORY tab until ESCAPE exists (13 tiles now). A save that bought it gets the cores back the first time the game runs: 1, 2, 3, 5, 8 for the levels bought. Checked on a staged save (level 3 gave back 6, key removed).
3. **Evolution offers** hold 30, 60 and 120 minutes of unboosted collecting at the robot's present form (`shop.offerScrapMinutes`); the cards say "about 30 minutes / an hour / 2 hours of collecting". At a Quadruped's rate: 145,800 / 291,600 / 583,200.
4. **Core packs** hold 5, 15 and 40 cores (`shop.coresInPack`). Product IDs and prices unchanged.
5. **Store screenshots.** All six in `StoreScreenshots/1.1.0/` were retaken at 1284x2778, not only 01, 05 and 06: 02 also read "LV 38", 03 showed the old drones and 04 showed the Head Start tile. Every one now shows a War Machine at LV 72 (stats 72/70/74/72) and no machine in its white hit-flash.
6. **Golden Frenzy scrap.** Every piece a Frenzy Room machine drops is worth `frenzy.dropFactor` times a piece of its rank and is drawn in the golden colour. It is carried load: banked at the dock with the multiplier, lost if the robot is destroyed inside (both checked). The entry card carries a golden line for it. **The factor in the build is 1.1, not 2**; see below.
7. **The drones** look like war drones: dark armour with hazard stripes, armour skirts, rotors in guard rings, a missile pod with two red warheads on each flank. Same asset names, so nothing else changed; the old model is in git history.

### The Frenzy factor: 2 was far too rich, 1.1 is in the build

The build 12 script never entered the Frenzy Room, so it could not measure this. I taught it to use the room (enter when healthy and nearly empty, fight, leave below half health, bank, take the x2 clear ad) and played the every-boost game from an empty save at each factor. Logs and the script are in `docs/night-1.1/economy/` (`run-boost-frenzy-*-b13*.log`, `bot-frenzy-b13.cs`).

| Game | Hacked Vacuum | Quadruped | Humanoid | Final form |
|---|---|---|---|---|
| Build 12 script, never in the room | 0.5 min | 5.9 | 41.5 | 134.6 |
| Room used, factor 1 (no golden bonus) | 0.5 | 7.1 | 42.7 | **138.2** |
| Room used, factor 2 (double) | 0.5 | 4.2 | 23.8 | **76.7** |
| Room used, factor 1.1 | 0.6 | 7.2 | 38.6 | stopped at minute 54 |

- **Double scrap cut the game by 44%** (138.2 to 76.7 minutes), far over the 10% allowed. A third of all scrap banked in that game (5.06 of 15.60 million) was the golden bonus, and the earlier upgrades it paid for compounded.
- **I chose 1.1.** Scaling from the two finished games, 1.1 should shorten the game by about 7%, 1.15 by about 11% and 1.2 by about 14%. The card then reads "Machines here drop 10% richer scrap." (the line "Machines here drop double scrap." is still in the code and comes back if the factor is set to 2).
- **The 1.1 game was not played to the end.** It was stopped at minute 54 to save time. Up to there it matched the estimate: Humanoid at 38.6 minutes against 42.7 at factor 1, 9.6% sooner. The final-form time at 1.1 is an estimate, about 128 minutes.
- Two games by the same script differ by up to about 15%, so a 10% limit is at the edge of what one game each can show. The factor-1 robot was destroyed three times, the factor-2 robot never.
- The room itself does not speed the game up: with the room and no bonus the script took 138.2 minutes, without the room 134.6.
- The script spends close to half its time in the room (60 of 138 minutes), more than most players will, so these numbers are the upper end of what the bonus can do.
- At 1.1 a piece worth 1 rounds to no bonus. That only touches plain rank-1 pieces (the room of a Vacuum Unit); rank-2 pieces go from 8 to 9, rank-4 from 240 to 264.
- If you would rather keep "double" as the promise, the other lever is the room, not the factor: a cooldown between visits, or golden scrap only from the boss and the vaults. Not built.

### Decisions made for you

- Forge: starting price, growth, rounding and a cap of 1,000,000,000; the forged count survives ERASE PROGRESS, like the cores, so the price never falls back.
- Head Start refund is silent, and levels it already lifted stay.
- Offers are sized at the form the robot is in when the card opens.
- The golden colour is #FFCC26; it sits close to the orange of rank-4 scrap.
- All six screenshots retaken instead of three.

### Not done, or cut short

| What | State |
|---|---|
| Full game at factor 1.1 | stopped at minute 54 of about 128; see above |
| `03-drones.png` | retaken but plain: the robot and both drones in the Server Hall with the scrap already collected. Say if you want a livelier one |
| `06-foundry.png` | the door sign in the shot still reads "REQUIRES: WAR MACHINE" although the bar says War Machine; the level was staged, not played |
| Core counts in App Store Connect | if the three core packs' names or descriptions there say 10, 30 or 80, change them to 5, 15 and 40 |
| Report pictures | `b13-forge-row.png` and `b13-frenzy-card.png` in `docs/night-1.1/` were taken before the last wording changes and were left out of the commit |

### Your editor save

You played in the editor between my steps during this work (cores, sessions and MEMORY purchases had moved on), so I took a new copy of your save after that session and put that one back at the end: Quadruped, 124,006 scrap, 19 cores. The 19 includes the Head Start refund.

### What to test first on your phone

1. A save with Head Start bought: the tile is gone and the cores are back.
2. The Frenzy Room card: the golden line, then golden pieces on the floor, banked at the dock.
3. The shop: +5, +15, +40 on the core packs; the three offer cards and their minutes.
4. FORGE A CORE needs a maxed War Machine, so it will not show on a normal save for a long time.

## After build 13: guns (in the project, not in the build 13 archive)

The gun pods (every extra arm that is not a Humanoid hand) and the War Machine's cannon now fire bullets instead of holding a beam. The spark, torch, plasma, laser and cutter are still beams.

- **Pods**: a three-round burst per attack, orange tracers, each bullet a third of the attack's damage.
- **Cannon**: one fat purple shell per attack, with a deeper shot sound.
- Every shot has a muzzle flash, a brass shell thrown out of the side, recoil on the arm, and sparks where the bullet lands. Bullets follow a target that moves.
- **Damage per second is unchanged.** An attack's damage is split over its bullets, and all of them land before the next attack (at most 0.4 s of the 0.5 s). Measured in the editor on four targets with one arm each:

| Robot | Arm | Weapon | Damage dealt | Attacks |
|---|---|---|---|---|
| Quadruped, 30.2 s | 0 | plasma beam | 12,626.00 | 59 |
| | 1, 2, 3 | gun pods | 12,625.99 each | 59 |
| War Machine, 20.0 s | 0 | cannon | 19,149.00 | 39 |
| | 1 | laser beam | 19,149.00 | 39 |
| | 2 | cutter beam | 19,149.00 | 39 |
| | 3 | gun pod | 19,149.00 | 39 |

- Picture: `docs/night-1.1/guns-war-machine.png` (pod tracers in flight, the cannon shell leaving the barrel).
- Not done: no new archive, so build 13 does not have this. Store screenshots 01 and 05 still show the cannon's old purple beam. Not tried on a phone; the shot sound was not judged by ear.
- Your editor save was copied before the test and put back after it (79 keys, none differ).

