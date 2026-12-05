# Next run prompt (after 5 Dec: owner D30, the reference policy, the competence tiers and the completed catalogue mechanics; next: make the chains run in groups)

To start the next run, open a new Claude Code session in `C:\Users\joesa\Documents\Cursor\RhytmDrama\wt-lrs` and paste the block below. The plan in force is the checklist: its D21 Roadmap section at the top, then the "3 Dec run plan", "4 Dec run" and "5 Dec run" blocks. **The section "State at hand-over (5 Dec)" below this block is the current truth. Where the "State at hand-over (4 Dec)", the older sections, or the block's FACTS (pins, coverage, open items) and WORK items (A0 to P2-8) disagree with it, the 5 Dec section wins.** The block itself was written before D28 and D30; read it for the working rules only. The D19 12-hour plan that this prompt replaced is in git history (24fa245).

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
0. This file's "State at hand-over (5 Dec)" (below the block; it wins over
   everything older), then docs/unification/OWNER_DIRECTION_2026-12-05_D30.md,
   docs/civdiv/OWNER_DECISION_REGISTER.md D30, LEAD_RULINGS R159-R174,
   and the six D30_*.md result documents it names. The 4 Dec and older
   "State at hand-over" sections are background only.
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
  errors plus targeted tests; every targeted set includes all
  Static* audits and Brain_Budget (R152), and a change claimed
  default-off needs an every-day hash comparison against the build
  before it on at least two presets (R151). Full suite only at checkpoints and before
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

## State at hand-over (5 Dec)

Self-contained: read this first; it wins over the 4 Dec section and everything older. Authority: owner D30 (WP1-WP6), verbatim in `docs/unification/OWNER_DIRECTION_2026-12-05_D30.md`, register D30.1-D30.9. Lead rulings R159-R176. Result documents, all under `docs/unification/experiments/`: `D30_MECHANICS.md` (WP1 mechanics), `D30_CATALOGUE_A.md` and `D30_CATALOGUE_B.md` (WP1 catalogue), `D30_REFERENCE_POLICY.md` (WP2), `D30_COMPETENCE.md` (WP3, WP5 preparation, WP6 audit), `D30_SOCIAL.md` (WP4); the six-column audit is `docs/unification/catalogue/ROW_STATUS.md`. Every number below names the commit or build it was measured on. Everything here is the hand-written heuristic: nothing is learned or evolved; personality values are assigned; "observed strategy" is a count of what a person did; inherited characteristics are reported only where the docs measured them (they did not today). Mechanical fixture evidence (a scripted person, brain off) is never pooled with autonomous evidence (the heuristic person).

### Where things stand

- **Final head of 5 Dec: `unity/poc` 38600727, pushed** (final code head db062dc5, plus the bench merge 15f529b3 and the hand-over docs). Trail: `git log --oneline dc439fc..38600727`. Neural training stays paused; no Unity work was done (D30 scope).
- **Method:** six streams in worktrees plus this documentation branch, merged by the lead one at a time in a fixed order, each stream re-pinning once on its turn (R174, as R142 on 3 and 4 Dec). Landing order at the end of the day: 59776f69 (social checkpoint 2, pushed), d8668a8d (catalogue A job 3: market and memorial stone, pushed), 9ab399c8 (catalogue B, R162, pushed), db062dc5 (reference policy last checkpoint, local).
- **Full suite:** on db062dc5 (lead, DEV_LOG LEAD-VERIFY): God.Sim.Tests 690/690; God.Runner.Tests 1123 passed, 1 failed (`HeuristicBrainTests.H1_H2_H3`, the known gate, not weakened), 1 skipped, of 1125; clean build, 0 errors. Head 38600727 adds the bench merge (13 lines in `DotNet/God.Train/Competence/CatalogueAudit.cs`; built clean, bench targeted set 79/79 runner and 9/9 sim) and docs; it was NOT re-run through the full suite.
- **Summary in plain words:** the physical catalogue is mechanically complete except for rows blocked by owner decisions; one reference policy is the default; the individual tier passes 18 of 45 chains autonomously (45/45 mechanically); **the community and settlement tiers do not pass; legacy out-feeds the reference per food-work tick in settlements; the economy does not yet provide a meaningful advantage over foraging.**
- **Working mode from 6 Dec (owner order, 5 Dec close-out):** a sequence of small, targeted intelligence improvements, one Opus implementation agent at a time, each judged on the competence tiers. The physical catalogue, productivity values and simulation architecture are frozen. No neural or Unity work. The owner questions below stay open at their existing defaults. The owner has answered the earlier question about starting the neural/Unity phase: intelligence improvements first.

**Per work package, on `unity/poc` db062dc5**

