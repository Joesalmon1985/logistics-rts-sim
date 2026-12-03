# D24 primitive relief audit (owner D26, 3 Dec 2026)
Read-only audit of the code; nothing was built, compiled or run. All paths are under `Assets/God/Sim` unless noted. Units: 1200 ticks per day; pressure 0-1000; a drive (Hunger, Fatigue, Cold, Fear, Pain) is stored x1000 and `Needs.Apply` multiplies by 1000 (`Unified/Needs/Needs.cs:50`). "per tick" below is in pressure points.

## Finding in one paragraph
The D24 baseline table flags rows, not mechanics. Three of its six flags are misreadings: Safety falls passively and by moving away (A), Warmth already falls by day passively (night cold in the open is the gap, B), and the Play handler already accepts an empty hand and already relieves Social from shared play, so Fun and Social lack only a catalogue row (B). Comfort, Room are genuinely absent (C). Nothing in `Needs.Tick` relieves any channel; the seven extension channels only rise there (`Unified/Needs/Needs.cs:84-100`).

## Per need

### Hunger (A)
- Rule: 500/day (+200/day while working), `Population/PopulationSystem.cs:317-318` (Body, `HungerPerDay` = `Population/PopulationTuning.cs:14`). Child eats less (`:318` household hook).
- Relief: Forage (`Unified/EffectHandlers.UN1.cs:20-57`, infinite natural places per hex type `UnifiedTuning.UN1.cs:14-22`) then Eat (`Unified/Interactions/Effects.UN3b.cs:100-134`). Needs no building, no made good. Triggered by USE empty hand on ForagePlace, then USE carried lot on Self.
- Primitive NPC: yes, no hall dependence. Heuristic: yes (CatalogueMeans `Eat`/`Forage` cases, `Brain/Heuristic/CatalogueMeans.cs:195,232`).

### Thirst (A)
- Rule: 800/day, x0.5 asleep, x0.9-1.4 per person; child +300, elder +200 (`Needs.cs:60-100`); damage from 900 (`UnifiedTuning.UN1.cs:46`).
- Relief: DrinkWash slot 1 on a natural WaterPoint, 400 per 20 ticks (`EffectHandlers.UN1.cs:64-96`; catalogue Water drink row). Fresh points on every wetland node plus a spring per Forest, Mountain, Pastures, Fields hex (`World/World.cs:169-188`). Heuristic: yes.
- Hall dependence: none (reach audit `World/ReachAudit.cs`).

### Energy (A)
- Rule: awake 450/day (+work, +walk, +1300/day dusk and night), `PopulationSystem.cs:320-322`.
- Relief: SLEEP primitive anywhere, 2000/day recovered (1.67/tick) (`Motor/Motor.cs:170-178`; Body `:320`). Note `Motor.Sleep` always sets Hut=0 (`Motor.cs:176`), so a unified sleeper never uses the hut rate (3400); only the hall's Occupy row adds Energy relief on top. Wake at fatigue <= 80, collapse at 1000 (`Motor.cs:181-217`). Heuristic: yes (`HeuristicPolicy.Family.cs:30`, `HeuristicPolicy.cs:1363`).

### Warmth (B)
- Rule (Cold drive): at night in the open +3600/day (3/tick, night = permille >= 750, 300 ticks, peak ~900) (`UnifiedTuning.UN1.cs:51`, `PopulationSystem.cs:331-335`). Worn goods remove a permille (`:334`).
- Passive relief that exists and the baseline missed: every non-night tick (day and dusk) cold falls 1600/day = 1.33/tick (`PopulationTuning.cs:27`, `PopulationSystem.cs:337`), walking or not. That is the "sunshine" mechanic: the peak ~900 is cleared in ~680 ticks, so cold resets daily. Covered (occupying a building place or bedding, `Person.Occupying != 0`) falls at 3000/day and takes no exposure (`:326-330`, `:355`).
- Gap: nothing covers a person outdoors at night. Peak ~900 crosses BandPain 800 for the last ~35 ticks: exposure loss 400/day scaled (`UnifiedTuning.UN1.cs:53`, `PopulationSystem.cs:355-358`), a few permille of health per night, recovered by day if fed. Survivable, but there is no relief action and no natural shelter or huddling.
- Catalogue: only sleeping mat (60/100 ticks), hearth Fuel, shelters (`Workstations.cs:225`). Heuristic has no Warmth means without them (`HeuristicPolicy.cs:447` skips channels with no `ByNeed` row).
- Hall dependence: the only covering is the hall's Occupy.

