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

## State at hand-over (29 Nov 2026, night)

Detail: the S1-S7 and E1 records at the end of `docs/stage4/DEV_LOG.md`, the reports under `docs/unification/heuristic/s1`..`s7/` and `docs/unification/catalogue/`, and rulings R91-R102.

**unity/poc is pushed** (6d159d0 or later). Every stage was built in sequence on this one branch (R91); there are no open feature branches.

**Done on 29 Nov (held-out seeds 900001-900020, 6 tribes of 12, heuristic brain `Brain.Kind` 3):**
- **S1 viable world:** all six raw wares collected and stored, 20/20.
- **S2 manufacturing:** at least 3 made goods made and used on 16/20 seeds. Carry is 12, heavy objects are dragged, shelters have a fixture slot, people remember store contents.
- **S3 families:** conception, infants, care, children learning by watching, save/load of minds.
- **S4 telling and trade:** teaching and telling, voluntary exchange, promises and trust, sharing.
- **S5 housing and conflict:** housing pressure builds dwellings (Scout's Hut row activated); disputes, retaliation, kin and collective defence.
- **S6 new settlements:** crowding drives founding; takes weigh their social cost.
- **S7 long runs:** infants cry from thirst. 300 days persist on 5/5 seeds (760-1,033 alive, generations 15-16), day-150 save/load is hash-equal, P7 scorecard and generated life histories exist.
- **E1 slice 1 (D17.1, partial):**
  - Row status for all 239 workbook rows is in `docs/unification/catalogue/ROW_STATUS.md`, refreshed with `god-train row-status`.
  - Distinct made goods made and used rose from 3.55 to 6.75 per seed.
  - Treat and Equip are registered; take events record the ware; bench-clearing TAKE loops are gone.
  - Tier-1 rows added: meat, hide, wool, cloth, leather, stone pick, light armour; sheep pen, hunter's hut, tannery, weaving mill.

**Next (start here, 30 Nov ~10:00, ~12-hour run): finish E1 slice 2 (R102).** A partial slice 2 was stopped at the owner's request on 29 Nov at 22:21. No slice-2 code is committed. All of its work is in `docs/unification/catalogue/E1B_WIP.patch` (979 lines, made against dd20d3f, applies cleanly to e15e330). It has not been compiled with check-game-compile, tested or gate-run. Read the DEV_LOG "E1 slice 2 record (partial)" and its "Resume here" first.

What the patch does:
- Outdoor relief and fear from a blow.
- Social and Safety relief while sharing a roof.
- Slaughter moved to the hunter's hut.
- Net-of-inputs valuation.
- Default need mask 0xFFF.
- New runner counters.

Its 30-day probe on 8 seeds:
- Bladder, Hygiene, Social and Thirst are relieved on 8 of 8 seeds, and Safety on 5 of 8.
- Fun and Room are relieved on 0 of 8.
- Distinct made goods stayed at 4.75 per seed.
- Mean alive on day 30 fell from 188 to 171.

The raw-meat surplus is measured: leftovers that match no recipe clog the hearths' input bins.

Order for the run:
1. Apply the patch (`git apply docs/unification/catalogue/E1B_WIP.patch`), run the compile check and targeted tests, update the changed pins and counts, and commit.
2. Fix the clogged bench generically: clear other people's leftovers into a store.
3. Find out why toys and ornaments are never made, so that Fun and Room get relief.
4. Make fear rise from seeing a blow nearby, not only from being struck.
5. Recover S6 to 20/20.
6. Run the 120-day gate. Refresh ROW_STATUS and write E1B_NUMBERS.
7. D18 (owner, 29 Nov night; checklist item E1-D18; evidence `docs/unification/experiments/SENSITIVITY_2026-11-29.md`). Do these in this order:
   - Runner experiment options, porting `SENSITIVITY_HOOKS_2026-11-29.patch`, with defaults byte-identical.
   - Counters that separate withdrawals from coercion and follow acquired goods.
   - Finite regenerating forage.
   - Tool and food-chain payoff.
   - Storage and geographical interdependence.
   - The specialisation audit.

   Prove each step with short paired runs on the same seeds, then validate the best configuration over 120-300 days.

   Never implement classes, professions, slavery or fixed strategies. The MVP scope is unchanged.

The slice-2 targets, in full:
1. Unmask all twelve needs (need mask 0xFFF). Make Social, Fun, Hygiene, Bladder, Room and Safety relievable by catalogue objects and buildings, keeping survival gates.
2. Value food net of the food its recipe uses up (cooked fish fell 11,147 -> 284 when meat came in), and fix the raw-meat surplus.
3. Recover the S6 gate to 20/20.
4. Continue the row tiers in the E1 "Resume here" order: weapons and armour valued by conflict experience; reed and seed sources; carrying water in containers; pottery, brick, charcoal and stone workshop.
5. Then E2-E6 in checklist order.

**Sensitivity findings (29 Nov night, D18):** subsistence foragers out-reproduce producers; gear and knowledge give no lasting reproductive advantage; forage does not deplete; trade is rare; mixed personalities raise production by 77% and strikes by about 18 times.

**Known open:**
- Upgrades are rare (3).
- Garments and most furniture are never finished autonomously.
- Promises are rarely kept.
- Concealment (H10) and raids are not built.
- The population grows without a plateau until about day 180.

**Viewer:**
- Recordings are local-only in `tools/replay-viewer/samples/`, excluded through `.git/info/exclude`.
- Record new ones with `--compact 1 --max-mb 30`.
- Newest: `s7_6x12_300d_500004.json` and `s7_6x100_40d_900003.json`, labelled "S7: ".
- Serve them with the RhytmDrama `.claude/launch.json` entry "replay-viewer" (port 8765).
- The S5/S6 recordings are 90-160 MB and may not load.

**Owner questions still open (defaults in place):** the owner questions listed in each stage report and rulings R92-R102. The most consequential:
- the Scout's Hut dwelling (S5-1);
- whether population needs a further limit (S7-2);
- the workbook gaps E1-1 (no reed source), E1-3 (no water to carry for leather) and E1-5 (garments made at the tannery);
- R83 (children run the shared network);
- the V2/V3 labels.
