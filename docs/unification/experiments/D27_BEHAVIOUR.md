# D27 WP4/WP5: bounded Phase 3 exploratory slice (behaviour in the developed world)

Status: exploratory. 3 seeds x 30 days for six configurations, plus 60-day extensions on 2 seeds and two 120-day runs on one seed. Hand-written heuristic policies; nothing here is learned or evolved.

## Summary

1. **Personality, not technology, decides who lives.** Hawk, dove and retaliator weights turn a peaceful developed world into a violent one:
   - strikes: 0.01 against 4.0 per founder;
   - wound deaths: 0 against 29 per 100 founders in 30 days;
   - founder survival: 0.97 against 0.74.

   Production, exchange and building use barely change. Doves outlive hawks in 15 of 15 seed-cells (30 days) and in 6 of 6 seed-runs (60 days). Survival is 0.91-0.92 for doves against 0.36-0.53 for hawks outside scarcity.
2. **Aggressive individuals do worst** on survival and children everywhere. **Productive and cooperative individuals beat subsistence ones on survival at 30 days** (16 of 18 seed-cells), **but not on children** (7 of 18).
   - By 60 days productive founders survive no better than subsistence founders: they starve about twice as often.
   - At 120 days (one seed each) subsistence founders have larger lineages than productive founders: 18.3 against 12.0 descendants in Y2 (archetypes), and 20.7 against 18.6 in the baseline Y1, where cooperative founders lead with 21.4.
   - Cooperative founders in the narrow sense (hand-overs, exchanges, kept promises) do well, but they are rare.
3. **Finite forage (the D18 "R" flags) collapses the developed dev:3 world.** Founder survival falls to 0.31 and starvation deaths reach 71 per 100 founders. Stored food never exceeds 2% of what is eaten.
4. **Development multiplies births, not survival.** At equal headcount, developed worlds have 1.9-2.5 times the births of the wilderness (C5 against C6, X5 against X6) and hundreds of times the made goods. Founder survival is slightly lower (0.66 against 0.74 at 30 days, 0.44 against 0.49 at 60). The only new settlement that grew came from a primitive tribe.
5. **The developed economy is thin:**
   - exchange takes 0.0% of time; offers are accepted 2-12% of the time;
   - about a quarter of building-days are idle, and 14-17 building types are never used;
   - grain is 0;
   - there are almost no new settlements and few city or road completions.
6. **Store withdrawals dominate acquisition.** Theft from sleepers appears only with archetypes. Threat-backed taking is negligible.

## Setup

- **Branch and commit:** `d27-scen`. Binary built at commit `1a980e9`: `dotnet build DotNet/God.Train -c Release -o out/bin_exp`. That commit is `d06a9ee` (D27 WP3 scenario) plus the observer-only crop-rot fix described below.
- **Seeds:** 900001-900003 for every 30-day configuration. The 60-day extensions use 900001-900002.
- **Common flags:** `--needmask FFF --lives 1 --time-budget 1 --workers 3`. Each configuration ran as one process with 3 workers, and at most two processes ran at once (machine shared with a test suite and another agent).
- **Run script:** `out/d27exp/run.sh`, which logs the command, start time, exit code and wall time to `out/d27exp/<name>.log`.
- **Outputs:** run JSON, logs, `bios_*.md` and the analysis scripts (`an.py`, `cmp.py`, `tab.py`) are in `out/d27exp/`. They are not committed.

| # | name | command after `out/bin_exp/god-train.exe heuristic --seeds 900001-900003 --days 30 --needmask FFF --lives 1 --time-budget 1 --workers 3` | persons at start | wall time (process) | per-seed run time (s) |
|---|---|---|---|---|---|
| C1 | developed baseline | `--scenario developed3,stock:2` | 225 (3 x 75) | 420 s | 406; 419; 399 |
| C2 | developed, mixed personalities | `--scenario developed3,stock:2 --archetypes 1` | 225 | 365 s | 361; 364; 351 |
| C3 | C2 + finite scarcity (the D18 "R"/F world) | `--scenario developed3,stock:2 --archetypes 1 --forage-stock 10 --forage-regen 6 --lean-days 3 --lean-regen 250` | 225 | 322 s | 290; 321; 313 |
| C4 | unequal technology | `--scenario dev:3,prim:3,full:1,stock:2 --archetypes 1 --persons 75` | 450 (3 x 75 developed + 3 x 75 primitive) | 668 s | 626; 667; 606 |
| C5 | six developed factions | `--scenario developed,stock:2 --archetypes 1` | 450 (6 x 75) | 623 s | 612; 622; 596 |
| C6 | wilderness control | `--tribes 6 --persons 75 --archetypes 1` (no scenario) | 450 (6 x 75) | 456 s | 419; 456; 413 |
| X2 | C2 extended | as C2 with `--seeds 900001-900002 --days 60` | 225 | 616 s | 580; 616 |
| X5 | C5 extended | as C5 with `--seeds 900001-900002 --days 60` | 450 | 1201 s | 1044; 1201 |
| X1 | C1 extended | as C1 with `--seeds 900001-900002 --days 60` | 225 | 900 s | 821; 899 |
| X6 | C6 extended | as C6 with `--seeds 900001-900002 --days 60` | 450 | 833 s | 739; 832 |
| X4 | C4 extended | as C4 with `--seeds 900001-900002 --days 60` | 450 | 960 s | 895; 959 |
| Y2 | C2 at 120 days | as C2 with `--seeds 900001 --days 120` | 225 | 1,033 s | 1,033 |
| Y1 | C1 at 120 days | as C1 with `--seeds 900001 --days 120` | 225 | 1,919 s | 1,918 |

- **Headcount:** `--persons 75` gives each primitive tribe the same 75 adult founders as a developed faction (5 settlements x 15), so C4 has equal headcounts.
- **Scenario keys:** `developed3` = `dev:3,full:1` and `developed` = `dev:6,full:1`. `stock:2` puts 2 units of each raw input that the faction's stations need but its extractors do not collect into each developed hall (capped at the bin's room; no owner).
- **Scarcity flags (C3):** these are the D18_WORLD "F" finite-forage flags used by the D18_GATE "R" arm.
- **Archetypes:** `--archetypes 1` assigns each person hawk, dove or retaliator by one keyed draw. This only changes the utility weights in `HeuristicMind`:
  - hawk: aggression 900, risk aversion 100, forgiveness 500, reciprocity 300;
  - dove: aggression 100, risk aversion 900, forgiveness 900, reciprocity 700;
  - retaliator: aggression 300, risk aversion 500, forgiveness 100, reciprocity 900.

  C1 uses the default seeded personalities.
- **Total wall-clock time:** about 1 h 42 min of runs, from 19:46 to 21:28 (last run end) local time. Runs went two at a time.

**Observer fix (commit `1a980e9`).**
- **Before:** the Ledger wrote `crop_rot_events: null` because the code predated the P2-3 `CropRotted` event.
- **Now:** the runner counts `CropRotted` events and their `Units`, and the Ledger reports `crop_rot_events` and `crop_rot_units`.
- **Hashes:** the change is observer-only, so hashes are unchanged.
- **Result:** crop rot is 0 events and 0 units in every run. Nobody planted, because the heuristic does not plan Plant, Tend or Harvest.

**Checks before committing:**
- `AgentScripts/check-game-compile.ps1`: 0 errors.
- `dotnet test DotNet/God.Runner.Tests -c Release --filter "D27Scenario|D18_Acquisition|D18_DefaultSpec"`: 10 of 10 passed.

**Heuristic fixes:** none. No brain, sim or tuning code was changed.

**Every run finished:** all 6 x 3 runs and the extensions listed above have exit code 0. No run failed or was cut short; Y1, the last run, finished at 21:28.

## How to read the numbers

**Units.**
- "Founders" are the adults present at tick 0. Per-founder means come from the founder rows in the run JSON.
- Children and descendants count births within the run window.
- Survival is the share of founders alive at the end.

**Reproduction is fast.** Population more than doubles in 30 days in C1 (225 to 501-560). Children per founder in 30 days are therefore large numbers.

**Observed strategy, two classifiers.** Both use the arbitrary thresholds in `FounderReport`: first rule wins; aggressive at hostile >= 3 and hostile >= cooperative; cooperative at cooperative >= 3; productive at goods made >= 3 or labour >= 20; otherwise subsistence.
- **default:** the classifier as written. Its cooperative score includes teaching gestures. Teaching is cheap and almost universal (1,700-17,700 teach gestures per seed), so this classifier labels most founders "cooperative". Its hostile score includes every coercive acquisition, which includes taking from a store while a depositor is awake nearby.
- **strict** (analysis only, `out/d27exp/tab.py`):
  - hostile = threats made + strikes given;
  - cooperative = hand-overs given + exchanges + promises kept;
  - the productive and subsistence rules are the same.

  This document uses **strict** for "observed strategy" unless it says otherwise.

**Store acquisition** comes from AcquisitionObserver, reported in units. It is split into three groups:
- **Store withdrawals:**
  - `store_familiar`: a store the taker uses itself;
  - `store_unstocked`;
  - `store_others_absent`: the "unfamiliar" group;
  - `store_others_present`: the same, while a depositor is awake nearby. The observer files this under "coercive", but no threat or force is involved.
- **Voluntary and found:** `handed_voluntarily` and `ground_pickup`.
- **Theft and threat-backed:**
  - `grab_from_sleeper`: taken from the carry of a living person who is asleep or unconscious;
  - `yielded_under_threat`;
  - `grab_from_dead`, which is 0 everywhere.

**Waste:**
- **spoiled food:** food wares Spoiled in the ledger;
- **spoiled Waste:** excreta that decays, not lost goods;
- **allowance waste:** dice allowance above a hex's Pending cap, i.e. raw supply the world produced and nobody collected;
- **crop rot:** see the observer fix above.

