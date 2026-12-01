# D23 design study: roads, Catan costs, cities, production (read-only, Opus, 1 Dec). Paths under wt-lrs.

## 1. What exists
- **Coarse edges:** `BoardTopology` has hex edges between corners. The API is `HexEdgeBetween` (392), `HexEdgeCornerA/B` (386/389), `CornerHexEdges` (383), `CornerNeighbours` (380), `CornerDistance` (409) and `FindCornerPath` (419). Hex edges are also split into 3 Widelands segments (44); the unified sim does not use these.
- **Legacy roads:** `TerritoryState.Road{Id, Faction, FlagA, FlagB, int[] Nodes}` (TerritoryState.cs:43-52), `Roads` (110), and `NodeRoad[]` on interior nodes (115).
  - `TerritoryRules.CheckRoad/DoBuildRoad` (278/311) need flags, free nodes and medium halos. Legacy only.
  - The private `AddRoad` (255) does `Id = t.NextId++` and sets NodeRoad on interior nodes.
  - Roads are hashed in `TerritorySystems.Hash` (103: id, faction, nodes). Hq.Citadel is hashed too (105).
  - In unified games the territory, economy and military modules are not installed (GodSim.cs:135-151), so nothing else reads `Roads` there. The road users are AiBrain, Economy, MilitaryRules:26, FactionKnowledgeView:170 and Tutorial, and all of them are legacy-only.
- **Road movement:** legacy Civ `Work.cs:364-369` and the view `NpcLayer.cs:226` use `NodeRoad` with Population.RoadStepTicks.
  - Unified `UN2Tuning.RoadStepTicks = 4` already exists (UnifiedTuning.UN2.cs:10, "once UB1 lands roads"). It is unused, because `Motor.Step` (Steps.cs:61-67) always takes `StepTicks` 6.
  - The brain's `Navigate` (HeuristicPolicy.cs:1423-1465) is an unweighted BFS over its own map.
- **BLD-063 Road** (catalogue.json:14237) is `staged`: cost "TBD", it has no `def`, and "improves walking". `PlacementRule.Road` exists, and `Sites.SiteStatus` returns `Disabled` for it (Sites.cs:62). The row is usable once it gets a def.
- **Lattice mapping.** A hex edge is 60 m = 12 steps (NodeGrid.cs:34). Corner nodes are exact (`CornerNode`, 141). In the Eisenstein lattice, every vector of norm 144 is 12 times a unit, so each hex edge is a straight run of 13 nodes along one lattice direction:
  - 11 interior nodes, which belong to that edge only;
  - an integer midpoint node, `((iA+iB)/2, (jA+jB)/2)`.

  A coastal edge (land/sea) is land, because sea hexes own no nodes (NodeGrid.cs:88). An edge between two sea hexes is water.
- **Decision.** Use one representation: a completed road is a legacy `Road` record with `FlagA = FlagB = 0` and `Nodes` = the 13 edge nodes, and its edge is derived from the end corners. There is no new road class and no flag. The legacy code paths stay untouched, so legacy stays byte-identical.

## 2. Road mechanic
New file `Assets/God/Sim/Unified/Construction/RoadRules.cs`, unified only and active with `HqRules.On`:
- **Geometry.** A per-grid cached table maps each interior node to its hex edge and each edge to its midpoint and 13 nodes. It is built from `HexEdgeCornerA/B` and `CornerNode`.
- **Network(s, f)**, the set of reachable corners.
  - Seeds: the corners of f's *completed* HQs.
  - BFS across f's completed roads in ascending id order.
  - A corner holding another faction's HQ or HQ site can be reached but not passed (Catan blocking).
  - Cheap: at most a few hundred roads.
- **RoadStatus(s, f, node)**, used by SiteStatus for `PlacementRule.Road`:
  - The node must be an interior node of edge e (else BadSite). All 13 nodes must be land and walkable (BadSite).
  - There must be no completed road and no road site on e. A road site is found by scanning `u.Sites` for a Road design on e's midpoint (Occupied).
  - No Building or Site footprint may stand on an interior node (Occupied). Raw nodes, water points and forage on edge nodes are allowed: a road is walked over, not built on.
  - **Connection:** an end corner must be in Network(f) and must not hold a foreign HQ or HQ site. Otherwise BadSite (a new `NotConnected` status if one is cheap).
  - Only *completed* HQs and roads connect. HQ sites and road sites do not, so unfinished infrastructure gives nothing and no long chains of road sites can pile up.
