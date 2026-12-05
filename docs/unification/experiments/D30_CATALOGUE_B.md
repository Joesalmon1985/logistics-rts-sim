# D30 catalogue B: draught, water transport, living display fish, environment

Branch `d30-catb` (from `unity/poc` dc439fc, merged with `unity/poc` 46a1d13). Owner direction D30 WP1. All tests named below are **scripted fixtures**: the test submits the twelve primitive controls (USE, TAKE, DROP, steps); no brain runs and nothing here is autonomous behaviour. Every new number is **provisional**.

## Rows

| Row | Done | Evidence |
|---|---|---|
| OBJ-072 Cattle (draught) | A led animal is a plough: tool multiplier Plant x0.4 at the farm BLD-033. Hands hold only the lead, and it never wears out. "Train ox" is the yoking itself, with no separate good. | `D30CatalogueBTests.Fixture_Draught_LedCattle_PloughsAFarmPlot_SowingTakesFewerTicks`; the generic `Tool_OBJ-072_Plant_2033` |
| OBJ-073 Ferry | Ferry yard recipe 1073: 6 log + 3 cloth -> 1, 600 ticks. Weight 30, so it is dragged on land. Installed at a berth it is a fixture with a 24-unit hold (Fixture Deposit). Sail row: USE(empty hand, Node = destination berth's node, slot 1), 30 ticks + 6 per water node. Uninstall row. | `Fixture_Ferry_MadeInstalledLoadedSailedUnloaded_ThroughPrimitiveControls`, `Fixture_Ferry_Refusals_FullBerth_InlandBerth_Dry`, generic `Row_OBJ-073_*` |
| OBJ-074 Ship | Shipyard recipe 1074: 10 blackwood + 4 cloth + 2 log -> 1, 900 ticks. Weight 60; hold 60. Sail row slot 2: 40 ticks + 3 per water node. | `Fixture_Ship_SailsFasterWithALargerHold_AndTheVoyageIsSaved` (with a SaveFile round trip before and after), generic `Row_OBJ-074_*` |
| BLD-015 Ferry Yard | Coast. L1: 300 labour; 2 blackwood + 2 cloth + 3 stone + 3 log. One berth (fixture slot). Workstation rows: input, install, work. | Ferry chain test; generic construction and `Recipe_InputsIn_OutputsOut` cases |
| BLD-020 Shipyard | As the ferry yard, with recipe 1074. | Ship test; generic cases |
| BLD-050 Port | Coast. L1: 500 labour; 3 blackwood + 2 gold + 5 stone + 2 mortar + 2 iron + 3 log + 4 reed. Storage 30, 4 berths; deposit and install rows. | Ferry chain test (stores the unloaded logs), refusals test |
| OBJ-086 Fish basin | Pottery recipe 1086: 3 clay + 1 charcoal -> 1, 150 ticks. Installed, it is one 8-unit container. Fill row: water, up to 6. Stock row: living fish, Room 40. Watch row: Fun 200, but only while a living fish is kept in its water (Capture on the fixture, otherwise NotEnough); watching spends no water. Uninstall is Blocked while it holds anything. | `Fixture_LiveFish_CapturedInWater_StockedInABasin_WatchedForFun_DiesWhenTheBasinRunsDry`, generic `Row_OBJ-086_*` |
| OBJ-087 Living display fish | Capture route set (correction F): USE(empty hand, the fish raw node, slot 2), 90 ticks, within a fisher's shelter's radius (the CollectRaw gate). It needs water in a carried vessel and takes 1 unit of the node's stock alive. It is a separate unique ware with nutrition 0, so it is never edible fish at the same time. At each day's end, a living fish that is not in water dies and becomes 1 raw fish in the same holder. Not in water means a carry without water, a container without water, a store, or the ground. | `Fixture_LiveFish_CarriedWithoutWater_DiesAtTheDayEnd_WithWaterLives`, the basin test, generic `Row_OBJ-087_0_Capture_RawNode` |

### Mechanics added

- **EffectKind 40 Transport** (`TransportHandler`, owner UN3b):
  - The actor stands within touch of a berth: the lowest-id operational building whose Fixtures bin holds a vessel of the row's object.
  - The target is the destination berth's node. That berth must be operational, have a free fixture slot and a passable landing node.
  - Both berths must be on water and joined by a water route. The route is a BFS over non-land nodes, run only when a voyage is validated or completes.
  - Duration = row ticks + B x water nodes.
  - At completion the vessel lot moves into the destination's Fixtures bin (new `MoveReason.Transport = 30`, numbered after the gap the coordinator set). Its hold moves unchanged. The operator, with their carry, stands on the landing node.
  - There is no new state: a vessel's place is its lot's bin.
- **EffectKind 41 Capture** (`CaptureHandler`, owner UN3b): A is the living ware. On a RawNode the animal is captured alive (B units, C the collector building). On a Fixture the row needs that animal kept there with water.
- **`LiveAnimals.DayEnd`**, called at the day end from `UnifiedHooks.TickWorld`:
  - Converts each living-fish lot that is out of water: `ConsumeReason.Died = 10` for the fish, `ProduceReason.Carcass = 13` for the raw fish. The ledger stays exact.
  - It returns at once while no living fish exists (a ledger check), so legacy and default runs do no extra work.
  - It costs one pass over carries, bins and ground lots per day, never per tick and never all pairs.
- **Uninstall fix** (`InstallHandler`): a furnishing heavier than the carry strength is dragged away with empty hands, as TAKE does. Before, uninstalling one always gave NoRoom (found by the generic `Row_OBJ-074_1_Install_Fixture` case).
- **Ids** (the lead may renumber):
  - Wares Ferry 200, Ship 201, FishBasin 202, LiveFish 203, all unique, with ware requests recorded. I chose them above the next free id (163) so they cannot collide with batch A.
  - EffectKinds 40 and 41; 27-39 are left for batch A.
  - Recipes are 126 of the 128 knowledge bits after the merge with batch A. Final after catalogue A job 3: 128 of 128 (corrected 5 Dec close-out).
- **Hooks outside my files:**
  - `Workstations.Duration` routes a Transport row to `TransportHandler.Duration`.
  - `Allowance.cs` `TickWorld` calls `LiveAnimals.DayEnd`.
  - **No brain or heuristic file was touched.**
- **Catalogue tool:**
  - `Spec.cs`: kinds and arguments.
  - `Audits.cs`: a RawNode Capture row counts as a source, and reachability has a capture step (collector built, raw ware had, water and a vessel had).

## Animal husbandry (owner WP1): what works end to end today

**Rows in scope.**
- The domestic animals in the catalogue are **sheep (OBJ-042)** and **cattle (OBJ-072)**.
- The workbook has **no pig, goat, fowl, milk or egg-laying rows**. Wild eggs (OBJ-046) and rabbit (OBJ-047) are forage, not kept animals.
- The living display fish (OBJ-087) is covered above.
- Each function below lists what exists and its fixture tests. The tests are scripted fixtures, not autonomous behaviour.

| Function | Sheep | Cattle | Fixture tests |
|---|---|---|---|
| Obtain | Herded alive on a lead from the pasture dice stock at a shepherd's shelter (BLD-052): Herd row, empty hands, one at a time. | Herded on a lead from a regenerating wild herd on pasture at a cattle farm (BLD-032): start 2, cap 2, 1 a day. | `P1e_Sheep_AreHerded_ByAUseRow_WeightUnchanged`, `P1e_Herd_LeadsOneSheep_WithEmptyHands_ItFollows_AndIsDeposited`, `D27CatalogueBTests.Cattle_HerdedFromAWildPastureHerd_AtTheCattleFarm`, `R96_LedAnimal_StepTakesLonger` |
| Keep / pen | Deposited in a store: the shepherd's shelter store, or any store. The sheep pen BLD-058 is a workstation, not an enclosure. | The cattle farm's enclosure is its store (6). Any store also works. | the P1e deposit test; `D25_EndowMissing_SheepInTheHallBin_TakenAndLed` |
| Feeding | **None.** No hunger. | **None** outside breeding, where 2 hay are put into the pen with the pair. | breeding test below |
| Breeding | **None.** Sheep come only from the dice stock. | Crop mechanic: 2 cattle + 2 hay -> 3 cattle after 7200 ticks (6 days). | `CattleFarm_Breeds_TwoCattleAndTwoHay_ThreeCattleAfterDays_NothingBeforeRipe` |
| Shearing / milking | Shearing at the sheep pen: 2 wool, 90 ticks. **D30: the same sheep comes back.** Its lot id is kept (`MoveReason.Returned = 31`); before, the sheep was consumed and a new one made. No milking row exists. | No milking row exists. | `D30CatalogueBTests.Fixture_Shearing_KeepsTheSameSheep_TwoWool_NoSheepConsumedOrMade`; generic `Recipe_InputsIn_OutputsOut` for 1056 |
| Draught | — | A led animal is a plough (Plant x0.4 at the farm). | `Fixture_Draught_LedCattle_PloughsAFarmPlot_SowingTakesFewerTicks` |
| Slaughter | Hunter's hut: 1 sheep -> 2 raw meat + 1 hide. | Hunter's hut: 1 cattle -> 4 raw meat + 2 hide. | `E1b_Slaughter_AtTheHuntersHut_ShearingAloneAtThePen`, `Slaughter_Storage_Barracks_Blocked`, `D30CatalogueBTests.Slaughter_StillConsumesTheAnimal_ByANamedReason` |
| Death | **None:** no age, illness, hunger or predation. A led animal goes to the ground with its dead leader's carry (DeathSpill) and stays there. | Same as sheep. | — |

**Conservation.** Every animal enters and leaves the ledger by a named reason:
- Collected: herded.
- ProcessInput: slaughtered, or put to breed.
- Crafted: the bred animals and the calf.
- Built: a sheep used as a hall material (D23).

The breeding pair is consumed at the pen and comes back as 3 new lots. **Identity is not kept through breeding.** The crop keeps no lot while it grows, so keeping the adults' identity would need the pair held in a pen bin during the growth. That is a small, separate change if the owner wants it.

**What the workbook says they should be, and the gap.**
- What the workbook asks for:
  - Sheep: "Herd, care or process through valid animal interaction; living identity".
  - Cattle: "Breed existing animals; oxen are not wares spawned from food".
  - Sheep pen and cattle farm furnishings: "Animal enclosure; water basin".
- The workbook defines **no** feeding rate, water use, age, lifespan, illness or death for animals.
- So today animals are **stocked living wares with no life cycle**. They are unique lots that keep their identity when led, stored, shorn or used as a plough, and are consumed only by slaughter, breeding or building.
- **Decision needed (owner):** should kept animals eat and drink? If so, how much a day and from what: hay or pasture, and the enclosure's water basin. Should they age and die? Should sheep breed? With those numbers, a day-end rule like the fish's (`LiveAnimals.DayEnd`: an unfed animal dies as a carcass, ConsumeReason.Died / ProduceReason.Carcass) is a small change.

## Water transport: passengers (D30, added after checkpoint 1)

The workbook says "Operate / transport people or goods; needs operator". The model:
- A moored ferry offers **4 places aboard**, a ship **10** (provisional). They use a "board" row: Fixture Occupy, slot 3, empty hand.
- At the end of a voyage, everyone occupying the vessel crosses with it. They are still aboard, land on the operator's landing node, keep what they carry, and their occupancy moves to the destination berth.
- A passenger leaves by stepping, as from any place.
- A boarded vessel cannot be uninstalled (Occupied).
- Test: `Fixture_Ferry_CarriesAPassengerAboard_TheOperatorWorksTheCrossing`.

## Limits (water transport, recorded)

- The operator works the crossing and is not counted as a passenger.
- The operator stays at the departure berth until the crossing completes. An interruption, such as a collapse asleep, leaves everything where it was.
- Anyone at a berth may load or unload a hold, and anyone may board.
- Vessels sail only between buildings on coast nodes that have a free fixture slot.
- There is no sea state, no wreck and no time spent at sea by the bodies: they are placed on arrival.

## Planner needs, per row (for the BRAIN agent)

- **OBJ-072 cattle, draught:**
  - Lead a cattle (Herd) and use it as the source of the farm's sow row (Plant).
  - Its value is time saved per sowing (x0.4).
- **OBJ-042 sheep / OBJ-072 cattle, husbandry:**
  - Shear without losing the sheep: the sheep comes back, so wool is a renewable yield of one kept animal.
  - Breeding is worth 1 calf per 2 hay and 6 days. The pair is out of use while it breeds.
  - Slaughter is final.
- **OBJ-073 ferry / OBJ-074 ship:**
  - A movement edge between known berths with a vessel moored at the departure berth, costing row ticks + water steps x B.
  - The destination needs a free slot.
  - Cargo plans: deposit into the hold (Fixture slot 1), sail, TAKE out.
  - Passenger plans: board (Fixture slot 3), wait, step off.
  - Who owns the voyage (operator or passenger) is a social question.
  - The Act v1 head cannot name a Node target, a neural gap.
- **BLD-015 ferry yard / BLD-020 shipyard:** build the vessel (recipe), TAKE it (dragged), install it at a berth (slot 2).
- **BLD-050 port:** a berth with 4 slots and storage 30. It is a destination worth reaching for its store.
- **OBJ-087 living display fish:**
  - Carry water in a vessel, then capture at the fish node near a fisher's shelter.
  - Keep it in water before day end, or it becomes raw fish.
- **OBJ-086 fish basin:**
  - Make it at the pottery, install it, fill it with water and stock a living fish.
  - Watching gives Fun 200 and needs no water. Keep its water topped up.

## Outstanding, with blocker and the decision needed (questions for the owner)

1. **Draught hauling and carts (land vehicles).**
   - Blocker: there is no workbook land-vehicle row, and every catalogue row must be tied to a workbook row. A pack-animal carry bonus would change carry/TAKE legality, which the MECHANICS agent owns and which this batch must not touch.
   - Decision needed: add a workbook row for a cart, sledge or pack animal, with capacity, speed and draught requirement. Or rule that draught means ploughing only.
   - The Transport handler already has land medium A 0 reserved; it is refused today.
2. **BLD-003 Gamekeeper's Hut.**
   - Blocker: the workbook gives no physical effect ("manage animal habitats; no increase/depletion of infinite rabbit forage"). Correction E says it has no engine effect until one is defined.
   - Decision needed: what it physically does. Options:
     - raise the regrowth of rabbit forage, or a game deposit, within a radius;
     - be the collector for a wild-game deposit;
     - reject it as non-functional.
3. **BLD-007 Ranger's Hut.**
   - Blocker: as above ("maintain visible woodland; no extra dice allowance").
   - Decision needed: a physical effect, such as replanting felled wood nodes or slowing their depletion within a radius. Or reject it.
4. **OBJ-099 Sun marker.**
   - Blocker: its effect is a "local daylight time cue", but no person perceives the time of day, and the twelve controls cannot read a clock.
   - Decision needed: should a person read the time of day from an installed sun marker (a new percept, BRAIN)? Or is it a decoration (Room relief) and so not a mechanic? It could also belong with batch A's information objects.
5. **Seasons and weather for crops.**
   - Blocker: there is no workbook row. Night cold, exposure, shelter and the lean season exist.
   - Decision needed: whether crops get a growing season or weather and, if so, the numbers.
6. **Animal life cycle** (feeding, water, ageing, death, sheep breeding): see Animal husbandry above.
7. **ROW_STATUS.md / .json:** not regenerated. The bench agent owns it.
8. **Autonomous use:** none of these rows is shown autonomously. What is claimed is that they work mechanically and are reachable.

## Pins

The batch was re-pinned three times as unity/poc moved:
- on 46a1d13 (commit 56b99c8f);
- on 6fa1ee44 (merge a8a2d975);
- finally on **2db4d4f8** (the reference policy default). These pins are the ones of record.

Old -> new for the final re-pin:

| Pin | Old (unity/poc 2db4d4f8) | New |
|---|---|---|
| D18 default (`PinnedDefault2dValue`) | 9a99607603016970 | 25be78c0d6216a14 |
| OldDefault (`PinnedOldDefault2dValue`) | b28906f0fcd91834 | fe156a629fd4c852 |
| --hq 0 (`PinnedPreHq2dValue`) | 4f3ef0cb5bd67fd6 | becbdd74f7d5cbcc |
| D27 dev3 full stock 2 days | 10055489692482287081 | 470866301230258182 (0688da67fd881806) |
| D28 C1 day-end hashes | 27627f04e898899b, 8b8c46995b0235e9, 18cdac4604b3eb48, 42ec446737eb1410 | c0221f96413a0682, 0688da67fd881806, 9af18c65383fb2b6, 8dfe335aecfb6122 |

Earlier re-pins, superseded and recorded for the history:
- On 46a1d13: default 453a14c7106517c2 -> ca8b090fe607ef92; OldDefault 188b2c4c66ba0317 -> 5cb9a3c7714e6af4; --hq 0 c352e90da4dfe433 -> 90ea4a43cd09b3b1.
- On 6fa1ee44: default e939234d138f3563 -> 18b3d31688b186ab; OldDefault b28906f0fcd91834 -> fe156a629fd4c852; --hq 0 933742264b9d91c5 -> 7a7d5cf1906c3b1d.

Cause: the catalogue content (draught plough row, the seven new rows, 47 interaction rows) shifts the frozen row indexes, and the uninstall fix applies. CatalogueHash after the merge: 207ca7f6...

Legacy neutrality pins (M4, M5, F1, Demog*): unchanged. They passed with no edit in both verification runs.

**After commit 3394b057** (not yet re-pinned, by the merge order) these changes landed:
- shearing keeps the same sheep (`Workstations.Run`: a living animal that is both an input and an output of a recipe is moved, not consumed and remade; `MoveReason.Returned = 31`);
- the ferry and ship "board" rows and passengers (+2 catalogue rows, 712 in all).

Shearing changes lot ids, and the board rows shift the frozen row indexes, so the pins will move. They are measured on "your turn".

Merge notes:
- Batch A's ranged combat landed first. It holds `EffectKind.Shoot = 27` and `MoveReason.Shot = 19`, so my `MoveReason.Transport` is **30** (the coordinator's numbering: move reasons from 30).
- Batch A also created `EffectHandlers.D30.cs`, so my handlers moved to `EffectHandlers.D30B.cs`.
- Merge of a56d117b: batch A added `EffectHandlers.D30b.cs`, which differs from mine only in case and collides on Windows, so mine is now `EffectHandlers.D30CatB.cs`.
- Effect kinds: A 28 Inscribe, 29 ReadRecord, 30 Sound; mine 40, 41; 31-39 reserved. Move reasons unchanged (A 19, mine 30, 31). Wares: A 110, 164; mine 200-203.
- A made Occupy B (vantage) a required argument, so the ferry and ship board rows now state B 0.
- Slots: A's only new Node row is the message token's mark (slot 1, source Ware). Mine are sail rows (slots 1-2, source EmptyHand), so the keys differ and nothing collides. No row of A's targets my vessels or the fish basin.
- Recipes are now 128 of the 128 recipe knowledge bits (A +3: 1096, 1128, 1139; mine 1073, 1074, 1086). The next recipe needs the bit budget raised.
- Food servings: none of my recipes outputs food. A living fish becomes raw fish (OBJ-012's ware) only at day end, by ConsumeReason.Died / ProduceReason.Carcass, not by a recipe, so Audits.FoodServings does not apply.
- Catalogue: 137 objects, 49 buildings, 128 recipes, 721 rows; CatalogueHash af9f1f81.
- Recipes are now **126 of the 128** knowledge bits (at that batch; final 128 of 128, see below (corrected 5 Dec close-out)).

**Re-pin on the merge of a56d117b** (once). Cause: this batch's catalogue data (ferry, ship, port, ferry yard, shipyard, fish basin, living fish rows and recipes 1073/1074/1086; the cattle draught row at the farm), plus passengers and the kept sheep.

| Pin | a56d117b | d30-catb |
|---|---|---|
| D18 default | da55ee86c5fdf7ef | e5a3a1cc319d92d7 |
| D27 dev3 | 6671334477672091933 | 9331021699656974858 |
| D28 day ends | 931e068418decda4, 5c95575c7776111d, 71c4ff2255220918, 5802b5bde05cd41a | f478c2a6ed0a0dc1, 817e72cc4784020a, d11c9de664523f41, 20e9349b1c2251a6 |

**Legacy pins, re-pinned on the coordinator's ruling.** Three steps for each:

| Pin | Pinned on 54e1e72e | Measured on a56d117b (catalogue A checkpoint 2 rows, not pinned at the time) | d30-catb (catalogue B rows and the cattle draught row) |
|---|---|---|---|
| OldDefault | b28906f0fcd91834 | 81c380823beb71d9 | 7b1a76aef9be2349 |
| --hq 0 | 01effb08e8aeeb70 | 3fc72f4b8bbfccff | 139d54a471d778ec |

The bisect evidence that follows was recorded before the ruling:
- OldDefault, pinned b28906f0fcd91834: a56d117b gives 81c380823beb71d9, d30-catb gives 7b1a76aef9be2349.
- --hq 0, pinned 01effb08e8aeeb70: a56d117b gives 3fc72f4b8bbfccff, d30-catb gives 139d54a471d778ec.

The a56d117b values come from a clean detached checkout, with each test run alone. **a56d117b does not reproduce its own OldDefault and --hq 0 pins.**

Bisect, all on the merged tree:
- My three code paths disabled together (kept sheep, the fish day end, the uninstall fix): the hashes are unchanged, so the code is neutral.
- unity/poc's generated catalogue with all my code: exactly the a56d117b values.
- My 7 rows deactivated (with the capture row and the recipes): a third value.
- The draught row also removed: the a56d117b values.

So what reaches the legacy configuration is **catalogue data, not code**. Both the cattle draught row (a Plant tool row on the farm BLD-033, with the cattle tool multiplier) and the new rows and recipes move it. Removing recipes alone moves the hash to yet another value.

The likely mechanism is that inserted rows and recipes renumber the fixed catalogue indexes (CatalogueRefConverter.IndexOf; recipe positions used as knowledge bits) for every later row. That is inferred, not traced line by line.

M4, M5, F1, Demog* and Neutrality: 60 of 60 passed on the merged tree, no edit.

## Coast sites in shipped worlds (job 2, measured 5 Dec, seeds 900001-900020, tick 0)

**What was measured.**
- `Sites.SiteStatus` was checked for every coast node, for every faction.
- Worlds:
  - wild: the default 6 tribes, HQ on;
  - the settlement tier's worlds one, two and three.
- The probe was a temporary explicit test and is not committed.
- Every coast node inside the faction's area that is not legal is counted under exactly one reason.
- f-s = faction-seeds.

| World | Design | f-s | f-s with coast in area | Legal nodes (f-s) | In-area coast nodes | Only a water point | Only forage/raw | Only built/adjacent/road | Water + forage | Built/adjacent + another | Legal if water points were ignored, nodes (f-s) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| wild | ferry yard, shipyard, port | 120 | **0** | 0 | 0 | — | — | — | — | — | 0 |
| one | ferry yard / shipyard / port | 20 | 20 | **0** | 721 | 12 | 0 | 228 | 11 | 470 | 12 (6) |
| one | fisher's shelter (reference) | 20 | 20 | 12 (6) | 721 | 0 | 0 | 228 | 11 | 470 | — |
| two | ferry yard / shipyard / port | 40 | 40 | **0** | 1671 | 28 | 0 | 520 | 31 | 1092 | 28 (19) |
| two | fisher's shelter (reference) | 40 | 40 | 28 (19) | 1671 | 0 | 0 | 520 | 31 | 1092 | — |
| three | ferry yard / shipyard / port | 60 | 60 | **0** | 2738 | 37 | 0 | 845 | 47 | 1809 | 37 (26) |
| three | fisher's shelter (reference) | 60 | 60 | 37 (26) | 2738 | 0 | 0 | 845 | 47 | 1809 | — |

**Findings.**
- Each world has 456 coast nodes. Every coast node touches the sea, so none is coast only because it sits at the edge of the grid.
- Water points on coast nodes: about 270-305 salt points and 35-62 fresh points per world.
- **On all 120 world-seed combinations, no ferry yard, shipyard or port has a legal coast node.** They stand only where the scenario places them.
- The exclusions:
  - **Wilderness:** the starting HQ areas contain no coast node. This is geography plus where the start areas are, not a site rule.
  - **Developed worlds:**
    - About 97% of in-area coast nodes are excluded by a building or site on or next to them, alone or together with another reason. That is genuine settlement crowding.
    - The rest is excluded only by a **water point on the node**: 12, 28 and 37 nodes in worlds one, two and three.
    - The fisher's shelter, a raw collector, is legal on exactly those nodes, because R122 lets a raw collector stand on a natural water point.
  - Forage or raw nodes alone exclude nothing.

**Proposal (not done; it is a rule change in code, not a datum).**
- Extend the R122 waiver in `Sites.SiteStatus` from raw collectors to every design placed by the Coast rule: a berth may stand on a shore water point, and the point stays usable.
- The change is generic, by placement rule, and touches only the four Coast designs. The fisher already has the waiver.
- It would give legal berth sites in 6/20, 19/40 and 26/60 faction-seeds of worlds one, two and three.
- It would still give none in the wilderness worlds, whose areas have no shore.
- It needs a fixture test and R151-style proof: pins unchanged in runs that place no coast building, or a re-pin with that cause.

**Two berths on one water body.**
- Every shipped world has **one water body, the sea**, so any two berths are joined by water.
- Seeds with at least 2 scenario-standing berths:

  | World | Seeds with at least 2 berths |
  |---|---|
  | one | 0/20 (at most 1 ferry yard) |
  | two | 8/20 |
  | three | 14/20 |
  | wild | 0/20 |

- A planner route between standing berths therefore exists only in worlds two and three, on those seeds.
- A scenario port stands in only 2/20 seeds of world two and 3/20 of world three. The other standing berths are ferry yards and shipyards.

## R162: a Coast design may stand on a water point (implemented 5 Dec, approved by the coordinator)

**The rule.**
- `Sites.SiteStatus` waives the water-point exclusion for every design placed by the Coast rule, as R122 does for raw collectors. The water point stays usable.
- The code is `Sites.WaivesWaterPoint(def)`: a raw collector, or `Placement == PlacementRule.Coast`.
- No building id appears in the code. Non-coast designs are untouched; Land and Any designs are still refused on a water point.

**Tests**, in `D30CoastSiteTests`:
- the waiver is decided by placement rule, for every catalogue building;
- a fixture: a ferry yard is placed, contributed to and laboured on a fresh shore water point through USE. The point still exists, and drinking and washing at it work. A Land/Any design is still refused there (Occupied).
- a regression on worlds one, two and three, seeds 900001-900003: the standing berths plus the legal free berth nodes must be at least the floors measured with R162.

  | World | 900001 | 900002 | 900003 |
  |---|---|---|---|
  | one | 1 | 1 | 0 |
  | two | 2 | 2 | 2 |
  | three | 4 | 4 | 4 |

  Before R162 the counts were one 1/0/0, two 2/2/0, three 3/4/2.

**Effect on the shipped worlds** (seeds 900001-900020, tick 0, re-measured).
- The scenario builder also sites by `Sites.SiteStatus`, so the developed scenarios now place the berths themselves. Those placements use up the freed shore nodes, so legal *free* nodes stay about 0.
- What a planner needs, two berths on one water body, now exists far more often:

  | World | Seeds with a ferry yard (before -> R162) | With a shipyard | With a port | Seeds with at least 2 standing berths |
  |---|---|---|---|---|
  | one | 9 -> 15 | 0 -> 4 | 0 -> 1 | 0 -> 4 |
  | two | 12 -> 20 | 4 -> 12 | 2 -> 2 | 8 -> 18 |
  | three | 20 -> 20 | 10 -> 19 | 3 -> 5 | 14 -> 20 |

**R151 proof** (`research --hash-every 1`, 20 days, the build before R162 at 7a2fa307 against R162):
- **C6, seed 900001:** day hashes 20/20 identical; the deterministic output files are byte-identical (memory.csv and run.json carry wall clock).
- **C1 (developed3,stock:2), seed 900002:** 20/20 identical, files byte-identical. Its tick-0 layout is unchanged.
- **C1, seed 900001:** differs from day 1. The tick-0 layout differs because the scenario builder now places a shipyard (0 -> 1); 110 of 276 building positions shift after it.
- Tick-0 layouts across 9 scenario-seeds (developed3, developed2, dev:1) differ exactly where the builder places an extra berth:
  - developed3 900001: +1 shipyard;
  - developed3 900003: +2 ferry yards;
  - developed2 900003: +2 ferry yards;
  - dev:1 900002: +1 ferry yard.

  The other five are identical.
- In none of these 20-day runs did the heuristic site a berth.

**Pins.**
- Unchanged: D18 default, OldDefault and --hq 0 (wilderness).
- Moved by the scenario's new shipyard on developed3 seed 900001, and not re-pinned (held for the coordinator):
  - D27 dev3: 9331021699656974858 -> 16359584401094124632;
  - D28 C1 day ends: -> 6c8874813f68a343, e308eb56043ca458, cb47d54a5f0799dd, e4363ef12aebc991.

**Developed-world layouts change on some seeds (coordinator ruling).**
- R162 is a scenario change: the scenario builder sites through the same rule and now places berths.
- So every developed-world table measured before R162 must be re-run after it lands: the competence tiers, the WP5 baselines and the settlement-world audits. Wilderness runs are unaffected.
- The D27 dev3 and D28 C1 day-end pins are re-pinned on the next merge with that cause: developed3 seed 900001 gains a shipyard, and 110 of 276 building positions shift.
- D18 default, OldDefault and --hq 0 stay unmoved by R162.

## Owner findings: coast and water transport (5 Dec)

- **Wilderness:** no starting HQ area contains a shore node on any of 20 seeds (120 faction-seeds). A berth there needs an HQ founded at the coast later. This is geography and start placement, not a site rule.
- **Water transport between settlements** exists at tick 0 only between scenario-placed berths in the developed worlds. Every shipped world has one water body, the sea.
  - Before R162: seeds with at least 2 standing berths were one 0/20, two 8/20, three 14/20, wilderness 0/20.
  - With R162: one 4/20, two 18/20, three 20/20, wilderness 0/20.

## Catalogue budgets and numbering (for future batches)

- **Recipes are at 128 of the 128 recipe knowledge bits.** The next recipe needs `BrainState.RecipeBits` raised, which is a state-format change (saved minds and the hash).
- **Inserting rows mid-catalogue renumbers the fixed indexes of every later row and recipe.** Objects and buildings are ordered by CatId, and the indexes come from `CatalogueRefConverter.IndexOf` and the recipe positions used as knowledge bits. That is why every catalogue batch moves all pins, the legacy OldDefault and --hq 0 included.
- **Recommendation (not done now):** number new interaction rows and recipes after all existing ones, as D20 already does for the hall's and the roads' late rows and as the supplement rule does for objects. A future batch would then leave existing indexes alone and move pins only through behaviour.

## Verification on the merge with unity/poc a56d117b (5 Dec)

- `dotnet build DotNet -c Release --no-incremental`: succeeded.
- `check-game-compile.ps1`: 0 errors.
- Catalogue format, generate, validate and report: validate OK. CatalogueHash af9f1f81; 137 objects, 49 buildings, 128 recipes, 721 rows.
- Neutrality, Demog*, M4, M5, F1 together with D18, D27Scenario and D28Day3: the 60 neutrality tests passed. The 3 failures were the expected pin moves, since re-pinned.
- R152 set (Static*, UN6BrainTests.Brain_Budget, D18, D27Scenario, D28Day3, LiveRunEquivalence, HealthCommand), plus Catalogue*, D30*, UN3b*, WP4_OldDefault and D20_Hq0: 485 of 487 passed.
  - The 2 failures are the held pins, OldDefault and --hq 0 (see Pins). Only OldDefault is the legacy pin; --hq 0 is a default-policy pin (R168) (corrected 5 Dec close-out).
- `sim-health.ps1`, to a file: SIMULATION HEALTH (normal) PASS, all 8 checks.
- Not run: the full suite (by instruction).

## Verification (what ran, 5 Dec, on the merge with unity/poc 2db4d4f8)

- `dotnet build DotNet -c Release`: 0 errors.
- `check-game-compile.ps1`: 0 errors.
- `God.Catalogue validate`: OK.
- Generated with the tool: `report` and `manifest-status`. ROW_STATUS is left to the bench agent.
- `dotnet test` filtered runs:
  - God.Sim.Tests, filter Static|UN6BrainTests.Brain_Budget|D18|D27Scenario|D28Day3Hash|LiveRunEquivalence|HealthCommand|Catalogue|P2|Save|Hash|Determinis|D30|D20|WP4|D19|D25TimeBudget|M4|M5|F1|Demog|UN0|UN3b|Competence|S2World|HeuristicBrainTests|P5Combat: **176/176 passed**.
  - God.Runner.Tests, the same filter: **643 passed, 1 failed**. The failure is `HeuristicBrainTests.H1_H2_H3`, the known gate, left untouched.
  - After `MoveReason.Transport` was renumbered 20 -> 30: D30CatalogueBTests, the five pin tests and Row_OBJ-07x ran again, 30/30 passed.
- Legacy neutrality pins (M4, M5, F1, Demog*): passed with no edit.
- `AgentScripts/sim-health.ps1`, redirected to a file: **PASS**.
- The full suite was not run.
- Earlier run, on 46a1d13, kept for the record: `UN3bFurnishingTests.Latrine_And_Waste` failed on the Node slot clash. It was fixed by moving that test's own row to slot 3.
