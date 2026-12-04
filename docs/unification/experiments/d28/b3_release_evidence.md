## developed3
- live hash: 300 of 300 day ends equal (on 300 days, off 300 days); full state hashes differ on 300 days
- events_daily.csv: byte-identical (03eb72d5bcb135dd, 319897 bytes)
- stats.csv: byte-identical (2ac40c28912c373f, 17649 bytes)
- stats_long.csv: byte-identical (7ba3e660215e5ba1, 214354 bytes)
- lineage.jsonl: byte-identical (37c7ba3f4e05d422, 2748149 bytes)
- population_daily.csv: byte-identical (2a866ef6bd91e4eb, 6694 bytes)
- reproduction: 2332 births in the run, 51 with a parent released before the birth, 1659 more with a released grandparent; 2115 deaths (D records)

| day | run | alive | Npc rows | minds | heap MB | live heap MB | checkpoint gz MB | checkpoint JSON M chars | state hash ms | s/day (10-day mean) |
|---|---|---|---|---|---|---|---|---|---|---|
| 100 | release+no overlay | 651 | 1151 | 664 | 62.1 | 62.0 | 8.27 | 231.8 | 79.3 | 7.57 |
| 100 | old (--release-dead 0 --overlay 1) | 651 | 1151 | 1146 | 97.4 | 97.4 | 14.78 | 395.2 | 149.6 | 8.06 |
| 200 | release+no overlay | 510 | 1868 | 517 | 58.1 | 58.0 | 7.10 | 184.2 | 67.2 | 5.70 |
| 200 | old (--release-dead 0 --overlay 1) | 510 | 1868 | 1860 | 146.8 | 146.7 | 23.19 | 635.8 | 217.5 | 5.12 |
| 300 | release+no overlay | 442 | 2557 | 449 | 54.7 | 54.7 | 7.03 | 164.0 | 75.7 | 6.86 |
| 300 | old (--release-dead 0 --overlay 1) | 442 | 2557 | 2547 | 190.0 | 190.0 | 31.54 | 868.7 | 308.4 | 7.42 |

## wilderness
- live hash: 300 of 300 day ends equal (on 300 days, off 300 days); full state hashes differ on 300 days
- events_daily.csv: byte-identical (bac514b31c7c0431, 283766 bytes)
- stats.csv: byte-identical (15f82b2dcf75c46e, 17262 bytes)
- stats_long.csv: byte-identical (7f214d7671a7cc85, 217422 bytes)
- lineage.jsonl: byte-identical (83fa6937db00c029, 1824455 bytes)
- population_daily.csv: byte-identical (0d20921732f07377, 6472 bytes)
- reproduction: 1260 births in the run, 37 with a parent released before the birth, 897 more with a released grandparent; 1427 deaths (D records)

| day | run | alive | Npc rows | minds | heap MB | live heap MB | checkpoint gz MB | checkpoint JSON M chars | state hash ms | s/day (10-day mean) |
|---|---|---|---|---|---|---|---|---|---|---|
| 100 | release+no overlay | 223 | 857 | 227 | 30.4 | 30.3 | 3.05 | 80.6 | 32.1 | 2.03 |
| 100 | old (--release-dead 0 --overlay 1) | 223 | 857 | 855 | 80.6 | 80.6 | 10.61 | 291.0 | 125.9 | 2.88 |
| 200 | release+no overlay | 337 | 1303 | 339 | 46.9 | 46.9 | 4.77 | 121.5 | 51.9 | 3.11 |
| 200 | old (--release-dead 0 --overlay 1) | 337 | 1303 | 1297 | 120.2 | 120.2 | 16.07 | 442.1 | 185.4 | 4.89 |
| 300 | release+no overlay | 283 | 1710 | 286 | 43.5 | 43.5 | 4.52 | 105.0 | 45.0 | 2.39 |
| 300 | old (--release-dead 0 --overlay 1) | 283 | 1710 | 1703 | 148.8 | 148.8 | 20.95 | 579.5 | 239.8 | 4.30 |

## C3
- live hash: 300 of 300 day ends equal (on 300 days, off 300 days); full state hashes differ on 300 days
- events_daily.csv: byte-identical (f5c894536859e8a2, 251453 bytes)
- stats.csv: byte-identical (dae9a8d34f38f037, 17050 bytes)
- stats_long.csv: byte-identical (3996be6675830145, 74843 bytes)
- lineage.jsonl: byte-identical (d99cbc722e3758d1, 662778 bytes)
- population_daily.csv: byte-identical (6c23f75fe457409a, 5533 bytes)
- reproduction: 391 births in the run, 9 with a parent released before the birth, 277 more with a released grandparent; 537 deaths (D records)

| day | run | alive | Npc rows | minds | heap MB | live heap MB | checkpoint gz MB | checkpoint JSON M chars | state hash ms | s/day (10-day mean) |
|---|---|---|---|---|---|---|---|---|---|---|
| 100 | release+no overlay | 66 | 361 | 68 | 18.5 | 18.5 | 1.25 | 26.2 | 15.6 | 0.94 |
| 100 | old (--release-dead 0 --overlay 1) | 66 | 361 | 361 | 38.7 | 38.7 | 4.68 | 124.5 | 53.7 | 1.16 |
| 200 | release+no overlay | 72 | 486 | 73 | 25.4 | 25.4 | 1.41 | 28.4 | 16.3 | 1.03 |
| 200 | old (--release-dead 0 --overlay 1) | 72 | 486 | 486 | 55.2 | 55.2 | 6.48 | 167.8 | 73.7 | 1.18 |
| 300 | release+no overlay | 79 | 616 | 82 | 26.5 | 26.5 | 1.67 | 32.1 | 20.5 | 1.63 |
| 300 | old (--release-dead 0 --overlay 1) | 79 | 616 | 615 | 65.7 | 65.6 | 8.36 | 212.6 | 96.2 | 1.33 |

