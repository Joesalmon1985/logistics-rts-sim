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

## Batch 2: sim-core cost and memory

Branch `d28-perf` from `unity/poc` `b66a819`. Mid-batch, `unity/poc` `32aa276` (the long-run batch 1) was merged in at `fecff91`.

Every step is exact: at every bench size the final hash equals the WP1 baseline. Bench settings are those of batch 1:
- p1200 is `--scenario developed,stock:2,founders:40 --days 2`;
- the raw JSONs are in `out/d28/b2/`.

The machine was again shared with the other agents, and up to two other `god-train` processes ran during some passes. Treat the timings as indicative. The memory and hash figures do not depend on load.

Column notes:
- "MB/person" is the live heap at the end of p1200 divided by the 1,200 persons ever lived, about 10 MB of it fixed.
- "hash ms" is one full `StateHash` at the end of p1200.

| step | commit | s/day p72 | s/day p450 | s/day p1200 | MB/person | hash ms p1200 | alloc MB/day p1200 | hash equal |
|---|---|---|---|---|---|---|---|---|
| before (batch 1 end; WP1 memory and hash) | b66a819 | 1.267 | 7.623 | 21.765 | 0.50 (604 MB) | 2,765 | 365.6 | yes |
| W3-2 sparse mind maps, run-folding mind hash | ea3f62b | 1.459 (\*) | 8.424 (\*) | 22.511 | **0.082 (98 MB)** | **256** | **112.6** | yes |
| W3-1 living roster, binary-search lookups, no dead-holder scan, draw keys | bee06c0 | 1.233 | 7.280 | 21.271 | 0.082 | 260 | 112.7 | yes |
| path-search stamps, indexed tell topics | 15426a5 | 1.101 | 6.505 | 21.299 | 0.082 | 267 | 112.7 | yes |
| gesture attention over the hearers near the speaker | 31e3305 | 1.105 | 6.837 | **13.009** | 0.082 | 201 | 114.1 | yes |
| **batch 2 total** | | 1.267 -> 1.105 (1.15x) | 7.623 -> 6.837 (1.11x) | **21.765 -> 13.009 (1.67x)** | **0.50 -> 0.082** | **2,765 -> 201** | **365.6 -> 114.1** | yes |

(\*) The W3-2 pass ran beside another agent's `god-train` (one repeat of p72 gave 1.421). The paged maps add a page lookup to each map read, and its cost is within the noise. The later rows ran without that contention.

The state hash at p1200 was 7.6% of a day (2.8 s of 36.4 s) and is now 1.5% (0.2 s of 13.0 s). At p450 it went from 1,068 ms to 70 ms.

