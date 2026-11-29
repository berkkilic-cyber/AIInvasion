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

## Entity ranks

Every harvestable thing (floor scrap, machines, later humans) comes in visible ranks.
A higher rank is harder to acquire and pays out far more, so the player feels each
evolution in what they can now farm. One piece is worth:

- Rank 1: 1 scrap
- Rank 2: 8 scrap
- Rank 3: 120 scrap

Rules:
- Scrap is hard-gated: a piece above the robot's rank cannot be collected. It stays
  visible so the player wants it. The robot's rank is its form (form 1 = rank 1).
- Enemies are soft-gated: any rank can be attacked, higher ranks are simply too strong
  early. Their loot is ranked scrap, so it obeys the same gate.
- Ranks are placed by distance: rank 1 around the dock, rank 2 in the middle ring,
  rank 3 at the edges, each guarded by enemies of the same rank.
- Rank must be readable at a glance (size, colour, stripes on enemies).

## Evolve

Forms no longer come from a total-upgrade count. Each form has a level cap for the four
stats. When every stat is at the cap ("complete these upgrades first"), the dock offers
one big Evolve purchase that changes the form, unlocks the next rank and raises the cap.

Pacing target: first evolution at 4-5 minutes (the hook), second at 15-20 minutes, each
later one longer again. The deeper the player is, the longer the next goal takes, which
is where boosts, ads and purchases become attractive.

## Upgrades: many small steps

The feeling of constant increase is the key. So there are many cheap levels, each a
small, readable step (+1 piece, +1 damage, +0.1 m/s), and the player can afford
something on nearly every trip to the dock. Level caps per form: 10, 25, 45 (180
upgrades in total across the three prototype forms; more forms add more).

Each stat has its own price and its own price growth, so the prices spread apart as the
game goes on. Speed and Damage are drip stats (8% more per level): there is always one
to buy. Capacity and Range pull away (18% per level) and become things to save for.

Arms is the dearest upgrade (120, 1,200, 15,000 scrap for arms 2 to 4). Every arm works
on its own target, so each one multiplies how fast the robot harvests. Arms are a
choice, not a requirement for Evolve, and each one is visible on the body. This is the
first step towards parts and builds.

The tank counts pieces, not scrap value, so what a trip brings home jumps with each rank.
Capacity and Damage also leap at every 10th level (+50% of their base value). The dock
panel shows the next value before buying, so a leap is visible in advance.

## Parts and builds (direction, not built yet)

The robot is technology, so it can be extended without limit: arms, legs, wheels,
weapons, lasers, drones. Instead of one fixed set of stats, later upgrades are parts
that bolt onto slots, each visible on the body. Different part choices give different
builds (a fast collector, a long-range sniper, a multi-arm harvester that works several
targets at once), so two players' robots look and play differently. This replaces the
reference game's "more tentacles" upgrade and is our main point of difference.

## Scope rule

Fewer features is better for the MVP, above all fewer features that exist only to
monetise. No missions, shop, VIP, idle generators or extra currencies until the core
loop is proven. We take inspiration from the reference game; we do not copy it.

## Screen

Portrait, one thumb. Status sits at the top inside the safe area, the load bar low down
near the thumb, the upgrade panel along the bottom while on the dock. A target being
consumed shows its progress and what it will pay ("40%  +13").

The floor is light so the dark robot and the coloured targets stand out. The camera
sits close while the collect ring is small and pulls back as Range grows, so the ring
always just fits the screen.

Feedback: a lab object inside the ring rattles under a warning mark until the robot
starts on it. Banking pours the load into the dock piece by piece while the scrap
counter counts up.

Ideas noted from the reference game, not built: a pick-one-of-three reward at each
10th-level leap or Evolve (three parts to choose from, each worth several trips), and
a zone goal collected from targets (their key cards).

## Harvesting

Most scrap comes from destroying things, not from the floor (as in the reference game,
where the alien eats people). Three kinds of target, each behaving as makes sense for it:

- Passive lab objects (workstations, vending machines, server racks, prototype rigs):
  stand still, the bulk of the income. Coloured like the scrap they drop.
- Neutral runners (courier bots, lab drones, test walkers): go about their own business
  near their home and run away when the robot comes close. Slower than the robot and
  tied to their patch, so they can always be caught with one thumb.
- Hostile machines: come for the robot, fight back, pay more.

How fast a target is consumed must be visible: its health bar drains and the object
shrinks. With enough Damage a target goes in one hit, which is the feeling of power.
A thin layer of loose rank 1 scrap stays near the dock, since the first form is a vacuum.

The tank needs no "full" message. When full it quietly swaps its cheapest piece for a
better one in range. Everything is automatic: the game is played with one thumb.

## Kiting

Enemies hit hard. A machine hits whenever the robot is inside its reach and keeps
moving while it does; there is no pause to exploit. Ranged machines are slow. So only
a robot whose Range beats an enemy's reach, and which keeps backing away at the enemy's
pace, can hit it without being hit. Enemies repair themselves after several seconds out
of combat.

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
1-3 reached by Evolve, destroyable lab objects and machines in three ranks placed by
distance, piece-based capacity with leaps, enemies that can only be kited by out-ranging
them, extra arms that each work their own target, HUD, saving, auto-attack,
health that recharges on the dock, death with the load dropped at the crash site.
See README.md for setup.

Next, in order:
1. More forms and level caps beyond form 3; keep tuning (PlayerStats.cs, Enemy.cs).
2. Zone boss with jackpot and zone unlock.
3. Data currency, human enemies, Data terminal with fog and ping.
4. Rewarded-ad booster (stub the ad call first), then Cores and skins.
5. Real art, sound, haptics; proper UI replacing the IMGUI HUD.
