# D19 WP2: developed starts (1 Dec 2026)

Checklist D19-2 (owner D19.1, D19.14; rulings R106, R107). Every number comes from the heuristic reference brain. This is mechanical/reference evidence, nothing learned. The raw JSON stays local in `out/wp2/` and `LocalData/d19/`, both gitignored.

## Option

`--scenario dev:N[,prim:M]` works for both `god-train heuristic` and `god-train trace` through the shared run spec (`HeuristicRun.FromArgs`).
- Factions 0..N-1 are developed and N..N+M-1 are primitive; N+M is at most 6.
- With no option, the run is today's wilderness. The pin `6e77f230fca02912` is unchanged.

**The sim seam (default-neutral):** `GameSetup.StartNpcsByFaction`, null by default and omitted from the JSON when null, is read by `PopulationModule.StartGame`.

**The builder** (`DotNet/God.Train/Scenario/`) runs after `GodSim.Create` and before tick 0.
- **Corners:** settlement corners are land corners with the corner node and its flag node on land. Each needs at least 2 resources (productive land hexes; sea counts as one, for fish), at least 8 legal sites within the settlement radius 6, and must be off any primitive HQ corner and its neighbours.
- **Search:** a depth-first search over factions picks N connected groups of 5 (links of corner distance 2) under the distance rule. It has pruning and a budget of 200k. It tries mixed corners first, then each colour class of the bipartite corner graph.
- **Buildings per settlement:**
  - BLD-001 hall on the free node nearest the corner;
  - 2 matching collection shelters per productive hex, nearest the hall, preferring raw nodes no other shelter serves. A water point on the chosen node is cleared: salt or wetland fresh, as `GuaranteeShelterSites` does;
  - a BLD-054 hearth;
  - one each of 055/004/058/059/038, assigned per faction by the exact best permutation of local recipe inputs;
  - one duplicate of the best-affinity processor;
  - BLD-008 dwellings up to 15 buildings.
- **Every placement** passes `Sites.SiteStatus` and goes through `Buildings.Create`: founder 0, empty bins, `Owner.None`.
- **Founders:** each developed faction has 75. They are taken in id order, 15 per settlement, and moved to within 3 nodes of their hall. They keep the usual endowment and the heuristic knowledge grant (all designs and recipes).
- **What the scenario does not add:** faction stock, work assignments or production orders.
- **Observer:** developed halls are the settlement observer's home settlements (observer only).

**Deviation from the design study:** the candidate room minimum is **8, not 15**. With 15, coastal corners (every coast node is a salt water point) leave only about 47 candidates and dev:6 did not fit. With 8, there are 58-65 candidates and every seed fits. The search score favours room (+room/3), so the median room is 25-28 sites. The settlements below 15 sites are coastal or wetland. They still hold 12-15 buildings because their extractors stand outside the radius.

## scenario-check (`god-train scenario-check --seeds 900001-900020 --factions 1,2,3,6`, 6.7 s)

| developed factions | fits | placed | raw coverage of 6 (factions: 6/5/4/3) | inter-faction corner distance min | shared hexes per faction (mean) | resources per settlement (2/3) | room min/median/max | rooms >= 15 | extractor-hall distance mean/max | buildings min |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 20/20 | 100/100 | 13/7/0/0 | - | 0 | 34/66 | 9/27/41 | 76% | 6.0/17 | 15 |
| 2 | 20/20 | 200/200 | 22/16/2/0 | 2 | 1.6 | 70/130 | 9/28/41 | 81% | 6.0/17 | 15 |
| 3 | 20/20 | 300/300 | 30/28/2/0 | 2 | 3.2 | 100/200 | 9/28/41 | 79% | 6.2/18 | 14 |
| 6 | 20/20 | 600/600 | 47/59/12/2 | 2 | 5.6 | 217/383 | 9/25/41 | 75% | 6.1/19 | 12 |

- Every developed faction holds the hearth and the five processors, and every site is legal.
- The search needs the class-1 fallback on 5 of 20 dev:6 seeds. Extra checks also fit: dev:6 on 900021-900100 (80/80) and 500001-500008 (8/8); dev:3,prim:1, dev:5,prim:1 and dev:3,prim:3 on 900001-900020 (20/20 each).
- The fresh-water distance from the hall at the start has a median of 7-9 and a maximum of 23.

dev:6 per seed. Raw coverage is per faction. Shared hexes are summed over factions.

