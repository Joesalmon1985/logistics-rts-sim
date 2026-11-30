# E1 slice 2 (E1b) probes, 30 November 2026

Mechanical/reference evidence from the D14 heuristic reference brain (scripted reasoning over the catalogue): never learned or emergent. Probes only, 30 days; the 120-day gate (S3-S7, 900001-900020) was **not** run.

**Command** (repo root, after `dotnet build DotNet/God.Train -c Release`; default need mask 0xFFF, net valuation on):

```
dotnet DotNet/God.Train/bin/Release/net10.0/god-train.dll heuristic --seeds 900001-900008 --tribes 6 --days 30 --workers 16 --json <out>.json
```

The control rows add `--conflict 0` (no strikes, takes or disputes). Step 0 used workers 8; the worker count does not change results (each seed runs in its own sim; the step-0 numbers equal the DEV_LOG record exactly).

"Seeds relieved" = seeds on which a person's need was autonomously relieved while pressing (`e1b_seeds_relieved_by_channel`: NeedRelieved, drink or wash while the last sampled level was >= 100). Deaths are summed over the 8 seeds; alive d30 is the mean per seed (6 x 12 = 72 founders plus births).

## Results

| step | seeds relieved T/Hy/B/So/F/R/Sa | mean Thirst/Hygiene/Bladder/Social/Fun/Room/Safety | deaths | alive d30 | distinct made-and-used per seed (mean; per seed) | cooked fish / meat / raw meat made | raw meat end stock (hearth input bins / ground / carried / other) |
|---|---|---|---|---|---|---|---|
| 0 patch only (a4bb8ae) | 8/8/8/8/0/0/5 | 199 / 659 / 501 / 810 / 904 / 860 / 0 | childbirth 4, exposure 2, starvation 5, thirst 16, wound 9 | 171.1 | 4.75; 5,5,4,5,5,5,5,4 | 166 / 90 / 522 | 242 / 170 / 15 / 5 |
| 2 bench clearing (2f526fa) | 8/8/8/8/0/0/5 | 198 / 658 / 497 / 810 / 903 / 860 / 0 | childbirth 6, exposure 3, starvation 3, thirst 15, wound 8 | 172.8 | 4.25; 4,4,4,4,5,5,4,4 | 312 / 204 / 628 | 92 / 302 / 27 / 3 |
| 3 toys and ornaments (f4bdd24) | 8/8/8/8/8/8/8 | 199 / 676 / 490 / 804 / 849 / 833 / 1 | childbirth 4, disease 1, exposure 7, starvation 12, thirst 28, wound 35 | 165.1 | 8.12; 9,9,8,7,8,9,8,7 | 235 / 146 / 416 | 44 / 203 / 17 / 6 |
| 4 seen blows (Safety) | 8/8/8/8/8/8/8 | 198 / 677 / 490 / 804 / 852 / 837 / 4 | childbirth 7, exposure 5, starvation 19, thirst 25, wound 24 | 167.2 | 8.25; 8,8,8,8,8,9,9,8 | 270 / 183 / 526 | 62 / 250 / 25 / 6 |

Controls without conflict (`--conflict 0`, same seeds):

| step | seeds relieved T/Hy/B/So/F/R/Sa | mean Thirst/Hygiene/Bladder/Social/Fun/Room/Safety | deaths | alive d30 | distinct made-and-used per seed | cooked fish / meat / raw meat made | raw meat end stock |
|---|---|---|---|---|---|---|---|
| 2, conflict 0 | 8/8/8/8/0/0/0 | 199 / 657 / 495 / 811 / 904 / 860 / 0 | accident 1, childbirth 4, starvation 5, thirst 11, thirst+starvation 1 | 174.6 | 4.38 | 337 / 240 / 610 | 66 / 258 / 34 / 12 |
| 3, conflict 0 | 8/8/8/8/8/8/0 | 198 / 673 / 487 / 806 / 848 / 831 / 0 | childbirth 6, exposure 2, starvation 17, thirst 29, thirst+starvation 1 | 172.4 | 8.12 | 287 / 148 / 434 | 43 / 219 / 15 / 9 |

Further counters (8 seeds summed):

