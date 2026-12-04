# D28 WP2: exact performance optimisation

Branch `d28-perf`, from `unity/poc` at `e033f2f`. Each change is exact. Decisions and final hashes are identical to the D28 WP1 baselines in `d28/`.

**Timing caveat.** The machine was shared with two other agents during this batch, so the timings are indicative only. Before/after pairs were run back to back on the same machine, one pass at a time.

**How the bench was run:** `god-train bench --mode minimal --seed 900001`.
- p72: `--tribes 6 --days 10`.
- p450: `--scenario developed,stock:2 --days 4`.
- s/day is the steady-state mean.
- The raw JSONs are in `out/d28/opt/` and are not committed.

## Batch 1: planner hot path

| step | commit | p72 s/day before -> after | p72 alloc MB/day | p450 s/day before -> after | p450 alloc MB/day | hash equal |
|---|---|---|---|---|---|---|
| s0 same-machine baseline | e033f2f | 2.145 | 8.3 | 15.334 | 88.0 | yes (baseline) |
| s1 per-scope memos (InstallTarget, StationReachable, WareKnown, GoodValue, InputCost depth 0 stamps) | cd1653c (part) | 2.145 -> 2.409 (noise) | - | 15.334 -> 14.664 | - | yes |
| s2 catalogue indexes (Design, ClassOfWare, ToolRowsOf/ToolPeers, MaterialDesigns, RecipeIndex) + store-sighting, LeanForesight and KeptFood memos | cd1653c (part) | -> 1.689 | - | -> 11.339 | - | yes |
| s3 RecipeUse index (the O(Made^2) loop in ExpectedUse), nested InputCost memo, Path Add+Reverse instead of Insert(0) | cd1653c | -> 1.213 | 8.8 | -> 8.074 | 88.2 | yes |
| **batch 1 total** | cd1653c | **2.145 -> 1.213 (1.77x)** | 8.3 -> 8.8 | **15.334 -> 8.074 (1.90x)** | 88.0 -> 88.2 | yes, all six sizes |

The s1 to s3 steps were measured one at a time but committed together in `cd1653c`. No alloc figures were recorded for s1 and s2. Allocation did not fall: most of it (about 1.2 KB per decision) is the `HPlanStep.Why` and `Finding` strings, which batch 1 leaves alone (see "Declined").

This table compares all six sizes in minimal mode, from the WP1 baseline (`d28/baseline_summary.csv`) to batch 1 (`cd1653c`). Each final hash is identical to its baseline.

| size | s/day before -> after | speedup | alloc MB/day before -> after | final hash |
|---|---|---|---|---|
| p12 | 0.425 -> 0.353 | 1.20x | 1.5 -> 1.7 | e030785f76c2849c |
| p72 | 2.143 -> 1.267 | 1.69x | 9.1 -> 8.4 | 00d3017102bc24ee |
| p225 | 7.295 -> 3.786 | 1.93x | 38.0 -> 37.2 | 2202decc9684adee |
| p450 | 15.275 -> 7.623 | 2.00x | 88.0 -> 88.2 | f7d69ec2dc97295d |
| p600 | 19.12 -> 9.785 | 1.95x | 136.6 -> 137.1 | 3381efbf7f9373bd |
| p1200 | 36.353 -> 21.765 | 1.67x | 364.9 -> 365.6 | df91015064cd95d5 |

## Caches and their invalidation keys

All of these are in `Assets/God/Sim/Unified/Brain/Heuristic/HeuristicPolicy.Memo.cs` and `CatalogueMeans.Index.cs`.

**Per-scope memos.** A scope is one candidate-scoring pass in `Choose`:
- It opens after `_cands.Clear()` and closes before `_cands.Sort`.
- `Decide` also closes it on entry.
- Each scope has a fresh `long` id that is never reused.
- Inside a scope nothing the memos read is written; planning and execution run outside it.
- `InvalidateScope()` drops everything, for any code that must mutate mid-scope.