### Safety (A, by passive decay and distance)
- Rule (Fear drive): no rate in peace. Raised by an EnemySoldier in sight, +150 per think (`PopulationSystem.cs:717-718`), a blow on the person +300 (`Interactions/EffectHandlers.UN8a.cs:116`), a blow seen +150 (`:84-95`).
- Relief: Fear falls 2400/day = 2/tick always (`PopulationSystem.cs:338`; `PopulationTuning.cs:29`); a threat out of sight is not re-added, so distance is the relief. Heuristic Retreat step exists (`HeuristicPolicy.Combat.cs:139-243`), Fear is a percept input (`Percept/Percept.UN2.cs:242`).
- The hall's Safety +50 per 100 ticks (`Occupancy.cs:133-139`) is redundant. The channel is event-only; in peace it is 0 and nothing needs relief. Classification A. The baseline "FLAG" is a row-count artefact.

### Pain (A)
- Rule: event only (injury, toxic meal); Pain = max(Injury, PainExtra) (`PopulationSystem.cs:340-344`).
- Relief, natural: PainExtra falls 600/day, 1200/day asleep (`:341-343`, `PopulationTuning.cs:33-34`); Injury heals 40/day (`:343`, `PopulationTuning.cs:62`; slow: a 500 injury takes ~12 days). Herbs: forage in Forest and Mountain (`UnifiedTuning.UN1.cs:37`), Treat Pain 500 + 1 injury step (100) per 60 ticks (`Interactions/EffectHandlers.E1.cs:39-55`; catalogue Herbs treat, treat-self). Heuristic: yes via `ByNeed[Pain]` (Treat case, `CatalogueMeans.cs:209`).
- Not hall dependent. Only the heuristic's trigger (pain threshold) is a policy matter.

### Hygiene (A)
- Rule: 250/day, x0.5 asleep, x0.9-1.1 (`UnifiedTuning.UN1.cs:40`, `Needs.cs:98`). Waste lying on the ground within 2 nodes adds 50 (`Effects.UN3b.cs:499`, `UnifiedTuning.UN3.cs:24`).
- Relief: DrinkWash slot 2 at any WaterPoint (salt too), 400 per 20 ticks (`EffectHandlers.UN1.cs:91-92`). ~0.5 use/day. Heuristic: yes.

### Bladder (A)
- Rule: 600/day, x0.5 asleep, child +300 elder +200.
- Relief: "relieve outdoors", Self, empty hand, slot 3, 1000 per 30 ticks; waste lot on the ground decays after 3 days (`Effects.UN3b.cs:454-504`, `UnifiedTuning.UN3.cs:26`). Heuristic: yes (`CatalogueMeans.cs:197-202`). No hall dependence. Side effect: +50 Hygiene and +50 Room to people within 2 nodes (`Effects.UN3b.cs:494-501`), which is the only existing way Room is driven by surroundings.

### Social (B)
- Rule: 200/day, x0.5 asleep, temperament (Boldness) +-10% (`Needs.cs:60-100`, `UnifiedTuning.UN1.cs:40`). Nothing else lowers or raises it.
- Existing paths: (1) PlayHandler: Social +150 when another person's Play completed within 2 nodes in the last 120 ticks (`Effects.UN3b.cs:529-532`, `UnifiedTuning.UN3.cs:28`). The handler accepts an empty hand (`:516`: only a non-zero source lot must be carried), but every catalogue Play row needs a made ware (Hide ball, Strategy board, Model hut, Toy cart, Drum, Toy) and `CatalogueMeans.cs:212` registers only `SourceReq.Ware` self rows. (2) Fixtures and the hall: Occupy rows relieve Social only with a second body in the same building (`Occupancy.cs:101-106,137`). (3) GESTURE changes no need: `Motor/Gesture.cs:7-12` states "none moves goods, changes needs"; `Social4.Gestured` (`Motor/Social4.cs:29-60`) only teaches or holds out goods. Passive proximity: none.
- Asymmetry bug to fix with the proposal: only the later player gets Social; the earlier one gets none.
- Heuristic: `HeuristicPolicy.Social.cs` Tell, Visit, Share, Trade are scored by knowledge and exchange, not by Social pressure; Social has no `ByNeed` row without a hall or fixture.

