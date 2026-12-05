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
