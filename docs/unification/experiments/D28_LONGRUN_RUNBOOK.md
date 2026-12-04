# D28 long-run research: operator runbook

How to launch, watch, resume, replay and summarise research batches of 300, 1,000 and 3,000 days. The tools are `god-train research`, `research-batch`, `research-replay` and `research-summary` (DotNet/God.Train/Research). Background and measurements are in D28_LONGRUN_AUDIT.md §7-9.

**Any change to the sim ends resumability.** A checkpoint records the code hash (God.Sim.dll + god-train.dll), the catalogue, the save version and the tuning hash, and a resume refuses a mismatch. Build once, copy the binaries to their own folder, and run the whole batch from that copy:

```
dotnet build DotNet/God.Train/God.Train.csproj -c Release
cp -r DotNet/God.Train/bin/Release/net10.0 out/bin-<batch>
```

`--allow-code-change` resumes or replays anyway. The run is then no longer one deterministic run, and run.json records the resume.

## 1. Launch

A batch is presets x arms x seeds. Each run is its own `god-train research` process in `OUT/runs/NAME`, and at most `--workers` run at a time. The default is half the logical processors minus one. Use 2-3 on a shared machine.

```
out/bin-<batch>/god-train.exe research-batch --out out/wp5/b300 \
  --presets C1,C2,C3 --seeds 900001-900003 --days 300 --workers 3 \
  --checkpoint-every 10 --keep 3 --stats-every 10 --hash-every 10 --live-every 50 --quiet
```

- `--list-presets` prints every preset and the options it expands to (§6).
- `--dry-run 1` prints, for each run, whether it would start fresh, resume or be skipped, and the exact command.
- `--arms normal,hdr` crosses each preset with the personality arms. For example, `--presets developed3 --arms normal,hdr` gives `developed3+normal` and `developed3+hdr`.
- All other options are passed to every run:
  - runner options: `--checkpoint-every`, `--keep`, `--stats-every`, `--hash-every`, `--live-every`, `--mem-warn-mb`, `--stop-extinct`, `--quiet`;
  - heuristic options, for example the planner's `--p3 MASK` and `--food-mode forage|produce` once merged. Unknown options go into the run spec unchanged, and run.json records them.
- A matrix file gives each run its own options (the `--matrix` format is in `ResearchBatch.cs`):

```
{"days":1000,"common":{"checkpoint-every":"10","hash-every":"10"},
 "runs":[{"name":"c3-a","preset":"C3","seed":900001},
         {"name":"c3-p3","preset":"C3","seed":900001,"args":{"p3":"0x1F","food-mode":"produce"}}]}
```

A single run without a batch:

```
god-train research --preset C3 --seed 900001 --days 300 --out out/wp5/c3-s1 --checkpoint-every 10 --hash-every 10
```

Cadence guidance:

- `--hash-every 10`. A daily hash costs about 7% of the wall time at 225 persons. Daily is only for equivalence proofs.
- `--checkpoint-every 10 --keep 3`. A checkpoint takes 5-8 s at 1,150 persons ever, growing with persons ever.
- `--stats-every 10`. Statistics rows cost almost nothing.
- `--live-every 50`. A full GC per sample gives the live heap; daily would slow the run.
- `--stop-extinct 1` is the default. The run ends at the first day end with no living person. run.json then has `extinct_day`, and `days_completed` is less than `days`.

## 2. Monitor

Each run writes:

- `console.log`: the run's output, plus the batch's start and exit lines.
- `memory.csv`: one row per day with wall time, seconds for the day, heap, working set, live heap (on `--live-every` days), allocated MB, GC counts and checkpoint seconds. It is not deterministic.
- `population_daily.csv`: alive, adults, children, infants, births and deaths per day.
- `OUT/batch_manifest.json`: the status of each run (pending, running, finished, failed) and each attempt (mode, arguments, exit code, wall time, peak working set).

Thresholds, per process (`working_set_mb` in memory.csv):

| working set | action |
|---|---|
| under 4 GB | normal for 225-450 start persons up to about day 500 with the dead retained |
| over `--mem-warn-mb` (default 16,000) | the run prints a WARNING once (stdout and stderr) and goes on |
| total for all workers over about 70% of physical memory | stop the batch (kill the processes; §3 resumes them) and rerun with fewer `--workers` |

Also watch:

- `day_s`, the wall time per day. A doubling with no rise in `alive` points to a leak or a slow path. Report it to the performance owner.
- Checkpoint size, which is about 13.5 KB per person ever (gzip).

## 3. Resume

Run the same `research-batch` command again. For each run it:

- skips a finished run (run.json `finished`, with the same `days`, or an extinct run);
- resumes an interrupted run from its newest checkpoint;
- starts the others fresh.

A run directory whose spec differs from the matrix is refused, never overwritten. Asking for more days continues finished runs from their last checkpoint: raise `--days` from 300 to 1,000 with the same command.

To resume a single run:

```
god-train research --resume out/wp5/c3-s1/checkpoints/ckpt-t0000360000.json.gz [--days 1000]
```

- The resume checks the identity, the tuning hash, and the state hash after load.
- It truncates every deterministic file (lineage, stats, stats_long, events_daily, hashes, population_daily) to its length at the checkpoint, and cuts memory.csv by day.
- The resumed run then writes the same bytes as an uninterrupted run.
- Do not edit run files by hand between attempts.

## 4. Replay a stretch in detail

```
god-train research-replay --from out/wp5/c3-s1/checkpoints/ckpt-t0000360000.json.gz --days 2 --out out/wp5/c3-s1-d300.json [--every 20] [--compact 1] [--max-mb 400]
node tools/replay-viewer/check-trace.js out/wp5/c3-s1-d300.json
```

