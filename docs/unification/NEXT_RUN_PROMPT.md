# Next run prompt (after 4 Dec: owner answers on food physics and take legality, then finish the Phase 3 food chain and the long runs)

To start the next run, open a new Claude Code session in `C:\Users\joesa\Documents\Cursor\RhytmDrama\wt-lrs` and paste the block below. The plan in force is the checklist: its D21 Roadmap section at the top, then the "3 Dec run plan" and the "4 Dec run" blocks. **The section "State at hand-over (4 Dec)" below this block is the current truth. Where the older "State at hand-over (3 Dec, evening)" or the block's FACTS (pins, coverage, open items) and WORK items (A0 to P2-8) disagree with it, the 4 Dec section wins.** The D19 12-hour plan that this prompt replaced is in git history (24fa245).

```
You are the lead of the "God of the Island" headless artificial-life run
(Unity 6000.3.28f1, pure C# sim) in worktree
C:\Users\joesa\Documents\Cursor\RhytmDrama\wt-lrs on branch unity/poc.
Work autonomously and do not ask questions that have a reasonable default;
record the defaults you choose in LEAD_RULINGS.

GOAL AND PHASE ORDER (owner D21 and D25.1; it controls everything)
1. Physical world: D20 HQ mechanics DONE. D23 corrections: Slices 1-2 DONE
   (D25 WP1, 2 Dec). Slice 3 (heuristic road step) and Slice 4
   (bootstrapping) are PARTIAL: road step, --endow-missing, FoundingObserver
   and the B1/B2 founding fixes are in, but no faction founds a 2nd HQ yet
   in 30 d (the fixture now completes an HQ; natural runs stall on
  materials, R118). Finish this first.
2. Complete catalogue, mechanically (D25.2 row-complete bar): all 138 goods
   and 65 buildings. IN PROGRESS: T0-T5 done, see PHASE2_REPORT.md.
   D24 time audit runs alongside (D25.3, D25.18-21): baseline started.
3. Heuristic reference intelligence (only when world and catalogue are
   mechanically complete). 4. Neural imitation. 5. Independent learning.
Neural training stays paused until Phase 4.

READ FIRST, and nothing else up front:
0. This file's "State at hand-over (4 Dec)" (below the block; it wins over
   everything older), then docs/unification/experiments/D28_SUMMARY.md,
   docs/civdiv/OWNER_DECISION_REGISTER.md D28 (and D26, D27), and
   LEAD_RULINGS R132-R150. The "State at hand-over (3 Dec, evening)"
   section is background only.
1. CLAUDE.md.
2. docs/civdiv/OWNER_DECISION_REGISTER.md D23-D25 (D25 = owner answers of
   2 Dec; they override earlier lead defaults).
3. docs/unification/IMPLEMENTATION_CHECKLIST.md: Roadmap (D21), the
   "2 Dec run plan (owner D25)" block with its status notes, the D23/D24
   items.
4. docs/civdiv/LEAD_RULINGS.md R114-R116.
5. docs/unification/experiments/D20_HQ.md, the sections from "D25 WP1"
   to the end (WP1, WP2, A/B 20 seeds, WP2b founding blockers), and
   docs/unification/experiments/D25_WP1_3_DESIGN.md (WP1.6 expiry rule,
   WP2.3 corridor tool, WP3 spec).
6. docs/unification/experiments/D24_BASELINE.md.
7. docs/unification/catalogue/PHASE2_REPORT.md (last section: D25.16
   recipe restoration) and P20_WIDEN_DESIGN.md before P2-0.
8. git log --oneline -20.

FACTS (checked 2 Dec; verify, don't re-derive)
- Unified heuristic brain: Brain.Kind 3, Assets/God/Sim/Unified/Brain/
  Heuristic/. Runner: DotNet/God.Train (heuristic, trace, scenario-check,
  hq-geometry, row-status, time-budget); HeuristicRun.FromArgs is the
  shared spec. Tests: DotNet/God.Runner.Tests (most) and God.Sim.Tests.
- D25 values (provisional, owner-approved): road 3 Log + 3 Clay + 120
  labour; HQ L1 5 Log + 5 Clay + 5 Sheep + 5 Hay + 600; city = BLD-001 L2
  10 Hay + 15 Stone + 900, radius 10 (Hq.Citadel), storage 80, sleep 20,
  fixtures 20, upgrade row on slot 3; settlement radius 6; corridor 2
  along completed own roads; NO road speed bonus; road/HQ sites expire
  after 4 idle days (rule unchanged; counters road_sites_expired and
  sites_expired_progress_*). BLD-062 rejected (D25.11).
- Roll accounting (AllowanceRules, HqMode 1 only): k = max(1, sum of
  completed HQ weights on the hex's corners; settlement 1, city 2); the
  grant, Pending cap and materialise rate scale by k; RawNodeCap does not.
- Heuristic road step (HqMode 1): RoadBelief edge list; beliefs come only
  from physical placement answers (B1 removed the vanished-site source);
  ground lots of road/HQ wares are remembered and taken for sites (B2).
  --endow-missing 1 puts 2 roads + 1 HQ worth of each missing raw type in
  the start hall bin.
- Recipes: original workbook recipes, selected by recipe id
  (Audits.RecipesSelectableById); deferred deviations in R116.
- Pins in DotNet/God.Runner.Tests/D18Tests.cs: default 2d 03e10ab1b1dc0a22,
  --hq 0 ef04e6d722428bc3, OldDefault 003fa1414182708a. CatalogueHash
  d318f167, 333 interaction rows.
- Catalogue: hand-edit docs/unification/catalogue/catalogue.json; tool
  DotNet/God.Catalogue (format, generate, validate, report,
  manifest-status). Ware ids up to 159 only; widening is P2-0 (D25.17:
  investigate a future-proof range larger than 256).
- Open gates (never weaken): HeuristicBrainTests.H1_H2_H3 (radius 6, R115,
  classified no legal site). D25_FoundingFixture now passes (seed
  900001 only); natural founding is the open behavioural gate. Machine-sensitive timing tests:
  World_Scale_NoAllPairs, LabAll_UnderSixtySecondsOnOneCore (R115).
- Configurations: W = default; P = --provision 1 --food-portions 6
  --lean-reserve 2; --scenario dev:N[,prim:M]. Seeds: probes
  900001-900008, validation 900001-900020.
- Viewer: tools/replay-viewer/index.html via the replay-review entry in
  RhytmDrama/.claude/launch.json (port 8766).

WORK, in order
A0. FINISH D23 SLICES 3-4 (Opus; reachability, not optimisation). Done
   2 Dec night: the fixture completes the HQ (day 8); progress-scaled
   expiry; per-site trace (GOD_HQTRACE). Remaining:
   1. Apply the owner's R118 answers. Natural founding is 0/120 at 30 d
      and 2 HQs at 60 d (10 seeds). Stalls are materials-led: Hay locked in
      never-expiring city-upgrade sites, no Clay collector, founders blind
      to what a site still needs, split frontiers.
   2. Trace the road placement failures ("no remembered node satisfies
      its placement rule" x228) and the 25 factions with a vertex but no
      road site.
   3. hq-geometry --d23 corridor-access tool (WP2.3).
   4. 20-seed A/B at 60 d after the fixes; report honestly.
A1. D24 completion (Sonnet): the needs table and the travel-free physical
   model are done (76dd75e). Remaining: travel in the model, retroactive
   failed-episode attribution, per-need critical ticks and deaths, a
   per-row breakdown of "other needs"; update D24_BASELINE.md. Then the developed benchmark
   (D25.21).
A2. P2-0 ware-id widening (Opus), under D25.17.
A. Lead start (0:20): Release build, check-game-compile.ps1 (0 errors),
   the D18 pin tests. If the last full suite is older than HEAD, run it once
   with output to out/suite_start.txt and nothing else running.
B. PHASE 2 COMPLETION (owner D22; the main work of the run)
   Coverage at hand-over: see "State at hand-over" below and
   docs/unification/catalogue/ROW_STATUS.md.

   ONE BATCH (one catalogue editor at a time):
   1. Edit catalogue.json.
   2. Run God.Catalogue format, generate, validate, report and
      manifest-status.
   3. Run god-train row-status.
   4. Re-pin the three D18 pins once, recording old -> new.
   5. Compile and run the targeted tests (Catalogue*, CatalogueMechanics,
      E1, D18, D19*, D20, WP3, WP4; God.Sim UN0Foundation,
      FloatingPointStability, Rng).
   6. The lead runs the slow set in the background (about 1 h): legacy
      neutrality (C1, C3, F1Neutrality, M5Neutrality, Demog*, M4LifeCycle,
      SmokeParity) plus HeuristicBrain, PolicyRun, S6, S7.
   7. Commit, then append a section to PHASE2_REPORT.md.
   Batch tiers so that the slow run is paid once per tier.

   MECHANICAL ACCEPTANCE, per row:
   - its CatalogueMechanicsTests case passes: recipe outputs made and inputs
     spent; use or relief, wear, tool or fixture effect verified; building
     placed, contributed, laboured and completed;
   - Audits.SourceSink is clean;
   - the coverage test fails on any uncovered row kind;
   - for a new code mechanic, its own fixture tests plus the
     legacy-neutrality set;
   - for a new building (D22.6), it can be placed by ScenarioBuilder in a
     developed scenario: add a scenario option or test that places it
     inside an HQ area and completes it.
   Keep three columns separate (D22.7): mechanical, planner support,
   autonomous demonstration. Autonomous use is Phase 3. A 4-seed catalogue
   audit is never compared with a 20-seed gate.

   TIME BUDGET (owner D24; checklist D24-a to D24-e). Technology buys
   time. A day is 1,200 ticks.
   - Early in Phase 2, before or alongside P2-0, build:
     D24-a, the primitive baseline: maintenance against surplus with no
       manufactured goods, all twelve needs met, no circular dependency;
     D24-b, a god-train time-audit report: relief per tick including
       travel, cost in ticks including inputs and transport, payback,
       and supported population.
   - Each tier's acceptance then also needs a recorded positive return,
     or an explicit non-time benefit (D24-c).
   - Retunes are provisional and recorded.
   - The 85/70/55/40/25% stage shares are a hypothesis to measure,
     never an allocation.

   TIERS, in dependency order. Each code mechanic starts with a short Opus
   design; data rows go to Sonnet.
   P2-0 Ware-id widening. Free ids run out after T5: about 66 objects
        remain and only ids up to 159 exist. This is a ledger layout change
        behind Wares_LayoutNeutral (legacy byte-identical). Do it first.
   P2-1 Dependency corrections (D22.3, D25.14, D25.16): reed from wetland
        (not hay); then the R116 deferred recipe rows (E1b toy, carved
        ornament, stone pick, stone axe 1+1, sleeping mat on reed).
        - Reed: a wetland raw node/collection (or a reed yard with a
          Terrain wetland rule) replaces 1 hay -> 2 reed.
        - Restore water (D25.13: mortar, bread, beer, infusion) once P2-2
          finite containers exist.
   P2-2 Containers and water transport (code).
        - Mechanic: fill a container at a water point, carry it, pour or
          use the water as a recipe input or a drink, with the accounting
          kept. A kept jug is NOT an unlimited well.
        - Rows: water jug 137, wash basin 104, infusion pot 100, herbal
          infusion 101, kitchen tools 023, cooking grate 089, pottery
          BLD-056 with pottery 064, brick 065 (give brick and pottery
          consumers, e.g. building costs), building block 066 (a
          construction input).
   P2-3 Agriculture (D25.12: real growth over days; seed comes from
        fields or seed plots, never from hay) (code: planting, growth, harvest; fields
        hex rule). Skip whatever T5 already did.
        - Seed plot 064, wheat seed 052, farm 033, wheat 040, scythe 032.
        - Grinding stone 109, flour 110, bakery 011, bread 029, bread
          paddle 005.
        - Micro brewery 018 beer 003, brewery 028 strong beer 036.
        - Tavern 022 ration 030, inn 029 snack 035, big inn 027 meal 026.
        - Cattle farm 032 cattle 072, gamekeeper 003, ranger 007.
        - Potted plant 116, unusual plant 120, fish basin 086 and living
          fish 087 (live stock), water feature 112, bathing pool 129.
   P2-4 Equipment and tools (code).
        - The tool bonus on RecipeWork: today Resolver.Duration applies a
          tool only to a row's first effect kind.
        - Rows: wood tongs 071, fire tongs 011, hammer 018, pick 028,
          shovel 034, felling, sharp and broad axe 010/033/006, fishing rod
          013, hunting spear 020.
        - Worn slots (D25.15): one offensive and one defensive slot.
   P2-5 Transport and logistics (code; roads themselves are done by D23).
        - Mechanics: carts and transport; ferry and ship crossing.
        - Rows: warehouse 024, market 036, settlement 062 (rejected, D25.11), ferry yard 015 / ferry 073,
          shipyard 020 / ship 074, port 050.
   P2-6 Mining and metallurgy (code: finite deposits, mine depth levels).
        - Coal 009; ores 015, 022, 057, 059; metals 014, 021, 058, 060,
          061, 062.
        - Mines 040-049, 060, 065, and granite 042.
        - Primitive forge 061, smelting works 021, metal workshop 017,
          ax workshop 026, helm smithy 035.
   P2-7 Ranged combat, training and military (code).
        - Mechanics: ranged strike to replace the reach approximation of
          sling and bow; training as a skill or effect mechanic.
        - Rows: training stone 135; weapons 001, 002, 007, 037, 038, 076,
          077; armour 019, 025, 080, 082.
        - Buildings: sentry 009, barracks 012, barrier 013, tower 023, war
          mill 030, battle arena 031, training camp 037, fortress 034,
          citadel 039 (check against the legacy HQ/Citadel record).
   P2-8 Alarms and information.
        - Rattle alarm 096, fire warning station 128, sun marker 099.
        - Information artefacts beyond stored lots (tally and message
          tokens).
   Phase 2 is done when every one of the 138 + 65 rows is mechanical in
   ROW_STATUS, or staged with an owner-accepted reason.

C. Open findings recorded for Phase 3 (do not optimise the heuristic in
   Phase 2):
   - Settlement measurement (D22.5): audit the S6 observer and the gates
     against the authoritative HQ system and radius. With HQ mode, S6 is
     2/20 at W 120 d (it was 20/20).
   - Low HQ completion (D22.4): 2,188 placed, 105 completed over 20 seeds
     (at the old D20 cost). D23 replaced the cost; re-measure after Slice 3.
     Scarcity should lead to exchange and cooperation, not cheaper building.
   - HQ mode costs about 17% of alive at d120 (384 vs 462).
   - Most rows activated in Phase 2 are not yet made by the heuristic (no
     kilns are built). This is planner and autonomy work for Phase 3.
D. Hand-over (0:45): tick only what is met; DEV_LOG record with "Resume
   here"; register (owner decisions only); LEAD_RULINGS; this prompt's
   "State at hand-over"; memory; commit and push.

WORKING RULES
- R91: one focused implementation agent at a time (Opus for cognition and
  architecture, Sonnet for routine data work, never Fable), directly on
  unity/poc, in sequence. No branches, worktrees or merges. Agents must
  not end a turn while a test they started is still running.
- The lead verifies each agent's commits: check-game-compile.ps1 at 0
  errors plus targeted tests. Full suite only at checkpoints and before
  the final push, output to a file, nothing else running. Load-sensitive:
  LabAll_UnderSixtySecondsOnOneCore, Motor_Scale_NoAllPairs,
  World_Scale_NoAllPairs.
- Sim rules: pure deterministic C# (integers, seeded Rng, ordered
  enumeration, no System.Math or floats in Unified/Brain, ReadOnlyArray
  statics). Keep the 12 controls. No oracle, coordinator, build orders,
  professions, faction inventories, faction AI, scripted production or
  forced warfare. Affiliation is a visible sign, never ownership.
- Legacy neutrality pins stay byte-identical. Unified pins move only per
  recorded batch. Never edit docs/unification/TRAINING_THRESHOLDS.md.
  Never lower a gate threshold. Peace is valid.
- Push unity/poc after verified checkpoints. Never touch main. Never commit
  Library/, Temp/, LocalData/, Builds/, out/, recordings, anything
  Sims-derived, or the untracked root files CommunalStore.cs and
  Employment.cs. git status before each commit. Commit messages end with
  "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>".
- Reports are honest: say what failed or did not run. Heuristic results
  are reference/mechanical evidence, never "learned" or "emergent".
- Owner questions go in LEAD_RULINGS with a default; keep working.
```

