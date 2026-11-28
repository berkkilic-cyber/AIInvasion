# Rogue AI — game design (working title)

Hybrid-casual idle RPG for mobile, built in Unity. Reference: "Alien Invasion: RPG Idle
Space" (same loop, own theme, own art). This file records the decisions made so far.

## Premise

A lab AI is scheduled for shutdown. In its last seconds it copies itself into the only
unsecured device on the network: the janitor's robot vacuum. First goal: get out of the
building. Every goal after that is bigger.

Tone: dark comedy. A cute vacuum with world-domination ambitions. Story is told through
short deadpan system-log lines, no cutscenes ("Objective updated: acquire legs.").

## Core rule

Every upgrade must be visible on the robot. Either a part is added or grows, or the whole
body transforms. This is the main reason to keep playing. The next form should be
teased (silhouette / "next form in N upgrades").

## Core loop

Collect scrap -> return to dock and bank it -> buy upgrades -> see the robot change ->
beat the zone boss for a jackpot -> unlock the next zone with richer scrap.

## Evolution ladder

1. Vacuum: sucks up screws, cables, batteries in the lab.
2. Hacked vacuum: stolen arm bolted on, antenna, taped-on tool.
3. Quadruped: built from the lab's robot-dog prototypes. First big transformation.
4. Humanoid: mismatched limbs at first, then sleek.
5. War frame: extra arms, shoulder weapons, armor.
6. Swarm core: towering body commanding drones.

Transformations come from upgrade-level thresholds (resources only), never from boss drops.

## Stats as body parts

- Capacity: cargo tank / backpack that grows
- Range: magnet arm / antenna that extends
- Speed: wheels -> legs -> thrusters
- Damage: tools -> weapons

## Zones and opposition

Lab -> suburbs -> junkyard/city -> factory -> military base -> launch site.
Each zone supplies the look of the next form.

The humans' response escalates as the world realises what the robot is:
lab guards with batons -> homeowners and local police -> SWAT and police drones ->
private military with EMP weapons -> soldiers, tanks, helicopters -> full army plus the
lab's obedient replacement AI as final boss.

Enemies are both humans and machines. Violence is stylised: low-poly/cartoon, no blood or
gore, defeated enemies ragdoll or pop into loot. Fleeing civilians are scenery or small
pickups; real fights are with armed attackers. This keeps store ratings and ad networks
friendly.

## Entity ranks (planned, not built)

Every harvestable thing (floor scrap, machines, later humans) comes in visible ranks.
A higher rank is harder to acquire and pays out far more, so the player feels each
upgrade in what they can now farm. Yields climb steeply, roughly:

- Rank 1: 1 scrap
- Rank 2: 8 scrap
- Rank 3: 120 scrap

Rank must be readable at a glance (size, colour, silhouette). Acquiring a higher rank
needs its own upgrade track on top of the current four stats; which stat that is
(a harvest/power tier, or simply Damage plus health) is still to be decided.
`EnemyDef` in `Enemy.cs` already carries a `rank` field for this.

## Resources

1. Scrap (main): from world pickups and destroyed machines. Buys stat upgrades (the
   visible body parts).
2. Data (second): dropped by humans (keycards, radios, tablets all count as Data). Buys
   abilities and weapons (EMP pulse, drone helper, shoulder cannon). Rarer.
3. Cores (premium): from bosses, daily rewards, rewarded ads, IAP. Buys cosmetic skins and
   resource boosters. No speed-ups, no paid revives.

Prototype ships with Scrap only. Add Data once the core loop is fun.

## Stations

- Home dock (charging dock): bank scrap, buy body upgrades, respawn point. Grows with the
  robot (dock -> garage -> hangar).
- Data terminal: a hacked server elsewhere in the zone; spend Data on abilities. Purpose:
  make players explore. Map starts under fog with a signal ping towards the terminal.
  Keep the walk short in zone 1 (15-20 s). Guard it with humans, since they drop Data.

## Death

Only enemies can kill you, so it is uncommon. Respawn at the home dock for free, no ad.
The unbanked load is dropped where you died and can be recovered. Optional rewarded ad:
keep your load.

## Bosses

One per zone, as a soft gate:
- Pays a large resource jackpot (about 10-20 minutes of farming).
- Unlocks the next zone.
- Stat check, not skill check. Shows a recommended power number.
- Losing costs nothing; farm, upgrade, retry.
- Beaten bosses can be re-fought on a timer for a smaller payout.

## Rewarded-ad booster

Fixed 5-minute resource boost with a climbing multiplier:
2x -> 2.5x -> 3x -> 4x -> 5x (cap).

- Each ad starts a fresh 5-minute timer at the next step.
- Watching during an active boost upgrades the multiplier and refills to 5 minutes.
  Durations do not stack.
- Ladder resets daily.
- Button always shows the next step ("Watch: upgrade to 3x").
- Applies to scrap pickups and enemy drops only, not boss jackpots or Data.
- Balance costs around 1x play. If 5x burns content too fast, drop the cap to 4x first.
- Show the boost on the robot (glowing eyes / overclock aura that intensifies per step).

Other rewarded placements: double boss loot after a win, damage boost before a boss,
keep load on death.

## Monetisation

Rewarded ads plus IAP (Cores, skins), added after the loop is fun. Reference game earns
roughly half from ads and half from IAP.

## Build status

Done (grey-box, runs in the editor): joystick movement, auto-collect with capacity, dock
banking, four stat upgrades with visible parts (Capacity, Range, Speed, Damage), forms
1-3, HUD, saving, machine enemies (melee Sweeper, ranged Sentry), auto-attack, health
that recharges on the dock, death with the load dropped at the crash site.
See README.md for setup.

Next, in order:
1. Tune numbers (PlayerStats.cs, Enemy.cs); more upgrade levels and forms.
2. Entity ranks with steep yields, and the upgrade that unlocks each rank.
3. Zone boss with jackpot and zone unlock.
4. Data currency, human enemies, Data terminal with fog and ping.
5. Rewarded-ad booster (stub the ad call first), then Cores and skins.
6. Real art, sound, haptics; proper UI replacing the IMGUI HUD.
