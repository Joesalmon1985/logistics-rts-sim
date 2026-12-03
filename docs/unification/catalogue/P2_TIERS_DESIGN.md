# Phase 2 tiers P2-1..P2-4: implementation design (and P2-5..P2-8 quick wins)

Design study, 3 Dec 2026, read-only against `unity/poc` (R120 widening in). Binding: D22, D25.12-16, D26.5, R116, R120. No code
was built or run for this note. All numbers are provisional lead defaults, to be measured under D24.

## 0. Recommendation in one table (detail in sections 2-6)

| order | package | kind | est. h | rows | rows/h | depends on |
|---|---|---|---|---|---|---|
| 1 | **P2-1** deposits (regen + finite) + reed from wetland + R116 restorations | code + data | 2.5-3 | 7 corrected (0 new) | 2.5 | - |
| 2 | **QW-A** L1 mines, coal, ores (folded into the P2-1 batch) | data | +1.0 | 11 new | 11 | P2-1 |
| 3 | **P2-4** tool bonus on every effect kind + target filter + two worn slots | code + data | 2-2.5 | 3 new + 1 tool use | 1.6 | - |
| 4 | **QW-B/C** forge, smelting, metal workshop, helm smithy, iron tools, melee arms, armour | data | 2.5-3 | ~30 new | ~11 | P2-1, P2-4 |
| 5 | **P2-2** finite water in vessels + pottery chain + water restored to 7 recipes | code + data | 3 | 7 new + 8 corrected | 5 | (P2-4 for the pot as a tool) |
| 6 | **P2-3** crops over days (Field, Plant/Tend/Harvest), wild seed, farm/seed plot fixed | code + data | 3 | 4 corrected + scythe/shovel uses | 1.5 | P2-1, P2-2 (bread water) |
| 7 | **P2-3c** recipe MinLevel: brewery/inn/big inn as upgrades; strong beer, snack, meal | code + data | 1.5 | 6 | 4 | P2-2, P2-3 |
| 8 | **QW-D** warehouse; deep mines (per-level yield) | data (+30 min code) | 1.5 | 1 + 6 | 4.7 | QW-A |

Rows/h counts newly mechanical rows (corrections count toward D25.2 completeness but are shown separately). Each tier keeps its
own regenerate/re-pin batch (NEXT_RUN_PROMPT B steps 1-7); **fold the data quick wins into the batch of the tier that unlocks
them**, so the 1 h slow legacy set is paid once per tier. Strict numbered order (P2-1, P2-2, P2-3, P2-4) is the fallback if the lead
prefers the prompt's order; the cost is ~30 metal rows waiting for P2-4 at the end. Departure from numbering needs a LEAD_RULINGS line.

**Per-tier discipline (all tiers).** Commit 1 = code only, catalogue untouched: the three D18 pins and every legacy pin must be
unchanged (this is the neutrality proof of the new mechanic). Commit 2 = catalogue batch: re-pin once, record old -> new in
PHASE2_REPORT. Put `StaticAudit_NoMutableStatics` and `WareWidthScanTests` in every targeted set (R117 lesson, R120 scan).

## 1. What exists and is reused (verified in the tree)

- USE resolver: row match by (target kind, cat, slot, source) `Interactions/Resolver.cs:104-121`; duration
  `Resolver.Duration` applies a tool permille only to `row.Effects[0].Kind` and to `row.Ticks` (`Resolver.cs:151-162`); then
  `Workstations.Duration` *replaces* the ticks of a `Ticks 0` RecipeWork row with the recipe `LabourTicks`
  (`Buildings/Workstations.cs:139-146`), called after it (`Resolver.cs:197-198`). **So a tool can never shorten recipe work today.**
- Effect kinds are an append-only byte enum, 22-63 free (`Schema/CatalogueDefs.cs:25-32`), dispatch by owner sub-switch
  (`Schema/EffectRegistry.cs:118-145`), 64 slots (`EffectRegistry.cs:42`).
- Raw nodes: `RawNode {Id, Hex, Node, Ware, Stock, Cap}` hashed whole (`Schema/Records.cs:90-97`); generated per hex from
  `HexTypes.RawOf` (`World/HexTypes.cs:45-57`, `World/World.cs:190-205`); filled only by dice materialisation through
  `HexSupply` (`World/Allowance.cs:69-91`); taken only by `World.TakeRaw`, which books `SupplyOf(hex).CollectedEver`
  (`World.cs:81-91`); Geo-2 sums *all* raw-node stocks (`World/WorldInvariants.cs:20-32`).
- CollectRaw = the extraction gate: building of design C within radius, store room with reservations, carry room, stock
  (`Interactions/Effects.UN3b.cs:159-214`; `Buildings/Capabilities.cs:15-22` `Collects` already accepts design 0 = any collector).
  The planner reads every CollectRaw row generically (`Brain/Heuristic/CatalogueMeans.cs:240-245`).
- Finite regrowth pattern (milli-unit accumulator, hashed only when finite): forage places `Records.cs:100-110`,
  `Allowance.cs:29-41`.
