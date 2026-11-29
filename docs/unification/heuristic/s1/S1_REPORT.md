# S1 report: viable world, all six raw chains (P1, H3)

Branch `unity/poc` (R91, one agent). From `f1ac8c7`. Mechanical/reference evidence: the heuristic brain is scripted reasoning over the catalogue, never learned. Unified mode only; legacy pins unchanged. Numbers: `S1_NUMBERS.json` beside this file. Full suite: `FULL_TEST_OUTPUT.txt`.

## Verdict

- **H3, 72 persons (6 x 12), held-out 900001-900020, 30 days: met.** All six wares deposited on **20 of 20** seeds.
- **H3, 12 persons (1 tribe), same seeds: not met.** All six on **0 of 20** seeds (wares per seed 2-5, mean 3.8). Missing: Clay on 16 seeds, Sheep 12, Log 6, Stone 6, Hay 6. Cause in "Open" below.
- R92 lifespan done; the four step-0 failures are fixed; World_Scale_NoAllPairs measured, with no regression to fix.
- The stall's cause is found (see "Collection stall"). The generic utility part is fixed. The remainder is "goods need a use" and is left for S2.

## 1. Step-0 suite failures (commit a372ba5)

| Test | Fix |
|---|---|
| StaticAudit_NoMutableStatics | `UnifiedGoods` led table is a `static readonly ReadOnlyArray<bool>` built from the frozen catalogue by the type initialiser; `CollectRawHandler.Lead` is `readonly` (constructor argument). State hashes on 500001-500003 x 10 days are identical before and after (`69dbb22d...`, `dbf096f7...`, `5febc4d8...`). |
| Percept_LocalOnly | R93: a narrow allow-list for the single kin read `other.Faction == npc.Faction`. The test asserts it occurs exactly once, removes it, then forbids `Faction` as before. |
| Building_Invariants_UC6, Occupy_FirstComeFirstServed | They use the data-defined place count `Occupancy.TotalSpots` (4 for L1 shelters under R90.5, 2 where the legacy rows apply). Nothing hard-coded. |

## 2. R92 lifespan (commit 1dba8d6)

`UN5.MaxAgeBaseMilli` 6500 replaces `Households.Life.MaxAgeBaseMilli` (3500) in unified worlds only. The lifespan phenotype (0-1000) and the jitter still add. Life speed and legacy are unchanged. Test `R92_UnifiedFounders_LiveAboutSixtyDays_LegacyMaximumAgeUnchanged`: on 500001, the 24 adult founders age out on days 57.6-63.2 (mean 61.1). Legacy maximum ages stay within 3500 + 0-1000 +- 200. Effect: no old-age deaths in any 30-day run. Founders still turn Elder at 3000 milli-years, about day 20 (see owner questions).

## 3. World_Scale_NoAllPairs

Measured on an idle machine: **0.27-0.34 ms/tick** for 1,200 persons (budget 0.5). The pre-P1 commit 3cf627f gives **0.36 ms/tick** on the same machine. So P1 caused no regression. The 0.51-0.54 ms in the P1 record was measured under load. The suspected `PersonOf` lookup in `PopulationSystem.Body` is not on this test's path: the test calls only `UnifiedHooks.Tick` and `PersonTick`. No code change; the budget is unchanged. The test is load-sensitive in the same way as Motor_Scale_NoAllPairs.

## 4. Collection stall (diagnosis; commits f2c2551, 3f0164a)

New per-day rows in `god-train heuristic` (collected, deposited, stores, stored/capacity, raw stock, refusals, goal decisions, raw-source knowledge). Before the S1 brain changes, 12p x 30 days on 500001-500008:

- **Full stores**, part of the cause. On 500001 all 4 stores hold 40/40 by day 7, and collection is 0 from day 8 on. An L1 store holds 10.
- **Nothing left to build.** The brain gives a design no investment value once a building of that design is known within 12 nodes, so a full store is never followed by a second one. After day 0, almost nothing is placed.
- **Utility**, the larger cause. A Collect candidate exists thousands of times per run but rarely ranks first. It loses mostly to Relieve:Comfort (mean comfort 700-830, rate 150/day). The only means of comfort in S1 is a shelter floor (30 per 100 ticks), yet comfort scored by urgency alone, so it outbid every investment from about day 3 on. Warmth, hunger and thirst win the rest of the time, as they should.
- **Knowledge.** One 12-person tribe sees few raw types. The heuristic maps terrain only for the six cells around each node it stands on. The world has 47,961 nodes, and fish and clay have legal sites near only some of their nodes (500005: fish 26/81, clay 5/20).

