# D30 WP3: competence benchmarks (individual, community and settlement tiers)

Individual tier first table: build a8e4f6f, seed 900001. Multi-seed, community and settlement tables: build 7bc4436 (bf638a5 merged
with unity/poc 9d141d3, the carry-sized TAKE mask). After merging unity/poc 2ca6133 (the social WP4 option, default off), at
784a7b3 the three tables are identical line for line. 5 Dec 2026. WP6 (station families, the C3/S3 breakdown, the 12-day horizon and the
six-column catalogue audit): build 30cc4281, d30-bench with unity/poc 2db4d4f merged (catalogue A checkpoint 1 and the D30 WP2
reference policy as the default). Every WP6 table below was run at 30cc4281; the same runs at 5ba6a62 (the policy before the reference
default) are quoted where they differ. 5 Dec 2026.

## Run

```
powershell -NoProfile -ExecutionPolicy Bypass -File AgentScripts/competence.ps1 [-Chain all|agriculture,pottery,...]
    [-Seed 900001] [-Seeds 900001,900002,900003] [-Days 0] [-Mode both|auto|mech] [-Out out/competence] [-NoBuild] [-Extra '--p3,0x80000f']
powershell ... competence.ps1 -Tier community [-Sizes 3,6,9,15] [-Seeds ...] [-Grow]
powershell ... competence.ps1 -Tier settlement [-Worlds one,two,three] [-Seeds ...]
god-train competence [--tier individual|community|settlement] [--chain ...] [--seed N | --seeds a,b,c] [--days N] [--mode both|auto|mech]
    [--sizes ...] [--worlds ...] [--grow 1] [--full] [--out DIR]
powershell ... competence.ps1 -Chain stations -Seeds 900001,900002,900003   (WP6: one family per station; competence_stations.*)
god-train row-status [--in out/competence] [--out docs/unification/catalogue] [--worlds one,two,three] [--seed 900001]   (WP6 audit)
god-train row-status --e1 1 --run <heuristic.json>   (the old E1 table, written to ROW_STATUS_E1.*)
```

`-Days 0` uses each chain's own default. Every other option passes through to the heuristic run (for example `--p3`); there is no separate
`--policy` flag, because the run always uses the heuristic person. The command writes `competence.txt` (one screen) and `competence.json`
(the input for the WP6 audit). The exit code is 0 only when every selected autonomous chain passes (with `--mode mech`: every mechanical
chain). The whole tier takes about 7 s.

## What it measures

