# Factory look rework (1.3)

Berk's playtest said the factory felt like the lab. This pass changes the map and the look. The camera zoom is unchanged.

## Fixes from the playtest
- **Wheels:** the Hacked Forklift and the Loader now have a front axle and a rear axle. Each one spins about its own centre. The Crane Crawler's tracks are not spun.
- **Megafoundry on the dock:** a HIDE handle above the upgrade panel folds it down to one UPGRADES bar. The robot then sits just above the middle of the screen. The camera stays at the same distance and only slides along its own up axis (`camera.dockFoldedLift` in balance.json). The panel opens again when you tap UPGRADES or leave the dock. This works in the lab as well.
- **HUD:**
  - The dock tabs now size to their text, so LOGS no longer covers the memory count.
  - No story log shows behind the boost banner while you are on the dock.
  - The exit row now reads "MILITARY BASE / Sealed until the next update".
  - TRAVEL has a truck icon.

## New floor plan
- **Loading Bay:** the start room, with the dock, two truck bays, pallet storage and the dispatch counter.
- **Conveyor Line:** the long hall to the west, with two moving belt runs, sorting arms and a break corner.
- **Paint Shop:** north of the Conveyor Line, with paint mixers, three spray booths and a mixing corner.
- **Press Hall:** three presses, plus robot frames in bays on both sides.
- **Assembly Floor:** the tall east hall. Racks of half-built robots line both sides of the lane to the sealed military base exit.
- **Frenzy Room:** in the north-west corner.

## Look
- **Floors:**
  - Concrete slabs with saw cuts and oil wear (Loading Bay, Press Hall).
  - Steel tread plate (Conveyor Line, Frenzy Room).
  - Sealed epoxy (Paint Shop, Assembly Floor).
- **Walls and doors:**
  - Brick walls with a steel coping, and a steel I-beam column every 6 m.
  - Door posts wrapped in hazard stripes, with the rank lamp on top.
- **Light and ground:**
  - Warm sodium light and a warmer ambient fill.
  - Dark asphalt outside the walls.
- **Robots:**
  - Every machine in the factory has warm gunmetal bodies, machinery-green casings and warmer steel.
  - Rank colours are unchanged, so the colour language still holds (`sectors.factory.paint`).
- **Scrap sources:** the lab furniture is replaced with factory machines (`sectors.factory.models`):
  - Welding Station in place of the Workstation.
  - Parts Dispenser in place of the Vending Machine.
  - Paint Mixer in place of the Server Rack.
  - Each new model has the same footprint and height as the piece it replaces.

## Checks
- 48 of 48 EditMode tests pass.
- The lab loads as before: lab walls and lab light.
- Scrap on the map at load, divided by 8 to compare with the lab. Roaming spawns vary by a target or two per load.

| Rank | Lab | Factory (÷8) | Factory vs lab |
|---|---|---|---|
| 1 | 188 | 173 | 92% (same as before) |
| 2 | 1,824 | 1,824 to 1,984 | 100 to 109% |
| 3 | 24,960 | 24,720 | 99% (2 robot frames added back) |
| 4 | 37,440 | 37,440 | 100% |

## New assets
- **Blender builder scripts** (in docs/next-build/blender):
  - rai_factory_walls.py
  - rai_factory_sources.py
  - rai_factory_bots.py, with the F0/F1 axles split
- **Materials:** RAI_Brick and RAI_Concrete.
- **Prefabs:** in Resources/Models/Building/Factory and Resources/Models/Factory.
