# D30 WP3: competence benchmarks (individual tier)

Build a8e4f6f (branch `d30-bench`, from unity/poc dc439fc). Seed 900001. 5 Dec 2026.

## Run

```
powershell -NoProfile -ExecutionPolicy Bypass -File AgentScripts/competence.ps1 [-Chain all|agriculture,pottery,...]
    [-Seed 900001] [-Days 0] [-Mode both|auto|mech] [-Out out/competence] [-NoBuild] [-Extra '--p3,0x80000f']
god-train competence [--tier individual] [--chain ...] [--seed N] [--days N] [--mode both|auto|mech] [--full] [--out DIR]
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
- For ration, the chain-goal figure counts the intermediate cooked fish as well as the ration, so it overstates the result.
- Mining has no legal mine node at world seeds 900001-900006. The world builder searches forward and uses world seed 900007 (the iron
  mine is 14 tiles from the hall).
- Stations are added near the hall, so a chain's world is not a natural settlement. Distances are reported in the JSON.
- Autonomous results are measurements, not test gates. The tests cover:
  - the harness, including the determinism of the text and the JSON
  - the world builders
  - the mechanical fixtures
  - the one-tribe fix
  - the read-only observer