### Fun (B)
- Rule: 250/day, x0.5 asleep, Industry +-10%. Relief: Play (above) with a made toy, or a fixture. The handler is generic, the catalogue has no bare-hands row. Same heuristic gap.

### Comfort (C)
- Rule: 150/day, runs at full rate asleep (`Needs.cs:98`), Patience +-10%.
- Relief: only Occupy/NeedRelief rows of beds, stools, benches, mats, hall (`Occupancy.cs:131-141`). No passive or terrain relief; sleeping does not touch it.

### Room (C)
- Rule: 100/day, full rate asleep; rises +50 per outdoor Waste event within 2 nodes. The workbook says "local crowding, waste, noise" (catalogue NEED Room), but no crowding is computed anywhere in `Needs.Tick`; the heuristic's `m.Crowd` (`HeuristicPolicy.Found.cs:27-39`) feeds HQ founding only and is not a need.
- Relief: only fixture rows (ornaments, racks, work surface, waste basket, memorial). Moving away does nothing.

## Summary table
| need | class | relief with no goods/buildings | start-hall dependent | heuristic uses it |
|---|---|---|---|---|
| Hunger | A | forage + eat | no | yes |
| Thirst | A | drink at natural water | no | yes |
| Energy | A | SLEEP anywhere | no | yes |
| Warmth | B | daytime fall (passive) works; night has none | covering only in hall | no row, never acts |
| Safety | A | passive Fear fall 2/tick, move away | no | Retreat only |
| Pain | A | natural fall + herbs | no | yes |
| Hygiene | A | wash at water | no | yes |
| Bladder | A | relieve outdoors | no | yes |
| Social | B | handler ready (shared bare play), no row | hall only today | no |
| Fun | B | handler ready, no row | hall/fixtures | no |
| Comfort | C | none | hall/fixtures | no |
| Room | C | none | fixtures | no |

## Proposals (B and C)
All are unified-only, each behind a new `UnifiedTuning` field whose default 0 (or the omit-when-default pattern, `IOmitWhenDefault`) keeps today's behaviour, so no pin moves until the owner enables it and re-pins. Legacy worlds never reach these paths: `Body()` already branches on `u1 != null` (`PopulationSystem.cs:316,326,329`) and `Needs.Tick` runs only when `Unified.WorldOn` (`UnifiedHooks.UN1.cs:12`).

Tick budget reference (1200/day): the baseline has 198 ticks (16.5%) residual, but about 308 ticks of "other needs" (25.7%) are mostly hall sitting, which a primitive start would replace. The proposals add roughly 70-110 ticks/day in total (6-9%), so discretionary stays near 10-15% on the baseline travel and hall-free figures. To be measured with `TimeBudgetObserver`, not assumed.

1. Fun and Social, a bare-hands Play row (file `Unified/Interactions/` new `PrimitiveRows` static class, as `ConflictRows.EmptyHandStrike` at `EffectHandlers.UN8a.cs:28-31`, passed as extra rows at `Interactions/Resolver.cs:244`; or a natural-object row in the catalogue workbook). Row: Self, empty hand, `Play`, A = 300 (Fun) per 60 ticks = 5/tick vs rate ~0.2/tick: about 0.7 uses/day = 42 ticks. The handler already gives Social +150 when shared, so a pair that plays together gets about 150 each per use; use ~0.7/day gives 105/day against ~170/day effective Social rate. Add:
   - mutual relief in `PlayHandler` (`Effects.UN3b.cs:529-532`): also relieve the earlier player `p.Npc` by the same Social amount (tuning `PlayMutualSocial`, default 0);
   - passive company in `Needs.Tick`: when another awake person is within 2 nodes, Social falls 0.10/tick (tuning `CompanyPerTick`; checked every 20 ticks id-staggered via `u.Index.Nearest`, cost O(1) per person per 20 ticks), worth ~100/day with company 60% of the time;
   - heuristic: extend `CatalogueMeans.cs:207-221` to register a Self, empty-hand Play or NeedRelief row (today it requires `SourceReq.Ware`), so `ByNeed[Fun]` is non-empty; add a "join play" candidate near a person who played in the last 120 ticks (small, in `HeuristicPolicy.Social.cs`). Slot: free Self empty-hand slots are 1 and 2 (relieve outdoors is 3); slot range is documented 0-3 (`Primitives.cs:52`), so widen it or give the new row slot 1.
