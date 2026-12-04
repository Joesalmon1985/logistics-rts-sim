# D28 WP4: Phase 3 productive intelligence, design (working document)

Status: design only, written 4 Dec 2026 at HEAD b1d98b9 while the machine was reserved for the WP1 benchmarks. Nothing here has been run. Authority: OWNER_DIRECTION_2026-12-04_D28 WP4 (and WP5 for what is measured). Builds on R132/R133 (`HeuristicPolicy.Crops.cs`, `NestedMakes`, `BetterTools`, `SeedFetch`).

Rules this design keeps: generic over catalogue rows and the person's own percept and memory; per-individual utility; the 12 controls; `Percept.StoreShows = 3`; no professions, coordinator, oracle, build orders, faction inventory or scripted production; no physical rule changed; no gate weakened. Each new ability sits behind its own `HeuristicPolicy` switch (on by default once its slice is verified, as R132 did), so pins and A/B arms stay possible.

## 0. Cross-cutting findings from the code (read before the per-capability sections)

1. **Crop and MinLevel recipes are invisible to the planner.** `CatalogueMeans` skips them when building `Producers` (`if (rc.Crop || rc.MinLevel > 1) continue;`, CatalogueMeans.cs:176). So `WareKnown(Wheat)` is false unless wheat is carried or seen in a store slot, `InputsKnown` fails for flour, bread and beer, and meal, snack, strong beer and the level axes have "no producer row the planner reads" (ROW_STATUS).
2. **Store visibility is the binding limit, and deposits ignore it.** A store shows and yields only its first 3 distinct wares in TAKE order (`Motor.NthStoreWare`: WorkOut, Storage, WorkIn, lot order). `PlanDeposit` picks the nearest store with a Deposit row, so a ware put into a hall that already shows 3 other wares becomes invisible and untakeable for everyone. This explains the hidden hall ore and seed (R133) and very probably the 0-1.8% stored share of food eaten (D27). It needs no percept change to stop *creating* hidden stock: the person can see whether a store shows fewer than 3 wares or already shows this ware.
3. **Tool choice takes the first tool row, not the best carried tool.** `PlanWare` uses `Means.ToolFor(kind, cat, effect)`, which returns the first matching row; if that tool is not carried, no tool is used even when a better or other tool is in hand. `LabourStep` uses only `d.ToolLabourRow` (the first). Recipe work (`ExpandMake` uses `dm.RecipeRow`, empty hand), Plant, Tend and Harvest (`PlanCrop`) never use a tool row at all. So bread paddle, kitchen tools, fire tongs, scythe and shovel can never pay back.
4. **Building levels are not in the percept** (only site levels, D26.3). `LevelBelief` is set only when the person completed the upgrade itself. Scenario extras raised to L2/L3 at tick 0 (brewery, tavern) are believed L1 by everyone.
5. **Made food never spoils.** `PhysFx.KeepDays(…, foraged:false)` returns -1 unless `Wares.IsFood` (Berries, Roots, Fish, Nightshade only); forage spoils after `UN1.ForageSpoilDays` {2,6,4,1,3,3,2,10}. Bread, meat, cooked fish, beer, wheat and flour keep for ever. Not changed here (owner question A).
6. **The time-budget observer files crop work as waiting.** `TimeBudgetObserver.Classify` has no case for Plant, Tend or Harvest (default -> Waiting) and `ByGoal(HGoal.Crop)` -> Travel. Food output per unit of food work is not measured anywhere.
7. **Food is made only when hungry.** `GoodValue(food)` is positive only while carried food < want (1-3) or Hunger > 250, so a multi-day chain (3-day crop, 6-day herd) is never started ahead of need except through `LeanReserve` (remembered bare forage) and the R132 standing-hunger crop trigger.
8. **No CLI for the R132/R133 switches.** `CropRoute`, `SeedFetch`, `NestedMakes`, `BetterTools` have no runner flag; paired arms need one.

## 1. Planting, tending and harvesting crops (switch `CropDemand`, `GrowFrame`)

