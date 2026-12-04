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

## Batch 3: release of the dead, overlay off, history-independent cost, hot spots

Branch `d28-perf`. It started from batch 2 (`98c5069`), and `unity/poc` `add3b8a` (the D28 addendum) was merged in at
`def83bf`. The owner addendum (`OWNER_DIRECTION_2026-12-04_D28_ADDENDUM.md`, A1-A7) changed this batch mid-run.

Commits:

| commit | what |
|---|---|
| `9a897c5` | W3-5: opt-in release of the dead (`--release-dead N`), the live hash, tests |
| `bc7601c` | history-independent motor and nursing, body buckets for contacts, `bench --pad-tombs K` |
| `169c7dd` | A1/A2: release and overlay-off are the research defaults; overlay-off proof; `d28-bench.ps1 -Set final`, `estimate_30k.py` |
| `73b1dd4` | the heuristic policy reads the percept in place (no struct copy per decision) |
| `a5bc2d2` | this report, the evidence, the estimates, `compare_release.py` |
| `fdafba4` | merge of `unity/poc` `a0e48ba` |

The machine was shared throughout. A long-run batch of five workers ran for the whole batch, and up to three of my own
evidence runs ran alongside. Timings are therefore indicative. Memory, checkpoint and hash-equality figures do not depend
on load. The lead's formal rerun is `AgentScripts/d28-bench.ps1 -Set final` on an idle machine (A6).

### A1: release of the dead

**Switch and defaults.**
- `--release-dead N` releases a dead person's working state N days after death. N = 0 is off, and N must be at least 1:
  `ReleaseDead` refuses fewer than `TicksPerDay` ticks.
- The setting is a run property (`PopulationState.ReleaseDeadAfterTicks`). It is not saved or hashed; it is applied again
  on resume from the run spec.
- It is off for ordinary heuristic runs, `bench`, tests and pins, so no pin moved.
- `god-train research` and `research-batch` record `release-dead=1` and `overlay=0` in the spec of a fresh run. The spec
  goes into `run.json` and every checkpoint, and a resume keeps it.
- An explicit `--release-dead 0 --overlay 1` gives the old runs.
- Note for the long-run stream: research state hashes under the new defaults differ from the old ones. The research
  hash `51c9a4d194e0e975` belongs to `--release-dead 0 --overlay 1`. The full state hash changes when a dead person
  is released or the overlay stores go; the live hash does not.

**When it runs.**
- At the start of each population tick, after `CompactLiving`, everyone who died at least N days ago is released, in
  order of death. The queue is private, in death order, and rebuilt after a load.
- Lineage D records are written when the death event is drained, in the tick of the death. With N of at least 1, the
  D record is complete a full day before the person is released.
- The proof checks this: every released person has its D record, and the D records are byte-identical with release on
  and off.

**What is kept per released person.**

