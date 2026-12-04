# D28 WP5: long experiments (300, 1,000 and 3,000 days)

These are research runs of the unified heuristic world, run with `god-train research` and `research-batch` (runbook: D28_LONGRUN_RUNBOOK.md). The owner's addendum asks for population, memory, execution time, generations, resource use, economic development and extinction, with results from different frozen builds kept clearly apart.

**Language rules for this whole document.** The brain is a hand-written heuristic (the D14 reference brain). Nothing here is evolved or learned intelligence. These kinds of quantity are kept apart:

- **Assigned personality:** the archetype label, or the archetype's weights, given by one keyed draw per person.
- **Genetic+draw personality:** 0.6 x the inherited trait + 0.4 x a keyed draw (normal arm).
- **Inherited traits:** the phenotype from the genome.
- **Observed behaviour:** a class from what a person did (the D27 classifier, with arbitrary thresholds).
- **Lifetime learning and cultural transmission:** knowledge acquired during life by own discovery, observation, being taught or being told, by kin or non-kin.

A change in archetype shares among the living is differential survival and reproduction of an assigned label. It is not inheritance, because every newborn gets a fresh draw. Two seeds per arm is exploratory, and nothing here is a significance claim.

## Builds

Every run is labelled with its build. Runs from different builds are never pooled without saying so.

| build | commit | code hash (God.Sim.dll + god-train.dll) | contains | published to |
|---|---|---|---|---|
| **B1** | 8942737 (unity/poc) | `a7c9692626326c65a2269374e994082d` | Planner memos (perf batch 1); Phase 3 slices behind `--p3` (default off); research runner batch 2. The dead are retained (about 0.5 MB each). The overlay learner is active. | `out/d28/frozen-8942737` (`dotnet publish -c Release`) |
| **B2** | bfe88de (d28-longrun = unity/poc a0e48ba + WP5 runner additions) | `435ef2b63ec7456f7f1339f629a79c74` | Everything in B1, plus perf batch 2 (sparse mind maps, run-folding mind hash, living roster, binary-search lookups, path stamps, indexed tell topics, gesture attention); planner batch 2 (`--p3` bits 8-14, default off); chain-bound; the Phase 3 and time-budget observers in the research runner (`--phase3-obs`, `--time-budget`); `research-compare`. Release of the dead is **not** included: the dead are retained (about 0.08 MB each with sparse mind maps). The overlay learner is active. | `out/d28/frozen-bfe88de` (`dotnet publish -c Release`) |

The `git_commit` field in `run.json` is the HEAD of the working tree at process start, not the build. The `code_hash` field identifies the build.

### B1 and B2 simulate the same world

**Check.** C1 seed 900001 was run on both builds with the same options, and hashes were written every day.

**Day hashes over days 1-20.**
- Equal on every day except day 3 (B1 `08e31a1e4be09a2a`, B2 `8773849aa5394f65`).
- Equal again from day 4 on.
- Days 10 and 20 also equal the batch 300 run on B1.

**Other outputs over 4 days.** `lineage.jsonl`, `stats.csv`, `stats_long.csv`, `events_daily.csv` and `population_daily.csv` are byte-equal between the builds.

**What this means.**
- The state is the same on every day.
- A real divergence on day 3 would almost certainly not hash equal again on day 4 and after.
- The day-3 difference is therefore in the B2 hash function. It is an edge case in perf batch 2's state hash (run-folding mind hash or sparse maps), not a different simulation.
- It is reported to the lead and is not fixed here.

**Pooling.** The simulated results of the two builds are treated as the same. Only wall time and memory differ. The tables still label every run with its build and never pool the cost columns.

### `--p3 0xF` is the default

`--p3 0xF` gives the same day hashes as no `--p3`. This is expected:
- Bits 0-3 are CropRoute, SeedFetch, NestedMakes and BetterTools.
- All four default to on (HeuristicPolicy.Crops.cs and Make.cs).
- So 0xF only restates the default.

`--p3 0xFF` changes the hash, which shows the option is passed through.

## 1. Batch 300 (build B1)

### Command

```
out/d28/frozen-8942737/god-train.exe research-batch --out out/d28/wp5-b300 --matrix out/d28/wp5-b300-matrix.json --workers 5
```

The matrix runs presets C1-C6 x seeds 900001-900002 for 300 days. Common options:

```
--checkpoint-every 25 --keep 3 --stats-every 10 --hash-every 10 --stop-extinct 1 --live-every 50 --quiet 1
```

The 450-person presets were interleaved with the 225-person ones in the run order.

The presets (D28_LONGRUN_RUNBOOK.md §6):

| preset | world |
|---|---|
| C1 | developed3 (225 persons), normal personalities |
| C2 | C1 + archetypes |
| C3 | C2 + finite forage |
| C4 | 3 developed + 3 primitive factions (450) |
| C5 | 6 developed factions (450) |
| C6 | wilderness, 6 tribes x 75 (450), archetypes |

The machine was shared with two other agents building and testing, so wall times are indicative.

### Per-run table

All 12 runs completed 300 days and none went extinct. The Phase 3 observer was not attached: it was added to the runner after B1. Food by source is therefore not available for this batch.

| run | build | days | final alive | extinct | births | deaths (old age / wound / starvation / other) | deepest gen | founder lines left | wall | peak WS | final hash |
|---|---|---|---|---|---|---|---|---|---|---|---|
| C1-s900001 | B1 | 300 | 442 | no | 2332 | 2115 (2052 / 2 / 41 / 20) | 14 | 177/225 | 49 min | 1390 MB | `b481923df24816b3` |
| C1-s900002 | B1 | 300 | 500 | no | 2501 | 2226 (2189 / 0 / 14 / 23) | 15 | 193/225 | 48 min | 1467 MB | `de944909ea36fe45` |
| C2-s900001 | B1 | 300 | 488 | no | 2269 | 2006 (1694 / 254 / 33 / 25) | 13 | 130/225 | 42 min | 1349 MB | `26ee8c41322ecb26` |
| C2-s900002 | B1 | 300 | 437 | no | 1983 | 1771 (1493 / 250 / 14 / 14) | 14 | 138/225 | 32 min | 1216 MB | `dff48c765a689536` |
| C3-s900001 | B1 | 300 | 79 | no | 391 | 537 (238 / 66 / 218 / 15) | 13 | 28/225 | 8 min | 431 MB | `69cac8ca9a610130` |
| C3-s900002 | B1 | 300 | 73 | no | 397 | 549 (229 / 90 / 210 / 20) | 13 | 25/225 | 7 min | 438 MB | `bc871ca003abdd7d` |
| C4-s900001 | B1 | 300 | 306 | no | 2061 | 2205 (1450 / 620 / 95 / 40) | 13 | 157/450 | 43 min | 1367 MB | `05f02878722c6aed` |
| C4-s900002 | B1 | 300 | 397 | no | 2275 | 2328 (1606 / 643 / 52 / 27) | 13 | 176/450 | 42 min | 1461 MB | `0e7f4307e873a9ea` |
| C5-s900001 | B1 | 300 | 548 | no | 3015 | 2917 (2201 / 582 / 90 / 44) | 13 | 210/450 | 65 min | 1827 MB | `4b5a1510d6c303c6` |
| C5-s900002 | B1 | 300 | 607 | no | 3397 | 3240 (2358 / 761 / 82 / 39) | 14 | 234/450 | 66 min | 2025 MB | `2df416c8695412c9` |
| C6-s900001 | B1 | 300 | 219 | no | 1139 | 1370 (1009 / 281 / 59 / 21) | 13 | 114/450 | 26 min | 908 MB | `d8cd6e3ecb2a1851` |
| C6-s900002 | B1 | 300 | 279 | no | 1248 | 1419 (1024 / 237 / 133 / 25) | 12 | 129/450 | 24 min | 971 MB | `4eb80ecb50844737` |

### Reading (300 days, build B1)

What the tables show, with caveats:

1. **No extinction. Every world reaches a plateau after an early boom.** The living peak around day 60 at 2.5-4.5x the start, fall back by day 120, then hold roughly steady. Day 300, two seeds each:

   | preset | world | living at day 300 |
   |---|---|---|
   | C1 | developed3 | 440-500 |
   | C2 | developed3 + archetypes | 440-490 |
   | C5 | 6 developed factions | 550-610 |
   | C4 | unequal technology | 310-400 |
   | C6 | wilderness | 220-280 |
   | C3 | finite forage | 70-80 |

   Daily CV is 0.16-0.25 in the developed worlds and 0.38-0.57 in C3 and C6. In C3 the first 100 days are a starvation die-off (about half of those deaths). After that, births and deaths balance at a small population. 300 days does not show whether the plateaus hold or drift; that is the purpose of the 1,000-day runs.

2. **Life is short and generations turn over fast.** After day 100 most deaths are old age: 85-97% in C1, 75-90% in the archetype arms. The mean lifespan of the dead in completed cohorts is about 40-71 days (C3 is the low end). Runs reach 12-15 generations in 300 days. Survival to adulthood is above 90% in completed cohorts of every arm, except C3's first cohort (67%). The last 50-day cohort is right-censored and is not comparable.

3. **Violence follows the assigned archetype mix.** Wound deaths:
   - C1 (no archetypes): 0-2 per run.
   - Archetype arms: 66-761 per run (C3 66-90; C4 and C5 580-761).

   Observed behaviour separates by assigned label. Classed aggressive:
   - 17-43% of assigned hawks;
   - 2-5% of doves;
   - 6-16% of retaliators.

   Most people of every label are classed cooperative. The classifier thresholds are arbitrary (D27). This shows that the assigned weights change behaviour. It does not show that anything is learned or inherited.