- **Today.** `HeuristicPolicy.Crops.cs`: `AddCrops` (harvest own ripe crop; plant a laid-out seed; lay out carried inputs; R133 `SeedStep` fetch), `PlanCrop` args 0-4, `JudgeCrops` beliefs in `HeuristicMind.Crop` (key building*4+k). `DesignMeans.Crop` = first crop recipe of a Field design.
- **Why not autonomous enough.** (a) Trigger is Hunger only (`HungerStanding`): a crop whose output is not food (wheat) is planted only as a hunger response, never because the person knows a valued recipe needs it. (b) Arg 1 requires carrying *all* inputs at once (`CarriesCropInputs`): the cattle farm (2 cattle led one at a time + 2 hay) can never be planted. (c) R133 run: 69 Plant submitted for 5 harvests (15 wheat) in 10 days; most refusals not yet traced (plots full of others' crops, or nothing laid out).
- **Mechanism.**
  1. `CropDemand`: plant when Hunger is standing (as now) **or** when an output of the field's crop is an input of a recipe the person knows, at a station it can reach, whose output is `Valued` and whose input it knows less of than one recipe needs (`KnownStock(out) < count`, reusing `ExpectedUse`'s recipe walk). Generic over crop recipes (wheat, cattle breeding).
  2. `GrowFrame`: a new `HFrameKind.Grow` on the goal stack that reuses `ExpandMake`'s input loop (Fed counters, `Obtain` push, surplus drop, leftover clearing) with the Field's `WorkInputRow`, and ends with the `PlantRow` USE (naming the crop recipe id through `PatchRecipe` when a field has more than one crop recipe). Frame done on Plant accepted; `JudgeCrops` records the ripe belief as now. Replaces arg 1/arg 4 when on; R132/R133 paths stay as the off state.
  3. Refusal beliefs per field: Plant refused Full -> field believed full until the earliest believed ripe tick of others' crops is unknown, so back off half a day (as now) but count refusals and pick another remembered field (`CropField` already returns the nearest passing test).
- **Tests.** Fixture `D28_Crop_DemandFromRecipe_PlantsWithoutHunger` (calm person, farm, bakery known, seed plot; on: plants; off: 0). Fixture `D28_Crop_Livestock_LaysTwoCattleAndHay_ThenBreeds` (cattle farm, pasture deposit, hay store; on: CropPlanted at the farm; off: 0). Autonomous: Plant accepted / submitted ratio, CropHarvested, crop rot, wheat and cattle units over 10 and 30 days.
- **Isolation config.** `--scenario developed3,stock:2` on seeds whose scenario report shows a farm and a seed plot for every faction (scenario-check `farm_buildings`, `deposit_buildings`); cattle: seeds with BLD-032 and a pasture deposit.

## 2. Complete food production chains (switch `CropChains`, `FoodAhead`)