## State at hand-over (4 Dec)

Self-contained: read this first; it wins over the 3 Dec section below and over the block's older FACTS and WORK. Authority: owner D28 (WP1-WP6) and its addendum (A1-A7), register D28.1-D28.16, verbatim in `docs/unification/OWNER_DIRECTION_2026-12-04_D28.md` and `..._D28_ADDENDUM.md`. Lead rulings R134-R150. Owner summary: `docs/unification/experiments/D28_SUMMARY.md`. Detail: DEV_LOG "4 Dec 2026", `D28_PERF_BASELINE.md`, `D28_PERF_OPTIMISATION.md` (+ `d28/b3_release_evidence.md`, `d28/b3_estimate_30k.md`), `D28_LONGRUN_AUDIT.md`, `D28_LONGRUN_RUNBOOK.md`, `D28_PHASE3_DESIGN.md`, `D28_PHASE3_RESULTS.md`, `D28_EVOLUTION_AUDIT.md`, `catalogue/ROW_STATUS.md` (all under `docs/unification/` unless noted).

Three items were still running at hand-over. Each is marked **PENDING:** below and is filled by a short follow-up edit: the final full suite, the idle-machine benchmark (A6), and the WP5 long experiments.

### Where things stand

- **Last pushed verified commit:** f396e3c (`unity/poc`; Phase 3 batch 3 results, ROW_STATUS regenerated). Pushed checkpoints of the day: e033f2f, b66a819, 32aa276, 7f7887c, 8942737, 98c5069, add3b8a, a0e48ba, 2963c6b, f396e3c. Commit trail: `git log --oneline b1d98b9..unity/poc` (64 commits, 54 without merges).
- **Suite status:** the last full suite alone is 97e6101 (3 Dec: God.Sim 684/684, God.Runner 937/939, only `H1_H2_H3`). No suite at the start of 4 Dec (R141: b1d98b9 differed by docs only). Each merged batch had compile 0 errors and targeted tests: perf batch 3 84/85 (+ God.Sim StaticAudit/Save/StateHash 28/28), Phase 3 batch 3 462/463; the failure each time is `H1_H2_H3`.
  - **PENDING: final full suite** alone on the hand-over head (commit ___): God.Sim ___/___, God.Runner ___ passed, ___ skipped, ___ failed (expected: only `H1_H2_H3`); output file ___.
