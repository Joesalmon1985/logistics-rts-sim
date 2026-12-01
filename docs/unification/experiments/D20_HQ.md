# D20 geometry

Tool: `god-train hq-geometry --seeds 900001-900020 --radii 6,8,9,10,11,12 [--json f]` (DotNet/God.Train/Scenario/HqGeometry.cs). Read-only, nothing stepped, 6 primitive tribes, 20 seeds, about 9 s. Raw output: `out/d20geo/hq_geometry.txt` (not committed). Cells are median over seeds (min over seeds).

Definitions. Legal vertex: exactly 3 hexes, 1-3 land. Corner node "free": land, no building/site/forage/raw on it, water point ignored (it can be cleared, as the D19 builder does); "strict" also forbids a water point. Development area: nodes with di²+di·dj+dj² <= r². Extractor site: Coast/Terrain rule (World.RuleFits), Sites.SiteStatus occupancy, inside the area, within CollectRadius of a raw node of that hex; the HQ node and its 6 neighbours are reserved. "wc" = water points cleared (what the scenario does). "rx" = vertex relaxed to any land corner node (raw/forage on the node would have to be cleared or relocated).

## Vertices and HQ count (independent of r)

| item | median (min) |
|---|---|
| 1. legal vertices 3L / 2L+1S / 1L+2S, topological | 42 / 16 / 22 (all seeds) |
| corner node free, water point clearable | 41.5 (39) / 10 (8) / 7 (4) |
| corner node strict (no water point) | 34.5 (32) / 0 / 1 : coastal corners almost always carry a salt water point |
| corner nodes holding a raw node / forage place / water point | 10 (7) / 10.5 (6) / 43.5 (39) |
| 2. max HQs, free vertices: greedy / exact | 31 (29) / 32 (30) |
| max HQs, relaxed vertices (80 land corners): exact | 40 (40) |
| max HQs with the 6 start HQs kept (exact) | 22 (19) |

## Per radius (items 3-7)

| r | circle land nodes | greedy room | >=2 sites per (vertex, productive hex), strict / water cleared | no raw within r+2 | overlap, corner dist 2 / 3 (land nodes) |
|---|---|---|---|---|---|
| 6 | 127 | 28 (worst 0) | 36% / 54% | 36% | 0 / 0 |
| 8 | 225 | 51 | 51% / 73% | 20% | 0 / 0 |
| 9 | 281 | 62 | 56% / 80% | 14% | 0 / 0 |
| 10 | 343 | 74 | 61% / 86% | 9% | 0 / 0 |
| 11 | 411 | 91 | 66% / 91% | 6% | 0 / 0 |
| 12 | 485 | 105 | 69% / 95% | 3% | 13 (3.8%) / 0 |

Fresh water: median 1 point in the circle from r=8 (0.8 at r=6); the nearest fresh point has median distance 6.3 but worst vertex 23.5 (18 on the best seed), so some corners have none within any tested radius.

dev:6 layout (30 HQs via CornerSearch.Choose, start HQs removed first as in design f). Fits = 30/30 placed; ext = extractors per productive hex (cap 2, first-come claim across all 30 areas, water cleared); capacity = hall + extractors + greedy free room (target >= 30); contested = land nodes lying in two or more of the 30 areas.

| r | fits strict / wc / rx | ext mean (wc) | hexes with 2 (wc / rx) | HQs with capacity >= 30 (rx) | capacity min (rx) | contested nodes (rx), cross-faction |
|---|---|---|---|---|---|---|
| 6 | 11 / 15 / 20 of 20 | 1.2 | 56% / 58% | 17 of 30 | 13 | 0 |
| 8 | 11 / 14 / 20 | 1.5 | 73% / 75% | 23 | 23 | 0 |
| 9 | 11 / 14 / 20 | 1.6 | 79% / 82% | 27 | 28 | 0 |
| 10 | 11 / 14 / 20 | 1.8 | 87% / 89% | 30 | 34 | 0 |
| 11 | 11 / 14 / 20 | 1.8 | 91% / 93% | 30 | 40 | 112 (about 2% of an area), 52 cross-faction |
| 12 | 11 / 14 / 20 | 1.9 | 95% / 96% | 30 | 48 | 820 (about 15% of an area), 398 cross-faction |

