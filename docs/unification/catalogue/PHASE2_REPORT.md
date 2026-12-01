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