# Phase 2 (D21.2): complete catalogue, mechanically — run report, 1 Dec 2026

Branch `unity/poc` (wt-lrs), not pushed. Inputs: D19.2, D20.8, D21; the tier study and the WP5 textile design (lead corrections: runs use need mask FFF, all 12 needs active).

## Tiers done

| tier | commit | rows activated | CatalogueHash |
|---|---|---|---|
| T0 enablers | 3bce069 | none (code and tests only) | 7f278e07... (unchanged) |
| T3 textiles, leather, play | e4c5786 | 7 objects activated, 2 changed, 10 recipes | 7f278e07... -> b44f4c60... |
| T1 fire and raw gates | not done (budget: one batch cycle incl. the 1 h legacy run) | - | - |
| T2 pottery and stone | not done | - | - |

### T0 enablers
- `DotNet/God.Runner.Tests/CatalogueMechanicsTests.cs`: one `[TestCaseSource]` case per generated row, no brain, need mask FFF.
  - **Recipes:** every active recipe. The inputs are laid on the bench and RecipeWork runs with design = recipe id; the test checks that outputs are made, inputs are spent and the invariants hold.
  - **Object rows:** eat/feed and treat (the need falls and the count falls); NeedRelief and Play (the need falls and the good is kept); Equip (WornPermille and WornDefence); Relieve outdoors; Strike (the blow lands).
  - **Fixture rows:** the furnishing is installed in a communal hall, then occupied, used, deposited into and uninstalled; the relief is checked.
  - **Tools:** every tool multiplier, `Resolver.Duration` with vs without.
  - **Coverage test:** every object row is a case, or a collect/herd/forage/drink row (proved by their own suites). Every workstation has a work row and a recipe. Every level material has a contribute row.
  - Case count: 72 at T0, 124 at T3 including the coverage test; all pass.
- `Audits.SourceSink` (also run by `validate`): every active object has a source (recipe output, collect/herd/forage/water row, by-product, endowment) and a use (recipe input, building material, a building or object row that takes it, its own use row, or a tool multiplier). A seeded-failure test is in `Catalogue_EveryActiveObjectHasASourceAndAUse`.
- `Workstations.RecipeOf`: a design that names a recipe id exactly now selects that recipe first. Before, design 1053 selected the earlier 11053 (rabbit), so the sheep slaughter could not be named. The brain's work USE names no design (the bench decides), so runs are unchanged by this.
- `RecipeInputsDistinct` was not relaxed: no activated recipe needed it.

### T3 rows
| row | change |
|---|---|
| OBJ-083 Light armour | Equip warmth B 500 -> 800; second tannery recipe 11083: 2 hide + 1 wood -> 1 (150 ticks) |
| OBJ-084 Bedding | second recipe 11084 at the tannery: 1 hide + 1 hay -> 2 (90 ticks) |
| OBJ-093 Sleeping mat | implemented (was endowment-only); carpenter 1093: 2 hay + 1 cloth -> 1; relief Energy 300, Comfort 150, Warmth 60 (was 200/100); the reed requirement is dropped |
| OBJ-090 Hide ball | tannery 1090: 1 leather + 1 hay -> 1; Play 350 |
| OBJ-124 Drum | carpenter 1124: 1 wood + 1 leather -> 1; Play 400 |
| OBJ-138 Cleaning cloth | weaving mill 1138: 1 cloth -> 1; Self NeedRelief Hygiene 200, kept after use |
| OBJ-085 Painting board / easel | carpenter 1085: 2 wood + 1 cloth -> 1; when installed: Room 200 |
| OBJ-081 Small shield | tannery 1081: 1 plank + 1 leather -> 1; worn (single slot) defence 2 |
| OBJ-079 Sling | tannery 1079: 1 leather + 1 cloth -> 1; Strike attack 2, reach 2 (provisional ranged) |
| OBJ-078 Bow | carpenter 1078: 2 wood + 1 leather -> 1; Strike attack 3, reach 3 (provisional ranged) |