| seed | placed | candidates | search | coverage | intra max | inter min | shared | room | extractor max | buildings min |
|---|---|---|---|---|---|---|---|---|---|---|
| 900001 | 30/30 | 59 | class1 | 656556 | 8 | 2 | 37 | 9-37 | 17 | 15 |
| 900002 | 30/30 | 65 | mixed | 546446 | 8 | 2 | 38 | 9-37 | 14 | 15 |
| 900003 | 30/30 | 63 | mixed | 565554 | 6 | 2 | 28 | 9-37 | 17 | 14 |
| 900004 | 30/30 | 63 | mixed | 665655 | 8 | 2 | 34 | 9-37 | 18 | 15 |
| 900005 | 30/30 | 61 | class1 | 655555 | 8 | 2 | 36 | 9-41 | 14 | 15 |
| 900006 | 30/30 | 64 | mixed | 655555 | 6 | 2 | 37 | 10-37 | 18 | 15 |
| 900007 | 30/30 | 63 | mixed | 656663 | 8 | 2 | 25 | 9-37 | 18 | 12 |
| 900008 | 30/30 | 63 | mixed | 665545 | 8 | 2 | 24 | 10-37 | 15 | 15 |
| 900009 | 30/30 | 60 | mixed | 665555 | 8 | 2 | 33 | 9-37 | 16 | 15 |
| 900010 | 30/30 | 64 | mixed | 645666 | 6 | 2 | 36 | 9-37 | 17 | 14 |
| 900011 | 30/30 | 61 | mixed | 556654 | 8 | 2 | 30 | 9-37 | 16 | 15 |
| 900012 | 30/30 | 64 | mixed | 555554 | 6 | 2 | 30 | 10-37 | 17 | 15 |
| 900013 | 30/30 | 62 | mixed | 555655 | 8 | 2 | 37 | 10-41 | 17 | 15 |
| 900014 | 30/30 | 61 | class1 | 665436 | 6 | 2 | 38 | 9-39 | 16 | 14 |
| 900015 | 30/30 | 61 | mixed | 556565 | 6 | 2 | 35 | 10-37 | 15 | 15 |
| 900016 | 30/30 | 60 | mixed | 656565 | 8 | 2 | 40 | 10-37 | 14 | 15 |
| 900017 | 30/30 | 58 | class1 | 665645 | 6 | 2 | 33 | 9-37 | 19 | 15 |
| 900018 | 30/30 | 61 | mixed | 656545 | 8 | 2 | 35 | 9-37 | 14 | 15 |
| 900019 | 30/30 | 63 | mixed | 556665 | 8 | 2 | 30 | 9-37 | 15 | 15 |
| 900020 | 30/30 | 60 | class1 | 666664 | 8 | 2 | 37 | 9-37 | 19 | 15 |

## Runs

**dev:3, 30 days, 900001-900004** (`--needmask FFF`, 4 workers, 2 min 47 s; each seed about 155-166 s of one core). The repeat gives the same 4 hashes, so the run is deterministic. Seed 900001 ends at `1d55fb1d40ad426a`.

| seed | start | alive d30 | founders alive | births | settlements with >= 3 asleep d30 | persons present per settlement |
|---|---|---|---|---|---|---|
| 900001 | 225 | 567 | 221 | 351 | 11/15 | 43 23 23 5 0 30 51 0 52 10 0 0 14 6 30 |
| 900002 | 225 | 591 | 216 | 376 | 11/15 | 39 4 27 9 18 47 15 48 0 3 8 4 49 25 36 |
| 900003 | 225 | 553 | 219 | 339 | 13/15 | 45 34 25 1 22 71 1 14 27 13 10 5 25 6 26 |
| 900004 | 225 | 574 | 221 | 359 | 12/15 | 6 3 33 2 12 15 39 11 12 5 21 5 10 70 23 |

**Alive and occupied.** Alive at d30 is far above 90% of the start, and 97.6% of founders survive.
- 47-56 of 60 settlements have at least 3 asleep at d30. Settlements with nobody present: 900001 four, 900002 one, 900004 none.
- People drift to the larger and better-watered settlements of their faction. **Not met: "every settlement occupied at d30".** A well or a fresh-water preference in corner choice are candidate fixes (not done).

**Made / used, 4 seeds, by ware:**

| ware | made | used |
|---|---|---|
| Plank | 734 | 431 |
| Toy | 301 | 805 |
| CookedFish | 263 | 512 |
| RawMeat | 176 | 64 |
| Hide | 88 | 0 |
| Meat | 64 | 128 |
| StoneHammer | 65 | 437 |
| CarvedOrnament | 61 | 254 |
| Stool | 77 | - |
| StorageChest | 25 | - |
| Bedding | 16 | 2058 |
| Bench | 18 | - |
| Axe | 14 | 5 |
| Bed | 1 | 61 |

Used counts uses, not units, so Bedding is counted once per use. Sheep led: 88.

**Building use (uses; Use:Full refusals at submission; never used / count):**
- hall: 12271; 2; 1/60
- BLD-008 dwellings: 22635; 0; 27/373
- BLD-054 hearth: 4552; 12; 10/76
- BLD-055 carpenter: 2908; 0; 6/69
- BLD-004 hunter's hut: 376; 0; 13/36
- **BLD-058 sheep pen, BLD-059 tannery and BLD-038 weaving mill: 0 uses.** The wool, leather and cloth chains are idle: hides accumulate (88 made, 0 used). This is the D19.2 blocker for WP3.
- Use:Full at the extractors: stone 3307, log 1185, hay 255, clay 221, fish 150.

