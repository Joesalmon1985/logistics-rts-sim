# D30 mechanics (WP1): carry-sized TAKE mask and food accounting

Branch `d30-mech` (from `unity/poc` dc439fc). Owner authority: `OWNER_DIRECTION_2026-12-05_D30.md`, WP1.

## 1. Carry-sized TAKE mask (checkpoint 1)

### Rule before / after

- **Before:** the legality mask (`Motor.Legal`, `Assets/God/Sim/Unified/Motor/Legality.cs`) probed TAKE with quantity 0, which the
  motor reads as "the whole lot". A lot heavier than the taker's free carry (for example a merged field-bin wheat lot, 14-18 units,
  weight 28-36, against carry 12) was masked, although the motor itself executes a TAKE of part of the lot (quantity 1..999).
- **After (runner default):** the mask probes a one-unit TAKE. The TAKE bit is set iff, for some perceived person, lot or building and
  some quantity option, the motor accepts the take (or would see it resisted by an awake holder). The motor is unchanged: the same
  reach, carry weight, free or mergeable slot, haul (led or dragged: one unit, empty hands), water-vessel room, ruined-building and
  existence rules. Every one of these is monotone in the count, so "one unit fits" is exactly "some quantity fits".
- No new rule, no relaxed access: only agreement between the mask and the motor. Conservation is the motor's (`Goods.Move`).

### Where it lives

- `UN2Tuning.TakeMaskCarry` (`Assets/God/Sim/Unified/UnifiedTuning.UN2.cs`): 1 = carry-sized probe, 0 = historical whole-lot probe.
  The **tuning default stays 0** (historical, so the tuning record and the state hash of a historical run are unchanged), and the
  runner sets 1 by default, as R108 did for food portions and D20 for HQ mode.
- Runner option `--take-mask carry|whole` (`HRunSpec.TakeMask`, parsed in `RunSetup.D18Options`, applied in `RunSetup.ApplyTuning`;
  recorded in `run.json` as `take_mask: whole` only when not the default). Every runner path gets it: `heuristic`, `research`
  (and its checkpoints, through the spec arguments), `bench`, `trace`, `health`, and the Unity live view (`RunSetup`).
- Fixtures built on a bare `SimTuning` (most EditMode/Runner fixtures) keep the historical mask unless they set
  `t.Unification.UN2.TakeMaskCarry = 1`.

### Same class of disagreement elsewhere (checked)

- **DROP:** legal whenever something is carried; the motor drops to the ground at the actor's node, which always has room. Agrees.
- **USE / Deposit (`DepositHandler`) and the other USE moves:** the motor moves the whole source lot (`PhysFx.Units` = the lot's
  count; the quantity head is ignored by USE). The mask probes the same whole-lot USE. They agree, so this is not the same bug.
  Consequence, reported only: a store with room for part of a carried lot refuses the deposit (`Full`); a person can split first
  with DROP-with-quantity or carry less. Making USE deposits partial would be a motor rule change, not an agreement fix.
- **Hand-over / grab** go through TAKE (covered above).

### Evidence

- `DotNet/God.Runner.Tests/D30TakeMaskTests.cs`:
  - `D30_TakeMask_AgreesWithMotor_Randomised`: 400 randomised rounds over every catalogue ware (weight >= 1), lot sizes 1-24,
    random pre-loaded carries, and eight holder kinds (ground here, ground beside, container bin, building storage, workstation
    output, laid-out inputs, an unconscious person's carry, an awake person's carry). Truth = the motor's `Check` over every
    perceived take target and every quantity bucket. Result: mask == truth on all 327 counted rounds; 247 legal (229 executed and
    moved >= 1 unit, 14 resisted); 170 rounds were legal only as a partial take, and the historical mask disagreed with the motor
    on exactly those 170; units of the ware and of all wares conserved on every executed take; `UnifiedInvariants` clean after
    every take that started from a clean state (229).
  - `D30_TakeMask_MergedFieldLotHeavierThanACarry`: the measured case (wheat lot above one carry in a building bin): masked under
    the historical rule, legal now; the motor still refuses the whole lot (`NoRoom`) and takes a carry-sized part; conserved.
  - `D30_TakeMask_RunnerOption`: parsing, default carry, tuning default historical.
