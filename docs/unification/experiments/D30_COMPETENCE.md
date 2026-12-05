# D30 WP3: competence benchmarks (individual, community and settlement tiers)

Individual tier first table: build a8e4f6f, seed 900001. Multi-seed, community and settlement tables: build 7bc4436 (bf638a5 merged
with unity/poc 9d141d3, the carry-sized TAKE mask). After merging unity/poc 2ca6133 (the social WP4 option, default off), at
784a7b3 the three tables are identical line for line. 5 Dec 2026.

## Run

```
powershell -NoProfile -ExecutionPolicy Bypass -File AgentScripts/competence.ps1 [-Chain all|agriculture,pottery,...]
    [-Seed 900001] [-Seeds 900001,900002,900003] [-Days 0] [-Mode both|auto|mech] [-Out out/competence] [-NoBuild] [-Extra '--p3,0x80000f']
powershell ... competence.ps1 -Tier community [-Sizes 3,6,9,15] [-Seeds ...] [-Grow]
powershell ... competence.ps1 -Tier settlement [-Worlds one,two,three] [-Seeds ...]
god-train competence [--tier individual|community|settlement] [--chain ...] [--seed N | --seeds a,b,c] [--days N] [--mode both|auto|mech]
    [--sizes ...] [--worlds ...] [--grow 1] [--full] [--out DIR]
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
- **Children at adulthood:** each initial child's known recipes and designs when it comes of age, against its parents' counts. This is
  meaningful only in the longer `--grow 1` run (7 days); the default run is 4 days.

**PASS criteria** (written into `CommunityCommand` before any result was seen):

| | criterion |
|---|---|
| C1 | nobody in the main arm dies of a cause other than old age |
| C2 | made food is at least 10% of the nutrition eaten (main) |
| C3 | nutrition eaten per food-work tick is higher in the main arm than in the forage-only control |
| C4 | need satisfaction in the main arm is not more than 1.0 point below the control's |
| C5 | at least one harvest (main) |
| C6 | every child alive at the start is alive at the end (main) |

**Result** (`-Tier community -Seeds 900001,900002,900003`, 4 days, 20 s, build 7bc4436): **0/12 PASS**. Before the merge (bf638a5)
it was 1/12: 3 people on seed 900001 passed.

| people | passes | failing criteria by seed (900001, 900002, 900003) |
|---|---|---|
| 3 | 0/3 | C3,C5; C3,C4; C3 |
| 6 | 0/3 | C2,C3,C4; C2,C3,C4; C3 |
| 9 | 0/3 | C2,C3,C4; C3,C4; C3 |
| 15 | 0/3 | C2,C3,C4; C3,C4; C2,C3 |

Seed 900001, main arm against the control:

| people | needs % | nutrition / person-day | made % | nutrition / food-work tick | harvests | units shared (kin) | mean HHI |
|---|---|---|---|---|---|---|---|
| 3 | 78.3 vs 77.5 | 616 vs 338 | 81.2 | 2.27 vs 2.42 | 0 | 2 (2) | 0.50 vs 0.40 |
| 6 | 76.5 vs 79.4 | 373 vs 404 | 0.0 | 0.94 vs 1.99 | 4 | 15 (3) | 0.42 vs 0.60 |
| 9 | 75.7 vs 79.4 | 436 vs 404 | 0.0 | 1.20 vs 1.85 | 7 | 21 (1) | 0.41 vs 0.73 |
| 15 | 75.8 vs 79.9 | 433 vs 426 | 0.0 | 1.17 vs 2.00 | 9 | 24 (0) | 0.44 vs 0.73 |

Reading:
- Nobody died, and every child lived (C1 and C6 hold everywhere).
- Every main arm of 6 or more people harvests.
- The heuristic community eats more nutrition per person-day than the forage-only control in 9 of 12 worlds. But it gets less
  nutrition per food-work tick in all 12 (C3 fails): its Make and crop goals cost more walking and waiting than they return within
  4 days.
- Made food is often 0% of the diet in the larger worlds. Their harvests are not yet eaten as bread within 4 days.
- At 15 people (seed 900001), the people's main labour classes cover 4 of the 7 classes.
- Most sharing goes through the stores, between non-kin.
- In the `--grow 1` run (6 and 15 people, seed 900001), each child came of age knowing 0-2 recipes and 0-4 designs. Their parents knew
  122 recipes and 46 designs: the founders' full grant.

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

**Result** (`-Tier settlement`, seed 900001, 4 days, 32 s, build 7bc4436): **0/3 PASS**.

| world | alive | needs % | nutrition / food-work tick | made % | sites completed | food stock start → end | result |
|---|---|---|---|---|---|---|---|
| one | 50/50 | 77.6 vs 76.8 | 1.63 vs 2.22 | 16.6 | 5 | 37,200 → 31,100 | FAIL S2,S3,S5 |
| two | 79/80 (1 wound death) | 77.6 vs 77.4 | 1.50 vs 2.30 | 18.6 | 8 | 48,000 → 54,840 | FAIL S2,S3 |
| three | 90/90 | 77.7 vs 78.3 | 1.35 vs 2.20 | 21.1 | 14 | 54,000 → 81,850 | FAIL S2,S3 |

Other observations:
- No settlement world harvested within 4 days. Farm labour was 0, 240 and 420 ticks.
- Most traffic between settlements stays inside a faction (for example 15 units from 0/1 to 0/0 in world one).
- Sharing goes almost entirely through stores, between non-kin, because the developed founders are unrelated adults.

## Limits of the community and settlement tiers

- 4 days is short. The tiers measure the first days of a settlement, not a steady state; `--days N` lengthens a run (the time grows
  roughly linearly with days times people).
- Store-mediated sharing attributes a merged lot to its last contributor.
- Labour counts completed interactions only: an interrupted one is not counted, and walking is excluded.
- At 9 and 15 people the stock does not all fit in the stores; the gaps are reported per world.
- The children are born through the sim's birth path at tick 0 and then aged. They start with no knowledge, as any child does.
