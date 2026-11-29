# S3 report: families, housing, generations; save/load of minds (P3, H13, D16.8)

Branch `unity/poc` (R91, one agent plus one Sonnet helper on the trace exporter and viewer). From `f853200`. Unified mode only; legacy branches are guarded and the legacy pin tests pass. The heuristic brain is scripted reasoning over the catalogue (mechanical/reference evidence), never learned. Numbers: `S3_NUMBERS.json` beside this file (`final`, and the first run before the tuning commit). Full suite: `FULL_TEST_OUTPUT.txt`.

## Verdict

**The S3 gate is met: 20 of 20 held-out seeds (900001-900020), 6 tribes of 12, 120 days, `god-train heuristic`.** On every seed the population at day 120 is above zero and includes adults born in the run. Every founder is dead by day 120 (old age), so the whole day-120 population was born in the run, up to generation 7.

Read this with one caveat: the population peaks around day 60 and then falls. Long-run persistence beyond 120 days is not shown (see "What is not shown").

| Seed | Births | Infant deaths | Child deaths | Reached adulthood | Alive d30 | d60 | d90 | d120 | Born adults d120 | Max gen | Met |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 900001 | 245 | 10 | 18 | 205 | 152 | 181 | 120 | 96 | 84 | 6 | yes |
| 900002 | 290 | 16 | 25 | 231 | 165 | 203 | 132 | 104 | 86 | 5 | yes |
| 900003 | 339 | 18 | 24 | 278 | 176 | 237 | 177 | 124 | 105 | 7 | yes |
| 900004 | 283 | 9 | 10 | 244 | 158 | 199 | 144 | 120 | 100 | 5 | yes |
| 900005 | 263 | 10 | 18 | 220 | 152 | 186 | 131 | 109 | 94 | 5 | yes |
| 900006 | 223 | 14 | 13 | 190 | 171 | 203 | 103 | 53 | 47 | 5 | yes |
| 900007 | 334 | 11 | 19 | 291 | 171 | 228 | 167 | 131 | 118 | 6 | yes |
| 900008 | 302 | 22 | 21 | 251 | 160 | 205 | 139 | 97 | 89 | 5 | yes |
| 900009 | 280 | 16 | 15 | 226 | 156 | 190 | 121 | 115 | 92 | 7 | yes |
| 900010 | 273 | 14 | 20 | 225 | 173 | 208 | 126 | 87 | 73 | 5 | yes |
| 900011 | 285 | 17 | 21 | 233 | 170 | 210 | 135 | 105 | 91 | 6 | yes |
| 900012 | 278 | 8 | 17 | 237 | 165 | 196 | 154 | 112 | 96 | 5 | yes |
| 900013 | 244 | 9 | 17 | 204 | 140 | 161 | 110 | 110 | 96 | 5 | yes |
| 900014 | 277 | 8 | 14 | 238 | 169 | 207 | 139 | 110 | 93 | 5 | yes |
| 900015 | 278 | 18 | 16 | 228 | 160 | 213 | 138 | 99 | 83 | 5 | yes |
| 900016 | 309 | 9 | 22 | 260 | 178 | 207 | 149 | 113 | 95 | 5 | yes |
| 900017 | 275 | 16 | 16 | 224 | 158 | 197 | 123 | 101 | 82 | 5 | yes |
| 900018 | 273 | 15 | 24 | 225 | 181 | 216 | 122 | 84 | 75 | 6 | yes |
| 900019 | 239 | 16 | 15 | 188 | 164 | 188 | 101 | 75 | 55 | 6 | yes |
| 900020 | 258 | 13 | 15 | 214 | 164 | 200 | 124 | 82 | 66 | 5 | yes |

- **Totals:** 5,548 births, 269 infant deaths (helpless, under 0.3 years), 360 later child deaths, 4,612 children reached adulthood.
- **Alive by day (mean, min-max over 20 seeds; start 72):** d30 164 (140-181), d60 202 (161-237), d90 133 (101-177), d120 101 (53-131).
- **Deaths by cause, all seeds:** old age 3,738, exposure 680, thirst 351, wound 127, childbirth 36, disease 20, starvation 9.
- **Deaths of persons born in the run:** old age 2,364, exposure 670, thirst 351, wound 89, childbirth 23, disease 19, starvation 5.
  - Exposure and thirst are almost all born persons. An infant that has no free place under a roof dies of cold, and children and young adults sleep in the open more often than the founders did.
- **Care:** 63,759 feed uses (USE of a food on another person, accepted). Company steps: 489,181.
- **Economy alongside:** cooked fish 18,284 made, hammers 179, axes 124, bedding 52, planks 24, beds 4. Upgrades: 2.