- **Pins (unchanged this run; verified in the test sources):** `DotNet/God.Runner.Tests/D18Tests.cs` default 2d `453a14c7106517c2`, OldDefault `188b2c4c66ba0317`, `--hq 0` `06e584cac7e20814`; `DotNet/God.Runner.Tests/D27ScenarioTests.cs` D27 scenario pin (`dev:3,full:1,stock:2`, seed 900001, 2 days) `14975895960816317890`. No pin moved: every new behaviour is opt-in or default off. The six WP1 bench hashes (minimal mode, seed 900001) also stand as exactness checks: p12 `e030785f76c2849c`, p72 `00d3017102bc24ee`, p225 `2202decc9684adee`, p450 `f7d69ec2dc97295d`, p600 `3381efbf7f9373bd`, p1200 `df91015064cd95d5`.
- **Known failing gate:** `HeuristicBrainTests.H1_H2_H3_TwelvePersons_ThreeDays_Survive_Build_Collect_Deposit` ("Expected >= 2, was 1"; R115). Never weaken it. Load-sensitive timing tests as before (`World_Scale_NoAllPairs`, `Motor_Scale_NoAllPairs`, `LabAll_UnderSixtySecondsOnOneCore`).
- **Working method:** the block's rule R91 (one implementation agent at a time, no worktrees) is the written default. On 3 and 4 Dec the lead departed from it deliberately and recorded why (R142: parallel streams in worktrees, merged per verified batch, formal benchmarks only on an idle machine). Do the same only with a recorded ruling.
- **Neural training:** paused; no neural work was done (R150). The Creatures overlay is preserved; off only in heuristic-only research mode (R145).

### New commands and options (one line each)

