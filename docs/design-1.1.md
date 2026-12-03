# Robovore 1.1: design note

What 1.1 adds and the numbers it was built from. Every number below lives in
`Assets/RogueAI/Resources/Balance/balance.json` and can be changed without touching code.
The code that reads it is `Assets/RogueAI/Scripts/Balance.cs`.

## 1. The level gap rule

- The robot's level is the average of its four stat levels (0-10 as a Vacuum Unit, then
  10-25, 25-45, 45-60, 60-80). It is shown in the status line: `QUADRUPED  LV 38  RANK 3`.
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
- The hit label over a target says `DAMAGE 40%` when the gap is cutting damage.
- Machines never deal more damage because of the gap; only the robot's damage changes.

## 2. Bosses

One per room except the Assembly Lab (the start room stays calm). A boss shows a health
bar under the goal bar while the robot is within 14 m, pays straight into the wallet,
repairs itself after 10 s out of combat (25% of its health per second), and comes back
5 minutes after it is destroyed. The first defeat pays in full, later ones 25%.

| Boss | Room | Lv | Health | Hit | Attack | Reward |
|---|---|---|---|---|---|---|
| Foreman | Workshop | 8 | 400 | 9 | melee | 60 |
| Forklift | Storage | 10 | 700 | 10 | melee | 90 |
| Gatekeeper | Main Corridor | 12 | 700 | 13 | ranged | 140 |
| Mainframe | Server Hall | 22 | 3,000 | 18 | ranged | 1,500 |
| Chiller | Cooling Plant | 25 | 3,600 | 20 | melee | 2,200 |
| Prototype Zero | Prototype Hangar | 45 | 10,000 | 55 | ranged | 20,000 |
| Core Guardian | Foundry | 60 | 20,000 | 110 | melee | 400,000 |

Rewards were sized against the next Evolve price of the form that fights them (430,
7,600, 90,000 and 5,000,000): roughly a fifth of it for the last boss of each zone.

## 3. Tough targets: vaults

A vault does not move. It is armoured, turns slowly (45 degrees a second) and strikes only
inside a red wedge on the floor in front of it (100 degrees wide). A hit from behind
(the rear 90 degrees) does four times the damage and ignores the level gap, so a vault can
be beaten two ways: by gear (out-level it and hit it from anywhere) or by skill (keep
behind it as it turns). It pays into the wallet and returns after 4 minutes.

| Vault | Room | Lv | Health | Hit | Reward |
|---|---|---|---|---|---|
| Strongbox | Assembly Lab | 10 | 600 | 12 | 40 |
| Data Vault | Server Hall | 25 | 5,000 | 45 | 600 |
| Prototype Vault | Prototype Hangar | 45 | 30,000 | 150 | 8,000 |
| Slag Vault | Foundry | 60 | 90,000 | 320 | 40,000 |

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
walls. Its scrap is rank 4: a piece is worth 600 (rank 3 is 120).

| Machine | Lv | Health | Hit | Notes |
|---|---|---|---|---|
| Slagger | 52 | 5,000 | 160 | melee, 3 of them |
| Arc Caster | 57 | 9,000 | 240 | ranged 6.5 m, 2 of them |
| Smelter | - | 1,800 | - | equipment, 8 along the walls, drops 5 pieces |
| Ore Cart | - | 1,400 | - | runs away, 5 of them, drops 4 pieces |
| Core Guardian | 60 | 20,000 | 110 | the boss |
| Slag Vault | 60 | 90,000 | 320 | the vault |
| Warden Mk4 | 60 | 30,000 | 600 | guards the cache |

Foundry machines ignore a robot standing behind the shut gate and never make their home
within 7 m of it.

## 7. Missions

A MISSIONS button under the goal bar, green with a red count when rewards are waiting.

- Daily: three, drawn at local midnight from a pool of 13, never two that count the same
  thing. Progress counts from the moment they are drawn.
- Goals: 17, one-time.
- Rewards: scrap worth a share of a full tank of the best scrap the robot can carry
  (the same yardstick as supply crates), a golden crate (the same, doubled), or a
  one-minute power surge. Never less than 25 scrap.
- One tap claims. The button then offers the same reward again for a rewarded ad
  (`x2 AD`). Owners of Remove Ads get the double at once (`CLAIM x2`), no ad.

Daily pool: collect 150 / 400 pieces; recycle 20 / 50 machines; break down 15 / 40 pieces
of equipment; bank 5 times; buy 5 upgrades; defeat a boss; take 10 guarded pieces; crack a
vault; recycle a warden; open a supply crate. Rewards 0.3 to 0.6 of a tank, a golden crate
(0.4 tank doubled) or a surge.

Goals: first machine, 100 and 1,000 machines; 1,000 and 10,000 pieces; each of the four
evolutions; an extra arm; Foreman, Mainframe, Prototype Zero and Core Guardian; 10 bosses;
first vault; 50 guarded pieces. Rewards 0.25 to 1 tank, golden crates for the big ones.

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

`mission_completed` is sent when the reward is claimed, not when the counter fills.

## 9. Saves

Nothing existing is renamed or removed. New keys only: `rogueai.boss.<name>` (times
defeated), `rogueai.count.<counter>` (mission counters) and `rogueai.mission.*`. A 1.0
save loads with its scrap, form, levels and arms. Purchases and ad code are untouched
apart from one new rewarded placement name, `mission`, passed to the existing
`Ads.Watch`.
