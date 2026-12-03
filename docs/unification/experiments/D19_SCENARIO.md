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

## WP4 biology and new default

Commits fb6604e (sim), 5673232 (runner defaults and re-pin), 0a00320 (bond calibration). D19.4, D19.5, D19.12, R106(d), R108; ruling R109.

**Mechanics.** Both are UN5 options. The sim default stays off, so legacy worlds and plain unified fixtures are unchanged. The heuristic runner turns them on by default.
- **Paternity by encounter** (`UN5.Paternity`, runner `--paternity 0|1`):
  - The woman's existing tally also builds bonds (up to 4 men): 1 per tick within touch reach awake, and the same for asleep in places of one building (`BondSleepPermille` 1000).
  - Bonds keep 95% per day (`BondDecayPermille` 950) and are capped at 6000.
  - At night (`TimeOfDay.Night`), the man of highest bond asleep in her building, at or above `EncounterBondTicks` 500 (tie: lowest id), is her encounter partner.
  - The conception check then uses the encounter partner of the last day as the father. MayConceiveWith, FedAndRested, nursing and the daily chance are kept. PrevMate is still computed, for the observers.
  - Founders are all single in the runner's default founder mix (`CouplePermille` 0), so no founder bonds are seeded and no couples are invented.
  - Experiment knobs (defaults = UN5): `--bond-threshold`, `--bond-sleep`, `--encounter-night`.
- **Infant hydration through the carer** (`UN5.NurseEvery`, runner `--nurse 0|1` sets 30 ticks):
  - The carer is whoever holds the infant, else its mother within touch reach.
  - It runs when the infant's thirst is at least 250 and the carer's is below 700.
  - The infant gets up to 40 points, never below 100. The carer's thirst rises by the same points, and a mother's hunger by 30% of them.
  - Counters (`family.nurse_*`): given equals charged in every run (W120b: 23.1M given, 23.1M charged, 3.66M hunger).
- **New runner defaults:** P (`--provision 1 --food-portions 6 --lean-reserve 2`), `--econ 1`, `--paternity 1`, `--nurse 1`. The old default is `--econ 0 --provision 0 --food-portions 1 --lean-reserve 0 --paternity 0 --nurse 0` (`HRunSpec.OldDefault()`).

**Pin.** `D18_DefaultSpec_ReproducesThePinnedHash`: `6e77f230fca02912` -> `ff9992cef4c0a7ba`.
- An interim value, `8245ff6ccbe1a037` (threshold 1200, shared sleep x2, commit 5673232), was superseded in 0a00320 before any validation.
- `WP4_OldDefault_StillReproducesThePreviousPin` checks that the old flags still give `6e77f230fca02912`.
- Tests updated deliberately: `D18_Provision_IsAnOption_AndMeasured`, `WP3_Options_ParseAndAreOffByDefault`, `WP3_EconRun_MemoCounts_SaveLoadEqual_Deterministic`.
- D19Tests and D19ScenarioTests read the constant.

**Tests run (green).**
- WP4Tests (6 fixtures): the father is the encounter partner and not the man nearest by day; a stranger's first night gives no conception, and the bond reaches the threshold within 3 nights; bonds decay; paternity 0 keeps no bonds; nursing accounting; old-default pin.
- D18, D19, D19Scenario and WP3 tests.
- `~S3` (including D16_8 save/load) and Brain_Budget.
- The legacy neutrality tests are unchanged and pass: F1Neutrality, M5Neutrality, UN0Run, TraceExporter, God.Sim.Tests `~Neutral`, StaticAudit and DemographyConception.
- `check-game-compile`: 0 errors.

**Calibration probes** (30 d, 900001-900004, 4 seeds summed):

| arm | alive d30 | births |
|---|---|---|
| encounter off (`--paternity 0`) | 760 | 478 |
| threshold 1200, sleep x2, night (interim) | 657 | 373 |
| 1200, x2, any time asleep | 674 | 390 |
| 800, x2, night | 708 | 426 |
| 600, x2, night | 739 | 458 |
| 600, x1, night | 704 | 420 |
| **500, x1, night (committed)** | 735 | 451 |
| 300, x2, any time | 823 | 542 |

The probes looked close to the proximity rule (-6% births). The 120-day run below shows that this was not enough.

**Validation, W 120 d, 900001-900020** (`out/wp4/W120b.json`, bin 0a00320). The comparison runs are P (`out/d19v/P120.json`, the old brain) and the old default (`out/d18t/V120fix.json`). The interim build's W120 (`out/wp4/W120.json`) is a sensitivity row.