- The checkpoint must be at a day boundary.
- The recording is the `god-train trace` format, opened by tools/replay-viewer. The viewer's clock starts at `meta.start_tick`, and its day charts count days from the start of the recording.
- The replay writes `RECORDING.hashes.csv` and compares it with the run's `hashes.csv` on the days both have. Use `--hash-every 1` in the original run if you want every day compared. A difference exits non-zero.
- A code change refuses the checkpoint. With `--allow-code-change` the recording no longer shows the run.
- A replay is about 5 KB per person-day at `--every 20`. For example, 2 days from day 20 of C1 (396 persons) gave 3.8 MB in 24 s, including the checkpoint load. Use `--compact 1` or `--max-mb` for long stretches.

## 5. Summarise

`research-batch` writes these at the end of every invocation:

- `OUT/batch_summary.csv`: one row per run. Columns: spec, status, days completed, final alive, extinct and day, founders, births, deaths by cause, deepest generation, founder lines surviving, wall time (all attempts), attempts, peak working set, final state hash.
- `OUT/runs/NAME/summary/`: the per-run tables:
  - `cohorts.csv`: survival to adulthood, lifespan and children, per birth cohort;
  - `generations.csv`;
  - `lineages.csv`: survival and extinction day per founder line;
  - `personality_time.csv`;
  - `observed_strategy.csv`: assigned archetype x observed class;
  - `production.csv`: crafted units per ware per window and per 10 days;
  - `territory.csv`;
  - `stability.csv`: min, max, mean and CV of the living per 100 days, plus the extinction day;
  - `learned.csv`: shares by source, and the kin share of taught and told;
  - `summary.md`.
- `OUT/batch_report.md`: the table, one section per run, and the column labels.

The column labels keep assigned, inherited, learned and observed values apart:

| label | meaning |
|---|---|
| `assigned_archetype_*` | the archetype the person was given |
| `pers_assigned_*` | the weights that archetype sets |
| `pers_genetic_draw_*` | 0.6 x inherited trait + 0.4 x keyed draw (normal arm) |
| `inherited_pheno_*` | phenotype from the genome |
| `observed_*` | class from behaviour (D27 classifier, arbitrary thresholds) |
| `learned_*` | knowledge acquired in life, by source |

Food by source is not in these files. It needs the phase3 observer fields once they are merged.

To summarise again without running (for example with `--cohort-days 50`), use `god-train research-summary --run OUT/runs/NAME [--cohort-days 50] [--out DIR]`.

## 6. Presets

| preset | options |
|---|---|
| developed3 | `--needmask FFF --scenario developed3,stock:2` (225 persons) |
| developed | `--needmask FFF --scenario developed,stock:2` (450) |
| wilderness | `--needmask FFF --tribes 6 --persons 75` (450) |
| unequal | `--needmask FFF --scenario dev:3,prim:3,full:1,stock:2 --persons 75` (450) |
| scarcity | `--forage-stock 10 --forage-regen 6 --lean-days 3 --lean-regen 250` (modifier) |
| normal | none (genetic + keyed-draw personalities) |
| hdr | `--archetypes 1` (Hawk/Dove/Retaliator thirds) |
| C1 | developed3+normal |
| C2 | developed3+hdr |
| C3 | developed3+hdr+scarcity |
| C4 | unequal+hdr |
| C5 | developed+hdr |
| C6 | wilderness+hdr |

How the D27 runs map to presets:

- The D27 X arms are C1/C2/C4/C5/C6 with `--seeds 900001-900002 --days 60`.
- The D27 Y arms are C1/C2 with `--seeds 900001 --days 120`.
- D27's `--lives 1 --time-budget 1` are heuristic-run observers, and its `--workers 3` is threads. None of them changes the world, so no preset includes them. The batch uses processes instead of threads.

## 7. Expected cost per 1,000 days (dead retained)

These are estimates, not measurements. They are extrapolated from the 100-day developed3 smoke run (audit §8):

- live heap 0.50 MB per person ever;
- checkpoint 13.5 KB (gzip) per person ever;
- lineage.jsonl 0.84 KB per person ever;
- 8 persons ever per day at 650-750 alive, from days 60-100;
- wall time: 25 s per sim day in the smoke run (before performance batch 1). The 25-day evidence batch after it (§9 of the audit) ran C1 at 6.5 s per day on average and 7.9 s per day at 435 alive.

Everything scales with **persons ever**, not with the living. Read the real slope from memory.csv after the first 100 days and rescale.

| start | persons ever by day 1,000 | live heap / working set | one checkpoint | checkpoints (keep 3) | other files | wall time |
|---|---|---|---|---|---|---|
| 225 (developed3) | about 8,000-9,000 | about 4.2 GB / 5 GB | about 115 MB, 40-60 s | about 350 MB | about 10 MB | 3-7 h |
| 450 (developed, wilderness, unequal) | about 16,000-18,000 | about 8.5 GB / 10 GB | about 230 MB | about 700 MB | about 20 MB | 6-14 h |

Scaling to other lengths:

- **300 days:** about a third of these figures (about 1.3 GB and 2.6 GB of heap).
- **3,000 days with the dead retained:** about 12.5 GB of heap at 225 and about 25 GB at 450. That is over a 16-32 GB machine with more than one worker, so do not start 3,000-day runs until the dead are released (W3-5).

Figures after the dead are released (W3-5): _to be measured: live heap, checkpoint size and wall time per 1,000 days at 225 and 450._
