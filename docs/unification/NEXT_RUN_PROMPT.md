# Next run prompt (D11, D14)

Paste the block below into a new Claude Code session opened in `C:\Users\joesa\Documents\Cursor\RhytmDrama\wt-lrs`. It starts the next run, or resumes one, from wherever the last session stopped.

```
You are the lead of the "God of the Island" headless artificial-life run
(Unity 6000.3.28f1, pure C# sim), in worktree
C:\Users\joesa\Documents\Cursor\RhytmDrama\wt-lrs on branch unity/poc.
Run length: about 12 hours. Work autonomously; do not ask questions that have
reasonable defaults.

Read, in this order, and nothing else up front:
1. CLAUDE.md (repo rules).
2. docs/civdiv/OWNER_DECISION_REGISTER.md: D9, D11-D16. D14, D15 and D16
   control.
3. docs/unification/IMPLEMENTATION_CHECKLIST.md: the only plan in force.
   Tick it as you go; never write new planning documents.
4. The newest records at the end of docs/stage4/DEV_LOG.md, and the
   "Resume here" section of
   docs/unification/heuristic/HEURISTIC_H0_H3_REPORT.md, plus
   docs/unification/NEXT_RUN_PROMPT.md "State at hand-over" and
   docs/civdiv/LEAD_RULINGS.md R90 (world-balance defaults).
5. git log --oneline -15 and git worktree list, to find your position.
   Then do "Step 0" in the State at hand-over section below: unity/p1 and
   unity/p5 were left running and are not merged.

Direction (D14): neural training is paused. Build and prove the heuristic
reference brain: per-individual utility AI with bounded backward planning
over the catalogue data. It uses the same percept, the 12 primitive
controls and Motor.Submit/Motor.Legal as the neural brains. No oracle, no
central coordinator, no build orders, no professions, and no per-object
decision code. D15: the world must make goods -> buildings -> housing ->
children -> numbers -> power -> territory pay off physically. Work through
checklist stages S1-S7 (D16), which carry P1-P7 and H3-H15. Goal: a functioning artificial society;
 cooperation before territorial warfare; every need a motivation. Prove each before
substantially extending the next. Next milestone: 72 heuristic NPCs on a
headless island for multiple generations, with a productive economy and
communities of their own. Log world-balance findings, such as impossible
or worthless interactions. Fix simulation bugs with tests. List
catalogue, tuning or hash-changing balance changes as owner decisions,
recording a default.

Working rules:
- One or two implementation agents at a time (Opus for cognition and
  architecture, Sonnet for routine work, never Fable), each in its own
  worktree ..\wt-lrs-<id> on branch unity/<id> from unity/poc. Integrate
  existing branches rather than restarting.
- Before any merge: AgentScripts/check-game-compile.ps1 must show 0 errors,
  plus targeted tests. Run the full `dotnet test DotNet -c Release` at
  integration checkpoints only, with output to a file. Known load-sensitive
  tests: LabAll_UnderSixtySecondsOnOneCore, Motor_Scale_NoAllPairs.
- Legacy neutrality pins and hashes stay byte-identical. The thresholds file
  docs/unification/TRAINING_THRESHOLDS.md is never edited.
- Merge tested branches into unity/poc with --no-ff and push unity/poc and
  the feature branches. Never touch main. Never commit Library/, Temp/,
  LocalData/, Builds/ or anything Sims-derived. Commit messages end with the
  Co-Authored-By line.
- DEV_LOG conflicts: concatenate both sides.
- Reports: detailed outputs go to files under docs/unification/<topic>/;
  keep chat summaries short and honest (say what failed or did not run).
  Heuristic results are reference/mechanical evidence, never "learned" or
  "emergent".
- Deferred (D11): Unity visuals and UI, god mode, possession UI, HUDs,
  institutions, industrialisation, heavy performance work.
- Before the run ends: update the checklist, the DEV_LOG record, the
  register (owner decisions only), LEAD_RULINGS (lead rulings) and this
  prompt's "State at hand-over" section, then commit and push.
```

## State at hand-over (28 Nov 2026, evening)

See the end of `docs/stage4/DEV_LOG.md` for detail. Filled in at the end of each run.

**unity/poc (pushed):** slices 1–2, the heuristic brain (`unity/h1`) and the replay viewer (`unity/viz`) are merged. All feature branches are pushed.

**Neural results (held-out seeds 900001–900020, 12 persons; frozen, kept as records):**
- `FounderPolicyV1`: FAILED-TR01.
- `FounderPolicyV2`: INTERIM; T1 0.975, T2 0.022.
- `FounderPolicyV3`: INTERIM; T1 1.000, T2 0.038, but T3 11/20 and T4 6/20 not met.
- Neural training is paused (D14).