- New wares (unified block only): PaintingEasel 104, HideBall 106, Drum 128 and CleaningCloth 137, all unique.
- Bow, Sling and SmallShield reuse their legacy ids. They are left non-unique, so legacy `IsUnique` is untouched.
- PersonalCount and UnifiedLast are unchanged.

Not activated in T3:
- **Wall art:** needs pigment, which needs charcoal (T1/T2).
- **Wood tongs:** 1 wood at the carpenter collides with planks. Its use, a tool bonus on RecipeWork, has no mechanic yet.

## Hashes (unified 2-day pins, seed 900001; D18Tests constants)
| pin | old | new (T3) | why |
|---|---|---|---|
| default (`PinnedDefault2dValue`) | 808eaec4b3a34c40 | a8309581db5dce65 | catalogue content: the founders' endowment mats now relieve 300/150/60, and new recipes/means are in the planner |
| `--hq 0` (`PinnedPreHq2dValue`) | ff9992cef4c0a7ba | ec262d3142a7bb3e | same catalogue change, same flags |
| OldDefault (`PinnedOldDefault2dValue`) | 6e77f230fca02912 | a60bcf3f13def283 | same catalogue change, same flags |

- These were updated deliberately: the flags each pin reproduces are unchanged, and only catalogue content moved them.
- The other unified tests (HeuristicBrainTests, PolicyRunTests, S6, S7, D19, D19Scenario, D20, WP3, WP4) reference the constants or need no change.
- Legacy pins are unchanged; see the test list below.

## Paired check: dev:3, 30 days, seeds 900001-900004, mask FFF (heuristic, the same binaries apart from T3)
made/used per seed (`out/p2/dev3_before.json`, `out/p2/dev3_t3.json`, not committed):

| seed | before: hide / leather / cloth / bedding / mat / armour | after T3 | alive d30 before -> after |
|---|---|---|---|
| 900001 | 49/0, 0/0, 0/0, 2/378, 0/0, 0/0 | hide 42/28, leather 4/2, armour 12/14, drum 2/4, bedding 3/309 | 523 -> 513 |
| 900002 | 42/0, 0/0, 0/0, 3/373, 0/0, 0/0 | hide 57/18, armour 9/9, bedding 4/91 | 495 -> 490 |
| 900003 | 43/0, 0/0, 1/0, 4/854, 0/0, 0/0 | hide 34/5, leather 1/1, armour 2/2, drum 1/1, bedding 2/328 | 510 -> 505 |
| 900004 | 7/0, 0/0, 0/0, 10/1074, 0/0, 0/0 | hide 2/0, bedding 7/891 | 540 -> 539 |

Hide is now used: the hide garment (2 hide + 1 wood) is made and worn on 3 of 4 seeds, and a little leather goes into drums. Wool, cloth, the sleeping mat, the hide ball, the cleaning cloth, the painting board and the weapons stay at 0. Starvation deaths rose slightly (2/2/2/0 -> 4/6/5/0). This is 4 seeds only and not significant, but it is not an improvement. Demand is Phase 3.

## Provisional resolutions (owner questions)
1. Light armour warmth 800 permille and the hide-garment recipe 2 hide + 1 wood: keep?
2. Sleeping mat: reed dropped for cloth (2 hay + 1 cloth); relief 300/150/60 also applies to the founders' endowment mats. Keep?
3. Bow: workbook 2 wood + 1 cloth became 2 wood + 1 leather (a rawhide string), because the painting board already takes 2 wood + 1 cloth at the carpenter. Sling and small shield moved from the metal workshop (Later) to the tannery.
4. Ranged weapons are approximated by row reach (sling 2, bow 3). A real ranged mechanic is deferred.
5. Small shield and light armour share the single worn slot.
6. Cleaning cloth and painting board relief values (200) are lead defaults.

