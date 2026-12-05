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
  - Recipes are 126 of the 128 knowledge bits after the merge with batch A.
- **Hooks outside my files:**
  - `Workstations.Duration` routes a Transport row to `TransportHandler.Duration`.
  - `Allowance.cs` `TickWorld` calls `LiveAnimals.DayEnd`.
  - **No brain or heuristic file was touched.**
- **Catalogue tool:**
  - `Spec.cs`: kinds and arguments.
  - `Audits.cs`: a RawNode Capture row counts as a source, and reachability has a capture step (collector built, raw ware had, water and a vessel had).

## Limits (water transport, recorded)

Water transport is the smallest model that is honest:

- One person crosses per voyage; there are no passengers.
- The operator stays at the departure berth until the crossing completes. An interruption, such as a collapse asleep, leaves everything where it was.
- Anyone at a berth may load or unload a hold.
- Vessels sail only between buildings with free fixture slots on coast nodes.
- There is no sea state, no wreck and no travel time spent at sea by the body; the body is placed on arrival.

## Outstanding (exact, with blockers)

- **Draught "moving more" (hauling, carts):**
  - There is no workbook land-vehicle row. A catalogue row must be tied to a workbook row, so an "Ox" or "Sledge" cannot be added.
  - A pack-animal carry bonus would change the carry and TAKE legality rules, which the MECHANICS agent owns.
  - The Transport handler has a land medium (A 0) reserved and refused.
- **Planner (BRAIN agent):**
  - Voyages need a movement edge between known berths with a moored vessel, costing ticks + steps x B.
  - Cargo needs planning: deposit into the hold, sail, take out.
  - Living fish need: capture with water carried, then stock a basin that holds water.
  - The Act v1 head cannot name a Node target (a neural gap, not today's work).
- **BLD-003 Gamekeeper's Hut, BLD-007 Ranger's Hut:**
  - The workbook gives no physical effect: "no increase/depletion of infinite rabbit forage" and "maintain visible woodland; no extra dice allowance".
  - Manifest correction E says these have no engine effect until one is defined.
  - Blocker: an owner decision on what they physically do. Otherwise they are non-functional and must not be counted.
- **OBJ-099 Sun marker:**
  - Its effect is a "local daylight time cue". A person's observation has no time-of-day percept, and the controls are fixed at twelve.
  - Blocker: a percept or knowledge design (BRAIN), or classing it with the information objects (batch A).
- **Seasons and weather for crops:** not built. Night cold, exposure, shelter and the lean season exist. Blocker: an owner or design decision; there is no workbook row.
- **ROW_STATUS.md / .json:** not regenerated here. `god-train row-status` needs a run file of the default arm; run without one, it would zero the autonomous columns. That is left to the WP6 audit.
- **Autonomous use:** none of these rows is shown autonomously. Mechanically functional and reachable is all that is claimed.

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

Merge notes:
- Batch A's ranged combat landed first. It holds `EffectKind.Shoot = 27` and `MoveReason.Shot = 19`, so my `MoveReason.Transport` is **30** (the coordinator's numbering: move reasons from 30).
- Batch A also created `EffectHandlers.D30.cs`, so my handlers moved to `EffectHandlers.D30B.cs`.
- Recipes are now **126 of the 128** knowledge bits.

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
