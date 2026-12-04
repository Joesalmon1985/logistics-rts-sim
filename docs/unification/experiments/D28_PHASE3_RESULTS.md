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
