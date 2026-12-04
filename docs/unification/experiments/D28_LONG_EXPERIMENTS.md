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
| **B3** | 3efa102 (d28-longrun = unity/poc 2963c6b + WP5 runner additions) | `fdc4c74e66c305ad39472595bbcf55b5` | Everything in B2, plus perf batch 3: `--release-dead` and `--overlay`. These are the research defaults for fresh runs. **Dead released after 1 day, overlay off.** It does not have the tend-cost fix e46a56b. | `out/d28/frozen-3efa102` |
| **B4** | 566f91c (d28-longrun = unity/poc f396e3c + WP5 runner additions) | `a8f6333048a3a418d89ba2f81350c5c2` | Everything in B3, plus the planner's final batch (all Phase 3 switches default off; `HeuristicPolicy.P3Kept` = `0x3bfccf`; `farms:N`) and the Phase 3 observer's building-use counters (`obs.p3.bld_use.*`). **Dead released after 1 day, overlay off.** It does not have the tend-cost fix e46a56b. | `out/d28/frozen-566f91c` |
| **B5** | fe37b5e (d28-longrun = unity/poc fe37b5e) | `1c3c9f61b054e4f7de194bf1ec7aa7e2` | unity/poc at the owner's **set C food physics** (D29), with the tend-cost fix and the research-export command. **Dead released after 1 day, overlay off.** Section 6. | `out/d28/frozen-fe37b5e` |

The `git_commit` field in `run.json` is the HEAD of the working tree at process start, not the build. The `code_hash` field identifies the build. Every published directory holds a `FROZEN.txt` with the sha256 of `God.Sim.dll` and `god-train.dll`.

**Comparing across builds.** Runs on B2, B3 and B4 are valid simulations. They carry the planner batch 2 tend-cost quirk described below. On a day when someone stands one node from a field they chose to tend, their full-state hash can differ from B1's and from builds with the fix (unity/poc b93a5c8 and later). The comparable evidence across builds is:
- the lineage, stats, stats_long, population and event files;
- the state hashes on the other days.

B3 and B4 also release the dead, so their full-state hashes differ from B1's and B2's on every day. For them, the output files (and `live_hashes.csv`) are the evidence.

### B1 and B2 give the same results

**Check.** C1 seed 900001 was run on both builds with the same options, and hashes were written every day.

**Day hashes over days 1-20.**
- Equal on every day except day 3 (B1 `08e31a1e4be09a2a`, B2 `8773849aa5394f65`).
- Equal again from day 4 on.
- Days 10 and 20 also equal the batch 300 run on B1.

**Other outputs over 4 days.** `lineage.jsonl`, `stats.csv`, `stats_long.csv`, `events_daily.csv` and `population_daily.csv` are byte-equal between the builds.

**The cause of the day-3 difference** was found by the lead (D28_PERF_OPTIMISATION.md, "Day-3 hash investigation"). It is a real, transient state difference, not the hash function.
- Planner batch 2 (commit a9c0824, in B2) added distance x 7 to the crop route's tend-step cost without checking its `TendWorth` switch.
- So on day 3 one person standing one node from a field they chose to tend recorded a `Step.Cost` of 67 instead of 60.
- Nothing reads that field before the next decision overwrites it. Every output file therefore stayed byte-identical, and the hashes match again from day 4.
- It is fixed in e46a56b (unity/poc b93a5c8): the cost now changes only with the switch on. With the fix, C1 and the wilderness world on seed 900001 match B1 at 60 of 60 day ends.
- B2, B3 and B4 predate the fix.

**Pooling.** Every output file is identical. The simulated results of B1 and B2 (and of B3 and B4: sections 3 and 4) are therefore treated as the same. Only wall time and memory differ. The tables still label every run with its build and never pool the cost columns.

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

## 2. Batch 1000 (build B2: dead retained, overlay on)

### Command

```
out/d28/frozen-bfe88de/god-train.exe research-batch --out out/d28/wp5-b1000 --matrix out/d28/wp5-b1000-matrix.json --workers 5
```

The runs are C1, C2, C3 and C6 on seed 900001, plus C1 on seed 900002, for 1,000 days. Common options:

```
--checkpoint-every 50 --keep 3 --stats-every 10 --hash-every 25 --stop-extinct 1 --live-every 100 --quiet 1 --phase3-obs 1
```

Worker count:
- Five workers, one per run.
- The measured B2 working set at day 20 was about 120 MB, and the extrapolation to day 1,000 was under 1 GB per run.
- The machine had 16 cores and about 17 GB free. Three god-train processes from other agents were running alongside.

Preset choice:
- All four requested presets were kept.
- None went extinct in 300 days, and each tests something different:
  - C1: baseline;
  - C2: archetypes;
  - C3: scarcity, the smallest and most fragile population;
  - C6: wilderness.

The Phase 3 observer was attached (`--phase3-obs 1`), so food by source is available.

### Per-run table (build B2, code hash `435ef2b6`, dead retained, overlay on)

All five runs completed 1,000 days. None went extinct.

| run | preset | seed | living at day 1000 | min-max living | births | deaths | starvation | wound | old age | deepest generation | founder lines left | wall h | peak WS MB | day-1000 state hash |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| C1-s900001 | C1 | 900001 | 365 | 225-774 | 6758 | 6618 | 82 | 2 | 6479 | 39 | 177/225 | 2.28 | 641 | `e82b9d153ad7a6a6` |
| C1-s900002 | C1 | 900002 | 374 | 225-917 | 6681 | 6532 | 20 | 1 | 6457 | 44 | 190/225 | 2.11 | 628 | `ba52021b44853374` |
| C2-s900001 | C2 | 900001 | 458 | 203-572 | 6627 | 6394 | 58 | 434 | 5836 | 40 | 128/225 | 2.12 | 631 | `55755f962dd9ab7d` |
| C3-s900001 | C3 | 900001 | 94 | 52-230 | 1277 | 1408 | 367 | 146 | 866 | 40 | 25/225 | 0.39 | 251 | `6e8c0e49f81a3331` |
| C6-s900001 | C6 | 900001 | 216 | 147-559 | 3336 | 3570 | 128 | 643 | 2748 | 39 | 114/450 | 1.04 | 467 | `8b23f1a3e433af1e` |

The full generated tables are in Appendix B.

### Reading (1,000 days, build B2)

1. **The plateaus hold for 1,000 days, with a slow decline in C1.**

   Living at days 300 and 1,000:

   | run | day 300 | day 1000 |
   |---|---|---|
   | C1 seed 900001 | 442 | 365 |
   | C1 seed 900002 | 500 | 374 |
   | C2 | 488 | 458 |
   | C6 | 219 | 216 |
   | C3 | 79 | 94 |

   - After day 200, C1 births and deaths per 100 days stay within about 10% of each other.
   - Over days 300-1,000 the C1 seeds lose 17% and 25% of their population. The cause is falling births (C1 seed 900001: 663 in days 301-400, 526 in days 901-1,000).
   - Two seeds cannot say whether this is a trend or a long fluctuation.
   - C3 never recovers above about 100. It holds at 52-148 for 900 days, with starvation still 13-32 deaths per 100 days.

2. **Thirty-nine to forty-four generations, nearly all deaths from old age.**
   - Old-age deaths:
     - C1: 98-99%;
     - C2: 91%;
     - C6: 77%;
     - C3: 62% (26% starvation).
   - Wound deaths again follow the assigned archetype mix:
     - C1: 1-2;
     - C2: 434;
     - C6: 643. C6's rate rises in the last 100 days, to 90.

3. **Archetype shares return to about thirds.**
   - The dove share falls from 40-42% at day 10 to:
     - C2: 33% at day 1,000;
     - C6: 34% at day 1,000;
     - C3: 30% at day 1,000, though it jumps between 22% and 46% along the way.
   - This supports the 300-day reading: the founders were drawn dove-heavy, and their replacement by fresh equal-thirds draws removes the excess.
   - There is no sign of a lasting shift by label, and labels are not inherited in any case.

4. **Observed behaviour still follows the assigned label.**
   - Over all persons ever, classed aggressive:
     - hawks: 10% in C2, 15% in C3, 33% in C6;
     - doves: 1-2%;
     - retaliators: 4-11%.
   - The wilderness arm separates the labels most.

5. **Production decays to almost nothing. This is the clearest long-run result.**
   - Crafted units per living person per 10 days:
     - C1: from 0.24 (days 1-100) to 0.01 (days 901-1,000);
     - C3: zero from day 101 on.
   - Kinds of goods made per 100 days: C1 from 22-24 to 3, and C1 seed 900002 makes 4 units in its last 100 days.
   - What remains is toys and toy carts, plus intermittent meat and hides in C2.
   - The Phase 3 observer shows why food is unaffected:
     - Made food is 0-5% of nutrition at day 30 and 0% by day 300 in every run. The founders' cooked fish, rations and meat are a one-off.
     - Crops planted stop after the first months: 16-24 in the developed worlds, all before day 120.
     - Tool uses stop growing after about day 120. No tool wears out.
   - Territory is frozen from about day 30: 15 HQs and 24-27 roads in the developed worlds, 6 HQs and no roads in the wilderness. Buildings grow by under 10%.
   - The world is a foraging population living in its founders' settlements.
   - With infinite forage, foraging alone sustains the plateau. The heuristic as configured does not rebuild production chains across generations.
   - The finite-forage arm (C3) stays at about 1,500-1,800 of 2,180 forage stock. Raw nodes are full (2,782/2,782 by day 120), and fewer than 21 raw units are ever taken in any run.

6. **Lineages: by day 1,000 one founder is an ancestor of (nearly) everyone.**
   - Founder lines with a living member at day 1,000:
     - C1: 79-84%;
     - C2: 57%;
     - C6: 25%;
     - C3: 11%.
   - The top-1 line covers 99-100% of the living in four of five runs (71% in C1 seed 900002).
   - This is the genealogical common-ancestor effect of descent through either parent, not one family displacing the rest.

7. **Lifetime learning is still mostly "told".**
   - "Told" is 75-85% of acquisitions in the developed and wilderness worlds and 55% in C3. Own discovery is 1-3%, or 17% in C3.
   - Kin share: 11-21% of teaching and 18-35% of telling.
   - This is cultural transmission during life. Nothing passes genetically.

8. **Newborn health falls in all five runs.**
   - Inherited health mean, days 1-50 against days 951-1,000:
     - C1: 564 to 507 and 573 to 541;
     - C2: 561 to 505;
     - C3: 563 to 529;
     - C6: 578 to 522.
   - That is 32-57 points, 6-10%, continuing the 300-day decline.
   - Curiosity falls slightly in all five, by 0.6-6%.
   - Fertility and lifespan go both ways between runs.
   - A steady fall of an inherited trait in every run is a robust observation. Whether it is mutation pressure, weak selection or a property of the genome code is not tested here.

**What cannot be concluded:**
- Whether the slow C1 decline continues. The 3,000-day run (section 3) is C2, not C1.
- Between-arm differences beyond seed variation. Only C1 has two seeds at 1,000 days.
- Whether production decay is a property of the heuristic, the endowments or the infinite-forage setting. The productive-planner arm (section 4) is a first look.
- Anything evolutionary about personality.

### Cost (build B2)

| run | wall h | s/day early / middle / late | live heap MB d100 / d300 / d1000 | persons ever | MB per person ever | peak WS MB | hash s | checkpoint s |
|---|---|---|---|---|---|---|---|---|
| C1-s900001 | 2.28 | 9.4 / 8.4 / 6.8 | 103 / 189 / 466 | 6983 | 0.067 | 641 | 19 | 187 |
| C1-s900002 | 2.11 | 9.4 / 8.0 / 5.4 | 112 / 196 / 453 | 6906 | 0.066 | 628 | 19 | 190 |
| C2-s900001 | 2.12 | 7.9 / 7.6 / 7.4 | 97 / 191 / 467 | 6852 | 0.068 | 631 | 19 | 195 |
| C3-s900001 | 0.39 | 1.4 / 1.3 / 1.4 | 44 / 65 / 138 | 1502 | 0.092 | 251 | 6 | 53 |
| C6-s900001 | 1.04 | 4.7 / 3.1 / 3.5 | 90 / 149 / 337 | 3786 | 0.089 | 467 | 16 | 126 |

- Total wall time was 2.28 h for the batch. The five runs' peak working sets sum to 2.6 GB.
- On B2, memory costs about 0.06-0.09 MB per person ever lived, against about 0.5 MB on B1. Live heap is linear in persons ever (r² = 1.00 in every run): about 30 MB + 0.062 MB per person in C1 and C2, and 14 MB + 0.082-0.085 MB per person in C3 and C6.
- Time per day follows the living, not history.
  - In C3, with load roughly constant over its 23 minutes, s/day fits the living (r² 0.50) and not persons ever (r² 0.15).
  - In the large runs s/day falls late. That is mostly machine load: five to eight sim processes shared the machine early, and fewer late. The negative slope against persons ever is not a real effect.

## 3. The 3,000-day run (build B2: dead retained, overlay on)

### Command and choice

```
out/d28/frozen-bfe88de/god-train.exe research-batch --out out/d28/wp5-b3000 --matrix out/d28/wp5-b3000-matrix.json --workers 1
```

The run is C2 (developed3 + archetypes), seed 900002, for 3,000 days. Options as in batch 1000, except `--checkpoint-every 100`. Release of the dead was not used: it was not merged when the run started, so the dead are retained.

Why this configuration:
- **Practical within about 6 h.**
  - C2 reached a plateau of about 365-490 living by day 120 in batch 300.
  - The B2 rate measured at day 20 suggested about 2.5-4 s/day, or about 3 h.
  - The memory estimate (about 0.08 MB per person ever) predicted about 1-1.5 GB at day 3,000.
- **Informative.**
  - It has the assigned archetypes, so label shares, violence and observed behaviour can be followed over many generations.
  - It uses a seed not in batch 1000, so the matrix has no duplicate run.

### Per-run table (build B2, code hash `435ef2b6`, dead retained, overlay on)

| run | preset | seed | days completed | living at day 1000 / 2000 / 3000 | min-max living | births | deaths | starvation | wound | old age | deepest generation | founder lines left | persons ever | wall h | peak WS MB | day-3000 state hash |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| C2-s900002 | C2 | 900002 | **3000** | 345 / 236 / 216 | 156-662 | 13928 | 13937 | 149 | 541 | 13136 | 118 | 132/225 | 14153 | 3.80 | 1166 | see `hashes.csv` |

The run did not go extinct. The full generated tables are in Appendix C.

### Reading (3,000 days, one run, build B2)

One run is a single trajectory. Everything below is a description of that trajectory, not a property of the arm.

1. **The population survives 118 generations but slowly shrinks.**
   - Living by day: 437 (day 300), 345 (day 1,000), 236 (day 2,000), 216 (day 3,000).
   - Births per 100 days fall from 571 (days 301-400) to 241-406 after day 2,400, and deaths from 652 to 237-453.
   - The minimum is 156 and nothing approaches extinction.
   - The slow decline matches what both C1 seeds show over days 300-1,000 (section 2). The cause is not identified.

2. **Life history stabilises.**
   - Completed 50-day cohorts reach adulthood at 95-100%.
   - Their mean lifespan rises from 64 days (cohort 0-49) to about 70 days (cohorts from day 900 on).
   - Mean children per person falls slightly, from 1.86 to about 1.7-1.9.
   - Old age is 94% of all deaths.

3. **Violence almost disappears after day 900, while the label mix does not change.**
   - Wound deaths per 100 days are 24-117 up to day 900, then 0-3 for the remaining 2,100 days.
   - Over the same period hawks remain about a third of the living: 34-37% from day 1,000 to day 3,000.
   - This is the clearest case in these experiments of observed behaviour changing while the assigned label does not.
   - The cause was not investigated. Possibilities include fewer contested goods or stores once production stopped, or a change in who meets whom in a smaller population.
   - It is not seen in C2 seed 900001, whose wound deaths stay at 14-38 per 100 days to day 1,000. So it is a property of this trajectory, not a demonstrated property of the arm.
   - Over the whole run, 8% of assigned hawks are classed aggressive, against 1% of doves and 3% of retaliators.

4. **Archetype shares stay at about thirds.** From day 300 on, dove is 30-33%, hawk 32-37% and retaliator 30-37%. Every newborn's label is a fresh draw, so this is the expected result.

5. **Production stops completely; the population lives by foraging in its founders' buildings.**
   - Crafted units per 100 days fall from 585 (days 1-100) to 56 (days 301-400), then to 1-7 per 100 days for the last 2,500 days. Almost all of that is toys.
   - Food:
     - Made food: no new made-food nutrition after day 300.
     - Crops: no crop is planted after day 120.
     - Tool uses stop at 76 by day 120, and no tool wears out.
     - Raw nodes stay full and are never taken from.
   - Territory: buildings are 337-338 and roads 24-25 from day 300 to day 3,000.
   - Ground lots and stored units stay level after day 1,000.
   - The decline seen at 300 and 1,000 days runs to completion here.

6. **Inherited health falls, then levels off.**
   - Newborn health mean: 572 (days 1-50), 509 (days 951-1,000), 498 (days 1,451-1,500), 533 (days 1,951-2,000), 491 (days 2,951-3,000).
   - Inherited lifespan holds at 552-579 in the same blocks.
   - Curiosity holds at 954-1,010 in the same blocks.
   - The fall seen at 300 and 1,000 days stops at about 490-530.

7. **Lifetime learning is still mostly "told".**
   - Of 234,794 acquisitions, "told" is 79% and own discovery 2%.
   - The kin share is 13% of teaching and 20% of telling.
   - This is cultural transmission during life only.

8. **Lineages.** By day 3,000, 132 of 225 founder lines still have a living descendant, and one founder line includes every living person (the common-ancestor effect of descent through either parent).

**What cannot be concluded:**
- Whether the slow decline would end in extinction or level off.
- Whether violence disappearing is general.
- Whether a world with production chains would behave differently. This world never rebuilds them.
- One run is no basis for a comparison between arms.

### Like-for-like at 1,000 days: build B2 (dead retained, overlay on) against build B3 (dead released after 1 day, overlay off)

This is the owner's A1 evidence at 1,000 days.

**Runs.** The same preset and seed (C2, seed 900002) and the same options, except that B3 runs with the research defaults (`--release-dead 1 --overlay 0`) and adds `--live-hash-every 25`.

- **B2 run:** the 3,000-day run in section 3.
- **B3 run:**
  ```
  out/d28/frozen-3efa102/god-train.exe research-batch --out out/d28/wp5-b3like --matrix out/d28/wp5-b3like-matrix.json --workers 1
  ```

**Simulated results: identical through day 1,000.**

| file | B3 (1,000 days) against the first 1,000 days of B2 |
|---|---|
| `population_daily.csv` | 1,001 of 1,001 lines byte-equal |
| `stats.csv` | 101 of 101 lines byte-equal |
| `stats_long.csv` | 31,874 of 31,874 lines byte-equal |
| `events_daily.csv` | 47,268 of 47,268 lines byte-equal |
| `lineage.jsonl` | all 17,743 records up to tick 1,200,000 (end of day 1,000) byte-equal; after that B3 writes its end-of-run records for the living and B2 continues with day 1,001 |

The full state hashes differ, as expected: the released dead are no longer in the state. B3's live hashes are in `live_hashes.csv`.

**What differs: memory and time only.**

| measure | B2 | B3 |
|---|---|---|
| minds held at day 1,000 | 6,142 (everyone ever) | 350 (the living, 345, plus the recently dead) |
| live heap MB at day 100 / 300 / 500 / 1,000 | 87 / 166 / 239 / 427 | 53 / 54 / 53 / 55 |
| working set MB at day 1,000 | 561 | 170 |
| peak working set MB to day 1,000 | 564 | 188 |
| checkpoint file size | 99-112 MB (days 1,300-1,500; day 1,000 not kept) | 8.8-9.4 MB (days 800-1,000) |
| checkpoint seconds, total to day 1,000 | 82 | 11 |
| wall h to day 1,000 | 1.81 | 1.38 |
| state hash ms at day 1,000 | not timed | 98 (live hash 49) |

