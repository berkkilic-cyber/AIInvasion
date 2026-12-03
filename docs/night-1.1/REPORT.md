# Night report: Robovore 1.0.1 and 1.1

> **Superseded in part.** The section "Before TestFlight (1.1.0, builds 7 to 10)" at the end of
> this file records what changed after this report: rank 4 scrap is 240 (not 600), the
> Core Guardian pays 160,000, the Slag Vault 30,000, the gate rule is 12 m, and the HUD,
> camera, rating flow and ad loading are new. Where the two disagree, that section and
> `docs/design-1.1.md` are right.

Branch `v1.1`, six commits on top of `56db3b2`, nothing pushed, nothing uploaded.
Design note with every number: `docs/design-1.1.md`.

## Finished

**Part 1 (1.0.1)**
- `Builds/Robovore-6.xcarchive` is version 1.0.1 build 6, made from the 1.0.1 commit
  (`267fedb`) with Unity Purchasing confirmed inside. It is open in Xcode's Organizer,
  ready for you to upload. It contains no 1.1 work.
- Six screenshots, 1284x2778, in `StoreScreenshots/1.0.1/` (`01-fight.png` to
  `06-supply-drop.png`).

**Part 2 (1.1)**, all on `v1.1`
- Level gap rule: robot level in the status line, level tags over machines (white,
  yellow, red with a warning sign), damage cut by the gap, one "too strong" log line.
- Bosses: seven, one per room except the Assembly Lab, with a health bar and a reward.
- Tough targets: four vaults with a weak point behind and a red strike zone in front.
- Guarded scrap: four caches worth 4x, each with a Warden.
- New machines: Scuttler, Bulwark, plus the Foundry's Slagger, Arc Caster, Smelter and
  Ore Cart.
- New room: the Foundry, rank 4, behind a gate off the Prototype Hangar.
- Missions: 3 dailies from a pool of 13, 17 goals, a MISSIONS button with a count badge,
  claim with one tap, the same reward again for a rewarded ad.
- Six new statistics events through the existing consent path.
- 17 new models built in Blender with the project's own generator and materials.

## Not verified

Everything was tested in the editor only. Nothing has run on a phone.

- **Frame rate.** The editor was in the background all night and Unity caps it at about
  10 fps there, so I have no real frame rate. What I could measure is the render load per
  room: the Foundry is the lightest room (497 batches, 82k triangles), against the dock
  (873, 147k) and the Workshop (1,035, 139k). The whole map now holds about 247k
  triangles in meshes, of which about 74k are new in 1.1 (40k in the Foundry, 34k of new
  machines in the old rooms). Please check the Workshop and the Server Hall on your phone.
- **Only the Foreman was fought to the end** (it paid its 60 scrap and was counted as a
  first defeat), and one vault, the Strongbox, cracked from behind. The other six bosses
  were seen starting a fight or not at all. The 25% repeat payout and the 5 minute return
  were not watched.
- **Guarded scrap**: all 10 pieces of the Main Corridor cache were picked up and counted.
  The refill timer was not watched.
- **Bulwark's front armour**: built, not watched in play.
- **The Foundry is still punishing.** After fix 16, a level 48 Humanoid stepping through
  the gate drew three machines and lost 1,900 of 4,452 health in about 4.5 seconds. That
  is in line with how the Hangar treats a new Quadruped in 1.0, but please judge it
  yourself. Standing at the shut gate as a Quadruped, nothing inside reacted (checked).
- **The boss bar hiding once you walk 14 m away** compiled cleanly but was not replayed.
- **Missions**: claim and ad-doubling worked in the editor with the placeholder ad
  (227 -> 252 -> 277 scrap). A real rewarded ad, the midnight change of dailies and the
  Remove Ads "CLAIM x2" path were not tested.
- **Small phone**: one capture at a short aspect ratio (`06-foundry-small-phone.png`). The
  HUD is laid out on a fixed 430-wide virtual screen, so widths do not change between
  phones, only the height. I did not get an exact iPhone SE size out of the Game view.
- **Erase Progress** (editor only) now also clears boss and mission keys; not tested.

## Skipped, and why

- **Version bump to 1.1.0.** Your plan says to do it after the 1.0.1 upload. The project
  still says 1.0.1.
- **A 1.1 archive.** Not asked for; I only built it unsigned to measure its size.
- **Anything needing your accounts**: upload, App Store Connect, analytics dashboard.
- **Assembly Lab boss.** Left out on purpose (see decisions).

