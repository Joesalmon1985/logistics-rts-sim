# S6 report: new settlements (H15, P6), housing kept (R98), cost-aware takes, scale

Branch `unity/poc` (R91: one agent plus one Sonnet helper on the trace exporter and viewer). From `83a5d81`. Unified mode only; legacy branches untouched. The heuristic brain is scripted reasoning over the percept and the catalogue (mechanical/reference evidence), never learned. Numbers: `S6_NUMBERS.json` beside this file (three arms on held-out 900001-900020, 6 x 12, 120 d, and the scale checks). Full suite: `FULL_TEST_OUTPUT.txt`.

## Verdict

| Gate (held-out 900001-900020, 6 x 12, 120 d) | Result |
|---|---|
| **A founded settlement still occupied on the last night** | **20/20** (bar 15/20) |
| S5 gate kept | 18/20 (900003 and 900016: no kin defence landed; 900016 also no retaliation) |
| S4 gate kept | 20/20 |
| S3 gate kept | 20/20 |
| **S6 gate, all criteria on the same seed** | **18/20, met** |
| **R98: alive d120 >= 85% of alive d60** | **16/20, met** (S5: 14/20) |

The table judges the final build. The S6 gate as given asks for ">= 15/20 seeds with a surviving new settlement; S3, S4 and S5 kept on >= 15/20". Both hold. I report the stricter per-seed conjunction too (18/20).

**An honest caveat on H15.** The S5 brain already founds settlements under this metric. Re-measured with `--found 0` (identical to S5: same births 7,900 and deaths), it founds 202 and passes the founding criterion on 18/20 seeds. Housing pressure makes people build collection shelters at the source nearest to where they stand. When they live away from home, a cluster forms there. S6 adds a deliberate move driven by crowding and makes founding more robust: 20/20 seeds, 53 surviving settlements against 37. It does not make founding possible for the first time.

## The observer (runner side, read only) and the refinement

Once a night (0.9 of the day), the operational buildings are grouped into clusters: single linkage within the settlement radius, 6. Each cluster is then classed:

- A **home settlement** stands at a start hall, or formed **before day 10**.
- A **founded settlement** is a later cluster that meets all of these:
  - it is not linked to an earlier settlement;
  - it has **2+ buildings**;
  - **3+ persons** are asleep in it;
  - **at least one** of them slept in another settlement within the previous 5 nights.
- **Identity** is kept through the buildings. When clusters merge, the oldest id wins.
- **Survival** means 3+ asleep on the last night, and not merged into a home settlement.

**Why the refinement:**
- There are no start buildings. Each tribe's first collection shelters stand at several raw clusters by day 5.
- Without the day-10 rule, those first places would count as foundings (a smoke run had 63 "foundings" in 60 d, most on days 0-5).
- The mover rule makes "founded" mean that people left a settlement. A cluster that no mover founded is reported separately (`other_later_clusters`, 0-3 per seed).

## What was built

### 1. Founding from crowding (`HeuristicPolicy.Found.cs`, goal `Found` = 23)

