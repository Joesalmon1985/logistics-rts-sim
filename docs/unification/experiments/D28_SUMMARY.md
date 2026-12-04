# D28 summary for the owner (4 Dec 2026)

What you asked for (owner direction D28, WP1-WP6, and the mid-run addendum A1-A7; register D28.1-D28.16), what was done, and what needs your decision. Every number below comes from the document named next to it. Three items were still running at hand-over and are marked **PENDING**.

The brain in every run is the hand-written heuristic reference brain. Nothing here is learned, evolved or emergent behaviour.

## Against each work package

| item | asked | result | status |
|---|---|---|---|
| WP1 | Profile the real sim at 12-1,200 people, minimal against fully instrumented | Done on six sizes and six modes (`D28_PERF_BASELINE.md`). Cost per person-tick is flat (about 23-28 us), so cost is linear in population. The heuristic planner was about 84% of a tick. Each ever-lived person kept 0.49 MB that was never released, so a 30,000-day run could not finish for memory (about 70 GB at 350 living). | met |
| WP2 / A5 | Exact optimisations of measured bottlenecks | Three batches, every bench hash equal to the WP1 baseline at all six sizes (`D28_PERF_OPTIMISATION.md`). Planner memos and indexes: 2.0x at 450 people. Sparse mind maps and the living roster: memory per person 0.50 -> 0.082 MB, the state hash at 1,200 people 2,765 -> 201 ms, 1.67x at 1,200. Batch 3: the tick no longer depends on how many people ever lived (300,000 padded dead raise s/day by 1.5%). Every cache has a cross-check mode (`--memo-check 1`). No approximation and no reduced intelligence. | met; timings indicative (shared machine) |
| WP3 | Long-duration research mode | `god-train research` with streamed, resumable, identity-checked checkpoints, lineage records, statistics, a bounded event log, a memory monitor, presets; parallel batches, replay from a checkpoint, summaries (`D28_LONGRUN_AUDIT.md`, `D28_LONGRUN_RUNBOOK.md`). A resumed run writes the same files as the continuous run. No integer counter reaches its limit before day 30,000 (lot ids at about day 1 million). | met |
| A1 | Release of the dead in research mode, after proof | Proven and on by default in research mode only. Lockstep tests (15 cases) and 300-day runs on three worlds: equal event streams, live hash equal on 300 of 300 day ends, lineage, statistics and population files byte-identical; births to released parents and grandparents have intact lineage records. Day 300 of developed3: heap 54.7 MB against 190.0 MB, checkpoint 7.0 MB against 31.5 MB gzipped (`d28/b3_release_evidence.md`). Off for ordinary runs, tests and pins, so no pin moved. | met |
| A2 | Overlay off in heuristic-only research, only if inert | The overlay draws no random numbers, is read by no rule or decision and emits no events; tests confirm it. Off by default in research mode only, refused for mixed and trained brains, code preserved. Saving about 3% at 450 people. | met |
| WP4 / A3 | Phase 3 planner; agricultural upper bound first | Bound (`god-train chain-bound`, cross-checked by a scripted chain): a perfect wheat -> flour -> bread chain gives **5.8 nutrition per labour tick at 6 portions** (2.6x infinite forage, 6x finite forage), **1.27 at 1 portion** (0.57x infinite forage). Ranked levers and candidate sets A-D for you (R139). Planner slices 0-9 landed behind switches, all off by default; six switches retired after per-switch paired runs; the rest form P' (`D28_PHASE3_RESULTS.md`). | bound met; productive economy **not met** |
| WP5 / A4 | 300-, 1,000-, 3,000-day experiments on frozen builds | **PENDING: WP5 long experiments.** Report: `docs/unification/experiments/D28_LONG_EXPERIMENTS.md` on branch `d28-longrun`. | running |
| A6 | Idle-machine benchmark, 30,000-day estimates at 72/450/600/1,200 | **PENDING: idle-machine benchmark (A6).** Provisional loaded-machine estimates below. | running |
| A7 | Event-driven processing or exact batching? | Neither is worthwhile now: per-tick work outside decisions is about 3-4% of a day, so the gain is bounded there, at high risk to the pins. The next gains are exact work inside decisions (planner residue, perception, path reuse) (`D28_PERF_OPTIMISATION.md` items 4-5). | met |
| WP6 | Audit genetics, learning and culture | Done (`D28_EVOLUTION_AUDIT.md`). Genome, pedigree and cultural transmission of recipe knowledge are real. Heritable variation that reaches behaviour is almost only fertility, health, lifespan and curiosity; the Hawk/Dove label is redrawn for every newborn; a trait-scale mismatch keeps the genetic share of personality near 1-2%. Most readiness gates for neural work are not met. Neural training stayed paused. | met (audit) |
| Acceptance | Verification and thresholds kept | Every merged batch: compile 0 errors and targeted tests; the only failure is the known gate `H1_H2_H3`, never weakened. No pin moved. **PENDING: final full suite.** | partial |

