# Robovore 1.1: design note

What 1.1 adds and the numbers it was built from. Every number below lives in
`Assets/RogueAI/Resources/Balance/balance.json` and can be changed without touching code.
The code that reads it is `Assets/RogueAI/Scripts/Balance.cs`.

## 1. The level gap rule

- The robot's level is the average of its four stat levels (0-10 as a Vacuum Unit, then
  10-25, 25-45, 45-60, 60-80). It is shown on the health bar: `QUADRUPED  LV 38`.
- Every hostile machine has a level. Old machines: Sweeper 2, Sentry 8, Enforcer 14,
  Turret Mk2 22, Crusher 32, Siege Unit 42.
- Gap = machine level minus robot level. The share of the robot's damage that lands:

| Gap | 0-2 | 3-5 | 6-9 | 10-14 | 15+ |
|---|---|---|---|---|---|
| Damage that lands | 100% | 70% | 40% | 15% | 5% |

- A level tag shows over every hostile machine within 11 m: white when fair, yellow from
  a gap of 3, a red pill with a warning triangle from a gap of 10.
- The first time a red machine notices the robot, one log line says it is too strong for
  now (once per kind per session, no popup).
- The hit label over a target says `DAMAGE CUT TO 40%` when the gap is cutting damage,
  `WEAK POINT x4` on a rear hit, and otherwise what the target pays: `+1,660 SCRAP`.
- Machines never deal more damage because of the gap; only the robot's damage changes.

## 2. Bosses

Bosses no longer stand in the normal rooms. They are fought one at a time in the Frenzy
Room (section 6b), in the order of the table, which then starts again. A boss shows a
health bar under the status rows during the fight (and no floating name tag) and pays
straight into the wallet. In the Frenzy Room its level, health, hit and reward are set by
the room's level; the table below is what each boss was built as and is still what the
`places`-free definitions in balance.json hold (attack style, size, model).

| Boss | Room | Lv | Health | Hit | Attack | Reward |
|---|---|---|---|---|---|---|
| Foreman | Workshop | 8 | 400 | 9 | melee | 60 |
| Forklift | Storage | 10 | 700 | 10 | melee | 90 |
| Gatekeeper | Main Corridor | 12 | 700 | 13 | ranged | 140 |
| Mainframe | Server Hall | 22 | 3,000 | 18 | ranged | 1,500 |
| Chiller | Cooling Plant | 25 | 3,600 | 20 | melee | 2,200 |
| Prototype Zero | Prototype Hangar | 45 | 10,000 | 55 | ranged | 20,000 |
| Core Guardian | Foundry | 60 | 20,000 | 110 | melee | 160,000 |

Rewards were sized against the next Evolve price of the form that fights them (430,
7,600, 90,000 and 5,000,000): roughly a fifth of it for the last boss of each zone.
The Core Guardian was 400,000 while a rank 4 piece was worth 600; it came down with the
piece (see section 6).

## 3. Tough targets: vaults

A vault does not move. It is armoured, turns slowly (45 degrees a second) and strikes only
inside a red wedge on the floor in front of it (100 degrees wide). A hit from behind
(the rear 90 degrees) does four times the damage and ignores the level gap, so a vault can
be beaten two ways: by gear (out-level it and hit it from anywhere) or by skill (keep
behind it as it turns). It pays into the wallet. Vaults too have left the normal rooms:
two stand in the Frenzy Room (section 6b), scaled to the room's level. The table is what
each was built as.

| Vault | Room | Lv | Health | Hit | Reward |
|---|---|---|---|---|---|
| Strongbox | Assembly Lab | 10 | 600 | 12 | 40 |
| Data Vault | Server Hall | 25 | 5,000 | 45 | 600 |
| Prototype Vault | Prototype Hangar | 45 | 30,000 | 150 | 8,000 |
| Slag Vault | Foundry | 60 | 90,000 | 320 | 30,000 |

## 4. Guarded scrap

Four caches: a pad with 10 pieces worth 4 times the room's normal piece, refilled 3
minutes after the first piece is taken (never while the robot is within 9 m). Each has a
Warden standing by it, a guard at the top level of its zone, so a robot that has just
arrived cannot beat it and has to dash in, grab and run. The cache's tag reads
`GUARDED SCRAP x4`, or `REFILL 2:10` while it is empty.

