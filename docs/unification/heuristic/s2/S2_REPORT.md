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

## S2b: R95 blocker fixes (29 Nov, unity/poc, one agent)

From `71993fd`. Commits `2e71ec8` (physics), `bfdc899` (catalogue), `26e9c9b` (heuristic). Unified mode only; legacy carry weight 6 and every legacy path unchanged. Numbers are under `"s2b"` in `S2_NUMBERS.json`; the suite output is `FULL_TEST_OUTPUT_S2B.txt`.

### Verdict

**The S2 gate is met: 16 of 20 held-out seeds (900001-900020), 6 tribes of 12, 40 days**, with at least 3 manufactured goods made and then used, and no collection stall on any seed. Founders' axes are not counted (2,078 endowment uses listed apart).

| Seed | Met | Made and used | Stall | Deaths | Alive d40 |
|---|---|---|---|---|---|
| 900001 | yes | Axe, Bed, Bedding, CookedFish, Plank, StoneHammer | none | none | 72/72 |
| 900002 | yes | Axe, CookedFish, StoneHammer | none | none | 72/72 |
| 900003 | no | CookedFish, StoneHammer | none | none | 72/72 |
| 900004 | yes | Axe, CookedFish, StoneHammer | none | none | 72/72 |
| 900005 | yes | Axe, CookedFish, StoneHammer | none | none | 72/72 |
| 900006 | yes | Axe, Bedding, CookedFish, StoneHammer | none | none | 72/72 |
| 900007 | no | Axe, CookedFish | none | wound 2 | 70/72 |
| 900008 | yes | Axe, Bedding, StoneHammer | none | wound 1 | 71/72 |
| 900009 | yes | Axe, CookedFish, Plank, StoneHammer | none | exposure 1, wound 1, starvation 1 | 69/72 |
| 900010 | yes | Axe, CookedFish, StoneHammer | none | exposure 1 | 71/72 |
| 900011 | no | CookedFish | none | none | 72/72 |
| 900012 | yes | Axe, CookedFish, Plank, StoneHammer | none | wound 1 | 71/72 |
| 900013 | yes | Axe, CookedFish, StoneHammer | none | none | 72/72 |
| 900014 | yes | Axe, Bed, Bedding, CookedFish, StoneHammer | none | wound 1 | 71/72 |
| 900015 | yes | Axe, CookedFish, StoneHammer | none | none | 72/72 |
| 900016 | yes | Axe, CookedFish, StoneHammer | none | none | 72/72 |
| 900017 | yes | Bedding, CookedFish, StoneHammer | none | none | 72/72 |
| 900018 | no | Axe, CookedFish | none | none | 72/72 |
| 900019 | yes | Axe, CookedFish, StoneHammer | none | none | 72/72 |
| 900020 | yes | Bedding, CookedFish, StoneHammer | none | none | 72/72 |

- Deaths over 40 days: wound 6, exposure 2, starvation 1. Alive at day 40: 0.994 (1,431 of 1,440).
- Made (used): cooked fish 3,037 (3,004 eaten, 20/20 seeds), stone hammer 121 (448 labour uses, 17 seeds), axe 56 (357 collection uses, 16 seeds), planks 34 (18 built in, 3 seeds), bedding 15 (6 installed, 2 laid into a bed), bed 2 (2 installed), stool 6, bench 1.
- Furniture installed on 6 seeds (900001, 006, 008, 014, 017, 020). Upgrades: 4 (BLD-005 L2 x3, one L3) on 3 seeds. Workshops: 85 hearths, 152 carpenters.
- Mean collection per day by decade: 35.0, 27.5, 19.7, 19.0 (S2: 31.6, 22.3, 12.6, 10.7). It still declines, but it stays above S2 in every decade.
- The 4 seeds not met (900003, 007, 011, 018) used 1-2 goods. On 900007, 011 and 018 crafted hammers were made but never used for labour; 900003 made planks that were never built in.

### What changed

R95 fixes (physics and data):
1. **(a) Carry strength 12** (`UN5.CarryStrength`, read through `Unified.CarryStrength`). Legacy still reads `Population.CarryWeight` 6. The trainer's `--carry` option sets both.
2. **(b) Dragging.** An object heavier than the strength is hauled like a led animal: one, with empty hands. Each step then takes `UN5.DragStepPermille` (2500) of the step ticks. `UnifiedGoods.Hauled` = led or dragged; no per-object code. At strength 12 the bench (10) and bed (12) are lifted; the latrine (15) is dragged.
3. **(c) L1 shelters have 1 fixture slot** (catalogue data). CatalogueHash `0154b41f...` -> **`ebd2719c319efc923566352881a715a43ac30de0e4ae9dc0c19639b9b84ea484`**. The workbook SHA is unchanged, so V1-V3 still load; no historical mark needed.
4. **(d) Store-content memory.** Standing within store reach, a person sees up to 3 distinct wares lying in a building (`Percept.EntityShows`; workstation output, storage, then laid-out inputs). This is in the percept struct, not the Obs v1 vector, so the schema hash and the neural inputs are unchanged. Each person remembers what it last saw there (`HMemory.Show0-2`, `ShowSeen`): its own sight only, nothing shared. The belief is trusted for 3,600 ticks and then decays. The planner takes inputs from a store where it saw them and skips a store it saw lately without them.