On B3, memory is flat in history: about 53-55 MB of live heap at every sample from day 100 to day 1,000, while persons ever rose from 1,044 to 6,156. The wall-time difference is partly machine load, because the two runs were not alone on the machine.

## 4. Productive-planner arm (build B4, `--p3 0x3bfccf`, dead released after 1 day, overlay off)

**These are hand-written heuristic switches, not learning.** `--p3 0x3bfccf` (HeuristicPolicy.P3Kept) turns on a set of planner rules written by the planner agent:
- crop routes and seed fetching;
- nested makes and better tools;
- the planner batch 2 rules.

Nothing in the brain adapts.

### Command

```
out/d28/frozen-566f91c/god-train.exe research-batch --out out/d28/wp5-p3arm --matrix out/d28/wp5-p3arm-matrix.json --workers 4
```

The runs are C1 (developed3, normal personalities), default and with `--p3 0x3bfccf`, on seeds 900001-900002, for 300 days. Common options:

```
--checkpoint-every 50 --keep 3 --stats-every 10 --hash-every 25 --stop-extinct 1 --live-every 50 --quiet 1 --phase3-obs 1
```

The research defaults `--release-dead 1 --overlay 0` apply.

### B4 default runs reproduce B2

The two default runs are the same preset and seeds as the B2 1,000-day C1 runs. Over their 300 days:
- `population_daily.csv`, `stats.csv` and `events_daily.csv` are byte-equal to the first 300 days of B2.
- `lineage.jsonl` is byte-equal up to the end-of-run records.
- `stats_long.csv` is equal on every key both builds write: 13,005 and 13,430 rows. B4's Phase 3 observer adds new `obs.p3.bld_use.*` keys, which B2 does not have.

So the default arm is unchanged across B2, B3 and B4, and only memory and time differ.

### Per-run table (build B4, code hash `a8f63330`, dead released after 1 day, overlay off)

| run | switch mask | seed | day 60 | day 120 | day 200 | day 300 | births | deepest generation | founder lines left | crafted units days 1-100 / 101-200 / 201-300 | made-food share of nutrition at day 30 / day 300 | crops planted / harvested by day 300 | tool uses by day 300 | iron bars made | wall h | peak WS MB |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| C1-default-s900001 | default | 900001 | 748 | 569 | 510 | 442 | 2332 | 14 | 177/225 | 1407 / 259 / 106 | 3% / 0% | 19 / 11 | 369 | 0 | 0.57 | 196 |
| C1-p3kept-s900001 | `0x3bfccf` | 900001 | 768 | 690 | 565 | 454 | 2508 | 14 | 178/225 | 992 / 343 / 282 | 2% / 0% | 67 / 60 | 560 | 5 | 0.64 | 205 |
| C1-default-s900002 | default | 900002 | 894 | 618 | 480 | 500 | 2501 | 15 | 193/225 | 659 / 117 / 86 | 2% / 0% | 16 / 14 | 62 | 2 | 0.56 | 209 |
| C1-p3kept-s900002 | `0x3bfccf` | 900002 | 904 | 580 | 514 | 488 | 2511 | 13 | 188/225 | 544 / 162 / 134 | 2% / 0% | 9 / 7 | 47 | 1 | 0.58 | 205 |

No run went extinct.

### Reading (two seeds, exploratory)

1. **The early lead does not persist.**
   - At day 60 the switches have more people alive on both seeds (+20 and +10), as the planner's 30/60-day result says.
   - Seed 900001 keeps a lead at day 120 (+121) and day 200 (+55), but it is down to +12 by day 300.
   - Seed 900002 is behind at day 120 (-38) and day 300 (-12).
   - Over about 14 generations, there is no difference that two seeds can separate from noise.

2. **Production is somewhat higher late, but still low.**
   - In days 201-300 the switched runs craft 282 and 134 units, against 106 and 86. That is meat, cooked fish and toys.
   - Seed 900001 grows and harvests wheat (67 crops planted against 19).
   - Kinds of goods per 100 days fall in both arms: from 23-24 to 6-7.
   - The decline of production over generations seen in sections 1 and 2 is slowed, not reversed.

3. **Made food stays negligible.** The made-food share of all nutrition is 2-3% at day 30 and 0% by day 300 in both arms. Foraging supplies everything after the founders' stock.

4. **Tools and iron are marginal.**
   - Tool uses are higher with the switches on seed 900001 (560 against 369) and lower on seed 900002 (47 against 62).
   - No tool wears out.
   - Iron: 0-5 iron bars in a run, in either arm.

**What cannot be concluded:** whether the switches help over longer runs, in other worlds, or under finite forage (where the planner found fewer alive on every seed). Two seeds at 300 days is too little to separate a small effect from seed noise.

## 5. Cost against history, the longest simulation, and a 30,000-day estimate

### Does cost grow with history?

**Memory: yes when the dead are retained (B1, B2); no when they are released (B3, B4).**

| build | measure | value |
|---|---|---|
| B1 (dead retained, full mind maps) | live heap per person ever | 0.49-0.51 MB (300 days) |
| B2 (dead retained, sparse mind maps) | live heap | about 24-31 MB + 0.061-0.065 MB per person ever in C1 and C2; 13-14 MB + 0.082-0.085 MB in C3 and C6 (r² = 1.00 in every run) |
| B2, the 3,000-day run | live heap at day 100 / 300 / 1,000 / 2,000 / 3,000 | 87 / 166 / 427 / 712 / 943 MB (persons ever 1,044 / 2,208 / 6,156 / 10,625 / 14,153) |
| B2, the 3,000-day run | working set at day 3,000 | 1,157 MB (peak 1,166 MB) |
| B2, the 3,000-day run | checkpoint file | 112 MB at day 1,500; 181 MB at day 3,000 (about 12.8 KB per person ever) |
| B3 (dead released after 1 day) | live heap at day 100 / 300 / 500 / 1,000 | 53 / 54 / 53 / 55 MB (persons ever 1,044 to 6,156) |
| B3 | working set; checkpoint | 153-178 MB; 8.8-9.4 MB |
| B4 (dead released after 1 day) | live heap at day 300 | 55-58 MB (C1, 2,557-2,736 persons ever) |

**Time per day: follows the living, not history, on both builds.** The 3,000-day run on B2:

| days | mean living | persons ever at the end | s/day |
|---|---|---|---|
| 1-250 | 426 (range 221-662) | 1,872 | 6.5 |
| 751-1,000 | 374 (343-397) | 6,156 | 6.2 |
| 1,751-2,000 | 252 (222-287) | 10,625 | 3.0 |
| 2,501-3,000 | 228 (156-295) | 14,153 | 2.7 |

- With 7.6 times more history and about half the living, the run was faster late, not slower.
- Across the run, s/day fits the living (r² 0.73) better than persons ever (r² 0.62, with a negative slope that only reflects the falling population).
- The slope is 10-21 s/day per 1,000 living (about 20 in five of six runs), measured on a loaded machine.
- Hash and checkpoint time do grow with retained history:
  - B2 totals over 3,000 days: 112 s of hashing and 506 s of checkpointing; late checkpoints took about 25 s each.
  - B3 to day 1,000: 11 s of checkpointing, against 82 s on B2.

### Longest completed simulation

**3,000 days**: C2 seed 900002 on build B2.
- 118 generations;
- 14,153 persons ever lived;
- 216 living at the end;
- 3.80 h wall time;
- peak working set 1.17 GB.

The longest before this work was 300 days.

### Measured-rate estimate for 30,000 days

This is an estimate from rates measured on a loaded, shared machine. The lead's idle-machine benchmark (A6) supersedes it. It assumes a C2-like world, a population of 200-400, and about 4.7 persons ever per day (the 3,000-day run's rate).

| build | wall time | live heap at day 30,000 | working set | checkpoint size | note |
|---|---|---|---|---|---|
| B2 (dead retained) | 23-50 h of simulation, plus about 2-3 h of checkpoint time at checkpoint-every 100 | about 9 GB (24 MB + 0.065 MB x about 141,000 persons ever) | about 11-12 GB | about 1.8 GB each | practical only on a machine with 16 GB or more free; checkpoints and hashes become the bottleneck |
| B3 or later (dead released after 1 day) | 23-50 h (2.7 s/day at about 230 living; 5-6 s/day at about 400) | about 55-60 MB, flat | about 200 MB | about 9 MB | memory is no constraint; wall time is set by the living population alone |

With release on, a 30,000-day run is a question of time only. It should be run on a build with the tend-cost fix (unity/poc b93a5c8 or later), checkpointed, so it can be paused for other work.

## 6. B5: set C food physics (build B5)

**What changed.** Build B5 is unity/poc fe37b5e: the owner's set C food physics (D29.1: bread nutrition 800 instead of 400, tended wheat 6 a plot instead of 3, recipe labour halved), plus everything since B4 (the tend-cost fix e46a56b among it). It was published once (`dotnet publish -c Release`) to `out/d28/frozen-fe37b5e`. Every run below ran from that folder.
- Code hash `1c3c9f61b054e4f7de194bf1ec7aa7e2`.
- God.Sim.dll sha256 `ac9ce79b…69c65dc`, god-train.dll sha256 `49a6d33e…c2c22da9` (full values in `FROZEN.txt`).

**Runs.** These are research mode with its defaults (dead released after 1 day, overlay off), `--phase3-obs 1`, `--stop-extinct 1`, stats every 10 days, hashes every 25 days. The options match the "before" run of the same seed:
- **C2 seed 900002**, against the B3 run `wp5-b3like/runs/C2-s900002` (section 3; B3 = fdc4c74e). Output: `out/d28/b5-setc/C2-s900002`.
- **C1 seed 900001**, against the B4 default run `wp5-p3arm/runs/C1-default-s900001` (section 4; B4 = a8f63330). Output: `out/d28/b5-setc/C1-s900001`.

The only differences from the "before" runs are the checkpoint interval (C2: 50 days instead of 100), which does not change the simulation, and the build. The builds also differ in the tend-cost fix, which never changed an output file (Builds). So the before/after difference is set C plus anything else that landed on unity/poc between B3/B4 and fe37b5e.

Both 300-day runs finished; neither population died out. They were then resumed from their day-300 checkpoints towards 1,000 days, and stopped for time (both ran at once, at most two processes):
- **C2** reached day 806; last checkpoint day 800: 470 living, deepest generation 32, 137 of 225 founder lines.
- **C1** reached day 702; last checkpoint day 700: 378 living, deepest generation 29, 184 of 225 founder lines.
- In both, no crop was planted after day 300 and still no flour or bread was made by days 800 and 700.
- The checkpoints are left in `checkpoints/`. To continue: `out/d28/frozen-fe37b5e/god-train.exe research --resume <dir>/checkpoints/<last> --days 1000 --out <dir>`. The resume truncates the output files back to the checkpoint.

**Before and after, days 1-300.** Crafted goods are all `made.*` units per living person per 10 days, in 100-day blocks. The made-food share is of the nutrition produced (cooked, butchered and baked food against foraged), from the Phase 3 observer.

| measure | C2 s900002, **B3** (before) | C2 s900002, **B5 set C** | C1 s900001, **B4** (before) | C1 s900001, **B5 set C** |
|---|---|---|---|---|
| living, day 100 / 200 / 300 | 539 / 365 / 437 | 548 / 471 / 464 | 651 / 510 / 442 | 736 / 544 / 466 |
| births | 1,983 | 2,247 | 2,332 | 2,447 |
| deaths | 1,771 | 2,008 | 2,115 | 2,206 |
| of which old age / starvation / wound | 1,493 / 14 / 250 | 1,725 / 12 / 245 | 2,052 / 41 / 2 | 2,139 / 45 / 2 |
| of which childbirth / disease / exposure | 9 / 3 / 2 | 17 / 2 / 7 | 18 / 2 / 0 | 15 / 2 / 3 |
| deepest generation, day 300 | 14 | 13 | 14 | 14 |
| founder lines with a living descendant | 138 of 225 | 137 of 225 | 177 of 225 | 186 of 225 |
| crafted per person per 10 days, days 1-100 / 101-200 / 201-300 | 0.116 / 0.066 / 0.024 | 0.104 / 0.023 / 0.013 | 0.236 / 0.050 / 0.020 | 0.162 / 0.076 / 0.040 |
| kinds of goods made, same blocks | 24 / 7 / 4 | 24 / 8 / 3 | 22 / 11 / 7 | 25 / 8 / 7 |
| made-food share of nutrition produced, days 1-100 / 101-200 / 201-300 | 0.5% / 0.2% / 0.0% | 0.5% / 0.0% / 0.0% | 0.9% / 0.0% / 0.0% | 0.5% / 0.2% / 0.0% |
| made-food share, days 1-300 (produced / eaten) | 0.3% / 0.2% | 0.2% / 0.1% | 0.3% / 0.2% | 0.3% / 0.2% |
| crops planted / harvested (wheat) | 18 / 14 | 8 / 6 | 19 / 11 | 8 / 4 |
| wheat units harvested / crop units rotted | 33 / 16 | 22 / 14 | 30 / 32 | 22 / 28 |
| bread made / flour made | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| cooked fish / meat / rations made | 192 / 174 / 60 | 210 / 66 / 66 | 150 / 264 / 168 | 180 / 288 / 66 |
| tool uses | 76 | 47 | 369 | 192 |
| territory, day 300: HQs / buildings / roads | 15 / 337 / 24 | 15 / 323 / 24 | 15 / 357 / 27 | 15 / 347 / 27 |
| mean s/day (wall) | 6.1 | 4.7 | 6.8 | 6.4 |
| peak working set / live heap at day 300 | 183 MB / 53.5 MB | 189 MB / 55.2 MB | 195 MB / 54.5 MB | 202 MB / 56.3 MB |

Wall time and memory were measured while other agents ran simulations on the same machine. They are not benchmarks.

**What this shows.**
- **Set C did not start a bread economy in these runs.** No flour and no bread were made in either run, before or after. Set C's bread value (800) never entered the result because no bread existed. Wheat was planted less often on B5 (8 plantings against 18-19) and harvested less (22 units against 30-33), and much of it rotted in the field.
- **Made food stays below 1% of the nutrition produced** before and after, as in sections 1-4. Foraging feeds both worlds.
- **Population, births and deaths** are a little higher on B5 in both presets (464-466 living at day 300 against 437-442). Starvation stays rare (12-45 deaths in 300 days). The causes of death are otherwise the same pattern: old age dominates; wounds matter only in C2, where archetypes include fighters.
- **Crafting** falls after the founders' first 100 days in every run, as before. The two presets move in opposite directions in days 101-300 (C2 lower on B5, C1 higher), so there is no consistent set C effect on crafting here.

**What cannot be concluded.** There is one seed per preset, and each "before" is a different build that also lacks other unity/poc changes since B3/B4. The same seed stops being the same world as soon as one decision changes, so a difference of tens of persons, a few crop plantings or a few hundredths of a crafted good per person is within what another seed could show. The table cannot say that set C raises population, lowers crop planting or changes crafting. It can say that, in both worlds, set C did not on its own make anyone bake bread within 300 days, and that made food stayed under 1% of nutrition. Whether bread appears needs a cause found in the planner (why nobody mills the harvested wheat), or more seeds and longer runs.

**History tab.** The two runs are exported (`research-export` from B5) to `LocalData/demo_2026-12-04/history/c2_900002_300d_b5.json` and `c1_900001_300d_b5.json` and listed in the manifest as "B5 (set C)". Each names its like-for-like "before" run, which the History tab's new "compare with" control preselects. The compared run is drawn dashed, with its build in the legend, on the population, made-food share and crafted-goods panels. The extended runs are listed too (C2 to day 800, C1 to day 700). Their "before" runs are the B3 1,000-day C2 run and the B2 1,000-day C1 run (output files identical to B3/B4 defaults, Builds).

The Long runs row has one B5 era replay, "Day 801-805: set C (B5)". It is recorded with B5 from the C2 run's latest checkpoint (day 800), with lineage, and passes `check-trace`. It is about 26 MB, several times larger than the B2 eras; the reason was not looked into.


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

## Appendix B: batch 1000 comparison tables (generated)

Generated by `god-train research-compare --batch out/d28/wp5-b1000`. All runs used build B2 (code hash `435ef2b6`, dead retained, overlay on).


### Population (living persons)

Alive at the day end; `-` = not reached; min / max / CV over the whole run (daily); extinction day if any.

| run | build (code hash) | preset | seed | days | day 30 | day 60 | day 120 | day 200 | day 300 | day 1000 | day 2000 | day 3000 | min | max | CV | extinct |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| C1-s900001 | 435ef2b6 | C1 | 900001 | 1000 | 496 | 748 | 569 | 510 | 442 | 365 | - | - | 225 | 774 | 0.16 | no |
| C1-s900002 | 435ef2b6 | C1 | 900002 | 1000 | 580 | 894 | 618 | 480 | 500 | 374 | - | - | 225 | 917 | 0.23 | no |
| C2-s900001 | 435ef2b6 | C2 | 900001 | 1000 | 354 | 561 | 530 | 503 | 488 | 458 | - | - | 203 | 572 | 0.13 | no |
| C3-s900001 | 435ef2b6 | C3 | 900001 | 1000 | 100 | 95 | 69 | 72 | 79 | 94 | - | - | 52 | 230 | 0.26 | no |
| C6-s900001 | 435ef2b6 | C6 | 900001 | 1000 | 521 | 487 | 195 | 259 | 219 | 216 | - | - | 147 | 559 | 0.33 | no |

### Births and deaths per 100 days

From the lineage records; deaths by cause.

