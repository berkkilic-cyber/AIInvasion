# Decisions applied: drops, Double Scrap, storage cap, notifications, test environment, tracking answer

Status: built, compiled (device-only code included), 27 of 27 tests pass, committed on v1.1. Not pushed, no build made. Not tried on a phone.

## 1. Supply drops

`supplyDrop.windowMinutes` 4, `supplyDrop.maxGoalShare` 0.08 (balance file and code default).

| Stage | Best 4 min | Floor (2 tanks) | Cap (8%) | Drop pays | Share of evolution | Drops to evolve |
|---|---|---|---|---|---|---|
| Early: Hacked Vacuum | 4,280 | 608 | 1,600 | 1,600 (capped) | 8.0% | 13 |
| Middle: Quadruped | 40,800 | 25,920 | 80,000 | 40,800 | 4.1% | 25 |
| Late: Humanoid | 92,000 | 100,800 | 113,600 | 100,800 (the floor) | 7.1% | 15 |

Golden crate twice that, flash offer 0.7 of it. With Double Scrap every figure doubles (see 2).

**Free or ad?** Both the pad crate and the flash offer are behind a rewarded ad. Neither is free, except for a player who owns the Ad-Free Pass, who claims both with a tap.

**Scrap per hour from drops, for an Ad-Free Pass owner who takes every one** (an upper bound; for everyone else it is the same scrap for about 28 ads an hour):

- Pad: one crate every 240 s after the last was taken, 15 an hour. Half are plain, a fifth golden (twice), three in ten a surge (no scrap): 13.5 plain crates' worth an hour.
- Flash: one about every 230 s (150 to 270 s apart, shown 20 s), 15.6 an hour. 65% pay scrap, at 0.7: 7.1 plain crates' worth an hour.
- Together about 20.6 plain crates' worth an hour.

| Stage | From drops, per hour | From play, per hour | Drops against play |
|---|---|---|---|
| Early | 33,000 | 64,200 | 51% |
| Middle | 841,000 | 612,000 | 137% |
| Late | 2,080,000 | 1,380,000 | 150% |

**This is high.** In the middle and late game a player who takes every drop gets more from drops than from playing. Each drop is inside the 3 to 8% target; it is the number of them that adds up (about 20 an hour). Not changed. The levers, if you want it lower: the pad's 240 s wait, the flash offer's 150 to 270 s, or `floorTanks`.

## 2. Double Scrap

| Scrap source | Doubled? |
|---|---|
| Scrap collected and banked at the dock | Yes (was already) |
| Drone scrap, in play and away | Yes (new) |
| Pad crate and flash offer | Yes (new) |
| Mission rewards | Yes (new) |
| Frenzy Room: machines, clear reward, golden crate | Yes (new) |
| Prizes for destroying machines and bosses | Yes (new) |
| Bonus haul (the second load for an ad) | Yes (new) |
| Comeback gift (notifications) | Yes (new) |
| The golden crate that comes with a shop offer | Yes (new) |
| Scrap bought with money: scrap packs, the Starter Pack's scrap, evolution offers, the Scrap Vault | **No** |

Because bought scrap is not doubled, "Double scrap from everything, forever" would not be true. Both lines now read, from the strings table (`shop.double.detail`, `shop.starter.detail`):

- Double Scrap: **Double all scrap you earn, forever**
- Starter Pack: **Double all scrap you earn, forever  +12K scrap** (the amount changes with progress)

Things to know:

- At the dock Double Scrap adds to the ad boost as before (x2, and x2.5 with a +0.5 boost running). Everywhere else it is a plain x2.
- Scrap already sitting in the drone storage when the player buys is not doubled; what the drones bring from then on is.
- A drop is doubled after the 8% cap, so a Double Scrap owner's drop is up to 16% of an evolution. They also earn the evolution twice as fast, so in minutes of play it is the same drop. The record behind the drop leaves Double Scrap out, so it is not counted twice.

## 3. Drone storage cap

