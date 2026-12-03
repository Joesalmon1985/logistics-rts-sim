# D24 time-budget baseline (D25 WP3; 2 Dec 2026)
Observer and runs by a Sonnet agent, runner side only (no sim change). The numbers are counts of the heuristic reference brain's person-ticks, mechanical evidence of a hand-written policy, not learned or emergent behaviour. Spec: `D25_WP1_3_DESIGN.md` WP3; owner D24, D25.18, D25.20.

## Method
- `TimeBudgetObserver` (`DotNet/God.Train/Heuristic/TimeBudgetObserver.cs`): after every `Step(1)` each living person (`Bodies.IsLivingPerson`, newborns included from birth) is put into exactly one of 11 categories, by priority:
  1. asleep (`Npc.Action.Asleep` or Prim Sleep) -> sleep;
  2. a Use in progress -> the first effect of its catalogue row: Eat, Forage -> food and water (Eat aimed at a person -> childcare and social); DrinkWash action slot 0 -> food and water, other slots -> other needs; NeedRelief, Relieve, Occupy, Equip -> other needs; Play, Treat -> other needs / childcare and social; CollectRaw, Herd -> extraction; RecipeWork, WorkInput, Fuel, Install -> manufacturing; PlaceSite, Contribute, Labour -> construction; HoldOut -> exchange; Deposit -> by goal; Strike -> waiting and discretionary (not a D25.18 category);
  3. Take, Drop -> by the person's current heuristic goal (Collect extraction, Make manufacturing, Build/Found/Upgrade/House construction, StockFood food, Relieve/Rest other needs, Trade/Fulfil exchange, Care/Share/Tell/Accompany/Visit childcare and social, otherwise travel);
  4. step or turn -> travel; with goal Explore -> failed and searching;
  5. gesture -> exchange; no action or Wait -> waiting and discretionary.
- Invariant (tested): per person and day the category ticks sum to the ticks lived; the grand total equals the living ticks. 0 violations in all 20 seeds.
- Command: `god-train time-budget --tribes 1 --persons 12 --days 10 --seeds 900001-900020 --know-every 1000000 --know-what both` (HqMode default 1). `--know-every 1000000 --know-what both` means only person ids divisible by 1000000 know recipes or designs, so effectively no initial recipes or designs. Output: `out/d24/baseline.json` (not committed).
- Tests (`D25TimeBudgetTests`): the categories sum to the living ticks per person-day; the run hash with the observer equals the hash without it, and the pinned unified default (`PinnedDefault2dValue`) holds with it attached.

## Actual category shares (20 seeds, 10 days, 1 tribe x 12; share of living person-ticks)
| category | mean | per-seed range |
|---|---|---|
| sleep | 20.1% | 18.9-21.9% |
| food and water | 13.8% | 11.8-17.2% |
| other needs | 25.7% | 17.8-32.2% |
| childcare and social | 0.5% | 0.1-0.8% |
| extraction | 0.0% | 0.0-0.0% |
| manufacturing | 0.0% | 0.0-0.0% |
| construction | 0.4% | 0.0-1.1% |
| exchange | 0.0% | 0.0-0.0% |
| travel | 22.0% | 16.4-32.1% |
| failed and searching | 1.0% | 0.6-2.0% |
| waiting and discretionary | 16.5% | 13.0-21.7% |

Travel by goal (summed ticks over 20 seeds): Relieve 592,974; StockFood 63,415; Upgrade 54,514; Accompany 12,710; Care 11,275; Visit 3,990. Travel for a need relief is about 80% of all travel (the walk to water, a toilet, a bed or a fun source). Alive at the end: 14-21 persons per seed (12 founders plus births).