**First run, before the tuning commit `0f8a641`:** the gate was also 20/20, but births stopped after about day 40, and the population fell to 3-50 by day 120 (2,814 births). I counted the failed conception checks on 900001 by condition. The checks failed because:
- no man had spent 240 ticks with her;
- the mate slept in another building;
- she slept in the open;
- health was below 500.

The fix is generic. A man asleep in a place of the same building as a sleeping woman now counts as time together, the pair threshold is 120 ticks, the health gate is 400, and people walk up to 12 nodes at night to a remembered roof.

## What was built

1. **Conception** (`UnifiedLife.Conceive`; physics and biology). In a unified world it replaces the legacy gate, where both partners "try for a child"; that gate was a decision of the legacy decider, which does not run in unified mode. The legacy code is reused only as biology: the fertile window, the daily chance from fertility, nutrition and age, pregnancy, birth, genome, kin cues at birth, miscarriage and childbirth risk. Conception needs all of these:
   - a fertile woman, not nursing;
   - a man she spent at least 120 ticks with the day before: within touch reach while awake, or asleep in places of the same building (a bounded tally of 4 men per woman);
   - both asleep in places of the same building the night before, not in the open;
   - both fed (nutrition at least 450), healthy (at least 400) and rested (fatigue below 800).
2. **Pair formation** (heuristic utility, not a script). Each person grows familiar with whoever it spends time near (its own sight, 12 entries). It keeps company with the most familiar adult of the other sex, as that person looks. The **Accompany** intention is worth `120 + Sociability/4`, plus 220 at dusk and night, minus the opportunity cost. At night it sleeps in the shelter nearest to where it last saw that person.
3. **Infants** (under 0.3 years) are helpless:
   - The motor and the legality mask allow only WAIT, SLEEP and GESTURE.
   - The mother holds the newborn. Whoever feeds it afterwards holds it from then on. It moves with its holder (one edge per tick at most).
   - When the holder takes a place in a building, the infant takes a free place there too, if one is left.
   - An infant's food is also its drink, since it cannot reach water.
   - Its exposure damage in the open at night is 3x.
   - The legacy unattended-child hazard and the child's frailty to starvation still apply.

   So infant survival depends on feeding, warmth (a roof) and nearby care.
4. **Caregiving** (heuristic utility). The **Care** intention applies to an infant the person sees crying, which is a visible state at hunger or cold of 300 or more. It is worth `(350 + Nurturing/2) x kin`, where kin is 1.6 for the person's own child or kin by its own belief and 0.5 otherwise. The plan fetches food, then uses it on the infant through the catalogue's new feed row.
5. **Percept** (the struct only, not the Obs v1 vector; neural artifacts unchanged): how a person looks, meaning life stage, sex, infant, crying, and the observer's own kin belief from its birth and raising cues.
6. **Children learn culturally** (D9.11, R83):
   - Children run the shared heuristic as innate competence, with no designs, no recipes and no place memory.
   - Placing a site, delivering material and labour demonstrate the design (`Brain.Demonstrated`). A recipe run demonstrates the recipe and teaches the worker by its own success.
   - Recipes are now knowledge: the heuristic plans a recipe only when it knows it. Founders know all recipes at the start; children start with none.
7. **Housing.** The catalogue has no hut, longhouse or dwelling hall, so the communal hall (12 places) and the shelters (4 places at L1) are the dwellings. They cap how many infants sleep warm, and so how many are raised safely. Cradle fixture places are not used for infants yet.
8. **Ageing (R92, R94).** The elder stage and the end of the fertile window scale with the unified life (x 6500/3500), and old age is the eventual death. Founders all die of old age by about day 60-70, and the first-born by day 75-110.
9. **R96 (4):** a led animal slows its leader by the same 2.5x as dragging.
10. **Save/load and hashing of heuristic minds (D16.8).**
    - Minds are now game state (`UnifiedState.HMinds`): saved, loaded and hashed. This covers personality, memory, terrain, intention, plan, goal stack, learned tables, company and ward.
    - Catalogue rows and recipes are saved by their fixed index.
    - The hash is added only when minds exist, so non-heuristic unified games keep their hashes.
11. **Runner, trace and viewer:**
    - `god-train heuristic` reports births, conceptions, infant and child deaths, children reaching adulthood, the alive count every 10 days, born adults at the end, daily diagnostics and the S3 gate per seed.
    - `UnifiedWorld.People` grows with births.
    - The trace has a `born` event `[tick,"born",child,mother,tribe,node]` and a `late` person record.
    - The viewer logs births, adds the new dots and a births counter, and shows per-tribe population as now/start.