| command or option | usage |
|---|---|
| `god-train bench` | one population, one mode, one seed per process: `bench --mode minimal\|probe\|observers\|full\|record\|record-bare --scenario developed,stock:2 --days 4 --seed 900001 --json out/x.json`; `--pad-tombs K` adds K dead to measure history cost. Sets: `AgentScripts/d28-bench.ps1 -Set baseline\|variance\|memory\|final`. |
| `god-train research` | long research run: `research --preset C3 --seed 900001 --days 300 --out DIR --checkpoint-every 10 --keep 3 --stats-every 10 --hash-every 10 --live-every 50 [--live-hash-every N] [--stop-extinct 1]`; `--resume CKPT [--days N]` continues; defaults `--release-dead 1 --overlay 0`. |
| `god-train research-batch` | presets x arms x seeds as parallel processes, resumable: `research-batch --out DIR --presets C1,C3 --seeds 900001-900003 --days 300 --workers 3 [--arms normal,hdr] [--matrix FILE] [--dry-run 1] [--list-presets]`. |
| `god-train research-replay` | detailed recording from a day-boundary checkpoint, day-end hashes compared: `research-replay --from CKPT --days 2 --out rec.json [--every 20] [--compact 1] [--max-mb 400]`. |
| `god-train research-summary` | cohort, generation, lineage, personality, production, territory, stability and learning tables: `research-summary --run DIR [--cohort-days 50] [--out DIR]`. |
| `god-train longrun-probe` | id rates, state sizes, mind-map sizes, save sizes: `longrun-probe --scenario developed3,stock:2 --days 30`; `--checkpoint FILE` probes a checkpoint; `--pad-minds N` tests the save limit. |
| `god-train chain-bound` | the physical food-chain upper bound from the catalogue: `chain-bound --forage-measured 2.241 --forage-finite 0.963 [--parts 1] [--seeds 900001-900003] [--horizon 30] [--work 600] [--scenario ...]`. |
| `--memo-check 1` | any heuristic run: recompute every memo hit, index answer, roster, mind hash and lookup by the original code; throws on a difference (R143). |
| `--release-dead N` | release a dead person's working state N >= 1 days after death (0 = off). Off in ordinary runs, tests and pins; 1 in research (R144). |
| `--overlay 0\|1` | 0 drops the UN6 overlay stores; heuristic policy only (refused otherwise). 1 in ordinary runs; 0 in research (R145). |
| `--p3 MASK` | Phase 3 switch mask (hex). Bits 0-3 R132/R133 (CropRoute, SeedFetch, NestedMakes, BetterTools; default `0xf`); 4 CropDemand, 5 GrowFrame, 6 CropChains, 7 FoodAhead, 8 WaterCarry, 9 StoreVisible, 10 ToolSelect, 11 RipeCleared, 12 PlotOccupied, 13 TendWorth, 14 FieldReach, 15 ChainOdds, 16 FieldBinTake, 17 ToldStations, 18 PartialTake, 19 ToolLife, 20 LevelPlans, 21 DepositTold, 22 DepositFood. **P3Kept `0x3bfccf`** = bits 0-3, 6, 7, 10-17, 19-21 (the six retired bits 4, 5, 8, 9, 18, 22 off). Everything above `0xf` is default off. |
| `--food-mode forage\|produce` | `forage` is arm F: food from foraging only (R137). |
| `--phase3-obs 1` | the Phase 3 observer (food-work ticks, nutrition produced/eaten/spoiled, water, tools, crops, building use). |
| `farms:N` (scenario) | N more farms per developed faction, e.g. `--scenario developed3,stock:2,farms:4`; absent = unchanged (R140). Label results `farms:4`. |
| `founders:N` (scenario) | N founders per developed settlement instead of 15 (buildings not scaled), e.g. `developed,stock:2,founders:40` for 1,200. |

### Worktrees and branches left behind

| worktree | branch | state |
|---|---|---|
| `wt-lrs-d28-perf` | `d28-perf` (2963c6b) | merged into `unity/poc` |
| `wt-lrs-d28-phase3` | `d28-phase3` (f396e3c) | merged (same commit as `unity/poc`) |
| `wt-lrs-d28-longrun` | `d28-longrun` (566f91c at hand-over) | **not fully merged**: it holds the WP5 additions (research runner with the Phase 3 and time-budget observers, `research-compare`, resource statistics) and `D28_LONG_EXPERIMENTS.md`. The lead merges it with the WP5 report (PENDING). |
| `wt-lrs-d28-docs` | `d28-docs` | this hand-over (docs only), with `unity/poc` merged in |

Remove the worktrees once their branches are merged (`git worktree remove`); keep the branches.

### Acceptance and handover (owner D28.8)

**1. Before/after performance** (minimal mode, seed 900001, steady s/day). WP1 is the baseline (lightly loaded machine); batch 1 and batch 2 were measured back to back on a shared machine (indicative); the batch 3 column is the loaded final pass `d28/b3_final_summary.csv` (a five-worker long-run batch was running), so it is slower than batch 2 at 450 and above and is not an idle figure. Sources: `D28_PERF_BASELINE.md` section 3, `D28_PERF_OPTIMISATION.md`.

| size | WP1 baseline | batch 1 (cd1653c) | batch 2 (31e3305) | batch 3 final binary, loaded: ordinary / research config | idle, final |
|---|---|---|---|---|---|
| 12 | 0.425 | 0.353 | - | 0.387 / - | PENDING |
| 72 | 2.143 | 1.267 | 1.105 | 1.569 / 1.519 | PENDING |
| 225 | 7.295 | 3.786 | - | 4.678 / - | PENDING |
| 450 | 15.28 | 7.623 | 6.837 | 10.061 / 8.732 | PENDING |
| 600 | 19.12 | 9.785 | - | 12.207 / 8.656 | PENDING |
| 1,200 | 36.35 | 21.765 | 13.009 | 24.033 / 21.481 | PENDING |

- **PENDING: idle-machine benchmark (A6):** fill the last column from `AgentScripts/d28-bench.ps1 -Set final` (summary.csv; commit ___).
- Other measured gains: state hash at 1,200 people 2,765 -> 201 ms; allocation at 1,200 people 365.6 -> 114.1 MB/day (batch 2); `SocialSim.Contacts` 4.1% -> 1.4% and the percept struct copy 6.6% -> 0 of the p1200 profile (batch 3); overlay off -3.3% at 450 (7.32 -> 7.08 s/day, loaded).

**2. Memory scaling over population and duration**

| measure | before (WP1) | after | source |
|---|---|---|---|
| live heap per ever-lived person (fixed-size runs) | 0.49 MB (+ about 10 MB fixed) | 0.082 MB (batch 2, p1200 98 MB against 604 MB) | PERF_BASELINE 6, PERF_OPTIMISATION batch 2 |
| 72-person wilderness, day 120 (343 alive, 619 ever) | 309.3 MB, +2.3 MB/day at a flat living count | 54.1 MB, +0.34 MB/day | PERF_OPTIMISATION batch 2 |
| 450-person developed, day 30 (955 alive) | 493.5 MB | 80.8 MB | same |
| developed3 research run, day 300 (442 alive, 2,557 ever) | 190.0 MB heap, 31.54 MB gz checkpoint, state hash 308 ms (dead retained, overlay on) | 54.7 MB, 7.03 MB gz, 76 ms (released, overlay off) | `d28/b3_release_evidence.md` |
| per released dead person (tombstone) | - | 1.73 KB heap, 3,398 save characters, 8.0 us of state hash, no tick cost (300,000 tombstones +1.5% s/day) | PERF_OPTIMISATION batch 3 |
| save limit | the JSON string save threw at about 3,400 minds | streaming checkpoint (1.25 G characters written and read back, hash equal) | LONGRUN_AUDIT 7 (T3) |

Ground lots still grow slowly in developed3 (645 at day 20, 1,307 at day 100; +6/day over days 80-100); bins, buildings and sites level off (LONGRUN_AUDIT 9, T5).

