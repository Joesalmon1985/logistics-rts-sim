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

## Checkpoint 3 (d28-phase3 on unity/poc b3b80c04, build ac940542)

**Chain-finishing valuation, part (a)** (aa11a664, fixed in 804e03d1). A further crop (seed fetched, laid out, tended) is worth only the
share of the person's own eating, over the crop's growing time and a day, that the food it already knows of does not cover. Known food
counts the crop's outputs and their intermediates (flour), carried or seen in stores, plus its own standing crops. Harvest, and planting
a seed already laid out, are not discounted. With no eating rate felt yet, nothing is discounted. Any field it knows is used. The first
version looked only within CropRange and divided by one planting's food, which capped the share near 0.1. The lone-person bread fixture
caught this.

Pins re-pinned once (ac940542): D18 default `e5a3a1cc319d92d7 -> 57693053d312d215`; `--hq 0` (default policy)
`139d54a471d778ec -> fd41d727e003f021`; D27 dev3 / D28_MemoCrossCheck `9331021699656974858 -> 81238637793109645`; D28 C1 day ends
`f478c2a6ed0a0dc1, 817e72cc4784020a, d11c9de664523f41, 20e9349b1c2251a6 -> a60a0da6a73a31aa, 01209e1c53b1e68d, 28260fea281ae144,
8468b64d03bf2534`. OldDefault `7b1a76aef9be2349` unchanged.

Verification:
- **R151:** `research --preset C1/C6 --seed 900001 --days 20 --hash-every 1 --policy legacy` on b3b80c04 and on ac940542. Hashes and all
  simulation files are identical. Only `run.json` (code hash, wall time) and `memory.csv` differ.
- **R152:** 128/128 runner tests and 19/19 sim tests (Static*, Brain_Budget, D18, D20, D27Scenario, D28Day3, D28Memo, D28Planning,
  D28Batch2, LiveRunEquivalence, HealthCommand, D30*, WP4*, Neutrality, Demog*).
- **check-game-compile:** 0 errors.
- **Health:** PASS. Crops 22 planted, 15 harvested; 2.4% made.

| tier (3 seeds) | reference | legacy |
|---|---|---|
| individual, autonomous | 17/45 | 12/45 |
| community, 12 days | 1/12 PASS; mean nut/fwt 1.90; made% sum 325 | 0/12; 1.74; 221 |
| settlement, 12 days | 0/9; mean nut/fwt 1.57; made% sum 76; harvests 65 | 0/9; 1.72; 107; harvests 19 |

The reference leads in the individual and community tiers. It is behind legacy in the settlement tier on food per food-work tick and
on made share, although it harvests far more. Its new failure is agriculture at seed 900003 (flour 1110); legacy passes 3/3 there.
Open causes:
- Bread inputs are laid out but rarely worked (54 input steps against 17 recipe-work steps at 9 people).
- "Obtain Sheep/Cattle -> look for a site" never ends; House BLD-002 loops the same way.
- Harvest displaces held work (goal changed to Crop).

## After checkpoint 3: where the grain goes (e63a10bf)

`D30_Diagnostics_SettlementGrain` (explicit; D30WORLD, D30PEOPLE, D30SEED, D30DAYS, D30REF) counts every unit of Wheat, Flour
and Bread: produced, consumed by the holder it left from, moved between holder kinds, left where at the end, and per harvester.

Settlement "one", seed 900001, 12 days, before e63a10bf:

| | reference | legacy |
|---|---|---|
| harvests | 9 (54 wheat) | 3 (16 wheat) |
| wheat stored / laid out / baked / eaten | 0 / 0 / 0 / 0 | 0 / 0 / 0 / 0 |
| wheat at the end | 27 carried, 15 in the field bin, 12 on the ground | 16 in the field bin |
| flour or bread made | 0 | 0 |

No grain becomes food in settlement "one" under either policy: the settlement made share comes from other recipes (fish,
meat). The extra harvests of the reference are wasted labour. The harvesters know the wheat recipes (bread 1029, flour
1110, beer 1003) but no station for any of them is reachable to them, so the crop is food to nobody they know; the crop
score still counts it (CropUncovered returns 1000 when the crop is no food to the person).

Tried and not kept: a further crop worth 0 when the person can make no food of it and knows no other purpose. Settlement
"one" then harvests 1 (no wasted grain) and settlement nut/fwt rose to 1.61 (made% sum 69.5), but the community tier fell to
0/12 with no harvests and made% sum 219 (from 325): in a community the planter often knows no recipe while another person
bakes (3 people, seed 900002: 88 plants, 17 bakes). Counting a known recipe chain without a reachable station brings the
settlement waste back. Open: the crop's purpose needs what others do with it (knowledge transmission, exchange), not a
gate on the planter's own knowledge.

Kept (e63a10bf): a failed make is given up no later than the ripening of the person's own crop that feeds it, and the
vessel its water is drawn into is kept in the hand (agriculture seed 900003: bread given up at t3213 while the wheat grew,
then the jug set down to carry the harvest). Agriculture 3/3 again.