Item 7, the 6 primitive start HQs in their single area (strict): groups with >=2 sites 6.5/16 at r=6, 9/16 at r=8, 11/16 at r=10, 12/16 at r=11; HQs with every adjoining productive hex served at all: 0.5/6 at r=6, 3/6 at r=10, 3/6 at r=12 (the start HQs were picked by StartCorners, which ignores raw layout). Room median 36 / 63 / 93 / 112 at r=6/8/10/11.

## Recommendation: HqDevRadius = 10

- Overlap: areas of HQs at corner distance 2 (20.8 steps apart) do not touch for r <= 10; r=11 first touches (about 2% of an area, cross-faction contested nodes), r=12 contests about 15% of every area. Choose 10 to keep areas disjoint, or 11 if shared edge nodes are wanted.
- Room: r=10 gives every HQ of the 30-HQ layout capacity >= 30 on all 20 seeds (min 34); r=9 leaves 3 of 30 HQs short and r=8 7 of 30. r=6 cannot reach 30 buildings (median capacity 32, 17/30 HQs, min 13).
- Extractors: 2 per productive hex is feasible in 87% of hexes at r=10 (mean 1.8) against 73% at r=8 and 56% at r=6. The gap to 100% is geometric: 9% of (vertex, hex) pairs have no raw node within r+2 at all, and strict sites (before water clearing) fall to 61%. Going to r=12 buys only 8 points more and costs the overlap.
- Coast: coastal vertices need their salt water point cleared to be legal; without clearing, 2L+1S and 1L+2S vertices nearly vanish (0 and 1 per seed).
- Cost of larger r: hall radius and walking distances grow (r=10 is about 50 m from a corner node to the edge); nothing in the sim constrains this.

## Legality of a 30-HQ dev:6 layout at r=10

- **20/20 only if vertices relax**: with the vertex rule "any 1-3 land corner node, features on the node cleared or relocated" the layout fits 30/30 on 20/20 seeds at every radius (candidates need >=2 resources and room >= 8, no HQ may touch an own or other HQ corner). In these layouts 4-8 of the 30 chosen corner nodes (median 7) sit on a raw node or forage place that the scenario must move or remove.
- **Strict vertices (corner node free of buildings, raw and forage; water point cleared): 14/20.** Without clearing water points: 11/20. The failures are a shortage of non-adjacent free corners: the exact maximum is 32 (min 30) HQs in total, with no connectivity or resource constraint, so 30 connected groups of 5 is borderline.
- So the owner's 30/30 on 20/20 seeds is not met by strict vertices. It needs StartD20 to clear raw nodes/forage places/water points on chosen corner nodes (or the experiment's generator to avoid and re-place them). The distance rule itself leaves enough corners (relaxed exact maximum 40, owner estimate 39-40 matches).
- Start HQs: keeping the 6 legacy start HQs would cut the maximum to 22 (19), so for dev:6 they must be removed first (design f).

## Caveats

- Sites are per-vertex or first-come greedy; the real builder or brain may do better or worse. The first-come claim favours earlier HQs.
- Capacity counts greedy non-adjacent free nodes (Sites.SiteStatus rule), so it ignores roads, housing size and walkability beyond Index.Walkable.
- Candidate filter (Resources >= 2, Room >= 8) is the D19 one; it could be dropped for D20 vertices.
- Hq nodes are not yet buildings in this state, so the HQ's own raw/water neighbours were not cleared in the room counts (only the node and its 6 neighbours are reserved).

# D20 implementation (Phase 1, 1 Dec 2026)

Commits:
- 58ae6b7 (P1 sim core)
- 6837ee8 (P2 catalogue)
- 380c47f (P3 brain)
- 3f2a48d (P4 scenario)
- 1d43603 (P5 pins)

Spec: D20, R110, and the design study (sections a-g). Raw outputs are in `out/d20/` (not committed).

## What is in the sim

### Switch
`Unification.D20` is a new tuning block that is omitted when it holds its defaults, so every older run and save hashes as before. It has three fields:
- `HqMode`: 0 is the sim default.
- `HqDevRadius`: 10 (R110).
- `HqSiteExpireDays`: 4, a lead default awaiting owner confirmation.

The heuristic runner sets `HqMode 1` by default; `--hq 0` reproduces the previous default.