| Cache | Guard | Lv | Health | Hit |
|---|---|---|---|---|
| Main Corridor | Warden | 10 | 300 | 14 |
| Server Hall | Warden Mk2 | 25 | 2,500 | 60 |
| Prototype Hangar | Warden Mk3 | 45 | 12,000 | 250 |
| Foundry | Warden Mk4 | 60 | 30,000 | 600 |

## 5. New machines

- Scuttler (rank 1, level 2): small and fast (5.2 m/s), 10 health, 2 damage, in two packs
  of three (Workshop and Storage). Easy scrap that comes to the robot.
- Bulwark (rank 2, level 18): 900 health, slow (1.6 m/s), turns slowly, takes only 30% of
  damage from the front half. Three of them, at random in the rank 2 rooms.
- One extra Sweeper always stands about 9 m from the dock, so there is a fight in the
  first minute.

## 6. The new room: the Foundry

North of the Prototype Hangar, through a gate that stays shut until rank 4 (Humanoid and
War Machine). Dark, soot-stained floor, molten strips under grates, smelters along the
walls. Its scrap is rank 4: a piece is worth 240, twice a rank 3 piece (120). It was 600
at first, which made every reward sized to a full tank (supply crates, missions, the haul
offer) five times bigger for a Humanoid overnight, while Humanoid and War Machine prices
were set against rank 3 income. At 240 the 1.0 prices, the scrap packs and existing
wallets keep their worth.

| Machine | Lv | Health | Hit | Notes |
|---|---|---|---|---|
| Slagger | 52 | 5,000 | 160 | melee, 3 of them |
| Arc Caster | 57 | 9,000 | 240 | ranged 6.5 m, 2 of them |
| Smelter | - | 1,100 | - | equipment, 8 along the walls, drops 9 pieces |
| Ore Cart | - | 1,400 | - | runs away, 5 of them, drops 4 pieces |
| Warden Mk4 | 60 | 30,000 | 600 | guards the cache |

Foundry machines ignore a robot standing behind the shut gate. No hostile machine of any
zone makes its home within 12 m (`entryClear`) of a doorway that leads in from a lower
zone, and Slaggers and Arc Casters are leashed to 9 m, so a robot that has just reached
rank 4 can stand at the gate, look in and walk out again.

## 6b. The Frenzy Room

One room north of the Server Hall, behind a red gate in its north wall. It holds the
dense fights that used to be spread over the map: every boss and every vault now lives
here, so the normal rooms keep at most one guarded cache each and no bosses or vaults.

- Walking up to the shut gate brings up a card and the game waits: the room's level beside
  the robot's (white when fair, yellow from a gap of 3, red from 10), how many machines
  are left, which boss is in, the best level cleared so far ("BEST 36"), and in red "Destroyed
  inside, the scrap you carry is lost." with what the tank holds. ENTER opens the gate;
  NOT NOW leaves it shut until the robot has stepped away.
- The room's level is set the first time the robot comes near: one below the robot's
  level, and never under 12 (`startBelowRobot`, `startLevel`).
- What is in it (`frenzy.units`): 12 Scuttlers, 6 Enforcers, 3 Turrets, 2 vaults and the
  boss. Each is built from the existing machine of that name but sized to the room's
  level: health is `seconds` of an even-levelled robot's fire, a hit is `hitShare` of an
  even-levelled robot's health, the vaults and the boss pay `rewardTanks` of a full tank.

| Unit | Count | Level | Seconds to destroy | Hit, share of health | Pays |
|---|---|---|---|---|---|
| Scuttler | 12 | room - 3 | 0.6 | 1.25% | its scrap |
| Enforcer | 6 | room - 1 | 4.2 | 5% | its scrap |
| Turret Mk2 | 3 | room | 6 | 5.5% | its scrap |
| Vault | 2 | room | 36 | 7.5% | half a tank |
| Boss | 1 | room | 34 | 3.75% | a tank |

- Nothing comes back until the room is cleared. Destroyed machines stay destroyed and the
  damage done to the vaults and the boss stays done, between visits and between sessions
  (`rogueai.frenzy.state`). The robot can walk out at any time; the gate shuts behind it.
- The machines only fight a robot that is inside, and cannot be shot from outside.
- Destroyed inside: the load is gone, not left at the crash site. Reviving for an ad keeps
  it, as everywhere.
- On clear: two tanks of scrap and a golden crate worth one more (`clearTanks`,
  `crateTanks`). The room then goes up one level (`levelStep`), takes the next boss in
  `frenzy.bosses` and fills again once the robot is 10 m outside.