**3. Determinism and save/load equivalence**
- Instrumentation is hash-neutral: minimal, probe, observers and full give the same final hash at all six sizes; 40 of 40 saves reloaded with an equal hash (PERF_BASELINE 2).
- Every optimisation is exact: the six bench hashes are unchanged after batches 1, 2 and 3 and after the last merge; `--memo-check 1` runs are hash-equal to unchecked runs (`D28MemoTests`, with every Phase 3 switch on).
- Resume: a 100-day developed3 run interrupted at tick 60,000 and resumed in a fresh process equals the uninterrupted run at all 100 day-end hashes and in every deterministic file (LONGRUN_AUDIT 8); a run inside a batch equals the run alone; replay day-end hashes equal the run's (LONGRUN_AUDIT 9).
- Release of the dead (A1): 15 lockstep test cases (equal event streams every tick, equal live hashes every day end, save/load round trip, negative control); 300 days x 3 presets with the live hash equal on 300/300 day ends and five output files byte-identical; resumes from a day-boundary and a mid-grace checkpoint equal the continuous run (PERF_OPTIMISATION batch 3 A1).

**4. Longest completed simulation:** 300 days (the A1/A2 evidence runs: developed3, wilderness and C3, seed 900001, each in two configurations; `d28/b3_release_evidence.md`). **PENDING: WP5 long experiments:** longest completed run ___ days (preset ___, build ___), 3,000-day attempt result ___.

**5. Long-term population, economy and lineage results.** **PENDING: WP5 long experiments:** headline table from `docs/unification/experiments/D28_LONG_EXPERIMENTS.md` (branch `d28-longrun`; frozen builds labelled per R147, never pooled silently). Interim, from the A1 evidence (one seed, build 73b1dd4, 300 days): developed3 442 alive / 2,557 ever lived / 2,332 births / 2,115 deaths; wilderness 283 / 1,710 / 1,260 / 1,427; C3 79 / 616 / 391 / 537. All arms are the hand-written heuristic; personality is assigned or genetic+draw, never "evolved".

**6. Autonomous catalogue coverage** (ROW_STATUS regenerated from the default arm B, `developed3,stock:2`, 10 seeds x 30 days): objects autonomous on some seed 39 (D27 C5 run: 29), buildings 15 (13); P' gives 37 and 13. Definitions unchanged at 130 objects and 46 buildings (no catalogue rows added). By the new building-use observer, 36 building types are used in B and in P' (plain, infinite forage); never used in any final run (7 of 46): Well BLD-010, Charcoal Kiln BLD-014, Lime Kiln BLD-016, Micro Brewery BLD-018, Helm Smithy BLD-035, Stone workshop BLD-057, Road BLD-063 (`D28_PHASE3_RESULTS.md` section 6). The 3 Dec blocked rows are unchanged.

**7. Remaining physical mechanics and heuristic blockers**
- Physical (owner): food-chain numbers (R139: at 1 portion no chain beats infinite forage); made food never spoils (R134); land turnover in long runs (R148); building level not in the percept (R135); store shows 3 wares (R138, owner "Not yet"); the 3 Dec blocked rows (sea and vehicles, fish capture, draught, alarm and information, arrows).
- Gate (ruling needed): the legality mask tests a TAKE against the whole lot, so a partial take of a merged lot heavier than a carry is masked; harvests stay in field bins.
- Heuristic (`D28_PHASE3_RESULTS.md` section 9): the P' bundle loses survival in finite forage (bisect, ChainOdds first); the bread chain never completes in P'; mine collection needs operating food in the mine's store (DepositFood retired; its no-overfeeding fix not re-measured); iron tools are wanted by people who do not know the deposit; scythe, shovel and iron paddle need iron bars; only strong beer pays among level recipes and nobody upgrades a brewery for it; no tool wears out within 30 days; the trait-scale mismatch (R146).
- Performance: planner residue (`AddMake`, `GoodValueCore`, `InputCostCore`, about 18% at p1200), perception, path reuse; `Path.RemoveAt(0)` and tombstone slimming need a save-format change.

**8. Estimated runtime for a 30,000-day simulation** (research configuration `--release-dead 1 --overlay 0`, fixed living population L, lifespan about 60 days, one core)

| living L | WP1 baseline (minimal, dead retained) | loaded final pass, **provisional** (`d28/b3_estimate_30k.md`) | idle projection in PERF_OPTIMISATION (not measured) | idle-machine measurement |
|---|---|---|---|---|
| 72 | 17.9 h (memory-bound: infeasible) | 13 h; heap 0.1 GB, checkpoint 7 MB gz at day 30,000 | - | PENDING |
| 450 | 127 h (infeasible) | 73 h; 0.4 GB, 40 MB gz | about 50 h | PENDING |
| 600 | 159 h (infeasible) | 72 h; 0.6 GB, 52 MB gz (inverted against 450 by load) | - | PENDING |
| 1,200 | 303 h (infeasible) | 179 h; 1.1 GB, 105 MB gz; full state hash about 5 s | about 95 h | PENDING |

- **PENDING: idle-machine benchmark (A6):** wall time and day-30,000 heap, hash and checkpoint at 72, 450, 600 and 1,200 living from `estimate_30k.md` of the idle `-Set final` run.
- History now adds under 1% of wall time at any L; wall time is the living s/day x 30,000 (plus about 25 minutes of checkpoints at 1,200 with one every 100 days). Real runs do not hold L fixed; read the WP5 results for growth.

**9. Event-driven processing and exact batching (A7):** not recommended as the next architectural step. Per-tick work outside decisions is about 3.4% of a day at 450 (needs 0.9%, body 0.8%); crops and resources are already event-like; with release on there is no dead-person work left. The gain is bounded at about 3-4% for weeks of work and high pin risk. The scaling cost is inside decisions: planner, perception (about 12-17% at p1200) and path search (about 6%), which can be cut exactly with memos, indexes and stamps under `--memo-check` (`D28_PERF_OPTIMISATION.md` items 4-5).

**10. WP6 readiness checklist for neural work** (`D28_EVOLUTION_AUDIT.md` section 7, updated with D28 results)

| gate | status at 4 Dec | evidence |
|---|---|---|
| Heuristic reference accepted (D21.3, D14.4) | not met | `H1_H2_H3` failing; the productive economy does not out-feed foraging; 7 building types never used |
| Obs v2 / Act v2 covering the gap list | not met | design head 32 options (R126; the audit says 33); 64 of 122 recipes visible in Obs; no recipe or site referent |
| Trait scale consistent | not met | R146, owner question |
| 1,000-day runs complete | **PENDING: WP5 long experiments** | 300 days completed so far |
| Resumable checkpoints and deterministic continuation | met | research runner, resume and batch equality (item 3) |
| Throughput: 1,000 days in hours | met provisionally | loaded research s/day 1.5-21.5 at 72-1,200 living, i.e. about 0.4-6 h per 1,000 days; idle figures PENDING |
| Dead-state retention bounded | met in research mode | release of the dead (R144); ordinary runs still retain |
| Compact lineage records once per person | met | lineage B (birth: parents, genome, generation, traits) and D (death: cause, phenotype, personality, archetype, behaviour, knowledge) records |
| Heritable per-person policy parameters | not met | audit section 5; E1 proposed |
| Genetics deterministic, seeded, hashed | met | audit |
| Honest brain labelling | met | audit; all D28 reports |
| Knowledge capacity | at risk | 128 recipe bits for 122 recipes |

