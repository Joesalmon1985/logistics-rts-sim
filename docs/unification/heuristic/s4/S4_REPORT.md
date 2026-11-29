# S4 report: communication, exchange, promises, sharing, specialisation, communities (H7-H10, H12, H14)

Branch `unity/poc` (R91, one agent plus one Sonnet helper on the trace exporter and viewer). From `4c1a6e3`. Unified mode only; legacy branches untouched and the legacy pin tests pass. The heuristic brain is scripted reasoning over the percept and the catalogue (mechanical/reference evidence), never learned. Numbers: `S4_NUMBERS.json` beside this file (`final_at_7c8f5a9`, `first_run_at_036c612`, and the S3 baseline re-measured at `4c1a6e3` with the S4 runner). Full suite: `FULL_TEST_OUTPUT.txt`.

## Verdict

**The S4 gate is met: 20 of 20 held-out seeds (900001-900020), 6 tribes of 12, 120 days, `god-train heuristic`.** Every seed meets all four criteria.

| Criterion (per seed) | Seeds | Numbers |
|---|---|---|
| S3 kept: population at day 120 above zero, with adults born in the run | 20/20 | alive d120 mean 109 (70-164); S3 baseline 101 (53-131) |
| At least one voluntary exchange | 20/20 | 222 exchanges in all, 2-22 per seed. An exchange is two hand-overs in opposite directions between the same two persons within 2 days, observed from `ItemMoved` events. |
| Told knowledge used | 20/20 | 62,079 USEs of places first known by being told; 174 sites placed of designs learned by being told |
| Known designs per living person at day 100 at least 2 x the S3 baseline (0.07, so a bar of 0.14) | 20/20 | mean 2.97 (2.24-3.79); S3 baseline 0.07 (0.00-0.25) |

| Seed | Alive d60 | Alive d120 | Born adults d120 | Exchanges | Told places used | Told designs placed | Designs/person d100 | Promises broken | Groups (3+) | Spanning tribes | Met |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 900001 | 187 | 122 | 105 | 10 | 4305 | 11 | 3.35 | 0 | 8 | 2 | yes |
| 900002 | 174 | 164 | 132 | 7 | 6857 | 10 | 2.74 | 0 | 13 | 3 | yes |
| 900003 | 236 | 83 | 77 | 2 | 2495 | 7 | 2.87 | 0 | 13 | 6 | yes |
| 900004 | 175 | 112 | 93 | 14 | 2027 | 8 | 2.45 | 0 | 11 | 5 | yes |
| 900005 | 227 | 131 | 113 | 13 | 4488 | 8 | 3.09 | 0 | 14 | 2 | yes |
| 900006 | 192 | 84 | 68 | 16 | 1916 | 4 | 2.24 | 1 | 11 | 1 | yes |
| 900007 | 212 | 135 | 114 | 4 | 6093 | 6 | 3.73 | 0 | 12 | 3 | yes |
| 900008 | 213 | 131 | 112 | 22 | 2291 | 7 | 2.95 | 0 | 16 | 4 | yes |
| 900009 | 165 | 73 | 64 | 19 | 2737 | 14 | 3.11 | 1 | 11 | 2 | yes |
| 900010 | 233 | 123 | 108 | 4 | 3291 | 10 | 2.70 | 0 | 16 | 6 | yes |
| 900011 | 184 | 82 | 72 | 7 | 3582 | 4 | 3.79 | 0 | 11 | 4 | yes |
| 900012 | 210 | 112 | 95 | 6 | 2567 | 13 | 2.82 | 1 | 12 | 6 | yes |
| 900013 | 184 | 110 | 96 | 9 | 1421 | 7 | 2.62 | 2 | 16 | 9 | yes |
| 900014 | 218 | 128 | 110 | 15 | 3325 | 14 | 2.94 | 1 | 12 | 2 | yes |
| 900015 | 179 | 70 | 55 | 20 | 1843 | 7 | 3.59 | 2 | 10 | 4 | yes |
| 900016 | 214 | 89 | 78 | 12 | 2672 | 3 | 3.23 | 0 | 12 | 3 | yes |
| 900017 | 223 | 113 | 96 | 8 | 2094 | 6 | 2.85 | 1 | 15 | 4 | yes |
| 900018 | 226 | 105 | 91 | 8 | 2156 | 8 | 3.24 | 1 | 14 | 4 | yes |
| 900019 | 242 | 128 | 103 | 10 | 3974 | 13 | 2.79 | 0 | 13 | 5 | yes |
| 900020 | 214 | 93 | 80 | 16 | 1945 | 14 | 2.72 | 1 | 7 | 3 | yes |