4. **Archetype shares among the living move a few points, in the same direction in both seeds.** The founders' draw is not exact thirds: 40-44% dove at day 10. In C2, C4 and C5 the dove share falls to 31-37% by day 300 in both seeds, and hawk and retaliator gain correspondingly. C6 is less clear: 33% and 38%. C3 is too small to read: 27-46% between seeds.
   - Under the language rules this is **differential survival and reproduction of label holders**. Each newborn's label is a fresh draw, so it cannot accumulate across generations.
   - It most likely reflects the dove-heavy founder draw being replaced by thirds as the founders die.
   - With two seeds it is not a measured preference for any label.

5. **Economic activity is front-loaded and mostly fades.** In most runs, crafted units per living person fall 2-10x from days 1-100 to days 201-300. Kinds of goods made fall from 17-24 to 3-10 per 100 days.
   - Territory stops changing after about day 30:
     - HQs and roads are constant (C1: 15 HQs, 24-27 roads; C5: 30-31 HQs, 48-50 roads).
     - Buildings grow by under 10%.
   - The wilderness (C6) makes almost nothing in any period: no roads, 6 HQs, 2 kinds of goods.
   - Exceptions: C5 seed 900002 and C3 seed 900002 sustain cooked fish, at about 0.25-0.35 food units per person per 10 days up to day 300. C5 seed 900001 sustains meat and toys at a lower rate.
   - A plausible reading: the founders' starting stock and knowledge drive the early output, and later generations mostly forage and do not rebuild chains. Confirming this needs the Phase 3 observer (food by source, food-work ticks). It is a question for the 1,000-day runs and the planner's productive arm, not a conclusion.

6. **Lineages concentrate.** Founder lines with a living member at day 300:

   | preset | share of founder lines left |
   |---|---|
   | C1 | 79-86% |
   | C2 | 58-61% |
   | C4 | 35-39% |
   | C5 | 47-52% |
   | C6 | 25-29% |
   | C3 | 11-12% |

   A line counts everyone descended through either parent, so founders who had children together share descendants. That is why the share of the living in the top 1 line is large (22-84%) and why "top 5" often equals "top 1".

7. **Lifetime learning is mostly "told".**
   - "Told" is 59-81% of acquisitions in the developed and wilderness worlds and 38-44% in C3.
   - "Own" discovery is 2-7%, except in C3 (18-20%).
   - About 10-17% of teaching and 18-44% of telling is between kin.

   This is cultural transmission during life. Nothing passes genetically.

8. **Inherited traits: no large drift in 300 days.**
   - Newborn means of fertility, lifespan and curiosity stay within a few percent of their start.
   - The newborn health mean is lower in the last 50 days than in the first 50 in all 12 runs, by 2-68 points (most by 5-30; C3 seed 900002 by 68). That could be weak selection, drift or sampling; nothing here tests it.
   - Genetic+draw personality (C1) does not move beyond sampling noise.
   - The archetype arms' personality means only mirror the label draw.

**What cannot be concluded:**

- Long-run stability or extinction beyond 300 days.
- Whether any between-arm difference exceeds seed-to-seed variation (two seeds).
- Whether the production decline is a property of the heuristic or of the starting endowments.
- Anything evolutionary: labels are redrawn, and there is no selection test.

### Cost (build B1)

| preset | s/day | live heap at day 300 | peak working set |
|---|---|---|---|
| C5 | 12-14.5 | 1.7-1.9 GB | 1.8-2.0 GB |
| C1, C2, C4 | 5.5-12 | 1.1-1.3 GB | 1.2-1.5 GB |
| C6 | 3-7 | 0.8 GB | 0.9-1.0 GB |
| C3 | 1-2 | 0.32 GB | 0.43 GB |

- Wall time was 0.12-1.11 h per run and about 2 h for the whole batch with 5 workers.
- Live heap per person ever lived was 0.49-0.51 MB in every run, because the dead are retained.
- The total god-train working set stayed under 7 GB.
- State hashes every 10 days took 30-175 s per run. Checkpoints took 40-210 s.
- Cost tracks persons ever lived, not the living. Per-run figures are in Appendix A, "Cost".

## Appendix A: batch 300 comparison tables (generated)

Generated by `god-train research-compare --batch out/d28/wp5-b300`. The CSV copies are in the batch directory, which is not committed. All runs used build B1 (code hash `a7c96926`). A `none` archetype row counts persons who died before their mind was seeded.

### Population (living persons)

Alive at the day end; `-` = not reached; min / max / CV over the whole run (daily); extinction day if any.

| run | build (code hash) | preset | seed | days | day 30 | day 60 | day 120 | day 200 | day 300 | day 1000 | day 2000 | day 3000 | min | max | CV | extinct |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| C1-s900001 | a7c96926 | C1 | 900001 | 300 | 496 | 748 | 569 | 510 | 442 | - | - | - | 225 | 774 | 0.19 | no |
| C1-s900002 | a7c96926 | C1 | 900002 | 300 | 580 | 894 | 618 | 480 | 500 | - | - | - | 225 | 917 | 0.25 | no |
| C2-s900001 | a7c96926 | C2 | 900001 | 300 | 354 | 561 | 530 | 503 | 488 | - | - | - | 203 | 572 | 0.17 | no |
| C2-s900002 | a7c96926 | C2 | 900002 | 300 | 421 | 634 | 439 | 365 | 437 | - | - | - | 221 | 662 | 0.22 | no |
| C3-s900001 | a7c96926 | C3 | 900001 | 300 | 100 | 95 | 69 | 72 | 79 | - | - | - | 57 | 230 | 0.38 | no |
| C3-s900002 | a7c96926 | C3 | 900002 | 300 | 105 | 114 | 56 | 58 | 73 | - | - | - | 45 | 272 | 0.57 | no |
| C4-s900001 | a7c96926 | C4 | 900001 | 300 | 581 | 675 | 417 | 383 | 306 | - | - | - | 306 | 726 | 0.22 | no |
| C4-s900002 | a7c96926 | C4 | 900002 | 300 | 599 | 761 | 442 | 426 | 397 | - | - | - | 393 | 808 | 0.22 | no |
| C5-s900001 | a7c96926 | C5 | 900001 | 300 | 585 | 874 | 760 | 539 | 548 | - | - | - | 403 | 910 | 0.20 | no |
| C5-s900002 | a7c96926 | C5 | 900002 | 300 | 749 | 989 | 667 | 697 | 607 | - | - | - | 410 | 1028 | 0.16 | no |
| C6-s900001 | a7c96926 | C6 | 900001 | 300 | 521 | 487 | 195 | 259 | 219 | - | - | - | 189 | 559 | 0.39 | no |
| C6-s900002 | a7c96926 | C6 | 900002 | 300 | 575 | 562 | 176 | 249 | 279 | - | - | - | 147 | 636 | 0.45 | no |

### Births and deaths per 100 days

From the lineage records; deaths by cause.

| run | days | births | deaths | starvation | wound | disease | old_age | childbirth | exposure | violence | accident |
|---|---|---|---|---|---|---|---|---|---|---|---|
| C1-s900001 | 1-100 | 926 | 500 | 28 | 1 | 0 | 462 | 9 | 0 | 0 | 0 |
| C1-s900001 | 101-200 | 717 | 858 | 4 | 1 | 1 | 848 | 4 | 0 | 0 | 0 |
| C1-s900001 | 201-300 | 689 | 757 | 9 | 0 | 1 | 742 | 5 | 0 | 0 | 0 |
| C1-s900002 | 1-100 | 1089 | 561 | 9 | 0 | 1 | 541 | 10 | 0 | 0 | 0 |
| C1-s900002 | 101-200 | 698 | 971 | 2 | 0 | 0 | 963 | 6 | 0 | 0 | 0 |
| C1-s900002 | 201-300 | 714 | 694 | 3 | 0 | 0 | 685 | 6 | 0 | 0 | 0 |
| C2-s900001 | 1-100 | 816 | 480 | 18 | 141 | 4 | 306 | 6 | 5 | 0 | 0 |
| C2-s900001 | 101-200 | 730 | 788 | 8 | 78 | 0 | 696 | 5 | 1 | 0 | 0 |
| C2-s900001 | 201-300 | 723 | 738 | 7 | 35 | 0 | 692 | 3 | 1 | 0 | 0 |
| C2-s900002 | 1-100 | 819 | 505 | 10 | 117 | 2 | 372 | 4 | 0 | 0 | 0 |
| C2-s900002 | 101-200 | 549 | 723 | 3 | 79 | 1 | 635 | 3 | 2 | 0 | 0 |
| C2-s900002 | 201-300 | 615 | 543 | 1 | 54 | 0 | 486 | 2 | 0 | 0 | 0 |
| C3-s900001 | 1-100 | 136 | 295 | 160 | 47 | 2 | 79 | 0 | 7 | 0 | 0 |
| C3-s900001 | 101-200 | 125 | 119 | 26 | 10 | 1 | 80 | 1 | 1 | 0 | 0 |
| C3-s900001 | 201-300 | 130 | 123 | 32 | 9 | 0 | 79 | 1 | 2 | 0 | 0 |
| C3-s900002 | 1-100 | 170 | 341 | 189 | 59 | 0 | 83 | 2 | 8 | 0 | 0 |
| C3-s900002 | 101-200 | 107 | 103 | 8 | 13 | 3 | 77 | 1 | 1 | 0 | 0 |
| C3-s900002 | 201-300 | 120 | 105 | 13 | 18 | 0 | 69 | 2 | 3 | 0 | 0 |
| C4-s900001 | 1-100 | 880 | 861 | 50 | 359 | 7 | 433 | 3 | 8 | 0 | 1 |
| C4-s900001 | 101-200 | 657 | 743 | 22 | 167 | 2 | 544 | 4 | 4 | 0 | 0 |
| C4-s900001 | 201-300 | 524 | 601 | 23 | 94 | 1 | 473 | 6 | 4 | 0 | 0 |
| C4-s900002 | 1-100 | 956 | 906 | 34 | 361 | 1 | 498 | 5 | 7 | 0 | 0 |
| C4-s900002 | 101-200 | 699 | 773 | 5 | 163 | 1 | 594 | 8 | 2 | 0 | 0 |
| C4-s900002 | 201-300 | 620 | 649 | 13 | 119 | 0 | 514 | 2 | 1 | 0 | 0 |
| C5-s900001 | 1-100 | 1286 | 895 | 49 | 342 | 4 | 480 | 16 | 4 | 0 | 0 |
| C5-s900001 | 101-200 | 888 | 1190 | 21 | 148 | 3 | 1008 | 6 | 4 | 0 | 0 |
| C5-s900001 | 201-300 | 841 | 832 | 20 | 92 | 2 | 713 | 2 | 3 | 0 | 0 |
| C5-s900002 | 1-100 | 1345 | 1064 | 48 | 396 | 3 | 602 | 6 | 8 | 0 | 1 |
| C5-s900002 | 101-200 | 1089 | 1123 | 18 | 194 | 3 | 897 | 7 | 4 | 0 | 0 |
| C5-s900002 | 201-300 | 963 | 1053 | 16 | 171 | 3 | 859 | 3 | 1 | 0 | 0 |
| C6-s900001 | 1-100 | 436 | 671 | 33 | 215 | 4 | 413 | 4 | 2 | 0 | 0 |
| C6-s900001 | 101-200 | 374 | 330 | 18 | 33 | 1 | 272 | 3 | 3 | 0 | 0 |
| C6-s900001 | 201-300 | 329 | 369 | 8 | 33 | 0 | 324 | 4 | 0 | 0 | 0 |
| C6-s900002 | 1-100 | 485 | 694 | 77 | 151 | 9 | 449 | 1 | 7 | 0 | 0 |
| C6-s900002 | 101-200 | 345 | 337 | 22 | 42 | 0 | 267 | 3 | 3 | 0 | 0 |
| C6-s900002 | 201-300 | 418 | 388 | 34 | 44 | 0 | 308 | 1 | 1 | 0 | 0 |