## Results per configuration (30 days, seeds 1; 2; 3)

The table below gives the full numbers. Each cell lists seeds 900001; 900002; 900003, separated by semicolons. After it, each measure is summarised across the six configurations.

| measure (per seed) | C1 | C2 | C3 | C4 | C5 | C6 |
|---|---|---|---|---|---|---|
| seeds | 1; 2; 3 | 1; 2; 3 | 1; 2; 3 | 1; 2; 3 | 1; 2; 3 | 1; 2; 3 |
| wall s (per seed run) | 406; 419; 399 | 361; 364; 351 | 290; 321; 313 | 626; 667; 606 | 612; 622; 596 | 419; 456; 413 |
| persons at start | 225; 225; 225 | 225; 225; 225 | 225; 225; 225 | 450; 450; 450 | 450; 450; 450 | 450; 450; 450 |
| alive at end | 501; 560; 512 | 344; 419; 333 | 81; 112; 123 | 570; 615; 505 | 590; 725; 628 | 493; 566; 549 |
| founders alive at end | 214; 220; 220 | 163; 179; 160 | 60; 67; 82 | 292; 302; 280 | 297; 318; 280 | 321; 343; 338 |
| births | 288; 340; 292 | 194; 254; 191 | 58; 102; 79 | 305; 371; 274 | 334; 465; 402 | 180; 243; 222 |
| deaths (wound) | 12 (0); 5 (0); 5 (0) | 75 (70); 60 (53); 83 (74) | 202 (47); 215 (25); 181 (38) | 185 (169); 206 (196); 219 (210) | 194 (179); 190 (175); 224 (203) | 137 (132); 127 (116); 123 (114) |
| foraged units | 31166; 34565; 28939 | 22689; 26939; 20169 | 10729; 13386; 12193 | 39036; 40756; 33324 | 39952; 44716; 39673 | 32220; 35825; 33504 |
| raw collected units | 1393; 1465; 1497 | 1216; 1221; 1295 | 586; 705; 705 | 1608; 1435; 1628 | 2787; 3188; 2602 | 300; 565; 551 |
| made goods units (kinds) | 622 (16); 320 (18); 888 (13) | 674 (15); 257 (17); 742 (11) | 243 (12); 232 (11); 431 (9) | 711 (16); 570 (17); 684 (11) | 1263 (17); 1518 (16); 1045 (15) | 0 (0); 10 (3); 0 (0) |
| eaten units | 29803; 32880; 28482 | 22445; 26226; 20244 | 11162; 13917; 12832 | 37808; 40213; 32958 | 39192; 44634; 39626 | 31385; 35742; 32582 |
| process input units | 403; 201; 369 | 336; 171; 306 | 137; 106; 181 | 380; 297; 315 | 630; 717; 473 | 0; 12; 0 |
| built-in units | 139; 113; 65 | 101; 125; 55 | 14; 76; 66 | 121; 86; 65 | 222; 217; 106 | 3; 33; 33 |
| spoiled food units | 1689; 2023; 1499 | 797; 1187; 993 | 258; 332; 309 | 2165; 1926; 1907 | 2400; 2032; 1982 | 1507; 952; 1670 |
| spoiled Waste (excreta) units | 6681; 7354; 6034 | 4865; 5857; 4292 | 2533; 2982; 2419 | 8086; 8304; 6968 | 8158; 10162; 8392 | 6789; 7264; 7375 |
| allowance waste events/units | 1907/18243; 1642/14625; 1880/16410 | 1904/18212; 1639/15277; 1898/16551 | 1920/18058; 1655/14600; 1909/17773 | 1873/17654; 1641/14554; 1889/15847 | 1916/24025; 1660/22484; 1973/24209 | 1818/10596; 1556/9258; 1794/10623 |
| crop rot events/units | 0/0; 0/0; 0/0 | 0/0; 0/0; 0/0 | 0/0; 0/0; 0/0 | 0/0; 0/0; 0/0 | 0/0; 0/0; 0/0 | 0/0; 0/0; 0/0 |
| buildings (never used) | 291 (60); 294 (68); 277 (68) | 282 (62); 292 (58); 268 (67) | 258 (71); 267 (74); 260 (69) | 318 (76); 295 (57); 290 (63) | 575 (140); 570 (131); 548 (125) | 32 (3); 38 (0); 38 (2) |
| idle building-days share | 0.21; 0.24; 0.25 | 0.22; 0.21; 0.25 | 0.28; 0.28; 0.27 | 0.24; 0.2; 0.22 | 0.25; 0.24; 0.23 | 0.08; 0.0; 0.03 |
| building types never used / present | 16/30; 14/33; 15/33 | 15/30; 14/33; 14/33 | 16/30; 16/33; 16/33 | 17/31; 14/32; 16/30 | 15/34; 14/33; 15/33 | 1/5; 0/8; 1/7 |
| building uses | 15179; 18808; 19785 | 15333; 17259; 16382 | 7514; 8406; 8453 | 27407; 28502; 28864 | 30922; 33167; 31510 | 15992; 16982; 16121 |
| sites placed/completed | 97/46; 82/48; 93/30 | 88/37; 93/47; 83/21 | 58/9; 60/20; 66/13 | 152/68; 113/48; 125/40 | 173/83; 182/79; 162/53 | 94/26; 92/33; 96/34 |
| level upgrades | 4; 3; 1 | 3; 4; 1 | 0; 2; 2 | 2; 2; 1 | 5; 7; 3 | 0; 1; 1 |
| labour units | 1518; 1363; 1361 | 1296; 1569; 1215 | 866; 1037; 996 | 2197; 1871; 1667 | 2635; 2923; 2377 | 1120; 1261; 1096 |
| households (extinct) | 143 (1); 139 (0); 160 (4) | 141 (14); 145 (14); 132 (18) | 139 (87); 160 (100); 153 (85) | 265 (47); 270 (61); 281 (51) | 238 (34); 259 (37); 276 (56) | 294 (50); 322 (51); 328 (51) |
| households holding 0 goods | 25; 24; 41 | 43; 43; 40 | 97; 112; 94 | 103; 130; 134 | 71; 69; 105 | 151; 167; 188 |
| household goods max | 65; 83; 47 | 45; 52; 48 | 34; 52; 31 | 48; 78; 81 | 57; 80; 57 | 33; 29; 42 |
| HQs end (sites) | 15 (0); 15 (0); 15 (1) | 15 (0); 15 (0); 15 (1) | 15 (0); 15 (0); 15 (0) | 18 (0); 18 (2); 18 (0) | 30 (0); 30 (0); 30 (0) | 6 (0); 6 (0); 6 (0) |
| cities d10->end | 4->6; 5->6; 4->4 | 4->5; 5->7; 4->4 | 3->3; 4->5; 4->5 | 4->4; 4->5; 4->4 | 8->10; 10->12; 8->9 | 0->0; 1->1; 1->1 |
| roads d10->end | 24->24; 24->24; 23->24 | 24->25; 24->24; 23->24 | 24->24; 24->24; 23->23 | 24->24; 24->27; 23->24 | 48->49; 48->48; 46->46 | 0->0; 0->0; 0->1 |
| city sites placed/completed | 17/3; 11/3; 17/1 | 15/2; 16/4; 19/1 | 19/0; 18/2; 18/2 | 23/1; 25/2; 22/1 | 34/4; 36/6; 29/3 | 11/0; 13/1; 6/1 |
| road sites placed/completed | 5/0; 1/0; 8/1 | 5/1; 2/0; 6/1 | 0/0; 0/0; 3/0 | 15/0; 11/3; 17/1 | 9/1; 2/0; 11/0 | 33/0; 29/0; 36/1 |
| new settlements founded (occupied) | 0 (0); 0 (0); 0 (0) | 0 (0); 0 (0); 0 (0) | 0 (0); 0 (0); 0 (0) | 0 (0); 1 (1); 0 (0) | 0 (0); 0 (0); 0 (0) | 0 (0); 1 (0); 0 (0) |
| found chosen / HQ placed | 43/0; 107/0; 107/1 | 43/0; 68/0; 80/1 | 12/0; 23/0; 28/0 | 81/0; 134/2; 112/0 | 73/0; 80/0; 105/0 | 149/0; 188/0; 219/0 |
| offers made/accepted | 471/27; 486/23; 211/16 | 556/32; 690/17; 293/25 | 138/3; 231/8; 104/5 | 614/21; 712/32; 509/23 | 930/38; 1578/62; 817/33 | 213/10; 11/1; 25/3 |
| exchanges completed | 27; 23; 15 | 34; 17; 26 | 5; 8; 5 | 21; 36; 24 | 42; 66; 34 | 9; 1; 3 |
| hand-overs | 69; 53; 36 | 87; 49; 61 | 20; 22; 17 | 76; 114; 67 | 138; 184; 101 | 37; 12; 15 |
| food asked / shared (non-infant) | 356/26; 90/16; 18/0 | 78/3; 131/18; 64/8 | 917/1; 1244/11; 765/1 | 180/18; 31/1; 45/0 | 203/3; 269/19; 223/3 | 10/0; 5/0; 29/0 |
| teach gestures | 14183; 17652; 9718 | 7756; 9471; 5506 | 2134; 2742; 1763 | 14276; 12460; 10138 | 11717; 16088; 10438 | 12692; 11495; 10430 |
| promises made/kept/broken/dropped | 1/0/0/1; 1/0/1/0; 1/0/0/0 | 9/2/3/4; 9/0/7/8; 4/1/1/1 | 4/2/1/3; 3/0/3/3; 0/0/0/0 | 8/2/1/4; 14/5/5/10; 5/1/2/4 | 22/5/9/15; 25/7/13/20; 11/4/3/9 | 6/0/2/4; 0/0/0/0; 0/0/0/0 |
| accusations | 0; 1; 0 | 0; 3; 0 | 0; 0; 0 | 0; 1; 0 | 5; 5; 0 | 0; 0; 0 |
| mean trust (founders with known) | 37.8 (n 119); 37.1 (n 122); 39.0 (n 82) | 16.2 (n 113); 20.3 (n 110); 5.6 (n 63) | -106.0 (n 20); -36.5 (n 24); -70.4 (n 26) | 3.1 (n 119); 8.3 (n 157); -1.4 (n 154) | 13.5 (n 154); 7.0 (n 208); 8.8 (n 161) | 2.8 (n 91); -1.5 (n 96); -10.4 (n 105) |
| grudges held (founders) | 0; 0; 0 | 174; 102; 198 | 137; 67; 141 | 443; 396; 431 | 377; 340; 396 | 337; 394; 286 |
| threats / yields / back-offs | 9/3/6; 6/5/3; 6/3/4 | 29/12/10; 10/3/4; 20/4/12 | 22/7/10; 9/1/5; 21/5/11 | 59/15/28; 51/26/16; 50/18/23 | 42/15/16; 58/18/24; 54/21/29 | 55/15/19; 73/16/38; 62/17/26 |
| strikes landed (between factions) | 0 (0); 0 (0); 10 (10) | 970 (883); 692 (692); 1036 (995) | 668 (567); 328 (328); 595 (472) | 2392 (1951); 2513 (2396); 2821 (2590) | 2363 (2056); 2333 (2173); 2565 (2365) | 1714 (1601); 1567 (1286); 1561 (1544) |
| strikes with axe | 0; 0; 0 | 160; 100; 84 | 153; 79; 76 | 388; 460; 418 | 411; 359; 402 | 399; 358; 307 |
| retaliation blows / kin blows | 0/0; 0/0; 9/0 | 491/226; 312/171; 522/237 | 303/166; 171/93; 294/154 | 1153/607; 1227/548; 1423/650 | 1117/603; 1158/467; 1311/548 | 777/352; 716/386; 689/302 |
| kin defends chosen / collective defence events | 0/0; 0/0; 0/0 | 183/40; 252/23; 531/34 | 135/21; 50/13; 253/24 | 777/80; 1121/91; 511/76 | 457/87; 660/70; 648/64 | 1016/62; 971/83; 1136/67 |
| retreat episodes | 0; 0; 12 | 2289; 1240; 2782 | 1441; 409; 1379 | 9153; 8892; 12927 | 8046; 5373; 5445 | 6420; 4878; 5000 |
| acq units store_familiar | 1235; 1003; 1899 | 1268; 625; 1170 | 378; 370; 779 | 1582; 1797; 1154 | 2577; 2494; 1845 | 364; 1141; 889 |
| acq units store_unstocked | 119; 77; 104 | 163; 109; 141 | 108; 91; 105 | 107; 81; 254 | 317; 287; 424 | 0; 0; 0 |
| acq units store_others_absent | 529; 435; 936 | 645; 431; 616 | 290; 218; 432 | 650; 675; 703 | 1133; 1124; 1088 | 126; 124; 169 |
| acq units store_others_present | 454; 472; 451 | 405; 288; 489 | 86; 128; 145 | 668; 611; 639 | 793; 818; 772 | 294; 554; 335 |
| acq units ground_pickup | 11; 10; 41 | 23; 30; 32 | 26; 20; 12 | 18; 52; 4 | 24; 22; 21 | 10; 49; 35 |
| acq units handed_voluntarily | 111; 88; 57 | 108; 72; 92 | 21; 32; 18 | 113; 155; 101 | 193; 275; 141 | 43; 3; 10 |
| acq units yielded_under_threat | 3; 4; 8 | 9; 1; 3 | 10; 1; 6 | 18; 33; 9 | 10; 18; 12 | 15; 20; 13 |
| acq units grab_from_sleeper | 0; 0; 0 | 297; 224; 231 | 166; 94; 161 | 707; 1093; 752 | 554; 660; 627 | 1064; 1078; 1102 |
| acq units grab_from_dead | 0; 0; 0 | 0; 0; 0 | 0; 0; 0 | 0; 0; 0 | 0; 0; 0 | 0; 0; 0 |
| time share sleep | 0.192; 0.192; 0.196 | 0.186; 0.187; 0.189 | 0.198; 0.204; 0.205 | 0.195; 0.196; 0.193 | 0.182; 0.184; 0.183 | 0.226; 0.234; 0.232 |
| time share food_and_water | 0.132; 0.137; 0.126 | 0.13; 0.133; 0.124 | 0.147; 0.157; 0.15 | 0.137; 0.134; 0.132 | 0.133; 0.128; 0.125 | 0.134; 0.127; 0.132 |
| time share other_needs | 0.296; 0.313; 0.287 | 0.292; 0.317; 0.284 | 0.234; 0.23; 0.211 | 0.295; 0.287; 0.294 | 0.299; 0.308; 0.295 | 0.242; 0.224; 0.234 |
| time share travel | 0.189; 0.183; 0.2 | 0.201; 0.166; 0.218 | 0.253; 0.244; 0.273 | 0.199; 0.207; 0.213 | 0.199; 0.181; 0.197 | 0.252; 0.261; 0.257 |
| time share extraction | 0.009; 0.009; 0.009 | 0.01; 0.009; 0.01 | 0.008; 0.008; 0.008 | 0.007; 0.006; 0.008 | 0.012; 0.012; 0.011 | 0.002; 0.003; 0.003 |
| time share manufacturing | 0.003; 0.001; 0.002 | 0.003; 0.001; 0.003 | 0.002; 0.001; 0.002 | 0.002; 0.001; 0.002 | 0.003; 0.003; 0.002 | 0.0; 0.0; 0.0 |
| time share construction | 0.004; 0.003; 0.003 | 0.004; 0.004; 0.004 | 0.005; 0.005; 0.005 | 0.004; 0.003; 0.003 | 0.005; 0.005; 0.004 | 0.002; 0.003; 0.002 |
| time share exchange | 0.0; 0.0; 0.0 | 0.0; 0.0; 0.0 | 0.0; 0.0; 0.0 | 0.0; 0.0; 0.0 | 0.0; 0.0; 0.0 | 0.0; 0.0; 0.0 |
| time share childcare_and_social | 0.003; 0.004; 0.003 | 0.003; 0.003; 0.003 | 0.001; 0.001; 0.001 | 0.003; 0.003; 0.003 | 0.003; 0.003; 0.003 | 0.002; 0.002; 0.002 |
| time share failed_and_searching | 0.004; 0.002; 0.004 | 0.005; 0.003; 0.005 | 0.008; 0.005; 0.007 | 0.004; 0.005; 0.005 | 0.005; 0.004; 0.005 | 0.005; 0.005; 0.006 |
| time share waiting_and_discretionary | 0.168; 0.156; 0.17 | 0.166; 0.177; 0.16 | 0.143; 0.147; 0.138 | 0.153; 0.157; 0.146 | 0.16; 0.173; 0.175 | 0.134; 0.141; 0.131 |