**Gate refinement:** I measured the S3 baseline first, at `4c1a6e3` with this runner. Known designs per person at day 100 were 0.07, so "double" is a bar of 0.14. The final value, 2.97, is 42 times the baseline, so the bar is passed by far, not narrowly. The S3 numbers were reproduced exactly: 5,548 births and 20/20 seeds.

**First run** (`036c612`, before the tuning commit `7c8f5a9`): also 20/20, but known designs at day 100 were only 0.31. The tuning taught children what can be taught first and made telling more frequent.

## Knowledge across generations

Mean known designs per living person:

| Day | 30 | 60 | 65 | 90 | 100 | 119 |
|---|---|---|---|---|---|---|
| S3 baseline | 3.95 | 1.96 | 0.29 | 0.13 | 0.07 | 0.01 |
| S4 | 5.30 | 4.48 | 3.56 | 3.15 | 2.97 | 2.62 |

- Learned by being told: 17,913 designs and 25,529 recipes. Gestures: 273,874 Teach and 143,869 Report.
- People still forget nothing. The decline that remains comes from deaths, and from children who were taught only part of what their elders knew.
- Places told: 55,735 beliefs heard, 8,006 confirmed by sight, 32,768 visits chosen.
- 0 told places were refuted. Refutation needs the listener to stand next to the place with an uncrowded view, and in a busy settlement the view is almost always crowded. Beliefs that are never confirmed simply decay after 6,000 ticks. I would not read this as "every report was right".

## Demography vs S3

Alive by day, mean over 20 seeds:

| Day | 10 | 30 | 60 | 90 | 120 |
|---|---|---|---|---|---|
| S3 baseline | 101 | 164 | 202 | 133 | 101 |
| S4 | 101 | 167 | 205 | 144 | 109 |

- Births: 5,786 (S3: 5,548). Reached adulthood: 4,869 (S3: 4,612).
- Deaths: old age 3,876, exposure 580, thirst 397, wound 107, childbirth 47, disease 18, starvation 11.

**The population still falls between day 60 and day 120**, by 47% (S3: 50%). From the numbers, the cause is the birth rate, not more deaths:
- Births per 10 days, mean per seed: 31-39 up to day 40, then 21 at day 40-60 and 16-19 from day 60.
- Adults alive peak at about 192 at day 50, so births per adult halve after day 40.
- Conception needs both partners asleep in places of one building. The catalogue has no dwelling building, and housing pressure does not make people build shelters (S3-6, R97 point 4). Places under a roof therefore stop growing while adults multiply.
- Meanwhile the founders and the first-born die of old age (3,876 old-age deaths), and 580 die of exposure, mostly people sleeping in the open.

S4 slows the fall slightly but does not change it.

## Exchange, promises, sharing (H7-H10)

Counters summed over 20 seeds:

**Offers and answers**
- 3,749 offers.
- Answers: 231 accepts, 27 promises, 2,114 refusals. The rest were unanswered within 40 ticks: the addressee was busy or out of hearing.
- 517 hand-overs; 222 completed exchanges.

