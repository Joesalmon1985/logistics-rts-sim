# D30 WP2: the reference heuristic policy

Branch `d28-phase3`, 5 Dec 2026. The reference policy is the default of the unified heuristic person. `--policy legacy` reproduces the
planner before D30 (byte-identical to dc439fc, R151 below). Code: `HeuristicPolicy.Reference.cs`, plus the switch defaults in
`HeuristicPolicy.Phase3.cs`.

## Mechanism

There is one planning mechanism, the existing goal stack. The changes below are generic rules over the catalogue. None of them is a
per-ware case, and no new `--p3` bit was added.

1. **Goal adoption.** Each decision scores the candidate goals: relieve a need, stock food, make a ware, upgrade, crop, collect, build,
   social goals. The best-scoring goal whose plan is feasible from the person's own knowledge is adopted. A goal already under way gets a
   commitment bonus, so the person resumes it after an interruption.
2. **A need met by production.** Sometimes a need has no direct means the person can plan: no food at hand, no forage known. The Make
   goals for the wares that relieve that need then take the need's urgency (`NeedToMake`). Before this, a starving person with a bakery
   rested.
3. **Intermediates come from the product's plan.** An intermediate (flour, charcoal, an iron bar) is made as a frame of the plan for the
   product that needs it. That plan picks the recipe and the station and fetches the inputs. The intermediate gets no value of its own
   just because it appears in some valued recipe. The standalone alternative, where an input is worth its feasible recipe uses, is kept
   off as `RecipePurposes`: it pulled people into making intermediates in five chains.
4. **Purpose value of a vessel.** A vessel is worth what it would hold, filled at a water point the person knows: the relief of
   drinking, or the purpose of the water. It has this value only while no other vessel for the same fill is in hand.
5. **Drink reserve.** A person carrying an empty vessel near a known water point wants it filled. The score is the same as for the
   food reserve, driven by thirst (`AddStockDrink`). The vessel is filled and the water drunk later.
6. **Abandoning a failed route.** An input that cannot be obtained sets that recipe route aside for `MakeGiveUpTicks` plus patience,
   and the frame chooses again. The goal is given up only when no route is left. This replaces repeating the failed plan.
7. **No blind search for made-only wares.** A ware that only recipes produce (flour) is never looked for by exploring.
8. **Store beliefs persist.** A store sighting no longer expires after 3,600 ticks. The person still corrects it on a refused take
   (`TakeMiss`) or when it sees the store again.
9. **Local knowledge.** Stations, stores and deposits come only from what the person has seen or been told (`ToldStations`,
   `DepositTold`). No omniscience was added.
10. **Bounded.** The planner already had a fixed budget: an expansion cap, a search depth of 2, and per-scope memos. The new work is
    bounded too: purpose value looks only at vessel fills (one level), and `NeedToMake` makes one pass over the candidates already
    built. `--memo-check 1` stays clean.

## Switches (the 24 D28 `--p3` bits)

| bit | switch | reference | why |
|---|---|---|---|
| 0 | CropRoute | folded in (was already on) | crop routing |
| 1 | SeedFetch | folded in (was already on) | seeds fetched as an input |
| 2 | NestedMakes | folded in (was already on) | a chain stays feasible while it is part-laid |
| 3 | BetterTools | folded in (was already on) | tool value over the tool already carried |
| 4 | CropDemand | off (retire) | replaced by CropChains + NeedToMake: crops are planned because the plan for a product needs them |
| 5 | GrowFrame | off (retire) | replaced by the crop frame of CropChains |
| 6 | CropChains | folded in | crop outputs are obtainable from a known field |
| 7 | FoodAhead | folded in | food that keeps is worth one day's use |
| 8 | WaterCarry | folded in | a vessel is a durable means of water |
| 9 | StoreVisible | off (retire) | replaced by store beliefs that persist (rule 8) |
| 10 | ToolSelect | folded in | the best carried tool at every row |
| 11 | RipeCleared | folded in | no retry of a stale "ripe" belief |
| 12 | PlotOccupied | folded in | a plot that refused Full is remembered as occupied |
| 13 | TendWorth | folded in | tend when it is worth the walk |
| 14 | FieldReach | folded in | fields known further away count for chains |
| 15 | ChainOdds | experimental alternative (off) | a food chain scaled by its own completion odds. It stops chains early in whole-world runs (no bread with farms:4) |
| 16 | FieldBinTake | folded in | a full field bin is emptied first |
| 17 | ToldStations | folded in | a station the person was told of counts as reachable |
| 18 | PartialTake | off | redundant under the motor's carry-sized TAKE mask (f88ffc8). It only means something with `--take-mask whole` |
| 19 | ToolLife | folded in | tool value over its life of use |
| 20 | LevelPlans | folded in | recipes that need a higher station level |
| 21 | DepositTold | folded in | a raw deposit at a building the person was told of |
| 22 | DepositFood | folded in (c02e0b02) | feeding a fed deposit's store before collecting (the seed plot: food 1 per 4 seeds) |
| 23 | BreadPlan | deleted | a per-chain derived value. It failed its retire rule (no bread baked) |

Reference mask `0x3b7dcf` (`HeuristicPolicy.ReferenceMask`). Legacy mask `0xf` (`LegacyMask`).

## Chain results (individual tier, `competence.ps1 -NoBuild -Seeds 900001,900002,900003`, build afab3fe4 = unity/poc 6fa1ee44 + this branch)

