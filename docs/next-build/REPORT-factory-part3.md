# Factory part 3: the factory economy

## What changed
- `balance.json` → `sectors.factory`: `costScale` 8 and `incomeScale` 8.
  - Every price in the factory is ×8: upgrades, arms, Evolve.
  - Every income is ×8: scrap pieces and batteries, kill and boss rewards, caches. Rewards sized from a full tank or from the goal price (missions, supply drops, gifts, drones) follow automatically.
- `sectors.factory.evolveCosts` = [960, 160,000, 8,000,000, 11,360,000], the lab's ×8, written out so they can be tuned on their own.
- Factory-only placements (`sectors.factory.places`) and guarded caches (`sectors.factory.caches`), one cache per rank, each with its warden.
- The lab reads none of this. With no sector block it uses scale 1 and its own lists, so lab numbers are unchanged.

## Timing check
Prices and income move together, so minutes per evolution in the factory equal the lab's as long as the map holds the same scrap. I checked that in play mode. "Stock" is the scrap value of everything standing on the map at load, bosses left out, divided by 8 to compare in lab units:

| Rank | Lab targets / stock | Factory targets / stock (÷8) | Factory vs lab |
|---|---|---|---|
| 1 | 28 / 188 | 25 / 173 | 92% |
| 2 | 28 / 1,824 | 28 / 1,824 | 100% |
| 3 | 30 / 24,960 | 26 / 24,720 | 99% |
| 4 | 18 / 37,440 | 18 / 37,440 | 100% |

The first pass had rank 2 at 65% and rank 3 at 86%. I added four Paint Turrets to the Paint Shop and a Siege Loader and a Crate Crusher to the Press Hall to bring them level.

So the expected minutes match the lab's measured run (1.1 night, every boost): Forklift → Loader about 0.5 min, Loader → Crane Crawler about 6.6 min, Crane Crawler → Press Titan about 35.6 min, Press Titan → Megafoundry about 95.5 min.
- This is a projection, not a new bot playthrough. A full bot run in the factory needs the editor in front for about 50 minutes, so I didn't run one today.
- Head Start is unchanged, as decided.

## Decisions to check
- 8/8 keeps the pace the same as the lab with bigger numbers. To make the factory slower, lower `incomeScale` (for example 6 makes everything about 33% slower) or raise single `evolveCosts`.
