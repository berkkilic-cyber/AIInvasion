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

## Part C: memory cores

Done.

10. Memory cores are a second, permanent currency (`Memory.cs`). One per evolution, one for the first defeat of each boss, one per new Frenzy stage cleared. What has been paid is kept as flags and `Memory.Sync` pays whatever is owed once a second, so an existing save gets its cores for evolutions and bosses already done the first time it runs (the owner's editor save, a Quadruped, got 6 at once: 2 evolutions and 4 bosses). ERASE PROGRESS does not touch cores, MEMORY levels or the flags, so a core cannot be earned twice by erasing.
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
- **Restore Purchases** (in SETTINGS, as before) brings back Remove Ads, Double Scrap, the Starter Pack and the three evolution offers. Core packs and the vault are consumables and are handed over only at the moment they are paid for.
- If the store cannot fetch the new IDs at all (not created, not approved), the shop asks once more for the two 1.0 products alone, so Remove Ads and the Starter Pack keep working whatever happens to the new ones.

19. Rewarded ad placements. Every one is optional, pays at once for Remove Ads owners, and sends `reward_claimed` (placement, method):

| Placement | Where | Rule |
|---|---|---|
| `away_collect` | the away card, WATCH AD: x2 | every return of 10 minutes or more |
| `daily_core` | MEMORY tab and the shop, WATCH AD: +1 CORE | once a day (the device's date) |
| `frenzy_keep_load` | destroyed in the Frenzy Room with a load: WATCH AD: KEEP YOUR LOAD / LOSE IT | once per visit; the robot still goes back to the dock, with the load |
| `frenzy_clear` | the clear screen, WATCH AD: x2 REWARD | once per clear (built in Part B) |

Existing placements are unchanged: `boost`, `boost_keep`, `haul`, `revive`, `supply_flash`, `mission`.

20. Shop layout, top to bottom: any live one-time offer (highlighted, with its countdown), Starter Pack while it is on offer, Remove Ads, Double Scrap, MEMORY CORES (three packs side by side, your core count, the day's free core), the Scrap Vault with its bar, CLOSE. Every price is the store's own text; "..." until the store has answered, and nothing can be bought while it reads "...".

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
