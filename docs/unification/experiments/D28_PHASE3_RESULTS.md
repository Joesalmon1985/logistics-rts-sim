# Set C diagnosis (4 Dec, evening): where the bread chain stops

Branch `d28-phase3` at fe37b5e (set C merged). This section is brain-side only:
- no physics, row or mask changed;
- no switch default flipped;
- no new switch in D1-D6 (D7 adds one, BreadPlan, off by default and proven neutral);
- no pin moved. The only code change in D1-D6 is test-only: the diagnostic fixture `D28_Diagnostics_WheatTrace`, plus env `D28SCEN` / `D28SEED` for `D28_Diagnostics_BreadCandidacy`.

The runs used the set C runner `exe_after` at 6 portions. At most 3 sim processes ran at once, on a shared machine.

## D1. Summary

- **Where it stops.**
  - **In B (0xf), before any TAKE.** Make:Bread is almost never a candidate. It is infeasible because:
    - the bakery is not reachable (63%);
    - inputs are unknown (30%): water needs a vessel known one level deeper, and wheat is unknown without CropChains;
    - the recipe is unknown (7%).
  - **In P' (0x3bfccf) on farms:4, at the TAKE of wheat from a field bin.** The legality mask forbids it on every person-tick measured.
  - **With WaterCarry.** Wheat is taken, then the chain stalls at the water vessel (clay search), and bread loses on score to Relieve and Crop.
- **Recipe 1110 (flour) is never used.** Flour is worth 0 as a goal, and as the input of 11029 it is never known.
- **Wheat left in field bins at the end.** Measured over 10 seeds × 30 days, set C, farms:4:
  - B: 941 of 1,292 units harvested (73%);
  - P': 802 of 1,766 units (45%). P' left another 447 units on the ground and 231 carried.
- **Is the TAKE mask the block for wheat?** In B, no: the chain never reaches a take. In P', yes:
  - 199 of 199 person-ticks at a field bin with a planned wheat take found every wheat lot too heavy to lift whole (14-18 units, weight 28-36, against carry 12);
  - only 2 of 103 planned takes were submitted.
- **No switch or combination qualifies for default-on, and none gives a working chain.** The best arm, P'+WaterCarry+PartialTake on farms:4 with infinite forage:
  - made bread on 2 of 5 seeds and none with finite forage;
  - fails the retire rule.

  The 60-day pair (item 3) was not triggered.

## D2. Link-by-link: plot to mouth

All counts are totals over 10 seeds × 30 days, from the set C B and P' runs (developed3,stock:2,farms:4, infinite forage). Reasons come from the per-person planner traces on seed 900001 (15 days). The `D28_Diagnostics_WheatTrace` and `BreadCandidacy` fixtures produced the traces.

**What carries a farm harvest to a bakery.** In the bread chain, two kinds of TAKE move harvested wheat out of a farm's bin:
- a bread-chain take, under the goal Make:Obtain Wheat;
- a field-bin-emptying take (FieldBinTake), under the goal Crop.

| link | B (0xf) | P' (0x3bfccf) | where it drops, and why |
|---|---|---|---|
| plant (crop_planted 1040) | 429 | 367 | - |
| tend | 207 | 607 | - |
| harvest (harvests / wheat units) | 332 / 1,292 | 272 / 1,766 | - |
| wheat out of the field bin: bread-chain takes | 11 (1 seed: 900005) | 10 (3 seeds: 8, 1, 1) | **B: never a candidate** (see below). **P': masked** (see below). |
| wheat out of the field bin: field-bin-emptying takes | 0 | 167 | Goes to the ground (447) or stays carried (231), not to a bakery. |
| wheat in the bakery input bin at the end | 5 | 8 | Only on the seeds with chain takes. |
| flour (1110) | 0 | 0 | **Never a candidate.** Flour's goal value is 0 ("no value" on all 464,756 Make evaluations of Flour). As the input of 11029 it is "Flour unknown" (91,433 checks on farms:4, 115,377 on plain), and 11029 has the same bakery and water gates as 1029. Stone workshops stand 6-27 steps from the farms. |
| charcoal made | 42 | 22 | - |
| bread made (1029) | 72 (1 seed) | 36 (1 seed) | Follows only the seeds where wheat reached the bakery. |
| bread stored at the end | 6 | 16 | - |
| bread eaten | 66 | 20 | - |
| **wheat in field bins at the end** | **941** | **802** | B also left 2 on the ground; P' left 447 on the ground and 231 carried. |

The same counts with finite forage (farms:4):
- B harvested 863 units; 620 were in bins at the end; 0 chain takes; 0 bread.
- P' harvested 900 units; 568 were in bins, 157 on the ground; 0 bread.

On plain developed3,stock:2 with infinite forage, 10 seeds × 30 days:
- B: 351 harvested, 258 in bins at the end;
- P': 410 harvested, 174 in bins, 112 on the ground;
- neither made bread or flour.

**B, seed 900001, farms:4, 15 days: never a candidate.** Make:Bread was a candidate 0 times. The infeasibility gate that dropped it:

| gate | share |
|---|---|
| bakery not reachable (not remembered, not told) | 63% |
| inputs unknown | 30% |
| recipe unknown | 7% |

Within "inputs unknown":
- Water is unknown in every case. No vessel is known at the depth the water rule asks for (known at depth 0, not at depth 1: 41,415 checks).
- Wheat is unknown in 80% of cases (CropChains off).
- Charcoal is unknown in 54%.

Nobody sought wheat. Field-bin takes were 0 across all 10 seeds.

**P' (0x3bfccf), same seed: masked at the take.**
- Make:Bread was chosen 679 times.
- It was a top-6 candidate that lost 544 times, to:
  - Relieve 283;
  - Make 99;
  - Upgrade 83;
  - Collect 55;
  - StockFood 18;
  - others 6.

  The mean score gap was 287.
- Bread frames at Obtain Wheat: Explore "look for Wheat" 309, Take "take Wheat from a store" 103, Done 2, Failed 2.
- At a field bin, the measurement is direct. People with a planned wheat take stood within store reach of a field bin holding wheat on 199 person-ticks. On all 199, every wheat lot was too heavy to carry whole.
- The motor's legality probe takes the whole lot. It passes over lots the taker cannot hold, and accepts only if some lot fits (`Motor/Take.cs` 98-119). So TAKE is masked, and `ExecTake` repositions instead of taking.
- Only 2 TAKE actions were submitted, and both were accepted.
- Field-bin lots on this seed grew from 8 units (day 6) to 18 units (day 13 onwards).

**P' + PartialTake (0x3ffccf), same seed: the link is not reached.**
- Make:Bread was chosen 186 times and lost 41 times (38 to Relieve).
- Bread frames at Obtain Wheat: Explore 186, Take 0. No one with a bread frame remembered a store holding wheat.
- So the PartialTake bypass is never exercised. The same holds on all 5 farms:4 seeds in both regimes: 0 bread-chain wheat takes (D3).

**WaterCarry (0x10f), plain, seed 900002: wheat taken, the chain stalls after it.**
- Make:Bread was chosen 928 times. It lost 2,072 times:
  - Relieve 1,183;
  - Crop 846.

  The mean gap was 305.
- Obtain Wheat planned a Take 74 times. 3 were submitted, all accepted.
- Here the mask is not the block: the one lot of up to 6 units (weight 12) fitted whole on all 18 person-ticks at the bin. The 71 re-plans happened while walking.
- After the wheat:
  - Obtain Water pushes Make InfusionPot: 317 station steps;
  - Make InfusionPot needs clay: Obtain Clay -> Explore 374;
  - Make Bread reached the bakery (UseEntity 149 steps), but that seed made no bread. The chain was **started and abandoned**, consistent with losing on score to Relieve or Crop.

## D3. Per-switch paired runs (set C, 5 seeds × 15 days, batch 3 protocol)

Columns are means over seeds 900001-900005.
- "bread" is units made.
- "made nut/chain tick" is the made nutrition per chain tick (the bound is 14.0 for flour bread at 6 portions).
- Retire rule: births or alive more than 2% below B, and lower on at least 3 of 5 seeds.

**Plain developed3,stock:2**, arms in `--p3`:

| arm | `--p3` | switches |
|---|---|---|
| PT | 0x4000f | PartialTake |
| FBT | 0x1000f | FieldBinTake |
| PTFBT | 0x5000f | PartialTake + FieldBinTake |
| CD | 0x1f | CropDemand |
| DF | 0x40000f | DepositFood |
| Pp | 0x3bfccf | P' |
| WC | 0x10f | WaterCarry |
| CC | 0x4f | CropChains |
| CHAIN | 0x5014f | CropChains + WaterCarry + FieldBinTake + PartialTake |
| PpWCPT | 0x3ffdcf | P' + WaterCarry + PartialTake |

*Infinite forage, plain:*

| arm | alive | births | alive<B seeds | births<B seeds | nutrition/food-work tick | made nut/chain tick | made share | bread | flour | wheat harvested | field-bin takes | retire rule |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| B | 345.8 | 125.4 | 0/5 | 0/5 | 1.838 | 0.572 | 0.046 | 0.0 | 0.0 | 27 | 0.0 | - |
| PT | 345.6 | 126.0 | 3/5 | 2/5 | 1.867 | 0.650 | 0.050 | 0.0 | 0.0 | 27 | 0.0 | - |
| FBT | 346.4 | 125.6 | 1/5 | 0/5 | 1.841 | 0.602 | 0.049 | 0.0 | 0.0 | 41 | 2.8 | - |
| PTFBT | 345.4 | 126.0 | 3/5 | 2/5 | 1.864 | 0.644 | 0.050 | 0.0 | 0.0 | 40 | 2.4 | - |
| CD | 348.0 | 127.8 | 1/5 | 1/5 | 1.852 | 0.566 | 0.047 | 2.4 (1/5 seeds) | 0.0 | 30 | 0.0 | - |
| DF | 347.4 | 129.4 | 1/5 | 0/5 | 1.860 | 0.539 | 0.044 | 0.0 | 0.0 | 26 | 0.0 | - |
| Pp | 346.2 | 125.6 | 2/5 | 2/5 | 1.941 | 0.569 | 0.028 | 0.0 | 0.0 | 24 | 0.6 | - |
| WC | 345.0 | 125.8 | 2/5 | 2/5 | 1.831 | 0.518 | 0.044 | 2.4 (1/5) | 0.0 | 26 | 0.0 | - |
| CC | 345.8 | 125.4 | 0/5 | 0/5 | 1.838 | 0.572 | 0.046 | 0.0 | 0.0 | 27 | 0.0 | - (identical to B) |
| CHAIN | 343.4 | 122.6 | 4/5 | 4/5 | 1.802 | 0.470 | 0.042 | 2.4 (1/5) | 0.0 | 44 | 3.0 | **fails** |
| PpWCPT | 345.4 | 125.4 | 3/5 | 2/5 | 1.913 | 0.565 | 0.033 | 2.4 (1/5) | 0.0 | 42 | 3.8 | - |

*Finite forage, plain:*

| arm | alive | births | alive<B seeds | births<B seeds | nutrition/food-work tick | made nut/chain tick | made share | bread | flour | wheat harvested | field-bin takes | retire rule |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| B | 240.8 | 70.6 | 0/5 | 0/5 | 0.829 | 0.491 | 0.038 | 0.0 | 0.0 | 11 | 0.0 | - |
| PT | 239.2 | 70.2 | 2/5 | 2/5 | 0.823 | 0.491 | 0.037 | 0.0 | 0.0 | 13 | 0.0 | - |
| FBT | 240.6 | 70.6 | 1/5 | 0/5 | 0.829 | 0.489 | 0.038 | 0.0 | 0.0 | 13 | 0.4 | - |
| PTFBT | 239.2 | 70.2 | 2/5 | 2/5 | 0.823 | 0.491 | 0.037 | 0.0 | 0.0 | 13 | 0.0 | - |
| CD | 239.4 | 71.2 | 3/5 | 2/5 | 0.844 | 0.606 | 0.046 | 0.0 | 0.0 | 10 | 0.0 | - |
| DF | 241.6 | 76.0 | 2/5 | 1/5 | 0.828 | 0.593 | 0.044 | 0.0 | 0.0 | 26 | 0.0 | - |
| Pp | 236.0 | 74.4 | 3/5 | 2/5 | 0.840 | 0.499 | 0.029 | 0.0 | 0.0 | 17 | 0.4 | - |
| WC | 238.6 | 73.0 | 3/5 | 2/5 | 0.827 | 0.464 | 0.037 | 0.0 | 0.0 | 14 | 0.0 | - |
| CC | 240.8 | 70.6 | 0/5 | 0/5 | 0.829 | 0.491 | 0.038 | 0.0 | 0.0 | 11 | 0.0 | - (identical to B) |
| CHAIN | 240.2 | 72.4 | 4/5 | 2/5 | 0.813 | 0.458 | 0.037 | 0.0 | 0.0 | 16 | 0.2 | - |
| PpWCPT | 234.8 | 74.2 | 3/5 | 1/5 | 0.823 | 0.442 | 0.026 | 0.0 | 0.0 | 24 | 1.2 | **fails** |

Bread-chain wheat takes (Make:Obtain Wheat), per seed, plain:

| arm | infinite forage | finite forage |
|---|---|---|
| WC | 0, 3, 0, 5, 1 | 0, 5, 0, 1, 0 |
| CHAIN | 0, 1, 0, 7, 1 | 0, 2, 0, 1, 0 |
| PpWCPT | 0, 0, 1, 4, 0 | - |
| CD | 3 on one seed | - |
| PT | - | 1 on one seed |
| PTFBT | - | 1 on one seed |
| all other arms | 0 | 0 |

**Farms:4** (developed3,stock:2,farms:4), where wheat is plentiful:

*Infinite forage, farms:4:*

| arm | alive | births | alive<B seeds | births<B seeds | nutrition/food-work tick | made nut/chain tick | made share | bread | flour | wheat harvested | field-bin takes | retire rule |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| B | 346.2 | 126.2 | 0/5 | 0/5 | 1.817 | 0.522 | 0.048 | 7.2 (1/5 seeds) | 0.0 | 90 | 0.0 | - |
| Pp | 342.2 | 123.4 | 3/5 | 3/5 | 1.875 | 0.415 | 0.028 | 2.4 (1/5) | 0.0 | 113 | 6.8 | **fails** |
| PpPT | 346.0 | 126.8 | 1/5 | 2/5 | 1.892 | 0.461 | 0.029 | 0.0 | 0.0 | 129 | 8.4 | - |
| PpWCPT | 338.2 | 119.0 | 3/5 | 3/5 | 1.812 | 0.414 | 0.033 | 7.2 (2/5) | 0.0 | 108 | 3.8 | **fails** |

*Finite forage, farms:4:*

| arm | alive | births | alive<B seeds | births<B seeds | nutrition/food-work tick | made nut/chain tick | made share | bread | flour | wheat harvested | field-bin takes | retire rule |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| B | 239.4 | 74.2 | 0/5 | 0/5 | 0.826 | 0.581 | 0.047 | 0.0 | 0.0 | 61 | 0.0 | - |
| Pp | 241.4 | 77.2 | 3/5 | 1/5 | 0.827 | 0.417 | 0.026 | 0.0 | 0.0 | 68 | 2.2 | - |
| PpPT | 238.4 | 72.6 | 2/5 | 1/5 | 0.828 | 0.445 | 0.028 | 0.0 | 0.0 | 76 | 3.0 | - |
| PpWCPT | 233.2 | 70.6 | 3/5 | 4/5 | 0.800 | 0.370 | 0.027 | 0.0 | 0.0 | 76 | 2.8 | **fails** |

Bread-chain wheat takes per seed on farms:4:

| arm | infinite forage | finite forage |
|---|---|---|
| B | 0, 0, 0, 0, 5 | 0 |
| Pp | 3, 0, 0, 0, 1 | 0 |
| PpPT | 0 | 0 |
| PpWCPT | 8, 6, 1, 9, 3 | 1, 4, 0, 1, 0 |

Wheat left in field bins at day 15, summed over the 5 seeds:

| | B | Pp | PpPT | PpWCPT |
|---|---|---|---|---|
| infinite forage | 320 | 350 | 390 | 323 |
| finite forage | 222 | 236 | 245 | 244 |

**Default-on bar: nothing qualifies, and nothing is flipped.**
- No arm makes bread on more than 2 of 5 seeds, and none makes bread with finite forage.
- No arm beats B on survival or births on a majority of seeds in both regimes.
- Three arms fail the retire rule:
  - CHAIN (plain, infinite);
  - PpWCPT (plain, finite; farms:4, both regimes);
  - P' (farms:4, infinite).
- Every other arm is level with B within seed noise.
- CropChains alone (CC) is byte-for-byte B on plain over 15 days.
- WaterCarry is the only single switch that raises bread-chain wheat takes: plain from 0 to 9 (infinite) and 6 (finite) over 5 seeds. On farms:4 with P' and PartialTake, takes rise from 4 to 27 (infinite).

**Item 3 (made nutrition per chain tick against 14.0; 60-day pair):** not triggered, because no combination gives a working chain. For the record, made nutrition per chain tick stays 0.37-0.65 on every arm (mostly meat), against the 14.0 bound for flour bread.

## D4. Why arm F moved (alive 526.6 -> 515.8)

F (ForageOnlyFood) diverges from its pre-set-C run by the first day end on all 10 seeds. The first counters to differ are the brain's: Make goals (181 -> 254 on seed 900001), then collected, known raws, memory and made.
- F gates only food Make and crops.
- Valuation and recipe-derived values still read the set C catalogue: bread worth 800, and halved labour on 1029, 11029, 1110 and 1051.
- So non-food Make choices change from day 1, and the run's trajectory with them. Forage physics did not change.

The exact first differing tick was not traced.

## D5. The single most valuable next change