## Decisions I made for you

1. Build 6 was made from build 5's Xcode project at the 1.0.1 commit, rather than a new
   Unity export.
2. Blender had `Overheat/BlenderSource/robots.blend` open. I worked in a copy of this
   project's model file, `Art/RogueAI_Models_1.1.blend` (the original
   `Art/RogueAI_Models.blend` is untouched), and reopened `robots.blend` at the end.
3. Seven bosses, none in the Assembly Lab, so the first room stays calm. The plan said one
   per existing room.
4. The robot's level is the average of its four stat levels.
5. Boss and vault rewards go straight into the wallet (they cannot be lost on the way
   home). Bosses pay 25% on repeat kills and come back after 5 minutes.
6. A vault's weak point is its back: x4 damage that ignores the level gap. That is the
   "by skill" route; out-levelling it is the "by gear" route.
7. The Foundry needs rank 4, so it opens for the Humanoid and stays useful for the War
   Machine. Its gate is a real barrier, unlike the coloured doors elsewhere.
8. A rank 4 piece is worth 600. Side effect to check: anything sized to "a full tank"
   (supply crates, the haul offer, mission rewards) is now about 5x bigger for a Humanoid
   or War Machine than in 1.0, because their best scrap went from 120 to 600 a piece.
9. Two prototype rigs on the Hangar's north wall moved 2.5 m apart to clear the gate.
10. A Strongbox vault stands in the Assembly Lab and one Sweeper always stands about 9 m
    from the dock, so there is something to fight in the first minute.
11. When a room is too full, the spawner now places a machine with 60% of the usual
    spacing instead of leaving it out. In 1.0 a few machines silently failed to appear;
    now all of them do, so old rooms are a little busier.
12. Missions reward scrap as a share of a full tank (0.25 to 1), the same yardstick as
    supply crates. Goals an existing player has already passed (evolutions, an extra arm)
    are claimable at once: your editor save had four waiting.
13. `mission_completed` is sent when the reward is claimed.
14. Remove Ads owners get mission rewards doubled with no ad ("CLAIM x2").
15. The MISSIONS button sits under the goal bar on the right; the surge pill moved down
    one row to make room.
16. After the first Foundry test I cut Slaggers from 5 to 3 and the aggro range of the
    Slagger (8 -> 6), Arc Caster (8.5 -> 7) and Core Guardian (8 -> 6, leash 12 -> 10):
    stepping through the gate drew five machines at once and killed a Humanoid in seconds.
17. I committed `Art/RogueAI_Models_1.1.blend` (4 MB) and the preview sheets, as the
    original model file is in git too.

## The numbers

**Level gap** (machine level minus robot level): 0-2 100%, 3-5 70%, 6-9 40%, 10-14 15%,
15+ 5% of the robot's damage. Yellow tag from 3, red from 10.

**Bosses**

| Boss | Room | Lv | Health | Hit | Reward |
|---|---|---|---|---|---|
| Foreman | Workshop | 8 | 400 | 9 | 60 |
| Forklift | Storage | 10 | 700 | 10 | 90 |
| Gatekeeper | Main Corridor | 12 | 700 | 13 | 140 |
| Mainframe | Server Hall | 22 | 3,000 | 18 | 1,500 |
| Chiller | Cooling Plant | 25 | 3,600 | 20 | 2,200 |
| Prototype Zero | Prototype Hangar | 45 | 10,000 | 55 | 20,000 |
| Core Guardian | Foundry | 60 | 20,000 | 110 | 400,000 |

**Guarded scrap**: 10 pieces per cache, worth 4x, refill 3 minutes. Guards: Warden lv 10
(300 health, hits 14), Mk2 lv 25 (2,500 / 60), Mk3 lv 45 (12,000 / 250), Mk4 lv 60
(30,000 / 600).

**Vaults**: Strongbox lv 10, 600 health, pays 40. Data Vault lv 25, 5,000, pays 600.
Prototype Vault lv 45, 30,000, pays 8,000. Slag Vault lv 60, 90,000, pays 40,000.

These are first guesses, not played through. The ones I trust least: Core Guardian's
400,000 reward, Warden damage, and vault health at the top end.

## Screenshots to look at (`docs/night-1.1/`)