2. Comfort (C): two paths. (a) Sleeping outdoors on soft ground relieves Comfort: in `Needs.Tick`, asleep and the node's hex type is not Desert or Mountain (`World/HexTypes.cs`), Comfort -0.30/tick (tuning `SleepComfortPerTick`); 300 sleeping ticks = -90/day against +150/day rate. (b) a bare-hands "rest" row (Self, empty hand, `NeedRelief` Comfort 150 per 60 ticks = 2.5/tick); remaining ~60/day needs ~0.4 use/day = 24 ticks. The relief handler `NeedReliefHandler` (`Effects.UN3b.cs:137-151`) needs a small environment check (not Desert) to count as "suitable surroundings", or a new effect argument. Heuristic: needs the CatalogueMeans extension above.
3. Room (C): compute crowding in `Needs.Tick` every 20 ticks id-staggered: n = persons within 2 nodes (`u.Index.Nearest`, the same call as `Effects.UN3b.cs:494`). If n >= `CrowdAt` (3): Room +0.5/tick (scaled by 20); else Room -0.25/tick (open space) as long as no Waste lot lies within 2 nodes (`p.Lots` ground lots). Net: uncrowded life keeps Room near 0 (rate 0.083/tick); a night in the hall crowd raises it ~+150; relief is moving away, a few travel ticks, near-zero discretionary cost. Heuristic: add "step away from crowding" candidate (like `HStep.Retreat`, `HeuristicPolicy.cs:229-243`) when Room is high and neighbours >= 3.
4. Warmth (B): in `Body()` replace the boolean `covered` (`PopulationSystem.cs:326`) with a cover permille inside the `u1 != null` block: natural shelter = Forest or Mountain node 500 permille (canopy or cave), huddling = +200 permille per person within 1 node (cap 3), capped at 900; scale the night rise by `(1000 - cover)/1000` as worn goods already do (`:334-335`) and treat cover >= 500 as no exposure damage. Result: peak cold 900 falls to 360-450 in forest or huddled, 0 exposure; cost is 0 discretionary ticks (it is passive). Optional active "bask" row not needed: the day fall of 1.33/tick already clears the night peak in ~680 ticks. The nearest-person count must run only at night or when cold >= BandHigh (the same "looked up only when it matters" pattern as `:326`). Heuristic: no row needed for passive; to let people choose forest or huddling, a planner candidate scoring cold at dusk.
5. Safety (A): no mechanism change. Optionally remove the hall's Safety row noise from the baseline table. Add a table note that it is event-only.
6. Pain, Hunger, Thirst, Energy, Hygiene, Bladder: no change. Optional: faster natural injury heal (40/day is slow) via `InjuryHealPerDay`, a legacy field, so changing it moves legacy pins: leave it, or add a unified-only override like `NightColdOpenPerDay` (`UnifiedTuning.UN1.cs:51`).

## Hash and neutrality notes
- Rows added to the book shift row indices in the state hash (`ActionRowKey` uses `book.FrozenIndex`, `Resolver.cs:202,270-279`). Use the existing "late row" scheme: extend `LateRow` (`Resolver.cs:278`) so new rows get frozen numbers after every existing row. Rows added to the catalogue also change the pinned unified default (history in `DotNet/God.Runner.Tests/D18Tests.cs:25`); that is expected and re-pinned deliberately.
- New passive code in `Needs.Tick` and `Body()` must have a default of 0 and be skipped when 0, preserving today's unified hash. `PlayRec` and `Plays` are already hashed (`UnifiedState.UN3b.cs:87`); nothing new needs hashing if the mutual relief reuses `u.Plays`. Staggered scans use `npc.Id` and `s.Tick`, no wall clock, no unordered enumeration.
- Legacy pins cannot move if every change is inside `u1 != null` / `Unified.WorldOn` branches. `InjuryHealPerDay`, `ColdDayFallPerDay`, `FearFallPerDay` are shared with legacy and must not be edited.
- Slot field widening changes `PrimitiveControl.AddTo` only if values above 3 are used (`Primitives.cs:73`).

## Not checked
No run, no test, no build (as instructed). The time-cost figures are arithmetic from tuning values, not measured. Whether `Needs.Apply` for Social inside a fixture-free forest hits an `ActiveMask` gap was not tested (mask default 0xFFF, `UnifiedTuning.cs:49`). The heuristic claims come from reading `HeuristicPolicy.cs:443-523` and `CatalogueMeans.cs`, not from a trace.