### Generations and founder lines

A founder line is everyone descended from that founder through either parent (the founder included). Top-k: the k lines with the most living members at the end; share of the living who belong to at least one of them.

| run | deepest generation | lines with a living member | living | top 1 line share | top 5 lines share | top 10 lines share |
|---|---|---|---|---|---|---|
| C1-s900001 | 14 | 177/225 | 442 | 40% | 71% | 88% |
| C1-s900002 | 15 | 193/225 | 500 | 43% | 71% | 71% |
| C2-s900001 | 13 | 130/225 | 488 | 43% | 43% | 43% |
| C2-s900002 | 14 | 138/225 | 437 | 31% | 48% | 48% |
| C3-s900001 | 13 | 28/225 | 79 | 84% | 84% | 84% |
| C3-s900002 | 13 | 25/225 | 73 | 49% | 49% | 95% |
| C4-s900001 | 13 | 157/450 | 306 | 23% | 30% | 50% |
| C4-s900002 | 13 | 176/450 | 397 | 30% | 30% | 30% |
| C5-s900001 | 13 | 210/450 | 548 | 22% | 55% | 55% |
| C5-s900002 | 14 | 234/450 | 607 | 28% | 41% | 42% |
| C6-s900001 | 13 | 114/450 | 219 | 34% | 56% | 56% |
| C6-s900002 | 12 | 129/450 | 279 | 24% | 24% | 24% |

### Birth cohorts (50 days)

Founders are cohort `founders`. Survival to adulthood counts those who matured; late cohorts are right-censored (their members are young or still alive at the end), so their shares and lifespans are not comparable with early cohorts.

| run | cohort (birth day) | born | reached adulthood | died | mean lifespan of the dead (days) | mean children |
|---|---|---|---|---|---|---|
| C1-s900001 | founders | 225 | 100% | 225 | 68.3 | 3.43 |
| C1-s900001 | 0-49 | 507 | 99% | 507 | 70.0 | 1.89 |
| C1-s900001 | 50-99 | 419 | 100% | 419 | 70.6 | 1.64 |
| C1-s900001 | 100-149 | 343 | 99% | 343 | 70.6 | 2.20 |
| C1-s900001 | 150-199 | 374 | 100% | 374 | 70.7 | 2.09 |
| C1-s900001 | 200-249 | 401 | 100% | 241 | 70.8 | 1.46 |
| C1-s900001 | 250-299 | 288 | 80% | 6 | 15.2 | 0.44 |
| C1-s900002 | founders | 225 | 100% | 225 | 70.6 | 4.17 |
| C1-s900002 | 0-49 | 616 | 99% | 616 | 70.6 | 1.81 |
| C1-s900002 | 50-99 | 473 | 100% | 473 | 70.7 | 1.52 |
| C1-s900002 | 100-149 | 357 | 99% | 357 | 70.1 | 1.94 |
| C1-s900002 | 150-199 | 341 | 100% | 341 | 70.9 | 1.99 |
| C1-s900002 | 200-249 | 352 | 99% | 211 | 70.1 | 1.92 |
| C1-s900002 | 250-299 | 362 | 80% | 3 | 23.8 | 0.51 |
| C2-s900001 | founders | 225 | 100% | 225 | 55.1 | 2.88 |
| C2-s900001 | 0-49 | 394 | 95% | 394 | 63.3 | 2.11 |
| C2-s900001 | 50-99 | 422 | 97% | 422 | 65.3 | 1.69 |
| C2-s900001 | 100-149 | 344 | 99% | 344 | 67.8 | 2.18 |
| C2-s900001 | 150-199 | 386 | 98% | 386 | 68.4 | 1.97 |
| C2-s900001 | 200-249 | 385 | 99% | 225 | 66.9 | 1.71 |
| C2-s900001 | 250-299 | 338 | 78% | 10 | 15.0 | 0.52 |
| C2-s900002 | founders | 225 | 100% | 225 | 62.0 | 3.10 |
| C2-s900002 | 0-49 | 456 | 95% | 456 | 64.4 | 1.86 |
| C2-s900002 | 50-99 | 363 | 98% | 363 | 66.3 | 1.46 |
| C2-s900002 | 100-149 | 264 | 97% | 264 | 65.5 | 2.06 |
| C2-s900002 | 150-199 | 285 | 97% | 285 | 65.5 | 2.01 |
| C2-s900002 | 200-249 | 279 | 99% | 170 | 63.8 | 2.18 |
| C2-s900002 | 250-299 | 336 | 79% | 8 | 14.2 | 0.50 |
| C3-s900001 | founders | 225 | 100% | 225 | 37.9 | 0.72 |
| C3-s900001 | 0-49 | 90 | 67% | 90 | 41.3 | 1.00 |
| C3-s900001 | 50-99 | 46 | 100% | 46 | 64.8 | 2.43 |
| C3-s900001 | 100-149 | 65 | 98% | 65 | 61.6 | 2.00 |
| C3-s900001 | 150-199 | 60 | 98% | 60 | 63.5 | 2.20 |
| C3-s900001 | 200-249 | 67 | 93% | 43 | 55.5 | 1.90 |
| C3-s900001 | 250-299 | 63 | 78% | 8 | 18.8 | 0.46 |
| C3-s900002 | founders | 225 | 100% | 225 | 39.9 | 1.05 |
| C3-s900002 | 0-49 | 124 | 53% | 124 | 31.3 | 0.69 |
| C3-s900002 | 50-99 | 46 | 91% | 46 | 58.5 | 2.46 |
| C3-s900002 | 100-149 | 58 | 93% | 58 | 58.0 | 1.88 |
| C3-s900002 | 150-199 | 49 | 94% | 49 | 59.1 | 1.78 |
| C3-s900002 | 200-249 | 48 | 90% | 38 | 50.5 | 2.46 |
| C3-s900002 | 250-299 | 72 | 82% | 9 | 20.1 | 0.64 |
| C4-s900001 | founders | 450 | 100% | 450 | 52.6 | 1.91 |
| C4-s900001 | 0-49 | 505 | 91% | 505 | 57.7 | 1.54 |
| C4-s900001 | 50-99 | 375 | 93% | 375 | 56.4 | 1.77 |
| C4-s900001 | 100-149 | 358 | 95% | 358 | 60.3 | 1.86 |
| C4-s900001 | 150-199 | 299 | 96% | 299 | 62.6 | 1.85 |
| C4-s900001 | 200-249 | 282 | 95% | 189 | 57.7 | 1.73 |
| C4-s900001 | 250-299 | 242 | 77% | 29 | 18.2 | 0.47 |
| C4-s900002 | founders | 450 | 100% | 450 | 51.8 | 2.17 |
| C4-s900002 | 0-49 | 583 | 92% | 583 | 57.5 | 1.35 |
| C4-s900002 | 50-99 | 373 | 95% | 373 | 60.6 | 1.85 |
| C4-s900002 | 100-149 | 355 | 95% | 355 | 61.1 | 2.06 |
| C4-s900002 | 150-199 | 344 | 95% | 344 | 58.8 | 1.86 |
| C4-s900002 | 200-249 | 327 | 96% | 211 | 59.7 | 1.83 |
| C4-s900002 | 250-299 | 293 | 77% | 12 | 19.9 | 0.42 |
| C5-s900001 | founders | 450 | 100% | 450 | 50.9 | 2.34 |
| C5-s900001 | 0-49 | 650 | 93% | 650 | 60.2 | 1.93 |
| C5-s900001 | 50-99 | 636 | 94% | 636 | 63.6 | 1.66 |
| C5-s900001 | 100-149 | 489 | 96% | 489 | 63.9 | 1.72 |
| C5-s900001 | 150-199 | 399 | 94% | 399 | 64.2 | 2.10 |
| C5-s900001 | 200-249 | 429 | 97% | 267 | 62.0 | 1.86 |
| C5-s900001 | 250-299 | 412 | 80% | 26 | 18.4 | 0.46 |
| C5-s900002 | founders | 450 | 100% | 450 | 54.2 | 2.81 |
| C5-s900002 | 0-49 | 796 | 92% | 796 | 58.0 | 1.55 |
| C5-s900002 | 50-99 | 549 | 95% | 549 | 61.4 | 1.86 |
| C5-s900002 | 100-149 | 553 | 97% | 553 | 64.3 | 2.12 |
| C5-s900002 | 150-199 | 536 | 95% | 536 | 62.3 | 1.74 |
| C5-s900002 | 200-249 | 486 | 98% | 304 | 60.2 | 1.90 |
| C5-s900002 | 250-299 | 477 | 77% | 52 | 15.1 | 0.50 |
| C6-s900001 | founders | 450 | 100% | 450 | 55.2 | 1.22 |
| C6-s900001 | 0-49 | 291 | 96% | 291 | 60.8 | 1.01 |
| C6-s900001 | 50-99 | 145 | 99% | 145 | 64.6 | 2.15 |
| C6-s900001 | 100-149 | 183 | 96% | 183 | 65.0 | 2.16 |
| C6-s900001 | 150-199 | 191 | 98% | 191 | 68.2 | 1.80 |
| C6-s900001 | 200-249 | 157 | 97% | 104 | 63.8 | 1.90 |
| C6-s900001 | 250-299 | 172 | 77% | 6 | 24.0 | 0.51 |
| C6-s900002 | founders | 450 | 100% | 450 | 57.7 | 1.44 |
| C6-s900002 | 0-49 | 350 | 98% | 350 | 63.5 | 0.87 |
| C6-s900002 | 50-99 | 135 | 99% | 135 | 66.1 | 1.70 |
| C6-s900002 | 100-149 | 132 | 100% | 132 | 62.5 | 2.83 |
| C6-s900002 | 150-199 | 213 | 99% | 213 | 64.0 | 2.09 |
| C6-s900002 | 200-249 | 208 | 100% | 133 | 62.0 | 1.82 |
| C6-s900002 | 250-299 | 210 | 79% | 6 | 21.4 | 0.56 |