**Crowding belief** (0-1000, the person's own percept):
- It counts the others within 2 nodes:
  - while it drinks or eats at a means within 1 node;
  - while it lies under a roof at night.
- Each other person adds 120 to the target (capped at 1000). The belief moves 1/24 of the way to the target at each such decision.
- A roof that refuses it as full adds 150.

**A new place.** It looks only when crowding is >= 450 and it has no infant of its own near. A candidate is a water point it remembers or was told of (S4 told places), and it must:
- lie more than 13 nodes from where it last slept;
- be at most 45 nodes from where it stands;
- have no building or site it knows of within 8 nodes;
- have, within 6 nodes, a source of a ware whose collection shelter it knows. That shelter must give sleep and need no carried material (labour only).

Candidates are scored 1000 - 10 x walk + 80 x forage places (up to 3) + 30 x raw sources (up to 4) - 20 x distance to the source.

**Value of moving:**
- crowding x (300 + curiosity/4 + (1000 - risk aversion)/4 + (1000 - sociability)/8) / 1000;
- plus the places, valued at the larger of housing pressure and crowding/2;
- less labour/6, 10 per material unit and 3 per node of walk;
- plus 60 + sociability/10 when its company is within 3.

It enters the stack like every intention: x (500 + patience)/1000, less half the opportunity cost.

**Plan:**
1. Walk to the place.
2. Within 6 nodes of it, run the S5 House frame **anchored at the source near the new place**. The frame only works sites there.
3. With 2 known buildings there (or 1 after 8 days), the place is where it **lives**: a roof within 6 of it counts as 6 nodes nearer at night. Its crowding is halved.
4. With nothing begun after 4 days, it gives the place up.

**Company.** Its company comes along through the existing S3/S5 rules: it accompanies, and it sleeps in the building its company lies in. Nothing assigns anyone; there is no coordinator, no build order and no per-object code. Settlement count and territory are outcomes.

### 2. Cost-aware takes (priority 4; `HeuristicPolicy.Combat.cs`)

A take from a sleeper's carry or a store now subtracts what the take costs the taker, by its own beliefs:

- **Trust** it holds in the person: trust x 0.5 x (500 + reciprocity)/1000.
- **Familiarity** with the person: min(familiarity, 1200)/4 x (500 + sociability)/1000.
- **Risk of a blow back:**
  - 250 for a sleeper (it finds the taker on waking, S5);
  - plus 120 per onlooker who could side with the victim;
  - the sum x (400 + risk aversion)/1000.
- A person who took or struck first costs half.

The runner reports `takes_declined_by_cost`; `--takecost 0` turns the cost off.

### 3. Runner, trace and viewer

- **Runner:** the observer; places per person and the roofed share every 10 days (the housing ratio); thirst deaths per seed; the S6 gate; `--found 0` and `--takecost 0`.
- **Trace (helper):** `settlement_founded` events, `meta.settlements` (with kind) and `meta.tribe_settlements` per day.
- **Viewer (helper):** rings around new settlements, a founded list, a per-tribe settlement chart, and an "S6: " fallback label.

## Numbers (held-out 900001-900020, 6 x 12, 120 d; sums or means over 20 seeds)

| | S5 brain (`--found 0`) | Founding only | **S6 final** (founding + take cost) |
|---|---|---|---|
| Mean alive d60 / d120 | 224 / 207 | 224 / 204 | **244 / 240** |
| Seeds d120 >= 85% d60 | 14 | 11 | **16** |
| Births | 7,900 | 7,854 | **8,624** |
| Thirst deaths (of them, born in the run) | 673 (630) | 655 (607) | **592 (566)** |
| Exposure / wound deaths | 121 / 396 | 152 / 352 | 135 / 177 |
| Founded settlements / surviving at d120 | 202 / 37 | 224 / 47 | **214 / 53** |
| Seeds with a surviving founded settlement | 18 | 19 | **20** |
| Founding chosen / settled / given up | - | 11,978 / 1,048 / 9,770 | 13,422 / 1,008 / 11,028 |
| Dwellings (BLD-008) completed | 876 | 609 | 689 |
| Landed strikes / theft retaliations | 5,635 / 1,316 | 5,167 / 1,485 | 2,290 / 0 |
| Take submissions / takes declined by cost | 347,136 / - | 327,142 / - | 316,739 / 2,060,285 candidate evaluations |
| Observed exchanges | 631 | 568 | 647 |

**Housing ratio** (S6 final; mean over seeds):
- Sleeping places per living person: 3.44 (d10), 4.41 (d60), 5.91 (d120). The S5 brain: 3.47, 4.85, 6.98.
- Share asleep under a roof at the night sample: 0.81 (d10), 0.71 (d60), 0.68 (d120). The S5 brain: 0.81, 0.72, 0.72.

So places are not the binding constraint: there are 6 places per person at d120, yet about 30% sleep out of a roof at the night sample.

**Founded settlements** (S6 final, 214 founded):
- Founded by each birth tribe (majority at founding): 27-42 each.
- 5.8 persons asleep at the peak on average. 2.8 of the founding sleepers had moved from another settlement.
- 166 were occupied for 30 or more days.
- Many later grow into a neighbouring settlement and merge. Merged ones do not count as surviving.
- Per seed lists are in `S6_NUMBERS.json` (`settlements_per_seed`).

**Findings:**
- **Thirst deaths are children's deaths.** 566 of 592 are of persons born in the run; infants take drink from food. Adults rarely die of thirst at crowded water points. The lever is feeding and care of infants, not water access. S6 lowered them a little (-12%).
- **Founding alone did not help R98** (11/20, noise included). The R98 gain and the gain in births came with the take cost. Strikes fell from 5,635 to 2,290 and wound deaths from 396 to 177. Theft-driven retaliation fell from 1,316 to 0: takes from sleepers are now rarely worth their cost.
  - The remaining TAKE submissions are mostly takes from stores and the ground. The S5 counter does not separate them, and I did not add that split.
- **Founding is costly and often given up.** 11,028 of 13,422 chosen places were given up within 4 days. Needs pull the walker back to known water; a source may have no legal site. 1,008 persons settled at a place they chose. The rest of the foundings come from housing pressure, as in S5.
- **Two seeds lost the S5 criterion** for a kin defence landed (900003 and 900016). With fewer thefts and blows, there were no blows on kin to answer. The S5 gate needs conflict to happen; S6 lowered conflict by people's own weighing.

## Scale (seed 900003, `god-train heuristic --tribes 6 --persons N`, one worker)

| Run | Alive at end (founders + born) | Births | Deaths | Founded / surviving (homes) | Places per person / roofed share at end | Strikes / takes / declined | Wall ticks/s (1 thread, machine loaded) |
|---|---|---|---|---|---|---|---|
| **6 x 100, 40 d** | 1,297 (600 + 874 born) | 874 | 177: thirst 70, exposure 60, disease 22, wound 11, starvation 8, childbirth 6 | 4 / 1 (43 home clusters; 3 founded merged into homes) | 1.47 / 0.47 | 152 / 4,833 / 211,884 | 84 (48,000 ticks in 569 s) |
| **6 x 200, 25 d** | 1,792 (1,200 + 828 born) | 828 | 236: thirst 139, exposure 54, disease 31, wound 5, starvation 3, childbirth 4 | 1 / 0 (41 home clusters; the one founded merged into a home) | 1.05 / 0.40 at d20 | 94 / 2,091 / 327,759 | 44 (30,000 ticks in 686 s) |

**Load.** Both timings ran next to other jobs:
- the two traces;
- the full test suite;
- the 6 x 100 run, during the three 20-seed arms;
- the 6 x 200 run, next to the suite and the traces.

So ticks/s is a lower bound. S5 measured 6 x 100 x 25 d in 364 s (about 82 ticks/s, alone).

**At 600-1,200 persons, founding as defined here is rare in 25-40 days.**
- Every tribe's first days produce many clusters: 41-43 homes.
- People did choose and settle new places: 2,132 chosen and 320 settled at 6 x 100; 2,338 and 510 at 6 x 200.
- Those places lie close to dense home clusters and merge into them.
- Housing is the binding constraint at this density: 1.0-1.5 places per person and 40-47% under a roof, against 5.9 and 68% at 6 x 12.

## Owner questions (lead defaults applied)

| # | Question | Default |
|---|---|---|
| S6-1 | Observer: "founded settlement" = a cluster formed on day >= 10 (earlier ones are home), 2+ buildings, 3+ asleep, at least one mover from another settlement within 5 nights; survival = 3+ asleep on the last night, not merged into a home | as built |
| S6-2 | Crowding weights: 120 per other within 2 at water, food or a roof at night; smoothing 1/24; full roof +150; moving weighed from 450 | as built |
| S6-3 | Founding: sites more than 13 from where it slept, up to 45 away, no known building within 8, a labour-only sleeping collection shelter's source within 6; give up after 4 days; settled with 2 buildings (1 after 8 days); a roof at home counts 6 nearer | as built |
| S6-4 | Cost of a take: trust, familiarity, blow-back risk (250 for a sleeper, 120 per onlooker), halved for one who took or struck first | on (`--takecost 0` off) |
| S6-5 | S6 gate refinement: per-criterion bars (>= 15/20 each) as given; the per-seed conjunction is also reported (18/20) | as given |
| S6-6 | The S5 gate's kin-defence criterion fails where conflict is rare (2 seeds). Keep it as is, or count a kin defence only where a blow on kin happened? | kept as is; reported |

No catalogue, tuning or hash-changing world balance change: CatalogueHash is unchanged (`57fd70b4...`). The founding and take-cost parameters are brain parameters (heuristic policy fields).

## What is not done or not shown

- P6 territory beyond settlements (claims, borders) is not built. Per-tribe settlement counts are reported; the gate did not require territory.
- Founding moves single persons. A group plan ("let us go") is not built; company follows only by the existing sleep-beside and accompany rules.
- Most chosen places are given up. A better site belief (whether a source has a legal site) would reduce wasted walks.
- R98 is met on 16/20 at 120 d. I did not run 160 d.
- At 600-1,200 persons, founded settlements merge into growing home clusters (1-4 founded, 0-1 surviving in 25-40 d). The day-10 home rule and the merge rule are calibrated on 72 persons.
- Concealment (H10), Equip and Treat, raids: unchanged and not built.
- Thirst deaths are lower but still mostly infants and children. Infant feeding was not changed.

## Trace

Recorded locally, not committed (`.git/info/exclude` has `s6_*`):

- `tools/replay-viewer/samples/s6_6x12_120d_500004.json` (+ `.js`), hash `16a12097ebd516f7` (164 MB). It holds 13 founded settlements, 5 occupied on day 120, and per-tribe occupied settlements at d120 of 1/4/2/5/4/1.
- `tools/replay-viewer/samples/s6_6x100_40d_900003.json` (+ `.js`), hash `906d7eaea35dc43b` (170 MB). It holds 3 founded settlements (by the trace's observer cadence) and per-tribe occupied settlements at d40 of 5/1/4/6/3/3 (home ones included).

The viewer labels them "S6: " (fallback label for traces with settlement data). Rings mark new settlements, a list shows those founded, and a chart shows per-tribe settlement counts.

## Tests

- **New:** `S6Tests` (2):
  - the observer: a home cluster in the first days is not a founding; 2 buildings slept in by 3 who moved from home is one; an empty settlement on the last night is not surviving;
  - the mind hashes the S6 state.
- **Targeted** while building:
  - 48 tests passed: Percept_LocalOnly, Brain_Budget, Catalogue_Tests, S3Tests (incl. save/load), S4Tests, S5Tests, HeuristicBrainTests, SmokeParity, UN0RunTests, P1WorldBalance;
  - then 17 tests (incl. P5): 1 failure, the first S6 observer test, written before the day-10/mover rule. It was rewritten and passes.
- **Determinism / neutrality:** `--found 0 --takecost 0` (via the v2 build) reproduces the S5 final numbers exactly (births 7,900, every death cause equal).
- **Full suite** on the final code (`FULL_TEST_OUTPUT.txt`): God.Runner.Tests 436 passed, 1 skipped, 0 failed (30 min). God.Sim.Tests 674/675: **`World_Scale_NoAllPairs` failed**, a wall-clock bound of 0.5 ms per tick (0.61 ms measured).
  - The suite ran beside the traces and scale runs. Alone afterwards the test measured 0.63 ms, then 0.63 ms again.
  - With the S5 brain code checked out, it measured 0.76 ms (then the tree was restored).
  - The test turns decisions off (`UN6.Decide = 0`), and S6 changed only brain, runner, trace and viewer files.
  - So this is the machine's timing today, not S6. The bound and the test are unchanged..
- check-game-compile: 0 errors before each commit.