## Tests that ran (T3)
- check-game-compile: 0 errors.
- Catalogue_*, CatalogueMechanicsTests (124), E1Tests: pass.
- D18, D19*, D20, WP3, WP4, HeuristicBrainTests, PolicyRunTests, S6, S7: pass after the re-pin.
- God.Sim.Tests UN0FoundationTests (Wares_LayoutNeutral), FloatingPointStability, Rng: 34 pass.
- Legacy runner list (C1RunTests, C3RunTests, F1Neutrality, M5Neutrality, Demog*, M4LifeCycle, SmokeParity) plus the five re-pinned tests: 45/45 pass (1 h 1 min). Legacy pins are byte-identical.
- No full suite was run.

## ROW_STATUS
Regenerated with `god-train row-status --run out/p2/dev3_t3.json`. The autonomous column is now from 4 dev:3 seeds, below the broad bar of 15. The previous run file (`e1b_gate_120d.json`) is not on disk.

## Next (T1, designed, not applied)
- **Charcoal OBJ-051** (ware 96): hearth 1051, 2 wood -> 1. Charcoal kiln BLD-014: 11051, 2 wood -> 1; cost 2 mortar + 3 wood + 2 reed.
- **Blackwood OBJ-004:** stage Later, so it has no reserved id. Proposal: ware 138 from the free block. Made at the wood hardener BLD-025 (1004: 2 wood + 1 charcoal -> 1; cost 1 stone + 3 wood). Its use is the lime kiln's material.
- **Mortar OBJ-017** (legacy ware 12): hearth 1017, 1 stone + 1 charcoal -> 1. Lime kiln BLD-016: 11017, 2 stone + 1 charcoal -> 2; cost 1 blackwood + 2 stone + 4 wood. Water is dropped from both. Its use is the charcoal kiln's material.
- **Reed OBJ-031** (ware 95): reed yard BLD-019, 1031, 1 hay -> 2 in 300 ticks (provisional). Weaving mill 11008: 2 reed -> 1 cloth.
- **Seed plot BLD-064 / Wheat seed OBJ-052:** defer to T5. The seed's only sink is the Farm.
- Then T2 (pottery BLD-056, stone workshop BLD-057, wall art once pigment exists). The mechanical test covers every new row without new code.
---

# T1 and T2 batch (one regenerate/re-pin), 1 Dec 2026

CatalogueHash b44f4c60... -> 8ce2603a0f6ebecbfa659c31d37dda00900241e1f6f80033cf49134f7ecd0513 (full hash; the earlier rows show the 8-character prefix, 8ce2603a).

## Rows activated
| row | change |
|---|---|
| OBJ-051 Charcoal (ware 96) | hearth 1051: 2 log -> 1; charcoal kiln 11051: 2 log -> 1 |
| OBJ-017 Mortar (legacy ware 12) | hearth 1017: 1 stone + 1 charcoal -> 1; lime kiln 11017: 2 stone + 1 charcoal -> 2; water dropped (no carry mechanic) |
| OBJ-004 Blackwood (ware 138, free block; no R88 id existed) | wood hardener BLD-025 1004: 2 log + 1 charcoal -> 1; BLD-025 cost 1 stone + 3 log + 240 labour |
| OBJ-031 Reed (ware 95) | reed yard BLD-019 1031: 1 hay -> 2 reed, 300 ticks (provisional); cost 2 stone + 5 log + 300 labour; weaving mill 11008: 2 reed -> 1 cloth |
| BLD-016 Lime kiln | cost 1 blackwood + 2 stone + 4 log + 300 labour |
| BLD-014 Charcoal kiln | cost 2 mortar + 3 log + 2 reed + 300 labour |
| BLD-057 Stone workshop | cost 2 log + 2 stone + 300 labour; recipes below |
| OBJ-122 Pigment (126) | stone workshop 1122: 1 clay + 1 charcoal -> 1 |
| OBJ-123 Wall art (127, unique) | carpenter 1123: 1 cloth + 1 pigment -> 1; Room 200 held or installed |
| OBJ-125 Target game (129, unique) | 1125: 2 stone + 1 log; installed: Fun 300 + Social 100 |
| OBJ-131 Story circle (132, unique) | 1131: 3 stone; installed: Fun 200 + Social 200 |
| OBJ-115 Memorial stone (121, unique) | 1115: 2 stone; installed: Social 100 + Room 100 |
| OBJ-134 Waste pit (134, unique) | 1134: 2 stone + 1 clay; installed Relieve Bladder, 30 waste held |