Each chain is a list of catalogue rows (recipes, crop rows, collector rows, the well's fill row, construction rows), followed by a use.
The world for a chain is a `dev:1,founders:1` world. One adult founder is kept and the others are removed at tick 0. The chain's
stations are placed near that founder's hall through the ordinary site rule; a station that already exists is reused. The hall store
holds the raw inputs that no earlier link makes, three batches of them. A vessel is carried when the chain needs water, and the person
has the ordinary founder knowledge. Nothing else is given: no scripted goals, no rewards.

Each chain gets two rows of evidence, which are never pooled:

- **MECHANICAL** is a scripted fixture (`ChainScript`), run in its own world with the brain off. It drives the person through the twelve
  controls, link by link, and then uses the product. A PASS is a fact about the physics (the chain is possible). It says nothing about
  behaviour.
- **AUTONOMOUS** is the heuristic person, unaided, for N days. It is a PASS only when the product was made AND then used by the person's
  own decisions:
  - food: eaten
  - water: drunk from the vessel
  - an item: used, or equipped
  - mining: every ore stored
  - an iron bar: stored or used as an input
  - a tool: used on its target
  - construction: the level-2 upgrade completed

For each link the command reports whether it was reached and its count, the first failing link, and the days and labour ticks taken. It
also reports nutrition per labour tick against foraging, in two forms:

- per station tick
- per chain-goal tick, which includes walking, like the forage figure from Phase3

For each autonomous failure it also reports the planner probe of the product (counts only), the person's top goals and any world gaps.
The probe and the observer are read-only; `CompetenceTests.Observer_AndProbe_DoNotChangeTheStateHash` proves the state hash is unchanged.

The one-tribe harness fix (commit 2bde5fd) is a change to the read-only invariant: a death at tick 0 with no cause is now accepted as a
setup removal, and any later death without a cause still fails. Setting a cause instead would have moved the pins, because the death
cause is part of the state hash.

## First table (a8e4f6f, seed 900001)

```
chain        mech  auto  first failing link (auto)    days  labour  made   uses  food: auto station | auto goal vs forage | mech
agriculture  PASS  FAIL  flour 1110                    >12    2845     0      0  - | 0.00 vs 1.98 | 23.80
pottery      PASS  FAIL  charcoal 1051                  >6    1496     0      0
water        PASS  FAIL  fill vessel                    >4    1265     0      0
textiles     PASS  FAIL  wool 1056                      >6    1223     0      0
cook-fish    PASS  PASS                               0.85     119     6      1  20.17 | 7.59 vs 0.64 | 30.38
cook-meat    PASS  PASS                               1.95     269     6      1  10.04 | 5.43 vs 0.43 | 18.12
beer         PASS  FAIL  beer 1003                      >6    1779     0      0  - | 0.00 vs 1.74 | 8.22
ration       PASS  PASS                               1.12     403     6      1  7.44 | 28.33 vs 0.00 | 20.13
mining       PASS  FAIL  collect IronOre                >6    2188     2      0
metallurgy   PASS  FAIL  charcoal 1051                  >6    1649     0      0
tools        PASS  FAIL  felling axe 1010               >6    1898     0      0
armour       PASS  PASS                               2.37     727     1      1
weapon       PASS  FAIL  iron spear 1077                >6    1705     0      0
construction PASS  FAIL  upgrade placed                 >8    1130     0      0
```

Mechanical: 14/14. Autonomous: 4/14. Every chain is physically possible, so no missing sim rule was found. The autonomous failures
are therefore the brain agent's to-do list. The planner's reasons come from `out/competence/competence.txt`:

| chain | why it failed (autonomous) |
|---|---|
| agriculture | plant, tend and harvest are reached, but the probe says "Flour unknown" and "Wheat unknown": the harvested wheat is not routed into the mill |
| beer | "Wheat unknown": the stocked hall store is not known to the planner |
| pottery, metallurgy, weapon | the probe gives the product "no value" (WaterJug, IronBar, IronSpear) |
| tools | the felling axe gets low value |
| textiles | the cleaning cloth is a candidate but is never made |
| water | the person drinks at water points and never fills the vessel |
| mining | stone is collected, iron ore and coal are not |
| construction | the scout's hut is placed and completed autonomously, but no level-2 upgrade is placed |

Tool effect, mechanical: one log collection took 23 ticks with the felling axe and 60 bare-handed.

## Known limits

- Labour ticks count interactions at the chain's stations, water points, raw nodes and sites. Walking is excluded; the chain-goal figure
  includes it.
- The forage figure (Phase3) is taken over the chain's short run, so it is noisy, and 0.00 when no foraging happened.
- Fixed since the first table: the per-goal-tick figure now counts the final product only (ration 28.33 became 8.33; the other chains are
  unchanged).
- Mining has no legal mine node at world seeds 900001-900006. The world builder searches forward and uses world seed 900007 (the iron
  mine is 14 tiles from the hall). Placing a deposit generically was not done: a mine's site rule needs its terrain (mountain) inside
  the faction's area, so a deposit cannot simply be put beside any hall without changing geography. The forward search is
  deterministic and its seed is reported.
- Stations are added near the hall, so a chain's world is not a natural settlement. Distances are reported in the JSON.
- Autonomous results are measurements, not test gates. The tests cover:
  - the harness, including the determinism of the text and the JSON
  - the world builders
  - the mechanical fixtures
  - the one-tribe fix
  - the read-only observer

## Individual tier after the TAKE-mask merge (7bc4436)

The MECHANICS agent's carry-sized TAKE legality mask (unity/poc 9d141d3) changed the autonomous results. Before the merge (bf638a5),
three seeds gave autonomous 9/42 (agriculture 0/3, armour 2/3). After the merge, agriculture passes on every seed.

`competence.ps1 -Seeds 900001,900002,900003`, 20 s. Autonomous 13/42, mechanical 42/42.

```
chain        mech   auto     per seed (autonomous)
agriculture  3/3    3/3      P | P | P
pottery      3/3    0/3      charcoal 1051 | charcoal 1051 | charcoal 1051
water        3/3    0/3      fill vessel | fill vessel | fill vessel
textiles     3/3    0/3      wool 1056 | wool 1056 | wool 1056
cook-fish    3/3    3/3      P | P | P
cook-meat    3/3    3/3      P | P | P
beer         3/3    0/3      beer 1003 | fill vessel | fill vessel
ration       3/3    1/3      P | cooked fish 1054 | cooked fish 1054
mining       3/3    0/3      collect IronOre | collect IronOre | collect IronOre
metallurgy   3/3    0/3      charcoal 1051 | charcoal 1051 | charcoal 1051
tools        3/3    0/3      felling axe 1010 | felling axe 1010 | felling axe 1010
armour       3/3    3/3      P | P | P
weapon       3/3    0/3      iron spear 1077 | iron spear 1077 | iron spear 1077
construction 3/3    0/3      upgrade placed | site placed | upgrade placed
```

Seed 900001 alone gives 5/14. Agriculture now passes on day 5.32 with 12 bread made: 4.48 nutrition per station labour tick, and 6.91
per chain-goal tick against foraging's 1.56. Seed 900001 flatters ration, which passes on 1 seed of 3.

## Community tier

**World** (`CommunityWorld.Build(people, seed, days, forageOnly, args)` in `Assets/God/World/Competence/CommunityWorld.cs`):
- A `dev:1` world: one developed faction, five settlements of 15 adult founders. The settlement whose stations lie nearest its hall
  is kept.
- People, from 3 to 15:
  - 3 people: a couple and one child.
  - 6 and 9 people: a couple and two children.
  - 12 or more: two couples with two children each.
  - The rest are other founders of that settlement.
- Each couple gets a partnership and one household (the founder-family path). Their children are born through the sim's
  `Reproduction.Birth` and then given ages 0.8 and 0.4 (a year is 10 days, so they come of age on day 2 and day 6). Every other founder
  is removed at tick 0.
- Buildings: the stations of the chains agriculture, cook-fish, cook-meat, ration, beer, pottery, textiles and tools are added where
  missing, plus one farm per 6 people.
- Stock: those chains' raw inputs (three batches each, times people/3) and one water jug per 3 people go into the hall store, then
  into the settlement's other stores. What does not fit is reported as a world gap; at 9 and 15 people, clay, fish, rabbit, sheep and
  iron bar do not fit.

**Control:** the same world and seed with `--food-mode forage` (the heuristic's arm F). What arm F really disables is the Make
intention for any food that a recipe makes, and the crop intention. Everything else is unchanged:
- the catalogue valuations
- foraging, collecting and building
- making anything that is not food
- eating made food that already exists (the stock holds no made food)

The tick-0 state hash of the two arms is equal (test).

**Measures** (`CommunityObserver`, read-only; a test proves the state hash is unchanged):
- **Need satisfaction:** 1000 minus the pressure of each active need except pain, sampled every 60 ticks for every living person. Also
  the share of samples with any need at 800 or more ("unmet").
- **Food:** nutrition eaten per person-day, by source (forage or made, from Phase3), and nutrition eaten per food-work tick (Phase3
  goal ticks, walking included).
- **Farming and manufacturing:** plantings, harvests, harvest units; recipes completed and their output units.
- **Transport:** unit-steps (each step taken while carrying goods, times the units carried) and the units deposited.
- **Sharing and voluntary exchange** (`SocialLedger`, the shared helper for the SOCIAL agent): who passed goods to whom, either
  directly (carry to carry) or through a store or the ground (taken by one person after another put or made it there), each marked kin
  (parent, child, sibling, partner or the same household) or not. The sim's gift, exchange and child-fed events are counted too.
- **Specialisation:** each person's productive labour, from the completed interaction ticks by class: forage, collect, farm, craft,
  water, build, store. The labour is observed, never assigned. For each person: the main class, its share, and the concentration
  (Herfindahl index). For the community: the number of distinct main classes and the mean concentration.
- **Construction and investment:** sites and upgrades placed and completed, material units, labour ticks, tools made. Maintenance:
  the sim has no wear or repair rule, so it is reported as such.
- **Child care:** the samples in which a child is carried, and the children fed.
- **Children at adulthood:** each initial child's known recipes and designs when it comes of age, against its parents' counts. The
  second child comes of age on day 6, inside the standard 12-day run.
- **Where the food-work ticks go** (WP6, `FoodWorkBreakdown`, read-only): every food-work tick (Phase3's rule: forage side = Relieve
  Hunger or StockFood; chain side = Crop, or Make of a food or for a food) is put in exactly one activity class by what the body is
  doing: forage, farm, mill/bake, cook, other station, collect, water, build, self (eat, drink), fetch (store, lot), other, walk (no
  interaction, moved) or wait (no interaction, did not move). Idle ticks (walk, wait) are also counted by the goal held. A chain-side
  episode (one goal held without a break) is abandoned when it ends without a recipe completed, a planting or a harvest. Nutrition
  obtained per class: forage food produced, made food by its station's class, harvests at their food equivalent. A test proves that the
  classes add up to the food-work ticks exactly.
- **Crop-to-food cycle:** the first planting, the first harvest and the first crop-derived food eaten after it, in days.
- **Invested, not yet eaten:** standing crops and food-chain goods without their own nutrition (wheat, flour, raw fish, rabbit ...) in
  stores, on the ground and carried, at their food equivalent (the best catalogue nutrition a recipe makes from them, by input unit;
  wheat 400 a unit). Reported at the start and the end, as its own line; never added into C3 or S3.

**Horizon (changed in WP6, lead correction).** The standard run is now **12 days** for both tiers (it was 4). Why: 4 days is shorter
than one crop-to-food cycle, so C2, C3 and C5 were judged before the main arm's investment could pay back. The cycle was measured, not
assumed: one person alone needs 5.32 days from planting to eating bread (individual tier, agriculture, seed 900001); in the 12-day
community runs (reference default) the first planting comes at day 0.1-0.5, the first harvest at day 3.2-3.6 and the first crop
food is eaten at day 3.4-8.5 in 9 worlds and never in the other 3. In the settlement worlds the first planting is later (day 1.7-3.5 in 5 worlds, 10.2 in one, never in 3)
and the plant-to-eaten cycle is 3.2-5.3 days, so the first cycle ends by day 5.2-7.3. Two cycles of the slower, individual figure are 10.6 days, so 12. The same
runs read at day 4 are printed alongside as the **investment phase** (rows "d4 main" and "d4 control"): the criteria are evaluated on
them for information and never judged. The criteria themselves are unchanged.

**PASS criteria** (written into `CommunityCommand` before any result was seen):

| | criterion |
|---|---|
| C1 | nobody in the main arm dies of a cause other than old age |
| C2 | made food is at least 10% of the nutrition eaten (main) |
| C3 | nutrition eaten per food-work tick is higher in the main arm than in the forage-only control |
| C4 | need satisfaction in the main arm is not more than 1.0 point below the control's |
| C5 | at least one harvest (main) |
| C6 | every child alive at the start is alive at the end (main) |

**Result, standard horizon** (`-Tier community -Seeds 900001,900002,900003`, 12 days, 52 s, build 30cc4281 = d30-bench with
unity/poc 2db4d4f merged, so the main arm runs the D30 WP2 reference policy, now the default): **1/12 PASS** (3 people, seed 900001).
Before that merge (5ba6a62, the policy before the reference default) the same run was 0/12.

| people | passes | failing criteria at day 12, by seed (900001, 900002, 900003) | investment phase, day 4 (not judged) |
|---|---|---|---|
| 3 | 1/3 | PASS; C3,C4; C3,C4 | C3; C3,C4; C2,C3 |
| 6 | 0/3 | C1,C3,C4,C6; C2,C3,C4; C3 | C3,C4; C2,C3,C4; C3 |
| 9 | 0/3 | C1,C3,C4,C6; C2,C3,C4; C1,C3,C6 | C2,C3,C4; C2,C3,C4; C3,C4 |
| 15 | 0/3 | C2,C3,C4; C3,C4; C1,C2,C3,C6 | C2,C3,C4; C3,C4; C2,C3 |

Seed 900001, main arm against the control, day 12:

| people | needs % | nutrition / person-day | made % | nutrition / food-work tick | harvests | units shared (kin) | mean HHI |
|---|---|---|---|---|---|---|---|
| 3 | 73.0 vs 67.9 | 850 vs 479 | 94.4 | 3.30 vs 1.92 | 3 | 35 (35) | 0.36 vs 0.47 |
| 6 | 65.6 vs 68.9 | 515 vs 522 | 25.6 | 1.13 vs 1.77 | 5 | 78 (2) | 0.33 vs 0.69 |
| 9 | 66.2 vs 69.8 | 460 vs 521 | 21.2 | 1.19 vs 1.83 | 11 | 58 (0) | 0.35 vs 0.57 |
| 15 | 66.3 vs 70.5 | 518 vs 552 | 0.0 | 1.29 vs 1.84 | 19 | 110 (17) | 0.59 vs 0.73 |

**Why C3 fails (the breakdown, all 12 worlds summed).** The main arms eat 666,250 nutrition against the controls' 673,210 (-1%), but
spend 428,626 food-work ticks against 314,271 (+36%). The forage side is close in both arms (245,043 against 314,271 ticks; in both,
about 41% forage, 27% eating and drinking, 26% wait). The difference is the chain side: 183,583 ticks, of which:

| activity | share of chain-side ticks |
|---|---|
| wait (no interaction, not moving) | 54.8% |
| farm | 25.9% |
| walk | 8.8% |
| cook | 4.0% |
| mill/bake | 2.3% |
| water, build, collect, other station, fetch, other | 4.2% |

- The idle chain-side ticks by goal held: wait under Crop 35,731, under Make Bread 35,114, Make Ration 10,523, Make HerbalInfusion
  6,072; walk under Make Bread 5,955. The person holds the goal and does nothing it can be seen doing.
- Chain episodes: 443 completed, 2,112 abandoned (125,678 ticks, 68% of the chain side).
- Nutrition obtained by class: farm 1,475,315 (harvests at food equivalent), forage 507,400, mill/bake 180,000, cook 57,300. The
  harvests are mostly not turned into eaten food: in 3 of 12 worlds no crop food is ever eaten, and made food is 0-9% of the diet in 4.
- Invested, not yet eaten, at day 12: standing crops 15,600-140,400 food equivalent per world; unprocessed food stock falls in every
  main arm (for example 213,000 to 102,900 at 15 people, seed 900001: the stocked fish, rabbit and grain are used up) and stays level
  or rises in every control. This line is never added into C3.

Other readings:
- Starvation deaths in the main arm in 4 worlds (6 and 9 people seed 900001, 9 and 15 people seed 900003); each lost a child
  (C6). Two controls lost a person too (6 people seeds 900001 and 900003).
- Need satisfaction is lower in the main arm in 8 of 12 worlds (C4 fails in 8).
- The one PASS (3 people, seed 900001) eats 850 nutrition per person-day, 94% of it made, at 3.30 nutrition per food-work tick against
  the control's 1.92.
- Each child came of age knowing 1-6 recipes and 0-10 designs; the parents knew 123 recipes and 46 designs.

The 4-day result before WP6 (build 7bc4436, 20 s, the earlier policy) was 0/12; with that policy the day-4 rows of the 12-day run
are the same numbers.

## Settlement tier

**Worlds** (`CommunityWorld.BuildSettlement(key, ...)`), labelled options over the developed presets, each with `stock:6` and
`founders:N`:

| key | scenario | people |
|---|---|---|
| one | `dev:1,full:1,stock:6,founders:10` | 50 (one faction, 5 linked settlements) |
| two | `developed2,stock:6,founders:8` | 80 (two factions) |
| three | `developed3,stock:6,founders:6` | 90 (three factions) |

Every world is paired with the same forage-only control.

**Measures:** the community measures, plus:
- nutrition eaten by source
- productive labour by class
- investment: material units and labour ticks into sites, upgrades placed, tools made
- waste: spoiled units and nutrition, rotted crop units, units left on the ground (end minus start)
- surplus: the food in stores, on the ground and carried, at the start and at the end
- flows: goods a person took from one settlement's store and deposited at another's, by settlement pair (the nearest hall decides)
- people-to-people flows (`SocialLedger`)

**PASS criteria** (fixed before any result):

| | criterion |
|---|---|
| S1 | at least 90% of the starting population is alive at the end (main) |
| S2 | made food is at least 25% of the nutrition eaten (main) |
| S3 | nutrition eaten per food-work tick is higher in the main arm than in the forage-only control |
| S4 | at least one construction site is completed (main) |
| S5 | the food stock at the end is at least the food stock at the start (main) |

**Result, standard horizon** (`-Tier settlement -Seeds 900001,900002,900003`, 12 days, 299 s, build 30cc4281, the reference
policy as the default): **0/9 PASS**. Before the reference merge (5ba6a62) it was also 0/9.

| world | seed | alive | needs % | nutrition / food-work tick | made % | sites completed | food stock start → end | day 12 | investment phase, day 4 |
|---|---|---|---|---|---|---|---|---|---|
| one | 900001 | 50/50 | 67.4 vs 68.4 | 1.58 vs 1.92 | 10.4 | 9 | 37,200 → 23,120 | FAIL S2,S3,S5 | S2,S3,S5 |
| one | 900002 | 50/50 | 67.6 vs 67.9 | 1.46 vs 2.36 | 3.4 | 5 | 37,200 → 10,290 | FAIL S2,S3,S5 | S2,S3,S5 |
| one | 900003 | 50/50 | 67.6 vs 68.0 | 1.52 vs 2.16 | 5.1 | 8 | 37,200 → 32,860 | FAIL S2,S3,S5 | S2,S3 |
| two | 900001 | 80/80 | 67.8 vs 68.2 | 1.46 vs 2.08 | 11.2 | 21 | 48,000 → 46,510 | FAIL S2,S3,S5 | S2,S3,S5 |
| two | 900002 | 79/80 (childbirth) | 67.8 vs 68.3 | 1.69 vs 2.37 | 8.3 | 20 | 48,000 → 28,380 | FAIL S2,S3,S5 | S2,S3,S5 |
| two | 900003 | 80/80 | 67.2 vs 68.0 | 1.52 vs 2.16 | 8.5 | 13 | 48,000 → 45,570 | FAIL S2,S3,S5 | S2,S3,S5 |
| three | 900001 | 90/90 | 68.4 vs 69.7 | 1.52 vs 2.05 | 19.8 | 20 | 54,000 → 102,850 | FAIL S2,S3 | S3 |
| three | 900002 | 89/90 (childbirth) | 67.9 vs 69.0 | 1.66 vs 2.27 | 6.3 | 19 | 54,000 → 38,720 | FAIL S2,S3,S5 | S2,S3,S5 |
| three | 900003 | 90/90 | 67.0 vs 67.0 | 1.48 vs 2.09 | 18.8 | 20 | 54,000 → 89,980 | FAIL S2,S3 | S2,S3 |

S1 and S4 hold everywhere. S2 and S3 fail everywhere; S5 fails in 7 of 9.

**Why S3 fails (all 9 worlds summed).** The main arms eat 4,596,180 nutrition and the controls 4,513,840 (+2%); the main arms spend
2,973,388 food-work ticks and the controls 2,090,219 (+42%). The forage side is close (1,946,631 against 2,090,219). The chain side adds
1,026,757 ticks: 70.3% wait, 11.7% walk, 4.7% collect, 4.4% build, 3.0% cook, 2.3% other station, 1.4% farm.
- Idle ticks by goal held: wait under Make Meat 357,356, Crop 119,441, Make CookedFish 108,555, Make Ration 75,134; walk under Make
  Meat 58,607.
- Chain episodes: 580 completed, 12,431 abandoned (895,295 ticks, 87% of the chain side).
- Nutrition obtained by class: forage 4,050,900, cook 624,300, farm 432,344, mill/bake 189,000.
- Crops: 6 of 9 worlds plant; 5 harvest (first harvest day 5.1-6.7) and eat crop food (day 5.2-7.3). World one seed 900003, two seed
  900003 and three seed 900003 never plant; three seed 900002 plants only on day 10.2.
- Invested, not yet eaten, at day 12: standing crops 0-62,400; unprocessed food stock rises in 8 of 9 main arms (for example 643,650 to
  777,975, three 900001) while the food stock (S5) falls in 7: the settlements hold raw food they do not process.

Other observations (as in the 4-day table): most traffic between settlements stays inside a faction, and sharing goes almost
entirely through stores, between non-kin, because the developed founders are unrelated adults. The 4-day result before WP6 (build
7bc4436, seed 900001) was also 0/3; its rows are the investment phase above.

## Limits of the community and settlement tiers

- 12 days covers two crop-to-food cycles but is still not a steady state; `--days N` lengthens a run (the time grows roughly linearly
  with days times people: the community tier takes about 50 s, the settlement tier about 6 minutes for 3 seeds).
- The breakdown classifies a tick by the interaction under way (InteractionStarted and its duration). Short controls (TAKE, DROP,
  deposits) start no interaction and fall into walk or wait. "Wait" means the person holds the goal and its body does nothing visible;
  the breakdown does not say why (a refused control, a decision interval, a busy station). That is the next question for the planner.
- Store-mediated sharing attributes a merged lot to its last contributor.
- Labour counts completed interactions only: an interrupted one is not counted, and walking is excluded.
- At 9 and 15 people the stock does not all fit in the stores; the gaps are reported per world.
- The children are born through the sim's birth path at tick 0 and then aged. They start with no knowledge, as any child does.


## WP6: station families and the six-column catalogue audit

**Station families** (`CompetenceChains.Families()`, `--chain stations`): one chain `station:BLD-xxx` per building with recipes (21),
every recipe of it one link (a crop recipe: plant and harvest), a filled water jug carried when any recipe needs water. The links are
independent: a failing link is recorded and the next one runs (the carry is emptied between links). Stations whose recipes need a
higher level are raised to it by the fixture (`Buildings.SetLevel`, a setup step, recorded). Stock goes to the hall store, then the
settlement's other stores, then the ground at the hall (recorded as "on the ground at the hall"). The use is "made": every link done.

Result (3 seeds, 14 s, build 30cc4281): **mechanical 63/63 PASS** (every recipe of every station is physically possible through the
twelve controls); **autonomous 3/63** (only BLD-033 Farm, 3/3). The autonomous family runs give one person every input of every recipe
of a station at once, for 4 days; many outputs are not valued by the default planner (see the planner column below), so this is a
reading of what the person does with them, not a fair chain test. The original 14 chains: mechanical 42/42, autonomous 17/42 (13/42 at
5ba6a62; the reference default adds water 3/3 and pottery 1/3; tools seed 900003 now fails at the use, not the axe).

**Evidence** (`Evidence`, read-only, in every result JSON): the recipes completed, crops planted, wares made, used (eaten, drunk, a
recipe input, built in, treatment, washing, wear, equipped, the source of a USE, a tool of a completed interaction, installed as a
fixture or used as one), wares stored, designs worked at (a building's water point counts as the building), sites and upgrades placed
and completed. The individual tier records the one person; the community and settlement tiers record anyone.

**The audit** (`god-train row-status`, `CatalogueAudit`; regenerates `docs/unification/catalogue/ROW_STATUS.md` and `.json`). Every
object, building and recipe row gets six cells, each yes / partial / no with its own evidence source:

| column | source |
|---|---|
| defined | catalogue.json row and generated code |
| mechanical | the mechanical fixture runs in `out/competence/competence*.json` (chains and station families); the fixture is named |
| reachable | a fixpoint over the three shipped settlement worlds as built (seed 900001; nothing added): buildings standing, forage places, raw nodes, fresh water, designs and recipes known, a legal node per design (`Sites.SiteStatus`), level materials and recipe inputs in turn; partial = only through the scenario's starting stock |
| planner | the default heuristic's own tables: CatalogueMeans producers, design rows and the planner's valuation (food, furnishing, tool, self-use, worn; the higher-level recipes only with LevelPlans, off by default); the means is named |
| autonomous | individual-tier autonomous runs, K/N seeds (yes = every seed) |
| integrated | community and settlement main arms, K/N worlds (yes = every world) |

Without run results the three run columns read "not measured" (test). Labels: alternative names of one row (8 objects), retired
alias, level and duplicate rows from the catalogue's own reasons (OBJ-120; BLD-026 to BLD-030, BLD-039, BLD-044 to BLD-049 as levels
of their parents; BLD-062 a duplicate of BLD-001), and alternative recipes (the same output at the same station, for example 1029 and
11029 Bread). Catalogue agents A and B resolve these; catalogue A checkpoint 1 is merged here, their reports were not read.

Counts (the runs above, 3 seeds; the file lists every outstanding row with its blocker):

| kind | defined | mechanical | reachable | planner | autonomous | integrated |
|---|---|---|---|---|---|---|
| objects (139) | yes 131, no 7, n/a 1 | yes 124, no 7 | yes 130, no 1 | yes 97, partial 27, no 7 | yes 25, partial 19, no 87 | yes 6, partial 44, no 81 |
| buildings (65) | yes 58, no 6, n/a 1 | yes 29, no 29 | yes 58 | yes 58 | yes 14, partial 8, no 36 | yes 6, partial 31, no 21 |
| recipes (123) | yes 123 | yes 123 | yes 123 | yes 90, partial 33 | yes 8, partial 18, no 97 | yes 1, partial 34, no 88 |

(Not-defined rows are n/a in the later five columns.) Reading:
- Mechanical gaps are all "no fixture": six wild forage foods (mushrooms, roots, wild eggs, wild vegetables, cactus fruit, seaweed),
  waste, and 29 building rows: the fisher's and clay gatherer's shelters, the reed yard, the military buildings (sentry, barracks, barrier, tower, battle
  arena, fortress, training camp), the warehouse, the gold, granite, copper and tin mines, the road, the seed plot, and the 12 retired
  level rows (no fixture upgrades a building). No mechanical fixture failed.
- Reachable is yes for every defined row but waste (excreted, not produced by any row the means index reads). Shipped world one
  stands every design (full:1), so this column says the rows can exist, not that a settlement gets to them unaided.
- Planner gaps (the reference default: LevelPlans on, P3 mask 0x3b7dcf; a vessel is worth what it holds): 34 objects and 33 recipes
  are not yes. All are goods nothing in the default planner values: the axes, swords, spears, bows, arrows, slings, shields and
  helmets (weapons are valued only by the social WP4 option, off by default; defence is not a value the planner reads), copper, tin,
  bronze, steel, and the records, storage, stall, wash basin, bathing pool, medicine box, notice board, toy box and training stone.
- Autonomous yes (every seed): 25 objects, 14 buildings and 8 recipes (bread, strong beer, wheat, cooked fish, meat, charcoal, the two
  light armour recipes).
- Integrated yes (all 21 worlds): wood, water, mushrooms, roots, wild vegetables, charcoal; communal hall, woodcutter's shelter, scout's
  hut, well, hay gatherer's shelter, primitive hearth; recipe charcoal. Bread and wheat are partial: some settlement worlds never
  plant.