## Per-need table and physical model
Command: `god-train time-budget --needs [--json out/d24/needs.json] [--md out/d24/needs.md]` (static, no stepping; `NeedsTable.cs`, runner side). Rates and modifiers are read from `SimTuning` defaults, reliefs from the generated catalogue through `CatalogueMeans.ByNeed`. A relief is basic when its owner is a natural object (not produced by any recipe), it needs no building and its source ware is not made; the SLEEP primitive is basic. Relief per tick = amount / (row ticks + acquire ticks), where acquire ticks are the forage or collect row of the source ware, per unit. All figures are hypotheses read from tuning and catalogue rows, not pass or fail.

| channel | rate/day | asleep permille | NeedMul range | basic reliefs (owner: amount / ticks = per tick) | advanced reliefs | best basic | uses/day | travel-free ticks/day |
|---|---|---|---|---|---|---|---|---|
| Hunger | 500 | 1000 | 1000-1000 | OBJ Mushroom (Mushroom): 120 / 20+30 acquire = 2.40; OBJ Roots (Roots): 200 / 20+45 acquire = 3.08; OBJ WildEgg (WildEgg): 180 / 20+40 acquire = 3.00; OBJ Rabbit (Rabbit): 350 / 20+90 acquire = 3.18; OBJ WildVeg (WildVeg): 160 / 20+30 acquire = 3.20; OBJ CactusFruit (CactusFruit): 100 / 20+40 acquire = 1.67; OBJ Seaweed (Seaweed): 90 / 20+35 acquire = 1.64 | 6 rows (OBJ Beer, OBJ Meat, OBJ Bread, OBJ Ration, OBJ CookedFish, OBJ HerbalInfusion) | OBJ WildVeg | 3.12 | 156 |
| Energy | 450 | 1000 | 1000-1000 | SLEEP primitive: 2000 / 1200 = 1.67 | 12 rows (OBJ Bedding, OBJ Bed, OBJ SleepingMat, OBJ Cradle, BLD 2001, BLD 2002, ...) | SLEEP primitive | 1.00 | 374 |
| Warmth | 3600 | 1000 | 1000-1000 | none | 9 rows (OBJ SleepingMat, BLD 2001, BLD 2002, BLD 2005, BLD 2006, BLD 2008, ...) | FLAG no basic relief in the catalogue | - | - |
| Safety | event/state | 1000 | 1000-1000 | none | 8 rows (BLD 2001, BLD 2002, BLD 2005, BLD 2006, BLD 2008, BLD 2051, ...) | FLAG no catalogue relief; falls by itself in peace | - | - |
| Pain | event/state | 1000 | 1000-1000 | OBJ Herbs (Herbs): 500 / 60+30 acquire = 5.56 | none | OBJ Herbs | 0.00 | 0 |
| Thirst | 800 | 500 | 900-1400 | OBJ Water: 400 / 20 = 20.00 | none | OBJ Water | 1.69 | 34 |
| Hygiene | 250 | 500 | 900-1100 | OBJ Water: 400 / 20 = 20.00 | 1 rows (OBJ CleaningCloth) | OBJ Water | 0.53 | 11 |
| Bladder | 600 | 500 | 900-1400 | OBJ Waste: 1000 / 30 = 33.33 | 2 rows (OBJ WastePit, OBJ Latrine) | OBJ Waste | 0.51 | 15 |
| Social | 200 | 500 | 800-1200 | none | 10 rows (OBJ DrinkCounter, OBJ MemorialStone, BLD 2001, BLD 2002, BLD 2005, BLD 2006, ...) | FLAG no basic relief in the catalogue | - | - |
| Fun | 250 | 500 | 800-1200 | none | 11 rows (OBJ HideBall, OBJ Hoop, OBJ StrategyBoard, OBJ JumpPlatform, OBJ ModelHut, OBJ ClimbingFrame, ...) | FLAG no basic relief in the catalogue | - | - |
| Comfort | 150 | 1000 | 800-1200 | none | 14 rows (OBJ Bedding, OBJ Bed, OBJ SleepingMat, OBJ Stool, OBJ Cradle, OBJ Bench, ...) | FLAG no basic relief in the catalogue | - | - |
| Room | 100 | 1000 | 900-1100 | none | 6 rows (OBJ PaintingEasel, OBJ WorkSurface, OBJ CarvedOrnament, OBJ WallArt) | FLAG no basic relief in the catalogue | - | - |