Counts: objects/buildings/recipes 45/15/32 -> 55/20/45; active rows 60 -> 75; interaction rows 200 -> 248. PersonalCount and UnifiedLast unchanged (new ids 95, 96, 121, 126, 127, 129, 132, 134, 138 are all inside the unified block).

## Left staged, with reasons (rows' `reason` fields say the same)
- BLD-056 Pottery, OBJ-064 Pottery, OBJ-065 Brick: no active consumer (potted plants, jug, basins need containers or live plants; no building takes brick).
- OBJ-066 Building block: no consumer. OBJ-109 Grinding stone: needs wheat/flour (T5). OBJ-135 Training stone: no training mechanic, and its 2 stone recipe equals the memorial stone's at one bench.
- OBJ-100 Infusion pot (needs infusion, T5), OBJ-104 Wash basin and OBJ-137 Water jug (container fill/pour; a kept jug relieving Thirst would be an unlimited well).
- OBJ-086, 099, 112, 116, 120, 129 stay deferred as before (fish/plants/water features/sun marker/bathing pool).
- Seed plot BLD-064 and Wheat seed OBJ-052: T5.

## Pins
| pin | old (T3) | new |
|---|---|---|
| default 2d (`PinnedDefault2dValue`) | a8309581db5dce65 | a2f55762abe187a3 |
| `--hq 0` (`PinnedPreHq2dValue`) | ec262d3142a7bb3e | 92453e6c83fbb6c6 |
| OldDefault (`PinnedOldDefault2dValue`) | a60bcf3f13def283 | 87251ac12d858c98 |

Flags unchanged; only catalogue content moved them. Other pins updated in Catalogue_Tests.cs: objects/buildings/recipes 55/20/45, active 75, rows 248, hearth recipes 4, carpenter recipes 18 (+1123), report stage table, NeedReliefCoverage also removes the waste pit's Relieve row. UN0FoundationTests unique list + the five new unique wares.

## Paired check: dev:3, 30 days, seeds 900001-900004 (out/p2/dev3_t12.json, not committed)
Alive d30 T3 -> T1/T2: 513->507, 490->501, 505->530, 539->535. Starvation deaths 17 (T3 runs 15+...) roughly unchanged. The heuristic hearth now makes charcoal (1/6/2/2 per seed, used nowhere yet: its sinks need kilns, blackwood and pigment buildings the brain does not build). Reed, mortar, blackwood, pigment, wall art and the stone fixtures stay at 0. Not significant; demand is Phase 3.

## Tests that ran
- check-game-compile: 0 errors.
- Catalogue*, CatalogueMechanicsTests (now covers every new row), E1, D18, D19*, D20, WP3, WP4, HeuristicBrain, PolicyRun, S6, S7: pass after re-pin (213 pass in the first run with 5 expected pin failures; the pinned D18/D19/D20/WP4 group 37/37 after re-pin).
- God.Sim.Tests UN0Foundation (Wares_LayoutNeutral), FloatingPointStability, Rng: 35 pass.
- Legacy neutrality set (C1, C3, F1Neutrality, M5Neutrality, Demog*, M4LifeCycle, SmokeParity): 40/40 pass in 12 m 25 s; legacy pins byte-identical (the five re-pinned unified tests passed separately).
- No full suite.

## Owner questions (provisional values)
1. Reed yard: 1 hay -> 2 reed, 300 ticks, in a settlement (no wetland placement). Keep?
2. Wood hardener, lime kiln, charcoal kiln, reed yard, stone workshop construction labour (240-300 ticks) are lead defaults. Keep?
3. Charcoal 2 log -> 1 and mortar 1 stone + 1 charcoal -> 1 at the hearth: workbook ratios, water dropped. Keep the water drop?
4. Relief values of wall art 200, target game 300+100, story circle 200+200, memorial stone 100+100, waste pit capacity 30 are lead defaults.
5. Blackwood ware id 138 (not an R88 id). Keep?

