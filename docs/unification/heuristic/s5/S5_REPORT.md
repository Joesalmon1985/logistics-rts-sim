# S5 report: housing (R98), competition, disputes, combat, retaliation, kin protection, collective defence (P3, P5, H11, H13)

Branch `unity/poc` (R91, one agent plus one Sonnet helper on the trace exporter and viewer). From `f3326ab`. Unified mode only; legacy branches untouched. The heuristic brain is scripted reasoning over the percept and the catalogue (mechanical/reference evidence), never learned. Numbers: `S5_NUMBERS.json` beside this file (S4 baseline re-measured at `f3326ab` with 160 days, Part A housing-only subset, final 120 d and 160 d, the 6 x 100 scale check). Full suite: `FULL_TEST_OUTPUT.txt`.

## Verdict

| Gate | Result |
|---|---|
| **S5 gate** (held-out 900001-900020, 6 x 12, 120 d, per seed, all six criteria) | **20/20, met** |
| S4 gate kept (S3 kept, an exchange, told knowledge used, designs at d100) | 20/20 |
| S3 gate kept (alive at d120 with adults born in the run) | 20/20 |
| **Part A target: alive at d120 >= 85% of alive at d60** | **14/20: not met (bar 15/20)**; S4 baseline 1/20 |

## Part A: housing (R98)

### What limited births (measured)

I added a daily diagnostic to the runner: for each fertile, unpregnant woman, the first unmet condition of the unified conception rule (`conception_blockers`). On 900001-900002 the main blocker at every stage was **"different_buildings"**: the man she had been close to the day before slept in another building (19-34 women per seed per day by day 30-70, against 1-5 "ready"). Sleeping in the open was rare. So roofs were not only scarce; partners also did not sleep under the same roof.

### What was built