- **Historical configuration (R151):** `research --seed 900001 --days 6 --hash-every 1` on presets C1 and C3, the pre-change build
  dc439fc against this build with `--take-mask whole`: 6/6 day-end state hashes identical on both presets; all output files
  byte-identical except `run.json` (records the option) and `memory.csv` (process memory). `bench --mode minimal --tribes 1 --days 10`
  (p12): dc439fc `e030785f76c2849c`, this build `--take-mask whole` `e030785f76c2849c`.

### Re-pin (one batch, intentional rule change)

| pin | old | new | why it moved |
|---|---|---|---|
| `D18Tests.PinnedDefault2dValue` (D18 default, 2 days) | `453a14c7106517c2` | `1e297072d98f6f75` | tuning record only (the 2-day run did not change with the mask alone) |
| `D18Tests.PinnedOldDefault2dValue` (`OldDefault()`) | `188b2c4c66ba0317` | `d89ada54bc1c947f` | tuning record only |
| `D18Tests.PinnedPreHq2dValue` (`--hq 0`) | `c352e90da4dfe433` | `f45b0998050998d0` | tuning record only |
| `D27ScenarioTests.PinnedDev3FullStock2d` | `11049080434491345349` | `11825726178623531762` | behaviour (takes from heavy lots) |
| `D28Day3HashTests` C1 day 1-4 | `a2ab29e805ab39b4`, `9956381d589349c5`, `b7de507663d7695d`, `457a3e66c4c7296a` | `eb0c6e022a763b64`, `a41d6b4dd7e4aaf2`, `3d937bbbee4093f9`, `805bd8ba219fa7df` | behaviour from day 1 |
| bench p12 minimal (10 d) | `e030785f76c2849c` | `4612cffe612a6d3b` | runner default |
| bench p72 minimal (10 d) | `0f5224f416ea5c89` | `157ec4034e91e398` | runner default |
| bench p225 minimal (5 d) | `f0f2780b4cf3a6d7` | `a8737acb63864959` | runner default |

The bench p450, p600 and p1200 references were not re-measured (cost). Legacy neutrality pins (M4, M5, F1, Demog*) do not read the
mask (unified mode only) and were run unchanged (see the verification list).

### For the brain

- `--p3` bit 18 `PartialTake` is redundant under the carry-sized mask: the mask's TAKE bit is now set whenever a part of a perceived
  lot can be taken. The brain can drop it from its reasoning (it stays meaningful only with `--take-mask whole`). The brain still
  chooses the quantity: a quantity above what the carry holds is refused `NoRoom` by the motor, as before; cap the requested count
  at the free carry (weight and slots) for a partial take.
- A test fixture built with `PrimitiveFixture` (tuning defaults) has the historical whole-lot mask; set
  `t.Unification.UN2.TakeMaskCarry = 1` to test against the runner's mask.

### Verification (checkpoint 1, 5 Dec, build of this commit)

- `dotnet build DotNet -c Release`: 0 errors. `AgentScripts/check-game-compile.ps1`: 0 errors.
- God.Sim.Tests, filter `Static|Determinism|Save`: 52/52 passed.
- God.Runner.Tests, filter `.Static|Brain_Budget|D18Tests|D20Tests|D27ScenarioTests|D28Day3HashTests|D28BoundTests|
  LiveRunEquivalenceTests|HealthCommandTests|D30TakeMask|D28Batch2Tests|UN2MotorTests|UN2InterfaceTests|WP4Tests|M5NeutralityTests|
  F1NeutralityTests|M4LifeCycleTests|DemogConceptionTests|SaveLoad|Determinism|D19Tests`: 122 passed, 1 failed:
  `UN2InterfaceTests.Motor_Scale_NoAllPairs` (machine-sensitive timing ratio 2.59 > 2.3 on a machine loaded by other agents' runs;
  listed as machine-sensitive in the brief; not a determinism or behaviour failure). M4/M5/F1/Demog neutrality pins unchanged and passing.
- `AgentScripts/sim-health.ps1` (redirected to a file): PASS.

## 2. Food accounting (checkpoint 2)

### Rule before / after