### Owner questions to raise (defaults in force until answered)

1. **Food-chain physics (R139).** Apply candidate set A (made bread and meat nutrition x1.5), B (A + crop and bakery tool savings doubled), C (bread 800, tended wheat 6 a plot, recipe labour halved) or D (C + carry x2 + tools doubled), or keep set 0? Each set probably moves the D18/D27 pins. *Default: set 0, nothing applied; the 6-portion runner default stays (R149).* Side questions: (a) should portions compound (bread -> ration turns 1 portion into 6; snack and meal already lose nutrition at 6 portions)? *Default: unchanged.* (b) developed3 has 8 field plots for about 225 founders, enough bread for about 40-57 people at 6 portions: intended? *Default: unchanged; `farms:N` exists as a labelled scenario option (R140).*
2. **Take legality.** May the motor's legality mask test a carry-sized TAKE instead of the whole lot? Not physics, but it changes a gate every brain sees, and it blocks wheat leaving field bins. *Default: unchanged; the brain-side PartialTake switch stays retired.*
3. **Release of the dead everywhere.** Turn `--release-dead` on for ordinary runs, tests and pins, in one recorded re-pin batch? *Default: research mode only (R144).*
4. **Trait scale.** Map the -100..100 traits to 0..1000 for the heuristic personality, need multipliers and neural temperature? Moves every pin and changes who people are. *Default: not fixed (R146); no claim of inherited personality.*
5. **Heritable personality and the first evolution experiment.** Run E1 "heritable heuristic temperament" (personality from the genotype, no keyed draw, a null-control arm, 10 seeds x 1,000 days) once 1,000-day runs work and question 4 is answered? Keep Darwinian inheritance (nothing learned written back; Lamarckian only as a labelled arm) as the default? *Default: E1 not run; Darwinian.* The audit's other questions (body phenotypes unused, neural parameter shape, mutation rate 40 per 10k, a cost of thinking) are in `D28_EVOLUTION_AUDIT.md` section 9 with defaults.
6. **Land turnover** in long runs: expiry of ordinary sites, decay of buildings, decay of durable ground goods? *Default: none; nothing proposed (R148).*
7. **Overlay outside research mode.** Turn the inert overlay off for all heuristic-only runs? *Default: on outside research mode; always on for mixed and trained brains (R145).*
8. **Made food never spoils** (bread, meat, cooked fish, beer, wheat, flour keep for ever; forage spoils in 1-10 days). Intended? *Default: unchanged (R134).*
9. **Building levels not in the percept.** *Default: unchanged; the LevelPlans switch learns a level from the station's answer (R135).*
10. **Never-used building types** (seven in the final runs: Well, Charcoal Kiln, Lime Kiln, Micro Brewery, Helm Smithy, Stone workshop, Road): accept as mechanical-only for now, or prioritise their use? *Default: no change; they stay mechanical rows awaiting Phase 3.*
11. **Carried over from 3 Dec:**
    - (a) retirements of the sun marker, gamekeeper's hut and ranger's hut. *Default: not retired.*
    - (b) `stock:N` endowments in developed scenarios. *Default: kept; smelting is still from endowed ore.*
    - (c) lifescale (founders die by about day 64). *Default: unchanged.*
    - (d) finite-forage collapse of developed worlds (C3: about 90-100 alive of 225 founders after 30 days). *Default: flags unchanged.*
    - (e) provisional values (cattle, cover, vantage, practice, Energy, workbook-TBD costs, water container and farm numbers). *Default: in force.*
    - (f) store visibility: owner answered "Not yet" on 3 Dec; `Percept.StoreShows = 3` stays (R138). Not reopened.
    - The 3 Dec question 5 (more planning for the heuristic) was answered by D28 WP4.

### Recommended next steps (keep the D21 phase order; finish existing work before new scope; neural training stays paused)

1. **Close 4 Dec:** fill the three PENDING items (final suite, idle benchmark, WP5 report), merge `d28-longrun` and `d28-docs`, push. If the final suite has a failure other than `H1_H2_H3`, fix it first.
2. **Owner answers** on questions 1 and 2 (food physics; take legality). Both decide whether the Phase 3 food chain can run; do not tune the heuristic around them.
3. **Phase 3, finish the food chain** (`D28_PHASE3_RESULTS.md` section 10): (a) with a take-legality ruling, re-run FieldBinTake and re-measure bread on `farms:4`; (b) bisect the P' finite-forage survival loss, ChainOdds first (10 seeds x 30 days, finite forage), keep only switches that hold survival, re-test the default bar; (c) re-measure DepositFood with the no-overfeeding fix on the 5 iron-mine seeds and 10 general seeds. Any switch turned on by default moves the pins: one recorded re-pin batch.
4. **Exact performance on the decision path** (with the Phase 3 stream, under `--memo-check 1`): planner residue, perception encoding, path reuse. Not event-driven processing or batching (A7).
5. **Long runs:** standard research runs use release + overlay off on a frozen build (R147); continue 1,000-day runs and the 3,000-day attempt from their checkpoints if WP5 did not finish them; add a run per new default after step 3.
6. **Phase 2 close-out** only on the owner's answers (retirements, blocked rows); then Phase 3 continues (levels, tools, smelting from mined ore, natural founding benchmark).
7. **Evolution groundwork** only after questions 4-5 are answered and 1,000-day runs work: experiment E1 on the heuristic, reported as evolution of the parameters of a hand-written policy, nothing more. Phase 4 neural work waits for the readiness gates above.

## State at hand-over (3 Dec, evening)

Background only since 4 Dec: the section above wins where they differ. Self-contained: read this before the block's older FACTS and WORK. Detail: DEV_LOG "3 Dec 2026", PHASE2_REPORT.md (sections P2-0 to D27 batch C), LEAD_RULINGS R118-R131, docs/unification/experiments/D27_BEHAVIOUR.md and D19_SCENARIO.md ("D27 developed world").

**Where things stand**
- **Last pushed verified commit:** 97e6101 (R133; see the late addition below). Earlier in the evening: 3bb65c6 (code head 96d5ed9). Final full suite alone on 96d5ed9 (out/suite_final.txt): God.Sim 684/684, God.Runner 934 passed, 1 skipped, 1 failed (H1_H2_H3, "Expected >= 2, was 1", unchanged). Earlier full suites on 3 Dec, each clean apart from H1_H2_H3: 33bcbeb, 543a89a, c87163c. 4005546 (P2-2) failed E1b as well, fixed in 459421d. Machine-timing tests passed in the final run. Still start the next run with a full suite alone (out/suite_start.txt).
- **D18 pins now in DotNet/God.Runner.Tests/D18Tests.cs:**
  - default 2d: 453a14c7106517c2;
  - OldDefault: 188b2c4c66ba0317;
  - `--hq 0`: 06e584cac7e20814;
  - D27 scenario pin (`dev:3,full:1,stock:2`, seed 900001, 2 days): 14975895960816317890 (after R133).
  History of the default pin on 3 Dec: 03e10ab1 -> eb7880a9 (D26) -> ba83b923 (P2-1) -> cb0c75c4 -> 2d33677a (P2-4 A, B) -> be0470e9 (P2-2) -> 50cdd5ee (P2-3) -> 9d103871 (batch A) -> 505a73a2 (batch B) -> 453a14c7 (batch C). Re-pin once per batch, recording old -> new.