- Water points are infinite environmental affordances (`Records.cs:113-120`; DrinkWash refuses any source lot,
  `EffectHandlers.UN1.cs:70-95`). `Ware.Water = 80` is reserved "container-only" (`Economy/Wares.cs:79`); the ledger already has
  `ProduceReason.Drawn = 11` and `ConsumeReason.Drunk = 14, Washed = 15`, unused (`Population/PopulationState.cs:90-93`).
- Installed fixtures with a container bin (`BinKind.Container`, `ContainerRec`) when a Deposit row on the fixture gives a
  capacity B (`Buildings/Fixtures.cs:59-73, 82-101`; `UnifiedState.UN3b.cs:37-42, 80-88`). A wash basin is a fixture of this kind.
- Carry room: `PopulationModule.Room` (`Population/PopulationModule.cs:186-194`).
- Recipe selection by id (D25.16) `Workstations.RecipeOf` (`Workstations.cs:22-37`); the heuristic names the id only for
  shared-input recipes (`HeuristicPolicy.Make.cs:621-630`); `RecipeDef.ToolBonus` exists but is read nowhere
  (`CatalogueDefs.cs:139-153`).
- Construction labour: a tool shortens the 30-tick labour row, credit stays 30 (`Construction/Sites.cs:294-322`).
- One worn slot `UnifiedNpc.Equipped` (`Records.cs:163-164`, hashed `:174`); worn warmth/defence `EffectHandlers.E1.cs:58-112`;
  strike attack from the *held source lot* or empty hand (`EffectHandlers.UN8a.cs:37-44`). `Equipped` is cleared in 7 places
  (Sites.cs:356, E1.cs:45, Effects.UN3b.cs:126/266/380, Take.cs:50/283).
- Tool wear exists for legacy only: `ItemLot.Uses` + `Goods.Wear` (`Population/Goods.cs:153-162`); unified never calls it.
- Tests: `CatalogueMechanicsTests` gives one case per recipe/row/tool multiplier (`DotNet/God.Runner.Tests/CatalogueMechanicsTests.cs:70-87`);
  `Tool_ShortensItsRows` asserts `r.Ticks > 1` (`:228-246`), which a RecipeWork tool row (Ticks 0) would fail; the coverage test
  `:250-268`.
- Ware ids (R120): free ids via `WareTable.NextFree(era)` (`DotNet/God.Catalogue/WareTable.cs:70-76`). R88 proposals still
  reserved for staged rows (wareRequests in catalogue.json): building block 101, wood tongs 103, rattle 110, infusion pot 112,
  wash basin 115, grinding stone 118, training stone 135, water jug 136; legacy reuse pottery 14, brick 9. Rows without a proposal
  take NextFree from 143. **Era proposal (lead):** stone/clay/food/coal/ores/copper/tin/bronze/gold = prehistoric (72-255);
  iron, steel and every iron or steel good = historical (256-511). Add the manifest `Era` column with the first such row.

## 2. P2-1 Dependency corrections (2.5-3 h; + QW-A 1 h in the same batch)