### Assigned archetype shares among the living (archetype arms)

The archetype is an ASSIGNED label: every newborn gets a fresh keyed draw (equal thirds), not its parents' archetype. A change in these shares is differential survival and reproduction of the label's holders within a generation, not inheritance.

| run | day | living | hawk | dove | retaliator |
|---|---|---|---|---|---|
| C2-s900001 | 10 | 238 | 30% | 40% | 29% |
| C2-s900001 | 30 | 354 | 28% | 42% | 30% |
| C2-s900001 | 60 | 561 | 28% | 42% | 30% |
| C2-s900001 | 120 | 530 | 32% | 35% | 33% |
| C2-s900001 | 200 | 503 | 32% | 30% | 38% |
| C2-s900001 | 300 | 488 | 32% | 35% | 33% |
| C2-s900002 | 10 | 272 | 26% | 40% | 34% |
| C2-s900002 | 30 | 421 | 27% | 40% | 33% |
| C2-s900002 | 60 | 634 | 28% | 38% | 34% |
| C2-s900002 | 120 | 439 | 33% | 39% | 29% |
| C2-s900002 | 200 | 365 | 30% | 38% | 32% |
| C2-s900002 | 300 | 437 | 33% | 31% | 35% |
| C3-s900001 | 10 | 230 | 30% | 42% | 29% |
| C3-s900001 | 30 | 100 | 29% | 36% | 35% |
| C3-s900001 | 60 | 95 | 28% | 37% | 35% |
| C3-s900001 | 120 | 69 | 38% | 32% | 30% |
| C3-s900001 | 200 | 72 | 35% | 43% | 22% |
| C3-s900001 | 300 | 79 | 20% | 46% | 34% |
| C3-s900002 | 10 | 270 | 27% | 40% | 34% |
| C3-s900002 | 30 | 105 | 29% | 32% | 39% |
| C3-s900002 | 60 | 114 | 23% | 39% | 39% |
| C3-s900002 | 120 | 56 | 23% | 41% | 36% |
| C3-s900002 | 200 | 58 | 34% | 43% | 22% |
| C3-s900002 | 300 | 73 | 29% | 27% | 44% |
| C4-s900001 | 10 | 444 | 29% | 41% | 30% |
| C4-s900001 | 30 | 581 | 24% | 44% | 32% |
| C4-s900001 | 60 | 675 | 22% | 44% | 35% |
| C4-s900001 | 120 | 417 | 27% | 35% | 39% |
| C4-s900001 | 200 | 383 | 31% | 36% | 33% |
| C4-s900001 | 300 | 306 | 28% | 37% | 35% |
| C4-s900002 | 10 | 442 | 24% | 44% | 31% |
| C4-s900002 | 30 | 599 | 24% | 41% | 35% |
| C4-s900002 | 60 | 761 | 25% | 43% | 31% |
| C4-s900002 | 120 | 442 | 27% | 41% | 32% |
| C4-s900002 | 200 | 426 | 28% | 33% | 39% |
| C4-s900002 | 300 | 397 | 31% | 36% | 34% |
| C5-s900001 | 10 | 445 | 28% | 43% | 29% |
| C5-s900001 | 30 | 585 | 24% | 45% | 31% |
| C5-s900001 | 60 | 874 | 27% | 41% | 32% |
| C5-s900001 | 120 | 760 | 31% | 34% | 35% |
| C5-s900001 | 200 | 539 | 29% | 37% | 34% |
| C5-s900001 | 300 | 548 | 31% | 34% | 34% |
| C5-s900002 | 10 | 511 | 25% | 40% | 34% |
| C5-s900002 | 30 | 749 | 25% | 40% | 35% |
| C5-s900002 | 60 | 989 | 25% | 43% | 32% |
| C5-s900002 | 120 | 667 | 27% | 36% | 37% |
| C5-s900002 | 200 | 697 | 29% | 39% | 32% |
| C5-s900002 | 300 | 607 | 29% | 34% | 37% |
| C6-s900001 | 10 | 420 | 29% | 41% | 30% |
| C6-s900001 | 30 | 521 | 26% | 43% | 30% |
| C6-s900001 | 60 | 487 | 23% | 46% | 31% |
| C6-s900001 | 120 | 195 | 29% | 34% | 37% |
| C6-s900001 | 200 | 259 | 36% | 31% | 33% |
| C6-s900001 | 300 | 219 | 32% | 33% | 35% |
| C6-s900002 | 10 | 454 | 27% | 41% | 32% |
| C6-s900002 | 30 | 575 | 27% | 39% | 34% |
| C6-s900002 | 60 | 562 | 26% | 39% | 35% |
| C6-s900002 | 120 | 176 | 33% | 38% | 30% |
| C6-s900002 | 200 | 249 | 27% | 42% | 31% |
| C6-s900002 | 300 | 279 | 30% | 38% | 32% |

### Newborn personality and inherited phenotype (per 50 days)

Means over the persons born in each 50-day block (weighted by the statistics windows). Personality: in the normal arm (C1) the GENETIC+DRAW value (0.6 x inherited trait + 0.4 x keyed draw); in the archetype arms (C2-C6) the ASSIGNED archetype weights, so it only mirrors the draw. Phenotype: INHERITED (from the genome).

