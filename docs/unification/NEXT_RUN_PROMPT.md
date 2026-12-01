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
B. Phase 2, remaining tiers (one catalogue editor at a time; one batch =
   format/generate/validate/report/manifest-status, row-status, re-pin
   once, compile, targeted tests, then the slow legacy neutrality set
   C1, C3, F1Neutrality, M5Neutrality, Demog*, M4LifeCycle, SmokeParity
   (about 1 h, run by the lead in the background) ):
   - T5 food chain, if PHASE2_REPORT has no T5 section;
   - T2 leftovers (pottery/brick sinks, building block) by giving them uses
     in building costs or recipes;
   - T6 code mechanics, each a small Opus design first: container fill and
     pour (jug, wash basin), spoilage slowing (cool chest), ranged strike,
     tool bonus on RecipeWork, information artefacts, alarms;
   - ware-id widening (ledger layout change, Wares_LayoutNeutral) before
     the remaining rows;
   - T7 military, T8 metallurgy and mines (finite deposits) last.
   Phase 2 is done when ROW_STATUS shows every row defined, reachable and
   mechanical, or staged with an owner-accepted reason.
C. Open findings to carry into Phase 3 (do not fix in Phase 2 unless a
   mechanic is wrong):
   - S6 settlement gate 2/20 with HQ mode (was 20/20): check first whether
     the S6 observer's settlement criterion misses HQ-founded settlements.
   - HQ mode costs about 17% of alive at d120 (384 vs 462).
   - Expansion is limited by logs (a woodcutter must stand inside the own
     area).
   - Most activated rows are not made by the heuristic (kilns not built).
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