- The highest level cleared is kept in `rogueai.frenzy.best`.
- The machines exist only while the robot is within 24 m of the gate, so the rest of the
  map pays nothing for them. Frame rate inside is measured and sent with `frenzy_left` and
  `frenzy_cleared` (average, and the slowest second).

## 6c. How many hostile machines

`density.preset` in balance.json picks one of three sets; "medium" is the default.

| Preset | Hostile machines on the map | What changes |
|---|---|---|
| `1.0` | 35 | no Bulwarks, no Scuttler packs, no dock Sweeper |
| `medium` | 38 | 5 Enforcers (8), 2 Bulwarks (3), 5 Crushers (6), 2 Slaggers (3), one Scuttler pack |
| `night` | 45 | everything the first 1.1 builds had |

The Frenzy Room's own 24 are not counted; they are only there while the robot is near.
Build 12 removed the TEST: ENEMY DENSITY row from Settings and the saved test choice
(`rogueai.debug.density`) with it: the preset in balance.json is the only one used.

## 6d. Consent, when Google's check fails

One failed check used to leave ads and statistics off for the whole session. Now the
check is tried again 3 times, 4 s apart, and again at every launch. While the answer is
unknown the device's region decides: outside the EEA, the UK and Switzerland statistics
and ad loading start; inside, they wait for the consent form. A region saved from an
earlier successful check is used first. The path taken is logged once
("Privacy: ... Ads on, analytics on.").

## 6e. Prices and time per form

The upgrade and Evolve prices are in balance.json under `economy`: the growth of each
stat's price per level, per form (`capacityGrowth`, `rangeGrowth`, `speedGrowth`,
`damageGrowth`), a multiplier on everything bought in a form (`formCostMultiplier`) and
the four Evolve prices (`evolveCosts`). With the 1.0 values in it the prices are the 1.0
prices to the scrap.

Target time per form for an average player: 5 min, 30 min, 90 min, 4 h, 10 h.

| | Build 10 | 1.1.0 |
|---|---|---|
| Capacity and Range growth per level | 1.18 in every form | 1.18, 1.18, 1.18, 1.16 (Humanoid), 1.06 (War Machine) |
| Form multiplier | 1, 1.6, 4, 4, 4 | 0.28, 1.6, 4, 4, 1.37 |
| Evolve | 430 / 7,600 / 90,000 / 5,000,000 | 120 / 8,900 / 404,000 / 1,210,000 |

| Form | Scrap to get through it, before | Time, before | Scrap, after | Time, after |
|---|---|---|---|---|
| Vacuum Unit | 725 | 18 min | 202 | 5 min |
| Hacked Vacuum | 12,271 | 28 min | 13,571 | 30 min |
| Quadruped | 256,494 | 44 min | 570,494 | 90 min |
| Humanoid | 7,112,489 | 12.2 h | 3,149,576 | 4.0 h |
| War Machine (to the last level) | 193,078,694 | 189 h | 12,889,105 | 9.9 h |

The times are modelled, not played. The gathering rate behind them was measured in the
editor with a scripted robot (perfect route, never hurt) at two levels per form, in the
room that form works in; an average player is taken to gather at 60% of that, and the
walk to the dock and back is added per tank. Scrap packs, supply crates and missions are
not counted, so a player who uses them is faster. The script and the measurements are in
docs/night-1.1/REPORT.md.

Two prices went up, to reach the target from below: the Hacked Vacuum's Evolve (7,600 to
8,900) and the Quadruped's (90,000 to 404,000). The War Machine's first levels are
cheaper than the Humanoid's last ones; that is the multiplier dropping from 4 to 1.37.

The Foundry: a Smelter has 1,100 health and drops 9 pieces (was 1,800 and 5), so that
the room pays about 1.5 times the Hangar per minute to a robot that can work it.

## 7. Missions

A small MISSIONS button in the top row beside SHOP, green with a red count when rewards
are waiting.

- Daily: three, drawn at local midnight from a pool of 13, never two that count the same
  thing. Progress counts from the moment they are drawn.
- Goals: 17, one-time.
- Rewards: scrap worth a share of a full tank of the best scrap the robot can carry
  (the same yardstick as supply crates), a golden crate (the same, doubled), or a
  one-minute power surge. Never less than 25 scrap.