| step | toys / ornaments / planks / stone picks / axes / stone hammers made | make-intent samples toy / ornament | relief while pressing: Fun / Room / Safety | strikes landed | leftovers cleared | infant deaths |
|---|---|---|---|---|---|---|
| 0 | 0 / 0 / 10 / 0 / 22 / 105 | 41 / 0 | 0 / 0 / 13 | 104 | (no counter) | 17 |
| 2 | 0 / 0 / 10 / 0 / 6 / 127 | 38 / 0 | 0 / 0 / 19 | 137 | 392 | 20 |
| 3 | 539 / 163 / 1,280 / 21 / 14 / 153 | 892 / 110 | 3,961 / 4,181 / 68 | 624 | 560 | 28 |
| 4 | 495 / 141 / 1,214 / 17 / 13 / 165 | 910 / 110 | 3,723 / 3,537 / 919 | 516 | 611 | 29 |

**Measurement change at step 3:** the runner now counts a NeedRelieved whose source is a made good as a use of that good (`<ware> relieves <channel>` in `used_how`): a toy played with and an ornament looked at are not consumed, so before this they never counted in made-and-used. Steps 0 and 2 were measured before this change; nothing made in those runs relieved a need that way (no toys or ornaments existed), so their made-and-used figures are comparable.

## What each step changed and found

**Step 1 (a4bb8ae): the WIP patch.** Applied as recorded in DEV_LOG "E1 slice 2 record"; probe reproduces the recorded numbers exactly (8/8/8/8/0/0/5, alive 171.1, 166/90/522, 242 raw meat in hearth input bins).

**Step 2 (2f526fa): hearth bench clog.** Cause confirmed: what lies on a bench decides the product (exact match), and the hearth bins held mixed leftovers (raw meat, logs, fish: a surplus of a recipe's own inputs blocks as much as a foreign ware). A Make frame now clears the bench (own percept: the wares the station shows that none of its recipes makes) before laying out its first input, then only wares its recipe does not take; what it does not need goes to a store (raw) or is set down. Cooked fish 166 -> 312, meat 90 -> 204, raw meat in hearth input bins 242 -> 92 (the rest: benches with another person standing at them are left alone). Raw meat on the ground rises (170 -> 302): cleared raw meat is set down and spoils. Axes made 22 -> 6: axes had been an accident of the clog (a hammer's inputs plus a leftover stone make an axe; axe make-intent samples: 1). That lowers distinct made-and-used 4.75 -> 4.25.

**Step 3 (f4bdd24): Fun and Room.** Traced (candidate list per decision): two causes. (a) At the carpenter, planks, toy and carved ornament all took 1 log, and stone hammer and stone pick both took 1 log + 1 stone: by the bench rule only the first of each could ever be made. Resolved in the catalogue (owner question below) and guarded by a new validate audit (`RecipeInputsDistinct`). (b) Relieve:Fun found no one-step means (a toy comes only from a recipe), and the separate Make:Toy candidate paid Fun's own urgency as opportunity cost, so it rarely won. PlanNeed now plans the Make stack for a Self means whose use leaves the good in the hand (Play, NeedRelief), when the person can make it and that beats its other means; such a good is kept like a tool when the hands are freed (without that, toys were set down and remade: 713 made in a run before the keep rule). Fun and Room relieved on 8/8 seeds; distinct made-and-used 8.12.

**Step 4: Safety.** A blow on a person now adds `FearPerSeenBlow` (150) Safety pressure to every other awake person within the percept's sight radius of the struck body (spatial index). Safety relief while pressing (a roof shared) 68 -> 919 events, on 8/8 seeds (step 3 was already 8/8, but with 3-14 events per seed; now 47-214 per seed).

## Survival (not fixed; recorded)

Alive d30: 171.1 (patch) -> 172.8 (step 2) -> 165.1 (step 3) -> 167.2 (step 4). The step-3 fall has two measured parts:

