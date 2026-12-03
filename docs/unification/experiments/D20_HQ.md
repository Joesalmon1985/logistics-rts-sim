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

# D25 WP1 (D23 Slice 2 revised; 2 Dec 2026)

Spec: owner D25.6-D25.11 (OWNER_DECISION_REGISTER.md), the design note `D25_WP1_3_DESIGN.md` (WP1). Unified only; every new rule is gated on `D20.HqMode = 1`.

## What was done
- **Costs (D25.6).** BLD-063 Road L1 3 Log + 3 Clay + 120 labour; BLD-001 L1 5 Log + 5 Clay + 5 Sheep + 5 Hay + 600 labour (hand-edited `catalogue.json`, reasons updated). Every sheep is led on its own (`CollectRawHandler(lead:true)`), so the five sheep are five separate herd, walk and contribute trips: physical and intended, and the dominant cost of an HQ. The minimum expansion (two roads and an HQ) is 11 Log, 11 Clay, 5 Sheep, 5 Hay and 840 labour.
- **No road speed (D25.10).** `Motor.Step` no longer uses `UN2.RoadStepTicks` on a completed road: every step is `StepTicks` 6 (times the haul permille when hauling or leading). `UN2.RoadStepTicks` and `RoadRules.SameRoad` are kept, unused, for Phase 3 road-weighted pathing. View: `NpcLayer.cs:226` still animates `NodeRoad != 0` at `Population.RoadStepTicks` 4, but that path interpolates along `npc.Path`, which the unified motor never sets (unified people move one primitive step at a time, so `to == from` and the factor is 0): no visible mismatch, left unchanged (legacy view only).
- **Production accounting (D25.8),** see the subsection below: `AllowanceRules` (new file), wired into the UN1 roll and materialisation.
- **City (D25.7).** BLD-001 level 2: 10 Hay + 15 Stone + 900 labour, storage 80, sleep 20, fixtures 20. New catalogue row `upgrade-l2` (Building target, **slot 3**, empty hand, PlaceSite BLD-001 b 2), appended last. Slot 3 instead of the note's slot 1: the resolver takes the first row matching slot and source, and slot 1 / empty hand is `occupy` (slot 2 / empty hand is `cook`); slot 3 / empty hand was free (`fuel` needs a log).
  - `HqRules.SyncCity` keeps `Hq.Citadel == (hall.Level >= 2)` for a bound hall; called by `Sites.TryComplete` after an upgrade and by the scenario builder. `Hq.Citadel` gives the radius and the production weight; the hall's level gives storage, sleep and fixtures.
  - `D20.CityDevRadius` 10 (new tuning), `HqRules.RadiusOf(s, hq)`; `HqRules.InArea` now loops the HQs itself at each HQ's radius (`InHqCircle`); the legacy `TerritoryState.InDevArea` is untouched.
  - `--hq 0` gates: `InteractionBook.LateRow` also numbers a BLD-001 Building row with a PlaceSite effect late (the frozen index is unchanged); `Sites.UpgradeLegal` (the actor-free part of `UpgradeStatus`, now shared) returns `Disabled` for the hall unless HqMode 1 and the hall is bound to an HQ; the heuristic upgrade loop skips the hall when HqMode is 0. With HqMode 1 the brain values the city as any upgrade (storage, fixtures, places); `InDevBelief` and `NearOwnArea` use 10 for a hall it believes is at level 2.
  - Upgrade sites never expire (`UpgradeOf != 0`, unchanged).