- A goal a 1.0 player had already passed when missions arrive is marked done at once, for
  10% of its reward (`goalCatchUpShare`), all in one payment and one log line.
- One tap claims. The button then offers the same reward again for a rewarded ad
  (`x2 AD`). Owners of the Ad-Free Pass (called Remove Ads in 1.0) get the double at once (`CLAIM x2`), no ad.

Daily pool: collect 150 / 400 pieces; recycle 20 / 50 machines; break down 15 / 40 pieces
of equipment; bank 5 times; buy 5 upgrades; defeat a boss; take 10 guarded pieces; crack a
vault; recycle a warden; open a supply crate. Rewards 0.3 to 0.6 of a tank, a golden crate
(0.4 tank doubled) or a surge.

Goals: first machine, 100 and 1,000 machines; 1,000 and 10,000 pieces; each of the four
evolutions; an extra arm; Foreman, Mainframe, Prototype Zero and Core Guardian; 10 bosses;
first vault; 50 guarded pieces. Rewards 0.25 to 1 tank, golden crates for the big ones.

## 7b. The HUD

Top row: scrap, then MISSIONS, SHOP and SETTINGS as small buttons. Below it the health
bar carries the form and level on the left, the health in the middle and the room name
small on the right. NEXT is a thin strip under it. HP and LOAD are the largest things on
screen; everything else is smaller. Every label is clamped to the safe area.

## 7c. The camera

The field camera is the 1.0 camera. The settings added for 1.1 stay in balance.json
under `"camera"` but are all set to do nothing: `zoom` 1 (1.05 would be 5% further out),
`formZoom` 1 for every form (a further step per form), `belowCentre` 0 (how far below the
middle the robot sits, as a share of half the screen height), `rooms` empty (extra zoom
for named rooms), and `smoothSeconds` 0.5, which is the easing 1.0 already had. If any of
them is raised again, health bars over machines and the dropped-load beacon grow by the
same factor so they keep their size on screen; level tags and labels are drawn in screen
space and never change size.

## 7d. Rating and ads

- After an evolution, a boss defeat or a large mission reward (a golden crate or a whole
  tank), the next time the robot stands on the dock with nothing else on screen: "Enjoying
  Robovore?" YES asks for Apple's rating prompt; NOT REALLY shows "Tell us what to fix".
  Never in the first session, before the first evolution, during a fight, or twice in one
  app version. Settings has RATE ROBOVORE.
- The email buttons (on the card and SEND FEEDBACK in Settings) appear once
  `Rating.SupportEmail` is filled in.
- A rewarded offer with no ad loaded shows a greyed LOADING AD... button and comes alive
  when one arrives. The next ad starts loading as soon as one is shown; failed loads are
  retried after 5, 15, 30 and then every 60 seconds.

## 7e. Being hit, and why the robot was destroyed

- Every hit flashes the screen edges red and floats the damage (`-10`) up from the robot.
- Under 35% health away from the dock the edges keep pulsing, the health bar pulses, and
  one log line says "Low health. Get back to the dock to recharge." (again only after
  health has been back above half).
- The revive prompt and the log say what did it and how the two compare: "BY SENTRY
  (LEVEL 8)", "YOU ARE LEVEL 0".
- The first time a yellow or red level tag is on screen, once per install
  (`rogueai.hint.tags`), one log line says what the colours mean.
- Fixed, present since 1.0.0: two hits landing in the same frame counted as two deaths, so
  the robot was sent to the dock and its load dropped while the revive prompt was still
  up. "Revive here" then revived it at the dock with an empty tank.

## 8. Statistics

All through the existing `Telemetry.Send`, so the same consent switch applies.

| Event | Parameters |
|---|---|
| `boss_started` | `boss` string, `room` string, `robot_level` int, `form` int |
| `boss_defeated` | `boss` string, `room` string, `robot_level` int, `fight_seconds` int, `first` bool, `reward` int |
| `tough_target_destroyed` | `target` string, `room` string, `robot_level` int, `method` string (`weak_point` or `damage`), `reward` int |
| `guarded_scrap_taken` | `room` string, `robot_level` int, `guard_level` int, `guard_alive` bool |
| `mission_completed` | `mission` string, `kind` string (`daily` or `goal`), `reward` string (`tanks`, `golden` or `surge`) |
| `mission_reward_doubled` | `mission` string, `method` string (`ad` or `free`) |