| run | personality source | born in days | newborns | pers aggression | pers risk_aversion | pers reciprocity | pers forgiveness | pers sociability | pers trust | pheno fertility | pheno health | pheno lifespan | pheno curiosity |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| C1-s900001 | genetic+draw | 1-50 | 507 | 213.7 | 789.8 | 216.5 | 212.7 | 215.8 | 214.5 | 573.7 | 564.0 | 570.7 | 996.7 |
| C1-s900001 | genetic+draw | 51-100 | 419 | 207.5 | 787.1 | 212.3 | 207.8 | 210.8 | 228.9 | 570.2 | 556.1 | 564.5 | 1005.1 |
| C1-s900001 | genetic+draw | 101-150 | 343 | 210.8 | 783.4 | 211.2 | 215.9 | 207.4 | 211.1 | 558.3 | 550.6 | 561.4 | 1003.1 |
| C1-s900001 | genetic+draw | 151-200 | 374 | 194.1 | 792.1 | 211.1 | 218.5 | 214.2 | 200.1 | 572.3 | 546.6 | 555.4 | 997.9 |
| C1-s900001 | genetic+draw | 201-250 | 401 | 203.2 | 787.8 | 208.1 | 208.4 | 210.4 | 198.4 | 577.1 | 550.7 | 561.3 | 1008.3 |
| C1-s900001 | genetic+draw | 251-300 | 288 | 207.1 | 789.1 | 221.5 | 220.5 | 209.6 | 198.4 | 581.6 | 542.4 | 560.7 | 1001.8 |
| C1-s900002 | genetic+draw | 1-50 | 616 | 213.9 | 785.1 | 207.2 | 210.8 | 213.4 | 217.2 | 576.4 | 573.3 | 573.8 | 989.1 |
| C1-s900002 | genetic+draw | 51-100 | 473 | 207.5 | 785.1 | 212.7 | 212.3 | 203.3 | 210.4 | 571.1 | 564.3 | 566.7 | 980.7 |
| C1-s900002 | genetic+draw | 101-150 | 357 | 215.7 | 786.7 | 210.8 | 215.6 | 216.2 | 210.9 | 572.7 | 567.6 | 560.8 | 981.8 |
| C1-s900002 | genetic+draw | 151-200 | 341 | 214.3 | 791.7 | 213.7 | 218.0 | 214.0 | 209.6 | 572.4 | 563.0 | 573.9 | 986.2 |
| C1-s900002 | genetic+draw | 201-250 | 352 | 191.7 | 797.1 | 203.6 | 200.7 | 213.3 | 221.5 | 578.4 | 560.1 | 569.2 | 983.9 |
| C1-s900002 | genetic+draw | 251-300 | 362 | 196.5 | 797.9 | 208.8 | 215.7 | 204.0 | 217.2 | 575.6 | 556.1 | 567.4 | 974.8 |
| C2-s900001 | assigned | 1-50 | 394 | 404.6 | 533.6 | 640.3 | 531.6 | 213.3 | 215.6 | 572.9 | 561.4 | 585.0 | 996.4 |
| C2-s900001 | assigned | 51-100 | 422 | 430.0 | 497.1 | 644.4 | 479.8 | 214.9 | 229.5 | 570.1 | 557.5 | 573.2 | 996.9 |
| C2-s900001 | assigned | 101-150 | 344 | 476.1 | 461.6 | 605.2 | 494.2 | 209.5 | 220.0 | 566.7 | 556.4 | 575.3 | 999.7 |
| C2-s900001 | assigned | 151-200 | 386 | 439.8 | 483.2 | 645.7 | 460.4 | 210.6 | 205.1 | 566.7 | 544.3 | 570.0 | 998.1 |
| C2-s900001 | assigned | 201-250 | 385 | 414.2 | 524.2 | 635.3 | 527.2 | 202.3 | 211.9 | 573.8 | 543.6 | 582.3 | 987.0 |
| C2-s900001 | assigned | 251-300 | 338 | 442.6 | 489.4 | 630.8 | 490.5 | 212.9 | 196.9 | 584.8 | 548.5 | 586.1 | 992.0 |
| C2-s900002 | assigned | 1-50 | 456 | 426.5 | 506.2 | 637.8 | 500.9 | 217.6 | 219.5 | 565.7 | 571.8 | 568.3 | 983.6 |
| C2-s900002 | assigned | 51-100 | 363 | 440.0 | 500.0 | 620.1 | 519.9 | 202.7 | 212.3 | 552.3 | 570.8 | 564.9 | 991.2 |
| C2-s900002 | assigned | 101-150 | 264 | 421.7 | 518.2 | 629.3 | 528.8 | 206.7 | 212.4 | 560.0 | 560.1 | 563.5 | 999.6 |
| C2-s900002 | assigned | 151-200 | 285 | 440.3 | 497.2 | 623.5 | 511.2 | 213.4 | 209.1 | 560.9 | 568.6 | 570.7 | 1003.8 |
| C2-s900002 | assigned | 201-250 | 279 | 423.0 | 510.0 | 638.9 | 504.2 | 215.9 | 200.5 | 566.2 | 572.0 | 578.9 | 1002.9 |
| C2-s900002 | assigned | 251-300 | 336 | 452.6 | 476.3 | 630.2 | 475.1 | 213.6 | 236.5 | 575.0 | 566.9 | 577.0 | 995.4 |
| C3-s900001 | assigned | 1-50 | 90 | 384.4 | 553.3 | 651.1 | 540.0 | 209.1 | 210.9 | 557.6 | 563.4 | 585.5 | 1014.2 |
| C3-s900001 | assigned | 51-100 | 46 | 530.4 | 421.8 | 556.5 | 517.4 | 255.5 | 208.4 | 534.8 | 547.7 | 569.5 | 1023.0 |
| C3-s900001 | assigned | 101-150 | 65 | 392.3 | 536.9 | 660.0 | 506.2 | 200.2 | 249.4 | 536.4 | 544.1 | 554.1 | 976.8 |
| C3-s900001 | assigned | 151-200 | 60 | 453.4 | 500.0 | 593.4 | 560.0 | 225.0 | 219.2 | 493.3 | 532.8 | 580.6 | 1011.5 |
| C3-s900001 | assigned | 201-250 | 67 | 387.2 | 543.1 | 661.0 | 512.4 | 213.9 | 227.1 | 510.4 | 545.9 | 562.2 | 972.2 |
| C3-s900001 | assigned | 251-300 | 63 | 331.7 | 601.6 | 684.1 | 550.8 | 202.2 | 228.3 | 521.3 | 541.7 | 573.8 | 982.2 |
| C3-s900002 | assigned | 1-50 | 124 | 426.7 | 513.1 | 626.8 | 526.2 | 194.1 | 211.0 | 560.8 | 575.8 | 566.9 | 984.7 |
| C3-s900002 | assigned | 51-100 | 46 | 430.4 | 500.0 | 639.1 | 491.3 | 227.1 | 244.9 | 561.6 | 562.5 | 537.5 | 998.0 |
| C3-s900002 | assigned | 101-150 | 58 | 379.3 | 562.1 | 648.3 | 555.2 | 210.1 | 179.4 | 573.4 | 539.1 | 578.8 | 991.6 |
| C3-s900002 | assigned | 151-200 | 49 | 458.4 | 500.0 | 583.3 | 575.1 | 242.8 | 218.3 | 581.2 | 545.7 | 579.4 | 997.8 |
| C3-s900002 | assigned | 201-250 | 48 | 471.2 | 467.8 | 606.0 | 500.8 | 233.8 | 216.4 | 576.8 | 519.2 | 550.6 | 1000.3 |
| C3-s900002 | assigned | 251-300 | 72 | 430.6 | 483.3 | 663.9 | 433.3 | 219.2 | 223.1 | 553.4 | 508.4 | 573.0 | 1010.0 |
| C4-s900001 | assigned | 1-50 | 505 | 416.0 | 516.6 | 643.0 | 506.3 | 210.9 | 221.7 | 576.4 | 582.4 | 580.2 | 991.8 |
| C4-s900001 | assigned | 51-100 | 375 | 462.7 | 467.7 | 623.0 | 475.2 | 209.3 | 219.1 | 567.6 | 576.3 | 585.8 | 998.4 |
| C4-s900001 | assigned | 101-150 | 358 | 438.5 | 487.6 | 641.6 | 472.1 | 212.7 | 206.3 | 565.0 | 575.3 | 567.0 | 1003.8 |
| C4-s900001 | assigned | 151-200 | 299 | 439.8 | 498.7 | 622.4 | 514.7 | 206.4 | 219.4 | 572.7 | 573.0 | 581.1 | 990.3 |
| C4-s900001 | assigned | 201-250 | 282 | 408.6 | 522.9 | 648.6 | 505.7 | 208.4 | 194.8 | 581.8 | 572.0 | 580.8 | 993.0 |
| C4-s900001 | assigned | 251-300 | 242 | 446.0 | 490.1 | 622.8 | 503.5 | 205.5 | 207.3 | 580.6 | 566.5 | 583.8 | 992.7 |
| C4-s900002 | assigned | 1-50 | 583 | 441.6 | 494.5 | 625.0 | 505.6 | 212.0 | 217.0 | 568.5 | 567.9 | 571.6 | 992.9 |
| C4-s900002 | assigned | 51-100 | 373 | 432.2 | 507.4 | 624.5 | 522.5 | 200.2 | 212.3 | 572.2 | 564.8 | 565.0 | 982.8 |
| C4-s900002 | assigned | 101-150 | 355 | 415.4 | 518.2 | 641.7 | 510.2 | 221.3 | 202.6 | 564.9 | 564.1 | 562.5 | 984.8 |
| C4-s900002 | assigned | 151-200 | 344 | 458.9 | 467.1 | 631.7 | 461.3 | 208.0 | 223.4 | 569.2 | 543.8 | 575.4 | 989.4 |
| C4-s900002 | assigned | 201-250 | 327 | 413.5 | 518.4 | 645.4 | 504.9 | 214.5 | 218.0 | 570.5 | 542.6 | 568.2 | 998.4 |
| C4-s900002 | assigned | 251-300 | 293 | 433.1 | 506.8 | 623.5 | 523.2 | 197.6 | 220.1 | 563.3 | 537.0 | 586.0 | 994.0 |
| C5-s900001 | assigned | 1-50 | 650 | 423.3 | 508.0 | 641.3 | 498.2 | 215.1 | 224.4 | 579.1 | 570.6 | 577.8 | 988.6 |
| C5-s900001 | assigned | 51-100 | 636 | 453.8 | 474.6 | 630.3 | 472.8 | 211.9 | 208.9 | 567.1 | 569.2 | 567.2 | 994.0 |
| C5-s900001 | assigned | 101-150 | 489 | 420.4 | 516.4 | 634.5 | 518.9 | 206.9 | 209.3 | 569.2 | 566.9 | 572.0 | 986.2 |
| C5-s900001 | assigned | 151-200 | 399 | 431.7 | 502.1 | 633.5 | 502.3 | 214.3 | 200.5 | 574.2 | 557.6 | 566.3 | 981.7 |
| C5-s900001 | assigned | 201-250 | 429 | 428.2 | 510.3 | 628.2 | 520.5 | 219.0 | 216.3 | 556.4 | 558.9 | 564.6 | 980.1 |
| C5-s900001 | assigned | 251-300 | 412 | 454.8 | 477.7 | 623.8 | 486.4 | 221.5 | 211.8 | 546.3 | 564.8 | 555.1 | 976.1 |
| C5-s900002 | assigned | 1-50 | 796 | 433.3 | 504.0 | 627.3 | 514.1 | 210.5 | 217.1 | 578.9 | 571.5 | 572.7 | 987.6 |
| C5-s900002 | assigned | 51-100 | 549 | 430.3 | 503.6 | 633.9 | 503.6 | 215.6 | 203.0 | 572.7 | 566.0 | 570.9 | 986.7 |
| C5-s900002 | assigned | 101-150 | 553 | 441.3 | 490.4 | 631.7 | 490.5 | 210.1 | 225.0 | 565.7 | 564.5 | 568.2 | 994.3 |
| C5-s900002 | assigned | 151-200 | 536 | 431.7 | 504.6 | 629.6 | 511.2 | 201.5 | 218.3 | 565.7 | 569.1 | 569.1 | 994.8 |
| C5-s900002 | assigned | 201-250 | 486 | 434.5 | 500.0 | 631.1 | 503.4 | 207.5 | 206.3 | 569.2 | 556.6 | 570.8 | 999.2 |
| C5-s900002 | assigned | 251-300 | 477 | 444.9 | 480.8 | 639.0 | 467.4 | 207.2 | 214.9 | 566.4 | 569.8 | 579.9 | 998.3 |
| C6-s900001 | assigned | 1-50 | 291 | 405.6 | 532.1 | 640.6 | 529.1 | 213.3 | 219.5 | 577.0 | 577.9 | 579.4 | 980.0 |
| C6-s900001 | assigned | 51-100 | 145 | 447.6 | 469.7 | 650.3 | 436.5 | 214.5 | 233.1 | 583.5 | 569.0 | 581.5 | 978.6 |
| C6-s900001 | assigned | 101-150 | 183 | 429.0 | 500.0 | 642.1 | 486.9 | 219.8 | 230.9 | 580.0 | 574.0 | 587.5 | 978.7 |
| C6-s900001 | assigned | 151-200 | 191 | 470.5 | 468.0 | 606.9 | 499.7 | 201.9 | 214.7 | 575.0 | 577.0 | 576.3 | 978.5 |
| C6-s900001 | assigned | 201-250 | 157 | 470.6 | 456.2 | 624.6 | 458.3 | 227.2 | 227.0 | 568.0 | 572.3 | 571.2 | 980.5 |
| C6-s900001 | assigned | 251-300 | 172 | 419.8 | 511.6 | 643.0 | 500.0 | 203.1 | 203.3 | 565.8 | 569.1 | 571.8 | 985.2 |
| C6-s900002 | assigned | 1-50 | 350 | 438.3 | 490.9 | 637.1 | 482.8 | 217.8 | 222.5 | 581.1 | 575.3 | 575.8 | 993.0 |
| C6-s900002 | assigned | 51-100 | 135 | 427.4 | 517.8 | 618.5 | 544.4 | 212.7 | 221.5 | 576.0 | 574.1 | 563.4 | 975.0 |
| C6-s900002 | assigned | 101-150 | 132 | 447.0 | 503.0 | 601.5 | 551.5 | 205.9 | 205.1 | 584.3 | 574.3 | 557.1 | 974.5 |
| C6-s900002 | assigned | 151-200 | 213 | 421.9 | 516.7 | 631.2 | 524.1 | 203.1 | 224.8 | 604.8 | 564.8 | 571.9 | 975.8 |
| C6-s900002 | assigned | 201-250 | 208 | 448.1 | 488.4 | 621.2 | 503.8 | 209.3 | 211.3 | 595.0 | 563.9 | 577.0 | 984.6 |
| C6-s900002 | assigned | 251-300 | 210 | 421.6 | 513.3 | 636.8 | 511.4 | 210.9 | 220.3 | 602.6 | 560.7 | 565.8 | 973.8 |