| run | days | births | deaths | starvation | wound | disease | old_age | childbirth | exposure | violence | accident |
|---|---|---|---|---|---|---|---|---|---|---|---|
| C1-s900001 | 1-100 | 926 | 500 | 28 | 1 | 0 | 462 | 9 | 0 | 0 | 0 |
| C1-s900001 | 101-200 | 717 | 858 | 4 | 1 | 1 | 848 | 4 | 0 | 0 | 0 |
| C1-s900001 | 201-300 | 689 | 757 | 9 | 0 | 1 | 742 | 5 | 0 | 0 | 0 |
| C1-s900001 | 301-400 | 663 | 626 | 3 | 0 | 0 | 620 | 3 | 0 | 0 | 0 |
| C1-s900001 | 401-500 | 631 | 668 | 8 | 0 | 1 | 654 | 5 | 0 | 0 | 0 |
| C1-s900001 | 501-600 | 635 | 624 | 3 | 0 | 0 | 616 | 5 | 0 | 0 | 0 |
| C1-s900001 | 601-700 | 635 | 625 | 7 | 0 | 0 | 612 | 6 | 0 | 0 | 0 |
| C1-s900001 | 701-800 | 727 | 671 | 11 | 0 | 0 | 655 | 5 | 0 | 0 | 0 |
| C1-s900001 | 801-900 | 609 | 719 | 3 | 0 | 1 | 710 | 5 | 0 | 0 | 0 |
| C1-s900001 | 901-1000 | 526 | 570 | 6 | 0 | 0 | 560 | 4 | 0 | 0 | 0 |
| C1-s900002 | 1-100 | 1089 | 561 | 9 | 0 | 1 | 541 | 10 | 0 | 0 | 0 |
| C1-s900002 | 101-200 | 698 | 971 | 2 | 0 | 0 | 963 | 6 | 0 | 0 | 0 |
| C1-s900002 | 201-300 | 714 | 694 | 3 | 0 | 0 | 685 | 6 | 0 | 0 | 0 |
| C1-s900002 | 301-400 | 632 | 691 | 1 | 1 | 0 | 686 | 3 | 0 | 0 | 0 |
| C1-s900002 | 401-500 | 641 | 606 | 0 | 0 | 0 | 601 | 5 | 0 | 0 | 0 |
| C1-s900002 | 501-600 | 659 | 690 | 2 | 0 | 0 | 680 | 7 | 1 | 0 | 0 |
| C1-s900002 | 601-700 | 585 | 632 | 2 | 0 | 0 | 624 | 6 | 0 | 0 | 0 |
| C1-s900002 | 701-800 | 580 | 578 | 1 | 0 | 0 | 575 | 2 | 0 | 0 | 0 |
| C1-s900002 | 801-900 | 506 | 547 | 0 | 0 | 0 | 543 | 4 | 0 | 0 | 0 |
| C1-s900002 | 901-1000 | 577 | 562 | 0 | 0 | 0 | 559 | 3 | 0 | 0 | 0 |
| C2-s900001 | 1-100 | 816 | 480 | 18 | 141 | 4 | 306 | 6 | 5 | 0 | 0 |
| C2-s900001 | 101-200 | 730 | 788 | 8 | 78 | 0 | 696 | 5 | 1 | 0 | 0 |
| C2-s900001 | 201-300 | 723 | 738 | 7 | 35 | 0 | 692 | 3 | 1 | 0 | 0 |
| C2-s900001 | 301-400 | 592 | 677 | 5 | 38 | 0 | 629 | 5 | 0 | 0 | 0 |
| C2-s900001 | 401-500 | 568 | 596 | 2 | 24 | 1 | 563 | 4 | 2 | 0 | 0 |
| C2-s900001 | 501-600 | 594 | 539 | 4 | 14 | 3 | 512 | 6 | 0 | 0 | 0 |
| C2-s900001 | 601-700 | 610 | 612 | 1 | 24 | 0 | 580 | 7 | 0 | 0 | 0 |
| C2-s900001 | 701-800 | 699 | 624 | 4 | 38 | 0 | 581 | 0 | 1 | 0 | 0 |
| C2-s900001 | 801-900 | 625 | 691 | 3 | 28 | 0 | 654 | 6 | 0 | 0 | 0 |
| C2-s900001 | 901-1000 | 670 | 649 | 6 | 14 | 1 | 623 | 5 | 0 | 0 | 0 |
| C3-s900001 | 1-100 | 136 | 295 | 160 | 47 | 2 | 79 | 0 | 7 | 0 | 0 |
| C3-s900001 | 101-200 | 125 | 119 | 26 | 10 | 1 | 80 | 1 | 1 | 0 | 0 |
| C3-s900001 | 201-300 | 130 | 123 | 32 | 9 | 0 | 79 | 1 | 2 | 0 | 0 |
| C3-s900001 | 301-400 | 148 | 134 | 30 | 7 | 0 | 96 | 0 | 1 | 0 | 0 |
| C3-s900001 | 401-500 | 125 | 143 | 22 | 15 | 0 | 102 | 1 | 3 | 0 | 0 |
| C3-s900001 | 501-600 | 110 | 111 | 13 | 15 | 0 | 82 | 1 | 0 | 0 | 0 |
| C3-s900001 | 601-700 | 111 | 116 | 19 | 7 | 0 | 87 | 2 | 1 | 0 | 0 |
| C3-s900001 | 701-800 | 112 | 98 | 15 | 6 | 0 | 75 | 0 | 1 | 0 | 1 |
| C3-s900001 | 801-900 | 137 | 140 | 22 | 19 | 0 | 98 | 0 | 1 | 0 | 0 |
| C3-s900001 | 901-1000 | 143 | 129 | 28 | 11 | 0 | 88 | 0 | 2 | 0 | 0 |
| C6-s900001 | 1-100 | 436 | 671 | 33 | 215 | 4 | 413 | 4 | 2 | 0 | 0 |
| C6-s900001 | 101-200 | 374 | 330 | 18 | 33 | 1 | 272 | 3 | 3 | 0 | 0 |
| C6-s900001 | 201-300 | 329 | 369 | 8 | 33 | 0 | 324 | 4 | 0 | 0 | 0 |
| C6-s900001 | 301-400 | 352 | 334 | 12 | 43 | 0 | 278 | 0 | 1 | 0 | 0 |
| C6-s900001 | 401-500 | 322 | 357 | 12 | 50 | 1 | 286 | 5 | 3 | 0 | 0 |
| C6-s900001 | 501-600 | 280 | 306 | 5 | 54 | 1 | 245 | 1 | 0 | 0 | 0 |
| C6-s900001 | 601-700 | 307 | 292 | 20 | 32 | 0 | 236 | 2 | 2 | 0 | 0 |
| C6-s900001 | 701-800 | 310 | 316 | 12 | 46 | 1 | 253 | 3 | 1 | 0 | 0 |
| C6-s900001 | 801-900 | 272 | 275 | 3 | 47 | 1 | 221 | 1 | 2 | 0 | 0 |
| C6-s900001 | 901-1000 | 354 | 320 | 5 | 90 | 2 | 220 | 3 | 0 | 0 | 0 |

### Generations and founder lines

A founder line is everyone descended from that founder through either parent (the founder included). Top-k: the k lines with the most living members at the end; share of the living who belong to at least one of them.

| run | deepest generation | lines with a living member | living | top 1 line share | top 5 lines share | top 10 lines share |
|---|---|---|---|---|---|---|
| C1-s900001 | 39 | 177/225 | 365 | 100% | 100% | 100% |
| C1-s900002 | 44 | 190/225 | 374 | 71% | 71% | 71% |
| C2-s900001 | 40 | 128/225 | 458 | 100% | 100% | 100% |
| C3-s900001 | 40 | 25/225 | 94 | 100% | 100% | 100% |
| C6-s900001 | 39 | 114/450 | 216 | 99% | 99% | 99% |

### Birth cohorts (50 days)

Founders are cohort `founders`. Survival to adulthood counts those who matured; late cohorts are right-censored (their members are young or still alive at the end), so their shares and lifespans are not comparable with early cohorts.

