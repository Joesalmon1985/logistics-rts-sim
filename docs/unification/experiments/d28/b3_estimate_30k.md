> **Superseded (4 Dec):** these figures were measured on a loaded machine (the long-run batch was running). The idle-machine
> figures are in `a6_estimate_30k.csv` and in "Final idle-machine benchmark (A6)" of `D28_PERF_OPTIMISATION.md`
> (8 / 44 / 57 / 111 h of sim time at 72 / 450 / 600 / 1,200 living).

# 30,000-day estimates (research configuration: --release-dead 1 --overlay 0)

Per tombstone (released dead person), from the h72pad runs: 6.5e-08 s/day, 0.00173 MB heap, 0.00799 ms state hash, 3398 save characters.
Assumptions: a steady living population L, lifespan 60 days (E = L x days / 60 ever lived), checkpoint gz ratio 0.045, one core, an idle machine.

| living L | s/day (living) | ever lived E at day 30,000 | wall time (hours) | heap at day 30,000 (GB) | state hash at day 30,000 (s) | checkpoint at day 30,000 (MB gz) |
|---|---|---|---|---|---|---|
| 72 (bench mean 78) | 1.52 | 38850 | 13 | 0.1 | 0.3 | 7 |
| 450 (bench mean 451) | 8.73 | 225450 | 73 | 0.4 | 1.9 | 40 |
| 600 (bench mean 600) | 8.66 | 300000 | 72 | 0.6 | 2.5 | 52 |
| 1200 (bench mean 1200) | 21.48 | 600000 | 179 | 1.1 | 5.1 | 105 |