Further measured blockers, fixed generically:
5. **TAKE from a building takes the first lot the taker can hold.** Before, a bench in the output was refused to everyone with something in hand and blocked the carpenter. **TAKE slot k (1-3)** reaches for the k-th ware seen there; slot 0 is any ware. The slot head already existed; it named nothing for TAKE before.
6. **Quantity bucket.** With strength 12, a take of 7-12 units mapped to quantity 0 (the whole lot) and was refused NoRoom 194,731 times in one run. The heuristic now uses the largest bucket not above the count.
7. **Furnishing value follows its needs.** Once L1 had a fixture slot, beds and benches outbid eating. Each relief was counted at its full amount whenever the need was above 0, and comfort is always about 850. Starvation rose to 42-54 deaths on 20 seeds. A relief is now worth its amount times how much its need presses (as a food follows hunger): starvation 1.
8. **Furniture gets installed.** A carried furnishing kept no value (`Carried > 0` gave 0), so the stack was dropped before Install: 12 bedding made, 0 install attempts. It now keeps its value while a free slot is believed known, and a new stack with one in hand starts at Install.
9. **Made goods get fetched.** Make stays feasible while its output waits at the station or was seen in a store, even when the inputs are no longer known. A root Make first fetches one it saw lying in a store.
10. **One bench, several makers.** Persons undid each other's work at one carpenter (lay out, find it full, clear the bench, repeat). A person who finds a bench full when it laid nothing there now goes to another station for a while (once per 3,000 ticks; the next time it clears it). Gate 10/20 -> 16/20.

Tests: `S2bPhysicsTests` (8 new: strength, 3 logs, pass over a bench that does not fit, a bench leaves the carpenter, drag with empty hands only, a dragged step takes 2.5x, take slot, L1 slot); `UN2MotorTests.Take_AllSources` and `S2PhysicsTests.Upgrade_Completes_RaisesLevel_NoNewBuilding` and three `UN3bCollectionTests` expectations adjusted.

### 600 persons (6 x 100, 40 days, seed 900003; local trace, not committed)

This trace is 13.3 MB and is not committed. Its final hash is `ec36b22478cb217c`; the viewer labels it "S2b: ".

- **Alive by day:** 600 (d0), 595 (d5), 593 (d10), 590 (d15), 581 (d20), 578 (d25), 576 (d30), 573 (d35), **570 (d40)**.
- **Deaths:** wound 18, exposure 11, thirst 1; no starvation and no old age (S2: wound 28, exposure 6).
- **Made and used:** 4 goods (S2: 1).
  - cooked fish: 268 made, 268 eaten;
  - stone hammer: 1 made, 20 labour uses;
  - bedding: 2 made, 1 installed;
  - bed: 1 made, 1 installed.

  Founders' axes were used 115 times; they are endowment, so not counted.
- **Workshops:** 10 primitive hearths and 5 carpenters completed; no upgrades.
- **Collection sites completed:** 052 22, 053 19, 002 18, 005 15, 006 15, 051 5.
- **Collection per day:**
  - days 0-9: 64-152;
  - days 10-19: 58-89;
  - days 20-29: 44-68;
  - days 30-39: 22-69.

  S2 was 27-46 a day on days 30-39.

### Tests

check-game-compile 0 errors. Full `dotnet test DotNet -c Release`, run once (`FULL_TEST_OUTPUT_S2B.txt`): God.Sim.Tests 675/675; God.Runner.Tests 416 passed, 1 skipped, 3 failed (LabAll and Motor_Scale passed). The 3 failures (UN3bCollectionTests Collect_RefusedWithout, EP01_TakeFromAnyContainer, Building_Invariants_UC6) were expectations of strength 6 and an L1 slot of 0. They were updated and rerun alone: 3/3 passed. The full suite was not rerun. New: S2bPhysicsTests (8).

### Checklist

S2 and P4 are ticked. H5 is not: workshops stand on 20/20 seeds, but only 4 upgrades on 3 seeds. H6 is not: tools are made and used on 19/20 seeds, but furniture is installed on only 6/20.

### Owner questions

1. Is H6 met with furniture installed on 6/20 seeds, or should furniture be broader first (S3 comfort, beds for children)?
2. H5: upgrades are still rare (4 on 3 seeds). Should L2 cost less, or should storage pressure be stronger before S3?
3. Is TAKE slot k (the k-th ware seen in a store) the right reading of the slot head for TAKE? Neural artifacts load unchanged, but a trained brain would now pick wares with it.
4. Should dragging also slow a led animal? (Now only dragged objects are slow; sheep keep the normal step.)

### Resume here (S2b)

- S2 is met. Next is S3 (children, the elder stage, R92/R94).
- The remaining S2 misses: "obtain fish: stores known 0" (515 findings): persons far from a fish shelter never see one, so they need place knowledge shared through gestures (S4).
- Debug with `S2DEBUG=-1` (all persons) or `S2DEBUG=<id>`.