| where | kept | dropped |
|---|---|---|
| `Npc` (Population) | every scalar (id, sex, birth and death ticks, cause, node, health, kin ids, household, faction, tribe, counters), `Life`, `Traits`, the learning traits, the (empty) carry slots, `Pedigree` (parents, founder line, inbreeding), the new flag `Released` | `Path`, `Drives`, `RewardSnap`, `EatenToday`, `DayTicks`, `DayDriveSum`, the three personal `Rng` streams, the legacy `Mind` |
| `UnifiedNpc` (Unification) | the row: needs, need remainders, motor fields, strikes, S3 bonds and close records, practice | `Brain` (the brain state); hashed as a tombstone marker |
| heuristic mind | its personality `P`, in `UnifiedState.MindTombs` (sorted by id; read by the research statistics of a window's newborns who died in it) | the mind: memory, maps, plans, path, goal stack, beliefs about others |
| UN6 overlay | nothing | the overlay store |
| on disk | lineage B (birth: parents, founder, generation, genome, traits) and D (death: cause, age, phenotype, personality, archetype, behaviour summary, strikes, knowledge) records, unchanged; the checkpoint holds the tombstone above | - |

Relationships held by the living stay as they were: kin ids, trust, grudges, told-to entries, memory entries about a
person, and bonds. They point at an id whose `Npc` row still exists and is still dead. No rule reads a dead person's
mind, overlay or brain state, which is why they can go. The tests check this:
- at release time, living minds hold hundreds of entries about the released;
- no control targets a long-dead person;
- gesturing at, targeting and remembering the dead behave identically.

**The live hash** (`GodSim.LiveHash(graceTicks = 1 day, withoutOverlays)`):
- It is the full state hash with every person who died more than one day ago left out of these parts:
  - the population Npc row, the legacy cognition and the learning parts;
  - the UnifiedNpc row, the heuristic mind and the overlay store;
  - all `MindTombs`.
- List counts cover only what is hashed. Everything else is hashed as in `StateHash`: the world, lots, buildings, crops,
  lineage counters, the living, the recently dead, the RNG streams, the tick and the pedigree of everyone.
- With `withoutOverlays`, the overlay list is hashed as empty and each brain's overlay id as 0. That is the A2 form, and
  the one the research runner writes to `live_hashes.csv` (`--live-hash-every N`). It sits beside the full state hash and
  the milliseconds of each.
- Released and unreleased runs of the same seed therefore have equal live hashes at every day end if, and only if, the
  living world and everything that rules can read is the same.

**Proof (tests, `D28ReleaseTests`, all pass).**
- `Release_KeepsTheLiveHash_AtEveryDayEnd` runs, for each world and seed, the same game twice in lockstep: old (no
  release, overlay on) and new.
  - Cases: developed3, wilderness and scarcity × 3 seeds with release; 3 overlay-off cases; 3 cases with both.
  - Each case runs 12 days, with culls at ticks 300 and 1,500, so that many people die early and are released mid-run.
  - At every tick, the event streams are equal (serialised JSON).
  - At every day end, the live hashes are equal.
  - At the end:
    - every released person has `Released` set, no mind, no overlay and no brain;
    - its `Life` and `Pedigree` are JSON-equal to the old run's;
    - living minds hold entries about the long dead: familiarity, trust, grudges, told-to, bond or ward, memory and
      deals (680 in developed3 seed 900001, for example);
    - controls aimed at a long-dead person are counted (0 in every case). Because the event streams are equal at every
      tick, any targeting of or gesturing at the dead would be identical anyway;
    - the invariants hold;
    - a save/load round trip keeps the hash;
    - a negative control (a changed living person) changes the live hash.
  - Results:
    - developed3: 84 culled and released; minds 225 -> 141.
    - wilderness and scarcity: 27 culled and released; minds 74 -> 47.
    - All 15 cases pass.
- `Research_DefaultReleasesAndDropsTheOverlay_SameFiles_AndResumesInAFreshProcess` runs `research` twice, old
  (`--release-dead 0 --overlay 1`) against the default.
  - The world is 6 tribes for 12 days.
  - The files are byte-identical: `events_daily.csv`, `stats.csv`, `stats_long.csv`, `lineage.jsonl`,
    `population_daily.csv`, `events_tail.jsonl`. So is the `live_hash` column of `live_hashes.csv`.
  - `run.json` records the defaults.
  - The run's two deaths (a mother in childbirth and a newborn) have complete D records (phenotype, knowledge,
    strikes; the adult's personality), written before release.
  - A resume in a fresh process from the day-7 checkpoint (tick 8,400, a day boundary, after the first release) equals
    the continuous default run file for file, state hashes included.
  - So does a resume from a mid-day checkpoint at tick 10,500, inside the grace period of the newborn who died at tick
    10,051 and is released at 11,251.
  - Both resumed runs also equal the old run in every file except the state hashes, and in the live column.
- `ReleaseDead_RefusesLessThanADay`, `OverlayOff_IsRefusedForTheMixedBrain`.
- `D28LongrunTests` state the new research defaults, and the explicit old options give the old spec (12/12 pass).

**300-day evidence (A1 and A2 together; final binary `73b1dd4`; outputs in `out/d28/rel2/` (not committed); script `d28/release_evidence.sh`; comparison output `d28/b3_release_evidence.md`).**
- Command: `god-train research --preset P --seed 900001 --days 300 --checkpoint-every 100 --keep 3 --stats-every 10
  --live-hash-every 1 --live-every 100 --quiet 1`.
- Each preset ran twice: with the research defaults (release + no overlay), and with `--release-dead 0 --overlay 1`.
- At most three processes ran at once, beside a five-worker long-run batch, so s/day is loaded wall time. The s/day
  figures also include the evidence's own two hashes per day.
- The comparison is `docs/unification/experiments/d28/compare_release.py`.

| preset | live hash equal at day ends | events_daily, stats, stats_long, lineage, population_daily | births / with a released parent / with a released grandparent (only) | deaths (D records) |
|---|---|---|---|---|
| developed3 | 300 of 300 | all byte-identical | 2,332 / 51 / 1,659 | 2,115 |
| wilderness | 300 of 300 | all byte-identical | 1,260 / 37 / 897 | 1,427 |
| C3 (scarcity) | 300 of 300 | all byte-identical | 391 / 9 / 277 | 537 |

- The release-only runs of the first binary (`9a897c5`, `--release-dead 1`, overlay on; `out/d28/rel/*-on`) produced the
  same five files byte for byte as the final binary's default runs, on all three presets.
- That makes it a second binary and a second configuration with the same outputs. It also confirms that the later
  motor, bucket and percept changes are exact over 300 days.
- "Released parent" counts a birth whose mother or biological father died at least a day before the birth. Those
  lineage B records (parents, genome, generation, founder line) are byte-identical, so reproduction across released
  ancestors, pedigree, inbreeding and founder-line statistics are intact.

Cost at days 100/200/300. "def" is release + no overlay; "old" is `--release-dead 0 --overlay 1`. Heap is the managed
heap after a full collection at the `--live-every` days.

| preset | day | alive | ever lived | minds def / old | heap MB def / old | checkpoint gz MB def / old | checkpoint JSON M chars def / old | state hash ms def / old | s/day def / old |
|---|---|---|---|---|---|---|---|---|---|
| developed3 | 100 | 651 | 1,151 | 664 / 1,146 | 62.1 / 97.4 | 8.27 / 14.78 | 232 / 395 | 79 / 150 | 7.57 / 8.06 |
| developed3 | 200 | 510 | 1,868 | 517 / 1,860 | 58.1 / 146.8 | 7.10 / 23.19 | 184 / 636 | 67 / 218 | 5.70 / 5.12 |
| developed3 | 300 | 442 | 2,557 | 449 / 2,547 | 54.7 / 190.0 | 7.03 / 31.54 | 164 / 869 | 76 / 308 | 6.86 / 7.42 |
| wilderness | 100 | 223 | 857 | 227 / 855 | 30.4 / 80.6 | 3.05 / 10.61 | 81 / 291 | 32 / 126 | 2.03 / 2.88 |
| wilderness | 200 | 337 | 1,303 | 339 / 1,297 | 46.9 / 120.2 | 4.77 / 16.07 | 122 / 442 | 52 / 185 | 3.11 / 4.89 |
| wilderness | 300 | 283 | 1,710 | 286 / 1,703 | 43.5 / 148.8 | 4.52 / 20.95 | 105 / 580 | 45 / 240 | 2.39 / 4.30 |
| C3 | 100 | 66 | 361 | 68 / 361 | 18.5 / 38.7 | 1.25 / 4.68 | 26 / 125 | 16 / 54 | 0.94 / 1.16 |
| C3 | 200 | 72 | 486 | 73 / 486 | 25.4 / 55.2 | 1.41 / 6.48 | 28 / 168 | 16 / 74 | 1.03 / 1.18 |
| C3 | 300 | 79 | 616 | 82 / 615 | 26.5 / 65.7 | 1.67 / 8.36 | 32 / 213 | 21 / 96 | 1.63 / 1.33 |

Whole-run wall time (loaded):

| preset | def | old |
|---|---|---|
| developed3 | 1,921 s | 2,102 s |
| wilderness | 1,147 s | 1,595 s |
| C3 | 421 s | 495 s |

What the table shows:
- With release, heap, checkpoint and hash track the living, not the ever-lived. For developed3 from day 100 to 300,
  the old run's heap grows 97 -> 190 MB with 1,406 more dead; the released run's falls 62 -> 55 MB with the living.
- Per released person, about 0.066 MB of heap, 0.33 M checkpoint characters (about 12 KB gz) and 0.11 ms of state hash
  go away (developed3, day 300: (old - def) / dead).
- The live-hash milliseconds (the evidence column) are equal on both sides, within noise: developed3 at day 300,
  58 / 51 ms.

### A2: the UN6 overlay in heuristic-only research

What the overlay touches in a heuristic-only game. This is from reading the code: `BrainDecider.Decide`, `Learner`,
`HeuristicPolicy`, `UnifiedHooks.UN6`.

| question | answer |
|---|---|
| shared or personal `Rng` draws? | none. `Learner.BeginThink/AddReward/Trace` and `BiasOf`/`Keys` draw nothing. The policy's `Rng` is drawn by the heuristic only. |
| read by rules, percepts or the heuristic? | no. The percept is built before the overlay pass and does not read the store. `HeuristicPolicy` reads neither `BrainPolicy.Bias` nor the store (it is not a `BrainPolicy`), so `bp` is null and `Bias` is never passed. `Imitate` writes only to the overlay. |
| events? | none. `BeginThink` gets a null sink, and no overlay code path adds to the event buffer. |
| timing? | none on the simulation. The overlay pass is pure bookkeeping between sensing and the planner. |

So it is behaviour-neutral for the heuristic-only brain.
- `--overlay 0` (`HRunSpec.Overlay`) sets `UnifiedState.OverlayOff`. This is a run property, applied again on resume.
- No store is made for anyone (`BrainDecider.Init`), and the founders' stores made at the start are dropped
  (`UnifiedState.DropOverlays`).
- It is refused for any policy other than `HeuristicPolicy`, so the mixed and trained brains keep the overlay.
- It is the default only in `research` and `research-batch`. The overlay code is unchanged.

Proof:
- `D28ReleaseTests`: three overlay-only cases and three release-plus-overlay cases, in lockstep with the old run. Event
  streams are equal at every tick, and the hash without the overlay stores (`GodSim.LiveHash(.., withoutOverlays: true)`)
  is equal at every day end.
- The research files test (byte-identical files, overlay off by default).
- The 300-day evidence below.
- The full state hash differs, by the stores alone.

Saving (p450 `bench --mode probe`, 4 days, same machine back to back):

| | overlay on | overlay off |
|---|---|---|
| steady s/day | 7.32 | 7.08 (-3.3%) |
| overlay learning phase | 0.886 s (2.8% of the day), 1.83 us per call | 0.012 s (0.04%) |
| live heap at the start (450 founders) | 15.5 MB | 14.5 MB (about 2.2 KB per person) |
| bench hash | `f7d69ec2dc97295d` (= WP1 pin) | `9a00ef9703a1fe5a` (no stores) |

### History-independent cost (item 2)

What still cost per dead person per tick after batch 2, found with `bench --pad-tombs K` (K tombstones added to a p72
world):
- `Motor.Tick` scanned every `Npc` row.
- `AliveCount` counted over `Npcs`.
- `Nursing` looped over `Npcs`.

Now:
- `Motor.Tick` visits the living roster plus the deaths since its last tick (`PopulationState.TakeMotorDeaths`, ascending
  id, so it visits in the same order as the full scan). It does a full scan on the first tick after a create or a load,
  and under `LivingCheck` it runs the full scan as well and asserts that both agree.
- `AliveCount` and `Nursing` go over the roster.
- With release on, a released person costs nothing per tick. Its remaining costs are the per-tick bookkeeping of the
  lists that hold it (none) and its share of the full state hash and checkpoint.
- The live hash leaves it out.

(Per-tombstone figures: see "30,000-day estimates" below.)

### Item 3: exact hot spots

Profile shares (`dotnet-trace`, sampled thread time, p1200 `bench --mode minimal --days 2`; batch 2 end
`out/d28/prof/b2_p1200` against batch 3 `out/d28/prof/b3_p1200_B`):

| hot spot | before | after | change |
|---|---|---|---|
| `BulkMoveWithWriteBarrier` in `Decide` | 6.6% | 0 (0.3% left elsewhere: occupancy lists, event drain) | the percept is read in place (`73b1dd4`) |
| `SocialSim.Contacts` | 4.1% | 1.4% (of which `BodyBuckets` 0.4%) | living bodies bucketed by node; hex-ring walk (`bc7601c`) |
| `List<int>.RemoveAt(0)` in `Navigate` | 0.6% | 0.6% | declined (below) |
| planner residue: `AddMake` (inclusive) / `GoodValueCore` / `InputCostCore` | 12.3% / 5.2% / 3.3% | 18.3% / 7.6% / 5.3% (larger shares of a smaller whole) | declined (below) |

- **The `BulkMoveWithWriteBarrier`.**
  - `HeuristicPolicy.Decide` copied the whole `Percept` struct (about twenty array references, the scalars and the
    hit buffer) into a field, `_p = p`, once per decision. On .NET 10, a struct copy with that many GC references goes
    through `Buffer.BulkMoveWithWriteBarrier`.
  - Now `BrainRuntime` keeps its percept in a `PerceptCell` (`ref Percept P => ref Cell.P`, so every `ref rt.P` caller is
    unchanged). `BrainDecider` passes the cell to `HeuristicPolicy.DecideIn`, and the policy reads `_p` by reference
    (`ref readonly Percept _p => ref _pc.P`).
  - Callers with their own percept (the mixed policy, tests) still go through `Decide(in Percept)`, which copies into
    the policy's own cell.
  - Nothing writes the runtime's percept during a decision: only `Sense` writes it, and that runs before the decision.
  - Exact: the p1200 hash is `df91015064cd95d5`.
  - Wall time, A/B on the loaded machine: A 17.2 / 18.0 s/day against B 16.0 / 18.4 s/day. That is within the noise, so
    the 6.6% profile share is the better measure of the gain.
- **`SocialSim.Contacts`.**
  - Each thinking person scanned all the living for bodies within its contact radius.
  - Now `PopulationState.Buckets` (a `BodyBuckets`) holds the living by node. It is rebuilt when a body moves
    (`BodyMoved()`, called at every node change: walking, motor steps, work, possession, households, divinity, orgs),
    when the roster changes, or when the tick changes. The query walks hex rings outward and keeps the result order
    (distance, then id).
  - Under `LivingCheck` (`--memo-check 1`) every query is compared with the old scan. p225 with `--memo-check 1` gives
    `2202decc9684adee`.
  - Exact at all six bench sizes.
- **`Path.RemoveAt(0)`: declined.**
  - It is 0.6%. The remaining path is saved and hashed in order (`HeuristicMind.Path` is a public list in the saved
    mind), so a head index would change the saved form or need a compaction rule on save.
  - Not worth a mind-format change for 0.6%.
- **Planner residue (`AddMake`, `GoodValueCore`, `InputCostCore`): declined in this batch.**
  - These are now the largest exclusive costs. They are already memoised per scope (batch 1).
  - The remaining exact savings would come from reordering the checks in `AddMake` (feasibility before value). But
    `GoodValue` and `InputCost` update public counters that runs report and carry across resume
    (`PreserveChosen` as `wp3_preserve_chosen`, the memo statistics), so reordering changes those counters.
  - The Phase 3 stream is also editing these functions now (`FoodAhead`, `CropChains`, `ForageOnlyFood`;
    `HeuristicPolicy.Phase3.cs`).
  - Any change here belongs to that stream's next merge, with `--memo-check` cross-checks.

### Revised 30,000-day estimates (A6)

`AgentScripts/d28-bench.ps1 -Set final` does the whole formal rerun in one command. It runs:
- the minimal baseline at all six sizes;
- the research configuration (`--release-dead 1 --overlay 0`) at 72, 450, 600 and 1,200;
- the history probe: p72 in the research configuration plus 0, 100,000 and 300,000 padded tombstones
  (`bench --pad-tombs K`, tombstones cloned from a living founder, with their mind tombs and pedigree records);
- then `docs/unification/experiments/d28/estimate_30k.py`, which writes `estimate_30k.md` from `summary.csv`.

Method (in the script's header):
- The living cost is the steady s/day, end heap, state-hash ms and save size of the `pXXXrel` runs.
- The history cost is a least-squares line over the padded runs: the cost of one tombstone in s/day, heap MB, hash ms
  and save characters.
- Ever-lived at day D is E = L × D / 60 (lifespan about 60 days; the 300-day developed3 run gives about 64).
- Wall time = D × s/day(L) + slope × E(D) / 2 × D.
- Heap, hash and checkpoint at day D are the living value + slope × E(D).
- Checkpoint gz is characters × 0.045. The 0.045 is the measured ratio of the 300-day released checkpoints (developed3
  0.045, wilderness 0.045, C3 0.055).

*Superseded by "Final idle-machine benchmark (A6)" below (idle machine, 4 Dec); the figures here are the loaded pass.*

This pass (`d28/b3_final_summary.csv`, `d28/b3_estimate_30k.md`; final binary, a loaded machine: the long-run batch was still running) measured, per
tombstone:

| measure | h72pad0 | h72pad100000 | h72pad300000 | per tombstone |
|---|---|---|---|---|
| steady s/day | 1.499 | 1.518 | 1.521 | 7e-8 s/day: none to measure (+1.5% for 300,000) |
| live heap at end | 19.7 MB | 190.6 MB | 538.2 MB | 1.73 KB |
| full state hash | 42 ms | 930 ms | 2,457 ms | 8.0 us |
| save | 24.9 M chars | 364.7 M | 1,044.3 M | 3,398 characters |

Before the motor and roster changes, 100,000 tombstones raised s/day from 1.54 to 2.54. Now 300,000 raise it by 1.5%.
The tick is history-independent.

| living L | s/day (living, this pass) | ever lived at day 30,000 | wall time | heap at day 30,000 | full state hash at day 30,000 | checkpoint at day 30,000 |
|---|---|---|---|---|---|---|
| 72 | 1.52 | 38,850 | 13 h | 0.1 GB | 0.3 s | 7 MB gz |
| 450 | 8.73 | 225,450 | 73 h (3.0 days) | 0.4 GB | 1.9 s | 40 MB gz |
| 600 | 8.66 | 300,000 | 72 h (3.0 days) | 0.6 GB | 2.5 s | 52 MB gz |
| 1,200 | 21.48 | 600,000 | 179 h (7.5 days) | 1.1 GB | 5.1 s | 105 MB gz |

Notes:
- History adds under 1% of the wall time at any L. Wall time is now the living s/day × 30,000.
- The p450 and p600 living figures come from a loaded machine and are inverted: p600rel 8.66 against p450rel 8.73,
  where p600 minimal was 12.2. The lead's idle rerun replaces them.
- On an idle machine, batch 2 measured p450 at 6.8 and p1200 at 13.0 s/day. Taking about 12% off for this batch's
  profile shares (percept copy 6.6%, contacts 2.7%, overlay 2.8%) gives about 50 h at 450 and about 95 h at 1,200. That
  is a projection, not a measurement.
- The checkpoint and its full state hash are per checkpoint, not per day. At one checkpoint every 100 days, 300
  checkpoints at about 5 s add about 25 min at 1,200.
- Compared with the WP1 baseline:
  - at 1,200 living: 303 h, now 179 h loaded (about 95 h idle, projected);
  - the memory ceiling (70 GB at 350 living) is gone: about 1 GB at 1,200 living;
  - the full state hash: about 5 minutes per call, now about 5 s;
  - the save: about 46 G characters, now about 2.4 G (105 MB gz).

### Item 4: exact batching of body, need, crop and resource updates (analysis)

What the per-tick world work is (p450 phase probe, 4 days, 1,080,000 person-ticks, 122,348 decisions):

| per-person-tick phase | us per person-tick | share of the day |
|---|---|---|
| body (Body, account) | 0.162 | 0.8% |
| needs (UN1) | 0.174 | 0.9% |
| life (infants, nights, closeness) | 0.098 | 0.5% |
| motor person tick (UN2) | 0.059 | 0.3% |
| combat person tick, compulsion | 0.051 | 0.3% |
| brain bookkeeping (UN6 due) | 0.122 | 0.6% |
| **all per-person-tick work outside decisions** | **0.67** | **about 3.4%** |
| world tick (dice, forage regrowth, crops) | per tick, 1.6 us | under 0.1% |

Findings:
- A person decides on about 11% of its ticks (68 decisions per person-day at p450). Decisions (sense, memory, planner,
  policy, path, submit) are about 90% of the day. The per-tick updates that batching could touch are about 3.4%.
- Needs: each channel adds `rate x multiplier` to a remainder and carries the whole points. Over k ticks with the same
  rate this is exactly one step of `k x rate` (integer division of the summed remainder gives the same whole points and
  remainder). The rate changes when the person falls asleep or wakes, and the multiplier at each day start. So needs
  could be advanced in exact blocks between those events. But the percept reads every need at every decision, and the
  thirst-damage and death checks read them every tick. A block can only end at the next decision, the next
  sleep/wake, the next day start or the next damage threshold crossing. That is a prediction the body would have to
  make, and the gain is bounded by 0.9%.
- Body: hunger, health and the day account are read by the same per-tick checks (starvation, death cause). Same bound,
  same constraint.
- Crops: already event-like. A crop stores its planted and ripe ticks; nothing runs per tick while it grows. The rot
  check walks the crops list each tick (cost under 0.1%).
- Resources: forage and deposit regrowth already run once per `ForageRegenIntervalTicks`, and the legacy
  `Regrow` once a day. They cost under 0.1%.

**Conclusion.** Exact batching is possible for needs (closed form between rate changes) but not worthwhile. The upper
bound on the gain is about 3% of a day, every block boundary must be predicted exactly, and each prediction is a new way
to drift from the pinned hashes. **Not implemented.**

### Item 5 / A7: event-driven processing (assessment)

1. The day is about 90% decisions and about 3-4% per-tick bookkeeping (above). An event-driven scheduler saves only
   the bookkeeping of persons who are not deciding.
2. A person mid-action (walking, working, sleeping) still has needs, health, injury and closeness that rules read
   every tick: thirst damage, starvation, infant care, the motor's progress. These would become scheduled wake-ups, one
   per kind of threshold.
3. Exactness needs the wake-up ticks predicted exactly, and the processing order inside a tick kept (ascending id
   inside each system). An event queue re-orders work unless it is a per-tick bucket in id order, which is the current
   loop.
4. Expected gain: at most about 3-4% of wall time at 450-1,200 living. With release on, history already costs almost
   nothing per tick (Motor, AliveCount and Nursing walk the roster), so there is no dead-person work left to remove.
5. Cost and risk: a scheduler, a wake-up rule per bookkeeping system, save/load of the queue (a new saved field, or a
   rebuild rule on load), and an exactness proof against every pin. Weeks of work for single-digit gains, and high risk
   to the pins.
6. Exact batching (item 4) has the same bound and a smaller version of the same risk.
7. The cost that scales is inside decisions: the planner (AddMake, GoodValueCore and InputCostCore together are about
   18% at p1200 now), perception (about 12-17%) and path search (about 6%).
8. Those can be cut exactly with the existing tools: per-scope memos, indexes, stamps and in-place reads, each
   cross-checked under `--memo-check`. Each step gave 5-40% here.
9. **Recommendation: neither event-driven processing nor exact batching is a worthwhile next architectural step.** The
   expected gain is at most about 3-4%, for high cost and high pin risk.
10. The next step should be exact work on the decision path: the planner's value and cost passes (now owned by the
    Phase 3 stream), perception encoding, and path reuse.

### Verification at the end of batch 3 (after merging `unity/poc` `a0e48ba`, the Phase 3 batch 2 and A3 work, at `fdafba4`)

Bench hashes, all six sizes equal to WP1. They were measured on the final binary (`d28/b3_final_summary.csv`) and again after the last merge:

| size | hash |
|---|---|
| p12 | `e030785f76c2849c` |
| p72 | `00d3017102bc24ee` |
| p225 | `2202decc9684adee` |
| p450 | `f7d69ec2dc97295d` |
| p600 | `3381efbf7f9373bd` |
| p1200 | `df91015064cd95d5` |

Tests (`dotnet test`, Release):
- `God.Runner.Tests` filtered to `D18Tests`, `D27S_Dev3FullStock2_RunHashPinned`, `DeterminismTests`, `D27PlanningTests`,
  every `D28*` class (with the merged `D28Batch2Tests` and `D28BoundTests`) and `HeuristicBrainTests`: 84 of 85 pass after
  the last merge (72 of 73 before it).
- The one failure is `HeuristicBrainTests.H1_H2_H3_TwelvePersons_ThreeDays_Survive_Build_Collect_Deposit`
  (`Collected.Count` is 1, expected at least 2). It fails the same way at `98c5069`, the batch 2 head, which was also the
  code of `unity/poc` `add3b8a`. It was checked in a temporary worktree. It is not caused by batch 3 and was not changed
  here.
- `God.Sim.Tests` `StaticAudit`, `SaveTests` and `StateHashTests`: 28 of 28 pass.
- `D28ReleaseTests` + `D28LongrunTests`: 27 of 27 earlier in the batch, and again in the set above.

### What remains

- The lead's idle-machine rerun: `powershell -NoProfile -ExecutionPolicy Bypass -File AgentScripts/d28-bench.ps1 -Set final`.
- The planner residue (`AddMake`, `GoodValueCore`, `InputCostCore`: about 18% inclusive at p1200), with the Phase 3
  stream.
- `Path.RemoveAt(0)` (0.6%): it needs a mind-format change.
- Tombstone size, if 30,000-day checkpoints must shrink further. A tombstone is still a full `Npc` row (about 3.4 K
  save characters, 1.7 KB heap). Dropping the empty carry slots and per-person scalars no rule reads after death would
  need a format version (not done; `SaveFile.CurrentVersion` unchanged).
- `HeuristicBrainTests.H1` (above): it predates this batch.

## Day-3 hash investigation (4 Dec)

**Report.** The long-run stream compared build B1 (`8942737`) with build B2 (`bfe88de`) on preset C1 (`developed3,stock:2`,
needmask FFF, seed 900001, `--hash-every 1`). The day-end full state hashes were equal on days 1-20, except day 3:
B1 `08e31a1e4be09a2a`, B2 `8773849aa5394f65`. The suspicion was the batch 2 run-folded mind hash.

**Reproduced.** Current code with `--release-dead 0 --overlay 1` gives B2's four hashes. With `--memo-check 1` it gives
the same hashes, and the mind-map cross-check (`HeuristicMind.HashCheck`, the fold against the node walk) does not fire.

**Localised.** Both builds wrote a checkpoint at tick 3600 (B1 from its frozen binary). The two saved states differ in
exactly one field: `Unification.HMinds[28]` (person 29), `Step.Cost`, 60 in B1 and 67 in B2. The step is "tend BLD-033",
with the field one node away. Every other value, maps included, is equal.

**Cause: a state difference, not the hash.**
- Phase 3 batch 2 (`a9c0824`, "all off by default") changed the crop route's tend step from cost `TendRow.Ticks` to
  `distance × 7 + TendRow.Ticks`, without the `TendWorth` switch.
- With `TendWorth` off, a tend is only chosen at distance 0 or 1, so the change shows as +7 in the recorded step cost
  of a person who is one node from the field.
- The next decision overwrites that field, and nothing read it in these runs. The outputs (events, stats, lineage,
  population) stayed byte-identical and the hash agreed again from day 4.
- The batch 2 hash (sparse maps, `AddRepeat`/`FnvRun`) is exact. Reverting only that line in current code gives B1's
  `08e31a1e4be09a2a` at day 3 and B1's hashes on every other day.

**Fix.** `HeuristicPolicy.Crops.cs`: the walk is costed into the tend step only with `TendWorth` on. With it off, the
step cost is as before `a9c0824`.
- The other `a9c0824` changes outside their switches were checked:
  - `ToolUse` without `ToolSelect` returns exactly the old `UseOf` cost;
  - `GrowFailed` keeps a longer crop belief, but without `PlotOccupied` no belief is ever longer than the new one.

**Tests** (`D28Day3HashTests`):
- C1 seed 900001: the four day-end hashes equal B1's, day 3 included.
- A randomised property test, 300 random mind maps: sizes on and around page boundaries and up to 47,961 nodes; runs
  of writes; defaults written back; values other than 0 and -1. The folded hash and the node walk must both equal the
  dense definition. Also 2,000 random `AddRepeat` calls against the plain loop.
- `HashCheck` could not have caught this. It compares two hashes of the same state, and here the state itself differed.

**Every day compared** (60 days, `--hash-every 1`; `out/d28/d3/every/`):

| preset | B1 vs B2: days differing | B1 vs fixed: days differing | outputs B1 vs fixed |
|---|---|---|---|
| C1 (developed3,stock:2) | 1 of 60 (day 3) | 0 of 60 | lineage, stats, stats_long, events_daily, population_daily byte-identical |
| wilderness | 0 of 60 | 0 of 60 | byte-identical |

**What it means.**
- Recorded hashes from builds containing `a9c0824` (B2 `bfe88de`, `unity/poc` from `a0e48ba`, and `d28-perf` from
  `fdafba4` up to this fix) can differ from B1 on a day end where some person is one node from a field it chose to
  tend. They differ only by that transient step cost.
- The simulations themselves are the same. The difference is a value that never reached a decision in these runs:
  60-day outputs byte-identical, and hashes equal on every other day.
- Long runs made on B2 are valid simulations. Their hashes on such days are not comparable with B1's, and nothing worse
  follows.
- After this fix, the hashes equal B1's again.
- The six bench hashes, the D18 pins and the D27 pin never included such a day and are unchanged.
- The batch 3 A1/A2 proofs are unaffected. Each compares two runs of one binary, and the hash primitives did not
  change.

**Verification.** Fix commit `e46a56b`, on `d28-perf` with `unity/poc` `667319d` merged.
- The six bench hashes are equal to WP1.
- `God.Runner.Tests` (D18, D27 pin, Determinism, D27Planning, every `D28*` class including `D28Day3HashTests`,
  HeuristicBrain): 95 of 96 pass. The one failure is the H1 test, which fails the same way at `98c5069`, before this
  batch.
- `God.Sim.Tests` (StaticAudit, Save, StateHash): 28 of 28 pass.
- The game compile check reports 0 errors.

## Final idle-machine benchmark (A6)

Measured on 4 Dec at `575d72e` (`unity/poc` `cd9e80b` plus the two static-audit fixes below), with the machine idle: no
other agent or process ran, and every run was one process at a time. Raw data in `d28/`:
- `a6_final_summary.csv`: the `d28-bench.ps1 -Set final` output.
- `a6_wp1_idle_rerun_summary.csv`: the WP1 binary (`5a40644`, built in a temporary worktree), minimal mode at the six
  sizes, rerun on the same idle machine straight after.
- `a6_compare.csv`: both, plus the WP1 recorded figures.
- `a6_estimate_30k.csv`: the 30,000-day estimates below.

### Before the benchmark: the two static audits

The full suite at `cd9e80b` had two static-audit failures from batches 2 and 3. The targeted filters used to verify
those batches never ran the audits. So the earlier "verification" paragraphs did not cover them: the D28 test classes
passed, but `Static_PersonLoopsUseIsPerson` and `Brain_Budget` did not. Both are fixed in `575d72e`.

**`Static_PersonLoopsUseIsPerson` (God.Sim.Tests).**
- `BodyKind` has only two values, Person and Avatar. Animals are not `Npcs` records.
- Every flagged loop covers every record on purpose:
  - the live-hash omit set (`GodSim.LiveHash`);
  - the two hash-count lines and the cognition and learning hash loops (`PopulationModule`);
  - the living-roster build and its count bookkeeping (`PopulationState`);
  - the release-queue rebuild;
  - the `LivingCheck` cross-checks (`PopulationState.CheckLiving`, `Resolver.LocateLot`);
  - the body-bucket cache key.
- So each one got an allow-list entry with its reason, as the audit's own mechanism provides. The rule is unchanged.
- The old entries for loops that now run over `p.Living` are gone, because the audit fails on stale entries. Those
  loops are in People, Messages, PopulationSystem spoiling and `Resolver.LocateLot`.
- No person/non-person bug was found:
  - the roster holds every live record of either kind, exactly as `Npcs` filtered by `Alive`;
  - every loop moved onto it kept its own guards (`IsLivingPerson` where it had one);
  - the body buckets keep their `IsLivingPerson` filter;
  - `AliveCount` still counts persons only.
- A side effect worth knowing: the audit's pattern matches only `Npcs`, so loops over `p.Living` are outside it.

**`Brain_Budget` (God.Runner.Tests).** It forbids `Math.` and floating point under `Unified/Brain`. The three
`System.Math.Min` page-length calls in `HeuristicMind`'s map-hash code are now inline integer minima, which give the same
values. The six bench hashes still equal WP1.

### Full suite at `575d72e` (alone)

The full suite ran alone (`out/suite_final2.txt`, 39 minutes):
- `God.Sim.Tests`: 684 of 684 pass.
- `God.Runner.Tests`: 1,006 pass, 1 skipped, 2 failed:
  - `H1_H2_H3_TwelvePersons_ThreeDays_Survive_Build_Collect_Deposit` ("Expected >= 2, was 1"). This is the known gate
    failure; it fails the same way at `98c5069`.
  - `Motor_Scale_NoAllPairs`. The timing ratio was 2.3005 against a bound of 2.3.

I reran `Motor_Scale_NoAllPairs` alone four times:
- The timing ratio was 1.71 to 1.83 each time.
- It failed 3 of 4 times on its steady-state allocation assertion: 2.5 to 7 KB over 950 ticks, in `Motor.Tick` once
  and in `Percept.Encode` twice.
- The same test at the WP1 commit `5a40644` fails the same way 3 of 3 times alone (2.5 to 4.7 KB in `Percept.Encode`).

The small allocation comes from the runtime when the test runs in its own process; it does not come from this work. It
is pre-existing and load- and order-sensitive.

### Throughput: before and after (steady s/day, minimal mode, seed 900001)

| size (living mean) | WP1 recorded (lightly loaded) | WP1 binary rerun, idle | final minimal, idle | speedup minimal | final research (release 1, overlay 0), idle | speedup research |
|---|---|---|---|---|---|---|
| 12 (13) | 0.425 | 0.443 | 0.328 | 1.35x | same as minimal |  |
| 72 (78) | 2.143 | 2.342 | 1.131 | 2.07x | 0.896 | 2.61x |
| 225 (228) | 7.295 | 7.862 | 2.764 | 2.84x | same as minimal |  |
| 450 (451) | 15.275 | 16.553 | 5.506 | 3.01x | 5.162 | 3.21x |
| 600 (600) | 19.120 | 20.642 | 7.174 | 2.88x | 6.746 | 3.06x |
| 1200 (1200) | 36.353 | 39.814 | 14.352 | 2.77x | 13.166 | 3.02x |

How to read the table:
- Speedups are against the idle rerun of the WP1 binary: same machine, same hour, one process at a time.
- WP1's own figures were taken while three document-reading agents were active. They came out 4 to 9% *faster* than
  today's idle rerun of the same binary, so that light load did not inflate them. The machine itself was slower today.
  The same shift probably explains why today's p1200 minimal (14.35) is slower than batch 2's idle 13.0.
  Like-for-like ratios are the robust figures.
- The research configuration is the default of `research` and `research-batch`. It differs from minimal by about 4 to
  8% at 450 to 1,200 (the overlay's cost) and by 21% at 72.
- Final hashes:
  - minimal: all six equal WP1 (`e030785f76c2849c`, `00d3017102bc24ee`, `2202decc9684adee`, `f7d69ec2dc97295d`,
    `3381efbf7f9373bd`, `df91015064cd95d5`);
  - research runs, which differ by design: `9cc75d6530660b73`, `9a00ef9703a1fe5a`, `ad49965684fa9c3a`,
    `e6eb7382f28afd62`.

| size | run | steady s/day | ticks/s (steady) | person-ticks/s | live heap end MB | alloc MB/day | state hash ms |
|---|---|---|---|---|---|---|---|
| 12 | WP1 recorded | 0.425 | 2,824 | 28,114 | 19.8 | 1.5 | 49 |
| 12 | WP1 idle rerun | 0.443 | 2,707 | 26,055 | 19.7 | 1.5 | 52 |
| 12 | final minimal | 0.328 | 3,656 | 38,203 | 15.0 | 1.3 | 15 |
| 72 | WP1 recorded | 2.143 | 560 | 41,126 | 58.7 | 9.1 | 232 |
| 72 | WP1 idle rerun | 2.342 | 512 | 37,031 | 58.7 | 9.1 | 240 |
| 72 | final minimal | 1.131 | 1,061 | 71,150 | 21.7 | 5.8 | 27 |
| 72 | final research | 0.896 | 1,339 | 87,072 | 21.4 | 5.8 | 23 |
| 225 | WP1 recorded | 7.295 | 165 | 35,627 | 133.2 | 38.0 | 577 |
| 225 | WP1 idle rerun | 7.862 | 153 | 32,976 | 133.3 | 39.3 | 602 |
| 225 | final minimal | 2.764 | 434 | 83,481 | 32.4 | 20.4 | 41 |
| 450 | WP1 recorded | 15.275 | 78.6 | 35,168 | 241.7 | 88.0 | 1,068 |
| 450 | WP1 idle rerun | 16.553 | 72.5 | 32,107 | 241.7 | 88.0 | 1,116 |
| 450 | final minimal | 5.506 | 218.0 | 86,318 | 48.8 | 42.0 | 64 |
| 450 | final research | 5.162 | 232.5 | 91,058 | 47.8 | 42.0 | 61 |
| 600 | WP1 recorded | 19.120 | 62.8 | 37,461 | 309.5 | 136.6 | 1,405 |
| 600 | WP1 idle rerun | 20.642 | 58.1 | 34,483 | 309.4 | 136.7 | 1,448 |
| 600 | final minimal | 7.174 | 167.3 | 84,620 | 58.1 | 57.5 | 126 |
| 600 | final research | 6.746 | 177.9 | 91,333 | 56.8 | 56.4 | 114 |
| 1200 | WP1 recorded | 36.353 | 33.0 | 38,637 | 604.2 | 364.9 | 2,765 |
| 1200 | WP1 idle rerun | 39.814 | 30.1 | 35,377 | 604.3 | 364.9 | 2,889 |
| 1200 | final minimal | 14.352 | 83.6 | 89,820 | 99.6 | 121.1 | 209 |
| 1200 | final research | 13.166 | 91.1 | 98,451 | 97.0 | 121.3 | 194 |

These are short runs (2 to 10 days from a fresh world). The heap and hash figures here are the living world's; the
history cost is below.

### History probe (p72 research configuration plus padded tombstones)

| measure | 0 tombstones | 100,000 | 300,000 | per tombstone |
|---|---|---|---|---|
| steady s/day | 1.046 | 1.110 | 1.224 | 5.9e-7 s/day (+17% at 300,000) |
| live heap at end | 19.7 MB | 190.6 MB | 538.2 MB | 1.73 KB |
| full state hash | 24 ms | 816 ms | 2,230 ms | 7.3 us |
| save | 24.9 M chars, 0.5 s | 364.7 M, 2.7 s | 1,044.3 M, 7.0 s | 3,398 characters, 22 us |

The per-tombstone s/day is about eight times batch 3's loaded figure (7e-8). It is still small: at 1,200 living it adds
about 0.35 s/day by day 30,000 and about 1.5 h over the whole run. The 3-day probe is short, so this slope is noisy.

### 30,000-day estimates (idle)

Method and assumptions:
- The living population L is fixed. Ever-lived at day D is E = L × D / 60 (lifespan about 60 days).
- Sim time = D × s/day(L) + slope × E(D) / 2 × D, with s/day from the idle research-configuration runs.
- Release of the dead is on (`--release-dead 1 --overlay 0`, the research default).
- There is one checkpoint every 100 days (300 checkpoints). Each costs a full state hash plus a save, both growing with E.
- The checkpoint size is characters × 0.045 (gzip JSON).
- One process, one core.

| living L | s/day (research, idle) | ever lived at day 30,000 | sim time | one checkpoint at day 30,000 (hash + save) | 300 checkpoints | total wall | heap at day 30,000 | state hash at day 30,000 | checkpoint at day 30,000 |
|---|---|---|---|---|---|---|---|---|---|
| 72 | 0.90 | 38,850 | 8 h | 2 s | 0.1 h | 8 h (0.3 days) | 0.1 GB | 0.3 s | 7 MB gz |
| 450 | 5.16 | 225,450 | 44 h | 8 s | 0.4 h | 44 h (1.8 days) | 0.4 GB | 1.7 s | 40 MB gz |
| 600 | 6.75 | 300,000 | 57 h | 11 s | 0.5 h | 57 h (2.4 days) | 0.6 GB | 2.3 s | 52 MB gz |
| 1,200 | 13.17 | 600,000 | 111 h | 20 s | 1.0 h | 112 h (4.7 days) | 1.1 GB | 4.6 s | 105 MB gz |

**For contrast: the same runs with the dead retained** (`--release-dead 0 --overlay 1`, the minimal bench
configuration).
- The tick cost does not depend on the dead (batch 3). So sim time is the idle minimal s/day × 30,000.
- The per-dead costs come from the 300-day developed3 evidence (`b3_release_evidence.md`, old minus release at day 300,
  2,108 more retained minds): 64 KB heap, 0.334 M save characters, 11.6 KB gz, and 0.110 ms of state hash per retained
  dead. The save takes 6.7 ms per M characters.

| living L | s/day (minimal, idle) | ever lived at day 30,000 | sim time | heap at day 30,000 | state hash at day 30,000 | checkpoint at day 30,000 | one save at day 30,000 |
|---|---|---|---|---|---|---|---|
| 72 | 1.13 | 38,850 | 9 h | 2 GB | 4 s | 0.4 GB gz (13 G chars) | about 1 min |
| 450 | 5.51 | 225,450 | 46 h | 14 GB | 25 s | 2.6 GB gz (76 G chars) | about 8 min |
| 600 | 7.17 | 300,000 | 60 h | 19 GB | 33 s | 3.4 GB gz (100 G chars) | about 11 min |
| 1,200 | 14.35 | 600,000 | 120 h | 38 GB | 66 s | 6.8 GB gz (201 G chars) | about 23 min |

With the dead retained, the simulation itself is now only about 8% slower. The memory and the checkpoint are what break:
- At 450 and above, the heap reaches tens of GB.
- Every checkpoint grows to many GB and takes minutes to write. These save figures are a linear extrapolation from
  saves of at most 1 G characters; nothing near 100 G characters has been tried.
- Release of the dead is what makes 30,000 days practical. The tick changes alone would not.

### What changes in earlier statements

- **Batch 3's loaded estimates (`b3_estimate_30k.md`) are superseded.**
  - Those were 13 / 73 / 72 / 179 h at 72 / 450 / 600 / 1,200; now 8 / 44 / 57 / 111 h of sim time.
  - The inverted p450/p600 pair is gone: 5.16 against 6.75 s/day.
  - Batch 3's projection of "about 50 h at 450 and about 95 h at 1,200" was close at 450 (44 h) and optimistic at
    1,200 (111 h, which includes today's slower machine).
- **Against WP1's 303 h at 1,200 living:** the same binary measured idle today would give about 332 h; the final code
  gives 112 h in the research configuration. That is about 3x.
- **The heap, hash and checkpoint figures at day 30,000 are unchanged.** They depend on the per-tombstone slope, which
  is the same within noise.
- **"History adds under 1% of the wall time" needs restating:** with the idle slope it is about 1.5% at 1,200 (1.5 h of
  111 h). This is still negligible.
- **The verification paragraphs of batch 3 and the day-3 section were incomplete.** Their targeted filters left out the
  two static audits, which failed until `575d72e`.