**Memory growth** (`AgentScripts/d28-bench.ps1 -Set memory`; final hashes equal WP1's):

| run | day | alive | ever lived | live heap before (WP1) | live heap now |
|---|---|---|---|---|---|
| m72, wilderness | 30 | 177 | 180 | 95.4 MB | 21.6 MB |
| m72 | 60 | 315 | 335 | 172.1 MB | 34.0 MB |
| m72 | 90 | 355 | 484 | 244.7 MB | 45.1 MB |
| m72 | 120 | 343 | 619 | 309.3 MB | 54.1 MB |
| m450, developed | 30 | 955 | 986 | 493.5 MB | 80.8 MB |

From day 60 to day 120 of m72, the living population is flat while those ever lived nearly double:
- The heap grew 0.34 MB/day; it was 2.3 MB/day.
- Each additional person ever lived costs about 0.07 MB; it was 0.48 MB.

What remains per dead person is the touched pages of their maps plus the Npc, UnifiedNpc and mind records. W3-5 releases those.

**Research run** (lead's like-for-like command): `god-train research --scenario developed3,stock:2 --needmask FFF --seed 900001 --days 100 --checkpoint-every 10 --stats-every 10`.
- The final hash is `51c9a4d194e0e975`, equal to the earlier run.
- Alive went 225 -> 651, with 1,151 ever lived. Without `--hash-every`, `hashes.csv` has only its header.
- Peak heap was 131 MB (end 118 MB); it was 580 MB.
- The slowest day took 11.8 s; it was 35 s.
- The whole run took 726 s.
- The last checkpoint is 15.5 MB gzipped.

### What changed (all exact)

- **W3-2 mind maps.**
  - `HeuristicMind.Terrain`, `Passable` and `Visited` are now `NodeMap<T>`.
  - A node map is paged in 64-node pages. A page is allocated at the first non-default write.
  - The indexer keeps the dense array's semantics, including out-of-range exceptions, and has `Length`.
  - The state hash still emits every node in order. `StateHasher.AddRepeat` folds runs of 0 and -1 exactly:
    - an FNV-1a step over a run of one byte is `h -> h * P^m + A(low byte)`;
    - `FnvRun` holds the doubling tables as `ReadOnlyArray`.
  - **Save format unchanged:** `NodeMapConverter` writes and reads the dense JSON (int arrays and base64), so old saves load, and neither `SaveFile.CurrentVersion` nor any mind version changes.
- **W3-1.**
  - `PopulationState.Living` is the living roster, in ascending id order. It is a private cache, never saved, and rebuilt after a load or any outside change to `Npcs`:
    - births are inserted where `Spawn` inserts them;
    - deaths only flag the roster;
    - the dead are compacted at the start of the population tick only.
  - Seventeen per-tick or per-day scans over every Npc ever born now iterate it. Each keeps its alive check: the person loop, day start, who-is-where, spatial rebuild, social think, contacts and day pass, gestures and attention, life cycle (tick, day end, attend, fouling), the allowance row and the lot lookup.
  - `BuildingById`, `SiteById`, `BinById` and the percept's `WaterOf`/`ForageWare` use binary search first and fall back to the scan on a miss. Ids are unique and ascending, which the test checks.
  - The dead-holder scan in `Take` is removed. Invariant U-C4 now asserts that a dead body carries nothing. Kill spills the carry, and `Goods` fits nothing into a dead carry.
  - `DrawKey.TickId` replaces `tick*4096 + (id&4095)` in `Brain` (observe) and `Social4` (told). It is identical for every id below 4096, so no pin moves, and it stops aliasing above 4096.
- **Other hot spots.**
  - `Navigate`/`Reposition` mark visited nodes with a per-search stamp, replacing a full clear of the lattice per search.
  - `TellAction` finds the place topic of a class through a per-call class slot, instead of scanning the topic list.
  - `Messages.Deliver` tests a listener's attention over the living within 2 x sight of the speaker, instead of over everyone. The argument is the triangle inequality, and the count does not depend on order.

### Cross-checks

`--memo-check 1` turns on every check, which throws on a difference:
- the planner memos;
- `HeuristicMind.HashCheck`: every mind hash is also walked node by node;
- `PopulationState.LivingCheck`: the roster against `Npcs` on every read; the old dead-holder and dead-carry scans; attention against the full scan;
- `UnifiedState.LookupCheck`: id lookups against the linear scans;
- the tell topics against the old scan.

All are properties or private fields: not saved, hashed or restored.

Tests:
- `D28SparseMapTests`:
  - `AddRepeat` against the loop;
  - `NodeMap` against arrays, the hash, and the JSON shape and round trip.
- `D28RosterTests`:
  - after a checked developed3 run and a wilderness run with deaths: the roster equals the living, ids are ascending and unique, and no dead body carries anything (U-C4);
  - the draw key;
  - audit T10: 20,000 padded dead bodies keep a 12-person day within 3x plus 2 s (measured 0.96 s against 0.87 s), and the living live the same day.

### Not done in batch 2 (still hot or out of scope)

At p1200 after batch 2 (profile `out/d28/prof/b2_p1200`), the hot spots are:
- `SocialSim.Contacts`: about 7%. Each thinking person scans the living. It needs a live spatial bucket of bodies to become exact and cheaper, and positions change inside a tick.
- `GoodValueCore`, `InputCostCore` and `AddMake`: planner, about 12%.
- The `BulkMoveWithWriteBarrier` attributed to `Decide`: about 7%, still unexplained.
- `ExecExplore`/`Navigate` path: about 6%, including `Path.RemoveAt(0)`.
- `Percept.Encode`: about 2%.

Not attempted:
- incremental `SimpleSpatialIndex` rebuilds (now about 1%);
- `Goods`/`Resolver` lot lookups beyond the roster;
- `AddSocial`/`InvestmentValue` memory passes;
- lazy `Why`/`Finding` strings, which are saved in plans, so laziness must not change any recorded output.

`long` report counters (audit finding 11) were not in this batch's scope.
