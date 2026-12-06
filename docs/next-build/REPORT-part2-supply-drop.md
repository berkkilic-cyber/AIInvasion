# Part 2: supply drop rewards scale with progress

Status: built, tested in the editor, committed on v1.1. Not pushed, no build made. Not tried on a phone.

## The formula before

- A scrap crate on the pad paid `economy.dropTanks[form]` full tanks: 3, 0.8, 0.25, 0.2, 0.2 by form. A full tank is the robot's capacity times the value of the best scrap it can collect. Least 25 scrap.
- 20% of pad crates were golden (twice the scrap), 30% a power surge (x3 damage for a minute), the rest plain scrap.
- The flash offer at the edge of the screen paid 0.7 of a pad crate (35% of them a surge instead).
- Scrap Sense, Double Scrap and the ad boost did not multiply it.

**Frequency** (unchanged): the pad's first crate lands 60 s after launch, the next 240 s after each one is claimed (a crate waits until it is taken). A flash offer appears every 150 to 270 s and stays 20 s.
**Daily cap** (unchanged): there is none.

## Before, at three stages

Mid-form levels, no MEMORY upgrades. Scrap per minute is from the unboosted scripted game of build 12.

| Stage | Player, scrap/min | Next evolution | Full tank | Drop paid | Share of evolution |
|---|---|---|---|---|---|
| Early: Hacked Vacuum, level 17 | 1,070 | 20,000 | 304 | 243 | 1.2% |
| Middle: Quadruped, level 35 | 10,200 | 1,000,000 | 12,960 | 3,240 | 0.3% |
| Late: Humanoid, level 52 | 23,000 | 1,420,000 | 50,400 | 10,080 | 0.7% |

So a drop was worth 14 to 26 seconds of play. That is the "5k when I need 750k".

## The formula now

A scrap crate pays **the scrap the player earned in their best 10 minutes in a row of recent play**, and never less than **2 full tanks**. Both are in `balance.json`, section `supplyDrop` (`windowMinutes`, `floorTanks`).

- "Earned" is the player's own income: loads banked at the dock (with whatever multiplier was running) and boss and vault prizes. Gifts are left out (drops, missions, Frenzy rewards, drone storage), so a drop cannot inflate the next drop.
- "Recent" is the last 60 minutes of active play (`historyMinutes`), counted in game time, so a paused game or a closed app adds nothing. It is kept between sessions.
- Golden crate still twice, flash offer still 0.7, surge unchanged. Frequency and cap untouched.
- The card and the button show the amount that will be paid. It is fixed when you tap, so what you earn during the ad does not change it.
- The shop's offers and the Frenzy Room still size their own crates in tanks, as before. Only the pad and the flash offer changed.

## After, at the same three stages

Best 10 minutes taken as ten minutes at the stage's average rate.

| Stage | Best 10 min | Floor (2 tanks) | Drop pays | Share of evolution | Drops to evolve | In the 3 to 8% target? |
|---|---|---|---|---|---|---|
| Early: Hacked Vacuum | 10,700 | 608 | 10,700 | 53% | 2 | **No, far over** |
| Middle: Quadruped | 102,000 | 25,920 | 102,000 | 10.2% | 10 | **No, over** |
| Late: Humanoid | 230,000 | 100,800 | 230,000 | 16.2% | 7 | **No, over** |

A golden crate (one pad crate in five) doubles these; a flash crate is 0.7 of them.

**All three stages are over the target**, with the numbers you gave. Ten minutes of play is simply more than 8% of an evolution: the Hacked Vacuum's whole form is 17 minutes long, the Humanoid earns its evolution in about an hour.

Checked in the editor on your save (Humanoid, Deep Tank and Fast Boot bought): tank 60,480, evolution 1,065,000. With nothing earned yet the card read "+120K SCRAP" (the floor); after 150,000 was banked it read "+150K SCRAP", flash 105,000, golden 300,000.

## What I would change (not changed; your call)

No single window fits all three stages: 3 to 8% is 0.6 to 1.5 minutes of play early, 3 to 8 minutes in the middle, 2 to 5 minutes late. Two config values get every stage inside the target:

- `windowMinutes`: 4
- `maxGoalShare`: 0.08 (a cap I added, off at 0: a drop never pays more than this share of the next evolution; the floor still applies)

| Stage | Drop pays | Share | Drops to evolve |
|---|---|---|---|
| Early | 1,600 (capped) | 8% | 13 |
| Middle | 40,800 | 4.1% | 25 |
| Late | 100,800 (the floor) | 7.1% | 15 |

One more thing to know: for a player with Deep Tank and Fast Boot the **floor alone** is over the target late on (your save: 120,960 is 11.4% of 1,065,000). Lower `floorTanks` to 1.5 if that matters.

## Analytics

- `supply_drop_offered`: `kind` (pad, flash), `reward` (scrap, golden, surge), `amount`, `form`.
- `supply_drop_claimed`: the same fields, with the amount paid.
- The existing `ad_offered` / `ad_watched` / `ad_skipped` for these placements are still sent.

## Tests

`Assets/RogueAI/Editor/Tests/DropTests.cs`, 7 tests, all pass (16 of 16 with the drone tests): the best window is the best run of minutes; a short history pays what there is; the best ten minutes pay; never less than the floor in tanks; the cap is off at 0 and never beats the floor; the record survives being saved; every drop line is in the strings table.

## Not done, or not verified

- The card was checked by reading its text in a running game, not by a screenshot (the welcome-back card was in front of it).
- The "best 10 minutes" in the tables is the average rate times ten. A real player's best stretch will be somewhat higher than their average.
- Not tried on a phone.