- `01-boss-foreman.png`: boss bar, yellow tag, "DAMAGE 70%".
- `02-guarded-cache-warden.png`: Warden and the cache pad (mostly off the left edge).
- `03-vault-strike-zone.png`: the red wedge in front of the Strongbox.
- `03-vault-front-too-strong.png`: red tags and the "too strong" line at level 4.
- `04-vault-weak-point.png`: "WEAK POINT x4" from behind.
- `05-foundry-gate-locked.png`: the gate as a Quadruped.
- `06-foundry.png`: inside the Foundry after fix 16, with the Core Guardian in its ring.
- `06-foundry-small-phone.png`: the same room at a shorter aspect ratio, taken before
  fix 16, so it shows the swarm that fix was for.
- `07-missions.png`: the missions list.
- `08-scuttlers.png`, `09-first-fight-near-dock.png`.
- Model sheets: `Art/Previews/v11_machines.png`, `Art/Previews/v11_bosses.png`.

Known blemishes: with several arms working at once the hit labels pile up on each other
(as in 1.0), and a level tag can sit on top of the robot when a machine is right above it.

## Build size

About **120.5 MB** for the app bundle, against 119.1 MB for 1.0.1 build 6: roughly 1.4 MB
more. This is an estimate, not an archive: I compiled 1.1 unsigned in a separate folder
(`Builds/iOS-1.1`, with Unity Purchasing in the export), which leaves debug symbols in
and comes to 183 MB, so that figure is not comparable. Like for like, the game data grew
from 31.9 MB to 33.4 MB (the new models) and the stripped code is the same size
(90.8 MB against 91.4 MB). The real number will come from your 1.1 archive.

## Statistics events for your dashboard

| Event | Parameters |
|---|---|
| `boss_started` | `boss` string, `room` string, `robot_level` int, `form` int |
| `boss_defeated` | `boss` string, `room` string, `robot_level` int, `fight_seconds` int, `first` bool, `reward` int |
| `tough_target_destroyed` | `target` string, `room` string, `robot_level` int, `method` string (`weak_point`, `damage`), `reward` int |
| `guarded_scrap_taken` | `room` string, `robot_level` int, `guard_level` int, `guard_alive` bool |
| `mission_completed` | `mission` string, `kind` string (`daily`, `goal`), `reward` string (`tanks`, `golden`, `surge`) |
| `mission_reward_doubled` | `mission` string, `method` string (`ad`, `free`) |

## Test first on your phone

1. Open your existing save: scrap, form, levels, arms and purchases as before. (In the
   editor your save loaded as Quadruped, 35/30/45/45, 3 extra arms, 227 scrap.)
2. MISSIONS: claim a waiting goal, then tap `x2 AD` and watch a real rewarded ad.
3. Fight the Foreman in the Workshop to the end: bar, reward, log line.
4. The Strongbox in the Assembly Lab: from the front, then from behind.
5. Dash for the guarded scrap at the west end of the Main Corridor.
6. Walk to the north wall of the Prototype Hangar: the Foundry gate should be shut and
   nothing behind it should shoot at you.
7. Frame rate in the Workshop and Server Hall.
8. Restore Purchases, and with Remove Ads owned check that a mission says `CLAIM x2`.

## Reminders from the plan

- Record a screen video on a physical phone for the store.
- Write the what's-new list for 1.1.
- Bump the version to 1.1.0 after the 1.0.1 upload.

## Housekeeping

- Your editor save was put back as it was (227 scrap, form 2, levels 35/30/45/45); the
  mission and boss keys my tests created were deleted.
- `ProjectSettings` is unchanged. Ad unit IDs, product IDs, purchase code, signing and
  bundle settings were not touched. The only ad-related change is a new placement name,
  `mission`, passed to the existing `Ads.Watch`.
- Console: no errors, and the same three compiler warnings as before 1.1.
- `Builds/iOS-1.1` and `Builds/dd-1.1` are throwaway folders from the size build
  (git-ignored); delete them when you like. `Builds/iOS` still holds the 1.0.1 project.

## Before TestFlight (1.1.0, builds 7 to 10)

All checks below were run in Play mode in the editor, not on a phone.

**Foundry gate.** Rule: no hostile home within 12 m of a doorway from a lower zone
(`entryClear`), Slagger and Arc Caster leashed to 9 m. Two random layouts, fresh Humanoid
(all stats 45, 4,200 health, no extra arms) standing just inside the gate for 20 s:
3,920 / 4,200 and 4,200 / 4,200, alive after walking out both times.