### One authoritative system
The HQ is the existing `TerritoryState.Hq` record. `HqRules` (unified only) defines:
- **Legal vertex:** exactly 3 hexes, 1-3 of them land, with the corner node on land.
- **Distance rule:** `HqNearCorner` over every HQ and HQ site of every faction.
- **Development area:** a circle of `HqDevRadius` around a *completed* HQ of the faction (`TerritoryState.InDevArea`).

Unified HQs carry no flag (`AddHqNoFlag`). The flag nodes of 1L+2S vertices lie in the sea, and the unified world has no roads. The invariant accepts a flagless HQ.

### The HQ is BLD-001 (communal hall)
- Its placement rule is `Settlement`.
- Its L1 cost is 8 Log + 4 Stone + 1200 labour ticks. This is a lead default and an assumption to confirm.
- It has place, contribute and labour rows.
- `PlaceSite` on a free legal vertex opens an unfinished HQ record (`ConstructionSite.Hq`). An unfinished HQ gives no area.
- On completion, `CompleteHq` runs and the hall is bound to the HQ (`Building.Hq`). The area opens.
- At game start, each completed start HQ gets a hall bound to it (`StartUN5`).

### Placement
`Sites.SiteStatus(s, design, node, faction)` applies with HqMode 1:
- Every level-1 site other than Settlement must lie in a completed area of the placer's faction. `InSettlement` means that area.
- Upgrades are legal anywhere.
- A negative faction skips the area check. Only actor-free audits use that.

### Affiliation is not ownership
- `Building.Faction`, `ConstructionSite.Faction` and `Building.Hq` are hashed only when set.
- Nothing checks them for access, contribution, labour, storage or use.
- There is no capture.

### World generation (R110)
With HqMode 1, no raw node, forage place or water point sits on a legal vertex node or its 6 neighbours. Those features are drawn from the other nodes of the same hex, using the same seeded streams.

### Stale HQ sites
Once a day, an unfinished HQ site that has received no labour or material for 4 days is removed:
- its bin spills on the ground;
- its HQ record goes, which frees the vertex.

### Perception
The affiliation of a building or site is visible in the percept struct (`EntityFaction`). Obs v1 is unchanged.

### Hash neutrality of the catalogue change
The five new hall rows would renumber every later interaction row, and those row numbers enter the mind and motor hashes. To prevent that, the new rows get frozen numbers after all older rows (`CatalogueRefConverter`, `InteractionBook.FrozenIndex`, `UnifiedNpc.ActionRowKey`).

Without this, `--hq 0` behaved identically (every counter equal) but produced a different hash.

## The brain (heuristic, no omniscience)

### Area belief
`InDevBelief` is true inside a remembered completed hall of the person's own faction. Faction comes from the affiliation the person saw.
- Every ordinary placement needs this belief.
- The settlement anchor is the own HQ the person lives at.
- Extractor anchors are only raw nodes near an own area.

### Founding
Founding is still driven by S6 crowding. It now chooses an HQ vertex instead of a frontier shelter:
1. Join an own-faction HQ site the person has seen.
2. Otherwise, take the best seen legal vertex clear of remembered halls and hall sites. The score counts:
   - distinct raw wares within r+2, weighted more for wares that no own area covers;
   - forage and fresh water;
   - minus the walk;
   - minus other factions' halls.
3. Then `PlanFound` calls `PlanBuild(hall, vertex)`.

If a placement is refused at the vertex (because of an HQ the person had not seen), the vertex is dropped at once. The founder counts as settled once its own hall stands complete. The hall is never an investment goal or a station.

The vertex rule uses island geometry (which corners are legal vertices), as terrain does. Other halls are known only by sight.

## Pins

- Unified default (`D18Tests.PinnedDefault2dValue`): `ff9992cef4c0a7ba` -> **`808eaec4b3a34c40`**. This is the single re-pin.
- `--hq 0` reproduces `ff9992cef4c0a7ba` (`PinnedPreHq2dValue`, D20Tests).
- `OldDefault()` still reproduces `6e77f230fca02912`.

## Tests