**A brain change, not the owner's TAKE ruling, comes first:** make the bread chain's water link plannable for a person holding wheat, as WaterCarry begins to.
- In the default arm B, the chain stops before any take: the bakery is unknown or unreachable, and water needs a vessel known one level deeper.
- WaterCarry is the only switch that measurably moves wheat toward bakeries.
- With WaterCarry on, the chain next stalls at making a vessel (the clay search), and bread loses on score to Relieve and Crop by about 300.

**The TAKE ruling is the next block after that, and it is certain.** On farms:4:
- field-bin wheat lots exceed the carry strength from about day 8 (14-18 units, weight 28-36, against 12);
- the whole-lot mask forbade every take measured in P'.

PartialTake is the existing brain-side bypass. In these runs it was never exercised, because no bread-chain take was planned with it on. So it is neither proven nor disproven.

## D6. What ran

- **Planner traces** (`D28_Diagnostics_WheatTrace`, 15 days):
  - farms:4: B and P' on seed 900001, three passes (the third added the person-tick lot measurement);
  - P'+PartialTake, seed 900001;
  - P'+PartialTake+FieldBinTake+CropChains;
  - plain: B on seed 900001, and WaterCarry on seed 900002, twice.
- **BreadCandidacy** on farms:4 B, P' and plain B.
- **Per-switch runs:**
  - plain, both regimes: 11 arms × 5 seeds × 15 days;
  - farms:4, both regimes: 4 arms × 5 seeds × 15 days.
- **Link counts** were taken from the 10-seed × 30-day set C runs of the earlier batch. No new 30-day or 60-day runs.
- **No new switch.** The optional brain-side candidate was not attempted.
- **Tests:**
  - God.Runner.Tests: `StaticAudit_NoMutableStatics`, `Brain_Budget`, and both diagnostic fixtures at their defaults: 6 passed;
  - God.Sim.Tests: Static audits, 11 passed;
  - `check-game-compile`: 0 errors.

  No sim code changed, so no pins were run.

## D7. BreadPlan (bit 23, 0x800000, off by default): one bounded attempt at D5

**What it does** (brain-side only, generic over the catalogue rows, `HeuristicPolicy.Make.cs` / `Batch2.cs` / `Phase3.cs`):
1. **Water step.** A water vessel is a means at the water's own depth, as WaterCarry does. With no vessel known, the vessel becomes an ordinary sub-goal: it is made from a recipe whose inputs are known, instead of the water input being declared unknown.
2. **Bakery reachability: not changed, and why.**
   - `StationReachableCore` is a pure knowledge check: a remembered building, a told-of station (ToldStations), or a known design whose materials are known. It contains no path computation.
   - So "bakery not reachable" (63% of B's failures) means the person has never seen a bakery and cannot build one. That is a true unknown-location fact, not a stale or wrong one, so by the ruling it is left alone. ToldStations (bit 17, in P') is the existing generic remedy.
   - This finding comes from reading the code; staleness was not measured.
3. **Intermediate worth.** A made ware with no worth of its own and none carried is worth, per unit, the best own worth of a made ware it is an input of, divided by the units of it that recipe takes.
   - Only recipes the person knows, at a station it can reach, count.
   - It reaches one level only: the user's own worth is not derived again.
   - It is generic over the catalogue rows; flour is not a special case, and there is no score bonus.
   - Unit test, hungry, beside a bakery and a hearth: Flour 0 -> 332, Charcoal 0 -> 665, RawMeat 0 -> 490. Every ware with its own worth keeps it exactly.

**Proof with the switch off:**
- **R151 day-hash comparison.** Build f52d8a1 against the switch build, `research --hash-every 1`, 20 days, seed 900001:
  - C1 (developed): 20 of 20 day hashes identical;
  - C6 (wilderness): 20 of 20 identical;
  - stats, lineage, population_daily and events_daily byte-identical on both.
- **Pins:** D18 default, D27 dev3 and `D28Day3HashTests` pass.
- **Static audits:** `StaticAudit_NoMutableStatics` (God.Runner.Tests) and the 11 Static* tests of God.Sim.Tests pass.
- **Other tests:**
  - `Brain_Budget` passes;
  - `D28_MemoCrossCheck_Batch2SwitchesOn_EqualsUnchecked`, now run with every switch on (0xffffff), passes;
  - all D28Batch2, D28Memo and D28Planning tests pass (29);
  - `check-game-compile`: 0 errors.
- **`--memo-check 1` with the switch on** (0x80000f, farms:4, seed 900001, 3 days): clean. Its hash equals the unchecked run's.

**Measurement** (farms:4, 5 seeds × 15 days):
- "takes" = bread-chain wheat takes;
- "made share" = made share of eating;
- "retire" applies the rule against B.

| arm | `--p3` | alive | births | bread made (seeds) | flour made (seeds) | takes (seeds) | made share | retire |
|---|---|---|---|---|---|---|---|---|
| *infinite forage* | | | | | | | | |
| B | 0xf | 346.2 | 126.2 | 36 (1/5) | 0 | 5 (1/5) | 0.047 | - |
| B + BreadPlan | 0x80000f | 342.6 | 120.8 | **0** | 10 (3/5) | 39 (4/5) | 0.018 | fails |
| B + BreadPlan + PartialTake | 0x84000f | 342.0 | 120.0 | 12 (1/5) | 14 (4/5) | 49 (5/5) | 0.020 | fails |
| P' + WaterCarry | 0x3bfdcf | 339.6 | 119.2 | 36 (2/5) | 0 | 22 (5/5) | 0.029 | fails |
| P' + WaterCarry + BreadPlan | 0xbbfdcf | 334.0 | 112.8 | **0** | 17 (3/5) | 42 (5/5) | 0.010 | fails |
| P' + WaterCarry + PartialTake | 0x3ffdcf | 338.2 | 119.0 | 36 (2/5) | 0 | 27 (5/5) | 0.033 | fails |
| P' + WaterCarry + PartialTake + BreadPlan | 0xbffdcf | 342.6 | 119.8 | **0** | 19 (3/5) | 37 (5/5) | 0.012 | fails |
| *finite forage* | | | | | | | | |
| B | 0xf | 239.4 | 74.2 | 0 | 0 | 0 | 0.047 | - |
| B + BreadPlan | 0x80000f | 226.8 | 67.4 | 0 | 3 (2/5) | 11 (4/5) | 0.017 | fails (5/5 lower) |
| B + BreadPlan + PartialTake | 0x84000f | 228.6 | 67.4 | 0 | 2 (1/5) | 7 (3/5) | 0.012 | fails (5/5 lower) |

**Result: the goal (bread on most seeds) is not met.**
- BreadPlan opens the first links:
  - bread becomes a candidate (seed 900004: chosen 4,387 times; B: 0);
  - flour is milled for the first time (1110 used on 3-4 of 5 seeds);
  - bread-chain wheat takes rise 5 -> 39.
- But no bread is baked, made share of eating falls, and survival and births fall. Every BreadPlan arm fails the retire rule.

**Where the chain stops next** (trace, 0x80000f, seed 900004, 15 days):
- **The wheat TAKE mask.**
  - 285 wheat takes were planned and 15 submitted (all accepted).
  - Planners stood at a field bin with every wheat lot too heavy whole on 427 person-ticks, against 6 where a lot fitted.
  - With PartialTake added, takes reach every seed (49), but only 1 of 5 seeds bakes.
- **Labour diverted to intermediates.** Charcoal now carries the bread's worth per unit (665 in the unit test) and so does every chain input. People spend their time on Make Charcoal (1,011 station steps, 3 charcoal completed), clay (634 take steps) and logs (683). Make Bread frames got to at most 2 units of the first input and 1 of the second, and never completed.
- **Score.** Bread lost as a top-6 candidate 8,513 times (Relieve 4,746, Crop 2,173), with a mean gap of 283.

The cost on survival and births is consistent with that diverted labour.

**Kept** (default off, proven neutral) **as a research switch.** It is not a candidate for default-on.

**What this says about the next change:**
- With the knowledge and worth blocks open, the wheat TAKE is the hard block on farms:4. That makes the owner's carry-sized TAKE ruling now the first block, not the second.
- Intermediate worth needs a bound before it can help. One option is to value an intermediate only while a frame of the person's own stack needs it, rather than from the product's worth at large. That is a candidate for the next attempt, not tried here.

# D28 WP4 Set C (owner D29, 4 Dec): the first physical change of the run

Branch `d28-phase3`, 4 Dec 2026, from `unity/poc` 1a63286. The owner answered R139 with "Set C" (D29). Nothing else changed:
- the side questions of R139 (compounding portions; 8 plots for about 225 founders) and the carry-sized TAKE ruling stay open with their defaults;
- the runner default of 6 portions stays;
- no switch default flipped;
- `Percept.StoreShows = 3`.

Runs were taken on a shared machine (other agents ran 2-3 sim processes, a Unity import and a player build), so no timing here is formal.

## S0. Summary

- **Rows changed** (catalogue commit e4a291c, nothing else):
  - Bread (OBJ-029): nutrition 400 -> 800.
  - Farm wheat recipe 1040: 3 -> 6 wheat on a fully tended plot. The seed is still handed back, and fewer tends scale as before (2 / 4 / 6 wheat for 0 / 1 / 2 tends).
  - Recipe labour halved on the four recipes of the bread chains the bound evaluates:
    - 1029 bread at the bakery: 150 -> 75;
    - 11029 bread from flour at the bakery: 150 -> 75;
    - 1110 flour at the stone workshop: 90 -> 45;
    - 1051 charcoal at the primitive hearth: 90 -> 45.
- **Why only these labour rows.** "Recipe labour halved" was ambiguous: it could mean every recipe, or only the chain's. This is the narrowest reading that reproduces the reported set C ratios. Leaving charcoal out would give about 6.1x, not 6.3x.
- **What this leaves out.** Meat nutrition is not changed, so the bound's set C meat column (13.69) is not reproduced; meat stays at 6.30. The charcoal kiln (11051), beer, ration and every other recipe are unchanged, as are crop labour, tends, carry and tools.
- **Bound:** set C delivered the predicted ratios exactly. Bread via flour gives 14.00 nutrition per labour tick at 6 portions (6.25x infinite forage; predicted 6.25x) and 3.29 at 1 portion (1.47x; predicted 1.47x).
- **Pins.** Four pins moved and were re-pinned once (section S2):
  - `--hq 0`;
  - the D27 dev3 pin;
  - the four C1 day-end hashes;
  - the P23 farm wheat count.

  Five of the six bench hashes moved; p12 (wilderness, 1 tribe) did not. The D18 default and OldDefault pins did not move, and the legacy neutrality pins are unchanged.
- **Verification:** see section S3. The full suite result is recorded there.
- **Economy:** set C alone does **not** make the autonomous economy out-feed foraging, in either regime.
  - **Almost no bread.** Plain developed3 made none in any arm, regime or seed in 30 days. With `farms:4` and infinite forage, one seed per arm baked: B on 900005 (72 units, 6 batches) and P' on 900001 (36 units). In the 60-day pair, P' baked once (900005, 12 units). No flour was ever milled.
  - Wheat is harvested (B about 35 harvest units a seed in infinite forage), but almost none of it reaches a bakery. This is consistent with batch 3's blocker 1 (the whole-lot TAKE legality check keeps merged harvests in field bins); it was not re-traced in this batch. So doubling bread nutrition, wheat yield and chain labour reaches almost no one's plate.
  - Made food is still about 3.5% of what B eats (made share 0.036 before, 0.035 after). It is almost all meat.
- **B changed only within seed noise**, consistent with B rarely completing the chains whose rows set C touched (section S4):
  - infinite forage: alive 507.9 -> 514.1 and births 297.1 -> 300.1 (6/10 seeds higher);
  - finite forage: alive 99.0 -> 99.3 (5/10) and births 93.9 -> 90.3 (3/10).
- **Coverage:** ROW_STATUS was regenerated from B after set C (`developed3,stock:2`, 10 seeds x 30 days): 40 objects and 14 buildings are autonomous on some seed (batch 3: 39 and 15).
- **Default switches:** none flipped, and none qualifies on this evidence (section S5).

## S1. Bound before and after (`god-train chain-bound --forage-measured 2.241 --forage-finite 0.963`, tools, median distances)

The predicted ratios come from the batch 2 decision table (1d), set C row. The 1-portion case is part of the same output.

