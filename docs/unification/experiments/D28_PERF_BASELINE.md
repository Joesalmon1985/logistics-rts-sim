# D28 WP1: performance baseline (4 Dec 2026)

Owner direction D28 WP1: measure first, optimise nothing. Everything below was measured on code head 228976b (unity/poc; the two WP1 commits on top of b1d98b9). The sim's behaviour is unchanged: the only sim change is a phase probe that is null outside the bench. Hashes are identical with and without instrumentation, and the D18 pins have not moved (section 2).

## 1. Machine and method

- **Machine:** AMD Ryzen 7 5800X (8 cores, 16 logical), 31.9 GB RAM, Windows 11 Home 10.0.26300.
- **Runtime and build:** .NET 10.0.12 x64, Release build. Workstation concurrent GC (`ServerGarbageCollection=false`, latency mode Interactive), TieredPGO on.
- **Load:** these runs were the only CPU-heavy work of mine on the machine. Three other agents were reading source and writing one doc each, which is light load and not zero. Formal passes ran **one process at a time**: no parallel workers, nothing else of mine running.
- **Noise:**
  - A repeat of the same seed differed by 0.8% (72 people) and 1.5% (450 people) in steady s/day.
  - Seed-to-seed variation is larger: 72 people on seeds 900001/2/3 gave 2.14/2.10/1.80 s/day; 225 people gave 7.30/6.92/7.26 s/day.
  - Treat differences under about 3% as noise.
- **Harness:** `god-train bench` (DotNet/God.Train/Bench/BenchCommand.cs). It runs one population, one mode and one seed per process, so memory, GC and CPU figures belong to that run alone. The world is the `god-train heuristic` run spec (`HeuristicRun.FromArgs`: every option, scenarios included) with the heuristic brain and all 12 needs.
- **Modes** (same seed, same spec):

| mode | what runs |
|---|---|
| `minimal` | The sim built exactly as `HeuristicRun.Run` builds it, then `Step` and drain events. No observer, no hash in the loop. |
| `probe` | minimal plus the phase probe: exclusive wall time and allocated bytes per phase. |
| `observers` | `HeuristicRun.Run` itself with every observer on: the run's own S1-S7, D18 and D19 observers, plus `--time-budget` and `--lives`. |
| `full` | observers plus a full state hash at the end of every sim day, and a save + load (hash compared) at the end of the last day. |
| `record` | The replay recording (`TraceExporter`, a frame every 20 ticks) of the same spec. |
| `record-bare` | The recording's own world (`UnifiedWorld`) stepped with no exporter. |

  Every mode also measures, outside its timed loop, the cost of one state hash and one save/load at the end.
- **Metrics:**
  - **Throughput.** Ticks/s, living person-ticks/s and s per sim day (1,200 ticks). Alive is sampled every 20 ticks.
  - **"Steady" figures** leave out day 1, which holds the JIT tiers and the first-day caches. In `full` mode they include the final day's save and load.
  - **CPU.** Process CPU seconds divided by wall time gives the cores used.
  - **Memory and GC.** `GC.GetTotalAllocatedBytes`; GC counts and pause time; working set and peak; live heap after a forced full collection. That collection happens outside the timed loop and is subtracted from time, CPU and GC counts.
- **Populations** (nominal size; the actual living mean is in the tables):

| nominal | options | founders at tick 0 |
|---|---|---|
| 12 | `--tribes 1` | 12 wilderness |
| 72 | `--tribes 6` (the D18 default world) | 6 x 12 wilderness |
| 225 | `--scenario developed3,stock:2` | 3 developed factions x 75 |
| 450 | `--scenario developed,stock:2` | 6 x 5 settlements x 15 |
| 600 | `--scenario developed,stock:2,founders:20` | 6 x 5 x 20 |
| 1,200 | `--scenario developed,stock:2,founders:40` | 6 x 5 x 40 |

  - `founders:N` is a new runner-side scenario option (absent = unchanged): N founders per developed settlement in place of 15. The settlements' buildings are not scaled with it, so 600 and 1,200 are crowded developed worlds.
  - The natural route also exists. The 450 world grows by births to 600 alive by day 11 and to 955 by day 30 (memory probe, section 6). Its per-day cost at 600 alive (day 11: 18.1 s/day) agrees with `founders:20` (19.1 s/day).
  - 1,200 alive through births would need about 40 days of the developed world, roughly 20 minutes of compute. I did not run it. The `founders:40` world measures the same thing at a fixed size.
