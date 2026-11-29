# Implementation checklist (D11)

The only plan in force. Decisions: `docs/civdiv/OWNER_DECISION_REGISTER.md` (D9, D11, D14). **D14: neural training paused; heuristic reference brain first.** Design detail: `docs/unification/UNIFICATION_DESIGN.md` §D9 (read only the parts a task needs).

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

- [ ] E1 Full catalogue (D17.1): every workbook row (138 objects, 65 buildings, 12 needs, 12 controls) tracked in `docs/unification/catalogue/ROW_STATUS.md` for definition, reachability, mechanics, usefulness, planner support, autonomous demonstration and integration; dependency order; provisional costs, cycles and missing interactions resolved; take-event ware ids, repetitive TAKE, rare upgrades and narrow manufacturing investigated (29 Nov E1 run, not ticked: row status generated for all 239 rows (`god-train row-status`); tier 1 activated (4 stations, 8 objects, Treat, Equip); held-out 6x12x60 d distinct made-and-used goods per seed 3.55 -> 6.35, 15+ on 0/20 (target not met), objects autonomous on 15/20 seeds 17 -> 21; takes -53%; ware ids in take events fixed; 120 d: S3/S4/S5/S6 20/20/20/18 (S6 was 20/20), R98 20/20, mean d120 555 (S7 581), starvation 300 (225); `docs/unification/catalogue/E1_REPORT.md`)
  - [ ] E1-D18 Economic causal chain (D18; inside E1/E4 scope, no new stage; evidence `docs/unification/experiments/SENSITIVITY_2026-11-29.md`)
    - [ ] Runner experiment options (D18.6), defaults byte-identical: forage places and regeneration, founder gear share, personality mix, initial-knowledge share, personality offsets; port `SENSITIVITY_HOOKS_2026-11-29.patch` into `HeuristicRun` options, not sim-source env reads
    - [ ] Runner counters (D18.4): store withdrawals (own or communal) separate from coercive acquisition (from another's carry, store or sleeper; under threat); follow each acquired lot to its later use (consumed, used in a recipe, equipped, handed on, lost)
    - [ ] Finite regenerating forage and scarcity (D18.2, P2): forage stock depletes and regrows seasonally, so fewer places measurably bind (sweep 2: 4 -> 1 places per hex cut foraging only 3%)
    - [ ] Meaningful tool benefits and productive food chains (D15.4): tools speed collection and construction, and processed food out-feeds forage net of inputs, so a founder with gear or recipes shows a lasting advantage in a paired run
    - [ ] Storage and geographical interdependence: stored food carries people through scarcity; raws are spread so that no settlement is self-sufficient
    - [ ] Specialisation audit (D18.3): find out why exchange stays at 2-8 per 3 seeds and whether trade or production mechanics stop specialists gaining; fix generic blockers only
    - [ ] Gate: in paired 6x12 runs, productive founders out-survive and out-reproduce pure foragers on most seeds, then a 120-300 day multi-generation validation of the best configuration; no classes, professions or fixed strategies (D18.7)
- [ ] E2 Factions and communities (D17.2): kinship, birth tribe, settlement, familiarity, relationships and allegiance separated; same-faction perception and conflict rules audited; join, leave, split, merge, found, defect, ally; factions decline, are absorbed or go extinct
- [ ] E3 Evolutionary competition (D17.3): inherited variation with trade-offs, mutation and recombination; genes, learning and culture distinct; in-sim experiments for Hawk, Dove, Retaliator, Bully, Prober-Retaliator, Sucker, Cheat, Grudger, Tit for Tat, Bourgeois, kin selection, free-riding; strategy frequencies and invasion resistance measured
- [ ] E4 Technology, exploitation and conflict (D17.4): technology changes productivity, food, housing, transport, health and fighting; Equip, armour, Treat, concealment; raids, defence, coercion and displacement from individual decisions and communicated group intentions; conflict within factions possible; peace stays viable
- [ ] E5 Unity live view and profiling (D17.5): minimal 3D view over snapshots and events; profile 72, 600, 1,200, 2,400 NPCs; optimise only where measured; no camera-dependent outcomes
- [ ] E6 Evidence (D17.6): viewer biographies, families, intentions, relationships, possessions, skills, chains, membership histories; multi-generation runs on several seeds with controlled comparisons and fresh final seeds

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

## Later slices (not started; branches kept)
- Slice 3 exchange and conflict: `unity/un8a` (strike, equip, treat), UN7 (not started)
- Legacy isolation polish: `unity/un9`
- Slices 4–7: population start (UN5), groups, settlements, scale
