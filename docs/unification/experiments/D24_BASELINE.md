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

## Physical model
Not built (see not-done list). Nothing here says what the minimum physical time for each need is.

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
- The static per-need table (`--needs`) and the physical model (uses per day, relief per use, ticks per need).
- Per-need state: ticks at critical pressure (>= 800), preventable deaths by cause, named vulnerable individuals.
- Verification of category assignment per catalogue row.

## Tests run
- check-game-compile.ps1: 0 errors.
- `dotnet test DotNet/God.Runner.Tests --filter D18Tests|D19|D25` (includes D25TimeBudgetTests): 39 passed, 0 failed, 0 skipped (21 m 41 s; output out/wp3_final_tests.txt). Not run: the full suite, God.Sim.Tests.