- **Determinism of the probe:**
  - Sim code never reads a clock. `GodState.Probe` (an `ISimProbe`) is a host hook: a property, `[JsonIgnore]`, never saved, hashed or read by a rule, and null in games and tests. The clock lives in the runner's `PhaseTimer`.
  - Phases nest, and each phase gets its own exclusive time:
    - commands and each system;
    - population day start, index rebuild and body;
    - the six person-tick slots;
    - the decision: perception, memory, overlay, planner, policy and submit;
    - the heuristic BFS;
    - the seven world-tick slots;
    - resolver effects;
    - the spatial index rebuild.
- **Sampling profiler:**
  - Tool: `dotnet-trace 10.0.750501`, profile `dotnet-sampled-thread-time` (about 100 Hz managed stacks), exported as Speedscope.
  - Profiled runs: 72 people for 3 days, 450 for 2 days and 1,200 for 1 day (all `minimal`), plus 225 people `full` for 2 days to cover hash and save.
  - Analysis scripts: `d28/speedscope_top.py` and `d28/speedscope_callers.py`.
  - The traces are in out/d28/prof and are not committed.

**Rerun** (from the repo root, nothing else running):

```
powershell -NoProfile -ExecutionPolicy Bypass -File AgentScripts/d28-bench.ps1 -Set baseline   # 32 runs, about 30 min
powershell -NoProfile -ExecutionPolicy Bypass -File AgentScripts/d28-bench.ps1 -Set variance   # seeds 900002/3 + repeats, about 6 min
powershell -NoProfile -ExecutionPolicy Bypass -File AgentScripts/d28-bench.ps1 -Set memory     # 72 x 120 days, 450 x 30 days, about 21 min
# one run by hand:
DotNet/God.Train/bin/Release/net10.0/god-train.exe bench --mode probe --scenario developed,stock:2 --days 4 --seed 900001 --json out/d28/x.json
# profile:
dotnet-trace collect --profile dotnet-sampled-thread-time --format Speedscope -o out/d28/prof/p450.nettrace -- <god-train.exe> bench --mode minimal --scenario developed,stock:2 --days 2
```

Each set writes `summary.csv` (and `phases.csv`) into out/d28/<set>. Copies of the baseline, variance and memory outputs are in `docs/unification/experiments/d28/`.

## 2. Sanity checks and determinism

- **Start of run** (b1d98b9):
  - The Release build of God.sln succeeded.
  - `check-game-compile.ps1` showed 0 errors.
  - D18Tests: 9/9 passed.
- **After the probe** (11d5437):
  - `check-game-compile.ps1`: 0 errors.
  - D18Tests: 9/9 (no pin moved).
  - DeterminismTests: 9/9, StaticAudit included.
  - God.Sim tests filtered to Save, Hash and StaticAudit: 65/65.
  - The full suite was **not** run; the lead's instruction was not to run it here.
- **Pin reproduction:** `bench --tribes 6 --days 2` (the D18 default pin world) gives `453a14c7106517c2` in both minimal and probe mode. That is the pinned value.
- **Instrumentation on and off:** in every size, the final hashes of minimal, probe, observers and full are equal, and equal to `HeuristicRun.Run`'s own `res.Hash`.

| size | final hash |
|---|---|
| 12 | e030785f76c2849c |
| 72 | 00d3017102bc24ee |
| 225 | 2202decc9684adee |
| 450 | f7d69ec2dc97295d |
| 600 | 3381efbf7f9373bd |
| 1,200 | df91015064cd95d5 |

- **Recording:**
  - record and record-bare hashes are equal at every size, so the exporter is read-only.
  - At 72 people and above, they also equal the HeuristicRun hash.
  - At 12 people (one tribe) the trace world differs (087f9c8547b97df1). `UnifiedWorld` builds a one-tribe world differently, so the 12-person recording overhead compares record with record-bare, not with minimal.
- **Save and load:** every save reloaded with an equal hash (`loaded_hash_equal` true in all 40 runs).

## 3. Headline table (seed 900001, Release, one process at a time)