| run | cohort (birth day) | born | reached adulthood | died | mean lifespan of the dead (days) | mean children |
|---|---|---|---|---|---|---|
| C1-s900001 | founders | 225 | 100% | 225 | 68.3 | 3.43 |
| C1-s900001 | 0-49 | 507 | 99% | 507 | 70.0 | 1.89 |
| C1-s900001 | 50-99 | 419 | 100% | 419 | 70.6 | 1.64 |
| C1-s900001 | 100-149 | 343 | 99% | 343 | 70.6 | 2.20 |
| C1-s900001 | 150-199 | 374 | 100% | 374 | 70.7 | 2.09 |
| C1-s900001 | 200-249 | 401 | 100% | 401 | 71.0 | 1.59 |
| C1-s900001 | 250-299 | 288 | 99% | 288 | 69.6 | 1.91 |
| C1-s900001 | 300-349 | 300 | 100% | 300 | 71.0 | 2.32 |
| C1-s900001 | 350-399 | 363 | 100% | 363 | 70.8 | 1.86 |
| C1-s900001 | 400-449 | 320 | 100% | 320 | 70.2 | 1.92 |
| C1-s900001 | 450-499 | 311 | 99% | 311 | 70.4 | 2.06 |
| C1-s900001 | 500-549 | 319 | 100% | 319 | 70.8 | 2.02 |
| C1-s900001 | 550-599 | 316 | 99% | 316 | 70.2 | 2.02 |
| C1-s900001 | 600-649 | 324 | 99% | 324 | 70.2 | 2.06 |
| C1-s900001 | 650-699 | 311 | 100% | 311 | 70.7 | 2.13 |
| C1-s900001 | 700-749 | 369 | 100% | 369 | 70.5 | 2.02 |
| C1-s900001 | 750-799 | 358 | 100% | 358 | 70.4 | 1.79 |
| C1-s900001 | 800-849 | 315 | 99% | 315 | 70.3 | 1.87 |
| C1-s900001 | 850-899 | 294 | 100% | 294 | 70.4 | 1.95 |
| C1-s900001 | 900-949 | 278 | 100% | 159 | 70.2 | 1.70 |
| C1-s900001 | 950-999 | 248 | 79% | 2 | 13.9 | 0.48 |
| C1-s900002 | founders | 225 | 100% | 225 | 70.6 | 4.17 |
| C1-s900002 | 0-49 | 616 | 99% | 616 | 70.6 | 1.81 |
| C1-s900002 | 50-99 | 473 | 100% | 473 | 70.7 | 1.52 |
| C1-s900002 | 100-149 | 357 | 99% | 357 | 70.1 | 1.94 |
| C1-s900002 | 150-199 | 341 | 100% | 341 | 70.9 | 1.99 |
| C1-s900002 | 200-249 | 352 | 99% | 352 | 70.5 | 2.07 |
| C1-s900002 | 250-299 | 362 | 100% | 362 | 70.7 | 1.87 |
| C1-s900002 | 300-349 | 327 | 99% | 327 | 70.5 | 1.83 |
| C1-s900002 | 350-399 | 305 | 100% | 305 | 70.6 | 1.96 |
| C1-s900002 | 400-449 | 290 | 100% | 290 | 70.7 | 2.22 |
| C1-s900002 | 450-499 | 351 | 99% | 351 | 70.2 | 2.04 |
| C1-s900002 | 500-549 | 359 | 99% | 359 | 69.8 | 1.77 |
| C1-s900002 | 550-599 | 300 | 100% | 300 | 70.9 | 2.13 |
| C1-s900002 | 600-649 | 330 | 99% | 330 | 69.8 | 1.73 |
| C1-s900002 | 650-699 | 255 | 100% | 255 | 70.6 | 2.25 |
| C1-s900002 | 700-749 | 301 | 100% | 301 | 70.3 | 1.97 |
| C1-s900002 | 750-799 | 279 | 100% | 279 | 70.7 | 1.76 |
| C1-s900002 | 800-849 | 245 | 99% | 245 | 69.9 | 1.98 |
| C1-s900002 | 850-899 | 261 | 100% | 261 | 70.2 | 2.36 |
| C1-s900002 | 900-949 | 320 | 100% | 202 | 70.0 | 1.65 |
| C1-s900002 | 950-999 | 257 | 83% | 1 | 0.0 | 0.48 |
| C2-s900001 | founders | 225 | 100% | 225 | 55.1 | 2.88 |
| C2-s900001 | 0-49 | 394 | 95% | 394 | 63.3 | 2.11 |
| C2-s900001 | 50-99 | 422 | 97% | 422 | 65.3 | 1.69 |
| C2-s900001 | 100-149 | 344 | 99% | 344 | 67.8 | 2.18 |
| C2-s900001 | 150-199 | 386 | 98% | 386 | 68.4 | 1.97 |
| C2-s900001 | 200-249 | 385 | 99% | 385 | 68.7 | 1.85 |
| C2-s900001 | 250-299 | 338 | 99% | 338 | 68.6 | 1.85 |
| C2-s900001 | 300-349 | 316 | 98% | 316 | 68.5 | 1.81 |
| C2-s900001 | 350-399 | 276 | 99% | 276 | 69.2 | 2.11 |
| C2-s900001 | 400-449 | 292 | 99% | 292 | 68.7 | 1.89 |
| C2-s900001 | 450-499 | 276 | 97% | 276 | 68.5 | 2.10 |
| C2-s900001 | 500-549 | 280 | 99% | 280 | 69.4 | 2.09 |
| C2-s900001 | 550-599 | 314 | 99% | 314 | 69.0 | 1.96 |
| C2-s900001 | 600-649 | 298 | 99% | 298 | 68.7 | 2.05 |
| C2-s900001 | 650-699 | 312 | 99% | 312 | 69.7 | 2.19 |
| C2-s900001 | 700-749 | 332 | 98% | 332 | 68.1 | 2.00 |
| C2-s900001 | 750-799 | 367 | 99% | 367 | 69.5 | 1.86 |
| C2-s900001 | 800-849 | 308 | 99% | 308 | 68.8 | 2.11 |
| C2-s900001 | 850-899 | 317 | 99% | 317 | 69.6 | 2.09 |
| C2-s900001 | 900-949 | 338 | 99% | 207 | 68.2 | 1.74 |
| C2-s900001 | 950-999 | 332 | 78% | 5 | 9.5 | 0.55 |
| C3-s900001 | founders | 225 | 100% | 225 | 37.9 | 0.72 |
| C3-s900001 | 0-49 | 90 | 67% | 90 | 41.3 | 1.00 |
| C3-s900001 | 50-99 | 46 | 100% | 46 | 64.8 | 2.43 |
| C3-s900001 | 100-149 | 65 | 98% | 65 | 61.6 | 2.00 |
| C3-s900001 | 150-199 | 60 | 98% | 60 | 63.5 | 2.20 |
| C3-s900001 | 200-249 | 67 | 93% | 67 | 60.9 | 1.93 |
| C3-s900001 | 250-299 | 63 | 97% | 63 | 62.3 | 2.17 |
| C3-s900001 | 300-349 | 67 | 96% | 67 | 59.0 | 2.04 |
| C3-s900001 | 350-399 | 81 | 94% | 81 | 59.0 | 1.94 |
| C3-s900001 | 400-449 | 71 | 97% | 71 | 62.1 | 1.79 |
| C3-s900001 | 450-499 | 54 | 94% | 54 | 61.2 | 1.65 |
| C3-s900001 | 500-549 | 49 | 98% | 49 | 60.5 | 2.51 |
| C3-s900001 | 550-599 | 61 | 98% | 61 | 59.9 | 1.85 |
| C3-s900001 | 600-649 | 60 | 100% | 60 | 62.8 | 1.90 |
| C3-s900001 | 650-699 | 51 | 96% | 51 | 65.8 | 1.69 |
| C3-s900001 | 700-749 | 46 | 98% | 46 | 61.3 | 2.50 |
| C3-s900001 | 750-799 | 66 | 100% | 66 | 67.5 | 2.20 |
| C3-s900001 | 800-849 | 71 | 94% | 71 | 60.2 | 2.03 |
| C3-s900001 | 850-899 | 66 | 97% | 66 | 57.1 | 2.00 |
| C3-s900001 | 900-949 | 68 | 97% | 46 | 57.8 | 2.12 |
| C3-s900001 | 950-999 | 75 | 77% | 3 | 9.6 | 0.48 |
| C6-s900001 | founders | 450 | 100% | 450 | 55.2 | 1.22 |
| C6-s900001 | 0-49 | 291 | 96% | 291 | 60.8 | 1.01 |
| C6-s900001 | 50-99 | 145 | 99% | 145 | 64.6 | 2.15 |
| C6-s900001 | 100-149 | 183 | 96% | 183 | 65.0 | 2.16 |
| C6-s900001 | 150-199 | 191 | 98% | 191 | 68.2 | 1.80 |
| C6-s900001 | 200-249 | 157 | 97% | 157 | 66.4 | 1.97 |
| C6-s900001 | 250-299 | 172 | 99% | 172 | 66.5 | 2.06 |
| C6-s900001 | 300-349 | 170 | 97% | 170 | 65.6 | 2.04 |
| C6-s900001 | 350-399 | 182 | 98% | 182 | 65.2 | 2.00 |
| C6-s900001 | 400-449 | 175 | 98% | 175 | 66.4 | 1.80 |
| C6-s900001 | 450-499 | 147 | 95% | 147 | 63.5 | 1.84 |
| C6-s900001 | 500-549 | 133 | 98% | 133 | 63.3 | 2.07 |
| C6-s900001 | 550-599 | 147 | 98% | 147 | 63.9 | 2.16 |
| C6-s900001 | 600-649 | 160 | 98% | 160 | 66.5 | 1.78 |
| C6-s900001 | 650-699 | 147 | 99% | 147 | 65.7 | 2.26 |
| C6-s900001 | 700-749 | 164 | 98% | 164 | 65.1 | 1.80 |
| C6-s900001 | 750-799 | 146 | 96% | 146 | 63.5 | 2.01 |
| C6-s900001 | 800-849 | 121 | 95% | 121 | 60.8 | 2.01 |
| C6-s900001 | 850-899 | 151 | 96% | 151 | 61.2 | 2.37 |
| C6-s900001 | 900-949 | 179 | 95% | 118 | 54.9 | 1.85 |
| C6-s900001 | 950-999 | 175 | 75% | 20 | 16.2 | 0.50 |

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
| C2-s900001 | 600 | 430 | 34% | 34% | 32% |
| C2-s900001 | 1000 | 458 | 32% | 33% | 34% |
| C3-s900001 | 10 | 230 | 30% | 42% | 29% |
| C3-s900001 | 30 | 100 | 29% | 36% | 35% |
| C3-s900001 | 60 | 95 | 28% | 37% | 35% |
| C3-s900001 | 120 | 69 | 38% | 32% | 30% |
| C3-s900001 | 200 | 72 | 35% | 43% | 22% |
| C3-s900001 | 300 | 79 | 20% | 46% | 34% |
| C3-s900001 | 600 | 74 | 24% | 38% | 38% |
| C3-s900001 | 1000 | 94 | 31% | 30% | 39% |
| C6-s900001 | 10 | 420 | 29% | 41% | 30% |
| C6-s900001 | 30 | 521 | 26% | 43% | 30% |
| C6-s900001 | 60 | 487 | 23% | 46% | 31% |
| C6-s900001 | 120 | 195 | 29% | 34% | 37% |
| C6-s900001 | 200 | 259 | 36% | 31% | 33% |
| C6-s900001 | 300 | 219 | 32% | 33% | 35% |
| C6-s900001 | 600 | 176 | 28% | 41% | 31% |
| C6-s900001 | 1000 | 216 | 30% | 34% | 36% |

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
| C1-s900001 | genetic+draw | 301-350 | 300 | 214.9 | 781.0 | 215.1 | 204.5 | 219.4 | 209.0 | 572.6 | 544.1 | 561.4 | 1007.1 |
| C1-s900001 | genetic+draw | 351-400 | 363 | 200.4 | 781.8 | 208.3 | 222.0 | 210.5 | 204.5 | 569.3 | 545.7 | 571.7 | 989.4 |
| C1-s900001 | genetic+draw | 401-450 | 320 | 201.0 | 798.4 | 217.4 | 205.6 | 214.5 | 203.4 | 552.3 | 542.1 | 563.4 | 986.3 |
| C1-s900001 | genetic+draw | 451-500 | 311 | 202.6 | 792.0 | 212.9 | 223.3 | 216.6 | 208.2 | 552.8 | 531.9 | 564.1 | 983.8 |
| C1-s900001 | genetic+draw | 501-550 | 319 | 208.6 | 795.7 | 203.3 | 204.2 | 218.8 | 206.7 | 552.3 | 522.5 | 564.1 | 994.0 |
| C1-s900001 | genetic+draw | 551-600 | 316 | 209.2 | 773.6 | 218.3 | 209.4 | 209.5 | 197.4 | 536.7 | 496.8 | 566.6 | 1001.0 |
| C1-s900001 | genetic+draw | 601-650 | 324 | 201.1 | 793.4 | 223.0 | 204.4 | 215.6 | 211.8 | 533.4 | 513.1 | 564.4 | 995.6 |
| C1-s900001 | genetic+draw | 651-700 | 311 | 210.5 | 787.0 | 210.1 | 207.7 | 222.2 | 193.6 | 552.4 | 519.6 | 577.7 | 997.2 |
| C1-s900001 | genetic+draw | 701-750 | 369 | 220.2 | 785.1 | 221.3 | 212.5 | 219.7 | 209.3 | 559.7 | 516.0 | 575.1 | 983.5 |
| C1-s900001 | genetic+draw | 751-800 | 358 | 204.2 | 799.1 | 220.3 | 207.4 | 212.3 | 211.3 | 565.0 | 506.7 | 577.1 | 988.2 |
| C1-s900001 | genetic+draw | 801-850 | 315 | 195.3 | 781.6 | 210.6 | 200.6 | 211.3 | 199.5 | 546.7 | 501.3 | 577.0 | 986.3 |
| C1-s900001 | genetic+draw | 851-900 | 294 | 198.0 | 797.0 | 213.0 | 204.4 | 205.4 | 204.6 | 560.7 | 497.4 | 574.2 | 986.8 |
| C1-s900001 | genetic+draw | 901-950 | 278 | 230.1 | 785.0 | 216.5 | 214.8 | 212.0 | 201.8 | 562.3 | 511.4 | 594.5 | 987.9 |
| C1-s900001 | genetic+draw | 951-1000 | 248 | 209.5 | 792.8 | 213.0 | 207.1 | 221.5 | 198.6 | 563.1 | 506.7 | 587.0 | 981.4 |
| C1-s900002 | genetic+draw | 1-50 | 616 | 213.9 | 785.1 | 207.2 | 210.8 | 213.4 | 217.2 | 576.4 | 573.3 | 573.8 | 989.1 |
| C1-s900002 | genetic+draw | 51-100 | 473 | 207.5 | 785.1 | 212.7 | 212.3 | 203.3 | 210.4 | 571.1 | 564.3 | 566.7 | 980.7 |
| C1-s900002 | genetic+draw | 101-150 | 357 | 215.7 | 786.7 | 210.8 | 215.6 | 216.2 | 210.9 | 572.7 | 567.6 | 560.8 | 981.8 |
| C1-s900002 | genetic+draw | 151-200 | 341 | 214.3 | 791.7 | 213.7 | 218.0 | 214.0 | 209.6 | 572.4 | 563.0 | 573.9 | 986.2 |
| C1-s900002 | genetic+draw | 201-250 | 352 | 191.7 | 797.1 | 203.6 | 200.7 | 213.3 | 221.5 | 578.4 | 560.1 | 569.2 | 983.9 |
| C1-s900002 | genetic+draw | 251-300 | 362 | 196.5 | 797.9 | 208.8 | 215.7 | 204.0 | 217.2 | 575.6 | 556.1 | 567.4 | 974.8 |
| C1-s900002 | genetic+draw | 301-350 | 327 | 202.9 | 791.2 | 208.2 | 199.0 | 199.7 | 208.6 | 576.6 | 553.2 | 558.0 | 979.1 |
| C1-s900002 | genetic+draw | 351-400 | 305 | 209.6 | 780.5 | 209.1 | 202.5 | 215.5 | 208.4 | 567.2 | 552.1 | 548.6 | 984.0 |
| C1-s900002 | genetic+draw | 401-450 | 290 | 200.8 | 791.6 | 213.4 | 187.9 | 207.0 | 214.0 | 571.4 | 560.1 | 551.0 | 980.2 |
| C1-s900002 | genetic+draw | 451-500 | 351 | 203.2 | 790.7 | 207.6 | 207.9 | 204.9 | 212.5 | 576.2 | 558.2 | 553.2 | 983.0 |
| C1-s900002 | genetic+draw | 501-550 | 359 | 206.5 | 777.1 | 210.9 | 207.8 | 208.4 | 216.0 | 582.1 | 562.8 | 550.6 | 980.9 |
| C1-s900002 | genetic+draw | 551-600 | 300 | 210.6 | 784.4 | 199.6 | 214.4 | 203.3 | 213.8 | 579.5 | 554.5 | 558.8 | 974.5 |
| C1-s900002 | genetic+draw | 601-650 | 330 | 199.0 | 794.9 | 209.3 | 211.7 | 216.1 | 212.9 | 567.1 | 554.4 | 530.5 | 968.0 |
| C1-s900002 | genetic+draw | 651-700 | 255 | 196.1 | 794.7 | 212.1 | 202.7 | 202.3 | 205.2 | 581.2 | 556.1 | 539.1 | 966.9 |
| C1-s900002 | genetic+draw | 701-750 | 301 | 211.5 | 788.1 | 206.9 | 207.1 | 214.7 | 215.4 | 575.0 | 546.5 | 525.9 | 965.0 |
| C1-s900002 | genetic+draw | 751-800 | 279 | 207.9 | 776.2 | 210.8 | 205.9 | 197.7 | 217.1 | 576.1 | 556.9 | 525.7 | 963.8 |
| C1-s900002 | genetic+draw | 801-850 | 245 | 205.1 | 791.7 | 195.8 | 210.1 | 216.2 | 212.4 | 570.8 | 559.0 | 515.7 | 961.5 |
| C1-s900002 | genetic+draw | 851-900 | 261 | 203.9 | 807.4 | 208.0 | 214.2 | 212.3 | 213.6 | 583.9 | 554.9 | 505.5 | 962.3 |
| C1-s900002 | genetic+draw | 901-950 | 320 | 213.8 | 794.5 | 209.9 | 225.4 | 222.5 | 216.6 | 576.1 | 544.4 | 502.6 | 947.6 |
| C1-s900002 | genetic+draw | 951-1000 | 257 | 209.3 | 788.2 | 206.4 | 220.2 | 210.6 | 209.8 | 573.4 | 540.9 | 495.7 | 945.9 |
| C2-s900001 | assigned | 1-50 | 394 | 404.6 | 533.6 | 640.3 | 531.6 | 213.3 | 215.6 | 572.9 | 561.4 | 585.0 | 996.4 |
| C2-s900001 | assigned | 51-100 | 422 | 430.0 | 497.1 | 644.4 | 479.8 | 214.9 | 229.5 | 570.1 | 557.5 | 573.2 | 996.9 |
| C2-s900001 | assigned | 101-150 | 344 | 476.1 | 461.6 | 605.2 | 494.2 | 209.5 | 220.0 | 566.7 | 556.4 | 575.3 | 999.7 |
| C2-s900001 | assigned | 151-200 | 386 | 439.8 | 483.2 | 645.7 | 460.4 | 210.6 | 205.1 | 566.7 | 544.3 | 570.0 | 998.1 |
| C2-s900001 | assigned | 201-250 | 385 | 414.2 | 524.2 | 635.3 | 527.2 | 202.3 | 211.9 | 573.8 | 543.6 | 582.3 | 987.0 |
| C2-s900001 | assigned | 251-300 | 338 | 442.6 | 489.4 | 630.8 | 490.5 | 212.9 | 196.9 | 584.8 | 548.5 | 586.1 | 992.0 |
| C2-s900001 | assigned | 301-350 | 316 | 440.7 | 494.7 | 626.5 | 503.7 | 215.5 | 212.0 | 582.4 | 558.0 | 588.8 | 1000.3 |
| C2-s900001 | assigned | 351-400 | 276 | 406.5 | 530.4 | 641.3 | 526.1 | 210.5 | 210.8 | 580.8 | 541.5 | 594.5 | 998.7 |
| C2-s900001 | assigned | 401-450 | 292 | 450.7 | 480.8 | 627.4 | 484.9 | 218.5 | 210.5 | 574.8 | 544.6 | 591.6 | 998.7 |
| C2-s900001 | assigned | 451-500 | 276 | 454.4 | 475.4 | 628.3 | 476.8 | 207.4 | 205.7 | 582.6 | 550.3 | 585.7 | 997.3 |
| C2-s900001 | assigned | 501-550 | 280 | 445.1 | 485.9 | 631.1 | 485.8 | 208.8 | 213.1 | 586.9 | 535.0 | 572.5 | 1000.0 |
| C2-s900001 | assigned | 551-600 | 314 | 428.8 | 506.5 | 632.7 | 509.1 | 217.8 | 207.8 | 587.0 | 521.9 | 585.9 | 997.9 |
| C2-s900001 | assigned | 601-650 | 298 | 451.8 | 477.2 | 630.5 | 475.8 | 217.9 | 216.2 | 582.4 | 519.0 | 595.0 | 988.2 |
| C2-s900001 | assigned | 651-700 | 312 | 391.3 | 539.0 | 659.0 | 510.2 | 208.0 | 212.0 | 584.3 | 522.4 | 597.1 | 982.8 |
| C2-s900001 | assigned | 701-750 | 332 | 421.1 | 515.7 | 634.3 | 518.1 | 226.2 | 202.1 | 594.5 | 520.9 | 596.0 | 978.3 |
| C2-s900001 | assigned | 751-800 | 367 | 416.6 | 515.3 | 643.9 | 503.3 | 216.4 | 215.7 | 601.7 | 523.1 | 576.4 | 981.4 |
| C2-s900001 | assigned | 801-850 | 308 | 436.8 | 494.7 | 634.2 | 492.1 | 210.3 | 219.3 | 614.2 | 515.1 | 587.4 | 981.2 |
| C2-s900001 | assigned | 851-900 | 317 | 436.2 | 506.2 | 618.2 | 530.5 | 210.9 | 209.3 | 599.3 | 508.8 | 581.1 | 980.9 |
| C2-s900001 | assigned | 901-950 | 338 | 427.3 | 507.2 | 634.6 | 507.1 | 206.6 | 214.2 | 607.5 | 504.2 | 580.6 | 973.6 |
| C2-s900001 | assigned | 951-1000 | 332 | 430.2 | 497.5 | 643.4 | 481.7 | 211.7 | 212.5 | 602.7 | 505.0 | 570.1 | 966.8 |
| C3-s900001 | assigned | 1-50 | 90 | 384.4 | 553.3 | 651.1 | 540.0 | 209.1 | 210.9 | 557.6 | 563.4 | 585.5 | 1014.2 |
| C3-s900001 | assigned | 51-100 | 46 | 530.4 | 421.8 | 556.5 | 517.4 | 255.5 | 208.4 | 534.8 | 547.7 | 569.5 | 1023.0 |
| C3-s900001 | assigned | 101-150 | 65 | 392.3 | 536.9 | 660.0 | 506.2 | 200.2 | 249.4 | 536.4 | 544.1 | 554.1 | 976.8 |
| C3-s900001 | assigned | 151-200 | 60 | 453.4 | 500.0 | 593.4 | 560.0 | 225.0 | 219.2 | 493.3 | 532.8 | 580.6 | 1011.5 |
| C3-s900001 | assigned | 201-250 | 67 | 387.2 | 543.1 | 661.0 | 512.4 | 213.9 | 227.1 | 510.4 | 545.9 | 562.2 | 972.2 |
| C3-s900001 | assigned | 251-300 | 63 | 331.7 | 601.6 | 684.1 | 550.8 | 202.2 | 228.3 | 521.3 | 541.7 | 573.8 | 982.2 |
| C3-s900001 | assigned | 301-350 | 67 | 473.1 | 464.2 | 607.5 | 494.0 | 227.1 | 210.2 | 521.5 | 565.3 | 602.3 | 992.3 |
| C3-s900001 | assigned | 351-400 | 81 | 374.1 | 559.3 | 663.0 | 529.6 | 203.3 | 251.5 | 494.5 | 545.9 | 549.2 | 980.8 |
| C3-s900001 | assigned | 401-450 | 71 | 466.2 | 460.6 | 626.8 | 460.6 | 220.9 | 248.5 | 512.4 | 562.3 | 555.8 | 994.4 |
| C3-s900001 | assigned | 451-500 | 54 | 481.5 | 433.3 | 637.0 | 411.1 | 228.4 | 251.4 | 532.3 | 537.5 | 530.8 | 989.2 |
| C3-s900001 | assigned | 501-550 | 49 | 426.6 | 524.5 | 610.2 | 565.3 | 194.7 | 238.7 | 498.4 | 511.7 | 543.9 | 948.0 |
| C3-s900001 | assigned | 551-600 | 61 | 391.8 | 526.2 | 677.0 | 467.2 | 204.9 | 255.7 | 519.6 | 494.6 | 540.5 | 969.4 |
| C3-s900001 | assigned | 601-650 | 60 | 440.0 | 473.3 | 660.0 | 426.7 | 238.6 | 242.4 | 489.9 | 469.6 | 552.7 | 964.7 |
| C3-s900001 | assigned | 651-700 | 51 | 472.5 | 484.3 | 578.4 | 562.7 | 211.8 | 243.6 | 479.4 | 509.6 | 553.8 | 966.1 |
| C3-s900001 | assigned | 701-750 | 46 | 456.5 | 500.0 | 587.0 | 569.5 | 180.7 | 249.8 | 498.5 | 532.7 | 521.7 | 975.5 |
| C3-s900001 | assigned | 751-800 | 66 | 481.8 | 451.5 | 609.1 | 475.8 | 190.0 | 220.8 | 470.9 | 535.3 | 509.3 | 989.5 |
| C3-s900001 | assigned | 801-850 | 71 | 454.9 | 460.6 | 649.3 | 426.8 | 222.4 | 242.4 | 462.7 | 557.2 | 511.5 | 960.1 |
| C3-s900001 | assigned | 851-900 | 66 | 500.0 | 427.3 | 609.1 | 445.5 | 211.0 | 248.1 | 482.5 | 554.2 | 512.3 | 962.2 |
| C3-s900001 | assigned | 901-950 | 68 | 455.9 | 470.6 | 632.4 | 464.7 | 230.2 | 238.7 | 460.7 | 535.6 | 526.5 | 956.4 |
| C3-s900001 | assigned | 951-1000 | 75 | 420.0 | 505.3 | 652.0 | 478.6 | 186.5 | 224.2 | 458.2 | 529.4 | 518.8 | 953.4 |
| C6-s900001 | assigned | 1-50 | 291 | 405.6 | 532.1 | 640.6 | 529.1 | 213.3 | 219.5 | 577.0 | 577.9 | 579.4 | 980.0 |
| C6-s900001 | assigned | 51-100 | 145 | 447.6 | 469.7 | 650.3 | 436.5 | 214.5 | 233.1 | 583.5 | 569.0 | 581.5 | 978.6 |
| C6-s900001 | assigned | 101-150 | 183 | 429.0 | 500.0 | 642.1 | 486.9 | 219.8 | 230.9 | 580.0 | 574.0 | 587.5 | 978.7 |
| C6-s900001 | assigned | 151-200 | 191 | 470.5 | 468.0 | 606.9 | 499.7 | 201.9 | 214.7 | 575.0 | 577.0 | 576.3 | 978.5 |
| C6-s900001 | assigned | 201-250 | 157 | 470.6 | 456.2 | 624.6 | 458.3 | 227.2 | 227.0 | 568.0 | 572.3 | 571.2 | 980.5 |
| C6-s900001 | assigned | 251-300 | 172 | 419.8 | 511.6 | 643.0 | 500.0 | 203.1 | 203.3 | 565.8 | 569.1 | 571.8 | 985.2 |
| C6-s900001 | assigned | 301-350 | 170 | 448.2 | 471.8 | 645.9 | 445.9 | 229.1 | 208.7 | 572.0 | 560.7 | 570.7 | 987.8 |
| C6-s900001 | assigned | 351-400 | 182 | 434.1 | 508.8 | 618.7 | 533.0 | 209.7 | 216.7 | 569.1 | 583.6 | 595.9 | 976.5 |
| C6-s900001 | assigned | 401-450 | 175 | 407.7 | 525.2 | 646.7 | 511.3 | 200.3 | 204.0 | 580.8 | 584.0 | 585.7 | 971.0 |
| C6-s900001 | assigned | 451-500 | 147 | 419.4 | 513.6 | 640.9 | 505.7 | 222.4 | 199.8 | 577.2 | 582.7 | 604.6 | 982.2 |
| C6-s900001 | assigned | 501-550 | 133 | 451.9 | 472.9 | 636.9 | 460.9 | 207.5 | 207.7 | 563.3 | 566.9 | 589.7 | 976.2 |
| C6-s900001 | assigned | 551-600 | 147 | 439.6 | 505.6 | 612.3 | 538.6 | 218.3 | 196.1 | 549.6 | 584.7 | 604.3 | 973.5 |
| C6-s900001 | assigned | 601-650 | 160 | 431.2 | 502.5 | 633.7 | 502.5 | 223.7 | 211.3 | 555.5 | 579.7 | 589.0 | 985.6 |
| C6-s900001 | assigned | 651-700 | 147 | 427.9 | 516.3 | 619.7 | 540.8 | 220.7 | 214.7 | 544.2 | 583.6 | 572.4 | 980.0 |
| C6-s900001 | assigned | 701-750 | 164 | 413.4 | 522.0 | 640.3 | 517.1 | 216.4 | 214.1 | 540.1 | 558.5 | 580.7 | 991.0 |
| C6-s900001 | assigned | 751-800 | 146 | 435.7 | 499.6 | 629.2 | 505.7 | 208.6 | 198.9 | 534.9 | 555.6 | 583.1 | 987.0 |
| C6-s900001 | assigned | 801-850 | 121 | 473.5 | 457.0 | 617.4 | 470.2 | 233.3 | 219.4 | 551.7 | 560.8 | 556.7 | 976.3 |
| C6-s900001 | assigned | 851-900 | 151 | 449.7 | 481.4 | 628.5 | 484.1 | 218.4 | 217.2 | 547.5 | 541.0 | 563.8 | 970.2 |
| C6-s900001 | assigned | 901-950 | 179 | 459.4 | 468.6 | 628.3 | 468.3 | 206.7 | 208.0 | 537.3 | 535.7 | 562.6 | 967.8 |
| C6-s900001 | assigned | 951-1000 | 175 | 432.7 | 493.2 | 644.8 | 474.3 | 219.7 | 222.0 | 519.6 | 522.0 | 552.0 | 974.4 |

### Observed strategy by assigned archetype

OBSERVED class from what each person did over their life (D27 classifier, arbitrary thresholds), for every closed record (deaths and the living at the end). `none` = normal arm (no archetype assigned).

| run | assigned archetype | persons | aggressive | cooperative | productive | subsistence |
|---|---|---|---|---|---|---|
| C1-s900001 | none | 6983 | 0% | 92% | 1% | 7% |
| C1-s900002 | none | 6906 | 0% | 91% | 0% | 9% |
| C2-s900001 | dove | 2282 | 1% | 88% | 0% | 11% |
| C2-s900001 | hawk | 2264 | 10% | 73% | 1% | 15% |
| C2-s900001 | none | 26 | 0% | 0% | 0% | 100% |
| C2-s900001 | retaliator | 2280 | 4% | 81% | 0% | 15% |
| C3-s900001 | dove | 496 | 2% | 77% | 3% | 18% |
| C3-s900001 | hawk | 507 | 15% | 75% | 2% | 9% |
| C3-s900001 | none | 1 | 0% | 0% | 0% | 100% |
| C3-s900001 | retaliator | 498 | 7% | 79% | 1% | 13% |
| C6-s900001 | dove | 1244 | 1% | 94% | 0% | 4% |
| C6-s900001 | hawk | 1272 | 33% | 59% | 1% | 8% |
| C6-s900001 | none | 13 | 0% | 0% | 0% | 100% |
| C6-s900001 | retaliator | 1257 | 11% | 81% | 0% | 7% |

### Crafted units per living person per 10 days, by ware class

Units Produced with reason Crafted (butchering and cooking included), per 100 days, divided by the living person-days of the statistics windows. Class from catalogue fields: food (nutrition), tools_weapons (tool multipliers or strike attack), wearables (defence), materials_goods (the rest).

