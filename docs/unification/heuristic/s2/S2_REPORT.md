# S2 report: manufacturing, recipe planning, workshops, upgrades (P4, H4-H6)

Branch `unity/poc` (R91, one agent). From `8df1db0`. The heuristic brain is scripted reasoning over the catalogue (mechanical/reference evidence), never learned. Unified mode only; legacy is untouched. Numbers are in `S2_NUMBERS.json` beside this file, and the full suite output is in `FULL_TEST_OUTPUT.txt`.

## Verdict

**The S2 gate is not met: 4 of 20 held-out seeds (900001-900020), with 6 tribes of 12 for 40 days.** The gate needs at least 3 different manufactured goods made and then used, and no collection stall before day 30, on 15 of 20 seeds.

- Every seed makes and eats cooked fish (1,506 made, 1,463 eaten).
- 15 of 20 seeds make and use at least 2 goods; the second is the stone hammer, used as a tool for labour (75 made, 132 labour uses).
- 4 seeds reach 3 goods: 900010 and 900020 (axe), 900015 (planks), and 900017 (axe and planks).
- Collection stalls (3 days in a row under 5 units) on 3 seeds: 900008 from day 29, 900016 from day 21, 900003 from day 35.
- Across all seeds, mean collection per day is 31.6 (days 0-9), 22.3 (10-19), 12.6 (20-29) and 10.7 (30-39). So collection still declines, but it no longer reaches zero on most seeds.
- Workshops: 62 primitive hearths (BLD-054) and 59 carpenters (BLD-055) completed. Upgrades: 2, both woodcutter's shelters L1 to L2 (BLD-005, seeds 900015 and 900017), built with planks.
- Deaths over 40 days: wound 7, exposure 3, starvation 2, disease 2. Alive at day 40: 0.990.

Manufactured goods are counted as "used" only by real physics events:
- food: `Consumed` with reason Eaten;
- materials: `Consumed` with reason Built;
- furnishings: `FixtureInstalled`;
- tools: `InteractionCompleted.ToolLot`, a lot crafted in the same run.

Founders' endowment axes are listed apart ("endowment Axe as tool", 843 uses) and do not count. An earlier count that included them gave 4/20 too, but with the wrong goods.

## What was built