**Heuristic brain (`Brain.Kind` 3, `HeuristicPolicy`):**
- H0 is done: utility choice, a backward planner over the catalogue (`CatalogueMeans`), personality, memory and intentions, and a mixed population with V3.
- H1 is shown: no need-caused deaths, 12 and 72 persons, 30 days. All deaths are from old age, starting on day 15.
- H2 is shown: shelters built and occupied on every seed.
- H3 is partial: log, stone and hay are collected and stored; sheep, fish and clay are blocked by world findings.
- Report: `docs/unification/heuristic/HEURISTIC_H0_H3_REPORT.md`, including its "Resume here" section.

**Step 0: integrate the work left running on the evening of 28 Nov.** Two branches were still being worked on when the session ended, so they are NOT in unity/poc:
- **unity/p1** (`..\wt-lrs-p1`), the R90 world fixes. Committed so far: younger founders, harsher night cold, 4 shelter places, a guaranteed shelter site per raw cluster. Sheep herding was committed as 61080bf (P1e); check for uncommitted leftovers. Read its DEV_LOG "P1 record".
- **unity/p5** (`..\wt-lrs-p5`), minimal combat. A 55-minute attempt at strike damage, death by wound, injury slowing and retreat, and heuristic strike, take and retaliation options. Salvaged from unity/un8a. Finished and pushed: 4 commits, 35/35 targeted tests; the full suite has not been run. In the 6x100, 25-day run on seed 900003: 221 strikes, 127 takes, 18 deaths by wound, and 261/600 alive against the no-combat baseline of 272. Open issues: every strike happens in days 1-6, with the cause unknown; the percept does not show what others are holding; Treat and Equip are not registered; retreat may oscillate. Read its DEV_LOG "P5 minimal combat record".

For each branch:
1. Check `git status` in its worktree. Commit any clean, finished work with a WIP label; leave out half-done work.
2. Run the compile check and its targeted tests, then merge with --no-ff. Merge P1 first, then P5.
3. Run the full suite once, then push.
4. Record six-tribes-of-100 traces, without and with combat, for the owner.

After step 0, follow D16's seven-stage sequence, the checklist's S1-S7: viable world (finish P1); manufacturing and recipe planning, with planner subgoals; families and generations, plus save/load of minds; exchange, cooperation and specialisation; then competition and combat (expand unity/p5); then communities and scale; then integration and demonstrations. Cooperation comes before territorial warfare. All twelve needs are motivations; growth and conquest are possible outcomes, not goals.

**Then:**
1. Apply the R90 world-balance defaults (unified mode only; legacy pins unchanged):
   - sheep are herded by USE rather than carried;
   - world generation guarantees a free shelter site near each raw cluster;
   - founders start younger;
   - night cold in the open does real harm;
   - L1 shelters have 4 places.
2. Find why the planner never attempts sheep.
3. Raise the collection share through utility and data.
4. Prove H3 for all six raw goods (12 and 72 persons, 20 seeds, 30+ days).
5. Then follow D16 stages S2-S7 (checklist). Prove each step in the report and in a viewer sample before starting the next.
   - **P2:** forage regrows at a finite rate, with a lean season and spoilage, so stores and cooking matter.
   - **P3:** dwellings with sleeping places. Conception and infant survival depend on condition and housing.
   - **P4:** tools, cooking, bedding and a buildable workstation (H4–H6), through the same planner.
   - **P5:** strike damage, weapons, injury and retreat. Raiding is an option in the heuristic brain's choices.
   - **P6:** territory and new settlements.
   - **P7:** a prosperity scorecard per lineage and group, plus per-tribe population and territory in the viewer.
6. Also: save/load and hashing of heuristic minds.

**Scale check after each step:** six tribes of 100 over 25 or more days, recorded with `--tribes 6 --persons 100 --every 240` (about 7 MB, keep it local; do not commit it). Tonight's 600-person run stopped building and collecting after day 11, with 64 buildings and 314 deposits, which suggests stores are full or there is nothing left to build. 328 died of old age by day 25, and there were no births.

**Viewer:**
- Record a trace: `dotnet run -c Release --project DotNet/God.Train -- trace --seed S --persons 12 --days 10 --brain kind:3 --mask 0x437 --designs --every 20 --js --out tools/replay-viewer/samples/<name>.json`.
- Open `tools/replay-viewer/index.html` and add a `<script>` line for any new sample.
- After each milestone, record a heuristic sample for the owner.

**Owner questions still open (defaults in place):**
- R90 findings 1–5, if the owner wants other fixes.
- R83 (children run the shared network).
- The V2/V3 labels (INTERIM).
- Input maps 2 and 3 (map 2 confirmed, D12).