## T4: furniture and domestic (agent work finished by the lead, 1 Dec)
**CatalogueHash** 8ce2603a... -> b166c3cbeeb744be3ea8c37f7551d2b31f58c49e673cf17317eaf2cfb78103e9.
- Objects 55 -> 72, recipes 45 -> 62, interaction rows 248 -> 277; buildings stay at 20.
- row-status: 72 objects defined, 70 mechanical; 20 buildings mechanical.

**Activated (17).** Carpenter, except the waste basket:
- work surface (114), drink counter (105), notice board (125), record rack (109), medicine box (123), toy box (133);
- toy cart (124), model hut (117), climbing frame (122), low jump platform (116), hoop (107), strategy board (111);
- cool chest (130; plain storage, 20 lots; its reason says it does not slow spoilage);
- tally token (108) and message token (131), stored lots only;
- food stall (139, new in the free block; holds 20 lots; exchange is not modelled);
- waste basket (120): weaving mill, 3 reed, because 2 reed collides with the reed -> cloth recipe.

Where a workbook input set collided at a station, the input was changed and the row's reason says so.

**Deferred:** rattle alarm and fire warning station. No alarm or staffed-post mechanic exists, and the rattle's pottery input has no active producer.

**Pins, old -> new** (catalogue content only):
- default 2d: a2f55762abe187a3 -> cb9df73620de86f4
- `--hq 0`: 92453e6c83fbb6c6 -> 247aa739960a49de
- OldDefault: 87251ac12d858c98 -> 7b15d2bd9280c6dc

`UN0FoundationTests` lists the 17 new unique wares.

**Tests**
- check-game-compile: 0 errors.
- Catalogue* and E1 (including CatalogueMechanics for every new row): 194/194.
- D18, D19*, D20, WP4 after the re-pin: 37/37.
- The rest of the targeted set and the legacy neutrality set were run by the lead; the results are in the commit message.

**Owner questions**
1. The recipe substitutions that avoid input-set collisions (11 rows): keep them?
2. Relief values (Room 60-150, Social 80-100, Fun 250-300) and capacities (10 and 20) are lead defaults. Keep them?
3. Cool chest as plain storage until a spoilage-slowing mechanic exists?
4. A dry jump platform (no water placement)?
5. Ware id 139 for the food stall, which is not an R88 id?

**T5 (food chain) was not started.** Free ware ids are 140-159.

---

# T5: food chain (1 Dec 2026)

**CatalogueHash** b166c3cb... -> 980cf06c7fb359c0e1510ab39beca36f25bc9ed50b3a81ab5bb93e30d48b6a47.
- Objects 72 -> 79, buildings 20 -> 25, recipes 62 -> 72, interaction rows 277 -> 324, active rows 92 -> 104.
- row-status (no run file, so the autonomous columns read 0): 79 objects defined, 77 mechanical; 25 buildings mechanical.

