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

---

# D25.16 recipe restoration (WP1a, 2 Dec 2026)

Owner rule D25.16: keep the workbook's physical recipes; never change ingredients only because two recipes share an input set; select recipes explicitly through USE and recipe ids; restore dependencies substituted only to avoid ambiguity; record what remains. Lead ruling R115 (3) put this in WP1a.

**CatalogueHash** 3778cd88... -> 107963de24ae7d2db0298e5be8234e5221d77e538e6eed0f6457258c02f27826. Counts unchanged (no row activated or staged); only recipe inputs and reasons changed.

## Audit of substitutions
Sources read: every object's and building's `reason`, `fix` and `corrections` in catalogue.json, this report (T3, T1/T2, T4, T5), LEAD_RULINGS R113 question 9, and the workbook source of every active recipe's output.

### Restored to the workbook inputs (12 recipes)
| recipe | station | substitute -> restored (workbook) | shares inputs with |
|---|---|---|---|
| 1133 Toy box | carpenter | 1 log + 1 hay -> **1 plank** | toy (1132, 1 plank, E1b) |
| 1118 Medicine box | carpenter | 1 plank + 1 hay -> **1 log** | planks (1063) |
| 1094 Tally token | carpenter | 1 plank + 1 clay -> **1 log** | planks |
| 1130 Message token | carpenter | 1 plank + 1 reed -> **1 log** | planks |
| 1102 Work surface | carpenter | 2 plank + 1 log -> **2 plank** | storage chest (1107) |
| 1121 Notice board | carpenter | 1 plank + 2 log -> **2 plank** | storage chest |
| 1095 Record rack | carpenter | 2 plank + 1 stone -> **2 plank** | storage chest |
| 1119 Toy cart | carpenter | 2 log + 1 hay -> **2 log** | stool (1097) |
| 1105 Low jump platform | carpenter | 3 log + 1 reed -> **3 log** | bench (1127) |
| 1098 Strategy board | carpenter | 2 log + 1 stone -> **1 log + 1 stone** | stone hammer (1068) |
| 1078 Bow | carpenter | 2 log + 1 leather -> **2 log + 1 cloth** | painting board (1085) |
| 1113 Waste basket | weaving mill | 3 reed -> **2 reed** | reed cloth (11008) |

Each row's `reason` now names the old substitute and D25.16; the bow's `corrections` F text was updated too.

Staged rows whose reason cited a collision: grinding stone (OBJ-109) and training stone (OBJ-135). The collision is no longer a reason (their reasons now say so); both stay staged for their other recorded reason (no grinding/tool use; no training mechanic).

### Remaining deviations, with reasons
- **Sleeping mat 1093** stays 2 hay + 1 cloth (workbook 2 hay + 1 reed): lead instruction, until wetland reed exists (P2-1); the reed yard's settlement reed is provisional.
- **Bow 1078** station: carpenter, not the workbook's metal workshop (Later station). Inputs are now the workbook's.
- **E1b carpenter rows, not restored in this package:** toy 1132 (workbook 1 wood, now 1 plank), carved ornament 1108 (workbook 1 wood, now 1 wood + 1 plank), stone pick 1070 (workbook 1 wood + 1 stone, now 1 plank + 1 stone). They are E1b (not Phase 2) substitutions made only to avoid shared inputs, so D25.16 covers them, but E1Tests (E1b_FunMeans / E1b_Dispute: "a plank is the toy's input"), UN3bFurnishingTests (the toy line from a plank) and WP3Tests (a toy from a carried plank) are built on that premise. Restoring them changes those tests' fixtures; left for the lead to schedule.
- **Stone axe 1069** stays 1 wood + 2 stone (workbook 1 wood + 1 stone). The extra stone dates from UN3a with no recorded reason; it probably only distinguished the axe from the stone hammer, but S2PhysicsTests.ByInputs_LogAndTwoStone_Axe asserts that bench, so it is recorded, not changed.
- **Justified alternatives kept** (not collision driven): second recipes 11083 (hide garment), 11084 (bedding from hide + hay at the tannery), 11029 (bread from flour), 11051/11017 (kilns), the tavern's three rations, flour at the stone workshop; water dropped from leather, mortar, bread, beer and infusion (no container mechanic).
- **Wood tongs OBJ-071 and bread paddle OBJ-005** (workbook 1 wood at the carpenter): not activated, nothing to restore. Their blocker is a mechanic (a RecipeWork tool bonus), not the input collision; the tongs' T3 note citing the collision is obsolete.

## Audit change
`Audits.RecipeInputsDistinct` (E1b) is replaced by `Audits.RecipesSelectableById` (also run by `validate`): every active recipe has a nonzero id that fits the design control (1-65535), unique among active recipes, at a station whose RecipeWork rows can carry the design (a row with A 0, or one naming that recipe). `Workstations.RecipeOf` selects the recipe whose id equals the design first (T0), so each recipe is reachable by its id.
- `Catalogue_StationRecipesTakeDistinctInputs` is renamed `Catalogue_StationRecipesSelectableByRecipeId_ByInputsDeterministic` (owner-directed premise change, D25.16, documented in the test): the audit is clean; seeded failures (duplicate id, id over 65535, a station whose work rows name another recipe) are reported; in a fixture carpenter, 1 plank with no design makes the toy and with design 1133 the toy box; 2 planks with no design make the storage chest (first in catalogue order) and with design 1121 the notice board.
- The no-match rule is unchanged: `S2PhysicsTests.ByInputs_Mismatch_Refused` (1 log + 1 hay) passes unchanged.

## Brain change (D25.1 minimal)
`HeuristicPolicy`: when the planned recipe shares its exact input set with another recipe of the same station (`SharesInputs`), the make frame's work USE step carries the recipe id, and after decoding `PatchRecipe` sets it as the control's design when the control is a USE on a building (the same pattern as `PatchGesture`). A recipe whose inputs are unique at its station is worked as before, with no design (the bench decides). Naming the design for every recipe was tried first: a named recipe runs with a foreign leftover on the bench (`CanRun` checks inputs present, not exactness), which broke the E1b control case `E1b_Brain_ClearsAForeignLeftoverOffTheBench_ThenCooks` ("without clearing the bench never cooks"), so the naming is limited to the shared-input case. The Act v1 design head names only known building designs, so a neural or fallback brain still names no recipe and gets the S2 bench rule (first exact match in catalogue order, deterministic; no match refused). Open point for the lead: the Act v1 schema has no recipe channel, so a trained brain cannot choose between shared-input recipes.


## Pins (unified 2-day, seed 900001; D18Tests constants), re-pinned once
| pin | old | new |
|---|---|---|
| default 2d (`PinnedDefault2dValue`) | 506b6c17a7314ac2 | 51f60036e34f8ab5 |
| `--hq 0` (`PinnedPreHq2dValue`) | 79dd4f3ee5d9462d | ef04e6d722428bc3 |
| OldDefault (`PinnedOldDefault2dValue`) | df82536c7e2c0a2a | 003fa1414182708a |

Flags unchanged; catalogue content (and the shared-input recipe naming) moved them. The values were the same with the first (name-every-recipe) brain variant and the final one. Legacy pins: see the tests below.

## New mechanical test
`D23Tests.D23_Radius6_Extractor_PlaceContributeLabour_ThenCollect` (WP0 note item 4): on the `Hq()` fixture at the default radius 6, the first log node (by id) with a woodcutter site inside faction 0's area within the collect radius (`World.RuleFits`, `SiteStatus(..., 0) == Accepted`, `InArea(0)`); the site is placed through the motor, its level-1 materials contributed (the woodcutter has none), laboured until complete; then with stock on the node the person collects one log (`Accepted`, stock -1) and deposits it in the extractor (1 log in its storage). `HeuristicBrainTests.H1_H2_H3` is untouched and stays the open behavioural gate (R115 (4)).

## Other runs
- God.Catalogue format, generate, validate (OK), report, manifest-status (no status change). CatalogueHash 3778cd88... -> 107963de....
- `god-train row-status` (no run file, so the autonomous columns read 0): 79 objects defined, 77 mechanical; 26 buildings defined, 26 mechanical. Tally token and low jump platform moved from round 5 to round 4 (fewer inputs).

## Tests that ran (Debug, this tree)
- check-game-compile: 0 errors (after the final brain change).
- God.Runner.Tests `S2Physics|Catalogue|E1Tests|D18|D19|D20|D23|WP3|WP4|HeuristicBrain` (includes CatalogueMechanicsTests and the new D23 test), after the re-pin: **280/281**. The one failure is `HeuristicBrainTests.H1_H2_H3_...` (`Collected.Count >= 2`, was 1): the known radius-6 geography gate of R115 (4), unchanged by this package.
  - `S2PhysicsTests` 16/16, including `ByInputs_Mismatch_Refused` (unchanged test).
  - First run (before the re-pin and with the name-every-recipe variant): 274/281; failures were the three pins (and the two D19 tests that compare against the default pin), H1_H2_H3, and `E1b_Brain_ClearsAForeignLeftoverOffTheBench_ThenCooks` (fixed by limiting the naming to shared-input recipes; it passes now).