- **Today.** `AddMake`/`GoodValue`/`ExpandMake`/`ExpandObtain` plan any RecipeWork chain whose inputs are known (bread from carried wheat is feasible today; bread input cost counts wheat at 0). Chains: seed -> wheat (farm, crop) -> flour (grinding stone 1110) -> bread (bakery 1029/11029: wheat or flour + water + charcoal) ; beer (micro brewery 1003: 2 wheat + 2 water); strong beer (brewery L2), ration (tavern), snack/meal (tavern L3, MinLevel); meat (hunter's hut: raw meat; cattle slaughter 1 cattle -> 4 raw meat + 2 hide) -> cooked.
- **Why not autonomous.** Finding 1 (wheat has no producer the planner reads, so `InputsKnown` fails unless wheat is in hand); finding 7 (food made only when hungry, so a 3-day chain is never begun ahead); finding 2 (harvested wheat stored in a hall disappears); 15 wheat harvested -> 0 bread in the R133 run (cause not traced; see "not determined").
- **Mechanism.**
  1. `CropChains`: a separate `CatalogueMeans.CropProducers` list (crop recipe outputs -> Field design) consulted only by new code: `WareKnown(w)` is true when the person remembers a field growing `w` and knows the seed (or holds an own crop belief for it); `ExpandObtain` of a crop output: take from a store where seen (existing), else harvest an own ripe crop (step), else push `Grow` and then give the root intention up until the believed ripe tick (`MakeGaveUp[root] = ripe`), so it returns when the harvest candidate fires. `InputCost` of a crop output = seed cost / net yield + labour (plant + tend + harvest ticks / `LabourPerValue`).
  2. `FoodAhead`: food that keeps (`KeepDaysOf < 0`, finding 5) is valued while `KnownStock` of kept food is below the person's own one-day consumption at its Hunger rate (`ExpectedUse(food, DayTicks)` summed over foods it eats, divided by nutrition), not only below the hand reserve. Value as today's food value at the projected hunger in a day. This is the per-individual foresight that lets a chain start before hunger; no household or faction target.
- **Tests.** Fixtures: `D28_Chain_WheatToBread` (person with farm, bakery, hearth, pottery jug, water point; seed in a seed plot; calm then mild hunger; on: Bread Produced; off: 0); `D28_Chain_Beer`; `D28_Chain_CattleToMeat` (slaughter + cook). Autonomous: Produced by ware for wheat, flour, bread, beer, meat; share of eaten nutrition from made food (FoodObserver `d18_food`).
- **Isolation config.** As 1, plus seeds where BLD-011 bakery, BLD-018 micro brewery and BLD-056 pottery are placed (all `full:1` extras); `--food-portions 6` stays the default (D19.12).

## 3. Physically accounted water (switch `WaterCarry`)

- **Today.** P2-2 (R127): `Fill` rows, vessels (jug Fill 4, infusion pot 3, basin 6), pour on drop or excess; planner: `PlanWare` Fill when a vessel is carried, `FillRoute` in `WareKnown`, `ExpandObtain` pushes Obtain vessel first; Self drink of carried water ties with a point.
- **Why not autonomous.** The jug, basin and pottery store are not valued (R127 open): nobody obtains a vessel except inside a recipe chain, so water is carried only for recipe inputs, and drinking is always a walk to a point.
- **Mechanism.** (a) Vessel value: the person records its own drink walks (`HeuristicMind.DrinkWalk`, smoothed edges walked to a point when Thirst became an intention, like `Rate`); `GoodValue(vessel)` = saved walking ticks per refill cycle (units held x walk x 2 x 7 ticks) over the vessel's expected refills before wear, net of making cost (`NetValuation`). (b) Opportunistic fill: standing within reach of a fresh point with a carried vessel with room and an expected water use within a day (own thirst rate, a stacked recipe input), Fill (one control). (c) Drinking from the vessel is already a Self means.
- **Tests.** Fixture `D28_Water_JugMadeWhenWalksLong` (water point 10 edges from the work site, pottery with clay; on: jug made and filled, drinks from carry > 0; off: 0). Fixture `D28_Water_RecipeInput_Bread` (covered by 2). Autonomous: Fill units, drinks from carry vs at points, poured units, water laid out as recipe input.
- **Isolation config.** `developed3,stock:2`; report per seed the median distance from work buildings to the nearest fresh point (scenario report already has geometry; add if missing).

## 4. Food storage and spoilage (switch `StoreVisible`; existing `Provision`, `LeanReserve`, `PreserveSpoiling`)

- **Today.** `Provision` (default on, P) keeps processed food beyond the hand reserve in a store and takes food seen in a store; `StockAware` skips collecting what would rot; `PreserveSpoiling` (off) values recipes that turn spoiling input into keeping output.
- **Why not autonomous.** Finding 2: deposits go to the nearest store and become invisible behind 3 other wares; stored food is 0-1.8% of eaten (D27). Finding 5: only forage and fish spoil, so the storage problem is visibility, not decay.
- **Mechanism.** `StoreVisible`: `PlanDeposit` (and the Provision deposit) prefers, among stores with a Deposit row that take the ware, one whose fresh sighting shows the ware already or shows fewer than 3 wares (the person's own percept), at a cost penalty of a few nodes for a store that would hide it; with none visible-safe within reach it deposits as now. Same rule for raw collection deposits (ore at a mine store, wheat). Turn `PreserveSpoiling` on in the productive arm (fish -> cooked fish is the one spoiling-input recipe). No percept or physics change; `StoreShows` stays 3.
- **Tests.** Fixture `D28_Store_DepositWhereItStaysVisible` (two stores, one showing 3 other wares; on: deposits into the other and later takes it back; off: deposits into the nearer and the take misses). Autonomous: stored share of eaten food, food in stores by day (FoodObserver daily rows), spoiled food units, crop rot units, take misses (`TakeMiss` count).
- **Isolation config.** `developed3,stock:2` and the C3 finite-forage flags (`--forage-stock 10 --forage-regen 6 --lean-days 3 --lean-regen 250`), where storage should matter.

## 5. Tool selection and lifetime productivity (switches `ToolSelect`, `ToolLife`)

- **Today.** `Means.ToolRows`, `ToolFor` (first row), `GoodValue` tool term `(over - permille) * (uses >= 20 ? 2 : 1) / 2` after 3 own uses, R132 `BetterTools` credit and `CarriedToolPermille`.
- **Why not autonomous.** Finding 3 (first row only; no tool on recipe work, plant, harvest, tend; labour uses only the first labour tool). The value has no notion of a tool's life (300 uses, 150 for the paddle, 100 for wood tongs) or of its own use rate, so a tool that pays back over its life is valued the same as one that never would.
- **Mechanism.** `ToolSelect`: one helper `BestCarriedTool(kind, cat, effect)` = the carried tool row with the least permille for that row (ties: catalogue order), used at every step that names a row: CollectRaw (`PlanWare`), site labour (`LabourStep`), RecipeWork (`ExpandMake`'s work step, by the station's tool rows), Plant/Tend/Harvest (`PlanCrop`/`Grow`). `ToolLife`: value of a tool = min(life uses, own expected uses over a horizon H days from its own credited-use rate: new `HeuristicMind.ToolSince` first-credit tick) x saved ticks per use (row ticks x (best carried permille - tool permille) / 1000) / `LabourPerValue`, net of `InputCost` (already), replacing the 3/20-use step. A worn-out tool is replaced by the same rule. Choosing between tools is the ordinary Make competition of their net values.
- **Tests.** Fixtures `D28_Tool_UsesBestCarried` (carries stone axe and felling axe; on: felling axe row used; off: first row), `D28_Tool_PaddleAtBakery` (paddle carried; RecipeWork tool row used), `D28_Tool_LifetimeValue` (two people, frequent vs rare feller: only the frequent one makes the axe). Autonomous: tool uses by tool and row, tools worn out, estimated ticks saved per tool life, output per tool life.
- **Isolation config.** `developed3,stock:2` (stone tools; iron tools only on mine seeds, see 7).

## 6. Level upgrades and MinLevel recipes (switch `LevelPlans`)

- **Today.** `AddMake` upgrade candidate valued by storage, fixture slots and sleeping places only; `ExpandUpgrade` places and works the upgrade site; `LevelBelief` from own completion. MinLevel recipes excluded (finding 1); `Workstations` refuses a named recipe above the level with `NoInteraction` and `ByInputs` skips it (so a MinLevel work USE must always name its recipe id).
- **Why not autonomous.** Nobody can plan meal, snack, strong beer, the level axes or the deep mine yield; nobody upgrades for them; scenario L2/L3 extras are believed L1 (finding 4).
- **Mechanism.** (a) `CatalogueMeans.LevelProducers` (MinLevel > 1, separate list). (b) Level belief from experience only: own completion (now); a ware seen in the station's bins that only a MinLevel-k recipe of that station makes -> believed >= k; a work USE naming a MinLevel-k recipe answered `NoInteraction` with exactly its inputs laid out -> believed < k (`HeuristicMind.LevelBelow`), cleared when it sees an upgrade site there complete. Unknown level -> try once (the probe costs one lay-out and take-back, already bounded by `ClearLeftovers`). (c) `ExpandMake` with a MinLevel recipe: station believed high enough -> work (naming the id); believed low and an upgrade row exists -> push `Upgrade` frame for that building, then make. (d) Upgrade value adds what the level unlocks: the best net `GoodValue` of an unlocked recipe the person knows and can feed, and for a collector the extra `CollectUnits` x its own collect count of that ware (`CollectedOf`).
- **Tests.** Fixtures `D28_Level_ProbeFindsL3Tavern_MakesMeal`, `D28_Level_UpgradeForRecipe` (brewery at L1, strong beer wanted: the person upgrades it to L2, then brews), `D28_Level_DeepMineUpgrade`. Autonomous: upgrades by design and level, MinLevel recipe outputs made, probes and their results.
- **Isolation config.** `developed3,stock:2` (brewery L2, tavern L3 pre-raised by `ScenarioBuilder.Upgrade`; metal workshop and mines at L1).

## 7. Smelting and metal production (switch none new; config `mine seeds`)

- **Today.** Iron (forge 1021: 1 ore + 1 charcoal; smelting works 2 ore + 1 charcoal), charcoal (hearth/kiln 1051: 2 log), iron tools at the metal workshop; R132 nested make proves the chain in a fixture once ore and charcoal are in hand.
- **Why 0 today.** R133: `InputsKnown` fails at iron ore. The ore in developed runs is `stock:N` hall stock hidden behind 3 earlier wares (`SortedSet<Ware>` order puts IronOre 147 after Clay, Coal, Fish, GoldOre…), and nobody remembers an iron mine: deposit mines are missing in 91-103 of 120 dev:6 faction-seeds (D19_SCENARIO "D27 developed world").
- **Conclusion: reachable without a mechanics change.** Where an iron mine and its deposit node stand in the faction's area, the existing planner already has a legitimate route: the person remembers the deposit `RawNode` and the mine (`WareKnown` true), `PlanWare` collects ore at the node beside the mine, charcoal comes from the hearth inside the nested make, and the tool value (5) makes the felling axe or pick worth it. With `StoreVisible` (4), ore and bars deposited at the mine store or a workshop stay takeable. What is needed is a scenario where the source is a perceivable mine, not hidden hall stock: (a) **mine-seed subset**: screen seeds with scenario-check and use only (seed, faction) pairs whose report holds BLD-043 (iron mine) in the area; no geography relaxed; (b) optional scenario option `piles:1` (lead decision): put `stock:N` endowments as one ground lot per ware beside the hall instead of in the hall bin, so they are perceivable lots; the heuristic then needs `LotSources` (generalise the D25 B2 ground-lot memory from HQ site materials to any ware an Obtain needs). (b) changes the scenario, not physics, but it touches owner question 2 (endowments), so it is not used for headline numbers without the owner.
- **Tests.** Fixture `D28_Smelt_FromRememberedMine` (mine + deposit + smelting works + hearth + metal workshop, person who fells often; on: ore collected, bars, felling axe; no carried ore at start). Autonomous on the mine-seed subset: ore collected, charcoal made, bars, iron tools, iron tool uses.
- **If the subset shows the chain still never starts,** report the blocking step from a `GOD_HQTRACE`-style trace before proposing anything; no owner question on store visibility is reopened by this design.

## 8. Implementation slices (each verifiable alone; in order)

Expected pin notes: the wilderness D18 pins (default 2d 453a14c7106517c2, OldDefault 188b2c4c66ba0317, `--hq 0` 06e584cac7e20814) need no field, no MinLevel station and no crop, so slices 1, 2 and 6 should leave them byte-identical; slices 4 and 5 can fire in the wilderness (deposits, carried stone tools) and may move them. The D27 scenario pin (dev:3,full:1,stock:2, 2 d, 14975895960816317890) moves with every behavioural slice. Re-pin once per batch (B1 = slices 1-3, B2 = 4-6, B3 = 7-9), recording old -> new.

| # | Slice | Switch | Files | Proof | Expected pins |
|---|---|---|---|---|---|
| 0 | Measurement and arms: observer fields (below), CLI `--p3 <hex mask>` for every Phase 3 switch (R132/R133 included) and `--food-mode forage|produce`; before-numbers on HEAD | none (observer only; defaults reproduce today) | HeuristicRun.cs, TimeBudgetObserver.cs, new Phase3Observer.cs, RowStatus.cs if needed | default spec hash unchanged; D25TimeBudgetTests updated for crop rows | none |
| 1 | Crop demand + Grow frame (incl. livestock) | `CropDemand`, `GrowFrame` | Crops.cs, Make.cs (frame dispatch), HeuristicMind.cs (`HFrameKind.Grow`) | fixtures 1; 3-seed x 10-day developed3 | wilderness unchanged; D27 pin moves |
| 2 | Crop outputs as known wares, harvest-on-obtain, crop input cost | `CropChains` | CatalogueMeans.cs (`CropProducers`), Make.cs | `D28_Chain_WheatToBread`, beer, meat | wilderness unchanged (no field) |
| 3 | Food foresight for keeping food | `FoodAhead` | Make.cs (`GoodValue`), Stock.cs | fixture: calm person makes bread before Hunger 250; off: not | may move wilderness (cooked fish, meat): batch B1 re-pin |
| 4 | Visible deposits | `StoreVisible` | HeuristicPolicy.cs (`PlanDeposit` hook), Stock.cs | fixture 4 | likely moves wilderness: B2 |
| 5 | Best carried tool at every row | `ToolSelect` | HeuristicPolicy.cs (`PlanWare` line), Make.cs (`LabourStep`, work step), Crops.cs | fixtures 5a, 5b | moves wilderness only if a non-first tool row is carried there |
| 6 | Water: vessel value and opportunistic fill | `WaterCarry` | new HeuristicPolicy.Water.cs, HeuristicMind.cs (`DrinkWalk`) | fixture 3 | wilderness unchanged if no vessel recipe is reachable there (to verify) |
| 7 | Tool lifetime valuation | `ToolLife` | Make.cs (`GoodValue`), HeuristicMind.cs (`ToolSince`) | fixture 5c | may move wilderness (stone axe value): B3 |
| 8 | Levels: MinLevel producers, level beliefs and probes, unlock value | `LevelPlans` | CatalogueMeans.cs (`LevelProducers`), new HeuristicPolicy.Levels.cs, Make.cs hooks, HeuristicMind.cs (`LevelBelow`) | fixtures 6 | wilderness unchanged (to verify: no MinLevel station there) |
| 9 | Smelting on the mine-seed subset (+ optional `piles:1`, `LotSources` if the lead approves) | (`LotSources`) | scenario seed list in the experiment doc; ScenarioSpec/Builder only for `piles:1` | fixture 7 | none for the subset; `piles:1` is a new option (default off) |

Slices 1-3 follow the owner's priorities 1-2; 6 is water (priority 3) but placed after 4-5 because bread already gets its water through the existing Fill-in-Obtain route, and 4-5 unblock storage and tools for every chain. After each slice: targeted tests (new fixtures, D27Planning, D27Scenario, D18 pins, E1/E1b, UN3b furnishing), then a 3-seed x 10-day `developed3,stock:2` before/after table in D27_BEHAVIOUR-style; the slow legacy set once per batch.

New state (all in `HeuristicMind`, hashed only when non-empty, saved and loaded with the minds as `Crop` is): `CropFed`, `LevelBelow`, `ToolSince`, `DrinkWalk`. New goal or frame values: `HFrameKind.Grow` (6). Constants are `HeuristicPolicy` fields, integers only.

## 9. Measurement plan: does the advanced economy feed itself more efficiently than foraging?

**Arms (identical seeds, identical scenario, policy differs only):**
- **F (forage-only):** `--food-mode forage`: no Make or Crop intention whose root ware is food or a food-chain input (food-chain set = foods and their recipe inputs to depth 3, computed from the catalogue), `Provision` off for made food. Forage, hunting by Forage rows, drinking at points, building, collecting and non-food making unchanged.
- **B (baseline):** HEAD defaults (R132/R133 on).
- **P (productive):** all Phase 3 switches on (+ `--preserve 1`).
- Control: C6 wilderness (`--tribes 6 --persons 75`), as in D27.

**Configurations:** `developed3,stock:2` (225 founders) with infinite forage; the same with the C3 finite-forage flags; `developed,stock:2` (450) for scale; the mine-seed subset for smelting. Seeds 900001-900010 (10, not 3: the D27 caveat), 30 days for all, 60 days for the two most informative; 120 days for one seed per arm only if WP1 throughput allows. Common flags `--needmask FFF --lives 1 --time-budget 1`. Budget at D27 speeds (about 400 s per 30-day developed3 seed): 3 arms x 2 forage settings x 10 seeds = about 6.7 h of seed-runs, about 2.3 h on 3 workers; fewer if WP2 lands first.

**Metrics (per seed, then paired differences P-F and B-F with sign counts over seeds; no significance claims from 10 seeds beyond sign tests):**

| Metric | Source today | Missing / to add (slice 0) |
|---|---|---|
| Time per activity and per need pressure | TimeBudgetObserver `Ticks`, `NeedSum` | Plant/Tend/Harvest -> extraction (not waiting); `HGoal.Crop` -> extraction in `ByGoal` |
| Food-work ticks per person | none | **food_work_ticks**: living person-ticks whose goal is Crop, StockFood, Relieve Hunger, or a Make/Obtain stack whose root ware is in the food-chain set (forage, travel, lay-out, work, harvest under it) |
| Food produced | Ledger produced by reason, Foraged | **nutrition_produced** = sum over Produced (Crafted, Harvested) and foraged lots of units x nutrition (catalogue, after `MadeFoodNutritionPermille` and portions) |
| **Food productivity** | none | nutrition_produced / food_work_ticks (per arm, per seed); also per person-day |
| Food eaten and from where | FoodObserver `d18_food`, ConsumedBy Eaten | nutrition eaten split forage / made / stored |
| Spoilage | Ledger spoiled food units, crop_rot_units | nutrition spoiled (units x nutrition) |
| Water | none | Fill units, drinks from carry vs at point, water laid out as input, poured units (`ConsumeReason.Poured`) |
| Tools | EvidenceObserver `tool_productivity` (collect, site labour) | uses per tool ware and row incl. RecipeWork/Plant/Harvest; tools worn out (`Wear`); estimated ticks saved (row ticks x (1000 - permille)/1000 per use); output per tool life |
| Resource consumption | Ledger consumed by reason per ware | recipe inputs by chain (food vs other) |
| Survival, starvation, reproduction | Deaths by cause, FoundersAliveEnd, Births, AliveByDay, Founders rows | none |
| Discretionary time | TimeBudget waiting share | none |

The owner's claim is supported only if P beats F on food productivity **and** on discretionary time or survival/births on most seeds, in at least the finite-forage setting. If F wins with infinite forage (plausible: forage near halls is cheap and a crop takes 3 days), report that plainly; it is a property of the world's numbers, not a planner bug, and no physical number is changed to reverse it.

## 10. Risks

- **Perf-stream conflicts.** `HeuristicPolicy.cs` holds perception (`Perceive`, `Known`, `Forget`) and the brain's own pathfinding (`Navigate`, `Reposition`), both WP2 targets. I keep my edits there to one-line hooks (`AddCrops`-style calls, the `PlanWare` tool line, the `PlanDeposit` order) and put new code in new partial files.
- **Hash churn.** Slices 3-5 and 7 can fire in the wilderness; each batch re-pins once, with old -> new recorded. If the lead wants the wilderness pins frozen through D28, those switches default off for the wilderness default spec (they stay on in the P arm).
- **Over-production or hoarding.** `FoodAhead` and `CropDemand` could pull time from other needs; bounded by the one-day horizon and the ordinary utility competition; watch discretionary time and Fun/Room pressure.
- **Plot contention.** 4 plots per farm and 15-75 people: refusals may dominate; measure the accept ratio before tuning anything.
- **Probe cost.** A level probe lays inputs out and takes them back; bounded by `MakeGiveUpTicks` and `LevelBelow`.
- **Observer attribution.** Food-work attribution by root goal is an approximation (a trip serving two goals counts once, to the current goal).
- **Seed screening bias.** The mine-seed subset is not a random sample; report it as a capability demonstration, not a population estimate.
- **Planning cost.** Extra producers and frames raise `PlanExpansions`; report expansions per decision before/after (WP1 counts planning time).

## 11. Owner questions (defaults in force until answered)

- **A. Made food never spoils** (finding 5): bread, meat, cooked fish, beer, wheat and flour keep for ever while forage spoils in 1-10 days. Intended? *Default:* unchanged; storage results are reported with this caveat.
- **B. Building level is not perceivable** (finding 4). *Default:* no percept change; the heuristic learns a level from its own upgrade, a product seen at the station, or a refused probe (slice 8).
- **C. Stockpile endowment `piles:1`** (an alternative form of `stock:N`, related to open question 2): may start inputs lie as visible ground lots beside the hall? *Default:* not used for headline results; smelting is demonstrated on the mine-seed subset with the existing `stock:N`.
- **D. Definition of the foraging arm** (section 9). *Default:* as written (food obtained only by Forage rows; everything else unchanged).
- Store visibility (question 7) is not reopened: smelting is reachable under `StoreShows = 3` (section 7).

## 12. Not determined without running code

- Why 15 harvested wheat gave 0 bread in the R133 run (inputs, jug, charcoal or value): needs a trace.
- Which of the 69 Plant submissions were refused, and why.
- Whether seed 900001 developed3 has an iron mine in any faction, and which seeds 900001-900020 do (scenario-check).
- The order of rows in `Means.ToolRows` for wood and stone, which decides whether `ToolSelect` moves the wilderness pins.
- Whether a jug (pottery, clay) is makeable and placed in developed3, and the work-to-water distances.
- Nutrition per tick of forage versus bread or meat chains in practice (the observer of slice 0 measures it).