- **Scenario cities.** `ScenarioBuilder.MakeCity`: per developed faction the settlement with the most road links in its tree (ties: most room, then the lowest corner; the note's "room at r=10" tie-break was not implemented, the existing r=6 room is used), upgraded through `Sites.UpgradeLegal` + `Buildings.SetLevel` + `HqRules.SyncCity` (the sim's own legality and completion path, applied instantly like the builder's halls), after the road network and before the extractors. Extractors and `PlaceInside` see the per-HQ radius through `HqRules.InArea`; the observer radii (corridor buildings, occupancy, `HeuristicRun` new-HQ areas) are per HQ. A settlement still short of 15 places the remainder as dwellings in its faction's city (inside the city's legal area only) and reports `overflow_to_city`; what does not fit stays short. JSON: `cities_dev`, `cities_citadel_l2`, `citadel_level_mismatch`, `roll_weight_max`, `overflow_to_city`; per settlement `radius`, `city`, `links`, `overflow_to_city`, `overflow_in`, `buildings_own`, `room_left`. scenario-check prints a D25.7 footer.
- **BLD-062 (D25.11).** Status `rejected`, reason "D25.11: retired duplicate of BLD-001 (the settlement HQ, placement Settlement); one settlement mechanic"; no alias added (the alias audit would resolve "Settlement" to two ids). The conventions text ("rejected: none yet") is updated in catalogue.json and `Importer.cs`. Manifest and catalogue.csv show it as rejected; `Audits.Counts` counts stages, so UB stays 13.
- **Road and HQ site expiry:** the rule is unchanged (4 idle days). Counter only: `UnifiedState.RoadSitesExpired` and `ExpiredByProgress[5]` (buckets of 20% of `HqRules.Progress`, the mean of labour done / needed and units held / needed), not saved or hashed, reported by `HeuristicRun` as `road_sites_expired` and `sites_expired_progress_{0,20,40,60,80}pct`, so the WP2 runs can decide.
- `HeuristicRun` also reports `cities_end`.

## Production accounting (D25.8)

Code: `Assets/God/Sim/Unified/World/AllowanceRules.cs`, used by the UN1 roll and materialisation in `World/Allowance.cs`. Active only with `D20.HqMode = 1`; with HqMode 0 there is no factor table, every factor is 1 and the arithmetic is the UN1 rule unchanged (the `--hq 0` pin holds).

- **Roll** (unchanged clock): every `DiceIntervalTicks` (60) a 2d6 from `Rng.Fork("dice", RollCount)`; nothing on 7.
- **Hex weight** `W(hex)` = the sum over completed HQs (`!Hq.Site`) standing on one of the hex's three corners of 1 for a settlement and 2 for a city (`Hq.Citadel`, set by BLD-001 level 2). HQ sites count 0. The sum is commutative, so the order of `Territory.Hqs` does not matter. Sea hexes (fish) are weighted like land; desert has no supply.
- **Factor** `k = max(1, W)`: the unclaimed baseline is neutral. Unclaimed 1; one settlement 1 (founding never lowers production); two settlements 2; a city 2; a city and a settlement 3; and so on.
- **Grant** for each hex whose number was rolled: `AllowancePerRoll × k` (6k; Pastures `SheepAllowancePerRoll × k`, 2k). `IssuedEver += 6k`.
- **Pending cap** `AllowanceCap × k` (30k, still five rolls' worth); the part of a grant above it is `Wasted`.
- **Materialisation** every `MaterialiseIntervalTicks` (30): up to `MaterialiseUnits × k` (k) units of Pending move to the hex's emptiest raw node, never past the node's room. The cap and the rate scale with the same k as the grant, so a city's ×2 is not throttled by either.
- **Stock is physical.** `RawNodeCap` 12 per node (4 nodes per hex) is stock room, not production; it does not scale. A full, uncollected hex keeps its units Pending and wastes above the cap: a storage limit.
- **Extraction is distinct from production.** Extractors (collection shelters) add no weight and create nothing: collection (`World.TakeRaw`, also the D18 tool yield) takes `min(n, Stock)` from a node and an empty node gives nothing (`NotEnough`). Extractors raise throughput only, which is what realises a city's ×2 once collection drains faster than the base rate.
- **State:** none new. The weights are derived from the territory HQs on each roll and materialisation; nothing is added to the hash.

Tests (`D25RollTests`, all on the HqMode 1 fixture unless named): weights (unclaimed 0 → k 1, grant 6, sheep 2; a site 0; settlement 1; two settlements 2 → 12 / 4; city + settlement 3 → 18 / 6; a city alone 2; HQ list reversed gives the same table; HqMode 0 has no table); same-seed fixtures run 6 days with the hex drained every tick: unclaimed and settlement issue and materialise the same, the city exactly twice (issued, materialised, pending, wasted); the cap at k 1 (pending 25 + 6 → 30, 1 wasted, as before D25.8) and k 2 (pending 25 + 12 → 37, nothing wasted); an extractor beside the node leaves the weights unchanged, an empty node gives 0 and a take is capped by stock. The `--hq 0` pin (`D20_Hq0_...`) covers HqMode 0.

## Tuning (all provisional)
Road 3 Log + 3 Clay + 120 labour; HQ (BLD-001 L1) 5 Log + 5 Clay + 5 Sheep + 5 Hay + 600 labour; city (BLD-001 L2) 10 Hay + 15 Stone + 900 labour, storage 80, sleep 20, fixtures 20; `D20.HqDevRadius` 6, `D20.CityDevRadius` 10 (new); roll weight settlement 1, city 2, site 0, factor max(1, Σw) applied to `AllowancePerRoll` 6, `SheepAllowancePerRoll` 2, `AllowanceCap` 30 and `MaterialiseUnits` 1 (`RawNodeCap` 12 not scaled); no road speed (`UN2.RoadStepTicks` 4 kept, unused); `D20.RoadCorridor` 2; site expiry `HqSiteExpireDays` 4 (unchanged, counter added).

## Pins and hash
| | old | new |
|---|---|---|
| CatalogueHash | 107963de... | 7ab936f0... (costs, commit 1) -> d318f167... (city row, BLD-062) |
| unified default 2d (`PinnedDefault2dValue`) | 51f60036e34f8ab5 | **15c5b0de01a588ac** (re-pinned once, in the city/roll commit; the cost and speed commit left it unchanged) |
| `--hq 0` (`PinnedPreHq2dValue`) | ef04e6d722428bc3 | holds (D20_Hq0 passed) |
| OldDefault (`PinnedOldDefault2dValue`) | 003fa1414182708a | holds (WP4 passed) |
| legacy pins | | hold (legacy neutrality set passed) |

## scenario-check, dev:6, seeds 900001-900020 (radius 6 / city 10, no placement relaxation)
`god-train scenario-check --factions 6 --seeds 900001-900020` (raw JSON not committed).

| measure | value |
|---|---|
| fits (30 placed, 15 founders each, every site legal), problems | **20/20**, 0 on every seed |
| completed HQs | 600 (30/seed); adult founders 9,000 |
| cities | **120 (6/seed on 20/20 seeds)**, every one Citadel and hall level 2; Citadel/level mismatches 0 |
| roads | 929 (45-48 per seed); every faction's network connected on 20/20 seeds; roads at a foreign HQ corner 0 |
| buildings outside the faction area / on road nodes | 0 / 0 |
| own buildings per settlement | min 13, mean 14.99; **6 of 600 short of 15** (the same six as Slice 1: 900001 5/4 14, 900010 4/4 13, 900011 2/4 14 and 4/4 14, 900015 5/3 13, 900018 2/3 13) |
| with overflow to the faction's city | min 15, mean 15.00, 0 short; 9 overflow dwellings, all inside the city's legal radius-10 area |
| corridor buildings (outside the circles) | 553 (Slice 1: 662; the cities' radius 10 absorbs some) |
| room at the corner choice (greedy, r=6) | min 9, median 26 (cities: min 9, median 35.5) |
| room left in the radius at the end (free legal dwelling sites) | settlements min 0, median 27; cities min 43, median 225 |
| road links | city mean 2.55, settlement mean 1.36 |
| extractors per productive hex | mean 1.40; =2 65%, =1 10%, =0 25% (Slice 1: 1.31, 61/10/29%); city hexes mean 1.68 (=0 13%), settlement hexes 1.33 (=0 28%) |
| roll weight (max over hexes) | 5 |

## Tests (Debug, this tree)
- `check-game-compile.ps1`: 0 errors (after each slice and on the final tree).
- New: `D25RollTests` 5/5 (above); `D25CityTests` 2/2: (a, b, e, f, g) the hall's `upgrade-l2` placed through the motor, 10 hay and 14 stone contributed and 30 labour units done leave the site open with no Citadel and radius 6; the site survives 30 idle days (upgrade sites never expire); the 15th stone completes it: hall level 2, Citadel, storage 80, fixtures 20, sleep 20 (catalogue level), radius 10 (10 in, 11 out, 7 now in), the corner's hexes gain weight 1 each (HQ weight 2); (c, d) `UpgradeLegal` is `Disabled` for an unbound hall and with HqMode 0 (even a hall bound to an HQ record). `D23_Dev6_...` extended: 6 cities per seed, each level 2 + Citadel + radius 10, 0 Citadel/level mismatches. `D23_StaleRoadSite_Expires` checks the new counters.
- Rewritten: `D23_StepTicks_4OnACompletedRoad_...` -> `D25_NoRoadSpeed_StepTicks6OnAndBesideACompletedRoad_HaulStillSlows`. Cost tests: D23 road and hall, D20 hall, `Catalogue_UARowsMatchDecisions` (5/5/5/5, 3/3, L2, one placement row and one upgrade row), `Catalogue_Tests` row count 332 -> 333 and the report line (BLD-062 rejected).
- Targeted batch `D18|D19|D20|D23|D25|Catalogue|S2Physics|E1|WP3|WP4|HeuristicBrain` on the city/roll tree: **283/287** before the re-pin; the failures were the default pin (`D18_DefaultSpec_...`, `D19S_EmptyScenario_KeepsThePin`, `D19_EvidenceCounters_...`, all `15c5b0de01a588ac`) and `HeuristicBrainTests.H1_H2_H3` (`Collected >= 2`, was 1: the known R115 gate). After the re-pin the three pin tests pass (rerun individually), with `D20_Hq0` and the D25 tests. Earlier batch on the cost/speed commit: 279/281 (the catalogue cost assert, fixed and rerun, and H1_H2_H3).
- God.Sim.Tests `UN0Foundation|FloatingPointStability|Rng`: 35/35.
- Legacy neutrality `C1Run|C3Run|F1Neutrality|M5Neutrality|SmokeParity`: 19/19 (7 min); `Wares_LayoutNeutral` 1/1.
- God.Catalogue format, generate, validate OK, report, manifest-status for both catalogue batches; `god-train row-status` (once, at the end; BLD-001 2 levels and 14 rows, BLD-062 listed with its D25.11 reason, stone now "material of BLD-001").
- Not run: the full suite, a dev:3 paired run, any W or wilderness behaviour run with the new costs.

## Not done
- **Road-site expiry rule** (WP1.6): not changed; only the counter (above). WP2 runs should read `sites_expired_progress_*`.
- The brain plans no roads (Slice 3 / WP2.1), so wilderness founding is still refused at every vertex and no city arises in a wilderness run; the brain values a city upgrade like any upgrade (storage, fixtures, places), not its radius or roll weight (Phase 3).
- The city tie-break "room at r=10" (design note 1.7) uses the existing r=6 room instead.
- No `AllowanceGranted.Weight` field and no per-weight issued counters in the observer (derivable from `LastTotal` + `AllowanceRules.Weights`).
- The sea/desert ruling (fish supplies weighted like land, desert no supply) is recorded here, not yet in LEAD_RULINGS.
- `hq-geometry --d23`, `--endow-missing`, WP2 and WP3.

# D25 WP2 (D23 Slices 3-4; 2 Dec 2026)
Spec: `D25_WP1_3_DESIGN.md` WP2.1 and WP2.2; owner D25.1, D25.9, D25.10, D25.22. Heuristic results here are rule outcomes of a hand-written policy, not learned behaviour.

## What was built
- **WP2.1 road step** (`HeuristicPolicy.Found.cs`, `HeuristicPolicy.cs`, `HeuristicMind.cs`; every path gated on HqMode 1):
  - `HeuristicMind.RoadBelief`: sorted edge ids, hashed only when non-empty, saved with the minds (`HMinds`, generic world serialization). Sources, from the percept only (D25.22): (b) an own road site remembered and now in sight but gone becomes a believed road; (c) a placement refused `BadSite` at the chosen vertex or on a road edge drops the corridor's beliefs; (c') a road placement refused `Occupied` on an edge where it remembers no site adds a belief (a road or an unseen site stands there; a wrong belief is dropped by (c)). Completed roads themselves are still not perceivable: **Phase 3 percept item**.
  - `ChooseHqVertex`: only vertices at corner distance 2 from a remembered own hall's corner over a middle corner whose two edges are land edges (`Corridor`, map geometry like `VertexAt`); score -150 per unbuilt edge; founding cost + 2 x (road labour / 12 + 5 x road units) = +80.
  - `PlanFound`: before the walk, the first corridor edge not believed built is built (`PlanBuild(Road, midpoint)`); when both are believed, today's walk and hall frame follow. The corridor is chosen by fewest unbuilt edges, then the lower middle corner (not `FindCornerPath`, which ignores land edges).
  - `PlanBuild`: Road admitted with HqMode 1; a begun road site counts only on the same edge; placement radius 6 around the midpoint, the node nearest the midpoint (so the site stands where it is seen); `RuleHolds` Road case = same edge (no area check: a road needs the network, not the area). Materials once labour is done: first a take from a store where it saw the ware (`TakeForSite`, as the Obtain frame does), then `PlanWare`; a contribution refused Full is remembered per site and ware (keys `-1 - siteId` in `StoreFull`).
  - `InDevBelief` adds the believed corridor (w = 2); the per-hall radius (city 10) was already there. A chosen vertex with road work on its corridor is not abandoned after `FoundKeepDays`.
- **WP2.2 `--endow-missing 0|1`**: `HRunSpec.EndowMissing` (parsed, `WorldFrom`, `D18Default` requires 0, `SpecMeta` key only when non-zero), `D20Tuning.StartEndowMissing` (default 0, omitted from JSON), `HqRules.EndowMissing` called from `StartHalls`: for each of Log, Clay, Sheep, Hay not produced by the hall vertex's hexes, 2 x road L1 + 1 x hall L1 from the Book (11 / 11 / 5 / 5) into the hall's storage bin, `ProduceReason.Founder` (there is no separate endowment reason in the ledger enum). Sheep stay in the bin as lots: no ground-lot fallback was needed.
- **Observer** `FoundingObserver` (runner only; `res.Family["d25_*"]` in HqMode 1 runs): per faction road / hq / city sites placed, completed, expired (placed, not completed, not open at the end), first road day, second HQ day; `SitePlaceFailed` for Road and Settlement by reason; daily max Crowd buckets and max; alive at day 10 and at the end; Founder-produced Log/Clay/Sheep/Hay, those wares left in start hall bins at the end and consumed Built. Material-origin tracing, foreign-bin takes, exchanges between factions and wares collected per type were **not** added.

## Fixture `D25_FoundingFixture` (seed 900001, one tribe of 12 adults, HqMode 1)
Setup: the founding intention is set on every mind each tick (Crowd 1000, Frontier = the lowest free legal vertex at corner distance 2 from the hall over two land edges): this tests reachability, not motive. Hall bin: 20 Log, 11 Clay, 5 Sheep, 4 Hay (storage 40; 11 Log were not enough in the first runs).

| step | day reached (30 days) |
|---|---|
| road site | 0 |
| road completed | 4 (labour from the brain, Log and Clay taken from the hall bin and contributed) |
| second road site (another edge) | 4, but on the **other first-ring edge**, not on the corridor's second edge |
| second road completed, HQ site, HQ | **not reached** |

`D25_FoundingFixture_FirstRoad` (road site + first road) passes and is in the targeted set; the full-chain `D25_FoundingFixture` is `[Explicit]` until it passes. Why the chain stops (classification: **heuristic**, with **materials made inaccessible by the heuristic**; not "no legal site"):
- Beliefs diverge: a road site that **expires** (idle 4 days) looks exactly like one that was completed, so (b) creates false beliefs; persons who never saw the first site try to place on its edge (Occupied, 60-100 refusals) and some pick the other first-ring corridor. Two first-ring edges get sites; the duplicate ones stall and expire. (c)/(c') correct beliefs only slowly (+32 / -12 belief changes in 30 days).
- Materials leak: of 20 Log put in the bin, 3 were consumed Built, 3 were carried at day 30 and 0 were left in the bin; the rest were spilled from expired road sites or set down, and the heuristic does not perceive ground lots (Perceive skips Lot entities), so they are lost to it. Clay stalled at 3 in the stuck site.
- Next fixes (not done): a road-site expiry that does not mimic completion in the percept (or a percept of completed own roads, Phase 3), ground-lot pick-up for site materials, and one shared corridor choice (e.g. the corridor with a remembered own road site wins ties).
- Side effect seen: 4 of the 12 fixture adults died by day 30 (Crowd forced at 1000 every tick keeps Found high in the utility; not investigated).

## Smoke A/B (30 days, 6 tribes x 12, `--hq 1`, seeds 900001-900003; output under out/, not committed)
`god-train heuristic --tribes 6 --persons 12 --days 30 --hq 1 --seeds 900001-900003 --endow-missing 0|1`; adults 72 on every seed.

| measure (sum of 3 seeds unless per seed) | A: endow 0 | B: endow 1 |
|---|---|---|
| road sites placed / completed / expired | 37 / 0 / 30 | 34 / 1 / 29 |
| first road | none | 900002 faction 2, day 9 |
| HQ sites placed / second HQs | 0 / 0 | 0 / 0 |
| `SitePlaceFailed` Settlement (all Occupied) / Road | 2 / 0 | 3 / 0 |
| city sites placed / completed | 16 / 2 | 15 / 2 |
| `found_hq_chosen` per seed | 26, 29, 26 | 29, 25, 31 |
| endowed units per seed | 0 | 107, 96, 107 |
| Log/Clay/Sheep/Hay in start hall bins at the end, per seed | 20, 37, 19 | 65, 68, 61 |
| Log/Clay/Sheep/Hay consumed Built, per seed | 0, 10, 10 | 0, 28, 19 |
| days with daily max Crowd >= 450 (of 30), per seed | 29, 30, 30 | 29, 30, 30 |
| alive persons at day 10 / end, per seed | 89/176, 102/197, 98/196 | 90/177, 103/201, 101/199 |

Too few seeds and days for an A/B conclusion; the 20-seed 60-day runs are for a later agent.

## Crowd finding
In the smoke runs the **daily maximum Crowd over all founders' minds reaches 450 or more on 89 of 90 seed-days** (max 1000) in both arms, and founding is chosen 25-31 times per seed. So with 12 adults per hall the CrowdFound gate is crossed by some persons every day: in these runs founding is **not** gated by motive but by the road step not completing (beliefs and materials, as in the fixture). The observer measures only the daily maximum, not the share of persons above 450. The threshold was not changed.

## Pins and hash
| pin | old | new |
|---|---|---|
| unified default (`PinnedDefault2dValue`, D18Tests.cs) | 15c5b0de01a588ac | **272d1d30834287dd** (the road step; re-pinned once) |
| `--hq 0` (`PinnedPreHq2dValue`) | ef04e6d722428bc3 | holds |
| OldDefault (`PinnedOldDefault2dValue`) | 003fa1414182708a | holds |
| legacy pins (C1/C3/F1/M5/SmokeParity/Wares_LayoutNeutral) | | hold |

No catalogue change (CatalogueHash unchanged). `--endow-missing 0` is byte-identical to the run without the flag (`D25_EndowMissing0_IsTodaysRun`).

## Tests (Debug, this tree)
- `check-game-compile.ps1`: 0 errors.
- New (`D25FoundingTests`): `D25_FoundingFixture_FirstRoad`, `D25_EndowMissing_HallBinGetsTheMissingRoadAndHqWares`, `D25_EndowMissing_SheepInTheHallBin_NoDeathNoSpoilage` (heuristic run, 3 days: none spoiled or eaten as a lot; no person withdrew a sheep in those 3 days), `D25_EndowMissing_SheepInTheHallBin_TakenAndLed` (motor: 5 endowed sheep stay 5 after a day; one taken with empty hands, quantity 1, is carried/led; a whole-lot take is refused NoRoom), `D25_EndowMissing0_IsTodaysRun`. `D25_FoundingFixture` (full chain) is `[Explicit]` and was not run in the batch.
- Targeted batch `D25|D23|D18Tests|D19|D20|HeuristicBrain|C1Run|C3Run|F1Neutrality|M5Neutrality|SmokeParity|Wares_LayoutNeutral` after the re-pin: **77/78**, 28 min. The one failure is `HeuristicBrainTests.H1_H2_H3` (`Collected >= 2`, was 1): the known open gate, same assertion and value as before WP2 (that test runs the S1 world, not HqMode 1 founding; the road step is not on its path).
- `D18Tests` before the re-pin: 8/9 (only the default pin, 15c5b0de01a588ac -> 272d1d30834287dd).
- Not run: the full suite, God.Sim.Tests, the 20-seed A/B runs.

## Not done
- The full founding chain in the fixture (second road on the corridor, HQ site, HQ): see the fixture section for the cause and next fixes.
- Material-origin tracing, foreign-bin takes, exchanges between factions and wares collected per type in the observer; the share of persons above CrowdFound (only the daily max is measured); B-access (types with no reachable extractor site).
- `hq-geometry --d23` (WP2.3), WP3, the 20-seed 30/60-day A/B runs.
- Save/load of `RoadBelief` relies on the generic world serialization of `HMinds` (a public field like `StoreFull`); no save/load test was added for it.

# D25 WP2 A/B, 20 seeds
Runs by a Sonnet agent, 2 Dec 2026, tree at cc2d81a (Release build, `out/bin_ab`; outputs `out/d25_ab/A.json`, `B.json`, not committed). Heuristic rule outcomes of a hand-written policy, not learned or emergent behaviour.
- Command (both arms): `god-train heuristic --tribes 6 --persons 12 --days 30 --hq 1 --seeds 900001-900020 --endow-missing 0|1`. 30 days, not 60. All 20 seeds finished in both arms (A: 5 min, B: 5 min), so nothing was cut. 120 factions per arm.
- adults == 72 on every seed in both arms.

| measure (sum over 20 seeds, 120 factions) | A: endow 0 | B: endow 1 |
|---|---|---|
| road sites placed / completed / expired | 231 / 1 / 182 | 233 / 22 / 171 |
| expired road sites by progress 0 / 20 / 40 / 60 / 80 % | 6 / 2 / 146 / 28 / 0 | 7 / 6 / 74 / 77 / 13 |
| factions with a completed road | 1 | 12 |
| first-road day (day of first completed road per faction) | 27 | 4, 5, 7, 9, 9, 9, 10, 10, 18, 20, 28, 29 |
| HQ sites placed / completed (second HQs) / expired / open at end | 0 / 0 / 0 / 0 | 11 / 0 / 6 / 5 |
| `found_hq_chosen` / `found_hq_joined` | 563 / 0 | 616 / 14 |
| city (upgrade) sites placed / completed | 98 / 5 | 106 / 7 |
| `SitePlaceFailed` Road / Settlement | 0 / 6 (all Occupied) | 0 / 9 (all Occupied) |
| endowed units / endowment wares left in start hall bins at end / consumed Built | 0 / 460 / 260 | 1964 / 1343 / 591 |
| alive persons at day 10 / at end | 2023 / 4012 | 2010 / 3984 |
| days with daily max Crowd >= 450 (of 600 faction-seed days) | 590 | 592 |
| **factions with one or more new HQs by day 30** | **0 of 120** | **0 of 120** |

Notes on the table:
- Progress buckets are the progress of an expired site when it expired (the sim's `ExpiredByProgress`). Arm B's expired road sites are further along (60-80%: 90 of 171) than arm A's (28 of 182).
- City counts are upgrade sites of start halls; the observer files them under faction -1 (it could not find the site's faction), and 98 / 106 placed against 5 / 7 completed was not broken down further (open, abandoned or refused were not separated). They are not new settlements.
- "Left in start hall bins" for A counts Log/Clay/Sheep/Hay the start halls hold anyway (their own stock); only B's endowed units are comparable to "endowed".

## Reading (honest)
- **Founding is 0 in both arms**: 0 completed new HQs in 120 factions per arm. As WP2 classified, founding is gated by the heuristic road step, not by motive: daily max Crowd was at least 450 on 590 and 592 of 600 faction-days, and founding was chosen 563 and 616 times.
- The endowment moves the road step but does not finish founding. Roads completed rose from 1 to 22 and factions with a road from 1 to 12; HQ sites were placed only in B (11, with 14 joins), none was completed: 6 expired and 5 were still open at day 30. So in B the next gate is the HQ site's own materials and labour (and the same belief and ground-lot problems WP2 found for roads), not reaching the vertex. This was not diagnosed further; no per-site material trace exists (not built).
- A: 182 of 231 road sites expired unfinished, with most (146) at 40% progress, i.e. labour done and materials missing. In B this shifts to 60-80%.
- Alive counts at day 10 and at the end are within 1% between arms (no demographic cost seen from the endowment). 2 arms, same 20 seeds; no significance test was done.

# D25 WP2b founding blockers
2 Dec 2026, Opus agent, tree after 5f2692f. Heuristic rule outcomes of a hand-written policy, not learned or emergent behaviour. Every change is on the HqMode 1 path (`HqOn`); the shared observation schema is unchanged (D25.22).

## B1: an expired road site no longer makes a road belief
- **Rule:** source (b) of `RoadBelief` is removed. A remembered own road site that vanished from sight gave a believed road, but an expired site (idle, its materials spilled) vanishes exactly as a completed one does, and site progress is not in the percept. So the vanishing is no evidence either way. The person goes back to the corridor edge, and the motor's answer to its placement is the evidence:
  - Accepted: the site had expired, and it is begun again.
  - Occupied where it sees no site: a road stands there, which is (c').
  - A wrong (c') belief is still dropped by (c).
- This is the simplest deterministic rule: no new mind state, so nothing new to hash or save. The cost is one walk and one refused placement per person per completed road.
- **Test** `D25_B1_ExpiredRoadSite_GivesNoRoadBelief` (fixture world 900001; the first road site is back-dated so that it expires at the next day boundary; no hall materials added):
  - 6 persons who remembered the site saw it gone, and 0 of them believe a road on its edge.
  - With rule (b) put back temporarily, the same test fails with 6 of 6 believing a road. So the test tells the two rules apart.

## B2: ground lots and site materials
- **Lots are perceivable without a schema change.** The percept already encodes a ground lot as an entity (`SpatialKind.Lot`, the ware class in field 0). The heuristic skipped them in `Perceive`.
  - Now, in HqMode 1, a seen ground lot whose ware is a level-1 material of the road or the hall (`SiteMaterialClass`) is remembered as a `TargetKind.Lot` memory.
  - Like any memory, it is dropped when its node is in sight and the lot is not there.
  - It lives in `HMinds.Memory`, which is already hashed and saved, so no new field was added.
- `TakeForSite`:
  - A remembered ground lot of the ware competes with the stores it saw holding the ware, nearest first, before new raw is collected (the `PlanWare` fallback).
  - With no room, it makes room first (`MakeRoom`) when it knows a source.
  - A led ware (sheep) is taken one at a time with empty hands (`FreeHands` first), as `PlanWare` leads one.
  - A refused Take of a lot avoids that lot for 600 ticks, or forgets it if Invalid.
- Two further heuristic blockers found in the fixture trace and fixed:
  - (i) **A road site refused Full was avoided whole for 900 ticks.** After one Full contribution (for example Log), the person ignored the site and tried to place a new one on the same edge (Occupied), so the Clay never came. A road or HQ site refused Full is now not avoided: the refusal is already remembered per site and ware (`StoreFull`, keys `-1 - siteId`), and that now covers HQ sites too.
  - (ii) **The HQ site took its materials in list order** (`WorkSite`: Log, Clay, Sheep, Hay through Obtain frames). It stalled on scarce Log while Clay, Sheep and Hay lay in the hall bin. For road and HQ sites, a material it knows lying in a store or on the ground is now fetched first. `TakeForSite` is also used for HQ sites. Side effect: `WorkSite` also serves the hall's L2 upgrade (city) sites, and the hall design has the Settlement rule, so city upgrade sites also get the store/ground-lot-first fetch (HqMode 1 only; not measured separately).

## B3 (one shared corridor choice): not done
The second road now goes on the corridor's second edge in the fixture: edges 32 then 23, with beliefs +17 / -0. No corridor tie-break was added.

## Fixture `D25_FoundingFixture` (seed 900001, 30 days)

| step | WP2 | WP2b |
|---|---|---|
| road site / first road | d0 / d4 | d0 / d0 |
| second road site / second road | d4 (wrong edge) / not reached | d0 / **d1** |
| HQ site | not reached | **d2** |
| HQ completed | not reached | **not reached** |

- **The next blocker is Sheep for the HQ site.** By d10 the HQ site holds Log 5, Clay 5 and Hay 5 of 5 each, with labour 600/600. It has Sheep 1 of 5 from d12 on, and no work after d12, so it expires idle (gone after d15). 2 sheep were still in the hall bin at the end. The other 2 were not traced.
- In the d12-d15 trace most persons were on Relieve (thirst, warmth, food) or Upgrade, and few chose Found. Persons who had not seen the hall's wares lately do not know which material is missing: they plan by the material list and go to collect Log, which the site no longer needs.
- **Classification: heuristic.** The causes are which material a person believes the site needs, and how one led sheep at a time competes with needs. Motive is forced in this fixture. It is not a lack of legal sites and not a lack of materials (the materials were in the hall bin). It is also bounded by the 4-day idle expiry. The fixture stays `[Explicit]`; its reason string was updated.
- Deaths: 1 of the 12 fixture adults was dead at the end of the run (the fixture stops at day 30). WP2 had 4 deaths. Not investigated.

## Smoke (`god-train heuristic --tribes 6 --persons 12 --days 30 --hq 1 --seeds 900001-900005 --endow-missing 0|1`; out/wp2b_smoke, not committed)
WP2 figures are taken from out/d25_ab/A.json and B.json for the same 5 seeds. Adults were 72 on every seed in all four runs.

| sum over 5 seeds (30 factions) | WP2 A | WP2b A | WP2 B | WP2b B |
|---|---|---|---|---|
| road sites placed / completed / expired | 52 / 0 / 43 | 72 / 0 / 54 | 58 / 1 / 47 | 59 / **10** / 38 |
| factions with a completed road | 0 | 0 | 1 | **6** |
| HQ sites placed / completed / expired | 0 / 0 / 0 | 0 / 0 / 0 | 0 / 0 / 0 | **3** / 0 / 1 |
| factions with a new HQ | 0 | 0 | 0 | 0 |

- Arm A (no endowment) is unchanged in outcome: no road is completed. Clay and Log must still be collected raw, and the placements rise (52 -> 72) because a vanished site now sends people back to place again.
- Arm B: roads completed rise from 1 to 10 and factions with a road from 1 to 6. HQ sites are placed in 3 factions, and none is completed.
- 5 seeds and 30 days; no significance test.

## Pins
| pin | old | new |
|---|---|---|
| unified default (`PinnedDefault2dValue`) | 272d1d30834287dd | **03e10ab1b1dc0a22** (re-pinned once) |
| `--hq 0` (`D20_Hq0_ReproducesThePreviousDefault`) | ef04e6d722428bc3 | holds |
| OldDefault (`WP4_OldDefault_StillReproducesThePreviousPin`) | 003fa1414182708a | holds |
| legacy pins (SmokeParity `RunCheckSmoke_MatchesTheOldSmokeRun_Seeds1To4`, C1 `C1_Warehouse_Reconciles`) | | hold |

## Tests
- `check-game-compile.ps1`: 0 errors.
- Targeted batch (Debug, fresh `--no-incremental` build), filter `D25|D23|D18Tests|D19|HeuristicBrain|SmokeParity|C1Run` plus `D20_Hq0_ReproducesThePreviousDefault` and `WP4_OldDefault_StillReproducesThePreviousPin`, after the re-pin: **59/60**, about 26 min.
  - The one failure is `HeuristicBrainTests.H1_H2_H3` (`Collected >= 2`, was 1): the R115 open gate, with the same assertion and value as before WP2b.
  - `D25_FoundingFixture` (full chain) is `[Explicit]` and is not in the batch. It was run by name, and it fails at "the HQ completed" (see the fixture section).
- New test: `D25_B1_ExpiredRoadSite_GivesNoRoadBelief` passes (it fails with the old rule (b), as checked above).
- Process note: a first suite start ran on a stale incremental build (a source file restored with an older timestamp); it was stopped, rebuilt with `--no-incremental` and rerun; the figures above are from the rerun. The smoke binary was built with `--no-incremental` from the final source.
- Not run: the full suite, God.Sim.Tests, the 20-seed A/B with WP2b.

# D25 A0 founding chain and expiry rule (2 Dec night)
2 Dec 2026, Opus agent, tree after a25bd6e. Heuristic rule outcomes of a hand-written policy, not learned or emergent behaviour. Every change is on the HqMode 1 path (`HqOn` in the brain, `HqRules.On` in the sim); the shared observation schema is unchanged (D25.22).

## Diagnosis of the Sheep stall (fixture, seed 900001)
A scratch trace of every sheep move and of each sheep carrier's intention (not committed) gave three heuristic causes. None is a lack of legal site or of materials: all five sheep were in the hall bin from tick 0.
- **The sheep were fetched last.** `WorkSite` fetched the materials from stores in list order (Log, Clay, Sheep, Hay). The labour was done on day 3, but Log and Clay stayed at 4/5 until day 9-10, so no sheep was taken before day 9. The sheep are the longest chain: five separate trips, each led one at a time at the haul permille (2500, about 15 ticks a step, about 360 ticks for the 24 steps from the hall to the vertex).
- **A led sheep went back to the hall bin.** A walk with a sheep is longer than the gap between a person's needs. When hunger broke the walk, foraging needed a free hand, and `MakeRoom` stored the sheep in the nearest store, the hall, 24 steps back. In the trace with only the expiry rule, 7 of 12 withdrawals went back to the hall bin and 5 were contributed. (These were the "2 untraced" sheep of WP2b: in transit or back in the bin, not lost.)
- **Founders far from the vertex searched for a new site.** `ExpandBuild` works a remembered site only within 20 steps. A founder who had gone 45 steps away for water or food did not count the HQ site it remembered, tried to place its own hall at the vertex (refused by its own belief: a hall site stands there), and explored "look for a site" for days (1,553 findings `Build BLD-001: no remembered node satisfies its placement rule`). These were the persons who chose Found most often, so "few persons choose Found" was partly "the persons who chose Found did not work the site".

## Fixes (heuristic, HqMode 1)
1. **Led materials first** (`WorkSite`): for a road or HQ site, a led material it knows in a store or on the ground is fetched before the carried ones.
2. **A led site animal is set down, not led back** (`MakeRoom`): an animal its stack needs for a site is set down where the person stands when it must free its hands. The ground lot is remembered and picked up again for the site (B2), so the walk already done is kept.
3. **The HQ site is worked from any distance** (`ExpandBuild`): a founding's site at its chosen vertex is worked however far the founder is (the 20-step limit stays for every other build).

Tried and dropped (each made the fixture worse in the trace): keeping the sheep in hand (deaths of carriers that could not forage), a second commitment bonus while leading, and a gate that took a sheep only when no survival need would trigger during the trip (needs almost always would, and the take also ran through the Obtain frame).

Ablation on the fixture (scratch trace, all with the expiry rule): expiry rule only: HQ day 27; + fix 2: 25; + fixes 2 and 3: 29; + fixes 1 and 3: not reached; + fixes 1 and 2: 28; all three: **day 8**. Other seeds with the same fixture setup (all three fixes): 900005 day 5, 900003 day 15, 900002 not reached (its first road site was never worked), 900004 not reached (Hay 4/5: the fixture puts only 4 Hay in the bin). The fixture test runs seed 900001 only.

## Expiry rule (D25.10, WP1.6)
`HqRules.ExpireSites`: a level-1 road or HQ site expires when idle for `HqSiteExpireDays x (1000 + ExpireProgressScale x progress) / 1000` days (in ticks, integer; `HqRules.ExpireAfterTicks`), progress = `HqRules.Progress` (mean of labour and material permille). New tuning `D20.ExpireProgressScale` = 3 (provisional); 0 gives the flat rule. It is written to the JSON only when not 3 (`ShouldSerializeExpireProgressScale`), and `ExpireSites` runs only with HqMode 1, so `--hq 0` and legacy runs are unchanged. Upgrade sites still never expire. Empty site 4 days, half-done 10, nearly done 16.

## Smoke (`god-train heuristic --tribes 6 --persons 12 --days 30 --hq 1 --seeds 900001-900005 --endow-missing 0|1`; out/a0_smoke, not committed)
Adults 72 on every seed in both arms. WP2b figures from the section above.

| sum over 5 seeds (30 factions) | WP2b A | A0 A | WP2b B | A0 B |
|---|---|---|---|---|
| road sites placed / completed / expired | 72 / 0 / 54 | 51 / 0 / 31 | 59 / 10 / 38 | 46 / 9 / 19 |
| factions with a completed road | 0 | 0 | 6 | 5 |
| HQ sites placed / expired / open at day 30 | 0 / 0 / 0 | 0 / 0 / 0 | 3 / 1 / 2 | 3 / 0 / 3 |
| expired sites by progress 0/20/40/60/80 % | 2/3/35/14/0 | 2/0/24/5/0 | 3/1/11/20/4 | 4/0/2/13/0 |
| factions with a new HQ | 0 | 0 | 0 | **0** |
| alive day 10 / end | 503 / 981 | 503 / 983 | 496 / 950 | 496 / 969 |

- The expiry rule keeps more sites alive (expired road sites 54 -> 31 in A, 38 -> 19 in B), and no HQ site expired in B; but in 30 days no faction completes a second HQ in either arm. The fixture's fix does not carry over to the 6-tribe runs within 30 days. Not diagnosed further (no per-site material trace).
- 5 seeds, 30 days; no significance test.

## B3 (shared corridor choice): not done
Not needed by the fixture (the second road goes on the corridor's second edge).

## Fixture result
`D25_FoundingFixture` passes and is no longer `[Explicit]`: road site d0, road d0, second road site d0, second road d1, HQ site d2, **HQ completed d8**.

## Pins
No re-pin was needed: the unified default (`PinnedDefault2dValue`) **03e10ab1b1dc0a22 holds** (a 2-day run reaches neither a led HQ material nor a 4-day expiry). `--hq 0` ef04e6d722428bc3, OldDefault 003fa1414182708a and the legacy pins (SmokeParity, C1) hold.

## Tests (Debug)
- `check-game-compile.ps1`: 0 errors.
- Targeted set `D25|D23|D20|D18Tests|D19|HeuristicBrain|SmokeParity|C1Run|WP4_OldDefault`: **71/72**, 26 min (out/a0/targeted_1.txt). The one failure is `HeuristicBrainTests.H1_H2_H3` (`Collected >= 2`, was 1): the R115 open gate, unchanged.
- New: `D25_Expiry_EmptyRoadSite_ExpiresAtDay4`, `D25_Expiry_HalfDoneRoadSite_SurvivesDay4_ExpiresAtDay10` (scale 3: day 10; scale 0: day 4), `D25_Expiry_ScaleOmittedFromJsonWhenDefault`. `D20_StaleHqSite_Expires_AndFreesTheVertex` now computes its expiry day from the scaled rule (1 log of 20 units: 4 x 1.075 days) and asserts it is longer than the flat 4 days.
- God.Sim.Tests `StaticAudit|UN0Foundation`: 23/23.
- Not run: the full suite, the 20-seed A/B, hq-geometry --d23.

# D25 A0b natural founding (2 Dec night)
2 Dec 2026, Opus agent, tree after b8ab33a. Heuristic rule outcomes of a hand-written policy, not learned or emergent behaviour. **No sim or brain behaviour was changed**: the only code change is a runner-side, read-only trace. The shared observation schema is unchanged (D25.22).

## Trace (runner side, read-only)
`FoundingObserver` writes a daily trace when the environment variable `GOD_HQTRACE` names a folder (one file `hqtrace_<seed>.txt` per seed; off by default, so runs, hashes and pins are unchanged).
- Per open level-1 HQ site and day: units held per ware against the cost, labour done, progress, distinct contributors, persons of the faction with the site as frontier, with Found as goal, within 6 steps, and remembering the site. For each missing ware, where it lies: the faction's hall bins, its other bins, other factions' bins, unaffiliated bins, ground lots (with the nearest distance), carried (all / by the faction). Bins of construction sites are excluded.
- Per faction and day: alive, Found goals, distinct hall frontiers, road sites (worked / unworked), completed roads, road believers, HQ sites, open city (upgrade) sites and the Hay they hold, the start vertex's native raws, and collection buildings of Log/Clay/Sheep/Hay affiliated with the faction.
- Every 10 ticks, what persons with Found as goal are doing (top stack frame and step reason), summed per day.

## Diagnosis (endow 1, 20 seeds, 30 days; `out/a0b_ab/traceB`, the B arm below)

### The faction funnel (120 factions)
| stage reached (furthest) | factions |
|---|---|
| no hall vertex ever chosen | 5 |
| vertex chosen, no road site ever placed | 25 |
| road site(s), no road completed | 68 |
| 1 road, no HQ site | 6 |
| 2+ roads, no HQ site | 6 |
| HQ site placed (12 sites in 10 factions) | 10 |
| HQ completed | 0 |

- **Factions without an HQ site do choose a vertex**: 115 of 120 held a hall frontier at some point (`found_hq_chosen` 619). But 342 frontiers were abandoned after the 4-day keep without road work (`found_abandoned`), and the road step often found no placement: findings `Build BLD-063: no remembered node satisfies its placement rule near the source` x228 and `gave up (no legal site found near any remembered source)` x124. The road placement search wants a node on the corridor edge that the person knows to be passable. This was not traced further.
- **Roads placed but not worked**: 21 factions had an unworked road site on some day (52 faction-days). Road sites expired: 83, by progress 0/20/40/60/80 % = 10/1/29/42/3 (mostly labour done, materials missing).
- **Split frontiers**: in 81 of 120 factions, persons held 2 or more distinct hall vertices at the same time (up to 5). 4 factions built 3 roads. The endowment covers exactly 2 roads and 1 hall (Log 11, Clay 11 when not native), so a third road eats the hall's Clay (see the sites below).

### Per HQ site (12 placed; 2 expired, 10 open at day 30; 0 completed)
Missing wares at the site's last day. L = locked in the faction's own open city (L2 upgrade) site; X = the faction holds none (only other factions' stores, distant ground lots, or nobody); H = in the faction's own stores or hands, not brought; Y = placed on day 25 or later.

| seed / site / faction | placed | progress, labour | missing at the end | class |
|---|---|---|---|---|
| 900002 / 48 / f3 | d16 | 750, done | Log 0/5 (3 carried by own members, no own store), Hay 0/5 (own Hay: the 5 endowed, in its city site since d3) | L + H |
| 900002 / 52 / f2 | d19 | 800, done | Clay 2/5 (3 roads built; none held by f2), Hay 0/5 (5 in its city site) | L + X |
| 900003 / 56 / f0 | d29 | 575, done | all four short | Y |
| 900006 / 49 / f3 | d12 | 800, done | Sheep 2/5 (none held by f3), Hay 0/5 (5 in its city site) | L + X |
| 900007 / 48 / f3 | d11 | 825, done | Log 4/5, Clay 0/5 (11 in own stores), Sheep 4/5 (13 in own stores) | H |
| 900009 / 44 / f2 | d10, expired d23 | 600, done | Log and Clay (none held), Sheep (ground only), Hay (2 carried) | X + H |
| 900009 / 52 / f2 | d13, expired d24 | 500, done | all four (Clay, Log, Sheep only on the ground; Hay carried) | X + H |
| 900009 / 70 / f2 | d28 | 450, 540/600 | all four | Y |
| 900012 / 28 / f0 | d5 | 800, done | Clay 2/5 (3 roads built; none held), Hay 0/5 (10 in its city site) | L + X |
| 900016 / 47 / f3 | d13 | 725, done | Log 1/5, Clay 3/5 (2 in own store), Hay 0/5 (14 carried by own members, 10 in its city site) | H + L |
| 900018 / 59 / f4 | d28 | 300, 330/600 | all four (all in own stores) | Y |
| 900019 / 38 / f0 | d6 | 775, done | Clay 0/5 (3 roads built; none held), Hay 1/5 (27 in own stores) | X + H |

- **No site failed for want of a legal site** (all were placed; labour was complete on all 9 stalled sites that are not young). The binding gate is materials.
- **Hay locked in the city upgrade site.** The hall's level 2 needs Hay 10 and Stone 15. In 41 factions the hall's city site already held exactly 5 Hay on day 3 (the endowment). At day 30, 80 of 120 factions had an open city site holding Hay (5 in 51, 10 in 28). Upgrade sites never expire (D25.10 applies to level-1 road and HQ sites), and only 5 of 106 city sites completed. This took the HQ's Hay in 5 of the 9 stalled sites.
- **Clay: no collector is built.** Only 5 of 120 factions had a Clay collection building by day 30 (Log 39, Sheep 40, Hay 32). Factions whose vertex has a clay hex get no Clay endowment and collect none. Factions endowed with Clay spend it on roads, and a third road (split frontiers) leaves the hall short (900002 f2, 900012 f0 and 900019 f0 built 3 roads each).
- **Founders search for wares the site already holds.** Site contents are not perceivable (D25.22): a founder learns a ware is complete only from a refused contribution, and its plan restarts at the material list (Log, Clay, Sheep, Hay) after each interruption. Activity sample, seed 900006 f3 (10-seed run with this trace): from d19 the site held Log 5/5 and Clay 5/5, yet to d29 the founders' top activities were `Obtain Clay: look for Clay` and `contribute Log` (walking to give a Log the site no longer needs), while Sheep 2/5 and Hay 0/5 were missing. Seed 900002 f3: 42% of Found samples were `Obtain Log: look for Log` (no own Log anywhere).
- **Classification by site:** 3 young (Y). Of the 9 stalled: 5 have Hay locked in their own city site (L), 6 lack a ware the faction does not hold at all (X), 5 have a missing ware in their own stores or hands (H). Most sites have more than one cause, so a single fix does not complete them (see the experiment below). In the task's terms: no "no legal site" case among HQ sites; "materials inaccessible" (L, X) at 8 of 9; "heuristic" (H) at 5 of 9.

### Compared with the fixture
`D25_FoundingFixture` forces Crowd 1000 and the same vertex for all 12 persons every tick (no 4-day abandonment, no split frontiers). It puts Log 20, Clay 11, Sheep 5 and Hay 4 in the hall bin (more Log than the endowment), with no other tribe. The natural runs differ on each point: 342 of 619 frontiers abandoned, 81 factions with 2+ vertices at once, an endowment of exactly 2 roads + 1 hall, and the endowed Hay taken by the city site before any HQ site exists.

## Fixes tried and dropped (not committed)
1. **A site's Full refusal skips that ware in `WorkSite`** (contribute-carried loop and Obtain loop; road and HQ sites; HqMode 1). 10-seed endow-1 smoke: road sites 105 placed / 19 completed, HQ sites 8 / 0 completed (baseline 97 / 18 and 8 / 0). A new fixture test (the HQ site's Log and Clay filled; repeated Full refusals counted) saw 6 Full refusals and 0 repeats **with and without** the change, so it did not tell the rules apart. Dropped: no measurable effect and no discriminating test. (`PlanBuild` already skips Full wares for road and HQ sites; the waste is the walk before the first refusal, which needs the site's contents to be known.)
2. **B3 corridor join**: in `ChooseHqVertex`, an own road site remembered on a corridor edge counted like a believed road. 10-seed smoke: counts and alive totals identical to the baseline (the bonus never changed a choice). Dropped.
3. Scratch experiment only (not a fix; source restored): no hall L2 (city) upgrade candidate. 10 seeds: road sites 110 / 24 completed, factions with a road 12, HQ sites 8 / 0 completed (baseline 97 / 18, 9, 8 / 0). Freeing the Hay is not enough: Clay held by nobody and sheep on the ground still stop the sites.

## Owner questions
1. **City sites lock HQ materials.** Should a level-2 (upgrade) site expire like level-1 sites (D25.10, materials spilled), or should the hall's city upgrade not start before the founding (a heuristic priority)? Either needs a ruling: the first is a sim rule, the second is policy. Evidence: 80 of 120 factions hold Hay in an open city site at day 30; 5 of 106 city sites complete.
2. **The endowment's scope (D25.9).** It endows only wares the start vertex does not produce, and exactly 2 roads + 1 hall. Native Clay is never collected (5 of 120 factions build a Clay collector in 30 days), and any extra road or city use drains the endowment. Should all four wares be endowed, or with a margin? Or is collection the intended gate (in which case 30 days is too short to judge)?
3. **Site contents (D25.22).** Founders cannot see what a site still needs, so they fetch wares it already holds. Should a percept field for a site's missing material class be allowed, or should it stay as is and the persons learn by refusal?
4. **Split frontiers (B3).** 81 factions held 2+ vertices at once, and the simple join (fix 2) did not change choices. A faction-wide shared choice needs a rule for how persons agree (communication or a shared sign), which is a design decision.

## 20-seed A/B (final code: b8ab33a behaviour plus the trace; Release build `out/bin_a0b_final`, built with `--no-incremental`; outputs `out/a0b_ab/A.json`, `B.json`, traces `traceA`, `traceB`; not committed)
Command (both arms): `god-train heuristic --tribes 6 --persons 12 --days 30 --hq 1 --seeds 900001-900020 --endow-missing 0|1`. All 20 seeds finished in both arms (about 5 min each). Adults were 72 on every seed. The B arm's 20 run hashes equal those of an earlier B run in this session made without the later trace additions, so the trace does not change the run. WP2 figures are from the "D25 WP2 A/B, 20 seeds" section (tree cc2d81a).

| sum over 20 seeds (120 factions) | WP2 A | A0b A (endow 0) | WP2 B | A0b B (endow 1) |
|---|---|---|---|---|
| road sites placed / completed / expired | 231 / 1 / 182 | 196 / 3 / 110 | 233 / 22 / 171 | 199 / **42** / 83 |
| factions with a completed road | 1 | 1 | 12 | **22** |
| HQ sites placed / completed / expired / open at day 30 | 0 / 0 / 0 / 0 | 1 / 0 / 0 / 1 | 11 / 0 / 6 / 5 | 12 / 0 / 2 / 10 |
| `found_hq_chosen` / `found_hq_joined` | 563 / 0 | 568 / 0 | 616 / 14 | 619 / 21 |
| city (upgrade) sites placed / completed | 98 / 5 | 98 / 6 | 106 / 7 | 106 / 5 |
| **factions with one or more new HQs by day 30** | **0** | **0** | **0** | **0** |
| alive at day 10 / at the end | 2023 / 4012 | 2026 / 4030 | 2010 / 3984 | 2023 / 3959 |

- The changes since WP2 (WP2b B1/B2, A0's three fixes and the expiry rule) doubled the completed roads in B (22 -> 42) and the factions with a road (12 -> 22), and cut expired road sites (171 -> 83). HQ sites are placed about as often (11 -> 12) and expire less (6 -> 2), but **none completes in 30 days in either arm**.
- Arm A (no endowment) still completes almost no roads (3, in 1 faction). One HQ site was placed.
- 2 arms, the same 20 seeds; no significance test.

## 60 days, endow 1, seeds 900001-900010 (`out/a0b_ab/B60.json`, `trace60`; not committed)
| sum over 10 seeds (60 factions) | 60 days |
|---|---|
| road sites placed / completed / expired | 194 / 31 / 122 |
| factions with a completed road | 14 |
| HQ sites placed / completed / expired / open at day 60 | 12 / **2** / 6 / 4 |
| factions with a new HQ | **2** (900003 f0 on day 44, 900007 f3 on day 47) |
| alive at day 10 / at the end | 997 / 3256 |

- **The first natural second HQs**: both completed sites were the ones classed H or Y at day 30 (900007 site 48: the missing Clay and Sheep lay in its own stores; 900003 site 56: young). The sites classed L or X at day 30 (900002 sites 48 and 52, 900006 site 49) expired by day 52, with Hay 0/5 and the faction holding no Hay outside its city site. This fits the classification: H sites complete slowly; L and X sites do not.
- At day 60, 41 of 60 factions still had Hay in an open city site.
- 10 seeds, one arm; no significance test. Adults were 72 on every seed.

## Pins
No re-pin: no sim or brain code changed. The unified default (`PinnedDefault2dValue`) **03e10ab1b1dc0a22 holds**; `--hq 0` ef04e6d722428bc3, OldDefault 003fa1414182708a and the legacy pins (SmokeParity, C1) hold.

## Tests (Debug, fresh `--no-incremental` build)
- `check-game-compile.ps1`: 0 errors.
- Targeted set `D25|D23|D20|D18Tests|D19|HeuristicBrain|SmokeParity|C1Run|WP4_OldDefault`: **71/72**, 27 min (out/a0b/targeted.txt). The one failure is `HeuristicBrainTests.H1_H2_H3` (`Collected >= 2`, was 1): the R115 open gate, unchanged. `D25_FoundingFixture` passes.
- God.Sim.Tests `StaticAudit|UN0Foundation`: 23/23.
- No new test: the observer is diagnostic, and the two fixes tried were dropped (the test written for fix 1 did not tell the rules apart and was removed with it).

## Not done
- No fix committed (see "Fixes tried and dropped" and the owner questions).
- The road step's placement failures (findings x228 / x124) and the 25 factions with a vertex but no road site were not traced per site.
- The full suite and hq-geometry --d23 were not run.

---------------------------------------------------------------------------------------------------------

# D26 physical feasibility (3 Dec)

Owner D26.5: finish the D23 physical work (WP2.3 corridor access) and prove the physical chain with controlled mechanical fixtures (scripted primitive controls, no brain). Natural founding stays a Phase 3 benchmark; the heuristic was not touched. No sim code changed.

## Corridor-access report (`god-train hq-geometry --d23`, `DotNet/God.Train/Scenario/HqCorridor.cs`)

Read-only, on the wilderness start (`ScenarioCheck.Build`, Dev 0, Prim 6, 12 per tribe; HqMode 1, nothing stepped). Per start HQ it lays hypothetical completed own roads on a throwaway state and asks the real rules (`RoadRules.RoadStatus`, `HqRules.InArea`, `Sites.SiteStatus`). A raw type is **accessible** when a legal collector site for it stands inside the faction's area within the collector's CollectRadius of one of its raw nodes. This is the physical rule: `CollectionGate.Find` refuses any raw collection without a collector within its radius, and a collector may only be placed inside the placer's area (D20.3). Stages: S0 the start (r 6); R1 one road (best over every legal edge); R2 two roads (every legal path); R3 three roads; H2 a second completed HQ on a road-connected distance-2 vertex; C the start hall as a city (r 10, no roads). The stages are cumulative unions over paths, except the "one path" rows. Run: seeds 900001-900020, 120 start HQs, 1.1 s (out/d26/corridor.txt and .json, not committed).

| stage | Log | Clay | Sheep | Hay | Stone | all four HQ materials | road materials (L+C) |
|---|---|---|---|---|---|---|---|
| S0 start r6 | 37 | **5** | 39 | 31 | 35 | 0/120 | **1/120** |
| R1 +1 road | 55 | 21 | 59 | 53 | 51 | 0/120 | 9/120 |
| R2 +2 roads | 85 | 41 | 86 | 85 | 73 | 11/120 (union of paths) | 28/120 |
| R3 +3 roads | 97 | 66 | 101 | 105 | 94 | 34/120 | 54/120 |
| H2 +2nd HQ | 94 | 49 | 97 | 99 | 80 | 21/120 | 38/120 |
| C city r10 | 57 | 14 | 62 | 50 | 47 | 0/120 | 9/120 |

- Every start HQ has 3 legal first road edges, and every faction has at least one connectable distance-2 HQ vertex (5-6 per faction): **geometry and road legality never block expansion.**
- **Own hexes are often not accessible at r 6:** of the factions whose vertex touches a type, S0 reaches Log 37/62, Clay **5/54**, Sheep 39/65, Hay 31/55, Stone 35/48.
- **Clay is the binding type.** The refused in-area collector candidates at S0 are 307 for clay, 278 of them a water point on the node: wetland nodes are all fresh water (R90), and `GuaranteeShelterSites` guarantees one free clay site per wetland cluster, but not one inside a start area. The other types are refused for terrain (`BadSite`: the node is on another hex) or because no raw node is within reach.
- **Self-sufficient expansion is physically impossible from the start on every seed:** only 1/120 factions can build its first road (Log and Clay) from its own S0 access. 0/120 can then, on one 2-road path to a connectable vertex, reach all of Log, Clay, Sheep and Hay. Even ignoring the road materials, 2/120 have such a path. City materials (Hay and Stone) are both accessible at S0 for 4/120.
- Missing after 2 roads (cause): Log 35/120 (no raw in reach 35); Clay 79/120 (water point or terrain 35, no raw in reach 44); Sheep 34/120 (no raw 34); Hay 35/120 (no raw 35). Another faction's start area has the missing type for Log 30/35, Clay 15/79, Sheep 33/34 and Hay 32/35. Anyone may use any collector (affiliation is not ownership), so exchange or another faction's collector is a physical route for Log, Sheep and Hay. It is not one for Clay: across all 120 start areas only 5 have a clay collector site.
- Per seed (factions of 6): first road from own access 0 on 19 seeds and 1 on 900011; all four within 2 roads (union) 0-2; one 2-road path with all four only on 900009 and 900011 (1 each).
- **Answer to "can each faction physically access the materials needed to expand under the current rules?": no.** Without an endowment (D26.2 arm a), a faction's first road needs Log and Clay from outside its own collector reach (another faction's collector, exchange, or the endowment). Arm (b), `--endow-missing 2`, supplies 2 roads and 1 HQ physically. After that, two roads reach all four HQ materials on one path for only 2/120. Expansion therefore depends on exchange and cooperation (Phase 3 behaviour), or on raw access rules (an owner question, below).
- The tool counts collector access only. It ignores ground lots, other factions' existing buildings (none at the start), and the legacy hand-gathering paths (not live in the unified motor).

## Mechanical chain fixtures (`DotNet/God.Runner.Tests/D26ChainTests.cs`, 7 tests, all pass)

Every step under test runs through scripted primitive controls on `PrimitiveFixture` (no brain decides). Materials are declared fixture goods (`ProduceReason.Placed`), so the goods ledger shows exactly what was consumed. Each test ends with `SimInvariants` empty (C1 ledger, Geo-1/Geo-2).

| step | test | result |
|---|---|---|
| (a) road: place, 3 Log + 3 Clay, labour 120, completed edge | `Chain_a_Road_...` | pass. The road record carries the edge's 13 nodes, `NodeRoad` and network join; LabourContributed sums to 120; Placed = Built = 3 each; 187 ticks for one person. |
| (b) area through roads, not before | `Chain_b_AreaExpansion_...` | pass. Seed 31, faction 0, roads 170 then 158: a clay collector site (node 31658) outside the r6 circle is BadSite before (rules and motor). It stays BadSite with the second road one clay short. It becomes Accepted when that road completes (by the corridor, not the circle). It is BadSite for faction 1. Placed through the motor. |
| (c) extraction in the new area | `Chain_c_...` | pass. The collector is placed, supplied and laboured in the corridor. Raw clay node 142, outside the area before, is collected (RawCollected reserved in the new collector; hex `CollectedEver` and ledger `Collected` +1) and deposited. Geo-1/Geo-2 hold. |
| (d) connected HQ | `Chain_d_...` | pass. The hall is BadSite with 0 and with 1 road, Accepted with 2 roads built through the motor. The HQ site opens no area. 5 Log + 5 Clay + 5 Sheep (led) + 5 Hay and 20 labour units complete it. Built = cost per ware = Placed; the site bin is gone. The new radius-6 circle opens; the hex shared with the start HQ gets factor 2. |
| (e) city L1 -> L2 | `Chain_e_...` | pass. Hall row slot 3, 10 Hay + 15 Stone, labour; level 2, Citadel, radius 10 (a node 8-10 steps out enters the area); Built = cost; weight 2 on its three hexes. |
| (f) settlement / city weighting | `Chain_f_...` | pass. Same seed, same 6/8 hex, 6 days, drained: issued (and materialised) **126 / 252 / 252 / 378** for 1 settlement / 2 settlements / a city / a city + settlement = **1 : 2 : 2 : 3** = k = max(1, Σw). The HQs are put down directly; their construction is (d) and (e). |
| (g) cooperation | `Chain_g_...` | pass. Road site: a brings 3 Log and b 3 Clay at the same time, then both labour. **89 ticks together against 177 alone**, for the same faction and for two factions. Both are recorded (MaterialContributed per actor, LabourContributed from both, summing exactly to the 120 need) and both are provenance; the road keeps the placer's affiliation. |

No mechanical bug was found, so no sim change and no pin moved.

## Unresolved

1. **Clay access (owner question, R121.2):** wetland nodes are all water points, so a clay collector rarely fits inside a start area (5/120). Options: let a clay collector stand on a water-point node, guarantee one clay site per wetland cluster within the nearest HQ area, or keep the scarcity and rely on exchange. Not changed (meaningful scarcity, D23.7).
2. Self-sufficient expansion from the wilderness start is 0/120 under the current rules even with roads. Arm (a) needs cross-faction exchange or use of foreign collectors for the first road. This is Phase 3 behaviour, the benchmark, not a mechanical gap: (g) shows cooperation works physically.
3. The corridor (2 steps) adds little: R1 adds Clay for 16 more factions, and R2 41 in total. A wider corridor or a road-end clearing would change this. That is tuning (D23 provisional), not done.
4. The chain fixtures use declared goods for materials (fixture supply). Collected-and-hauled supply is proven separately in (c), not end-to-end in one world.
5. Not run: the full suite and Unity EditMode.

## Tests (Debug)
- `check-game-compile.ps1`: 0 errors.
- `D26ChainTests` alone: 7/7.
- Targeted God.Runner.Tests set `D18Tests|.D20|D23Tests|.D25|.D26|StaticAudit|F1Neutrality|M5Neutrality`: **68/68**, 9 min 48 s (out/d26/targeted.txt). No pin moved (no sim change).

# R122 clay access: a raw collector on a water point (3 Dec)

**Cause.** `Sites.SiteStatus` refused any node holding a building, site, **water point**, forage place or raw node (`Assets/God/Sim/Unified/Construction/Sites.cs:86` before the change). Wetland nodes are all fresh-water points (R90), so a clay collector almost never fitted inside a start area. `HqCorridor` asks the real rule (`Sites.SiteStatus`); it only labels the refusal, so it needed no change.

**Rule (lead R122, provisional).** A raw collector (`Sites.IsRawCollector`: level 1 collects a ware and the design is placed by Terrain or Coast, the same test as `World.CollectorOf`) ignores a water point on its node: it is an open yard. Every other design still refuses a water-point node. The water point stays where it is and stays usable (drink and wash at Touch reach are unaffected by a building). World generation is unchanged: `GuaranteeShelterSites` still removes a water point when every candidate holds one (now unnecessary for raw collectors; left, as removing it moves world generation). Fixture `D26ClayWaterTests` (1/1): a clay collector placed through the motor on a fresh water point, built, then drinking and washing there succeed; a dwelling still refuses the node.

**Corridor report before/after** (`god-train hq-geometry --d23 --seeds 900001-900020`, 120 start HQs; before = `out/d26/corridor.txt`, after = `out/d26/corridor_r122.txt`, not committed):

| stage | Clay before | Clay after | road (L+C) before | after | all four HQ materials before | after |
|---|---|---|---|---|---|---|
| S0 start r6 | 5 | **32** | 1/120 | 7/120 | 0/120 | 0/120 |
| R1 +1 road | 21 | 51 | 9 | 20 | 0 | 1 |
| R2 +2 roads | 41 | 76 | 28 | 52 | 11 | 23 |
| R3 +3 roads | 66 | 94 | 54 | 75 | 34 | 50 |
| H2 +2nd HQ | 49 | 87 | 38 | 66 | 21 | 41 |
| C city r10 | 14 | 50 | 9 | 21 | 0 | 0 |

- Refused clay candidates at S0: 307 (278 water point) -> 13 (12 BadSite, 1 Occupied). Clay missing after 2 roads: 79/120 (35 blocked, 44 no raw in reach) -> 44/120 (0 blocked).
- First road from own access 1/120 -> 7/120; a 2-road path with L, C, S, H 2/120 -> 4/120; self-sufficient second HQ 0/120 -> 1/120. The other types are unchanged (Log, Sheep, Hay, Stone the same at every stage; Fish R1 82 -> 90).
- Clay is no longer refused for water; what remains binding is distance (no clay raw within reach) and the self-sufficiency of expansion, still mostly an exchange question (D26.5 unresolved 2).