**Rank 4 scrap: 240 (2x rank 3), not higher prices.** Full tanks needed for 80% of a
form's upgrades plus Evolve, at a mid-form tank:

| Form | Upgrades + Evolve | Tank at 120 | at 240 | at 600 | Tanks at 240 |
|---|---|---|---|---|---|
| Quadruped (rank 3) | 570,506 | 12,960 | - | - | 44 |
| Humanoid | 10,386,230 | 25,200 | 50,400 | 126,000 | 206 (was 412 in 1.0, 82 at 600) |
| War Machine | 154,462,955 | 42,120 | 84,240 | 210,600 | 1,834 (was 3,667 in 1.0, 733 at 600) |

Core Guardian 400,000 -> 160,000 (repeat 40,000), Slag Vault 40,000 -> 30,000.

**Bosses.** All seven destroyed. First payouts 60 / 90 / 140 / 1,500 / 2,200 / 20,000 /
160,000; repeats 25% of that; return measured at 300.1-300.2 s (Chiller, Prototype Zero,
Core Guardian timed exactly; the others were back when next looked at). Finding: a robot
at the boss's own level standing still with one arm loses to the Foreman, Mainframe,
Chiller, Prototype Zero and Core Guardian, mostly because neighbours join in. Set-ups
that won: Foreman L12 Hacked Vacuum, Forklift L12, Gatekeeper L14, Mainframe L30
Quadruped, Chiller L40 Quadruped with 4 arms, Prototype Zero L55 Humanoid with 4 arms,
Core Guardian L75 War Machine with 4 arms (ended on 7-9% health).

**Goal catch-up.** A 1.0 Quadruped save (227 scrap) loads with form, levels and arms and
gets +1,620 for 3 goals already passed, once.

**Midnight.** With the game's clock moved to 23:59:57 and then past 00:00: a new set of
three, states open, progress from zero, goals untouched. A finished daily that was not
claimed before midnight is lost. **CLAIM x2** with Remove Ads: a 3,888 reward paid 7,776
at once, no ad offer afterwards.

**Rating card.** Not shown in the first session; waits while away from the dock or while
a panel is open; shown once per version; both answers work. Apple's own prompt cannot
appear in the editor.

**Ads.** LOADING AD... seen on the dock banner, the supply pad and the mission double;
they come alive when an ad is available. The retry timing and the AdMob error code need
a device with no network to see for real.

**Frame rate** (editor in front, game view 1284x2778, Quadruped, about 115 machines
alive): Workshop 60.0 fps at the game's 60 cap, 339 fps uncapped (1% worst frame 6.7 ms);
Server Hall 59.2 capped, 411 uncapped (1% worst 5.0 ms). Editor on a Mac, so headroom,
not phone numbers.

**Camera.** Evolving from vacuum to War Machine: zoom settles in 0.50 s. Room step x1.1
verified by pointing it at the Main Corridor for a moment. There is no "Frenzy Room" in
the project.

Screenshots: `hud-before-*`, `hud-after-*` (and `-small-` for a 750x1334 phone),
`camera-before-*`, `camera-after-*`, `rating-card*.png`.

**Build 8: new players dying without knowing why** (feedback only; difficulty unchanged).
Hit flash, damage numbers, low-health pulse and warning, "destroyed by" on the prompt and
in the log, and a one-time line about tag colours: all seen in Play mode with a fresh
vacuum beside a Sentry (`hurt-*.png`). Also fixed the double death behind the revive
prompt (two hits in one frame), checked by landing two lethal hits in the same frame: the
robot stayed where it fell with the prompt up. Measured on the way: a fresh level 0
vacuum standing next to a level 8 Sentry lasted 2.9 s and 4.9 s in two runs (60 health,
10 a hit). Not changed, as asked.

**Build 9: camera back to 1.0.** The zoom-out, the per-form step, the room step and the
below-centre offset are all switched off in balance.json (the code and the settings
stay). Checked in Play mode as a Quadruped in the field: the camera stood exactly where
the 1.0 formula puts it (difference 0.0000 m), the robot at the middle of the screen. The
`camera-after-*` screenshots above therefore show a view that did not ship.

**Build 10: load bar on the revive prompt.** Dying, then declining the revive: the tank
goes to 0 and the load lies at the crash site, as in 1.0. While the prompt was up the
robot went on claiming scrap that could not arrive (time stands still there), so the bar
climbed from 5 to 15 with 4 on board. A destroyed robot now claims nothing until the
choice is made; in the re-test the bar stayed at 5 and went to 0 after declining.