### Goods produced, consumed, exchanged and wasted

**Production.**
- **Developed worlds (C1, C2, C4, C5):**
  - 257-1,518 made-good units per seed, of 11-18 kinds.
  - The goods are mostly CookedFish, Meat, RawMeat and Hide, then Toy, CarvedOrnament and ToyCart.
  - C5, all seeds summed, made: CookedFish 1,830, Meat 876, RawMeat 430, Hide 215, Toy 168, CarvedOrnament 99, ToyCart 73, ModelHut 30, SleepingMat 24, StoneHammer 23, LightArmour 17, Plank 16, Charcoal 11, and a few Axes, Hoops and StrategyBoards.
- **Wilderness (C6):** made 0, 10 and 0 units.
- **Foraging:** what people eat is almost entirely fresh forage. Stored food is 0-1.8% of what is eaten (`d18_food`: C1 1.0%, C2 1.3%, C4 0.9%, C5 1.8%, C6 0%). The developed halls and their stocks hardly enter the diet.

**Consumption.** Eating is 20,000-45,000 units per seed. Recipe inputs are 100-720 units, and units built into structures are 3-222.

**Exchange.**
- Completed exchanges per seed:
  - C1 and C2: 15-34;
  - C5: 34-66;
  - C3 (scarcity): 5-8;
  - C6 (wilderness): 1-9.
- Offers are accepted 2-12% of the time in all configurations.
- Exchange takes 0.0% of time in every budget.

**Waste.**
- Spoiled food per seed: 260-2,400 units, about 2-6% of what is eaten.
- Allowance waste:
  - developed worlds: about 1,650-1,970 events and 14,500-24,200 units per seed;
  - C6: about 9,300-10,600 units.

  This is uncollected world supply. It is almost identical across C1-C4, scales with the land in play rather than with behaviour, and is lower in the wilderness.
- Crop rot: 0.

**Grain:** wheat, flour and bread production is 0 in every run.

### Building utilisation and idle infrastructure

**Idle buildings in developed worlds:**
- 21-28% of building-days belong to buildings that were never used.
- 14-17 of the 30-34 building types present were never used.

**Never used in C5 seed 900001:**
- Well (BLD-010)
- Bakery (BLD-011)
- Charcoal Kiln (BLD-014)
- Lime Kiln (BLD-016)
- Metal Workshop (BLD-017)
- Micro Brewery (BLD-018)
- Smelting Works (BLD-021)
- Tavern (BLD-022)
- Farm (BLD-033)
- Helm Smithy (BLD-035)
- Weaving Mill (BLD-038)
- Pottery (BLD-056)
- Stone workshop (BLD-057)
- Sheep pen (BLD-058)
- Primitive forge (BLD-061)

