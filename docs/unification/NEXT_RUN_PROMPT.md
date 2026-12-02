# Next run prompt (D25: finish D23 founding, D24, then P2-0 and Phase 2)

To start the next run, open a new Claude Code session in `C:\Users\joesa\Documents\Cursor\RhytmDrama\wt-lrs` and paste the block below. It is self-contained. The plan in force is the checklist: its D21 Roadmap section at the top, then the D19/D20 block. The D19 12-hour plan that this prompt replaced is in git history (24fa245).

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