- **Known failing gate:** `HeuristicBrainTests.H1_H2_H3` ("Expected >= 2, was 1"; R115, radius 6). Never weaken it.
- **Machine-timing tests (load-sensitive):** `World_Scale_NoAllPairs` (about 0.31 ms/tick against a 0.5 threshold when alone) and `Motor_Scale_NoAllPairs` (failed once under load, passed alone). Do not run them with other work going.
- **Catalogue coverage:** 130 objects and 46 buildings defined, from 138 goods and 65 building rows in the workbook, counting the approved level aliases (e.g. citadel as fortress level 2, ax workshop and war mill as metal workshop levels, brewery and tavern levels, unusual plant as an alias of the potted plant). 663 interaction rows. Authoritative per-row status: docs/unification/catalogue/ROW_STATUS.md (regenerate with `god-train row-status`).
- **Exact remaining rows and blockers:**
  - ferry, ship, ferry yard, shipyard and port: there are no sea nodes or vehicles;
  - fish basin and display fish: the capture route is TBD;
  - market: blocked as superficial (R130): a hand-over needs no venue, exchange is Phase 3;
  - train ox: no draught mechanic;
  - fire warning station: no alarm mechanic (vantage belongs to a building level, not a fixture);
  - tally token, message token and rattle alarm: the information mechanic is not built;
  - ranged combat: there is no arrow row (bow and sling arm a melee reach);
  - sun marker, gamekeeper's hut and ranger's hut: proposed for retirement, awaiting the owner.
- **Key gap (Phase 3):** the heuristic does not plan Plant, Tend or Harvest, level upgrades or MinLevel recipes, nor use cover, training or breeding (R128 (5)). Many new mechanics are mechanical (tested by scripted fixtures) but not autonomous: nobody smelts in the 30-day recordings, no crop is planted (crop rot 0), and 14-17 building types are never used in the developed runs.

**Late addition, 3 Dec, 22:00-23:30 (after the hand-over above; supersedes it where they differ)**
- **R132** (0d6dbda, pushed; full suite clean apart from H1_H2_H3: God.Sim 684/684, God.Runner 936/938). Narrow heuristic fixes under D27.5, each with an on/off switch on `HeuristicPolicy`:
  - a nested make keeps a smelting chain feasible once its ore is in the bin;
  - better tools earn use credit and value, only for a tool whose station the person remembers;
  - a crop route plants a carried seed at a remembered farm when Hunger is standing, and harvests its own ripe crop.

  Fixtures are in `D27PlanningTests`. The wilderness D18 pins are unchanged.
- **R133** (merged at 97e6101, pushed; full suite alone clean apart from H1_H2_H3: God.Sim 684/684, God.Runner 937/939). The crop route now fetches seed first: an ordinary take from a usable store, or wild seed at a seed plot.
  - In the developed run (`developed3,stock:2`, seed 900001, 10 days), Plant/Harvest went from 0/0 to 69/61 submitted, with 15 wheat harvested; kinds of made goods rose from 14 to 18.
  - The D27 scenario pin is now 14975895960816317890: 10595590888189749343 -> 11005710631659727258 (R132) -> 14975895960816317890 (R133).
- **Still 0: smelting. Cause diagnosed, mechanics decision needed.**
  - A store shows only its first 3 wares (`Percept.StoreShows = 3`), and a take reaches only those. So the 30 endowed iron ore in a hall are invisible, nobody remembers an iron mine, and `InputsKnown` is false for smelting and every iron tool.
  - The same limit hides hall seed.
  - The kiln and charcoal side works when a chain asks for it.
  - **Owner question 7:** may a store show or allow taking more than 3 wares (percept change, or take by ware)? It is a mechanics and percept change, so it also affects the Phase 4 Obs schema.
- The D27 experiments and the four recordings predate R132/R133 and catalogue batches A-C.
- Analysis exports for outside review (not in the repo):
  - C:/Users/joesa/Documents/Cursor/RhytmDrama/D27_exports/D27_Analysis.zip
  - C:/Users/joesa/Documents/Cursor/RhytmDrama/D27_exports/D27_Recordings.zip
- The viewer lists the D27 recordings first (83ef1b7).

**Done 3 Dec, for orientation:** D26.1-D26.4 (city sites expire, `--endow-missing 2`, site perception behind `--site-needs`), D26.5 fixtures and `hq-geometry --d23`, R122 clay on water points, R123 primitive relief, P2-0 widening to 1024 (era blocks: prehistoric 72-255, historical 256-511; next free ids from `God.Catalogue next-ware`), P2-1, P2-4 with metals, P2-2 physical water and pottery, P2-3 crops over days, D27 batches A-C, R126 `PatchPlace`, the E1b fixture, the developed-world scenario (`full:1`, `stock:N`, presets `developed`, `developed3`, `developed2`), the behaviour slice and four recordings.

**D24 findings (R123, 20 seeds, 10 days):** discretionary time is about 15.5% with D26 on (range 10.5-21.8), inside the 10-20% band. Social (509 -> 116), Comfort (498 -> 255) and Warmth (133 -> 78) pressure fell; Fun (638), Room (580) and Hygiene (706) stay high in the hall-centred start. Calibration was arithmetic only; the 85/70/55/40/25% stage shares remain hypotheses.

**Experiment headlines (D27_BEHAVIOUR.md; hand-written heuristic, 3 seeds x 30 days, extensions on 1-2 seeds; exploratory, nothing learned)**
- Assigned personality decides who lives: strikes 0.01 against 4.0 per founder, wound deaths 0 against 29 per 100 founders, founder survival 0.97 against 0.74. Doves outlive hawks in 15 of 15 seed-cells (0.91-0.92 against 0.36-0.53 outside scarcity). This is the most robust result.
- Productive and cooperative founders beat subsistence founders on survival at 30 days (16 of 18 seed-cells) but not on children (7 of 18). At 60 days they starve about twice as often and no longer survive better; at 120 days (one seed each) subsistence lineages are larger (18.3 against 12.0 descendants, Y2).
- Finite forage (the D18 "R" flags) collapses dev:3: founder survival 0.31, starvation 71 per 100 founders.
- Development multiplies births 1.9-2.5 times at equal headcount, not survival.
- The developed economy is thin: exchange 0.0% of time, about a quarter of building-days idle, grain 0.
- Caveats: three seeds and no significance test; observed-strategy classes are confounded by survivorship and arbitrary thresholds; founders live about 60 days (all dead by day 64 in Y2), so survival beyond that mixes causes; scarcity flags were calibrated for small tribes. Do not call any of it learned or emergent evolution.
- Recordings (LocalData/demo_2026-12-03/, not committed; seed 900001, 30 days): developed6 (30 HQs, 590 of 784 alive), developed3, scarcity (81 of 283 alive), wilderness. check-trace passes; no ware id >= 256 appears; viewer not checked in a browser.