Fixes (generic utility and planning over catalogue data; no per-object code):
1. **Relief efficacy.** A need's urgency is scaled by its best known means' relief per 100 row ticks, against 100 (full). Drink, eat and sleep keep their full weight. Sitting on a shelter floor for comfort counts 0.3.
2. **Site search.** Every remembered source of the ware is tried as an anchor, nearest first (up to 6), not only the nearest. A failed search walks to unseen ground within the design radius of those sources.
3. **A value of information** for unseen sources of known designs (`SearchPermille`). It was measured, and it **lowered** collection (1,025 vs 1,550 units), so it is **off by default** (0).

Validation 500001-500020, 12p, 30 days: collected 556 (anchors + search value) -> **1,550** (all S1 changes), alive 0.975 -> 0.992; seeds with all six 0 -> 2.

**Left for S2:** stored goods have no use yet. The real relief of comfort is furniture (stool, bench, mat, bed), and a full store only matters once goods are consumed or built with. Until manufacturing exists (S2), more collection fills more stores of 10. The 6 x 100 trace shows the result: collection does not stop but declines (115-137 a day on days 1-3, 12-26 a day on days 30-39).

## 5. H3 on held-out seeds 900001-900020 (30 days, mask 0x437, designs known at start)

| | 12p (1 x 12) | 72p (6 x 12) |
|---|---|---|
| seeds with all six deposited | **0 / 20** | **20 / 20** |
| alive at day 30 | 0.962 | 0.994 |
| deaths by cause | starvation 7, exposure 2 | wound 6, exposure 1, disease 1 |
| buildings completed (002/005/006/051/052/053) | 43/26/24/4/29/41 | 216/178/156/61/171/188 |
| deposited Log/Stone/Hay/Fish/Clay/Sheep | 190/196/236/898/37/81 | 1518/1415/1184/4913/393/502 |

BLD-002 = fisher's, 005 = wood, 006 = stone, 051 = clay, 052 = shepherd's, 053 = hay. The per-seed rows (wares, deaths, buildings, hashes) are in `S1_NUMBERS.json`.

## 6. Scale check: 6 x 100, 40 days, seed 900003 (trace, not committed, 13.5 MB, hash 10ae005060801cb4)

- Alive by day: 600 (d0), 598 (d1), 588 (d5), 584 (d10), 575 (d15), 569 (d20), 564 (d25), 563 (d30), 558 (d35), **554 (d40)**.
- Deaths: **wound 36, exposure 9, disease 1**; no old age (R92) and no starvation.
- Deposited: Fish 1,300, Hay 178, Log 158, Stone 150, Sheep 132, Clay 44. Buildings completed: 052 21, 053 21, 002 18, 005 14, 006 14, 051 5.
- Per tribe (alive at day 40 / strikes / takes / buildings / deposits): T0 81/69/37/13/124, T1 97/62/36/13/200, T2 95/135/30/12/249, T3 87/44/45/20/292, T4 96/14/39/18/545, T5 98/98/92/17/552.
- Strikes are no longer confined to days 0-6 (P5 finding 1): 422 strikes over days 0-37. T0 lost 18 to wounds.

## Open

- **12p H3.** Clay is the hardest ware: few clay nodes have a legal clay-pit site, and one tribe rarely sees one. Sheep: a lead needs empty hands, but people keep a food reserve in hand (StockFood), so herding likely loses to the reserve (a hypothesis, not yet measured). These are physics or data questions, not brain code.
- Stores of 10 and no consumers mean collection declines (S2).

## Owner questions

1. Is H3 judged at 72p (met, 20/20) or does it also need 12p (0/20)? If 12p is required: should a lead take one hand (so a person can herd while carrying food), and should a clay pit be allowed on more ground near clay?
2. R92 leaves the Elder stage at 3000 milli-years (founders become elders around day 20 and keep the elder effects). Should Elder move with the maximum age in unified mode?
3. Comfort (rate 150/day) has no real relief before furniture (S2). Keep the rate, or lower it until S2?

## Tests

`check-game-compile.ps1` 0 errors. Full `dotnet test DotNet -c Release` (run once): God.Sim.Tests 675/675 (World_Scale_NoAllPairs passed); God.Runner.Tests 394 passed, 1 skipped, 1 failed. The failure was `Brain_Budget`: the new ReliefEfficacy used `System.Math.Min`. It is now integer code, with the same state hashes on 900001-900003 x 30 days. Rerun alone, UN6BrainTests + HeuristicBrainTests pass 19/19. LabAll_UnderSixtySecondsOnOneCore and Motor_Scale_NoAllPairs passed. The full suite was not rerun after that fix.