| memo | key | notes |
|---|---|---|
| `InstallTarget()` | scope | |
| `StationReachable(design)` | scope, design - 2000 | |
| `WareKnown(w, depth 0..2)` | scope, ware, depth | |
| `GoodValue(w)` | scope, ware | on a hit the `PreserveChosen` counter delta of the miss is replayed |
| `InputCost(w, depth 1..3)` | scope, ware, depth | |
| `InputCost(w, 0)` | (actor, tick, generation stamp) | the existing per-decision memo; the Array.Clear became stamps |
| `SeenStores(w)`, `KnownStock(w)`, `SeenInStore(w,tick)` | scope | one memory pass building per-ware fresh store-sighting counts (TakeMiss excluded) |
| `LeanForesight()`, `KeptFood()` | scope | |
| `RecipeUse(w)` | scope-independent index plus live `KnowsRecipe`/`Valued` calls | same call order as the original loop, so the `Valued` bits match |

**Catalogue indexes.** These belong to the `CatalogueMeans` instance:

| index | key |
|---|---|
| `Design(id)` | `Designs.Count`; when an id repeats, the first entry wins, as in the linear scan |
| `ToolRowsOf(w)`, `ToolPeers(tr)` | `ToolRows.Count` |
| `UsersOf(w)` | `Made.Count` |
| `MaterialDesigns(w)` | `Catalogue.Buildings.Count` |

**Static tables.** These are immutable `ReadOnlyArray`s built from the generated catalogue:
- `CatalogueMeans.ClassOfWare`
- `UnifiedLife.RecipeIndex`

The original linear scans are kept as `*Linear` / `*Scan` / `*Core`.

## Cross-check

- Run any heuristic run with `--memo-check 1`. This sets `HRunSpec.MemoCheck`, which sets `HeuristicPolicy.MemoCrossCheck`, which in turn sets `CatalogueMeans.CrossCheck`.
- The check is off by default.
- When it is on, every memo hit and index answer is recomputed by the original code with memos bypassed. Any difference throws `MemoMismatchException`.
- The bench JSON reports `memo_hits`, `memo_misses`, `memo_checks` and `memo_cross_check`.

Tests are in `DotNet/God.Runner.Tests/D28MemoTests.cs`:
- `developed3,stock:2`, 2 days, checked: the hash equals the D27 pin.
- Wilderness with 6 tribes, 3 days: checked equals unchecked, including the replayed counters.
- An exhaustive check that every catalogue index equals its linear scan.

**Rule for Phase 3.** When a value source or belief changes, do one of the following:
- write it before the scope opens;
- call `InvalidateScope()`.

When a counter is incremented inside a memoised function, add it to the hit replay. Then run the D28 memo tests or `--memo-check 1`.

## Declined (not exact, or not safely exact)

- **Early-outs in `GoodValueCore`.** They would silently bypass any value source that Phase 3 adds.
- **Removing or deferring the `Why`/`Finding` strings.** Not hashed but saved; the change is invasive and is left for a later decision.
- **Binary-search id lookups in perception** (`Percept.WaterOf`, `BuildingById`, `ForageWare`, `ResolveTarget`). These are about 28 µs per decision at p450 and are exact only with unique ascending ids. They overlap batch 2's binary-search item and are left there; that batch needs a uniqueness test.
- **The pathfinding `_prev` full clear.** Left to batch 2.

## Remaining hotspots after batch 1 (p450 profile)

The approximate cost per decision, in µs:

| hotspot | µs per decision |
|---|---|
| perception (Sense/Encode) | ~28 |
| GoodValue misses | ~17 |
| InputCost depth 0 | ~11 |
| path | ~11 |
| AddSocial | ~9 |
| plan/execute | ~9 |
| InvestmentValue, one memory pass per design | ~8 |
| needs, ReliefEfficacy and Known | ~6 |

Also visible:
- `SimpleSpatialIndex.RebuildCore`, 5%;
- `TellAction`/`ExecExplore`, about 10% together;
- `Goods.BinById`, 3%.

These are candidates for batch 2.