D20Tests has 9 tests. They check:
- start halls are bound to their HQs, and vertices are free of features;
- 3L, 2L+1S and 1L+2S vertices are legal; 0L vertices and corners with fewer than 3 hexes are refused;
- the distance rule holds across factions and across HQ sites;
- a completed area is own-faction only;
- an unfinished HQ gives no area;
- an extractor outside any own area is illegal;
- upgrades are legal anywhere;
- an HQ built by PlaceSite, Contribute and Labour (40 units) completes and opens its area, with another faction's person contributing and labouring; that person then stores in the hall;
- stale-site expiry works;
- dev:6 on 3 seeds gives 30 completed HQs, 450 founders and 0 buildings outside areas;
- the `--hq 0` pin holds.

These also pass:
- D18, D19, D19Scenario (its legality test now checks real HQs), WP3, WP4.
- S3 (D16_8 save/load), Brain_Budget, StaticAudit_NoMutableStatics.
- Catalogue_Tests (187 -> 192 rows).
- UN4Construction (the hall is `Disabled` with HqMode 0).
- The legacy list: F1Neutrality, M5Neutrality, Demog*, M4LifeCycle, C1Run, C3Run.
- God.Sim.Tests: Wares_LayoutNeutral, FloatingPointStability, Rng, UN0Foundation (34/34).

`check-game-compile.ps1` reports 0 errors.

## Acceptance runs

### scenario-check, 900001-900020
Data: `out/d20/sc_final.json`.

| dev | fits | completed HQs (dev) | adult founders | buildings outside areas | extractors per productive hex: mean / =2 / =1 / =0 |
|---|---|---|---|---|---|
| 1 | 20/20 | 5 | 75 | 0 | 1.82 / 89% / 4% / 7% |
| 2 | 20/20 | 10 | 150 | 0 | 1.80 / 89% / 3% / 8% |
| 3 | 20/20 | 15 | 225 | 0 | 1.83 / 90% / 3% / 7% |
| 6 | 20/20 | 30 | 450 | 0 | 1.83 / 90% / 2% / 8% |

Each settlement has 15 buildings, about 4.7 of them extractors.

About 8% of hex groups get 0 extractors. For these, no legal site inside the area lies within collection reach of the hex's raw nodes. This is the geometry gap the experiment measured (9% with no raw within r+2), not a builder failure.

### Wilderness W, 6 tribes x 12, 30 days, 900001-900008
Data: `out/d20/w6_hq1.json` and `w_hq0.json`.

| | alive d30 (mean) | deaths (sum of 8) | births (mean) |
|---|---|---|---|
| --hq 0 (previous default) | 173-204 (182.8) | 7 | 111.6 |
| --hq 1 (new default) | 178-235 (202.6) | 6 | 131.4 |

Survival does not collapse. It rises, because each start HQ now has a 12-place hall.

Primitive tribes founded HQs on their own:

| seed | HQ sites placed | expired | new HQs completed | buildings in new areas | factions with own log / stone shelter |
|---|---|---|---|---|---|
| 900001 | 17 | 10 | 2 | 1 | 2 / 3 |
| 900002 | 26 | 12 | 1 | 4 | 4 / 2 |
| 900003 | 29 | 23 | 0 | 0 | 2 / 2 |
| 900004 | 23 | 15 | 2 | 0 | 3 / 3 |
| 900005 | 24 | 18 | 0 | 0 | 2 / 3 |
| 900006 | 31 | 14 | 3 | 2 | 4 / 2 |
| 900007 | 23 | 13 | 1 | 1 | 3 / 2 |
| 900008 | 21 | 12 | 1 | 1 | 4 / 2 |

10 new HQs were completed on 6 of 8 seeds. Buildings stand inside the new areas on 5 of 8 seeds.

Most HQ sites expire unbuilt, and the limit is materials:
- An HQ needs 8 logs and 4 stone.
- A tribe can collect logs only through a woodcutter shelter, and that shelter must now stand inside its own area.
- Only 2-4 of the 6 tribes have a log shelter of their own by day 30.
- The most frequent findings are "obtain Log failed: stores known 0".

This is the intended expansion pressure (R110 open finding: start HQs serve every adjoining productive hex in only 3 of 6 cases). It is real: a tribe with no forest in its start area must find logs in another tribe's store (which is physically open to it) or it cannot expand. The radius was not widened.

### dev:3, 30 days, 900001-900004
Data: `out/d20/dev3_b.json`, repeated as `dev3_c.json`. For comparison, `dev3_hq0.json`.

