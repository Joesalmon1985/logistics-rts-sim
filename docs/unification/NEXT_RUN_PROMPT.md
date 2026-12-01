# Next run prompt (D21 roadmap: finish Phase 2, then start Phase 3)

To start the next run, open a new Claude Code session in `C:\Users\joesa\Documents\Cursor\RhytmDrama\wt-lrs` and paste the block below. It is self-contained. The plan in force is the checklist: its D21 Roadmap section at the top, then the D19/D20 block. The D19 12-hour plan that this prompt replaced is in git history (24fa245).

```
You are the lead of the "God of the Island" headless artificial-life run
(Unity 6000.3.28f1, pure C# sim) in worktree
C:\Users\joesa\Documents\Cursor\RhytmDrama\wt-lrs on branch unity/poc.
Work autonomously and do not ask questions that have a reasonable default;
record the defaults you choose in LEAD_RULINGS.

GOAL AND PHASE ORDER (owner D21, register; it controls everything)
1. Physical world: D20 HQ mechanics. DONE 1 Dec (checklist Phase 1 item).
2. Complete catalogue, mechanically: all 138 goods and 65 buildings, each
   with interactions, recipes, a use path, effects and an automated
   mechanical test. Autonomous use by the heuristic is NOT required here.
   IN PROGRESS: T0-T4 (and T5 if its section exists) done, see
   docs/unification/catalogue/PHASE2_REPORT.md.
3. Heuristic reference intelligence, with demonstrations in order: single
   chains -> 1 settlement of 15 -> 1 developed faction (75) -> several
   factions -> 6 factions (450) -> mixed -> wilderness.
4. Neural imitation learning. 5. Independent learning across generations.
Neural training stays paused until Phase 4.

READ FIRST, and nothing else up front:
1. CLAUDE.md.
2. docs/civdiv/OWNER_DECISION_REGISTER.md D20 and D21 (skim D19 headings).
3. docs/unification/IMPLEMENTATION_CHECKLIST.md: Roadmap (D21) and the
   D19/D20 block.
4. docs/civdiv/LEAD_RULINGS.md R108-R113.
5. docs/unification/catalogue/PHASE2_REPORT.md (procedure per batch, what
   is staged and why, owner questions).
6. docs/unification/experiments/D20_HQ.md (HQ mechanics, W 120 d result).
7. git log --oneline -15.

FACTS (checked 1 Dec; verify, don't re-derive)
- Unified heuristic brain: Brain.Kind 3, Assets/God/Sim/Unified/Brain/
  Heuristic/. Runner: DotNet/God.Train (heuristic, trace, scenario-check,
  hq-geometry, row-status); HeuristicRun.FromArgs is the shared spec.
- D20: the HQ is BLD-001 at a legal vertex (3L, 2L+1S, 1L+2S), Log 8 +
  Stone 4 + 1200 labour, development radius 10 lattice steps, distance
  rule across all factions and sites, vertex reservation in world
  generation, stale HQ sites expire after 4 days. Unification.D20.HqMode
  is 0 in the sim and turned on by the runner (--hq 0 for the old world).
- Catalogue: hand-edit docs/unification/catalogue/catalogue.json; tool
  DotNet/God.Catalogue (format, generate, validate, report,
  manifest-status); generated Assets/God/Sim/Unified/Catalogue/Generated.
  Mechanical test: DotNet/God.Runner.Tests/CatalogueMechanicsTests.cs (one
  case per row, fails on an uncovered row kind); Audits.SourceSink in
  validate. Free ware ids: see PHASE2_REPORT (block up to 159; never
  touch PersonalCount/UnifiedLast; widening is a separate ledger step).
- Pins in DotNet/God.Runner.Tests/D18Tests.cs (default 2d, --hq 0,
  OldDefault) move with every catalogue batch; current values are in the
  latest PHASE2_REPORT section.
- Configurations: W = default (HQ on, encounter paternity, nurse);
  P = --provision 1 --food-portions 6 --lean-reserve 2; --scenario dev:N
  [,prim:M]. Seeds: probes 900001-900008, validation 900001-900020.
- Viewer: tools/replay-viewer/index.html, served by the replay-review
  entry in RhytmDrama/.claude/launch.json (port 8766); load with
  fetch('/LocalData/...json').then(r=>r.json()).then(t=>loadTrace(t,'x')).

WORK, in order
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
   P2-1 Dependency corrections (D22.3).
        - Reed: a wetland raw node/collection (or a reed yard with a
          Terrain wetland rule) replaces 1 hay -> 2 reed.
        - Restore water inputs (charcoal, mortar) once P2-2 exists.
   P2-2 Containers and water transport (code).
        - Mechanic: fill a container at a water point, carry it, pour or
          use the water as a recipe input or a drink, with the accounting
          kept. A kept jug is NOT an unlimited well.
        - Rows: water jug 137, wash basin 104, infusion pot 100, herbal
          infusion 101, kitchen tools 023, cooking grate 089, pottery
          BLD-056 with pottery 064, brick 065 (give brick and pottery
          consumers, e.g. building costs), building block 066 (a
          construction input).
   P2-3 Agriculture (code: planting, growth over days, harvest; fields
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
        - Worn slots beyond one, if needed (helmet vs armour).
   P2-5 Roads, transport and logistics (code).
        - Mechanics: road speed and road placement; carts and transport;
          ferry and ship crossing.
        - Rows: road 063, warehouse 024, market 036, settlement 062 (decide
          its relation to the BLD-001 HQ), ferry yard 015 / ferry 073,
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
   - Low HQ completion (D22.4): 2,188 placed, 105 completed over 20 seeds.
     HQ cost stays (Log 8, Stone 4, 1,200 labour). Scarce wood and stone
     should lead to exchange and cooperation, not cheaper building.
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

## State at hand-over (1 Dec 2026, evening)

(filled in at the end of the 1 Dec run; see below)