- God.Sim.Tests `UN0Foundation|FloatingPointStability|Rng` (includes `Wares_LayoutNeutral`): 35/35.
- Legacy neutrality `C1Run|C3Run|F1Neutrality|M5Neutrality|SmokeParity`: 19/19 (7 min); legacy pins unchanged.
- Not run: the full suite; the timing tests of R115 (1)(2); a dev:3 paired check.

## P2-0 ware-id widening (3 Dec; R120)
- Ware ids widened to 1024 (`Wares.PersonalCount`), with 12-bit packs and keys. Era blocks for new ids: prehistoric 72-255, historical 256-511, modern 512-767, futuristic 768-991, and 992-1023 reserved. Design: `P20_WIDEN_DESIGN_V2.md`. Commits b07480f (sim and tests) and 4fd4ef3 (catalogue tool).
- Hash-neutral: no pin moved, D18 and legacy included. Saves at ledger widths 40 and 160 load. The UB and Later rows' new ids now come from the prehistoric block: the first free id is 143 once the R88 ids are taken.
- `God.Catalogue generate`: byte-identical. `validate`: OK, with the new `WareIds` audit.
- Full Release suite: God.Sim 684/684, after one fixture fix in the new `Loaded_Widens160Ledgers`. God.Runner 713 passed, 1 skipped, 1 failed: `H1_H2_H3`, the known R115 gate. Unity EditMode: not run.
- Deferred, each moves the pins: the `TakeMiss`/`StoreFull` keys `id * 64 + ware` (commit C) and `CollectedOf[64]` (commit D).

## P2-1 secondary deposits and QW-A (3 Dec; R124)
Design: `P2_TIERS_DESIGN.md` (P2-1, QW-A). Lead defaults OQ-1..OQ-4 applied. Commits: 0944ac2 (R123 fallout), fec8453 (P2-1 code, hash-neutral), then the catalogue batch.

**R123 fallout (0944ac2), before the P2-1 work:**
- `SimpleSpatialIndex.Rebuild` now buckets entries over the occupied cells only (per-rebuild stamps). Before, it made four passes over the 99,225 lattice nodes. A rebuild drops from 0.29 to 0.10 ms; each cell keeps the same entry order.
- The D26 scans count persons through `PersonsNear`: the tick's index, no rebuild after MarkDirty, no sort.
- Result: `World_Scale_NoAllPairs` goes from about 0.49 to about 0.31 ms/tick (threshold 0.5, unchanged). D18 pins unchanged.
- Test fixes:
  - `Needs_RatesBounded...`: rate bounds read with D26 off, plus a D26-on assertion.
  - `S2V4`: both arms run with D26 off.
  - `P1d`: since R122 there is no missing cluster even without the guarantee (40 seeds), so the counterfactual now asserts 0.
- `H1_H2_H3` stays the known gate (it also fails at 59c7359).

**Mechanic (fec8453):**
- `DepositDef` on a building:
  - Kind: Regenerating or Finite.
  - Terrain, NodesPerHex, HexPermille, Cap, Start, RegenPerDay, FoodPerUnits.
- Deposit nodes are `RawNode`s with `Kind != 0`, generated after the primary nodes (keyed fork per design and hex) on the design's terrain only.
- They sit outside the dice books: `TakeRaw` books `TakenEver`. Geo-2 covers primary nodes only. New Geo-6: SuppliedEver = Stock + TakenEver, and finite = Cap.
- Regrowth runs on the forage interval (the lean factor applies).
- `CollectionGate.Matches`: a deposit is collected only by its own design; a primary node only by designs without a deposit.
- Food is physically accounted (OQ-1): one food unit from the collector's store per `FoodPerUnits` taken. It is eaten (ledger `Eaten`) and relieves the collector's hunger. With no food and no credit the collect is refused (`NotEnough`).
  - Deviation: the eat goes through actor 0, because the collector need not stand in touch of the store.
  - Deviation: a prepaid credit (`Fed`) can cover a collect while the store is empty.
- Runner tools (HqCorridor, HqGeometry, CornerSearch, FoodObserver, ScenarioBuilder) filter primary nodes.
- Scenario `deposits:1` places a completed building of every deposit design in each developed faction's HQ area, within reach of its deposit (D22.6).
- Tool additions: `next-ware <era>` (R120 allocator), a Deposit audit, and a mine/deposit cycle rule.
- Neutrality: D18 and legacy pins unchanged (Runner 384/384, God.Sim 684/684); generate byte-identical.

**Catalogue batch:**
- Reed yard BLD-019 becomes a wetland (Hills) collector. Deposit: regenerating, 2 nodes per hex, cap 12, start 6, 4/day, 1 food per 4 reed. Hay -> reed recipe 1031 removed.
- R116 deferred recipes restored to their workbook inputs:
  - toy 1132: 1 log;
  - carved ornament 1108: 1 log;
  - stone pick 1070: 1 log + 1 stone;
  - stone axe 1069: 1 log + 1 stone;
  - sleeping mat 1093: 2 hay + 1 reed.
- QW-A:
  - Coal OBJ-009 (ware 143 from `next-ware Prehistoric`) is consumed as hearth fuel (BLD-054 `fuel-coal`: 2400 ticks a unit, a log 1200).
  - Coal mine BLD-040 and granite mine BLD-042 (stone): Mountain, finite, cap 40, 1 node per hex, on 60% and 50% of mountain hexes; 1 food per 3 units.
  - Ores OBJ-015/022/057/059 and ore mines BLD-041/043/060/065: staged until QW-B, since smelting is their only consumer.
  - Deep mines BLD-044..049: staged until QW-D.