**Most-used buildings:**
- Scout's Hut (BLD-008) leads by far: 13,425 uses in C5 seed 1. Its uses are mostly occupancy.
- Then the communal hall, the stonecutter's and woodcutter's shelters, and the shepherd's and hay gatherer's shelters.

**Personality and scarcity:**
- Personality does not change utilisation: C1 has 21-25% idle building-days, C2 21-25%.
- Scarcity raises idle building-days to 27-28% and halves building uses.

**Wilderness (C6):** 32-38 self-built buildings, nearly all used (0-8% idle building-days).

### Prosperity of persons, households and factions

**Household goods (households are the prosperity observer's groups):**
- In C1, 24-41 of 139-160 households hold no goods at the end, and the richest holds 47-83 goods.
- With personalities (C2): 40-43 households hold nothing, and 14-18 households went extinct (C1: 0-4).
- Scarcity (C3): 85-100 of 139-160 households went extinct, and 94-112 hold nothing.
- Wilderness (C6): about half the households (151-188 of 294-328) hold nothing.

**Factions (founder survival by faction, pooled over seeds):**
- C2: 0.80, 0.62, 0.81. Faction 1 fought most (4.3 strikes given per founder).
- C5: 0.64-0.70 across the six factions; children per founder 1.53-1.77.
- C4 developed against primitive: see below.

### Time budgets and productive investment

**Pattern in developed worlds:**
- sleep 18-20%;
- food and water 12-16%;
- other needs about 29%;
- travel 17-22%;
- extraction about 1%;
- manufacturing 0.1-0.3%;
- construction about 0.4%;
- exchange 0.0%;
- childcare and social 0.3%;
- waiting about 16%.

**Differences between configurations:**
- Wilderness (C6) shows more sleep (23%), more travel (25-26%) and almost no extraction, manufacturing or construction.
- Scarcity (C3) raises food time (15-16%) and travel (24-27%).

**By archetype (seed 1):**
- Hawks spend more time travelling (C2: 26% against 21% for doves) and slightly more on extraction (1.5% against 1.1%).
- People born in the run spend 25% of their time waiting: they are children.

**Labour units** on construction sites: 1,200-1,600 per seed with 225 founders, and 1,700-2,900 with 450.

### Territory, roads, settlements and city upgrades over time

**Territory (from the Ledger's Territory rows, days 10, 20 and 30):**
- Developed HQs stay at their scenario count: 15 (dev:3) or 30 (dev:6).
- Cities grow slowly: C1 from 4-5 to 4-6, C2 from 4-5 to 4-7, C5 from 8-10 to 9-12.
- Roads barely change: C5 from 46-48 to 46-49.

**Sites:**
- City sites: 11-36 placed per seed, of which 0-6 completed (most expire).
- Road sites: 0-17 placed, 0-3 completed.

**New settlements:**
- In all developed configurations, one new settlement was founded and occupied: in C4 seed 2, by primitive tribe 4, with 6 occupants at the end. Wilderness C6 seed 2 founded one that was not occupied at the end.
- "Found" goals are chosen 12-219 times per seed but almost never produce a placed HQ (0-2).
- In C4, the primitive factions keep their single HQ each and build 0-1 roads. One primitive faction has 1 city in seeds 2 and 3.
- Wilderness (C6) ends with 6 HQs, 0-1 cities and 0-1 roads.

**Level upgrades:** 0-7 per seed, mostly the communal hall to L2 (R128: the heuristic does not plan level upgrades).

### Voluntary exchange and sharing

**Voluntary transfers per seed:**
- Hand-overs: 36-87 in C1 and C2, 101-184 in C5, 12-37 in C6.
- Voluntary handed units: 57-275.
- Food sharing with non-infants is rare (0-26 per seed).

**Under scarcity (C3), food asks rise sharply** (765-1,244 per seed against 64-131 in C2), while food shared with non-infants stays at 1-11. Hungry people ask, and almost nobody gives.

### Promises, deception, trust and retaliation

**Promises are rare:**
- 0-25 promised offers per seed.
- With personalities, broken promises are as common as kept ones. C5 summed over seeds: 58 promised, 16 kept, 25 broken, 44 dropped by the promiser.
- Accusations: 0-5 per seed.

**Deception: there is no mechanic.** No person can misstate a ware, quantity, intention or location. The only "dishonesty" possible is breaking a promise or taking from someone, and both are counted.

**Trust** is the mean over founders who have dealt with anyone, on a scale from -1,000 to 1,000:
- C1: +37 to +39;
- C2: +6 to +20;
- C4, C5 and C6: about -10 to +13;
- C3: -36 to -106.

**Grudges held** go from 0 in C1 to 100-200 per seed in C2 and 286-443 in C4, C5 and C6.

**Retaliation:**
- Retaliation blows are about half of all landed strikes (C2: 312-522 of 692-1,036).
- Kin retaliation blows add another 171-237 per seed in C2.

### Threats, injuries, fights and defensive cooperation

**Default personalities, C1:**
- 0, 0 and 10 strikes landed in the three seeds;
- 6-9 threats per seed;
- no wound deaths.

**Archetypes:**
- **Strikes landed per seed:**
  - C2: 692-1,036;
  - C4 and C5: 2,330-2,820;
  - C6: 1,560-1,710.
- **Wound deaths per seed:** C2 53-74, C4 169-210, C5 175-203, C6 114-132.
- **Who strikes whom:** 80-100% of strikes are between factions, and 8-23% are landed with an axe in hand.
- **Threats stay few:** 10-73 per seed, with 1-26 yields.
- **How fights start:** recorded dispute starts number only tens per seed. The largest starting goal is "food while hungry" (C2: 37 of the dispute starts; C6: 156), then Make and Upgrade goals over Stone, Log or wild food. Most landed strikes are retaliation and kin-retaliation chains that follow those starts, not new disputes.

**Defensive cooperation:**
- Kin defences chosen: 183-531 per seed in C2, 457-1,121 in C4, C5 and C6.
- Collective defence events (two or more defenders): 23-91 per seed.

**Retreats:** 1,240-12,900 retreat episodes per seed.

### Survival, children and descendants by assigned archetype and by observed strategy

Founder tables, pooled over the three seeds:
- **arch:** assigned archetype;
- **strict:** observed strategy as defined above.

Founder ids are per run, so n is founders times seeds.

| config | group | n | survival | children | descendants | goods made | labour | strikes given/recv | coercive acq | exchanges | share with a child |
|---|---|---|---|---|---|---|---|---|---|---|---|
| C1 | arch:none | 675 | 0.969 | 2.483 | 2.926 | 2.52 | 5.9 | 0.01/0.01 | 1.0 | 0.159 | 0.858 |
| C1 | strict:aggressive | 3 | 0.667 | 2.0 | 2.667 | 0.0 | 5.3 | 3.33/3.33 | 0.33 | 0.333 | 1.0 |
| C1 | strict:cooperative | 22 | 1.0 | 2.273 | 2.818 | 2.95 | 3.3 | 0.0/0.0 | 1.64 | 2.0 | 0.864 |
| C1 | strict:productive | 193 | 0.984 | 2.155 | 2.503 | 8.17 | 12.0 | 0.0/0.0 | 1.87 | 0.109 | 0.819 |
| C1 | strict:subsistence | 457 | 0.963 | 2.635 | 3.112 | 0.13 | 3.5 | 0.0/0.0 | 0.61 | 0.09 | 0.873 |
| C2 | arch:dove | 232 | 0.918 | 2.095 | 2.345 | 1.77 | 5.5 | 0.77/0.65 | 0.67 | 0.319 | 0.784 |
| C2 | arch:hawk | 225 | 0.524 | 1.391 | 1.587 | 2.59 | 5.9 | 4.71/5.82 | 2.44 | 0.138 | 0.596 |
| C2 | arch:retaliator | 218 | 0.784 | 1.835 | 2.041 | 2.87 | 5.7 | 3.69/2.74 | 0.74 | 0.165 | 0.688 |
| C2 | strict:aggressive | 248 | 0.448 | 1.242 | 1.391 | 2.39 | 6.4 | 7.84/7.21 | 1.97 | 0.129 | 0.524 |
| C2 | strict:cooperative | 27 | 1.0 | 2.444 | 2.667 | 4.3 | 9.2 | 0.37/0.15 | 1.56 | 2.593 | 0.778 |
| C2 | strict:productive | 111 | 0.928 | 1.694 | 1.838 | 7.83 | 8.9 | 0.17/0.6 | 1.62 | 0.099 | 0.757 |
| C2 | strict:subsistence | 289 | 0.903 | 2.204 | 2.509 | 0.14 | 3.6 | 0.23/0.69 | 0.54 | 0.097 | 0.799 |
| C3 | arch:dove | 232 | 0.366 | 0.819 | 0.841 | 1.23 | 3.6 | 0.55/0.46 | 0.26 | 0.078 | 0.573 |
| C3 | arch:hawk | 225 | 0.244 | 0.6 | 0.622 | 1.29 | 5.5 | 3.86/4.64 | 1.49 | 0.036 | 0.44 |
| C3 | arch:retaliator | 218 | 0.317 | 0.656 | 0.697 | 1.44 | 3.6 | 2.24/1.5 | 0.34 | 0.037 | 0.491 |
| C3 | strict:aggressive | 198 | 0.192 | 0.434 | 0.475 | 1.03 | 4.7 | 7.05/6.18 | 1.28 | 0.056 | 0.338 |
| C3 | strict:cooperative | 4 | 0.5 | 0.5 | 0.5 | 3.5 | 0.0 | 0.0/0.0 | 2.5 | 1.5 | 0.25 |
| C3 | strict:productive | 76 | 0.684 | 0.711 | 0.724 | 8.11 | 10.4 | 0.18/0.16 | 0.84 | 0.079 | 0.487 |
| C3 | strict:subsistence | 397 | 0.295 | 0.821 | 0.846 | 0.14 | 2.9 | 0.19/0.6 | 0.36 | 0.028 | 0.589 |
| C4 | arch:dove | 489 | 0.91 | 1.84 | 2.006 | 1.78 | 3.7 | 1.26/1.14 | 0.61 | 0.162 | 0.744 |
| C4 | arch:hawk | 432 | 0.373 | 0.764 | 0.903 | 1.06 | 3.6 | 7.57/8.21 | 3.46 | 0.065 | 0.384 |
| C4 | arch:retaliator | 429 | 0.625 | 1.303 | 1.445 | 1.36 | 4.5 | 5.64/4.55 | 0.54 | 0.105 | 0.578 |
| C4 | strict:aggressive | 699 | 0.441 | 0.917 | 1.041 | 1.39 | 3.9 | 8.69/7.45 | 2.02 | 0.07 | 0.461 |
| C4 | strict:cooperative | 34 | 0.941 | 2.265 | 2.324 | 3.53 | 6.3 | 0.5/0.38 | 1.65 | 2.0 | 0.824 |
| C4 | strict:productive | 91 | 0.945 | 1.736 | 1.978 | 8.56 | 12.4 | 0.23/0.69 | 1.96 | 0.088 | 0.791 |
| C4 | strict:subsistence | 526 | 0.852 | 1.736 | 1.909 | 0.07 | 2.4 | 0.37/1.47 | 0.72 | 0.051 | 0.677 |
| C5 | arch:dove | 489 | 0.918 | 2.288 | 2.526 | 3.35 | 5.5 | 1.46/0.9 | 0.99 | 0.245 | 0.808 |
| C5 | arch:hawk | 432 | 0.359 | 0.972 | 1.106 | 2.16 | 5.0 | 6.36/7.76 | 2.91 | 0.088 | 0.426 |
| C5 | arch:retaliator | 429 | 0.678 | 1.646 | 1.888 | 2.23 | 6.0 | 4.83/3.55 | 0.74 | 0.214 | 0.648 |
| C5 | strict:aggressive | 644 | 0.453 | 1.149 | 1.292 | 2.11 | 4.9 | 8.22/6.95 | 1.81 | 0.115 | 0.505 |
| C5 | strict:cooperative | 67 | 1.0 | 2.537 | 2.821 | 3.24 | 9.1 | 0.63/0.33 | 1.42 | 1.836 | 0.806 |
| C5 | strict:productive | 186 | 0.898 | 2.005 | 2.226 | 10.18 | 12.5 | 0.21/0.59 | 2.22 | 0.065 | 0.742 |
| C5 | strict:subsistence | 453 | 0.815 | 2.124 | 2.402 | 0.14 | 3.0 | 0.35/1.56 | 0.85 | 0.091 | 0.751 |
| C6 | arch:dove | 489 | 0.914 | 1.104 | 1.164 | 0.01 | 2.0 | 1.19/1.27 | 0.2 | 0.025 | 0.53 |
| C6 | arch:hawk | 432 | 0.532 | 0.641 | 0.706 | 0.0 | 2.9 | 5.44/5.93 | 4.25 | 0.012 | 0.329 |
| C6 | arch:retaliator | 429 | 0.758 | 1.007 | 1.065 | 0.01 | 2.7 | 3.22/2.71 | 0.21 | 0.016 | 0.473 |
| C6 | strict:aggressive | 590 | 0.527 | 0.593 | 0.636 | 0.01 | 2.0 | 6.84/6.22 | 2.5 | 0.017 | 0.315 |
| C6 | strict:cooperative | 2 | 1.0 | 1.0 | 1.0 | 0.0 | 0.0 | 0.0/1.0 | 0.0 | 2.0 | 0.5 |
| C6 | strict:productive | 17 | 0.941 | 1.529 | 1.765 | 0.0 | 27.6 | 0.59/1.0 | 0.94 | 0.0 | 0.588 |
| C6 | strict:subsistence | 741 | 0.908 | 1.175 | 1.247 | 0.01 | 2.4 | 0.37/0.89 | 0.72 | 0.013 | 0.549 |

**Assigned archetype (randomised by a keyed draw, so this is the cleanest comparison).**
- **Ranking:** dove > retaliator > hawk on survival, children and descendants in 13 of the 15 seed-cells with archetypes (C2-C6 x 3 seeds).
  - Survival exceptions: C3 seed 1 (retaliator > dove > hawk) and C3 seed 3 (dove > hawk > retaliator).
  - Children exceptions: C3 seed 3 and C6 seed 2.
- **Pooled survival:** doves 0.91-0.92 in every non-scarcity world; hawks 0.36-0.53; retaliators 0.63-0.78.
- **Children per founder:**
  - C2: doves 2.10, hawks 1.39;
  - C5: doves 2.29, hawks 0.97.
- **Hawks take more:** they use more made goods (C2: 12.1 against 4.6 for doves) and acquire more coercively (C2: 2.4 against 0.7). They also receive more strikes than they give (C2: 5.8 received against 4.7 given).

**Observed strategy (strict).** Aggressive founders have the lowest survival everywhere:
- 0.45 in C2, 0.19 in C3, 0.44 in C4, 0.45 in C5, 0.53 in C6.
- Productive and cooperative founders have 0.90-1.00 except under scarcity, where productive founders have 0.68.
- Subsistence founders have 0.82-0.91, and 0.30 under scarcity.

## Pooled comparison table (30 days, three seeds summed)

| measure (seeds summed; rates per founder or per 100 founders) | C1 | C2 | C3 | C4 | C5 | C6 |
|---|---|---|---|---|---|---|
| founders (n, seeds x persons) | 675 | 675 | 675 | 1350 | 1350 | 1350 |
| founder survival | 0.969 | 0.744 | 0.31 | 0.647 | 0.663 | 0.742 |
| alive at end / founders | 2.33 | 1.62 | 0.47 | 1.25 | 1.44 | 1.19 |
| births per 100 founders | 136 | 95 | 35 | 70 | 89 | 48 |
| wound deaths per 100 founders | 0 | 29 | 16 | 43 | 41 | 27 |
| starvation deaths per 100 founders | 3 | 2 | 71 | 1 | 2 | 1 |
| strikes landed per founder | 0.01 | 4.0 | 2.36 | 5.72 | 5.38 | 3.59 |
| made goods per founder | 2.71 | 2.48 | 1.34 | 1.46 | 2.83 | 0.01 |
| exchanges per 100 founders | 9.6 | 11.4 | 2.7 | 6.0 | 10.5 | 1.0 |
| hand-overs per 100 founders | 23.4 | 29.2 | 8.7 | 19.0 | 31.3 | 4.7 |
| teach gestures per founder | 61.6 | 33.7 | 9.8 | 27.3 | 28.3 | 25.6 |
| store withdrawal units per founder | 11.43 | 9.41 | 4.64 | 6.61 | 10.13 | 2.96 |
|   of which with a depositor present | 2.04 | 1.75 | 0.53 | 1.42 | 1.77 | 0.88 |
| voluntary hand-over + ground units per founder | 0.47 | 0.53 | 0.19 | 0.33 | 0.5 | 0.11 |
| theft: grab-from-sleeper units per founder | 0.0 | 1.11 | 0.62 | 1.89 | 1.36 | 2.4 |
| threat-backed: yielded units per founder | 0.022 | 0.019 | 0.025 | 0.044 | 0.03 | 0.036 |
| households extinct share | 0.01 | 0.11 | 0.6 | 0.19 | 0.16 | 0.16 |
| spoiled food units per founder | 7.7 | 4.4 | 1.3 | 4.4 | 4.8 | 3.1 |
| idle building-day share | 0.23 | 0.23 | 0.27 | 0.22 | 0.24 | 0.04 |
| sites completed per 100 founders | 18.4 | 15.6 | 6.2 | 11.6 | 15.9 | 6.9 |

## Store acquisition: withdrawals kept apart from theft and threat-backed taking

All numbers are units per founder over 30 days, from the table above (AcquisitionObserver).

- **Store withdrawals dominate in the developed worlds:** 9.4-11.4 units per founder in C1, C2 and C5.
  - About 18% of them (1.75-2.04 units) happen while a depositor is awake nearby (`store_others_present`). The observer labels these "coercive", but they are ordinary withdrawals from shared faction halls. No threat or force is involved, and the share is the same with and without personalities (C1 2.04, C2 1.75).
  - Wilderness (C6) has few stores, so withdrawals fall to 3.0.
- **Voluntary transfers are small:** 0.1-0.5 units per founder (hand-overs and ground pick-ups).
- **Theft (`grab_from_sleeper`, taking from the carry of a sleeping or unconscious living person) is entirely a personality effect:**
  - exactly 0 in C1, against 1.1 in C2, 1.4 in C5, 1.9 in C4 and 2.4 in C6;
  - in the wilderness, theft is close to the main way goods change hands: 2.4 units per founder against 3.0 from stores;
  - the founder rows do not split coercive acquisitions by kind, so theft cannot be attributed to an archetype directly. Hawks have the highest coercive-acquisition count in every configuration (C2: 2.44 per founder against 0.67 for doves and 0.74 for retaliators).
- **Threat-backed taking (`yielded_under_threat`) is negligible:** 0.02-0.04 units per founder, i.e. 1-33 units per seed. Threats are rare, and the yields that follow them move little.
- **Grabs from the dead:** 0 everywhere.

## Pairwise comparisons

**1 vs 2: personality.** This is the same developed dev:3 world; only `--archetypes 1` differs.

Hawk, dove and retaliator weights turn a peaceful world into a violent one:
- strikes: 0.01 against 4.0 per founder;
- wound deaths: 0 against 29 per 100 founders;
- founder survival: 0.97 against 0.74;
- births: 136 against 95 per 100 founders;
- theft from sleepers: 0 against 1.1 units per founder;
- grudges: 0 against 102-198 per seed;
- trust: +38 against +6 to +20.

Production and exchange barely move:
- made goods: 2.71 against 2.48 per founder;
- exchanges: 9.6 against 11.4 per 100 founders;
- hand-overs: 23 against 29 per 100 founders;
- idle building-days: 23% in both.

Teaching halves (62 against 34 gestures per founder): people spend the time fighting and retreating.

The cost of personality falls on survival and reproduction, not on the production economy.

**2 vs 3: scarcity.** These are the D18 finite-forage flags in the same mixed-personality developed world.

- Scarcity is catastrophic at this density (225 people on dev:3 land):
  - starvation deaths: 2 against 71 per 100 founders;
  - founder survival: 0.74 against 0.31;
  - end population: 1.62 against 0.47 times the founders;
  - households extinct: 11% against 60%.
- In seed 900001, the population holds at about 210 until day 12, then falls to 91 by day 21, after the first lean season (days 7-9).
- Violence falls with numbers (4.0 against 2.4 strikes per founder), but the archetype ranking holds (dove 0.37, retaliator 0.32, hawk 0.24 survival).
- Exchange collapses (11.4 against 2.7 per 100 founders), and so does teaching (34 against 10).
- Food asks rise tenfold (273 against 2,926 over three seeds), while food given to non-infants does not rise (29 against 13).
- Stores did not buffer the famine: stored food is 1.2-1.6% of what is eaten even in the lean season (`stored_share_of_eaten_lean` 0.016).
- **Caveat:** D18 tuned these flags for 6 x 12 wilderness tribes, not 225 people on 15 developed settlements. The collapse may say as much about density as about scarcity.

**2 vs 4: development gap.** C4 adds three primitive tribes of 75 to three developed factions; C2 has the three developed factions alone.

Within C4, developed and primitive founders compare as follows:
- survival is about the same: developed 0.62, primitive 0.67;
- developed founders make four times the goods (2.29 against 0.54) and have slightly more children (1.42 against 1.23);
- they strike about equally often (5.0 against 4.4 strikes given per founder).

| C4 group | n | survival | children | goods made |
|---|---|---|---|---|
| developed dove | 232 | 0.91 | 1.98 | 3.19 |
| developed hawk | 225 | 0.35 | 0.92 | 1.43 |
| developed retaliator | 218 | 0.61 | 1.35 | 2.22 |
| primitive dove | 257 | 0.91 | 1.72 | 0.50 |
| primitive hawk | 207 | 0.40 | 0.60 | 0.67 |
| primitive retaliator | 211 | 0.65 | 1.25 | 0.46 |

- **Archetype outweighs the technology gap:** within each technology the archetype gap (dove 0.91 against hawk 0.35-0.40) is far larger than the gap between technologies.
- **Primitives do not catch up in infrastructure:** they keep one HQ each, build 0-1 roads and gain at most one city.
- **Expansion came from a primitive tribe:** the only new settlement in any developed configuration was founded by primitive tribe 4 in seed 900002. It was founded on day 13 and still had 6 occupants on day 29.
- **Neighbours hurt the developed factions:** their survival falls from 0.74 in C2 to 0.62 in C4. The same drop appears in C5, which has six developed factions and no primitives (0.66). The likely cause is crowding (six factions on the island) rather than the technology gap.

**2 vs 5: scale.** Six developed factions (C5) against three (C2), both with mixed personalities.

- Per founder, scale changes little in the economy: made goods 2.83 against 2.48, exchanges 10.5 against 11.4 per 100 founders, idle building-days 24% against 23%.
- Violence and its cost rise:
  - strikes per founder: 5.4 against 4.0;
  - wound deaths: 41 against 29 per 100 founders;
  - founder survival: 0.66 against 0.74;
  - births: 89 against 95 per 100 founders.
- Cities grow a little more (C5 from 8-10 to 9-12, against C2 from 4-5 to 4-7), and roads do not.
- Promises are more frequent in C5 (11-25 per seed) but are broken more often than kept.

**2 vs 6: development.** Wilderness founders (C6, 6 x 75) against developed ones. C5 is the like-for-like comparison at 450 founders.

| measure | C6 wilderness | C5 developed |
|---|---|---|
| founder survival | 0.74 | 0.66 |
| births per 100 founders | 48 | 89 |
| made goods per founder | 0.01 | 2.83 |
| exchanges per 100 founders | 1.0 | 10.5 |
| hand-overs per 100 founders | 4.7 | 31 |
| strikes per founder | 3.6 | 5.4 |
| theft from sleepers, units per founder | 2.4 | 1.4 |

- Founder survival is no better, and even a little worse, in the developed world.
- Development roughly doubles births, raises exchange tenfold and produces a goods economy.
- Wilderness founders spend more time asleep (23% against 18%) and travelling (26% against 19%), and almost none extracting or making.
- Wilderness people build their own small infrastructure (32-38 buildings, nearly all used), while about a quarter of developed building-days are idle.

## Main question: do productive or cooperative individuals outperform aggressive or subsistence individuals?

**Short answer.**
- **Against aggressive individuals: yes, on survival and reproduction, consistently.** This holds for the randomised archetypes and for observed strategy, at 30 and at 60 days.
- **Against subsistence individuals: only on survival, only at 30 days, and not on reproduction.**
  - At 30 days, productive and cooperative founders survive better in 16 of 18 seed-cells.
  - Subsistence founders have more children in 11 of 18.
  - By 60 days, productive founders survive no better than subsistence founders and have fewer children. They starve more often.
- **Cooperative founders do best or near best**, in the narrow sense of hand-overs, exchanges and kept promises, but they are rare (0.1-11% of founders).

**1. Assigned archetype (randomised, the cleanest test).** Doves (low aggression, high reciprocity) beat hawks in all 15 seed-cells (C2-C6 x 3 seeds) on survival, children and descendants. The full ranking dove > retaliator > hawk holds in 13 of 15 cells.

Pooled over three seeds:

| config | dove survival | hawk survival | dove children | hawk children |
|---|---|---|---|---|
| C2 | 0.92 | 0.52 | 2.10 | 1.39 |
| C3 | 0.37 | 0.24 | 0.82 | 0.60 |
| C4 | 0.91 | 0.37 | 1.84 | 0.76 |
| C5 | 0.92 | 0.36 | 2.29 | 0.97 |
| C6 | 0.91 | 0.53 | 1.10 | 0.64 |

- Hawks acquire more (coercive acquisitions 1.5-4.3 per founder against 0.2-1.0 for doves) and use more made goods in the developed worlds.
- But they receive more strikes than they give, and many die of wounds.

**2. Observed strategy (strict classifier), per seed.** "P+C" means productive plus cooperative founders.

- **P+C against aggressive:**
  - survival is higher in 15 of 15 seed-cells (C2-C6), for example C2 0.92-0.96 against 0.41-0.49;
  - children are higher in 14 of 15; the exception is C6 seed 2, with 0.50 against 0.78 for n = 6 P+C founders.
- **P+C against subsistence:**
  - survival is higher in 16 of 18 seed-cells (C1-C6), with 1 tie and 1 lower (C6 seed 2, n = 6);
  - the gap is largest under scarcity: 0.58-0.72 against 0.24-0.38;
  - children are higher in only 7 of 18 seed-cells.
- **In the peaceful baseline C1, subsistence founders have the most children:** 2.6 against 2.2 for productive pooled, and more than productive founders in all three seeds. A likely reason, not tested here: founders who stay near home and do little work spend more time where mates are.
- **Cooperative in the strict sense** (three or more hand-overs, exchanges or kept promises) is rare: 22 of 675 founders in C1 and 67 of 1,350 in C5. Those founders have survival 0.94-1.00 in every non-scarcity world, and the most children of any group in C2, C4 and C5 (2.27-2.54). In C1, subsistence founders have more. The n is small.

**3. At 60 days the productive advantage over subsistence disappears** (X1, X2, X5; two seeds each; see Extensions).
- **Survival, productive against subsistence:**
  - X1 (peaceful): 0.63 against 0.72, lower in both seeds;
  - X2: 0.64 against 0.62;
  - X5: 0.54 against 0.59, lower in both seeds.
- **Children:** subsistence founders have more than productive ones in X1 (3.9 against 3.3), X2 (3.7 against 2.7) and X5 (3.3 against 2.8).
- **The cause is starvation:** productive founders starve about twice as often as subsistence founders:
  - X1: 18 of 129 against 16 of 270;
  - X2: 10 of 88 against 7 of 150;
  - X5: 16 of 120 against 10 of 221.

  The probable mechanism, not traced here: under the heuristic, long Make and labour goals delay eating, and the stored and made food does not reach the people who make it.
- **What still holds at 60 days:**
  - cooperative founders (strict) have the best survival in all three (0.64-0.82) and the most children in X1 and X5 (4.3 and 4.4), though not in X2 (3.0 against 3.7 for subsistence);
  - aggressive founders and hawks stay worst (hawk survival 0.23-0.29 against dove 0.66-0.70).
- **At 120 days (Y2, one seed):** every founder has died of old age or earlier. Lineage size by day 120 ranks subsistence 18.3 descendants, productive 12.0, cooperative 11.2, aggressive 10.4; by archetype, dove 15.1 and hawk 10.9. In the default-personality baseline at 120 days (Y1, same seed) the order is cooperative 21.4, subsistence 20.7, productive 18.6, with gaps of about 10%. Subsistence founders out-descend productive founders in both 120-day runs, by a wide margin in Y2 and a narrow one in Y1.

**Uncertainty.**
- **Sample size:** three seeds, 30 days. The per-seed signs above are the evidence; no significance test was run.
- **The archetype effects are large and consistent:** doves outlive hawks in 15 of 15 seed-cells. Outside scarcity, hawk survival is 0.36-0.53 against 0.91-0.92 for doves. This is the most robust result.
- **Observed-strategy comparisons are confounded:**
  - **Survivorship:** a founder who dies early has less time to reach the "productive" thresholds.
  - **Reverse causation:** being attacked leads to retaliation, so victims are often classed "aggressive".
  - **Arbitrary thresholds:** see the caveats.
- **P+C against subsistence on children is mixed:** it varies by seed and goes both ways.

## Representative biographies

These are from `god-train bios --run <json> --per 2`, in `out/d27exp/bios_c2.md`, `bios_c3.md` and `bios_c4.md`. Their headings use the **default** classifier, in which teaching makes most founders "cooperative".

1. **Founder 115** (C2, seed 900001, faction 1, hawk, man; aggressive). An economic and family success killed by violence.
   - Built two Hay gatherer's shelters, laboured 48 units and used 28 made goods.
   - Gave 11 strikes, received 15, made 2 threats and took from 3 persons.
   - Had 5 children and 7 descendants, then died of wounds on day 23 while retreating.
2. **Founder 87** (C2, seed 900001, faction 1, dove, man; "cooperative" by teaching only). The family outcome without any economic activity.
   - No goods made, no labour, no buildings and no acquisitions.
   - 28 teaching gestures and no fights.
   - Has 7 children and 8 descendants, and is alive at the end.
3. **Founder 140** (C2, seed 900001, faction 1, dove, man; cooperative). A productive provider with no family.
   - Made Meat 30, RawMeat 8, Hide 4 and Toy 1, used 25 made goods, laboured 18 units and built a hunter's hut and a shepherd's shelter (BLD-004, BLD-052).
   - 1 exchange, 2 hand-overs, 31 ordinary store withdrawals and 3 others-present withdrawals.
   - No children. Alive at the end.
4. **Founder 8** (C2, seed 900001, faction 0, retaliator, woman; subsistence).
   - Received 8 strikes and gave 2.
   - Died of wounds on day 0 while retreating, before doing anything else.
   - The early fight-death shows that violence in archetype worlds starts at once, not only after resources run short.
5. **Founder 287** (C4, seed 900001, faction 3, a primitive tribe, retaliator, man; cooperative by the default classifier). The family outcome of a primitive builder.
   - No goods made, but laboured 16 units on 3 shepherd's shelters.
   - No strikes given or received, and trust 75 over 2 people known.
   - Has 9 children and 12 descendants, the largest family among these bios. Alive at the end.
6. **Founder 441** (C4, seed 900002, faction 5, a primitive tribe, hawk, man; aggressive). The acquisitive strategy that pays in goods and nothing else.
   - Made CookedFish 24, used 28 made goods and taught 11 times.
   - Took from 9 persons, gave 4 strikes and received 0.
   - 13 coercive acquisitions, 17 ordinary and 17 unfamiliar.
   - Alive, with no children.

**Scarcity (C3):** the bios list many starvation deaths on days 16-19, including a founder who died while on a Strike goal. Founder 68 (C3, seed 900002, dove, woman; productive) laboured 20 units on a hunter's hut and a sheep pen, made Hide and RawMeat, took 6 unfamiliar store units, survived, and had no children.

## Caveats

- **Assigned personality is not observed strategy.** Archetypes set utility weights only. A dove can fight (C2: 19 doves are "aggressive" by the default classifier and 24 by strict), and a hawk can be productive.
- **Hand-written heuristic policies.** Nothing here is learned, adapted or evolved. Survival and reproduction differences are consequences of fixed policies in a physical sim, not selection results. Neural training stayed paused.
- **Arbitrary classifier thresholds:**
  - hostile >= 3, cooperative >= 3, goods >= 3, labour >= 20;
  - the default classifier counts teaching as cooperation and counts others-present store withdrawals as hostile;
  - the strict variant changes the group sizes a lot (C2 aggressive: 156 by default, 248 by strict). Conclusions that depend on the classifier are weaker than the archetype results.
- **Grain is blocked in factions with no farm.** Where a farm exists (2-6 Farms, BLD-033, per seed, so not every faction has one), it was never used in any run. Autonomous wheat, flour and bread are 0.
- **The heuristic does not plan crops** (Plant, Tend, Harvest), so crop rot is also 0.
- **It does not plan level upgrades** (R128): only 0-7 opportunistic upgrades per seed, mostly the communal hall.
- **Idle infrastructure** partly reflects the scenario: it places every implemented building, but the heuristic has no plans for many chains (well, bakery, kilns, metal, brewery, tavern, weaving, pottery).
- **Deception does not exist as a mechanic**, so the only "dishonesty" observed is broken promises and taking.
- **Seed count and length:** three seeds at 30 days; the 60-day extensions use two seeds. Reproduction is fast (the population doubles in 30 days in C1), so "children" measures a short window.
- **Scarcity flags** were calibrated for small wilderness tribes, not 225-450 people on developed land.
- **Founder lifespans are short:** about 60 days at the default `lifescale` (Y2: every founder dead of old age or earlier by day 64). Founder survival at 60 days therefore mixes old age with violence and hunger. Beyond about 60 days, compare children and descendants, not survival.
- **Headcounts are equal** (75 per faction or tribe) in C4, C5 and C6. C2 has half the population of C4, C5 and C6, so compare per founder.
- **No conflict was forced and no winner engineered:** no payoff matrices and no heuristic changes. The violence is what the existing archetype weights produce.

## Extensions (60 days, seeds 900001-900002; two 120-day runs)

I chose these because C2 (personality) and C5 (scale) were the most informative configurations at 30 days. X1 (the baseline) gives the 60-day personality comparison, and X6 (wilderness) gives the 60-day development comparison. X4 extends the development-gap configuration, and Y2 and Y1 run C2 and C1 to 120 days on one seed.

| measure (seeds summed; rates per founder or per 100 founders) | X1 | X2 | X5 | X6 |
|---|---|---|---|---|
| founders (n, seeds x persons) | 450 | 450 | 900 | 900 |
| founder survival | 0.704 | 0.511 | 0.437 | 0.486 |
| alive at end / founders | 3.77 | 2.35 | 1.91 | 1.13 |
| births per 100 founders | 309 | 208 | 182 | 74 |
| wound deaths per 100 founders | 0 | 48 | 68 | 36 |
| starvation deaths per 100 founders | 8 | 6 | 7 | 8 |
| strikes landed per founder | 0.05 | 6.62 | 9.4 | 4.8 |
| made goods per founder | 3.56 | 3.02 | 5.19 | 0.03 |
| exchanges per 100 founders | 37.1 | 20.9 | 22.2 | 3.2 |
| hand-overs per 100 founders | 89.1 | 57.8 | 66.9 | 13.6 |
| teach gestures per founder | 183.9 | 92.5 | 68.9 | 41.2 |
| store withdrawal units per founder | 17.14 | 14.93 | 19.74 | 5.45 |
|   of which with a depositor present | 3.42 | 3.12 | 3.92 | 1.5 |
| voluntary hand-over + ground units per founder | 1.61 | 1.08 | 1.22 | 0.46 |
| theft: grab-from-sleeper units per founder | 0.0 | 2.17 | 2.93 | 3.94 |
| threat-backed: yielded units per founder | 0.04 | 0.053 | 0.077 | 0.081 |
| households extinct share | 0.18 | 0.32 | 0.39 | 0.42 |
| spoiled food units per founder | 20.1 | 11.6 | 10.9 | 6.7 |
| idle building-day share | 0.19 | 0.2 | 0.21 | 0.04 |
| sites completed per 100 founders | 32.9 | 24.2 | 25.4 | 7.7 |

**Old age arrives:**
- **Old-age deaths:** by day 60, 37-68 founders per seed die of old age. Lifespans are compressed by `lifescale`, and these are the first old-age deaths in this slice. Founder survival at 60 days therefore mixes old age with violence and hunger.
- **Population:**
  - the peaceful baseline X1 reaches 3.8 times its founders;
  - the personality worlds reach 1.9-2.4 times (X2, X5);
  - the wilderness reaches 1.1 times (X6).
- **Births:** they now include second-generation children, so descendants are about twice children.

**Personality at 60 days (X1 against X2):**
- founder survival: 0.70 against 0.51;
- births: 309 against 208 per 100 founders;
- wound deaths: 0 against 48 per 100 founders;
- theft from sleepers: 0 against 2.2 units per founder;
- exchanges: 37 against 21 per 100 founders; hand-overs 89 against 58. Personality now also costs exchange and teaching, not only lives.
- made goods: 3.6 against 3.0 per founder.

**Scale at 60 days (X2 against X5):**
- the six-faction world is more violent: 9.4 against 6.6 strikes per founder, and 68 against 48 wound deaths per 100 founders;
- founder survival: 0.44 against 0.51;
- made goods are higher per founder: 5.2 against 3.0, with 19-22 kinds in X5.

**Development at 60 days (X5 against X6, both 450 founders):**
- wilderness founders survive a little better (0.49 against 0.44) and fight less (4.8 against 9.4 strikes per founder);
- developed founders have 2.5 times the births (182 against 74 per 100 founders) and end with 1.9 against 1.1 times the founders alive;
- wilderness people steal more from sleepers (3.9 against 2.9 units per founder);
- the wilderness built only 26-43 completed sites and 0-1 cities or roads in 60 days.

**Territory over 60 days:**
- cities: X1 from 4-5 to 6-7, X2 from 4-5 to 6-8, X5 from 8-10 to 11-13;
- roads: +0 to +2;
- level upgrades: 4-8 per seed, all the communal hall or woodcutter's shelter to L2;
- new settlements: none founded in X1, X2 or X5. X6 seed 2 founded one that was not occupied at the end.

**Archetype at 60 days:**
- dove > retaliator > hawk on survival holds in all 6 seed-runs with archetypes (X2, X5, X6). On children it holds in 5 of 6; the exception is X6 seed 2, where retaliators have 1.72 against 1.53 for doves. Hawks are last everywhere;
- survival: X2 dove 0.70, hawk 0.29; X5 dove 0.66, hawk 0.23; X6 dove 0.68, hawk 0.28.

### Y2: C2 at 120 days (seed 900001 only, 1,033 s)

**Every founder is dead by day 64** (median death day 59). Old age kills the founder cohort around days 59-64, so founder "survival" means nothing at 120 days, and only children and descendants remain comparable.

Over 120 days:

| measure | value |
|---|---|
| births | 737 |
| deaths | 621 (183 wound, 36 starvation, 392 old age) |
| generations | up to 6 |
| born persons who reached adulthood | 663 |
| population on day 50 (peak) | 479 |
| population on day 120 | 341 |
| cities | 4 to 7 |
| roads | 24 to 27 |
| level upgrades | 5 |
| new settlements | 0 |
| made goods | 1,207 (17 kinds) |
| exchanges | 106 |
| strikes | 2,600 (11.6 per founder over the run) |

**Strikes per 10-day window:**
- 502 in days 0-9;
- 160-270 in each later window;
- 74 in days 100-109.

**Descendants per founder (lineage size by day 120):**
- by archetype: dove 15.1, retaliator 12.3, hawk 10.9;
- by strict strategy: subsistence 18.3, productive 12.0, cooperative 11.2, aggressive 10.4;
- children per founder: subsistence 3.7, cooperative 3.5, productive 2.6, aggressive 1.9.

**Over the longest horizon, the founders with the largest lineages are the low-output, non-violent ones**, not the productive ones. This is one seed.

### X4: development gap at 60 days (C4 with `--seeds 900001-900002 --days 60`; 960 s; per-seed 895 and 959 s)

**Founders, developed against primitive (pooled over both seeds):**

| measure | developed | primitive |
|---|---|---|
| survival | 0.42 | 0.42 |
| children | 2.34 | 1.73 |
| descendants | 4.33 | 2.81 |
| goods made | 2.88 | 1.09 |
| strikes given | 5.6 | 5.4 |

**By archetype:**
- dove survival: 0.66 developed, 0.63 primitive;
- hawk survival: 0.19 in both;
- the archetype ranking (dove > retaliator > hawk) holds within each technology.

**Territory and expansion:**
- Developed factions add 0-1 HQ and 0-3 cities per faction and a few roads.
- Primitives keep 1 HQ each and gain 0-1 city and 0-1 road.
- **Seed 900002, primitive expansion:** the settlement that primitive tribe 4 founded on day 13 (also seen in C4) has grown to 55 occupants by day 60. A second settlement, founded on day 59 by a mixed group (majority primitive tribe 3), had 6 occupants. Primitive tribe 4 also completed 24 buildings, the most of any primitive tribe.
- Seed 900001 founded no new settlement.

**Conclusion over 60 days:** the development gap shows up in goods and in reproduction, about 1.4-1.5 times as many children and descendants. It does not show up in founder survival. The only expansion of settled territory in the whole slice came from a primitive tribe.

### Y1: C1 baseline at 120 days, against Y2 (seed 900001 only; 1,919 s)

Y1 is the default-personality world over the same 120 days and seed as Y2, so Y1 against Y2 is the personality comparison at the longest horizon.

| measure (one seed; rates per founder or per 100 founders) | Y1 baseline | Y2 archetypes |
|---|---|---|
| founders alive on day 120 | 0 | 0 |
| alive on day 120 / founders | 2.70 (608) | 1.52 (341) |
| births per 100 founders | 500 | 328 |
| wound deaths per 100 founders | 1 | 81 |
| starvation deaths per 100 founders | 19 | 16 |
| old-age deaths | 692 | 392 |
| strikes landed per founder | 0.17 | 11.6 |
| made goods per founder | 5.9 | 5.4 |
| exchanges per 100 founders | 74 | 47 |
| hand-overs per 100 founders | 179 | 128 |
| theft: grab-from-sleeper units per founder | 0 | 4.6 |
| spoiled food units per founder | 44 | 22 |
| idle building-day share | 0.18 | 0.20 |

**Y1 other figures:** population 790 on day 60 and 608 on day 120; cities 4 to 6, roads 24 to 26; 5 level upgrades; no new settlement (130 Found goals, 1 HQ site placed); 17 kinds of made goods; 15 of 30 building types never used.

**Descendants per founder in Y1 (lineage size by day 120, strict strategy):**
- cooperative 21.4 (n 29), subsistence 20.7 (n 124), productive 18.6 (n 70);
- aggressive has n = 2, too few to read;
- children per founder: cooperative 4.6, subsistence 3.8, productive 3.0;
- all founders average 20.3 descendants.

**Reading.**
- Without archetypes, lineages are about 1.5 times larger, and the gaps between strategies are small (about 10%).
- Subsistence founders out-descend productive founders in both 120-day runs: 20.7 against 18.6 in Y1 and 18.3 against 12.0 in Y2. The gap is much smaller in the peaceful world.
- The rest of the order differs: cooperative founders lead in Y1 (21.4) but trail in Y2 (11.2).
- One seed per world, so these are indications, not results.



## D27 planning fixes (R132, 3 Dec)

Narrow heuristic fixes under D27.5 (details and scope in LEAD_RULINGS R132). Each is proved by a heuristic-brain fixture in `DotNet/God.Runner.Tests/D27PlanningTests.cs`, with the fix switched off as the control:

- **Nested make.** A person beside a smelting works and a metal workshop, carrying 2 iron ore, 1 charcoal and 1 log, who has felled by hand often, smelts the ore and makes a felling axe. Without the fix, the axe goal is dropped once the ore is in the smelter's bin, and no axe is made.
- **Better tools.** A use counts toward every better tool whose station the person knows. A tool is valued over the best tool already carried.
- **Crop route.** A person carrying a wheat seed and no food lays the seed on a farm and plants it. After the crop ripens, it passes the farm and harvests the crop. Without the route, it never plants.

**Autonomous run, before and after.** `heuristic --scenario developed3,stock:2 --seeds 900001 --days 10 --workers 1`. Before is 8fa7c27; after is this branch.

| | before | after |
|---|---|---|
| iron bars smelted | 0 | 0 |
| iron tools made | 0 | 0 |
| crops planted / harvested | 0 / 0 | 0 / 0 |
| RecipeWork / WorkInput submitted | 178 / 292 | 161 / 271 |
| kinds of made goods | 16 | 14 |
| alive end share | 1.267 | 1.32 |
| mean Hunger | 274.0 | 272.2 |
| run hash | 8dfc262b463968a2 | fc20abf3221115a7 |

**Why the counts stay at 0.**
- **Smelting.** No charcoal exists in the world. `stock:N` puts only raw inputs in the halls (30 iron ore lie unused), and nobody uses the charcoal kiln. Every iron recipe needs charcoal, so no iron chain can start. The fixture shows the chain works once charcoal is at hand.
- **Crops.** The wheat seed lies in the hall store (16 units), and nobody carries one. The route starts from a carried seed. The next minimal step is to fetch seed from a known store, or collect wild seed, in order to plant.

These two blockers are the open items. One seed and 10 days only.

### Seed fetch and the charcoal diagnosis (R133, 3 Dec)

- **Seed fetch (landed).** Under the same standing-hunger trigger, a person with a field it knows and no seed in hand fetches seed first. It takes a seed from a store it may use (an ordinary withdrawal), or it collects wild seed beside a seed plot. The fixture is `R133_Brain_HungerStanding_TakesSeedFromAStore_ThenPlants`: with the fix the person plants 1 seed; without it, 0.
- **Charcoal (diagnosed, not fixed).** The kiln is not the cause. The hearth's charcoal recipe is known, and its station and its input (log) are known. Charcoal has no value of its own, so it is made only inside a chain. The iron chain fails earlier, at iron ore. The 30 ore lie in the hall, but a store shows only its first 3 wares, and a TAKE reaches only those. Nobody remembers an iron mine. The only feasible use of charcoal, the water feature, is worth less than its inputs (about 45 against 65). The 16 wheat seed in the hall are out of reach for the same reason. The run's seed came from wild seed at the seed plot.

Same command, seed 900001, 10 days. Before is 0d6dbda; after is this branch.

| | before | after |
|---|---|---|
| iron bars smelted | 0 | 0 |
| tools made (all stone hammers) | 3 | 3 |
| Plant / Harvest submitted | 0 / 0 | 69 / 61 |
| wheat harvested (3 per harvest) | 0 | 15 (5 harvests) |
| wild wheat seed collected | 0 | 8 |
| RecipeWork / WorkInput submitted | 161 / 271 | 174 / 359 |
| kinds of made goods | 14 | 18 |
| alive end share | 1.32 | 1.324 |
| mean Hunger | 272.2 | 279.5 |
| run hash | fc20abf3221115a7 | f3e8e667e5f49b19 |

**Pins.** The wilderness D18 pins are unchanged. The D27 scenario pin (dev:3,full:1,stock:2, 2 days) moves from 11005710631659727258 to 14975895960816317890.

**Open.** Iron needs ore that people can see. Making a store's other wares visible or takeable is a mechanics change (the percept, or TAKE by ware). The owner should decide it; it is not a planner fix.