| tier (3 seeds), reference | checkpoint 3 | e63a10bf |
|---|---|---|
| individual, autonomous | 17/45 | 18/45 |
| community, 12 days | 1/12; nut/fwt 1.90; made% sum 325 | 1/12; 1.87; 359 |
| settlement, 12 days | 0/9; 1.57; 76; harvests 65 | 0/9; 1.58; 78; harvests 67 |

Legacy is behind on community and ahead on settlement (1.72; 107) as before. The settlement shortfall is not the bread chain.
## Grain facts (b0aafe4f) and what was tried after them

Measured with `D30_Diagnostics_SettlementGrain` (reference, e63a10bf):
1. Stations exist. Settlement "one" (seed 900001) has a mill BLD-057 (level 1), a bakery BLD-011 (level 1) and a brewery BLD-018
   (level 2). All four harvesters know every grain recipe and design; the stations are 19-44 nodes away; none of them remembers or
   was told of any (remembered 0, told 0). The planner's build-it route also fails (StationReachableCore's materials check).
   Communities: stations 3-25 nodes away, mostly remembered.
2. No store is full; wheat is not a raw ware, so the carry-to-store candidate never covers it: harvested wheat is carried or set
   down on the ground. Harvesters carry 3.77 units against 1.35 for others, in about the same number of lots (1.07 against 0.96).
3. Communities: every loaf comes from the starting stock taken from stores. Harvested wheat goes field bin -> hand -> ground; no
   hand-over, no deposit. There is no division of labour through the crop yet.

## Not done (end of 5 Dec)

Kept on side branch `d28-phase3-wip` (not for merge), each measured on 3 seeds:
- **Put-away (eb68e615).** HeuristicMind.FedFrom (stores the person took a made food from; hashed only when non-empty);
  NoOwnUse (an input of some recipe, not food, raw, tool, stack need or kept good, no food to the person through reachable
  stations, not valued); PutAwayStore/PlanPutAway (the nearest FedFrom store); AddPutAway (a Collect candidate on the transport
  terms); CropUncovered 0 for a crop that is no food to the person unless its output is valued or a FedFrom store is known; the
  FieldBinTake take-out skipped when the output has no use and nowhere to go. Settlement nut/fwt 1.595, made% sum 73, harvests 45
  (carried wheat 27 -> 2 in "one" 900001). Community 0/12, made% sum 218 (from 359), harvests 0 in 11 of 12 worlds: FedFrom
  evidence rarely forms because people eat made food from the hand. Next: weaker evidence (SeenSlot: made food seen in that store).
- **Need relief gate (eb68e615).** A need is not acted on while level x 4 < the relief one use gives. Individual 16/45 (pottery
  and cook-meat seed 900002 lost). Not kept.
- **Felt-need gate (4ef0850c, as a comment).** A need under a quarter of its trigger is no relief intention (the projection
  prepares, the felt need relieves). Individual 20/45 (tools 3/3); community nut/fwt 1.63 (from 1.87), made% 233; settlement
  1.56, made% 78; needs satisfaction up and unmet down in both. Not kept: food per food-work tick fell.

Need arbitration, two more variants in Choose() (5 Dec evening, 3 seeds, against e63a10bf: individual 18/45, community 1/12,
nut/fwt 1.868, made% sum 359; settlement nut/fwt 1.577, made% sum 77.7), neither kept, no branch commit (each is a few lines):
- **Felt urgency.** The projection still makes the need an intention (proj >= trigger), but the urgency is computed from the level
  felt now (`felt = lv` in place of `proj` in `urg = felt*felt/1000*ChannelWeight/1000`). Individual 19/45 (beer +1 on 900001,
  pottery +1; agriculture 900003 lost at flour 1110); community 1/12, nut/fwt 1.39, made% sum 308, unmet up; settlement nut/fwt
  1.21, made% 82.5, needs 63.2 (from 67.8). Needs are relieved too late: rejected.
- **Felt need first.** After the needs loop, a Relieve candidate whose level is under a quarter of its trigger is capped one point
  below the best need felt past its trigger (the hungry person eats before a sip at thirst 1). Individual 17/45 (only change:
  agriculture 900003 lost at flour 1110); community 2/12 (3p 900001 and 9p 900002 pass), nut/fwt 1.716, made% sum 297, deaths in
  4 worlds (baseline 3); settlement nut/fwt 1.568, made% 81.1, harvests 68. Total individual fell: rejected under the rule.
Agriculture 900003 is lost by every arbitration variant tried today; its pass at e63a10bf rests on the give-up-until-ripe fix and
on timing; no trace was taken to show it depended on a defect, so the relaxation was not used.
- **Station location knowledge (wip dfdd94a3).** Telling where goods seen in a listener's hands are worked (none told in settlement one: nobody near the harvesters knows the mill), and searching the remembered buildings, oldest seen first, while a carried made good has no known station (one or two steps). One harvester found the mill, but no flour was made.
  Telling plus one-step search: community nut/fwt 1.893, made% 324 (from 359), harvests 77 (from 91); settlement 1.573. Two-step search alone: individual 18/45; community 1.837; settlement 1.578, made% 74.8.
  Not green, not kept. Build-as-route with the depth-2 gate was not started.
