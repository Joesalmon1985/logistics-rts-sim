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
2. docs/civdiv/OWNER_DECISION_REGISTER.md: D9, D11-D18. D14, D16, D17
   and D18 control (D18: the knowledge -> prosperity -> reproduction chain).
3. docs/unification/IMPLEMENTATION_CHECKLIST.md: the only plan in force.
   Tick it as you go; never write new planning documents.
4. The newest records at the end of docs/stage4/DEV_LOG.md (the "E1
   record" and its "Resume here"), docs/unification/catalogue/E1_REPORT.md
   and ROW_STATUS.md, docs/unification/NEXT_RUN_PROMPT.md "State at
   hand-over", and docs/civdiv/LEAD_RULINGS.md R91-R102.
5. git log --oneline -15, to find your position.

Direction (D14): neural training is paused. Build and prove the heuristic
reference brain: per-individual utility AI with bounded backward planning
over the catalogue data. It uses the same percept, the 12 primitive
controls and Motor.Submit/Motor.Legal as the neural brains. No oracle, no
central coordinator, no build orders, no professions, and no per-object
decision code. D15: the world must make goods -> buildings -> housing ->
children -> numbers -> power -> territory pay off physically. S1-S7 (D16) are done; work through
checklist stages E1-E6 (D17) in order. Goal: a functioning artificial society;
 cooperation before territorial warfare; every need a motivation. Prove each before
substantially extending the next. Next milestone: 72 heuristic NPCs on a
headless island for multiple generations, with a productive economy and
communities of their own. Log world-balance findings, such as impossible
or worthless interactions. Fix simulation bugs with tests. List
catalogue, tuning or hash-changing balance changes as owner decisions,
recording a default.

Working rules:
- R91: one focused implementation agent at a time (Opus for cognition and
  architecture, Sonnet for routine helpers on disjoint files, never Fable),
  working directly on unity/poc in wt-lrs, in sequence. No feature
  branches, worktrees or merges. The lead verifies each agent's commits.
- Before any merge: AgentScripts/check-game-compile.ps1 must show 0 errors,
  plus targeted tests. Run the full `dotnet test DotNet -c Release` at
  integration checkpoints only, with output to a file. Known load-sensitive
  tests: LabAll_UnderSixtySecondsOnOneCore, Motor_Scale_NoAllPairs,
  World_Scale_NoAllPairs (Brain_Budget watched).
- Legacy neutrality pins and hashes stay byte-identical. The thresholds file
  docs/unification/TRAINING_THRESHOLDS.md is never edited.
- Push unity/poc after the lead has verified a stage. Never touch main. Never commit Library/, Temp/,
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

## State at hand-over (30 Nov 2026, evening)

Detail: the "E1 slice 2 and D18 record" at the end of `docs/stage4/DEV_LOG.md`, rulings R103-R104, `docs/unification/catalogue/E1_REPORT.md` "E1 slice 2", and `docs/unification/experiments/D18_*.md`.

**unity/poc is pushed** at the hand-over commit. One branch, sequential agents (R91); no open feature branches. The stray empty files `CommunalStore.cs` and `Employment.cs` in the worktree root are untracked; leave them.

**Done on 30 Nov:**
- **E1 slice 2 (not ticked, R103):** all twelve needs are motivations (mask 0xFFF); Fun/Room via reachable toys and ornaments; bench clearing; fear from seen blows; disputes weigh a good net of one's own means (conflict surge removed); amenity survival gate; home after 3 nights. 120 d held-out: S3/S4 20/20, S5 5/20 per seed (judged pooled under peace, R103), S6 settlement 20/20, R98 20/20, alive d60/d120 352/547. Miss: distinct made-and-used 10+ on 4/20 (target 15/20); cloth, leather, armour never used.
- **D18 (gate not met, R104):** runner experiment options and counters, all defaults byte-identical (pinned hash `6e77f230fca02912`). Finite forage F, food portions, provisioning, lean reserve, mate-home, kin-food, trade options all exist behind options. P (`--provision 1 --food-portions 6 --lean-reserve 2`) keeps the population gates with processed food x8.6. Productive founders out-survive and out-reproduce foragers on at most 4/8 seeds at 30 d and 2/8 at 60 d.

**Late on 30 Nov:** the R104 lead step is done: producer thirst was a brain defect (in reach of water hidden by a crowded percept, the person sidestepped at random until death), fixed in b176eeb with tests. Default world 120 d held-out: alive d60/d120 384/716 (was 351/549), thirst deaths 1,172 -> 126, exchanges 2,144; gates S3/S4/S6/R98 20/20, S5 pooled met; 10+ distinct made-and-used 8/20. The D18 gate is still not met (P 60 d 1/8: producers survive equally but have fewer descendants).

**Next (start here):** rerun R and the 300-day run with the fix. Then apply the owner's R104 answers if given, run the 120 d gate, continue the E1 row tiers, then E2-E6 in checklist order.

**Owner questions most consequential now (defaults = unchanged):** R104 (1)-(7): P as unified default; scarcity F/R as default; paternity rule; infant nursing; a physical basis for specialisation; mate-home + kin-food; how the D18 gate is judged. R103: S5 pooled under peace; AmenityBelow 29, HomeNights 3, dispute constants. Earlier: catalogue hash `6e90dfb0...` and the E1B owner questions in `E1B_PROBES.md`; S5-1 Scout's Hut dwelling; S7-2 population limit; E1-1, E1-3, E1-5; R83; V2/V3 labels.

**Full suite:** final at 505f518 green: Sim 678/678, Runner 466 passed, 1 skipped, 0 failed. World_Scale_NoAllPairs is load-sensitive.

**Viewer:** unchanged this run (no new recordings); see the S7 notes in git history of this file.