- Counts: 80 objects, 28 buildings, 71 recipes, 349 rows. CatalogueHash d318f167... -> e621650c....
- Rows newly mechanical: OBJ-009, BLD-040, BLD-042. Reed OBJ-031 and BLD-019 change: now collected from wetland.
- row-status: objects 80 defined, 79 reachable, 78 mechanical, 78 useful, 66 planner; buildings 28 defined, 27 reachable, 28 mechanical, 27 useful, 28 planner. Coal: "fuel of BLD-054" (row-status now counts a fuel row's ware).
- Manifest Era column not added: the manifest parsers expect 9-10 cells.

**Pins (re-pinned once):**

| pin | old | new |
|---|---|---|
| default 2d (`PinnedDefault2dValue`) | eb7880a9753d1fc1 | ba83b9239c8589e9 |
| OldDefault (`PinnedOldDefault2dValue`) | a1569caa00ea706e | 9f690f382923aaa7 |
| `--hq 0` (`PinnedPreHq2dValue`) | ef3490091a1bcbda | b013ed4e3dc02326 |

Cause: catalogue content (deposits generated, restored recipes, reed yard, mines). The R123 fallout commit did not move them.

**Test changes:**
- New `P21DepositTests` (8):
  - terrain only, determinism and deposits-off equality;
  - reed on wetland with labour and food accounting;
  - regeneration against finite;
  - granite mine against stonecutter;
  - coal on Mountain fuelling the hearth;
  - restored recipes;
  - scenario deposit buildings in the HQ area, completed.
- Updated:
  - Catalogue_Tests: counts and the mine rule; the station fixture sets each product down.
  - P20 ware tests: Coal = 143, next free 144.
  - H0: 8 raw wares.
  - S2 L1 shelters: 9.
  - E1b FunPressing and WP3c: D26 bare rows off. With bare play on, the brain keeps the log, now a valued building material, and plays bare-handed.
  - WP3c horizon 3000 -> 1500 for both arms: on makes the toy at about 400; off is blocked until another route takes a stool at about 2240.

## P2-4 tools and QW-B/C metals (3 Dec; R125)
Design: `P2_TIERS_DESIGN.md` (P2-4, QW-B, QW-C). Commits: 4711d03 (code, hash-neutral), 4b9fcf0 (batch A: tools), then batch B (metals). Twin decision applied: every new good gets a new era id (`--no-reuse`; legacy Iron 10, Steel 15, Sword 18, Spear 19, BigShield 23, Helmet 24 and Breastplate 26 stay stage-3 goods).

**Mechanic (4711d03):**
- Duration order: base -> recipe labour -> tool -> injury -> practice. A tool multiplier applies to any effect kind of the row (the smallest permille among the multipliers whose effect is in the row). `ToolMul.Target` filters: 0 any, a building or object CatId (the row's target), or a recipe id (only while that recipe is selected).
- Wear: `ObjectDef.Uses`. A made lot gets its object's uses. Each use the multiplier shortens wears one use, and a worn-out lot is consumed (`ConsumeReason.Wear`).
- Two worn slots: `Equipped` (defensive: defence or a protected channel) and new `Armed` (offensive: a strike attack and neither). `Armed` is hashed only when set. An empty-hand blow strikes with the armed weapon's attack. A second item replaces the first in its slot. `WornGear.Released` clears a slot when its lot leaves the carry.
- God.Catalogue: multiplier `targets` ("BLD-nnn", "OBJ-nnn", recipe id, "*"). It emits one `ToolMul` per target and a `Source Tool` clone of each targeted empty-hand row, and supports `uses`. Generated output is byte-identical without targets.
- row-status lists targets and wear, and counts generated tool rows as mechanical. Scenario `metal:N` places the forge, smelting works, metal workshop and helm smithy in each developed HQ area.
- Neutrality: generate byte-identical; D18, F1/M5, SmokeParity, C1, C3, WP4, E1, P5Combat, S5, UN2Interface, UN3b 92/93. The one failure was `Motor_Scale_NoAllPairs` (Encode allocation under load); it passes alone.

**Batch A (4b9fcf0):**
- Wood tongs OBJ-071 (R88 id 103): carpenter 1 log. RecipeWork x0.8 at the hearth, charcoal kiln, lime kiln and wood hardener; 100 uses.
- Bread paddle OBJ-005 (id 144): carpenter 1 log, or metal workshop 1 iron + 1 log from batch B. Bread recipes 1029/11029 x0.75; 150 uses.
- Grinding stone OBJ-109 (R88 id 118): stone workshop 2 stone. Flour 1110 x0.5; 400 uses.
- Bow and sling get an arm row (offensive slot).
- Counts: 83 objects, 28 buildings, 74 recipes, 357 rows. CatalogueHash e621650c... -> c08653bd....

**Batch B:**
- Ores and mines:
  - iron ore OBJ-022 (147) and gold ore OBJ-015 (146);
  - iron mine BLD-043 and gold mine BLD-041 (Mountain, finite; 50%/30% of mountain hexes, cap 40/20, 1 food per 3).
- Metals: iron OBJ-021 (IronBar 262), gold OBJ-014 (145), steel OBJ-062 (SteelBar 267).
- Primitive forge BLD-061:
  - iron: 1 ore + 1 charcoal;
  - cooking grate: 2 iron.
- Smelting works BLD-021:
  - iron: 2 ore + 1 charcoal -> 2;
  - gold: 2 ore + 1 charcoal -> 2;
  - steel: 2 iron + 1 charcoal -> 1.
- Metal workshop BLD-017, iron tools (1 iron + 1 log, 300 uses each):
  - felling axe: wood collection x0.4;
  - fire tongs: RecipeWork x0.6 at 8 heated stations;
  - fishing rod: fish x0.6;
  - hammer: construction labour x0.5 on every site;
  - hunting spear: hunter's hut x0.7;
  - kitchen tools: hearth and tavern x0.7;
  - pick: stone, coal and ores x0.5;
  - iron bread paddle.
- Metal workshop BLD-017, weapons and armour:
  - sword: attack 5;
  - spear: attack 4, reach 2;
  - big shield: defence 4;
  - breastplate: defence 5, warmth.
- Helm smithy BLD-035: helmet (defence 2), helmet mask (defence 3), warhelm (defence 5; the consumer of gold and steel).
- Cooking grate OBJ-089 (272): cooked fish and meat x0.75; 600 uses.
- Staged:
  - copper, tin and bronze, their ores and mines BLD-060/065: no consumer before the war mill;
  - scythe and shovel: until P2-3 crops.
- Counts: 103 objects, 34 buildings, 94 recipes, 474 rows (53 generated tool rows). CatalogueHash c08653bd... -> 23e8523a....

**Recorded benefit (P24CatalogueTests; labour ticks, travel and food excluded):**

| Tool | Cost (ticks) | Saved per use (ticks) | Payback (uses) | Net over its life (ticks) |
|---|---|---|---|---|
| bread paddle | 120 | 38 | 4 | 5580 over 150 uses |
| wood tongs | 120 | 12-24 | 10 | 1080 over 100 uses |
| grinding stone | 300 | 45 | 7 | 17700 over 400 uses |
| felling axe | 465 | 36 | 13 | — |
| fire tongs | 465 | 24-120 | 20 | — |
| fishing rod | 465 | 24 | 20 | — |
| hammer | 465 | 15 | 31 | — |
| hunting spear | 465 | 18-36 | 26 | — |
| kitchen tools | 465 | 18-27 | 26 | — |
| pick | 465 | 45-60 | 11 | — |
| cooking grate | 690 | 15 | 46 | 8310 over 600 uses |

Combat values: sword 5 (3 blows fell an unarmoured body), spear 4 at reach 2. A sword blow against each armour lands as follows:

| Armour | Defence | Sword blow lands |
|---|---|---|
| warhelm | 5 | 1 |
| breastplate | 5 | 1 |
| big shield | 4 | 1 |
| helmet mask | 3 | 2 |
| helmet | 2 | 3 |

- Rows newly mechanical: OBJ-005, 071, 109 (A); OBJ-010, 011, 013, 014, 015, 018, 019, 020, 021, 022, 023, 025, 028, 037, 062, 076, 077, 080, 082, 089 and BLD-017, 021, 035, 041, 043, 061 (B).
- row-status counts:
  - A: objects 83 defined, 82 reachable, 81 mechanical, 81 useful, 69 planner.
  - B: objects 103 defined, 102 reachable, 101 mechanical, 101 useful, 81 planner; buildings 34 / 33 / 34 / 33 / 34.
  - Weapons, armour (except the breastplate), gold and steel read "not valued by the planner".

**Pins (re-pinned once per batch):**

| pin | before | batch A | batch B |
|---|---|---|---|
| default 2d | ba83b9239c8589e9 | cb0c75c4e4187c65 | 2d33677a81bbca29 |
| OldDefault | 9f690f382923aaa7 | 269bcec315d7f07d | 122e9674a326c2f0 |
| `--hq 0` | b013ed4e3dc02326 | c72e5198c5735c99 | 4840e8159213520f |

Cause: catalogue content (new recipes, rows and goods; batch B also raw wares and deposit designs).

**Tests:**
- New: `P24ToolTests` (7, catalogue-independent) and `P24CatalogueTests` (6: payback, combat values, made hammer on its generated row with wear, both ore mines, scenario metal:1).
- Updated: Catalogue_Tests counts and mines, CatalogueMechanics (per ToolMul entry and slot), P20 ids (next free 148; historical 256-272), P21 deposit designs (+ gold and iron mines), H0 raw wares 10, S2 L1 collectors 11, UN0 `Wares_LayoutNeutral` unique list. That last one was missed in batch A: God.Sim failed it between the two commits.
- Gate (batch B tree): Runner targeted set 495/503 plus the reruns above. God.Sim 682/684.
  - Fixed after the gate: P24 scenario (InSettlement is not a terrain rule), S2, H0, `Wares_LayoutNeutral` (all pass now).
  - Environment, failing at 33bcbeb too on this machine today: `Motor_Scale_NoAllPairs` (Encode allocation), `World_Scale_NoAllPairs` (1.1 ms/tick).
  - Known: `H1_H2_H3`.
  - **Open, caused by batch B:** `D25_FoundingFixture`, `D25_FoundingFixture_FirstRoad`, `D25_B1_ExpiredRoadSite_GivesNoRoadBelief`. In seed 900001 no road site is placed: the founders stay on the hall upgrade (Obtain Hay fails) and Build BLD-063 finds no legal site.
    - Isolated to the two ore-mine designs being active. It is not their deposit nodes (hexPermille 0 still fails), not the hammer clone rows, and not the ore preference draws (ores out of RawWares still fail).
    - Batch A passes them. Not fixed, and the tests were not changed.

**Phase 4 (neural Act encoding gaps):**
- Recipe-id selection between shared input sets:
  - 1 log: tongs, paddle, toy, carving;
  - 1 iron + 1 log: seven iron tools, the iron paddle, the spear;
  - 2 stone: grinding stone, memorial stone.
- The `Armed` slot is not in the percept (only `OEquipped`).
- Choosing a tool lot for a RecipeWork slot-3 tool row.

## P2-2 containers, physical water and the pottery chain (3 Dec; R127)
Design: `P2_TIERS_DESIGN.md` section 4. Owner rules: water is finite and physical; recipes keep their original ingredients (water restored); identical inputs are selected by recipe id; brick and building block are L3 shelter materials (OQ-2 default). Commits: 0183961 (code, hash-neutral), then the catalogue batch (one re-pin). Every new good gets an allocator or R88 id; nothing reuses a legacy id (R125).

**Mechanic (0183961):**
- `EffectKind.Fill = 22` (owner UN1, `Interactions/EffectHandlers.P22.cs`). A vessel object declares its own row: Target WaterPoint (OBJ-039), Source Tool = the vessel, `Fill A Water, B units per vessel`. Fresh points only (salt: `NoInteraction`); draws `PopulationModule.Room` units (the vessels' free capacity, weight and hands), `ProduceReason.Drawn`, origin the point. Points stay inexhaustible: the finiteness is the vessel and the trip.
- `Vessels`: capacity derived from the carry (largest own Fill B x units carried); no new state.
- DrinkWash: also on `Self` with carried Water as the source (one unit, `Drunk`/`Washed`) and on a `Fixture` water container (one unit of its bin; `NotEnough` when empty). Same relief as at a point.
- Water exists only in vessels, workstation input bins and containers whose Fixture Deposit row names Water:
  - a move onto the ground pours it (new `ConsumeReason.Poured = 9`; reasons 8-15 hash only when non-zero);
  - a vessel leaving a carry (drop, hand-over, death spill, wear) pours what the remaining vessels cannot hold;
  - `Room`, `Goods.Fits` and `Take.CarryFits` cap carried water by vessel room (no vessel: `NoRoom`);
  - Deposit takes water only into a water container (partial, up to the brim; `Full` when full) or a station input.
- New invariant **Water-1** (`UnifiedInvariants`).
- Heuristic minimal step (D25.1): an input or need for Water -> Fill at the nearest known fresh point with a carried vessel; no vessel carried -> an Obtain frame for one (store or make). Carried water is a Self means of Thirst/Hygiene.
- God.Catalogue: kind Fill (args, audit: WaterPoint target, own Source Tool; a vessel is a valid Tool source). God.Train: row-status benefit text ("vessel: holds B water", "water container B"), time budget (Fill as food/water), scenario `pottery:N`.
- Neutrality: no Water lots or Fill rows existed; generate byte-identical; D18 pins unchanged.

**Batch:**
- Pottery BLD-056 (3 log + 2 clay, 300 labour, in a settlement): fired pottery 1064 (2 clay + 1 log), brick 1065 (2 clay + 1 charcoal -> 2), infusion pot 1100, wash basin 1104 (both 2 clay + 1 charcoal; three recipes share the set, selected by id), water jug 1137 (1 clay + 1 charcoal). Wood tongs x0.8 and fire tongs x0.6 also apply there.
- Building block OBJ-066 (R88 id 101): stone workshop 2 stone -> 1 (recipe 1066; shares the 2-stone set with memorial stone and grinding stone).
- Water jug OBJ-137 (R88 id 136): Fill 4, weight 2. Infusion pot OBJ-100 (R88 id 112): Fill 3, RecipeWork x0.7 on 1101, 200 uses. Wash basin OBJ-104 (R88 id 115): installed, Deposit Water 6, wash (DrinkWash 1) on the Fixture, uninstall needs it empty. Fired pottery OBJ-064 (FiredPottery 148): installable store, Deposit any 6, Room 40 (provisional). Brick OBJ-065 (FiredBrick 149).
- Water OBJ-039: + drink-carried, wash-carried (Self, Source Ware Water).
- Water restored: mortar 1017 (1 stone + 1 water + 1 charcoal), 11017 (2 stone + 1 water + 1 charcoal -> 2), bread 1029 (2 wheat + 1 water + 1 charcoal -> 2), 11029 (+1 water), beer 1003 (2 wheat + 2 water -> 2), infusion 1101 (1 water + 1 herbs + 1 charcoal), leather 1067 (1 hide + 1 water, the log removed). New lime kiln recipe 21017: 2 stone + 1 water + 1 coal -> 2 mortar.
- OQ-2 (lead default in force): the six collection shelters' L3 is 20 log + 4 building block + 4 brick, site labour 600 -> 300; contribute-buildingblock and contribute-firedbrick replace contribute-stone.
- Counts: 109 objects, 35 buildings, 101 recipes, 500 rows (+26). CatalogueHash 23e8523a... -> 5dd5206a....

**Rows newly mechanical:** OBJ-064, 065, 066, 100, 104, 137 and BLD-056 (OBJ-039 gains the carried rows).
- row-status: objects 109 defined, 108 reachable, 107 mechanical, 107 useful, 84 planner; buildings 35 / 34 / 35 / 34 / 35. Autonomous columns not measured (no heuristic run file).
- Planner: the infusion pot is valued as a tool; brick and building block as materials (Build/Upgrade frame); the jug, the basin and the pottery store read "not valued by the planner" (like the chests). The jug is reached only through the Fill route when water is needed.

Recorded benefit (P24CatalogueTests tool benefit): infusion pot cost 450 ticks, saves 27 per infusion, payback 17 uses, 4950 ticks net over 200 uses. The jug saves a walk per drink (4 uses per fill), the basin a walk per wash (6 per filling).

**Pins (re-pinned once):**

| pin | before | P2-2 batch |
|---|---|---|
| default 2d | 2d33677a81bbca29 | be0470e948a6f1a0 |
| OldDefault | 122e9674a326c2f0 | b0fe1335a96bfa67 |
| `--hq 0` | 4840e8159213520f | 2b6a16cc88c2f768 |

Cause: catalogue content (water in seven recipes, a new station and goods, shelter L3).

**Behaviour regression (accepted under D22.7, recorded):** mortar, bread, beer, infusion and leather now need water carried in a vessel; the founders start without a jug, so these chains run only after a pottery and a jug exist.

**Tests:**
- New: `P22WaterTests` (7, catalogue-independent test book: fill, salt and weight, one unit per use and a jug is not a well, pour on set-down and when a vessel leaves, death spill, no-vessel take refused, store refuses water and a bench takes it, basin brim/wash/empty/uninstall, Water-1 flags) and `P22CatalogueTests` (5: vessels and containers, water restored and recipe sharing, shelter L3, a made jug carried to the tannery and spent by leather, scenario pottery:1).
- CatalogueMechanics: Fill and carried/basin DrinkWash branches; DrinkWash counts as covered elsewhere only for water points.
- Updated: Catalogue_Tests (counts, kinds 1-22, vessels as Tool sources, report line, shelter L3 decision), P20 (next free prehistoric 150), UN0 `Wares_LayoutNeutral` unique list, D18 pins.
- Follow-up e1f3e4f (God.Sim tests failing after 0183961, found in the full run): UN0 `Effect_RegistryDispatch` probes reserved kind 23 (22 is Fill); F1 `Static_PersonLoopsUseIsPerson` allow-lists the Water-1 carry loop.
- Gates: compile 0 errors (both commits). God.Catalogue format, generate, validate (OK), report, manifest-status. Code commit: generate byte-identical, targeted Runner set 273/275 (the two P22WaterTests failures were test bugs, fixed; 7/7). Batch tree: targeted Runner set (`D18Tests|.D25|.D26|P20|P21|P22|P24|Catalogue|StaticAudit_NoMutableStatics|WareWidthScan|S2World|HeuristicBrainTests`) 374/379, then the 4 expected updates (rows 500, kinds 1-22, shelter L3 decision, the three pins via D18/WP4/D20/D25_TimeBudget) rerun 29/29; the remaining failure is the known `H1_H2_H3`. D25 founding fixtures pass (PatchPlace, R126). Full God.Sim.Tests 681/684: the two above (fixed, pass) and the known `World_Scale_NoAllPairs` (1.1 ms/tick on this machine). Not run: the full God.Runner.Tests project, Unity EditMode.

**Phase 4 (neural Act encoding gaps):**
- Recipe-id selection between shared input sets: 2 clay + 1 charcoal (brick, infusion pot, wash basin); 2 stone (building block, grinding stone, memorial stone).
- Vessel capacity, carried water and a container's fill level are not in the percept.
- The design head (32 options): the pottery is one more known design before the road BLD-063; `PatchPlace` (R126) keeps the heuristic correct (D25 founding fixtures pass), a neural policy cannot name designs past option 31.
- Choosing the vessel lot for a Fill USE (Source Tool) and the water lot for a carried drink.

## P2-3 agriculture over days and P2-3c station levels (3 Dec; R128)
Design: `P2_TIERS_DESIGN.md` section 5 (lead defaults of section 8 in force, OQ-3 among them). Owner rules: wheat grows over days; recipes keep their original ingredients (water physical, in vessels); identical inputs are selected by recipe id; no professions or central intelligence; roads give no speed. Commits: 459421d (E1b fixture after P2-2, separate), f69cfb7 (code, hash-neutral), then the catalogue batch (one re-pin).

**Mechanic (f69cfb7):**
- `Capabilities.Field = 512` (WorkIn/WorkOut bins), `BuildingLevelDef.Plots`, `RecipeDef.GrowTicks` (a crop when > 0) and `RecipeDef.MinLevel` (generator: emitted only when set, so the catalogue hash and `generate` stayed byte-identical).
- Effects (owner UN3b, `Interactions/EffectHandlers.P23.cs`): `Plant = 23` (empty hand on the field; the crop recipe by A, the work design, else the first whose inputs lie in WorkIn; inputs spent as ProcessInput; recipe labour; `Full` with no free plot, `NotEnough` without the inputs); `Tend = 24` (the unripe crop with fewest tends last tended a day or more ago; capped at A; nothing to tend `NoInteraction`); `Harvest = 25` (the ripe crop with the lowest Ripe; `NotEnough` while growing; `Full` without output room; a seed output, also an input, comes out in full, the others `count x (1 + min(tends, A)) / (1 + A)`, at least 1; `ProduceReason.Crafted`). Growth is elapsed time only: nobody needs to be near.
- Rot: a crop past `Ripe + P23.CropRotTicks` (2400) is removed (`CropRotted`); a removed field loses its crops. State `UnifiedState.Crops` (saved, sorted by building and plot, hashed at the end of UN3b's slot only when non-empty). Events 1270-1272. Invariant Crop-1 (a crop on a live field, within its plots, one per plot, a crop recipe of that station).
- `MinLevel`: `Workstations.CanRun` refuses a recipe above the station's level (`NoInteraction`); `ByInputs` skips it. RecipeWork refuses crop recipes.
- Heuristic: crops and MinLevel > 1 recipes are not RecipeWork means (accepted regression: autonomous wheat 0 until a minimal Plant/Tend/Harvest step exists, D25.1).
- God.Catalogue: kinds Plant/Tend/Harvest (A Int), capability Field, Field audit (plots, crops only, WorkInput row, empty-hand Plant and Harvest rows, Tend A = Harvest A, no RecipeWork row), growTicks only at a Field, minLevel within the station's levels, Plant rows may take 0 ticks. God.Train: row-status texts, scenario `farm:N`.

**Batch (catalogue, script `p23_batch.py` in the run's scratchpad, then `format`):**
- Seed plot BLD-064: Workstation -> Storage + Collect on fields (Terrain Fields), storage 6, collect radius 2; regenerating deposit of wild field seed plants (WheatSeed, 2 nodes per fields hex, start 3, cap 6, 2 a day, one food unit per 4 seed). Recipe 1052 (2 hay -> 1 seed) removed. Wheat seed OBJ-052 gets its collect row.
- Farm BLD-033: Field on fields, 4 plots; recipe 1040 = 1 wheat seed -> 3 wheat + 1 wheat seed (workbook), labour 60 (planting), growTicks 3600 (3 days); rows plant (slot 1, 0 ticks), tend (slot 2, 60 ticks, A 2), harvest (slot 3, 120 ticks, A 2), input (Any, slot 2). No storage (deviation from the design's +Storage 12: an Any deposit row would overlap the input row).
- Scythe OBJ-032 (Scythe 273) and shovel OBJ-034 (Shovel 274), metal workshop 1 iron + 1 wood -> 1 (recipes 1032 and 1034, the shared iron-tool input set, selected by id): Harvest x0.5 and Plant x0.6 on the farm (generated tool rows), 300 uses, strike 3.
- P2-3c (OQ-3 default: the upgrade buildings are levels of their base building): micro brewery BLD-018 level 2 (4 log + 4 plank + 2 stone, 300 labour) brews strong beer OBJ-036 (StrongBeer 150) 3 wheat + 2 water -> 2 (MinLevel 2; Hunger 200, Thirst 500); tavern BLD-022 level 2 (same cost) makes the snack OBJ-035 (Snack 151) 1 bread + 1 beer + 1 cooked fish | meat (1035/11035, MinLevel 2; Hunger 700) and level 3 (4 plank + 4 building block + 4 stone, 600 labour) the meal OBJ-026 (Meal 152) 1 bread + 1 strong beer + 1 cooked fish | meat (1026/11026, MinLevel 3; Hunger 1000). Upgrade and contribute rows added (tavern upgrade rows in slots 1 and 2: the work row holds 3). BLD-027 big inn, BLD-028 brewery and BLD-029 inn are rejected as separate designs (their reasons name the level), as BLD-062 (D25.11).
- Hay: unchanged and independent (WP1, D27): it is collected from the fields dice-book nodes at the hay gatherer's shelter BLD-053 (OBJ-043 CollectRaw); no recipe makes it (1052 consumed hay, it never produced it). The founders' hall upgrade and the E1b fixture get hay as before.
- Counts: 114 objects, 35 buildings, 107 recipes, 517 rows (+17). CatalogueHash 5dd5206a... -> 661e7458b169de170e269f2b96ca164664ab50125039080cca10e4fed7a91d25.

**Rows newly mechanical:** OBJ-026, 032, 034, 035, 036 (BLD-033, 064, 018, 022 and OBJ-052 change mechanism).
- row-status: objects 114 defined, 113 reachable, 112 mechanical, 112 useful, 85 planner; buildings 35 / 34 / 35 / 34 / 35. Autonomous columns not measured (no heuristic run file).
- Planner: scythe and shovel valued as tools; strong beer, snack, meal and wheat read "no producer row the planner reads"; the farm "Build only: Plant, Tend and Harvest are not planned (P2-3 gap)".

**Pins (re-pinned once):**

| pin | before | P2-3 batch |
|---|---|---|
| default 2d | be0470e948a6f1a0 | 50cdd5eea6c9146c |
| OldDefault | b0fe1335a96bfa67 | e82c2ec3170a5ea5 |
| `--hq 0` | 2b6a16cc88c2f768 | b08c3d127cab7f41 |

Cause: catalogue content (seed plot deposit generated on fields, farm on fields, new goods and levels).

**Tests:**
- New: `P23CropTests` (10, own test book: plant spends the seed and fills the plots then `Full`; harvest before ripe refused and it ripens with nobody near; yield by tends, once a day, the seed never scaled; three generations from one seed; rot after the window; a removed field loses its crops; Crop-1 flags; determinism and save round-trip; MinLevel; RecipeWork refuses a crop). `P23CatalogueTests` (4: hay extracted from its own fields nodes and no recipe makes it; the seed plot collects wild seed from its fields deposit; the farm is a field with the workbook yield and its tools; the upgrade goods are recipes of a station level). `P22WaterTests.Jug_Reusable_EmptiedThenRefilled_SameVessel`.
- CatalogueMechanics: `Crop_Planted_Grows_Harvested` per crop recipe; the recipe case builds the station at MinLevel and checks one level lower refuses.
- Updated: Catalogue_Tests (counts, rows 517, kinds 1-25, report lines), P20 (next free prehistoric 153, historical 275), P21 deposit designs + the seed plot, S2 L1 collector designs + the seed plot, H0 raw wares 11 (+ wheat seed), UN0 unique list (+ scythe, shovel), D18 pins.
- WP1 (D27) proof map: physical water accounting `P22WaterTests` (`Balanced` ledger in every case, `WaterOne_FlagsWaterOutsideVessels`); reusable containers `Jug_Reusable_EmptiedThenRefilled_SameVessel`; crop growth over days `P23CropTests.ThreeGenerations_FromOneSeed`, `Harvest_BeforeRipe_Refused_RipensWithNobodyNear`; independent hay extraction `P23CatalogueTests.Hay_ExtractedFromItsOwnFieldsNodes_NoRecipeMakesIt`; tools and equipment `P24ToolTests`, `P24CatalogueTests.MadeHammer_ShortensSiteLabour_OnItsGeneratedRow_AndWears`, `CatalogueMechanicsTests.Tool_ShortensItsRows` (scythe and shovel among them); all restored recipes `CatalogueMechanicsTests.Recipe_InputsIn_OutputsOut` (one case per recipe) and `P22CatalogueTests.WaterRestored_ToItsRecipes_SelectedById`.
- Gates: compile 0 errors (all three commits). God.Catalogue format, generate, validate (OK), report, manifest-status; code commit: generate byte-identical. Code tree (with 459421d): targeted Runner set (P23, P22WaterTests, CatalogueMechanics, E1b_Dispute, D18, Catalogue_Tests) 304/304; .D25, .D26, P20, P21, P24, StaticAudit, WareWidthScan, S2World, HeuristicBrainTests 79/80 (known `H1_H2_H3`); God.Sim.Tests 683/684 (known `World_Scale_NoAllPairs`). Batch tree, final: targeted Runner set (`D18Tests|.D25|.D26|P20|P21|P22|P23|P24|Catalogue|StaticAudit|WareWidthScan|S2World|E1Tests|WP4|D20Tests|HeuristicBrainTests`) 437/438 (known `H1_H2_H3`; the first pass had the 14 expected updates listed above), God.Sim.Tests 683/684 (known `World_Scale_NoAllPairs`). Not run: the full God.Runner.Tests project on the final tree, Unity EditMode.

**E1b fixture (459421d, before the batch):** `E1b_Dispute_WeighsTheGoodNetOfItsOwnMeans` failed after P2-2 because leather 1067 became hide + water and the fixture still carried a log: water was unknown to the planner, so the hide ball plan never formed and no frame needed the leather (no threat). The premise now carries a hide, a jug holding one water and hay, with the person fed (the jug and its water take two of the four carry places). The "on" branch then exposed a heuristic gap: with a full carry, Obtain set the hide down to make room for the leather and then quarrelled for it; an Obtain with a full carry now makes the ware when it carries every input of a known recipe at a known station. Both assertions unchanged.

**Phase 4 (neural Act encoding gaps):**
- Plot occupancy, crop ripeness and tends are not in the percept; which plot a Plant/Harvest acts on is chosen by the handler.
- Recipe-id selection: the farm's crop by A or design; the shared iron-tool input set (scythe, shovel and the QW-C tools); tavern and brewery recipes gated by level (a level is not in the percept beyond the building's own level field).
- The upgrade rows add two Act choices per station level; the design head is unchanged (no new known design: the seed plot and farm existed, BLD-027/028/029 never active).

## D27 batch A: copper, tin, bronze, axes, workshop levels and deep mines (3 Dec; R129)
Owner D27.3 (WP2), first batch by generic mechanic. Owner rules: recipes keep their workbook ingredients; identical inputs are selected by recipe id; mines need mountain terrain and deposits; no superficial rows. Commits: 4de52b0 (code, hash-neutral), then the catalogue batch (one re-pin). Script `p27a_batch.py` (run scratchpad), then `format`. New ware ids from `God.Catalogue next-ware` (R120), never a legacy id (R125).

**Mechanic (4de52b0):** `BuildingLevelDef.CollectUnits` (0 = the collect row's B, as before). `CollectionGate.FindForRow` asks each candidate collector for its level's units (room counted with those) and returns them; `CollectRawHandler.Check` takes the units from the collector found, so the gate now comes before the carry-room, stock and food checks that read them. A level yield above the row's takes the last units of a nearly spent node (fewer than the level's units left). The D18 tool extra reads the same units. God.Catalogue: optional level `collectUnits` (emitted only when set; audit 1-255, collecting levels only). generate byte-identical (CatalogueHash 661e7458...), D18 pins unchanged.

**Batch:**
- Copper mine BLD-060 and tin mine BLD-065 (P2-1 mechanic, as the iron and gold mines): Mountain, 2 stone + 4 log (workbook) + 300 labour, storage 10, collect radius 2; finite mountain deposits, copper 1 node on 40% of mountain hexes, 30 units; tin 20%, 20 units (provisional); 1 food unit per 3 units. Copper ore OBJ-057 (CopperOre 154, collect 90 ticks) and tin ore OBJ-059 (TinOre 156, 120 ticks).
- Smelting works BLD-021: copper OBJ-058 (Copper 155) 1058 = 2 copper ore + 1 charcoal -> 2; tin OBJ-060 (Tin 157) 1060 = 2 tin ore + 1 charcoal -> 2; bronze OBJ-061 (BronzeBar 158; the legacy stage-3 Bronze 13 stays) 1061 = 2 copper + 1 tin + 1 charcoal -> 1 (workbook).
- Metal workshop BLD-017 levels (OQ-3 pattern of P2-3c): level 2 = ax workshop (BLD-026), level 3 = war mill (BLD-030); both rejected as separate designs. Upgrade rows upgrade-l2 (slot 1) and upgrade-l3 (slot 2), contribute-plank and contribute-buildingblock. Earlier recipes stay at every level.
- Axes (workbook ingredients; recipe ids 1000 + row; offensive slot via an arm row; strike B 100; weapons in the workbook, so no felling multiplier):

| Axe | Row | Ware id | Level | Recipe | Attack | Strike ticks | Weight |
|---|---|---|---|---|---|---|---|
| battle axe | OBJ-001 | BattleAxe 275 | 2 | 1 iron + 1 wood + 1 charcoal, 150 | 4 | 12 | 2 |
| sharp axe | OBJ-033 | SharpAxe 278 | 2 | 2 iron + 1 wood + 1 charcoal, 180 | 6 | 12 | 2 |
| broad axe | OBJ-006 | BroadAxe 277 | 2 | 2 iron + 2 wood + 1 charcoal, 210 | 7 | 16 | 3 |
| bronze axe | OBJ-007 | BronzeAxe 153 | 3 | 2 bronze + 1 wood + 1 charcoal, 210 | 5 | 12 | 2 |
| heavy battle axe | OBJ-002 | HeavyBattleAxe 276 | 3 | 2 steel + 1 wood + 1 charcoal, 240 | 8 | 16 | 3 |
| warriors axe | OBJ-038 | WarriorsAxe 279 | 3 | 2 steel + 1 gold + 1 wood + 1 charcoal, 300 | 9 | 14 | 3 |

  For comparison: sword 5, spear 4 (reach 2); armour defence 2-5 (a blow lands max(1, attack - defence)). The war mill is the consumer of bronze and a second consumer of gold and steel (with the warhelm).
- Deep mines: the coal BLD-040, gold BLD-041 and iron BLD-043 mines get level 2 (deep mine: BLD-044/045/046) yielding 2 per collect and level 3 (deeper mine: BLD-047/048/049) yielding 3 (workbook "2 coal", "3 coal" etc.), same labour per collect, same deposit, same food rate per unit (1 per 3 units). BLD-044..049 rejected as levels. Copper and tin mines have no deep levels in the workbook.
- Upgrade costs (workbook TBD; lead defaults, as P2-3c): level 2 = 4 log + 4 plank + 2 stone + 300 labour; level 3 = 4 plank + 4 building block + 4 stone + 600 labour (metal workshop and the three mines).
- Counts: 125 objects, 37 buildings, 116 recipes. CatalogueHash 661e7458... -> 59ccde95c54372fa22aaa92c36d4200a41ad9f3f8dcbb1b9b174b099b68fc43a.

**Rows newly mechanical:** OBJ-001, 002, 006, 007, 033, 038, 057, 058, 059, 060, 061; BLD-060, 065. Retired as levels: BLD-026, 030, 044, 045, 046, 047, 048, 049 (BLD-017, 040, 041, 043 gain levels 2-3).
- row-status (no run file, autonomous columns 0): objects 125 defined, 124 reachable, 123 mechanical, 123 useful, 87 planner; buildings 37 / 36 / 37 / 36 / 37.
- Planner: the six axes read "no producer row the planner reads" (MinLevel > 1 recipes are not RecipeWork means, R128 (5)); copper, tin and bronze "not valued by the planner"; the ores are raw wares (Collect intention).

**Pins (re-pinned once):**

| pin | before | D27 batch A |
|---|---|---|
| default 2d | 50cdd5eea6c9146c | 9d1038716c95464f |
| OldDefault | e82c2ec3170a5ea5 | d750e0f486d4126b |
| `--hq 0` | b08c3d127cab7f41 | 53371f4c1154d61f |

Cause: catalogue content (two new deposit designs and their mountain deposits, new goods, recipes and level rows). R126 risk checked: the copper mine BLD-060 is a known design before the road BLD-063; the D25 founding fixtures (`D25_FoundingFixture`, `_FirstRoad`, `D25_B1_ExpiredRoadSite_GivesNoRoadBelief`) pass (`PatchPlace`).

**Tests:**
- New: `D27CatalogueATests` (3: copper and tin mines on mountain finite deposits collect their ore and the smelting/bronze recipes have the workbook inputs, bronze has its consumer; deep mines are levels yielding 1/2/3 per collect with food paid per 3 units, and a level-3 collect takes the last unit of a spent deposit; axes at MinLevel 2/3 with distinct attacks, offensive slot, no felling multiplier, bronze/gold/steel consumed at the war mill). Per-recipe and strike/arm mechanics: the generic `CatalogueMechanicsTests` cases (new recipes and rows included automatically).
- Updated: Catalogue_Tests (counts 125/37/116, rows 561, active 162, report lines, mines: copper and tin active, BLD-044..049 rejected as levels, the deferred-mine audit probe now defers BLD-060 itself), P20 (next free prehistoric 159, historical 280), P21 deposit designs and scenario placement + copper and tin mines, S2 L1 collectors + 2060/2065, H0 raw wares 13, D18 pins. God.Catalogue audit: a rejected mine names its level.
- Gates: compile 0 errors (both commits). God.Catalogue format, generate, validate (OK), report, manifest-status; `god-train row-status`. Code commit: generate byte-identical, D18Tests + P21 17/17. Batch tree: targeted God.Runner set (`D18Tests|.D25|.D26|P20|P21|P22|P23|P24|Catalogue|StaticAudit|WareWidthScan|S2World|E1Tests|WP4|D20|D27CatalogueA|HeuristicBrainTests`) 461/462, the one failure the known `H1_H2_H3` (Expected >= 2, was 1); the first pass had 14 expected updates (listed above) and two test-fixture fixes in the new tests (store room for food, Geo-6 in the spent-deposit setup). Full God.Sim.Tests 684/684 (the timing tests passed this time). Not run: the full God.Runner.Tests project, Unity EditMode, a heuristic run (autonomous columns not measured).

**Open:**
- The heuristic does not upgrade a mine or the workshop, and MinLevel > 1 recipes are not RecipeWork means (R128 (5)): the axes and deep yields are mechanical but not reached autonomously.
- A level-3 collect needs room for its 3 units in the carry and in the collector's store (counting reservations and stored food), else `NoRoom`/`Full`; there is no partial collect except the last units of a node.
- The battle axe's inputs (1 iron + 1 log + 1 charcoal) contain the iron-tool set (1 iron + 1 log): selected by recipe id, as the other shared sets.
- row-status shows a mine's levels but not the per-level yield.

**Phase 4 (neural Act encoding gaps):**
- Recipe selection by id or level: the six axes (MinLevel 2/3); the iron-tool set inside the battle axe set.
- A collector's level and its yield per collect are not in the percept.
- The upgrade rows add two Act choices per level for the metal workshop and three mines.
- Design head (32 options, R126): the copper mine BLD-060 sorts before the road BLD-063 (the tin mine BLD-065 after it); `PatchPlace` keeps the heuristic right, a neural policy cannot name designs past option 31.

## D27 batch B: husbandry, storage and water fixtures (3 Dec; R130)
Owner D27.3 (WP2), second batch. Owner rules as batch A; no superficial rows (the market is blocked, "train ox" is a blocker). Commits: dca0fae (code, hash-neutral), then the catalogue batch (one re-pin, with the recipe-choice fix below). Script `p27b_batch.py` (run scratchpad), then `format`. New ware ids from `next-ware Prehistoric 4`: Cattle 159, WaterFeature 160, PottedPlant 161, BathingPool 162 (all unique).

**Mechanic (dca0fae):** `DrinkWash` A 2: an installed P2-2 water container uses up one unit of its own water (a fountain splashes it, a potted plant takes it up): Fixture targets only, `ConsumeReason.Poured`, `NotEnough` when dry, no relief to the actor (the row's other effects give it), no `WaterUsed` event; the heuristic does not count it as a Thirst/Hygiene means; God.Catalogue `ArgType.WaterMode` (0/1/2), relief channels only for 0/1. generate byte-identical, D18 pins unchanged. Batch-commit tool changes: the deposit audit accepts a Herd row (wild cattle); row-status lists no Hygiene for A 2.

**Batch:**
- Cattle OBJ-072 (weight 10, unique): herded on a lead (P1 Herd, empty hands, one at a time, 120 ticks) from a regenerating wild cattle population on pasture at the cattle farm (P2-1 deposit: 1 node on 30% of pasture hexes, start 2, cap 2, 1 a day, no operating food; provisional).
- Cattle farm BLD-032 (pasture; 1 blackwood + 2 stone + 2 log, workbook, + 300 labour): Storage 6 (the enclosure) + Collect + Field with 2 pens (plots). Breeding with the P2-3 crop mechanic, recipe 1072: 2 cattle + 2 hay put in a pen (`breed`, Plant, 60 ticks) -> 3 cattle 7200 ticks (6 days) later (`take-calves`, Harvest A 0, 120 ticks; the cattle output is also an input, so it comes out in full). Time passes; nothing spawns from food. Untaken animals stray 2400 ticks after ripening (the crop rot; provisional). No tend row (no care need modelled).
- Slaughter at the hunter's hut: recipe 21053, 1 cattle -> 4 raw meat + 2 hide, 180 ticks (the workbook gives no ratio: provisional, twice a sheep).
- Warehouse BLD-024 (2 blackwood + 2 stone + 3 mortar + 3 wood + 1 reed, workbook, + 400 labour, in a settlement): storage 80, 3 fixture slots (its chests, racks, baskets). The workbook's "shelter and storage" is read as sheltered goods: no sleeping places and no occupy row (provisional; the alternative is a shelter occupy row without Energy).
- Barracks BLD-012 (2 stone + 4 mortar + 4 wood + 1 reed, workbook, + 400 labour): dormitory 8 sleeping places with the dwelling's occupy relief, gear store 20, 2 fixture slots. The workbook's enlisting is not modelled (no unit or command mechanic); people equip their own gear.
- Water feature OBJ-112 (pottery 3 clay + 1 charcoal, recipe 1112, selected by id): installed water container of 6; filling relieves Room 40; `enjoy` relieves Fun 200 and uses one unit (A 2).
- Bathing pool OBJ-129 (stone workshop 4 stone + 2 clay, recipe 1129): installed container of 12; `bathe` is a wash (one unit, Hygiene as at a point) plus Fun 200.
- Potted plant OBJ-116 (pottery 1 pottery + 1 water, recipe 1116): installed container of 2; `tend-plant` relieves Fun 150 and Room 40 and the plant takes up one unit (A 2), so it must be watered.
- Unusual plant OBJ-120: rejected as an alias of OBJ-116 (the same recipe, use and needs). Not added as an alias name: the ids audit refuses a name resolving to two rows.
- Market BLD-036: blocked (lead, R130), reason updated; "train ox" (BLD-032 produces) recorded as a blocker in the cattle and farm rows: no draught or traction mechanic.
- Counts: 129 objects, 40 buildings, 121 recipes, 604 rows (+43). CatalogueHash 59ccde95... -> 93ccd7fbe5e19cd90a43facb47008b2428c0a53374ba3e66dd654929ae55ead4.

**Rows newly mechanical:** OBJ-072, 112, 116, 129; BLD-012, 024, 032. Rejected: OBJ-120 (alias). Blocked: BLD-036 (market), "train ox".
- row-status (no run file): objects 129 defined, 128 reachable, 127 mechanical, 127 useful, 91 planner; buildings 40 / 39 / 40 / 39 / 40.
- Planner: cattle is a raw ware (Collect intention); the water feature and potted plant are valued as furnishings (Fun/Room), the bathing pool is not; breeding (Plant/Harvest) and the slaughter are not planned (R128 (5)).
- Heuristic fix (batch commit, D27.5 narrow fix): the Make recipe choice (`HeuristicPolicy.Make.cs`) adds 1000 to a route whose inputs the person knows no means of (`InputsKnown`). Without it the cattle slaughter (4 raw meat per cattle) became the cheapest raw-meat route at the hunter's hut, people with no cattle source chose it, and no cooked food was made (`D18_FoodPortions_ARecipeBatchYieldsSeveralPortions`, `D18_Provision_IsAnOption_AndMeasured` failed; bisected to recipe 21053). A known route still wins as before; with the fix both tests pass.

**Pins (re-pinned once):**

| pin | before | D27 batch B |
|---|---|---|
| default 2d | 9d1038716c95464f | 505a73a21a0aa289 |
| OldDefault | d750e0f486d4126b | f6e1c216ac259474 |
| `--hq 0` | 53371f4c1154d61f | f26463332e743538 |

Cause: catalogue content (the cattle farm design and its pasture deposits, new goods, recipes and rows) and the recipe-choice fix. R126: the D25 founding fixtures (`D25_FoundingFixture`, `_FirstRoad`, `D25_B1_ExpiredRoadSite_GivesNoRoadBelief`) pass.

**Tests:**
- New: `D27CatalogueBTests` (6: cattle herded from a wild pasture deposit at the cattle farm; breeding 2 cattle + 2 hay -> 3 cattle only after the grow time, hay consumed; slaughter ratios, warehouse 80 storage without sleeping places, barracks 8 places + storage, market absent, unusual plant absent; water feature, bathing pool and potted plant installed in the warehouse, dry -> NotEnough, filled from a jug, use relieves the need and spends one unit). `CatalogueMechanicsTests` fixture NeedRelief case: a row with a DrinkWash effect is first filled with 2 water through the fixture's Deposit row, and one unit must be used.
- Updated: Catalogue_Tests (counts 129/40/121, rows 604, active 169, report lines), P20 (next free prehistoric 163), P21 (cattle farm 2032 in the deposit design lists; not mountain-only), S2 L1 collectors + 2032, H0 raw wares 14, UN0 `Wares_LayoutNeutral` unique list + the four new unique wares, D18 pins.
- Gates: compile 0 errors (both commits). God.Catalogue format, generate, validate (OK), report, manifest-status; `god-train row-status`. Code commit dca0fae: generate byte-identical, D18 + P22 water tests 17/17. Batch tree: targeted God.Runner set (`D18Tests|.D25|.D26|P20|P21|P22|P23|P24|Catalogue|StaticAudit|WareWidthScan|S2World|E1Tests|WP4|D20|D27Catalogue|HeuristicBrainTests`) 477/482 before the re-pin, the failures the 4 pin tests (D18_DefaultSpec, D20_Hq0, D25_TimeBudget, WP4_OldDefault) and the known `H1_H2_H3` (Expected >= 2, was 1); the 4 pin tests 6/6 after the re-pin. Full God.Sim.Tests 684/684 after updating the UN0 unique-ware list (`Wares_LayoutNeutral` first failed on Cattle, as expected). Not run: the full God.Runner.Tests project, Unity EditMode, a heuristic run (autonomous columns not measured).

**Open:**
- The heuristic does not plan breeding (Plant/Harvest at the farm) or the slaughter (R128 (5)); cattle are collected as a raw ware but have no planned consumer, so the slaughter and calves are mechanical only.
- The numbers are provisional: the pasture deposit (30% of pasture hexes, cap 2, 1 a day), the 6-day breeding time, 4 raw meat + 2 hide per animal, the fountain/pool/plant reliefs and capacities.
- The warehouse's "shelter" is read as sheltered goods (no occupy row); the barracks' enlisting is not modelled.
- "Train ox" (BLD-032) is a blocker: no draught or traction mechanic. The market BLD-036 is blocked until Phase 3 (exchange).
- The recipe-choice fix ranks an unfed route last; it is not a planner of the input (no "go get cattle" step).

**Phase 4 (neural Act encoding gaps):**
- The pens' state (planted, ripe, strayed) and a container fixture's fill level are not in the percept.
- Recipe selection by id: the water feature and potted plant share the pottery; cattle slaughter and the hunt share the hunter's hut.
- Design head (32 options, R126): the cattle farm BLD-032 adds a known design; `PatchPlace` keeps the heuristic right, a neural policy cannot name designs past option 31.

## D27 batch C: military, training and defence (3 Dec; R131)
Owner D27.3 (WP2), third batch; lead timebox 70 minutes. Owner rules as batch A; generic mechanics only where they have a physical effect. Commits: 80c0404 (code, hash-neutral), then the catalogue batch (one re-pin). Script `p27c_batch.py` (run scratchpad), then `format`. The training stone keeps its R88 id 135 (its staged ware request; `next-ware` correctly skipped it).

**Mechanics (80c0404):**
- Cover: `BuildingLevelDef.Defence`. A person occupying a level (any of its places, `Occupancy.LevelOccupied`) takes it off every blow's attack in `StrikeHandler.Hit`, after worn armour (at least 1 lands).
- Vantage: `BuildingLevelDef.Vantage`. A person occupying the level perceives that many nodes further (`Percept.Encode` sight).
- Training: `EffectKind.Train` 26 (owner UN8a): A 0 strike or 1 evasion practice, B points per session (cap 300), C the Energy pressure it costs. Every 100 strike practice adds one attack point to the person's blows (`StrikeHandler.Apply`); every 100 evasion practice takes one off blows taken (`Hit`). `UnifiedNpc.StrikePractice`/`EvadePractice`, hashed only when set.
- God.Catalogue: level `defence`/`vantage` (1-255, only on a building with an Occupy row; omitted from the JSON and the hash when null), the `Train` kind (`Spec`). No catalogue row used them: generate byte-identical, D18 pins unchanged. UN0 `Effect_RegistryDispatch`: 26 is now Train (UN8a), the reserved probe moves to 27.
- Batch-commit tool change: row-status lists cover, vantage and training as uses.

**Batch:**
- Barrier BLD-013 (5 blackwood + 2 mortar, workbook, + 300 labour): 6 places (Occupy `take-cover`, Safety 60), cover 2.
- Sentry BLD-009 (2 blackwood + 200 labour): 2 places (Safety 40, Warmth 20), cover 1, vantage 3; no territorial claim, no alarm.
- Tower BLD-023 (7 blackwood + 4 stone + 1 wood + 400 labour): 3 places (Safety 60), cover 3, vantage 5.
- Fortress BLD-034 (9 blackwood + 4 stone + 2 mortar + 5 wood + 500 labour): 10 places (Safety 80), store 20, cover 4, vantage 2. Level 2 is the citadel (BLD-039 rejected as a design, OQ-3 pattern; workbook cost TBD, provisional 6 stone + 4 building block + 4 mortar + 800 labour): 16 places, store 30, cover 6, vantage 3.
- Training camp BLD-037 (4 gold + 4 stone + 6 mortar + 6 wood + 3 reed + 500 labour, in a settlement): `drill-strike` and `drill-guard` (Train 0/1, 25 practice, 150 Energy, 120 ticks), gear store 10, 2 fixture slots.
- Battle arena BLD-031 (same cost): `spar` (Train 1, 35 practice, 150 Energy, Fun 60), 2 fixture slots; seating not modelled.
- Training stone OBJ-135 (stone workshop 2 stone, recipe 1135; shares the memorial stone's inputs, selected by id): installed fixture, `lift-stone` Train 0 (10 practice, 100 Energy) + Fun 60.
- Cover places are the level's spots (`sleepSpots`; Unif-6 bounds occupants by them); the rows relieve no Energy, so the heuristic does not read them as housing (`SleepDesign`).
- Counts: 130 objects, 46 buildings, 122 recipes, 663 rows (+59). CatalogueHash 93ccd7fb... -> 6b33c03aabbe46b4a1677aa2dbc38980096088ec0753285d0f26eb3d9c45efca.

**Rows newly mechanical:** OBJ-135; BLD-009, 013, 023, 031, 034, 037. Rejected: BLD-039 (fortress level 2).
**Deferred / blocked:** fire warning station OBJ-128 stays deferred (vantage is a building level's, not a fixture's, and there is no alarm or signal mechanic); ranged combat stays blocked (no arrow row: bow and sling are arm rows with a melee reach).
- row-status (no run file): objects 130 defined, 129 reachable, 128 mechanical, 128 useful, 92 planner; buildings 46 / 45 / 46 / 45 / 46.
- Planner: the cover buildings read as occupancy (Safety), the camp and arena as Build only; nobody plans to train, take cover or keep watch (R128 (5)).

**Pins (re-pinned once):**

| pin | before | D27 batch C |
|---|---|---|
| default 2d | 505a73a21a0aa289 | 453a14c7106517c2 |
| OldDefault | f6e1c216ac259474 | 188b2c4c66ba0317 |
| `--hq 0` | f26463332e743538 | 06e584cac7e20814 |

Cause: catalogue content (six new designs, the training stone and its recipe, new rows). R126: the D25 founding fixtures (`D25_FoundingFixture`, `_FirstRoad`, `D25_B1_ExpiredRoadSite_GivesNoRoadBelief`) pass.

**Tests:**
- New: `D27CatalogueCTests` (4): cover (an armed striker's attack 3 lands in full in the open and as 1 at an occupant of the barrier; the fortress levels 4/6; the citadel is not a design); vantage (a tower occupant's percept sight is 5 nodes more); training (a camp session adds 25 strike practice and at least 150 Energy pressure; 25 practice does not change the blow; practice caps at 300 and adds 3 attack points; 100 evasion practice turns one point; the arena trains evasion); the training stone installed in the camp and lifted adds 10 strike practice. `CatalogueMechanicsTests`: a fixture Train case (practice gained, the session tires).
- Updated: Catalogue_Tests (counts 130/46/122, rows 663, active 176, report lines, effect kinds 1-26), UN0 `Wares_LayoutNeutral` unique list + the training stone, UN0 `Effect_RegistryDispatch` (26 Train, reserved probe 27; code commit), D18 pins. P20 unchanged (the training stone used its R88 id 135; next free prehistoric still 163).
- Gates: compile 0 errors (both commits). God.Catalogue format, generate, validate (OK), report, manifest-status; `god-train row-status`. Code commit 80c0404: generate byte-identical; D18Tests, E1Tests, Catalogue_Tests, StaticAudit, P24 and combat tests 55/55; full God.Sim.Tests 684/684 (after the UN0 registry test update). Batch tree: targeted God.Runner set (`D18Tests|.D25|.D26|P20|P21|P22|P23|P24|Catalogue|StaticAudit|WareWidthScan|S2World|E1Tests|WP4|D20|D27Catalogue|HeuristicBrainTests`) 484/489 before the re-pin, the failures the 4 pin tests and the known `H1_H2_H3` (Expected >= 2, was 1); after the re-pin the pin tests and the D25 founding fixtures 9/9. Full God.Sim.Tests 684/684. Not run: the full God.Runner.Tests project, Unity EditMode, a heuristic run.

**Open:**
- Nobody plans to take cover, keep watch or train (R128 (5)); the mechanics are physical and scripted-tested, not autonomous.
- Cover holds only while the occupancy holds; whether a blow whose pain breaks off the action also ends the occupancy is not tested (the test measures one blow).
- Practice never decays (provisional); the numbers (cover, vantage, places, practice, Energy) are provisional.
- Fire warning station OBJ-128 stays deferred; ranged combat stays blocked (no arrow row); "train ox" and the market stay as R130.

**Phase 4 (neural Act encoding gaps):**
- A person's practice, an occupied level's cover and vantage are not in the percept (vantage shows only as a larger sight).
- Design head (32 options, R126): six more known designs; `PatchPlace` keeps the heuristic right, a neural policy cannot name designs past option 31.

## D29 set C: food-chain physics (4 Dec; owner D29, R139)

**Rows changed.** No row was added and no other row changed:
- Bread (OBJ-029): nutrition 400 -> 800.
- Farm (BLD-033) wheat recipe 1040: 3 -> 6 wheat on a fully tended plot. Tends scale as before: 2 / 4 / 6.
- Recipe labour:
  - bakery (BLD-011) recipe 1029: 150 -> 75;
  - bakery recipe 11029: 150 -> 75;
  - stone workshop (BLD-057) recipe 1110: 90 -> 45;
  - primitive hearth (BLD-054) recipe 1051: 90 -> 45.

**Checks.** `validate` passes: OK, 203 production steps. CatalogueHash 6b33c03a -> 022dd47b.

**Pins.** One re-pin: `--hq 0`, the D27 dev3 pin, the C1 day-end hashes and the P23 wheat count. The D18 default and OldDefault pins are unchanged.

**Coverage.** ROW_STATUS was regenerated from the default arm after set C (B, `developed3,stock:2`, 10 seeds x 30 days): 40 objects and 14 buildings are autonomous on some seed (39 and 15 before).

Detail: `docs/unification/experiments/D28_PHASE3_RESULTS.md` "Set C".