### Observed strategy by assigned archetype

OBSERVED class from what each person did over their life (D27 classifier, arbitrary thresholds), for every closed record (deaths and the living at the end). `none` = normal arm (no archetype assigned).

| run | assigned archetype | persons | aggressive | cooperative | productive | subsistence |
|---|---|---|---|---|---|---|
| C1-s900001 | none | 2557 | 0% | 88% | 1% | 11% |
| C1-s900002 | none | 2726 | 0% | 87% | 1% | 12% |
| C2-s900001 | dove | 824 | 2% | 86% | 1% | 11% |
| C2-s900001 | hawk | 832 | 17% | 65% | 1% | 16% |
| C2-s900001 | none | 8 | 0% | 0% | 0% | 100% |
| C2-s900001 | retaliator | 830 | 7% | 75% | 0% | 17% |
| C2-s900002 | dove | 752 | 3% | 82% | 1% | 15% |
| C2-s900002 | hawk | 732 | 25% | 60% | 0% | 15% |
| C2-s900002 | none | 5 | 0% | 0% | 0% | 100% |
| C2-s900002 | retaliator | 719 | 8% | 75% | 1% | 16% |
| C3-s900001 | dove | 228 | 4% | 64% | 5% | 28% |
| C3-s900001 | hawk | 199 | 17% | 67% | 4% | 12% |
| C3-s900001 | none | 1 | 0% | 0% | 0% | 100% |
| C3-s900001 | retaliator | 188 | 9% | 69% | 3% | 19% |
| C3-s900002 | dove | 219 | 5% | 59% | 4% | 31% |
| C3-s900002 | hawk | 197 | 31% | 49% | 2% | 18% |
| C3-s900002 | none | 4 | 0% | 0% | 0% | 100% |
| C3-s900002 | retaliator | 202 | 10% | 63% | 2% | 24% |
| C4-s900001 | dove | 835 | 2% | 90% | 2% | 6% |
| C4-s900001 | hawk | 839 | 43% | 48% | 0% | 9% |
| C4-s900001 | none | 5 | 0% | 0% | 0% | 100% |
| C4-s900001 | retaliator | 832 | 16% | 75% | 1% | 9% |
| C4-s900002 | dove | 930 | 5% | 86% | 1% | 7% |
| C4-s900002 | hawk | 897 | 43% | 47% | 0% | 10% |
| C4-s900002 | none | 10 | 0% | 0% | 0% | 100% |
| C4-s900002 | retaliator | 888 | 15% | 75% | 0% | 10% |
| C5-s900001 | dove | 1152 | 4% | 78% | 2% | 16% |
| C5-s900001 | hawk | 1162 | 33% | 52% | 0% | 14% |
| C5-s900001 | none | 12 | 0% | 0% | 0% | 100% |
| C5-s900001 | retaliator | 1139 | 13% | 71% | 1% | 16% |
| C5-s900002 | dove | 1288 | 4% | 83% | 2% | 12% |
| C5-s900002 | hawk | 1279 | 38% | 49% | 1% | 11% |
| C5-s900002 | none | 8 | 0% | 0% | 0% | 100% |
| C5-s900002 | retaliator | 1272 | 11% | 76% | 1% | 11% |
| C6-s900001 | dove | 526 | 2% | 91% | 0% | 7% |
| C6-s900001 | hawk | 534 | 30% | 57% | 1% | 12% |
| C6-s900001 | none | 5 | 0% | 0% | 0% | 100% |
| C6-s900001 | retaliator | 524 | 10% | 80% | 0% | 9% |
| C6-s900002 | dove | 595 | 2% | 88% | 1% | 9% |
| C6-s900002 | hawk | 560 | 32% | 53% | 1% | 14% |
| C6-s900002 | none | 2 | 0% | 0% | 0% | 100% |
| C6-s900002 | retaliator | 541 | 6% | 83% | 0% | 11% |

### Crafted units per living person per 10 days, by ware class

Units Produced with reason Crafted (butchering and cooking included), per 100 days, divided by the living person-days of the statistics windows. Class from catalogue fields: food (nutrition), tools_weapons (tool multipliers or strike attack), wearables (defence), materials_goods (the rest).

