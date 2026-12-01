# Next run prompt (D19: established economies, 12 hours)

To start the next run, open a new Claude Code session in `C:\Users\joesa\Documents\Cursor\RhytmDrama\wt-lrs` and paste the block below. It is self-contained; the plan in force is the checklist's D19 block, which follows the same order.

```
You are the lead of the "God of the Island" headless artificial-life run
(Unity 6000.3.28f1, pure C# sim) in worktree
C:\Users\joesa\Documents\Cursor\RhytmDrama\wt-lrs on branch unity/poc.
You have about 12 hours. Work autonomously and do not ask questions that have a
reasonable default; record the defaults you choose in LEAD_RULINGS.

GOAL
A functioning prehistoric artificial society. Autonomous individuals develop
productive economies, technological advantages, cooperation, exploitation,
competition and changing communities, eventually about 600 living NPCs held
by economic carrying capacity, never a hard cap. This run's job is to build
established multi-faction economies, make their production chains work, and
show that knowledge and technology pay off in prosperity, survival and
descendants. A few finished, demonstrated improvements beat many partial
systems.

READ FIRST, and nothing else up front:
1. CLAUDE.md.
2. docs/civdiv/OWNER_DECISION_REGISTER.md D19 (the controlling decisions).
   Skim D14-D18 headings only.
3. docs/unification/IMPLEMENTATION_CHECKLIST.md "Established economies ...
   (D19)" block. It is the plan in force: tick it as you go and never write
   another planning document.
4. docs/civdiv/LEAD_RULINGS.md R103-R106.
5. docs/unification/experiments/REVIEW_2026-11-30_2e7b778.md (measured
   blockers), D18_GATE.md "Producer thirst" and "Review at 2e7b778".
6. git log --oneline -10 (HEAD should be the D19 preparation commit or later).

ARCHITECTURE FACTS (checked 30 Nov; verify, don't re-derive)
- Unified heuristic brain: Brain.Kind 3, Assets/God/Sim/Unified/Brain/Heuristic/
  (HeuristicPolicy*.cs, CatalogueMeans.cs). Runner: DotNet/God.Train
  (Heuristic/HeuristicRun.cs holds HRunSpec and the D18 options; Env/UnifiedWorld.cs
  builds the world from GameSetup with Tribes <= 6; Trace/TraceExporter.cs has
  its own TraceOptions, which do NOT yet take the D18 options).
- Island: 61 hexes, of which 30 are land (forest 5, mountain 5, wetland 5,
  pastures 6, fields 6, desert 3); hex edge 60. Faction starts are chosen by
  StartCorners.Pick (Assets/God/Sim/Factions/FactionRules.cs): legal land
  corners touching 3 land hexes, farthest-point sampling, Catan distance
  rule >= 2 (Topo.CornerDistance). D19.14: about 80 land corners; a rough
  search fits 39 settlements (coastal corners count the sea as fishing
  ground), so 30 must fit on every seed. A miss is a placement defect.
  Settlement space allows up to 30 buildings (start with up to 15).
- Functional buildings (ROW_STATUS):
  - collection shelters BLD-002 fish, 005 log, 006 stone, 051 clay,
    052 sheep, 053 hay;
  - BLD-008 Scout's Hut (dwelling);
  - stations 004 Hunter's Hut (raw meat + hide), 054 hearth (cooked fish,
    meat), 055 carpenter (13 recipes incl. tools, toys, chest, cradle),
    058 sheep pen (wool, sheep), 059 tannery (leather, light armour),
    038 weaving mill (cloth).
  Light armour needs 2 cloth + 1 leather; no other near-term sink exists
  for hide, leather or cloth.
- Default pinned hash: 6e77f230fca02912
  (D18_DefaultSpec_ReproducesThePinnedHash). Catalogue hash 6e90dfb0....

CONFIGURATIONS (6 tribes x 12, needmask FFF unless stated)
  G="dotnet DotNet/God.Train/bin/Release/net10.0/god-train.dll"
  W  = wilderness default:  $G heuristic --tribes 6 --needmask FFF
  P  = W --provision 1 --food-portions 6 --lean-reserve 2
  F  = W --forage-stock 10 --forage-regen 6 --lean-days 3 --lean-regen 250
  R  = F + P
  Dn = developed scenario, n factions of 5x15 (WP2 sets the option name;
       proposed --scenario dev:n, and dev:3,prim:3 for mixed)
  Seeds: paired probes 900001-900008; validation 900001-900020;
  scenario development may use 500001-500008. Trace example (from wt-lrs):
  dotnet run -c Release --no-build --project DotNet/God.Train -- trace --seed 900001
    --persons 12 --tribes 6 --days 30 --brain heuristic --mask 0xFFF --every 20
    --compact 1 --max-mb 40 --js --out LocalData/<run>/<name>.json
  Outputs go to LocalData/ or out/ (gitignored). Never commit recordings.

WORK PACKAGES (in order; one implementation agent at a time, R91)

WP0 Lead start (lead, 0:30)
- Build Release, run check-game-compile.ps1 (0 errors), run the pin test.
- Start the D19-0 batch in the background with --workers 8:
  P 120 d on 900001-900020; R 120 d on 900001-900008; W 300 d on
  900001-900005.
- No performance tests while it runs. Read the results at CP-A and decide
  the P default by D19.12: S3/S4/S6/R98 kept, pooled S5 met, alive d120 not
  below W. If P passes, make it the default in WP4's re-pin, not before.

WP1 Evidence plumbing (Sonnet, 1:00, <=1.5M tokens) - checklist D19-1
- Evidence: the trace can't take the D18 options, so P can't be recorded;
  no building-use, goods-movement or tool-productivity counters exist.
- Do:
  - one shared run-spec parser used by `heuristic` and `trace`
    (D18 options now, the scenario option later);
  - counters for goods moved between settlements and between birth tribes
    or factions (lot origin vs deposit/use settlement);
  - building utilisation (uses per building-day, idle buildings, Use:Full
    by station);
  - tool productivity (units per labour or collect tick with and without
    a tool, same person-days);
  - prosperity per household (observer: people sharing a sleeping
    building at night, plus dependants), settlement and maternal lineage.
- Accept: default pin unchanged; new test that the trace hash equals the
  runner hash for P on one seed, 10 d; counters in the JSON.
- Tests: the new hash test plus the D18 option tests.
- Stop/fallback: if over time, drop household prosperity to WP6 (the lead
  computes it from traces).

WP2 Developed starts (Opus, 2:45, <=4M tokens) - checklist D19-2, the run's centrepiece
- Feasibility first: a `god-train scenario-check --seeds ... --factions n`
  command that reports, per seed:
  - legal settlement corners (distance rule, 2-3 adjoining productive land
    hexes, flag node on land), a connected group of 5 per faction;
  - each faction's raw coverage (log, stone, clay, sheep, hay; fish on a
    coast);
  - hexes shared between factions, and edge distances inside and between
    factions.
  Deterministic, with no world change.
- Builder (runner-side setup, using the sim's own placement legality and
  completing buildings instantly before tick 0):
  - per settlement: the central start building, 2 extractors per
    productive adjoining hex (the matching collection shelter), and about
    3 processors chosen so the faction's 5 settlements together hold
    hearth, carpenter, hunter's hut, sheep pen, tannery and weaving mill;
  - the rest flexible: dwellings, plus a second hearth if room;
  - 15 adult founders each, knowing all designs and recipes, with the
    current endowment;
  - no owner, no faction stock, no assigned work.
  Mixed dev/primitive: primitive factions are today's wilderness founders.
- Accept:
  - W byte-identical (pin);
  - scenario-check table for 1/2/3/6 on 900001-900020;
  - D1/D2/D3 built on >= 18/20 seeds;
  - D6 (30 settlements) built on 20/20 seeds, and the per-seed
    corner/hex table reported;
  - D3 30 d on 4 seeds: deterministic repeat, alive d30 >= 90% of start,
    every settlement occupied at d30, chains producing;
  - a D3 30 d recording that opens in the viewer.
- Tests: placement-legality fixture, determinism, no faction stock or
  owner fields set, W pin.
- Stop/fallback: at 2:45, ship the feasibility check plus a builder that
  places the central building and extractors only. Record what is missing.
- CHECKPOINT CP-A (lead, 0:20):
  - verify the commits, compile and targeted tests, push;
  - read the D19-0 results and record the P decision in LEAD_RULINGS.

WP3 Stock-aware economy (Opus, 2:15, <=3.5M tokens) - checklist D19-3
- Evidence: fish spoiled/collected is 89%; Use:Full 6,930; hide 106 made,
  0 used; stored food under 2% of meals; 70k BLD-002 siting searches.
- Do, generically (no recipe-specific rules):
  (a) Collection and make value net of the person's known stock and
      expected use before the ware spoils (spoil times are catalogue
      data). Stop collecting what will rot unused.
  (b) Processing value for goods about to spoil: a recipe whose output
      keeps longer is worth the food it preserves.
  (c) Output-bin flow:
      - a full output bin is a clearing subgoal for anyone who wants the
        station or passes it with room to carry, and the goods go to a
        store with space;
      - make value discounts outputs already in stock beyond known demand;
      - joint outputs (hide with raw meat) are recognised, so a by-product
        doesn't drive or block making.
  (d) A per-person memo of failed site searches per source, so placement
      stops re-searching every decision.
- Accept, paired on D3 60 d (4 seeds) and on W/P 30 d (900001-900008):
  - fish spoiled/collected <= 40%;
  - Use:Full -50%;
  - stored food >= 5% of meals under P;
  - siting findings -80%;
  - alive at the end not below control -3%;
  - distinct made-and-used per seed up.
- Tests: one fixture per mechanism, and a W pin decision. These changes
  alter unified behaviour: re-pin together with WP4 (R106(d)).
- Stop/fallback: land (a) and (c) first; (b) and (d) are optional.

WP4 Biology (Opus, 1:15, <=2M tokens) - checklist D19-4
- Evidence: conception credits the man nearest the woman the day before;
  producer men father fewer children (D18_GATE); infant thirst deaths
  persist.
- Do:
  - Paternity: conception is an encounter between two adults with a
    relationship above a threshold (familiarity/trust, strengthened by
    company and shared sleeping), co-located at night. The father is the
    partner in that encounter. Use only existing controls (Sleep/Use in a
    building), and add no courtship script.
  - Infant hydration: a carer holding or near an infant relieves its
    thirst by nursing or sharing, charged to the carer's own thirst (and
    hunger) or to water the carer carries.
  - If D19-0 passed, adopt P as the unified heuristic default here.
  - Re-pin the default hash once (R106(d)), recording the old and new
    values.
- Accept, W 120 d on 900001-900020:
  - S3/S4/S6/R98 kept, pooled S5 met;
  - infant thirst deaths -50%;
  - the producer-vs-forager child ratio reported; the D18 gate is
    re-measured, not lowered.
- Tests: paternity fixture (father = encounter partner), nursing
  accounting fixture, pin.
- Stop/fallback: if the 120 d gates regress, keep the new mechanics
  behind options, restore the old pin and record why.
- CHECKPOINT CP-B (lead, 0:25):
  - verify, push;
  - one full `dotnet test DotNet -c Release > out/suite_cpB.txt` with
    nothing else running.

WP5 Prehistoric chains and advantages (Sonnet for catalogue data, lead review; 1:00, <=1.2M tokens) - checklist D19-5
- Evidence: wool, cloth, leather and armour are 0 even at 120 d. Armour is
  their only sink, and warmth rarely binds (mean warmth need about 55).
- Do: add near-term physical uses through catalogue data only:
  - hide or leather bedding/cover (sleep warmth/comfort);
  - a leather carry pack (+carry);
  - simple clothing (cloth or hide, night warmth);
  - make sure shearing is plannable.
  Each value is an owner default listed in LEAD_RULINGS; record the new
  catalogue hash. Also produce a paired tool-productivity result from the
  WP1 counters (tools on vs gear removed).
- Accept, D3 60 d on 4 seeds:
  - wool, cloth and leather made and used on >= 3/4 seeds;
  - W 120 d: distinct made-and-used 10+ on more seeds than 8/20.
- Tests: row-status regenerated, catalogue audit, recipe fixtures.
- Stop/fallback: if time is short, skip WP5 and carry it to the next run
  (WP6 matters more).

WP6 Competition matrix, validation, recordings (Sonnet runs, lead analysis; 1:45) - checklist D19-6
- 60 d paired runs, 4 seeds each, with the winning food default:
  - D3 equal;
  - D3 unequal tech (one faction without recipes or tools);
  - D3 unequal resources (one faction with 2-hex settlements);
  - D3 mixed personalities (--archetypes);
  - D3 + 3 primitive;
  - D3 + F (scarcity);
  - D6 equal (30 settlements).
- Report:
  - trade and hand-overs;
  - threat-backed acquisition (yielded_under_threat, threaten/strike)
    separate from store withdrawals;
  - migration;
  - goods between settlements and factions;
  - building utilisation;
  - wealth by household, settlement and lineage;
  - faction size trajectories;
  - 4 biographies (productive, cooperative, aggressive, subsistence).
- Recordings (verify each opens in tools/replay-viewer): D3 60 d,
  D6 60 d, D3 + primitive 60 d.
- Final validation: W 120 d on 900001-900020 (gates) and one D3 120 d.
- Write docs/unification/experiments/D19_REPORT.md (the only new report).

WP7 Hand-over (lead, 0:30)
- Tick only what is met.
- Update the DEV_LOG record (with "Resume here"), the register (owner
  decisions only), LEAD_RULINGS, this prompt's "State at hand-over", and
  memory.
- Commit and push unity/poc.

Time plan: WP0 0:30, WP1 1:00, WP2 2:45, CP-A 0:20, WP3 2:15, WP4 1:15,
CP-B 0:25, WP5 1:00, WP6 1:45, WP7 0:30, about 11:45 in total, leaving 15
minutes of slack. Long runs go in the background while the next agent
reads and designs, but never during a full suite. WP5 is the designated
cut if the run is behind: drop it rather than squeeze WP6 or WP7. If WP2
runs over, shorten WP3 to (a)+(c).

WORKING RULES
- R91: one focused implementation agent at a time (Opus for cognition and
  architecture, Sonnet for routine work on disjoint files, never Fable),
  working directly on unity/poc, in sequence. No branches, worktrees or
  merges.
- Brief each agent with its WP text, the files and the acceptance; it
  returns a short report plus a file under docs/unification/.
- The lead verifies each agent's commits: check-game-compile.ps1 at 0
  errors plus targeted tests. Run the full suite only at CP-B and before
  the final push, with output to a file and nothing else running.
- Load-sensitive tests: LabAll_UnderSixtySecondsOnOneCore,
  Motor_Scale_NoAllPairs, World_Scale_NoAllPairs (Brain_Budget watched).
- Sim rules: Assets/God/Sim is pure deterministic C# (integers, seeded Rng,
  ordered enumeration, no System.Math or floating point in Unified/Brain,
  ReadOnlyArray for statics). Keep the 12 controls and Motor.Submit/Legal.
  No oracle, central coordinator, build orders, professions, faction
  inventories, scripted production or per-object decision code.
- Legacy neutrality pins stay byte-identical. The unified default pin
  changes at most once (WP4), recorded. Never edit
  docs/unification/TRAINING_THRESHOLDS.md.
- Never lower a gate threshold. Peace is valid (S5 pooled). Keep threat-
  backed acquisition distinct from store withdrawals in every report.
- Push unity/poc after each checkpoint. Never touch main. Never commit
  Library/, Temp/, LocalData/, Builds/, out/, recordings or anything
  Sims-derived. Run git status before each commit. Commit messages end with
  "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>".
- DEV_LOG conflicts: concatenate both sides.
- Reports are honest: say what failed or did not run. Heuristic results
  are reference/mechanical evidence, never "learned" or "emergent".
- Deferred: Unity visuals/UI, god mode, HUDs, institutions,
  industrialisation, metallurgy and military expansion, heavy performance
  work, neural training.
- Owner questions go in LEAD_RULINGS with a default; keep working.
```

## State at hand-over (30 Nov 2026, night: D19 preparation)

- `unity/poc` was at 2e7b778 (E1 slice 2, D18, producer-thirst fix; full suite green at 505f518) before this documentation commit. No code changed tonight.
- Owner directions D19 are in the register; lead ruling R106 sets the order and defaults; the checklist has the D19 block with nothing ticked.
- Review findings: `docs/unification/experiments/REVIEW_2026-11-30_2e7b778.md`, also summarised in `D18_GATE.md` and `E1_REPORT.md`.
- Review recordings are local only, in `LocalData/review_2026-11-30/`:
  - `default_6x12_30d_900001.json` (hash b27cd7e83bddbbc0);
  - `default_6x12_120d_900001.json` (hash de067eaada6fed7e);
  - counter runs `default_30d.json` and `P_30d.json`.
- Viewing: the `replay-review` entry in `RhytmDrama/.claude/launch.json` serves `wt-lrs` on port 8766. Open `/tools/replay-viewer/index.html` and load a trace with the file picker, or with `fetch(...)` followed by `loadTrace`.
- Still not run after the thirst fix: R, P at 120 d, and the 300 d run (WP0).