- **Placement.** The PlaceSite target may be any interior node, so reach is checked there. `Sites.Place` (89) stores the site at e's midpoint, the canonical site node. The site carries `Faction`.
- **Completion.** `TryComplete` (195), when the design's placement is Road:
  - calls a new `TerritoryRules.AddEdgeRoad(s, f, cornerA, cornerB, nodes)`, a copy of AddRoad with no flags (new code; the legacy paths are unchanged);
  - creates no unified Building, so nothing blocks passability;
  - emits the existing `RoadBuilt` event and SiteCompleted with Building 0.
- **Expiry.** `HqRules.ExpireSites` (HqRules.cs:105-126) also expires L1 road sites after the same `HqSiteExpireDays`.
- **Movement bonus.** In `Motor.Step` (Steps.cs:63): `ticks = RoadRules.SameRoad(t, npc.Node, to) ? UN2.RoadStepTicks : UN2.StepTicks`, and the drag permille then applies as today.
  - SameRoad is true when NodeRoad of the two nodes is the same non-zero id, or one node is interior and the other is that road's end node.
  - Integer and deterministic, and only with HqMode 1.
  - FinishStep is unchanged.
  - The hall footprint on a corner node is impassable, so people walk round it at normal cost.
  - The brain's BFS stays unweighted; road-aware path cost is Phase 3.
- **Corridor extension.** `HqRules.InArea` (HqRules.cs:72) becomes: inside a completed own HQ circle, with the radius taken per HQ (city 10, otherwise 6), **or** `InCircle(edgeNode, node, w)` for some node of a completed own road.
  - **w = 2** (`D20.RoadCorridor`). At w=2 the Euclidean and hex-distance tests coincide.
  - Five lanes along each edge (the road and 2 on each side) give room for a shelter beside the road and collection reach 2 into both bordering hexes.
  - It never reaches the next vertex's reserved ring.
  - Larger values would make roads cheap territory.
  - Leave `TerritoryState.InDevArea` untouched; HqRules does its own loop. Cache per faction keyed on (Roads.Count, Hqs completed count) if profiling demands it.
- **Building on road nodes.** With HqMode 1, SiteStatus refuses any non-road L1 site whose node has `NodeRoad != 0` or is an interior node of a road site (Occupied).

## 3. HQ changes
- **Catalogue BLD-001 L1:** Log 1, Clay 1, Sheep 1, Hay 1, labour 600 (provisional; was 8 Log, 4 Stone, 1200).
  - Add `contribute-clay/-sheep/-hay` rows. Keep `contribute-stone` for L2.
  - New rows get frozen indices after all existing rows (`CatalogueRefConverter` / `InteractionBook.FrozenIndex` / `UnifiedNpc.ActionRowKey`, the D20 precedent). Without that, the `--hq 0` hash moves.
- **Sheep can be contributed.** `ContributeHandler` (Sites.cs:298-334) takes any carried lot whose ware matches the row's A. A led sheep is a carried lot: Herd puts it in Carry with empty hands (Effects.UN3b.cs:182; `UnifiedGoods.Led`, :15). `Goods.Move` into the site bin and `Consume(Built)` are generic.
  - Risk: a unique live animal consumed as a building material. This needs one mechanical test: herd, then contribute, then complete. Check the origin table follows the lot, and nothing assumes animals in a Site bin.