| | V120fix (old default) | P120 | **W120b (new default)** | W120 interim (1200) |
|---|---|---|---|---|
| S3 / S4 / S6 settlement / R98 kept | 20/20/20/20 | 20/20/20/20 | **20/20/20/20** | 20/20/20/19 |
| S5 pooled: no-strike / retaliation / kin defence / collective / late strikes (seeds) | 20/10/6/7/13 | 17/13/2/2/15 | 20/7/**4**/**2**/10 | 18/4/0/0/6 |
| S5 pooled met (each >= 5) | yes | no | **no** | no |
| wound share | 0.09% | 0.1% | 0.13% | 0.08% |
| mean alive d60 / d120 | 384 / 716 | 390 / 727 | **339 / 462** | 277 / 315 |
| births / conceptions | 19,560 / 20,198 | 19,899 / 20,570 | 13,742 / 14,053 | 9,862 / 10,101 |
| infant / child deaths | 152 / 48 | 184 / 53 | 48 / 1 | 31 / 2 |
| infant thirst deaths (`thirst_born_infant`) | 92 | 113 | **7 (-94% vs P)** | 8 |
| thirst deaths of the born (all ages) | 122 | 150 | 14 | 14 |
| thirst deaths, everyone | 126 | 155 | 17 | 18 |
| exposure deaths | - | 107 | 11 | - |
| producer / other adult founders: children (ratio) | 4.04 / 4.39 (0.92) | 4.17 / 4.37 (0.95) | 4.23 / 4.49 (0.94) | 3.59 / 3.97 (0.90) |
| men only (ratio) | 4.86 / 5.18 (0.94) | 5.04 / 5.18 (0.97) | 5.33 / 5.73 (0.93) | 4.57 / 4.82 (0.95) |

Producers are adult founders with `goods_made > 0` (`d18_founders`).

**D18 gate re-measured** (60 d, 900001-900008, `gate.py producer` as in "Producer thirst"; threshold unchanged):

| arm | gate | producer surv / descendants / children | non-producer surv / descendants / children | producer / non-producer children, men only |
|---|---|---|---|---|
| P 60 d after the thirst fix | 1/8 | 0.72 / 12.79 / 4.04 | 0.72 / 13.66 / 4.27 | 4.62 / 5.00 |
| new default (`W60gateb`) | **2/8** (900004, 900005, 900008) | 0.74 / 9.70 / 3.85 | 0.73 / 10.79 / 4.63 | 4.34 / 6.01 (0.72) |

The gate is **not met**. Under encounter paternity at 60 d, producer men father fewer children relative to the others (ratio 0.72 against 0.92). Men who work away at night lose encounters, as they lost proximity before. At 120 d the gap closes to 0.93.

**dev:3 30 d, 900001-900004** (against the WP3 econ-on result):

| | alive | births | infant thirst deaths | thirst / starvation deaths |
|---|---|---|---|---|
| WP3 econ on | 2,261 | 1,403 | 10 | 13 / 14 |
| new default | 2,171 | 1,309 | 1 | 1 / 20 |

**Verdict: the 120 d population gate regresses.** Mean alive at d120 is 462, against 727 for P and 716 for the old default. The target was "not below 700". Births fall by 31% under encounter paternity. Measured, not guessed:
- with `--paternity 0` (nursing and P on), the 30 d probe matches the old default (alive d30 760 against 760 for V120fix on the same 4 seeds);
- the d120 loss grows with the threshold (interim 1200: 315).

Nursing does what D19.5 asks: infant thirst deaths fall by 94%, and the water is paid for by carers. S3/S4/S6/R98 hold. Pooled S5 is short on kin defences (4) and collective defence (2), as P was.

Per the lead's instruction (another agent now owns the code), no code was changed after 0a00320. The WP4 fallback needs a code change, so it is left to the lead (R109). The candidates are:
1. keep `--nurse 1`, P and econ as the default, and turn encounter paternity off (`Paternity` default 0 in `HRunSpec`), then re-pin once more and rerun W120;
2. restore the old pin entirely.

Either way, encounter paternity needs a rate calibration (a lower threshold, or any-time co-sleeping) checked at 120 d, not 30 d, before it can become the default.

**Not done.**
- No W120 with `--paternity 0` (the probable passing default) was run.
- The trace command passes the run spec only for the heuristic brain or a non-default spec. A neural-brain trace with the default spec therefore lacks paternity and nursing, while the runner's neural arm has them. This was found, not fixed.

## D27 developed world (D27 WP3, 3 Dec 2026)

