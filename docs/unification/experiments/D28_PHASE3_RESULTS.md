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