- **Radius.** `D20Tuning.HqDevRadius` default 10 becomes **6**. Add `CityDevRadius = 10`.
- **HQ legality.** `HqRules.VertexStatus` (HqRules.cs:62) additionally needs the corner in Network(placer faction), so SiteStatus must pass the faction for Settlement too. The distance rule (`HqNearCorner`) is unchanged, and so is coastal legality (`LegalVertex` already accepts 1-3 land).
- **Consequence:** a new HQ is at least 2 road edges away, so one expansion costs at least 3 Log, 3 Clay, 1 Sheep and 1 Hay.
- **Brain.** Minimal step, Slice 3, reachability only:
  - (a) A percept layer of road edges seen (faction plus completed flag, marked on the person's map as it sees the interior nodes).
  - (b) `RoadNetBelief(f)`: BFS over remembered own roads from remembered own halls.
  - (c) `ChooseHqVertex` (Found.cs:252) keeps candidates whose corner path (`topo.FindCornerPath`) from a believed network corner is at most 3 edges, and subtracts 2 x the edges missing.
  - (d) `PlanFound` (163): if the vertex is not believed connected, `PlanBuild(BLD-063, anchor = midpoint of the next missing edge)`, else `PlanBuild(hall, vertex)`. SiteNear for the Road rule accepts only that edge's interior nodes.
  - (e) `InDevBelief` (209) adds remembered own roads at w and the city radius once the hall level is perceivable.
  - Until Slice 3 lands, founding is refused at every vertex, so wilderness expansion is 0. State this in the hand-over.

## 4. City upgrade
- **BLD-001 L2** through the existing S2 upgrade path (`UpgradeStatus`/`PlaceUpgrade`/`TryComplete` upgrade branch, Sites.cs:121-152, 216-221).
  - Materials Hay 2 and Stone 3, labour 900. Storage 40 → 80, sleep 12 → 20, fixtures 15 → 20 (all provisional).
  - Add a `place` row with B=2.
  - `UpgradeStatus` returns Disabled for the hall unless HqMode 1, so `--hq 0` brains never upgrade it.
- **Completion.** In the upgrade branch, if `b.Hq != 0`, set `TerritoryState.HqOf(b.Hq).Citadel = true`.
  - This reuses the legacy city flag: it is one field, already hashed, and inert in unified games.
  - Area radius = Citadel ? CityDevRadius : HqDevRadius.
  - Accommodation and storage come from the level row (`Buildings.SetLevel`).
- **Production x2:** the HQ's weight in the roll becomes 2 (section 5).

## 5. Production accounting
- **Today** (World/Allowance.cs):
  - Every 60 ticks the roll grants each hex whose number matches `AllowancePerRoll` 6 (Sheep 2) into `Pending`, capped at 30 with the rest wasted (45-64). This happens whether or not anyone lives there.
  - `Materialise` (66-85) moves 1 unit every 30 ticks to the hex's emptiest raw node (cap 12).
  - Only `World.TakeRaw` lowers stock, through `CollectRawHandler` (Effects.UN3b.cs:190-208).
  - `CollectionGate` needs an operational matching shelter within CollectRadius and reserves its storage. The D18 tool yield takes the extra out of the same node stock (202).
  - So **extractors create nothing**: they are access plus a throughput limit. The legacy `Territory.Piles`/DiceSystem is inert in unified games.
  - The inconsistency is that settlements and cities play no part in production. That is the D23.5 gap.
- **Rule (HqMode 1):**
  - For each rolled hex, `w = Σ` over completed HQs with the hex in `VertexHexes(hq.Corner)`: 1 for a settlement, 2 for a city. HQ sites count 0.
  - If w > 0, the grant is `AllowancePerRoll × w` (Sheep: `SheepAllowancePerRoll × w`). Otherwise it is `D20.WildAllowancePerRoll` 2 (Sheep 1).
  - Materialise and the cap are unchanged. A hex next to one settlement keeps today's 6, a city hex gets 12 (x2), and wild hexes get 1/3.
  - The grant is hex stock, not faction property (D20.6): anyone with a shelter can collect it.
  - Extractors only raise throughput.
  - Add counters for issued per hex weight.

## 6. Bootstrapping
- **A structural fact, not a sample.**
  - A start HQ touches 3 hexes, so it touches at most 3 raw types. HQ plus roads need 4 (Log, Clay, Sheep, Hay).
  - So **0 of the 120 start HQs** (20 seeds x 6 tribes) can expand from their own hexes. Mountain, Desert and Sea hexes make it worse.
- **Measure:** `god-train hq-geometry --d23` (extending HqGeometry.cs; read-only, as in D20 item 7). Per seed and start HQ, report:
  - (a) {Log, Clay, Sheep, Hay} from its own hexes;
  - (b) the same wares with a legal extractor site inside the r=6 area;
  - (c) the extra wares reachable after 1 and after 2 own road edges, through the corridor (w=2) with a legal site within CollectRadius;
  - (d) whether a legal vertex at corner distance 2 is connectable, and the union of wares once it stands;
  - (e) the minimal number of road edges to cover all 4.

  Summary across the 120 start HQs: (a) 0; the counts for (b) to (e); and the share whose missing ware sits in another faction's area within 2 to 3 corners (exchange partners).
- **Live check:** W 30 d on seeds 900001-900008 with counters for road sites placed/completed, HQs completed, and the source of each HQ material (collected, withdrawn, handed over).
- **Routes that exist today:**
  - Exchange: UN7 gesture, hold-out and HandOver (`Unified.ExchangeOn`, Motor/Take.cs).
  - Acquisition: TAKE Withdraw from any bin, including another faction's hall (D20.6), and Grab from people who are asleep or dead.
  - Expansion along the corridors into a 4th hex.
  - Herding a sheep requires a shepherd's shelter (BLD-052) in one's own area (Herd c = BLD-052).
- **Minimal endowment that keeps scarcity:** `D20.StartEndowMissing` (default 0).
  - At `StartHalls` (HqRules.cs:79), put into each start hall's bin the wares for exactly one expansion (2 roads plus an HQ: Log 3, Clay 3, Sheep 1, Hay 1), restricted to the types its own hexes do *not* produce. Use `Goods.Produce` with the UN5 endowment reason so the G6 ledger records it.
  - This is one-shot: the second expansion again needs exchange or the new HQ's hexes. Turn it on only if the W check shows fewer than about half the factions complete an HQ by day 60.

## 7. Developed scenarios
- **Roads:**
  - CornerSearch groups are already linked by corner distance 2 through a middle corner (CornerSearch.cs:179). Add an edge-land predicate to the link: both edges have 13 land nodes and the middle corner node is land.
  - The builder (ScenarioBuilder.Apply, after the halls at 175-192) builds a spanning tree of each group's links: BFS from the lowest corner, ascending.
  - That gives 4 links = 8 edges per faction (48 for dev:6), made through `RoadRules.Status` and then `AddEdgeRoad`, before any extractor or building.
  - The middle corners stay free under the distance rule, so the network is connected by construction.
- **Placement:**
  - Line 217 changes from `g.InCircle(x.Hall, n, hr)` to `HqRules.InArea(s, f, n)` plus "nearest own hall is x" (corridor nodes go to the nearest settlement).
  - `PlaceInside` (319) gets the same change. SiteStatus already refuses road nodes.
- **Room at r=6:**
  - D20 numbers for r=6: greedy room median 28 (worst 0), capacity min 13, 17/30 HQs at 30 or more, 2 extractors per hex in only 56%.
  - 15 buildings is about 14 placements beyond the hall, so the weakest vertices fail without help.
  - Estimate per link: about 12 steps of road outside both r=6 circles, times 4 lanes, gives about 48 corridor nodes, or about 15 greedy sites per link and about 60 per faction. Measure it, don't assume it.
- **Cities:** 1 per faction, the group corner with the most tree links (ties: the most room, then the lowest corner). It is created at L2 with Citadel set, radius 10, and min capacity 34 at r=10.
  - It takes overflow: if a settlement is short of 15, the builder places the remainder in the city or the corridors and reports it, never silently.
- **scenario-check must verify** (ScenarioCheck.cs, plus the JSON):
  - fits 30/30 on 20/20 seeds;
  - 8 completed road edges per faction;
  - every own HQ is in Network(f), BFS from any one reaches all 5, and no road touches a foreign HQ corner;
  - every road edge passes RoadStatus at its creation time;
  - 1 city per faction (Citadel, L2);
  - 0 buildings outside the faction area and 0 on road interior nodes;
  - buildings per settlement (min, mean, how many short of 15) and the corridor share;
  - extractors per productive hex: mean, =2, =1, =0;
  - adult founders 450;
  - no HQ, road or building illegal under SiteStatus.

## 8. Slices
- **Slice 1 (Opus, about 2.5 h, this run):**
  - Tuning: HqDevRadius 6, CityDevRadius 10, RoadCorridor 2, WildAllowance 2/1, StartEndowMissing 0 (20 min).
  - Catalogue: BLD-063 def (placement Road; L1 Log 1, Clay 1, labour 120; rows place, contribute-log/-clay, labour, labour-tool) and BLD-001 L1 costs plus 3 contribute rows; frozen indices; regenerate (30 min).
  - RoadRules, AddEdgeRoad, SiteStatus/Place/TryComplete/ExpireSites, HQ connection rule, InArea corridor, road-node refusal (50 min).
  - The Motor road ticks (10 min).
  - Scenario roads and placement through InArea (30 min).
  - Tests and pins (30 min).
  - If time is short, the motor bonus and expiry can slip, the connection rule and the scenario roads cannot.
- **Slice 2 (Sonnet, about 1.5 h):**
  - BLD-001 L2, Citadel, CityDevRadius in InArea.
  - The roll weights in `Roll`.
  - Scenario cities and overflow.
  - Full scenario-check on 20 seeds.
  - `hq-geometry --d23` bootstrap metrics.
- **Slice 3 (Opus, about 2 h):** brain road percept, network belief, PlanFound road step, corridor/city in InDevBelief, and a founding fixture: road, road, HQ.
- **Slice 4 (Sonnet, about 1.5 h):** W 30 d and 120 d with endowment off/on, dev:6 30 d, D20_HQ.md / ROW_STATUS update, recordings.
- **Phase 3:** road-weighted pathing, investment in roads and cities, endowment tuning.
- **Tests to add (D23Tests):**
  (1) every hex edge is a straight 12-step lattice run, interior nodes unique, midpoint lookup; (2) road legality: own completed HQ corner / own completed road yes, own HQ site / own road site / disconnected no, foreign HQ corner blocks, existing road or site Occupied, sea-sea edge BadSite, building on an interior node Occupied; (3) Log + Clay + labour gives a Road record (13 nodes, faction, NodeRoad interior) and no unified Building, missing materials give none; (4) step ticks 4 on a completed road, 6 beside it or on a road site, haul permille still applies; (5) corridor: distance 2 legal, 3 not, foreign road nothing, road node refused; (6) HQ 2 edges away legal with 2 completed roads, not with 1 or with road sites, distance rule holds, 1L+2S legal with a road; (7) hall completes from Log, Clay, a herded sheep and Hay (sheep consumed Built); (8) radius 6 in, 7 out; (9, Slice 2) L2 gives Citadel, radius 10, storage, sleep, and is Disabled with HqMode 0; (10, Slice 2) roll wild 2 / settlement 6 / city 12 / HQ site 2, sheep 1/2/4; (11) road site expiry; (12) dev:6 on 3 seeds: 30 HQs, 48 roads, connected, 0 buildings outside areas or on roads (6 cities after Slice 2).
- **Pins:**
  - Unified default `D18Tests.PinnedDefault2dValue` 808eaec4b3a34c40 moves (also used in D19ScenarioTests:28 and D19Tests:54). Record the new value in D20_HQ.md / D23.
  - `--hq 0` ff9992cef4c0a7ba must hold (frozen indices, hall L2 gated). OldDefault 6e77f230fca02912 holds.
  - D20Tests: the HQ completion unit counts (40) and radius 10 assumptions move. Catalogue_Tests goes from 192 rows to about 200. ROW_STATUS changes BLD-063 from staged to implemented. Check UN6Golden.
  - Legacy guards stay unchanged: F1/M5 Neutrality, Demog*, M4LifeCycle, FloatingPointStability, Rng.

## 9. Risks
- Founding is impossible between Slice 1 and Slice 3. W gates S5 and S6 will drop; that is known and not a regression to chase.
- r=6 room may not reach 15 per settlement on weak vertices even with corridors. Overflow to the city must be reported, never hidden (D23.8).
- The catalogue's generic mechanics and SourceSink tests assume a Building on completion; BLD-063 needs a Road branch. Consumers of SiteCompleted with Building 0 must be checked (brain, observers, telemetry).
- Sheep as a site material: a living unique lot in a Site bin, its spoil/age handling and its origin record.
- The road-node refusal and roads crossing raw, water or forage nodes on hex borders: walkability is unchanged, but extractor sites near borders shrink.
- Changing the HqDevRadius default changes the meaning of saved HqMode 1 states. D20 runs at r=10 can no longer be reproduced without an explicit `HqDevRadius 10`.
- Wild allowance 2 starves remote hexes. Raw stock away from HQs depletes, which is intended pressure but changes W survival.
- InArea gets heavier (a loop over roads); cache if Brain_Budget or run time regresses.
- The legacy `Hq.Citadel` meaning (VP, health) is reused. That is safe because the military and factions modules are not installed in unified games.

**Provisional tuning:** road Log 1 + Clay 1 + labour 120; HQ Log 1 + Clay 1 + Sheep 1 + Hay 1 + labour 600; city Hay 2 + Stone 3 + labour 900 (storage 80, sleep 20, fixtures 20); HqDevRadius 6, CityDevRadius 10, RoadCorridor w=2; RoadStepTicks 4 against StepTicks 6; roll weights settlement 1 / city 2, WildAllowancePerRoll 2 (sheep 1); road and HQ site expiry 4 days; StartEndowMissing 0, or one expansion of the missing types (3 Log, 3 Clay, 1 Sheep, 1 Hay); 1 city per faction in scenarios.