**Activated.** Building costs are the workbook costs (blackwood and reed now exist); labour values are provisional.
- Seed plot BLD-064: 2 log + 120 labour; recipe 1052, 2 hay -> 1 wheat seed (OBJ-052, ware 97).
- Farm BLD-033: 1 blackwood + 3 stone + 4 log + 300 labour; recipe 1040, 1 wheat seed -> 3 wheat (OBJ-040, new ware 140) in 600 ticks. Growth is labour. The workbook's second output (1 seed back) is left out, so seed comes only from the seed plot.
- Flour OBJ-110 (ware 119): stone workshop, recipe 1110, 1 wheat -> 1 flour (the workbook names the hearth; grinding is a stone-workshop task).
- Bakery BLD-011: 2 blackwood + 2 stone + 2 log + 2 reed + 300 labour; recipe 1029, 2 wheat + 1 charcoal -> 2 bread; recipe 11029, 2 flour + 1 charcoal -> 3 bread (water dropped). Bread OBJ-029 reuses legacy ware 11; Eat Hunger 400, plus a feed row.
- Micro brewery BLD-018: 2 blackwood + 3 stone + 3 log + 2 reed + 300 labour; recipe 1003, 2 wheat -> 2 beer (new ware 141). One row, `drink`: Eat Hunger (nutrition 150) and NeedRelief Thirst 400. No feed row.
- Tavern BLD-022: 2 blackwood + 1 stone + 3 log + 1 reed + 300 labour; ration (new ware 142) from 1 bread (1030), 1 cooked fish (11030) or 1 meat (21030); Eat Hunger 500, plus a feed row.
- Herbal infusion OBJ-101 (ware 113): primitive hearth, recipe 1101, 1 herbs + 1 charcoal -> 1 (water dropped); `drink` row Eat Thirst 300 (the Eat handler takes any need channel).
- Catalogue wares do not spoil, so none of the foods does; no spoilage is modelled.
- No durable ware is new, so the UN0 unique list is unchanged. PersonalCount and UnifiedLast are unchanged.

**Deferred, with the reasons in the rows**
- Bread paddle OBJ-005: a tool for baking needs a RecipeWork tool multiplier and row; tool multipliers only shorten timed rows.
- Grinding stone OBJ-109: its workbook input (2 stone) collides with the memorial stone at the stone workshop, and nothing would use it.
- Infusion pot OBJ-100: the infusion is made at the hearth without a pot, and pottery BLD-056 has no other active product.
- Strong beer, brewery BLD-028, snack, inn, meal, big inn, warehouse and market: beyond this batch (the wares and stations are untouched).

**Pins, old -> new**
| pin | old (T4) | new |
|---|---|---|
| default 2d (`PinnedDefault2dValue`) | cb9df73620de86f4 | 687351e582757ea0 |
| `--hq 0` (`PinnedPreHq2dValue`) | 247aa739960a49de | 79dd4f3ee5d9462d |
| OldDefault (`PinnedOldDefault2dValue`) | 7b15d2bd9280c6dc | df82536c7e2c0a2a |

Catalogue_Tests.cs: objects/buildings/recipes 79/25/72, active 104, rows 324, hearth recipes 5, report stage rows (objects 79 | 10 | 49, buildings 25 | 3 | 37).

**Tests**
- check-game-compile: 0 errors.
- God.Runner.Tests `Catalogue|E1|D18|D19|D20|WP4`: 245 of 247 passed in the first run; the two failures were the D20 `--hq 0` and WP4 OldDefault pins, which were re-pinned; the re-run of D18 (11), D20 `--hq 0` and WP4 OldDefault passed 13/13. The first run was 245 pass plus those 2 pin failures out of 247. CatalogueMechanicsTests covers every new recipe, food row, and the beer and infusion rows, and passed without a code change.
- God.Sim.Tests `UN0Foundation|FloatingPointStability|Rng`: 35/35.
- The slow legacy set was not run by this batch.

**Owner questions (provisional values)**
1. Seed from hay (2 hay -> 1 seed, 120 ticks) and growth as labour (1 seed -> 3 wheat, 600 ticks), with no seed returned: keep?
2. Construction labour of 120 (seed plot) and 300 (farm, bakery, micro brewery, tavern): keep?
3. Bread 400, ration 500, beer Hunger 150 + Thirst 400, infusion Thirst 300: keep? Beer counts as a food, which the workbook does not say.
4. Flour at the stone workshop (not the hearth), and 2 flour + 1 charcoal -> 3 bread as the milling gain: keep?
5. Bread reuses legacy ware 11; wheat, beer and ration take the free ids 140, 141 and 142 (no R88 ids): keep?
6. Water is dropped from bread, beer and infusion because it cannot be carried: keep until a container mechanic exists?
