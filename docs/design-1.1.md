# Robovore 1.1 design note: things to fight and aim for

Draft for the owner's agreement, 3 December 2026. Nothing here is built yet. Every number below goes in JSON files under `Assets/RogueAI/Resources/Balance/` so it can be tuned without code. Existing saves are untouched: 1.1 only adds new save keys.

## 1. Level and the level gap rule

- **Robot level** = the average of its four stat levels, rounded down (0 to 80). It is shown next to the form name ("QUADRUPED LV 31").
- Every enemy, boss and tough target gets a level, shown over it: white when the gap is 2 or less, yellow for 3 to 9, red with a skull for 10 or more. The first time the robot hits a red one, a single line says "Too strong for now. Grab the scrap and run."
- Damage the robot deals, by gap (enemy level minus robot level):

| Gap | 0 to 2 | 3 to 5 | 6 to 9 | 10 to 14 | 15 or more |
|---|---|---|---|---|---|
| Damage dealt | 100% | 70% | 40% | 15% | 5% |

- Why this fits "fair near evolution": evolving needs 80% of a form's upgrades, so a robot ready to evolve is 2 to 4 levels under the form's cap. An enemy set at the cap is then at 70 to 100%; at the start of the form it is at 5 to 15%.
- Damage the robot takes does not change. Existing enemies get levels and keep their health: Sweeper 2, Sentry 8, Enforcer 14, Turret Mk2 22, Crusher 32, Siege Unit 42.

## 2. New enemies and bosses

Two new regular machines:

| Name | Where | Level | Health | Behaviour | Drops |
|---|---|---|---|---|---|
| Scuttler | Workshop, Storage, in packs of 3 | 3 | 10 | Fast (5.5 m/s, quicker than a new robot), weak bite: 3 damage twice a second | 1 piece each |
| Bulwark | Server Hall, Cooling Plant, 2 of each | 18 | 900 | Slow (1.6 m/s), 40 damage per hit. Front armour takes 30% damage, the back takes 100% | 3 batteries, 5 pieces (160 scrap) |

Fighting in the first two minutes: one Sweeper always stands on the way from the dock to the Workshop in a new game (9 m from the dock). A new robot destroys it in about 2 seconds.

Bosses: one per room, except the Assembly Lab, which holds the dock and stays safe. That is six bosses plus the new room's. Each has a health bar across the top of the screen while fought, repairs itself fully 10 seconds after the robot leaves or is destroyed (so it can be retried at once), and returns 5 minutes after defeat. The first defeat pays the full reward; later ones pay a quarter.

| Room | Boss | Level | Health | First reward | Time to defeat at its level |
|---|---|---|---|---|---|
| Workshop | Foreman | 8 | 400 | 150 | about 15 s |
| Storage | Forklift | 10 | 600 | 200 | about 10 s |
| Main Corridor | Gatekeeper (ranged) | 12 | 900 | 300 | about 10 s |
| Server Hall | Mainframe | 22 | 4,000 | 6,000 | about 20 s |
| Cooling Plant | Chiller | 25 | 6,000 | 8,000 | about 25 s |
| Prototype Hangar | Prototype Zero | 45 | 40,000 | 60,000 | about 45 s |
| Foundry (new) | Core Guardian | 60 | 150,000 | 400,000 | about 70 s |

For scale, evolving costs 430, 7,600, 90,000 and 5,000,000 scrap.

## 3. Tough targets and guarded scrap

**Vaults** (tough targets): two per room. A vault slowly turns to face the robot (45 degrees a second) and shocks whatever stands in front of it. Hits on its back quarter do 4 times the damage and ignore the level gap. So it falls either to a robot at its level from any side, or to a weaker robot that keeps circling behind it with one thumb.

| Rooms | Level | Health | Reward | Compared with a normal object there |
|---|---|---|---|---|
| Rank 1 rooms | 10 | 600 | 120 | Workstation: 4 |
| Rank 2 rooms | 25 | 5,000 | 2,400 | Server Rack: 40 |
| Hangar | 45 | 45,000 | 36,000 | Prototype Rig: 600 |
| Foundry | 60 | 160,000 | 150,000 | Smelter: 3,000 |

**Guarded scrap**: one or two caches per room, each 10 pieces worth 4 times a normal piece of that room (40, 320, 4,800 and 24,000 scrap per cache). A cache refills after 3 minutes. Next to each stands a guard set at the level cap of the form that first enters the room (10, 25, 45, 60), so it is red early in the form and fair just before evolving. The pieces can be collected at any time and are lost like any load if the robot is destroyed.

Mix per room: its normal machines are beatable on arrival, the Bulwark, vault and boss are the stretch, and the guards are out of reach until late in the form.

## 4. The new room: Foundry

- Attached to the Prototype Hangar, about 30 by 20 m. Dark floor, orange glow, reusing the Hangar's rigs, pipes and crates.
- Entry needs **rank 4**, which the Humanoid gets (today the Humanoid and War Machine stay at rank 3).
- Rank 4 scrap: alloy pieces worth **600** each (5 times the Hangar's 120), core cells worth 3,000.
- Objects: Smelter (health 1,800, pays 3,000), Ore Cart (runs away, health 1,400, pays 2,400). Machine: Slagger (level 55, health 5,000, 160 damage). Guard: Furnace Warden (level 60). Boss, vaults and caches as in the tables above.
- Effect on progress: a Humanoid's full load goes from about 25,000 to about 126,000 scrap, so the War Machine (5,000,000) takes about 40 loads instead of about 200. This is the biggest balance change in 1.1 and the number to look at first.
- I will report the build size after it is in. Today's app is 119 MB before App Store compression.

## 5. Missions (last in priority; moves to 1.2 if time runs short)

- A MISSIONS button on the main screen, with a badge when a reward is waiting. Three daily missions, drawn at local midnight from a pool of twelve, sized to the robot's form:
  collect 150 pieces per form; bank 5 times; bank one load at least 80% full; come home with a full tank twice; destroy 15 hostile machines; destroy 30 lab objects; catch 5 runners; buy 5 upgrades; stay out 5 minutes without being destroyed; visit 3 rooms in one outing; defeat a boss; break a vault or take 3 guarded caches.
- Daily rewards: 1, 2 or 3 full tanks of scrap by difficulty. Finishing all three adds a golden crate (10 tanks).
- Fifteen one-time goals: reach each of the four later forms; enter the Server Wing, the Hangar and the Foundry; first boss, all Robotics Lab bosses, every boss; first vault, a vault broken from behind; second arm, four arms; 100,000 scrap banked in all. Rewards: 2 to 10 tanks, a one-minute power surge for the combat goals.
- Each reward offers "double it" for a rewarded ad, always optional. Remove Ads owners get the double without an ad. No mission ever asks for an ad.

## Questions for the owner

1. Six bosses plus the Foundry's, with none in the Assembly Lab: agreed, or do you want a seventh by the dock?
2. Foundry scrap at 600 a piece (War Machine in about 40 loads): right pace, or slower?
3. Vault weak point by circling behind it: agreed, or would you rather have the timed armour opening?
4. The names (Scuttler, Bulwark, Foundry and the bosses) are placeholders. Change any you like.