| | deterministic (same hash twice) | developed HQs occupied last night (of 15) | completed HQs at day 30 | alive d30 | deaths | made goods: plank / meat / hide / cooked fish |
|---|---|---|---|---|---|---|
| hq 1 | 4/4 | 13 / 13 / 14 / 14 | 18 / 18 / 17 / 16 (1-3 new ones, founded by the developed factions) | 523 / 495 / 510 / 540 | 5 / 6 / 4 / 1 | 352/282/49/258, 210/150/42/672, 200/162/43/414, 84/6/7/216 |
| hq 0 | | 11 / 14 / 12 / 12 (observer settlements) | 3 (start HQs only) | 551 / 551 / 517 / 552 | 10 / 8 / 15 / 5 | |

The chains produce timber, meat and hide, and cooked fish. Leather, wool and cloth stay near zero, as they did before D20 (a D20.8 priority).

## Deviations and incompatibilities

- **Feature reservation.** Reserved features are drawn again from the hex's non-reserved nodes rather than moved to the nearest free node. The rule is the same; the draw differs.
- **Missing faction.** `SiteStatus` with no faction (-1) skips the area check. Only actor-free audits use this; the resolver and the scenario always pass the faction.
- **No flags.** Unified HQs have no flag, because the territory flag and road layer is inert in unified games.
- **Wilderness expansion is bound by materials** (see above). A cheaper L1 HQ, or logs taken from other stores, would change this. That is an owner question and was not decided here.
- **Not done:**
  - No brain fixture test of founding; the 30-day runs above are the only evidence.
  - No 120-day or 6x15 runs.
  - SettlementObserver still clusters buildings within `UN5.SettlementRadius` (6) for its measurements. Its home settlements are the real HQ nodes.

## W 120 d validation of the HQ default (lead, 1 Dec)
Run: `god-train heuristic` with the default world (HQ on, encounter paternity, nurse), 120 days, seeds 900001-900020. Output `out/cpB/W120hq.json` (not committed). Code at 40bd8c0, before the Phase 2 rows.
- Gates, seeds met out of 20: S2 18, S3 20, S4 20, S5 3, S6 2.
- Alive at end: 383.8 mean per seed (72 founders; range 282-515). The same world with `--hq 0` had 462 (R111), so the HQ default costs about 17% of the population at d120. This is not explained yet. Candidates: building is confined inside the development areas, and founding labour is spent on HQs.
- Founding: 9,805 HQ choices; 2,188 HQ sites placed and 105 completed, about 5 per seed. 5,392 joins of an existing HQ.
- Deaths: old age 5,995, exposure 152, childbirth 85, starvation 78, disease 12, thirst 12, wound 4, accident 2.
- Kin defence landed on few seeds (peace is valid, D19.7).

## Demonstration recordings (lead, 1 Dec; not committed, in LocalData)
Built from c93d1ab (after Phase 2 T3) into `out/bin_rec`. `$R` is that `god-train.exe`.
- `LocalData/demo_2026-12-01/wild_hq_30d_900001.json` (+ `.js`): the default wilderness (6 tribes × 12, HQ on), 30 d, final hash f356ba7429e75c0e. 1,801 frames, 6,832 events. Command: `$R trace --seed 900001 --persons 12 --tribes 6 --days 30 --brain heuristic --mask 0xFFF --every 20 --compact 1 --max-mb 40 --js --out ...`
- `LocalData/demo_2026-12-01/dev3_30d_900001.json` (+ `.js`): `--scenario dev:3` on real HQs (225 founders), 30 d, final hash 57e7f12132fa3faa. 1,801 frames, 22,551 events.
- Both open in `tools/replay-viewer/index.html` (the `replay-review` launch entry, port 8766) through the `fetch(...).then(loadTrace)` path. The map rendered and the counters showed 225/225 at day 1 for dev:3.

# D23 Slice 1 (roads, HQ cost, radius 6; 1 Dec 2026, evening)

Spec: owner D23.1-D23.4 and D23.8, the design study `D23_DESIGN.md` (Slice 1). Unified only, active with `D20.HqMode = 1`.

