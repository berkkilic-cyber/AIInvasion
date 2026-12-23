# Factory part 2: the factory map

## What changed
- The factory now has its own floor plan instead of the lab's. `Territory.Load(sector)` picks the lab or factory tables when the scene loads (travel reloads the scene, so this runs on every trip).
- Five rooms plus the Frenzy Room:

| Room | Rank | Size (m) | What's in it |
|---|---|---|---|
| Loading Bay | 1 (start, dock) | 24 × 18 | Box truck backed up to the wall, pallets, sheet stacks, crate stacks, hazard lines, dock office terminals |
| Conveyor Line | 1 | 38 × 8 | Two belt runs with crates riding on them, two sorting arms that sweep, snack machines |
| Paint Shop | 2 | 32 × 19 | Three spray booths, paint stains, drums, control cabinet rows |
| Press Hall | 3 | 28 × 42 | Three hydraulic presses whose rams slam down every 3.2 s, robot frames in bays, sheet stacks, road lines |
| Assembly Floor | 4 (largest) | 42 × 33 | Rows of half-built robots on racks, smelters, feed belt with an arm, coolant tank, the sealed exit |
| Frenzy Room | Frenzy | 26 × 18 | Same rules as the lab's, its own door off the Paint Shop |

- Rank gates: Loading Bay → Conveyor Line (rank 1), → Paint Shop (rank 2), → Press Hall (rank 3), → Assembly Floor (rank 4). The Frenzy door sits off the Paint Shop.
- Exit: "EXIT TO MILITARY BASE · LOCKED · REQUIRES: Megafoundry" sign above a sealed door in the Assembly Floor. As a Megafoundry at the door you get "The military base is being built. Next update." (`story.militaryAvailable` = false). Before that, the hint says what it needs.
- New Blender props (source: `docs/next-build/blender/rai_factory_props.py`): DeliveryTruck 1,596 tris, ConveyorBelt 264, SprayBooth 610, HydraulicPress 744, PressRam 205, SheetStack 150, RobotRack 580. Same RAI_ materials as everything else, prefabs in `Resources/Models/Props`.
- The moving parts (press rams, crates on belts, sorting arms) are kept out of the static merge and animated by `FactoryMotion`. They're visual only and have no colliders that move.
- The loading bar now counts the factory's 10 steps (it used the lab's 13).
- The lab is unchanged. Its tables were only renamed (LabZones, LabRooms, LabDoors).

## Screenshots
- `factory-rooms.png`: every room from the game camera, plus the whole map from above
- `factory-paintshop.png`: the Paint Shop, Frenzy Room and the exit sign
- `factory-exit.png`: a Megafoundry at the sealed military exit

## Performance (in the editor, after the static merge, everything on the map counted)

| | Renderers | Triangles | Materials |
|---|---|---|---|
| Factory whole map | 396 | 204,847 | 77 |
| Lab whole map | 430 | 239,660 | 73 |

Per room, factory: Loading Bay 91 / 38k, Conveyor Line 72 / 37k, Paint Shop 92 / 50k, Press Hall 92 / 58k, Assembly Floor 75 / 56k, Frenzy Room 19 / 10k.
Per room, lab: Assembly Lab 73 / 39k, Workshop 50 / 24k, Storage 42 / 30k, Main Corridor 66 / 37k, Server Hall 73 / 48k, Cooling Plant 45 / 38k, Hangar 98 / 71k, Foundry 67 / 50k, Frenzy Room 19 / 15k.
The camera only sees one or two rooms at a time, so the factory draws no more than the lab does. I haven't measured an on-device frame rate.

## What couldn't be done
- No on-device FPS number (no build was made, as the brief says).
- The hostile machines reuse the lab's models. In the factory they're shown under factory names (see part 4).

## Decisions to check
- Room sizes and where the gates are (all in `Territory.cs`: FactoryRooms, FactoryDoors).
- The Frenzy Room is off the Paint Shop, so a rank 2 robot can reach it, like in the lab.
