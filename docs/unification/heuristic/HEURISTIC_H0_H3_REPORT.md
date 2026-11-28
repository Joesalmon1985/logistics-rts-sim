# Heuristic reference brain, H0-H3 (D14), branch `unity/h1`

From `unity/poc` 6937a66. **Evidence class: mechanical / reference.** The heuristic brain is hand-written reasoning over the
catalogue; nothing here is learned or emergent. Headless only; Unity not opened; no neural training.

## What was built (H0)

- `Brain.Kind = 3` (`BrainKind.Heuristic`): `HeuristicPolicy`, a `BrainPolicy` behind UN0's `IPrimitivePolicy` seam, built by
  `BrainRuntime.Build` and labelled `HEURISTIC` (badge never "trained"). It decides at the game's own decision site
  (`BrainDecider`), so it gets the same Obs v1 percept, the same `Motor.Legal` mask and the person's own `BrainState` knowledge
  as V1-V3, and its choice is decoded by the body (`Percept.ControlOf`) and submitted by `Motor.Submit`: the 12 primitives only.
- What it reads besides the percept: the generated catalogue, the lattice geometry (which node neighbours which: the body's sense
  of direction), the clock (night), its own carry strength, and a keyed draw of the root stream for its personality seed. No world
  query, no path oracle, no `Motor.Check`, no coordinator, no build order, no professions.
- `HeuristicMind` (per person): personality (aggression, risk aversion, reciprocity, forgiveness, sociability, curiosity,
  nurturing, patience, trust, a preference per raw ware), seeded 60% from the inherited temperament traits in its own percept and
  40% from a keyed draw; its own memory (up to 128 remembered entities: kind, id, node, class, seen tick, avoid-until and last
  refusal); terrain and passability of every node it saw in its six-cell ring; its own need rates (learned from its body); the
  current intention (goal, argument, since, score); a cached path; per-design search budget and give-up.
- `CatalogueMeans`: means-ends tables built once from the catalogue only: need -> rows that relieve it (DrinkWash, Eat with the
  food's nutrition, Occupy + NeedRelief; SLEEP is the one body-control means), ware -> producing rows (Forage, CollectRaw with the
  building it needs and its radius, recipes), design -> placement rule, labour, materials, place/labour/contribute/deposit rows,
  what it collects and stores. No object or building is named in code: a new catalogue row with a known effect kind is reasoned
  about automatically (if the person knows the design or recipe).
- Utility (per person, per decision): candidates Relieve(channel) (projected need ~300 ticks ahead, convex urgency, personal
  trigger by risk aversion, health factor), StockFood (a reserve in the hand), Collect/transport (raw ware: preference, novelty x
  curiosity, material value for known designs), Build (investment value: occupancy reliefs of the design + collection it enables,
  minus materials; a begun site adds sunk value; 0 when one is already known nearby), Explore (curiosity; necessity when water or
  food is unknown), Rest. Opportunity cost = 0.8 x the most urgent need. The current intention gets a patience bonus (persistence);
  any other candidate that outscores it interrupts it (re-planned every decision). One small draw per candidate (never shifts).
- Bounded backward planner (depth 3, 96 expansions): need -> means row -> (eat: ware -> producers) / (a remembered target, else
  search); ware -> producer row -> (forage place) / (raw node + a completed compatible building within its radius, else build that
  design next to the raw node) / room in the hands (deposit or set down first); design -> a begun site (contribute a carried
  material, else labour; labour refused Full -> the materials) -> else a placement node from its own terrain memory satisfying the
  row's rule (terrain, coast) within the collection radius of the source, free of remembered entities. The step is executed as
  turn/step navigation (breadth-first search over its own map; unknown nodes are tried, refused steps mark nodes impassable),
  then USE with the row's slot and hand.
- `MixedPolicy`: per-person dispatch between brains (e.g. heuristic for even ids, V3 for odd ids); the world cannot tell.
- Runner: `god-train heuristic` (`DotNet/God.Train/Heuristic/HeuristicRun.cs`): a real `GodSim`, unified on, 1 tribe of 12 (the
  second faction removed at tick 0, as `UnifiedWorld`) or 6 x 12, the game's own brain kind; measures from events and bodies only.
  `--probe` prints world facts per raw ware (truth, runner side, for the findings).

## Scenario