## What was done
- **One road representation.** A completed road is the legacy `TerritoryState.Road` record with no flags (`FlagA = FlagB = 0`) over the 13 lattice nodes of one hex edge; its 11 interior nodes carry `NodeRoad`. New `TerritoryRules.AddEdgeRoad` (a flagless copy of the private `AddRoad`, emits `RoadBuilt`); the legacy flag paths are unchanged.
- **`RoadRules`** (`Assets/God/Sim/Unified/Construction/RoadRules.cs`):
  - geometry: every hex edge is a straight 12-step lattice run (checked for every edge of the board in a test), cached per state (`TerritoryState.RoadGeometryCache`, JsonIgnore, not hashed);
  - `Network(s, f)`: BFS from the faction's completed HQs over its completed roads, ascending; a corner holding another faction's HQ or HQ site is reached but not passed;
  - `RoadStatus`: land edge (all 13 nodes land), interior nodes walkable, no road or road site on the edge, no building or site on an interior node, and one end corner in the placer's network that holds no foreign HQ (else `BadSite`; no new status value);
  - `SameRoad`, `InCorridor`, `OnRoad`.
- **Construction.** BLD-063 placement `Road` is legal through `RoadRules.RoadStatus` (still `Disabled` with HqMode 0). `Sites.Place` stores a road site on its edge's midpoint. `TryComplete` turns it into the road record and creates no unified building (`SiteCompleted` with `Building = 0`; the evidence observer and trace exporter skip building 0). Idle road sites expire like HQ sites (`HqSiteExpireDays`), without touching `HqSitesExpired`. Road and road-site nodes refuse every other site (`Occupied`).
- **Unfinished roads give nothing**: no connection, no corridor, no speed.
- **HQ connection.** A Settlement placement with a faction needs its vertex in `Network(f)`, i.e. a completed own road reaching it. Distance rule and coastal vertices unchanged. Start HQs (`StartHalls`) and each developed faction's root HQ are put down directly, so the wilderness start needs no road.
- **Corridor.** `HqRules.InArea` = completed own HQ circle of `HqDevRadius` **or** within `RoadCorridor` (Euclidean) of a node of a completed own road.
- **Road speed.** `Motor.Step`: `UN2.RoadStepTicks` 4 instead of `StepTicks` 6 when both nodes lie on one completed road (interior-interior, or interior and its end corner); the haul / led-animal permille still applies.
- **Catalogue** (hand-edited `catalogue.json`, then God.Catalogue format, generate, validate OK, report, manifest-status; `god-train row-status`). CatalogueHash 980cf06c... -> 3778cd88.... BLD-063 Road is implemented (place, contribute-log, contribute-clay, labour, labour-tool). BLD-001 L1 is 1 Log + 1 Clay + 1 Sheep + 1 Hay + 600 labour, with three new rows (contribute-clay, -sheep, -hay) appended; contribute-stone stays for L2. All new rows are frozen late rows (`InteractionBook.LateRow`, `UnifiedState.S3.Late`: every BLD-063 row), so the `--hq 0` and OldDefault hashes hold. Rows 324 -> 332, buildings 25 -> 26, active rows 104 -> 105.
- **Knowledge and brain.** The runners teach BLD-063 only with HqMode 1 (as the hall). The heuristic brain skips Road in its investment score (road planning is Slice 3).
- **Scenarios.** `CornerSearch.Choose` takes an edge predicate: a corner-distance-2 link counts only if both its hex edges are land edges. `ScenarioBuilder` per developed faction: root HQ on the lowest corner (no road needed), then BFS over the group's links in ascending corners: two roads through `RoadStatus` + `AddEdgeRoad`, then the next HQ through the full Settlement rule (connection included). Extractors and in-settlement buildings use `HqRules.InArea` (corridors included), the nearest own hall, and never a road node. scenario-check prints a D23 footer and the JSON has `roads_dev`, `networks_connected`, `roads_at_foreign_hq`, `buildings_on_roads`, per settlement `corridor_buildings`.

## Pins
- Unified default `D18Tests.PinnedDefault2dValue`: `687351e582757ea0` -> **`506b6c17a7314ac2`** (single re-pin; HQ cost, radius 6, road design known, founding now refused without a road).
- `--hq 0` `79dd4f3ee5d9462d`: holds (D20_Hq0_ReproducesThePreviousDefault passed).
- OldDefault `df82536c7e2c0a2a`: holds (WP4 test passed).

