# D30 WP3: competence benchmarks (individual, community and settlement tiers)

Individual tier first table: build a8e4f6f, seed 900001. Multi-seed, community and settlement tables: build 7bc4436 (bf638a5 merged
with unity/poc 9d141d3, the carry-sized TAKE mask). After merging unity/poc 2ca6133 (the social WP4 option, default off), at
784a7b3 the three tables are identical line for line. 5 Dec 2026. WP6 (station families, the C3/S3 breakdown, the 12-day horizon and the
six-column catalogue audit, the lead rulings, maintenance): build e1a8e75a, d30-bench with unity/poc 54e1e72e merged (catalogue A
checkpoint 1, the D30 WP2 reference policy as the default, the D30 mechanics food accounting). Every WP6 table below was run at
e1a8e75a for the default and for `--policy legacy`, with the forage-only controls rerun on the same build. Earlier builds (30cc4281
before the food accounting, 5ba6a62 before the reference default) are quoted where they differ. 5 Dec 2026.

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

`-Days 0` uses each chain's own default. Every other option passes through to the heuristic run (for example `--p3`, or `--policy
legacy` for the planner before the D30 reference default); `--policy both` runs the individual table twice, default then legacy, into
`<out>/default` and `<out>/legacy`. From WP6 every table is reported for both. The command writes `competence.txt` (one screen) and `competence.json`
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
community runs (reference default, build e1a8e75a) the first planting comes at day 0.1-1.0, the first harvest at day 3.2-4.2 and the
first crop food is eaten at day 3.3-9.3 in 10 worlds and never in the other 2. In the settlement worlds the first planting is later (day 1.4-7.2 in 5 worlds, never in 4)
and the plant-to-eaten cycle is 3.4-3.8 days where food is eaten, so the first cycle ends by day 5.0-11.0. Two cycles of the slower, individual figure are 10.6 days, so 12. The same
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

**Result, standard horizon** (`-Tier community -Seeds 900001,900002,900003`, 12 days, 39 s, build e1a8e75a = d30-bench with
unity/poc 54e1e72e merged: the D30 WP2 reference policy as the default and the D30 mechanics food accounting, explicit servings, made
food that spoils, ration from 2 units; the forage-only controls were run again on the same build): **1/12 PASS** (3 people, seed
900001). `--policy legacy` on the same build: **0/12**. Before the food accounting (30cc4281) the default was also 1/12 (the same world).

| people | default: failing criteria at day 12, by seed (900001, 900002, 900003) | investment phase, day 4 (not judged) | `--policy legacy`, day 12 |
|---|---|---|---|
| 3 | 1/3: PASS; C3,C4; C3,C4 | C3,C5; C3,C4; C3 | 0/3: C1,C3,C4,C6; C3,C4; C3,C4 |
| 6 | 0/3: C3,C4; C3,C4; C1,C3,C6 | C3,C4; C2,C3,C4; C3 | 0/3: C2,C3; C3,C4; C1,C2,C3,C6 |
| 9 | 0/3: C1,C2,C3,C4,C6; C3,C4; C1,C2,C3,C6 | C2,C3,C4; C3,C4; C2,C3 | 0/3: C2,C3,C4; C3,C4; C3,C4 |
| 15 | 0/3: C1,C3,C4,C6; C3; C1,C3,C6 | C3,C4; C3,C4; C3 | 0/3: C3,C4; C3; C2,C3 |

Seed 900001, main arm against the control, day 12 (default):

| people | needs % | nutrition / person-day | made % | nutrition / food-work tick | harvests | units shared (kin) | mean HHI |
|---|---|---|---|---|---|---|---|
| 3 | 69.4 vs 68.7 | 811 vs 402 | 58.9 | 2.42 vs 2.04 | 3 | 15 (15) | 0.49 vs 0.43 |
| 6 | 66.5 vs 68.6 | 584 vs 515 | 22.8 | 1.27 vs 1.76 | 5 | 68 (18) | 0.58 vs 0.63 |
| 9 | 68.3 vs 71.3 | 452 vs 524 | 0.0 | 1.36 vs 1.87 | 11 | 45 (0) | 0.52 vs 0.70 |
| 15 | 67.5 vs 69.6 | 584 vs 569 | 23.6 | 1.59 vs 1.93 | 20 | 154 (10) | 0.51 vs 0.70 |

**Why C3 fails (the breakdown, all 12 worlds summed, default).** The main arms eat 675,460 nutrition against the controls' 667,690
(+1%), but spend 417,125 food-work ticks against 308,074 (+35%). The forage side is close (242,136 ticks against the controls'
308,074). The difference is the chain side, 174,989 ticks:

| activity | share of chain-side ticks |
|---|---|
| wait (no interaction, not moving) | 53.1% |
| farm | 27.7% |
| walk | 8.4% |
| cook | 3.2% |
| mill/bake | 2.3% |
| build, water, other station, collect, forage, self, fetch, other | 5.3% |

- Idle chain-side ticks by the goal held: wait under Make Bread 40,254 and under Crop 34,357; walk under Make Bread 7,002. The person
  holds the goal, and its body does nothing visible.
- Chain episodes: 438 completed, 1,962 abandoned. The abandoned ones are 119,698 ticks, 68% of the chain side.
- Nutrition obtained by class: farm 1,524,345 (harvests at their food equivalent), forage 506,660, mill/bake 182,400, cook 33,600.
  Most of the harvest is not turned into eaten food: in 2 of 12 worlds no crop food is ever eaten, and made food is 0-59% of the diet.
- Invested, not yet eaten, at day 12: standing crops 15,600-124,800 food equivalent per world. Unprocessed food stock falls in every
  main arm (for example 213,000 to 86,250 at 15 people, seed 900001) and stays level or rises in every control. This line is never
  added into C3.
- Maintenance: no tool wore out in any community run (0 worn out, 0 replaced). Buildings have no wear rule (owner question M1).
- `--policy legacy`, the same sums: main 712,330 nutrition against the controls' 653,900, but 424,654 food-work ticks against 303,872.
  Its chain side is 157,426 ticks, 50.5% of them wait, and 2,793 chain episodes are abandoned (62% of the chain side).

Other readings (default):
- Starvation deaths in the main arm in 5 worlds (6 people 900003, 9 people 900001 and 900003, 15 people 900001 and 900003); in the
  controls in 4 (3 people 900001, 6 people 900001 and 900003, 9 people 900001).
- Need satisfaction is lower in the main arm in 7 of 12 worlds (C4).
- The one PASS (3 people, seed 900001) eats 811 nutrition per person-day, 59% of it made, at 2.42 nutrition per food-work tick against
  the control's 2.04.

The 4-day result before WP6 (build 7bc4436, the earlier policy and food accounting) was 0/12.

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

**Result, standard horizon** (`-Tier settlement -Seeds 900001,900002,900003`, 12 days, 310 s, build e1a8e75a: the reference policy
as the default and the D30 mechanics food accounting; the controls rerun on the same build): **0/9 PASS**. `--policy legacy` (251 s):
**0/9**, failing S2, S3 and S5 in every world. Before the food accounting (30cc4281) the default was also 0/9.

| world | seed | alive | needs % | nutrition / food-work tick | made % | sites completed | food stock start → end | day 12 | investment phase, day 4 |
|---|---|---|---|---|---|---|---|---|---|
| one | 900001 | 50/50 | 66.7 vs 68.5 | 1.59 vs 1.93 | 8.1 | 5 | 37,200 → 8,640 | FAIL S2,S3,S5 | S2,S3,S5 |
| one | 900002 | 50/50 | 67.8 vs 68.2 | 1.45 vs 2.34 | 2.9 | 2 | 37,200 → 9,130 | FAIL S2,S3,S5 | S2,S3,S5 |
| one | 900003 | 50/50 | 67.8 vs 68.3 | 1.57 vs 2.17 | 8.4 | 9 | 37,200 → 14,840 | FAIL S2,S3,S5 | S2,S3,S5 |
| two | 900001 | 78/80 (childbirth, wound) | 68.5 vs 69.1 | 1.55 vs 2.10 | 10.3 | 24 | 48,000 → 24,460 | FAIL S2,S3,S5 | S2,S3,S5 |
| two | 900002 | 79/80 (childbirth, wound) | 68.6 vs 68.4 | 1.77 vs 2.38 | 6.9 | 26 | 48,000 → 18,330 | FAIL S2,S3,S5 | S2,S3,S5 |
| two | 900003 | 79/80 (starvation) | 66.8 vs 68.3 | 1.54 vs 2.21 | 7.2 | 13 | 48,000 → 20,920 | FAIL S2,S3,S5 | S2,S3,S5 |
| three | 900001 | 89/90 (childbirth, starvation) | 68.4 vs 69.2 | 1.65 vs 2.08 | 14.0 | 20 | 54,000 → 38,520 | FAIL S2,S3,S5 | S2,S3,S5 |
| three | 900002 | 90/90 | 68.3 vs 69.5 | 1.65 vs 2.31 | 10.7 | 24 | 54,000 → 27,840 | FAIL S2,S3,S5 | S2,S3,S5 |
| three | 900003 | 90/90 | 66.4 vs 67.2 | 1.38 vs 2.16 | 10.1 | 15 | 54,000 → 14,550 | FAIL S2,S3,S5 | S2,S3,S5 |

S1 and S4 hold everywhere. S2, S3 and S5 fail everywhere (S5 failed in 7 of 9 before the food accounting: made food no longer
multiplies, so the made-food share is 3-14% and the stocked food is eaten down).

**Why S3 fails (all 9 worlds summed, default).** The main arms eat 4,511,470 nutrition and the controls 4,509,140 (the same), but the
main arms spend 2,868,607 food-work ticks against the controls' 2,058,430 (+39%). The forage side is close (1,946,726 against
2,058,430). The chain side adds 921,881 ticks: 70.5% wait, 11.7% walk, 5.0% collect, 4.1% build, 3.3% cook, 2.5% other station, 1.1% farm.
- Idle chain-side ticks by goal held: wait under Make Meat 349,851, Make CookedFish 128,937, Crop 126,332.
- Chain episodes: 486 completed, 12,076 abandoned (811,184 ticks, 88% of the chain side).
- Nutrition obtained by class: forage 4,006,020, cook 632,100, farm 294,172 (no mill/bake food).
- Crops: 5 of 9 worlds plant (first planting day 1.4-7.2); 4 eat crop food (day 5.0-11.0). World two seeds 900001 and 900003 and
  world three seeds 900001 and 900003 never plant.
- Invested, not yet eaten, at day 12: standing crops 0-62,400; unprocessed food stock rises in 8 of 9 main arms (for example 643,650 to
  734,425, three 900001) while the food stock (S5) falls in all 9: the settlements hold raw food they do not process.
- Maintenance: no tool wore out in any settlement run (0 worn out, 0 replaced). Buildings have no wear rule (owner question M1).
- `--policy legacy`, the same sums: main 4,591,520 against the controls' 4,626,050 nutrition, 2,713,842 against 2,113,699 food-work
  ticks; the chain side is 777,192 ticks, 69.0% wait, 85% in 9,041 abandoned episodes.

Other observations (as in the 4-day table): most traffic between settlements stays inside a faction, and sharing goes almost
entirely through stores, between non-kin, because the developed founders are unrelated adults. The 4-day result before WP6 (build
7bc4436, seed 900001) was also 0/3.

## Limits of the community and settlement tiers

- Maintenance is reported as tool replacement only (`Consumed(Wear)` events; a later recipe of the same tool is a replacement and its
  recipe interaction ticks are its labour). The workbook defines no decay, upkeep or repair for buildings, furnishings or roads
  (`Building.Condition` never changes in a run): owner question M1.
- 12 days covers two crop-to-food cycles but is still not a steady state; `--days N` lengthens a run (the time grows roughly linearly
  with days times people: the community tier takes about 50 s, the settlement tier about 6 minutes for 3 seeds).
- The breakdown classifies a tick by the interaction under way (InteractionStarted and its duration). Short controls (TAKE, DROP,
  deposits) start no interaction and fall into walk or wait. "Wait" means the person holds the goal and its body does nothing visible;
  the breakdown does not say why (a refused control, a decision interval, a busy station). That is the next question for the planner.
- Store-mediated sharing attributes a merged lot to its last contributor.
- Labour counts completed interactions only: an interrupted one is not counted, and walking is excluded.
- At 9 and 15 people the stock does not all fit in the stores; the gaps are reported per world.
- The children are born through the sim's birth path at tick 0 and then aged. They start with no knowledge, as any child does.


## WP6: lead rulings for the individual tier (build 2cb2428b)

Three rulings from the lead. None changes what a PASS means for the person's competence.

1. **The END use is in the world.** A chain's world must hold the physical means for the use of what it makes, known and reachable like
   its stations (`ChainDef.PurposeDesigns`, placed by `CompetenceWorld` like the stations, listed per run as "END use"; no link and no
   labour is counted there). Added:
   - **metallurgy** (iron bar): the smithy BLD-017 (1010 bar + log -> felling axe) and the log collector BLD-005 (the logs, and where the
     axe is used).
   - **mining** (ore, coal, stone): the forge BLD-061 (1021 ore + charcoal -> iron bar), the smithy BLD-017, the log collector BLD-005,
     the primitive hearth BLD-054 (charcoal 1051), the stone workshop BLD-055 (1069 log + stone -> stone axe), the lime kiln BLD-016
     (21017 stone + water + coal -> mortar) and the well BLD-010 (its water).
   - Every other chain already had its END use: food and drink are eaten, the jug is filled at the chain's well, the cleaning cloth
     wipes the person, armour and weapons are worn, the felling axe is used at the tools chain's log collector, construction completes.
   - The world builder prefers a seed where every station and every END-use building stands, then one where every station stands. No
     mining seed in reach places the log collector, so all three mining seeds run in world seed 900007 (its gap is reported).
2. **Weapon.** The lone `weapon` world keeps its line, labelled `no purpose: not made`: nobody to fight and no hunting row, so
   declining to make a spear is correct, never a PASS. The new `weapon-threat` world keeps a second adult (the founder of the nearest
   other settlement, set beside the person) who strikes the person once with the empty hand at tick 0. That strike is a fixture control
   through the motor, recorded and tested; after it the person's struck-by memory names the second adult. Both then act on their own,
   and the run uses `--social 1`, the WP4 option under which a blow felt makes a weapon worth something. Hunting game comes later, if
   catalogue A adds hunting rows.
3. **Alternative products.** A make link accepts the other recipes at the same station whose product serves the chain's purpose the
   same way. The purpose is read from the catalogue interaction rows (`CompetenceChains.Purpose`):
   - eaten: the Self rows with Eat, by channel
   - used: the rows on things other than people
   - armed: an Equip row, weapon or armour
   - a tool: its multipliers

   The table prints the declared set, which product was made, and two columns: **auto**, the family count (the use of any declared
   product), and **strict**, the named product only. They are never pooled. The use link is unchanged: strong beer that is never drunk
   still fails. Declared sets:
   - pottery: jug 1137 or infusion pot 1100
   - beer: 1003 or strong beer 1036 (L2)
   - cook-fish and cook-meat: each other's product at the hearth
   - ration: the tavern's snack and meal (L2, L3)
   - armour: 11083 or small shield 1081
   - weapon: the sword 1076 and the level-2 and level-3 axes of the smithy

Result, 3 seeds (900001-900003), about 11 s for each policy. Build e1a8e75a: unity/poc 54e1e72e merged, so explicit servings and made
food that spoils. The same tables at 2cb2428b, before that merge, were default 18/45 (strict 17/45) and legacy 13/45.

| chain | mech | default auto | default strict | legacy auto | legacy strict | default, per seed |
|---|---|---|---|---|---|---|
| agriculture | 3/3 | 2/3 | 2/3 | 3/3 | 3/3 | P, P, flour 1110 |
| pottery | 3/3 | 1/3 | 1/3 | 0/3 | 0/3 | P (jug); a pot and a jug made, neither filled; charcoal 1051 |
| water | 3/3 | 3/3 | 3/3 | 0/3 | 0/3 | P, P, P |
| textiles | 3/3 | 0/3 | 0/3 | 0/3 | 0/3 | wool 1056 (all) |
| cook-fish | 3/3 | 3/3 | 3/3 | 3/3 | 3/3 | P (cooked fish) |
| cook-meat | 3/3 | 3/3 | 3/3 | 3/3 | 3/3 | P (meat) |
| beer | 3/3 | 0/3 | 0/3 | 0/3 | 0/3 | beer 1003 (all) |
| ration | 3/3 | 0/3 | 0/3 | 0/3 | 0/3 | ration 11030, cooked fish 1054, cooked fish 1054 |
| mining | 3/3 | 0/3 | 0/3 | 0/3 | 0/3 | collect IronOre (all) |
| metallurgy | 3/3 | 0/3 | 0/3 | 0/3 | 0/3 | charcoal 1051 (all) |
| tools | 3/3 | 0/3 | 0/3 | 0/3 | 0/3 | felling axe 1010, felling axe 1010, use |
| armour | 3/3 | 3/3 | 3/3 | 3/3 | 3/3 | P (light armour) |
| weapon (lone) | 3/3 | no purpose: not made (3/3) | | no purpose: not made (3/3) | | not a PASS |
| weapon-threat | 3/3 | 0/3 | 0/3 | 0/3 | 0/3 | iron spear 1077 (all) |
| construction | 3/3 | 0/3 | 0/3 | 0/3 | 0/3 | upgrade placed, site placed, upgrade placed |
| **total** | **45/45** | **15/45** | **15/45** | **12/45** | **12/45** | |

Readings:
- On the same 14 chains (without weapon-threat), default 15/42 and legacy 12/42. The mechanics agent measured 15/42 on its own branch.
- Ration went from 1/3 to 0/3 under the explicit food accounting: a ration from cooked fish now needs 2 units and only buys keeping.
  Agriculture went from 3/3 to 2/3.
- Family against strict: at 2cb2428b the one family-only PASS was pottery seed 900002 (an infusion pot made and filled). At e1a8e75a
  that person makes a pot and a jug and fills neither, so the two counts are equal.
- The END-use buildings did not move metallurgy or mining. With the default, an intermediate is made only as a step of the plan of a
  product the person values (recipe purposes off). The planner gives the iron bar "no value" in every seed (probe), and it does not
  value the felling axe either (tools fails at the axe). In the mining world the person never collects ore; its goals are an upgrade
  and light armour.
- weapon-threat: the blow is felt (the setup strike is accepted, and on seed 900001 the person strikes back: Strike 622 goal ticks).
  The probe now shows a value for the spear, where the lone world shows only "no value". But on seeds 900001 and 900003 it reads
  "input cost exceeds value"; on seed 900002 "no value" leads (1,076) beside a smaller valued count. The WP4 weapon value grows with the
  conflicts the person has experienced, by aggression (`ArmsValue`), and one blow felt is one conflict: by the formula it is worth
  tens, below the cost the planner puts on the bar and the log. Not made. This is the planner's own weighing, not a world gap.
- The agriculture PASS does not need the flour link (2cb2428b, seeds 900001 and 900003): the person bakes 1029 (wheat straight to bread)
  and eats it. PASS reads the use; the links table shows the route.

## WP6: station families and the six-column catalogue audit

**Station families** (`CompetenceChains.Families()`, `--chain stations`): one chain `station:BLD-xxx` per building with recipes (21),
every recipe of it one link (a crop recipe: plant and harvest), a filled water jug carried when any recipe needs water. The links are
independent: a failing link is recorded and the next one runs (the carry is emptied between links). Stations whose recipes need a
higher level are raised to it by the fixture (`Buildings.SetLevel`, a setup step, recorded). Stock goes to the hall store, then the
settlement's other stores, then the ground at the hall (recorded as "on the ground at the hall"). The use is "made": every link done.

Result (3 seeds, 11 s, build e1a8e75a): **mechanical 63/63 PASS** (every recipe of every station is physically possible through the
twelve controls); **autonomous 5/63** with the default (BLD-033 Farm 3/3, BLD-011 Bakery 1/3, BLD-018 Brewery 1/3), **3/63** with
`--policy legacy` (BLD-033). At 30cc4281, before the food accounting, the default was 3/63. The autonomous family runs give one
person every input of every recipe of a station at once, for 4 days. Many outputs are not valued by the default planner (see the
planner column below), so this reads what the person does with them; it is not a fair chain test. The original chains are in the
lead-rulings section above.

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
| objects (139) | yes 131, no 7, n/a 1 | yes 124, no 7 | yes 130, no 1 | yes 97, partial 27, no 7 | yes 25, partial 18, no 88 | yes 7, partial 45, no 79 |
| buildings (65) | yes 58, no 6, n/a 1 | yes 29, no 29 | yes 58 | yes 58 | yes 12, partial 7, no 39 | yes 5, partial 32, no 21 |
| recipes (123) | yes 123 | yes 123 | yes 123 | yes 90, partial 33 | yes 7, partial 17, no 99 | yes 1, partial 33, no 89 |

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
- Autonomous yes (every seed; default, build e1a8e75a): 25 objects, 12 buildings and 7 recipes (bread, wheat, cooked fish, meat,
  toy, toy cart, light armour from hide).
- Integrated yes (all 21 worlds): wood, water, mushrooms, roots, wild vegetables, charcoal, water jug; communal hall, scout's hut, well,
  hay gatherer's shelter, primitive hearth; recipe charcoal.
- The audit reads the default-policy runs (`out/competence`); the legacy runs are in `out/competence_legacy` and are not audited.

### Catalogue A and B in the audit (measured 5 Dec on unity/poc 9ab399c8)

Measured on build 9ab399c8, catalogue A job 3 and R162, with the audit change of this section not yet committed. The catalogue is
137 objects, 50 buildings, 128 recipes and 732 interaction rows (counted from the generated catalogue; the audit prints it).
`CatalogueAudit.BatchFunctions` lists 21 functions that catalogue A and B made work. Each names its scripted fixtures in
`D30CatalogueATests` / `D30CatalogueBTests` and copies the planner need from D30_CATALOGUE_A.md / D30_CATALOGUE_B.md.

- **Mechanical yes**, from the named fixture. The audit checks that the test method exists; the verification set runs both classes.
  - A: bow with arrows, sling, message token, tally token, rattle alarm, watch post, stall exchange, shared play, hunting spear on
    rabbit, market BLD-036 (a fixture venue; strangers exchange), memorial stone (name the dead, the reader remembers).
  - B: ferry, ship, ferry yard, shipyard, port, passengers, fish basin, living fish, cattle draught, shearing that keeps the sheep.
- **Planner, autonomous and integrated read no** for every function, with the need as the blocker.
  - A row whose only function is the batch's reads planner no: bow, sling, arrow, the tokens, alarm, watch post, ferry, ship, both
    yards, port, market, basin, living fish, and recipes 1073, 1074, 1086, 1096, 1128 and 1139.
  - A row with other functions keeps its own planner cell plus the note "not planned": hunting spear, sheep, cattle, strategy board,
    food stall, memorial stone and recipe 1056.
  - The market needs Mortar and Blackwood, which the brain's depth-2 material gate never reaches.
- **Reachable** is each row's own fixpoint cell (seed 900001, worlds one, two and three).
  - The living fish is reachable through its Capture row: a fish raw node, the fisher's shelter, and water in a vessel. The capture
    step is new in the audit's reachability fixpoint.
  - With R162 (berths may stand on shore water points, and the scenario builder places them), more of the water-transport rows are
    reachable:
    - the ferry yard stands in world one;
    - the shipyard stands in world three, so the ship and recipe 1074 are now reachable on 900001;
    - the market stands in world one.
  - **The port BLD-050 is still not reachable**: no world has a legal Coast node for it. A Coast node must be land with no building,
    site, forage place or raw node on it or next to it, and in HQ mode it must lie inside the faction's area (`Sites.SiteStatus`).
    The scenario builder places no port.
- **Alias rows** (the catalogue's `aliasOf`, 14 rows: 12 level aliases, OBJ-120 and BLD-062):
  - labelled "alias row ... counted with its parent";
  - counted on their own `aliases` line, never as objects or buildings, so the buildings line counts 52 rows (50 defined, 2 not
    defined: BLD-003 and BLD-007).
- **Owner decisions** that block rows have their own table, and each blocked row's outstanding entry says `[owner decision: ...]`.
  They are: land vehicles / carts, Gamekeeper's Hut, Ranger's Hut, sun marker, seasons / weather, animal life cycle, building wear
  and repair (M1), weapons for hunting, story circle, climbing frame, low jump platform.
- **Outstanding rows** (seed 900001; each entry gives its cell's evidence as the blocker):

  | defined | mechanical | reachable | planner | autonomous | integrated |
  |---|---|---|---|---|---|
  | 5 | 36 | 3 | 103 | 302 | 331 |

  - The run columns read the reference-policy tier runs of the same build: individual, station families, community and settlement,
    seeds 900001-900003 (see "Tier tables on 9ab399c8" below).
  - **Regenerated on db062dc5** (merge eed27d41): defined 5, mechanical 36, reachable 3, planner 103, autonomous 301,
    integrated 331. The committed ROW_STATUS is this one, and its run columns read the db062dc5 reference tier runs.
  - Split of those counts. The alias rows and the 21 catalogue functions are counted apart:

    | column | rows | alias rows | catalogue functions |
    |---|---|---|---|
    | defined | 3 | 2 | 0 |
    | mechanical | 24 | 12 | 0 |
    | reachable | 2 | 0 | 1 |
    | planner | 82 | 0 | 21 |
    | autonomous | 268 | 12 | 21 |
    | integrated | 298 | 12 | 21 |
  - Reachable: the port (as a row and as the catalogue B function) and waste.
  - Defined: the sun marker, Gamekeeper's Hut and Ranger's Hut (owner decisions), and the two retired alias rows.
- Test: `CompetenceTests.CatalogueAudit_BatchFunctions_FixturesNamed_PlannerNo_AliasesCountedApart`. With no named functions the audit
  is unchanged (the existing not-measured test still holds).

## WP6: abandoned chain episodes by cause (build 356f8e9b)

The community and settlement output now gives every abandoned chain-side episode one cause (`FoodWorkBreakdown.Causes`, read-only;
a test checks that the causes add up to the abandoned episodes and their ticks). The cause is the first of these that the person met
during the episode:
1. **route set aside**: the planner set a recipe route aside because its input could not be come by.
2. **input missing on arrival**: a USE or TAKE was refused NotEnough, at its start or at its completion.
3. **station or plot occupied**: a USE or TAKE was refused Occupied or Busy.
4. **product taken by another**: a lot the person made in the episode was moved by someone else.
5. **interrupted by a need**: the goal ended for Relieve or sleep. This is split into **then resumed** (the person's next chain episode
   is the same goal) and **not resumed** (another goal, or none).
6. **goal changed, no cause seen**: none of the above. The goal it changed to is listed, top 5.

Smoke runs only, not the standard tables (12 days, seed 900001, before the next merge):

| world | route set aside | input missing | occupied | need, not resumed | need, resumed | goal changed (top) |
|---|---|---|---|---|---|---|
| community, 3 people | 0 | 0 | 0 | 8 | 16 | 41 (Upgrade 19, Crop 14) |
| community, 15 people | 2 | 2 | 0 | 45 | 51 | 244 (Crop 146, Upgrade 85) |
| settlement world one | 9 | 71 | 1 | 79 | 374 | 183 (Crop 96, Upgrade 65) |

No product was taken by another in these runs. The full tables are rerun after the next merge.

## WP5: integrated scenario list (prepared, not run; held for the lead)

Each scenario runs in three stages, all with seeds 900001-900003, the default policy and `--policy legacy`:
1. A **smoke** run of 2-4 days: does the world build, and does the activity start at all.
2. The **standard** 12 days.
3. A **generations** run (`god-train research`), only for configurations that pass the 12-day run or are diagnostically useful.

What is measured and what counts as demonstrated is fixed here, before any run. Every measure is read from events by a read-only
observer: the community observer, `Evidence`, the food-work breakdown, `SocialLedger`. The settlement tier takes a scenario key
(`--worlds`); the WP5 keys `agri` and `metal` are now world keys (below). Each scenario has a forage-only control (arm F)
where food is involved. The criteria are judged on the main arm against that control; "K/N" counts seed-worlds.

**Prepared (not run).** Every scenario is a named entry:
`AgentScripts/competence.ps1 -Tier wp5 -Scenario <name>` (`god-train competence --tier wp5 --scenario <name>`), smoke days by
default, `-Days N` to extend, seeds 900001-900003, `-Policy both` (the default policy and `--policy legacy`). It prints the
scenario's fixed criterion, then PASS, FAIL or NOT EVALUABLE (with the reason) per seed and policy, and the measures behind it.
`-Scenario list` lists them. This is autonomous evidence (the heuristic person: scripted reasoning, not learned) and is never
pooled with the mechanical fixture evidence. Names: `developed`, `wilderness`, `agri`, `metal`, `construction`, `exchange`,
`investment`, `acquisition`, `consequences`, `generations`.

- **World keys.** `agri` = `dev:1,full:1,stock:6,founders:10,farms:2` (world one plus two farms; `full:1` places the first).
  `metal` = `dev:1,full:1,deposits:1,metal:1,stock:6,founders:10`: world one's build. The first definition left out `full:1`, but
  the smelting works burn charcoal, which only the charcoal kiln (BLD-014) makes, and only `full:1` places it; coal (BLD-040) is
  taken by no smelting recipe (only by the lime kiln's mortar). Test `CommunityTests.SettlementWorld_Wp5Keys_HaveTheirStations`:
  agri has one's farms plus 2, each a station; metal has every metal-working design and every deposit design is placed or reported.
- **Metal geography (a finding for the owner).** On seeds 900001-900003, faction 0 can place an iron mine (BLD-043) only on 900002,
  and a coal, copper or gold mine on none; the tin mine on all three. Geography limits metal on most seeds. Lead ruling: the criterion
  stays "an iron or bronze tool"; the metal scenario's seeds are chosen by a deterministic forward search from 900001: the first
  three on which faction 0 can place an iron mine (or both a copper and a tin mine) and a smelting fuel route exists (a station in
  the world making charcoal from a collected input). Result: **900002, 900007, 900013**. Skipped: 900001, 900003, 900004, 900005,
  900006, 900009, 900010, 900011 (no iron mine, nor copper and tin), 900008 and 900012 (that, and no charcoal route: no log source).
  Of the 13 seeds looked at, 3 can make an iron tool and none bronze. `god-train competence --tier wp5 --scenario metal
  --seed-search 1` prints the search; every metal run prints it.
- **Measurement bug fixed: "invest tools made" was always 0.** It counted the wares of the tool rows' sources, but a Tool row's
  argument is the tool's object catalogue id, not a ware; cast to a ware it named no real ware (1068, 1018, ...), so no made tool ever
  matched. Now the tool wares are the rows' objects' wares plus every ware with a tool multiplier: StoneHammer, Hammer, HuntingSpear,
  BreadPaddle, FireTongs, WoodTongs, KitchenTools, Scythe, Shovel, CookingGrate, InfusionPot, GrindingStone, Axe, StonePick,
  FellingAxe, FishingRod, Pick. Before/after on one run (settlement world one, seed 900001, 4 days, default policy; the same state
  hash 5629362630310903763 both times): "invest tools made" 0 -> 1 (the InfusionPot made). Every earlier table's "invest tools made"
  is therefore 0 by this bug, not by the people.
- **The same observer on `heuristic` and `research`.** `god-train heuristic ... --community-obs 1` adds `Community` (the tiers' arm:
  needs, nutrition, food-work breakdown, abandonment causes, sharing ledger, maintenance line, the WP5 counts) to the result JSON, the
  founders split from the later-born; the JSON is unchanged without it. `god-train research ... --community-obs 1 [--era-days 100]`
  writes one line per era to `community_eras.jsonl` (a fresh observer each era; a resume starts a new era), founders and later-born
  apart (alive, recipes completed, recipe kinds, made units, labour ticks). Both are runner options, not part of the run spec. Proof
  that they are read-only: `CommunityTests.HeuristicRun_CommunityObs_SameDayHashes` (world one, the day hashes and the end hash with
  and without) and `CommunityTests.Research_CommunityObs_SameHashes_OneLinePerEra` (hashes.csv equal).
- **`--know-every 0` is not "nobody".** From the code (HRunSpec.KnowsAtStart, RunSetup.GrantStart): an adult founder is given every
  recipe when `KnowEvery <= 1` or its id is a multiple of N. So 0 and 1 (the default) give every founder every recipe. Nobody is
  given recipes with `--know-every N` for N above every person id; the investment arm uses `--know-every 1000000000` (designs are
  still given, `--know-what recipes`). Test `CommunityTests.KnowEvery_ZeroIsEverybody_LargeIsNobody`.
- **New counts** (read-only, in every arm): tool uses by ware, raw collected by ware, new sites, upgrades and roads completed,
  shelters and stations completed, goods by route (made, collected, foraged, from stores, handed over, taken by force), forced takes
  answered by the victim's strike within a day, eaten nutrition (all, crop food), eaten made food whose maker is known and made by
  another household, flows between factions by direction, spoiled food units, the first day of a shelter, station, recipe and
  recipe-made food eaten.
- **Approximations, printed with the verdicts.** Metal: ore collected, a bar made and the tool made in the same run; lots are not
  traced from ore to tool. Aggressive acquisition: only the victim's strike is linked to a forced take; refusals and retreats are
  policy counters, printed, not judged. Investment and generations run in-process on the settlement world (the same sim and options,
  not `god-train research`); their windows (20 days, the founders' deaths, 200 days after) make shorter runs NOT EVALUABLE.

1. **Developed and wilderness.**
   - Commands:
     - `god-train competence --tier settlement --worlds one,two,three --seeds 900001,900002,900003 --days 3`, then `--days 12`
     - `god-train heuristic --tribes 2 --persons 8 --days 3|12 --seeds 900001,900002,900003` (wilderness: no scenario)
     - generations: `god-train research --scenario dev:1,full:1,stock:6,founders:10 --days 300 --seed 900001 --stats-every 10 --checkpoint-every 50 --community-obs 1`, and the same with no scenario; smoke: `-Tier wp5 -Scenario developed` and `-Scenario wilderness`
   - Measured: survival, needs, nutrition per person-day and per food-work tick, made share, designs and recipes in use (`Evidence`).
     In wilderness, also the first shelter, the first station and the first recipe.
   - Demonstrated:
     - developed: every person alive but for old age, childbirth and wounds, and need satisfaction within 1 point of the control (3/3).
     - wilderness: a shelter and a station built, and one recipe-made food eaten by day 12 (K/N reported).
2. **Agricultural economy.**
   - Commands: `-Tier wp5 -Scenario agri` (world key `agri`), 3 and 12 days; generations as above.
   - Measured: plantings, harvests, the crop-to-food cycle, crop food eaten, the food-work breakdown and abandonment causes, invested
     not yet eaten.
   - Demonstrated: C3 (nutrition per food-work tick above the forage control) with crop food at least 25% of the diet, on 2 of 3 seeds.
3. **Mining to metal tool.**
   - Commands: `-Tier wp5 -Scenario metal` (world key `metal` = world one's build; seeds 900002, 900007, 900013 by forward search), 4 and 12 days.
   - Measured: ore and coal collected, bars smelted, tools made, tools used (a completed interaction with the tool), the tool's
     speed-up on its target.
   - Demonstrated: one metal tool made from ore collected in the run and used in at least 10 interactions, on 2 of 3 seeds.
4. **Construction, roads and upgrades.**
   - Commands: `--worlds one` (`full:1`), 4 and 12 days.
   - Measured: sites placed and completed, upgrades placed and completed, roads, material units and labour.
   - Demonstrated: a site, an upgrade and a road segment each completed, on 2 of 3 seeds.
5. **Exchange and interdependence.**
   - Commands: `--worlds two,three` (two and three factions), 4 and 12 days, with `--trade-value 1 --surplus-offers 1` and without.
   - Measured: goods moved between settlements and between factions (flows), people-to-people transfers (`SocialLedger`), the share
     of eaten food that another person made.
   - Demonstrated: at least 10% of eaten made food was made by someone of another household, and flows between factions in both
     directions, on 2 of 3 seeds.
6. **Investment and technological advantage.**
   - Commands: `-Tier wp5 -Scenario investment -Days 100` (world one; the arm without is `--know-every 1000000000`: nobody given
     recipes. The earlier `--know-every 0` was wrong: it gives everybody every recipe.)
   - Measured: tools made and in use, recipes in use, labour per unit of output for the same recipe early and late.
   - Demonstrated: labour per unit of output falls by at least 10% between the first and the last 20 days for a recipe with a tool,
     and the arm with the tools outlives or out-eats the arm without them.
7. **Cooperative and aggressive acquisition.**
   - Commands: `--worlds two`, 4 and 12 days, `--social 0` and `--social 1`; `god-train social` (WP4 benches) as the reference.
   - Measured: demands, threats, yields, refusals, strikes, wounds, shares and gifts, and goods by acquisition route (made, collected,
     given, taken).
   - Demonstrated, as two separate lines (never pooled):
     - cooperative: units given or shared at least equal to the units taken by force.
     - aggressive: a taking by threat or force followed by the victim's response (refusal, retreat, retaliation).
8. **Material consequences.**
   - Commands: the same worlds, 12 days and generations.
   - Measured: spoiled food, rotted crops, worn-out tools and their replacement (the maintenance line), deaths by cause, stock against
     population.
   - Demonstrated: worn-out tools are replaced (replaced / worn out at least 0.5), and spoilage is below 20% of made food, on 2 of 3 seeds.
   - Buildings: no wear rule, owner question M1.
9. **Continued production after the founders die.**
   - Commands: `god-train research --scenario dev:1,full:1,stock:6,founders:10 --days 3000 --seed 900001 --checkpoint-every 100
     --community-obs 1 --era-days 100` (two seeds more if the first passes); short checks: `-Tier wp5 -Scenario generations -Days N`.
   - Measured: per generation (founders, children, grandchildren), recipes known and completed, designs built, made share of food,
     population.
   - Demonstrated:
     - after the last founder dies, the born generations complete at least half of the recipe kinds the founders completed in their
       last 100 days;
     - made food stays above 10% of the diet for 200 days after;
     - the population does not fall below half its peak.

### WP5 smoke baseline (build 54440aa4)

**Baseline before the reference policy's C3 work, catalogue B and social landed.** This is a plumbing and baseline pass only: the
smoke days of each entry, seeds 900001-900003, the default policy and `--policy legacy`, run with
`god-train competence --tier wp5 --scenario <name> --policy both`. The metal entry uses seeds 900002, 900007 and 900013, chosen by
the forward search. No 12-day or generations run was made. The cells count seeds; "first failing measure" is the first part of the
criterion that fails. The evidence is autonomous (the heuristic person), never pooled with the mechanical fixtures.

| entry | days | default policy | legacy | first failing measure |
|---|---|---|---|---|
| developed | 3 | one 3/3, two 2/3, three 2/3 PASS | 3/3 on each world | needs within 1 point of the control: two and three on seed 900003 are 1.40 and 1.51 below (default). Nobody died but of a wound (one, two 900001) |
| wilderness | 3 | NOT EVALUABLE 3/3 | NOT EVALUABLE 3/3 | the window is "by day 12". A shelter is built by day 0.2-0.4 on every seed; no station, no recipe and no recipe-made food yet |
| agri | 3 | FAIL 0/3 | FAIL 0/3 | C3: nutrition per food-work tick is 1.15-1.59 against the control's 2.36-2.61. Crop food is 0-4.7% of the diet; 0-9 plantings, no harvest (wheat grows 3 days; one crop-to-food cycle is 5.3 days) |
| metal | 4 | FAIL 0/3 | FAIL 0/3 | no ore collected, no bar, no metal tool, on every seed |
| construction | 4 | FAIL 0/3 | FAIL 0/3 | no upgrade completed and no road completed. New sites completed: 2-4 (default), 1-5 (legacy). 5-8 upgrades placed |
| exchange | 4 | plain 1/3 + 1/3, trade 1/3 + 1/3 (two + three) | plain 2/3 + 2/3, trade 2/3 + 2/3 | flows between factions in one direction only, or none. Made food eaten by another household is 48-66% everywhere (passes). The trade options change almost nothing in 4 days (shared units 217 against 216 at most) |
| investment | 4 | NOT EVALUABLE 3/3 | NOT EVALUABLE 3/3 | the labour-per-unit window needs 40 days. At day 4 the no-recipes arm eats more per person-day (518-553 against 484-501, default) |
| acquisition | 4 | social0: cooperative 2/3, aggressive 0/3; social1: 0/3, 0/3 | social0: 0/3, 0/3; social1: cooperative 3/3, aggressive 1/3 | aggressive: no forced take of a person's goods (one, legacy social1 seed 900003, answered by a strike). Cooperative: nothing handed over |
| consequences | 4 | FAIL 0/9 | FAIL 0/9 | no tool wore out on any seed-world, so replacement cannot be shown. Spoiled food is 17-54% of made food (default) and 10-61% (legacy) |
| generations | 4 | NOT EVALUABLE 3/3 | NOT EVALUABLE 3/3 | all 50 founders alive at day 4. 0-4 born, alive; no recipe by the born yet |

**Lengths that would make the NOT EVALUABLE entries evaluable**, with their wall time from the smoke runs (both policies, 3 seeds,
this machine):
- wilderness: 12 days. 9 s for 3 days, so about 40 s.
- investment: 40 days. 31 s for 4 days, so about 5-6 min, more as the population grows.
- generations: the last founder's death plus 200 days, a day not known in advance; world one runs at about 0.9 s per day per run.
  Its home is `god-train research --community-obs 1` (one seed first, as the scenario says), not the smoke tier.
- agri is judged at 3 days, but one crop-to-food cycle is 5.3 days, so its FAIL at smoke is expected; 12 days is its real test.
  On these runs the 12 days cost about 2 min.

Other notes:
- The investment summary line of `wp5_investment.txt` at 54440aa4 printed a garbled count. The per-seed lines are right, and the
  summary is fixed in the next commit.
- World three reports "no room for BLD-033 in faction 2" (geography; the same as before).

Catalogue A and B rows have fixture evidence in the audit (see "Catalogue A and B in the audit").

## Tier tables on 9ab399c8 (measured 5 Dec)

Build: unity/poc 9ab399c8 (catalogue A job 3: market and memorial stone; R162: berths on shore water points, and the scenario
builder places them, so 110 of 276 developed3 building positions moved). The only uncommitted change was the audit, which the
runs do not read ("+dirty" in the output).

- Seeds: 900001-900003, both policies.
- Reference (the default): `competence.ps1 -Seeds 900001,900002,900003 [-Tier ...]`, written to `out/competence`.
- Legacy: the same command with `-Extra '--policy,legacy'`, written to `out/competence_legacy`.
- The station families were run with the reference policy only.
- The forage-only controls were rerun on the same build.

| tier | reference | legacy | first failing criteria (reference) |
|---|---|---|---|
| individual (15 chains x 3 seeds) | autonomous 17/45, mechanical 45/45 | autonomous 12/45, mechanical 45/45 | 0/3: textiles (wool 1056), beer, ration, mining (collect iron ore), metallurgy (charcoal 1051), weapon (no purpose: correct, never a PASS), weapon-threat (iron spear 1077), construction (upgrade or site placed, not completed). Tools 1/3, agriculture 2/3, pottery 2/3 |
| station families (23 x 3 seeds) | autonomous 5/69, mechanical 69/69 | not run | |
| community (3, 6, 9, 15 people, 12 days) | 1/12 (3 people 1/3) | 0/12 | C3 (nutrition per food-work tick below the control) on 10 of 11 failing worlds; C1 and C6 in three worlds, C4 in four, C2 in three |
| settlement (one, two, three, 12 days) | 0/9 | 0/9 | S2, S3 and S5 on every world, both policies. Made food is 3.4-15.4% of the nutrition eaten (reference), 7.0-17.1% (legacy). Nutrition per food-work tick: main 1.45-1.72 against the control's 1.92-2.37 (reference) |

- Legacy individual: agriculture, cook-fish, cook-meat and armour pass 3/3; every other chain 0/3.
- Reference against legacy:
  - The reference policy is ahead on the individual tier (17 against 12) and the community tier (1 against 0).
  - Both policies fail every settlement world.
  - The reference policy's settlement made-food share is lower than legacy's on 8 of 9 worlds.

## WP5 at 12 days on 9ab399c8 (measured 5 Dec, reference policy)

`competence.ps1 -Tier wp5 -Scenario <name> -Days 12 -Policy reference`, written to `out/wp5_12`. The seeds are 900001-900003, except
metal, which uses 900002, 900007 and 900013 from the forward search. Legacy was run only where a scenario passes or the comparison
is diagnostic (developed, exchange, acquisition), written to `out/wp5_12_legacy`.

Two entries were not run:
- generations (the founders' deaths plus 200 days);
- the 40-day investment, because its 12-day form does not pass (below).

| entry | reference, 12 days | legacy, 12 days | first failing measure (reference) |
|---|---|---|---|
| developed | one 2/3, two 2/3, three 2/3 PASS | one 2/3, two 2/3, three 2/3 PASS (one 900003 gap -2.08; two 900001 and three 900001 one death by starvation each) | needs gap to the control: one 900003 -1.95, two 900001 -1.18. three 900001: one death by starvation. Other worlds within 1 point |
| wilderness | FAIL 0/3 | not run | a shelter by day 0.2-0.4 on every seed, but no station, no recipe and no recipe-made food in 12 days |
| agri | FAIL 0/3 | not run | C3: nutrition per food-work tick 1.41-1.46 against the control's 1.92-2.35. Crop food is 1.0-3.6% of the diet from 20-33 plantings and 13-20 harvests. 1,027-1,925 abandoned chain episodes |
| metal | FAIL 0/3 | not run | no ore collected, no bar, no metal tool on any seed. World gaps: several deposit designs cannot be placed by faction 0 (geography) |
| construction | FAIL 0/3 | not run | no upgrade and no road completed. New sites completed 4-9, sites placed 12-22, upgrades placed 5-7 |
| exchange | two: plain 1/3, trade 1/3; three: plain 3/3, trade 3/3 | two: plain 2/3, trade 2/3; three: plain 2/3, trade 1/3 | two 900002: flows one way only (0 -> 1, 32). two 900003: no flow between factions. Made food eaten by another household is 42-59% everywhere (passes) |
| investment | NOT EVALUABLE 3/3 (needs 40 days) | not run | at day 12 the no-recipes arm eats more per person-day (510.6-526.3) than the recipes arm (502.9-514.6). The recipes arm made 1-4 tools and completed 33-64 recipes. So the 40-day run was not made |
| acquisition | cooperative 3/3 (social0 and social1); aggressive 0/3 (both) | cooperative 3/3 (both); aggressive 0/3 (both); one forced take (social1, 900003, 2 units) still fails the criterion | aggressive: no forced take of a person's goods on any seed (0 takes). Cooperative: 4-19 units handed over |
| consequences | FAIL 0/9 | not run | no tool wore out on any seed-world, so replacement cannot be shown. Spoiled food 93-254 units per world; deaths: childbirth, one wound, one starvation |
| generations | not run | not run | (instruction: not before the shorter entries pass) |

Against the smoke baseline (54440aa4, 3-4 days):
- Exchange world three now passes 3/3 in both variants; before it was 1/3.
- Acquisition cooperative is now 3/3 with both social settings; before it was 2/3 and 0/3.
- Agri, metal, construction and consequences still fail at 12 days for the reasons the smoke gave.
- Wilderness is now evaluable and fails: no station in 12 days.

## Tier tables and WP5 on db062dc5 (measured 5 Dec)

Build: unity/poc db062dc5, which is 9ab399c8 plus the reference policy's last checkpoint (a failed make returns when its own crop
ripens; the stack's water vessel is kept). It was merged into d30-bench as eed27d41 and built clean; the runs were made on that
merge.

- Seeds: 900001-900003, reference policy only. The legacy policy is identical to 9ab399c8 by the brain agent's statement (no
  legacy pin moved), so its columns are the 9ab399c8 values and were not rerun.
- The forage-only controls were rerun on the same build.

| tier | reference, db062dc5 | reference, 9ab399c8 | legacy (= 9ab399c8) | cross-check (brain agent, db062dc5) |
|---|---|---|---|---|
| individual | autonomous 18/45, mechanical 45/45 | 17/45, 45/45 | 12/45, 45/45 | 18/45: agrees |
| station families | autonomous 5/69, mechanical 69/69 | 5/69, 69/69 | not run | |
| community | 1/12 (3 people 1/3); 3 deaths; mean nut/fwt 1.862 | 1/12 | 0/12 | 1/12, 3 deaths, 1.862: agrees |
| settlement | 0/9 (S2, S3, S5 everywhere); 5 deaths; 68 harvests; mean nut/fwt 1.552 against the controls' 1.92-2.37 | 0/9 | 0/9 | 1.552, 5 deaths, 68 harvests: agrees |

- The individual gain is agriculture: 3/3, where it was 2/3. Every other chain has the same count.
- In community and settlement the failing criteria are the same as on 9ab399c8:
  - community: C3 in 10 of the 11 failing worlds;
  - settlement: S2 (made food 3.4-15.4% of nutrition), S3 and S5 everywhere.

WP5 rerun on db062dc5: only the scenarios whose 12-day result on 9ab399c8 passed or was within one criterion of a pass. 12 days,
seeds 900001-900003, reference policy, `out/wp5_12`.

| entry | db062dc5 | 9ab399c8 | first failing measure (db062dc5) |
|---|---|---|---|
| developed | one 2/3, two 2/3, three 2/3 PASS | the same | needs gap to the control: one 900003 -1.95, two 900001 -1.18. three 900001: one death by starvation |
| exchange | two: plain 1/3, trade 1/3; three: plain 3/3, trade 3/3 | the same | two 900002: flows one way only (0 -> 1, 32). two 900003: no flow between factions |
| acquisition | cooperative 3/3 (social0 and social1); aggressive 0/3 (both) | the same | aggressive: no forced take on any seed |
| agri | FAIL 0/3 | FAIL 0/3 | only C3: nutrition per food-work tick 1.42-1.45 against the control's 1.94-2.35. Crop food 0.9-3.6%; 14-20 harvests |
| consequences | FAIL 0/9 | FAIL 0/9 | only "a tool wore out and was replaced": no tool wore out (no wear in 12 days; for buildings, no wear rule, M1) |

Not rerun on db062dc5:
- wilderness: no station, recipe or made food;
- metal: no ore, bar or tool;
- construction: no upgrade and no road;
- investment: NOT EVALUABLE at 12 days, and the no-recipes arm eats more.

**Generations and the 40-day investment: neither run is justified, and neither was made.**
- Investment: its 12-day form is not evaluable, and the half that can be read at day 12 points the wrong way (the no-recipes arm
  eats more per person-day).
- Generations: no shorter entry it builds on passes cleanly. Agri, construction and consequences fail at 12 days.
