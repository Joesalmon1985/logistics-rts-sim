# Implementation checklist (D11)

The only plan in force. Decisions: `docs/civdiv/OWNER_DECISION_REGISTER.md` (D9, D11, D14). **D14: neural training paused; heuristic reference brain first.** Design detail: `docs/unification/UNIFICATION_DESIGN.md` §D9 (read only the parts a task needs).


## Roadmap (D21, owner 1 Dec 2026): the phase order controls everything below

1. **Phase 1: physical world.** D20 HQ, settlement, development area and construction rules; wilderness and developed scenarios on the same mechanics. Items: D20-G, D20-H, D20-S (in the D19 block).
2. **Phase 2: complete catalogue, mechanically.** All 138 goods and 65 buildings in dependency order. Each row needs physical interactions, recipes, a use path, effects, and an automated mechanical test (`ROW_STATUS` columns definition / reachability / mechanical / useful). The autonomous-demonstration column moves to Phase 3. Missing inputs, cycles and provisional specs are resolved explicitly. This was E1; the first concrete rows are D19-5.
3. **Phase 3: heuristic reference intelligence.** Policies for survival, manufacturing, logistics, construction, commerce, cooperation, relationships, childcare, competition and defence. Demonstrations, in order: single chains → 1 settlement of 15 → 1 developed faction (75) → several factions → 6 factions (450) → mixed → wilderness. This takes in D19-3/4/6, D18, E2, E3, E4 and H-rows not yet ticked.
4. **Phase 4: neural reference capability.** Imitation learning from heuristic traces, plus a curriculum (slices 1-2, TR-01).
5. **Phase 5: independent learning, generations, mixed populations** (E3, E6).

The rest of the 1 Dec run: Phase 1, then Phase 2 tiers with mechanical tests. No neural training.
**D22/D23 (1 Dec evening):**
- The Phase 1 corrections (D23 roads, Catan costs, cities, production accounting) come before the remaining Phase 2 tiers P2-0 to P2-8 (NEXT_RUN_PROMPT).
- Phase 2 finishes the catalogue under D22's rules: keep dependencies, physical water, wetland reed.
- Phase 3 is targeted at the D23.9 benchmark: 6 factions × 1 HQ × 72 NPCs bootstrapping across generations.
- D24: the time-budget and productivity audit (D24-a to D24-e) applies to Phase 2 acceptance (returns and payback) and to the Phase 3 measurements. D24-a and D24-b should start early in Phase 2, so each tier is balanced as it lands.

## Merged into unity/poc
- [x] UN0 foundation (unified switch, legacy isolation, goods without title)
- [x] UN1 world (61-hex disc, seven terrains, infinite forage, water, needs, dice clock)
- [x] UN3a catalogue (workbook rows; UA subset generated)
- [x] UN6t-a training harness (`god-train`, thresholds committed b441f57, hash b4a51362…)
- [x] UN2 primitive executor (12 controls, Obs/Act encoding, legality mask)
- [x] UN6 brain runtime (int inference, QNet parity, artifact header, per-game policy)