| run | days | food | tools_weapons | wearables | materials_goods |
|---|---|---|---|---|---|
| C1-s900001 | 1-100 | 0.10 | 0.01 | 0.00 | 0.13 |
| C1-s900001 | 101-200 | 0.00 | 0.00 | 0.00 | 0.05 |
| C1-s900001 | 201-300 | 0.00 | 0.00 | 0.00 | 0.02 |
| C1-s900002 | 1-100 | 0.05 | 0.00 | 0.00 | 0.05 |
| C1-s900002 | 101-200 | 0.00 | 0.00 | 0.00 | 0.02 |
| C1-s900002 | 201-300 | 0.00 | 0.00 | 0.00 | 0.02 |
| C2-s900001 | 1-100 | 0.13 | 0.01 | 0.00 | 0.15 |
| C2-s900001 | 101-200 | 0.03 | 0.00 | 0.00 | 0.06 |
| C2-s900001 | 201-300 | 0.02 | 0.00 | 0.00 | 0.04 |
| C2-s900002 | 1-100 | 0.06 | 0.00 | 0.00 | 0.05 |
| C2-s900002 | 101-200 | 0.03 | 0.00 | 0.00 | 0.04 |
| C2-s900002 | 201-300 | 0.00 | 0.00 | 0.00 | 0.02 |
| C3-s900001 | 1-100 | 0.26 | 0.01 | 0.00 | 0.25 |
| C3-s900001 | 101-200 | 0.00 | 0.00 | 0.00 | 0.00 |
| C3-s900001 | 201-300 | 0.00 | 0.00 | 0.00 | 0.00 |
| C3-s900002 | 1-100 | 0.36 | 0.00 | 0.00 | 0.12 |
| C3-s900002 | 101-200 | 0.24 | 0.00 | 0.00 | 0.04 |
| C3-s900002 | 201-300 | 0.35 | 0.00 | 0.00 | 0.02 |
| C4-s900001 | 1-100 | 0.30 | 0.01 | 0.01 | 0.16 |
| C4-s900001 | 101-200 | 0.05 | 0.00 | 0.00 | 0.09 |
| C4-s900001 | 201-300 | 0.07 | 0.00 | 0.00 | 0.07 |
| C4-s900002 | 1-100 | 0.22 | 0.00 | 0.00 | 0.06 |
| C4-s900002 | 101-200 | 0.04 | 0.00 | 0.00 | 0.02 |
| C4-s900002 | 201-300 | 0.02 | 0.00 | 0.00 | 0.02 |
| C5-s900001 | 1-100 | 0.23 | 0.00 | 0.00 | 0.18 |
| C5-s900001 | 101-200 | 0.07 | 0.00 | 0.00 | 0.12 |
| C5-s900001 | 201-300 | 0.05 | 0.00 | 0.00 | 0.09 |
| C5-s900002 | 1-100 | 0.24 | 0.00 | 0.00 | 0.10 |
| C5-s900002 | 101-200 | 0.25 | 0.00 | 0.00 | 0.04 |
| C5-s900002 | 201-300 | 0.27 | 0.00 | 0.00 | 0.04 |
| C6-s900001 | 1-100 | 0.00 | 0.00 | 0.00 | 0.00 |
| C6-s900001 | 101-200 | 0.00 | 0.00 | 0.00 | 0.00 |
| C6-s900001 | 201-300 | 0.00 | 0.00 | 0.00 | 0.00 |
| C6-s900002 | 1-100 | 0.00 | 0.00 | 0.00 | 0.00 |
| C6-s900002 | 101-200 | 0.00 | 0.00 | 0.00 | 0.01 |
| C6-s900002 | 201-300 | 0.00 | 0.00 | 0.00 | 0.00 |

### Territory

HQs (completed), roads and buildings at the statistics row of each day.

| run | day | HQs | HQ sites | roads | buildings | sites |
|---|---|---|---|---|---|---|
| C1-s900001 | 30 | 15 | 0 | 24 | 329 | 45 |
| C1-s900001 | 120 | 15 | 0 | 27 | 356 | 47 |
| C1-s900001 | 300 | 15 | 0 | 27 | 357 | 50 |
| C1-s900002 | 30 | 15 | 0 | 24 | 313 | 26 |
| C1-s900002 | 120 | 15 | 0 | 24 | 338 | 30 |
| C1-s900002 | 300 | 15 | 0 | 24 | 352 | 29 |
| C2-s900001 | 30 | 15 | 0 | 24 | 296 | 45 |
| C2-s900001 | 120 | 15 | 0 | 26 | 333 | 49 |
| C2-s900001 | 300 | 15 | 0 | 26 | 338 | 50 |
| C2-s900002 | 30 | 15 | 0 | 24 | 312 | 32 |
| C2-s900002 | 120 | 15 | 0 | 24 | 334 | 33 |
| C2-s900002 | 300 | 15 | 0 | 24 | 337 | 34 |
| C3-s900001 | 30 | 15 | 0 | 24 | 283 | 36 |
| C3-s900001 | 120 | 15 | 0 | 24 | 287 | 40 |
| C3-s900001 | 300 | 15 | 0 | 24 | 288 | 36 |
| C3-s900002 | 30 | 15 | 0 | 24 | 287 | 31 |
| C3-s900002 | 120 | 15 | 0 | 24 | 287 | 29 |
| C3-s900002 | 300 | 15 | 0 | 24 | 288 | 31 |
| C4-s900001 | 30 | 18 | 0 | 24 | 340 | 55 |
| C4-s900001 | 120 | 18 | 0 | 24 | 372 | 62 |
| C4-s900001 | 300 | 18 | 0 | 24 | 377 | 61 |
| C4-s900002 | 30 | 18 | 0 | 24 | 317 | 31 |
| C4-s900002 | 120 | 18 | 0 | 25 | 337 | 29 |
| C4-s900002 | 300 | 18 | 0 | 26 | 352 | 31 |
| C5-s900001 | 30 | 30 | 0 | 48 | 605 | 68 |
| C5-s900001 | 120 | 31 | 0 | 50 | 664 | 70 |
| C5-s900001 | 300 | 31 | 0 | 50 | 677 | 66 |
| C5-s900002 | 30 | 30 | 0 | 48 | 606 | 61 |
| C5-s900002 | 120 | 31 | 0 | 49 | 648 | 57 |
| C5-s900002 | 300 | 31 | 0 | 49 | 660 | 61 |
| C6-s900001 | 30 | 6 | 0 | 0 | 32 | 34 |
| C6-s900001 | 120 | 6 | 0 | 0 | 32 | 28 |
| C6-s900001 | 300 | 6 | 0 | 0 | 32 | 30 |
| C6-s900002 | 30 | 6 | 0 | 0 | 38 | 42 |
| C6-s900002 | 120 | 6 | 1 | 4 | 48 | 39 |
| C6-s900002 | 300 | 6 | 0 | 7 | 49 | 38 |

### Knowledge learned during life, by source

LIFETIME LEARNING (recipes, designs, interactions acquired by the living over the run): own discovery, observed, taught, told; kin = parent, child or sibling. Taught and told by kin are cultural transmission inside the family; neither is genetic.

| run | acquisitions | own | observed | taught | told | taught by kin (of taught) | told by kin (of told) |
|---|---|---|---|---|---|---|---|
| C1-s900001 | 53335 | 3% | 12% | 7% | 78% | 10% | 19% |
| C1-s900002 | 59139 | 2% | 10% | 7% | 81% | 10% | 18% |
| C2-s900001 | 39675 | 4% | 18% | 9% | 68% | 10% | 20% |
| C2-s900002 | 34219 | 4% | 17% | 9% | 70% | 13% | 23% |
| C3-s900001 | 4239 | 20% | 24% | 12% | 44% | 15% | 35% |
| C3-s900002 | 4374 | 18% | 29% | 15% | 38% | 17% | 44% |
| C4-s900001 | 35646 | 6% | 20% | 10% | 64% | 12% | 25% |
| C4-s900002 | 36352 | 5% | 19% | 9% | 67% | 11% | 23% |
| C5-s900001 | 44911 | 7% | 24% | 10% | 59% | 12% | 22% |
| C5-s900002 | 58073 | 5% | 20% | 9% | 66% | 12% | 21% |
| C6-s900001 | 16926 | 3% | 14% | 6% | 77% | 10% | 21% |
| C6-s900002 | 16681 | 5% | 21% | 7% | 67% | 12% | 22% |

### Resources

Finite forage (scarcity arm only: stock / cap summed over finite places), raw nodes (stock / cap, taken ever), ground lots and stored units (bins), at chosen days. Spoilage is in the Phase 3 table when the observer was on.

| run | day | finite forage stock/cap | raw node stock/cap | raw taken ever | ground lots | ground units | bins | bin units |
|---|---|---|---|---|---|---|---|---|
| C1-s900001 | 30 | n/a | n/a | n/a | 807 | 1512 | 572 | 1298 |
| C1-s900001 | 120 | n/a | n/a | n/a | 1349 | 2672 | 617 | 1895 |
| C1-s900001 | 300 | n/a | n/a | n/a | 1662 | 2999 | 621 | 2145 |
| C1-s900002 | 30 | n/a | n/a | n/a | 731 | 1463 | 522 | 1198 |
| C1-s900002 | 120 | n/a | n/a | n/a | 1170 | 2288 | 563 | 1837 |
| C1-s900002 | 300 | n/a | n/a | n/a | 1166 | 2269 | 578 | 1942 |
| C2-s900001 | 30 | n/a | n/a | n/a | 648 | 1129 | 510 | 919 |
| C2-s900001 | 120 | n/a | n/a | n/a | 1172 | 2364 | 570 | 1634 |
| C2-s900001 | 300 | n/a | n/a | n/a | 1594 | 2922 | 577 | 1951 |
| C2-s900002 | 30 | n/a | n/a | n/a | 586 | 1077 | 526 | 1187 |
| C2-s900002 | 120 | n/a | n/a | n/a | 861 | 1707 | 557 | 1589 |
| C2-s900002 | 300 | n/a | n/a | n/a | 1056 | 2023 | 561 | 1744 |
| C3-s900001 | 30 | n/a | n/a | n/a | 372 | 532 | 476 | 605 |
| C3-s900001 | 120 | n/a | n/a | n/a | 473 | 699 | 488 | 870 |
| C3-s900001 | 300 | n/a | n/a | n/a | 500 | 757 | 486 | 891 |
| C3-s900002 | 30 | n/a | n/a | n/a | 336 | 488 | 476 | 622 |
| C3-s900002 | 120 | n/a | n/a | n/a | 326 | 569 | 474 | 750 |
| C3-s900002 | 300 | n/a | n/a | n/a | 424 | 674 | 478 | 809 |
| C4-s900001 | 30 | n/a | n/a | n/a | 1031 | 1895 | 618 | 1270 |
| C4-s900001 | 120 | n/a | n/a | n/a | 1684 | 3304 | 676 | 2281 |
| C4-s900001 | 300 | n/a | n/a | n/a | 2325 | 4688 | 681 | 2520 |
| C4-s900002 | 30 | n/a | n/a | n/a | 865 | 1571 | 527 | 1029 |
| C4-s900002 | 120 | n/a | n/a | n/a | 1254 | 2227 | 562 | 1774 |
| C4-s900002 | 300 | n/a | n/a | n/a | 1492 | 2898 | 586 | 2058 |
| C5-s900001 | 30 | n/a | n/a | n/a | 1205 | 2096 | 1035 | 1944 |
| C5-s900001 | 120 | n/a | n/a | n/a | 2193 | 4042 | 1131 | 2885 |
| C5-s900001 | 300 | n/a | n/a | n/a | 2973 | 4874 | 1146 | 3394 |
| C5-s900002 | 30 | n/a | n/a | n/a | 1307 | 2195 | 1030 | 2103 |
| C5-s900002 | 120 | n/a | n/a | n/a | 1989 | 3512 | 1094 | 2956 |
| C5-s900002 | 300 | n/a | n/a | n/a | 2606 | 4421 | 1118 | 3358 |
| C6-s900001 | 30 | n/a | n/a | n/a | 607 | 1128 | 98 | 181 |
| C6-s900001 | 120 | n/a | n/a | n/a | 554 | 1087 | 92 | 301 |
| C6-s900001 | 300 | n/a | n/a | n/a | 636 | 1641 | 94 | 363 |
| C6-s900002 | 30 | n/a | n/a | n/a | 576 | 1086 | 118 | 455 |
| C6-s900002 | 120 | n/a | n/a | n/a | 559 | 1068 | 132 | 672 |
| C6-s900002 | 300 | n/a | n/a | n/a | 719 | 1685 | 132 | 692 |