| run | days | food | tools_weapons | wearables | materials_goods |
|---|---|---|---|---|---|
| C1-s900001 | 1-100 | 0.10 | 0.01 | 0.00 | 0.13 |
| C1-s900001 | 101-200 | 0.00 | 0.00 | 0.00 | 0.05 |
| C1-s900001 | 201-300 | 0.00 | 0.00 | 0.00 | 0.02 |
| C1-s900001 | 301-400 | 0.00 | 0.00 | 0.00 | 0.01 |
| C1-s900001 | 401-500 | 0.00 | 0.00 | 0.00 | 0.02 |
| C1-s900001 | 501-600 | 0.00 | 0.00 | 0.00 | 0.02 |
| C1-s900001 | 601-700 | 0.00 | 0.00 | 0.00 | 0.02 |
| C1-s900001 | 701-800 | 0.00 | 0.00 | 0.00 | 0.01 |
| C1-s900001 | 801-900 | 0.00 | 0.00 | 0.00 | 0.01 |
| C1-s900001 | 901-1000 | 0.00 | 0.00 | 0.00 | 0.01 |
| C1-s900002 | 1-100 | 0.05 | 0.00 | 0.00 | 0.05 |
| C1-s900002 | 101-200 | 0.00 | 0.00 | 0.00 | 0.02 |
| C1-s900002 | 201-300 | 0.00 | 0.00 | 0.00 | 0.02 |
| C1-s900002 | 301-400 | 0.00 | 0.00 | 0.00 | 0.03 |
| C1-s900002 | 401-500 | 0.00 | 0.00 | 0.00 | 0.02 |
| C1-s900002 | 501-600 | 0.00 | 0.00 | 0.00 | 0.02 |
| C1-s900002 | 601-700 | 0.00 | 0.00 | 0.00 | 0.01 |
| C1-s900002 | 701-800 | 0.00 | 0.00 | 0.00 | 0.00 |
| C1-s900002 | 801-900 | 0.00 | 0.00 | 0.00 | 0.00 |
| C1-s900002 | 901-1000 | 0.00 | 0.00 | 0.00 | 0.00 |
| C2-s900001 | 1-100 | 0.13 | 0.01 | 0.00 | 0.15 |
| C2-s900001 | 101-200 | 0.03 | 0.00 | 0.00 | 0.06 |
| C2-s900001 | 201-300 | 0.02 | 0.00 | 0.00 | 0.04 |
| C2-s900001 | 301-400 | 0.00 | 0.00 | 0.00 | 0.03 |
| C2-s900001 | 401-500 | 0.03 | 0.00 | 0.00 | 0.03 |
| C2-s900001 | 501-600 | 0.00 | 0.00 | 0.00 | 0.01 |
| C2-s900001 | 601-700 | 0.01 | 0.00 | 0.00 | 0.02 |
| C2-s900001 | 701-800 | 0.00 | 0.00 | 0.00 | 0.02 |
| C2-s900001 | 801-900 | 0.01 | 0.00 | 0.00 | 0.03 |
| C2-s900001 | 901-1000 | 0.00 | 0.00 | 0.00 | 0.01 |
| C3-s900001 | 1-100 | 0.26 | 0.01 | 0.00 | 0.25 |
| C3-s900001 | 101-200 | 0.00 | 0.00 | 0.00 | 0.00 |
| C3-s900001 | 201-300 | 0.00 | 0.00 | 0.00 | 0.00 |
| C3-s900001 | 301-400 | 0.00 | 0.00 | 0.00 | 0.00 |
| C3-s900001 | 401-500 | 0.00 | 0.00 | 0.00 | 0.00 |
| C3-s900001 | 501-600 | 0.00 | 0.00 | 0.00 | 0.00 |
| C3-s900001 | 601-700 | 0.00 | 0.00 | 0.00 | 0.00 |
| C3-s900001 | 701-800 | 0.00 | 0.00 | 0.00 | 0.00 |
| C3-s900001 | 801-900 | 0.00 | 0.00 | 0.00 | 0.00 |
| C3-s900001 | 901-1000 | 0.00 | 0.00 | 0.00 | 0.00 |
| C6-s900001 | 1-100 | 0.00 | 0.00 | 0.00 | 0.00 |
| C6-s900001 | 101-200 | 0.00 | 0.00 | 0.00 | 0.00 |
| C6-s900001 | 201-300 | 0.00 | 0.00 | 0.00 | 0.00 |
| C6-s900001 | 301-400 | 0.00 | 0.00 | 0.00 | 0.00 |
| C6-s900001 | 401-500 | 0.00 | 0.00 | 0.00 | 0.00 |
| C6-s900001 | 501-600 | 0.00 | 0.00 | 0.00 | 0.00 |
| C6-s900001 | 601-700 | 0.00 | 0.00 | 0.00 | 0.00 |
| C6-s900001 | 701-800 | 0.00 | 0.00 | 0.00 | 0.00 |
| C6-s900001 | 801-900 | 0.00 | 0.00 | 0.00 | 0.00 |
| C6-s900001 | 901-1000 | 0.00 | 0.00 | 0.00 | 0.00 |

### Territory

HQs (completed), roads and buildings at the statistics row of each day.

| run | day | HQs | HQ sites | roads | buildings | sites |
|---|---|---|---|---|---|---|
| C1-s900001 | 30 | 15 | 0 | 24 | 329 | 45 |
| C1-s900001 | 120 | 15 | 0 | 27 | 356 | 47 |
| C1-s900001 | 300 | 15 | 0 | 27 | 357 | 50 |
| C1-s900001 | 1000 | 15 | 0 | 27 | 360 | 49 |
| C1-s900002 | 30 | 15 | 0 | 24 | 313 | 26 |
| C1-s900002 | 120 | 15 | 0 | 24 | 338 | 30 |
| C1-s900002 | 300 | 15 | 0 | 24 | 352 | 29 |
| C1-s900002 | 1000 | 15 | 0 | 24 | 357 | 27 |
| C2-s900001 | 30 | 15 | 0 | 24 | 296 | 45 |
| C2-s900001 | 120 | 15 | 0 | 26 | 333 | 49 |
| C2-s900001 | 300 | 15 | 0 | 26 | 338 | 50 |
| C2-s900001 | 1000 | 15 | 0 | 26 | 341 | 49 |
| C3-s900001 | 30 | 15 | 0 | 24 | 283 | 36 |
| C3-s900001 | 120 | 15 | 0 | 24 | 287 | 40 |
| C3-s900001 | 300 | 15 | 0 | 24 | 288 | 36 |
| C3-s900001 | 1000 | 15 | 0 | 24 | 310 | 35 |
| C6-s900001 | 30 | 6 | 0 | 0 | 32 | 34 |
| C6-s900001 | 120 | 6 | 0 | 0 | 32 | 28 |
| C6-s900001 | 300 | 6 | 0 | 0 | 32 | 30 |
| C6-s900001 | 1000 | 6 | 0 | 0 | 32 | 30 |

### Knowledge learned during life, by source

LIFETIME LEARNING (recipes, designs, interactions acquired by the living over the run): own discovery, observed, taught, told; kin = parent, child or sibling. Taught and told by kin are cultural transmission inside the family; neither is genetic.

| run | acquisitions | own | observed | taught | told | taught by kin (of taught) | told by kin (of told) |
|---|---|---|---|---|---|---|---|
| C1-s900001 | 154155 | 2% | 9% | 6% | 82% | 11% | 19% |
| C1-s900002 | 163273 | 1% | 8% | 6% | 85% | 11% | 18% |
| C2-s900001 | 117601 | 3% | 14% | 8% | 75% | 12% | 21% |
| C3-s900001 | 11566 | 17% | 20% | 8% | 55% | 21% | 35% |
| C6-s900001 | 45129 | 3% | 13% | 5% | 79% | 14% | 24% |

### Resources

Finite forage (scarcity arm only: stock / cap summed over finite places), raw nodes (stock / cap, taken ever), ground lots and stored units (bins), at chosen days. Spoilage is in the Phase 3 table when the observer was on.

| run | day | finite forage stock/cap | raw node stock/cap | raw taken ever | ground lots | ground units | bins | bin units |
|---|---|---|---|---|---|---|---|---|
| C1-s900001 | 30 | infinite | 2735/2782 | 20 | 807 | 1512 | 572 | 1298 |
| C1-s900001 | 120 | infinite | 2782/2782 | 20 | 1349 | 2672 | 617 | 1895 |
| C1-s900001 | 300 | infinite | 2782/2782 | 20 | 1662 | 2999 | 621 | 2145 |
| C1-s900001 | 1000 | infinite | 2782/2782 | 20 | 2111 | 4024 | 623 | 2296 |
| C1-s900002 | 30 | infinite | 2792/2814 | 0 | 731 | 1463 | 522 | 1198 |
| C1-s900002 | 120 | infinite | 2814/2814 | 0 | 1170 | 2288 | 563 | 1837 |
| C1-s900002 | 300 | infinite | 2814/2814 | 0 | 1166 | 2269 | 578 | 1942 |
| C1-s900002 | 1000 | infinite | 2814/2814 | 0 | 1565 | 2608 | 582 | 2021 |
| C2-s900001 | 30 | infinite | 2746/2782 | 0 | 648 | 1129 | 510 | 919 |
| C2-s900001 | 120 | infinite | 2782/2782 | 16 | 1172 | 2364 | 570 | 1634 |
| C2-s900001 | 300 | infinite | 2782/2782 | 16 | 1594 | 2922 | 577 | 1951 |
| C2-s900001 | 1000 | infinite | 2782/2782 | 16 | 2302 | 4042 | 580 | 2083 |
| C3-s900001 | 30 | 1541/2180 | 2757/2782 | 0 | 372 | 532 | 476 | 605 |
| C3-s900001 | 120 | 1765/2180 | 2782/2782 | 0 | 473 | 699 | 488 | 870 |
| C3-s900001 | 300 | 1662/2180 | 2782/2782 | 0 | 500 | 757 | 486 | 891 |
| C3-s900001 | 1000 | 1534/2180 | 2782/2782 | 0 | 555 | 940 | 507 | 1021 |
| C6-s900001 | 30 | infinite | 2731/2782 | 0 | 607 | 1128 | 98 | 181 |
| C6-s900001 | 120 | infinite | 2782/2782 | 0 | 554 | 1087 | 92 | 301 |
| C6-s900001 | 300 | infinite | 2782/2782 | 0 | 636 | 1641 | 94 | 363 |
| C6-s900001 | 1000 | infinite | 2782/2782 | 0 | 806 | 2696 | 94 | 416 |

### Kinds of goods made

Distinct wares crafted at least once in each 100 days, and the total units.

| run | days | kinds | units | top wares |
|---|---|---|---|---|
| C1-s900001 | 1-100 | 22 | 1407 | Meat:264 RawMeat:250 Ration:168 Toy:161 CookedFish:150 |
| C1-s900001 | 101-200 | 11 | 259 | Toy:103 ToyCart:52 RawMeat:40 Plank:22 Hide:20 |
| C1-s900001 | 201-300 | 7 | 106 | Toy:51 ToyCart:30 Plank:10 CarvedOrnament:8 Axe:4 |
| C1-s900001 | 301-400 | 5 | 65 | Toy:32 ToyCart:20 CarvedOrnament:8 StoneHammer:4 StrategyBoard:1 |
| C1-s900001 | 401-500 | 6 | 78 | ToyCart:30 RawMeat:18 Toy:17 Hide:9 CarvedOrnament:3 |
| C1-s900001 | 501-600 | 4 | 74 | ToyCart:35 Toy:30 StrategyBoard:8 Axe:1 |
| C1-s900001 | 601-700 | 4 | 75 | Toy:44 ToyCart:26 Axe:3 StrategyBoard:2 |
| C1-s900001 | 701-800 | 5 | 54 | ToyCart:23 Toy:16 StrategyBoard:11 Axe:2 CarvedOrnament:2 |
| C1-s900001 | 801-900 | 4 | 49 | Toy:31 ToyCart:8 StrategyBoard:7 CarvedOrnament:3 |
| C1-s900001 | 901-1000 | 3 | 22 | Toy:15 ToyCart:4 StrategyBoard:3 |
| C1-s900002 | 1-100 | 24 | 659 | CookedFish:174 Ration:114 Toy:91 RawMeat:81 ToyCart:42 |
| C1-s900002 | 101-200 | 8 | 117 | Toy:51 ToyCart:30 Plank:18 CarvedOrnament:11 StrategyBoard:3 |
| C1-s900002 | 201-300 | 4 | 86 | Toy:43 ToyCart:36 Plank:4 CarvedOrnament:3 |
| C1-s900002 | 301-400 | 2 | 131 | Toy:85 ToyCart:46 |
| C1-s900002 | 401-500 | 4 | 93 | Toy:56 ToyCart:30 Plank:6 CarvedOrnament:1 |
| C1-s900002 | 501-600 | 4 | 74 | Toy:50 ToyCart:22 Axe:1 CarvedOrnament:1 |
| C1-s900002 | 601-700 | 3 | 34 | Toy:19 ToyCart:14 CarvedOrnament:1 |
| C1-s900002 | 701-800 | 2 | 7 | ToyCart:6 CarvedOrnament:1 |
| C1-s900002 | 801-900 | 2 | 5 | Toy:4 ToyCart:1 |
| C1-s900002 | 901-1000 | 3 | 4 | ToyCart:2 CarvedOrnament:1 Toy:1 |
| C2-s900001 | 1-100 | 24 | 1319 | Meat:288 RawMeat:254 CookedFish:156 Toy:150 Ration:138 |
| C2-s900001 | 101-200 | 12 | 420 | Toy:175 CookedFish:90 Meat:48 Plank:22 RawMeat:22 |
| C2-s900001 | 201-300 | 8 | 292 | Toy:110 CookedFish:78 RawMeat:38 Meat:24 Hide:19 |
| C2-s900001 | 301-400 | 8 | 163 | Toy:94 RawMeat:26 Hide:13 ToyCart:10 CarvedOrnament:7 |
| C2-s900001 | 401-500 | 7 | 217 | CookedFish:102 Toy:89 RawMeat:8 ToyCart:7 CarvedOrnament:6 |
| C2-s900001 | 501-600 | 7 | 53 | Toy:36 CookedFish:6 Plank:4 CarvedOrnament:2 RawMeat:2 |
| C2-s900001 | 601-700 | 6 | 106 | Toy:43 Meat:24 CookedFish:18 ToyCart:9 RawMeat:8 |
| C2-s900001 | 701-800 | 7 | 101 | Toy:41 RawMeat:26 Hide:13 ToyCart:7 CookedFish:6 |
| C2-s900001 | 801-900 | 6 | 195 | RawMeat:64 Meat:60 Toy:36 Hide:32 ToyCart:2 |
| C2-s900001 | 901-1000 | 4 | 37 | Toy:27 RawMeat:6 Hide:3 ToyCart:1 |
| C3-s900001 | 1-100 | 17 | 523 | CookedFish:120 RawMeat:118 Meat:78 Ration:66 Hide:58 |
| C3-s900001 | 101-200 | 1 | 2 | CarvedOrnament:2 |

### Food, tools and crops (Phase 3 observer)

Cumulative to the day: nutrition produced by foraging vs crafted (made) food and the made share; nutrition per food-work tick; tool uses and units worn out; crops planted and harvested; spoiled units.

| run | day | nutrition forage | nutrition made | made share | nutrition per food-work tick (permille) | tool uses | tools worn out | crops planted | crops harvested | spoiled units |
|---|---|---|---|---|---|---|---|---|---|---|
| C1-s900001 | 30 | 5246000 | 186900 | 3% | 1948 | 240 | 0 | 19 | 11 | 1594 |
| C1-s900001 | 120 | 36221750 | 262800 | 1% | 1860 | 360 | 0 | 19 | 11 | 10556 |
| C1-s900001 | 300 | 86178290 | 262800 | 0% | 1838 | 369 | 0 | 19 | 11 | 27670 |
| C1-s900001 | 1000 | 254605170 | 262800 | 0% | 1814 | 388 | 0 | 19 | 11 | 86955 |
| C1-s900002 | 30 | 5973310 | 128700 | 2% | 2120 | 57 | 0 | 16 | 14 | 1754 |
| C1-s900002 | 120 | 42636170 | 142800 | 0% | 2087 | 62 | 0 | 16 | 14 | 11141 |
| C1-s900002 | 300 | 92190910 | 142800 | 0% | 2116 | 62 | 0 | 16 | 14 | 26835 |
| C1-s900002 | 1000 | 255598320 | 142800 | 0% | 2110 | 62 | 0 | 16 | 14 | 80550 |
| C2-s900001 | 30 | 4036140 | 111000 | 3% | 1901 | 112 | 0 | 0 | 0 | 1091 |
| C2-s900001 | 120 | 27941210 | 284100 | 1% | 1906 | 343 | 0 | 24 | 20 | 5695 |
| C2-s900001 | 300 | 74960460 | 360600 | 0% | 1882 | 343 | 0 | 24 | 20 | 14334 |
| C2-s900001 | 1000 | 230875640 | 459000 | 0% | 1828 | 350 | 0 | 24 | 20 | 44312 |
| C3-s900001 | 30 | 1896520 | 108900 | 5% | 1020 | 80 | 0 | 0 | 0 | 230 |
| C3-s900001 | 120 | 5562130 | 116100 | 2% | 1338 | 103 | 0 | 0 | 0 | 1028 |
| C3-s900001 | 300 | 12683550 | 116100 | 1% | 1398 | 133 | 0 | 0 | 0 | 2941 |
| C3-s900001 | 1000 | 40419550 | 116100 | 0% | 1465 | 133 | 0 | 0 | 0 | 10860 |
| C6-s900001 | 30 | 6959750 | 0 | 0% | 2077 | 0 | 0 | 0 | 0 | 1687 |
| C6-s900001 | 120 | 24173660 | 0 | 0% | 2201 | 0 | 0 | 0 | 0 | 7734 |
| C6-s900001 | 300 | 47252580 | 0 | 0% | 2258 | 0 | 0 | 0 | 0 | 17063 |
| C6-s900001 | 1000 | 127830570 | 0 | 0% | 2293 | 0 | 0 | 0 | 0 | 63834 |

### Cost: memory and time

Wall time is indicative (shared machine). s/day = mean wall seconds per sim day over the first, middle and last third of the run (memory.csv). Live heap after a full GC on the days sampled (--live-every); heap per person ever = live heap / persons ever at the last sample. Hash and checkpoint seconds are totals.

| run | build (code hash) | days | wall h | s/day early | s/day middle | s/day late | live heap MB d100 | d300 | d1000 | d3000 | last live heap MB / persons ever | MB per person ever | peak WS MB | hash s | checkpoint s |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| C1-s900001 | 435ef2b6 | 1000 | 2.28 | 9.4 | 8.4 | 6.8 | 102.6 | 189.1 | 465.8 | - | 466 / 6983 (day 1000) | 0.067 | 641 | 19 | 187 |
| C1-s900002 | 435ef2b6 | 1000 | 2.11 | 9.4 | 8.0 | 5.4 | 112.4 | 195.9 | 452.7 | - | 453 / 6906 (day 1000) | 0.066 | 628 | 19 | 190 |
| C2-s900001 | 435ef2b6 | 1000 | 2.12 | 7.9 | 7.6 | 7.4 | 96.7 | 190.8 | 467.4 | - | 467 / 6852 (day 1000) | 0.068 | 631 | 19 | 195 |
| C3-s900001 | 435ef2b6 | 1000 | 0.39 | 1.4 | 1.3 | 1.4 | 44.1 | 64.7 | 137.6 | - | 138 / 1502 (day 1000) | 0.092 | 251 | 6 | 53 |
| C6-s900001 | 435ef2b6 | 1000 | 1.04 | 4.7 | 3.1 | 3.5 | 89.9 | 149.0 | 337.4 | - | 337 / 3786 (day 1000) | 0.089 | 467 | 16 | 126 |

## Appendix C: the 3,000-day run, comparison tables (generated)

Generated by `god-train research-compare --batch out/d28/wp5-b3000`. Build B2 (code hash `435ef2b6`, dead retained, overlay on).


### Population (living persons)

Alive at the day end; `-` = not reached; min / max / CV over the whole run (daily); extinction day if any.

| run | build (code hash) | preset | seed | days | day 30 | day 60 | day 120 | day 200 | day 300 | day 1000 | day 2000 | day 3000 | min | max | CV | extinct |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| C2-s900002 | 435ef2b6 | C2 | 900002 | 3000 | 421 | 634 | 439 | 365 | 437 | 345 | 236 | 216 | 156 | 662 | 0.25 | no |

### Births and deaths per 100 days

From the lineage records; deaths by cause.