**Promises**
- 5 kept.
- 11 broken. A broken promise means the promiser took the offered goods and did not bring the promised ware by the deadline, 2 days.
- 23 dropped by the promiser at the deadline.
- 4 accusations followed. On the first run (`036c612`), 37 offers were refused because the offerer had broken a promise to the refuser; on the final run 0 were.
- Few promises are kept: the Fulfil intention usually loses to needs, or the promiser cannot find the partner again.

**Sharing**
- 40 requests for food (NEEDFOOD). 6 times food was used on a non-infant person who had asked.
- Care feeds of infants: 72,316 feed uses, about the same as S3.

**Stores** (an observer count of TAKE from a building's storage or output):
- 14,782 takes from a store the taker had itself stocked;
- 10,959 from a store only others had stocked;
- 24,069 from a store nobody in the run had stocked: hall endowments and workshop outputs.

**Concealment is not built.** Nobody chooses to hide goods, so H10 stays unticked.

## Specialisation (H12): measured, not scripted

**Practice.** Each completed collection, forage, recipe or labour use raises the body's practice of exactly that activity (its effect and the target's catalogue class), and practised work takes up to 40% fewer ticks. The heuristic also values collecting a ware more the more it has collected it, by up to +100. Mean top practice level per living person at the end: 566 of 1000.

**Specialisation index**, per person and 40-day window, for persons with at least 10 acts: the share of the person's top activity.

| Window (days) | 0-40 | 40-80 | 80-120 |
|---|---|---|---|
| All work, mean top share | 0.879 | 0.905 | 0.897 |
| Productive work only (collection by ware, recipe work, labour; foraging left out), mean top share | 0.649 | 0.621 | 0.592 |
| Persons counted, productive work | 1,482 | 1,291 | 902 |

- With all work counted, everyone's top activity is foraging for their own food, so that index says little.
- On productive work alone, the index **falls over time** instead of rising.
- The early peak is labour: the first buildings. Later, fish collection dominates.
- **Specialisation is not shown to rise. H12 stays unticked.**

## Informal communities (H14): observer metric

