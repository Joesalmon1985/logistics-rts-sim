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
