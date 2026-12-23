# Factory part 5: factory story logs

## What changed
- 12 logs with the brief's text, in `balance.json` story.logs (`sector: 2`) and in `en.txt` (title, text and hint for each).
- Triggers: reaching the factory, the factory form (Loader to Megafoundry), each factory boss's first defeat, and a Megafoundry at the factory exit.
- They follow factory progress only. Lab progress never unlocks one, and the lab's 14 logs still follow lab progress wherever the robot is.
- The LOGS list shows the factory logs only once the factory is unlocked, so a lab-only player isn't shown 12 locked factory hints.
- `story.militaryAvailable` = false. The exit line is "The military base is being built. Next update."
- No Hud card was added, so the Android Back() list needs nothing new.

## Tests
- EditMode: 48 of 48 pass. That's the 47 existing tests plus a new one, `FactoryLogsFollowTheFactoryOnly`.
- `TheShippedListAndTextsAreComplete` now expects 26 logs (14 lab and 12 factory) and checks that all 12 factory logs have their texts.