| run | days | births | deaths | starvation | wound | disease | old_age | childbirth | exposure | violence | accident |
|---|---|---|---|---|---|---|---|---|---|---|---|
| C2-s900002 | 1-100 | 819 | 505 | 10 | 117 | 2 | 372 | 4 | 0 | 0 | 0 |
| C2-s900002 | 101-200 | 549 | 723 | 3 | 79 | 1 | 635 | 3 | 2 | 0 | 0 |
| C2-s900002 | 201-300 | 615 | 543 | 1 | 54 | 0 | 486 | 2 | 0 | 0 | 0 |
| C2-s900002 | 301-400 | 571 | 652 | 1 | 78 | 1 | 568 | 3 | 1 | 0 | 0 |
| C2-s900002 | 401-500 | 555 | 514 | 2 | 45 | 2 | 460 | 3 | 2 | 0 | 0 |
| C2-s900002 | 501-600 | 658 | 620 | 4 | 42 | 0 | 569 | 2 | 3 | 0 | 0 |
| C2-s900002 | 601-700 | 548 | 597 | 5 | 24 | 1 | 560 | 5 | 2 | 0 | 0 |
| C2-s900002 | 701-800 | 565 | 578 | 8 | 38 | 1 | 524 | 5 | 2 | 0 | 0 |
| C2-s900002 | 801-900 | 537 | 536 | 1 | 42 | 0 | 490 | 3 | 0 | 0 | 0 |
| C2-s900002 | 901-1000 | 514 | 543 | 3 | 0 | 1 | 538 | 1 | 0 | 0 | 0 |
| C2-s900002 | 1001-1100 | 598 | 518 | 3 | 1 | 0 | 507 | 7 | 0 | 0 | 0 |
| C2-s900002 | 1101-1200 | 509 | 598 | 11 | 2 | 0 | 581 | 4 | 0 | 0 | 0 |
| C2-s900002 | 1201-1300 | 476 | 498 | 2 | 3 | 0 | 490 | 3 | 0 | 0 | 0 |
| C2-s900002 | 1301-1400 | 502 | 459 | 3 | 1 | 0 | 454 | 1 | 0 | 0 | 0 |
| C2-s900002 | 1401-1500 | 512 | 499 | 4 | 1 | 1 | 491 | 2 | 0 | 0 | 0 |
| C2-s900002 | 1501-1600 | 445 | 500 | 3 | 2 | 0 | 490 | 5 | 0 | 0 | 0 |
| C2-s900002 | 1601-1700 | 355 | 428 | 10 | 1 | 0 | 416 | 1 | 0 | 0 | 0 |
| C2-s900002 | 1701-1800 | 380 | 353 | 4 | 0 | 0 | 347 | 2 | 0 | 0 | 0 |
| C2-s900002 | 1801-1900 | 362 | 393 | 5 | 0 | 1 | 383 | 4 | 0 | 0 | 0 |
| C2-s900002 | 1901-2000 | 330 | 332 | 3 | 1 | 0 | 326 | 2 | 0 | 0 | 0 |
| C2-s900002 | 2001-2100 | 367 | 347 | 3 | 0 | 0 | 342 | 2 | 0 | 0 | 0 |
| C2-s900002 | 2101-2200 | 363 | 359 | 2 | 1 | 0 | 354 | 2 | 0 | 0 | 0 |
| C2-s900002 | 2201-2300 | 364 | 349 | 5 | 1 | 0 | 340 | 3 | 0 | 0 | 0 |
| C2-s900002 | 2301-2400 | 434 | 389 | 14 | 2 | 1 | 370 | 2 | 0 | 0 | 0 |
| C2-s900002 | 2401-2500 | 406 | 453 | 8 | 0 | 0 | 443 | 2 | 0 | 0 | 0 |
| C2-s900002 | 2501-2600 | 378 | 376 | 4 | 2 | 0 | 368 | 2 | 0 | 0 | 0 |
| C2-s900002 | 2601-2700 | 380 | 388 | 4 | 1 | 0 | 380 | 3 | 0 | 0 | 0 |
| C2-s900002 | 2701-2800 | 241 | 352 | 10 | 1 | 1 | 340 | 0 | 0 | 0 | 0 |
| C2-s900002 | 2801-2900 | 259 | 237 | 3 | 1 | 0 | 232 | 1 | 0 | 0 | 0 |
| C2-s900002 | 2901-3000 | 336 | 298 | 10 | 1 | 3 | 280 | 4 | 0 | 0 | 0 |

### Generations and founder lines

A founder line is everyone descended from that founder through either parent (the founder included). Top-k: the k lines with the most living members at the end; share of the living who belong to at least one of them.

| run | deepest generation | lines with a living member | living | top 1 line share | top 5 lines share | top 10 lines share |
|---|---|---|---|---|---|---|
| C2-s900002 | 118 | 132/225 | 216 | 100% | 100% | 100% |

### Birth cohorts (50 days)

Founders are cohort `founders`. Survival to adulthood counts those who matured; late cohorts are right-censored (their members are young or still alive at the end), so their shares and lifespans are not comparable with early cohorts.

| run | cohort (birth day) | born | reached adulthood | died | mean lifespan of the dead (days) | mean children |
|---|---|---|---|---|---|---|
| C2-s900002 | founders | 225 | 100% | 225 | 62.0 | 3.10 |
| C2-s900002 | 0-49 | 456 | 95% | 456 | 64.4 | 1.86 |
| C2-s900002 | 50-99 | 363 | 98% | 363 | 66.3 | 1.46 |
| C2-s900002 | 100-149 | 264 | 97% | 264 | 65.5 | 2.06 |
| C2-s900002 | 150-199 | 285 | 97% | 285 | 65.5 | 2.01 |
| C2-s900002 | 200-249 | 279 | 99% | 279 | 66.8 | 2.33 |
| C2-s900002 | 250-299 | 336 | 98% | 336 | 67.7 | 1.84 |
| C2-s900002 | 300-349 | 310 | 98% | 310 | 65.7 | 1.83 |
| C2-s900002 | 350-399 | 261 | 98% | 261 | 66.0 | 1.84 |
| C2-s900002 | 400-449 | 247 | 99% | 247 | 66.9 | 2.40 |
| C2-s900002 | 450-499 | 308 | 97% | 308 | 67.4 | 2.34 |
| C2-s900002 | 500-549 | 354 | 99% | 354 | 68.0 | 1.75 |
| C2-s900002 | 550-599 | 304 | 99% | 304 | 68.5 | 1.72 |
| C2-s900002 | 600-649 | 274 | 98% | 274 | 68.9 | 2.10 |
| C2-s900002 | 650-699 | 274 | 98% | 274 | 67.2 | 2.01 |
| C2-s900002 | 700-749 | 288 | 99% | 288 | 66.8 | 2.00 |
| C2-s900002 | 750-799 | 277 | 99% | 277 | 67.0 | 1.99 |
| C2-s900002 | 800-849 | 272 | 97% | 272 | 67.4 | 1.98 |
| C2-s900002 | 850-899 | 265 | 100% | 265 | 70.6 | 1.96 |
| C2-s900002 | 900-949 | 283 | 100% | 283 | 70.7 | 1.82 |
| C2-s900002 | 950-999 | 231 | 100% | 231 | 70.6 | 2.42 |
| C2-s900002 | 1000-1049 | 297 | 100% | 297 | 70.0 | 2.04 |
| C2-s900002 | 1050-1099 | 301 | 100% | 301 | 70.0 | 1.87 |
| C2-s900002 | 1100-1149 | 273 | 100% | 273 | 70.3 | 1.79 |
| C2-s900002 | 1150-1199 | 236 | 99% | 236 | 69.8 | 2.09 |
| C2-s900002 | 1200-1249 | 267 | 100% | 267 | 70.2 | 1.71 |
| C2-s900002 | 1250-1299 | 209 | 100% | 209 | 70.6 | 2.14 |
| C2-s900002 | 1300-1349 | 243 | 100% | 243 | 70.3 | 2.29 |
| C2-s900002 | 1350-1399 | 259 | 100% | 259 | 70.7 | 1.90 |
| C2-s900002 | 1400-1449 | 251 | 100% | 251 | 70.6 | 1.97 |
| C2-s900002 | 1450-1499 | 261 | 100% | 261 | 70.3 | 1.94 |
| C2-s900002 | 1500-1549 | 228 | 98% | 228 | 69.4 | 1.78 |
| C2-s900002 | 1550-1599 | 217 | 100% | 217 | 70.2 | 1.86 |
| C2-s900002 | 1600-1649 | 182 | 100% | 182 | 69.6 | 1.75 |
| C2-s900002 | 1650-1699 | 173 | 100% | 173 | 70.6 | 2.26 |
| C2-s900002 | 1700-1749 | 190 | 100% | 190 | 71.2 | 2.09 |
| C2-s900002 | 1750-1799 | 190 | 99% | 190 | 70.2 | 1.93 |
| C2-s900002 | 1800-1849 | 192 | 99% | 192 | 69.8 | 1.83 |
| C2-s900002 | 1850-1899 | 170 | 99% | 170 | 69.5 | 1.89 |
| C2-s900002 | 1900-1949 | 160 | 100% | 160 | 71.2 | 2.06 |
| C2-s900002 | 1950-1999 | 170 | 99% | 170 | 70.0 | 2.14 |
| C2-s900002 | 2000-2049 | 185 | 100% | 185 | 71.0 | 2.07 |
| C2-s900002 | 2050-2099 | 182 | 99% | 182 | 70.6 | 2.02 |
| C2-s900002 | 2100-2149 | 190 | 99% | 190 | 70.9 | 1.88 |
| C2-s900002 | 2150-2199 | 173 | 99% | 173 | 70.8 | 1.95 |
| C2-s900002 | 2200-2249 | 170 | 99% | 170 | 70.5 | 2.21 |
| C2-s900002 | 2250-2299 | 194 | 100% | 194 | 70.4 | 2.08 |
| C2-s900002 | 2300-2349 | 202 | 100% | 202 | 69.8 | 2.19 |
| C2-s900002 | 2350-2399 | 232 | 100% | 232 | 70.7 | 1.94 |
| C2-s900002 | 2400-2449 | 220 | 100% | 220 | 70.3 | 1.79 |
| C2-s900002 | 2450-2499 | 186 | 99% | 186 | 70.2 | 1.84 |
| C2-s900002 | 2500-2549 | 175 | 100% | 175 | 70.6 | 2.27 |
| C2-s900002 | 2550-2599 | 203 | 100% | 203 | 70.5 | 1.85 |
| C2-s900002 | 2600-2649 | 193 | 99% | 193 | 70.4 | 1.97 |
| C2-s900002 | 2650-2699 | 187 | 99% | 187 | 70.2 | 1.70 |
| C2-s900002 | 2700-2749 | 135 | 100% | 135 | 70.6 | 1.67 |
| C2-s900002 | 2750-2799 | 106 | 100% | 106 | 70.6 | 1.99 |
| C2-s900002 | 2800-2849 | 129 | 100% | 129 | 70.8 | 1.97 |
| C2-s900002 | 2850-2899 | 130 | 100% | 130 | 69.8 | 2.79 |
| C2-s900002 | 2900-2949 | 195 | 99% | 118 | 66.6 | 1.61 |
| C2-s900002 | 2950-2999 | 141 | 79% | 2 | 21.2 | 0.46 |

### Assigned archetype shares among the living (archetype arms)

The archetype is an ASSIGNED label: every newborn gets a fresh keyed draw (equal thirds), not its parents' archetype. A change in these shares is differential survival and reproduction of the label's holders within a generation, not inheritance.

| run | day | living | hawk | dove | retaliator |
|---|---|---|---|---|---|
| C2-s900002 | 10 | 272 | 26% | 40% | 34% |
| C2-s900002 | 30 | 421 | 27% | 40% | 33% |
| C2-s900002 | 60 | 634 | 28% | 38% | 34% |
| C2-s900002 | 120 | 439 | 33% | 39% | 29% |
| C2-s900002 | 200 | 365 | 30% | 38% | 32% |
| C2-s900002 | 300 | 437 | 33% | 31% | 35% |
| C2-s900002 | 600 | 435 | 32% | 31% | 37% |
| C2-s900002 | 1000 | 345 | 35% | 31% | 34% |
| C2-s900002 | 2000 | 236 | 37% | 33% | 30% |
| C2-s900002 | 3000 | 216 | 34% | 30% | 37% |

### Newborn personality and inherited phenotype (per 50 days)

Means over the persons born in each 50-day block (weighted by the statistics windows). Personality: in the normal arm (C1) the GENETIC+DRAW value (0.6 x inherited trait + 0.4 x keyed draw); in the archetype arms (C2-C6) the ASSIGNED archetype weights, so it only mirrors the draw. Phenotype: INHERITED (from the genome).

| run | personality source | born in days | newborns | pers aggression | pers risk_aversion | pers reciprocity | pers forgiveness | pers sociability | pers trust | pheno fertility | pheno health | pheno lifespan | pheno curiosity |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| C2-s900002 | assigned | 1-50 | 456 | 426.5 | 506.2 | 637.8 | 500.9 | 217.6 | 219.5 | 565.7 | 571.8 | 568.3 | 983.6 |
| C2-s900002 | assigned | 51-100 | 363 | 440.0 | 500.0 | 620.1 | 519.9 | 202.7 | 212.3 | 552.3 | 570.8 | 564.9 | 991.2 |
| C2-s900002 | assigned | 101-150 | 264 | 421.7 | 518.2 | 629.3 | 528.8 | 206.7 | 212.4 | 560.0 | 560.1 | 563.5 | 999.6 |
| C2-s900002 | assigned | 151-200 | 285 | 440.3 | 497.2 | 623.5 | 511.2 | 213.4 | 209.1 | 560.9 | 568.6 | 570.7 | 1003.8 |
| C2-s900002 | assigned | 201-250 | 279 | 423.0 | 510.0 | 638.9 | 504.2 | 215.9 | 200.5 | 566.2 | 572.0 | 578.9 | 1002.9 |
| C2-s900002 | assigned | 251-300 | 336 | 452.6 | 476.3 | 630.2 | 475.1 | 213.6 | 236.5 | 575.0 | 566.9 | 577.0 | 995.4 |
| C2-s900002 | assigned | 301-350 | 310 | 435.2 | 498.8 | 631.5 | 501.4 | 203.9 | 217.3 | 571.8 | 568.4 | 571.6 | 985.6 |
| C2-s900002 | assigned | 351-400 | 261 | 421.8 | 513.8 | 635.6 | 513.8 | 199.5 | 227.9 | 572.4 | 569.5 | 556.3 | 977.5 |
| C2-s900002 | assigned | 401-450 | 247 | 441.7 | 495.2 | 623.9 | 508.1 | 199.4 | 212.4 | 587.1 | 562.6 | 557.2 | 986.1 |
| C2-s900002 | assigned | 451-500 | 308 | 425.6 | 509.2 | 635.0 | 508.9 | 209.9 | 212.8 | 580.6 | 558.1 | 538.1 | 985.0 |
| C2-s900002 | assigned | 501-550 | 354 | 452.5 | 470.6 | 639.0 | 454.8 | 206.3 | 215.7 | 574.8 | 556.4 | 541.0 | 967.5 |
| C2-s900002 | assigned | 551-600 | 304 | 445.4 | 490.8 | 623.0 | 504.0 | 199.7 | 222.6 | 578.9 | 541.2 | 552.1 | 966.8 |
| C2-s900002 | assigned | 601-650 | 274 | 425.7 | 507.4 | 637.5 | 503.0 | 208.1 | 219.5 | 599.5 | 537.1 | 550.0 | 969.4 |
| C2-s900002 | assigned | 651-700 | 274 | 435.5 | 501.5 | 626.7 | 511.9 | 201.2 | 221.0 | 592.1 | 533.5 | 550.8 | 966.5 |
| C2-s900002 | assigned | 701-750 | 288 | 441.2 | 488.9 | 634.3 | 484.6 | 205.8 | 224.0 | 584.4 | 517.5 | 540.6 | 965.2 |
| C2-s900002 | assigned | 751-800 | 277 | 452.2 | 485.5 | 617.5 | 505.6 | 203.7 | 213.7 | 600.8 | 509.8 | 534.9 | 950.3 |
| C2-s900002 | assigned | 801-850 | 272 | 442.5 | 492.5 | 626.2 | 501.4 | 202.5 | 219.2 | 596.6 | 510.6 | 560.4 | 966.5 |
| C2-s900002 | assigned | 851-900 | 265 | 432.8 | 500.0 | 634.3 | 498.5 | 204.7 | 224.2 | 594.5 | 515.2 | 558.4 | 973.5 |
| C2-s900002 | assigned | 901-950 | 283 | 425.1 | 509.9 | 635.0 | 509.9 | 192.4 | 221.6 | 591.9 | 512.5 | 547.3 | 964.9 |
| C2-s900002 | assigned | 951-1000 | 231 | 442.0 | 493.1 | 626.4 | 501.7 | 208.2 | 223.2 | 591.7 | 508.5 | 564.5 | 953.5 |
| C2-s900002 | assigned | 1001-1050 | 297 | 421.0 | 512.1 | 639.8 | 505.3 | 210.0 | 224.5 | 591.8 | 506.1 | 557.6 | 955.4 |
| C2-s900002 | assigned | 1051-1100 | 301 | 438.6 | 505.3 | 614.7 | 534.5 | 210.4 | 224.6 | 591.9 | 497.9 | 558.8 | 937.1 |
| C2-s900002 | assigned | 1101-1150 | 273 | 431.5 | 498.7 | 639.0 | 489.9 | 199.4 | 215.9 | 581.2 | 491.4 | 561.2 | 934.5 |
| C2-s900002 | assigned | 1151-1200 | 236 | 422.3 | 508.5 | 642.8 | 496.4 | 194.8 | 212.8 | 594.0 | 482.3 | 552.7 | 938.3 |
| C2-s900002 | assigned | 1201-1250 | 267 | 464.8 | 474.3 | 608.8 | 504.8 | 198.8 | 227.0 | 595.9 | 494.2 | 546.2 | 942.6 |
| C2-s900002 | assigned | 1251-1300 | 209 | 429.2 | 509.6 | 627.3 | 521.0 | 201.6 | 224.4 | 598.0 | 492.9 | 545.3 | 948.9 |
| C2-s900002 | assigned | 1301-1350 | 243 | 374.1 | 556.0 | 667.9 | 518.1 | 213.3 | 218.9 | 595.0 | 487.2 | 541.6 | 952.6 |
| C2-s900002 | assigned | 1351-1400 | 259 | 416.6 | 526.3 | 627.4 | 541.7 | 201.6 | 221.5 | 587.7 | 489.2 | 541.4 | 950.0 |
| C2-s900002 | assigned | 1401-1450 | 251 | 427.5 | 503.2 | 640.2 | 493.6 | 203.4 | 220.3 | 603.9 | 482.4 | 557.6 | 950.0 |
| C2-s900002 | assigned | 1451-1500 | 261 | 433.7 | 503.2 | 627.8 | 512.3 | 196.2 | 222.8 | 594.0 | 498.2 | 567.6 | 971.2 |
| C2-s900002 | assigned | 1501-1550 | 228 | 438.6 | 492.9 | 633.4 | 491.0 | 199.4 | 227.2 | 598.5 | 517.5 | 567.3 | 981.4 |
| C2-s900002 | assigned | 1551-1600 | 217 | 406.9 | 529.5 | 641.9 | 524.0 | 207.2 | 237.7 | 597.0 | 521.3 | 565.7 | 976.5 |
| C2-s900002 | assigned | 1601-1650 | 182 | 396.7 | 539.6 | 647.2 | 528.6 | 201.6 | 225.1 | 604.1 | 516.0 | 569.7 | 975.6 |
| C2-s900002 | assigned | 1651-1700 | 173 | 461.9 | 476.9 | 611.0 | 504.6 | 205.5 | 219.1 | 596.1 | 537.8 | 591.8 | 982.1 |
| C2-s900002 | assigned | 1701-1750 | 190 | 443.2 | 491.6 | 626.3 | 500.0 | 218.9 | 215.8 | 602.5 | 546.6 | 581.3 | 990.3 |
| C2-s900002 | assigned | 1751-1800 | 190 | 464.8 | 479.1 | 601.7 | 521.3 | 191.2 | 228.8 | 594.7 | 534.3 | 576.8 | 981.4 |
| C2-s900002 | assigned | 1801-1850 | 192 | 452.9 | 487.5 | 613.0 | 514.8 | 210.5 | 230.0 | 586.7 | 530.1 | 589.3 | 967.7 |
| C2-s900002 | assigned | 1851-1900 | 170 | 456.1 | 483.3 | 612.8 | 509.9 | 220.4 | 224.8 | 590.6 | 543.3 | 573.6 | 972.5 |
| C2-s900002 | assigned | 1901-1950 | 160 | 451.2 | 497.5 | 601.2 | 545.0 | 217.3 | 217.7 | 587.8 | 527.5 | 568.1 | 970.2 |
| C2-s900002 | assigned | 1951-2000 | 170 | 457.4 | 483.5 | 610.1 | 514.2 | 208.2 | 195.8 | 597.9 | 532.6 | 571.7 | 972.7 |
| C2-s900002 | assigned | 2001-2050 | 185 | 439.5 | 493.5 | 630.8 | 495.7 | 198.6 | 214.8 | 595.9 | 527.2 | 582.4 | 979.3 |
| C2-s900002 | assigned | 2051-2100 | 182 | 397.2 | 530.9 | 659.2 | 499.9 | 193.1 | 230.2 | 587.5 | 501.2 | 576.2 | 969.1 |
| C2-s900002 | assigned | 2101-2150 | 190 | 445.9 | 495.8 | 614.5 | 523.0 | 193.5 | 223.2 | 586.2 | 499.8 | 585.4 | 986.2 |
| C2-s900002 | assigned | 2151-2200 | 173 | 409.8 | 516.2 | 656.1 | 486.1 | 193.4 | 239.3 | 578.8 | 493.1 | 585.2 | 981.5 |
| C2-s900002 | assigned | 2201-2250 | 170 | 384.3 | 544.8 | 664.2 | 509.7 | 197.6 | 199.3 | 570.4 | 477.3 | 576.0 | 966.7 |
| C2-s900002 | assigned | 2251-2300 | 194 | 461.8 | 481.5 | 604.1 | 520.6 | 202.4 | 220.6 | 569.8 | 484.4 | 575.2 | 991.6 |
| C2-s900002 | assigned | 2301-2350 | 202 | 444.5 | 496.0 | 616.8 | 519.8 | 186.9 | 221.8 | 575.5 | 495.6 | 583.3 | 993.9 |
| C2-s900002 | assigned | 2351-2400 | 232 | 422.4 | 506.9 | 644.8 | 491.4 | 191.1 | 227.5 | 578.4 | 504.2 | 573.5 | 1001.5 |
| C2-s900002 | assigned | 2401-2450 | 220 | 420.9 | 505.5 | 650.0 | 481.8 | 202.1 | 214.8 | 572.1 | 494.6 | 572.5 | 998.8 |
| C2-s900002 | assigned | 2451-2500 | 186 | 425.8 | 502.1 | 645.2 | 485.0 | 201.0 | 223.3 | 582.9 | 505.6 | 578.6 | 1009.5 |
| C2-s900002 | assigned | 2501-2550 | 175 | 445.1 | 497.7 | 613.1 | 527.4 | 201.3 | 211.8 | 573.4 | 499.8 | 575.7 | 996.8 |
| C2-s900002 | assigned | 2551-2600 | 203 | 393.6 | 538.1 | 655.6 | 514.1 | 206.8 | 223.1 | 572.2 | 492.3 | 581.8 | 1005.3 |
| C2-s900002 | assigned | 2601-2650 | 193 | 440.9 | 494.0 | 627.1 | 501.9 | 195.7 | 224.0 | 586.0 | 512.9 | 581.9 | 1014.9 |
| C2-s900002 | assigned | 2651-2700 | 187 | 413.5 | 517.7 | 646.4 | 502.6 | 197.3 | 219.6 | 570.5 | 498.5 | 567.6 | 997.3 |
| C2-s900002 | assigned | 2701-2750 | 135 | 476.3 | 449.6 | 623.0 | 452.6 | 194.8 | 229.5 | 583.1 | 503.9 | 570.0 | 1006.9 |
| C2-s900002 | assigned | 2751-2800 | 106 | 441.5 | 481.1 | 645.3 | 458.5 | 190.4 | 235.5 | 584.6 | 520.2 | 566.0 | 1004.6 |
| C2-s900002 | assigned | 2801-2850 | 129 | 456.6 | 472.1 | 628.7 | 472.1 | 197.7 | 217.0 | 571.3 | 510.8 | 573.2 | 987.0 |
| C2-s900002 | assigned | 2851-2900 | 130 | 420.0 | 506.2 | 650.8 | 481.5 | 204.1 | 229.8 | 559.1 | 477.3 | 551.6 | 986.9 |
| C2-s900002 | assigned | 2901-2950 | 195 | 444.5 | 479.4 | 642.1 | 461.1 | 194.1 | 227.9 | 554.0 | 479.3 | 555.0 | 975.6 |
| C2-s900002 | assigned | 2951-3000 | 141 | 433.3 | 500.0 | 633.3 | 500.0 | 186.4 | 233.0 | 566.5 | 491.0 | 551.7 | 984.5 |