## Tests
All on the code of the two D23 commits, radius 6 (one batch had to be rerun because a scratch build kept a radius-10 diagnostic; only runs on the correct build are listed).
- `check-game-compile.ps1`: 0 errors.
- D23Tests: 8/8 (edge geometry; road legality, connection, Catan blocking, occupancy, sea edge, completion from 1 log + 1 clay + labour into a flagless road record with no building, missing materials give none; HQ needs two completed own roads, not one, not a road site, not another faction's; hall from log, clay, a contributed sheep (consumed Built) and hay in 20 labour units; radius 6 in / 7 out, corridor 2 in / 3 out, foreign road nothing, road node refused; step ticks 4 on the road and onto its end corner, 6 beside it and onto it from the side, led sheep still slows; road site expiry; dev:6 on 3 seeds: 30 HQs, 450 founders, every faction connected, 5-8 roads each, 0 on roads, 0 at foreign HQs, 0 outside areas).
- D20 (all) + D23 + the four radius-sensitive D18/D19 tests: 23/23 (D20_Hq0 `--hq 0` pin included).
- D18 + D19 (all, incl. D19Scenario): 27/27.
- Catalogue_Tests, Catalogue_Report, Catalogue mechanics, E1, WP4 (OldDefault pin), UN4Construction: 45/45 in one batch; the earlier batch of D20|D23|Catalogue* (213 tests) passed 211/213 before the two fixes now covered above.
- God.Sim.Tests UN0Foundation|FloatingPointStability|Rng: 35/35.
- Not run: full suite, legacy set (F1/M5 Neutrality, Demog*, M4LifeCycle, C1/C3), S3/Brain_Budget/StaticAudit.

## scenario-check, dev:6, seeds 900001-900020 (radius 6)
`god-train scenario-check --factions 6 --seeds 900001-900020` (raw JSON not committed).
- Fits (30 placed, 15 founders each, every site legal): **20/20**; problems 0 on every seed.
- Completed HQs: 600 (30/seed); adult founders 9,000 (450/seed).
- Roads: 929 (45-48 per seed; a faction's tree is 8 edges, fewer when two links share an edge). Every faction's 5 HQs connected by its own roads on 20/20 seeds; roads at a foreign HQ corner 0.
- Buildings outside the faction area 0; buildings on road nodes 0.
- Buildings per settlement: min 13, mean 15.0; **6 of 600 settlements short of 15** (seed/faction/index: 900001 5/4 14, 900010 4/4 13, 900011 2/4 14 and 4/4 14, 900015 5/3 13, 900018 2/3 13). They are reported, not filled elsewhere (no city overflow until Slice 2). 662 buildings stand in corridors (outside the r=6 circles).
- Room (greedy free sites in the r=6 circle at the corner choice): min 9, median 26.
- Extractors per productive hex: mean 1.31; =2 61%, =1 10%, **=0 29%** (D20 at r=10: 1.83, 90/2/8%). Radius 6 leaves many adjoining hexes without a legal extractor site within collection reach; corridors help only along the network.

## Not done (later slices)
- City L2 / Citadel / CityDevRadius, the production-roll weights, scenario cities and overflow (Slice 2).
- Brain: road percept, network belief, road planning before founding (Slice 3). **Until then founding is refused at every vertex (no connected vertex), so wilderness expansion is 0.**
- `hq-geometry --d23` bootstrap metrics, W / dev runs, recordings (Slices 2/4). Start endowment not added (`StartEndowMissing` not introduced).
- No new `NotConnected` motor status (`BadSite` is used).
- Behaviour at radius 6 in the wilderness: the D18 tool-yield, provision and food-portion mechanism tests had nothing to act on at r=6 within 3-8 days (no woodcutter, no station built; verified: they pass with radius 10). They now run with an explicit `HRunSpec.HqRadius = 10` (new spec field, not a command-line world option; 0 = sim default). This is a test-condition change, recorded here; the cause (r=6 start areas) is a D23.2 consequence for Phase 3.
- Full suite and the slow legacy set not run (lead).

## Provisional tuning (D23)
Road 1 Log + 1 Clay + 120 labour; HQ 1 Log + 1 Clay + 1 Sheep + 1 Hay + 600 labour; `D20.HqDevRadius` 6 (was 10; D20 runs need an explicit 10 to reproduce); `D20.RoadCorridor` 2; `UN2.RoadStepTicks` 4 against `StepTicks` 6; road site expiry = `HqSiteExpireDays` 4.