### 2.1 Generic mechanic: secondary deposits (D25.14)
One mechanic serves reed (wetland), wild field seed (fields, P2-3's first seed source) and mines (mountain, P2-6). A deposit is
a raw node that is **not** part of the dice books.

- `RawNode` (`Records.cs:90-97`): add `byte Kind` (0 primary = today, 1 Regenerating, 2 Finite), `int Regrow` (milli-units),
  `int TakenEver`. `AddTo`: unchanged for Kind 0; append `Kind, Regrow, TakenEver` only when `Kind != 0`.
- Data, catalogue-driven (the row documents its kind, as D25.14 asks): new optional `deposit` block on a collection building
  `def`: `{"ware":"Reed","kind":"Regenerating","terrain":"Hills","nodesPerHex":2,"cap":12,"start":6,"regenPerDay":4,
  "foodPerUnits":4}` or `{"kind":"Finite","stock":40,...}`. Model `DotNet/God.Catalogue/Model.cs` + Generator emit a
  `DepositDef` (new immutable class next to `BuildingLevelDef`, `CatalogueDefs.cs:110-126`), passed as a new optional last
  `BuildingDef` ctor argument (default null) so hand-built test books compile unchanged.
- Generation: new `World.GenerateDeposits(s, halls, used, res)` called at the **end** of `World.Generate` (after
  `GuaranteeShelterSites`, `World.cs:205`), so every primary id, water point and forage place is unchanged. Loop buildings in
  CatId order, then hexes ascending; stream `s.Rng.Fork("deposit" + catId, hex)` (new keys: no other stream moves); reuse
  `Pick` with `res` (HQ vertex reservation) and the used set. Ids append after all primary nodes, so `HexSupply.NodeFirst..Count`
  ranges stay contiguous and `Materialise` never touches deposits.
- Guards (each a one-line `Kind == 0` check): `World.TakeRaw` books `CollectedEver` only for Kind 0, else `TakenEver`
  (`World.cs:81-91`); Geo-2 sums Kind 0 only (`WorldInvariants.cs:27-32`); new **Geo-6** per deposit: Regenerating
  `start + regrown == Stock + TakenEver` (keep a `RegrownEver` or fold into TakenEver check), Finite `stock0 == Stock + TakenEver`,
  0 <= Stock <= Cap; `DayRow` stock sum Kind 0 only (`Allowance.cs:98`). Runner tools that assume primary nodes add the same
  filter: `ScenarioBuilder.cs:292`, `HqCorridor.cs:48,165`, `HqGeometry.cs:92`, `CornerSearch.cs:95`, `FoodObserver.cs:117`
  (else corridor and endowment logic silently change).
- Regrowth: `RegrowDeposits` in `TickWorld` (`Allowance.cs:15-25`) every `D18.ForageRegenIntervalTicks`, ascending id, same
  milli-unit arithmetic as `RegrowForage`; lean-season factor reused. Finite deposits never regrow.
- Collection gate (`Capabilities.cs:30+`): a Kind != 0 node is collectable only by a design whose `Deposit` names it, a Kind 0
  node only by designs without a Deposit (so a granite mine never drains the Catan stone books).
- **Operating food (D25.14, lead default, owner question OQ-1):** a deposit with `foodPerUnits n > 0` refuses (`NotEnough`)
  unless the collector building's storage holds a food lot (`Nutrition > 0`); on `Apply`, for every n units extracted, one food
  unit is consumed from that storage with `ConsumeReason.Eaten` **for the collecting person** and its nutrition relieves that
  person's Hunger. Physically accounted (ledger), forces food logistics to the extractor, and no double charge: the food feeds
  the worker, it is not burned by the building. Alternative if the owner prefers: the food is consumed without relief.
- Tuning: none needed beyond the catalogue block; a test-only switch `UN1.DepositsOff` (IOmitWhenDefault) lets a fixture show
  "deposits off => pre-batch world" for the generator path.

### 2.2 Catalogue rows (P2-1 proper)
| row | change | id / era | consumer and benefit |
|---|---|---|---|
| BLD-019 Reed yard | Workstation -> `Collect, Storage`; placement `Terrain Hills` (= Wetland, `HexTypes.cs:21`); L1 CollectWare Reed, radius 2, storage 10; deposit Regenerating on wetland; recipe 1031 (1 hay -> 2) **removed** | - | reed source per workbook "Wetland cultivation" |
| OBJ-031 Reed | add `collect` RawNode row C BLD-019 (60 ticks, 1 unit) | 95 | cloth 11008, waste basket, mat, kilns, bakery, brewery, tavern (unchanged) |
| OBJ-093 Sleeping mat | 1093 back to **2 hay + 1 reed** (workbook) | 93 | Energy/Comfort/Warmth (unchanged) |
| OBJ-132 Toy | 1132 back to **1 log** | 86 | Fun |
| OBJ-108 Carved ornament | 1108 back to **1 log** | 87 | Room |
| OBJ-070 Stone pick | 1070 back to **1 log + 1 stone** | 102 | CollectRaw stone x0.7 |
| OBJ-069 Stone axe | 1069 back to **1 log + 1 stone** | Axe | CollectRaw log x0.6 |

Shared-input sets after this: carpenter `1 log` = planks 1063, toy, ornament, tally, message token; `1 log + 1 stone` = stone
hammer 1068, axe, pick. `ByInputs` keeps returning the first in catalogue order (planks; hammer) (`Workstations.cs:44-59`); the
heuristic names the id (`HeuristicPolicy.Make.cs:621`). Neural Act v1 cannot: already a recorded Phase 4 gap (R116), add these.

**QW-A (same batch, data only):** coal mine BLD-040 / coal OBJ-009, iron mine 043 / iron ore 022, gold mine 041 / gold ore 015,
copper mine 060 / copper ore 057, tin mine 065 / tin ore 059 (each: `Collect, Storage`, `Terrain Mountain`, workbook cost
2 stone + 4 log, L1 CollectWare = its ore, deposit Finite, `foodPerUnits` 3), granite mine 042 (deposit Finite of **Stone**: its
stone collect row is slot 2 with C BLD-042, because `Match` with slot 0 returns the first row meeting the source, `Resolver.cs:104-121`).
Consumers: coal -> lime kiln third workbook recipe "2 stone + 1 water + 1 coal -> 2" (add in P2-2 with water) and smelting;
ores -> QW-B. Activate an ore only in the batch where its consumer recipe is active (SourceSink audit); if QW-B is not in the same
run, activate mines with coal only. New ids: NextFree prehistoric (143+) in manifest order.

### 2.3 Tests (P2-1)
New `DotNet/God.Runner.Tests/P21DepositTests.cs`:
1. `Deposits_Generated_OnTheirTerrainOnly` (every Kind 1 reed node lies on a wetland hex, every mine deposit on mountain; none on
   an HQ-reserved node; ids after the last primary id; primary node list byte-equal to a run with `DepositsOff`).
2. `Deposits_Determinism` (two worlds same seed -> same hash; different seed -> different placement).
3. `ReedYard_OnWetland_Placed_Collects_FoodSpent` (site placed on Hills only; `RuleFits` false elsewhere; with food in its storage
   a person collects reed; food unit consumed, Hunger of the collector falls; without food `NotEnough`).
4. `Deposit_Regrows_Finite_DoesNot` and Geo-6 clean; Geo-2 still clean with deposits drained (TakeRaw books).
5. `GraniteMine_NeverTakesPrimaryStone` and `Stoneshelter_NeverTakesDeposit`.
6. `ScenarioBuilder` option `--deposits-demo` (or a test) places a reed yard and a coal mine in an HQ area and completes both (D22.6).
Updates: `CatalogueMechanicsTests` covers the restored recipes automatically. Fixture premises to rewrite (R116): `E1Tests`
E1b_FunMeans / E1b_Dispute ("a plank is the toy's input" -> a log, design 1132), `UN3bFurnishingTests` toy line,
`WP3Tests` toy from a carried log, `S2PhysicsTests.ByInputs_LogAndTwoStone_Axe` (`S2PhysicsTests.cs:121`) becomes
`ByInputs_LogAndStone_Hammer_ByIdAxe` (no design -> hammer; design 1069 -> axe). Keep `ByInputs_Mismatch_Refused` unchanged.

### 2.4 Risks (P2-1)
- Wetland hexes are all fresh water points (`World.cs:174-176`): fine (raw nodes and water points coexist on clay already).
- A reed yard needs a wetland hex inside an HQ area: some seeds have none -> reed then needs exchange/expansion (accepted by D22.4
  logic; record per-seed availability in the batch report).
- Hay loses a sink (reed recipe): check `Audits.SourceSink` (hay keeps HQ cost, mat, bedding, seed? -> no: seed recipe goes in P2-3).
- Heuristic: `CollectedOf[64]` ignores wares >= 72 (R120 D): reed/coal collection counters stay blind until commit D lands.

## 3. P2-4 Productive tools and worn slots (2-2.5 h) - recommended second

### 3.1 Tool bonus on every relevant effect kind
- `Resolver.Start` (`Resolver.cs:197-200`): compute the base first, then the tool:
  `ticks = Workstations.Duration(s, def, in c, def.Ticks); ticks = ToolTicks(book, def, ware, c.SourceLot, r.Cat, design-recipe, ticks);`
  Keep `Resolver.Duration(book,row,ware,lot)` as a wrapper (`ToolTicks(..., row.Ticks)`) for existing callers/tests.
- `ToolTicks`: over **all** effects of the row (not only `Effects[0]`), take the smallest permille among the tool's `ToolMul`
  entries whose `Effect` occurs in the row **and** whose `Target` is 0, the resolved target CatId (building/object), or the
  selected recipe id. Neutral today: no existing tool has a multiplier for a non-first effect, and no RecipeWork tool row exists.
- `ToolMul` (`CatalogueDefs.cs:79-86`): add `ushort Target` (ctor default 0). Catalogue `toolMultipliers[i].targets: [..]`
  (building ids, recipe ids, or omitted = any); the generator emits one `ToolMul` per target.
- Tool rows: the generator emits, for each multiplier with targets, a `Source Tool, SourceArg = tool` clone of the target
  building's EmptyHand row of that effect (same kind/cat/slot/reach/ticks/effects) when no such row exists. This replaces ~60
  hand-written rows; the existing `labour-tool` rows can stay. Audit: every multiplier has >= 1 tool row (already asserted).
- Planner: `CatalogueMeans.AddToolRow` (`CatalogueMeans.cs:248-258`) reads `Effects[0]`; make it take the first effect the tool
  speeds (min permille). No other brain change (planner support is a separate column).
- `RecipeDef.ToolBonus`: unused; recommend dropping it from the Model in this batch (or document "0 = unused"), so two tool
  concepts do not coexist.
- Optional P2-4b (45 min, default off): tool wear. Object `uses` in the catalogue -> `Goods.Produce` sets `Uses`; `Resolver.Complete`
  calls `Goods.Wear` on a Tool-row source lot whose multiplier applied. D25.19 counts replacement; without wear a tool's payback is
  infinite. Unique tools never merge, so `UnifiedGoods` merge rules (`UnifiedGoods.cs:70`) are unaffected.

### 3.2 Two worn slots (D25.15)
- `UnifiedNpc.Armed` (offensive lot, 0 none) next to `Equipped` (defensive) (`Records.cs:163-164`); hash in `AddToUN8` as
  `if (Armed != 0) { h.Add(0x41524D); h.Add(Armed); }` (neutral while unused). Save field public.
- `EquipHandler` (`EffectHandlers.E1.cs:58-82`): slot by object: `Defence > 0` or an Equip row with a channel -> `Equipped`;
  else `StrikeAttack > 0` -> `Armed`; else `NoInteraction`. A second item of the same slot replaces the first.
- `StrikeHandler.AttackOf` (`EffectHandlers.UN8a.cs:37-44`): empty hand + `Armed` lot still carried -> that lot's attack.
- One helper `Gear.Released(u, npc, lot)` clears either slot; replace the 7 `Equipped = 0` sites (section 1).
- Rows: add an `equip` Self row (Equip A -1, B 0) to bow 078, sling 079 now (and to every metal weapon in QW-C). Productive tools
  (axe, hammer, pick) get no Equip row: they stay tools (D25.15).

### 3.3 Rows (P2-4)
| row | recipe (workbook) | id | tool multiplier (lead) |
|---|---|---|---|
| OBJ-071 Wood tongs | carpenter 1 log -> 1 (shares inputs, by id) | 103 | RecipeWork 800, targets hearth 054, charcoal kiln 014, lime kiln 016, wood hardener 025 (+ pottery 056 in P2-2) |
| OBJ-005 Bread paddle | carpenter 1 log -> 1 | NextFree | RecipeWork 750, targets recipes 1029, 11029 |
| OBJ-109 Grinding stone | stone workshop 2 stone -> 1 (shares with memorial stone) | 118 | RecipeWork 500, target recipe 1110 (flour) |
| OBJ-100 Infusion pot (if P2-2 done) | - | 112 | RecipeWork 700, target recipe 1101 |

### 3.4 Tests (P2-4)
`P24ToolTests`: (1) RecipeWork with a tool row: duration = LabourTicks x permille (minimum 1), without tool = LabourTicks;
(2) target filter: wood tongs do not shorten carpentry, grinding stone shortens flour but not memorial stone; (3) multi-effect
row picks the best matching multiplier; (4) code-only commit: all D18 and legacy pins unchanged; (5) worn slots: shield + sword
both worn, strike with empty hand uses the sword's attack, a blow against the wearer loses the shield's defence, a second shield
replaces the first, dropping the sword clears `Armed`; (6) hash unchanged when no one arms. Update `Tool_ShortensItsRows`
(`CatalogueMechanicsTests.cs:228-246`) to use the effective duration (`Workstations.Duration` then tool) and drop `Ticks > 1`
for RecipeWork rows. Benefit record (D24-c): ticks saved per use x expected uses/day per tool, in the batch report.

### 3.5 Risks (P2-4)
Practice speed-up (`Practice.Duration`, `Resolver.cs:200`) still multiplies after the tool: order is base -> recipe -> tool ->
injury -> practice; keep it and say so. Generator-emitted rows shift InteractionBook order: `FrozenIndex` only special-cases the
hall/road rows (`Resolver.cs:269-279`), so all three D18 pins move in the catalogue commit (allowed, record).

## 4. P2-2 Containers, physical water, pottery chain (3 h)

### 4.1 Generic mechanic: water lives only in vessels
Model (lead default): water is an ordinary lot of `Ware.Water`; it may only exist inside vessel capacity. No per-lot "fill" state,
no new hashed state: the capacity is derived from what is carried.
- New `EffectKind.Fill = 22` (owner UN1, `EffectRegistry.cs:118-131`). Row declared on the vessel object: Target WaterPoint,
  targetCat OBJ-039, `Source Tool, SourceArg = the vessel`, effect `Fill A Water, B capacity per vessel unit`, 20 ticks. Handler
  (new `Interactions/EffectHandlers.P22.cs`): fresh point only; units = min(`Vessels.Room`, weight room); `Goods.Produce(carry,
  Water, units, keeps, ..., ProduceReason.Drawn)`, `SetSource(OriginSource.WaterPoint, point)`. Points stay infinite (springs,
  wells): the finiteness is the vessel and the trip.
- `Vessels` (new static, pure): `CapOf(book, ware)` = largest Fill B on that object's own rows; `Room(s, npc)` = sum over carried
  lots of `CapOf x Count` minus carried Water units.
- `PopulationModule.Room` (`PopulationModule.cs:186-194`): `if (w == Ware.Water && Unified.InteractionsOn(s)) n = min(n, Vessels.Room)`.
  Legacy never holds Water, so legacy pins cannot move. Every transfer into a carry (TAKE, hand-over, Fill) then respects vessels.
- Carried drinking/washing: extend `DrinkWashHandler` (`EffectHandlers.UN1.cs:64-95`): Target `Self` + carried Water source ->
  consume 1 unit (`Drunk` / `Washed`), same relief as at a point (the vessel's value is travel time, not a better drink). Target
  `Fixture` (a basin) -> consume 1 unit from the fixture's container bin. Rows on OBJ-039: `drink-carried`, `wash-carried`.
- No water outside a vessel: Motor `Drop` of Water pours it (`Consume`, new `ConsumeReason.Poured = 9`; the ledger hashes reasons
  8-15 only when non-zero, so neutral); dropping/handing over a vessel pours the excess; `DepositHandler` refuses Water into a bin
  unless the target is a container whose Deposit row names Water; `WorkInput` accepts Water (the station's vessel, consumed by
  its recipe). Death or estate spill: route through the same pour helper. New invariant **Water-1** in `UnifiedInvariants`: no
  Water lot on the ground or in a bin other than WorkIn, Container(Water) or a carry within vessel capacity.
- Recipes with water: nothing new - `WorkInput` + `Workstations.Run` consume it as `ProcessInput` (`Workstations.cs:110-136`).

### 4.2 Rows (P2-2)
| row | definition (workbook unless marked) | id | consumer / benefit |
|---|---|---|---|
| BLD-056 Pottery | 3 log + 2 clay, 300 labour, InSettlement, Workstation | - | makes the rows below |
| OBJ-064 Pottery | 2 clay + 1 log -> 1 | 14 | installable storage vessel (Install + Deposit any, cap 6; lead) ; input of potted/unusual plant (P2-3b), rattle alarm (P2-8) |
| OBJ-065 Brick | 2 clay + 1 charcoal -> 2 (same inputs as pot/basin: by id) | 9 | **OQ-2** construction sink (below) |
| OBJ-066 Building block | stone workshop 2 stone -> 1 (shares with memorial stone: by id) | 101 | **OQ-2** construction sink |
| OBJ-137 Water jug | 1 clay + 1 charcoal -> 1; Fill B 4; weight 2 | 136 | carry 4 drinks; recipes' water; fill basins |
| OBJ-104 Wash basin | 2 clay + 1 charcoal -> 1; fixture: Install, Deposit A Water B 6, wash row DrinkWash A1 on Fixture | 115 | wash at home (Hygiene) without a trip; uninstall needs it empty |
| OBJ-100 Infusion pot | 2 clay + 1 charcoal -> 1; Fill B 3 (a kettle); tool for 1101 in P2-4 | 112 | carries water; faster infusion |
| OBJ-039 Water | + drink-carried, wash-carried rows | 80 | Thirst/Hygiene from a vessel |
| water restored (D25.13, D25.16) | mortar 1017 `1 stone + 1 water + 1 charcoal`; 11017 `2 stone + 1 water + 1 charcoal -> 2`; bread 1029 `2 wheat + 1 water + 1 charcoal -> 2` (11029 flour: +1 water, recorded alternative); beer 1003 `2 wheat + 2 water -> 2`; infusion 1101 `1 water + 1 herbs + 1 charcoal`; leather 1067 `1 hide + 1 water` (log removed) | - | physical water accounting |
| + lime kiln coal recipe (if QW-A) | `2 stone + 1 water + 1 coal -> 2` (workbook) | - | coal consumer |

**OQ-2 (owner), lead default:** brick and building block become materials of the six collection shelters' L3 (today 20 log + 10
stone, 600 labour, from the catalogue): L3 = 20 log + 4 building block + 4 brick, **on-site labour 600 -> 300**. Recorded
benefit: half the site window (D26.1 progress expiry), labour moved to a workshop where tools apply. Without an owner yes, they
stay staged with this reason; pottery/jug/basin/pot do not depend on it.
Kitchen tools 023 and cooking grate 089 (in the P2-2 list) need iron: they move to QW-C.

### 4.3 Tests (P2-2)
`P22WaterTests`: Fill at fresh refused at salt; units capped by vessel and weight; drink-carried consumes exactly 1 and the ledger
`Drawn - Drunk - Washed - ProcessInput - Poured == held`; with no vessel TAKE of water is `NoRoom`; drop water -> poured, no
ground lot; drop the jug while full -> excess poured; basin: deposit fills container to 6, wash consumes 1, empty basin refuses;
a recipe with water runs and spends it; Water-1 clean across a 2-day unified run; a jug is not a well (5th drink without refill
refused). `CatalogueMechanicsTests` picks up all recipes; add a `Fill` and `DrinkWash`-on-Self/Fixture branch to
`Row_UseHasItsEffect` (`CatalogueMechanicsTests.cs:120+`) and remove DrinkWash from `CoveredElsewhere` (`:29`) for non-point rows.
Scenario: pottery placed and completed in an HQ area.

### 4.4 Risks (P2-2)
**Behaviour regression:** the heuristic cannot yet fill jugs; restoring water to mortar/bread/beer/infusion/leather stops those
chains autonomously (all at 0-few per seed today, PHASE2_REPORT T5). Acceptable under D22.7 (mechanical first) but record it, and
give the Make frame one minimal step (D25.1 allows): "input Water -> obtain via Fill at nearest fresh point with a carried vessel".
Leather loses its log input: check SourceSink for log (many sinks, fine). Three `2 clay + 1 charcoal` recipes and four
`2 stone` recipes at one station: selection by id only.

## 5. P2-3 Agriculture over days (3 h core + 1.5 h P2-3c)

### 5.1 Generic mechanic: crops (Field)
- `Capabilities.Field = 512` (`CatalogueDefs.cs:133-136`); `BuildingLevelDef.Plots` (byte, default 0; generator); `RecipeDef.GrowTicks`
  (int, default 0; generator). A recipe with GrowTicks > 0 at a Field building is a crop.
- State `CropRec { Building, Plot, Recipe, Planted, Ripe, Tends, LastTend }`, list `UnifiedState.Crops` sorted by (Building, Plot),
  new `UnifiedState.P23.cs`; hashed at the end of `AddToUN3` (`UnifiedState.UN3b.cs:80-88`) **only when non-empty**
  (marker + count + records). Public list -> saved; add a save/load round-trip case.
- Effects (owner UN3b, new `Interactions/EffectHandlers.P23.cs`):
  - `Plant = 23` (EmptyHand on the Field building): recipe chosen like RecipeWork (`Workstations.RecipeOf`), inputs from WorkIn;
    refuses `Full` (no free plot), `NotEnough`; duration = recipe LabourTicks (extend `Workstations.Duration` to Plant rows);
    Apply consumes inputs (`ProcessInput`), adds the crop with `Ripe = tick + GrowTicks`.
  - `Tend = 24` (EmptyHand): A = tends needed; the unripe crop with fewest tends whose `LastTend` is at least one day back
    (ties lowest plot) gets `Tends++`; nothing to tend -> `NoInteraction`.
  - `Harvest = 25` (EmptyHand or tool row): the ripe crop with the lowest Ripe; outputs to the output bin (`Full` if no room);
    seed outputs full, other outputs `count x (1 + min(Tends, need)) / (1 + need)` (floor, >= 1); `ProduceReason.Crafted`
    (or reserve 13 `Harvested`); crop removed.
  - Rot: in `DayRow` (`Allowance.cs:93-102`), a crop with `tick > Ripe + RotTicks` is removed (event `CropRotted`, D24 waste).
  Growth itself is pure elapsed time: no per-tick work, no labour (D25.12).
- Tuning `UN3.CropRotTicks = 2400`; tends needed is the row's A.

### 5.2 Rows (P2-3 core)
| row | change | consumer / benefit |
|---|---|---|
| BLD-064 Seed plot | Workstation -> `Collect, Storage`, `Terrain Fields`, CollectWare WheatSeed, deposit Regenerating "field seed plants" (cap 6, 2/day, foodPerUnits 4); recipe 1052 (2 hay -> 1) **removed** | first seed source, never hay |
| OBJ-052 Wheat seed | + collect row C BLD-064 | planting |
| BLD-033 Farm | `Field` (+Storage 12), `Terrain Fields`, L1 plots 4; recipe 1040 = **1 seed -> 3 wheat + 1 seed** (workbook), LabourTicks 60 (planting), GrowTicks 3600 (3 days); rows plant/tend(A 2)/harvest(120 ticks) + input | sustainable generations |
| OBJ-040 Wheat | unchanged outputs, now grown | flour, bread, beer |
| scythe 032, shovel 034 | tool multipliers Harvest 500 / Plant 600, target BLD-033 (made in QW-C) | farm time |

Benefit to record (D24): wheat per labour tick vs the bread chain, reliability (no forage depletion, no spoilage), rot losses.

### 5.3 P2-3c Upgrades by recipe level (1.5 h)
`RecipeDef.MinLevel` (generator, default 0) checked in `Workstations.CanRun` (`Workstations.cs:82-91`). Micro brewery 018 gets L2
(= brewery 028): strong beer OBJ-036 `3 wheat + 2 water -> 2` (Thirst; consumer meal); tavern 022 gets L2 (= inn 029): snack
OBJ-035 `1 bread + 1 beer + 1 cooked fish|meat -> 1`, and L3 (= big inn 027): meal OBJ-026 `1 bread + 1 strong beer + 1 cooked
fish|meat -> 1`. BLD-027/028/029 become aliases of those levels (as BLD-062, D25.11) - **OQ-3** (owner); upgrade costs are TBD in
the workbook, lead defaults needed. The same mechanic later serves ax workshop/war mill and deep mines.

### 5.4 Tests (P2-3)
`P23CropTests`: plant consumes the seed; harvest before Ripe `NotEnough`; at Ripe outputs exactly 3 wheat + 1 seed with 2 tends,
fewer with 0; rot after the window; nobody near the farm during growth and it still ripens; 4 plots then `Full`; two runs equal
hash; empty Crops -> code-only pins unchanged; seed plot only on fields; three generations from one wild seed reach >= 1 seed each
time. `CatalogueMechanicsTests`: exclude GrowTicks > 0 from `Recipe_InputsIn_OutputsOut` and add `CropCases` (plant, advance
ticks, tend, harvest). Scenario: farm and seed plot inside a fields-bearing HQ area.

### 5.5 Risks (P2-3)
Farm on fields hexes only: some HQ areas have none (geography, D25.5 class "no legal site"). Integer yield scaling must not create
seed (seed output never scaled up). The heuristic plans RecipeWork, not Plant/Tend/Harvest: autonomous wheat drops to 0 until a
minimal Make step exists (record; D25.1 permits a minimal step). P2-3b (cattle, gamekeeper, ranger, potted/unusual plant, fish
basin, living fish, water feature, bathing pool) needs living-stock/upkeep rules: separate ~3 h design, not here.

## 6. Quick wins in P2-5..P2-8 (existing mechanics, after the named tier)

| block | rows | mechanics used | prerequisite |
|---|---|---|---|
| QW-A (P2-6) | coal mine 040, coal 009; iron mine 043, iron ore 022; gold mine 041, gold ore 015; copper mine 060, copper ore 057; tin mine 065, tin ore 059; granite mine 042 | CollectRaw on Finite deposits, Terrain Mountain, food provisioning | P2-1 |
| QW-B (P2-6) | primitive forge 061 (3 stone + 2 clay) + iron 021 `1 ore + 1 charcoal`; smelting works 021 (1 blackwood + 1 stone + 1 mortar + 3 log + 2 reed) + iron `2 ore + 1 charcoal -> 2`, gold 014, copper 058, tin 060, bronze 061 `2 copper + 1 tin + 1 charcoal`, steel 062 `2 iron + 1 charcoal` | recipes | QW-A; gold needs a consumer in the same batch (helm smithy warhelm) |
| QW-C (P2-4/6/7) | metal workshop 017 (1 blackwood + 2 stone + 1 mortar + 1 log + 1 reed) + felling axe 010 (CollectRaw log 400), fire tongs 011 (RecipeWork 600 heated stations), fishing rod 013 (CollectRaw fish 600), hammer 018 (Labour 500, all sites), hunting spear 020 (RecipeWork 700 hunter's hut), kitchen tools 023 (RecipeWork 700 hearth/tavern), pick 028 (CollectRaw stone + ores 500), scythe 032, shovel 034 (after P2-3), sword 076, spear 077 (Strike + Armed), big shield 080, breastplate 082 (Equip defence); helm smithy 035 + helmet 019, helmet mask 025, warhelm 037; cooking grate 089 (forge 2 iron; tool target hearth) | recipes, ToolMul targets, Strike, Equip slots | P2-4 + QW-B |
| QW-D (P2-5) | warehouse 024 (workbook cost; Storage 80 + Shelter + Sleep) | existing capabilities | none (all materials active) |
| needs a small mechanic | deep/deeper mines 044-049 (per-level collect units, ~30 min, as L2/L3 of 040/041/043 aliases); ax workshop 026, war mill 030 + battle/sharp/broad/bronze/heavy/warriors axes (MinLevel from P2-3c) | - | P2-3c |
| **not** quick | market 036, ferry/ship/yards/port (transport, P2-5); sentry 009, tower 023, fortress 034, barracks 012, barrier 013, citadel 039 (only a Safety occupancy without defence/observation rules would be superficial); training stone 135, camp 037, arena 031; bow/sling ranged (P2-7); rattle alarm 096, fire warning 128, sun marker 099, tally/message token use (P2-8) | new mechanics | - |

Every QW row still needs D25.2 items: a SourceSink-clean use, a mechanics case, a recorded benefit (tool: ticks saved; armour:
damage taken; ore: chain to a used tool), and scenario placement for its buildings (one `ScenarioBuilder` option per batch that
places each new building in an HQ area and completes it).

## 7. Cross-cutting rules for the implementing agents

- Determinism: integers only; new rng streams are keyed forks (`deposit<cat>`, hex), never a shared sequential draw; every new list
  sorted by ids; no dictionaries in sim state; no `System.Math` in Brain (Min/Max in sim handlers follow existing usage).
- Neutrality: each new state field hashed only when non-default; legacy code paths touched only by Water/unified branches
  (`PopulationModule.Room`); run `C1|C3|F1Neutrality|M5Neutrality|SmokeParity` after each code-only commit.
- Catalogue tool changes (DepositDef, ToolMul.Target, generated tool rows, Plots, GrowTicks, MinLevel, new effect kinds in
  Importer notes and `Audits` "registered handler" list): one God.Catalogue commit per tier, `generate` byte-identical before the
  JSON edit (prove the generator change alone is neutral), then edit JSON.
- Recorded deviations to PHASE2_REPORT per batch: reed-yard recipe removed, seed-plot recipe removed, water on flour bread, pottery
  as storage vessel, brick/block sinks (OQ-2), upgrade aliases (OQ-3), operating food relief (OQ-1), era assignment.
- Neural encoding: Fill/Plant/Tend/Harvest are USE rows (Act v1 can express them); recipe-id choice and slot choice for granite
  stay heuristic-only -> add to the R116/R120 Phase 4 gap list.

## 8. Owner questions (defaults in force until answered)

- **OQ-1** Operating food of secondary extraction: food from the extractor's store is eaten by the collecting worker (default),
  or consumed without relief?
- **OQ-2** Brick and building block sinks: L3 shelters (4 block + 4 brick replacing 10 stone, site labour 600 -> 300) (default), or
  keep them staged until walls/warehouses?
- **OQ-3** Brewery/inn/big inn (and later ax workshop, war mill, deep mines) as levels of their base building with the workbook
  rows as aliases (default), or separate designs?
- **OQ-4** Era of metal goods: iron and steel goods historical 256+, bronze-age goods prehistoric (default)?