Ticks per day 1200; sleep fraction 31.2% open air, 21.0% in a hut (awake fatigue rise = base + 35% x night extra).

Notes on the table:
- Warmth, Social, Fun, Comfort and Room have no basic relief (every catalogue relief needs a building, a made object or an installed fixture); Safety has no relief at all and falls by itself in peace. They are flagged, not modelled, so the physical total below is a floor for the primitive standard, not an estimate of it. Whether D25.18 "all twelve needs at a basic level without manufactured goods" is reachable in the catalogue is therefore an open question this table raises (5 of 12 channels have no basic row).
- Pain: Herbs treat it (500 per 60+30 ticks), but pain has no daily rate in peace, so no uses are modelled.
- Hunger: the best basic row by relief per tick is WildVeg (160 per 20+30 ticks). Work adds +200/day hunger; not included. Household hook (child eats less) not tabulated.
- NeedMul range is analytic (hash variation, temperament, child or elder extra on Thirst and Bladder), not sampled.
- Energy: the SLEEP primitive relieves 2000/day in the open (3400 in a hut). Awake fatigue rise is taken as 450 + 1300 x 35% (dusk and night are 35% of the day), which gives a sleep share of 31.2% in the open and 21.0% in a hut.
- Multi-channel basic rows are counted once (same owner, target, slot, ticks and source takes the largest need; the water drink and wash slots are separate rows). In this catalogue no basic row serves two channels, so nothing was merged.

### Physical against actual (ticks per person-day of 1200; actual from the 20-seed baseline above)
| observer category | physical (travel-free) | actual mean | actual minus physical |
|---|---|---|---|
| sleep | 374 open air (252 in a hut) | 241 (20.1%) | -133 against open air, -11 against hut |
| food and water | 190 (WildVeg 156 + water 34) | 166 (13.8%) | -24 |
| other needs | 26 (hygiene 11 + bladder 15; Pain not modelled) | 308 (25.7%) | +282 |
| travel | not modelled | 264 (22.0%) | n/a |

Reading, as hypotheses:
- Sleep: the observed 20% is near the hut figure (21%), consistent with people sleeping in the start hall; the open-air model would predict 31%. Not tested per person.
- Food and water: actual is 24 ticks under the physical figure. The physical model's acquire ticks are the forage rows' duration, and the observer files a Forage in progress under food and water, so the two should be comparable; the shortfall may mean people eat fewer or richer items than WildVeg, or run below the rate (hunger at high pressure). Not checked.
- Other needs: actual is about 12 times the physical figure. The five channels without a basic row (Warmth, Social, Fun, Comfort, Room) and the Occupy and fixture uses in the start hall are in this category but not in the physical model, so most of the +282 is unmodelled need relief, not proven waste. Unknown how much is waste (repeated uses, relieving at low pressure) and how much is need the physical model has no row for. A per-row breakdown of the actual ticks would separate them.
- Travel: 264 ticks per day, not compared; 80% of it is walks for need goals (Relieve, StockFood). Travel is excluded from the physical model because the observer gives no median source distance cheaply (it records travel by goal, not source distance). Adding a travel term needs a distance sample per need.
- Discretionary: physical total (travel-free, modelled channels only) is 590 ticks, 49.1% of the day; adding actual travel gives about 71%, leaving about 29%, but this ignores the unmodelled channels and the +282 above, so no reading against D25.18 (10-20% discretionary) or D24.3 (85% maintenance) is drawn here.

## Waste
- Failed and searching (Explore steps only): mean 1.0%, range 0.6-2.0%. This is a lower bound: the retroactive re-attribution of failed episodes (refused actions, give-ups, detours) was not done, so travel that ended in a refusal is still counted as travel.
- Waiting and discretionary (16.5%) is a residual, not measured idleness: it is every tick with no action in progress, which includes the tick between one action ending and the next decision, and Strike.

