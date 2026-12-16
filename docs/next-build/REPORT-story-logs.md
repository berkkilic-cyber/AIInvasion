# Report: story logs and the escape door (1.3)

Branch `story-logs` (from v1.2). Nothing archived, uploaded or submitted.

## What changed

**Logs.** Fourteen short logs unlock as the player plays. Each one shows in the log line under the top bar with a green NEW LOG tag for 7 s, on a dark backing so it reads over the floor. If a panel or card is open, or the streak toast is up, the log waits and shows after it closes. Logs never overlap: they queue with a 1.5 s gap. Each log unlocks once per save, ever (keys `rogueai.story.log.<id>`).

**Old saves.** On the first launch of 1.3, every log whose trigger is already met unlocks silently, then one line shows: "Memory recovered: N logs. Check LOGS." An old save is spotted by the existing scrap, form or play-time keys, so a brand new player gets the boot log instead.

**Triggers.** All from balance.json `story.logs` (id, trigger, value), so logs can be added or reordered without code. Trigger types: `boot`, `form` (form index reached), `boss` (boss name, uses `Balance.BossDefeats`), `cores` (memory cores earned), `exit`. The boot log waits for the tracking and consent prompts plus `story.bootDelaySeconds` (3 s).

**LOGS list.** A LOGS 10/14 button at the right of the upgrade panel's header, so it is there from the first log whether or not MEMORY is open yet. A red dot while there is an unread log. The list is a drag-to-scroll card in the game's style. Found logs show title and text; locked ones show "???" and a hint ("Defeat the Chiller").

**Exit door.** A War Machine walking up to the exit door gets "EXIT UNSEALED. Leave the lab?" with OPEN and NOT YET, instead of the old line. NOT YET hides it until you walk away and come back. OPEN plays the door, then the `exit` log, then the three lines `story.exit.1` to `.3`, then "The factory is being built. Next update." The door stays open after relaunch (`rogueai.story.exit_open`). The dock row now reads "FACTORY: next update". Head Start stays off sale.

**How the door opens (you asked me to say which).** The door model is one merged mesh: its two leaves cannot move apart. So it is neither the leaf slide nor a fade. The whole blast door and its sign sink into the floor over 1.5 s (`story.doorOpenSeconds`) with dust and the evolve sound, and a steel doorway with hazard stripes, a green light and a dark way out is left behind. The door's collider stays, so the robot can't walk into the opening; there is nothing behind it until the factory.

## Screenshots

- NEW LOG toast: `story-new-log.png`
- LOGS list, top and bottom (locked slots): `story-logs-list.png`, `story-logs-list-locked.png`
- Door card: `story-door-card.png`
- Door after it opens: `story-door-open.png` (close up), `story-door-open-game.png` (game camera)

All are taken in the editor at the iPhone portrait size.

## New analytics events (define these in the Unity dashboard)

| event | params |
|---|---|
| `story_log_unlocked` | `log` (string), `count` (int), `form` (int), `backfill` (bool) |
| `exit_opened` | `form` (int), `play_minutes` (int) |

A backfilled save sends one `story_log_unlocked` per log with `backfill = true`. Events that can't be sent yet (before consent) are kept and retried.

## Files

New: `Scripts/Story.cs`, `Scripts/StoryLogic.cs`, `Scripts/ExitDoor.cs`, `Editor/Tests/StoryTests.cs` (and their .meta files).
Changed: `Balance/balance.json` (story section), `Strings/en.txt` (all story, card and dock text), `Scripts/Balance.cs`, `Scripts/Hud.cs`, `Scripts/PrototypeBootstrap.cs`, `Scripts/StaticMerge.cs` (skips the door so it can move), `Scripts/Sectors.cs` (empty `EnterFactory()`), `Scripts/Telemetry.cs`.

## Tests

42 of 42 EditMode tests pass in the editor: the 34 old ones and 8 new StoryTests (each trigger unlocks once, backfill is silent with one summary line, the queue shows one at a time and waits while blocked, the door card only for a War Machine and not while open or opening, the exit stays open, the factory flag is false).

## What I couldn't do, or what to look at

- I could not play a real save up to War Machine in the editor, so the card and the door were shown by putting the robot at the door and raising the card from code. The OPEN tap itself and the phone feel need your test (checklist below).
- Text that floats over the world, like the "+309K SCRAP" label, still draws on top of a log. It is the same for the old log line. I left it.
- Testing on my side changed the editor's save (scrap, the door is now open there). I will put your editor save back from the backup I took before testing.

## Phone test checklist

1. Old save: install over 1.2. After the prompts you see "Memory recovered: N logs. Check LOGS." and no toast flood. LOGS shows the right count with a red dot.
2. Open LOGS: found logs have text, locked ones show ??? and a hint. Drag scrolls. CLOSE works. The dot goes away.
3. Fresh install (or Settings, Erase Progress): about 3 s after the prompts the boot log shows with the NEW LOG tag for about 7 s.
4. Evolve, or beat a boss for the first time, with the shop open: the log waits until the shop closes.
5. As a Humanoid at the exit door: the old "Requires War Machine" line, no card.
6. As a War Machine at the exit door: the card. NOT YET closes it. Walk away and back: it shows again.
7. OPEN: the door sinks with dust and sound, then the exit log, three lines, and "The factory is being built. Next update."
8. Kill and relaunch the app: the door is still open, no card, and the dock row reads "FACTORY: next update".
9. Text: nothing cut off on your phone, in the toast, the list or the card.
