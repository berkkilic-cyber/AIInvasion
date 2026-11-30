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
5. War Machine: extra arms, shoulder weapons, armor. The far goal.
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

Each form has a level cap for the four stats. The dock offers Evolve once 80% of the
form's upgrades are bought, in any mix (32 of 40 in the first form). Maxing all four was
tried and dropped: it made every robot identical and the last levels a chore. Evolve is
one big purchase that changes the form, unlocks the next rank, raises the cap and lifts
any stat left behind to the old cap, so the new body starts fully fitted.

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

The HUD is drawn as rounded panels: a scrap counter pill, health and goal bars, and on
the dock an upgrade panel of cards. Each card has a chip in the colour of that stat's
part on the robot, showing its level, and a price button that is green only when the
player can afford it.

Portrait, one thumb. Status sits at the top inside the safe area, the load bar low down
near the thumb, the upgrade panel along the bottom while on the dock. A target being
consumed shows how much of it is left, counting down from 100% in step with its health
bar, and what it will pay ("40%  +13").

The floor is light so the dark robot and the coloured targets stand out. The camera
sits close while the collect ring is small and pulls back as Range grows, so the ring
always just fits the screen.

Feedback: a lab object inside the ring rattles under a warning mark until the robot
starts on it. Banking pours the load into the dock piece by piece while the scrap
counter counts up.

Every purchase has to show. The part that was bought swells to well over its size,
throws sparks in its stat's colour and settles at its new, larger size; the rest of the
body barely moves, so the eye goes to the part. Parts also start each form small (about
half size) and reach full size at the cap, so the difference from one level to the next
is large enough to see.

A new body starts bare. Evolve keeps the stat levels, but the tank, antenna, thrusters,
tool and extra weapons are not fitted until that stat is bought once in the new form, so
the first purchases after Evolve each add a whole part.

Walkers with knees and elbows (the Humanoid and War Machine: `_Shin_` under each leg,
`_Forearm_` under each arm) walk with them: the knee folds while its foot travels
forward, a free arm's elbow folds on the forward swing, and the body only bobs and leans
a little. A model without knees lifts the whole leg instead. Each footfall kicks up a
little dust. Code raises the thrusters from the hips to the lower back and the tank
above them. On the dock the camera aims at the middle of the body and pulls back for
tall forms, so the head stays below the status bars.

Parts grow gradually. In the first form a part is bought from nothing, so it starts as a
small stub and reaches full size at the level cap; the robot fills out step by step and
never changes all at once on one purchase. An extra arm is a gun pod set into the side
of the hull (right, left, then a second row further back), not a crane standing on top:
a part must look like it does its job. The Quadruped has no head: it is a hauling
machine, not a pet.

Motion is done in code, not with skeletons, because the robot is built from parts that
swap and grow: wheels spin, legs swing from the hip in diagonal pairs, the body bobs and
leans. It needs each leg or wheel set to be its own object with its pivot at the joint.

Firing: each arm's beam runs from its own tip (the tool's muzzle point for the first, a
pod's barrel for the others) to its own target. The tool and arms turn to face what they work on. The beam
stays on while the target is in range, swells on every hit and throws sparks; a target
bursts when it breaks. Nothing attacks through a wall, in either direction: the robot
has to go round through a doorway, and so does whatever is chasing it.

Enemies move the same way the robot does: a Sweeper's blades spin (faster when it
chases) and a Courier Bot's wheels roll with the ground it covers.

Text is set in one rounded display face (Lilita One, open licence), in capitals for
labels, with a dark outline where it sits over the floor. The currency is scrap, so its
icon is a brass hex nut, never a coin, and every price carries it.

The workshop: parking on the dock swoops the camera in low and close, with the robot
turning slowly in the upper part of the screen above the upgrade panel, so every
purchase is watched as it bolts on. Dragging is not used to spin it, because a drag is
how the robot moves. A separate build screen with part slots comes when there are part
choices to make; it grows out of this view.

Ideas noted from the reference game, not built: a pick-one-of-three reward at each
10th-level leap or Evolve (three parts to choose from, each worth several trips), and
a zone goal collected from targets (their key cards).

## Humanoid (first version built)

The fourth form. There is no fourth rank of scrap or zone yet, so evolving into it gives
a new body, more health and a higher level cap (60), not new scrap; its prices are
guesses. Its limbs move in code like the Quadruped's: legs swing from the hip, a free arm
swings against them, an arm holding a part swings only a little and aims. The Arms upgrade fills
its hands: arm 2 is a laser in the right hand, arm 3 a cutter in the left, arm 4 a
shoulder pod. These are fixed for now; choosing what goes in each hand (the slot system)
is the next step, with the magnet, shield and drone bay parts already modelled.

## Heavier bodies are slower

Speed levels carry over on Evolve like the other stats, but a heavier body gets less out
of them: the Humanoid moves at 75% and the War Machine at 60% of what the level gives,
the vacuums and the Quadruped at 100%. So the Quadruped tops out at 8.5 m/s, a new
Humanoid starts at about 6.4 and reaches 7.5, a new War Machine starts at 6.0 and
reaches 7.2. Evolving costs pace and upgrades win it back. The multipliers are
`FormSpeed` in `PlayerStats`; the dock shows the real figure.

## War Machine (the far goal)