**Goods moved** (units; EvidenceObserver):

| | between settlements | between tribes |
|---|---|---|
| acquired | 2260 | 1438 |
| deposited | 1108 | 371 |
| handed over | 35 | 44 |
| used | 5482 | 1118 |

**dev:6, 10 days, 900001** (1 worker, 81 s): 450 → 620 alive, 446 founders alive, 22/30 settlements with >= 3 asleep, made 419, used 340.

**dev:3,prim:3, 10 days, 900001** (1 worker, 42 s): 261 (225 + 36) → 365 alive, 261 founders alive, 7/15 developed settlements with >= 3 asleep, made 278, used 209.

**Trace** (`trace --scenario dev:3 --seed 900001 --days 30 --brain heuristic --mask 0xFFF --every 20 --compact 1 --max-mb 40 --js`, 2 min 55 s, 26 MB): final hash `1d55fb1d40ad426a`, equal to the runner. `meta.scenario` holds the build report and `meta.spec.scenario` the option. It has not been opened in the viewer.

## WP3 stock-aware economy

Commit 0b10d6f (D19-3). Every mechanism is a heuristic-brain option, off by default, so the unified default pin `6e77f230fca02912` is unchanged. `--econ 1` turns on (a) stock- and room-aware collection, (c) output-bin flow and (d) the siting and site-labour memo; `--preserve 1` turns on (b). Paired runs use the same seeds, flag off vs on (`out/wp3/*.json`); the off arms reproduce the WP2 hashes (dev:3 900001 `1d55fb1d40ad426a`).

**Observer first.** Use:Full split by effect and design (off arms, `stack["Use:Full:..."]`):
- dev:3: Labour 45,872 (82%), CollectRaw 4,849, Deposit BLD-006 3,307 / BLD-005 1,185 / BLD-053 255 / BLD-051 221 / BLD-002 150.
- W: Labour 6,847, CollectRaw 6,313, Deposit BLD-006 2,875 / BLD-005 1,887 / BLD-053 431.

The earlier reading ("Use:Full is mostly deposits into full shelters") was wrong for dev:3. Most refusals there are labour on sites whose labour is complete and whose materials are missing. Each new goal-stack frame laboured once more. The memo in (d) now covers this.

| metric | dev:3 off | dev:3 on | W off | W on | P off | P on | target |
|---|---|---|---|---|---|---|---|
| fish spoiled / collected | 87.5% (2893/3307) | 79.6% (1469/1846) | 86.3% | 68.2% | 84.7% | 63.2% | <= 40%: **not met** |
| Use:Full | 56,045 | 8,609 (-85%) | 18,760 | 9,535 (-49%) | 18,190 | 9,602 (-47%) | -50%: met on dev:3, W/P just short |
| benches_left_full | 2,076 | 1,984 (-4%) | 1,948 | 1,646 (-15%) | 1,975 | 1,132 (-43%) | -50%: **not met** |
| hides in output bins at end | 48 | 10 | 92 | 1 | 69 | 4 | no pile-up: met (hides are still never used) |
| siting "searching" findings | 587,378 | 15,274 (-97%) | 343,944 | 13,142 (-96%) | 372,299 | 14,019 (-96%) | -80%: met |
| stored food / meals eaten | 0.22% | 0.26% | 0.41% | 0.43% | 2.2% | 2.7% | >= 5% under P: **not met** ((b) not run) |
| alive at end | 2,285 | 2,261 (-1.1%) | 1,536 | 1,520 (-1.0%) | 1,538 | 1,539 | not below -3%: met |
| distinct made-and-used per seed | 10 9 7 8 | 9 7 7 8 | 8 7 7 8 9 8 6 9 | 8 8 4 7 9 8 7 7 | 7 5 7 9 8 8 6 6 | 7 4 6 7 9 7 7 7 | not lower: **not met** (sums 34/31, 62/58, 56/54) |

**Use:Full that remains (on).**
- CollectRaw refused because the shelter near the source is full: about 3.8-4.9k.
- Deposits into full BLD-006/BLD-005: 1.7-2.2k. These are first refusals per person; each person learns only from its own refusals.

**Fish.** Collection for storage falls by 44-73%, and the fixture shows no fish collected to rot. Most fish still collected is fetched by make stacks (obtain frames) and by Collect goals already begun. A collection unit is larger than one recipe's need, so the surplus spoils in a day (FishSpoilDays = 1).

**Output bins.** The output-bin clearing (`wp3_out_bins_cleared`) almost never fires in runs (0-2): RecipeWork is rarely refused Full once joint outputs are taken along (115-243 hides taken). `benches_left_full` counts input benches holding others' goods, which (c) does not address.

**Not done.** (b) preserving value is implemented and covered by the option, but it has no paired run and no fixture.
