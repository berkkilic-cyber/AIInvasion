# Rogue AI — core loop prototype (Unity)

Playable grey-box of the main loop: move, auto-collect scrap, bank it at the dock,
buy upgrades, watch the robot change shape.

## Setup (2 minutes)

1. Open a Unity project (3D, URP or Built-in; Unity 2021.3 or newer, including Unity 6).
2. Copy the `Assets/RogueAI` folder into your project's `Assets` folder.
3. Create a new empty scene (File > New Scene > Basic).
4. Create an empty GameObject, add the **PrototypeBootstrap** component.
5. Press Play.

Everything else (arena, robot, dock, scrap, camera, HUD) is built at runtime from
primitives, so there is nothing to wire up.

## Controls

- Editor: WASD / arrow keys, or click-drag anywhere for the floating joystick.
- Phone: touch and drag.

## The loop

1. Drive up to lab equipment (the boxes with a dark screen). The robot zaps anything
   inside the cyan ring by itself; the object shrinks as its health bar drains and then
   bursts into scrap, which flies in. A little loose scrap also lies near the dock.
   Scrap comes in ranks: grey rank 1 near the dock (1 each), blue rank 2 further out
   (8), pink rank 3 at the edges (120). Yellow batteries are worth 5 pieces. The robot
   can only pick up ranks up to its own.
2. The tank holds a number of pieces, whatever they are worth. A full tank still swaps
   its cheapest piece for a more valuable one in range. When it is full, return to the
   cyan dock. Scrap is banked automatically.
3. While on the dock, the upgrade panel opens: Capacity, Range, Speed, Damage. Each
   upgrade adds or grows a visible part. Capacity and Damage double at every 10th level.
4. Each form has a level cap (5, 10, 15). When all four stats are at the cap, the panel
   offers Evolve: the vacuum becomes the Hacked Vacuum (rank 2), then the Quadruped
   (rank 3).

## Enemies and death

- Each ring has a melee machine and a slower ranged one of its rank (Sweeper and Sentry,
  Enforcer and Turret Mk2, Crusher and Siege Unit). They chase the robot when it comes
  close. Destroyed machines pop into scrap of their rank.
- A machine hits whenever the robot is inside its reach, and keeps moving while it
  does. With more Range than the enemy's reach, the robot can hit it from outside as
  long as it keeps backing away.
- The robot attacks by itself: anything inside the cyan ring gets zapped twice a second.
- Enemies give up once the robot is inside the dark disc around the dock. Standing on
  the dock recharges health.
- At zero health the robot restarts at the dock for free. Its unbanked load stays at the
  crash site under an orange beacon and can be picked up again, even with a full tank.

## Where to tune things

| What | File |
| --- | --- |
| Upgrade costs, stat values, health, form thresholds | `PlayerStats.cs` |
| Lab objects and enemy machines: health, damage, drops, how many, respawn delay | `EnemyDef.All` in `Enemy.cs` |
| Spacing between objects and between enemies | `EnemySpawner.cs` |
| Scrap value per rank | `RankValue` in `Pickup.cs` |
| Loose floor scrap: where and how much | `bands` in `PickupSpawner.cs` |
| Level cap per form, Evolve prices, leap interval | top of `PlayerStats.cs` |
| Attack rate | `PlayerCombat.cs` |
| Scrap density, battery chance, respawn rate | `PickupSpawner.cs` |
| Robot shapes per form, visible stat parts | `RobotVisuals.cs` |
| Arena size and obstacles | `PrototypeBootstrap.cs` |
| Camera angle and zoom | `CameraFollow.cs` |

Progress is saved in PlayerPrefs. The **Reset** button (top right) wipes it.

## Not in this build yet

Human enemies and bosses, Data currency and the second station,
rewarded-ad booster, Cores and skins, real art and sound.