### Observed strategy by assigned archetype

OBSERVED class from what each person did over their life (D27 classifier, arbitrary thresholds), for every closed record (deaths and the living at the end). `none` = normal arm (no archetype assigned).

| run | assigned archetype | persons | aggressive | cooperative | productive | subsistence |
|---|---|---|---|---|---|---|
| C2-s900002 | dove | 4767 | 1% | 91% | 0% | 8% |
| C2-s900002 | hawk | 4721 | 8% | 77% | 1% | 14% |
| C2-s900002 | none | 37 | 0% | 0% | 0% | 100% |
| C2-s900002 | retaliator | 4628 | 3% | 86% | 0% | 11% |

### Crafted units per living person per 10 days, by ware class

Units Produced with reason Crafted (butchering and cooking included), per 100 days, divided by the living person-days of the statistics windows. Class from catalogue fields: food (nutrition), tools_weapons (tool multipliers or strike attack), wearables (defence), materials_goods (the rest).

| run | days | food | tools_weapons | wearables | materials_goods |
|---|---|---|---|---|---|
| C2-s900002 | 1-100 | 0.06 | 0.00 | 0.00 | 0.05 |
| C2-s900002 | 101-200 | 0.03 | 0.00 | 0.00 | 0.04 |
| C2-s900002 | 201-300 | 0.00 | 0.00 | 0.00 | 0.02 |
| C2-s900002 | 301-400 | 0.00 | 0.00 | 0.00 | 0.01 |
| C2-s900002 | 401-500 | 0.00 | 0.00 | 0.00 | 0.00 |
| C2-s900002 | 501-600 | 0.00 | 0.00 | 0.00 | 0.00 |
| C2-s900002 | 601-700 | 0.00 | 0.00 | 0.00 | 0.00 |
| C2-s900002 | 701-800 | 0.00 | 0.00 | 0.00 | 0.00 |
| C2-s900002 | 801-900 | 0.00 | 0.00 | 0.00 | 0.00 |
| C2-s900002 | 901-1000 | 0.00 | 0.00 | 0.00 | 0.00 |
| C2-s900002 | 1001-1100 | 0.00 | 0.00 | 0.00 | 0.00 |
| C2-s900002 | 1101-1200 | 0.00 | 0.00 | 0.00 | 0.00 |
| C2-s900002 | 1201-1300 | 0.00 | 0.00 | 0.00 | 0.00 |
| C2-s900002 | 1301-1400 | 0.00 | 0.00 | 0.00 | 0.00 |
| C2-s900002 | 1401-1500 | 0.00 | 0.00 | 0.00 | 0.00 |
| C2-s900002 | 1501-1600 | 0.00 | 0.00 | 0.00 | 0.00 |
| C2-s900002 | 1601-1700 | 0.00 | 0.00 | 0.00 | 0.00 |
| C2-s900002 | 1701-1800 | 0.00 | 0.00 | 0.00 | 0.00 |
| C2-s900002 | 1801-1900 | 0.00 | 0.00 | 0.00 | 0.00 |
| C2-s900002 | 1901-2000 | 0.00 | 0.00 | 0.00 | 0.00 |
| C2-s900002 | 2001-2100 | 0.00 | 0.00 | 0.00 | 0.00 |
| C2-s900002 | 2101-2200 | 0.00 | 0.00 | 0.00 | 0.00 |
| C2-s900002 | 2201-2300 | 0.00 | 0.00 | 0.00 | 0.00 |
| C2-s900002 | 2301-2400 | 0.00 | 0.00 | 0.00 | 0.00 |
| C2-s900002 | 2401-2500 | 0.00 | 0.00 | 0.00 | 0.00 |
| C2-s900002 | 2501-2600 | 0.00 | 0.00 | 0.00 | 0.00 |
| C2-s900002 | 2601-2700 | 0.00 | 0.00 | 0.00 | 0.00 |
| C2-s900002 | 2701-2800 | 0.00 | 0.00 | 0.00 | 0.00 |
| C2-s900002 | 2801-2900 | 0.00 | 0.00 | 0.00 | 0.00 |
| C2-s900002 | 2901-3000 | 0.00 | 0.00 | 0.00 | 0.00 |

### Territory

HQs (completed), roads and buildings at the statistics row of each day.

| run | day | HQs | HQ sites | roads | buildings | sites |
|---|---|---|---|---|---|---|
| C2-s900002 | 30 | 15 | 0 | 24 | 312 | 32 |
| C2-s900002 | 120 | 15 | 0 | 24 | 334 | 33 |
| C2-s900002 | 300 | 15 | 0 | 24 | 337 | 34 |
| C2-s900002 | 1000 | 15 | 0 | 25 | 338 | 33 |
| C2-s900002 | 2000 | 15 | 0 | 25 | 338 | 31 |
| C2-s900002 | 3000 | 15 | 0 | 25 | 338 | 32 |

### Knowledge learned during life, by source

LIFETIME LEARNING (recipes, designs, interactions acquired by the living over the run): own discovery, observed, taught, told; kin = parent, child or sibling. Taught and told by kin are cultural transmission inside the family; neither is genetic.

| run | acquisitions | own | observed | taught | told | taught by kin (of taught) | told by kin (of told) |
|---|---|---|---|---|---|---|---|
| C2-s900002 | 234794 | 2% | 12% | 7% | 79% | 13% | 20% |

### Resources

Finite forage (scarcity arm only: stock / cap summed over finite places), raw nodes (stock / cap, taken ever), ground lots and stored units (bins), at chosen days. Spoilage is in the Phase 3 table when the observer was on.

| run | day | finite forage stock/cap | raw node stock/cap | raw taken ever | ground lots | ground units | bins | bin units |
|---|---|---|---|---|---|---|---|---|
| C2-s900002 | 30 | infinite | 2788/2814 | 0 | 586 | 1077 | 526 | 1187 |
| C2-s900002 | 120 | infinite | 2814/2814 | 0 | 861 | 1707 | 557 | 1589 |
| C2-s900002 | 300 | infinite | 2814/2814 | 0 | 1056 | 2023 | 561 | 1744 |
| C2-s900002 | 1000 | infinite | 2814/2814 | 0 | 1234 | 2377 | 561 | 1827 |
| C2-s900002 | 2000 | infinite | 2814/2814 | 0 | 1147 | 2198 | 559 | 1820 |
| C2-s900002 | 3000 | infinite | 2814/2814 | 0 | 1158 | 2208 | 560 | 1829 |

### Kinds of goods made

Distinct wares crafted at least once in each 100 days, and the total units.

| run | days | kinds | units | top wares |
|---|---|---|---|---|
| C2-s900002 | 1-100 | 24 | 585 | CookedFish:192 Toy:68 Meat:60 Ration:60 RawMeat:57 |
| C2-s900002 | 101-200 | 7 | 255 | Meat:114 Toy:54 RawMeat:36 ToyCart:26 Hide:18 |
| C2-s900002 | 201-300 | 4 | 93 | Toy:54 ToyCart:33 CarvedOrnament:5 StrategyBoard:1 |
| C2-s900002 | 301-400 | 2 | 56 | Toy:34 ToyCart:22 |
| C2-s900002 | 401-500 | 2 | 17 | Toy:13 ToyCart:4 |
| C2-s900002 | 501-600 | 2 | 12 | Toy:11 CarvedOrnament:1 |
| C2-s900002 | 601-700 | 2 | 4 | Toy:3 CarvedOrnament:1 |
| C2-s900002 | 701-800 | 2 | 11 | Toy:9 CarvedOrnament:2 |
| C2-s900002 | 801-900 | 2 | 6 | Toy:5 CarvedOrnament:1 |
| C2-s900002 | 901-1000 | 1 | 4 | Toy:4 |
| C2-s900002 | 1001-1100 | 2 | 2 | CarvedOrnament:1 Toy:1 |
| C2-s900002 | 1101-1200 | 1 | 2 | Toy:2 |
| C2-s900002 | 1201-1300 | 2 | 3 | Toy:2 CarvedOrnament:1 |
| C2-s900002 | 1301-1400 | 1 | 5 | Toy:5 |
| C2-s900002 | 1401-1500 | 1 | 4 | Toy:4 |
| C2-s900002 | 1501-1600 | 1 | 3 | Toy:3 |
| C2-s900002 | 1601-1700 | 1 | 6 | Toy:6 |
| C2-s900002 | 1701-1800 | 1 | 1 | Toy:1 |
| C2-s900002 | 1801-1900 | 1 | 2 | Toy:2 |
| C2-s900002 | 1901-2000 | 1 | 1 | Toy:1 |
| C2-s900002 | 2001-2100 | 1 | 2 | Toy:2 |
| C2-s900002 | 2101-2200 | 1 | 1 | Toy:1 |
| C2-s900002 | 2201-2300 | 1 | 3 | Toy:3 |
| C2-s900002 | 2301-2400 | 2 | 7 | Toy:6 CarvedOrnament:1 |
| C2-s900002 | 2401-2500 | 2 | 3 | Toy:2 CarvedOrnament:1 |
| C2-s900002 | 2601-2700 | 1 | 4 | Toy:4 |
| C2-s900002 | 2701-2800 | 1 | 1 | Toy:1 |
| C2-s900002 | 2801-2900 | 1 | 2 | Toy:2 |
| C2-s900002 | 2901-3000 | 1 | 4 | Toy:4 |

### Food, tools and crops (Phase 3 observer)

Cumulative to the day: nutrition produced by foraging vs crafted (made) food and the made share; nutrition per food-work tick; tool uses and units worn out; crops planted and harvested; spoiled units.

| run | day | nutrition forage | nutrition made | made share | nutrition per food-work tick (permille) | tool uses | tools worn out | crops planted | crops harvested | spoiled units |
|---|---|---|---|---|---|---|---|---|---|---|
| C2-s900002 | 30 | 4671430 | 93000 | 2% | 2104 | 73 | 0 | 11 | 9 | 1048 |
| C2-s900002 | 120 | 30192330 | 160800 | 1% | 2139 | 76 | 0 | 18 | 14 | 6373 |
| C2-s900002 | 300 | 66166670 | 185100 | 0% | 2181 | 76 | 0 | 18 | 14 | 15237 |
| C2-s900002 | 1000 | 209674410 | 185100 | 0% | 2151 | 76 | 0 | 18 | 14 | 50710 |
| C2-s900002 | 2000 | 377681300 | 185100 | 0% | 2135 | 76 | 0 | 18 | 14 | 95034 |
| C2-s900002 | 3000 | 512259710 | 185100 | 0% | 2145 | 76 | 0 | 18 | 14 | 141257 |

### Cost: memory and time

Wall time is indicative (shared machine). s/day = mean wall seconds per sim day over the first, middle and last third of the run (memory.csv). Live heap after a full GC on the days sampled (--live-every); heap per person ever = live heap / persons ever at the last sample. Hash and checkpoint seconds are totals.

| run | build (code hash) | days | wall h | s/day early | s/day middle | s/day late | live heap MB d100 | d300 | d1000 | d3000 | last live heap MB / persons ever | MB per person ever | peak WS MB | hash s | checkpoint s |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| C2-s900002 | 435ef2b6 | 3000 | 3.80 | 6.5 | 4.0 | 3.1 | 86.5 | 165.9 | 426.8 | 942.7 | 943 / 14153 (day 3000) | 0.067 | 1166 | 112 | 506 |

## Appendix D: productive-planner arm, comparison tables (generated)

Generated by `god-train research-compare --batch out/d28/wp5-p3arm`. All runs used build B4 (code hash `a8f63330`, dead released after 1 day, overlay off). The `p3kept` runs used `--p3 0x3bfccf` (hand-written heuristic switches, not learning).


### Population (living persons)

Alive at the day end; `-` = not reached; min / max / CV over the whole run (daily); extinction day if any.

| run | build (code hash) | preset | seed | days | day 30 | day 60 | day 120 | day 200 | day 300 | day 1000 | day 2000 | day 3000 | min | max | CV | extinct |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| C1-default-s900001 | a8f63330 | C1 | 900001 | 300 | 496 | 748 | 569 | 510 | 442 | - | - | - | 225 | 774 | 0.19 | no |
| C1-p3kept-s900001 | a8f63330 | C1 | 900001 | 300 | 499 | 768 | 690 | 565 | 454 | - | - | - | 225 | 797 | 0.21 | no |
| C1-default-s900002 | a8f63330 | C1 | 900002 | 300 | 580 | 894 | 618 | 480 | 500 | - | - | - | 225 | 917 | 0.25 | no |
| C1-p3kept-s900002 | a8f63330 | C1 | 900002 | 300 | 577 | 904 | 580 | 514 | 488 | - | - | - | 225 | 926 | 0.24 | no |

### Births and deaths per 100 days

From the lineage records; deaths by cause.

| run | days | births | deaths | starvation | wound | disease | old_age | childbirth | exposure | violence | accident |
|---|---|---|---|---|---|---|---|---|---|---|---|
| C1-default-s900001 | 1-100 | 926 | 500 | 28 | 1 | 0 | 462 | 9 | 0 | 0 | 0 |
| C1-default-s900001 | 101-200 | 717 | 858 | 4 | 1 | 1 | 848 | 4 | 0 | 0 | 0 |
| C1-default-s900001 | 201-300 | 689 | 757 | 9 | 0 | 1 | 742 | 5 | 0 | 0 | 0 |
| C1-p3kept-s900001 | 1-100 | 1020 | 500 | 37 | 0 | 1 | 453 | 9 | 0 | 0 | 0 |
| C1-p3kept-s900001 | 101-200 | 822 | 1002 | 13 | 0 | 2 | 979 | 7 | 1 | 0 | 0 |
| C1-p3kept-s900001 | 201-300 | 666 | 777 | 6 | 1 | 2 | 760 | 8 | 0 | 0 | 0 |
| C1-default-s900002 | 1-100 | 1089 | 561 | 9 | 0 | 1 | 541 | 10 | 0 | 0 | 0 |
| C1-default-s900002 | 101-200 | 698 | 971 | 2 | 0 | 0 | 963 | 6 | 0 | 0 | 0 |
| C1-default-s900002 | 201-300 | 714 | 694 | 3 | 0 | 0 | 685 | 6 | 0 | 0 | 0 |
| C1-p3kept-s900002 | 1-100 | 1052 | 565 | 9 | 0 | 0 | 545 | 11 | 0 | 0 | 0 |
| C1-p3kept-s900002 | 101-200 | 706 | 904 | 4 | 0 | 0 | 894 | 6 | 0 | 0 | 0 |
| C1-p3kept-s900002 | 201-300 | 753 | 779 | 4 | 0 | 2 | 770 | 2 | 1 | 0 | 0 |

### Generations and founder lines

A founder line is everyone descended from that founder through either parent (the founder included). Top-k: the k lines with the most living members at the end; share of the living who belong to at least one of them.

| run | deepest generation | lines with a living member | living | top 1 line share | top 5 lines share | top 10 lines share |
|---|---|---|---|---|---|---|
| C1-default-s900001 | 14 | 177/225 | 442 | 40% | 71% | 88% |
| C1-p3kept-s900001 | 14 | 178/225 | 454 | 51% | 69% | 84% |
| C1-default-s900002 | 15 | 193/225 | 500 | 43% | 71% | 71% |
| C1-p3kept-s900002 | 13 | 188/225 | 488 | 45% | 49% | 53% |

### Birth cohorts (50 days)

Founders are cohort `founders`. Survival to adulthood counts those who matured; late cohorts are right-censored (their members are young or still alive at the end), so their shares and lifespans are not comparable with early cohorts.