Two living persons are linked when both are familiar with each other (at least 150 in each one's own mind) or slept last in the same building. Groups are the connected parts of that graph.

- **Day 60:** 2-8 groups of 3 or more per seed. 98% of people are in a group, and one large group per seed holds up to 224 people.
- **Day 120:** 7-16 groups per seed, mean size 8.3, largest 10-46. 92% of people are in a group. On every seed at least one group spans more than one birth tribe (1-9 such groups per seed).

The groups come from repeated interaction and shared sleeping places only; no rule forms them. I tick H14 on this evidence, as an observer measure.

## What was built

1. **Sim** (unified only; the neural Act v1 heads never name any of this, so their worlds are unchanged):
   - **TEACH** of a design or recipe the speaker knows, addressed to a person within 2: the addressee, if awake, learns it with chance 350 x curiosity / 1000 (`KnowledgeSource.Told`). A speaker who does not know it gets NotKnown.
   - **OFFER, ACCEPT or PROMISE with a correlation id**, whose first referent is a lot the speaker carries, holds that lot out to the addressee for 90 ticks (`HoldOut`). The addressee's TAKE of the speaker is the hand-over. Nothing is enforced.
   - **Practice** (see above).
   - **Percept struct:** the heard gestures with both referents; what a person within 2 visibly carries; HeldOutToMe only while the lot is still carried.
   - **ReferentKind** Design, Recipe and Class, appended.
   - The message side records are capped at 4,096.
2. **Sim bug fixed, with a test:** a hand-over of a unified ware crashed the legacy price lookup (`Valuation.PriceOf`, index past the 32-entry table).
3. **Heuristic** (`HeuristicPolicy.Social.cs`): Tell, Visit, Trade, Fulfil and Share, scored by the same utility, as described in the file's summary.
   - Told places are beliefs with a source and a tick. They decay, and sight confirms them (the memory keeps who told it).
   - The planner walks to a told place when it knows no other means of a need or ware.
   - Each side values goods by its own needs and plans.
   - Trust comes from the person's own dealings. A broken promise costs 500 trust, is remembered, is accused once, and blocks later offers.
   - Minds hash and save the new state.
4. **Runner:** S4 counters, observed exchanges, told knowledge used, specialisation (all and productive), practice, communities, store takes by who stocked the store, and the S4 gate with `--designs-bar`.
5. **Trace and viewer** (the helper):
   - Events `[t,"gesture",speaker,act,target,node]`, `[t,"handover",from,to,ware,count]` and `[t,"learned",npc,what,index,from]`.
   - Log lines for them, and per-tribe counts of hand-overs, tells and accusations.
   - The "S4: " label.

## Owner questions (lead defaults applied)

| # | Question | Default |
|---|---|---|
| S4-1 | Telling: chance of learning a told design or recipe (x curiosity); teaching range | 350 permille; 2 |
| S4-2 | Hold-out: an offer, accept or promise with a correlation id and a carried lot holds the lot out | 90 ticks |
| S4-3 | Practice: gain per completed use, maximum speed-up, activities kept per body | 8; 40%; 6 (collection, forage, recipe work, labour) |
| S4-4 | Percept: what a person within 2 visibly carries is seen (struct only, not the Obs v1 vector) | on |
| S4-5 | The heuristic names its gesture referents directly (a remote place, a design, a lot), which the Act v1 heads cannot. A future neural Act version would need referent heads for this. | as built |
| S4-6 | Utility weights: tell 140 + sociability/5 (+ nurturing/2 for kin and children), cooldown 240 per listener; told beliefs last 6,000 ticks; visit 80 + curiosity/8; promise deadline 2,400 ticks; fulfil 160 + reciprocity/2; broken promise -500 trust; ask for food from hunger 420; practised collection up to +100 | as built |
| S4-7 | Message side records capped at 4,096 (oldest dropped) | on |
| S4-8 | No catalogue change: the catalogue hash is unchanged (`7449b061...`) | as built |

## What is not done or not shown

- **H10 concealment:** nobody chooses to hide goods. Sharing is small: 6 shared meals. H10 stays unticked.
- **H12 specialisation does not rise.** The productive index falls from 0.65 to 0.59. H12 stays unticked.
- **Few promises are kept** (5 of 27 promises).
- **Told places are never refuted** (see "Knowledge across generations").
- **The population fall after day 60 is unchanged:** housing does not grow (see "Demography vs S3").

## Trace

Recorded locally and not committed: `tools/replay-viewer/samples/s4_6x12_120d_500004.json` (+ `.js`, 16.4 MB), final hash `7be4baaa048501e2`, at `7c8f5a9`. The viewer labels it "S4: ".

## Tests

- **New:** `S4Tests` (4):
  - teach is learned by the addressee, and NotKnown when the speaker does not know it;
  - heard referents are in the percept;
  - an offer with a correlation id holds the lot out, the visible carry is seen, and the TAKE is a hand-over of a unified ware (the Valuation fix);
  - practice makes only the practised activity faster.
- **New:** a trace parse test, `Trace_ShortUnifiedHeuristicRunExportsAndParses`.
- **Full suite on `036c612`**, before the tuning: God.Sim.Tests 675/675; God.Runner.Tests 430 passed, 1 skipped, 0 failed.
- **Targeted, after the tuning:** 98 tests across S1World, S2World, S2bPhysics, P1, P5, HeuristicBrain, S3, S4, TraceExporter, Determinism, UN2Motor, UN2Interface and UN6Brain. One failed: `Motor_Scale_NoAllPairs`, because Percept.Encode allocated the heard buffer lazily. Fixed in `c5854ea` and rerun: passed.
- **Final full suite on `6d4b38f`** (all S4 commits; `FULL_TEST_OUTPUT.txt`): God.Sim.Tests 675/675; God.Runner.Tests 430 passed, 1 skipped, 0 failed (LabAll and Motor_Scale passed).
- check-game-compile: 0 errors.