**Spec.** `--scenario dev:N[,prim:M],full:1[,stock:K]`, or the presets `developed` (= `dev:6,full:1`), `developed3` and `developed2` (combinable: `developed,stock:2`). `full:1` turns on `deposits`, `metal`, `pottery` and `farm`. It then runs `ScenarioBuilder.PlaceRemaining` after the dwellings and the city overflow:
- per active design in catalogue order (placement Settlement and Road aside) and per developed faction that does not hold it, one completed level-1 building through `PlaceInside(..., overflow: true)`;
- every site rule applies: in the faction's area, nearest that HQ, off roads, terrain and coast;
- the 15-building dwelling quota is unchanged; extras are counted in `SettlementPlan.Extras`;
- an extra whose recipes need a higher level (`RecipeDef.MinLevel`: brewery L2, tavern L3) is raised through `Sites.UpgradeLegal` + `Buildings.SetLevel`, as the city is;
- a design the faction does not hold goes to `ExtraMissing` with its reason. Deposit and level-1 collector designs are placed by geography only (the deposit and extractor steps).

**Endowments.** `stock:K`: into each developed settlement hall's storage, K units (capped at the bin's room) of each raw input of the faction's placed stations that the settlement's own buildings do not extract.
- Raw means: extracted by some building, or made by no recipe, minus forage and natural water, which are open to anyone.
- The goods go through `Goods.Produce(..., Owner.None, ProduceReason.Founder)`, as `HqRules.EndowMissing` does, so the ledger counts them.
- No jobs, no faction inventory, no scripted production.
- With `stock:2` on dev:6 the endowment is about 522 units per seed, across Clay, Coal, Fish, GoldOre, Hay, IronOre, Log, Reed, Sheep, Stone and WheatSeed. Each is recorded in `start_inputs` (faction, settlement, hall, ware, units).

**Knowledge.** `HeuristicRun.GrantStart` (all designs with a placement row plus all recipes) gives every adult founder every placed design and recipe: 450/450 on every dev:6 seed (`knowledge_all`).

**Placement (scenario-check `--seeds 900001-900020 --factions 1,2,3,6 --with full:1,stock:2`, 3.8 s).**
- Fit is 20/20 for dev:1, dev:2, dev:3 and dev:6: 30 HQs, 450 adult founders, every network connected, one city per faction, 0 buildings outside an area or on roads, 0 roads at a foreign HQ.
- Each faction holds 25-32 of the 34 placeable designs (mean 28.8).
- dev:6 places 48 extras per seed: BLD-010, 011, 014, 016, 018, 022, 025 and 057 per faction. It makes 18 upgrades, with 0 refused.

**Missing (geography, nothing relaxed).** dev:6, counted in faction-seeds out of 120:
| Design | Faction-seeds | Reason |
|---|---|---|
| deposit mines BLD-040/041/042/043 (coal, gold, granite, iron) | 91-103 | no deposit node within reach of a legal node in the area |
| reed yard BLD-019 | 54 | as above |
| seed plot BLD-064 | 34 | as above |
| collectors BLD-002/005/006/051/052/053 | 4-36 | no adjoining hex of that raw |
| farm BLD-033 | 11 | no Fields node in the faction's area |

`stock:K` substitutes for missing raws (ores, coal, reed, seed) physically.

**Chain access** (fixpoint from forage, water, placed extractors and start inputs over the placed stations' recipes): 12719 of 12829 recipe-faction pairs are reachable over 20 dev:6 seeds.
- The only blocked chain is grain: wheat, flour, bread and beer (BLD-011 R1029/R11029, BLD-018 R1003/R1036, BLD-022 R1026/R1030/R1035/R11026/R11035, BLD-057 R1110).
- It is blocked exactly where a faction has no farm (11/120 faction-seeds). Wheat is a crop and is grown only at a Field building on a Fields hex.
- It is not stocked, because stock covers raw inputs only and wheat is a made good. The chain cannot be represented there without relaxing geography.
- dev:1 has no blocked recipes.

**Determinism and runs.**
- Applying the scenario twice gives an identical result (test).
- The trace hash equals the runner hash for dev:3,full:1 over 2 days.
- Pin: dev:3,full:1,stock:2 on seed 900001 over 2 days gives hash 4353801032223339810 on d27-scen. It was re-pinned to 10595590888189749343 at the D27 merge (96d5ed9), because catalogue batches A-C add designs that PlaceRemaining places. The D27 experiments and recordings ran on the pre-merge catalogue (c87163c plus the scenario commits).
- Smoke: dev:6,full:1,stock:2 on seed 900001 over 2 days gave hash 3128725141155003798 on both runs, about 27 s each.
- Calibration: the same over 5 days took Seconds 66.5 (hash 16228655641099196953) on a shared machine. That is about 13 s per simulated day for 450 adults.