**Build 11 (1.1.0): consent fallback, density presets, economy, Frenzy Room.**

*Consent.* `Privacy.Decide` checked in the editor with 11 cases (known region in and
out of the EEA, unknown region with a device region inside, outside and missing, with
and without consent). Not seen on a device: the retry timing, the native region call
(`RobovoreRegion`) and the path line in the device log.

*Custom events.* They pass the same gate as the SDK's own (`Telemetry.Send`, then
`AnalyticsService.RecordEvent`); nothing on the client drops them. They are only recorded
when a player buys, evolves or is destroyed, are held for up to 60 s and are only uploaded
while the app is open. The three sessions after 19:40 sent no `gameRunning` (every 60 s),
so they were most likely under a minute long. 1.1 sends snake_case names
(`upgrade_bought`...), which all need a schema in the dashboard.

*Density.* Counted in Play mode: `1.0` 35 hostile machines, `medium` 38, `night` 45, with
no boss or vault in any normal room and 4 caches. The Settings row steps through them and
rebuilds the map. 1.0 itself had about 26; the `1.0` preset keeps the four wardens and
the Foundry's machines, which 1.0 did not have.

*Frenzy Room.* Played in the editor as the owner's Quadruped (level 38), moved by script:
- Walking up to the gate: card up, game waiting, room level 36 against 38 ("A fair
  fight"), 24 machines, boss Foreman. `frenzy-card.png`.
- ENTER, in: `frenzy_entered`. Out and in again: the 17 destroyed machines stayed
  destroyed and the damage to the vaults and the boss stayed (95%, 90%, 61%), also after
  the machines had been taken out of the scene and brought back.
- Destroyed in front of a vault with 54 pieces (7,088) on board: revive prompt, declined,
  back at the dock with an empty tank and no load at the crash site. `frenzy_left` with
  `destroyed`.
- Last machine destroyed: +25,920, a golden crate worth +25,920, best level 36, the room
  now level 37 with the Forklift, and full again (24) once the robot was outside.
- After "a little harder" (room one level under the robot instead of two, health +20%,
  hits +25%): level 37 for the same robot, Enforcer 882 health and 98 a hit (was 735 and
  79), boss 7,344 and 76 (was 6,048 and 60). `frenzy-inside.png`.
- Frame rate in the editor with all 24 awake: 57-60. The slowest-second figure in the
  editor (14-16) came from the test script stalling the frame, not from the room. Phone
  numbers will come with `frenzy_left` and `frenzy_cleared` (`fps`, `fps_low`).
- One oddity not explained: the first visit of the session was logged as left after 13 s
  while the robot stood inside, and was entered again at once. It did not happen in the
  five visits after it, all of which were placed with the physics synced after the
  scripted move, so it is most likely the move and not the room. The log line now says why
  a visit ended.

*Economy.* Gathering rate of a scripted robot (perfect route, never hurt, banking on the
spot), scrap per minute over 150 game seconds: Vacuum in the rank 1 rooms 84 (level 2)
and 129 (level 8); Hacked Vacuum in the Server Hall 467 (12) and 1,276 (22); Quadruped in
the Hangar 3,886 (28) and 13,677 (42); Humanoid in the Hangar 14,686 (47) and 14,830 to
22,896 (58, three runs); War Machine in the Hangar 26,594 to 29,891 (70, three runs). The
same room gave up to 50% more or less from run to run, depending on what was standing.
The model (`economy/econ2.py`, `economy/tune.py`, `economy/meas.json`) takes 60% of those
rates for an average player, adds the walk to the dock, buys the cheapest upgrade first
and evolves at 80%. Prices in the game were compared with the model's at 13 levels: equal
to within 1 scrap.

*Foundry.* With the Smelter at 1,800 health and 5 pieces the Foundry paid 18,719 a minute
at level 58 and 30,429 at 70: about 1.0 to 1.1 times the Hangar. At 1,100 and 9 pieces:
27,456 and 41,567, which is 1.45 times the Hangar's average at both levels. A Humanoid
that has just arrived (level 50) still earns less there than in the Hangar (12,669 against
16,698, measured at 1,200 and 8), because the Foundry's machines out-level it.

*Save.* The editor's save was put back as it was before these tests (Quadruped, 11,693
scrap) and the test keys removed.