Steady s/day leaves out day 1. Run lengths: 12 and 72 people 10 days, 225 people 5, 450 people 4, 600 people 3, 1,200 people 2.

| pop. (alive mean) | mode | ticks/s | person-ticks/s | s/day (steady) | us per person-tick | CPU cores | alloc MB/day | live heap end MB | peak WS MB |
|---|---|---|---|---|---|---|---|---|---|
| 12 (12.8) | minimal | 2,190 | 28,114 | 0.548 (0.425) | 35.6 (27.7 steady) | 1.14 | 1.5 | 19.8 | 75 |
| 12 | full | 1,676 | 21,515 | 0.716 (0.607) | 46.5 | 1.19 | 15.7 | 20.2 | 144 |
| 72 (77.7) | minimal | 529 | 41,126 | 2.269 (2.143) | 24.3 | 1.04 | 9.1 | 58.7 | 102 |
| 72 | full | 431 | 33,538 | 2.782 (2.702) | 29.8 | 1.08 | 75.6 | 59.6 | 327 |
| 225 (227.5) | minimal | 157 | 35,627 | 7.663 (7.295) | 28.1 | 1.03 | 38.0 | 133.2 | 127 |
| 225 | full | 131 | 29,722 | 9.186 (9.056) | 33.6 | 1.06 | 368.9 | 135.8 | 709 |
| 450 (450.9) | minimal | 78.0 | 35,168 | 15.39 (15.28) | 28.4 | 1.02 | 88.0 | 241.7 | 180 |
| 450 | full | 64.9 | 29,251 | 18.50 (18.87) | 34.2 | 1.04 | 862.9 | 246.5 | 1,251 |
| 600 (600) | minimal | 62.4 | 37,461 | 19.22 (19.12) | 26.7 | 1.02 | 136.6 | 309.5 | 199 |
| 600 | full | 50.2 | 30,131 | 23.90 (25.29) | 33.2 | 1.04 | 1,462 | 315.3 | 1,589 |
| 1,200 (1,200) | minimal | 32.2 | 38,637 | 37.27 (36.35) | 25.9 | 1.01 | 364.9 | 604.2 | 306 |
| 1,200 | full | 24.2 | 28,980 | 49.69 (57.42) | 34.5 | 1.03 | 4,284 | 615.2 | 3,058 |

Every mode at every size, steady s/day (percentage over minimal):

| pop. | minimal | probe | observers | full | record-bare | record (overhead over record-bare) | trace size |
|---|---|---|---|---|---|---|---|
| 12 | 0.425 | 0.438 (+3.1%) | 0.471 (+10.8%) | 0.607 (+42.8%) | 0.627* | 0.686* (+9.4%) | 0.6 MB |
| 72 | 2.143 | 2.210 (+3.1%) | 2.188 (+2.1%) | 2.702 (+26.1%) | 2.308* | 2.333* (+1.1%) | 3.5 MB |
| 225 | 7.295 | 7.373 (+1.1%) | 7.360 (+0.9%) | 9.056 (+24.1%) | 7.866* | 7.952* (+1.1%) | 6.1 MB |
| 450 | 15.28 | 15.38 (+0.7%) | 15.43 (+1.0%) | 18.87 (+23.5%) | 15.59* | 15.74* (+1.0%) | 9.7 MB |
| 600 | 19.12 | 19.15 (+0.2%) | 19.37 (+1.3%) | 25.29 (+32.3%) | not run | not run | |
| 1,200 | 36.35 | 37.14 (+2.2%) | 37.14 (+2.2%) | 57.42 (+57.9%) | not run | not run | |

\* Whole-run s/day (record modes have no per-day rows). Record and record-bare were not run at 600 and 1,200 to keep the matrix short. At 225 and 450 the record overhead is about 1%.

- **Minimal against fully instrumented:**
  - The observers cost about 1-2% at 72-1,200 people. At 12 people the end-of-run report is a larger share.
  - Recording costs about 1%.
  - The probe costs 0-3%, within noise.
  - Almost all of the `full` overhead is the state hash and the save/load. The hash takes 7-10% of a day at every size. The steady `full` figure for short runs also contains the one save + load on the last day (5.0 s + 7.7 s at 1,200 people).