Board = the seed's regenerated board, the generator's start. 12 founders per tribe (the world currently starts all of them as
adults; UN5's 7+5 split is not merged). Adults know the six L1 collection designs at tick 0 (slice 2 start rule). Need mask
**0x437** (Hunger, Energy, Warmth, Pain, Thirst, Comfort; the V4 choice) for the heuristic runs; **0x033** for the V2/V3
comparison (their training mask). 30 sim days. Held-out seeds 900001-900020 for the heuristic; the comparison with V2/V3 runs on
validation seeds 500001-500020 so that V2/V3 are not re-run on the held-out seeds (R89: once per frozen version; their recorded
held-out results are quoted). Files: `h12_heldout.json`, `h72_heldout.json`, `h12_heldout_lifescale10.json`,
`h12_heldout_carry10.json`, `compare_12p_validation.json` (with `.txt` summaries), `world_probe_heldout.txt`.

## Results (heuristic, held-out 900001-900020, 30 days)

| | 12 persons (20 runs, 240) | 72 persons = 6 x 12 (20 runs, 1440) |
|---|---|---|
| alive day 10 | 1.000 | 1.000 |
| alive day 30 | 0.075 | 0.101 |
| deaths | 222, **all old age** (from day 15) | 1294, **all old age** |
| need-caused deaths (thirst, starvation, exposure) | **0** | **0** |
| mean need: hunger / energy / warmth / thirst / comfort | 295 / 224 / 84 / 175 / 781 | 293 / 223 / 83 / 174 / 773 |
| peak cold (warmth) | 398 | 398 |
| sites placed / completed | 127 / 100 (20/20 runs) | 686 / 550 (20/20 runs) |
| completed by design | woodcutter 23, stonecutter 25, shepherd 7, hay 45 | 170, 157, 51, 172 |
| fisher's, clay gatherer's | 0 (no legal site exists: finding 2) | 0 |
| occupancy: entries / share of person-samples occupying | 9,767 / 0.267 | 61,157 / 0.279 |
| sleeps in a shelter / all sleeps | 4,513 / 32,759 | 28,391 / 173,397 |
| raw collected (units) | Hay 179, Log 129, Stone 134 | Hay 779, Log 1196, Stone 1091 |
| raw deposited in a store (carried collect -> store) | Hay 179, Log 125, Stone 131 (1,043 unit-edges) | 777 / 1179 / 1083 (7,445 unit-edges) |
| runs collecting 3 / 2 / 1 raw types | 7 / 9 / 4 | 20 / 0 / 0 |
| interactions completed | DrinkWash 18,408, Forage 14,025, Occupy 9,767, Labour 2,287, CollectRaw 442, Deposit 435, PlaceSite 127 (Eat submitted 14,524) | DrinkWash 115,866, Forage 86,090, Occupy 61,157, Labour 12,572 |
| refused (own controls) | Use:Occupied 4,172, NotEnough 206, Full 102, Invalid 89 | Occupied 37,739, NotEnough 2,412, Full 1,500, Invalid 673 |

**Supplementary, held-out, 12 persons, not the default world:** life scale 10 (ageing 10x slower; isolates survival from the
old-age finding): **240/240 alive at day 30**, no death; 101 shelters completed; same collection pattern.
Carry 10 (owner-decision variant for the sheep finding): 118 completed (27 shepherd's), still **no sheep collected** (see Resume).

**Per-individual activity variation (12p held-out).** Share of decisions by intention: Relieve 0.87 (0.55-0.96), Build 0.066
(0-0.34), StockFood 0.034 (0-0.13), Collect 0.019 (0-0.09), Explore 0.010 (0-0.09). Collected units per person: mean 1.84,
coefficient of variation 1.23; persons by raw types collected 0:70, 1:134, 2:32, 3:4. 110 of 240 placed a site, 188 laboured
(0-40 units), 229 occupied a shelter. Variation comes from personality and position, not from assigned roles.

## Heuristic beside V2 and V3 (same 12-person scenario, validation seeds 500001-500020, mask 0x033, 30 days)

| arm | alive d10 | alive d30 | need deaths | sites completed | raw collected | refused (top) |
|---|---|---|---|---|---|---|
| heuristic | 1.000 | 0.092 | **0** (218 old age) | 135 | Hay 417, Log 362, Stone 248 | Full 3,190, Occupied 975 |
| V2 (`FounderPolicyV2`) | 1.000 | 0.092 | 9 (6 starvation, 2 thirst, 1 both) | 0 | 0 | NoInteraction 93,473, NoRoom 88,669 |
| V3 (`FounderPolicyV3`) | 0.983 | 0.071 | 38 (27 thirst, 11 starvation) | 67 | Hay 58, Log 26, Stone 17 | NoInteraction 47,396, OutOfReach 24,385, Disabled 16,573 |
| mixed (even ids heuristic, odd V3) | 0.996 | 0.088 | 12 | 122 | Hay 276, Log 339, Stone 230 | NoInteraction 23,746 |

Recorded held-out results (10 days, held-out layouts, thresholds `b4a51362...`): V2 T1 0.975, T2 0.022; V3 T1 1.000, T2 0.038,
T3 11/20, T4 6/20. The heuristic arm is reference evidence and is not a TR-01 arm.

## World-balance findings (planner and probe) and proposed fixes

1. **Sheep weigh 10, a person carries 6** (confirmed: the planner marks CollectRaw Sheep impossible on every decision; shepherd's
   shelters are still built for their occupancy relief). Fix options (owner): sheep weight <= 6, or a lead/drive interaction for
   live animals, or carry strength >= 10. Even at carry 10 no sheep was collected (cause not isolated: Resume).
2. **No legal fisher's (BLD-002) or clay gatherer's (BLD-051) site exists within radius 2, 3 or 4 of any fish or clay raw node,
   on every held-out seed** (`world_probe_heldout.txt`: e.g. clay: BadSite 18, Occupied 362 of 380 candidate nodes; fish: BadSite
   1,190, Occupied 425). Clay nodes lie in wetland hexes whose nodes hold water points; coast nodes near fish hold water points or
   raw nodes, and the placement rule forbids any water point, forage place or raw node on the site. So two of six raw wares can
   never be collected. Fix options (owner, catalogue/world rule): let a collection shelter stand on a node with a water point
   (or exclude water points from `Occupied` for Coast/Wetland rows); or guarantee one free compatible node within the radius when
   raw nodes are generated; or collection radius from the building row large enough to reach a free node.
3. **Founders die of old age from day 15** (all 30-day deaths, every arm): 30 days = 3 sim years at the default calendar
   (10 days/year, life scale 100), founders' maximum age ~3.5 sim years, and no births (H13). Fix options (owner): start
   founders younger, a slower life scale for the founding period, or accept and evaluate survival on need-caused deaths.
4. **Shelters give almost no survival benefit** (confirms V4): peak cold in the open 398, under the exposure threshold 800; comfort
   has no health coupling; comfort still averages ~780 because only occupancy relieves it. Fix options: night cold above the band
   in the open (or exposure from 400), a health or energy coupling for comfort, or a comfort relief from sleeping on bedding.
5. **2 places per L1 shelter crowd 12 people** (confirms V4): 4,172 Occupied refusals per 20 runs (37,739 at 72 persons). Fix:
   more places at L1 (as the hall: 12) or cheap upgrades (UN4-b).
6. **Physics weight differs from the catalogue weight** for legacy wares: the motor's `PopulationModule.Weight` gives Log, Stone
   and Clay 4 (catalogue: Wood 3, Clay 3) and fish 1 as food (catalogue 2). A person carries one log at a time. This is a
   data/physics inconsistency: fix by routing the legacy wares through the catalogue weights (changes legacy hashes: owner).
7. Raw supply is not the limit: over the 20 held-out 12-person runs the dice materialised Log 4,929, Stone 4,934, Hay 5,939,
   Sheep 5,544, Clay 4,800, Fish 19,956 units against 129 / 134 / 179 collected; collection is limited by the brain's priorities and the one-unit-per-trip carry, and by store capacity 10 (Full
   refusals).
8. Not planned in H0-H3: recipes (cooked fish at the hall/hearth; the hearth and hall need a settlement area that does not exist
   in this world, so their placement is impossible: `InSettlement`).

## Determinism and neutrality

Same seed -> same state hash (test; the 12p held-out run repeated after the last commit gave the same 20 state hashes); the mixed population is deterministic (test). Legacy defaults are unchanged (`Brain.Kind`
default 0; no catalogue, tuning default or schema change), neutrality pins pass in the full run. Heuristic minds are not saved or
hashed (a loaded game starts them empty: known gap).

## Reuse

`SurvivalTeacher` (percept-only steering and exploration ideas, the sector/turn rules, the raw-node rest after a refusal), BrainDecider's
place memory and judging of the previous result (generalised: own memory with refusal and avoid-until), `BrainInput`'s idea of
derived percept features (nearest source, placeable ahead) replaced by the planner's own memory, `AssociativeNpcPolicy`'s
score = instinct + personality - cost + explore with one draw per candidate and ties to the lowest index (its verbs not reused),
the Creatures drive rule's convex need pressure. `Mind.cs` and `AssociationStore` were not used (their beliefs are legacy verb keyed).

## Resume here

- H3 is **not** shown for all six raw wares. Fish and Clay need the owner's placement decision (finding 2); Sheep needs a weight or
  carry decision (finding 1), and then the reason no sheep was collected at carry 10 must be found (27 shepherd's shelters existed;
  no CollectRaw Sheep attempt was refused, so the brain never tried: check `CollectableKnown`/`PlanWare` for a unit that needs an
  empty carry (food reserve in the hand; a draft "eat or set down to free the hands" step was written and reverted untested)).
- Raise collection: Collect scores lose to Relieve/Build most of the time (share 0.019); store capacity 10 fills (Full).
- H4 next: plan recipes (WorkInput, RecipeWork) through the same tables; needs a buildable workstation (InSettlement rule).
- Save/load of heuristic minds; T5-style interruption fixture for the heuristic.