| chain | portions | before: marginal (x inf) | predicted set C | after: marginal / amortised (x inf / x finite) |
|---|---|---|---|---|
| wheat -> flour -> bread (1110, 11029) | 6 | 5.78 (2.58x) | 14.00 (6.25x) | **14.00 / 11.01 (6.25x / 14.5x)** |
| wheat -> flour -> bread (1110, 11029) | 1 | 1.27 (0.57x) | 3.29 (1.47x) | **3.29 / 2.58 (1.47x / 3.4x)** |
| wheat -> bread (1029) | 6 | 5.12 (2.29x) | 12.53 | 12.53 / 10.19 (5.59x) |
| wheat -> bread (1029) | 1 | 1.09 (0.48x) | 2.83 | 2.83 / 2.29 (1.26x) |
| wheat -> beer (1003), hunger only | 6 / 1 | 2.37 / 0.54 | - | 2.68 / 0.64 (the wheat is cheaper) |
| wheat -> bread -> ration (1030) | 6 / 1 | 11.62 / 1.12 | - | 12.30 / 1.38 (ration nutrition unchanged: a ration is now worth less than the bread it is made from) |
| wild cattle -> meat | 6 / 1 | 6.30 / 1.37 | 13.69 / 3.06 (meat nutrition x2 in the bound's set) | 6.30 / 1.37 (meat not changed) |

- Land: plots per person at 6 portions 0.14 -> 0.03 (flour bread; direct bread 0.21 -> 0.05), so developed3's 8 plots could now feed about 160-270 people on bread instead of 40-57.
- Amortised flour bread is 11.01 against the predicted 10.92. The bound's labour factor did not reach the amortised material costs; halving charcoal now does.
- **Cross-check fixture** `D28_Bound_PerfectBreadChain_MatchesTheCalculator`: the scripted chain now plants one plot. One plot gives the 6 wheat the three batches use; it was two plots of 3 before. The fixture measures 798 busy ticks against the calculator's 797 (36.09 against 36.14 nutrition per tick). It measured 1468 / 1468 before. The 10% tolerance is unchanged.
- **Adjustment-set table:** `chain-bound`'s set rows are now factors over the catalogue in force, which is set C. Its "0 today" row is set C.

## S2. Pins: old -> new (re-pinned once, commit d629b47)

| pin | where | old | new |
|---|---|---|---|
| default 2d | `D18Tests.PinnedDefault2dValue` | 453a14c7106517c2 | **unchanged** |
| OldDefault | `D18Tests.PinnedOldDefault2dValue` | 188b2c4c66ba0317 | **unchanged** |
| `--hq 0` (D20) | `D18Tests.PinnedPreHq2dValue` | 06e584cac7e20814 | c352e90da4dfe433 |
| D27 dev3 scenario, 2 days | `D27ScenarioTests.PinnedDev3FullStock2d` | 14975895960816317890 | 11049080434491345349 |
| C1 day-end hashes, days 1-4 | `D28Day3HashTests` (pinned to build B1 8942737 until set C; re-pinned at d629b47, it now holds the set C day-end hashes and no longer equals B1) | 97ff838c2d0a3db6, cfd51207d9a9f5c2, 08e31a1e4be09a2a, 2afb1f0130956e95 | a2ab29e805ab39b4, 9956381d589349c5, b7de507663d7695d, 457a3e66c4c7296a |
| farm recipe wheat count | `P23CatalogueTests.Farm_IsAField_...` | 3 | 6 |
| CatalogueHash | `Catalogue.Index.g.cs` (generated; no test pins its value) | 6b33c03a... | 022dd47b... |

Notes on the pins:
- **Legacy neutrality pins** (M4LifeCycle, M5Neutrality, F1Neutrality, Demog*) passed unchanged.
- **Thresholds and gates:** none was lowered and none would have had to be.
- **Default pins:** the default 2-day wilderness worlds (6 tribes) never reach a bakery, farm or the changed recipes in 2 days, so the default and OldDefault pins stand.
- **Why `--hq 0` moved:** its world places differently and does reach a changed row.

**Bench exactness references** (`docs/unification/experiments/d28/setc_bench_hashes.csv`):
- What was run: `god-train bench --mode minimal --seed 900001`, at the six sizes of `d28-bench.ps1 -Set final`.
- What moved: five of six final hashes. Only p12 (wilderness, 1 tribe) is unchanged.
- Cause check: the pre-set-C build (1a63286) reproduced the A6 hashes for p72 and p225, so set C alone moved them.
- Timings: taken on a shared machine and not comparable.

| size | A6 (before set C) | after set C |
|---|---|---|
| p12 | e030785f76c2849c | e030785f76c2849c |
| p72 | 00d3017102bc24ee | 0f5224f416ea5c89 |
| p225 | 2202decc9684adee | f0f2780b4cf3a6d7 |
| p450 | f7d69ec2dc97295d | 5db4904b807d2aff |
| p600 | 3381efbf7f9373bd | 9aa7584a3bf77ada |
| p1200 | df91015064cd95d5 | 7bec4c9f5378f8e1 |

## S3. Verification (rule R152)

| check | result |
|---|---|
| Release build (`DotNet/God.sln`) | 0 errors |
| `AgentScripts/check-game-compile.ps1` | 0 errors |
| Targeted God.Runner: Catalogue* (incl. CatalogueMechanics, source/sink audits), E1, D18, D19*, D20, D27*, D28*, WP3, WP4, Determinism, HeuristicBrain, Static*, Brain_Budget, P22*, P23* | 533/536 before the last re-pins. The 3 failures were `D20_Hq0` (the `--hq 0` pin), the P23 wheat count, and `H1_H2_H3` (known). After re-pinning, the 18 pin and catalogue tests pass. |
| Targeted God.Sim: UN0Foundation, FloatingPointStability, Rng, Save, Hash, Static* | 113/113 |
| `--memo-check 1`, developed3,stock:2, `--p3 0x7fffff`, seed 900001, 3 days | exit 0 (no memo, index or hash difference) |
| **Full suite** at d629b47, `dotnet test DotNet/God.sln -c Release` (`out/suite_setC.txt`, 38 min) | **God.Sim 684/684; God.Runner 1,007 passed, 1 skipped, 1 failed**. The failure is `HeuristicBrainTests.H1_H2_H3` ("Expected >= 2, was 1"), the same result as before set C, so set C does not change it either way. `Motor_Scale_NoAllPairs`, `World_Scale_NoAllPairs` and `LabAll_UnderSixtySecondsOnOneCore` passed. |

- The suite ran on a machine shared with other agents' processes, and with my own re-measurement during its first minutes.
- Unity EditMode was not run.

## S4. Re-measurement (same seeds and arms as batch 3 item 5)

Method:
- Runs: `god-train heuristic --seeds 900001-900010 --days 30 --time-budget 1 --phase3-obs 1 --workers 4`, at most 4 of these processes at a time.
- Arms: F = `--food-mode forage`; B = `--p3 0xf` (default switches); P' = `--p3 0x3bfccf`.
- Scenarios: `developed3,stock:2` and `developed3,stock:2,farms:4`.
- Forage regimes: infinite (i), and finite (f) with the C3 flags `--forage-stock 10 --forage-regen 6 --lean-days 3 --lean-regen 250`.
- Builds: "after" is the set C build (e4a291c); "before" is batch 3.
- The batch 3 runs are valid as "before": the pre-set-C build at 1a63286 reproduced batch 3's B per-seed run hashes on 10/10 seeds in both regimes (`Bbefore` runs), so code merged since batch 3 changed nothing.

Reading the tables:
- "x>y" counts the seeds where x is higher.
- Food-work ticks are forage work plus chain work; nutrition per food-work tick is split by source.
- Time-budget rows are shares of all person-ticks.

**Against the new bound.** Bread via flour is 14.00 per labour tick at 6 portions and 3.29 at 1 portion; forage measures 2.24 (infinite) and 0.96 (finite). What the economy achieved:

| scenario, regime | made nutrition per chain tick, B | made nutrition per chain tick, P' | share of the bound |
|---|---|---|---|
| plain, infinite | 0.57 | 0.66 | about 4-5% |
| plain, finite | 0.70 | 0.62 | about 4-5% |

Batch 3 was 0.55 / 0.60 (i) and 0.66 / 0.55 (f), about 10% of the old bound. The economy did not move; the bound did.

**B before vs after set C (default switches, same seeds):**

| scenario | alive before -> after | births | goods made (units) | made share of eaten | made nutrition/chain tick | B>Bold seeds (alive / births) |
|---|---|---|---|---|---|---|
| plain i | 507.9 -> 514.1 | 297.1 -> 300.1 | 809.6 -> 834.1 | 0.036 -> 0.035 | 0.554 -> 0.572 | 6/10, 6/10 |
| plain f | 99.0 -> 99.3 | 93.9 -> 90.3 | 391.0 -> 445.9 | 0.035 -> 0.044 | 0.658 -> 0.698 | 5/10, 3/10 |
| farms:4 i | 510.7 -> 509.9 | 297.2 -> 296.7 | 916.9 -> 951.3 | 0.035 -> 0.039 | 0.440 -> 0.478 | 4/10, 5/10 |
| farms:4 f | 98.0 -> 100.6 | 94.2 -> 93.8 | 491.2 -> 526.8 | 0.039 -> 0.043 | 0.590 -> 0.657 | 4/10, 4/10 |
| 60 days plain i | 758.0 -> 776.3 | 618.5 -> 634.7 | 1348.1 -> 1347.0 | 0.021 -> 0.020 | 0.444 -> 0.450 | 7/10, 7/10 |

What changed for B:
- Every hash changed.
- Survival and births moved within seed noise: no direction on 7 or more of 10 seeds, except the 60-day pair (7/10 up).
- Production rose a little (charcoal, meat). Made share of eating stays at 2-4%.

**F changed too**, though F eats no made food:
- Plain i: alive 526.6 -> 515.8 (higher on only 1/10 seeds); births 312.8 -> 304.3.
- Plain f: alive 97.7 -> 98.8.
- Activity is near-identical (collections, crafts, forage counts within a few %).
- Likely cause, not traced: set C changes what the brain values (bread at 800, cheaper charcoal), and the chaotic divergence that follows. The infinite-forage F drop on 9/10 seeds is larger than its spread suggests and is open.


### plain, i, after set C: 10 seeds
| metric | F | B | P | P>F | P>B | B>F |
|---|---|---|---|---|---|---|
| alive end | 515.8 | 514.1 | 513.0 | 6/10 | 7/10 | 4/10 |
| births | 304.3 | 300.1 | 299.5 | 5/10 | 6/10 | 2/10 |
| deaths | 13.5 | 11.0 | 11.5 | 4/10 | 4/10 | 4/10 |
| food-work share of awake | 0.243 | 0.283 | 0.264 | 10/10 | 0/10 | 10/10 |
| nutrition / food-work tick (all) | 2.228 | 1.945 | 2.075 | 0/10 | 10/10 | 0/10 |
|   forage nutrition / food-work tick | 2.228 | 1.860 | 2.018 | 0/10 | 10/10 | 0/10 |
|   made nutrition / food-work tick | 0.000 | 0.085 | 0.057 | 10/10 | 0/10 | 10/10 |
| forage nutrition / forage tick | 2.228 | 2.187 | 2.207 | 1/10 | 7/10 | 1/10 |
| made nutrition / chain tick | 0.000 | 0.572 | 0.664 | 10/10 | 7/10 | 10/10 |
| chain ticks | 0.0 | 440469.3 | 230990.4 | 10/10 | 0/10 | 10/10 |
| made nutrition produced | 0.0 | 247080.0 | 153570.0 | 10/10 | 0/10 | 10/10 |
| made share of eaten | 0.000 | 0.035 | 0.021 | 10/10 | 0/10 | 10/10 |
| tb food & water | 0.137 | 0.133 | 0.135 | 1/10 | 10/10 | 0/10 |
| tb extraction | 0.007 | 0.009 | 0.008 | 6/10 | 1/10 | 9/10 |
| tb manufacturing | 0.001 | 0.002 | 0.002 | 9/10 | 0/10 | 10/10 |
| tb construction | 0.003 | 0.003 | 0.003 | 6/10 | 5/10 | 4/10 |
| tb travel | 0.174 | 0.192 | 0.183 | 8/10 | 0/10 | 10/10 |
| tb waiting/discretionary | 0.172 | 0.168 | 0.172 | 4/10 | 6/10 | 2/10 |
| tools made | 7.0 | 4.8 | 8.4 | 4/10 | 8/10 | 3/10 |
| iron bars | 0.0 | 0.3 | 0.3 | 2/10 | 2/10 | 2/10 |
| wheat harvested units | 0.0 | 35.1 | 41.0 | 7/10 | 5/10 | 9/10 |
| bread made | 0.0 | 0.0 | 0.0 | 0/10 | 0/10 | 0/10 |
| flour made | 0.0 | 0.0 | 0.0 | 0/10 | 0/10 | 0/10 |
| charcoal made | 0.1 | 3.1 | 1.6 | 6/10 | 1/10 | 9/10 |
| meat made | 0.0 | 146.4 | 90.6 | 10/10 | 1/10 | 10/10 |
| goods made (units) | 198.2 | 834.1 | 608.4 | 10/10 | 0/10 | 10/10 |
| logs collected | 406.2 | 454.3 | 429.0 | 6/10 | 5/10 | 9/10 |

### plain, f, after set C: 10 seeds
| metric | F | B | P | P>F | P>B | B>F |
|---|---|---|---|---|---|---|
| alive end | 98.8 | 99.3 | 99.9 | 6/10 | 6/10 | 3/10 |
| births | 100.8 | 90.3 | 94.5 | 3/10 | 5/10 | 1/10 |
| deaths | 227.0 | 216.0 | 219.6 | 2/10 | 7/10 | 0/10 |
| food-work share of awake | 0.396 | 0.433 | 0.422 | 10/10 | 2/10 | 10/10 |
| nutrition / food-work tick (all) | 0.957 | 0.920 | 0.930 | 2/10 | 7/10 | 1/10 |
|   forage nutrition / food-work tick | 0.957 | 0.863 | 0.896 | 0/10 | 10/10 | 0/10 |
|   made nutrition / food-work tick | 0.000 | 0.057 | 0.034 | 10/10 | 0/10 | 10/10 |
| forage nutrition / forage tick | 0.956 | 0.935 | 0.946 | 4/10 | 7/10 | 3/10 |
| made nutrition / chain tick | 0.000 | 0.698 | 0.620 | 10/10 | 4/10 | 10/10 |
| chain ticks | 0.0 | 188749.3 | 124104.8 | 10/10 | 0/10 | 10/10 |
| made nutrition produced | 0.0 | 140040.0 | 81540.0 | 10/10 | 0/10 | 10/10 |
| made share of eaten | 0.000 | 0.044 | 0.026 | 10/10 | 1/10 | 10/10 |
| tb food & water | 0.150 | 0.148 | 0.149 | 2/10 | 8/10 | 2/10 |
| tb extraction | 0.006 | 0.007 | 0.006 | 9/10 | 2/10 | 9/10 |
| tb manufacturing | 0.001 | 0.002 | 0.002 | 9/10 | 2/10 | 10/10 |
| tb construction | 0.004 | 0.004 | 0.004 | 5/10 | 4/10 | 5/10 |
| tb travel | 0.240 | 0.257 | 0.251 | 10/10 | 3/10 | 10/10 |
| tb waiting/discretionary | 0.146 | 0.142 | 0.144 | 1/10 | 6/10 | 1/10 |
| tools made | 2.5 | 0.9 | 1.2 | 1/10 | 4/10 | 0/10 |
| iron bars | 0.0 | 0.0 | 0.0 | 0/10 | 0/10 | 0/10 |
| wheat harvested units | 0.0 | 12.8 | 18.9 | 7/10 | 6/10 | 5/10 |
| bread made | 0.0 | 0.0 | 0.0 | 0/10 | 0/10 | 0/10 |
| flour made | 0.0 | 0.0 | 0.0 | 0/10 | 0/10 | 0/10 |
| charcoal made | 0.0 | 2.2 | 0.3 | 2/10 | 1/10 | 6/10 |
| meat made | 0.0 | 64.8 | 37.2 | 9/10 | 2/10 | 10/10 |
| goods made (units) | 101.6 | 445.9 | 317.2 | 10/10 | 2/10 | 10/10 |
| logs collected | 160.7 | 184.7 | 165.8 | 6/10 | 2/10 | 7/10 |

### farms:4, i: after set C (F, B, P) and batch 3 before (Bold, Pold): 10 seeds
| metric | F | B | P | Bold | Pold | P>F | P>B | B>F | B>Bold | P>Pold |
|---|---|---|---|---|---|---|---|---|---|---|
| alive end | 522.0 | 509.9 | 510.7 | 510.7 | 513.9 | 2/10 | 4/10 | 3/10 | 4/10 | 4/10 |
| births | 307.3 | 296.7 | 298.2 | 297.2 | 302.4 | 2/10 | 4/10 | 3/10 | 5/10 | 3/10 |
| deaths | 10.3 | 11.8 | 12.5 | 11.5 | 13.5 | 5/10 | 6/10 | 7/10 | 6/10 | 3/10 |
| food-work share of awake | 0.244 | 0.293 | 0.274 | 0.293 | 0.274 | 10/10 | 0/10 | 10/10 | 7/10 | 4/10 |
| nutrition / food-work tick (all) | 2.234 | 1.883 | 1.982 | 1.881 | 1.985 | 0/10 | 9/10 | 0/10 | 6/10 | 5/10 |
|   forage nutrition / food-work tick | 2.234 | 1.793 | 1.933 | 1.799 | 1.934 | 0/10 | 9/10 | 0/10 | 5/10 | 5/10 |
|   made nutrition / food-work tick | 0.000 | 0.091 | 0.049 | 0.083 | 0.051 | 10/10 | 0/10 | 10/10 | 6/10 | 5/10 |
| forage nutrition / forage tick | 2.234 | 2.194 | 2.201 | 2.199 | 2.204 | 3/10 | 6/10 | 1/10 | 5/10 | 5/10 |
| made nutrition / chain tick | 0.000 | 0.478 | 0.422 | 0.440 | 0.428 | 10/10 | 2/10 | 10/10 | 6/10 | 4/10 |
| chain ticks | 0.0 | 545819.4 | 340780.1 | 545878.1 | 345230.7 | 10/10 | 0/10 | 10/10 | 5/10 | 5/10 |
| made nutrition produced | 0.0 | 268650.0 | 136140.0 | 247170.0 | 144480.0 | 10/10 | 0/10 | 10/10 | 6/10 | 5/10 |
| made share of eaten | 0.000 | 0.039 | 0.019 | 0.035 | 0.020 | 10/10 | 0/10 | 10/10 | 7/10 | 4/10 |
| tb food & water | 0.138 | 0.132 | 0.134 | 0.132 | 0.134 | 0/10 | 7/10 | 0/10 | 6/10 | 4/10 |
| tb extraction | 0.007 | 0.010 | 0.008 | 0.010 | 0.008 | 10/10 | 1/10 | 10/10 | 3/10 | 2/10 |
| tb manufacturing | 0.001 | 0.002 | 0.002 | 0.002 | 0.002 | 10/10 | 0/10 | 10/10 | 4/10 | 4/10 |
| tb construction | 0.003 | 0.003 | 0.003 | 0.003 | 0.003 | 4/10 | 4/10 | 3/10 | 5/10 | 4/10 |
| tb travel | 0.176 | 0.197 | 0.188 | 0.198 | 0.189 | 9/10 | 1/10 | 10/10 | 4/10 | 5/10 |
| tb waiting/discretionary | 0.170 | 0.165 | 0.172 | 0.165 | 0.171 | 5/10 | 8/10 | 2/10 | 7/10 | 5/10 |
| tools made | 7.6 | 5.3 | 8.4 | 5.6 | 6.0 | 4/10 | 7/10 | 4/10 | 4/10 | 7/10 |
| iron bars | 0.0 | 0.4 | 0.6 | 0.9 | 0.5 | 4/10 | 2/10 | 2/10 | 0/10 | 3/10 |
| wheat harvested units | 0.0 | 129.2 | 176.6 | 142.5 | 149.8 | 10/10 | 9/10 | 10/10 | 3/10 | 7/10 |
| bread made | 0.0 | 7.2 | 3.6 | 1.2 | 0.0 | 1/10 | 1/10 | 1/10 | 1/10 | 1/10 |
| flour made | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0/10 | 0/10 | 0/10 | 0/10 | 0/10 |
| charcoal made | 0.0 | 4.2 | 2.2 | 3.7 | 0.9 | 9/10 | 2/10 | 9/10 | 4/10 | 5/10 |
| meat made | 0.0 | 126.6 | 66.0 | 118.2 | 67.2 | 10/10 | 2/10 | 10/10 | 4/10 | 5/10 |
| goods made (units) | 215.1 | 951.3 | 698.1 | 916.9 | 676.0 | 10/10 | 0/10 | 10/10 | 6/10 | 6/10 |
| logs collected | 410.2 | 445.9 | 437.8 | 430.8 | 401.3 | 8/10 | 5/10 | 7/10 | 6/10 | 8/10 |

### farms:4, f: after set C (F, B, P) and batch 3 before (Bold, Pold): 10 seeds
| metric | F | B | P | Bold | Pold | P>F | P>B | B>F | B>Bold | P>Pold |
|---|---|---|---|---|---|---|---|---|---|---|
| alive end | 96.7 | 100.6 | 91.3 | 98.0 | 92.9 | 4/10 | 1/10 | 6/10 | 4/10 | 5/10 |
| births | 101.1 | 93.8 | 91.8 | 94.2 | 92.1 | 0/10 | 4/10 | 1/10 | 4/10 | 5/10 |
| deaths | 229.4 | 218.2 | 225.5 | 221.2 | 224.2 | 2/10 | 10/10 | 2/10 | 3/10 | 5/10 |
| food-work share of awake | 0.397 | 0.435 | 0.424 | 0.437 | 0.429 | 10/10 | 1/10 | 10/10 | 5/10 | 3/10 |
| nutrition / food-work tick (all) | 0.957 | 0.917 | 0.920 | 0.908 | 0.913 | 2/10 | 5/10 | 1/10 | 5/10 | 7/10 |
|   forage nutrition / food-work tick | 0.957 | 0.858 | 0.891 | 0.854 | 0.881 | 0/10 | 10/10 | 0/10 | 6/10 | 6/10 |
|   made nutrition / food-work tick | 0.000 | 0.059 | 0.028 | 0.053 | 0.032 | 10/10 | 1/10 | 10/10 | 5/10 | 3/10 |
| forage nutrition / forage tick | 0.956 | 0.939 | 0.951 | 0.935 | 0.942 | 4/10 | 7/10 | 1/10 | 7/10 | 5/10 |
| made nutrition / chain tick | 0.000 | 0.657 | 0.452 | 0.590 | 0.482 | 10/10 | 2/10 | 10/10 | 5/10 | 3/10 |
| chain ticks | 0.0 | 208556.2 | 145863.7 | 209521.0 | 150905.9 | 10/10 | 0/10 | 10/10 | 3/10 | 5/10 |
| made nutrition produced | 0.0 | 143940.0 | 65970.0 | 131280.0 | 74070.0 | 10/10 | 1/10 | 10/10 | 5/10 | 4/10 |
| made share of eaten | 0.000 | 0.043 | 0.021 | 0.039 | 0.023 | 10/10 | 1/10 | 10/10 | 5/10 | 5/10 |
| tb food & water | 0.150 | 0.148 | 0.149 | 0.148 | 0.149 | 5/10 | 6/10 | 4/10 | 4/10 | 5/10 |
| tb extraction | 0.005 | 0.007 | 0.007 | 0.007 | 0.007 | 10/10 | 2/10 | 10/10 | 5/10 | 4/10 |
| tb manufacturing | 0.001 | 0.002 | 0.002 | 0.002 | 0.002 | 9/10 | 2/10 | 8/10 | 5/10 | 6/10 |
| tb construction | 0.004 | 0.004 | 0.004 | 0.004 | 0.004 | 8/10 | 7/10 | 4/10 | 3/10 | 7/10 |
| tb travel | 0.241 | 0.256 | 0.252 | 0.256 | 0.254 | 10/10 | 2/10 | 10/10 | 5/10 | 3/10 |
| tb waiting/discretionary | 0.146 | 0.143 | 0.143 | 0.143 | 0.143 | 1/10 | 7/10 | 1/10 | 5/10 | 4/10 |
| tools made | 2.7 | 1.1 | 1.8 | 1.5 | 2.2 | 3/10 | 4/10 | 1/10 | 3/10 | 2/10 |
| iron bars | 0.0 | 0.2 | 0.0 | 0.0 | 0.0 | 0/10 | 0/10 | 2/10 | 2/10 | 0/10 |
| wheat harvested units | 0.0 | 86.3 | 90.0 | 73.0 | 52.2 | 10/10 | 6/10 | 10/10 | 6/10 | 8/10 |
| bread made | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0/10 | 0/10 | 0/10 | 0/10 | 0/10 |
| flour made | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0/10 | 0/10 | 0/10 | 0/10 | 0/10 |
| charcoal made | 0.0 | 1.9 | 0.9 | 0.9 | 0.2 | 6/10 | 2/10 | 6/10 | 4/10 | 5/10 |
| meat made | 0.0 | 52.8 | 36.6 | 67.2 | 45.0 | 10/10 | 3/10 | 10/10 | 5/10 | 4/10 |
| goods made (units) | 102.2 | 526.8 | 349.4 | 491.2 | 329.0 | 10/10 | 1/10 | 10/10 | 5/10 | 7/10 |
| logs collected | 143.3 | 165.8 | 150.5 | 160.9 | 150.9 | 7/10 | 3/10 | 6/10 | 6/10 | 6/10 |

### 60 days, plain, infinite forage: after set C (B, P) and batch 3 before (Bold, Pold): 10 seeds
| metric | B | P | Bold | Pold | P>B | B>Bold | P>Pold |
|---|---|---|---|---|---|---|---|
| alive end | 776.3 | 776.2 | 758.0 | 793.7 | 5/10 | 7/10 | 4/10 |
| births | 634.7 | 632.0 | 618.5 | 650.5 | 5/10 | 7/10 | 3/10 |
| deaths | 83.4 | 80.8 | 85.5 | 81.8 | 1/10 | 3/10 | 3/10 |
| food-work share of awake | 0.285 | 0.268 | 0.285 | 0.269 | 0/10 | 5/10 | 4/10 |
| nutrition / food-work tick (all) | 1.941 | 2.057 | 1.943 | 2.040 | 10/10 | 6/10 | 8/10 |
|   forage nutrition / food-work tick | 1.892 | 2.022 | 1.892 | 2.008 | 10/10 | 4/10 | 6/10 |
|   made nutrition / food-work tick | 0.048 | 0.036 | 0.050 | 0.031 | 1/10 | 6/10 | 5/10 |
| forage nutrition / forage tick | 2.129 | 2.155 | 2.137 | 2.146 | 9/10 | 4/10 | 7/10 |
| made nutrition / chain tick | 0.450 | 0.577 | 0.444 | 0.462 | 8/10 | 6/10 | 6/10 |
| chain ticks | 944293.8 | 479095.0 | 946605.0 | 514208.8 | 0/10 | 5/10 | 2/10 |
| made nutrition produced | 406560.0 | 274410.0 | 414060.0 | 248850.0 | 1/10 | 6/10 | 5/10 |
| made share of eaten | 0.020 | 0.014 | 0.021 | 0.013 | 1/10 | 6/10 | 5/10 |
| tb food & water | 0.128 | 0.129 | 0.129 | 0.129 | 7/10 | 4/10 | 4/10 |
| tb extraction | 0.005 | 0.004 | 0.005 | 0.004 | 1/10 | 2/10 | 5/10 |
| tb manufacturing | 0.001 | 0.001 | 0.001 | 0.001 | 0/10 | 4/10 | 5/10 |
| tb construction | 0.002 | 0.002 | 0.002 | 0.002 | 3/10 | 3/10 | 3/10 |
| tb travel | 0.205 | 0.196 | 0.204 | 0.197 | 0/10 | 6/10 | 4/10 |
| tb waiting/discretionary | 0.156 | 0.160 | 0.156 | 0.159 | 7/10 | 6/10 | 6/10 |
| tools made | 9.2 | 12.8 | 9.3 | 13.3 | 7/10 | 7/10 | 4/10 |
| iron bars | 0.6 | 0.6 | 0.4 | 1.1 | 4/10 | 2/10 | 3/10 |
| wheat harvested units | 39.7 | 77.3 | 43.2 | 77.7 | 7/10 | 3/10 | 3/10 |
| bread made | 0.0 | 1.2 | 0.0 | 0.0 | 1/10 | 0/10 | 1/10 |
| flour made | 0.0 | 0.0 | 0.0 | 0.0 | 0/10 | 0/10 | 0/10 |
| charcoal made | 5.3 | 3.5 | 3.5 | 2.3 | 1/10 | 7/10 | 5/10 |
| meat made | 230.4 | 173.4 | 219.6 | 124.2 | 2/10 | 6/10 | 6/10 |
| goods made (units) | 1347.0 | 1065.8 | 1348.1 | 996.5 | 1/10 | 5/10 | 5/10 |
| logs collected | 722.2 | 664.0 | 665.3 | 641.3 | 3/10 | 6/10 | 6/10 |

## S5. Does set C make the economy out-feed foraging? No

**Infinite forage.** F gets 2.23 nutrition per food-work tick:
- B gets 1.95 and P' 2.08 (plain); the order is F > P' > B on every seed (P'>F 0/10, B>F 0/10).
- Survival is a tie with F (plain: F 515.8, B 514.1, P' 513.0).

**Finite forage** (plain).

| arm | nutrition per food-work tick | alive | births |
|---|---|---|---|
| F | 0.96 | 98.8 | 100.8 |
| B | 0.92 | 99.3 | 90.3 |
| P' | 0.93 | 99.9 | 94.5 |

Forage stays 95-97% of what everyone eats.

**Why it does not out-feed foraging:**
- The chain almost never completes. No flour was milled, and bread appeared on 3 of 140 seed-runs (section S0).
- Made food is still meat (unchanged physics).
- The bound now says a completed bread chain would give 6x infinite forage. The measured economy is limited by execution, not by physics.

**Default-on bar (reported, nothing flipped):**
- No switch qualifies on this evidence.
- Bundle P' against B:
  - plain i: alive -1.1 (P'>B 7/10), births -0.6 (6/10);
  - plain f: +0.6 (6/10), births +4.2 (5/10);
  - farms:4 i: about level (4/10);
  - farms:4 f: **-9.3 alive (P'>B on 1/10)**.
- P''s batch 3 lead in infinite forage (+15.6 alive, 8/10) is gone; its batch 3 finite loss is gone on plain but present on farms:4.
- The per-switch runs were not repeated under set C, so no single switch can be judged.

**What still blocks** (batch 3 list, re-ranked by this batch):
1. The whole-lot TAKE legality check (wheat stays in field bins; owner/lead ruling pending, R139 side and question 2).
2. Bread is never planned through flour: 0 flour in every run, although flour bread is the best chain in the bound.
3. Ration (1030) now destroys value: a ration's nutrition is unchanged while bread doubled. This is not in set C. It is a provisional value for the owner if rations matter.
4. Mine operating food, ore knowledge, iron tools, level recipes, never-used buildings, no tool wear: unchanged from batch 3.

## S6. Recommended next

1. **The TAKE ruling (open question 2) is now the gating item.** With set C the physics pays 6x infinite forage, but wheat does not leave the field. If it is allowed, re-run FieldBinTake / PartialTake per switch under set C and measure bread on `farms:4`.
2. **Repeat the per-switch paired runs under set C** (5 seeds x 15 days, both regimes). Batch 3's retirements and P' were chosen under the old physics. P' no longer beats B in infinite forage, and it loses on farms:4 finite.
3. **A flour route.** Find why no one mills (Stone workshop never used; 1110 never a candidate), with the batch 2 `ProbeWare` diagnostics, before more physics.

---

# D28 WP4 batch 3 (per-switch runs, execution blockers, land, slices 7-9): results and handover

Branch `d28-phase3`, 4 Dec 2026. Raw JSON and scripts are scratch (not committed). The runner default of 6 portions stays in force everywhere. Runs: `god-train heuristic --scenario developed3,stock:2 [--scenario ...,farms:4] --time-budget 1 --phase3-obs 1 --workers 4`, at most 4 sim processes at a time. Finite forage (f) adds `--forage-stock 10 --forage-regen 6 --lean-days 3 --lean-regen 250`; infinite forage is (i).

## 0. Summary

- **Per-switch runs** (each D28 switch alone on top of the default 0xf, 5 seeds x 15 days, both regimes): six switches cost births or survival alone and are retired (left in code, default off): CropDemand, GrowFrame, WaterCarry, StoreVisible, PartialTake, DepositFood. The rest form **P' = `--p3 0x3bfccf`** (`HeuristicPolicy.P3Kept`).
- **Why P spent more food-work time for less nutrition:** GrowFrame. Alone it raises chain-work ticks by 78% (i) / 72% (f) and halves made nutrition per chain tick (0.61 -> 0.31). WaterCarry adds 8-10% chain ticks at lower yield. ChainOdds (a chain valued by the person's own finished/started ratio) cuts chain ticks 35% (i) and raises nutrition per food-work tick from 1.85 to 1.97.
- **Generic execution blocker found:** the legality mask probes TAKE for the whole lot; merged lots in a bin soon weigh more than one carry, so a TAKE that the motor would accept as a partial take is masked. This is why harvests stayed in field bins. `PartialTake` fixes it brain-side (the motor still decides), but alone it cost births in (i) on 4 of 5 seeds and is retired by the rule.
- **Land (R140):** `farms:N`, sized from the bound; `farms:4` gives about 0.19 plots per person.
- **Slices 7-9** landed behind their own switches with on/off fixtures: ToolLife (19), LevelPlans (20), DepositTold (21), DepositFood (22).
- **Smelting:** autonomous smelts and iron tools on 3 of the 5 iron-mine seeds with every switch on (B: 1 of 5), from endowed ore. Ore was first collected personally only with DepositFood (the mine's store needs operating food). Remaining blocker: see section 5.
- **Bread:** none baked autonomously in any 15-day per-switch run; 30-day figures in section 6.
- **Defaults and pins:** nothing becomes default-on and no pin moves (section 7).

## 1. Per-switch paired runs (item 1)

`--seeds 900001-900005 --days 15`, each switch alone: `--p3 0xf|1<<bit`; B = `--p3 0xf`. "births<B seeds" counts seeds where the switch had fewer births than B on the same seed. Bits 15-22 ran with a later build (their own code; B's hash is unchanged because every new switch is off in B).

**Rule applied:** a switch is retired when, in either regime, its mean births or alive is more than 2% below B and lower on 3 or more of the 5 seeds.

**Infinite forage (i)**, 5 seeds x 15 days, B = 0xf:

| arm | alive | births | births<B seeds | alive<B seeds | food-work ticks | nutrition/food-work tick | made nut/chain tick | made share | chain ticks | bread |
|---|---|---|---|---|---|---|---|---|---|---|
| B | 346.4 | 128.0 | 0/5 | 0/5 | 1167067 | 1.848 | 0.607 | 0.048 | 226833 | 0.0 |
| CropDemand (4) | 343.2 | 123.0 | 5/5 | 4/5 | 1172076 | 1.834 | 0.608 | 0.047 | 232010 | 0.0 |
| GrowFrame (5) | 342.0 | 123.8 | 3/5 | 3/5 | 1310696 | 1.632 | 0.312 | 0.043 | 404588 | 0.0 |
| CropChains (6) | 345.0 | 126.6 | 1/5 | 1/5 | 1167113 | 1.846 | 0.598 | 0.046 | 226117 | 0.0 |
| FoodAhead (7) | 348.0 | 128.6 | 2/5 | 2/5 | 1185027 | 1.834 | 0.535 | 0.044 | 229377 | 0.0 |
| WaterCarry (8) | 342.8 | 122.4 | 4/5 | 3/5 | 1188013 | 1.808 | 0.479 | 0.039 | 244647 | 0.0 |
| StoreVisible (9) | 343.4 | 121.8 | 3/5 | 2/5 | 1169758 | 1.846 | 0.575 | 0.048 | 229034 | 0.0 |
| ToolSelect (10) | 346.2 | 127.8 | 1/5 | 1/5 | 1167368 | 1.846 | 0.596 | 0.048 | 227251 | 0.0 |
| RipeCleared (11) | 347.0 | 127.8 | 2/5 | 1/5 | 1170969 | 1.840 | 0.573 | 0.043 | 225457 | 0.0 |
| PlotOccupied (12) | 348.2 | 128.0 | 0/5 | 0/5 | 1170650 | 1.846 | 0.595 | 0.047 | 226986 | 0.0 |
| TendWorth (13) | 348.8 | 130.2 | 1/5 | 2/5 | 1176115 | 1.851 | 0.622 | 0.046 | 227796 | 0.0 |
| FieldReach (14) | 346.4 | 128.0 | 0/5 | 0/5 | 1167067 | 1.848 | 0.607 | 0.048 | 226833 | 0.0 |
| ChainOdds (15) | 350.0 | 129.0 | 2/5 | 2/5 | 1104486 | 1.973 | 0.695 | 0.035 | 146383 | 0.0 |
| FieldBinTake (16) | 346.4 | 128.0 | 0/5 | 0/5 | 1166986 | 1.847 | 0.596 | 0.048 | 226583 | 0.0 |
| ToldStations (17) | 347.8 | 129.4 | 1/5 | 1/5 | 1169105 | 1.843 | 0.578 | 0.047 | 226904 | 0.0 |
| PartialTake (18) | 345.8 | 125.0 | 4/5 | 3/5 | 1158619 | 1.874 | 0.685 | 0.051 | 217384 | 0.0 |
| ToolLife (19) | 346.4 | 128.0 | 0/5 | 0/5 | 1167067 | 1.848 | 0.607 | 0.048 | 226833 | 0.0 |
| LevelPlans (20) | 346.0 | 124.8 | 2/5 | 1/5 | 1161270 | 1.862 | 0.688 | 0.057 | 227908 | 0.0 |
| DepositTold (21) | 346.4 | 128.0 | 0/5 | 0/5 | 1167314 | 1.845 | 0.583 | 0.048 | 226529 | 0.0 |
| DepositFood (22) | 344.4 | 122.8 | 3/5 | 3/5 | 1163670 | 1.862 | 0.653 | 0.050 | 221352 | 0.0 |

**C3 finite forage (f)**, 5 seeds x 15 days, B = 0xf:

| arm | alive | births | births<B seeds | alive<B seeds | food-work ticks | nutrition/food-work tick | made nut/chain tick | made share | chain ticks | bread |
|---|---|---|---|---|---|---|---|---|---|---|
| B | 242.4 | 72.4 | 0/5 | 0/5 | 1522367 | 0.849 | 0.572 | 0.041 | 135729 | 0.0 |
| CropDemand (4) | 245.0 | 75.0 | 1/5 | 2/5 | 1530368 | 0.840 | 0.564 | 0.040 | 133340 | 0.0 |
| GrowFrame (5) | 228.4 | 74.0 | 2/5 | 4/5 | 1583180 | 0.806 | 0.347 | 0.047 | 234096 | 0.0 |
| CropChains (6) | 242.4 | 72.4 | 0/5 | 0/5 | 1522367 | 0.849 | 0.572 | 0.041 | 135729 | 0.0 |
| FoodAhead (7) | 240.6 | 78.2 | 0/5 | 2/5 | 1557139 | 0.830 | 0.521 | 0.037 | 131853 | 0.0 |
| WaterCarry (8) | 239.2 | 72.6 | 1/5 | 3/5 | 1537678 | 0.834 | 0.540 | 0.046 | 149180 | 0.0 |
| StoreVisible (9) | 247.2 | 75.6 | 0/5 | 1/5 | 1539275 | 0.847 | 0.650 | 0.060 | 151633 | 0.0 |
| ToolSelect (10) | 242.4 | 72.4 | 0/5 | 0/5 | 1522367 | 0.849 | 0.572 | 0.041 | 135729 | 0.0 |
| RipeCleared (11) | 242.4 | 72.4 | 2/5 | 2/5 | 1516741 | 0.854 | 0.592 | 0.043 | 136610 | 0.0 |
| PlotOccupied (12) | 242.4 | 72.4 | 0/5 | 0/5 | 1522367 | 0.849 | 0.572 | 0.041 | 135729 | 0.0 |
| TendWorth (13) | 243.4 | 72.6 | 1/5 | 1/5 | 1521221 | 0.858 | 0.629 | 0.046 | 138370 | 0.0 |
| FieldReach (14) | 242.4 | 72.4 | 0/5 | 0/5 | 1522367 | 0.849 | 0.572 | 0.041 | 135729 | 0.0 |
| ChainOdds (15) | 238.0 | 72.0 | 3/5 | 4/5 | 1510588 | 0.843 | 0.576 | 0.034 | 104155 | 0.0 |
| FieldBinTake (16) | 242.4 | 72.4 | 0/5 | 0/5 | 1522367 | 0.849 | 0.572 | 0.041 | 135729 | 0.0 |
| ToldStations (17) | 242.4 | 72.4 | 0/5 | 0/5 | 1522367 | 0.849 | 0.572 | 0.041 | 135729 | 0.0 |
| PartialTake (18) | 245.4 | 77.4 | 1/5 | 2/5 | 1534517 | 0.848 | 0.581 | 0.046 | 142268 | 0.0 |
| ToolLife (19) | 242.4 | 72.4 | 0/5 | 0/5 | 1522367 | 0.849 | 0.572 | 0.041 | 135729 | 0.0 |
| LevelPlans (20) | 243.6 | 75.4 | 1/5 | 3/5 | 1536683 | 0.836 | 0.618 | 0.045 | 140881 | 0.0 |
| DepositTold (21) | 242.0 | 72.4 | 0/5 | 1/5 | 1521857 | 0.849 | 0.575 | 0.042 | 135643 | 0.0 |
| DepositFood (22) | 240.4 | 72.8 | 2/5 | 3/5 | 1540070 | 0.845 | 0.621 | 0.042 | 139395 | 0.0 |

| switch (bit) | decision | why |
|---|---|---|
| CropDemand (4) | **retired** | (i) births -5.0, lower on 5/5 seeds |
| GrowFrame (5) | **retired** | (i) births -4.2 (3/5); (f) alive -14 (4/5); chain ticks +72-78% at half the made nutrition per chain tick |
| CropChains (6) | kept | within noise (-1.4 births, 1/5) |
| FoodAhead (7) | kept | (f) births +5.8; alive -1.8 under the bar |
| WaterCarry (8) | **retired** | (i) births -5.6 (4/5) |
| StoreVisible (9) | **retired** | (i) births -6.2 (3/5) |
| ToolSelect (10), RipeCleared (11), PlotOccupied (12), TendWorth (13) | kept | within noise or better |
| FieldReach (14), FieldBinTake (16), ToolLife (19) | kept | no effect alone (FieldBinTake needs PartialTake to take a merged lot; FieldReach needs a grown crop) |
| ChainOdds (15) | kept | (i) alive +3.6, nutrition per food-work tick 1.85 -> 1.97, chain ticks -35%; (f) alive -4.4 (4/5), under the 2% bar (4.8) |
| ToldStations (17), DepositTold (21) | kept | within noise |
| PartialTake (18) | **retired** | (i) births -3.0 (4/5); (f) births +5.0. Mixed, but the rule is per regime |
| LevelPlans (20) | kept | (i) births -3.2 but on 2/5 seeds only; (f) births +3.0 |
| DepositFood (22) | **retired** | (i) births -5.2 (3/5) |

**Why P spent more food-work time for less nutrition** (the coordinator's question): GrowFrame. Alone it starts crop chains it does not finish. Chain-work ticks rise from 227k to 405k (i) and from 136k to 234k (f), made nutrition per chain tick halves, and nutrition per food-work tick falls 1.85 -> 1.63 (i). WaterCarry does the same on a smaller scale (+8% chain ticks, made nutrition per chain tick 0.61 -> 0.48). ChainOdds is the coordinator's proposed remedy: a chain is valued by the person's own finished/started ratio, so a chain it never finishes stops being started (fixture `D28_ChainOdds_AChainItNeverFinishes_IsNotStarted`). It cuts chain ticks 35% and raises nutrition per food-work tick 7% in (i). Expected nutrition per tick including travel is not modelled beyond that ratio.

## 2. Generic execution blockers (item 2)

| blocker | finding | remedy (switch, fixture) | outcome |
|---|---|---|---|
| Plot contention (Plant:Full 461) | land, not planning: 2 farms of 4 plots for about 225 founders | R140 `farms:N` (section 3) | see section 6 |
| Field bins left full (Harvest:Full 80) | the harvest is not taken out: the legality mask probes TAKE with the whole lot; merged wheat lots weigh more than a carry (12; wheat 2), so TAKE is masked although a partial take is legal | FieldBinTake (16): a full field bin is emptied before harvesting again (`D28_FieldBinTake_FullBinEmptiedThenHarvested`); PartialTake (18): a building take of a count is not refused by the whole-lot probe; the motor decides (`D28_PartialTake_PartOfAHeavyLotTaken`) | PartialTake retired by the rule, so FieldBinTake has no effect in P'. **The mask probe is the blocker to fix first next run** (in the motor's legality mask, probing a carry-sized take, which needs a lead ruling: it is not a physics change but it is a gate) |
| Wheat out of reach of non-harvesters | wheat lies in field bins nobody else sees as stock | FieldBinTake + PartialTake move it into hands and stores; no percept change | not in P' (see above) |
| Where bakeries and fields are | told places held only needs and forage | ToldStations (17): a told place of any building kind counts as a reachable station; the planner walks to see it (`D28_ToldStations_GoesToSeeAToldHearth`: on 22 walks, seen at t282; off never) | kept; within noise alone |

## 3. Land (item 3, R140)

`farms:N` (`ScenarioSpec.Farms`, `ScenarioBuilder.PlaceMoreFarms`): N more farms per developed faction after every other building; absent = unchanged (fixture `D28_Scenario_FarmsN_AddsFarms_LeavesTheRestUnchanged`), so no pin moves. Sized from the bound: 0.14-0.21 plots per person at 6 portions against about 0.035 today. `farms:4` gives 32 farms instead of 7 on seeds 900001-900003 (43 plots per seed, about 0.19 per person). Every result using it is labelled `farms:4`.

## 4. Slices 7-9 (item 4)

| slice | switch (bit) | what | fixture (on / off) |
|---|---|---|---|
| 7 | ToolLife (19) | a tool is worth the labour it saves over its expected life: per use the row's ticks (a recipe row: the station's least recipe labour) x the saving over the best tool carried, x min(own counted uses, catalogue uses), / LabourPerValue | `D28_ToolLife_ToolValuedByWorkSavedOverItsLife`: never lower than the fixed R132 value; higher at 60 uses for wood tongs (200 -> 240), bread paddle (250 -> 370), fire tongs (400 -> 720), pick and scythe (500 -> 600) |
| 8 | LevelPlans (20) | MinLevel recipes indexed apart from Producers; plannable at a remembered station not believed below the level; level learned from the station's answer (worked: at least; NoInteraction: below); an upgrade is also worth the best net value it unlocks | `D28_LevelPlans_StrongBeerBrewedAtALevelTwoBrewery`: on 1 strong beer at a level-2 brewery, level learned; off none |
| 9 | DepositTold (21) | ore whose deposit is not remembered beside its mine is sought at a told mine | `D28_DepositTold_GoesToSeeAToldMineForOre`: on 21 walks, mine seen at t234; off found by looking around at t967 |
| 9 | DepositFood (22) | a deposit needing operating food (catalogue FoodPerUnits) that refused collection NotEnough is fed a carried food lot in its building's store, then collected; no feeding while food is seen there | `D28_DepositFood_IronMineFedThenOreCollected`: on fed once, ore collected at t219; off no ore |

**ToolLife finding:** the scythe, shovel, paddle and grinding stone were never carried, but not because of their value. At 5 own uses their fixed value is already 200-250. They are never intended because (a) the scythe, shovel and iron paddle need iron bars (smelting), and (b) the rows the paddle and grinding stone shorten (baking, milling) are done by too few people for any one to count 3 uses. ToolLife changes nothing alone in the runs (identical to B).

**Level recipes found:** of the 11 MinLevel recipes, the level-2 snack and level-3 meal use up more nutrition than they give (snack value 424 against input cost 490-515), so they are rightly not made; the axes have no value without combat demand; only strong beer pays (value 174, cost 20).

## 5. Smelting (item 4, acceptance)

Seeds 900002, 900005, 900011, 900016, 900020, 30 days, developed3,stock:2. Iron bars made / iron tools made (felling axe, hammer) / iron ore collected by a person:

| arm | 900002 | 900005 | 900011 | 900016 | 900020 |
|---|---|---|---|---|---|
| B (`0xf`) | 2 / 2 / 0 | 0 / 0 / 0 | 0 | 0 | 0 |
| every switch to bit 20 (`0x1fffff`) | 2 / 2 / 0 | 5 / 2 / 0 | 0 | 0 | 2 / 2 / 0 |
| + DepositTold (`0x3fffff`) | 2 / 2 / 0 | 5 / 3 / 0 | 0 | 0 | 2 / 2 / 0 |
| + DepositFood (`0x7fffff`, before the no-overfeeding fix) | 2 / 2 / **2** | 3 / 3 / 0 | 0 | 0 | 0 |

**Acceptance:** met on 3 of 5 seeds (an autonomous smelt and at least one iron tool, 30 days). The ore smelted is the `stock:2` endowment; personally collected ore appears only with DepositFood.

**Exact remaining blockers:**
1. Ore collection needs operating food in the mine's store (P2-1, `CollectRawHandler`: `FoodPerUnits` 3 for iron). Without DepositFood nobody puts food there, and collection is refused NotEnough. DepositFood fixes it, but it is retired by the births rule.
2. Before the no-overfeeding fix, feeding filled mine stores with food, and collection was then refused Full (`Use:Full:CollectRaw` 222-1500 a seed). The fix (no feeding while food is seen in the store) passes its fixture but was not re-measured on these seeds.
3. On 900011 and 900016, nobody intends an iron tool from the endowment in a way that completes. 52-91 adults remember an ore deposit, 24-79 beside a mine, but the people whose felling-axe or hammer chains need ore are not those people; "Make: frame Obtain IronOre failed" is the recorded finding. DepositTold sends them to a told mine (1218 and 84 walks), but collection then hits blocker 1.

## 6. Final measurement F / B / P' (item 5)

Arms: F `--food-mode forage`; B `--p3 0xf` (defaults); **P' `--p3 0x3bfccf`** (CropRoute, SeedFetch, NestedMakes, BetterTools, CropChains, FoodAhead, ToolSelect, RipeCleared, PlotOccupied, TendWorth, FieldReach, ChainOdds, FieldBinTake, ToldStations, ToolLife, LevelPlans, DepositTold). 10 seeds x 30 days, identical seeds, built at 787a902 (before the unity/poc merge; the merge brought no brain change that moves these arms, section 8). "P'>B seeds" counts seeds where P' is strictly greater. Time-budget rows are shares of all person-ticks. Nutrition is catalogue nutrition x 6 portions for made food.

#### developed3,stock:2, infinite forage (i), seeds 900001-900010, 30 days
| metric | F | B | P' | P'>B seeds |
|---|---|---|---|---|
| alive end | 526.6 | 507.9 | 523.5 | 8/10 |
| births | 312.8 | 297.1 | 309.9 | 7/10 |
| deaths | 11.2 | 14.2 | 11.4 | 2/10 |
| food-work share of awake | 0.243 | 0.283 | 0.265 | 0/10 |
| nutrition / food-work tick | 2.241 | 1.942 | 2.061 | 9/10 |
| forage nutrition / forage tick | 2.241 | 2.193 | 2.196 | 5/10 |
| made nutrition / chain tick | 0.000 | 0.554 | 0.602 | 4/10 |
| made share of eaten | 0.000 | 0.036 | 0.022 | 1/10 |
| tb food & water | 0.137 | 0.132 | 0.134 | 8/10 |
| tb extraction | 0.007 | 0.009 | 0.008 | 0/10 |
| tb manufacturing | 0.001 | 0.002 | 0.002 | 0/10 |
| tb construction | 0.003 | 0.003 | 0.003 | 2/10 |
| tb travel | 0.172 | 0.191 | 0.183 | 2/10 |
| tb waiting/discretionary | 0.173 | 0.169 | 0.171 | 6/10 |
| water drawn units | 0.0 | 0.0 | 0.0 | 0/10 |
| tools made | 8.2 | 5.2 | 6.5 | 4/10 |
| tool uses | 99.4 | 111.2 | 118.6 | 5/10 |
| tools worn out | 0.0 | 0.0 | 0.0 | 0/10 |
| upgrades | 2.8 | 2.0 | 2.4 | 5/10 |
| level makes | 0.0 | 0.0 | 0.0 | 0/10 |
| iron bars (smelts) | 0.0 | 0.4 | 0.5 | 2/10 |
| iron ore collected | 0.0 | 0.2 | 0.0 | 0/10 |
| wheat harvested units | 0.0 | 27.1 | 42.5 | 6/10 |
| bread made | 0.0 | 0.0 | 0.0 | 0/10 |
| flour made | 0.0 | 0.0 | 0.0 | 0/10 |
| logs collected | 386.5 | 417.1 | 400.2 | 4/10 |
| stone collected | 200.4 | 201.0 | 205.7 | 6/10 |

#### developed3,stock:2, C3 finite forage (f)
| metric | F | B | P' | P'>B seeds |
|---|---|---|---|---|
| alive end | 97.7 | 99.0 | 91.5 | 0/10 |
| births | 96.9 | 93.9 | 90.5 | 5/10 |
| deaths | 224.2 | 219.9 | 224.0 | 7/10 |
| food-work share of awake | 0.395 | 0.431 | 0.423 | 1/10 |
| nutrition / food-work tick | 0.964 | 0.921 | 0.920 | 4/10 |
| forage nutrition / forage tick | 0.963 | 0.941 | 0.939 | 3/10 |
| made nutrition / chain tick | 0.000 | 0.658 | 0.551 | 2/10 |
| made share of eaten | 0.000 | 0.035 | 0.023 | 1/10 |
| tb food & water | 0.150 | 0.148 | 0.149 | 6/10 |
| tb extraction | 0.006 | 0.007 | 0.006 | 4/10 |
| tb manufacturing | 0.001 | 0.002 | 0.002 | 0/10 |
| tb construction | 0.004 | 0.004 | 0.004 | 6/10 |
| tb travel | 0.241 | 0.255 | 0.251 | 4/10 |
| tb waiting/discretionary | 0.145 | 0.143 | 0.143 | 5/10 |
| water drawn units | 0.0 | 2.1 | 0.9 | 1/10 |
| tools made | 2.4 | 1.3 | 1.0 | 3/10 |
| tool uses | 38.8 | 48.5 | 48.4 | 5/10 |
| tools worn out | 0.0 | 0.0 | 0.0 | 0/10 |
| upgrades | 1.3 | 0.8 | 1.0 | 2/10 |
| level makes | 0.0 | 0.0 | 0.0 | 0/10 |
| iron bars (smelts) | 0.0 | 0.2 | 0.1 | 0/10 |
| iron ore collected | 0.0 | 0.0 | 0.0 | 0/10 |
| wheat harvested units | 0.0 | 15.3 | 19.1 | 3/10 |
| bread made | 0.0 | 0.0 | 0.0 | 0/10 |
| flour made | 0.0 | 0.0 | 0.0 | 0/10 |
| logs collected | 139.0 | 164.1 | 162.2 | 3/10 |
| stone collected | 98.0 | 96.0 | 92.0 | 4/10 |

#### `farms:4` (developed3,stock:2,farms:4), infinite forage (i)
| metric | F | B | P' | P'>B seeds |
|---|---|---|---|---|
| alive end | 522.8 | 510.7 | 513.9 | 5/10 |
| births | 310.0 | 297.2 | 302.4 | 7/10 |
| deaths | 12.2 | 11.5 | 13.5 | 7/10 |
| food-work share of awake | 0.242 | 0.293 | 0.274 | 0/10 |
| nutrition / food-work tick | 2.241 | 1.881 | 1.985 | 10/10 |
| forage nutrition / forage tick | 2.240 | 2.199 | 2.204 | 5/10 |
| made nutrition / chain tick | 0.000 | 0.440 | 0.428 | 3/10 |
| made share of eaten | 0.000 | 0.035 | 0.020 | 0/10 |
| tb food & water | 0.137 | 0.132 | 0.134 | 8/10 |
| tb extraction | 0.007 | 0.010 | 0.008 | 2/10 |
| tb manufacturing | 0.001 | 0.002 | 0.002 | 0/10 |
| tb construction | 0.003 | 0.003 | 0.003 | 6/10 |
| tb travel | 0.174 | 0.198 | 0.189 | 1/10 |
| tb waiting/discretionary | 0.172 | 0.165 | 0.171 | 6/10 |
| water drawn units | 0.0 | 1.2 | 0.6 | 1/10 |
| tools made | 7.4 | 5.6 | 6.0 | 4/10 |
| tool uses | 95.9 | 112.4 | 115.2 | 7/10 |
| tools worn out | 0.0 | 0.0 | 0.0 | 0/10 |
| upgrades | 2.3 | 2.1 | 2.8 | 6/10 |
| level makes | 0.0 | 0.0 | 0.0 | 0/10 |
| iron bars (smelts) | 0.0 | 0.9 | 0.5 | 2/10 |
| iron ore collected | 0.0 | 0.5 | 0.0 | 0/10 |
| wheat harvested units | 0.0 | 142.5 | 149.8 | 5/10 |
| bread made | 0.0 | 1.2 | 0.0 | 0/10 |
| flour made | 0.0 | 0.0 | 0.0 | 0/10 |
| logs collected | 396.2 | 430.8 | 401.3 | 2/10 |
| stone collected | 206.7 | 206.8 | 215.5 | 5/10 |

#### `farms:4`, C3 finite forage (f)
| metric | F | B | P' | P'>B seeds |
|---|---|---|---|---|
| alive end | 92.3 | 98.0 | 92.9 | 5/10 |
| births | 99.1 | 94.2 | 92.1 | 6/10 |
| deaths | 231.8 | 221.2 | 224.2 | 7/10 |
| food-work share of awake | 0.398 | 0.437 | 0.429 | 4/10 |
| nutrition / food-work tick | 0.951 | 0.908 | 0.913 | 7/10 |
| forage nutrition / forage tick | 0.951 | 0.935 | 0.942 | 6/10 |
| made nutrition / chain tick | 0.000 | 0.590 | 0.482 | 4/10 |
| made share of eaten | 0.000 | 0.039 | 0.023 | 3/10 |
| tb food & water | 0.150 | 0.148 | 0.149 | 8/10 |
| tb extraction | 0.006 | 0.007 | 0.007 | 3/10 |
| tb manufacturing | 0.001 | 0.002 | 0.002 | 2/10 |
| tb construction | 0.004 | 0.004 | 0.004 | 4/10 |
| tb travel | 0.241 | 0.256 | 0.254 | 3/10 |
| tb waiting/discretionary | 0.145 | 0.143 | 0.143 | 6/10 |
| water drawn units | 0.0 | 0.0 | 0.0 | 0/10 |
| tools made | 2.0 | 1.5 | 2.2 | 5/10 |
| tool uses | 43.9 | 44.2 | 43.9 | 5/10 |
| tools worn out | 0.0 | 0.0 | 0.0 | 0/10 |
| upgrades | 1.0 | 0.9 | 0.9 | 2/10 |
| level makes | 0.0 | 0.0 | 0.0 | 0/10 |
| iron bars (smelts) | 0.0 | 0.0 | 0.0 | 0/10 |
| iron ore collected | 0.0 | 0.0 | 0.0 | 0/10 |
| wheat harvested units | 0.0 | 73.0 | 52.2 | 2/10 |
| bread made | 0.0 | 0.0 | 0.0 | 0/10 |
| flour made | 0.0 | 0.0 | 0.0 | 0/10 |
| logs collected | 139.1 | 160.9 | 150.9 | 5/10 |
| stone collected | 90.4 | 94.0 | 88.2 | 6/10 |


**Against the bound** (R139, 6 portions): a perfectly executed bread chain gives 5.8 nutrition per labour tick (marginal), 4.5 amortised; 1 portion gives 1.27.
- Measured made nutrition per chain tick: P' 0.60 (i) / 0.55 (f), about 10% of the bound. B: 0.55 / 0.66.
- The made food is still meat, cooked fish and rations. **No bread was baked in any P' run.** B with `farms:4` baked bread on some seeds in (i) (1.2 a seed); that is the only autonomous bread of the batch.
- Trajectory of made nutrition per chain tick (P arm): batch 2 0.19 (i) / 0.32 (f), now 0.60 / 0.55. Most of that rise comes from ChainOdds dropping chains that never finish, not from finishing more of them: the made share of eating fell from 0.036 to 0.022.
- Nutrition per food-work tick: P' beats B on 9-10 of 10 seeds in infinite forage (2.06 against 1.94; `farms:4` 1.99 against 1.88). It is still below foraging alone (F 2.24). In finite forage P' equals B (0.92).

**Survival and births:**
- Infinite forage: P' has more people alive (523.5 against 507.9, higher on 8 of 10 seeds) and more births (+12.8).
- **Finite forage: P' loses survival on every seed.** Alive is 91.5 against 99.0; per seed it is equal or lower on 10 of 10. Births are -3.4. With `farms:4`: 92.9 against 98.0.
- The bundle therefore fails the default bar, although no switch failed it alone. ChainOdds is the first suspect: alone in (f) it cost 4.4 alive, under the bar.

**1 portion:** not run (not cheap). The bound gives 1.27 per tick at 1 portion, below infinite forage.

**Water:** water drawn into vessels is 0-1.2 units a seed (WaterCarry is retired), so drinking stays at water points.

**Tools:**
- Made: 5-6.5 a seed (stone hammers, stone picks, axes; iron felling axes and hammers on smelting seeds).
- Tool uses: 111-119 a seed.
- No tool wore out in 30 days, so output per tool life cannot be measured yet.

**Upgrades:** 2-3 a seed. No MinLevel recipe ran (`level_makes` 0): no remembered station was at level 2, and strong beer, the only level recipe that pays, needs a level-2 brewery that nobody upgrades to.

**Smelts:** iron bars 0.4-0.9 a seed in B and P' alike, on 2 of 10 seeds, all from endowed ore.

**Resources:** logs collected 400-430 and stone 200-215 a seed, alike in all arms.

**60-day pair:** B against P', plain developed3,stock:2, infinite forage, seeds 900001-900010, 60 days.
- **P' leads on 9 of 10 seeds**: alive 793.7 against 758.0, births 650.5 against 618.5, nutrition per food-work tick 2.04 against 1.94.
- Wheat harvested: 78 against 43. Iron bars: 1.1 against 0.4. Tools made: 13.3 against 9.3.
- No bread was baked, no tool wore out, and no MinLevel recipe ran. Made share of eating: 0.013 against 0.021.
- The finite-forage 60-day pair was not run (the 30-day finite result already fails the default bar).

### Coverage (goods made and building types used autonomously, summed over the 10 seeds)

| scenario, regime | goods made B / P' | only in P' | only in B | building types used B / P' | only P' | only B |
|---|---|---|---|---|---|---|
| plain i | 29 / 27 | - | ClimbingFrame, FellingAxe | 36 / 36 | BLD-023 | BLD-011 (bakery) |
| plain f | 28 / 27 | Stool, StrategyBoard | Blackwood, FellingAxe, Hammer | 36 / 35 | BLD-031 | BLD-013, BLD-023 |
| farms:4 i | 30 / 27 | StonePick | Blackwood, Bread, Sheep, Wool | 38 / 37 | BLD-031 | BLD-011, BLD-058 |
| farms:4 f | 23 / 25 | Bedding, StonePick | - | 34 / 31 | - | BLD-011, BLD-023, BLD-043 |

"Used" means an accepted interaction targeting a building of that type (observer `bld_use`, new in this batch).

**Never used in any final run** (7 of 46): BLD-010 Well, BLD-014 Charcoal Kiln, BLD-016 Lime Kiln, BLD-018 Micro Brewery, BLD-035 Helm Smithy, BLD-057 Stone workshop, BLD-063 Road.

ROW_STATUS was regenerated from the B run (`god-train row-status --run B_plain_i.json`, the default arm): 39 objects and 15 buildings autonomous on some seed. The previous file, from the D27 C5 run, had 29 and 13. P' gives 37 and 13.

## 7. Defaults and pins (item 6)

**Nothing becomes default-on and no pin moves.**
- The bundle P' loses survival in finite forage on 10 of 10 seeds (section 6).
- Of the single switches, only PlotOccupied, FieldReach, FieldBinTake and ToolLife show no loss on any seed. Of these, only PlotOccupied changes anything alone: +1.8 alive in (i), nothing in (f). That is within noise and does not justify re-pinning the D18/D27 pins.
- All D28 switches beyond 0xf stay off. The six retired switches are documented in `HeuristicPolicy.P3Kept`.

## 8. Commits, verification, merge

Commits on `d28-phase3` (no push):
- 82df067 farms:N (R140)
- ecf1884 ChainOdds / FieldBinTake / ToldStations / PartialTake / ToolLife
- c51692f ToolLife fixture
- 162f4e5 R140 ruling
- 1cbc9e7 LevelPlans and coverage counters
- 6b1d2fd DepositTold / DepositFood
- 6e79143 no overfeeding
- 787a902 P3Kept
- 065279b merge of unity/poc 2963c6b (the D28 performance work; clean merge)
- the doc and ROW_STATUS commit

Verification after the merge: Release build of the solution (0 errors); `AgentScripts/check-game-compile.ps1` 0 errors; `dotnet test God.Runner.Tests` filtered to D18Tests, D27*, D28*, HeuristicBrainTests, Catalogue* (incl. CatalogueMechanics), DeterminismTests (incl. StaticAudit): **462/463**, the one failure the known `H1_H2_H3_TwelvePersons_ThreeDays_Survive_Build_Collect_Deposit`. Run hashes of B and P' (seed 900001, 2 days) are identical before and after the merge. The D28 set alone (49 tests, memo cross-check with every switch on, `--p3 0x7fffff`) passed before the merge. The full suite was not run (rule).

## 9. Blocker list (handover)

1. **The legality mask probes TAKE with the whole lot.** Merged lots in a bin weigh more than a carry, so a legal partial take is masked. Harvests stay in field bins, and nobody but the harvester gets wheat. Brain-side PartialTake retired by the births rule. The fix belongs in the mask: probe a carry-sized take. It needs a lead ruling; it is not physics.
2. **Bread chain never completes in P'.** Wheat is harvested (42-150 units a seed), but the wheat -> bakery hand-off fails on blocker 1. The baker also needs water in a vessel (WaterCarry retired) and charcoal. B with `farms:4` baked a little.
3. **Survival cost of the P' bundle in finite forage** (10/10 seeds). To bisect: ChainOdds first, then FoodAhead, then LevelPlans.
4. **Ore collection needs operating food in the mine's store** (P2-1). DepositFood does it but is retired by the births rule (i: -5.2 births, 3/5). The no-overfeeding fix came after its paired run and was not re-measured.
5. **Iron tools are intended by people who do not remember the deposit.** DepositTold sends them to a told mine, but blocker 4 follows.
6. **Scythe, shovel and iron paddle need iron bars**, and the paddle and grinding stone shorten rows too few people do. ToolLife cannot help until smelting and baking happen.
7. **Level recipes:** only strong beer pays. Snack and meal lose nutrition at 6 portions (an owner physics question if they should pay). Nobody upgrades a brewery for strong beer alone.
8. **Never-used building types:** Well, Charcoal Kiln, Lime Kiln, Micro Brewery, Helm Smithy, Stone workshop, Road.
9. **Tools never wear out within 30 days**, so output per tool life is unmeasured. A 60-day or longer run is needed.

## 10. Recommended first three steps for the next run

1. **Take legality:** ask the lead for a ruling to probe TAKE with a carry-sized count in the legality mask (generic, no physics change). Re-run FieldBinTake with it, then re-measure bread on `farms:4`.
2. **Bisect the P' finite-forage survival loss** (ChainOdds first) with 10 seeds x 30 days in (f). Keep only the switches that hold survival there, then re-test the default bar.
3. **Re-measure DepositFood with the no-overfeeding fix** on the 5 iron-mine seeds and 10 general seeds. If births hold, iron tools from personally mined ore become reachable and ToolLife can be judged on scythe and shovel.

# D28 WP4 batch 2 (slices 4-6, the R132/R133 fixes, and the A3 upper bound): results

Branch `d28-phase3` at a9c0824 (unity/poc 7f7887c merged in first), 4 Dec 2026. Raw JSON and scripts are scratch (not committed). Measurement runs: `god-train heuristic --seeds 900001-900010 --days 30 --scenario developed3,stock:2 --time-budget 1 --phase3-obs 1 --workers 4`, one process at a time. Arms: F `--food-mode forage`, B defaults, P `--p3 0x7fff` (every D28 switch). Finite forage adds the D27 C3 flags `--forage-stock 10 --forage-regen 6 --lean-days 3 --lean-regen 250`.

## 0. Verdict (owner addendum A3)

**Today's physical numbers let a perfectly executed chain beat foraging only through the 6 portions per made-food unit (`FoodPortions 6`, the runner default since R108).**
- With 6 portions, bread executed perfectly gives 5.1-5.8 nutrition per labour tick at median distances with tools (4.1-4.5 fully amortised over 30 days). That is **2.3-2.6x** measured infinite forage (2.24) and **5-6x** measured C3 finite forage (0.96). Owner's bar "substantially more": met against finite forage, marginal (about 2x amortised) against infinite forage.
- With 1 portion (the catalogue as written), **no chain beats infinite forage**: bread 1.1-1.3 (0.5-0.6x), cattle meat 1.4 (0.6x). Against finite forage bread is 1.1-1.3x.
- The autonomous economy is far below the bound: P's chain side delivered 0.19 (infinite) and 0.32 (finite) per chain tick, against 5-6 possible. Heuristic work is kept minimal (section 2-3); the owner may adjust physics first (section 1d, R139).

## 1. Physical upper bound: `god-train chain-bound` (reproducible, from the catalogue)

`god-train chain-bound --forage-measured 2.241 --forage-finite 0.963 [--parts 1] [--seeds 900001-900003] [--horizon 30] [--work 600]` (`DotNet/God.Train/Bound/ChainBound.cs`). Deterministic output (same bytes on rerun). Every number is read from the catalogue and the sim tuning:
- work rows and recipe labour (`InteractionDef.Ticks`, `RecipeDef.LabourTicks`; plant = the crop recipe's labour, as the sim);
- laying each input kind out (WorkInput row), taking the output (`TakeTicks`), eating each portion (the food's Eat row, 20 ticks; the measured forage rate pays it too);
- walking 6 ticks a node (`StepTicks`), carrying a load of `CarryStrength` 12 weight (a full load each way, the walk back empty);
- water drawn into a jug (its Fill row: 20 ticks, 4 units) and carried; charcoal burnt at the hearth from 2 logs collected (60 each) and carried;
- crop yield by the sim's formula (`Crops.Yield`, cross-checked by a test), tends (2 for a full 3 wheat, 1 wheat untended), the field's visits shared by its 4 plots;
- the best catalogue tool for each step (the sim's own matching rule) when tools are on;
- practice (S4: up to 40% fewer ticks for collect, forage, recipe work, lay-out; not plant, tend, harvest, walk, eat) when practised;
- portions by `Workstations.IsMadeFood` (raw meat, wheat and flour carry none).

Amortised: one of each building the chain needs (level 1 labour plus every material made or collected, recursively, at a 10-node haul) and one of each tool and vessel, spread over 30 days of 600 food-work ticks; tool wear by catalogue uses. The sim has no building decay or upkeep, and made food does not spoil (spoilage is forage food only, measured in section 4). Break-even = construction / (daily ticks x (chain rate / forage rate - 1)).

Distances: nearest-neighbour lattice nodes measured on the developed3,stock:2 placement of seeds 900001-900003 (median used below; nearest and worst in the tool output):

| distance | n | min | median | max |
|---|---|---|---|---|
| BakeryHearth | 9 | 2 | 6 | 8 |
| BakeryTavern | 9 | 15 | 27 | 38 |
| BakeryWater | 9 | 4 | 8 | 13 |
| BakeryWood | 9 | 9 | 24 | 43 |
| CattleFarms | 1 | 1 | 1 | 1 |
| FieldBakery | 7 | 5 | 20 | 45 |
| FieldBrewery | 7 | 4 | 21 | 43 |
| FieldMill | 7 | 6 | 18 | 49 |
| ForageHexes | 3 | 30 | 30 | 30 |
| ForageNutritionMean | 3 | 143 | 143 | 144 |
| ForagePlaces | 3 | 217 | 218 | 218 |
| ForageTicksMean | 3 | 41 | 41 | 41 |
| ForageWalk | 45 | 2 | 4 | 10 |
| HomeField | 7 | 2 | 3 | 10 |
| HutHearth | 17 | 2 | 2 | 5 |
| HutWood | 17 | 10 | 38 | 73 |
| MillBakery | 9 | 4 | 21 | 27 |

### 1a. Chains (median distances; full table incl. nearest distances and practice in the tool output)

| case | chain | nutrition | ticks | marginal | amortised | x measured forage 2.24 (marg / amort) | people fed per worker-day (marg, 500 a person-day) | plots per person | break-even days |
|---|---|---|---|---|---|---|---|---|---|
| P6 no tools, median | wheat -> bread (1029) | 4800 | 1138 | 4.22 | 3.43 | 1.88 / 1.53 | 5.1 | 0.21 | 7.9 |
| P6 no tools, median | wheat -> flour -> bread (1110, 11029) | 7200 | 1536 | 4.69 | 3.68 | 2.09 / 1.64 | 5.6 | 0.14 | 7.5 |
| P6 no tools, median | wheat -> beer (1003), hunger only | 1800 | 814 | 2.21 | 1.78 | 0.99 / 0.80 | 2.7 | 0.56 | never |
| P6 no tools, median | wheat -> bread -> ration (1030) | 36000 | 3514 | 10.24 | 7.66 | 4.57 / 3.42 | 12.3 | 0.21 | 2.8 |
| P6 no tools, median | wild cattle -> raw meat (21053) -> meat (1027) | 10800 | 2007 | 5.38 | 5.09 | 2.40 / 2.27 | 6.5 | - | 1.2 |
| P6 no tools, median | bred cattle (1072) -> raw meat -> meat | 10800 | 2227 | 4.85 | 4.29 | 2.16 / 1.91 | 5.8 | - | 3.4 |
| P6 tools, median | wheat -> bread (1029) | 4800 | 937 | 5.12 | 4.13 | 2.29 / 1.84 | 6.1 | 0.21 | 8.5 |
| P6 tools, median | wheat -> flour -> bread (1110, 11029) | 7200 | 1245 | 5.78 | 4.52 | 2.58 / 2.02 | 6.9 | 0.14 | 8.1 |
| P6 tools, median | wheat -> beer (1003), hunger only | 1800 | 758 | 2.37 | 1.91 | 1.06 / 0.85 | 2.8 | 0.56 | 152.6 |
| P6 tools, median | wheat -> bread -> ration (1030) | 36000 | 3097 | 11.62 | 8.63 | 5.19 / 3.85 | 13.9 | 0.21 | 3.6 |
| P6 tools, median | wild cattle -> raw meat (21053) -> meat (1027) | 10800 | 1713 | 6.30 | 5.93 | 2.81 / 2.65 | 7.6 | - | 2.0 |
| P6 tools, median | bred cattle (1072) -> raw meat -> meat | 10800 | 1933 | 5.59 | 4.92 | 2.49 / 2.20 | 6.7 | - | 3.9 |
| P6 tools, nearest, practised | wheat -> bread (1029) | 4800 | 654 | 7.34 | 5.89 | 3.27 / 2.63 | 8.8 | 0.21 | 4.8 |
| P6 tools, nearest, practised | wheat -> flour -> bread (1110, 11029) | 7200 | 862 | 8.35 | 6.50 | 3.73 / 2.90 | 10.0 | 0.14 | 4.7 |
| P6 tools, nearest, practised | wheat -> beer (1003), hunger only | 1800 | 576 | 3.13 | 2.51 | 1.40 / 1.12 | 3.8 | 0.56 | 22.9 |
| P6 tools, nearest, practised | wheat -> bread -> ration (1030) | 36000 | 2421 | 14.87 | 11.02 | 6.64 / 4.92 | 17.8 | 0.21 | 2.7 |
| P6 tools, nearest, practised | wild cattle -> raw meat (21053) -> meat (1027) | 10800 | 1195 | 9.04 | 8.48 | 4.03 / 3.79 | 10.8 | - | 1.2 |
| P6 tools, nearest, practised | bred cattle (1072) -> raw meat -> meat | 10800 | 1415 | 7.63 | 6.71 | 3.41 / 3.00 | 9.2 | - | 2.4 |
| P1 tools, median | wheat -> bread (1029) | 800 | 737 | 1.09 | 0.87 | 0.48 / 0.39 | 1.3 | 1.25 | never |
| P1 tools, median | wheat -> flour -> bread (1110, 11029) | 1200 | 945 | 1.27 | 0.99 | 0.57 / 0.44 | 1.5 | 0.83 | never |
| P1 tools, median | wheat -> beer (1003), hunger only | 300 | 558 | 0.54 | 0.43 | 0.24 / 0.19 | 0.6 | 3.33 | never |
| P1 tools, median | wheat -> bread -> ration (1030) | 1000 | 897 | 1.12 | 0.83 | 0.50 / 0.37 | 1.3 | 1.25 | never |
| P1 tools, median | wild cattle -> raw meat (21053) -> meat (1027) | 1800 | 1313 | 1.37 | 1.29 | 0.61 / 0.57 | 1.6 | - | never |
| P1 tools, median | bred cattle (1072) -> raw meat -> meat | 1800 | 1533 | 1.17 | 1.03 | 0.52 / 0.46 | 1.4 | - | never |

Reading it:
- **Flour bread is the best wheat chain** (the mill's extra labour buys 3 bread instead of 2 from the same 2 wheat).
- **Cattle meat** is comparable (6.3 marginal with tools); wild cattle are few, and developed3 placed a cattle farm on 1 of 3 seeds only.
- **Beer** never pays on hunger alone.
- **Ration from bread** (11.6) is an artefact: portions compound (1 bread portion -> 6 rations).
- **Land**: 0.14-0.21 plots a person at 6 portions; 0.83-1.25 at 1 portion. developed3 has 2 fields (8 plots) for about 225 founders, so at most about 40-57 people could live on bread at 6 portions, 6-10 at 1 portion.
- Growth days (3) do not change the per-tick rate; they set the land and the lag.
- **Cross-check**: `D28BoundTests.D28_Bound_PerfectBreadChain_MatchesTheCalculator` scripts the chain with the real catalogue (2 plots planted, tended twice, harvested; 3 charcoal; 3 bread batches; 36 portions) and measures 1468 busy ticks; the calculator with the same flags (distances 0, logs and water handed over, eating not counted) gives 1468: 9.81 per tick both. Walking and carrying follow the motor's 6 ticks a step and are not part of that fixture.

### 1b. Foraging: theoretical, measured, and where finite forage saturates

| ware | nutrition | ticks | per tick | practised per tick |
|---|---|---|---|---|
| WildVeg | 160 | 54 | 2.96 | 3.81 |
| Roots | 200 | 69 | 2.90 | 3.92 |
| WildEgg | 180 | 64 | 2.81 | 3.75 |
| Rabbit | 350 | 118 | 2.97 | 4.27 |
| Mushroom | 120 | 54 | 2.22 | 2.86 |
| CactusFruit | 100 | 64 | 1.56 | 2.08 |
| Seaweed | 90 | 59 | 1.53 | 2.00 |

Measured (F arm, 30 days, 10 seeds, per food-work tick incl. walking, search and eating): **2.24** with infinite forage (526.6 alive at the end), **0.96** under the C3 flags (97.7 alive). The theoretical row-plus-walk rate (about 2.2 at the island's mean place) matches the infinite measurement.

| quantity | value |
|---|---|
| forage places on the island (mean over seeds) | 218 |
| hexes holding forage | 30 (7.3 places per hex) |
| mean nutrition per unit, mean row ticks | 143, 41 |
| sustained forage nutrition per day, island | 145075 |
| people fed from forage alone at 700/day (working), island | 207 |
| people per forage hex where foraging saturates | 6.91 |
| theoretical per tick below saturation (no search) | 2.21 |
| above saturation: nutrition per person-day falls as 145075 / population; the search walk to stocked places grows | measured below |

So finite forage saturates at about 7 working people per forage hex (about 200 on the island); the C3 arm reached its population ceiling well inside 30 days, and the forage rate fell from about 2.2 to 0.96 per tick (search walks to stocked places, refusals at bare ones).

### 1c. Sensitivity (bread, tools, median distances; each factor alone)

**Sensitivity (portions 1, tools, median distances): bread via flour 1.27 (0.57x forage), direct 1.09 (0.48x)**
| change | via flour | x forage | direct | x forage | gain (via flour) |
|---|---|---|---|---|---|
| nutrition x2 | 2.54 | 1.13 | 2.17 | 0.97 | 2.00x |
| portions x2 | 2.39 | 1.07 | 2.06 | 0.92 | 1.88x |
| tool x2 | 1.68 | 0.75 | 1.38 | 0.62 | 1.32x |
| walk x0.5 | 1.57 | 0.70 | 1.34 | 0.60 | 1.24x |
| carry x2 | 1.52 | 0.68 | 1.29 | 0.58 | 1.20x |
| labour x0.5 | 1.47 | 0.66 | 1.22 | 0.55 | 1.16x |
| tendsneeded = 0 | 1.41 | 0.63 | 1.24 | 0.55 | 1.11x |
| yield x2 | 1.40 | 0.62 | 1.23 | 0.55 | 1.10x |
| croplabour x0.5 | 1.37 | 0.61 | 1.20 | 0.54 | 1.08x |
| bake x0.5 | 1.35 | 0.60 | 1.18 | 0.52 | 1.06x |
| mill x0.5 | 1.33 | 0.60 | 1.09 | 0.48 | 1.05x |
| eat x0.5 | 1.31 | 0.59 | 1.12 | 0.50 | 1.03x |
| water = 0 | 1.31 | 0.58 | 1.13 | 0.50 | 1.03x |
| charcoal x0.5 | 1.31 | 0.58 | 1.13 | 0.50 | 1.03x |
| vessel x2 | 1.29 | 0.58 | 1.11 | 0.49 | 1.02x |

**Sensitivity (portions 6, tools, median distances): bread via flour 5.78 (2.58x forage), direct 5.12 (2.29x)**
| change | via flour | x forage | direct | x forage | gain (via flour) |
|---|---|---|---|---|---|
| nutrition x2 | 11.57 | 5.16 | 10.25 | 4.57 | 2.00x |
| portions x2 | 8.97 | 4.00 | 8.16 | 3.64 | 1.55x |
| tool x2 | 7.09 | 3.16 | 6.16 | 2.75 | 1.23x |
| walk x0.5 | 6.76 | 3.02 | 6.04 | 2.69 | 1.17x |
| eat x0.5 | 6.76 | 3.02 | 5.88 | 2.62 | 1.17x |
| carry x2 | 6.61 | 2.95 | 5.86 | 2.62 | 1.14x |
| labour x0.5 | 6.45 | 2.88 | 5.62 | 2.51 | 1.11x |
| tendsneeded = 0 | 6.25 | 2.79 | 5.68 | 2.54 | 1.08x |
| yield x2 | 6.22 | 2.78 | 5.65 | 2.52 | 1.08x |
| croplabour x0.5 | 6.14 | 2.74 | 5.55 | 2.48 | 1.06x |
| bake x0.5 | 6.06 | 2.70 | 5.45 | 2.43 | 1.05x |
| mill x0.5 | 6.00 | 2.68 | 5.12 | 2.29 | 1.04x |
| water = 0 | 5.92 | 2.64 | 5.29 | 2.36 | 1.02x |
| charcoal x0.5 | 5.91 | 2.64 | 5.28 | 2.35 | 1.02x |
| vessel x2 | 5.85 | 2.61 | 5.20 | 2.32 | 1.01x |

Ranking: nutrition per bread and portions dominate (a factor 2 gives 1.9-2x); then tool bonus, walking and carrying, recipe labour; tended yield, tends needed and crop labour give under 1.1x each, because the field is only about 15% of the chain's ticks (charcoal, hauling and eating are larger). Water per batch and vessel size are about 1-3%.

### 1d. Owner decision table (proposals only; nothing applied)

**Candidate adjustment sets (tools, median distances; x = over measured forage 2.24 infinite / 0.96 finite C3)**
| set | portions | bread via flour marg / amort | x infinite (marg / amort) | x finite (marg / amort) | direct bread marg | wild-cattle meat marg |
|---|---|---|---|---|---|---|
| 0 today | 6 | 5.78 / 4.52 | 2.58 / 2.02 | 6.0 / 4.7 | 5.12 | 6.30 |
| 0 today | 1 | 1.27 / 0.99 | 0.57 / 0.44 | 1.3 / 1.0 | 1.09 | 1.37 |
| A bread nutrition x1.5 (400 -> 600) | 6 | 8.68 / 6.77 | 3.87 / 3.02 | 9.0 / 7.0 | 7.69 | 9.46 |
| A bread nutrition x1.5 (400 -> 600) | 1 | 1.91 / 1.48 | 0.85 / 0.66 | 2.0 / 1.5 | 1.63 | 2.06 |
| B A + tools twice the saving (scythe/shovel/paddle/stone) | 6 | 10.64 / 8.29 | 4.75 / 3.70 | 11.0 / 8.6 | 9.24 | 10.87 |
| B A + tools twice the saving (scythe/shovel/paddle/stone) | 1 | 2.52 / 1.96 | 1.12 / 0.87 | 2.6 / 2.0 | 2.07 | 2.47 |
| C bread x2 (800), wheat 6/plot tended, recipe labour x0.5 | 6 | 14.00 / 10.92 | 6.25 / 4.87 | 14.5 / 11.3 | 12.53 | 13.69 |
| C bread x2 (800), wheat 6/plot tended, recipe labour x0.5 | 1 | 3.29 / 2.56 | 1.47 / 1.14 | 3.4 / 2.7 | 2.83 | 3.06 |
| D C + carry x2 (a cart or basket) + tools twice the saving | 6 | 19.46 / 15.49 | 8.68 / 6.91 | 20.2 / 16.1 | 17.42 | 18.08 |
| D C + carry x2 (a cart or basket) + tools twice the saving | 1 | 5.45 / 4.31 | 2.43 / 1.92 | 5.7 / 4.5 | 4.56 | 4.53 |

| Set | Smallest that gives | Moves D18 / D27 pins? |
|---|---|---|
| 0 today | 2.6x infinite / 6x finite at 6 portions; 0.6x / 1.3x at 1 portion | - |
| A made bread (and meat) nutrition x1.5 | about 3-4x at 6 portions; 2x finite at 1 portion | **likely yes**: the brain values goods by catalogue nutrition, and B makes meat; needs a pin run to confirm |
| B A + crop and bakery tool savings doubled | about 3.7-4.8x at 6 portions; about 1x infinite at 1 portion | likely yes (the factor here scales every tool; restricted to the scythe, shovel, paddle and grinding stone, which no default run carries, it might not; verify) |
| C bread 800, tended wheat 6 a plot, recipe labour halved | about 5-6x at 6 portions; 1.5x infinite / 3.4x finite at 1 portion | yes (recipe labour is used by every run) |
| D C + carry x2 + tools doubled | about 7-9x at 6 portions; **2.4x infinite** at 1 portion | yes |

If the owner keeps 6 portions, today's numbers already give 2-2.6x infinite forage; set A gives about 3-4x. If the owner wants the catalogue (1 portion) to win against infinite forage, set D (about 2x) is the smallest set found; set C wins only against finite forage. Every set keeps the D24 logic: technology (tools, carts, mills) buys time.

## 2. Why Make:Bread was never a candidate, and what fixed it

New diagnostics:
- `HeuristicPolicy.ProbeWare` / `MakeProbe` (counts only; not state, not hashed) records the first gate that drops the ware in `AddMake` and, when infeasible, the part each producer misses.
- Test `D28_Diagnostics_BreadCandidacy` (environment variables `D28P3`, `D28DAYS`, `D28WARE`, `D28TRACE`).

Batch 1 switches on (`0xff`), seed 900001, 3 days, 92,862 bread evaluations: none was a candidate.

| Gate | Evaluations | Share |
|---|---|---|
| bakery (2011) not reachable: none remembered, and its materials are not known deep enough to build one | 73,677 | 79% |
| bakery known, water unknown | 19,185 | 100% of bakery-known |
| ... of which a fresh point is remembered but no vessel is known | ~18,300 | |
| ... ... of which the jug is known at depth 0 but not at depth 1 (pottery reachable, clay and charcoal known) | ~8,550 | |
| bakery known, wheat unknown | 18,889 | 98% of bakery-known |
| ... of which a field is remembered at all | 996 (725 beyond `CropRange` 12) | |
| bakery known, charcoal unknown | 8,652 | 45% |

**Water was the blocker wherever the bakery was known.**
- The jug was planned one level deeper than the water.
- So water at depth 0 needed the jug at depth 1, the pottery's charcoal at depth 2, and logs at depth 3, past the planner's depth limit.
- `WaterCarry` (slice 6) plans the vessel at the water's own depth: a vessel is filled, not used up.

**Wheat was the next blocker, and it is mostly geography.**
- The two fields lie 20-27 nodes from the bakeries.
- `CropKnown` looked only within `CropRange` (12) of where the person stands.
- `FieldReach` lets a remembered field up to 36 nodes away count for chain planning and for the obtain walk.
- Most people who know a bakery have never seen a field. That part is memory and placement, not a planning rule. It was left alone.

With every switch on (`0x7fff`) the probe shows:
- **3 days:** 458 candidate evaluations. Water unknown fell from 19,185 to 10,094.
- **10 days:** 1,399 candidate evaluations. A traced person pushes Make Bread -> Obtain Wheat -> Grow at the farm -> Obtain seed.

In the 30-day P arm, bread was baked autonomously in 3 of 10 seeds:
- seeds 900006 and 900007: 24 portions each; seed 900010: 12 portions;
- by 1029 (wheat directly; no flour was made);
- with the water drawn into a vessel and laid out (`water_units_ProcessInput`).

So the full chain ran end to end with no fixture help: seed -> planted -> tended -> harvested wheat -> bread, with the water drawn and carried. The direct recipe skipped the flour step.

**What still blocks it (not fixed):**
- **Plot contention.** Each farm has 4 plots, there are 2 farms, and about 500 people. Plant was refused Full 461 times and WorkInput Full 232 times across 10 seeds. Each person now learns it once (`PlotOccupied`), but there are many people.
- **Wheat left in the field's output bin.** Harvest was refused Full 80 times, meaning the output bin was full of untaken wheat. Bakeries are 20+ nodes away, and few harvesters value the wheat.
- **Knowledge.** 79% of the people evaluating bread do not remember a bakery.
- **Score.** Make:Bread loses to forage and other goals at these walking costs.

## 3. What landed (switch, `--p3` bit, fixture on / off)

Every switch is off by default.

| Switch (bit) | What it does | Fixture (`D28Batch2Tests`) |
|---|---|---|
| `WaterCarry` (0x100) | a water vessel is planned at the water's own depth (`VesselDepth`) | `D28_WaterCarry_BreadWithAJugMadeForIt`: on, bread is a candidate (216 evaluations), charcoal is made, a jug is made, 3 water units are drawn, 1 bread batch; off, 0 candidates and 0 bread |
| `StoreVisible` (0x200) | `PlanDeposit` adds 6 nodes of cost to a store whose fresh sighting shows 3 other wares (the ware would lie unseen), and subtracts 1 node where the ware already shows; the person's own harvest marks the crop's outputs as lying in the field's output bin (its own act, remembered; no percept change, `StoreShows` stays 3) | `D28_StoreVisible_DepositWhereItStaysInSight`: logs go to the far store on, the near store off |
| `ToolSelect` (0x400) | `BestCarriedTool`, the carried tool row with the least permille for the target and recipe, is used at collection, site labour, recipe work, plant and harvest | `D28_ToolSelect_BestCarriedAxe`: felling axe 1 / axe 0 on, axe 1 off; `D28_ToolSelect_BestTongsAtTheHearth`: fire tongs on, no tool off |
| `RipeCleared` (0x800) | its own harvest taken ends its ripe and tend beliefs there (R132 fix) | `D28_RipeCleared_NoStaleHarvestRetry`: 0 stale harvest refusals on, 1 off |
| `PlotOccupied` (0x1000) | Plant refused Full remembers the field occupied for the crop's growing time, until its own harvest there (R133 fix; learned from the refusal, no percept change) | `D28_PlotOccupied_FullFieldRemembered`: on, still believed full at t3120 (until t3798); off, the belief lapsed at t798 |
| `TendWorth` (0x2000) | it walks back (up to 24 nodes) to tend its own growing crop when a tend is due and the yield one tend adds is worth the walk. A unit is valued at its growing cost or at its share of the current value of a made ware whose known recipe takes it | `D28_TendWorth_WalksBackToTend`: 1 tend from 6 nodes away on, 0 off |
| `FieldReach` (0x4000) | a remembered field up to 36 nodes away counts for `CropKnown`, the Grow push and the obtain walk | covered by the P arm and the probe |
| memo rule | `D28_MemoCrossCheck_Batch2SwitchesOn_EqualsUnchecked` (`--p3 0x7fff`, 2 days, more than 100k checks): checked hash equals unchecked | pass |

## 4. Paired F / B / P, 10 seeds x 30 days, identical seeds

### 4a. Infinite forage

| metric | F mean | B mean | P mean | P>F seeds | P>B seeds |
|---|---|---|---|---|---|
| alive end | 526.6 | 507.9 | 494.2 | 0/10 | 1/10 |
| founders alive | 215.6 | 213.0 | 212.2 | 3/10 | 3/10 |
| births | 312.8 | 297.1 | 284.8 | 0/10 | 2/10 |
| deaths | 11.2 | 14.2 | 15.6 | 7/10 | 7/10 |
| food-work share of awake ticks | 0.243 | 0.283 | 0.329 | 10/10 | 10/10 |
| nutrition per food-work tick | **2.241** | 1.942 | 1.666 | 0/10 | 0/10 |
| forage nutrition per forage tick | 2.241 | 2.193 | 2.217 | 2/10 | 8/10 |
| made nutrition per chain tick | 0 | 0.554 | 0.189 | 10/10 | 0/10 |
| made share of eaten | 0 | 0.036 | 0.026 | 10/10 | 2/10 |
| nutrition spoiled (thousands) | 261.0 | 240.8 | 246.2 | 4/10 | 6/10 |
| time budget: food and water / extraction / manufacturing / travel / waiting | .137 / .007 / .001 / .172 / .173 | .132 / .009 / .002 / .191 / .169 | .133 / .009 / .002 / .203 / .171 | | |
| water drawn (units) | 0 | 0 | 77.6 | 10/10 | 10/10 |
| water laid out in recipes (units) | 0 | 0 | 1.0 | 5/10 | 5/10 |
| tool uses (all) | 99.4 | 111.2 | 149.5 | 7/10 | 9/10 |
| crops planted / wheat harvested (units) | 0 / 0 | 14.2 / 27.1 | 38.4 / 79.6 | 10/10 | 10/10 |
| flour / bread / beer made | 0 / 0 / 0 | 0 / 0 / 0 | 0 / 6.0 / 0 | 3/10 (bread) | 3/10 (bread) |
| ration / meat / cooked fish made | 0 / 0 / 0 | 126.6 / 135.0 / 311.4 | 72.6 / 91.2 / 227.4 | | 1/10, 4/10, 1/10 |

Tool use detail in P (sum over seeds):
- axe on wood: about 1,100;
- infusion pot fills: about 260;
- stone hammer labour: about 120;
- felling axe: 2;
- scythe, shovel, paddle and grinding stone: never carried, so never used.

Spoiled food is forage food only (seaweed, rabbit, wild egg and so on); made food did not spoil.

### 4b. C3 finite forage (`--forage-stock 10 --forage-regen 6 --lean-days 3 --lean-regen 250`)

| metric | F mean | B mean | P mean | P>F seeds | P>B seeds |
|---|---|---|---|---|---|
| alive end | 97.7 | 99.0 | 87.0 | 2/10 | 2/10 |
| founders alive | 61.5 | 63.8 | 57.8 | 3/10 | 2/10 |
| births | 96.9 | 93.9 | 84.9 | 1/10 | 3/10 |
| deaths | 224.2 | 219.9 | 222.9 | 4/10 | 3/10 |
| food-work share of awake | 0.395 | 0.431 | 0.456 | 10/10 | 10/10 |
| nutrition / food-work tick | 0.964 | 0.921 | 0.872 | 0/10 | 0/10 |
| forage nutrition / forage tick | 0.963 | 0.941 | 0.954 | 4/10 | 7/10 |
| made nutrition / chain tick | 0.000 | 0.658 | 0.320 | 10/10 | 0/10 |
| made share of eaten | 0.000 | 0.035 | 0.037 | 10/10 | 5/10 |
| nutrition spoiled (k) | 43.994 | 48.754 | 52.890 | 9/10 | 8/10 |
| tb food & water | 0.150 | 0.148 | 0.148 | 4/10 | 5/10 |
| tb extraction | 0.006 | 0.007 | 0.007 | 9/10 | 6/10 |
| tb manufacturing | 0.001 | 0.002 | 0.002 | 8/10 | 6/10 |
| tb construction | 0.004 | 0.004 | 0.004 | 7/10 | 8/10 |
| tb travel | 0.241 | 0.255 | 0.260 | 10/10 | 9/10 |
| tb waiting/discretionary | 0.145 | 0.143 | 0.144 | 5/10 | 8/10 |
| water drawn units | 0.0 | 2.1 | 13.8 | 8/10 | 7/10 |
| water units used other than drunk/poured | 0.0 | 0.0 | 0.4 | 4/10 | 4/10 |
| tool uses | 38.8 | 48.5 | 57.2 | 7/10 | 6/10 |
| crops planted | 0.0 | 8.1 | 24.0 | 10/10 | 8/10 |
| wheat harvested units | 0.0 | 15.3 | 41.0 | 10/10 | 8/10 |
| flour made | 0.0 | 0.0 | 0.0 | 0/10 | 0/10 |
| bread made | 0.0 | 0.0 | 1.2 | 1/10 | 1/10 |
| beer made | 0.0 | 0.0 | 0.0 | 0/10 | 0/10 |
| ration made | 0.0 | 58.2 | 40.2 | 9/10 | 1/10 |
| meat made | 0.0 | 43.8 | 70.2 | 10/10 | 7/10 |
| cooked fish made | 0.0 | 174.6 | 137.4 | 10/10 | 2/10 |

Hashes differ per arm (P switches change state); wall time 119 / 131 / 139 s per arm on a shared, loaded machine.

## 5. Answer: did the advanced economy feed itself more efficiently?

No, not in these runs.
- **Overall rate.** With infinite forage, the forage-only arm F is the most efficient (2.24 nutrition per food-work tick, against B 1.94 and P 1.67; P>F in 0 of 10 seeds). F also has the most births and the most people alive.
- **Chain rate.** P's chain side yields 0.19 nutrition per chain tick, against the 4-7 the chain could reach executed well. The gap is walking, contested plots, wheat left in field bins, and intentions given up part-way.
- **P makes less made food than B.** P has more crop work but less cooked fish, meat and ration, because crop intentions displace the hearth and hunter chains.

**Finite forage (C3): also no.**
- Foraging collapses to 0.96 per food-work tick and the population to about 90-100.
- B and P still do not do better. Overall nutrition per food-work tick is F 0.96, B 0.92, P 0.87 (P>F in 0 of 10 seeds).
- B has the best made-food rate: 0.66 per chain tick against P 0.32. Both are below foraging even at 0.96, and far below the 5-6 the bound allows.
- Made food is under 4% of what was eaten.
- P made bread in 1 seed only (1.2 portions mean). Its extra crop work (24 plantings, 41 wheat) mostly did not reach a bakery.

**What still blocks it.**
- The bound says the chain can win (6 portions) once it runs.
- What stops it is execution:
  - 2 fields of 4 plots shared by hundreds of people, with contention;
  - bakeries 20+ nodes from the fields, and wheat left in the field bins;
  - people who know of no bakery (79% of bread evaluations);
  - crop and bakery tools never carried.
- At 1 portion, the chain cannot win against infinite forage even executed perfectly (section 1).

## 6. Defaults and pins

- **No switch is turned on by default.** Each fixture passes. But the only paired evidence is the all-switches P arm, and it reduces births and people alive in most seeds: births P>B in 2/10 seeds, alive P>B in 1/10.
- **No per-switch paired runs were made.** So no switch can be shown not to reduce survival or births, and the rule keeps every one off.
- **No pin moved.** With defaults unchanged, the D18 wilderness pins (`453a14c7106517c2`, `188b2c4c66ba0317`, `06e584cac7e20814`) and the D27 scenario pin (14975895960816317890) are unchanged. Re-verified (see the batch report).

## 7. What batch 3 needs

- **Slices 7-9:** `ToolLife`, `LevelPlans`, and smelting on the iron-mine seeds 900002, 900005, 900011, 900016 and 900020.
- **Tools are not carried, so `ToolSelect` has nothing to choose.** The scythe, shovel and paddle are never carried. `ToolLife` (valuing a tool by its expected uses) is what would make crop and bakery tools worth making.
- **Per-switch paired runs.** Run P minus one switch, or B plus one switch, before any default can move.
- **Owner question R139** (food-chain physics; decision table in 1d). Until it is answered, heuristic tuning stays minimal.
- **Owner questions** (physical numbers; nothing changed):
  - Portions apply at every made-food step (ration, snack and meal compound them).
  - Without portions no chain beats foraging.
  - developed3 places 2 fields and no cattle farm for 225 founders.
- **Not done in this batch** (all generic):
  - wheat taken from the field's bin by people other than the harvester;
  - field placement or count (scenario);
  - letting people learn of a bakery's or a field's location from others (`Tell` exists for places).

# D28 WP4 batch 1 (slices 0-3): results

Branch `d28-phase3` (from unity/poc e033f2f), 4 Dec 2026. Design: `D28_PHASE3_DESIGN.md` (section 12a holds the slice-0 diagnostics). Raw JSON is not committed (scratch). All runs: `god-train heuristic --scenario developed3,stock:2 --days 10 --workers 3 --time-budget 1` (225 founders, infinite forage), 3 workers at most.

## What landed

| Slice | Switch (`--p3` bit) | What it does | Fixture (on / off) |
|---|---|---|---|
| 0 | none | `Phase3Observer` (food-work ticks split forage/chain, nutrition produced/eaten/spoiled, water, tool uses, crops, crop refusals); time budget files Plant/Tend/Harvest and goal Crop as extraction; `--p3 hex`, `--food-mode forage\|produce`, `--phase3-obs` | default hash unchanged (D18, D27 scenario pins pass) |
| 1 | `CropDemand` (0x10), `GrowFrame` (0x20) | plant when a known, reachable recipe whose output is food or valued needs the crop's output and it knows of too little; a `Grow` goal-stack frame lays out each crop input (obtained as any input) and plants | `D28_CropDemand_PlantsForAKnownRecipe_WithoutHunger` 1 / 0; `D28_GrowFrame_ObtainsTheSeedAsAnyInput_ThenPlants` 1 / 0 |
| 2 | `CropChains` (0x40) | a crop output is a ware it can come by (remembered field + crop inputs known); obtaining it harvests its own ripe crop, tends a growing one when due, gives the intention up while it grows, or pushes a Grow frame; a crop output costs its growing | `D28_CropChains_WheatToBread` bread 1 / 0 (R132 crop route off; the person is placed at the field once per ripe crop, as the R132 fixture does) |
| 3 | `FoodAhead` (0x80) | a made food that keeps is valued while the kept made food it knows of is below one day of its own eating | `D28_FoodAhead_CooksFishBeforeHunger` cooked 1 / 0 |

The R132/R133 switches got runner flags through the same mask (bits 0-3: CropRoute, SeedFetch, NestedMakes, BetterTools). Arm B is the head default (`0x0F`), arm P is `--p3 0xff`, arm F is `--food-mode forage` (no Make of a made food, no crop intention; everything else unchanged, lead ruling D).

**Defaults: the four new switches stay OFF.** They pass their fixtures, but the measurements below show no food gain and a lower food productivity, so turning them on by default is left to the lead. Consequently no pin moved: wilderness D18 pins (2d `453a14c7106517c2`, OldDefault `188b2c4c66ba0317`, `--hq 0` `06e584cac7e20814`) and the D27 scenario pin (14975895960816317890) are unchanged.

## Per-slice before/after (seeds 900001-900003, 10 days)

| Arm | mask | planted (3 seeds) | wheat made | bread | nutrition per food-work tick (permille, per seed) | made food eaten (nutrition) | alive end | births |
|---|---|---|---|---|---|---|---|---|
| B (head) | 0x0f | 12 / 4 / 0 | 15 / 2 / 0 | 0 | 1812 / 1926 / 1602 | 49750 / 49650 / 54650 | 298 / 312 / 292 | 76 / 88 / 67 |
| + slice 1 | 0x3f | 17 / 11 / 18 (one cattle breeding) | 21 / 5 / 14 | 0 | 1606 / 1631 / 1352 | 47500 / 44900 / 38800 | 294 / 311 / 297 | 71 / 87 / 72 |
| + slice 2 | 0x7f | as 0x3f (seed 900002 hash differs, same counts) | as 0x3f | 0 | as 0x3f | as 0x3f | as 0x3f | as 0x3f |
| + slice 3 | 0xff | 8 / 17 / 6 | 7 / 14 / 4 | 0 | 1577 / 1726 / 1430 | 38800 / 40450 / 99600 | 293 / 312 / 295 | 68 / 87 / 70 |

Slice 1 raises planting and harvests (Plant `Full` refusals fall, e.g. seed 900001 57 -> 41) but the wheat is never turned into food: no bread in any arm. Slice 2 changes almost nothing in developed3: in a full trace of seed 900001 with 0x7f, `Make:Bread` never enters anyone's top-8 candidates, so the chain planning is never reached there. The binding test was not isolated in this batch; water is the prime suspect (no person draws water into a vessel in any arm, and the fixture only works with a jug and water in hand). Slice 3 more than doubles made food eaten in seed 900003 (cooked fish, meat, rations) and changes little in the others.

## First paired measurement F / B / P (seeds 900001-900010, 10 days, identical seeds)

Means over 10 seeds; sign counts are per-seed comparisons (P greater than F, P greater than B). Time-budget shares are of living person-ticks.

| Metric | F (forage only) | B (head) | P (0xff) | P > F | P > B |
|---|---|---|---|---|---|
| food-work share of awake ticks | 0.238 | 0.300 | 0.340 | 10/10 | 10/10 |
| **nutrition per food-work tick** | **2.171** | 1.773 | 1.553 | 0/10 | 0/10 |
| made food share of nutrition eaten | 0 | 0.052 | 0.047 | 10/10 | 4/10 |
| nutrition spoiled | 69,501 | 71,081 | 74,052 | 8/10 | 7/10 |
| alive at day 10 | 308.2 | 301.4 | 300.8 | 0/10 | 4/10 |
| founders alive | 224.1 | 224.1 | 224.3 | 3/10 | 3/10 |
| births | 84.2 | 77.8 | 76.7 | 0/10 | 3/10 |
| deaths | 1.0 | 1.4 | 0.9 | 3/10 | 2/10 |
| share food and water | 0.142 | 0.135 | 0.133 | 0/10 | 4/10 |
| share extraction | 0.015 | 0.018 | 0.017 | 6/10 | 3/10 |
| share manufacturing | 0.002 | 0.004 | 0.004 | 10/10 | 3/10 |
| share travel | 0.175 | 0.203 | 0.209 | 10/10 | 9/10 |
| share waiting and discretionary | 0.173 | 0.167 | 0.172 | 5/10 | 7/10 |
| wheat made | 0 | 3.9 | 8.3 | 10/10 | 8/10 |
| bread made | 0 | 0 | 0 | 0/10 | 0/10 |
| crops planted | 0 | 4.1 | 13.5 | 10/10 | 8/10 |

**Result: negative for the owner's claim at this stage.** With infinite forage, foraging alone (F) feeds the population more efficiently than the head (B) or the Phase 3 planner (P) on every seed: more nutrition per food-work tick (10/10), less food-work time, more births (F 84.2 vs B 77.8 and P 76.7; P beats F on 0/10 seeds) and more people alive at day 10. P spends more time on food work than B and produces less per tick (0/10 seeds better than B); discretionary time is about equal. The made-food chains that exist in these runs (cooked fish, meat, rations) cost 3-5x more time per nutrition than foraging (slice-0 numbers: forage 2.0-2.2 vs chains 0.4-0.6 nutrition per tick), and the crop chain does not reach food at all within 10 days.

Caveats: 10 days only (a 3-day crop has at most 2-3 cycles); infinite forage (the finite-forage C3 setting, where the design expects chains to matter, is not run yet); made food never spoils (owner question A default) while forage does; 10 seeds, sign counts only.

Hashes (first three seeds): F 8936146331262946850, 17331074679380134192, 18099551430013313756; B 17575550879727393561, 5368717834397477373, 11291368154531219332; P 2125448042252546843, 4060145172073145579, 12689952040292840750.

## Pins

No pin moved in this batch (the new switches default off). Old = new: D18 wilderness 2d `453a14c7106517c2`, OldDefault `188b2c4c66ba0317`, `--hq 0` `06e584cac7e20814`; D27 scenario (dev:3,full:1,stock:2, seed 900001, 2 d) 14975895960816317890.

## What batch 2 needs (slices 4-6) and open items from this batch

- Isolate why `Make:Bread` is never a candidate in developed3 with CropChains on (a per-test probe of `AddMake` for bread: GoodValue, net of InputCost, InputsKnown per input). If it is water, slice 6 (`WaterCarry`: value of a vessel, opportunistic fill) comes before 4 and 5.
- Slice 4 (`StoreVisible`): harvested wheat lies in the farm's output bin; only passers see it. Deposits that keep stock visible are needed before crop outputs flow into chains.
- Slice 5 (`ToolSelect`): the tool rows name the stone tool first everywhere (design 12a); scythe and shovel are the only crop tools.
- Run the paired measurement with finite forage (C3 flags) and 30 days before any default is switched on.