- **Cost of one state hash, one save and one load** (measured at the end of minimal runs):

| pop. | hash ms | save ms | load ms | save size (M chars) | hash as % of a minimal day |
|---|---|---|---|---|---|
| 12 | 49 | 441 | 675 | 5.6 | 11.5% |
| 72 | 232 | 1,629 | 1,814 | 32.2 | 10.8% |
| 225 | 577 | 1,245 | 2,447 | 83.6 | 7.9% |
| 450 | 1,068 | 1,997 | 3,730 | 157.8 | 7.0% |
| 600 | 1,405 | 2,442 | 4,564 | 203.7 | 7.3% |
| 1,200 | 2,765 | 4,969 | 7,721 | 404.0 | 7.6% |
| 986 (30-day 450 run) | 2,262 | 3,716 | 6,732 | 337.2 | |

- **CPU:** the sim is single-threaded. It uses 1.01-1.04 cores at 72 people and above; the extra share at 12 people (1.14) is JIT and background GC. The machine has 16 logical cores, so parallel independent runs (WP3) are the throughput lever for experiments; a single run cannot use them.
- **GC is not a bottleneck in minimal mode.** It allocates 80-270 bytes per person-tick. Over 2 days at 1,200 people there were 22 gen0, 14 gen1 and 4 gen2 collections, with 41 ms of pause in all. In `full` mode the save and load allocate GBs (4.3 GB/day at 1,200 people) and pauses rise to about 0.4 s per 2 days.

## 4. Scaling exponent

Cost per tick against the living population (minimal, steady ticks/s, least-squares on logs):

| fit | exponent b (cost per tick ~ N^b) |
|---|---|
| all six sizes | **0.999** |
| 72-1,200 | 1.039 |
| 225-1,200 | 0.961 |

- **Cost per person-tick is flat:** 23-28 us at every size from 12 to 1,200 (steady: 27.7, 23.0, 26.7, 28.2, 26.5, 25.3 us). The sim is linear in population today. No all-pairs term dominates yet.
- **Super-linear terms that do exist** (section 5, phase shares from 450 to 1,200 people):
  - the social system's own time: 1.3% to 3.0%;
  - motor submit (gesture delivery): 0.7% to 3.2%;
  - pathfinding BFS: 2.2% to 4.0%;
  - the spatial rebuild: 34 us to 149 us per call.

  They grow faster than linear but are still small. Near 3,000+ people they would become a top-three cost.
- **Growth runs have a lower exponent:** 0.73 for 72 people over 120 days and 0.88 for 450 people over 30 days. Births add infants and children, who decide rarely, so the cost per person-tick falls as the share of children rises. At day 70-120 of the 72-person run it is 14-15 us.

## 5. Where the time goes

### 5.1 Phase breakdown (probe, exclusive wall time, share of the timed tick)

| phase | 12 | 72 | 225 | 450 | 600 | 1,200 |
|---|---|---|---|---|---|---|
| **policy (heuristic decide, excluding BFS)** | 73.1% | 81.7% | 84.7% | 82.8% | 81.4% | 77.8% |
| perception (Percept.Encode, ToVector, legality) | 10.2% | 8.0% | 6.3% | 6.8% | 6.6% | 6.1% |
| spatial index rebuild | 7.3% | 2.0% | 1.6% | 2.2% | 1.9% | 1.3% |
| pathfinding (heuristic BFS) | 2.1% | 2.2% | 1.8% | 2.2% | 3.1% | 4.0% |
| motor submit (incl. gesture delivery) | 0.3% | 0.3% | 0.5% | 0.7% | 1.0% | 3.2% |
| SocialSystem (own) | 0.4% | 0.5% | 0.9% | 1.3% | 1.7% | 3.0% |
| overlay learning | 1.4% | 1.3% | 1.1% | 1.1% | 1.1% | 1.1% |
| body + needs (Body, account, UN1 needs, UN2 person tick) | 1.0% | 1.2% | 1.0% | 1.0% | 1.0% | 1.1% |
| PopulationSystem own + day start | 1.5% | 1.1% | 0.7% | 0.7% | 0.8% | 0.8% |
| memory (judge, remember) | 0.3% | 0.3% | 0.3% | 0.3% | 0.3% | 0.3% |
| relationships (S3 life + LifeCycleSystem) | 0.4% | 0.4% | 0.3% | 0.3% | 0.4% | 0.4% |
| economy (world tick, resolver effects, interactions, sites) | 0.5% | 0.3% | 0.2% | 0.2% | 0.2% | 0.2% |
| everything else (combat, compulsion, exchange, conflict, settlements, planner, brain bookkeeping, runner loop) | under 1.5% in all | | | | | |