| `rating_card_shown` | `trigger` string (`evolution`, `boss_defeat`, `mission_reward`) |
| `rating_card_answer` | `answer` string (`yes` or `not_really`) |
| `rating_prompt_requested` | |
| `rate_link_tapped` | |
| `feedback_opened` | |
| `ad_skipped` | now also `reason` = `load_failed` with `error_code` int (AdMob's code); `placement` is the offer, or `preload` |

`mission_completed` is sent when the reward is claimed, not when the counter fills.

| Event | Parameters |
|---|---|
| `frenzy_entered` | `level` int, `robot_level` int, `form` int, `boss` string, `visit` int, `machines_left` int |
| `frenzy_left` | `level` int, `robot_level` int, `reason` string (`walked_out` or `destroyed`), `kills` int, `machines_left` int, `seconds` int, `scrap_lost` int, `fps` int, `fps_low` int |
| `frenzy_cleared` | `level` int, `robot_level` int, `form` int, `boss` string, `visits` int, `seconds` int, `reward` int, `best_level` int, `fps` int, `fps_low` int |

`frenzy_left` is not sent for the visit that clears the room; `frenzy_cleared` stands for it.

## 9. Saves

Nothing existing is renamed or removed. New keys only: `rogueai.boss.<name>` (times
defeated), `rogueai.count.<counter>` (mission counters), `rogueai.mission.*`,
`rogueai.rating.shown`, `rogueai.sessions`, `rogueai.frenzy.*` (level, best, clears,
state, visits, seconds), `rogueai.consent.region` and, outside App Store builds,
`rogueai.debug.density`. A 1.0
save loads with its scrap, form, levels and arms. Purchases and ad code are untouched
apart from one new rewarded placement name, `mission`, passed to the existing
`Ads.Watch`.

## 6f. Build 12: Evolve keeps levels, dearer Speed and Damage, smaller supply drops

**Evolve no longer raises any level.** Before, evolving at 80% lifted every stat below the
old cap up to it for free, which a player read as upgrades changing on their own. Now each
level stays as bought. What was skipped stays for sale at its old price, and the next
Evolve target is a total level (old cap x 4, plus 80% of the new form), so skipped upgrades
are owed before the next Evolve and the robot is as strong at each Evolve as before. The
HUD counter starts at 0 after an Evolve and counts every purchase. New save key
`rogueai.formbase` (total level at the last Evolve); older saves have none and behave as before.

**Prices** (same targets: 5 min, 30 min, 90 min, 4 h, 10 h; `economy/retune12.py 1.5`):

| | Build 11 | Build 12 |
|---|---|---|
| Capacity, Range growth | 1.18, 1.18, 1.18, 1.16, 1.06 | 1.18, 1.18, 1.18, 1.131, 1.06 |
| Speed, Damage growth | 1.08 in every form | 1.11, 1.11, 1.11, 1.11, 1.06 |
| Form multiplier | 0.28, 1.6, 4, 4, 1.37 | 0.28, 1.6, 4, 4, 1.5 |
| Evolve | 120, 8,900, 404,000, 1,210,000 | 120, 7,500, 324,500, 1,420,000 |

Price of the last level in each form (Capacity / Range / Speed / Damage): Vacuum 9 / 11 / 3 / 4,
Hacked 595 / 765 / 78 / 117, Quadruped 40,735 / 52,373 / 1,579 / 2,368,
Humanoid 269,354 / 346,313 / 7,554 / 11,331, War Machine 345,644 / 444,400 / 9,514 / 14,270.

The Evolve to War Machine is the owner's figure (1,420,000). The model solved 500,000 for a
four-hour Humanoid; at 1,420,000 the Humanoid form is modelled at about 5 hours, and no
Capacity or Range growth brings it back to four.

**Supply drops.** A crate was five full tanks in every form, times 0.6 of the scrap multiplier.
A tank is 20 seconds of play for a Vacuum Unit and five minutes for a Humanoid, so late crates
paid about 25 minutes of scrap (75 at x5). Now `economy.dropTanks` sets tanks per pad crate by
form (5, 2, 0.5, 0.4, 0.4: about two minutes of play each), golden is twice that, the flash
offer 0.7 of it, and the scrap multiplier does not apply. The Frenzy Room's golden crate also
no longer scales with the multiplier.

**Keep the multiplier.** When a boost timer runs out, a popup says "DON'T LOSE YOUR
MULTIPLIER" with two buttons, GET x3 (WATCH AD) and CANCEL, for five seconds; the game is
paused under it and it closes itself. One ad brings the same multiplier back for five minutes.
It waits for a free screen (no other prompt, ad or open panel) for up to 30 seconds, then gives
up. Taking it keeps the ladder where it was, so the next dock ad still climbs a step. A boost
left to run out (popup cancelled, timed out or not shown) starts the ladder again: the dock offers x2. It reports through the
existing ad events with placement `boost_keep` (skip reasons `declined` and `expired`).

## 6g. Build 12, second pass: a longer game with more to buy

Build 11 was maxed in about 55 minutes with every ad and Double Scrap. This pass
changes what that takes and adds things to aim for after it. The full account, with the
tables, product list and event list, is `docs/night-1.1/REPORT-build12.md`; in short:

- **Multipliers add.** Total = 1 + Double Scrap (+1) + the ad boost (+0.5, +1, +1.5, +2):
  x1 with nothing, x4 with everything. Prices were first solved from a model for 16 hours
  unboosted and 4 hours at x4 to reach the final form (`economy/retune13.py`), then set again
  from two scripted games played start to finish (`economy/run-*-b12.log`, `economy/measured.py`,
  `economy/retune14.py`): form multipliers 0.28, 4.32, 20.02, 29.76, 13.7 and Evolve prices
  120, 20,000, 1,000,000, 1,420,000. The scripted player reaches the final form in 2.2 hours
  of play with every boost (3.4 hours counting its ads; played on these prices) and about 14.3
  hours with none (projected). The tables in 6e and 6f are
  superseded by the ones in the report.
- **Frenzy Room.** Its level follows the robot (one below it) until something in it is
  destroyed; rewards are sized in tanks; stages count clears; new entry card and clear screen.
- **Memory cores**, a permanent second currency (`Memory.cs`): earned by evolving, first boss
  defeats and Frenzy stages, spent in the dock's MEMORY tab on ten upgrades that survive
  everything.
- **Drones.** Two collectors bought with cores, with their own hoppers on the load bar, three
  upgrades of their own and an away collection card when the player comes back.
- **Shop.** Double Scrap, three core packs, three one-time evolution offers and the Scrap
  Vault, each with a switch under `shop` in balance.json; four new rewarded placements.
- **The exit.** A sealed door in the Foundry and "ESCAPE: coming soon" on the dock's last row.
- The density test row is gone, analytics uploads when the app is put away, and the full
  event list for Event Manager is in the report.

## 6h. Build 13: forge, offers, core packs, golden Frenzy scrap

- **FORGE A CORE.** A War Machine with all four stats and its arms at MAX gets one more dock
  row, between ARMS and ESCAPE: scrap for one memory core (`Memory.Forge`). The first costs
  `economy.forgeCost` (2,500,000) and each one after costs `economy.forgeGrowth` (1.15) times
  the last, rounded to 10,000. The count is kept in `rogueai.core.forged` and, like the cores,
  survives ERASE PROGRESS, so the price never falls back. Event: `core_earned` with source
  `forge`.
- **Head Start is off sale** until ESCAPE exists (`Memory.HeadStartOnSale`, false). It is not
  listed in the MEMORY tab, and a save that bought it gets its cores back the first time the
  game runs (1, 2, 3, 5, 8 for the levels bought), with no notice. Levels it already lifted stay.
- **Evolution offers** hold 30, 60 and 120 minutes of unboosted collecting at the robot's
  form (`shop.offerScrapMinutes`, one figure per offer); the card says which.
- **Core packs** hold 5, 15 and 40 cores (`shop.coresInPack`). Product IDs and prices are as
  they were.
- **Frenzy Room scrap is golden.** Every piece a Frenzy machine drops is worth
  `frenzy.dropFactor` times a piece of its rank and is drawn in the golden crate's colour
  (`Pickup.CreateRich`). It still takes one slot in the tank and is ordinary load: banked at the
  dock with the multiplier, lost if the robot is destroyed inside. The entry card says so.
  The factor is **1.1** ("Machines here drop 10% richer scrap."). At 2 the scripted every-boost
  game that farms the room reached the final form in 76.7 minutes against 138.2 at 1, far more
  than the 10% the change was allowed to cost; see the build 13 section of the night report.
- **The drones** are rebuilt as war drones (same asset names and pivots, 2,252 triangles):
  dark armour with hazard stripes, armour skirts, rotors in guard rings and a missile pod with
  two red warheads on each flank.