- **Before (historical, `--food-accounting legacy`):** a recipe output of a made food (a catalogue food no forage place yields)
  gave `count x D18.MadeFoodPortions` units (runner default 6) on every recipe step, so food made from made food was multiplied
  again (bread x6, then rations from that bread x6: 36 rations of 500 from 2 wheat's bread of 9,600 nutrition = 36,000). Made food
  never spoiled (only the legacy fish wares had spoil days).
- **After (runner default, `--food-accounting explicit`, `D18.FoodAccounting` 1):** every made-food recipe output states its
  servings in the catalogue (`outputs[].servings`, generated into `WareQty.Servings`); the recipe gives exactly those servings.
  No runner multiplier is applied (`--food-portions` has no effect under explicit), so nothing compounds. Non-food outputs are
  their count, unchanged. A made food keeps the days its catalogue object states (`objects[].def.keepDays`, `ObjectDef.KeepDays`),
  then spoils from carries, bins and the ground as `Consumed(Spoiled)` (the existing spoil path; a recorded sink in the goods
  ledger and in `p3.nutrition_spoiled`).
- **Food -> food rows (owner ruling, R161):** servings are exactly what the catalogue states; no rule in code. The catalogue
  validator (`Audits.FoodServings`) and `D30FoodAccountingTests` require, for every recipe with a food among its inputs,
  `sum(servings x output nutrition) <= sum(input count x input nutrition)`: a food -> food step never creates nutrition. The two rows
  that broke it were fixed in the catalogue (R161 ration batch, provisional): 11030 Ration (fish) 1 -> 2 CookedFish, 21030 Ration
  (meat) 1 -> 2 Meat. (Checkpoint 2 first used a `max(1, floor(in / out))` design rule; it is gone.) Raw -> food rows carry the D18 x6 explicitly (bread 12, flour bread 18, beer 12, strong beer 12, cooked fish 6, meat 6,
  infusion 6), so set C's bread chain is unchanged.
- **Nutrition, consumption, storage:** eating consumes one unit and relieves its catalogue nutrition (unchanged); stores count units
  against capacity (unchanged); the goods ledger balances units exactly (C1), so nutrition produced = eaten + spoiled + held,
  ware by ware, in both modes.
- Tuning default 0 = historical; `FoodAccounting` is omitted from the tuning JSON at 0 (`DefaultValueHandling.Ignore`), so a
  legacy run's tuning record and state hash are those of dc439fc. The heuristic brain's belief of a recipe's yield follows the
  servings (`CatalogueMeans.SetExplicitFood`, called by `RunSetup.ApplyBrain` under explicit; the only brain edit).

### Servings and keeping times (catalogue, provisional where marked)

| recipe | inputs (nutrition) | output | servings | out nutrition | historical x6 |
|---|---|---|---|---|---|
| 1029 | 2 Wheat + 1 Water + 1 Charcoal | Bread | 12 | 9,600 | 9,600 |
| 11029 | 2 Flour + 1 Water + 1 Charcoal | Bread | 18 | 14,400 | 14,400 |
| 1003 | 2 Wheat + 2 Water | Beer | 12 | 1,800 | 1,800 |
| 1036 | 3 Wheat + 2 Water | StrongBeer | 12 | 2,400 | 2,400 |
| 11054, 1054 | 1 Fish + 1 Log | CookedFish | 6 | 2,400 | 2,400 |
| 1027 | 1 RawMeat + 1 Log | Meat | 6 | 2,700 | 2,700 |
| 1101 | 1 Water + 1 Herbs + 1 Charcoal | HerbalInfusion | 6 | 1,800 | 1,800 |
| 1030 | 1 Bread (800) | Ration | 1 | 500 | 3,000 |
| 11030 | 2 CookedFish (800; was 1, R161) | Ration | 1 | 500 | 3,000 |
| 21030 | 2 Meat (900; was 1, R161) | Ration | 1 | 500 | 3,000 |
| 1035 | Bread + Beer + CookedFish (1,350) | Snack | 1 | 700 | 4,200 |
| 11035 | Bread + Beer + Meat (1,400) | Snack | 2 | 1,400 | 4,200 |
| 1026 | Bread + StrongBeer + CookedFish (1,400) | Meal | 1 | 1,000 | 6,000 |
| 11026 | Bread + StrongBeer + Meat (1,450) | Meal | 1 | 1,000 | 6,000 |

Keeping days (provisional, owner to confirm): Bread 4, Beer 10, StrongBeer 20, CookedFish 2, Meat 2, HerbalInfusion 1,
Ration 30, Snack 3, Meal 2. Forage foods keep their UN1 days as before.

Rows whose quantities changed (R161, provisional): 11030 inputs CookedFish 1 -> 2; 21030 inputs Meat 1 -> 2. No other food -> food row
broke the inequality (1030 800 -> 500, 1035 1,350 -> 700, 11035 1,400 -> 1,400, 1026 1,400 -> 1,000, 11026 1,450 -> 1,000).

### Water and vessels (physical; no code change)

Water is physical (P2-2): it exists only in carried vessels, on workstation benches and in installed containers (invariant Water-1).
`DotNet/God.Runner.Tests/D30WaterCycleTests.cs` follows one full cycle on the real catalogue with primitive controls only (USE, TAKE,
DROP): no vessel, no fill; the WaterJug's Fill row at a fresh point creates exactly the jug's capacity (4, its Fill row) booked
`Drawn`; a full jug draws no more; one unit drunk from the jug (`Drunk` 1), one set down and poured away (`Poured` 1, nothing on the
ground), the rest laid out on the bakery's bench, bread 1029 uses exactly one unit (`ProcessInput` 1), the leftover taken back into
the same jug lot and drunk; the jug (same lot id) is then empty, relieves nothing, and is refilled to 4. At every step
`Drawn - Drunk - Washed - ProcessInput - Poured == held`, no other produce reason ever creates water, and the invariants are clean.

- WaterJug `Uses` 0: the jug never wears (no `Wear` consumption); reusable without limit. The InfusionPot (`Uses` 200) is a tool that
  wears one use per infusion recipe and also holds 3 water.
- No recipe consumes water that never existed: a recipe consumes only what lies in its bench's input bin, and water reaches a bench
  only from a carried vessel (the TAKE/USE room checks); no catalogue recipe outputs water; the only water producer is `Drawn`.
- **Declared rule (owner, open point):** water points are inexhaustible sources; water becomes a ledger unit when it is drawn into a
  vessel. Drinking or washing at a water point with an empty hand relieves the need without a ledger unit (unchanged).

### chain-bound (tools, median developed3 distances; nutrition per labour tick, marginal / amortised)

| case | bread via flour | direct bread | beer | bread -> ration | wild-cattle meat |
|---|---|---|---|---|---|
| E (explicit servings) | 14.00 / 11.01 | 12.53 / 10.19 | 2.68 / 2.18 | 3.48 / 2.60 (6,000 nutrition a batch) | 6.30 / 5.93 |
| P6 (historical) | 14.00 / 11.01 | 12.53 / 10.19 | 2.68 / 2.18 | 12.30 / 9.24 (36,000: the compounding) | 6.30 / 5.93 |
| P1 (historical) | 3.29 / 2.58 | 2.83 / 2.29 | 0.64 / 0.52 | 1.38 / 1.03 | 1.37 / 1.29 |

Set C is kept: bread via flour 14.0 per labour tick under explicit. `ChainBound` gains `BoundParams.Explicit` (servings) and prints
an E case beside P6 and P1 in every table.

### Evidence

- `DotNet/God.Runner.Tests/D30FoodAccountingTests.cs`: the static audit (every made-food output states servings, no food -> food
  row outputs more nutrition than its food inputs, every made food has keep days; the table above is its output); explicit ignores portions 1 and 6,
  legacy keeps them; bread keeps 4 days explicit (legacy -1), is still carried after 3 days and gone after its day, booked
  `Consumed(Spoiled)` 3, invariants clean.
- `D28BoundTests`: `D30_Bound_PerfectBreadChain_Explicit_MatchesTheCalculator` (the scripted perfect chain under explicit: 3 batches
  x 12 servings = 36 bread, 798 busy ticks, 36.09 per tick, calculator 36.14); `D30_Bound_Explicit_NoCompounding` (ration chain
  nutrition = bread servings x 500 explicit, 2 x 6 x 6 x 500 historical). The historical tests are unchanged and pass.
- **Historical configuration (R151):** `research --seed 900001 --days 6 --hash-every 1 --take-mask whole --food-accounting legacy`
  on C1 and C3, this build (after the unity/poc merge) against dc439fc: 6/6 day-end hashes identical on both; every output file
  byte-identical except `run.json` and `memory.csv`. bench p12 `--take-mask whole --food-accounting legacy`: `e030785f76c2849c` =
  dc439fc. (A first attempt differed only in the tuning record, `"FoodAccounting":0` written inside the non-default D18 block; fixed
  by omitting the field at 0.)
- Explicit default, C1 6 days (seed 900001): 257 alive at day 6, 0 deaths (legacy: 255, 2 deaths). Not a measured comparison.
### Re-pin (one batch, explicit food accounting as the runner default)

| pin | old (checkpoint 1) | new | note |
|---|---|---|---|
| `D18Tests.PinnedDefault2dValue` (also D19 evidence counters) | `1e297072d98f6f75` | `458432b6f9d739db` | behaviour |
| `D18Tests.PinnedPreHq2dValue` (`--hq 0`) | `f45b0998050998d0` | `7dc2411fc6aff4a6` | behaviour |
| `D18Tests.PinnedOldDefault2dValue` (`OldDefault()`) | `d89ada54bc1c947f` | unchanged | `OldDefault()` now also sets `FoodAccounting = 1` (legacy; its `--food-portions 1` only means something there); `WP4Tests` parses `--food-accounting legacy` with the other off flags |
| `D27ScenarioTests.PinnedDev3FullStock2d` | `11825726178623531762` | `319999168945632267` | behaviour |
| `D28Day3HashTests` C1 day 1-4 | `eb0c6e022a763b64`, `a41d6b4dd7e4aaf2`, `3d937bbbee4093f9`, `805bd8ba219fa7df` | `79bdd834afeb041e`, `0470dd8c796cb40b`, `2d4237fa717c82df`, `db3999c977ca478d` | behaviour from day 1 |
| bench p12 minimal (10 d) | `4612cffe612a6d3b` | `e9c8a31382e366a1` | |
| bench p72 minimal (10 d) | `157ec4034e91e398` | `b7c8608de7d9e0ed` | |
| bench p225 minimal (5 d) | `a8737acb63864959` | `9f7da5dd678d630b` | |

`D18_FoodPortions_ARecipeBatchYieldsSeveralPortions` exercises `--food-portions`, which acts only under the historical accounting:
it now passes `--food-accounting legacy` (its assertions unchanged). Legacy neutrality pins (M4, M5, F1, Demog) did not move.

### Verification (checkpoint 2, build of this commit, after the unity/poc merge)

- `dotnet build DotNet -c Release`: 0 errors. `check-game-compile.ps1`: 0 errors.
- God.Sim.Tests `Static|Determinism|Save`: 54/54.
- God.Runner.Tests, the checkpoint-1 filter plus `D30Food|CompetenceTests|P22WaterTests|P22CatalogueTests|P23CropTests`: 156 run; the
  failures were the pins above (re-pinned, rerun: D18Tests, D19, D20 Hq0, D27 dev3, D28Day3Hash: 20/20; WP4Tests: 6/6) and
  `Motor_Scale_NoAllPairs` (machine-sensitive: once an Encode steady-state allocation of 3,168 bytes over 272,216 encodes inside the
  long batch, alone 0 bytes but the 2.3x timing ratio at 2.34 on the loaded machine).
- `sim-health.ps1` (redirected to a file): PASS (89 s); food line: forage 1,254,620, made 31,500, spoiled 111,990 nutrition.
- `god-train chain-bound`: the table above.
### After merging unity/poc 6fa1ee4 (catalogue A batch 1, WP3, WP4) into checkpoint 2

The catalogue was regenerated from the merged `catalogue.json` (`format`, `generate`, `validate` OK, `report`), catalogue hash
`dcaebbf79a458d82...`; the workbook id (`f764df01...`, the trained artifacts' check) is unchanged. The pins unity/poc had re-pinned for
catalogue A moved once more with explicit food accounting:

| pin | unity/poc 6fa1ee4 | merged (explicit default) |
|---|---|---|
| `D18Tests.PinnedDefault2dValue` | `e939234d138f3563` | `e637d2bbbe203d1d` |
| `D18Tests.PinnedPreHq2dValue` | `933742264b9d91c5` | `083665161324cda7` |
| `D18Tests.PinnedOldDefault2dValue` | unity/poc's value | unchanged (legacy accounting) |
| `D27ScenarioTests.PinnedDev3FullStock2d` | `14697173302842238117` | `5292744109958548457` |
| `D28Day3HashTests` C1 day 1-4 | `0470941b2539cdb1`, `cbf6d93ffe4424a5`, `dd551b4a0be0c33f`, `6bd607df04afc328` | `f448f2aafff93807`, `49739ab9d11ecbe9`, `6e98793b1aca7c0c`, `6bf4f31be69d72ae` |
| bench p12 minimal (10 d) | `e6d5820fc2a0d899` | `fdf85a102088bcc3` |
| bench p72 minimal (10 d) | not measured | `5a2e2577d101037d` |
| bench p225 minimal (5 d) | not measured | `96a98773b2aa7999` |

R151 after the merge: `research --preset C1|C3 --seed 900001 --days 5 --hash-every 1`, unity/poc 6fa1ee4 against the merged build
with `--food-accounting legacy`: 5/5 day-end hashes identical on both, every file byte-identical except `run.json` and `memory.csv`;
bench p12 `--food-accounting legacy` `e6d5820fc2a0d899` = unity/poc.
### After merging unity/poc 2db4d4f8 (reference policy default, R160) and the R161 ration batch

`OldDefault()` sets both `LegacyPolicy` (R160) and `FoodAccounting = 1`; `WP4Tests` parses `--policy legacy --food-accounting legacy`.
"Legacy" now means historical accounting and policy over the current catalogue (R161); the frozen builds B1-B5 remain the byte-exact
historical record.

| pin | unity/poc 2db4d4f8 | this commit | cause |
|---|---|---|---|
| `D18Tests.PinnedDefault2dValue` (and D19) | `9a99607603016970` | `0842c397573cd894` | explicit accounting + R161 |
| `D18Tests.PinnedPreHq2dValue` (`--hq 0`) | `4f3ef0cb5bd67fd6` | `01effb08e8aeeb70` | explicit accounting + R161 |
| `D18Tests.PinnedOldDefault2dValue` | `b28906f0fcd91834` | `b28906f0fcd91834` (unchanged) | legacy accounting; R161 does not reach this 2-day run |
| `D27ScenarioTests.PinnedDev3FullStock2d` | `10055489692482287081` | `10592258500940205291` | explicit accounting + R161 |
| `D28Day3HashTests` C1 day 1-4 | `27627f04e898899b`, `8b8c46995b0235e9`, `18cdac4604b3eb48`, `42ec446737eb1410` | `8939ec8a48a15bf5`, `92ff42fc85a70ceb`, `7f88402b519430c9`, `eb325b5f64e9ccb9` | explicit accounting + R161 |
| bench p12 minimal (10 d) | `8cadd7a47391cf6d` | `fdf85a102088bcc3` | |
| bench p72 minimal (10 d) | `98660b45af2e7883` | `676eb91781197cb3` | |
| bench p225 minimal (5 d) | `d75e87e5491a64b4` | `49e06319fa63a092` | |

**R151 for `--food-accounting legacy` (repeatable procedure).** The R161 input counts are shared catalogue content (brain and physics
read `r.Inputs`), so they move legacy runs too: the merged build with `--food-accounting legacy` differs from 2db4d4f8 from day 1 on
C1 and C3. The accounting option itself is proven with the catalogue held fixed:
1. build 2db4d4f8 (`git archive 2db4d4f8 -- Assets DotNet docs`, `dotnet build DotNet/God.Train -c Release -o REF`);
2. in this tree, set the inputs of 11030 and 21030 back to count 1 in `catalogue.json`, run `God.Catalogue generate`, build
   `DotNet/God.Train -c Release -o BIS`, then restore `catalogue.json`, `catalogue.csv`, `CATALOG1_REPORT.md` and the generated files;
3. `REF\god-train research --preset C1|C3 --seed 900001 --days 5 --hash-every 1 --out ...` and
   `BIS\god-train research ... --food-accounting legacy --out ...`;
4. compare: 5/5 day-end hashes identical on C1 and on C3; `events_daily.csv`, `events_tail.jsonl`, `hashes.csv`, `lineage.jsonl`,
   `population_daily.csv`, `stats.csv`, `stats_long.csv` byte-identical (`run.json` records the option, `memory.csv` is wall clock).

**Open verification debt: R151 for `--food-accounting legacy` at 20 days (5 Dec close-out).**
- What was run: C1 and C3 (seed 900001, `--hash-every 1`) for 6 days against dc439fc, and 5 days after each merge. R151 asks for 20 days at a re-pin. The 20-day proof was not run and was not re-run later.
- Why it cannot be run on the final head directly: later catalogue batches moved OldDefault on purpose (R161: shared catalogue content moves legacy runs too), so the final head with `--food-accounting legacy` is not expected to match the build before the change.
- What does hold: the legacy neutrality pins (M4, M5, F1, Demog*, Neutrality) never moved on 5 Dec; the reference-policy stream's R151 on C1 and C6 for 20 days (`--policy legacy`) was identical across its own changes.
- To close it: compare the last commit before the change, f88ffc88 (0317466f's parent), with 0317466f run with `--food-accounting legacy`. `--policy` does not exist at either commit (it came with R160 at 2db4d4f8); the default policy there is already the legacy planner, so no policy option is passed.
  1. `git worktree add ..\wt-r151-ref f88ffc88` and `git worktree add ..\wt-r151-bis 0317466f`; in each, `dotnet build DotNet/God.Train -c Release -o REF` (resp. `BIS`).
  2. `REF\god-train research --preset C1|C3 --seed 900001 --days 20 --hash-every 1 --out ...` and `BIS\god-train research --preset C1|C3 --seed 900001 --days 20 --hash-every 1 --food-accounting legacy --out ...`.
  3. Pass: 20/20 day-end hashes identical on C1 and on C3; every output file byte-identical except `run.json` and `memory.csv`.

### Competence after the 2db4d4f8 merge (`competence.ps1 -NoBuild -Seeds 900001,900002,900003`, build 6b8d1025)

Autonomous 15/42 (pre-merge unity/poc 2db4d4f8: 17/42), mechanical 42/42. (The denominator 42 was the chain set at that time (chains x 3 seeds); it is 45 since the bench added chains. The measured numbers are unchanged (corrected 5 Dec close-out).) The same build with `-Extra '--food-accounting','legacy'`
(current catalogue, R161 included) gives autonomous 17/42, so the drop comes from explicit accounting, not from the R161 input counts.

| chain | explicit (default) | legacy accounting | per seed, explicit |
|---|---|---|---|
| agriculture | 2/3 | 3/3 | P, P, flour 1110 |
| ration | 0/3 | 1/3 | ration 11030, cooked fish 1054, cooked fish 1054 |
| pottery | 1/3 | 1/3 | P, fill vessel (legacy: water jug 1137), charcoal 1051 |
| all other chains | unchanged | | water, cook-fish, cook-meat, armour 3/3; textiles, beer, mining, metallurgy, tools, weapon, construction 0/3 |

- Ration: under explicit a ration is 2 CookedFish (800) -> 1 Ration (500); under legacy 1 ration step gave 6 x 500. Seed 900001
  spends 1,404 ticks making cooked fish but never makes a ration (a reading of the goal log, not traced: the heuristic values the step by its yield, and
  a nutrition loss for 30 keeping days does not pay against fish that is eaten within its 2 days). This is the owner's
  no-compounding rule working as written; rations will only be made when keeping matters to the brain (open point).
- Agriculture seed 900003: under explicit the person spends 12 days on logs, crops and stock-food without milling flour; under
  legacy it passes in 4.2 days. Not traced to a single cause: the run diverges early (cooked fish and meat give 6 servings that
  spoil in 2 days instead of keeping), which changes the goal sequence. An attribution, not a proven mechanism.

### Verification (clean build of 6b8d1025)

- A stale incremental build (the bisect restored source files with old timestamps, so God.Sim kept the ration inputs at 1)
  made the first post-commit run fail six catalogue and pin tests; `dotnet build DotNet -c Release --no-incremental` fixed it, and every result
  below comes from that clean build. The committed pins were right.
- `dotnet build DotNet -c Release`: 0 errors. `check-game-compile.ps1`: 0 errors.
- God.Runner.Tests (Static, Brain_Budget, D18, D19, D20, D27, D28Day3Hash, D28Bound, D28Batch2, LiveRunEquivalence, HealthCommand,
  D30*, UN2Motor, UN2Interface, WP4, Neutrality, M4LifeCycle, DemogConception, SaveLoad, Determinism, CompetenceTests, P22Water,
  P22Catalogue, P23Crop, Catalogue_*): 182/182. God.Sim.Tests `Static|Determinism|Save`: 54/54.
- `sim-health.ps1` (redirected to a file): PASS (66 s); living 225 -> 287, food eaten: forage 1,229,780, made 27,600, spoiled 104,980.
- bench re-measured on the clean build: p12 `fdf85a102088bcc3`, p72 `676eb91781197cb3`, p225 `49e06319fa63a092` (as in the table above).

## 3. Maintenance audit (Job 3; no rule added)

The workbook (`God_of_the_Island_Core_Design.xlsx`, sheets NPC Actions, Objects, Buildings; every cell searched for repair,
maintenance, upkeep, decay, durability, condition, deterioration, damage, wear, fire, burn, collapse, ruin, break, uses, lifetime,
replace) defines **no** decay, damage, upkeep or repair of buildings, furnishings or roads, and no repair recipe or cost. The only
hits are names and functions unrelated to upkeep: Fire tongs (a tool), Notice board ("durable symbols"), Fire warning station
(a staffed lookout), and the Ranger's Hut, whose "maintain visible woodland" is a woodland function, not building upkeep. So no
decay rule was invented.

What physically exists:

- **Tool wear and replacement (the only maintenance that exists).** The catalogue's `uses` (added by P2-4, a catalogue column, not a
  workbook value) gives 14 tools a life: BreadPaddle 150, FellingAxe 300, FireTongs 300, FishingRod 300, Hammer 300, HuntingSpear 300,
  KitchenTools 300, Pick 300, Scythe 300, Shovel 300, WoodTongs 100, CookingGrate 600, InfusionPot 200, GrindingStone 400. Each sped-up
  use costs one use (`Resolver` line 266 -> `Goods.Wear`); at zero the lot is consumed as `Consumed(Wear)` (ledger sink;
  `Phase3Observer` counts `tool_worn_out`, `AcquisitionObserver` "worn_out"). Replacing a tool means making a new one with its recipe
  (for example, Metal Workshop 1011 Fire tongs). WaterJug and other vessels have `uses` 0 and never wear. The catalogue's "wear" rows on armour
  mean putting the armour on, not wearing it out.
- **Building condition: a state field with no rule that changes it.** `Building.Condition` (hashed), `UN3.NewCondition` 1000,
  `UN3.MinOperational` 1. `Buildings.Operational` gates every station, store, TAKE, site and settlement use. A ruined building has its
  stores `Blocked`, loses its occupants, and a well loses its water point. `Buildings.SetCondition` ("UN4's damage and repair") is
  called only by tests (UN3bCollectionTests, UN3bFurnishingTests); no sim path lowers or raises a condition, so every building stays at
  1000 for ever.
- **Furnishings** (`ContainerRec`: lot, building, bin, cap) and **roads** (D20/D25 road sites) carry no condition. The "road repairs" in
  `Assets/God/Sim/Ai/AiBrain.cs` belong to the older board AI (reconnecting a road network), not to the unified sim.
- **Damage:** `Strike` and `Shoot` target persons only (TargetKind Npc); there is no fire, no siege and no weather damage to buildings.
  `Buildings.Remove` (UN4 destruction of an empty building) is called only by tests and the scenario builder.

So "maintenance reported as zero" is correct for buildings, furnishings and roads. The only maintenance labour that exists is
remaking worn-out tools (counted by `Consumed(Wear)` plus the replacement recipe's labour).

**Owner question (M1):** should buildings, furnishings or roads lose condition, and how? Please decide:
(a) the cause: use, time, weather or damage;
(b) the rate per building;
(c) what low condition does: does output fall, or is there only the ruin at 0 that exists now;
(d) the repair: which USE, what materials and labour from the catalogue, and how much condition it restores.

The condition field, the ruin effects and `SetCondition` are already in place, so a catalogue-driven rule would be a small,
generic change once the numbers exist.

### Open owner points

- Keeping days of made foods (provisional): Bread 4, Beer 10, StrongBeer 20, CookedFish 2, Meat 2, HerbalInfusion 1, Ration 30, Snack 3, Meal 2.
- R161 ration inputs (provisional): 2 CookedFish or 2 Meat -> 1 Ration (500), i.e. a ration keeps 30 days at a loss of 300 or 400.
- Water points are inexhaustible; drinking or washing at the point books no ledger unit (declared rule).
- Rations under explicit accounting: the heuristic never makes one (0/3) because the step loses nutrition; whether keeping (30 days)
  should be valued by the brain is a WP2/brain decision, not a mechanics one.