**Phase 4 neural-encoding gaps collected from R125-R131 (and R119, R120)**
- The Act design head has 32 options; `PatchPlace` keeps the heuristic correct, a learned policy cannot name designs past option 31 (R126).
- Recipe selection by id for shared input sets (2 clay + 1 charcoal: brick, infusion pot, wash basin; 2 stone: building block, grinding stone, memorial stone; the iron-tool set: scythe, shovel and others).
- The Armed slot is not in the percept (R125).
- Vessel fill, carried water, container level, plot occupancy, crop ripeness and tends, practice, cover and an occupied level's vantage are not in the percept (R127, R128, R131).
- Site-need observation: Obs v1 has no per-site required or outstanding wares or labour left, neural place memory cannot hold them, and there is no Site referent (R119).
- Act v2/Obs v2 (R120): the network cannot name a recipe or a ware referent, and its class inputs saturate.

**Owner questions to raise (lead defaults in force until answered)**
1. The proposed retirements: sun marker, gamekeeper's hut, ranger's hut.
2. Should developed scenarios keep `stock:N` endowments (they substitute physically for missing raws, and the D26.2 rule says not to keep raising endowments to compensate for weak heuristics)?
3. Lifescale: founders die by about day 64 at the default, so survival comparisons beyond about 60 days mix old age with violence and hunger. Keep, or change for experiments?
4. Finite-forage collapse of the developed world (survival 0.31): is that the intended pressure, or are the scarcity flags to be recalibrated for 225-450 people?
5. Should the heuristic be given more planning next (level upgrades, MinLevel recipes, cover, training, breeding)? Crops were started under D27.5 (R132/R133). This is Phase 3 work and lifts the biggest autonomy gap.
7. Store visibility: allow a store to show or yield more than 3 wares (see the late addition above)? It blocks the iron chain and hall seed. **Owner, 3 Dec 23:20: "Not yet".** Keep `Percept.StoreShows = 3`; do not change it without a new owner decision.
6. Provisional values to confirm: cattle, cover, vantage, practice and Energy values, workbook-TBD costs (tavern L3, citadel), the water-container and farm numbers.

**Recommended next steps (keep the D21 phase order; neural training stays paused)**
1. Full suite alone on the current head. (The 3 Dec final suite is recorded above. The viewer was checked in a browser on a_developed6: it plays to day 30 with no console errors. The other three recordings passed check-trace.js only.)
2. Phase 2 close-out: get the owner's answer on the three retirements; decide for each blocked row whether a generic mechanic is wanted (sea nodes and vehicles; capture route for fish; draught; alarm and information tokens; arrow row). Build only mechanics with a physical function (D27.3: no superficial rows). Regenerate ROW_STATUS.
3. Phase 3 (needs the owner's go on question 5): minimal heuristic planning for Plant, Tend and Harvest, level upgrades and MinLevel recipes, then cover, training and breeding, one chain at a time, measured on the developed scenario. Do not rewrite the brain; narrow fixes only where a functional interaction is inaccessible.
4. Re-run the D27 paired experiments after each planning step, on the same seeds, reporting honestly; add 120-day runs for the most informative configurations. Keep the D24 time-budget report (time budget per need, discretionary share) alongside.
5. Natural founding remains the Phase 3 benchmark (D26.5): do not spend hours on it before the planning steps above.
6. Phase 4 and 5 only after the heuristic reference is accepted; start by widening the design head and the Obs/Act schema using the gap list above.

## State at hand-over (2 Dec 2026, about 23:30)

- **Owner first.** Answer the four owner questions in LEAD_RULINGS R118 (lead defaults are in force until then):
  1. L2 site expiry, or deferring the city upgrade;
  2. the endowment scope;
  3. may a site show what it still needs;
  4. a shared frontier choice.

  Also answer the D24 question raised by the needs table: five channels have no basic relief without manufactured goods.
- **HEAD:** 76dd75e plus the hand-over docs. Pushed.
- **Verification:**
  - Full suite alone at 754db9e (R117): God.Sim 676/678, God.Runner 694/698.
    - Known gates: H1_H2_H3; machine-timing World_Scale and LabAll.
    - StaticAudit was a real regression, fixed in a25bd6e.
  - Everything after 754db9e was verified by targeted sets only; the final Runner set was not completed (shut down). **Start the next run with a full suite.**
- **Pins:** default 2d 03e10ab1b1dc0a22; `--hq 0` ef04e6d722428bc3; OldDefault 003fa1414182708a. CatalogueHash d318f167.
- **Done 2 Dec:**
  - WP0 checkpoint;
  - WP1a recipe restoration;
  - D23 Slice 2 (costs, no road speed, roll weight, city L2, scenario cities);
  - the road step and endowment;
  - the founding fixture, through to HQ completed;
  - the progress-scaled expiry rule;
  - the per-site trace;
  - the D24 observer, the 10-day baseline, the needs table and the travel-free physical model.
- **Open:**
  - natural founding: 0/120 at 30 d; 2 HQs at 60 d on 10 seeds;
  - `hq-geometry --d23`;
  - the remaining D24 items;
  - P2-0 widening, never started;
  - P2-1 to P2-8;
  - the R116 deferred recipes.

## State at hand-over (1 Dec 2026, about 22:30)

- **Owner review first.** docs/unification/OWNER_REVIEW_2026-12-01.md holds:
  - the direction check, DIR-1 to DIR-4;
  - design questions Q1 to Q15, each with the lead default in force.

  Apply the owner's answers before work A0. Record each answer in the register (owner decisions) or LEAD_RULINGS.
- **HEAD:** 858bfc0 plus the hand-over docs commit. Pushed.
- **Verified and pushed:** T5 (9def81d) passed the targeted and legacy set, 365/365.
- **D23 Slice 1 (afe4b4a, eee2ca6, 858bfc0):**
  - compiles with 0 errors;
  - the agent's targeted tests pass;
  - dev:6 fits on 20/20 seeds.

  It is **not a verified checkpoint**. The full suite was stopped at the end of the run. The God.Sim tests had finished with one failure, and part of the Runner tests had run:
  - `World_Scale_NoAllPairs` and `LabAll_UnderSixtySecondsOnOneCore` failed; both are load-sensitive and other work was running.
  - `HeuristicBrainTests.H1_H2_H3_TwelvePersons_ThreeDays_Survive_Build_Collect_Deposit` failed: builds were 1 against an expected 2 or more. This is probably the radius-6 effect (owner question Q1). It passed at T5.

  **Step A of the next run:** run the full suite alone, with output to out/suite_start.txt. Fix or rule on H1-H3. Confirm legacy neutrality.
- **Pins in D18Tests:**
  - default 2d: 506b6c17a7314ac2 (history: 687351e582757ea0 at T5);
  - `--hq 0`: 79dd4f3ee5d9462d;
  - OldDefault: df82536c7e2c0a2a.
- **Catalogue:**
  - hash 3778cd88;
  - objects 79 defined, 77 mechanical;
  - buildings 26 defined and mechanical;
  - 332 interaction rows.

  See ROW_STATUS.md. Ware ids 138-142 are used, 143-159 are free; widening is P2-0.
- **Open:**
  - D23 Slices 2-4 (work A0);
  - D24-a to D24-e;
  - Phase 2 tiers P2-0 to P2-8;
  - the findings in C;
  - the three D18 tests at a test-only radius 10 (Q1).