| run | cohort (birth day) | born | reached adulthood | died | mean lifespan of the dead (days) | mean children |
|---|---|---|---|---|---|---|
| C1-default-s900001 | founders | 225 | 100% | 225 | 68.3 | 3.43 |
| C1-default-s900001 | 0-49 | 507 | 99% | 507 | 70.0 | 1.89 |
| C1-default-s900001 | 50-99 | 419 | 100% | 419 | 70.6 | 1.64 |
| C1-default-s900001 | 100-149 | 343 | 99% | 343 | 70.6 | 2.20 |
| C1-default-s900001 | 150-199 | 374 | 100% | 374 | 70.7 | 2.09 |
| C1-default-s900001 | 200-249 | 401 | 100% | 241 | 70.8 | 1.46 |
| C1-default-s900001 | 250-299 | 288 | 80% | 6 | 15.2 | 0.44 |
| C1-p3kept-s900001 | founders | 225 | 100% | 225 | 68.6 | 3.57 |
| C1-p3kept-s900001 | 0-49 | 507 | 99% | 507 | 69.8 | 2.07 |
| C1-p3kept-s900001 | 50-99 | 513 | 100% | 513 | 70.6 | 1.77 |
| C1-p3kept-s900001 | 100-149 | 426 | 99% | 426 | 70.5 | 1.77 |
| C1-p3kept-s900001 | 150-199 | 396 | 99% | 396 | 70.8 | 1.87 |
| C1-p3kept-s900001 | 200-249 | 344 | 99% | 209 | 70.0 | 1.75 |
| C1-p3kept-s900001 | 250-299 | 322 | 77% | 3 | 8.0 | 0.50 |
| C1-default-s900002 | founders | 225 | 100% | 225 | 70.6 | 4.17 |
| C1-default-s900002 | 0-49 | 616 | 99% | 616 | 70.6 | 1.81 |
| C1-default-s900002 | 50-99 | 473 | 100% | 473 | 70.7 | 1.52 |
| C1-default-s900002 | 100-149 | 357 | 99% | 357 | 70.1 | 1.94 |
| C1-default-s900002 | 150-199 | 341 | 100% | 341 | 70.9 | 1.99 |
| C1-default-s900002 | 200-249 | 352 | 99% | 211 | 70.1 | 1.92 |
| C1-default-s900002 | 250-299 | 362 | 80% | 3 | 23.8 | 0.51 |
| C1-p3kept-s900002 | founders | 225 | 100% | 225 | 70.2 | 4.44 |
| C1-p3kept-s900002 | 0-49 | 607 | 100% | 607 | 70.7 | 1.61 |
| C1-p3kept-s900002 | 50-99 | 445 | 100% | 445 | 70.4 | 1.47 |
| C1-p3kept-s900002 | 100-149 | 332 | 99% | 332 | 70.2 | 2.19 |
| C1-p3kept-s900002 | 150-199 | 374 | 99% | 374 | 70.5 | 2.22 |
| C1-p3kept-s900002 | 200-249 | 416 | 100% | 263 | 70.4 | 1.65 |
| C1-p3kept-s900002 | 250-299 | 337 | 80% | 2 | 15.3 | 0.42 |

### Assigned archetype shares among the living (archetype arms)

The archetype is an ASSIGNED label: every newborn gets a fresh keyed draw (equal thirds), not its parents' archetype. A change in these shares is differential survival and reproduction of the label's holders within a generation, not inheritance.

| run | day | living | hawk | dove | retaliator |
|---|---|---|---|---|---|

### Newborn personality and inherited phenotype (per 50 days)

Means over the persons born in each 50-day block (weighted by the statistics windows). Personality: in the normal arm (C1) the GENETIC+DRAW value (0.6 x inherited trait + 0.4 x keyed draw); in the archetype arms (C2-C6) the ASSIGNED archetype weights, so it only mirrors the draw. Phenotype: INHERITED (from the genome).

| run | personality source | born in days | newborns | pers aggression | pers risk_aversion | pers reciprocity | pers forgiveness | pers sociability | pers trust | pheno fertility | pheno health | pheno lifespan | pheno curiosity |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| C1-default-s900001 | genetic+draw | 1-50 | 507 | 213.7 | 789.8 | 216.5 | 212.7 | 215.8 | 214.5 | 573.7 | 564.0 | 570.7 | 996.7 |
| C1-default-s900001 | genetic+draw | 51-100 | 419 | 207.5 | 787.1 | 212.3 | 207.8 | 210.8 | 228.9 | 570.2 | 556.1 | 564.5 | 1005.1 |
| C1-default-s900001 | genetic+draw | 101-150 | 343 | 210.8 | 783.4 | 211.2 | 215.9 | 207.4 | 211.1 | 558.3 | 550.6 | 561.4 | 1003.1 |
| C1-default-s900001 | genetic+draw | 151-200 | 374 | 194.1 | 792.1 | 211.1 | 218.5 | 214.2 | 200.1 | 572.3 | 546.6 | 555.4 | 997.9 |
| C1-default-s900001 | genetic+draw | 201-250 | 401 | 203.2 | 787.8 | 208.1 | 208.4 | 210.4 | 198.4 | 577.1 | 550.7 | 561.3 | 1008.3 |
| C1-default-s900001 | genetic+draw | 251-300 | 288 | 207.1 | 789.1 | 221.5 | 220.5 | 209.6 | 198.4 | 581.6 | 542.4 | 560.7 | 1001.8 |
| C1-p3kept-s900001 | genetic+draw | 1-50 | 507 | 213.5 | 790.5 | 216.4 | 212.0 | 215.3 | 214.2 | 567.9 | 564.2 | 587.4 | 997.2 |
| C1-p3kept-s900001 | genetic+draw | 51-100 | 513 | 207.6 | 784.3 | 211.0 | 206.6 | 207.3 | 220.3 | 574.3 | 556.9 | 593.7 | 1004.2 |
| C1-p3kept-s900001 | genetic+draw | 101-150 | 426 | 203.7 | 787.7 | 213.6 | 216.5 | 211.5 | 204.9 | 563.1 | 550.7 | 591.0 | 1002.1 |
| C1-p3kept-s900001 | genetic+draw | 151-200 | 396 | 193.8 | 793.3 | 211.2 | 221.2 | 209.5 | 213.1 | 555.9 | 556.4 | 595.4 | 994.7 |
| C1-p3kept-s900001 | genetic+draw | 201-250 | 344 | 208.8 | 794.9 | 222.0 | 201.1 | 206.1 | 196.3 | 567.3 | 558.8 | 601.4 | 987.1 |
| C1-p3kept-s900001 | genetic+draw | 251-300 | 322 | 210.2 | 786.5 | 208.6 | 214.2 | 217.7 | 202.9 | 572.2 | 557.6 | 597.6 | 991.1 |
| C1-default-s900002 | genetic+draw | 1-50 | 616 | 213.9 | 785.1 | 207.2 | 210.8 | 213.4 | 217.2 | 576.4 | 573.3 | 573.8 | 989.1 |
| C1-default-s900002 | genetic+draw | 51-100 | 473 | 207.5 | 785.1 | 212.7 | 212.3 | 203.3 | 210.4 | 571.1 | 564.3 | 566.7 | 980.7 |
| C1-default-s900002 | genetic+draw | 101-150 | 357 | 215.7 | 786.7 | 210.8 | 215.6 | 216.2 | 210.9 | 572.7 | 567.6 | 560.8 | 981.8 |
| C1-default-s900002 | genetic+draw | 151-200 | 341 | 214.3 | 791.7 | 213.7 | 218.0 | 214.0 | 209.6 | 572.4 | 563.0 | 573.9 | 986.2 |
| C1-default-s900002 | genetic+draw | 201-250 | 352 | 191.7 | 797.1 | 203.6 | 200.7 | 213.3 | 221.5 | 578.4 | 560.1 | 569.2 | 983.9 |
| C1-default-s900002 | genetic+draw | 251-300 | 362 | 196.5 | 797.9 | 208.8 | 215.7 | 204.0 | 217.2 | 575.6 | 556.1 | 567.4 | 974.8 |
| C1-p3kept-s900002 | genetic+draw | 1-50 | 607 | 214.5 | 785.5 | 207.1 | 211.6 | 213.4 | 216.8 | 574.8 | 566.9 | 566.7 | 986.4 |
| C1-p3kept-s900002 | genetic+draw | 51-100 | 445 | 208.1 | 790.4 | 213.7 | 212.8 | 205.3 | 209.4 | 570.5 | 567.7 | 561.5 | 978.1 |
| C1-p3kept-s900002 | genetic+draw | 101-150 | 332 | 215.6 | 789.3 | 207.4 | 219.6 | 211.3 | 207.9 | 573.5 | 572.2 | 568.3 | 987.9 |
| C1-p3kept-s900002 | genetic+draw | 151-200 | 374 | 214.4 | 787.9 | 213.4 | 211.8 | 215.8 | 206.9 | 560.7 | 564.2 | 571.2 | 996.8 |
| C1-p3kept-s900002 | genetic+draw | 201-250 | 416 | 194.7 | 796.4 | 209.4 | 207.5 | 213.8 | 220.9 | 564.9 | 561.7 | 561.7 | 1004.3 |
| C1-p3kept-s900002 | genetic+draw | 251-300 | 337 | 198.9 | 798.1 | 207.8 | 214.4 | 202.4 | 217.6 | 559.6 | 569.4 | 574.7 | 994.8 |

### Observed strategy by assigned archetype

OBSERVED class from what each person did over their life (D27 classifier, arbitrary thresholds), for every closed record (deaths and the living at the end). `none` = normal arm (no archetype assigned).

| run | assigned archetype | persons | aggressive | cooperative | productive | subsistence |
|---|---|---|---|---|---|---|
| C1-default-s900001 | none | 2557 | 0% | 88% | 1% | 11% |
| C1-p3kept-s900001 | none | 2733 | 0% | 87% | 1% | 12% |
| C1-default-s900002 | none | 2726 | 0% | 87% | 1% | 12% |
| C1-p3kept-s900002 | none | 2736 | 0% | 86% | 1% | 13% |

### Crafted units per living person per 10 days, by ware class

Units Produced with reason Crafted (butchering and cooking included), per 100 days, divided by the living person-days of the statistics windows. Class from catalogue fields: food (nutrition), tools_weapons (tool multipliers or strike attack), wearables (defence), materials_goods (the rest).

| run | days | food | tools_weapons | wearables | materials_goods |
|---|---|---|---|---|---|
| C1-default-s900001 | 1-100 | 0.10 | 0.01 | 0.00 | 0.13 |
| C1-default-s900001 | 101-200 | 0.00 | 0.00 | 0.00 | 0.05 |
| C1-default-s900001 | 201-300 | 0.00 | 0.00 | 0.00 | 0.02 |
| C1-p3kept-s900001 | 1-100 | 0.05 | 0.01 | 0.00 | 0.11 |
| C1-p3kept-s900001 | 101-200 | 0.01 | 0.00 | 0.00 | 0.04 |
| C1-p3kept-s900001 | 201-300 | 0.02 | 0.00 | 0.00 | 0.03 |
| C1-default-s900002 | 1-100 | 0.05 | 0.00 | 0.00 | 0.05 |
| C1-default-s900002 | 101-200 | 0.00 | 0.00 | 0.00 | 0.02 |
| C1-default-s900002 | 201-300 | 0.00 | 0.00 | 0.00 | 0.02 |
| C1-p3kept-s900002 | 1-100 | 0.04 | 0.00 | 0.00 | 0.03 |
| C1-p3kept-s900002 | 101-200 | 0.00 | 0.00 | 0.00 | 0.03 |
| C1-p3kept-s900002 | 201-300 | 0.00 | 0.00 | 0.00 | 0.02 |

### Territory

HQs (completed), roads and buildings at the statistics row of each day.

| run | day | HQs | HQ sites | roads | buildings | sites |
|---|---|---|---|---|---|---|
| C1-default-s900001 | 30 | 15 | 0 | 24 | 329 | 45 |
| C1-default-s900001 | 120 | 15 | 0 | 27 | 356 | 47 |
| C1-default-s900001 | 300 | 15 | 0 | 27 | 357 | 50 |
| C1-p3kept-s900001 | 30 | 15 | 0 | 25 | 317 | 39 |
| C1-p3kept-s900001 | 120 | 15 | 0 | 26 | 357 | 37 |
| C1-p3kept-s900001 | 300 | 15 | 0 | 26 | 361 | 34 |
| C1-default-s900002 | 30 | 15 | 0 | 24 | 313 | 26 |
| C1-default-s900002 | 120 | 15 | 0 | 24 | 338 | 30 |
| C1-default-s900002 | 300 | 15 | 0 | 24 | 352 | 29 |
| C1-p3kept-s900002 | 30 | 15 | 0 | 24 | 319 | 26 |
| C1-p3kept-s900002 | 120 | 15 | 0 | 25 | 335 | 27 |
| C1-p3kept-s900002 | 300 | 15 | 0 | 25 | 337 | 29 |

### Knowledge learned during life, by source

LIFETIME LEARNING (recipes, designs, interactions acquired by the living over the run): own discovery, observed, taught, told; kin = parent, child or sibling. Taught and told by kin are cultural transmission inside the family; neither is genetic.

| run | acquisitions | own | observed | taught | told | taught by kin (of taught) | told by kin (of told) |
|---|---|---|---|---|---|---|---|
| C1-default-s900001 | 53335 | 3% | 12% | 7% | 78% | 10% | 19% |
| C1-p3kept-s900001 | 52800 | 3% | 13% | 7% | 76% | 10% | 18% |
| C1-default-s900002 | 59139 | 2% | 10% | 7% | 81% | 10% | 18% |
| C1-p3kept-s900002 | 64271 | 2% | 9% | 5% | 84% | 12% | 17% |

### Resources

Finite forage (scarcity arm only: stock / cap summed over finite places), raw nodes (stock / cap, taken ever), ground lots and stored units (bins), at chosen days. Spoilage is in the Phase 3 table when the observer was on.

| run | day | finite forage stock/cap | raw node stock/cap | raw taken ever | ground lots | ground units | bins | bin units |
|---|---|---|---|---|---|---|---|---|
| C1-default-s900001 | 30 | infinite | 2735/2782 | 20 | 807 | 1512 | 572 | 1298 |
| C1-default-s900001 | 120 | infinite | 2782/2782 | 20 | 1349 | 2672 | 617 | 1895 |
| C1-default-s900001 | 300 | infinite | 2782/2782 | 20 | 1662 | 2999 | 621 | 2145 |
| C1-p3kept-s900001 | 30 | infinite | 2751/2782 | 8 | 797 | 1408 | 541 | 1115 |
| C1-p3kept-s900001 | 120 | infinite | 2782/2782 | 8 | 1352 | 2808 | 601 | 1995 |
| C1-p3kept-s900001 | 300 | infinite | 2782/2782 | 12 | 1526 | 2696 | 602 | 2139 |
| C1-default-s900002 | 30 | infinite | 2792/2814 | 0 | 731 | 1463 | 522 | 1198 |
| C1-default-s900002 | 120 | infinite | 2814/2814 | 0 | 1170 | 2288 | 563 | 1837 |
| C1-default-s900002 | 300 | infinite | 2814/2814 | 0 | 1166 | 2269 | 578 | 1942 |
| C1-p3kept-s900002 | 30 | infinite | 2793/2814 | 0 | 663 | 1359 | 535 | 1272 |
| C1-p3kept-s900002 | 120 | infinite | 2814/2814 | 0 | 1031 | 2124 | 557 | 1730 |
| C1-p3kept-s900002 | 300 | infinite | 2814/2814 | 0 | 1227 | 2271 | 561 | 1832 |

### Kinds of goods made

Distinct wares crafted at least once in each 100 days, and the total units.

| run | days | kinds | units | top wares |
|---|---|---|---|---|
| C1-default-s900001 | 1-100 | 22 | 1407 | Meat:264 RawMeat:250 Ration:168 Toy:161 CookedFish:150 |
| C1-default-s900001 | 101-200 | 11 | 259 | Toy:103 ToyCart:52 RawMeat:40 Plank:22 Hide:20 |
| C1-default-s900001 | 201-300 | 7 | 106 | Toy:51 ToyCart:30 Plank:10 CarvedOrnament:8 Axe:4 |
| C1-p3kept-s900001 | 1-100 | 23 | 992 | Toy:150 Wheat:133 CookedFish:132 Meat:114 RawMeat:109 |
| C1-p3kept-s900001 | 101-200 | 10 | 343 | Toy:134 Meat:90 ToyCart:30 RawMeat:28 Wheat:24 |
| C1-p3kept-s900001 | 201-300 | 7 | 282 | Meat:90 Toy:79 RawMeat:42 CookedFish:24 Hide:21 |
| C1-default-s900002 | 1-100 | 24 | 659 | CookedFish:174 Ration:114 Toy:91 RawMeat:81 ToyCart:42 |
| C1-default-s900002 | 101-200 | 8 | 117 | Toy:51 ToyCart:30 Plank:18 CarvedOrnament:11 StrategyBoard:3 |
| C1-default-s900002 | 201-300 | 4 | 86 | Toy:43 ToyCart:36 Plank:4 CarvedOrnament:3 |
| C1-p3kept-s900002 | 1-100 | 23 | 544 | CookedFish:234 Toy:93 Ration:60 ToyCart:48 Wheat:20 |
| C1-p3kept-s900002 | 101-200 | 8 | 162 | Toy:72 ToyCart:50 Meat:24 RawMeat:6 Hide:3 |
| C1-p3kept-s900002 | 201-300 | 6 | 134 | Toy:59 ToyCart:50 CookedFish:12 Plank:6 CarvedOrnament:5 |

### Food, tools and crops (Phase 3 observer)

Cumulative to the day: nutrition produced by foraging vs crafted (made) food and the made share; nutrition per food-work tick; tool uses and units worn out; crops planted and harvested; spoiled units.

| run | day | nutrition forage | nutrition made | made share | nutrition per food-work tick (permille) | tool uses | tools worn out | crops planted | crops harvested | spoiled units |
|---|---|---|---|---|---|---|---|---|---|---|
| C1-default-s900001 | 30 | 5246000 | 186900 | 3% | 1948 | 240 | 0 | 19 | 11 | 1594 |
| C1-default-s900001 | 120 | 36221750 | 262800 | 1% | 1860 | 360 | 0 | 19 | 11 | 10556 |
| C1-default-s900001 | 300 | 86178290 | 262800 | 0% | 1838 | 369 | 0 | 19 | 11 | 27670 |
| C1-p3kept-s900001 | 30 | 5285940 | 100800 | 2% | 1942 | 325 | 0 | 24 | 17 | 1656 |
| C1-p3kept-s900001 | 120 | 38374930 | 149100 | 0% | 1857 | 560 | 0 | 65 | 58 | 9622 |
| C1-p3kept-s900001 | 300 | 91502790 | 212700 | 0% | 1811 | 560 | 0 | 67 | 60 | 27584 |
| C1-default-s900002 | 30 | 5973310 | 128700 | 2% | 2120 | 57 | 0 | 16 | 14 | 1754 |
| C1-default-s900002 | 120 | 42636170 | 142800 | 0% | 2087 | 62 | 0 | 16 | 14 | 11141 |
| C1-default-s900002 | 300 | 92190910 | 142800 | 0% | 2116 | 62 | 0 | 16 | 14 | 26835 |
| C1-p3kept-s900002 | 30 | 5946370 | 117900 | 2% | 2187 | 32 | 0 | 8 | 6 | 1741 |
| C1-p3kept-s900002 | 120 | 42380450 | 137100 | 0% | 2094 | 36 | 0 | 9 | 7 | 12668 |
| C1-p3kept-s900002 | 300 | 93981590 | 141900 | 0% | 2115 | 47 | 0 | 9 | 7 | 32083 |

### Cost: memory and time

Wall time is indicative (shared machine). s/day = mean wall seconds per sim day over the first, middle and last third of the run (memory.csv). Live heap after a full GC on the days sampled (--live-every); heap per person ever = live heap / persons ever at the last sample. Hash and checkpoint seconds are totals.

| run | build (code hash) | days | wall h | s/day early | s/day middle | s/day late | live heap MB d100 | d300 | d1000 | d3000 | last live heap MB / persons ever | MB per person ever | peak WS MB | hash s | checkpoint s |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| C1-default-s900001 | a8f63330 | 300 | 0.57 | 7.7 | 6.4 | 6.3 | 68.1 | 54.5 | - | - | 55 / 2557 (day 300) | 0.021 | 196 | 1 | 9 |
| C1-p3kept-s900001 | a8f63330 | 300 | 0.64 | 8.5 | 8.2 | 6.3 | 74.2 | 56.4 | - | - | 56 / 2733 (day 300) | 0.021 | 205 | 1 | 9 |
| C1-default-s900002 | a8f63330 | 300 | 0.56 | 8.6 | 6.2 | 5.4 | 75.2 | 57.8 | - | - | 58 / 2726 (day 300) | 0.021 | 209 | 1 | 9 |
| C1-p3kept-s900002 | a8f63330 | 300 | 0.58 | 8.8 | 5.9 | 6.2 | 72.4 | 57.5 | - | - | 58 / 2736 (day 300) | 0.021 | 205 | 1 | 9 |