## Headline numbers and their caveats

- **Speed at 450 people** (minimal mode, steady s/day): 15.3 (WP1) -> 7.6 (batch 1) -> 6.8 (batch 2), on a shared machine (`D28_PERF_OPTIMISATION.md`).
- **Speed at 1,200 people:** 36.4 -> 21.8 -> 13.0 s/day (same caveat).
- **30,000-day estimate, research configuration, loaded machine (provisional)** (`d28/b3_estimate_30k.md`): 72 living 13 h; 450 living 73 h; 600 living 72 h; 1,200 living 179 h, with heap about 1.1 GB and a 105 MB checkpoint at day 30,000. The 450 and 600 figures are inverted by machine load; the document projects about 50 h at 450 and about 95 h at 1,200 on an idle machine (a projection, not a measurement). WP1 at the baseline was 303 h at 1,200 and impossible for memory.
- **PENDING: idle-machine benchmark (A6):** 72 ___ h, 450 ___ h, 600 ___ h, 1,200 ___ h (`d28-bench.ps1 -Set final`, `estimate_30k.md`).
- **Longest completed simulation:** 300 days (the A1/A2 evidence runs on three worlds). **PENDING: WP5 long experiments** (1,000-day runs and the 3,000-day attempt).

## What did not work

- **The productive economy does not yet out-feed foraging autonomously.** Final paired runs, 10 seeds x 30 days (`D28_PHASE3_RESULTS.md` section 6): nutrition per food-work tick with infinite forage is F (forage only) 2.24, B (defaults) 1.94, P' 2.06; P' beats B on 9 of 10 seeds but stays below foraging alone. The measured made-food rate is about 10% of the bound.
- **P' loses survival under finite forage:** 91.5 against 99.0 alive at day 30, equal or lower on 10 of 10 seeds (with `farms:4`: 92.9 against 98.0). So the P' bundle stays off by default.
- **No bread in the final P' runs.** Wheat is harvested (42-150 units a seed) but stays in field bins: the legality mask tests a TAKE against the whole merged lot, which weighs more than one carry. The only autonomous bread of the final batch came from B with `farms:4` (1.2 a seed); an earlier P arm baked bread on 3 of 10 seeds.
- Smelting happens on 3 of 5 iron-mine seeds, from endowed ore only. Personally mined ore needs food in the mine's store, and the switch that does that was retired by the births rule.
- With infinite forage over 60 days P' leads B on 9 of 10 seeds (793.7 against 758.0 alive), but still bakes no bread.

## Decisions needed from you (defaults in force until you answer)

The full numbered list, with defaults, is in `docs/unification/NEXT_RUN_PROMPT.md` "State at hand-over (4 Dec)", "Owner questions to raise". The ones that unblock the most:

1. **Food-chain physics (R139):** keep today's numbers (6 portions, set 0), or apply set A, B, C or D? Also: should portions compound (bread -> ration), and is 8 field plots for about 225 founders intended? *Default: nothing applied.*
2. **Take legality:** may the motor's legality mask test a carry-sized TAKE rather than the whole lot? A gate change, not physics. *Default: unchanged.*
3. **Release of the dead everywhere** (one re-pin batch), and **overlay off outside research mode**? *Default: research mode only.*
4. **Trait scale and heritable personality:** fix the -100..100 / 0..1000 mismatch (moves every pin); run experiment E1 (heritable heuristic temperament with a null control), keeping Darwinian inheritance (nothing learned written back) as the default? *Default: not fixed; E1 not run.*
5. **Land turnover** in long runs (site expiry, building decay, ground-goods decay)? *Default: none.*