## Comparison with the hypotheses (not a pass or fail)
- D24.3 hypothesis, about 85% of time on maintenance: summing sleep, food and water, other needs, childcare and social, and travel for need goals gives about 60% of ticks here, and about 80% if the travel for Relieve and StockFood goals (about 89% of travel, 19-20% of ticks) is added; "maintenance" has no agreed definition in the observer, so this is a rough reading. Extraction, manufacturing, construction and exchange together are about 0.4%.
- D25.18 hypothesis, 10-20% discretionary: the residual waiting and discretionary share is 16.5% (13.0-21.7%), inside that range, but it is the residual of a heuristic brain that has no leisure behaviour, so it is not evidence for the hypothesis either way.

## Caveats
- The start hall remains (it provides storage and sleeping places); `--hq 1` default.
- Heuristic reference brain with a primitive start: with no designs known, no extractors or workshops are built, so extraction and manufacturing are 0% by construction here, and the budget is dominated by need relief and the walks to it.
- 10 days, one tribe of 12, 20 seeds; seeds 900001-900020. Early-run state (nothing built yet) is not a steady state.
- `ActionKind` is sampled after each step; an action that starts and completes in one step may be seen as no action, and a refused action's ticks stay in its own category.
- DrinkWash classification uses the action slot (slot 0 = water for drinking, as in the runner's `WaterUsed` handling); not independently verified per row.
- Sleep share is 20%, not a third of the day: the observer counts ticks where the body is asleep, and no check against the sleep need's design was made.

## Not done
- The retroactive failed-episode re-attribution and the detour accounting.
- Travel in the physical model (no per-need source distance from the observer); the per-row breakdown of actual "other needs" ticks; physical ticks for the five channels with no basic relief.
- Per-need state: ticks at critical pressure (>= 800), preventable deaths by cause, named vulnerable individuals.
- Verification of category assignment per catalogue row.

## Tests run
- check-game-compile.ps1: 0 errors.
- `dotnet test DotNet/God.Runner.Tests --filter D18Tests|D19|D25` (includes D25TimeBudgetTests): 39 passed, 0 failed, 0 skipped (21 m 41 s; output out/wp3_final_tests.txt). Not run: the full suite, God.Sim.Tests.

# D26 primitive relief (3 Dec)
Owner D26.5, lead R123; mechanisms from `D24_PRIMITIVE_RELIEF_AUDIT.md` (commit dc5337e). Unified only, **on by default** behind `Unification.D26` (`D26Tuning`, omitted from the JSON when unchanged); `D26Tuning.Off()` and the runner flag `--d26 0` give the world before D26. Legacy untouched.

| mechanism | rule (defaults) |
|---|---|
| bare-hands play (Fun, Social) | Self row, empty hand, slot 1, 60 ticks, Fun 300 (`PrimitiveRows.BarePlay`). Shared play: the later player gets `UN3.PlaySocialRelief` 150 (as before) and now each earlier partner in the window gets `D26.PlayMutualSocial` 150. |
| company (Social) | every 20 ticks (id-staggered) an awake person with another living person within 2 nodes: Social -300/day. |
| rest (Comfort) | Self row, empty hand, slot 2, 60 ticks, Comfort 150, only on soft ground (not Mountain or Desert; `BadSite` there). Asleep on soft ground: Comfort -360/day. |
| crowding (Room) | 3+ other persons within 1 node: Room +600/day; fewer: -300/day (open space). Moving away is the relief; no heuristic candidate was added. |
| night cover (Warmth) | in the open at night the cold rise is scaled by (1000 - cover): Forest or Mountain node 500, +200 per person within 1 node (max 3), cap 900; cover >= 500 takes no exposure damage. |

The two rows are `InteractionBook.Default` extra rows, sorted after the catalogue's relieve-outdoors row (slot 0 still matches it), numbered in a second late tier of the frozen index (after the D20/D23/D25 late rows), so no existing row's frozen number moves. `CatalogueMeans` registers them as Self, empty-hand means of Fun and Comfort; the heuristic's existing UseSelf step uses them (cost: row ticks only; rest skipped off soft ground). No catalogue workbook row was added (God.Catalogue not run). `Motor.Sleep` always reports `Hut = 0`: not a bug (unified worlds have no legacy hut records; a shelter covers through `Occupying` and its Occupy rows), left unchanged.

## Time budget before/after (same command as the baseline: 20 seeds, 10 days, 1 tribe x 12, `--know-every 1000000 --know-what both`)
"Off" is `--d26 0` on the D26 code; it reproduces the 2 Dec baseline table exactly (every mean and range), so R122 and R120 commit C do not change this scenario. Outputs `out/d26/tb_off.json`, `out/d26/tb_on.json` (not committed). Observer extended (runner only): mean pressure per channel per living person-tick and bare-row ticks.

| category | off (= baseline) | D26 on | change |
|---|---|---|---|
| sleep | 20.1% (18.9-21.9) | 20.9% (19.5-23.9) | +0.8 |
| food and water | 13.8% (11.8-17.2) | 14.5% (12.2-18.1) | +0.7 |
| other needs | 25.7% (17.8-32.2) | 27.6% (20.1-35.1) | +1.9 |
| childcare and social | 0.5% | 0.4% | -0.1 |
| construction | 0.4% | 0.4% | 0 |
| extraction, manufacturing, exchange | 0.0% | 0.0% | 0 |
| travel | 22.0% (16.4-32.1) | 19.6% (13.6-29.0) | -2.4 |
| failed and searching | 1.0% | 1.1% | +0.1 |
| **waiting and discretionary** | **16.5% (13.0-21.7)** | **15.5% (10.5-21.8)** | -1.0 |

Bare-hands use (on): play 19.4 ticks and rest 3.8 ticks per person-day (about 1.9% of the day, inside "other needs"). Travel for relief fell (company, cover and sleep comfort are passive). Discretionary stays inside the D25.18 10-20% band on the mean; the lowest seed is 10.5%.

## Per need: mean pressure per living person-tick (0-1000, mean over seeds)
| channel | off | on | note |
|---|---|---|---|
| Hunger | 262 | 214 | |
| Energy | 260 | 264 | |
| Warmth | 133 | 78 | natural cover and huddling |
| Safety | 0 | 0 | event only (peace) |
| Pain | 0 | 0 | event only |
| Thirst | 178 | 142 | |
| Hygiene | 781 | 706 | unchanged mechanism; still high (not in scope) |
| Bladder | 448 | 374 | |
| Social | 509 | 116 | company and mutual play |
| Fun | 774 | 638 | bare play used, but Fun stays high: an amenity, gated below survival needs |
| Comfort | 498 | 255 | sleep on soft ground plus the rest row |
| Room | 695 | 580 | crowding around the start hall keeps it high (3+ within 1 node) |

Static table (`time-budget --needs`, `NeedsTable` now counts the bare rows as basic): Fun "BARE hands: 300 / 60 = 5.00", 0.70 uses/day, 42 ticks/day; Comfort "BARE hands: 150 / 60 = 2.50", 1.00 use/day, 60 ticks/day before the passive sleep relief (360/day x the sleep share leaves about 0.4 use/day). Warmth, Social and Room still show "FLAG no basic relief in the catalogue": their D26 relief is passive (cover, company, open space), not a row.

Reading (hypotheses, no tuning session): primitive life is sustainable on these figures for Social, Comfort and Warmth. Fun, Room and Hygiene stay high in this hall-centred start; Room because 12 people sit together, Fun because play is an amenity under the survival gate. Calibration was arithmetic only.