Mapped to the owner's categories at 450 people:

| category | share |
|---|---|
| planning/brain | about 84% (policy 82.8%, overlay 1.1%, bookkeeping 0.3%) |
| perception | 6.8%, plus 2.2% spatial rebuild serving it |
| pathfinding and movement | 2.2% BFS, 0.2% motor ticks, 0.7% submit |
| body and needs | 1.0% |
| social and relationships | 1.6% |
| economy | 0.2% |

Per call:

| phase | per call | allocation per call |
|---|---|---|
| a heuristic decision | 180-216 us | about 1.2 KB |
| a percept | 14-26 us | 0 B |
| a BFS | 33-55 us | |
| a spatial rebuild | 34-149 us, about 1.5-2 rebuilds per tick (every completed step marks the index dirty) | |

### 5.2 Hot methods (sampling profiler, share of `GodSim.Step` time)

Inclusive shares, 450 people (1,200 people in brackets):

| method | share |
|---|---|
| `HeuristicPolicy.Choose` (building and scoring candidate goals every decision) | 81% (76%) |
| `AddMake` (re-scores every made ware every decision) | **61% (55%)** |
| `GoodValue` | 21% (19%) |
| `InstallTarget` | 11% (9%) |
| `StationReachable` | 7% (5%) |
| `WareKnown` | 7% |
| `InputCost` | 6% |
| `CarriedToolPermille` | 3-4% |
| `MaterialValue` | 3% |
| `Percept.Encode` | 4% (inclusive; 2% own) |
| `Navigate` | 1.3% (10% at 1,200 people: the BFS clears its whole 47,961-node `_prev` array per search) |
| `Messages.Deliver` + `SocialSim.Contacts` | 1.2% (7% at 1,200 people) |

Exclusive (own time), 450 people:

| method | share |
|---|---|
| `AddMake` | 14.9% |
| `InstallTarget` | 11.1% |
| `Buffer.ZeroMemory` | 7.7% (4.9 of it from `AddMake`, 0.7 from `InputCost`: zeroing of arrays allocated per call) |
| `PollGC` | 6.8% (see caveat) |
| `StationReachable` | 6.7% |
| `GoodValue` | 5.6% |
| `BulkMoveWithWriteBarrier` | 5.0% (struct copies holding references, in `HeuristicPolicy.Decide`) |
| `WareKnown` | 4.6% |
| `CarriedToolPermille` | 3.4% |
| `Memmove` | 3.2% (List insert/remove in `ExecUse`, `ExecExplore`, `Navigate`: `m.Path.Insert(0, ...)`, `RemoveAt(0)`) |
| `TellAction` | 3.1% |
| `MaterialValue` | 2.8% |
| `SpatialIndex.RebuildCore` | 2.2% |
| `InputCost` | 2.0% |
| `Percept.Encode` | 1.9% |

The full lists are in `d28/profile_p72_top.txt`, `profile_p450_top.txt` and `profile_p1200_top.txt`.

Caveat: `PollGC` (about 6-7%) sits in `HeuristicPolicy.Decide`, but the GC pause in these runs is under 0.1% of wall time. It is most likely where the EventPipe sampler stops the thread (at GC-poll points), not real work. Treat it as unattributed time inside `Decide`.

### 5.3 Allocation hot spots (probe, allocated bytes by phase, minimal mode)

| phase | share of allocations | per call |
|---|---|---|
| the heuristic policy | 91-94% (322 MB of 352 MB over 4 days at 450 people) | about 1.2 KB per decision |
| motor submit | 3-5% | about 80 B |
| resolver effects | 1% | |
| everything else | under 1% each | |

Within the policy, the profiler places the zeroing in `AddMake` and `InputCost` (per-call arrays or lists). The `Judge` diagnostics also build string keys per refusal (`m.LastControl + ":" + st`).