## Slice 1: one trained NPC survives independently (branch `unity/s1`; TR-01 not passed)
- [x] Fix `UN6BrainTests.Decision_OnCompletionOnly` against the real motor
- [x] Real-world training environment (UnifiedWorld) and teacher for eat, drink, sleep
- [x] Train S1–S3; freeze artifact; evaluate teacher-free on held-out seeds 900001–900020 against the committed thresholds; untrained/frozen controls (S1, S2 trained; S3 not trainable until UN3b's reliefs; `FounderPolicyV1` FAILED-TR01: 12-person T1 0.558, T2 0.236; one person alone 18/20)
- [x] Headless report: survival days, needs, actions, causes of death (`docs/unification/slice1/`)
- [x] Owner: confirm the network input map 2 (confirmed, D12) (derived nearest water/food inputs) or choose another input design
- [x] V2 founder policy that finds water from unfamiliar starts in a 12-person tribe (reported beside V1; branch `unity/s1b`: `FounderPolicyV2` INTERIM, held-out T1 0.975, T2 0.022, both met; TR-01 still not passed: T3, T4, T6 not evaluable; `docs/unification/slice1/SLICE1_V2_REPORT.md`)
- [ ] Owner: V2 label (INTERIM, as frozen) or FAILED-TR01 like V1, since TR-01 cannot pass in slice 1

## Slice 2: one NPC builds and uses a collection shelter (branch `unity/s2`; TR-01 not passed)
- [x] Merge `unity/un3b` and `unity/un4` (un4 held no construction code); fix integration bugs; UN4 construction subset by USE (place, labour, contribute, complete)
- [x] Training env and percept-only teacher for S5 (shelter) and S6 (collection part); continue from V2; T1/T2 kept on validation
- [x] Freeze `FounderPolicyV3` INTERIM (`b98d3dbb...`); held-out run once: trained T1 1.000, T2 0.038 met; T3 11/20, T4 6/20 not met (frozen BC 19/20, 12/20); T5, T6, T7 not evaluable (`docs/unification/slice2/SLICE2_REPORT.md`)
- [ ] Owner: input map 3 (percept-only construction inputs, 12 reused empty positions); designs known at tick 0 (UN5 rule); mask 0x033; V3 label; ES fitness for construction stages
- [ ] UN4-b (upgrades, destruction, save/load, scale) and the T5 interruption fixture run

## Seven-day sequence (D16; controls the order below)
- [x] S1 Viable world, all six raw chains (P1, H3) (R94: judged at 6x12; held-out 900001-900020: all six wares 20/20, alive 0.994 at day 30; 12p alone 0/20 recorded as finding; docs/unification/heuristic/s1/S1_REPORT.md) (29 Nov S1 run: held-out 72p all six on 20/20, 12p on 0/20, so not ticked; R92 lifespan, suite fixes, stall diagnosis done; `docs/unification/heuristic/s1/S1_REPORT.md`)
- [x] S2 Manufacturing and recipe planning, useful objects and buildings, upgrades; planner subgoals and persistent multi-step intentions (P4, H4-H6) (29 Nov S2 run: goal stack + recipe planning, gate not met 4/20. **S2b (R95): gate met, 16/20** held-out seeds 6x12x40 d with 3+ made-and-used goods, no stall; carry 12, dragging, L1 fixture slot, store-content memory, TAKE of what fits or of a seen ware; `docs/unification/heuristic/s2/S2_REPORT.md` S2b)
- [x] S3 Families, housing, generations (P3, H13); save/load and hashing of minds (29 Nov S3 run: **gate met 20/20** held-out 6x12x120 d, population above zero with adults born in the run; 5,548 births, all founders dead by d120, up to generation 7; population falls after d60 (mean d60 202 -> d120 101); heuristic minds saved/loaded/hashed, continuation hashes equal; `docs/unification/heuristic/s3/S3_REPORT.md`)
- [x] S4 Communication, exchange, promises, deception, sharing, contested goods, specialisation, informal communities (H7-H10, H12, H14) (29 Nov S4 run: **gate met 20/20** held-out 6x12x120 d: S3 kept, an observed exchange, told knowledge used, known designs/person at d100 2.97 vs S3 baseline 0.07; H7-H9, H14 shown; H10 concealment and H12 rising specialisation not shown; population still falls after d60 (205 -> 109); `docs/unification/heuristic/s4/S4_REPORT.md`)
- [x] S5 Competition, disputes, combat, retaliation, kin protection, collective defence (P5, H11; minimal combat on `unity/p5`) (29 Nov S5 run: **gate met 20/20** held-out 6x12x120 d: a dispute resolved without a strike, a retaliation, a kin defence, strikes after day 10, wound deaths < 15% (7.6%), S3 kept; 4,347 threats, 1,359 yields taken, 1,894 back-offs, 506 kin defences, 123 collective-defence events; S4 gate kept 20/20. Part A housing (R98): mean alive d120 207 vs S4 109; d120 >= 85% of d60 on 14/20 (bar 15/20: not met); dwelling BLD-008 (owner question); `docs/unification/heuristic/s5/S5_REPORT.md`)
- [x] S6 Communities, new settlements, scale 600-1,200 (P6, H15); scarcity (P2) wherever it is needed earlier (29 Nov S6 run: **gate met** held-out 6x12x120 d: a founded settlement (observer: cluster formed on day >= 10, 2+ buildings, 3+ asleep, a mover from another settlement) still occupied at d120 on 20/20; S3 20/20, S4 20/20, S5 18/20 kept; per-seed conjunction 18/20; R98 met 16/20 (mean d60 244, d120 240); crowding moves people to found places; takes weigh trust/familiarity/blow-back (strikes 5,635 -> 2,290); the S5 brain already founds on 18/20 (honest caveat); scale 6x100x40 d see report; P2 not built; `docs/unification/heuristic/s6/S6_REPORT.md`)
- [x] S7 Integration, long runs, behavioural analysis, life histories, demonstration recording (P7) (29 Nov S7 run, ticked by the lead after the addendum (R102): 300 d persists 5/5, 760-1,033 alive, generations 15-16; day-150 save/load hashes equal to day 300; P7 scorecard and generated life histories in the S7 report; infant thirst fixed (an infant cries from thirst): held-out 6x12x120 d all gates 20/20, R98 20/20, mean d120 581 (S6 240), infant thirst deaths 255 -> 156; P7 scorecard, lives and save/load continuation in the runner; traces compacted (6x100x40 d 23.7 MB); the 300-day run, its save/load, P7 numbers and life histories did not finish in the budget; `docs/unification/heuristic/s7/S7_REPORT.md`)

## Richer world (D17; after S7, in this order, one agent at a time on unity/poc)

- [ ] E1 Full catalogue (D17.1): every workbook row (138 objects, 65 buildings, 12 needs, 12 controls) tracked in `docs/unification/catalogue/ROW_STATUS.md` for definition, reachability, mechanics, usefulness, planner support, autonomous demonstration and integration; dependency order; provisional costs, cycles and missing interactions resolved; take-event ware ids, repetitive TAKE, rare upgrades and narrow manufacturing investigated (29 Nov E1 run, not ticked: row status generated for all 239 rows (`god-train row-status`); tier 1 activated (4 stations, 8 objects, Treat, Equip); held-out 6x12x60 d distinct made-and-used goods per seed 3.55 -> 6.35, 15+ on 0/20 (target not met), objects autonomous on 15/20 seeds 17 -> 21; takes -53%; ware ids in take events fixed; 120 d: S3/S4/S5/S6 20/20/20/18 (S6 was 20/20), R98 20/20, mean d120 555 (S7 581), starvation 300 (225); `docs/unification/catalogue/E1_REPORT.md`) (30 Nov E1 slice 2, not ticked (R103): need mask 0xFFF, all twelve needs motivations; toys/ornaments reachable (Fun, Room 8/8 at 30 d); bench clearing; dispute weighs a good net of own means (wound deaths 24 -> 0 at 30 d); amenity survival gate; home after 3 nights; 120 d held-out: S3/S4 20/20, S5 per seed 5/20 (pooled per R103), S6 settlement 20/20, R98 20/20, alive d60/d120 352/547, exchanges 928; distinct made-and-used 10+ on 4/20 (target 15/20); cloth, leather, armour never used; catalogue hash 6e90dfb0...; `E1_REPORT.md` "E1 slice 2", `E1B_PROBES.md`)
  - [ ] E1-D18 Economic causal chain (D18; inside E1/E4 scope, no new stage; evidence `docs/unification/experiments/SENSITIVITY_2026-11-29.md`)
    - [x] Runner experiment options (D18.6), defaults byte-identical: forage places and regeneration, founder gear share, personality mix, initial-knowledge share, personality offsets; port `SENSITIVITY_HOOKS_2026-11-29.patch` into `HeuristicRun` options, not sim-source env reads (30 Nov: a25f867, `--forage-places`, `--gear-every`, `--know-every`, `--archetypes`, `--pers-spread`, `--pers-offset`; byte-identical on 8 seeds, pinned test; `docs/unification/experiments/D18_OPTIONS.md`)
    - [x] Runner counters (D18.4): store withdrawals (own or communal) separate from coercive acquisition (from another's carry, store or sleeper; under threat); follow each acquired lot to its later use (consumed, used in a recipe, equipped, handed on, lost) (30 Nov: 39916c8 `d18_acquisition`, ordinary/unfamiliar/coercive kinds x 14 fates; `store_others_present` is an upper bound for coercion)
    - [x] Finite regenerating forage and scarcity (D18.2, P2): forage stock depletes and regrows seasonally, so fewer places measurably bind (sweep 2: 4 -> 1 places per hex cut foraging only 3%) (30 Nov: d00afaa behind options, default unchanged; setting F (stock 10, regen 6/day, 3 lean days at 250 permille) binds at 30 d: forages -12%, hunger +28%, food distance +47%, alive -8.6%; bare-place memory essential (without it -48%); over 120 d F+food options costs 64% of d120 population (R104: unified default is an owner question); `D18_WORLD.md`, `D18_GATE.md`)
    - [ ] Meaningful tool benefits and productive food chains (D15.4): tools speed collection and construction, and processed food out-feeds forage net of inputs, so a founder with gear or recipes shows a lasting advantage in a paired run (30 Nov: not met; options `--tool-yield`, `--made-food`, `--food-portions`, `--lean-reserve` built (eaaa662, a73632c); 6 portions per batch raises processed food 0.14% -> 1.2% of food eaten and goods made x3.6 at 120 d without population loss; treated founders still do not out-reproduce)
    - [ ] Storage and geographical interdependence: stored food carries people through scarcity; raws are spread so that no settlement is self-sufficient (30 Nov: geography already met: no start hall has more than 3 of 6 raws within 10 edges, fish never near a hall; storage not met: stored food is under 1% of food eaten on lean days even with `--provision` (f4379bf); fish spoils in stores before it is cooked)
    - [ ] Specialisation audit (D18.3): find out why exchange stays at 2-8 per 3 seeds and whether trade or production mechanics stop specialists gaining; fix generic blockers only (30 Nov: audited, not ticked: a73632c audit counters; blockers no want / offers lose the choice / asked ware needed by its carrier; options --surplus-offers, --trade-reach, --trade-value move nothing; `docs/unification/experiments/D18_GATE.md`)
    - [ ] Gate: in paired 6x12 runs, productive founders out-survive and out-reproduce pure foragers on most seeds, then a 120-300 day multi-generation validation of the best configuration; no classes, professions or fixed strategies (D18.7) (30 Nov: not met: 1/8 at 30 d, 0-2/8 at 60 d; mechanism measured (conception needs time near the mate); 120 d on 20 seeds and 300 d on 5 run; food options --food-portions/--lean-reserve a73632c; `D18_GATE.md`; prosperity-to-children pass (6a6c073-70c7faa): producer men father fewer children (work keeps them away at night; conception credits the man nearest the day before), producers die younger of thirst/hunger with a Make on hold, parents' food is <1% of children's meals; options --mate-home, --kin-food, --survival-first best 4/8 at 30 d, 2/8 at 60 d; R104 owner questions; producer thirst was a brain defect (hidden water in reach), fixed b176eeb: default 120 d alive d120 549 -> 716, thirst deaths 1,172 -> 126; P 60 d producers' survival equal, gate 1/8)
- [ ] E2 Factions and communities (D17.2): kinship, birth tribe, settlement, familiarity, relationships and allegiance separated; same-faction perception and conflict rules audited; join, leave, split, merge, found, defect, ally; factions decline, are absorbed or go extinct
- [ ] E3 Evolutionary competition (D17.3): inherited variation with trade-offs, mutation and recombination; genes, learning and culture distinct; in-sim experiments for Hawk, Dove, Retaliator, Bully, Prober-Retaliator, Sucker, Cheat, Grudger, Tit for Tat, Bourgeois, kin selection, free-riding; strategy frequencies and invasion resistance measured
- [ ] E4 Technology, exploitation and conflict (D17.4): technology changes productivity, food, housing, transport, health and fighting; Equip, armour, Treat, concealment; raids, defence, coercion and displacement from individual decisions and communicated group intentions; conflict within factions possible; peace stays viable
- [ ] E5 Unity live view and profiling (D17.5): minimal 3D view over snapshots and events; profile 72, 600, 1,200, 2,400 NPCs; optimise only where measured; no camera-dependent outcomes
  - [x] Minimal 3D view over snapshots and events (4 Dec evening, ce188c3, 3041544, 78de399; how-to `docs/unification/UNITY_LIVE_VIEW.md`): replay mode plays `god-train trace` / `research-replay` recordings; live mode steps the real unified sim (`God.Train.Live.LiveRun`, God.World assembly, R157) on one worker thread and the view only draws snapshots, so no outcome depends on the camera. Proof: `LiveRunEquivalenceTests` (3; same day-1 state hash as `god-train heuristic` for developed3, small, wilderness), and the headless player prints the same hashes. Tests `TraceRecordingTests` (6), `LiveViewPlayTests` (6, PlayMode, run in the editor by the agent).
  - [ ] **Not run windowed by anyone.** Checked only in editor play mode and the headless player (`-batchmode -nographics`); the owner's first-minute checks in `UNITY_LIVE_VIEW.md` are open.
  - [ ] Profiling at 72, 600, 1,200, 2,400 NPCs in the view: not done. Measured only developed3 (225), wilderness (450) and small (24) (agent report, shared machine, +-10% or worse): live developed3 about 140 ticks/s headless player (god-train about 240), small 1,207, wilderness 100; time split heuristic decide 69%, perception 14%, pathfinding 4.5%, spatial index 2.5%. Incremental GC off (+13%) and IL2CPP undecided (owner/lead).
  - [ ] Rough edges: recordings carry no store contents, founder age/life stage or goals; trees not culled under buildings; live births/deaths detected per 20-tick frame; live mode uses `god-train heuristic` defaults, not research defaults; about 100 untracked Unity `.meta` files in `wt-lrs-d28-unity` not committed (decision open).
- [ ] E6 Evidence (D17.6): viewer biographies, families, intentions, relationships, possessions, skills, chains, membership histories; multi-generation runs on several seeds with controlled comparisons and fresh final seeds

## Established economies and a working economy (D19; next run, in this order; inside E1/E2/E4 scope, no new stage)

Review evidence (2e7b778, 30 d, 900001-900004; `docs/unification/experiments/REVIEW_2026-11-30_2e7b778.md`): fish spoiled/collected 89%; Use:Full 6,930 and benches left full 944; wool, cloth, leather, armour made 0 (also at 120 d); hide made 106 / used 0; distinct made-and-used 5-9 per seed; stored food 0.3% (default) / 1.9% (P) of meals; 3 exchanges per 4 seeds; BLD-002 siting 70k "searching" findings; producers had fewer children than non-makers (seed 900001: 1.03 vs 1.21).

- [ ] D19-0 Post-thirst-fix validation: P 120 d held-out (20 seeds) vs the default world; R (F+P) 120 d; default 300 d on 5 seeds. Decide the P default by D19.12.
- [x] D19-1 Evidence plumbing (1 Dec: 6179086, d4820b5; trace = runner hash for P and default; counters `d19_evidence`; caveats in D18_OPTIONS.md "D19 WP1"): one shared run spec for `heuristic` and `trace` (D18 and scenario options); a test that trace and counter hashes are equal for equal configurations; counters for goods moved between settlements and factions, building utilisation (uses, idle days, Use:Full by station), tool productivity (units per labour tick with and without the tool), and prosperity per household, settlement and lineage.
- [ ] D19-2 Developed starts (D19.1, D19.14: 30 settlements must fit every seed, space for up to 30 buildings each; 1 Dec, not ticked: 63e67d8, 1e2f371, a73ee6e: `--scenario dev:N[,prim:M]`, `scenario-check`; dev:1/2/3/6 placed on 20/20 held-out seeds (dev:6 also 80/80 on 900021-900100); room per settlement 9-41, median 25-28; dev:3 30 d: deterministic, founders 216-221/225 alive, chains producing; miss: only 11-13 of 15 settlements have 3+ asleep at d30 (people drift to larger settlements); sheep pen, tannery, weaving mill unused; Use:Full mostly at collection stores (stone 3,307); `docs/unification/experiments/D19_SCENARIO.md`): a per-seed feasibility check (corners, adjoining hexes, spacing, complementary raws, distances) and a builder for 1/2/3/6 developed factions of 5 x 15, mixed with primitive factions. The wilderness default stays byte-identical. No owner, faction stock or assigned work.
- [x] **Phase 1 (D20 HQ mechanics), 1 Dec; evidence `docs/unification/experiments/D20_HQ.md`:**
  - D20-G: radius 10 chosen, with vertex reservation (R110).
  - D20-H: 58ae6b7..c4600c3 and R112. The HQ is BLD-001 at a legal vertex (3L, 2L+1S or 1L+2S), built with Log 8, Stone 4 and 1,200 labour. The distance rule counts every faction and every site. Only a completed HQ adds an area. Stale sites expire after 4 days.
  - D20-S: dev:6 has 30 completed HQs and 450 founders, with 0 buildings outside an area, on 20/20 seeds. Extractors average 1.83 per productive hex.
  - Primitive tribes found new HQs: 105 completed over 20 seeds in W 120 d.
  - Gates: S3/S4 20/20, S5 3/20 per seed (pooled per R103).
  - **S6 is 2/20; it was 20/20 before HQ mode.** This is an open finding for Phase 3. It is not yet known whether the S6 observer's settlement criterion misses HQ-founded settlements or whether founding really fails.
  - Alive at d120 is 384, against 462 with `--hq 0`: a cost not yet explained.
  - Recordings were made and checked in the viewer.
  - Owner questions: HQ cost and the log limit on expansion.
- [ ] **2 Dec run plan (owner D25; 12 h, about 09:00-21:00; sequential agents on unity/poc).** Every WP gets the targeted tests plus a 0-error compile. The full suite runs only at WP0 and WP7, alone. The lead runs legacy neutrality in the background after each code WP when nothing else is building.
  - [x] **WP0 Checkpoint (lead + Opus, 09:00-12:00).** Done 2 Dec: a qualified checkpoint (R115, D25_WP0_CHECKPOINT.md). WP1a (ccff788) is an extra package for D25.16 recipe restoration.
    - Objective: verify 1 Dec.
    - Steps: run the full suite alone (out/suite_start.txt). Then investigate H1-H3 and classify it under D25.5 (no site / materials / heuristic).
    - Accept: legacy neutrality green. Every failure is fixed, or ruled as load-sensitive, or ruled as an open behavioural gate with evidence, with no test weakened.
    - Stop: 12:30.
    - Fallback: record a qualified checkpoint in R115 and continue.
    - In parallel (read-only, no builds): an Opus design note for WP1-WP3 and the D24 instrumentation.
  - [x] **WP1 D23 Slice 2 revised (Opus, 12:00-14:30).** Done 2 Dec (36f1057, ba4aa31, b6624d7; R116).
    - The lead verified 0 compile errors and 235/235 targeted and legacy tests.
    - dev:6 is 20/20, with 6 cities per seed.
    - Open: the expiry **rule** (counters only). The A/B shows 174 of 182 expired road sites in A and 164 of 171 in B had 40% progress or more, so the D25.10 investigation says viable progress is lost. Next: the progress-scaled rule (D25_WP1_3_DESIGN §WP1.6).
    - Scope:
      - D25.6 costs;
      - remove the road speed bonus (D25.10);
      - city L2 (D25.7);
      - roll accounting with a neutral baseline (D25.8), documented and tested;
      - BLD-062 alias (D25.11);
      - road-site expiry check;
      - scenario cities, with dev:6 revalidated on 20 seeds.
    - Accept: D23 tests plus new roll and city tests; dev:6 20/20 with no relaxation; legacy neutral.
    - Stop: 15:00.
    - Fallback: commit what is verified; the remaining items move to the next run.
  - [ ] **WP2 D23 Slices 3-4 (Opus implementation, then Sonnet runs, 14:30-16:30).** Partial, 2 Dec (d6551c0, 804cdd8, 1cd27e1, 00ea33c, a094525, 754db9e; D20_HQ.md WP2, A/B and WP2b sections).
    - The road step, `--endow-missing` and the FoundingObserver are built. The B1 false-road-belief fix and the B2 ground-lot fix are in.
    - The fixture reaches road, second road and HQ site. **The HQ is never completed**: Sheep is stuck at 1/5 (heuristic). `D25_FoundingFixture` stays `[Explicit]`, an open gate.
    - 20-seed A/B (30 d, pre-WP2b): 0/120 new HQs in both arms. Completed roads: 1 in A, 22 in B. Crowd ≥ 450 on 98% of faction-days, so this is not motive.
    - 2 Dec night (b8ab33a, 3cf1cd8, d4b61c5; R118):
      - the fixture now **completes the HQ on day 8** and is no longer `[Explicit]`;
      - the progress-scaled expiry rule is in;
      - a per-site trace was added.
    - 20-seed A/B, 30 d, final code: 0/120 new HQs in both arms (B: 42 roads, 12 HQ sites). Sites stall mainly on materials: Hay locked in city-upgrade sites, no Clay collector, and founders who cannot see what a site still needs.
    - 60 d endow-1 on 10 seeds: the **first 2 natural second HQs** (days 44 and 47).
    - Owner questions 1-4 are in R118.
    - Not done: `hq-geometry --d23` (WP2.3); the road-placement failures, untraced.
    - Scope:
      - the minimal heuristic road step (D25.1 allows it);
      - bootstrapping runs A/B (D25.9) on 6 × 1 HQ × 12 adults, 20 seeds;
      - the corridor-access check;
      - a D20_HQ.md section.
    - Accept: the mechanics are reachable, and the A/B results are recorded honestly.
    - Stop: 17:00.
  - [ ] **WP3 D24 baseline (Sonnet after the Opus note, 16:30-18:00).** Partial, 2 Dec (cc2d81a, 4c3a15d, 5f2692f).
    - Done: TimeBudgetObserver, the `time-budget` mode, invariant and hash tests, and the 20-seed 10-day actual shares in D24_BASELINE.md.
    - 2 Dec night (76dd75e): the per-need table (`--needs`) and a travel-free physical model.
    - Five channels have no basic relief: Warmth, Social, Fun, Comfort and Room. This is an open question against D25.18.
    - Not done: travel in the physical model; retroactive failed-episode attribution (failed 1.0% is a lower bound); per-need critical ticks and deaths; a per-row breakdown of "other needs".
    - Scope:
      - a god-train time-budget report (D25.20 categories) over the existing action stream;
      - the per-need table;
      - the 10-day primitive baseline (D25.18), split into physical, actual and waste.
    - Accept: the report runs deterministically, and the findings are written in docs/unification/experiments/D24_BASELINE.md.
    - Stop: 18:15.
  - [x] **WP4 P2-0 widening (Opus, 18:00-19:30, only if WP0-WP2 are verified).** Not started 2 Dec; **done 3 Dec** (b07480f, 4fd4ef3; R120: ware ids to 1024, hash-neutral). The 2 Dec note: the time went to WP2b (founding blockers), per DIR-1, which puts D23 first.
    - Scope: choose the range under D25.17; follow P20_WIDEN_DESIGN.md.
    - Accept: Wares_LayoutNeutral and the legacy pins are byte-identical; save/load holds.
    - Stop: 19:45.
    - Fallback: design note only.
  - [ ] **WP5+ Phase 2 tiers.** Only if time remains (unlikely today). P2-1 reed from wetland first.
  - [ ] **WP7 Final (lead, 19:30-21:00).**
    - The full suite alone.
    - Coverage (row-status).
    - Blockers list.
    - DEV_LOG.
    - NEXT_RUN_PROMPT.
    - Memory.
    - Push.
- [ ] **Phase 1 corrections (owner D23, 1 Dec evening): Catan construction, roads, cities, production accounting.** These come before Phase 3, and catalogue work is kept. Provisional tuning is listed at the end of D23.
  - [ ] D23-a Costs and radii: road 1 Log + 1 Clay; HQ 1 Log + 1 Clay + 1 Sheep + 1 Hay; city upgrade 2 Hay + 3 Stone. Ordinary radius 6. City radius 10, with more accommodation and storage and production x2. Every cost is material plus labour. *1 Dec: road, HQ and radius 6 done in Slice 1 (afe4b4a); city level 2 is open (Slice 2).*
  - [ ] D23-b Roads on hex edges, reusing the existing topology and road representation:
    - a road must connect to an own HQ or own road;
    - a new HQ needs a completed road connection;
    - completed roads speed movement and extend the development area along their corridor;
    - unfinished roads give no benefit;
    - legacy stays byte-identical.
  - [ ] D23-c Production accounting:
    - the Catan roll replenishes raw stocks;
    - settlement, city and extractor accounting is consistent;
    - extractors raise throughput only;
    - goods stay physical.
  - [ ] D23-d Bootstrapping check: whether a 3-hex start can reach the 4 HQ resources through exchange, cooperation, acquisition, or a limited endowment, with scarcity kept. Measure it on 900001-900020.
  - [ ] D23-e Developed scenarios: 5 connected HQs per faction with completed road networks, 15 NPCs each, and city configurations; dev:6 (30 settlements) legal on 20/20 seeds; building room revalidated at radius 6 / city 10; no silent relaxation. *1 Dec, Slice 1: dev:6 fits 20/20 at radius 6 with road spanning trees (929 roads, every network connected). Mean 15.0 buildings per settlement; 6 of 600 settlements are short of 15, reported and not filled. City configurations are open (Slice 2).*
  - [ ] D23-f The mechanics are reachable by the heuristic (a minimal road-toward-vertex step). Optimisation is Phase 3, and the D23.9 bootstrapping benchmark is the Phase 3 target.
- [ ] **Time budget and productivity audit (owner D24, 1 Dec evening).** Principle: technology buys time, and the surplus funds investment.
  - [ ] D24-a Primitive baseline. Measure time per day spent on maintenance against surplus, against 1,200 ticks a day, with no manufactured goods. Assert that all twelve needs can be met at a basic level with no circular dependency. Wilderness seeds 900001-900020.
  - [ ] D24-b Audit tool (god-train). For each good, building and activity, report:
    - relief per tick, including travel;
    - production cost in ticks, including inputs and transport;
    - productivity before and after;
    - payback period, including maintenance and replacement;
    - resource replenishment;
    - supported population.

    Write the results to a TIME_AUDIT column next to ROW_STATUS.
  - [ ] D24-c Phase 2 acceptance per row also needs a positive, recorded return, or an explicit non-time benefit: safety, health, reliability or quality of life. Retune rows whose payback is unreasonable, such as the old 1-portion cooked fish at 0.7 relief per tick against foraging's 1.7. Record each retune as provisional.
  - [ ] D24-d Stage ladder. Add technologies stepwise and measure how the maintenance share moves against the provisional hypothesis: 85, 70, 55, 40 and 25%. This runs through Phase 3 with the heuristic; it is never a hard-coded allocation.
  - [ ] D24-e Phase 3 metric. Add the maintenance and surplus share per NPC, household and settlement to the D23.9 benchmark measurements.
- [ ] **D20 course correction (owner, 1 Dec ~10:45; the remaining run is re-sequenced, clock not restarted; run ends about 20:45):**
  1. WP4 is finished and verified (in progress).
  2. **D20-G** geometry experiment (Sonnet, ~0:45): per seed, for development radius r in {6, 8, 10, 12} lattice steps, count legal HQ vertices (3L / 2L+1S / 1L+2S), the HQ maximum under the distance rule, legal building sites in an area, extractor sites within collect reach of the adjoining hexes' raw nodes inside the area, and area overlap. Choose r.
  3. **D20-H** HQ mechanics (Opus, ~3:00):
     - an HQ is a unified building at a vertex, built with ordinary knowledge, materials and labour;
     - a completed HQ adds a faction development area through TerritoryState; an unfinished one adds nothing;
     - ordinary buildings and extractors are legal only inside the builder's faction areas;
     - wilderness starts with 1 completed HQ per faction;
     - the brain founds a new settlement as an HQ site choice;
     - affiliation is not ownership;
     - legacy pins stay byte-identical; the unified pin is re-pinned and recorded.
  4. **D20-S** developed scenario rebuilt on real HQs (~1:15): 5 completed HQs per developed faction, all buildings inside their areas, 30 HQs and 450 founders legal on 20/20 seeds.
  5. Checkpoint: W 120 d held-out with the new mechanics, and the one full suite.
  6. **Superseded by D21:** after Phase 1, the run continues with Phase 2 catalogue tiers (mechanical tests per row, in dependency order; D19-5 chains first). Then, time permitting, a short Phase 1 demonstration: wilderness HQ founding plus a dev:6 recording.
  7. (The D19-6/D20.9 competition matrix moves to Phase 3.)
  8. Hand-over (~0:45).
- [ ] D19-3 Stock-aware economy (D19.2): generic perishability and demand in collection and make valuation; processing goods that are about to spoil; output-bin flow (clearing, demand-aware make, joint outputs); memoised siting searches. Measured on developed starts and wilderness.
- [ ] D19-4 Biology (D19.4, D19.5): relationship-based conception encounters (paternity); infant hydration through the carer, with accounting.
- [ ] D19-5 Prehistoric chains and physical advantages (D19.6, D19.11): near-term uses for hide, leather and cloth (owner defaults); shearing reachable; paired tool-productivity result.
- [ ] D19-6 Competition matrix and validation (D19.8, D19.9): equal, unequal tech, unequal resources, mixed personalities, developed vs primitive, scarcity; held-out validation; recordings of established multi-faction economies; biographies.
- [ ] D19 gate (complementary to the D18 gate, which stays as written): in paired runs on the same seeds, a faction or household with the knowledge, tool or infrastructure advantage shows higher productivity and better survival or more descendants than its control on most seeds. Also: an established 3-faction economy keeps every settlement occupied for 60 d with goods moving between settlements and wool, leather or cloth made and used.

## Heuristic reference brain (D14; current priority)
Same percept, 12 controls and physics as the neural brains (`Brain.Kind` heuristic). Per-individual utility + bounded backward planning over catalogue data; no per-object code, no central coordinator.
- [x] H0 brain seam, knowledge/memory/intention state, personality parameters; generic catalogue planner (outcome -> object -> recipe/building -> materials/facility -> interactions) (branch `unity/h1`: `Brain.Kind` 3 `HeuristicPolicy`, `CatalogueMeans`, `MixedPolicy`; `docs/unification/heuristic/HEURISTIC_H0_H3_REPORT.md`)
- [x] H1 survive independently (12 persons, held-out seeds; beside V2/V3) (no need-caused death in 12p or 72p x 30 days x 20 held-out seeds; deaths are old age, a world finding)
- [x] H2 construct collection shelters (placed, completed and occupied on every seed, 12p and 72p)
- [ ] H3 collect and transport all six raw resources (S1, held-out 900001-900020 x 30 days: **72p (6 x 12) all six deposited on 20/20 seeds: met; 12p (1 x 12) on 0/20: not met** (2-5 wares per seed; Clay missing on 16, Sheep on 12); `docs/unification/heuristic/s1/S1_REPORT.md`)
- [x] H4 combine and manufacture goods (S2: cooked fish, stone hammer, axe, planks, stool by generic recipe planning; cooked fish made and eaten on 20/20 held-out seeds)
- [ ] H5 construct workshops and improved buildings (S2: 62 hearths + 59 carpenters, 2 upgrades. S2b: 85 hearths + 152 carpenters on 20/20 seeds; only 4 upgrades on 3 seeds: improved buildings not shown broadly)
- [ ] H6 manufacture and use tools and furniture (S2b: crafted tools used on 19/20 seeds (hammer 448 labour uses, axe 357 collection uses); furniture installed on 6/20 seeds (6 bedding, 2 beds): owner question whether that is broad enough)
- [x] H7 communicate offers and promises (S4: 3,749 offers, 231 accepts, 27 promises, 2,114 refusals over 20 held-out seeds; TEACH/REPORT telling 417,743 gestures)
- [x] H8 exchange goods voluntarily (S4: 222 observed exchanges (reciprocal hand-overs) on 20/20 seeds, 2-22 per seed; each side values goods by its own needs)
- [x] H9 break promises and respond to deception (S4: 11 promises broken (goods taken, promise not kept), 23 dropped by promisers; responses: -500 trust, 4 accusations, offers from a promise-breaker refused (37 on the first run, 0 on the final); modest numbers)
- [ ] H10 share, conceal and take stored goods (S4: food asked 40, shared 6; store takes from own stock 14,782, from others' 10,959; concealment not built: not ticked)
- [x] H11 initiate violence, retaliate and retreat (S5: disputes escalate to blows (552 landed), retaliation for blows, takes and blows on kin (4,540 landed), retreat kept until 4 away (24,406 episodes); 20/20 seeds)
- [ ] H12 develop productive specialisations (S4: practice (generic skill from experience, up to 40% faster) built and measured; productive specialisation index 0.65 -> 0.62 -> 0.59 by 40-day window: does not rise, not ticked)
- [x] H13 care for children and reproduce (S3: care and company intentions; 63,759 feed uses; 4,612 children raised to adulthood on 20/20 seeds; long-run persistence not yet shown; S5: housing pressure builds sleeping places, births 7,900 vs 5,786, mean alive d120 207 vs 109, d160 206; the 85% bar met on 14/20 only; S6: met on 16/20 (mean d120 240), births 8,624; thirst deaths 592, 566 of them children born in the run)
- [x] H14 form informal communities (S4 observer metric: mutual familiarity or shared sleeping building; 7-16 groups of 3+ per seed at d120, 92% of people in groups, groups spanning birth tribes on 20/20 seeds)
- [x] H15 establish new settlements (S6: 214 founded settlements over 20 held-out seeds, 53 occupied at d120, 20/20 seeds; crowding-driven moves (1,008 persons settled at a place they chose) plus housing-pressure shelters away from home; per founding tribe 27-42)
- [ ] Milestone: 72 heuristic NPCs, multiple generations, productive economy, own communities; world-balance findings logged (e.g. sheep 10 > carry 6)
- [x] P1 World-balance fixes per R90: b-e done and merged 29 Nov (night cold, 4 places, shelter sites, sheep herding; 12p seeds 500001-500005 30 days: alive 0.033 -> 0.817, all six wares deposited); a done by R92 in S1 (unified maximum age base 6500, founders live about 60 days); World_Scale_NoAllPairs measured 0.27-0.34 ms/tick (pre-P1 0.36; the 0.51-0.54 was load); held-out H3: see H3
- [ ] P2 Scarcity and storage (D15.2): finite regrowing forage, lean season, spoilage; stores and cooking matter
- [x] P3 Housing and reproduction (D15.3): dwellings with sleeping places; conception and infant survival gated by condition and dwelling (S3: hall and shelters are the dwellings (no dwelling building in the catalogue); conception needs both asleep in one building, fed, healthy, rested; infants need food, a roof place and care; S5: a dwelling row (BLD-008, owner question) and housing pressure drive building: 876 dwellings and ~6,000 collection shelters over 20 seeds x 120 d)
- [x] P4 Tools and recipes (D15.4, H4-H6): tools multiply labour; cooking; bedding; workstation buildable (S2: workstations buildable (InSettlement area), tools x0.6/x0.7, cooking, bedding a furnishing; owner decisions O1-O6. S2b: crafted tools used for labour and collection on 19/20 seeds, cooked fish 20/20, bedding installed, workstations on 20/20)
- [ ] P5 Numbers and weapons (D15.5, H11) (minimal combat merged 29 Nov: strike damage, wounds, injury, retreat, heuristic strike/take/retaliate; strikes stop after day 6, cause open; expansion waits for S5): strike damage, injury, retreat, raiding as a heuristic option (S5: the day-6 cut-off is not reproduced at f3326ab; numbers (odds from those near) and held weapons (axe/hammer attack 2: 880 landed blows) work; Equip and Treat still unregistered, no raiding: not ticked; S6: takes from sleepers/stores weigh trust, familiarity and blow-back, theft retaliation 1,316 -> 0, landed strikes 5,635 -> 2,290)
- [ ] P6 Territory and new settlements (D15.6, H15) (S6: new settlements shown (H15) with per-tribe counts; territory beyond settlements not built: not ticked)
- [x] P7 Prosperity scorecard per lineage/group and viewer population/territory graphs (D15.7); run after each of P1-P6 (S7: runner `p7_scorecard` per maternal founder line and birth tribe; viewer per-tribe population and settlement charts; territory beyond settlements waits for E2/E4)
- [ ] Save/load and hashing of heuristic minds; heuristic interruption fixture
- [x] Replay viewer: `god-train trace` and `tools/replay-viewer/index.html` (samples V2, V3, heuristic on seed 900002)
- Neural V4 (slice 2, `unity/s2b`): stopped under D14; world fixes kept

- [ ] **3 Dec run plan (owner D26, then the D27 six-hour extension; handed over evening 3 Dec).** Detail: DEV_LOG 3 Dec, PHASE2_REPORT.md, LEAD_RULINGS R118-R131, NEXT_RUN_PROMPT "State at hand-over (3 Dec, evening)". Neural training stays paused.
  - [x] **D26.1-D26.4 (R118 answers):** city sites expire, `--endow-missing 2` diagnostic arm, site perception (`--site-needs`), no coordination added (edc9309, R119).
  - [x] **D26.5 physical chain by fixtures:** `hq-geometry --d23` corridor tool; `D26ChainTests` 7/7 (road, area, extraction, connected HQ, city, roll weights, cooperation) (R121).
  - [ ] **Natural founding** stays a Phase 3 benchmark (D26.5); no change on 3 Dec.
  - [x] **R122** clay collector on a water point; **R123** primitive relief for the twelve needs (discretionary 15.5%, inside 10-20%). Open: Fun, Room and Hygiene pressure stay high in the hall-centred start.
  - [x] **P2-0** ware-id widening to 1024 (R120). Deferred: `CollectedOf[64]` (commit D).
  - [x] **P2-1** deposits, reed yard, R116 recipes, coal, granite (R124). [x] **P2-4** tool multipliers, wear, two worn slots, metals (R125). [x] **P2-2** physical water and the pottery chain (R127). [x] **P2-3** crops over days and station levels (R128).
  - [x] **D27 WP2 batches:** A copper, tin, bronze, axes, deep mines (R129); B husbandry, storage, water fixtures (R130); C cover, vantage, training, defence (R131). Coverage 130 objects and 46 buildings defined of 138 goods and 65 building rows (approved aliases counted).
  - [ ] **Rows still open (blocker):** ferry, ship, ferry yard, shipyard, port (no sea nodes or vehicles); fish basin and display fish (capture route TBD); market (blocked as superficial, R130); train ox (no draught mechanic); fire warning station (no alarm mechanic); tally token, message token, rattle alarm (information mechanic not built); ranged combat (no arrow row); sun marker, gamekeeper's hut, ranger's hut (proposed for retirement, owner to decide). P2-5 (transport) and P2-8 (alarms, information) are therefore not started.
    - **5 Dec status (D30 WP1; `D30_CATALOGUE_A.md`, `D30_CATALOGUE_B.md`; mechanical by scripted fixtures, not autonomous):** now functional on `unity/poc`: ferry, ship, ferry yard, shipyard, port, passengers; fish basin and living display fish (capture route set); cattle draught as a plough ("train ox" is the yoking); fire warning station as a watch post; tally token, message token, rattle alarm; ranged combat (bow, sling, arrow row OBJ-139, recipe 1139); stall exchange; hunting spear. Market BLD-036 and the memorial stone's identity record: implemented on `d30-cata` only (09ec157e, R171), not merged at the time of writing. Still open, see the 5 Dec block.
  - [x] **R126** heuristic placement names its design id (`PatchPlace`). [x] **E1b** fixture after P2-2.
  - [ ] **Neural encoding gaps recorded for Phase 4:** design head 32 options; recipe selection by id for shared input sets; `Armed` slot, vessel fill, plot ripeness, practice, cover and level not in the percept; site needs (R119).
  - [x] **D27 WP3** developed-world scenario (`full:1`, `stock:N`, presets); fit 20/20; pin 10595590888189749343.
  - [x] **D27 WP4/WP5** behaviour slice (D27_BEHAVIOUR.md): exploratory, 3 seeds x 30 days plus extensions. [ ] Not done: configurations beyond one 120-day seed; any claim of learned evolution (none made).
  - [x] **D27 WP6** four recordings in `LocalData/demo_2026-12-03/` (not committed); [ ] viewer not checked in a browser; no ware id >= 256 appears in them.
  - [ ] **Heuristic planning of the new mechanics (Phase 3):** Plant, Tend, Harvest, level upgrades and MinLevel recipes, cover, training, breeding. Nobody smelts in the 30-day recordings; 14-17 building types are never used.
  - [ ] **Verification debt:** Unity EditMode has not been run. The final full suite on 96d5ed9 was clean apart from the known failing gate `H1_H2_H3`. The machine-timing tests (`World_Scale_NoAllPairs`, `Motor_Scale_NoAllPairs`) are load-sensitive.

- [ ] **4 Dec run (owner D28 WP1-WP6 and addendum A1-A7; register D28.1-D28.16; owner D29; rulings R134-R158).** The D21 phase order still controls: Phase 2 close-out items wait on the owner (3 Dec list); this run built Phase 3 foundations (WP4) and the long-run infrastructure (WP2/WP3) that every later phase needs. **Neural training stays paused** (R150). Three parallel streams in worktrees, merged by the lead per verified batch (R142). Summary: `docs/unification/experiments/D28_SUMMARY.md`; detail in the documents named per line. No pin moved this run until the set C re-pin batch (owner D29, late 4 Dec; below).
  - [x] **WP1 performance baseline** (`D28_PERF_BASELINE.md`, raw files in `experiments/d28/`): six sizes 12-1,200, six modes (minimal to fully instrumented, recording), phase probe (hash-neutral), sampling profiles, memory over 120 days (72) and 30 days (450). Findings: cost linear in population (about 23-28 us per person-tick); the heuristic planner about 84% of a tick; 0.49 MB per ever-lived person never released (a 30,000-day run impossible for memory). Caveat: light load from other agents; seeds 900002/3 not run at 450+.
  - [x] **WP2 exact optimisation, three batches** (`D28_PERF_OPTIMISATION.md`; every bench hash equal to WP1 at all six sizes): batch 1 planner memos, catalogue indexes (p450 15.3 -> 7.6 s/day, 2.00x); batch 2 sparse mind maps, run-folding mind hash, living roster, binary-search lookups, path stamps, gesture attention (p1200 21.8 -> 13.0 s/day; 0.50 -> 0.082 MB per person; state hash at p1200 2,765 -> 201 ms); batch 3 history-independent tick, body buckets for contacts, percept read in place. Every cache has an invalidation key and the `--memo-check 1` cross-check (R143). The batch timings were taken on a shared machine and are superseded by the A6 idle benchmark below (like for like, WP1 binary rerun idle against the final code: 2.07x at 72, 3.01x at 450, 2.88x at 600, 2.77x at 1,200 in minimal mode; 2.61-3.21x in research mode).
    - [x] Exact batching and event-driven processing assessed (A7): neither is worthwhile now; at most about 3-4% of a day, high pin risk (`D28_PERF_OPTIMISATION.md` items 4 and 5).
    - [ ] Planner residue (`AddMake`, `GoodValueCore`, `InputCostCore`, about 18% at p1200), perception encoding, path reuse: not done (next exact steps).
    - [x] **A6 idle-machine benchmark** at 575d72e against the WP1 binary 5a40644 rerun idle (`D28_PERF_OPTIMISATION.md` "Final idle-machine benchmark (A6)", `d28/a6_*.csv`): steady s/day at 1,200 living 39.814 -> 14.352 minimal, 13.166 research; final hashes equal WP1 at all six sizes. 30,000-day estimates (research, idle, one process): 72 living 8 h, 450 living 44 h, 600 living 57 h, 1,200 living 112 h (heap 1.1 GB, 105 MB gz checkpoint); dead retained at 1,200: 38 GB heap. Supersedes `d28/b3_estimate_30k.md` and all loaded-machine timings.
  - [x] **WP3 long-duration mode** (`D28_LONGRUN_AUDIT.md`, `D28_LONGRUN_RUNBOOK.md`): streaming checkpoint (the string save failed at about 3,400 minds), checked id allocators (no id ceiling before day 30,000: lot ids overflow at about day 1 million), `god-train research` with resumable checkpoints and identity envelope, lineage B/D records, aggregate statistics, bounded event log, memory monitor, presets; `research-batch` (parallel processes, resumable), `research-replay`, `research-summary`, `longrun-probe`. Resume equals the continuous run file for file (100-day smoke; batch inside equals alone).
    - [x] **A1 release of the dead** (R144): opt-in, off for ordinary runs, tests and pins; on in research mode. Proof: `D28ReleaseTests` 15 lockstep cases; 300 days x 3 presets with live hash equal on 300/300 day ends and five output files byte-identical; reproduction across released ancestors intact. Heap at day 300 of developed3: 54.7 MB released against 190.0 MB retained.
    - [x] **A2 overlay off** in heuristic-only research mode (R145); refused for mixed and trained brains; preserved.
    - [ ] Land turnover (site expiry, building decay, ground-goods decay): owner question (R148); nothing changed.
    - [ ] Tombstone slimming (a dead `Npc` row is still about 3.4 K save characters) and `Path.RemoveAt(0)`: need a save-format change; not done.
  - [ ] **WP4 Phase 3 planner (partial)** (`D28_PHASE3_DESIGN.md`, `D28_PHASE3_RESULTS.md`, R134-R140): slices 0-9 landed behind `--p3` switch bits 4-22 with on/off fixtures, all **default off**; observers (`Phase3Observer`, time budget files crop work as extraction); `--food-mode forage` arm F (R137); `farms:N` (R140).
    - [x] **A3 agricultural upper bound** (`god-train chain-bound`, cross-checked by `D28BoundTests`; R139): a perfectly executed wheat -> flour -> bread chain gives 5.8 nutrition per labour tick at 6 portions (2.6x infinite forage, 6x finite), 1.27 at 1 portion (0.57x infinite forage). Candidate physics sets A-D are proposals only; none applied (R149).
    - [x] **Set C applied (owner D29, late 4 Dec; `D28_PHASE3_RESULTS.md` "Set C"; R139).**
      - Rows changed: Bread nutrition 400 -> 800; wheat recipe 1040 3 -> 6 a tended plot; labour halved on 1029, 11029, 1110 and 1051.
      - Bound: 14.00 per labour tick at 6 portions (6.25x infinite forage) and 3.29 at 1 portion (1.47x), as predicted.
      - One re-pin: `--hq 0`, the D27 dev3 pin, the C1 day-end hashes and the P23 wheat count. The D18 default and OldDefault pins did not move. Five of six bench hashes moved.
      - Verification: full suite at d629b47 (`out/suite_setC.txt`, 38 min, on a shared machine): God.Sim 684/684; God.Runner 1,007 passed, 1 skipped, 1 failed, the known gate `H1_H2_H3` ("Expected >= 2, was 1", unchanged by set C). The machine-sensitive timing tests passed. Release build 0 errors, `check-game-compile.ps1` 0 errors, `--memo-check 1` (developed3, `--p3 0x7fffff`, 3 days) clean.
      - Re-measured F/B/P' (10 seeds x 30 days, plain and `farms:4`, both regimes, 60-day pair): the economy still does not out-feed foraging; bread on 3 of 140 seed-runs; no flour. B changed within noise. Made nutrition per chain tick 0.57-0.70, about 4-5% of the new bound (agent report). Arm F also moved (alive 526.6 -> 515.8; diagnosed below). A ration now has less nutrition than its bread (owner side question).
      - Lead's merge verification at fe37b5e: compile 0 errors; 58/58 targeted God.Runner tests (incl. all `Static*`, `Brain_Budget`, LiveRunEquivalence, Health); 44/44 God.Sim; `god-train health` PASS. Re-pin accepted (R158).
      - [x] **Set C diagnosis** (planner agent report, ec2059b, f52d8a1; `D28_PHASE3_RESULTS.md` "Set C diagnosis"; test-only fixture `D28_Diagnostics_WheatTrace`; no sim code, switch default or pin changed). Link counts from the earlier 10-seed x 30-day set C runs, reasons from new 15-day planner traces:
        - Default arm B stops before any take: Make:Bread never a candidate on the traced seed (bakery not reachable 63%, inputs unknown 30%: water needs a vessel one planning level deeper, wheat unknown without CropChains; recipe unknown 7%). Wheat left in field bins 941 of 1,292 (73%).
        - P' stops at the TAKE: on all 199 person-ticks at a field bin with a planned wheat take, every wheat lot was too heavy to carry whole (14-18 units, weight 28-36, against 12); 2 of 103 planned takes submitted. Wheat left in field bins 802 of 1,766 (45%); FieldBinTake moves wheat to the ground or keeps it carried, not to a bakery.
        - WaterCarry gets wheat taken, then stalls at the water vessel (clay) and loses on score by about 300. PartialTake was never exercised (no bread plan reached a take).
        - Flour (1110) never used: Flour's goal value is 0, and as the input of 11029 it is always unknown.
        - Arm F moved because valuation reads the set C catalogue (Make goals 181 -> 254 on day 1, seed 900001), not forage physics; first tick not traced.
      - [x] **Per-switch paired runs under set C** (5 seeds x 15 days, both regimes; 11 arms plain, 4 on farms:4): no arm made bread on more than 2 of 5 seeds, none with finite forage; flour 0; made nutrition per chain tick 0.37-0.65 against 14.0. CHAIN, P'+WC+PT and P' (farms:4, infinite) fail the retire rule; the rest are level with B. Nothing qualifies; nothing flipped.
      - [x] **BreadPlan** (`--p3` bit 23, `0x800000`, default off; agent report; 78bb15e, merged as 0152d1e; `D28_PHASE3_RESULTS.md` D7): the diagnosis's brain change, tried once. Water vessel a means at the water's own depth (an ordinary sub-goal when none is known); a made ware with no own worth gets, per unit, the best own worth of a ware it feeds divided by the units its recipe takes (known recipes at reachable stations, one level). Bakery reachability left alone (a true unknown; ToldStations is the remedy). Neutral when off (R151: 20/20 day hashes equal on C1 and C6 against f52d8a1, outputs byte-identical; pins pass; `--memo-check` clean with it on). Lead verification of the merge: see DEV_LOG final line.
        - [ ] **Goal not met.** farms:4, 5 seeds x 15 days, infinite forage, B -> B+BreadPlan: flour milled for the first time (10 units on 3/5 seeds), bread-chain wheat takes 5 -> 39, but bread 36 (1/5 seeds) -> 0, alive 346.2 -> 342.6, births 126.2 -> 120.8, made share of eating 0.047 -> 0.018. Every BreadPlan arm fails the retire rule; finite forage alive lower on 5/5 seeds. Stays a research switch, not in P'.
        - Where it stops next (seed 900004): the whole-lot TAKE mask (285 takes planned, 15 submitted; lots too heavy on 427 person-ticks, liftable on 6); labour diverted to intermediates (Make Charcoal 1,011 station steps, 3 completed); score (bread lost 8,513 times as a top-6 candidate, mean gap 283).
      - [ ] **Next:** (1) the owner's carry-sized TAKE ruling, now first; (2) bounded intermediate worth (value an intermediate only while one of the person's own plans needs it; not tried); (3) continue the B5 runs and a multi-seed before/after on one build pair.
      - [x] **B5 long runs on set C** (long-run agent report; `D28_LONG_EXPERIMENTS.md` section 6 "B5: set C food physics", branch `d28-longrun`): frozen B5 = fe37b5e (`out/d28/frozen-fe37b5e`, code hash 1c3c9f61b054e4f7de194bf1ec7aa7e2), research defaults, `--phase3-obs 1`. C2 900002 to day 806 (checkpoint day 800: 470 living, generation 32); C1 900001 to day 702 (checkpoint day 700: 378 living, generation 29); no extinction; checkpoints kept in `out/d28/b5-setc/*/checkpoints`. **No flour or bread in either run**, no crop planted after day 300, crafted goods per person still decline. Days 1-300 against C2 on B3 and C1 on B4 (different builds, one seed each: differences not attributable to set C): living at day 300 437 -> 464 and 442 -> 466; crops planted 18 -> 8 and 19 -> 8; made-food share of nutrition produced 0.3% -> 0.2% and 0.3% -> 0.3%.
        - [ ] Continue both to 1,000 days from their checkpoints; a multi-seed before/after on one build pair.
    - [x] Per-switch paired runs (5 seeds x 15 days, both forage regimes): six switches retired (CropDemand, GrowFrame, WaterCarry, StoreVisible, PartialTake, DepositFood); the rest form P' = `--p3 0x3bfccf` (`HeuristicPolicy.P3Kept`).
    - [x] Smelting reachable: autonomous smelts and an iron tool on 3 of 5 iron-mine seeds with every switch on (30 days), from endowed ore.
    - [ ] **Not met: the advanced economy does not yet out-feed foraging autonomously.** Final F/B/P' (10 seeds x 30 days): nutrition per food-work tick F 2.24, B 1.94, P' 2.06 (infinite forage); finite forage F 0.96, B 0.92, P' 0.92, and P' loses survival on 10 of 10 seeds (91.5 against 99.0 alive). No bread in any final P' run; made food under 4% of what is eaten; made nutrition per chain tick about 10% of the bound.
    - [ ] Blockers (`D28_PHASE3_RESULTS.md` section 9): the legality mask probes TAKE with the whole lot (needs a ruling; 5 Dec: approved by D30 and applied as the runner default, 9d141d3a); P' finite-forage survival loss (bisect, ChainOdds first); ore collection needs operating food in the mine's store (DepositFood retired; no-overfeeding fix not re-measured); iron tools wanted by people who do not know the deposit; scythe, shovel and paddle need iron; only strong beer pays among level recipes; seven building types never used; no tool wore out in 30 days.
    - [ ] No Phase 3 switch is default-on; no switch moved a pin (the only re-pin of the run is set C's physics change, R158).
  - [x] **WP5 long experiments (A4)** on frozen builds labelled B1-B4 (R147; `D28_LONG_EXPERIMENTS.md`, merged at cd9e80b): 12 runs to 300 days, 5 to 1,000 days, one to 3,000 days (C2 seed 900002, B2: 118 generations, 14,153 ever lived, 216 living, 3.80 h); no extinction; B2/B3 like-for-like at 1,000 days byte-equal with B3's heap flat at 53-55 MB. Findings: populations plateau and drift down; production collapses after the founders and people revert to foraging (made food 0% by day 300, no crop after day 120, no tool wears out); archetype shares return to about thirds (label redrawn); newborn health falls; P' arm's day-60 lead does not persist at day 300. At most two seeds per arm; hand-written heuristic.
  - [x] **WP6 evolution audit** (`D28_EVOLUTION_AUDIT.md`, read-only): genome, pedigree and cultural knowledge transmission run; heritable variation that reaches behaviour is almost only fertility, health, lifespan and curiosity; the Hawk/Dove label is redrawn at every birth; trait-scale mismatch (R146, owner question); recommended architecture (four stores, Darwinian default); proposed first experiment E1 (owner). Readiness gates for neural work: see NEXT_RUN_PROMPT "State at hand-over (4 Dec)".
  - [x] **A5** exact optimisations only: no approximate physics or reduced intelligence was introduced.
  - [x] **Evening of 4 Dec: `god-train health`** (3fc0e68; `AgentScripts/sim-health.ps1`; `HealthCommandTests`): one screen, PASS/FAIL, exit 0 on pass, 70-120 s; eight checks (determinism, save/load at a day boundary and mid-day, `--memo-check 1`, release/overlay against retained, `SimInvariants` and id allocators at every day end, vital signs). Lead ran it: PASS before and after set C. It found two stale invariants, fixed without sim change (Geo-3 R154, U-C6 R155).
    - [x] One-tribe harness: `--tribes 1` worlds fail the invariants on day 1 ("dead npc N has no cause"; the harness removes the second faction at tick 0 without a death cause). Not fixed on 4 Dec; printed as a footer note. **Fixed 5 Dec (2bde5fd0, R163):** a tick-0 death with no cause is accepted as a setup removal; no pin moved.
  - [x] **Evening of 4 Dec: replay viewer History tab** (9f69bb0; `tools/replay-viewer/README.md`; lead checked it in a browser, no console errors): `god-train research-export` (15 tests in `D28LongrunTests`), ten history panels for the B2/B3/B4 long runs each labelled with its build and tagged observed / assigned / inherited / learned / machine; seven 5-day era replays on B2 in `LocalData/demo_2026-12-04/` (not committed); person lineage in the person panel. Rough edges: per-tribe territory line indexes by day within the recording; production per person divides by the living at each window's end (captioned).
    - [x] B5 (set C) runs in the History tab (four histories labelled "B5 (set C)"), a "compare with" control (second run drawn dashed on population, made-food share and crafted goods; a B5 run preselects its "before"), and era replay e8 "Day 801-805: set C (B5), generation ~32" (about 26 MB, cause of the size not looked into). Long-run agent report (081f732); agent checked it in the browser; lead re-check after merging.
  - [x] **Evening of 4 Dec: static-audit and shared-code fixes:** the recording DTO field `Carry` -> `Carried` for the goods-writer audit (R156); world setup moved into `Assets/God/World` (God.World, R157), proven no-change by the pins.
  - [x] **Verification: met with two recorded exceptions (not clean).** Each merged batch: compile 0 errors and targeted tests (perf batch 3 set 84/85; Phase 3 batch 3 set 462/463). The targeted sets did not include the static audits (R152): the full suite at cd9e80b (`wt-lrs/out/suite_final.txt`) found `Static_PersonLoopsUseIsPerson` and `UN6BrainTests.Brain_Budget` broken by perf batches 2-3 (God.Sim 683/684; God.Runner 1,006 passed, 1 skipped, 2 failed with `H1_H2_H3`); fixed in 575d72e. Full suite at 575d72e alone (`wt-lrs-d28-perf/out/suite_final2.txt`, 39 min): God.Sim 684/684; God.Runner 1,006 passed, 1 skipped, 2 failed: `H1_H2_H3` (known gate) and `Motor_Scale_NoAllPairs` (ratio 2.3005 against 2.3; machine-sensitive, fails the same way on the WP1 binary; R153). Neither weakened. Lead re-check at 311edfc: compile 0 errors, `Static*` 11/11, `Brain_Budget` and D18Tests 10/10. A default-off leak (a9c0824, fixed e46a56b) was found by every-day hash comparison, not by the pins (R151). Unity EditMode not run.

- [ ] **5 Dec run (owner D30 WP1-WP6; register D30.1-D30.9; rulings R159-R174).** Two objectives only: complete the physical prehistoric economy and a competent reference heuristic. Neural training and Unity work paused. Six streams in worktrees merged one at a time by the lead (R174). Hand-over: NEXT_RUN_PROMPT "State at hand-over (5 Dec)". "On unity/poc" below means on 59776f69, the head at the time of writing; "branch only" means not merged then.
  - **WP1 physical and economic correctness**
    - [x] Carry-sized TAKE legality mask, runner default (`--take-mask carry`; 9d141d3a; `D30_MECHANICS.md` 1): the mask agrees with the motor on 327/327 counted randomised rounds; historical `--take-mask whole` byte-identical to dc439fc on C1 and C3. Owner approval: D30.2.
    - [x] Explicit food accounting, runner default (`--food-accounting explicit`; 0317466f, merged with the R161 ration batch): catalogue servings, no compounding, keep days, made food spoils; `Audits.FoodServings`; legacy accounting proven with the catalogue held fixed (R161). Keep days and ration inputs provisional (owner).
    - [x] Water physically accounted and vessels reusable (`D30WaterCycleTests`; no code change). Water-point rule declared (R161 (4)); owner to confirm.
    - [x] Maintenance audit (faeae49d): the workbook defines no building, furnishing or road decay or repair; tool wear is the only maintenance. [ ] Building wear and repair: owner question M1.
    - [x] Catalogue A on `unity/poc` (6fa1ee44, a56d117b): ranged combat with ammunition (bow, sling, arrow), tally and message tokens, rattle alarm, watch post, stall exchange, shared play, hunting spear, aliases resolved (`aliasOf`, 14 rows). [ ] Market BLD-036 and the memorial stone: branch `d30-cata` only (09ec157e).
    - [x] Catalogue B on `unity/poc` (merged at b3b80c04): ferry, ship, ferry yard, shipyard, port, passengers, fish basin, living display fish, cattle draught as a plough, shearing keeps the sheep. [ ] R162 (Coast designs on a shore water point): branch `d30-catb` only (5ab1ee1e); without it shipyard, ship and port are not reachable in the shipped worlds.
    - [ ] **Rows still open (blocker), from `D30_CATALOGUE_A.md` and `D30_CATALOGUE_B.md`:** sun marker OBJ-099 (no time-of-day percept; owner); Gamekeeper's Hut BLD-003 and Ranger's Hut BLD-007 (no physical effect in the workbook; owner); land vehicles, carts and pack animals (no workbook row; owner); animal feeding, ageing, death and sheep breeding (no workbook numbers; owner); seasons and weather for crops (no workbook row; owner); weapons for hunting (workbook says combat; owner); story circle (no content or skill mechanic), climbing frame (no need cost), low jump platform (no placement-on-water rule); market BLD-036 (branch only); shipyard BLD-020, ship OBJ-074 and port BLD-050 not reachable without R162 (branch only); the next recipe needs the recipe knowledge bits raised (128 of 128). Functional duplicates kept with their blocker: charcoal kiln recipe 11051 dominated by the hearth's 1051 (productivity, out of scope); cool storage chest plain storage until a spoilage-slowing mechanic exists; drink counter has no container row. Mechanical "no fixture" (none failed): six wild forage foods, waste, 17 buildings (`ROW_STATUS.md`, mechanical column).
  - **WP2 reference policy**
    - [x] One reference policy is the default (R160; 41c09324, 64209bc8, 2db4d4f8); `--policy legacy` reproduces the planner before D30, proven on C1 and C6 over 20 days at each re-pin. The D28 switches folded in or kept as named off alternatives; BreadPlan deleted; the per-switch retire rule superseded (R159).
    - [x] Checkpoint 3 (ac940542): crop cover by own eating, DepositFood at the seed plot (crop fragility fixed: health 10 days 0 -> 23 crops planted), made food first, SpoilSaving, memo fix. [ ] e63a10bf (failed make returns at its crop's ripening; vessel kept; agriculture 3/3, individual 18/45) and the grain diagnostic: branch `d28-phase3` only.
    - [ ] Not met: grain does not reach a mill or a bakery in groups; durable goods without a felt use have no value; the depth-2 construction-material gate; upgrades; never-used buildings; knowledge transmission not evaluated (NEXT_RUN_PROMPT, "Intelligence limitations").
  - **WP3 competence benchmarks**
    - [x] Harness: individual, community and settlement tiers with forage-only controls, criteria fixed before results, mechanical kept apart from autonomous (`god-train competence`, `AgentScripts/competence.ps1`; R170); station families; abandonment causes; maintenance line.
    - [x] Individual, mechanical: 45/45 chains and 63/63 station recipes (e1a8e75a).
    - [ ] Individual, autonomous: reference 15/45 at e1a8e75a, 17/45 at ac940542 (18/45 on `d28-phase3` e63a10bf); legacy 12/45. Fails: textiles, beer, ration, mining, metallurgy, tools, weapon-threat, construction, mostly pottery.
    - [ ] Community: 1/12 (reference, e1a8e75a and ac940542), legacy 0/12. C3 fails almost everywhere: 35% more food-work ticks than the control for 1% more nutrition (e1a8e75a).
    - [ ] Settlement: 0/9 for both policies (S2, S3, S5 fail in every world; e1a8e75a, ac940542).
    - [ ] The economy does not yet beat exclusive foraging when run by the heuristic in any group tier.
  - **WP4 social**
    - [x] SocialWP4 (`--social 1`, default off; 12484e13 to 27ae207e): coercion by relatedness (R167), odds, witnesses and memory; one deterrence estimate for retaliation, defence and flight (R166); possession by memory (R165); kin help after a fetch; exchange route and reneging by estimate; witness cost of a take; `god-train social`. Neutral when off (R151, C1 and C6, 20 days).
    - [x] Blow strength by body is the runner default (R164); OldDefault keeps the flat blow.
    - [ ] Observed in the benches: coercion and yielding where a hungry, better-armed person meets an unrelated holder of food; retaliation; flight by estimate. Never: defence of another (0 everywhere), stand-bys (0). Rare: completed exchange (0-1 per community run). Not built: guarding stores, accumulation for expected scarcity. Assigned personality only; no inherited strategy is claimed.
  - **WP5 integrated demonstrations**
    - [x] Ten scenario entries prepared with criteria fixed before running (`-Tier wp5`); world keys `agri`, `metal` (seeds by forward search: 900002, 900007, 900013); `--community-obs 1` on `heuristic` and `research`; "invest tools made" measurement bug fixed.
    - [ ] Smoke baseline only (54440aa4, before reference checkpoint 3, catalogue B, social checkpoint 2): developed passes on 7 of 9 seed-worlds; agri, metal, construction, consequences fail; wilderness, investment, generations NOT EVALUABLE at smoke length. No 12-day or generations run was made: the smaller benchmarks have not passed (D30 WP5).
  - **WP6 completion and verification**
    - [x] Six-column audit regenerated (`god-train row-status`; `ROW_STATUS.md`): outstanding entries defined 6, mechanical 36, reachable 9, planner 100, autonomous 301, integrated 332 (a205e1a7). [ ] Run columns not re-measured after catalogue A/B, reference checkpoint 3, blow by body, social checkpoint 2.
    - [x] One reference configuration (R160), alternatives retained only as named off options.
    - [x] Every intentional rule change re-pinned in one recorded batch with old -> new history in the pin comments; legacy neutrality pins (M4, M5, F1, Demog*) unchanged all day.
    - [ ] Bench exactness references: p12, p72, p225 last measured at 6b8d1025; p450, p600, p1200 not re-measured on 5 Dec.
    - [ ] Final full suite: not recorded in any result document; LEAD-VERIFY (5 Dec) in DEV_LOG. Targeted sets and `sim-health.ps1` PASS per stream (NEXT_RUN_PROMPT, "Verification recorded").

## Later slices (not started; branches kept)
- Slice 3 exchange and conflict: `unity/un8a` (strike, equip, treat), UN7 (not started)
- Legacy isolation polish: `unity/un9`
- Slices 4–7: population start (UN5), groups, settlements, scale
