# Report: factory part 1, the sector framework and save split (1.3)

Branch `factory`, on top of `story-logs`. Nothing archived, uploaded or submitted. Stopped here for your review before part 2.

## What changed

**Save split.** Each sector has its own scrap, upgrade levels (Capacity, Range, Speed, Damage, Arms), form, form base, evolve progress, boss counters, vaults, guarded caches, Frenzy Room level, best and state, and drone storage. The lab keeps its existing keys, so old saves are untouched. Sector N stores the same things under `rogueai.sN.` (for example `rogueai.s2.scrap`). Everything in your "global" list stays on the existing keys and is shared: memory cores and MEMORY upgrades, drones and their levels, purchases, streak, missions, story logs, settings, notifications, ratings and analytics flags.

**Sectors class.** Current sector (`rogueai.sector`), unlocked sectors, `EnterFactory()` (the open exit door calls it when `story.factoryAvailable` is true; it unlocks the factory and travels there), `Travel(int)` (saves, closes the books of the sector being left, then reloads the map behind the loading screen), the per-sector form names from Strings, levels, play minutes, and the cleared bonus.

**Travel.** The dock's last row in the lab becomes FACTORY once the door is open, and a TRAVEL list opens from the dock once a second sector is unlocked: "LAB, Humanoid LV 54, GO" and "FACTORY, Hacked Forklift LV 0, HERE". In the factory the last row reads "EXIT: MILITARY BASE · coming soon".

**Drones and away income** are stamped when you leave a sector, so they work for the sector you were in.

**Cleared bonus.** Each finished sector (final form reached) gives +25% scrap in every sector (`sectors.clearedBonusPercent`). It adds to the same bonus as the streak (`Streak.Bonus`), so it stacks with it the same way, and MEMORY shows it as a percentage.

**Head Start is on sale** (`Memory.HeadStartOnSale = true`) and now applies when a new sector starts.

**Placeholder map.** The factory is the lab map with a warm orange tint, as the brief allows. The robot uses the lab's models with the factory's form names until the art parts.

## Head Start: what it gives and whether the costs make sense

Five levels at 1, 2, 3, 5 and 8 cores (19 in all). Each level starts every stat 2 levels higher, so max Head Start starts a sector at level 10 in every stat. Level 10 is the first form's cap. So a maxed Head Start skips the whole Hacked Forklift stage: the player arrives ready to evolve to Loader as soon as they have the scrap.

My view: the costs are fine for levels 1 to 3 (start at 6). Level 5 for 19 cores is cheap for what it skips, since a player at the lab's exit has earned many more cores than that. Two options for you: keep it (a fast first few minutes feels good after the lab), or cap Head Start at 3 levels so the first form is never skipped. I have not changed it.

## New analytics events (define these in the Unity dashboard)

| event | params |
|---|---|
| `sector_entered` | `sector` (int), `first` (bool), `form_in_lab` (int), `play_minutes` (int) |
| `sector_form_reached` | `sector` (int), `form` (int), `minutes_in_sector` (int) |
| `sector_boss_defeated` | `sector` (int), `boss` (string), `first` (bool), `robot_level` (int) |
| `sector_travel` | `from` (int), `to` (int) |

No parameters were added to existing events. In the lab the old `form_reached` and `boss_defeated` still send as before; outside the lab the new sector events send instead.

## Screenshots

- Arriving in the factory (fresh save, scrap 0, tinted map): `factory-arrive.png`
- The TRAVEL list at the factory's dock: `factory-travel.png`
- Back in the lab, the save as it was (scrap, Humanoid LV 54): `factory-back-to-lab.png`

## Tests

47 of 47 EditMode tests pass in the editor: the 42 from story logs plus 5 new SectorTests (the lab keeps its old keys, the factory has keys of its own, travelling back and forth keeps both sectors, each finished sector adds the same bonus, every sector has its names and five forms).

Played in the editor: the lab on this branch loads the existing save unchanged; the door's `EnterFactory()` travels to a fresh factory; TRAVEL back to the lab returns the lab save as it was.

## Decisions for you to check

1. The cleared bonus stacks with the streak bonus (both are added together, then multiply scrap).
2. Evolution offers (the paid ones) only show in the lab for now.
3. The factory entry door is not built yet. The way back to the lab is TRAVEL at the dock. The lab's exit door, seen from inside the factory map, stays shut and is the military base exit. Both get proper doors with the factory map in part 2.
4. `story.factoryAvailable` is true on this branch, so the door goes to the factory. It stays false on `story-logs`.
5. The in-app store connects once and is reused when the map reloads, so travelling does not reconnect it.
6. The zone names on the top bar still read the lab's ("ASSEMBLY LAB") in the factory. They come with the factory map in part 2.
7. The Head Start step (2 levels per level) is a number in code from 1.0, not in balance.json. I left it there.

## What I couldn't do

- No real purchase or IAP flow was tested across a travel.
- Away income across a travel was not measured on a phone (only in the editor over a minute or two).
- Performance numbers are for part 2, when the factory map exists.

## Phone test checklist

1. Install over 1.2 (or the story-logs build): the lab loads exactly as before.
2. As a War Machine, open the exit door: after the lines you go to the factory. Scrap is 0, the robot is a Hacked Forklift, the map is tinted.
3. Play a little, go to the dock: TRAVEL lists both sectors with form and level. GO to the lab: lab scrap, level and form are as you left them.
4. Leave the app in the factory for a while: away income and drones pay into the factory, not the lab.
5. Buy Head Start in MEMORY, then reach a new sector on a fresh test save: the stats start at the Head Start level.
6. Finish a sector (final form): MEMORY shows the +25% bonus, and scrap is higher in both sectors.