In `full` mode, save and load dominate allocation: the save builds the whole JSON string, 404 M chars at 1,200 people.

### 5.4 Hash and save internals (profile of 225 people, `full`)

- **`StateHash`:** 97% of its time is in `HeuristicMind.AddTo`. It hashes every mind's whole-map arrays (`Terrain`, `Passable`, `Visited`, 47,961 nodes each), for every person who ever lived, dead included.
- **`SaveFile.ToJson`:** 70% of its time is in runtime object allocation (`InternalAllocNoChecks`), with `DynamicMethod.CreateDelegate` next. This is most likely `FieldsOnlyResolver`'s `IOmitWhenDefault` test: it builds a fresh instance and serialises both instances for every such field. This is a likely cause, to be confirmed in WP2.
- **Save size:** about 0.33 M chars per ever-lived person. The mind maps are written out in full.

## 6. Memory: growth with population and with days

- **Per person:**
  - Live heap at the end of the fixed-size runs was 19.8, 58.7, 133, 242, 310 and 604 MB for 13, 92, 243, 462, 600 and 1,200 people ever lived. That is about **0.49 MB per person** plus about 10 MB fixed.
  - The per-person part is almost all the heuristic mind's map arrays: 10 bytes per lattice node (sbyte `Terrain`, byte `Passable`, long `Visited`) x 47,961 nodes = 0.48 MB.
  - Working set is lower than the managed heap (206 MB working set against 309 MB live at day 120 of the 72-person run): untouched pages of these zero-filled arrays are not resident.
- **Per day, 72 people over 120 days** (`d28/memory_m72_daily.csv`):
  - The living population went 72 -> 177 (day 30) -> 315 (day 60) -> 343 (day 120). Persons ever lived went 72 -> 619.
  - Live heap went 52.7 MB (day 10) -> 95 (day 30) -> 172 (day 60) -> 309 MB (day 120).
  - From day 60 to day 120 the living population is flat (315 -> 343), but the heap grows by **2.3 MB/day**, tracking persons ever lived (335 -> 619, 0.48 MB each).
  - **Dead people are never released.** At the end: `unified_people` 619, `overlays` 619 and `heuristic_minds` 617 for 343 alive.
  - Throughput stays healthy over duration: 6.1 s/day at day 120 against 6.7 s/day at day 60. Dead persons cost memory, hash and save time, not tick time.
- **Per day, 450 people over 30 days** (`d28/memory_m450_daily.csv`):
  - Alive went 450 -> 955; live heap went 246 MB (day 5) -> 494 MB (day 30), or **9.9 MB/day** at about 22 births a day.
  - Ground lots went 177 -> 1,471 and bins 899 -> 1,090.
  - s/day rises with the living count: 15.8 (day 3) -> 18.2 (day 10) -> 23.0 (day 20) -> 29.3 (day 30).
  - At the end, hash 2.3 s, save 3.7 s (337 M chars), load 6.7 s.