1. **Housing pressure** (`HeuristicPolicy.Housing.cs`), from the person's own nights only:
   - a night in the open (pressure 1000);
   - a roof that refused it as full (700);
   - sleeping apart from its company (500, x sociability and nurturing).

   It lasts 2 days. The pressure values the sleeping places of **any** known design whose occupancy relieves Energy: 220 per place, up to 4 places, x pressure, x (600 + nurturing/4 + sociability/4)/1000. Against that it subtracts labour/6, 10 per material unit, and 8 per node of walk to where the building would stand (the known settlement, or the ware's source). A begun site of the design adds 150.

   The best design becomes a new **House** intention on the goal stack: a Build frame that wants a *new* building even where one stands. The frame obtains materials, places, contributes and labours. An upgrade is also valued by the places it adds.
2. **Sleeping beside its company:** the building a person lies in is visible (percept struct `EntityIn`). At night a person goes first to the building its company was seen lying in (within 12 nodes).
3. **Dwelling row** (owner question, default applied): the workbook's *Scout's Hut* (BLD-008, "Shelter and route knowledge", Later) is activated as the first dwelling. It costs 3 logs + 1 stone + 300 labour ticks and has 4 sleeping places, 1 fixture slot and no storage. It is placed in a settlement and occupied like a shelter floor. CatalogueHash `7449b061...` -> **`57fd70b44179f612994e33efc4c109bdd475166d9efd8a3edd8caec6a92d5234`**. Planks are not in its cost: the one-step build planner cannot plan a recipe input, so logs and stone keep it buildable.

### Population (mean alive over 20 held-out seeds; final = Part A + Part B)

| Day | 10 | 30 | 60 | 90 | 120 | 160 |
|---|---|---|---|---|---|---|
| S4 baseline (`f3326ab`, re-measured) | 101 | 167 | 205 | 144 | **109** | **104** |
| Part A only (P5 combat as before), seeds 900001-900008 | 100 | 167 | 253 | 237 | 232 | - |
| Final (S5) | 98 | 159 | 224 | 209 | **207** | **206** |

- Seeds where d120 >= 85% of d60: S4 baseline **1/20**, Part A only **5/8**, final **14/20**. With 160 days (d160 >= 85% of d60): baseline 1/20, final 12/20 (mean d160 206, S4 104).
- Births in 120 d: final 7,900; S4 5,786.
- Exposure deaths: 121 (S4: 580).
- Buildings completed in 120 d: 876 dwellings; 1,519-1,670 hay and sheep shelters, 1,208-1,226 stone and wood shelters, 352 fish shelters, 73 clay shelters; 185 hearths, 323 carpenters; 4 upgrades.
- The housing drive mostly builds L1 collection shelters: they need labour only, so they are cheaper than the hut.
- Seeds that miss the 85% bar (d120 / d60): 900005 (68%), 900006 (69%), 900011 (83%), 900012 (75%), 900018 (64%), 900020 (76%). Per seed d60/d120/d160 are in `S5_NUMBERS.json`.
- Thirst deaths rose (673 against 397): the population is twice as large around the same water points.

## Part B: competition, disputes, combat (P5, H11)

### The days 1-6 finding (P5 record)

**Not reproduced at the current head.** I re-ran the 6 x 100 x 25 d seed-900003 trace at `f3326ab` (before S5). It has 351 landed strikes, spread over days 0-24: 188 in days 0-5, 57 in days 6-11 and 45 in days 12-16, none in days 17-20, and 74 in days 21-24.

The P5 world was older (before S1-S4: no housing, no exchange, other start ages). The P5 score was gain-driven (a hungry person seeing a carrying outsider), less half the opportunity cost. Early, needs are low (a low opportunity cost) and tribes meet while exploring. That gives the early peak but no cut-off. I did not bisect the P5 branch.

S5 replaces gain-driven blows by disputes, so the question no longer applies to the current brain. In S5, landed strikes per 10-day window over 20 seeds are: 560, 455, 602, 543, 667, 706, 484, 388, 426, 288, 233, 283.

### What was built

**Sim** (unified only; percept struct, Obs v1 unchanged):
- A strike records whom it struck. Others in view see that for 90 ticks (`EntityStruck`).
- A take from a carry that cannot hold on (Grab) records the taker on the holder. The holder perceives it, fading over 2,400 ticks (`EntityTookMine`).
- SURRENDER with a correlation id and a lot holds the lot out like an offer (a yield is a hand-over).

**Heuristic** (`HeuristicPolicy.Conflict.cs`, `Combat.cs`):
- **Disputes.** A good another person visibly carries (within 2), and that this person needs (food when hunger >= 300, or a material its own plan needs), is claimed first by THREATEN. The score is value x odds x aggression, less trust/2, reciprocity/4 and half the opportunity cost. Kin and its company are never threatened. Each person is threatened at most once per 2,400 ticks.
- **Answering a threat.** The threatened person weighs keeping against yielding:
  - keep = (value + 100) x odds + aggression/4 - kin 200 - trust/4;
  - yield = (1000 - odds) x (300 + risk aversion) + kin 200 + nurturing/8 + injury/2.

  It answers with SURRENDER (the lot held out) or REFUSE.
- **After the answer.** The threatener takes a yield. After a refusal, or no answer within 60 ticks, it weighs again: it escalates when value x odds x aggression - risk x risk aversion - forgiveness/5 - reciprocity/5 > 160; otherwise it backs off.
- **Gain-driven blows without a dispute are removed.**
- **Retaliation.** A grudge has a reason: a blow felt, a take found (600 x freshness), a blow on kin seen (500 x nurturing), an escalated dispute. A blow dealt in return takes away 300 + forgiveness/2 of the grudge, so feuds end.
- **Kin protection and collective defence.** A blow seen struck on kin (by sight, its company, its infant), on someone it knows, or on a person of its own group is a reason to step in and strike the attacker. The score is (520 + nurturing/2 for kin, or 260 + sociability/3 + familiarity for another) x odds x (700 + aggression/2), less risk x risk aversion. The odds count those near who may join. Nobody calls anyone: several people reach the same conclusion from their own percepts.
- **Retreat** is kept for 240 ticks or until 4 away. Before, each decision re-chose it, and the P5 count was 7,079 retreat steps.
- **Weapons:** a held stone axe or hammer strikes with attack 2 from the catalogue, against 1 for the empty hand. In 120 d, 641 landed strikes were made with a held axe and 239 with a hammer. Equip and Treat remain unregistered (see "Not done").

### S5 gate (held-out 900001-900020, 6 x 12, 120 d): 20/20

Criteria per seed, as given in the task, with one refinement: "dispute resolved without a strike" counts a yield taken, or a back-off after a threat.

| Criterion | Seeds | Numbers over 20 seeds |
|---|---|---|
| At least one dispute resolved without a strike | 20/20 | 4,347 threats; 2,266 yields (1,359 taken); 602 refusals; 1,894 back-offs; 1,089 escalations (552 landed) |
| At least one retaliation (landed) | 20/20 | 4,540 (2,889 for a blow, 1,316 for a take, 335 for a blow on kin) |
| At least one kin defence (landed) | 20/20 | 506 (8-61 per seed); defence of others 37; collective defence events (an attacker struck by 2+ others within 300 ticks) 123 |
| Strikes after day 10 | 20/20 | 5,075 of 5,635 landed strikes |
| Wound deaths below 15% of all deaths | 20/20 | 396 of 5,195 deaths (7.6%); per seed 3.5%-12.5% |
| S3 population criterion | 20/20 | alive d120 120-311 |

**Cooperation still dominates:**
- 631 observed exchanges (S4: 222).
- 8,101 offers; 83,482 feeds of infants and others.
- 5,635 landed strikes against 51 million decisions.
- 98.7% of strikes are between tribes (75 within a tribe).

But conflict is no longer marginal: 360 killing blows. Thefts from sleepers are common: 347,136 TAKE submissions, mostly from sleepers' carries and from stores (the P5 TakeCarry/TakeStore intentions, unchanged). Theft is the second source of retaliation.

### Scale check (6 tribes of 100, 25 days, seed 900003; `god-train heuristic --persons 100`)

| Arm | Alive at d25 (of 600 + born) | Strikes landed | Wound deaths | Deaths |
|---|---|---|---|---|
| S5, combat on | 1,010 of 1,099 (600 founders + 499 born) | 367 (130 / 149 / 88 per 10-day window); 56 kin defences, 12 collective-defence events; 118 threats, 25 yields taken, 64 back-offs | 20 | 89 (thirst 41, exposure 19, disease 7, childbirth 2) |
| S5, combat off (`--conflict 0`) | 1,014 of 1,123 (600 + 523 born) | 0 (25 threats, 10 yields, 11 back-offs) | 0 | 109 (thirst 82, exposure 22, disease 2, childbirth 3) |
| Before S5 (`f3326ab`, trace export, combat on) | see trace | 351 | 31 | 111 (exposure 43, thirst 28, disease 6, childbirth 3) |

## Owner questions (lead defaults applied)

| # | Question | Default |
|---|---|---|
| S5-1 | A dwelling row: the workbook's Scout's Hut (BLD-008) activated as a small hut; cost; places | 3 logs + 1 stone + 300 labour, 4 places, 1 fixture slot, InSettlement; CatalogueHash `57fd70b4...` |
| S5-2 | Housing pressure weights: night in the open 1000, full roof 700, apart from company 500; memory 2 days; 220 per place (max 4) | as built |
| S5-3 | The building a perceived person lies in is visible (percept struct `EntityIn`) | on |
| S5-4 | A blow is visible to others in view for 90 ticks (`UN8.SeenStrikeTicks`); a take from one's carry while asleep is found with the taker (2,400 ticks) | on |
| S5-5 | SURRENDER with a correlation id holds the lot out (a yield is a hand-over) | on |
| S5-6 | Gain-driven blows only through a dispute (threat first); dispute and defence weights as listed above; revenge satisfies 300 + forgiveness/2 | as built |
| S5-7 | Gate refinement: "dispute resolved without a strike" = a yield taken or a back-off | as built |

## What is not done or not shown

- **Part A target missed narrowly: 14/20** (bar 15/20). Six seeds fall to 64-77% of their day-60 peak. Without Part B the 8-seed subset was 5/8, so the miss is not caused by combat alone. The next levers:
  - thirst (673 deaths: water points get crowded);
  - pairs whose bonds are not mutual (the woman follows her company; the man may follow another);
  - dwellings, which lose to labour-only collection shelters.
- Equip and Treat are still unregistered. Herbs cannot treat pain, and "equipped" means held. Weapons count when held.
- No raids or group-level plans. Defence is individual: each person's own percept.
- Thefts from sleepers and stores are many (the P5 take intentions were not changed). Concealment (H10) is still not built.
- The 160-day population is reported, but the gate is judged at 120 days.

## Trace

Recorded locally, not committed (`.git/info/exclude` has `s5_*`):
- `tools/replay-viewer/samples/s5_6x12_120d_500004.json` (+ `.js`), hash `f67ec19277578cf2` (151 MB);
- `tools/replay-viewer/samples/s5_6x100_25d_900003.json` (+ `.js`), hash `284d63f43f740e37` (91 MB).

The viewer labels them "S5: ". The strike event carries the reason. Gestures threaten, surrender and refuse are logged, and `meta.tribe_alive` draws per-tribe population per day.

## Tests

- **New:** `S5Tests` (4):
  - the dwelling is an active design with 4 sleeping places;
  - a blow is seen by an onlooker for a short time;
  - a take from a sleeper is found with the taker;
  - SURRENDER with a correlation id holds the lot out, and the threatener's TAKE is a hand-over.
- **Updated:** `Catalogue_Tests` counts (buildings UA 11, Later 41, rows 154, active 41, report row).
- **Targeted** while building (45 tests: Percept_LocalOnly, Brain_Budget, Catalogue, P5Combat, S3 (incl. save/load round-trip), S4, F1/M5 neutrality, HeuristicBrain): two catalogue count failures, fixed. A trace parse test (helper): passed.
- **Full suite** on the final code (`FULL_TEST_OUTPUT.txt`):
  - God.Sim.Tests 675/675;
  - God.Runner.Tests 434 passed, 1 skipped, 0 failed (LabAll and Motor_Scale passed).
- check-game-compile: 0 errors.