`drones.maxStorageGoalShare` 0.35. Capacity is the hours of one drone's work, but never more than 35% of the next evolution's price. 0 turns it off.

| Stage | Next evolution | Cap (35%) | No upgrades | All drone upgrades at 5 |
|---|---|---|---|---|
| Early: Hacked Vacuum | 20,000 | 7,000 | 7,000 (capped from 9,000) | 7,000 (capped from 66,000) |
| Middle: Quadruped | 1,000,000 | 350,000 | 90,000 | 350,000 (capped from 660,000) |
| Late: Humanoid | 1,420,000 | 497,000 | 207,000 | 497,000 (capped from 1,518,000) |

Things to know:

- With everything at 5 the storage is at the cap in all three stages, so for that player the STORAGE upgrade no longer adds anything. Its line still says it adds storage time.
- A fully upgraded drone fills the capped storage fast: about 35 minutes early, under 3 hours in the middle, under 2 hours late (one drone; half that with two). Double Scrap halves it again, because the cap does not move.
- A storage already holding more than the new cap keeps what it has.

## 4. Notifications

`notifications.frenzyHours` 0: the Frenzy Room notification is no longer scheduled. The others are unchanged.

## 5. Test purchases

Analytics now starts in the Unity environment `development` for anything that is not a store install (the editor, an Xcode install, TestFlight, a debug build) and in `production` for App Store installs. Sandbox purchases and test play stop counting as real players and revenue.

**What you need to create in the Unity dashboard:** one environment named exactly `development` (lower case). Unity Cloud, the Robovore project, Environments, Create environment. Nothing else. `production` exists already. If the name does not exist, analytics does not start on test installs (the game runs as normal, and nothing reaches production).

## 6. Tracking prompt

`att_answer` is sent once per install with `status`: authorized, denied or restricted. The answer is kept until analytics is running (it starts after consent) and then sent.

## Tests

27 EditMode tests, all pass. New: the storage cap (4 cases and the shipped value); the shipped drop config and the three stages above; the earnings record leaves Double Scrap out; both shop lines are in the strings table and neither says "+1x".

## Not verified

- Nothing here was tried on a phone. The tracking answer and the environment only run on a device.
- Double Scrap was checked by compiling and by tests of the sums, not by buying it in a running game.

## 7. Drops made rarer, and their waits kept across launches (added after the above)

The "This is high" note in section 1 is answered here. Drop sizes are unchanged.

In the balance file, section `supplyDrop`: `padWaitSeconds` 720 (was 240), `flashMinGapSeconds` 600 and `flashMaxGapSeconds` 900 (were 150 and 270), `padFirstSeconds` 60, `flashFirstMinSeconds` 150 and `flashFirstMaxSeconds` 270 (as before).

- The pad's wait and the flash offer's gap now hold across launches. What is left of the wait carries over, counted in real time while the app is closed. The short first wait (60 s for the pad, 150 to 270 s for the flash offer) applies only when the whole wait has already passed.
- Inside a session the waits run on the game's clock, as before. That clock stops during an ad, a pause and the "keep the boost" prompt, so no drop timer advances while an ad is on screen.
- A phone clock set back never makes a wait longer than one full interval. A clock set forward does shorten it; nothing guards against that.

| Stage | Drop pays | Share of evolution | From drops per hour | From play per hour | Drops against play |
|---|---|---|---|---|---|
| Early: Hacked Vacuum | 1,600 | 8.0% | 10,600 | 64,200 | 17% |
| Middle: Quadruped | 40,800 | 4.1% | 270,000 | 612,000 | 44% |
| Late: Humanoid | 100,800 | 7.1% | 668,000 | 1,380,000 | 48% |

For a player who takes every drop: 5 pad crates and about 4.7 flash offers an hour, about 10 rewarded ads (was about 31).

Tests: 30 EditMode tests, all pass. New: the shipped intervals; the wait carries over a launch; relaunching at any moments cannot produce crates faster than the interval (200 random runs of 20 crates).
