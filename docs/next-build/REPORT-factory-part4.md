# Factory part 4: hostile machines and bosses

## Bosses
Six factory bosses in `balance.json`. Each uses a lab boss model with a new colour, and the lab boss's stats at the factory's level:

| Boss | Model | Level | Rank |
|---|---|---|---|
| Shift Supervisor | Foreman, yellow | 8 | 1 |
| Conveyor King | Forklift, green | 12 | 1 |
| Overspray | Mainframe, red | 22 | 2 |
| The Press | Core Guardian, steel | 45 | 3 |
| Quality Control | Gatekeeper, teal | 50 | 3 |
| Plant Manager | Prototype Zero, orange | 60 | 4 |

- They come up in the factory's Frenzy Room in that order (`sectors.factory.frenzyBosses`). The lab keeps its own list.
- Rewards are the lab's ×8 through `incomeScale`. Defeats are saved per sector and drive the factory story logs. Analytics use the existing SectorBossDefeated event, with no new parameters.
- Screenshot: `factory-bosses.png`. Triangles: 870 to 1,826 each.

## Hostile machines
These reuse the lab's machines (models, one attack each, stats), shown under factory names (`sectors.factory.names`):
- Sweeper → Floor Scrubber
- Sentry → Gantry Turret
- Enforcer → Line Enforcer
- Turret Mk2 → Paint Turret
- Crusher → Crate Crusher
- Siege Unit → Siege Loader
- Scuttler → Bolt Scuttler
- Workstation → Shift Terminal
- Courier Bot → Parts Runner
- Vending Machine → Snack Machine
- Server Rack → Control Cabinet
- Lab Drone → Inspection Drone
- Test Walker → Line Walker
- Prototype Rig → Robot Frame

The new names show in the boss bar and in the log lines. Saves, missions and analytics keep the lab names, so no events change.

## What couldn't be done today
- New Blender models for the bosses and machines. They're recoloured lab models for now. This is the next art job.
