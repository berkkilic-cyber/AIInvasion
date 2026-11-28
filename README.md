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

1. Drive over grey scrap (1) and yellow batteries (5). They fly in when inside the cyan ring.
2. When the load is full, return to the cyan dock. Scrap is banked automatically.
3. While on the dock, the upgrade panel opens: Capacity, Range, Speed, Damage.
4. Each upgrade adds or grows a visible part. At 5 total upgrades the vacuum becomes
   the Hacked Vacuum; at 12 it becomes the Quadruped.

## Enemies and death

- Red Sweepers (melee, near the dock) and purple Sentries (ranged, further out) chase
  the robot when it comes close. Destroyed machines pop into scrap.
- The robot attacks by itself: anything inside the cyan ring gets zapped twice a second.
- Enemies give up once the robot is inside the dark disc around the dock. Standing on
  the dock recharges health.
- At zero health the robot restarts at the dock for free. Its unbanked load stays at the
  crash site under an orange beacon and can be picked up again, even with a full tank.

## Where to tune things

| What | File |
| --- | --- |
| Upgrade costs, stat values, health, form thresholds | `PlayerStats.cs` |
| Enemy types, health, damage, drops, how many | `EnemyDef.All` in `Enemy.cs` |
| Enemy respawn delay and spacing | `EnemySpawner.cs` |
| Attack rate | `PlayerCombat.cs` |
| Scrap density, battery chance, respawn rate | `PickupSpawner.cs` |
| Robot shapes per form, visible stat parts | `RobotVisuals.cs` |
| Arena size and obstacles | `PrototypeBootstrap.cs` |
| Camera angle and zoom | `CameraFollow.cs` |

Progress is saved in PlayerPrefs. The **Reset** button (top right) wipes it.

## Not in this build yet

Entity ranks, human enemies and bosses, Data currency and the second station,
rewarded-ad booster, Cores and skins, real art and sound.