- **Why the harvester that found the mill made no flour (trace, settlement one 900001, person 19, wip dfdd94a3 search, t12448-14399):**
  1. It holds 6 wheat. That is load 12 of capacity 12, so it has room 0 for every food.
  2. MakeRoom frees only raw wares, and wheat is not one, so the wheat is never set down. Every food plan fails (forage places known and not avoided: wild veg 2 nodes away, roots, seaweed, cactus fruit). Relieve Hunger is the top candidate at about 1150 but has no plan from t10650 on (NOPLAN every decision), and hunger sits at 1000 to the end.
  3. No Make Flour candidate ever appears. Flour has no feasible purpose: the bakery BLD-011 is neither remembered nor told, and its build route fails the depth-2 material gate (Blackwood, Log and Reed unknown at depth 2; Stone known).
  4. The mill USE was never tried, so its legality was never tested. It left the mill (distance 9 -> 28) for sleep, thirst and the Room search.
  5. For milling to win, two things must hold: the hands must be freed of a good with no route (a one-line defect: MakeRoom's raw-ware filter), and a bread route must be known (bakery location, or a build route past the depth-2 gate). Then Make Bread could stand as the hunger means.
- **MakeRoom for food (wip f61cfb4b).** When food needs room, a carried good that is not raw, not food and not needed by the stack is deposited or set down.
  Individual 18/45; community nut/fwt 1.886 (from 1.868), made% sum 356 (from 359), 2/12 pass; health PASS. Deaths rose from 3 to 5: two starvations in 9 people 900001, and water jugs were among the goods set down.
  Not kept. A next try would also keep a vessel or tool the person uses.
Cause found and not fixed: in community 3 people seed 900002 the baker (17) re-chooses "relieve Thirst" every 20 ticks at thirst
1 while hunger rises (a risk-averse projection passes the trigger) and never starts baking; the baseline run happened to eat and
then bake. The community made share depends on this as much as on crops.

Not started: location knowledge of stations (asking, being told) and build-as-route with the depth-2 material gate removed (well,
micro brewery, helm smithy, stone workshop); upgrades; bounded give-up for the Sheep/Cattle site search and the House BLD-002 loop
(also "look for a site in the settlement" 1496 times under Make Bread in community 9 people 900003); commitment and waiting;
durable goods; SpoilSaving on ration; beer Thirst, ReusableValue and sunk-input commitment; Shoot; knowledge transmission.
## Checkpoint 5 Dec evening (merge of unity/poc 9ab399c8)

The merge is 3923381f, built clean with `--no-incremental` and 0 errors. The pins match unity/poc's own values, so nothing was re-pinned:
D18 default 1acf42fb04342d6d; OldDefault 407f3b562133d6c4; --hq 0 a7f783398798413f; D27 dev3 and D28_MemoCrossCheck
4683653650489651443; D28 C1 day ends 6cac749b3c78b3e7, 40ffae2e1865b0f3, fc14d8db66148aec, d6d427e675fff12b.

Verification on 3923381f:
- **R151:** C1 and C6 (seed 900001, 20 days, hash every day, `--policy legacy`) on 9ab399c8 and on 3923381f give identical hashes and simulation files. Only memory.csv and run.json differ.
- **R152:** 225/225 runner tests and 19/19 sim tests. The filter covered WP4, D18, D20, D27, D28, D30, Static, Neutrality, Demog, CompetenceTests, CommunityTests, HealthCommand and LiveRunEquivalence.
- **Health:** PASS (83 s).
- check-game-compile: 0 errors.

Tables (3 seeds, R162 layouts). "base" is 9ab399c8 as built; "head" is 3923381f, which adds e63a10bf (give-up until its own crop ripens, the stack's water vessel kept):

| policy | build | individual | community pass / deaths / made% sum / nut/fwt | settlement deaths / made% sum / nut/fwt / harvests |
|---|---|---|---|---|
| reference | head | 18/45 | 1/12 / 3 / 358.9 / 1.862 | 5 / 74.4 / 1.552 / 68 |
| reference | base | 17/45 | 1/12 / 5 / 324.9 / 1.904 | 5 / 75.1 / 1.553 / 68 |
| legacy | head | 12/45 | 0/12 / 2 / 223.4 / 1.733 | 4 / 105.8 / 1.729 / 8 |
| legacy | base | 12/45 | 0/12 / 2 / 223.4 / 1.733 | 4 / 105.8 / 1.729 / 8 |

On the new layouts, e63a10bf gives individual +1, community made share +34 and 2 fewer deaths. But community nutrition per food-work tick falls by 0.042 (1.904 -> 1.862), and settlement is flat. The legacy tables are identical between the two builds. Settlement passes: 0/9 for both policies on both builds (corrected 5 Dec close-out).