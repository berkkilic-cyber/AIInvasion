# Report: the eight story scenes (1.3)

Branch `claude/project-thread-cgz13v`, on top of the factory look work. Nothing archived, uploaded or submitted.

## What changed

Eight short films play inside the game, built from the game's own models at runtime. While one is on, the game is stopped, the HUD is hidden and the music is turned down. Each plays once per save, and a tap skips it (after 0.6 s, and only after the steering finger has been lifted). The game's own camera is not changed.

| Scene | When it plays | Written length |
|---|---|---|
| Wake up | First launch on a new save, under the loading screen | 26 s |
| Evolution (4 lab, 4 factory) | Reaching each form | 4 s |
| Boss entrance (7 bosses) | A boss first notices the robot, if it was never beaten | 3.4 s |
| Copies | First memory core | 6.5 s |
| The six | First win over the Core Guardian in the lab | 8 s |
| Exit | OPEN on the exit door, then straight to the factory | 12 s |
| Delivery | First arrival in the factory | 10 s |
| Shipping | Reaching the factory's exit | 10 s |

The text logs stay as extra jokes. Old saves skip the wake-up, and skip Copies if they already have a core.

## Changing things

- Lengths, on/off, skip delay and music level: `story.scenes` in `Balance/balance.json`.
- All words: `scene.*` in `Strings/en.txt`.
- A new factory boss gets an entrance when a `scene.boss.<id>` line is added. Without one it has no scene.
- Shipping starts from `Story.AtFactoryExit`, so it follows the exit wherever the map puts it.
- To watch any scene without changing the save: press Play, then menu Robovore > Story scenes (press Play first).

## Please note

- **Tracking prompt:** on a new save it now appears after the wake-up scene, not before it.
- **New analytics event to define in the Unity dashboard:** `story_scene` with `scene` (string), `skipped` (bool), `seconds` (int).

## Tested

- 59 of 59 EditMode tests pass in Unity on commit 60785e7 (11 are new).
- All 19 clips were filmed in the editor in a separate copy of the project. The contact sheets and the reel are on branch `claude/project-thread-rbpztf` (commit 71e7920b), in `docs/next-build/story-scenes/`.

## Not tested

- On a phone: speed, memory and safe areas.
- Sound by ear. The clips have sound at normal levels, but nobody has listened to them.
- Triggers in normal play. Only the wake-up started by itself; a filming tool started the others.
- Tap to skip, by hand.

## Known small flaws

- Delivery: the forklift's shadow is faint, so it can look slightly off the ground.
- Wake-up: teal blocks show for about the first quarter second in the editor. Probably the editor still compiling shaders, but that is not proven. Check it on the phone. This moment is trimmed from the reel.