| WP | on `unity/poc` | not merged |
|---|---|---|
| WP1 mechanics | carry-sized TAKE mask, runner default (`--take-mask carry`, 9d141d3a); explicit food accounting, runner default (`--food-accounting explicit`: catalogue servings, no portions multiplier, keep days, made food spoils; 0317466f, with the R161 ration batch); water cycle proven physical (`D30WaterCycleTests`, no code change); maintenance audit (faeae49d: the workbook defines no building decay or repair; tool wear is the only maintenance; owner question M1) | none |
| WP1 catalogue A | ranged combat with ammunition (bow, sling, arrow OBJ-139, recipe 1139), founder gear names the catalogue spear (6fa1ee44); tally and message tokens, rattle alarm, watch post, stall exchange, shared play, hunting spear on rabbit (x0.7), alias rows (a56d117b); **market BLD-036 as a venue** (6 stall slots, 500 labour, no store, no price; provisional; strangers of two factions exchange there through the primitives; the brain cannot build it today: Mortar and Blackwood behind the depth-2 material gate) and **memorial stone OBJ-115** naming one dead person the writer knows (the reader keeps the place and the person, familiarity +100, provisional; the reader does not learn kinship, kin beliefs are M4's alone) (d8668a8d, R171) | none |
| WP1 catalogue B | ferry, ship, ferry yard, shipyard, port, passengers (ferry 4, ship 10 places), fish basin and living display fish, cattle draught as a plough (Plant x0.4), shearing keeps the same sheep (by b3b80c04); **R162** (9ab399c8): berths may stand on shore water points and the scenario builder now places berths; developed3 seed 900001 gains a shipyard and 110 of 276 building positions shift, so **every developed-world table measured before 9ab399c8 is not comparable** with later ones | none |
| WP2 reference policy | the reference policy is the default (R160); checkpoint 3 (ac940542): crop cover by own eating, DepositFood at the seed plot, made food first, SpoilSaving; last checkpoint db062dc5 (e63a10bf): a failed make returns when its own crop ripens, the stack's water vessel is kept; no pin moved; legacy identical (R151, C1 and C6, 20 days); accepted with a named cost (R176) | `d28-phase3-wip`: four rejected patches (eb68e615, 4ef0850c, dfdd94a3, f61cfb4b), **not for merge** |
| WP3 competence | `god-train competence` and `AgentScripts/competence.ps1`: individual, community and settlement tiers, each against a forage-only control; station families | none |
| WP4 social | SocialWP4 (`--social 1`, default off): coercion by relatedness, odds, witnesses and memory; retaliation, defence and flight from one deterrence estimate (R166); possession by memory (R165); kin help after a fetch; exchange route, reneging and witness cost; `god-train social`. Blow strength by body is the runner default (R164) | none. Not done: stall-seeking exchange; the store-route witness hook in `Make.cs`; defence of another is never chosen |
| WP5 integrated | ten scenario entries with fixed criteria (`-Tier wp5`), world keys `agri` and `metal`, `--community-obs 1`; smoke baseline at 54440aa4 (before R162) | 12-day results: developed 2/3 on each of worlds one, two and three (PASS); exchange world three 3/3 (plain and trade), world two 1/3; acquisition cooperative 3/3, aggressive 0/3; agri 0/3 (C3 only); consequences 0/9 (no tool wore out); wilderness, metal and construction fail (measured on 9ab399c8, not rerun); investment not evaluable at 12 days; generations not run (`D30_COMPETENCE.md`, "Tier tables and WP5 on db062dc5") |
| WP6 audit | six-column `god-train row-status`; abandonment causes; maintenance line | audit on db062dc5, outstanding rows: defined 5, mechanical 36, reachable 3, planner 103, autonomous 301, integrated 331 (14 alias rows counted apart; catalogue 137 objects, 50 buildings, 128 recipes, 732 rows; `ROW_STATUS.md` regenerated by the bench at 15f529b3) |

Catalogue on db062dc5 (coordinator's count): 137 objects, 50 buildings (2 deferred), 128 recipes (128 of 128 recipe knowledge bits used), 732 interaction rows.

**Intentional test change (not a weakened test):** with R171 the market exists, so `D27CatalogueBTests.Slaughter_Storage_Barracks_Blocked` now asserts that the market exists with storage 0 and no recipes, instead of asserting it is blocked.

### Pins (on `unity/poc` db062dc5)

| pin | value at 4 Dec hand-over | value at db062dc5 | note |
|---|---|---|---|
| D18 default 2d (`PinnedDefault2dValue`) | `453a14c7106517c2` | `1acf42fb04342d6d` | default policy |
| OldDefault (`PinnedOldDefault2dValue`) | `188b2c4c66ba0317` | `407f3b562133d6c4` | the legacy pin (R168): `--policy legacy`, `--food-accounting legacy`, flat blow; moved only by catalogue rows (R161 (1)) |
| `--hq 0` (`PinnedPreHq2dValue`) | `c352e90da4dfe433` | `a7f783398798413f` | a default-policy pin (R168) |
| D27 dev3 (`dev:3,full:1,stock:2`, 2 days) and `D28_MemoCrossCheck` | `11049080434491345349` | `4683653650489651443` | |
| D28 C1 day ends 1-4 | `a2ab29e805ab39b4`, `9956381d589349c5`, `b7de507663d7695d`, `457a3e66c4c7296a` | `6cac749b3c78b3e7`, `40ffae2e1865b0f3`, `fc14d8db66148aec`, `d6d427e675fff12b` | |
| legacy neutrality (M4, M5, F1, Demog*, Neutrality) | | never moved on 5 Dec | |

The day's old -> new history of each pin is in the pin comments (`DotNet/God.Runner.Tests/D18Tests.cs`, `D27ScenarioTests.cs`, `D28Day3HashTests.cs`). Up to 59776f69 the D18 default went `453a14c7106517c2` -> `1e297072d98f6f75` (TAKE mask) -> `e939234d138f3563` (catalogue A batch 1) -> `9a99607603016970` (reference default, R160) -> `0842c397573cd894` (explicit food accounting and R161) -> `da55ee86c5fdf7ef` (catalogue A batches 2-4) -> `e5a3a1cc319d92d7` (catalogue B) -> `57693053d312d215` (reference checkpoint 3) -> `f22dc021b8011923` (blow by body), then to `1acf42fb04342d6d` with the market (d8668a8d) and R162 (9ab399c8); db062dc5 moved no pin.

**Bench exactness references: the p12, p72, p225, p450, p600 and p1200 hashes were NOT re-measured on the final head.** The last measured values (p12/p72/p225 at 6b8d1025; p450/p600/p1200 at set C, 4 Dec) are stale. Re-measure all six before relying on them.

### Verification recorded in the result documents (targeted only)

| stream, build | what ran |
|---|---|
| mechanics, 6b8d1025 (clean build) | compile 0 errors; 182/182 God.Runner (Static, Brain_Budget, D18, D19, D20, D27, D28Day3Hash, D28Bound, D28Batch2, LiveRunEquivalence, HealthCommand, D30*, UN2Motor, UN2Interface, WP4, Neutrality, M4LifeCycle, DemogConception, SaveLoad, Determinism, CompetenceTests, P22Water, P22Catalogue, P23Crop, Catalogue_*); God.Sim 54/54; health PASS (66 s) |
| catalogue B, merge with 2db4d4f8 | God.Sim 176/176; God.Runner 643 passed, 1 failed (`H1_H2_H3`, the known gate); health PASS |
| reference checkpoint 3, ac940542 | R151 C1/C6 20 days `--policy legacy` identical; 128/128 runner and 19/19 sim tests; health PASS |
| social checkpoint 2, 1318413e | R151: `--blow-by-body 0` reproduces a9068d7c on C1 and C6, 20 of 20 day hashes; OldDefault unchanged; no test count given |
| reference last checkpoint, merge 3923381f (= db062dc5's code) | clean `--no-incremental` build 0 errors; R151 C1 and C6, 20 days, `--policy legacy`, identical to 9ab399c8; 225/225 runner and 19/19 sim tests (WP4, D18, D20, D27, D28, D30, Static, Neutrality, Demog, CompetenceTests, CommunityTests, HealthCommand, LiveRunEquivalence); health PASS (83 s); compile check 0 errors |
| lead, final head db062dc5 | God.Sim.Tests 690/690; God.Runner.Tests 1123 passed, 1 failed (`HeuristicBrainTests.H1_H2_H3`, the known gate, not weakened), 1 skipped, of 1125; clean build, 0 errors; `sim-health.ps1` PASS (living 225 -> 293, births 69, deaths 1, 23 crops planted, 14 harvested, 2.6% made food); individual 18/45 autonomous, 45/45 mechanical |

**Open verification debt (R151 for `--food-accounting legacy`).** The legacy-equivalence proof ran C1/C3 for 5 to 6 days, not the 20 days required at a re-pin, and was not re-run. A 20-day proof against the pre-change build is no longer directly runnable on the final head, because later catalogue batches moved OldDefault on purpose (R161). What holds: the legacy neutrality pins (M4, M5, F1, Demog*, Neutrality) never moved on 5 Dec, and the reference stream's R151 on C1 and C6 for 20 days was identical across its own changes. To close it: build f88ffc88 (the parent of the food-accounting commit 0317466f) and 0317466f in separate worktrees; run `god-train research --preset C1|C3 --seed 900001 --days 20 --hash-every 1` on f88ffc88 and the same with `--food-accounting legacy` on 0317466f (no `--policy` option exists at either commit; the default there is the legacy planner); pass = 20/20 day-end hashes identical and every file byte-identical except `run.json` and `memory.csv`. Steps in `D30_MECHANICS.md`, "Open verification debt".

The lead reports every landing above as verified on clean builds. Known failing gate: `HeuristicBrainTests.H1_H2_H3` ("Expected >= 2, was 1"; R115). Machine-sensitive: `World_Scale_NoAllPairs`, `Motor_Scale_NoAllPairs` (R153), `LabAll_UnderSixtySecondsOnOneCore`.

### Competence results (autonomous unless marked; 3 seeds 900001-900003; reference = the default policy, legacy = `--policy legacy`)

**Final head (db062dc5 code, measured on the merge 3923381f; R162 layouts; 3 seeds 900001-900003; brain agent's measurement, `D30_REFERENCE_POLICY.md` "Checkpoint 5 Dec evening"; bench cross-check on the merge eed27d41, `D30_COMPETENCE.md` "Tier tables and WP5 on db062dc5": agrees on 18/45, 1/12 with 3 deaths and 1.862, 0/9 with 5 deaths, 68 harvests and 1.552; station families 5/69 autonomous, 69/69 mechanical).** This table is the current result; the tables after it are earlier builds, before R162, and are not comparable with it.

| policy | individual (autonomous; mechanical 45/45) | community: pass / deaths / made% sum / nutrition per food-work tick | settlement: pass / deaths / made% sum / nutrition per food-work tick / harvests |
|---|---|---|---|
| reference | 18/45 | 1/12 / 3 / 358.9 / 1.862 | 0/9 / 5 / 74.4 / 1.552 / 68 |
| legacy | 12/45 | 0/12 / 2 / 223.4 / 1.733 | 0/9 / 4 / 105.8 / 1.729 / 8 |

- **The community and settlement tiers do not pass.** In settlements legacy out-feeds the reference per food-work tick (1.729 against 1.552) although the reference harvests far more (68 against 8): the extra grain is not turned into food. **The economy does not yet provide a meaningful advantage over foraging** (C3/S3, nutrition per food-work tick against the forage-only control, fail in almost every world).
- On the same R162 layouts, 9ab399c8 (before db062dc5) gave reference individual 17/45, community 1/12 with 5 deaths, made% sum 324.9, 1.904; settlement 5 deaths, 75.1, 1.553, 68 harvests. Legacy is identical on both builds. The community figure per food-work tick fell 1.904 -> 1.862 with db062dc5; accepted as a named cost (R176).
- WP5 integrated demonstrations at 12 days (reference policy): developed 2/3 on each of worlds one, two and three (PASS); exchange world three 3/3 (plain and trade), world two 1/3; acquisition cooperative 3/3, aggressive 0/3; agri 0/3 (C3 only); consequences 0/9 (no tool wore out); wilderness, metal and construction fail (measured on 9ab399c8, not rerun); investment not evaluable at 12 days; generations not run (`D30_COMPETENCE.md`, "Tier tables and WP5 on db062dc5").

**Earlier builds (before R162; not comparable with the table above):**

**Individual tier.** Mechanical: every chain 3/3 on every build (45/45 with weapon-threat; station families 63/63). Autonomous totals:

| build | reference (default) | legacy | source |
|---|---|---|---|
| e1a8e75a (food accounting, reference default) | 15/45 (strict 15/45) | 12/45 (strict 12/45) | `D30_COMPETENCE.md`, WP6 table |
| ac940542 (reference checkpoint 3) | 17/45 | 12/45 | `D30_REFERENCE_POLICY.md` checkpoint 3 |
| e63a10bf (`d28-phase3` only) | 18/45 (agriculture 3/3) | not stated | `d28-phase3` commit message and doc |

Per chain at e1a8e75a (reference, with the first failing link):

| chain | reference | legacy | first failing link (reference) |
|---|---|---|---|
| agriculture | 2/3 | 3/3 | flour 1110 on 900003 (3/3 again on e63a10bf, now in db062dc5) |
| pottery | 1/3 | 0/3 | a pot and a jug made, neither filled; charcoal 1051 |
| water | 3/3 | 0/3 | |
| textiles | 0/3 | 0/3 | wool 1056 |
| cook-fish, cook-meat | 3/3 each | 3/3 each | |
| beer | 0/3 | 0/3 | beer 1003 (strong beer made instead, not drunk) |
| ration | 0/3 | 0/3 | ration 11030, cooked fish 1054 (a ration loses nutrition under R161) |
| mining | 0/3 | 0/3 | collect IronOre |
| metallurgy | 0/3 | 0/3 | charcoal 1051 (the iron bar has "no value") |
| tools | 0/3 | 0/3 | felling axe 1010, use |
| armour | 3/3 | 3/3 | |
| weapon (lone) | no purpose: not made (3/3) | the same | never a PASS (R170) |
| weapon-threat | 0/3 | 0/3 | iron spear 1077 ("input cost exceeds value") |
| construction | 0/3 | 0/3 | upgrade placed / site placed |

Station families (e1a8e75a): reference 5/63 (Farm 3/3, Bakery 1/3, Brewery 1/3), legacy 3/63.

**Community tier** (12 days, 3, 6, 9 and 15 people, 3 seeds, each world against the forage-only control; criteria C1-C6 fixed in code before any result, R170):

| build | reference | legacy |
|---|---|---|
| e1a8e75a | 1/12 PASS (3 people, 900001) | 0/12 |
| ac940542 | 1/12; mean nutrition per food-work tick 1.90; made% sum 325 | 0/12; 1.74; 221 |
| e63a10bf (before R162; later merged as db062dc5) | 1/12; 1.87; 359 | not stated |

C3 (nutrition per food-work tick above the control) fails in almost every world. At e1a8e75a, all 12 worlds summed: main arms eat 675,460 against the controls' 667,690 (+1%) but spend 417,125 food-work ticks against 308,074 (+35%); the chain side's 174,989 ticks are 53.1% wait, 27.7% farm, 8.4% walk; 1,962 chain episodes abandoned against 438 completed (68% of chain-side ticks).

**Settlement tier** (12 days, worlds one (50 people), two (80), three (90), 3 seeds; criteria S1-S5):

| build | reference | legacy |
|---|---|---|
| e1a8e75a | 0/9 (S2, S3, S5 fail everywhere; S1, S4 hold everywhere) | 0/9 (S2, S3, S5 fail everywhere) |
| ac940542 | 0/9; mean nutrition per food-work tick 1.57; made% sum 76; harvests 65 | 0/9; 1.72; 107; harvests 19 |
| e63a10bf (before R162; later merged as db062dc5) | 0/9; 1.58; 78; harvests 67 | 1.72; 107 (as before) |

At e1a8e75a, 9 worlds summed: the same nutrition as the controls (4,511,470 against 4,509,140) for 39% more food-work ticks; chain side 70.5% wait; 12,076 abandoned against 486 completed chain episodes (88% of chain-side ticks); made food 2.9-14.0% of the diet; the food stock falls in all 9 worlds. The reference harvests more than legacy but is behind it on food per food-work tick and made share in this tier.

**WP5 scenario baseline (smoke only, build 54440aa4; before reference checkpoint 3, catalogue B and social checkpoint 2):**

| entry | days | reference | legacy | first failing measure |
|---|---|---|---|---|
| developed | 3 | one 3/3, two 2/3, three 2/3 PASS | 3/3 each | needs 1.40 and 1.51 below the control (two and three, 900003) |
| wilderness | 3 | NOT EVALUABLE 3/3 | NOT EVALUABLE 3/3 | window is day 12; a shelter by day 0.2-0.4, no station or recipe yet |
| agri | 3 | FAIL 0/3 | FAIL 0/3 | C3 1.15-1.59 against 2.36-2.61; no harvest yet (expected at 3 days) |
| metal (seeds 900002, 900007, 900013) | 4 | FAIL 0/3 | FAIL 0/3 | no ore collected, no bar, no metal tool |
| construction | 4 | FAIL 0/3 | FAIL 0/3 | no upgrade and no road completed |
| exchange | 4 | plain 1/3 + 1/3, trade 1/3 + 1/3 | 2/3 + 2/3 each | flows between factions in one direction only, or none |
| investment | 4 | NOT EVALUABLE 3/3 | NOT EVALUABLE 3/3 | needs 40 days |
| acquisition | 4 | social 0: cooperative 2/3, aggressive 0/3; social 1: 0/3, 0/3 | social 0: 0/3, 0/3; social 1: 3/3, 1/3 | no forced take of a person's goods |
| consequences | 4 | FAIL 0/9 | FAIL 0/9 | no tool wore out, so replacement cannot be shown; spoiled 17-54% of made food |
| generations | 4 | NOT EVALUABLE 3/3 | NOT EVALUABLE 3/3 | all founders alive at day 4 |

Social checkpoint 2 (reference policy, 5 seeds, 4-day smoke): acquisition cooperative 5/5 with `--social 1` against 3/5 without; aggressive 0/5 in both arms; exchange 1/5 and 2/5 (two, three worlds) with `--social 1`, 1/5 and 1/5 without.

**Six-column audit.** Current counts on db062dc5 (with the market, the memorial stone and R162), outstanding rows: defined 5, mechanical 36, reachable 3, planner 103, autonomous 301, integrated 331 (14 alias rows counted apart; catalogue 137 objects, 50 buildings, 128 recipes, 732 rows; `ROW_STATUS.md` regenerated by the bench at 15f529b3). The counts below are the earlier audit, kept for comparison only (`ROW_STATUS.md` at 59776f69; generated after the catalogue A and B merge, a205e1a7; the run columns still read the e1a8e75a competence files, no tier was re-run for it). Catalogue 137 objects, 49 buildings, 128 recipes, 721 interaction rows; 14 alias rows counted apart.

| kind | defined | mechanical | reachable | planner | autonomous | integrated |
|---|---|---|---|---|---|---|
| objects | yes 137, no 1 | yes 130, no 7, n/a 1 | yes 135, no 2, n/a 1 | yes 97, partial 22, no 18, n/a 1 | yes 25, partial 18, no 94, n/a 1 | yes 7, partial 45, no 85, n/a 1 |
| buildings | yes 49, no 3 | yes 32, no 17, n/a 3 | yes 47, no 2, n/a 3 | yes 46, no 3, n/a 3 | yes 12, partial 7, no 30, n/a 3 | yes 5, partial 32, no 12, n/a 3 |
| recipes | yes 128 | yes 128 | yes 127, no 1 | yes 90, partial 32, no 6 | yes 7, partial 17, no 104 | yes 1, partial 33, no 94 |
| aliases | yes 12, n/a 2 | no 12, n/a 2 | yes 12, n/a 2 | yes 12, n/a 2 | no 12, n/a 2 | no 12, n/a 2 |

Outstanding entries per column (rows plus the catalogue A/B function lines; the file lists each with its blocker): defined 6, mechanical 36, reachable 9, planner 100, autonomous 301, integrated 332.
- **Defined (6):** sun marker OBJ-099, Gamekeeper's Hut BLD-003, Ranger's Hut BLD-007 (owner decisions); market BLD-036 (deferred R130 at 59776f69; implemented in d8668a8d, R171, so no longer outstanding after the regeneration); OBJ-120 and BLD-062 (retired aliases).
- **Mechanical (36), all "no fixture", none failed:** six wild forage foods (mushrooms, roots, wild eggs, wild vegetables, cactus fruit, seaweed) and waste; 17 buildings (fisher's shelter, clay gatherer's shelter, reed yard, sentry, barracks, barrier, tower, battle arena, fortress, training camp, warehouse, gold, granite, copper and tin mines, road, seed plot); 12 retired level rows (no fixture upgrades a building).
- **Reachable (9):** ship OBJ-074 and recipe 1074, shipyard BLD-020, port BLD-050 (no legal Coast node in worlds one, two, three on seed 900001; R162, merged in 9ab399c8, makes berths legal on shore water points; the regenerated audit will say whether these rows are now reachable), waste OBJ-114 (no producer row), and the four catalogue B function lines that contain them.
- **Planner (100):** every weapon (axes, sword, spear, bow, sling, arrows) and armour piece (helmets, shields: defence is not a value the planner reads); copper, tin, bronze, steel; the records, storage chest, cool storage chest, waste basket, stall, wash basin, bathing pool, medicine box, notice board, toy box, training stone; every catalogue A and B function (ferry, ship, yards, port, passengers, fish basin, living fish, draught, kept sheep, tokens, alarm, watch post, stall exchange, shared play, hunting spear) by its planner need.
- **Autonomous (301) and integrated (332):** everything not made or used by the one person (25 objects, 12 buildings, 7 recipes yes) or in the community and settlement main arms (7 objects, 5 buildings, 1 recipe yes in all 21 worlds).

### Intelligence limitations (exact; `D30_REFERENCE_POLICY.md` "Not done (end of 5 Dec)" and "Grain facts", on db062dc5)

- **Grain facts** (`D30_Diagnostics_SettlementGrain`, reference, e63a10bf): (1) the stations exist: settlement "one" (seed 900001) has a mill BLD-057, a bakery BLD-011 and a brewery BLD-018 (level 2); all four harvesters know every grain recipe and design; the stations are 19-44 nodes away and none of them remembers or was told of any (remembered 0, told 0); the build-it route fails `StationReachableCore`'s materials check. In communities the stations are 3-25 nodes away and mostly remembered. (2) No store is full; wheat is not a raw ware, so the carry-to-store candidate never covers it: harvested wheat is carried or set down on the ground. (3) In communities every loaf comes from the starting stock taken from stores; harvested wheat goes field bin -> hand -> ground; no hand-over, no deposit; no division of labour through the crop yet.
- **Need arbitration** (two more variants tried on 5 Dec evening, neither kept, no commit): "felt urgency" (urgency from the level felt now) gave individual 19/45 but community nut/fwt 1.39 and settlement 1.21: needs relieved too late, rejected; "felt need first" (a barely felt need is capped below a need past its trigger) gave individual 17/45 and community 2/12 but deaths in 4 worlds: total individual fell, rejected. Earlier variants on `d28-phase3-wip`: the need relief gate (eb68e615; individual 16/45) and the felt-need gate (4ef0850c; individual 20/45 but community nut/fwt 1.87 -> 1.63) were not kept. A named cause, not fixed: in community 3 people seed 900002 the baker re-chooses "relieve Thirst" every 20 ticks at thirst 1 while hunger rises, and never starts baking.
- **Put-away rule** (`d28-phase3-wip` eb68e615, not kept): putting goods with no own use away into a store the person fed from; settlement nut/fwt 1.595, carried wheat 27 -> 2 in "one" 900001, but community 0/12 with harvests 0 in 11 of 12 worlds, because the "fed from" evidence rarely forms (people eat made food from the hand). Next: weaker evidence (SeenSlot: made food seen in that store).
- **Station location knowledge** (`d28-phase3-wip` dfdd94a3, not kept): telling where goods are worked, and searching remembered buildings while a carried made good has no known station. One harvester found the mill; no flour was made. Telling plus one-step search: community 1.893, made% 324, harvests 91 -> 77; two-step search alone: community 1.837. Not green.
- **The mill trace** (settlement one 900001, person 19, t12448-14399, with the search patch): the harvester's hands are full of wheat (6 wheat, load 12 of 12, room 0 for any food); MakeRoom frees only raw wares, so the wheat is never set down; Relieve Hunger has no plan from t10650 and hunger sits at 1000; no Make Flour candidate appears because flour has no feasible purpose: there is no bread route, the bakery's location is unknown (neither remembered nor told) and building one fails the depth-2 material gate (Blackwood, Log and Reed unknown at depth 2); the mill USE was never tried.
- **MakeRoom for food** (`d28-phase3-wip` f61cfb4b, not kept): setting down a carried good that is not raw, food or needed by the stack; community 2/12 and 1.886, but deaths rose from 3 to 5 and water jugs were among the goods set down. A next try must keep vessels and tools the person uses.
- **Not started:** build-as-route with the depth-2 material gate removed (well, micro brewery, helm smithy, stone workshop, market); put-away with SeenSlot evidence; upgrades; a bounded give-up for the Sheep/Cattle site search and the House BLD-002 loop; commitment and waiting; value of durable goods (tools, weapons, armour); SpoilSaving on rations; beer for thirst, ReusableValue, sunk-input commitment; Shoot in the planner; knowledge transmission.
- **Chains that fail at the individual tier** (reference; links from the e1a8e75a table above, before R162): textiles (wool 1056), beer (strong beer made, not drunk), ration (a ration loses nutrition), mining (collect IronOre), metallurgy (iron bar "no value"), tools (felling axe), weapon-threat (iron spear: input cost exceeds value), construction (level-2 upgrade), pottery (charcoal or an unfilled vessel). Per-chain results on db062dc5 (reference; `D30_COMPETENCE.md`): agriculture 3/3 (2/3 on 9ab399c8, the only change); pottery 2/3; tools 1/3; textiles, beer, ration, mining, metallurgy, weapon-threat and construction 0/3; weapon 0/3 by design (no purpose, never a PASS); the other chains pass 3/3.
- **Never-used buildings** (`D30_CATALOGUE_A.md`): Well, Charcoal Kiln, Lime Kiln, Micro Brewery, Helm Smithy, Stone workshop, Road, and now the Market, mostly behind the depth-2 gate or the "used" count.
- **Knowledge transmission to children:** recorded by the community observer, but no result document reports the numbers; not evaluated.
- **Social (not done):** stall-seeking exchange (the exchange route never seeks a stall or the market); the store-route witness hook in `Make.cs` (`ExpandObtain`); defence of another is never chosen (defends 0 everywhere: defence value p50 -103, p90 142 against everyday goals at 250-900); completed exchange 0-1 per community run.
- **Idle chain work** (e1a8e75a, before R162): 53-71% of chain-side food-work ticks are "wait"; 68-88% of chain-side ticks are in abandoned episodes.

### Remaining intelligence defects (exact)

Taken only from `D30_REFERENCE_POLICY.md` ("Not done (end of 5 Dec)", "Grain facts"), `D30_SOCIAL.md` and `D30_COMPETENCE.md`. File paths, methods and test names were checked with grep on 38600727. `CP` = `powershell -NoProfile -ExecutionPolicy Bypass -File AgentScripts/competence.ps1`; add `-Extra '--policy,legacy'` for the legacy arm. "wip" = side branch `d28-phase3-wip` (rejected, not for merge).

| # | defect: what happens | traced where | source file / method | tests that touch it | reproduce | rejected patch |
|---|---|---|---|---|---|---|
| 1 | **Need arbitration.** Thirst is relieved at level 1 because its projected need passes the trigger, while hunger climbs; the baker re-chooses "relieve Thirst" every 20 ticks and never starts baking | community 3 people, seed 900002, person 17 | `Assets/God/Sim/Unified/Brain/Heuristic/HeuristicPolicy.cs`, `Choose()` | not recorded (no test targets it) | `CP -Tier community -Sizes 3 -Seeds 900002` | 4ef0850c (felt-need gate); eb68e615 (need relief gate); two more variants without a commit |
| 2 | **Full hands.** `MakeRoom` sets down only raw wares; a harvester holding 6 wheat (load 12 of 12) has room 0 for every food, so every food plan fails and hunger sits at 1000 | settlement one, seed 900001, person 19, t12448-14399 | `Assets/God/Sim/Unified/Brain/Heuristic/HeuristicPolicy.cs`, `MakeRoom()` | `D30ReferenceTests.D30_Diagnostics_SettlementGrain` (diagnostic) | `CP -Tier settlement -Worlds one -Seeds 900001` | f61cfb4b (deaths rose 3 -> 5: water jugs were set down) |
| 3 | **No purpose for flour; station location unknown.** No Make Flour candidate appears: the bakery BLD-011 is neither remembered nor told; nobody near the harvesters knows the mill | settlement one, seed 900001, person 19 | `Assets/God/Sim/Unified/Brain/Heuristic/HeuristicPolicy.Make.cs`, `StationReachableCore()` | `D30ReferenceTests.D30_Diagnostics_SettlementGrain` | `CP -Tier settlement -Worlds one -Seeds 900001` | dfdd94a3 (telling and search; one harvester found the mill, no flour made) |
| 4 | **Build-as-route blocked by the depth-2 material gate.** A station whose materials are not known at depth 2 cannot be planned (bakery: Blackwood, Log, Reed unknown; also well, micro brewery, helm smithy, stone workshop, market) | settlement one, seed 900001, person 19 (bakery) | `HeuristicPolicy.Make.cs`, `StationReachableCore()`, `WareKnownCore()` | not recorded | `CP -Tier settlement -Worlds one -Seeds 900001` | none (not started) |
| 5 | **Put-away of goods with no own use.** Carried goods with no route are never stored | settlement one, seed 900001 (carried wheat 27 -> 2 with the patch) | the patch added `HeuristicMind.FedFrom`; on the head: not recorded | not recorded | `CP -Tier settlement -Worlds one -Seeds 900001` | eb68e615 (community made% sum 359 -> 218: "fed from" evidence rarely forms) |
| 6 | **Harvested wheat never stored, milled or baked.** Every loaf eaten in communities comes from starting stock | settlement one (seed 900001) | defects 2-5 | `D30ReferenceTests.D30_Diagnostics_SettlementGrain`, `D30ReferenceTests.D30_Diagnostics_BreadFromField` | `CP -Tier settlement -Seeds 900001,900002,900003` | see 2-5 |
| 7 | **Completed exchanges rare; stalls never sought.** 0 (0-1) per community run; the exchange route never seeks a stall or the market; routes fail for lack of a holder showing the ware (`exch_no_holder` 1426 per run) or something cheap to give (`exch_no_give` 2232) | community worlds, 12 days, 5 seeds; WP5 exchange two 900002 (flow one way), 900003 (no flow) | `HeuristicPolicy.Make.cs`, `ExpandObtain()` (store-route witness hook not built); exchange route: not recorded | not recorded | `CP -Tier wp5 -Scenario exchange -Days 12` | none |
| 8 | **Defence of another never chosen.** Defends 0 everywhere: defence value p50 -103, p90 142 against everyday goals at 250-900 | 3 seeds x 12 days (`D30_SOCIAL.md`) | `Assets/God/Sim/Unified/Brain/Heuristic/HeuristicPolicy.Social.cs` (file); method not recorded | not recorded | `god-train social --seeds 900001-900003 --days 12` | none |
| 9 | **Aggressive acquisition 0/3.** No forced take of a person's goods on any seed (0 takes), both social settings | WP5 acquisition, world two, seeds 900001-900003 | not recorded | not recorded | `CP -Tier wp5 -Scenario acquisition -Days 12` | none |
| 10 | **No tool replacement shown.** No tool wore out in 12 days on any seed-world, so replacement cannot be shown (buildings have no wear rule, owner question M1) | WP5 consequences, worlds one, two, three | not recorded | not recorded | `CP -Tier wp5 -Scenario consequences -Days 12` | none |
| 11 | **Wilderness makes no station.** A shelter by day 0.2-0.4 on every seed, but no station, no recipe and no recipe-made food in 12 days (measured on 9ab399c8, not rerun) | WP5 wilderness, 2 tribes of 8, seeds 900001-900003 | not recorded | not recorded | `CP -Tier wp5 -Scenario wilderness -Days 12` | none |
| 12 | **Metal chain never started.** No ore collected, no bar, no metal tool on any seed; several deposit designs cannot be placed by faction 0 (geography). Individual tier: mining (collect iron ore) and metallurgy 0/3 (measured on 9ab399c8, not rerun) | WP5 metal, seeds 900002, 900007, 900013 | not recorded | not recorded | `CP -Tier wp5 -Scenario metal -Days 12` | none |

### World findings

- **Metal is geographically scarce.** On seeds 900001-900003 faction 0 can place an iron mine only on 900002 and a coal, copper or gold mine on none; a tin mine on all three. Over the first 13 seeds, 3 can make an iron tool (900002, 900007, 900013) and none bronze. Mining in the individual tier runs on world seed 900007 (no legal mine node on 900001-900006).
- **Coast berths.** Without R162: no ferry yard, shipyard or port has a legal node on any of 120 world-seed combinations; they stand only where the scenario places them. Every shipped world has one water body, the sea. Seeds with at least 2 standing berths: world one 0/20, two 8/20, three 14/20; with R162 (merged in 9ab399c8): 4/20, 18/20, 20/20.
- **No shore inside wilderness start areas** on any of 20 seeds (120 faction-seeds): a berth there needs an HQ founded at the coast later.
- **Recipes are at 128 of 128 recipe knowledge bits.** The next recipe needs `BrainState.RecipeBits` raised, a state-format change (saved minds and the hash).
- **Mid-catalogue row insertion renumbers the fixed indexes** (objects and buildings ordered by CatId; `CatalogueRefConverter.IndexOf`; recipe positions as knowledge bits), so every catalogue batch moved every pin, the legacy OldDefault included (inferred by bisect, not traced line by line). **Recommendation (not done):** append new interaction rows and recipes after all existing ones, as D20 does for its late rows; pins would then move only through behaviour.
- Scenario world three reports "no room for BLD-033 in faction 2" (geography).

### New commands and options (one line each; older ones in the 4 Dec table)

| command or option | usage |
|---|---|
| `--take-mask carry\|whole` | runner default `carry` (the TAKE bit is set if a one-unit take is legal); `whole` is the historical whole-lot probe. Tuning default stays historical, so bare `SimTuning` fixtures keep the old mask unless they set `UN2.TakeMaskCarry = 1`. |
| `--food-accounting explicit\|legacy` | runner default `explicit` (catalogue servings, keep days, no `--food-portions` effect); `legacy` is the x6 portions per step, food never spoils. |
| `--policy legacy` | the planner before D30 (mask `0xf`); the default is the reference policy (mask `0x3b7dcf`, LevelPlans on). `competence --policy both` runs default then legacy. |
| `--blow-by-body 0` | the historical flat blow (the default scales by age stage and health, R164). |
| `--social 1` | SocialWP4 (default off). |
| `god-train competence` | `--tier individual\|community\|settlement\|wp5`, `--chain ...\|stations`, `--seeds a,b,c`, `--days N`, `--mode both\|auto\|mech`, `--sizes`, `--worlds one,two,three\|agri\|metal`, `--scenario <name>\|list`, `--seed-search 1` (metal). Wrapper `AgentScripts/competence.ps1` (`-Tier`, `-Chain`, `-Seeds`, `-Days`, `-Mode`, `-Sizes`, `-Worlds`, `-Scenario`, `-Policy both`, `-Extra`, `-NoBuild`, `-Out`). Exit 0 only when every selected autonomous chain passes. |
| `god-train row-status` | the six-column audit: `row-status [--in out/competence] [--out docs/unification/catalogue] [--worlds one,two,three] [--seed 900001]`; the old E1 table with `--e1 1 --run <heuristic.json>`. |
| `god-train social` | WP4 benches: `social [--seeds 900001-900005] [--days 6] [--workers 2] [--scen a,b-plenty,...] [--arms 0,1] [--json FILE]`; community worlds `--community 15\|one\|two\|three [--scarce 1]`. |
| `--community-obs 1` | on `heuristic` (adds `Community` to the result JSON) and `research` (`community_eras.jsonl`, `--era-days 100`); proven read-only. |
| `--know-every N` | 0 and 1 both give every founder every recipe; nobody needs N above every person id (`--know-every 1000000000`). |
| scenario `deposits:1,metal:1` | used by the WP5 `metal` world key (`dev:1,full:1,deposits:1,metal:1,stock:6,founders:10`). |

### OPEN OWNER QUESTIONS (defaults in force until answered)

1. **Building wear and repair (M1):** should buildings, furnishings or roads lose condition (cause, rate, effect of low condition, the repair USE with its materials and labour)? Blocks maintenance in WP3/WP5 and the "consequences" scenario. *Default: no decay; `Building.Condition` stays 1000.*
2. **Animal life cycle:** should kept sheep and cattle eat and drink (how much, from hay, pasture or the enclosure basin), age and die, and should sheep breed? Blocks OBJ-042 Sheep and OBJ-072 Cattle husbandry rows. *Default: stocked living wares with no life cycle.*
3. **Land vehicles:** add a workbook row for a cart, sledge or pack animal (capacity, speed, draught need), or rule that draught means ploughing only? Blocks OBJ-072 draught hauling. *Default: ploughing only.*
4. **Gamekeeper's Hut and Ranger's Hut:** what does each physically do (rabbit regrowth or a game deposit; replanting or slower depletion of wood nodes), or reject them? Blocks BLD-003 and BLD-007. *Default: not defined.*
5. **Sun marker:** a new percept (time of day read from an installed marker) or a decoration? Blocks OBJ-099. *Default: deferred; the brain reads the exact tick.*
6. **Seasons and weather for crops:** wanted, and with which numbers? No catalogue row; blocks any seasonal crop rule. *Default: none.*
7. **Weapons for hunting:** should spear OBJ-077, bow OBJ-078 and sling OBJ-079 also hunt? Blocks a game row for them (R172). *Default: only the hunting spear hunts.*
8. **Story circle, climbing frame, low jump platform:** add a content or skill mechanic (stories, music), a need cost (energy), and a placement-on-water rule respectively? Blocks the remaining details of OBJ-131, OBJ-117, OBJ-105. *Default: relief fixtures as they are.*
9. **Provisional numbers to confirm:** keep days (Bread 4, Beer 10, StrongBeer 20, CookedFish 2, Meat 2, HerbalInfusion 1, Ration 30, Snack 3, Meal 2); ration inputs (2 CookedFish or 2 Meat -> 1 Ration of 500, R161); arrow recipe 1139 (1 log + 1 stone -> 4 arrows, 120 ticks), bow range 3, sling range 2; hunting spear x0.7 on rabbit; plough x0.4; passenger places (ferry 4, ship 10); market slots (6) and labour (500); familiarity +100 from a memorial; blow by body (child 500, elder 750, wounded x 500). *Default: in force as provisional.*
10. **The water-point rule:** confirm that water points are inexhaustible and that water becomes a ledger unit only when drawn into a vessel (R161 (4)). *Default: as declared.*
11. **Raising the recipe knowledge bits** above 128 (a state-format change: saved minds and the hash) before any new recipe. *Default: no new recipe until decided.*
12. **Still open from 4 Dec** (numbering of the 4 Dec list): 1 (b) eight field plots for about 225 founders; 3 release of the dead everywhere; 4 trait scale; 5 heritable personality and E1; 6 land turnover (now partly M1); 7 overlay outside research; 9 building level in the percept; 10 never-used buildings (now diagnosed, still unused); 11 (b)-(e) `stock:N`, lifescale, finite-forage collapse, provisional values; 13 the Unity questions (out of D30 scope).

**4 Dec questions settled by D30:** 2 (carry-sized TAKE: approved, applied as the runner default); 1 (a) (should portions compound: no, explicit servings, R161); 8 (made food never spoils: made food now spoils after its keep days under the default); 12 (ration side effect: replaced by R161's 2-input rations); 11 (a) (retirements of sun marker, gamekeeper's and ranger's huts: replaced by questions 4 and 5 above, no retirement); R130's market deferral (superseded, R171; implemented and merged in d8668a8d).

### Recommended next steps, in order

0. **Mode (owner order, 5 Dec close-out):** intelligence improvements first, one small targeted change at a time by one implementation agent; catalogue, productivity values and architecture frozen; no neural or Unity work. Work from "Remaining intelligence defects (exact)" above.
1. **Start:** `git log --oneline dc439fc..unity/poc`; `AgentScripts/sim-health.ps1` redirected to a file (must PASS); check the lead's final full-suite line in DEV_LOG (LEAD-VERIFY, 5 Dec); re-measure the six bench hashes on the head.
2. **Reference-policy job 1: need arbitration.** A barely felt need must not displace production of a need that is rising (the baker who sips at thirst 1 every 20 ticks and never bakes). Two variants were rejected on 5 Dec; judge any new one on all three tiers with the R175 rule.
3. **Reference-policy job 2: station location knowledge plus build-as-route past the depth-2 material gate.** A harvester must learn where a mill and a bakery are (telling, asking or search) or be able to plan to build one; the gate (`StationReachableCore`, `WareKnownCore` at depth 2) blocks the bakery, the kilns, the helm smithy, the stone workshop and the market.
4. **Reference-policy job 3: put-away with SeenSlot evidence, keeping vessels and tools in MakeRoom.** Goods with no route go into a store where made food was seen (not only where the person fed from); MakeRoom may set down such goods but keeps the vessels and tools the person uses.
5. After each job: the three tiers on both policies (R162 layouts), `ROW_STATUS.md` regenerated; WP5 entries at their real lengths only where the smaller tiers pass; no long runs of known failures.
6. **Owner answers** to the questions above, then their mechanics as single recorded batches; number new rows after all existing ones (append) so pins move only through behaviour; raise the recipe knowledge bits first if a recipe is added.
7. **Social:** stall-seeking exchange and the store-route witness hook once there are surpluses worth exchanging; report observed strategies by assigned personality, never as evolved.

### Commands to reproduce the 5 Dec tables

```
powershell -NoProfile -ExecutionPolicy Bypass -File AgentScripts/competence.ps1 -Seeds 900001,900002,900003            # individual tier, default policy
powershell -NoProfile -ExecutionPolicy Bypass -File AgentScripts/competence.ps1 -Seeds 900001,900002,900003 -Extra '--policy','legacy' -Out out/competence_legacy
powershell -NoProfile -ExecutionPolicy Bypass -File AgentScripts/competence.ps1 -Chain stations -Seeds 900001,900002,900003
powershell -NoProfile -ExecutionPolicy Bypass -File AgentScripts/competence.ps1 -Tier community -Seeds 900001,900002,900003      # 12 days, 3/6/9/15 people
powershell -NoProfile -ExecutionPolicy Bypass -File AgentScripts/competence.ps1 -Tier settlement -Seeds 900001,900002,900003     # worlds one,two,three, about 5-6 min
powershell -NoProfile -ExecutionPolicy Bypass -File AgentScripts/competence.ps1 -Tier wp5 -Scenario list
powershell -NoProfile -ExecutionPolicy Bypass -File AgentScripts/competence.ps1 -Tier wp5 -Scenario <name> -Policy both [-Days N]
god-train competence --tier wp5 --scenario metal --seed-search 1
god-train row-status --in out/competence --out docs/unification/catalogue
god-train social --seeds 900001-900005 --days 6 --arms 0,1          # benches; add --community 15|one|two|three [--scarce 1]
powershell -NoProfile -ExecutionPolicy Bypass -File AgentScripts/sim-health.ps1 -Out out/health > out/health.txt
god-train chain-bound --forage-measured 2.241 --forage-finite 0.963    # prints the E (explicit), P6 and P1 cases
```

### Worktrees and branches of 5 Dec

| worktree | branch | state |
|---|---|---|
| `wt-lrs-d30-mech` | `d30-mech` | merged |
| `wt-lrs-d28-phase3` | `d28-phase3` | merged (db062dc5) |
| (see `git worktree list`) | `d28-phase3-wip` | four rejected patches (eb68e615, 4ef0850c, dfdd94a3, f61cfb4b); **not for merge** |
| `wt-lrs-d30-cata` | `d30-cata` | merged (d8668a8d) |
| `wt-lrs-d30-catb` | `d30-catb` | merged (9ab399c8) |
| `wt-lrs-d30-bench` | `d30-bench` | merged |
| `wt-lrs-d30-social` | `d30-social` | merged (59776f69) |
| `wt-lrs-d30-docs` | `d30-docs` | this hand-over |

Untracked root files that must never be committed: `CommunalStore.cs`, `Employment.cs`, `HeuristicPolicy.Make.cs` (empty).

## State at hand-over (4 Dec)

**Background since 5 Dec: the 5 Dec section above wins where they differ.** Superseded in particular: its pins and bench references, its owner questions 1 (a), 2, 8, 11 (a) and 12 (settled by D30, see the 5 Dec list), and its next steps 1, 2 and 4 (the TAKE ruling is applied; BreadPlan is deleted; the retire rule is superseded, R159). It wins over the 3 Dec section below and over the block's older FACTS and WORK. Authority: owner D28 (WP1-WP6) and its addendum (A1-A7), register D28.1-D28.16, verbatim in `docs/unification/OWNER_DIRECTION_2026-12-04_D28.md` and `..._D28_ADDENDUM.md`; owner D29 (set C, late 4 Dec). Lead rulings R134-R158 (R154-R158: the evening of 4 Dec). Owner summary: `docs/unification/experiments/D28_SUMMARY.md`. Detail: DEV_LOG "4 Dec 2026", `D28_PERF_BASELINE.md`, `D28_PERF_OPTIMISATION.md` (sections "Day-3 hash investigation" and "Final idle-machine benchmark (A6)"; raw `d28/a6_*.csv`, `d28/b3_release_evidence.md`), `D28_LONGRUN_AUDIT.md`, `D28_LONGRUN_RUNBOOK.md`, `D28_LONG_EXPERIMENTS.md`, `D28_PHASE3_DESIGN.md`, `D28_PHASE3_RESULTS.md`, `D28_EVOLUTION_AUDIT.md`, `catalogue/ROW_STATUS.md`, `UNITY_LIVE_VIEW.md` (owner how-to for the Unity live view) and `tools/replay-viewer/README.md` (at the repo root: History tab, era replays, person lineage) (all others under `docs/unification/` unless noted). `d28/b3_estimate_30k.md` and every loaded-machine timing in batch 3 are superseded by the A6 section.

### Where things stand

- **Head: `unity/poc` head: see `git log`** (the lead merges `d28-longrun` and this documentation last). The evening of 4 Dec added, after 311edfc and 1a63286, in this order on `unity/poc`: 9f69bb0 (replay viewer History tab and lineage), 3fc0e68 (health command and the two invariant fixes), ce188c3 (Unity replay view and the `Carried` rename), 3041544 (Unity live stepping and the God.World move), 78de399 (Unity stage 4: worker thread, polish, owner how-to), fe37b5e (set C), ac0ae7e (how-to after set C), a217156 (docs), f52d8a1 (set C diagnosis), 0e344d1 (docs), 0152d1e (BreadPlan switch, default off), then the `d28-longrun` merge (B5 runs, viewer compare control) and this documentation. Pushed by the lead up to 0e344d1 at the time of writing. Commit trail: `git log --oneline 1a63286..unity/poc`. Neural training stays paused; no default behaviour switch was flipped on 4 Dec.
- **Evening of 4 Dec, besides set C** (DEV_LOG "4 Dec 2026, evening"; rulings R154-R158):
  - **Replay viewer History tab (done; lead checked it in a browser, no console errors).** `god-train research-export` writes one compact history JSON per research run (daily population, stats windows, crafted units by ware class, Phase 3 food, events per window, cost); `--recording` writes lineage rows for a replay's persons (15 tests in `D28LongrunTests`). The History tab shows the 3,000-day run (C2 900002, B2), the five 1,000-day runs, C2 900002 on B3 and four planner-arm runs on B4, each labelled with its build, in ten panels, each tagged observed / assigned / inherited / learned / machine; the page states the brain is a hand-written heuristic. Seven 5-day era replays recorded on B2 (bfe88de) are in `LocalData/demo_2026-12-04/` (not committed, about 40 MB, README and manifest.js): founders day 1-5, days 30-34, 60-64, 2,801-2,805, 2,901-2,905, 3,001-3,005 (C2 900002) and C1 900001 days 951-955; check-trace.js passes on all seven; e1-e3 match fresh runs' day hashes, e4-e7 were replayed from the runs' checkpoints (state hash checked on load; no in-window day hashes to compare). The person panel shows the lineage record. Rough edges: the per-tribe territory line indexes by day within the recording; production per person divides by the living at each window's end (captioned). How to view: `tools/replay-viewer/README.md`.
    - **Added later that evening (long-run agent report; `d28-longrun` 081f732, 3481b94, 919a770; agent checked it in the browser, lead to re-check after merging):** four B5 histories labelled "B5 (set C)" (C2 900002 and C1 900001 for 300 days; C2 to day 800; C1 to day 700); a "compare with" control that draws a second run dashed (with its build in the legend) on the population, made-food share and crafted-goods panels, a B5 run preselecting its "before" run; an eighth era replay e8 "Day 801-805: set C (B5), generation ~32", recorded with B5 from C2's day-800 checkpoint, lineage included, check-trace passes, about 26 MB (several times the B2 eras; cause not looked into). LocalData files not committed.
  - **`god-train health` (done; lead ran it: PASS at `unity/poc` before and after set C).** One command, one screen, PASS/FAIL, exit 0 on pass, about 70-120 s; wrapper `AgentScripts/sim-health.ps1`; tests `HealthCommandTests`. Eight checks: determinism (wilderness 2x12 for 3 days, and developed3,stock:2 with 225 persons for 2 days: two runs, day-end hashes equal, 7 files byte-identical); save/load at a day boundary and mid-day (tick 1877); `--memo-check 1`; release of the dead and overlay off against retained (fast ageing, 6 days); `SimInvariants` and the id allocators at every day end (41 day ends); vital signs (developed3,stock:2, seed 900001, 10 days). Vital signs after set C: living 225 -> 285, births 63, deaths 3, 327,583 controls, food eaten 1,260,400; before set C: 225 -> 298, births 76, deaths 3, made food 3.9% of nutrition eaten. Do not pipe it into `Select-Object -First N` (kills the process, exit -1); redirect to a file.
  - **Two stale invariants fixed (R154, R155), sim unchanged:** Geo-3 now bounds Pending by `AllowanceCap x k` (caveat: k is read from today's HQs, so a lost or demoted HQ can make it false-flag); U-C6 now reads row L-1 for a level-L site (wrong since UN4, 28 Nov; long experiments unaffected, the research runner does not run `SimInvariants`). **Not fixed:** worlds built with `--tribes 1` fail the invariants on day 1 ("dead npc N has no cause") because the run harness removes the second faction at tick 0 without a death cause; health prints it as a footer note.
  - **Unity live view, checklist E5 (done in the editor and the headless player; not yet run windowed by anyone).** Owner how-to: `docs/unification/UNITY_LIVE_VIEW.md` (first-minute checks, controls, measured speeds, rough edges, rebuild and smoke commands). Replay mode (`Assets/God/Recording`, pure C#) plays `god-train trace` / `research-replay` recordings; live mode steps the real unified sim through `God.Train.Live.LiveRun` (God.World assembly, R157) on one worker thread, the main thread only drawing snapshots (every 20th tick). Worlds developed3 (default, 225), wilderness (450), small (2x12). `LiveRunEquivalenceTests` (3) prove the same day-1 state hash as `god-train heuristic`; after set C, seed 900001, tick 1,200: developed3 a2ab29e805ab39b4, small 958247753e2e9863, wilderness 3c9307725c1628b8, and the built player's headless smoke prints the same. Speeds (agent report, shared machine, +-10% or worse): live developed3 about 140 ticks/s in the headless player (about 9 s per sim day; god-train about 240), 275-286 fps; small 1,207 ticks/s; wilderness 100 ticks/s. Tests: `TraceRecordingTests` (6), `LiveViewPlayTests` (6, PlayMode, run in the editor by the agent), `LiveRunEquivalenceTests` (3). The built player `Builds\d28-liveview\GodOfTheIsland.exe` is in `wt-lrs-d28-unity` (not committed); screenshots in `wt-lrs/LocalData/d28_unity/` (not committed). Not done: windowed run by a human; recordings carry no store contents, founder age/life stage or goals; trees not culled under buildings; live births and deaths detected per 20-tick frame; live mode uses `god-train heuristic` defaults (dead retained, overlay on), not research defaults; about 100 Unity-generated `.meta` files for existing Sim/Tests files are untracked in `wt-lrs-d28-unity` and were deliberately not committed (owner/lead decision).
- **Set C batch (owner D29, late 4 Dec; `D28_PHASE3_RESULTS.md` "Set C", R139). This is the first physical change of the run.**
  - **Applied:** bread nutrition 400 -> 800; wheat recipe 1040 3 -> 6 a tended plot; labour halved on recipes 1029, 11029, 1110 and 1051 (75 / 75 / 45 / 45). Catalogue commit e4a291c; CatalogueHash 022dd47b.
  - **Bound:** flour bread 14.00 per labour tick at 6 portions (6.25x infinite forage) and 3.29 at 1 portion (1.47x), as predicted.
  - **Re-pinned** (d629b47):
    - `--hq 0`: 06e584cac7e20814 -> c352e90da4dfe433;
    - D27 dev3 pin: 14975895960816317890 -> 11049080434491345349;
    - C1 day-end hashes: -> a2ab29e805ab39b4, 9956381d589349c5, b7de507663d7695d, 457a3e66c4c7296a;
    - P23 farm wheat count: 3 -> 6.
  - **Not moved:** the D18 default (453a14c7106517c2) and OldDefault (188b2c4c66ba0317) pins, and the legacy neutrality pins.
  - **Bench hashes after set C** (`d28/setc_bench_hashes.csv`):

    | size | hash |
    |---|---|
    | p12 | e030785f76c2849c (unchanged) |
    | p72 | 0f5224f416ea5c89 |
    | p225 | f0f2780b4cf3a6d7 |
    | p450 | 5db4904b807d2aff |
    | p600 | 9aa7584a3bf77ada |
    | p1200 | 7bec4c9f5378f8e1 |

    These replace the A6 hashes as the exactness references.
  - **Verification:** full suite at d629b47 (agent report; `out/suite_setC.txt`, 38 min, on a shared machine): God.Sim 684/684; God.Runner 1,007 passed, 1 skipped, 1 failed, the known gate `H1_H2_H3` ("Expected >= 2, was 1", unchanged by set C). The machine-sensitive timing tests passed. Release build 0 errors, `check-game-compile.ps1` 0 errors, `--memo-check 1` (developed3, `--p3 0x7fffff`, 3 days) clean. **Lead's merge verification at fe37b5e:** compile check 0 errors; 58/58 targeted God.Runner tests (pins, D20, D27, D28Day3, D28Bound, D28Longrun, Health, P23, LiveRunEquivalence, all `Static*`, `Brain_Budget`); 44/44 God.Sim tests; `god-train health` PASS. Re-pin accepted as R158.
  - **Result (agent report; 10 seeds x 30 days, both forage regimes, arms F / B 0xf / P' 0x3bfccf):** the economy still does not out-feed foraging in either regime. Bread was baked on 3 of 140 seed-runs and flour never. Made food is 2-4% of eating. Made nutrition per chain tick 0.57-0.70, about 4-5% of the new bound (it was about 10% of the old one: the bound moved, the economy did not). Nutrition per food-work tick, infinite forage F 2.23 / B 1.95 / P' 2.08; finite 0.96 / 0.92 / 0.93. No switch qualifies for default-on; nothing flipped. **Open:** arm F (forage only) also moved under set C (alive 526.6 -> 515.8, plain infinite forage), cause not traced (since diagnosed, below). Side effect: a ration (1030) now has less nutrition than the bread it is made from.
  - **Set C diagnosis: where the bread chain stops** (planner agent report, 4 Dec evening, ec2059b and f52d8a1; `D28_PHASE3_RESULTS.md` "Set C diagnosis", sections D1-D6). Link counts come from the earlier 10-seed x 30-day set C runs; reasons from new planner traces (15 days, seeds 900001/900002) and new per-switch runs. No sim code, switch default or pin changed; the only code change is the test-only fixture `D28_Diagnostics_WheatTrace` in `D28PlanningTests`. The agent ran 6 runner tests (static audit, `Brain_Budget`, both diagnostic fixtures), 11 God.Sim static audits and compile 0 errors; no pins (no sim change).
    - **Plot to mouth** (farms:4, infinite forage, totals over 10 seeds x 30 days, B / P'): plant 429 / 367; tend 207 / 607; harvests 332 (1,292 wheat) / 272 (1,766 wheat); bread-chain wheat takes 11 (1 seed) / 10 (3 seeds); field-bin-emptying takes 0 / 167 (that wheat ends on the ground, 447, or carried, 231, not at a bakery); wheat in a bakery input bin at the end 5 / 8; flour 0 / 0; charcoal 42 / 22; bread made 72 (1 seed) / 36 (1 seed); bread eaten 66 / 20; **wheat left in field bins 941 of 1,292 (73%) / 802 of 1,766 (45%)**.
    - **Default arm B stops before any take:** on seed 900001 (farms:4, 15 days) Make:Bread was a candidate 0 times; it failed feasibility on bakery not reachable 63%, inputs unknown 30% (water unknown in all of them, because the water rule asks for a vessel known one planning level deeper; wheat unknown in 80% with CropChains off; charcoal 54%), recipe unknown 7%. The TAKE mask is not the block in B.
    - **P' (0x3bfccf) stops at the TAKE:** bread chosen 679 times, lost 544 times as a top-6 candidate (Relieve 283, Make 99, Upgrade 83, Collect 55; mean gap 287). People with a planned wheat take stood at a field bin holding wheat on 199 person-ticks; on all 199 every wheat lot was too heavy to carry whole (14-18 units, weight 28-36, against carry 12); only 2 of 103 planned takes were submitted. Here the whole-lot TAKE mask is the measured block.
    - **P' + PartialTake (0x3ffccf):** nobody with a bread plan remembered a store holding wheat; 0 takes planned on all 5 farms:4 seeds in both regimes, so the PartialTake bypass was never exercised (neither proven nor disproven).
    - **WaterCarry (0x10f), plain, seed 900002:** the wheat lot fitted whole and 3 takes were accepted; the next stall is water needing a vessel (InfusionPot), which needs clay (clay search 374 times); bread reached the bakery step 149 times, none made, and lost on score 2,072 times (Relieve 1,183, Crop 846; mean gap 305). WaterCarry is the only switch that raises bread-chain wheat takes.
    - **Flour (1110) is never used:** Flour's goal value is 0 ("no value" on all 464,756 checks), and as the input of 11029 it is always unknown; 11029 has the same bakery and water blocks as 1029.
    - **Per-switch paired runs under set C** (5 seeds x 15 days, both regimes; plain: B, PT, FBT, PT+FBT, CD, DF, P', WC, CC, CHAIN 0x5014f, P'+WC+PT 0x3ffdcf; farms:4: B, P', P'+PT, P'+WC+PT): no arm made bread on more than 2 of 5 seeds, none with finite forage; flour 0 everywhere; made nutrition per chain tick 0.37-0.65 on every arm against the 14.0 bound. Retire rule failed by CHAIN (plain, infinite), P'+WC+PT (plain finite; farms:4 both regimes) and P' (farms:4, infinite); all others level with B within seed noise; CC alone is byte-identical to B on plain. **No switch or combination qualifies; nothing flipped.** The 60-day pair was not triggered.
    - **Why arm F moved:** F diverges from its pre-set-C run by the end of day 1 on all 10 seeds; the brain's Make choices differ first (Make goals 181 -> 254 on seed 900001). F turns off only food Make and crops; valuation still reads the set C catalogue (bread worth 800, halved labour). A valuation change, not forage physics; the exact first tick was not traced.
    - **Most valuable next change (agent's ranking):** (1) a brain change: make the bread chain's water step plannable for a person who already holds wheat (WaterCarry starts this; the next stalls are the vessel and clay, and losing on score by about 300); also bakery reachability in the default arm and Flour's zero goal value; (2) then the owner's carry-sized TAKE ruling is the certain next block: on farms:4 field-bin lots exceed carry from about day 8 and the whole-lot mask forbade every take measured in P'.
    - This ranking was then tested by BreadPlan (next bullet), which moved the TAKE ruling to first.
  - **BreadPlan, one bounded attempt at the brain change (agent report; 78bb15e, merged as 0152d1e; `D28_PHASE3_RESULTS.md` D7).** New `--p3` bit 23 (`0x800000`), **default off**, brain-side, generic over catalogue rows: (1) the water vessel is a means at the water's own planning depth and, when no vessel is known, an ordinary sub-goal; (3) a made ware with no worth of its own is worth, per unit, the best own worth of a ware it is an input of divided by the units that recipe takes (known recipes at reachable stations only, one level; unit test: Flour 0 -> 332, Charcoal 0 -> 665). (2) Bakery "not reachable" was left alone: `StationReachableCore` is a pure knowledge check (never seen a bakery and cannot build one), a true unknown; ToldStations (bit 17) is the existing remedy (from reading the code; staleness not measured).
    - **Neutral when off (R151, agent):** `research --hash-every 1`, 20 days, seed 900001, f52d8a1 against the switch build: C1 20/20 and C6 20/20 day hashes identical, output files byte-identical; pins (D18 default, D27 dev3, `D28Day3HashTests`) pass; static audits, `Brain_Budget`, 29 D28Batch2/Memo/Planning tests pass; memo cross-check with every switch on (0xffffff) passes; `--memo-check 1` with 0x80000f clean; compile 0 errors. Lead verification of the merge: see DEV_LOG final line.
    - **Result: goal not met** (farms:4, 5 seeds x 15 days). Infinite forage, B -> B+BreadPlan (0x80000f): bread made 36 (1/5 seeds) -> 0; flour milled for the first time, 10 units (3/5 seeds); bread-chain wheat takes 5 -> 39; alive 346.2 -> 342.6; births 126.2 -> 120.8; made share of eating 0.047 -> 0.018. Every BreadPlan arm (also with PartialTake, P'+WaterCarry, P'+WaterCarry+PartialTake) fails the retire rule; with finite forage alive is lower on 5/5 seeds. With PartialTake added (0x84000f) takes reach 5/5 seeds and bread 12 units on 1/5. It stays a research switch, not part of P'.
    - **Where the chain stops next** (trace 0x80000f, seed 900004, 15 days): (1) **the whole-lot TAKE mask**: 285 wheat takes planned, 15 submitted; every lot too heavy to lift whole on 427 person-ticks, liftable on 6; (2) labour diverted to intermediates because every chain input now carries the bread's worth (Make Charcoal 1,011 station steps, 3 charcoal completed; clay 634 take steps; logs 683); (3) score: bread lost as a top-6 candidate 8,513 times (Relieve 4,746, Crop 2,173), mean gap 283. Next brain-side candidate (not tried): value an intermediate only while one of the person's own plans needs it.
  - **B5 long runs (long-run agent report; `D28_LONG_EXPERIMENTS.md` section 6 "B5: set C food physics", on `d28-longrun`, being merged by the lead).** Frozen build **B5** = `unity/poc` fe37b5e (set C), published to `out/d28/frozen-fe37b5e`, code hash `1c3c9f61b054e4f7de194bf1ec7aa7e2`; research defaults (dead released after 1 day, overlay off), `--phase3-obs 1`.
    - C2 seed 900002: 300 days, then resumed and stopped at day 806 (last checkpoint day 800: 470 living, generation 32, 137 of 225 founder lines). C1 seed 900001: 300 days, resumed and stopped at day 702 (last checkpoint day 700: 378 living, generation 29, 184 founder lines). No extinction. Checkpoints in `out/d28/b5-setc/<run>/checkpoints/`, resumable: `out/d28/frozen-fe37b5e/god-train.exe research --resume <dir>/checkpoints/<last> --days 1000 --out <dir>`.
    - Days 1-300 against "before" runs on other builds (C2 on B3, C1 on B4; one seed per preset, so differences cannot be attributed to set C): living at day 100/200/300 C2 539/365/437 -> 548/471/464, C1 651/510/442 -> 736/544/466; births/deaths C2 1,983/1,771 -> 2,247/2,008, C1 2,332/2,115 -> 2,447/2,206; deepest generation 14 -> 13 and 14 -> 14; founder lines with a living descendant 138 -> 137 and 177 -> 186; crafted goods per person per 10 days (days 1-100 / 101-200 / 201-300) C2 0.116/0.066/0.024 -> 0.104/0.023/0.013, C1 0.236/0.050/0.020 -> 0.162/0.076/0.040; made-food share of nutrition produced 0.3% -> 0.2% (C2) and 0.3% -> 0.3% (C1); crops planted/harvested 18/14 -> 8/6 and 19/11 -> 8/4; **bread and flour 0 in all four runs**; HQs/buildings/roads at day 300 15/337/24 -> 15/323/24 and 15/357/27 -> 15/347/27. s/day on B5 4.7 (C2) and 6.4 (C1), peak working set 189-202 MB (shared machine, not a benchmark).
    - **Conclusion:** set C did not start a bread economy over 300 to 800 days: no flour or bread in either run, no crop planted after day 300, production per person still declines after the founders.
  - **Open from R139:** the side questions (compounding portions, 8 plots for about 225 founders) and the carry-sized TAKE ruling, with defaults in force.
- **Pushed checkpoints of the day:** e033f2f, b66a819, 32aa276, 7f7887c, 8942737, 98c5069, add3b8a, a0e48ba, 2963c6b, f396e3c, 311edfc (= 575d72e, the static-audit fixes, plus documentation and CSVs), then the evening's commits up to ac0ae7e (head, above). Commit trail of the whole day: `git log --oneline b1d98b9..unity/poc`.
- **Final verification of the daytime run (each run alone; before set C and the evening's work, which were verified as above):**
  - Full suite at cd9e80b (lead, `wt-lrs/out/suite_final.txt`): God.Sim 683/684, God.Runner 1,006 passed, 1 skipped, 2 failed. Failures: `H1_H2_H3` (known gate) and two static audits broken by perf batches 2-3, `Static_PersonLoopsUseIsPerson` (God.Sim) and `UN6BrainTests.Brain_Budget` (God.Runner). The per-batch targeted filters never ran these audits (R152).
  - Fixed in 575d72e (allow-list entries with reasons, four stale entries removed, inline integer minima; rule not edited; pins and the six bench hashes unchanged).
  - Full suite at 575d72e (performance agent, `wt-lrs-d28-perf/out/suite_final2.txt`, 39 min): **God.Sim 684/684; God.Runner 1,006 passed, 1 skipped, 2 failed**: `H1_H2_H3` (known, "Expected >= 2, was 1") and `Motor_Scale_NoAllPairs` (ratio 2.3005 against 2.3; passed at cd9e80b; fails the same way on the WP1 binary: machine-sensitive, R153).
  - Lead re-check at 311edfc: compile 0 errors; God.Sim Static* 11/11; Brain_Budget and D18Tests 10/10.
  - So: **met with two recorded exceptions**, not clean. Unity EditMode not run.
- **Pins (superseded by the set C re-pin above; these were unchanged until it):** `DotNet/God.Runner.Tests/D18Tests.cs` default 2d `453a14c7106517c2`, OldDefault `188b2c4c66ba0317`, `--hq 0` `06e584cac7e20814`; `DotNet/God.Runner.Tests/D27ScenarioTests.cs` D27 scenario pin (`dev:3,full:1,stock:2`, seed 900001, 2 days) `14975895960816317890`. The six WP1 bench hashes (minimal mode, seed 900001) also stand as exactness checks and still hold at the final code: p12 `e030785f76c2849c`, p72 `00d3017102bc24ee`, p225 `2202decc9684adee`, p450 `f7d69ec2dc97295d`, p600 `3381efbf7f9373bd`, p1200 `df91015064cd95d5`. `D28Day3HashTests` pinned the C1 day-end hashes to build B1 until set C; it now holds the set C values (R158). The current pins and bench references are in the set C bullet above and in R158.
- **Known failing gate:** `HeuristicBrainTests.H1_H2_H3_TwelvePersons_ThreeDays_Survive_Build_Collect_Deposit` ("Expected >= 2, was 1"; R115). Never weaken it. Machine-sensitive tests (record, do not count as regressions, never weaken): `World_Scale_NoAllPairs`, `Motor_Scale_NoAllPairs` (R153), `LabAll_UnderSixtySecondsOnOneCore`.
- **Targeted test sets (R152):** every set used to verify a merge must include all `Static*` audits and `Brain_Budget`. Since the evening of 4 Dec the lead's merge checks also include `LiveRunEquivalenceTests` and a `god-train health` PASS; the R152 rule caught the `Carry` audit failure again (R156). **Default-off proof (R151):** a change claimed default-off or exact needs an every-day hash comparison against the build before it on at least two presets, not only the pins.
- **Working method:** the block's rule R91 (one implementation agent at a time, no worktrees) is the written default. On 3 and 4 Dec the lead departed from it deliberately and recorded why (R142). Do the same only with a recorded ruling.
- **Neural training:** paused; no neural work was done (R150). The Creatures overlay is preserved; off only in heuristic-only research mode (R145).

### New commands and options (one line each)

| command or option | usage |
|---|---|
| `god-train bench` | one population, one mode, one seed per process: `bench --mode minimal\|probe\|observers\|full\|record\|record-bare --scenario developed,stock:2 --days 4 --seed 900001 --json out/x.json`; `--pad-tombs K` adds K dead to measure history cost. Sets: `AgentScripts/d28-bench.ps1 -Set baseline\|variance\|memory\|final`. |
| `god-train research` | long research run: `research --preset C3 --seed 900001 --days 300 --out DIR --checkpoint-every 10 --keep 3 --stats-every 10 --hash-every 10 --live-every 50 [--live-hash-every N] [--stop-extinct 1] [--phase3-obs 1] [--time-budget 1]`; `--resume CKPT [--days N]` continues; defaults `--release-dead 1 --overlay 0`. Use a frozen build from 311edfc or later (runbook). |
| `god-train research-batch` | presets x arms x seeds as parallel processes, resumable: `research-batch --out DIR --presets C1,C3 --seeds 900001-900003 --days 300 --workers 3 [--arms normal,hdr] [--matrix FILE] [--dry-run 1] [--list-presets]`. |
| `god-train research-compare` | cross-run comparison tables of a batch (population, births and deaths, lines, cohorts, archetype shares, newborn personality and phenotype, observed strategy, production, territory, learning, resources, food/tools/crops, cost): `research-compare --batch DIR`. research-batch also writes them. |
| `god-train research-replay` | detailed recording from a day-boundary checkpoint, day-end hashes compared: `research-replay --from CKPT --days 2 --out rec.json [--every 20] [--compact 1] [--max-mb 400]`. |
| `god-train research-summary` | cohort, generation, lineage, personality, production, territory, stability and learning tables: `research-summary --run DIR [--cohort-days 50] [--out DIR]`. |
| `god-train longrun-probe` | id rates, state sizes, mind-map sizes, save sizes: `longrun-probe --scenario developed3,stock:2 --days 30`; `--checkpoint FILE` probes a checkpoint; `--pad-minds N` tests the save limit. |
| `god-train chain-bound` | the physical food-chain upper bound from the catalogue: `chain-bound --forage-measured 2.241 --forage-finite 0.963 [--parts 1] [--seeds 900001-900003] [--horizon 30] [--work 600] [--scenario ...]`. |
| `--memo-check 1` | any heuristic run: recompute every memo hit, index answer, roster, mind hash and lookup by the original code; throws on a difference (R143). |
| `--release-dead N` | release a dead person's working state N >= 1 days after death (0 = off). Off in ordinary runs, tests and pins; 1 in research (R144). |
| `--overlay 0\|1` | 0 drops the UN6 overlay stores; heuristic policy only (refused otherwise). 1 in ordinary runs; 0 in research (R145). |
| `--p3 MASK` | Phase 3 switch mask (hex). Bits 0-3 R132/R133 (CropRoute, SeedFetch, NestedMakes, BetterTools; default `0xf`); 4 CropDemand, 5 GrowFrame, 6 CropChains, 7 FoodAhead, 8 WaterCarry, 9 StoreVisible, 10 ToolSelect, 11 RipeCleared, 12 PlotOccupied, 13 TendWorth, 14 FieldReach, 15 ChainOdds, 16 FieldBinTake, 17 ToldStations, 18 PartialTake, 19 ToolLife, 20 LevelPlans, 21 DepositTold, 22 DepositFood. **P3Kept `0x3bfccf`** = bits 0-3, 6, 7, 10-17, 19-21 (the six retired bits 4, 5, 8, 9, 18, 22 off). Everything above `0xf` is default off. Bit 23 `0x800000` BreadPlan (4 Dec evening, D7): research switch, default off, not in P' (e.g. `--p3 0x80000f`, with PartialTake `0x84000f`). |
| `--food-mode forage\|produce` | `forage` is arm F: food from foraging only (R137). |
| `--phase3-obs 1` | the Phase 3 observer (food-work ticks, nutrition produced/eaten/spoiled, water, tools, crops, building use); in `heuristic` and `research`. |
| `farms:N` (scenario) | N more farms per developed faction, e.g. `--scenario developed3,stock:2,farms:4`; absent = unchanged (R140). Label results `farms:4`. |
| `founders:N` (scenario) | N founders per developed settlement instead of 15 (buildings not scaled), e.g. `developed,stock:2,founders:40` for 1,200. |
| `god-train health` | one-screen PASS/FAIL health check (determinism, save/load, `--memo-check`, release/overlay equivalence, invariants every day end, vital signs), exit 0 on pass, about 70-120 s: `powershell -NoProfile -ExecutionPolicy Bypass -File AgentScripts/sim-health.ps1 [-Out out/health] [-Size normal\|tiny] [-NoBuild]` (builds god-train Release first; table also in `<Out>/health.md` and `health.json`). Redirect output to a file; do not pipe into `Select-Object -First N`. Worlds with `--tribes 1` fail the invariants on day 1 (harness, footer note). Run it after every merge. |
| `god-train research-export` | one compact history JSON per research run for the viewer's History tab: `research-export --run <run dir> --name KEY --label "..." --build "B2 ..." --js 1 --out LocalData/demo_2026-12-04/history/KEY.json`; `--recording eN.json` writes lineage rows for a replay's persons. Details in `tools/replay-viewer/README.md`. |
| replay viewer | launch entry `replay-review` (port 8766, serves the `wt-lrs` root; `.claude/launch.json` is in the parent folder `RhytmDrama`, outside the repo), then open `/tools/replay-viewer/index.html`; History tab and era replays read `LocalData/demo_2026-12-04/manifest.js`. The History tab's "compare with" control draws a second run dashed on the population, made-food share and crafted-goods panels (a B5 run preselects its "before" run). |
| frozen build B5 | `out/d28/frozen-fe37b5e/god-train.exe` (set C, code hash `1c3c9f61b054e4f7de194bf1ec7aa7e2`, not committed). Continue the B5 runs: `research --resume out/d28/b5-setc/<C2-s900002\|C1-s900001>/checkpoints/<last> --days 1000 --out <dir>` (last checkpoints day 800 and day 700; a checkpoint refuses another code hash, R147). |
| Unity player | `GodOfTheIsland.exe -replay <path>` / `-replaydir DIR` / `-live [developed3\|wilderness\|small] [-seed N]`; headless checks `-batchmode -nographics -replay <path> -replaysmoke [N]` and `-batchmode -nographics -live developed3 -livesmoke 1200` (prints the state hash to compare with god-train). The player built on 4 Dec is `Builds\d28-liveview\GodOfTheIsland.exe` in `wt-lrs-d28-unity` (not committed); a rebuild with the how-to's command writes `Builds/Windows/GodOfTheIsland.exe`. Build and smoke commands and expected hashes: `docs/unification/UNITY_LIVE_VIEW.md`. Agents never run the player windowed (CLAUDE.md). |

### Worktrees and branches left behind

All five branches are merged into `unity/poc` (checked with `git merge-base --is-ancestor` at ac0ae7e, before the PENDING streams finished; the planner and long-run worktrees may carry newer unmerged work after that). `wt-lrs` itself is on `unity/poc` (integration). Remove the worktrees when convenient (`git worktree remove`); keep the branches. `wt-lrs-d28-unity` holds the built player and the untracked `.meta` files: decide on those before removing it.

| worktree | branch |
|---|---|
| `wt-lrs-d28-perf` | `d28-perf` (merged; at 3fc0e68) |
| `wt-lrs-d28-phase3` | `d28-phase3` (merged; at fe37b5e) |
| `wt-lrs-d28-longrun` | `d28-longrun` (merged; at fe37b5e) |
| `wt-lrs-d28-unity` | `d28-unity` (merged; at ac0ae7e; holds `Builds\d28-liveview\`, not committed) |
| `wt-lrs-d28-docs` | `d28-docs` (this hand-over; merged by the lead) |

Untracked stray files at the `wt-lrs` root that must never be committed: `CommunalStore.cs`, `Employment.cs` and an empty `HeuristicPolicy.Make.cs` (0 bytes, created 4 Dec 10:16 by an agent; safe to delete, left in place).

### Acceptance and handover (owner D28.8)

**1. Before/after performance** (`D28_PERF_OPTIMISATION.md` "Final idle-machine benchmark (A6)", `d28/a6_compare.csv`). Steady s/day, minimal mode, seed 900001, idle machine, one process at a time, final code 575d72e against the WP1 binary 5a40644 rerun on the same machine straight after. Speedups are like for like. The research configuration (`--release-dead 1 --overlay 0`) is the default of `research`. **The batch 1-3 timings and `b3_estimate_30k.md` were taken on a shared or loaded machine and are superseded by this table.**

| size (living mean) | WP1 recorded (lightly loaded) | WP1 binary rerun, idle | final minimal, idle | speedup | final research, idle | speedup |
|---|---|---|---|---|---|---|
| 12 (13) | 0.425 | 0.443 | 0.328 | 1.35x | same as minimal | |
| 72 (78) | 2.143 | 2.342 | 1.131 | 2.07x | 0.896 | 2.61x |
| 225 (228) | 7.295 | 7.862 | 2.764 | 2.84x | same as minimal | |
| 450 (451) | 15.275 | 16.553 | 5.506 | 3.01x | 5.162 | 3.21x |
| 600 (600) | 19.120 | 20.642 | 7.174 | 2.88x | 6.746 | 3.06x |
| 1,200 (1,200) | 36.353 | 39.814 | 14.352 | 2.77x | 13.166 | 3.02x |

- Person-ticks per second at 1,200: 35,377 (WP1 idle rerun) -> 89,820 (minimal) / 98,451 (research). Allocation at 1,200: 364.9 -> 121.1 MB/day. State hash at 1,200: 2,889 -> 209 ms. Final minimal hashes equal WP1 at all six sizes.
- WP1's own figures came out 4-9% faster than the idle rerun of the same binary (the machine was slower on the day), so the like-for-like ratios are the robust figures.

**2. Memory scaling over population and duration**

| measure | before | after | source |
|---|---|---|---|
| live heap at the end of a short fixed-size run, 72 / 450 / 1,200 people | 58.7 / 241.7 / 604.3 MB (WP1 idle rerun) | 21.4 / 47.8 / 97.0 MB (research, idle) | A6 table |
| live heap per ever-lived person | 0.49-0.51 MB (WP1; build B1) | 0.06-0.09 MB with the dead retained (sparse maps, build B2); 1.73 KB per released dead (tombstone) | PERF_BASELINE 6; LONG_EXPERIMENTS 2 and 5; A6 history probe |
| 1,000 days, C2 seed 900002, like for like | B2, dead retained: live heap 87 / 166 / 239 / 427 MB at days 100 / 300 / 500 / 1,000; working set 561 MB; checkpoints 99-112 MB | B3, dead released after 1 day, overlay off: 53 / 54 / 53 / 55 MB; working set 170 MB; checkpoints 8.8-9.4 MB | LONG_EXPERIMENTS 3, like-for-like |
| 3,000 days, dead retained (B2) | live heap 943 MB, peak working set 1,166 MB, checkpoint 181 MB at day 3,000 (14,153 persons ever) | (flat with release, as above) | LONG_EXPERIMENTS 5 |
| 30,000 days at 1,200 living (estimate) | dead retained: 38 GB heap, 6.8 GB gz checkpoint | released: 1.1 GB heap, 105 MB gz | A6 estimates |
| save limit | the JSON string save threw at about 3,400 minds | streaming checkpoint | LONGRUN_AUDIT 7 (T3) |

Time per day follows the living, not history: on the 3,000-day run s/day fell from 6.5 (days 1-250, 426 living) to 2.7 (days 2,501-3,000, 228 living) while persons ever rose 7.6-fold (LONG_EXPERIMENTS 5); 300,000 padded dead add 17% s/day to a 72-person day (5.9e-7 s/day each), about 1.5% of a 30,000-day run at 1,200 living (A6 history probe).

**3. Determinism and save/load equivalence**
- Bench hashes: the six WP1 minimal-mode hashes are unchanged after every batch and at the final code (A6); set C then moved five of six (new references in R158). Instrumentation is hash-neutral (WP1: 40 of 40 saves reloaded equal).
- Pins: D18 (three) and the D27 scenario pin unchanged by the D28 work; the set C physics change (D29) then moved `--hq 0`, the D27 pin and the C1 day-end hashes in one recorded re-pin (R158). The evening's invariant fixes, the `Carried` rename and the God.World move changed no pin or hash.
- Health: `god-train health` PASS at `unity/poc` before and after set C (lead).
- `--memo-check 1` runs equal unchecked runs, with every Phase 3 switch on (`D28MemoTests`, R143).
- Resume: a 100-day developed3 run interrupted and resumed in a fresh process equals the uninterrupted run at all 100 day-end hashes and in every deterministic file; a run inside a batch equals the run alone; replay day-end hashes equal the run's (LONGRUN_AUDIT 8-9).
- Release of the dead and overlay-off (A1, A2): 15 lockstep test cases; 300 days on developed3, wilderness and C3 with live hashes equal on 300/300 day ends and five output files byte-identical (`d28/b3_release_evidence.md`); at 1,000 days B3 (release, overlay off) against B2 (retained, overlay on): population_daily, stats, stats_long, events_daily and lineage byte-equal through day 1,000 (LONG_EXPERIMENTS 3). B4's default runs reproduce B2's files over 300 days (LONG_EXPERIMENTS 4).
- Day-3 investigation (R151): a planner batch 2 line changed a transient step cost outside its switch; outputs stayed byte-identical; fixed in e46a56b; after the fix 0 of 60 day ends differ from B1 on C1 and wilderness (PERF_OPTIMISATION "Day-3 hash investigation"). Runs on builds B2-B4 are valid simulations; their full-state hashes on such days are not comparable with B1's.

**4. Longest completed simulation:** **3,000 days**: C2 (developed3 + archetypes), seed 900002, build B2 (dead retained, overlay on); 118 generations, 14,153 persons ever lived, 216 living at the end, no extinction, 3.80 h wall, peak working set 1.17 GB (LONG_EXPERIMENTS 3 and 5). Before D28 the longest was 300 days.

**5. Long-term population, economy and lineage results** (`D28_LONG_EXPERIMENTS.md`; builds labelled B1-B4 there and never pooled silently; hand-written heuristic, nothing learned or evolved; at most two seeds per arm, one run at 3,000 days):
- **Population:** every world peaks around day 60, falls back by day 120 and plateaus; no run went extinct (12 runs to 300 days, 5 to 1,000, 1 to 3,000). The plateaus drift down slowly: C1 lost 17% and 25% over days 300-1,000 (falling births); the 3,000-day C2 run went 437 -> 345 -> 236 -> 216 living at days 300 / 1,000 / 2,000 / 3,000. Finite forage (C3) holds at 52-148 living for 900 days with starvation continuing. Cause of the slow decline not identified.
- **Economy:** production collapses over generations and people revert to foraging. Crafted units per living person per 10 days in C1 fall from 0.24 (days 1-100) to 0.01 (days 901-1,000); made food is 0% of nutrition by day 300 in every run; no crop is planted after day 120; no tool wears out; territory is frozen from about day 30. In the 3,000-day run crafted units fall from 585 per 100 days to 1-7 per 100 days for the last 2,500 days. With infinite forage, foraging alone sustains the plateau.
- **Planner arm** (B4, `--p3 0x3bfccf`, C1, 2 seeds x 300 days): more alive at day 60 on both seeds (+20, +10), but the lead does not persist (+12 and -12 at day 300); production is somewhat higher late but kinds of goods still fall from 23-24 to 6-7 per 100 days; made food 0% by day 300 in both arms.
- **Personality and behaviour:** assigned archetype shares among the living return to about thirds (dove 40-42% at day 10 -> 30-34% by day 1,000) because every newborn's label is a fresh draw: differential survival of label holders, not inheritance. Observed behaviour follows the assigned label (hawks classed aggressive 8-43% across runs, doves 1-5%). In the 3,000-day run wound deaths fall to 0-3 per 100 days after day 900 while hawks stay about a third: one trajectory, cause not investigated.
- **Lineage and inheritance:** founder lines with living descendants at day 1,000: C1 79-84%, C2 57%, C6 25%, C3 11%; one founder line covers 99-100% of the living in four of five 1,000-day runs (common-ancestor effect of descent through either parent). Inherited newborn health falls in every run (32-57 points by day 1,000) and levels off at about 490-530 in the 3,000-day run; not tested whether mutation, selection or the genome code. Lifetime learning is mostly "told" (75-85%), own discovery 1-3% (C3 17%).

**6. Autonomous catalogue coverage** (ROW_STATUS regenerated from the default arm B, `developed3,stock:2`, 10 seeds x 30 days): objects autonomous on some seed 39 (D27 C5 run: 29), buildings 15 (13); P' gives 37 and 13. Definitions unchanged at 130 objects and 46 buildings (no catalogue rows added). By the building-use observer, 36 building types are used in B and in P' (plain, infinite forage); never used in any final run (7 of 46): Well BLD-010, Charcoal Kiln BLD-014, Lime Kiln BLD-016, Micro Brewery BLD-018, Helm Smithy BLD-035, Stone workshop BLD-057, Road BLD-063 (`D28_PHASE3_RESULTS.md` section 6). Over generations coverage falls: kinds of goods made per 100 days drop from 17-24 to 3-10 by day 300 and to 3 by day 1,000 (LONG_EXPERIMENTS 1-2). The 3 Dec blocked rows are unchanged.

**7. Remaining physical mechanics and heuristic blockers**
- **Central open problem:** the developed economy does not sustain itself across generations. After the founders, production stops and the population forages (item 5). Hypotheses to test, not conclusions: recipe and station knowledge does not reach later generations in usable form; tools are not replaced; crops are not replanted; the chains do not pay against infinite forage (R139).
- Physical (owner): food-chain numbers (R139: set C applied by D29; flour bread now 1.47x infinite forage at 1 portion, 6.25x at 6; the economy still does not complete the chain); made food never spoils (R134); land turnover in long runs (R148); building level not in the percept (R135); store shows 3 wares (R138, owner "Not yet"); the 3 Dec blocked rows (sea and vehicles, fish capture, draught, alarm and information, arrows).
- Gate (ruling needed): the legality mask tests a TAKE against the whole lot, so a partial take of a merged lot heavier than a carry is masked; harvests stay in field bins.
- Heuristic (`D28_PHASE3_RESULTS.md` section 9): the P' bundle loses survival in finite forage (bisect, ChainOdds first); the bread chain never completes in P'; mine collection needs operating food in the mine's store (DepositFood retired; its no-overfeeding fix not re-measured); iron tools are wanted by people who do not know the deposit; scythe, shovel and iron paddle need iron bars; only strong beer pays among level recipes and nobody upgrades a brewery for it; no tool wears out, even in 3,000 days; the trait-scale mismatch (R146).
- Performance: planner residue (`AddMake`, `GoodValueCore`, `InputCostCore`), perception, path reuse; `Path.RemoveAt(0)` and tombstone slimming need a save-format change.

**8. Estimated runtime for a 30,000-day simulation** (`D28_PERF_OPTIMISATION.md` "30,000-day estimates (idle)", `d28/a6_estimate_30k.csv`). Method: a fixed living population L; ever-lived E = L x D / 60 (lifespan about 60 days); sim time = D x s/day(L) + per-tombstone slope x E(D) / 2 x D, with the idle research-configuration s/day; one checkpoint every 100 days (hash + save, growing with E); checkpoint size = characters x 0.045; one process, one core.

| living L | s/day (research, idle) | ever lived at day 30,000 | total wall, dead released (research default) | heap / state hash / checkpoint at day 30,000 | dead retained (minimal, idle): sim time, heap, checkpoint, one save |
|---|---|---|---|---|---|
| 72 | 0.90 | 38,850 | 8 h (0.3 days) | 0.1 GB / 0.3 s / 7 MB gz | 9 h; 2 GB; 0.4 GB gz; about 1 min |
| 450 | 5.16 | 225,450 | 44 h (1.8 days) | 0.4 GB / 1.7 s / 40 MB gz | 46 h; 14 GB; 2.6 GB gz; about 8 min |
| 600 | 6.75 | 300,000 | 57 h (2.4 days) | 0.6 GB / 2.3 s / 52 MB gz | 60 h; 19 GB; 3.4 GB gz; about 11 min |
| 1,200 | 13.17 | 600,000 | 112 h (4.7 days) | 1.1 GB / 4.6 s / 105 MB gz | 120 h; 38 GB; 6.8 GB gz; about 23 min |

- Against WP1's 303 h at 1,200 living (the same binary measured idle would give about 332 h), the final code needs 112 h: about 3x. With the dead retained the tick is now only about 8% slower, but memory and checkpoints break at 450 and above; release of the dead is what makes 30,000 days practical. The retained save figures are a linear extrapolation from saves of at most 1 G characters.
- Real runs do not hold L fixed: the long runs plateau at 200-500 living (item 5), i.e. roughly 25-55 h for 30,000 days at the idle research rates.

**9. Event-driven processing and exact batching (A7):** not recommended as the next architectural step. Per-tick work outside decisions is about 3.4% of a day at 450 (needs 0.9%, body 0.8%); crops and resources are already event-like; with release on there is no dead-person work left. The gain is bounded at about 3-4% for weeks of work and high pin risk. The scaling cost is inside decisions: planner, perception and path search, which can be cut exactly with memos, indexes and stamps under `--memo-check` (`D28_PERF_OPTIMISATION.md` items 4-5).

**10. WP6 readiness checklist for neural work** (`D28_EVOLUTION_AUDIT.md` section 7, updated with D28 results)

| gate | status at 4 Dec | evidence |
|---|---|---|
| Heuristic reference accepted (D21.3, D14.4) | not met | `H1_H2_H3` failing; the productive economy does not out-feed foraging and does not survive the founders (item 5); 7 building types never used |
| Obs v2 / Act v2 covering the gap list | not met | design head 32 options (R126; the audit says 33); 64 of 122 recipes visible in Obs; no recipe or site referent |
| Trait scale consistent | not met | R146, owner question |
| 1,000-day runs complete | **met** | five 1,000-day runs and one 3,000-day run, no extinction (LONG_EXPERIMENTS 2-3) |
| Resumable checkpoints and deterministic continuation | met | item 3 |
| Throughput: 1,000 days in hours | met | idle research rates 0.25-3.7 h per 1,000 days at 72-1,200 living (A6) |
| Dead-state retention bounded | met in research mode | release of the dead (R144); flat heap over 1,000 days (B3) |
| Compact lineage records once per person | met | lineage B and D records |
| Heritable per-person policy parameters | not met | audit section 5; E1 proposed |
| Genetics deterministic, seeded, hashed | met | audit |
| Honest brain labelling | met | audit; all D28 reports |
| Knowledge capacity | at risk | 128 recipe bits for 122 recipes |

### Owner questions to raise (defaults in force until answered)

1. **[5 Dec: side question (a) settled by D30, explicit servings and no compounding, R161; (b) still open.]** **Food-chain physics (R139): ANSWERED by D29, set C applied (see "Set C batch" above). Still open: should portions compound (bread -> ration), and land (8 plots for about 225 founders; `farms:N` exists, R140). Original question, for the record:** Apply candidate set A (made bread and meat nutrition x1.5), B (A + crop and bakery tool savings doubled), C (bread 800, tended wheat 6 a plot, recipe labour halved) or D (C + carry x2 + tools doubled), or keep set 0? Each set probably moves the D18/D27 pins. The long runs make this the central question: the developed economy does not sustain itself across generations. *Default: set 0, nothing applied; the 6-portion runner default stays (R149).* Side questions: (a) should portions compound (bread -> ration turns 1 portion into 6; snack and meal already lose nutrition at 6 portions)? *Default: unchanged.* (b) developed3 has 8 field plots for about 225 founders, enough bread for about 40-57 people at 6 portions: intended? *Default: unchanged; `farms:N` exists as a labelled scenario option (R140).*
2. **[5 Dec: SETTLED by D30: the carry-sized TAKE is approved and is the runner default, `--take-mask carry`.]** **Take legality: now the FIRST question to raise (4 Dec evening, after BreadPlan).** With the knowledge and worth blocks opened by BreadPlan (`--p3 0x80000f`, farms:4, seed 900004, agent report), 285 wheat takes were planned and only 15 submitted: every wheat lot was too heavy to lift whole on 427 person-ticks at a field bin, liftable on 6; with the brain-side PartialTake added, takes reach 5/5 seeds but only 1/5 bakes. The mask is now the hard block on the bread chain. May the motor's legality mask test a carry-sized TAKE instead of the whole lot? Not physics, but it changes a gate every brain sees, and it blocks wheat leaving field bins. *Default: unchanged; the brain-side PartialTake switch stays retired.* **Measured evidence under set C** (planner agent report, "Set C diagnosis"): on farms:4 field-bin wheat lots exceed carry from about day 8 (14-18 units, weight 28-36, against carry 12); in P' people with a planned wheat take stood at a field bin holding wheat on 199 person-ticks and the whole-lot mask forbade the take on all 199 (only 2 of 103 planned takes submitted). In the default arm B the chain stops earlier (bakery, water vessel, recipe knowledge), so the ruling alone would not make B bake; the diagnosis ranked a brain-side water-step fix first, and BreadPlan then tried it and found this ruling the next hard block (above). PartialTake was never exercised in these runs (neither proven nor disproven).
3. **Release of the dead everywhere.** Turn `--release-dead` on for ordinary runs, tests and pins, in one recorded re-pin batch? *Default: research mode only (R144).*
4. **Trait scale.** Map the -100..100 traits to 0..1000 for the heuristic personality, need multipliers and neural temperature? Moves every pin and changes who people are. *Default: not fixed (R146); no claim of inherited personality.*
5. **Heritable personality and the first evolution experiment.** Run E1 "heritable heuristic temperament" (personality from the genotype, no keyed draw, a null-control arm, 10 seeds x 1,000 days; 1,000-day runs now work) once question 4 is answered? Keep Darwinian inheritance (nothing learned written back; Lamarckian only as a labelled arm) as the default? *Default: E1 not run; Darwinian.* The audit's other questions (body phenotypes unused, neural parameter shape, mutation rate 40 per 10k, a cost of thinking) are in `D28_EVOLUTION_AUDIT.md` section 9 with defaults.
6. **Land turnover** in long runs: expiry of ordinary sites, decay of buildings, decay of durable ground goods? Territory is frozen from about day 30 to day 3,000. *Default: none; nothing proposed (R148).*
7. **Overlay outside research mode.** Turn the inert overlay off for all heuristic-only runs? *Default: on outside research mode; always on for mixed and trained brains (R145).*
8. **[5 Dec: settled by D30 WP1: made food spoils after its catalogue keep days under the default; numbers provisional.]** **Made food never spoils** (bread, meat, cooked fish, beer, wheat, flour keep for ever; forage spoils in 1-10 days). Intended? *Default: unchanged (R134).*
9. **Building levels not in the percept.** *Default: unchanged; the LevelPlans switch learns a level from the station's answer (R135).*
10. **Never-used building types** (seven in the final runs: Well, Charcoal Kiln, Lime Kiln, Micro Brewery, Helm Smithy, Stone workshop, Road): accept as mechanical-only for now, or prioritise their use? *Default: no change; they stay mechanical rows awaiting Phase 3.*
11. **Carried over from 3 Dec:**
    - (a) **[5 Dec: replaced by the 5 Dec questions 4 and 5; no retirement.]** retirements of the sun marker, gamekeeper's hut and ranger's hut. *Default: not retired.*
    - (b) `stock:N` endowments in developed scenarios. *Default: kept; smelting is still from endowed ore.*
    - (c) lifescale (founders die by about day 64; long-run lifespans 40-71 days). *Default: unchanged.*
    - (d) finite-forage collapse of developed worlds (C3: about 90-100 alive after 30 days, 52-148 for 900 days). *Default: flags unchanged.*
    - (e) provisional values (cattle, cover, vantage, practice, Energy, workbook-TBD costs, water container and farm numbers). *Default: in force.*
    - (f) store visibility: owner answered "Not yet" on 3 Dec; `Percept.StoreShows = 3` stays (R138). Not reopened.
    - The 3 Dec question 5 (more planning for the heuristic) was answered by D28 WP4.
12. **[5 Dec: settled by D30 and R161: 2 cooked fish or 2 meat -> 1 ration.]** **Ration side effect of set C.** A ration (1030) now has less nutrition than the bread it is made from (part of question 1's compounding side question). *Default: unchanged.*
13. **Unity live view (new 4 Dec evening; lead's/owner's call):** (a) incremental GC off gave +13% ticks/s in the headless player but may cause frame hitches that headless runs cannot measure. *Default: incremental GC stays on.* (b) Install the IL2CPP module and try an IL2CPP player (not tried; module not installed). *Default: Mono.* (c) Commit the about 100 Unity-generated `.meta` files for existing Sim/Tests files that are untracked in `wt-lrs-d28-unity` (`unity/poc` lacks them)? *Default: not committed.* (d) First windowed run by the owner with the first-minute checks in `docs/unification/UNITY_LIVE_VIEW.md`; nobody has run the windowed player or clicked the menu buttons by hand.

### Recommended next steps (keep the D21 phase order; finish existing work before new scope; neural training stays paused)

Steps 1-5 take in the evening's set C diagnosis, the BreadPlan attempt and the B5 long runs (all agent reports).

0. **Start of the next run:** `git log --oneline 1a63286..unity/poc` to see the evening's work; `AgentScripts/sim-health.ps1` (must PASS) before anything else; the owner tries the windowed player with the first-minute checks in `docs/unification/UNITY_LIVE_VIEW.md` (agents never run it windowed). Fix the one-tribe harness: a `--tribes 1` world removes the second faction at tick 0 without a death cause, so `SimInvariants` fails on day 1 (health footer note; harness change, check that no pin moves).
1. **Owner ruling on the carry-sized TAKE (question 2), first.** With BreadPlan opening the knowledge and worth links, the whole-lot TAKE mask is the hard block (285 wheat takes planned, 15 submitted; lots too heavy on 427 person-ticks, liftable on 6; `D28_PHASE3_RESULTS.md` D7). If the owner allows a carry-sized take, apply it as one recorded mechanics batch (it changes a gate every brain sees: re-pin, R151 check), then re-measure B, B+BreadPlan and P' on farms:4. Do not tune the heuristic around the mask meanwhile.
2. **Bounded intermediate worth (brain-side, behind a switch, default off).** BreadPlan's one-level worth made every chain input carry the bread's worth, so labour went to charcoal, clay and logs (Make Charcoal 1,011 station steps, 3 completed) and survival and births fell. Next candidate (not tried): value an intermediate only while one of the person's own plans needs it. Then the score gap (bread lost as a top-6 candidate 8,513 times, mean gap 283). Fixtures and the R151 every-day hash check as for BreadPlan.
3. **Continue the B5 runs and measure set C properly.** Resume C2 900002 from day 800 and C1 900001 from day 700 to 1,000 days with the frozen B5 (`out/d28/frozen-fe37b5e`; commands table). Then a multi-seed before/after on one build pair (the same build with and without set C, or set C against the build just before it; at least 3 seeds per preset), because the 300-day comparison used one seed per preset and different builds (B3/B4 against B5), so no difference there can be attributed to set C.
4. **Earlier step 1, for the record (set C diagnosis D5, before BreadPlan):** set C makes a completed flour-bread chain pay 6.25x infinite forage, but no arm completes it; the per-switch runs under set C are done (no switch or combination qualifies). (a) **Brain change first** (BreadPlan tried this; result above): make the water step of the bread chain plannable for a person who already holds wheat (WaterCarry begins this; then the vessel/clay stall and the score gap of about 300 to Relieve and Crop); in the default arm, bakery reachability (63% of B's infeasibility) and the water-vessel depth rule; Flour's zero goal value (why 1110 is never used). New behaviour goes behind a switch, default off, with fixtures and the R151 every-day hash check. (b) **Then the owner's carry-sized TAKE ruling (question 2)**, the certain next block: field-bin lots exceed carry from about day 8 on farms:4 and the whole-lot mask forbade every take measured in P'. Re-test PartialTake once a bread plan actually reaches a take (it was never exercised). (c) Trace the exact first differing tick of arm F under set C if F is to stay the forage-only reference (its valuation reads the set C catalogue). Earlier wording (before the diagnosis): **The carry-sized TAKE ruling (question 2) is now the gating item.** Older wording: **Owner answers first: food-chain physics (question 1, R139) and the carry-sized TAKE ruling (question 2).** The long runs show the developed economy does not sustain itself across generations; that is the central open problem for "a competent reference economy", and both answers decide whether the food chain can pay and run. Do not tune the heuristic around them.
5. **Find out why production collapses after the founders.** Test, one at a time and with the research runner's observers (`--phase3-obs 1 --time-budget 1`), the hypotheses: (a) recipe and station-location knowledge does not reach later generations in usable form (learning is mostly "told"; check what newborns know of stations and recipes at adulthood against the founders); (b) tools are not replaced (none wears out, none is remade); (c) crops are not replanted (none after day 120; on B5 under set C none after day 300); (d) the chains simply do not pay against infinite forage. These are hypotheses, not conclusions; the set C diagnosis adds one for the founders themselves: in the default arm nobody ever gets the bread chain to a take (bakery unknown or unreachable, water vessel, recipe). Then the Phase 3 items of `D28_PHASE3_RESULTS.md` section 10: FieldBinTake with the take ruling and bread on `farms:4` (under set C its takes move wheat to the ground or keep it carried, not to a bakery); bisect the P' finite-forage loss (ChainOdds first); re-measure DepositFood with the no-overfeeding fix. Any switch turned on by default moves the pins: one recorded re-pin batch, and the R151 every-day hash check for everything claimed off.
6. **Next 1,000-day matrix** (long-run agent's recommendation as relayed by the lead): a frozen build on set C (fe37b5e or later; B5 or newer, labelled); results on B1-B4 are old physics and are not pooled with set C runs; presets C1, C2, C3, C6 and C1 with `--p3 0x3bfccf`; seeds 900001-900003; research defaults (release + overlay off), `--phase3-obs 1`; label the build (R147). Run it after steps 1-3: the B5 runs made no bread or flour in 300-800 days, so a matrix on B5 alone would mostly repeat that. Three seeds separate arm effects from seed noise better than the two used so far.
7. **Exact decision-path optimisation** as the next performance step (planner residue, perception encoding, path reuse) under `--memo-check 1`, with the R152 targeted set. Not event-driven processing or batching (A7).
8. **Phase 2 close-out** only on the owner's answers (retirements, blocked rows); then Phase 3 continues (levels, tools, smelting from mined ore, natural founding benchmark).
9. **Trait-scale fix and the heritable-parameter experiment E1** only after an owner decision (questions 4-5), reported as evolution of the parameters of a hand-written policy, nothing more. Neural training stays paused; Phase 4 waits for the readiness gates above.
10. **Unity live view follow-ups** after the owner's first windowed run: the decisions in question 13 (incremental GC, IL2CPP, `.meta` files); recordings without store contents, founder age/life stage or goals; trees not culled under buildings; live mode on research defaults (release, overlay off) as an option. Keep `LiveRunEquivalenceTests` green on every merge (R157): it is the proof that the view runs the real sim.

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