### Kinds of goods made

Distinct wares crafted at least once in each 100 days, and the total units.

| run | days | kinds | units | top wares |
|---|---|---|---|---|
| C1-s900001 | 1-100 | 22 | 1407 | Meat:264 RawMeat:250 Ration:168 Toy:161 CookedFish:150 |
| C1-s900001 | 101-200 | 11 | 259 | Toy:103 ToyCart:52 RawMeat:40 Plank:22 Hide:20 |
| C1-s900001 | 201-300 | 7 | 106 | Toy:51 ToyCart:30 Plank:10 CarvedOrnament:8 Axe:4 |
| C1-s900002 | 1-100 | 24 | 659 | CookedFish:174 Ration:114 Toy:91 RawMeat:81 ToyCart:42 |
| C1-s900002 | 101-200 | 8 | 117 | Toy:51 ToyCart:30 Plank:18 CarvedOrnament:11 StrategyBoard:3 |
| C1-s900002 | 201-300 | 4 | 86 | Toy:43 ToyCart:36 Plank:4 CarvedOrnament:3 |
| C2-s900001 | 1-100 | 24 | 1319 | Meat:288 RawMeat:254 CookedFish:156 Toy:150 Ration:138 |
| C2-s900001 | 101-200 | 12 | 420 | Toy:175 CookedFish:90 Meat:48 Plank:22 RawMeat:22 |
| C2-s900001 | 201-300 | 8 | 292 | Toy:110 CookedFish:78 RawMeat:38 Meat:24 Hide:19 |
| C2-s900002 | 1-100 | 24 | 585 | CookedFish:192 Toy:68 Meat:60 Ration:60 RawMeat:57 |
| C2-s900002 | 101-200 | 7 | 255 | Meat:114 Toy:54 RawMeat:36 ToyCart:26 Hide:18 |
| C2-s900002 | 201-300 | 4 | 93 | Toy:54 ToyCart:33 CarvedOrnament:5 StrategyBoard:1 |
| C3-s900001 | 1-100 | 17 | 523 | CookedFish:120 RawMeat:118 Meat:78 Ration:66 Hide:58 |
| C3-s900001 | 101-200 | 1 | 2 | CarvedOrnament:2 |
| C3-s900002 | 1-100 | 18 | 519 | CookedFish:300 Ration:72 CarvedOrnament:31 Wheat:19 Meat:18 |
| C3-s900002 | 101-200 | 3 | 168 | CookedFish:144 Toy:15 ToyCart:9 |
| C3-s900002 | 201-300 | 3 | 226 | CookedFish:216 Toy:7 ToyCart:3 |
| C4-s900001 | 1-100 | 22 | 2657 | Meat:858 CookedFish:438 Ration:384 RawMeat:375 Hide:185 |
| C4-s900001 | 101-200 | 14 | 575 | Toy:157 ToyCart:138 Meat:114 Ration:60 RawMeat:46 |
| C4-s900001 | 201-300 | 7 | 496 | CookedFish:234 Toy:144 ToyCart:106 Meat:6 CarvedOrnament:3 |
| C4-s900002 | 1-100 | 21 | 1740 | CookedFish:1002 Ration:258 RawMeat:114 Toy:109 Meat:78 |
| C4-s900002 | 101-200 | 3 | 236 | CookedFish:150 Toy:81 CarvedOrnament:5 |
| C4-s900002 | 201-300 | 3 | 153 | Toy:81 CookedFish:66 CarvedOrnament:6 |
| C5-s900001 | 1-100 | 23 | 3004 | Meat:714 CookedFish:630 RawMeat:468 Ration:306 Toy:250 |
| C5-s900001 | 101-200 | 11 | 1315 | Meat:420 Toy:285 RawMeat:248 ToyCart:150 Hide:121 |
| C5-s900001 | 201-300 | 9 | 761 | Meat:222 Toy:198 RawMeat:142 ToyCart:104 Hide:62 |
| C5-s900002 | 1-100 | 24 | 2704 | CookedFish:1320 Ration:318 Meat:288 RawMeat:232 Toy:117 |
| C5-s900002 | 101-200 | 10 | 1994 | CookedFish:1734 ToyCart:124 Toy:105 Charcoal:9 Meat:6 |
| C5-s900002 | 201-300 | 10 | 1938 | CookedFish:1614 ToyCart:103 Toy:92 Meat:54 RawMeat:32 |
| C6-s900002 | 1-100 | 2 | 6 | CarvedOrnament:4 ToyCart:2 |
| C6-s900002 | 101-200 | 2 | 10 | ToyCart:8 CarvedOrnament:2 |
| C6-s900002 | 201-300 | 2 | 6 | CarvedOrnament:5 ToyCart:1 |

### Cost: memory and time

Wall time is indicative (shared machine). s/day = mean wall seconds per sim day over the first, middle and last third of the run (memory.csv). Live heap after a full GC on the days sampled (--live-every); heap per person ever = live heap / persons ever at the last sample. Hash and checkpoint seconds are totals.

| run | build (code hash) | days | wall h | s/day early | s/day middle | s/day late | live heap MB d100 | d300 | d1000 | d3000 | last live heap MB / persons ever | MB per person ever | peak WS MB | hash s | checkpoint s |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| C1-s900001 | a7c96926 | 300 | 0.81 | 9.9 | 9.1 | 10.2 | 580.9 | 1254.9 | - | - | 1255 / 2557 (day 300) | 0.491 | 1390 | 113 | 144 |
| C1-s900002 | a7c96926 | 300 | 0.79 | 11.8 | 8.3 | 8.2 | 661.6 | 1337.5 | - | - | 1338 / 2726 (day 300) | 0.491 | 1467 | 121 | 140 |
| C2-s900001 | a7c96926 | 300 | 0.69 | 7.0 | 8.6 | 9.0 | 526.8 | 1226.1 | - | - | 1226 / 2494 (day 300) | 0.492 | 1349 | 106 | 134 |
| C2-s900002 | a7c96926 | 300 | 0.53 | 7.7 | 5.5 | 5.7 | 528.1 | 1087.0 | - | - | 1087 / 2208 (day 300) | 0.492 | 1216 | 98 | 125 |
| C3-s900001 | a7c96926 | 300 | 0.14 | 2.3 | 1.3 | 1.4 | 192.3 | 315.9 | - | - | 316 / 616 (day 300) | 0.513 | 431 | 32 | 39 |
| C3-s900002 | a7c96926 | 300 | 0.12 | 2.1 | 1.0 | 1.2 | 207.9 | 317.0 | - | - | 317 / 622 (day 300) | 0.510 | 438 | 33 | 40 |
| C4-s900001 | a7c96926 | 300 | 0.71 | 9.8 | 8.1 | 7.4 | 665.8 | 1234.0 | - | - | 1234 / 2511 (day 300) | 0.491 | 1367 | 123 | 158 |
| C4-s900002 | a7c96926 | 300 | 0.69 | 11.0 | 6.6 | 7.0 | 701.7 | 1334.0 | - | - | 1334 / 2725 (day 300) | 0.490 | 1461 | 129 | 160 |
| C5-s900001 | a7c96926 | 300 | 1.08 | 13.0 | 13.1 | 12.4 | 863.3 | 1691.1 | - | - | 1691 / 3465 (day 300) | 0.488 | 1827 | 161 | 212 |
| C5-s900002 | a7c96926 | 300 | 1.11 | 14.5 | 12.4 | 12.6 | 894.1 | 1882.4 | - | - | 1882 / 3847 (day 300) | 0.489 | 2025 | 174 | 200 |
| C6-s900001 | a7c96926 | 300 | 0.42 | 7.1 | 4.0 | 4.0 | 447.3 | 787.1 | - | - | 787 / 1589 (day 300) | 0.495 | 908 | 82 | 106 |
| C6-s900002 | a7c96926 | 300 | 0.40 | 7.2 | 3.0 | 4.1 | 472.7 | 841.6 | - | - | 842 / 1698 (day 300) | 0.496 | 971 | 83 | 95 |

