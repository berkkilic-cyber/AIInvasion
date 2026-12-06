# Part 1: collector drones become independent workers

Status: built, tested in the editor, committed on v1.1. Not pushed, no build made. Not tried on a phone.

## What was wrong before

The drones were not workers. They were a second, smaller tank that hovered at the robot's shoulder.

- A drone could only pick up when it had "credit", and it earned 0.10 credit for each piece **the robot** absorbed. So it lifted about one piece for every ten of yours, and nothing at all while you fought, shopped or stood still.
- With the robot's tank full the robot absorbs nothing. Credit then trickled in at 0.4 pieces a second, into a hopper of 15% of the tank. Once that was full the drone stopped completely.
- It chose the piece nearest the robot, inside about 1.5 rings of the robot, so it competed with you for the same scrap.
- It only delivered when the robot walked to the dock, and its hopper was lost with the tank on death.
- Away from the game it used a separate formula: 1.5 minutes of play per drone per hour, for 2 hours (more with AWAY HOURS).

## What it does now

Each drone runs its own loop and never looks at the robot's tank: out from the dock, to the nearest loose scrap, pick up until the hold is full, back to the dock, unload into the dock storage, out again.

- **Targets**: the piece nearest the drone that no other drone has reserved. Scrap within 7 m of the robot is left for the player. If the robot (or anything) takes a drone's target, it picks another in the same frame.
- **Never taken**: golden Frenzy scrap, anything inside the Frenzy Room, guarded cache scrap, a dropped load, loot from machines you just destroyed, and ranks the robot cannot use yet.
- **Looks busy**: it flies at 7 m/s and leans into the turn, dips to the floor for each piece (0.35 s), and over the dock it drops a few pieces with a puff of gold and a sound.
- **Storage full**: the drone parks low over the dock with its rotors idling and its hopper showing full, until the robot comes by. Walking onto the dock empties the storage into the wallet. Nothing to tap.
- **Away**: the storage fills at the same rate until it is full. The welcome-back card now shows the storage (and still offers x2 for an ad).

### How the rate is kept exact

Scrap per minute per drone is a config value (`drones.scrapPerMinute`, one per form). A drone earns it for every second it is at work, and hands it over when it unloads. The pieces it lifts are what the work looks like; their own value is not what is paid. I did it this way because floor scrap near the dock is rank 1, so a late-game drone paid by the pieces would earn almost nothing. Flight speed and hold size therefore set how the loop looks (a trip is 20 to 30 seconds), not what it pays.

## Numbers

Player's own scrap per minute is from the unboosted scripted game of build 12 (everything banked, per minute, in that form).

| Stage | Player, scrap/min | Drone before (at best) | Drone now, each | Dock storage (3 h of one drone) | Next evolution |
|---|---|---|---|---|---|
| Early: Hacked Vacuum | 1,070 | about 100, only while you collect | 50, always | 9,000 | 20,000 |
| Middle: Quadruped | 10,200 | about 1,000, only while you collect | 500, always | 90,000 | 1,000,000 |
| Late: Humanoid | 23,000 | about 2,300, only while you collect | 1,150, always | 207,000 | 1,420,000 |

- "Before" is read from the old code (one pickup per ten of the robot's), not measured. It was a ceiling, reached only while the robot was actively collecting with room in its tank.
- "Now" was measured in the editor on your save (Humanoid, two drones, POD SIZE and DRONE SPEED at 5, so 4 x the base rate): 5,377 scrap in 35.1 s from two drones, which is 4,596 per drone per minute against a configured 4,600. The robot's tank was full (252 / 252) the whole time.
- In 70 s of play the two drones never held the same target (checked every frame).

## Decisions I made for you (all in `balance.json`, section `drones`)

1. **The rate is about 5% of the player's own income per drone** (12, 50, 500, 1150, 1150 by form). The old ceiling was 10%, but it was rarely reached and paid nothing offline. At 10% a full storage would be 18% of the Quadruped's evolution. Change `scrapPerMinute` if you want them stronger.
2. **The three drone upgrades keep their levels and change meaning.** POD SIZE: +20% drone scrap per level and a bigger hold. DRONE SPEED: +20% drone scrap per level and faster flight. AWAY HOURS is now called STORAGE: +0.5 h of storage per level (3 h to 5.5 h).
3. **I cut STORAGE to +0.5 h per level, not +1 h.** With everything at 5 a drone earns 4 x the base rate; at +1 h per level a full storage at the Humanoid would have been 2.2 million scrap, more than the whole evolution to War Machine. At +0.5 h it is 1.5 million. That is still very generous for a maxed player, and I would look at this number first.
4. **The welcome-back card stays**, with its x2 ad button, because removing it would remove an ad placement you did not ask me to remove. It appears after 10 minutes away when there is something in the storage.
5. **Drone scrap is paid as it is**: Scrap Sense, Double Scrap and the ad boost do not multiply it.
6. A haul still waiting on the old away card moves into the storage as it is on first launch.

## Tests

`Assets/RogueAI/Editor/Tests/DroneTests.cs`, 9 tests, all pass (Unity Test Runner, EditMode): nearest to the drone not the robot; collects with the tank full; skips scrap near the robot; two drones never share a target (200 random layouts); a vanished target is replaced at once; storage stops at capacity in play; storage stops at capacity away, and an hour pays the same in play and away; no drones no scrap; every drone line is in the strings table.

## New in the project

- **A strings table** (`Assets/RogueAI/Resources/Strings/en.txt`, read by `Strings.cs`). There was none: all text was written in the code. The lines I added or changed for this part come from it. The game's existing text has **not** been moved into it.
- **A test folder** (`Assets/RogueAI/Editor/Tests`). There were no tests before.
- Analytics: `drone_storage_full` and `drone_storage_collected` are sent. `drone_granted_free` and `drone_purchased` come with Part 3.

## Not done, or not verified

- **Frame rate on the oldest supported iPhone: not checked.** I have no device. The most drones a player can own is two, and each looks for a target only when it needs one, so the cost is small; the editor stayed at 60 fps. The project supports iOS 15, so the oldest phone is an iPhone 6s.
- The storage has no display of its own in play yet (how full it is, a way to see it from across the map). That is Part 3.
- The recording (`drones-part1.mp4`, beside this file) is from the editor in phone view at the game's own camera, not from a phone. It skips about 5 seconds in the middle where the editor dropped frames. At the Humanoid's camera height the drones are small on screen; they are easy to follow in the early forms, where the camera is closer.
- I recompiled while the editor was still in Play mode from your session, which broke that play session. Your save was copied first and put back.