1. **Goal stack (D16.5)** (`HeuristicPolicy.Make.cs`, `HFrame` in `HeuristicMind.cs`).
   - Two new intentions, `Make` (a ware some recipe produces) and `Upgrade` (a building's next level), are scored by the same utility as all others.
   - Their plans live on a persistent stack of frames in the person's mind: make, obtain, build, upgrade and install. Each frame keeps what was already done for it: inputs laid out, labour found complete, materials found not needed, recipe worked, site placed.
   - Each decision expands the top frame by at most 10 steps, with at most 6 frames. Interruptions by thirst, sleep or a fight leave the stack in place, and a begun stack keeps a commitment bonus.
   - A failed frame gives the intention up for 1,500 ticks plus patience, with a finding.
   - Everything is read from catalogue rows: `RecipeDef` inputs and outputs, and the WorkInput, RecipeWork, Install, PlaceSite B>=2, Contribute and Labour rows. A new recipe row needs no decision function.
   - Search depth and expansions of the old planner are unchanged (3 and 96).
   - The memory cap went from 128 to 192, and buildings and sites are now forgotten last (they are landmarks).
2. **Value of goods (generic):**
   - a food by half its nutrition plus a quarter of hunger;
   - a tool by the labour it saves on rows the person itself has worked (1000 minus the multiplier);
   - a furnishing by its fixture row's reliefs, when a building with a free fixture slot is believed known;
   - an upgrade by the storage and fixture slots it adds.

   A candidate is scored only when its station is reachable and every input has a means the person knows of.
3. **Uses:**
   - Eating cooked fish goes through the existing Eat row; raw fish has nutrition 0.
   - A carried tool row is preferred when it shortens the row: the axe on wood, the hammer on any site.
   - Furnishings are installed into a building with fixture slots (L2 and above).
   - Planks are a construction material.
4. **Physics (commit 21f9bd9):**
   - InSettlement area: 2 completed buildings within 6 nodes (or one with 8 or more places).
   - Recipe selected by the laid-out inputs at a station with several recipes, matched exactly.
   - TAKE from a building: output, then storage, then the laid-out inputs. A store take of more than the lot holds takes the lot.
   - UN4-b upgrade sites on a standing building (`PlaceSite` B>=2; completion raises the level).
   - `InteractionCompleted` carries the effect kind, the tool and the tool lot.
5. **Runner and viewer:**
   - `god-train heuristic` gains per-seed made, used and used_how counts, workshops, upgrades, stack counters, the S2 gate, daily made and used, and daily legal settlement nodes.
   - Adults know every design with a level-1 placement row (`HRunSpec.AllDesigns`). The trace does the same for the heuristic arm only.
   - The trace exporter has `made`, `used` and `upg` events; the viewer logs them and counts made and used per ware.

## Catalogue and tuning changes (lead defaults; owner decisions)

CatalogueHash `7e053aae...` -> `0154b41f25226d0ea537df1c655b620797c6753daa23bdc8789eccc0f2ecfb8d`. The workbook SHA (the artifact header check) is unchanged, so V1-V3 still load and need no historical mark.

| # | Change | Default | Why |
|---|---|---|---|
| O1 | Bedding (OBJ-084) is also a furnishing | Fixture occupy: Energy 200, Comfort 100 (as the sleeping mat), plus an uninstall row | Bedding had no use |
| O2 | Shelter L2 materials (BLD-002/005/006/051/052/053) | 4 logs + 6 planks (was 10 logs), plus contribute-plank rows | Planks need a use; upgrading then needs a carpenter |
| O3 | Stone axe recipe | 1 log + 2 stone (was 1 + 1) | The laid-out inputs choose the recipe, and the axe and the hammer had the same inputs |
| O4 | Settlement area (UN5 tuning) | radius 6, at least 2 buildings (a hall with 8+ places also counts) | InSettlement had no meaning. At radius 4, people knew no cluster (known buildings were 8-14 nodes apart) |
| O5 | Recipe at a station of several recipes | the recipe whose inputs equal the input bin exactly; ties go to catalogue order | The 12 controls cannot name a recipe: the design head names only building designs |
| O6 | Heuristic make weight | `MakePermille` 2000, `CommitBonus` 100, `FoodBase` 40 | At weight 1000, Make lost to building shelters (347 make decisions in 20 days) |

## Measured cause of the shortfall

1. **Local knowledge, not planning.**
   - Most failed frames are "obtain X failed: stores known 0": the person has never seen a store of stone, fish or wood near where it works. There were 1,620 failed stone frames in one 20-seed run.
   - People keep 6-cell terrain and 16 entity slots, and their buildings are spread across collection sites. With no communication (S4), what one person knows does not reach another.
   - Cooked fish works because the fish collectors already stand at the fisher's store.
2. **Carry 6.** A tool (weight 3) and a log (3) fill the hands, and a stone weighs 4. Every material run is one unit, so the L2 chain (4 logs + 6 planks + 300 labour) is long, and only 2 upgrades finished. As a result, stools (9 made) and bedding found no free fixture slot (L1 has 0) and were never installed.
3. **Heavy outputs.** The bench (weight 10) and the bed (12) can be made through the input rule, for example when 3 logs are left on a bench, but cannot be carried. A bench in the output bin then blocks every later TAKE from that carpenter. This happened 3 times.
4. **Competing for logs.** Cooking, tools, planks, upgrades and stations all draw from the same small log stores, so collection is still drawn down. It does not stall on 17 of 20 seeds, but it declines.

## 600 persons (6 x 100, 40 days, seed 900003; local trace, not committed)

This trace is 13.4 MB and is not committed. Its final hash is `47ee175765c47094`.

- **Alive by day:** 600 (d0), 592 (d5), 592 (d10), 587 (d15), 582 (d20), 576 (d25), 572 (d30), 568 (d35), **566 (d40)**.
- **Deaths:** wound 28, exposure 6; no starvation and no old age.
- **Made and used:**
  - cooked fish: 225 made, 223 eaten;
  - stone hammer: 1 made, not used.

  Founders' axes were used 116 times; they are endowment, so not counted.
- **Workshops:** 6 primitive hearths and 1 carpenter completed; no upgrades.
- **Collection sites completed:** 052 20, 053 19, 002 18, 006 13, 005 13, 051 4.
- **Collection per day:**
  - days 0-4: 82-139;
  - days 10-19: 55-84;
  - days 20-29: 28-52;
  - days 30-39: 27-46.

  The S1 trace was 12-26 a day on days 30-39, so collection still declines but stays higher.

At 600 persons the economy reaches only one manufactured good that is made and used. It is limited by the same knowledge cause as in the 72-person runs.

## Owner questions

1. Should carry strength or tool weights change (O-carry), so that a tool plus one material fits?
2. Should L1 shelters get 1 fixture slot, so that furniture has a use before upgrades?
3. Should heavy furniture (bench, bed) be built in place as fixtures, rather than carried?
4. Should the S2 gate wait for S4 knowledge sharing (telling where a store is)?

## Resume here

- The goal stack and recipe planning work. Next, raise the share of 3-good seeds, in order:
  1. Owner decisions on carry and fixture slots.
  2. A belief of what a store holds (seen deposits).
  3. Exchange of place knowledge (S4).
- Debugging: `S2DEBUG=-1 god-train heuristic ...` prints every stack expansion and judgement to stderr.

## Tests

- `check-game-compile.ps1`: 0 errors.
- Full `dotnet test DotNet -c Release`, run once (`FULL_TEST_OUTPUT.txt`):
  - God.Sim.Tests: **675/675** passed.
  - God.Runner.Tests: **411 passed, 1 skipped, 0 failed**. LabAll and Motor_Scale passed.
- New tests: `S2PhysicsTests` (16), covering the settlement area, input-selected recipes, the TAKE order, upgrades and the tool on `InteractionCompleted`.
- Updated tests: `Catalogue_Tests` (row count 139; L2 materials) and `UN4ConstructionTests` (L2 = 4 logs + 6 planks).