- **Conflict:** strikes landed 137 -> 624, wound deaths 8 -> 35. More Make stacks need logs, planks and toys, and the S5 dispute rule starts a quarrel over a good another person visibly carries when the person's own plan needs it (`WantedFrom`: `StackNeeds`); disputes then escalate and retaliation chains follow (retaliation blows 88 -> 388). Takes from persons 55 -> 219 (toys 74, logs 74). With `--conflict 0` the gap is 174.6 -> 172.4. A trial that valued a sleeper's carry by the first ware seen in it (instead of the general goods value) changed nothing measurable (alive 162.5) and was not kept.
- **Time:** without conflict, starvation 5 -> 17 and thirst 11 -> 29: making toys and ornaments (1,280 planks) takes labour from food and water, and infant deaths rise 17 -> 28.

I found no bug in either part: both follow from the existing generic rules once toys and ornaments are worth making. Whether the S5 dispute rule should weigh a want for a made good (a toy) differently from a material is a design question for the lead.

## Tests run

- `check-game-compile.ps1`: 0 errors before each commit.
- God.Runner.Tests targeted set (`E1Tests|Catalogue|Audit|Percept_LocalOnly|Brain_Budget|S2|S3Tests|S4Tests|S5Tests|S6Tests|S7Tests|UN|Neutral|Legacy|Golden|HeuristicBrain|P1|P5|Determinism`): step 1 204/204; step 2 202/205 (the 3 failures were Catalogue tests reading a catalogue.json being edited for step 3 at the time; the Catalogue set rerun on the step-2 tree: 18/18); step 3 205/207 (UN3b Recipe_Run and Recipe_RefusedWithout used toy = 1 log; updated, then E1Tests + UN3b 33/33); step 4 (87228e2, the set plus `Motor_Scale`): 208/208.
- God.Sim.Tests `UN0|UN1`: 45/45 after making the UN1 needs-rate test run without a deciding brain (step 2 state); 44/45 at step 4, the failure `World_Scale_NoAllPairs`. That test (load-sensitive; no brain, no strikes) measures 0.57-0.76 ms/tick against a 0.5 bar on this machine, alone too, and did so on the base tree as well (the tree before the patch: 0.60-0.75); it passed in one run. Pre-existing, not caused by this work.
- Full suite and the 120-day gate: not run.

## Owner questions (defaults chosen)

From the WIP patch (carried over, unchanged): catalogue changes of hash 6f79a6d3... (outdoor relief row on waste; Safety 50 and Social 30 on every Occupy row; slaughter at the hunter's hut); `UN8.FearPerBlow` 300; `UN3.OutdoorWasteDays` 3; need weights Safety 400 + risk/2, Bladder 300, Social 150 + sociability/10, Fun 150 + curiosity/10, Hygiene 180, Room 150; `FixtureOneShotPermille` 250; net valuation `LabourPerValue` 6, `RawInputCost` 5, `RouteCostPerNode` 5; `OutdoorCostBase` 20.

New in this run:

1. **Catalogue hash 6f79a6d3... -> 6e90dfb0d6555364bba0633d6515cd3d255645b4db25cf5a776418bae1a4efb8**: carpenter recipes toy 1 plank (was 1 wood), carved ornament 1 wood + 1 plank (was 1 wood), stone pick 1 plank + 1 stone (was 1 wood + 1 stone). Each took the same inputs as an earlier recipe of the station and could never be made. Any distinct inputs would do; these keep the goods cheap.
2. **Validate audit `RecipeInputsDistinct`**: two recipes of one station with the same inputs fail validation.
3. **`ClearLeftoverSteps` 60**: the decisions of a Make frame within which it clears leftovers (a bound; the clearing is skipped at stations with their own storage and while another person stands at the bench).
4. **`MakeRouteBegun` 50, `MakeRouteBuild` 1000, `MakeRouteInput` 100**: estimated ticks of a make route when a need is relieved by making a reusable good (a begun stack; a station still to build; each missing input).
5. **Keep rule**: a carried good whose use leaves it in the hand (Play, NeedRelief) is kept like a tool when the hands are freed (no constant).
6. **`UN8.FearPerSeenBlow` 150**, radius = the percept's sight (`UN2.SightNodes`, else the gesture range); awake persons only; blows on persons only.
7. **Runner metric**: a NeedRelieved whose source is a made good counts as a use of it.