The fifth form and the reason a Humanoid keeps working. Evolve costs 5,000,000 scrap,
about two and a half times everything a Humanoid spends on upgrades, so it takes many
sessions even with boosts. The player sees only its name on the goal line and the Evolve
row; the body is a surprise. It uses the Humanoid's part names, so the same code drives
it. Until `Resources/Robots/WarMachine` exists, a Humanoid at 1.6 size stands in. The
price is a guess, not measured.

## Weapons look different

Every tool has its own beam, so a new body or a new hand part changes what the fight
looks like: the vacuum's thin blue crackling spark, the hacked arm's orange torch, the
quadruped's fat green plasma ray, the Humanoid's hard red laser, the cutter's jagged
yellow arc, a gun pod's light tracer, the War Machine's wide violet cannon. Hit sparks
take the beam's colour. Styles are a table in `PlayerCombat`.

## Supply drops (ads that turn up in the field)

Two offers that appear on their own, both the player's choice and both placeholders
like the other ads:

- The supply pad, a fixed disc in the Main Corridor left of the lab door. A drone brings
  a crate about a minute into a session and then four minutes after each one is taken,
  and waits there. A label over the pad shows the reward, or "NEXT DROP m:ss" while it
  is empty. Standing on a loaded pad shows one button above the load bar.
- The flash offer, a small card at the left edge for 20 seconds, every 2.5 to 4.5
  minutes, anywhere except the dock.

Rewards differ: scrap worth 5 full tanks (3.5 for a flash offer), a golden crate worth 10
(1 in 5 pad drops), or a power surge, triple damage for a minute. A full tank is the
robot's capacity in the best scrap it can collect, so a drop saves five to ten trips at
every stage without skipping a whole form. A drop also gets 60% of the player's
scrap multiplier, never less than x1: x1.2 at x2, x1.5 at x2.5, x1.8 at x3, x2.4 at x4,
x3 at x5. Scrap
goes straight to the wallet. All numbers are at the top of `SupplyDrop`.

## Shop (placeholder purchases)

SHOP at the top right opens a card with: No Ads (every ad reward at once, no video),
Double Scrap (everything banked x2 for good, on top of the ad boost), three scrap packs
worth 20%, 60% and 150% of the next goal's price, and a starter bundle (the double plus
a 30% pack) offered once after the first Evolve. No store is connected: buying applies
the effect at once, prices are made up, and RESET forgets purchases. `Shop.Buy` is where
the App Store purchase goes. Forms are not sold and there is no second currency.

## Settings

SETTINGS at the top right replaces the old test RESET button. Three rows: music on or
off (remembered), restore purchases (a placeholder until a store is connected; Apple
requires the button), and erase progress, which takes two taps within four seconds and
also forgets placeholder purchases. Erase is a testing tool: it shows in the editor and
in development builds only, never in a release build. No sound-effect or vibration switches yet, because
the game has neither.

## Music

Three tracks in one key and instrument set, so they cross-fade without a jolt: the field
track while exploring rank 1 rooms, the danger track in rank 2 and 3 rooms, the workshop
track on the dock. A track that fades out is paused and resumes where it stopped.
Files are in `Resources/Audio`; volume and fade time are on `MusicPlayer`. No sound
effects yet.

## Territory

The level is one lab building, not an arena: rooms joined by doorways, the dock in the
middle of the Assembly Lab. Rank 1 is the Robotics Lab (Assembly Lab, Workshop, Storage,
Main Corridor), rank 2 the Server Wing (Server Hall, Cooling Plant), rank 3 the
Prototype Hangar. The corridor is the hub: the Server Hall and the Hangar both open off
it, and the Cooling Plant gives a second way into the Hangar.

Every room looks like what it is. Floors are tiled, each room in its own colour and tile
size. Walls have a pale top so they read from above. A doorway has two tall posts and a
threshold in the rank colour of the zone it leads into, so a blue door means rank 2
hardware beyond. Equipment stands where it would in a real lab, never at random:
terminals along a wall, bench rows facing each other in the Workshop, crate blocks in
Storage, rack rows with cable runs and vents in the Server Hall, a marked bay for every
test rig down both walls of the Hangar with a roadway between. Paint on the floor (bay
outlines, guide lines, hazard frames) does much of the work. Only things that move get a
random home, inside a room of their own rank. The HUD names the room the robot is in.

The plan lives in `Territory.cs` as three small tables (rooms, doors, placements). Walls
are worked out from them, so adding a room or a door is one line.

Doorways are open: nothing is locked. A weak robot may walk into the Server Wing; it
just cannot collect the scrap and will not last long. Locks, zone goals and bosses come
later.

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

## Rewarded ads (placeholder built)

Rewarded only, always the player's choice, never an interruption. Three offers, each at
a moment the player already wants something. There is no ad network yet: "watching" is
a 1.5 second placeholder screen (`Ads.cs`), so the offers can be judged in play first.

- Boost: a line above the upgrade panel at the dock. Rules below.
- Double the haul: the same line, for 8 seconds after banking a load at least 70% full.
- Revive: on destruction, a choice between getting up on the spot with the load (ad) and
  going back to the dock. Once per outing.

### Boost


Fixed 5-minute resource boost with a climbing multiplier:
2x -> 2.5x -> 3x -> 4x -> 5x (cap).

- Each ad starts a fresh 5-minute timer at the next step.
- Watching during an active boost upgrades the multiplier and refills to 5 minutes.
  Durations do not stack.
- Ladder resets daily.
- Button always shows the next step ("Watch: upgrade to 3x").
- Applies to scrap pickups and enemy drops only, not boss jackpots or Data. In the
  prototype it is paid out when a load is banked, and the ladder lasts for the session.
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