| chain | reference | legacy (`--policy legacy`) |
|---|---|---|
| agriculture | 3/3 | 3/3 |
| pottery | 1/3 (water jug 1137, charcoal 1051) | 0/3 |
| water | 3/3 | 0/3 |
| textiles | 0/3 (wool) | 0/3 |
| cook-fish | 3/3 | 3/3 |
| cook-meat | 3/3 | 3/3 |
| beer | 0/3 (beer 1003) | 0/3 |
| ration | 1/3 | 1/3 |
| mining | 0/3 (iron ore) | 0/3 |
| metallurgy | 0/3 (charcoal) | 0/3 |
| tools | 0/3 (felling axe; seed 3: axe made, not used) | 0/3 |
| armour | 3/3 | 3/3 |
| weapon | 0/3 (iron spear) | 0/3 |
| construction | 0/3 (upgrade placed / site placed) | 0/3 |
| **autonomous** | **17/42** | **13/42** |

No chain or seed is lost against legacy. Mechanical 42/42. At seed 900001 alone, under the carry TAKE mask, the reference scores 7/14
and legacy 5/14. Before the TAKE fix, without PartialTake, the reference scored 5/14 and legacy 4/14.

Community tier (3 seeds, 4 days): 0/12 for both policies. Settlement tier: 0/9 for both. The shared failure is C3/S3: nutrition per
food-work tick is below the forage-only control for both policies. In the settlement tier the reference's figure is lower than
legacy's: about 1.1-1.5 against 1.3-1.7.

**Beer.** The beer recipe (1003) is skipped, not consumed. At the brewery the person adopts strong beer (1036, a level-2 recipe at
the same station: wheat 3 and water 2 give strong beer 2) and makes it. In the traced seed it does not drink the strong beer within
the run: it eats roots and forages. Beer stays a candidate (about 560 decisions) but never wins: once strong beer is carried, the
hand food reserve is met, and beer's food value is 0 unless hunger exceeds 250.

The one-person fixture `D30ReferenceTests.D30_Individual_BreadFromField_ReferenceBakesAndEats_LegacyStarves` covers a farm, a bakery,
a pottery, a hearth, a water point and a store, with no wild food. The reference plants, harvests, makes charcoal and a vessel, draws
water, bakes and eats, by about t5900. Legacy harvests, never bakes, and starves.

## Intelligence limitations (exact, at this checkpoint)

- **Durable goods without a felt use have no value.** An expected-use rate for tools was tried (tools 1/3: the axe was made but not used). It lost pottery and ration, so it is set aside. A felling axe is valued only after three past uses of its row (ToolLife and
  BetterTools). An iron spear has no value at all: weapons get value only from the combat side, which the SOCIAL agent owns. So iron
  bars, charcoal-for-smelting and ore collection have no purpose in reach (fails: tools, weapon, metallurgy, mining).
- **Upgrades.** The value of an upgrade is its storage, fixture, sleep and unlock gains. A lone person's collector shelter L2 scores
  0 or less, so no upgrade is placed (fail: construction).
- **Textiles.** The cleaning cloth is a candidate but loses to needs and upgrades; shearing is never adopted (first fail: wool).
- **Food choice.** A person takes the best food recipe at a station (strong beer over beer). The benchmark's single product misses it.
- **Mine food.** DepositFood is in the reference since c02e0b02 (below). It is still untested on the mining chain.

## Crop fragility (after the unity/poc a56d117b merge, c02e0b02)

Trace (health world developed3,stock:2, 2 days): about 1,340 "collect WheatSeed to plant" choices, 190 CollectRaw NotEnough refusals at
the two wild seed nodes, 0 seed collected, 0 planted. Nobody carried seed and no store held it. The cause was the seed plot itself:
its deposit needs operating food (FoodPerUnits 4) and the reference never fed it, so every collection was refused. Each person
rested 400 ticks and came back; the goal was a one-step SeedFetch, dropped and re-chosen each time.

Fix (local knowledge only): DepositFood in the reference; the seed route accepts the feed step and, with no food in hand, gathers one
first; a refusal where the person sees food in the plot's store is read as picked bare (not unfed: no second feed); a bare
regrowing node is left until one unit has regrown (catalogue regrowth, not 400 ticks).

| run (seed 900001) | before | after |
|---|---|---|
| health 2-day trace: seed collected / plantings | 0 / 0 | 24 / 16 |
| health 10 days: crops planted, harvested | 0, 0 | 23, 15 (101 units) |
| settlement one/two/three, 12 days: harvests | 5 / 0 / 0 | 10 / 19 / 17 |
| settlement made% | 6.8 / 9.2 / 9.6 | 8.1 / 7.2 / 12.7 |
| settlement nut/fwt (control 1.97 / 2.14 / 2.06) | 1.58 / 1.55 / 1.53 | 1.55 / 1.47 / 1.54 |
| community 3/6/9/15, 12 days | identical (seed is stocked there) | |

Remaining: 37 founders still share two seed nodes (3 at the start, 2 a day each), so most seed trips are refused; the harvested
wheat is rarely milled or baked, so harvests do not yet turn into eaten food (made% stays under S2's 25%).
- **Not evaluated yet:** communication of recipes and places beyond Tell; contention with other people (one-person tier only); the
  small-community tier.