- **What grows with days rather than with population:** dead persons' records (minds with full maps, brain overlays, unified records). Ground lots also grow, 8x in 30 days at 450 people: 1,471 lots for 955 alive. WP3 should check whether lots are ever cleaned up. `Npcs` keeps dead entries, and every `AliveCount` and `foreach Npcs` loop walks them.
- **Projection without WP3:**
  - A 30,000-day run at a steady 350 alive (the 72-person world's plateau, about 4.7 deaths a day) would reach about 140,000 persons ever lived, about **70 GB** of live heap. This machine has 32 GB.
  - The state hash would cost about 5 minutes per call and the save would be about 46 G chars.
  - **At the measured baseline, a 30,000-day run cannot complete for memory reasons, whatever the speed.**

## 7. Estimated wall time for 30,000 simulated days (at the measured baseline, fixed population)

| population | minimal steady s/day | 30,000 days, minimal | full s/day (incl. daily hash; save excluded) | 30,000 days, daily hash |
|---|---|---|---|---|
| 12 | 0.425 | 3.5 h | about 0.51 | about 4.3 h |
| 72 | 2.14 | 17.9 h (0.7 days) | about 2.42 | about 20 h |
| 225 | 7.30 | 61 h (2.5 days) | about 7.94 | about 66 h |
| 450 | 15.28 | 127 h (5.3 days) | about 16.5 | about 138 h |
| 600 | 19.12 | 159 h (6.6 days) | about 20.8 | about 173 h |
| 1,200 | 36.35 | 303 h (12.6 days) | about 39.9 | about 333 h |

"Full s/day" here is minimal + observers + one hash per day (hash_ms from section 3). The `full` steady figure in section 3 also contains the one save + load.

These assume a fixed population. Real runs grow, and section 6 shows memory, hash and save cost all growing with persons ever lived, which makes long runs infeasible before speed does. For reference, `full` mode in a 1,000-day run at 450 people would be about 4.6 hours of compute, with a heap of about 10 GB by day 1,000 at today's retention.

## 8. Ranked bottlenecks for WP2 (evidence, share at 450 people unless noted)

1. **Heuristic candidate scoring every decision: about 61% of the tick** (`AddMake` inclusive; with the rest of `Choose`, about 81%).
   - Every decision re-scores every made ware from scratch: `GoodValue`, `InputCost`, `WaitingOrSeen`, then `StationReachable`, `KnowsRecipe` and `InputsKnown` over all of its producers.
   - Within that, `InstallTarget` (11% own) and `StationReachable` (7% own) scan the person's memory, and there is per-call array zeroing (5%).
   - The result depends on the person's knowledge, memory, carry and the tick. Most of it changes rarely between one person's consecutive decisions, about 8 ticks apart.
   - Candidates: a per-mind cache of ware feasibility and value, invalidated by version counters on memory, knowledge and carry; a cached recipe dependency graph (WP2 list); removing the per-call allocations. These must keep the hash exact.
2. **Decision overhead outside the scoring: about 10-12%.** Struct copies with write barriers (5%) and unattributed time at GC polls (about 7%, probably partly a sampling artifact) in `HeuristicPolicy.Decide`; `Memmove` from `List.Insert(0)` and `RemoveAt(0)` on paths (3%); `TellAction` (3%). Confirm with a second profiler mode (PerfView CPU) before acting on the `PollGC` share.
3. **Perception: 6-7%** (`Percept.Encode`, `WaterOf`, `Motor.Legal`; 14-17 us per decision, no allocation). Candidate: incremental perception.
4. **Spatial index rebuilds: 2.2%** (1.3-7.3% across sizes). About 1.7 rebuilds per tick, each O(all entities), because each completed step marks the index dirty. The cost per rebuild rose from 34 us to 149 us as entities grew. Candidate: incremental updates of moved bodies.
5. **Pathfinding BFS: 2.2%, rising to 4.0% at 1,200 people** (profiler: `Navigate` 10% inclusive at 1,200). Each search resets a 47,961-entry `_prev` array (O(grid) per search), and paths use `Insert(0)`. Candidates: generation stamps instead of the clear, path reuse.
6. **Social messages and gestures: 1.3% + 0.7% at 450 people, 3.0% + 3.2% at 1,200** (`Messages.Deliver`, `SocialSim.Contacts`). This is the fastest-growing term (super-linear). Candidate: sparse or spatial contact structures.
7. **Instrumentation and long-run costs that grow with persons ever lived:**
   - **State hash:** 7-11% of a day if taken daily; 97% of it is in the mind maps of every ever-lived person.
   - **Save:** 0.33 M chars per person, with the serializer dominated by allocation.
   - **Memory:** 0.49 MB per ever-lived person, never released.

   This is the main blocker for 30,000-day runs. It belongs to WP3 (retention of dead NPC brains and maps, compact map storage) and to WP2 for the hash and save paths.
8. **Small or already cheap:** overlay learning (1.1%), body and needs (1.0%), economy ticks (0.2%), relationships (0.3%), GC (pauses under 0.1% in minimal mode). Nothing in WP2 should start here.

Not measured or not done:
- 1,200 alive through natural growth (estimated about 40 days of the developed world); `founders:40` was used instead.
- Recording at 600 and 1,200.
- Seeds 900002/3 at 450 and above.
- A second profiler mode (PerfView or ETW CPU sampling) to confirm the `PollGC` and `BulkMove` attribution.
- An allocation profile by type (the gc-verbose trace). Allocation hot spots above come from the per-phase allocation counters and from the CPU profile's zeroing frames.