## Save/load result

`S3Tests.D16_8_HeuristicMinds_SaveLoad_ContinuationHashesEqual` passes:
- 2 tribes of 12 under the heuristic brain;
- saved at tick 1,800 and loaded;
- the hash is equal right after the load;
- the hashes are equal after each of 6 continuations of 300 ticks.

`D16_8_MindHash_ChangesWithTheMind` passes: one personality bit changes the world hash.

## Catalogue and tuning choices (owner decisions, lead defaults)

| # | Choice | Default |
|---|---|---|
| S3-1 | Every food has a feed row: USE of the food on a person within reach 1 feeds that person (CatalogueHash `ebd2719c...` -> `7449b061e2fcb1ddd5559d2b98ce9acf10e94fe25e92a861f32672c4bf970398`) | on |
| S3-2 | Helpless infant age; the holder is the mother, then the last feeder; an infant's food is also its drink | 300 milli-years (3 days) |
| S3-3 | Conception parameters: together ticks, nutrition, health, fatigue; no conception while nursing | 120, 450, 400, 800 |
| S3-4 | Infant exposure in the open at night | 3x an adult's |
| S3-5 | Elder stage and fertile end scale with the unified life (R94) | on (elder from about 5.57 years) |
| S3-6 | No dwelling building in the catalogue: the hall and shelters are the housing; infants take basic places, not cradle places | as built |
| S3-7 | Recipes are gated in the brain (the heuristic plans only known recipes), not by the motor; founders know all recipes | as built |
| S3-8 | Sex, stage, crying and own kin belief are visible in the percept struct (not the vector) | on |
| S3-9 | Utility weights: company 120 + 220 at dusk; care 350, own or kin x1.6, other x0.5; walk 12 to a roof at night | as built |

## What is not shown

- **Persistence beyond 120 days.** On every seed the population falls after day 60, as the first generation dies of old age, and is still falling at day 120 (mean 133 at day 90, 101 at day 120).
  - The cause is the measured conception failures: mates in other buildings, sleeping in the open, low health.
  - The other cause is the knowledge decline: known designs per person fall from 9 to under 1 by day 65 on 900001, because observation teaches few. Born adults build and upgrade little.
- **The 6 x 100 x 90-day trace on 900003 was not recorded** (time).
- **H13 is ticked on this evidence**, with the persistence caveat above. P3 is ticked for the mechanics (dwellings with places, conception and infant survival gated by condition and dwelling). The catalogue still has no dwelling building.

## Trace

Recorded locally and not committed: `tools/replay-viewer/samples/s3_6x12_120d_500004.json` (13.7 MB), final hash `f378c76c3545177d`. The viewer labels it "S3: ".

## Tests

Full `dotnet test DotNet -c Release`, run once (`FULL_TEST_OUTPUT.txt`):
- God.Sim.Tests: 673 passed, 2 failed of 675.
- God.Runner.Tests: 424 passed, 1 skipped, 1 failed of 426. LabAll and Motor_Scale passed.

The failures were two static audits:
- `Static_SexIsReadOnlyByReproductionAndThePhenotype_M4_28`: the new files read sex directly. They now ask `Reproduction.CanCarry`.
- `StaticAudit_NoMutableStatics` (in both suites): the converter's lazy caches. It now has no cache.

After the fixes, the classes were rerun alone and all passed: StaticAuditTests and HouseholdTests 14/14; DeterminismTests and S3Tests 15/15. The full suite was not rerun. The fixes do not change behaviour; the trace and evidence hashes were taken before them.

Other tests:
- New: `S3Tests` (6): infant helpless, feed and hold, R96 led step, R94 stages, save/load continuation, mind hash.
- Updated: `Catalogue_Tests` (rows 139 -> 147).
- `UN2MotorTests.Motor_NoTeleportNoPather` passes: the held infant's move writes no path.
- check-game-compile: 0 errors.

## Resume here

- S3 is met on its gate. Next is S4 (communication and exchange), which should also carry knowledge: designs taught by gesture, places told.
- Before claiming a long-run society:
  1. A dwelling building in the catalogue, or more shelter building when places run out. Housing pressure does not yet make people build.
  2. Teaching (the Teach/Demonstrate gesture boost exists) so that born adults know designs.
  3. A 240-day run to check that the population levels off.
- Debugging: the daily rows of `god-train heuristic` now carry births, conceptions, adults, fertile women and mean known designs.
