# D18 gate: productive food chain, specialisation audit, gate and validation (30 Nov 2026)

E1-D18 checklist sub-items "Specialisation audit (D18.3)" and "Gate", plus the D15.4 food chain left open by `D18_WORLD.md`. All evidence comes from the heuristic reference brain: mechanical/reference evidence from scripted reasoning, never learned or emergent. Raw JSON is local only (`out/d18g/`, gitignored).

Commit `a73632c` adds the options below; `cff8340` adds a runner-only per-founder conception tally. Every default is today's behaviour:
- the 8-seed 30-day default run gives the same 8 final hashes as `out/d18w/base2.json` (before the commit), with and without the new audit counters;
- `D18_DefaultSpec_ReproducesThePinnedHash` (`6e77f230fca02912`) passes;
- the F + provision arm reproduces the `D18_WORLD.md` counters exactly (`FP.json` = `Fprov.json`).

## Options added

| Runner option | Field | Default | Effect |
|---|---|---|---|
| `--food-portions N` | `Unification.D18.MadeFoodPortions` | 1 (today) | A recipe output that is a processed food (a catalogue food that no forage place yields: cooked fish, meat) gives N portions per batch of inputs and labour. Generic: `Workstations.IsMadeFood` reads the catalogue. The brain's belief of a recipe's yield follows the physics (`CatalogueMeans.SetMadeFoodPortions`; `RecipeCost` is per portion). |
| `--lean-reserve N` | `HeuristicPolicy.LeanReserve` | 0 (off) | Lean foresight from the person's own experience. Once it remembers a forage place it saw or found bare (its memory's `Empty` mark, set only by its own percept or refusal), a food that keeps is worth making until it holds its hand reserve + N portions. Held portions count what it carries plus one per store where it saw such food lately. No calendar, no oracle. |
| `--surplus-offers 0\|1` | `HeuristicPolicy.SurplusOffers` | 0 | D18.3: a person carrying a surplus of a good it made (2+ of a made ware its plans do not need, or food that keeps beyond its hand reserve) wants an input of a recipe it knows for that good, and may offer the surplus for it. |
| `--trade-reach N` | `HeuristicPolicy.TradeReach` | 4 (today) | D18.3: how far, in edges, a person looks for a partner to offer to. |
| `--trade-value 0\|1` | `HeuristicPolicy.TradeValueByNeeds` | 0 | D18.3: a made good is valued in exchange by what it would relieve for the valuer (`GoodValue`, as when deciding to make it), not at the flat 100. |

D18.3 audit counters (always on; counters only, the hashes are unchanged) are written to the runner's `Social` block as `audit_*`:
- offer reasons, counted per decision: no want, no spare good, the spare good valued too close to the want, no partner within reach, partner too far, score too low, candidate made;
- answer reasons, counted per offer heard: refused (broken promise, distrust, no gain, no gain because the asked ware is needed by its own plan, cannot bring it), accepted, promised.

## Commands

```
dotnet build DotNet/God.Train -c Release
G="dotnet DotNet/God.Train/bin/Release/net10.0/god-train.dll heuristic --tribes 6 --needmask FFF --workers 8"
F="--forage-stock 10 --forage-regen 6 --lean-days 3 --lean-regen 250"
R="$F --provision 1 --food-portions 6 --lean-reserve 2"          # the recommended configuration
$G --seeds 900001-900008 --days 30 --json out/d18g/base.json                      # today's defaults
$G --seeds 900001-900008 --days 30 $F --provision 1 --json out/d18g/FP.json       # D18_WORLD proposal
$G --seeds 900001-900008 --days 30 $F --provision 1 --food-portions K [--lean-reserve 2] --json out/d18g/FPkK[lr2].json   # task 1, K = 2,3,4,6,8
$G --seeds 900001-900008 --days 30 $R [--surplus-offers 1 | --trade-reach 6 | --trade-value 1 | all three] --json out/d18g/R*.json  # task 2
$G --seeds 900001-900008 --days 30|60 $R [--know-every 3 | --gear-every 6] --json out/d18g/G30*.json / G60*.json  # task 3
$G --seeds 900001-900020 --days 120 [$R | --provision 1 --food-portions 6 --lean-reserve 2 | R with --forage-stock 12 --forage-regen 8] --json out/d18g/V120{R,def,P,R12}.json   # task 4
$G --seeds 900001-900005 --days 300 --workers 5 $R --json out/d18g/V300R.json
```

Two 8-seed arms ran at a time (16 cores). `C30know`, `V120P`, `V120R12` and `V300R` ran on a build of the `cff8340` runner (the per-founder conception tally, measurement only; the sim is that of `a73632c`). Table scripts: `out/d18g/t1.py` (food), `t2.py` (trade), `gate.py` (per-founder gate). Arms with the same seeds share their start, not their trajectories.

## Task 1: productive food chain (D15.4, D18.2)

### Where the work goes (measured)

A trace of every cooked-fish intention on 900001 (12 days, F + provision + 4 portions, `S2DEBUG=-1`) shows these steps for the Obtain-fish frame:
- 870 decisions to "look for a site" for a fisher's shelter;
- 96 labour on one;
- 111 to collect fish;
- 67 to take fish from a store.

Batches that reached the recipe took a median of 882 ticks from intention to cooking. Their active work was a median of about 595 ticks (gaps between decisions capped at 60 ticks; only 5 batches, so a small sample). Fish lies far from every hall (`D18_WORLD.md` geography), so walking dominates.

In the recommended arm, 1,951 collected fish spoiled in stores and 342 were cooked. Fish is carried to stores by the ordinary collection goal, and nobody cooks it before it spoils.

### Hunger relief per tick of work (estimate)

| Path | relief per unit of work | catalogue ticks | ticks incl. walking (estimate) | relief per tick before walking | incl. walking |
|---|---|---|---|---|---|
| Forage, mean of foods eaten under R (174 nutrition) | 174 | 45 | ~105 (45 + 10.0 edges x 6) | 3.9 | ~1.7 |
| Roots (200) | 200 | 45 | ~105 | 4.4 | ~1.9 |
| Cooked fish, 1 portion (today) | 400 | ~180 (fish 60 + log 60 + recipe 60) | ~595 (traced median) | 2.2 | ~0.7 |
| Cooked fish, 4 portions | 1,600 | ~180 | ~595 | 8.9 | ~2.7 |
| Cooked fish, 6 portions | 2,400 | ~180 | ~595 | 13.3 | ~4.0 |
| Cooked fish, 8 portions | 3,200 | ~180 | ~595 | 17.8 | ~5.4 |

The estimate uses:
- forage: 45 ticks at the place, plus the measured mean distance from home (10.0 edges under R) at the traced 6 ticks per edge, one way;
- cooking: the traced active work per batch.

With 4 or more portions, a batch out-feeds foraging per tick of total work. Today (1 portion) it gives about 0.4 of foraging. The estimate is not a measured per-person time budget; that is not done.

### Paired arms (30 days, 900001-900008, 6 x 12)

Column notes:
- **processed share**: processed food eaten / all food eaten;
- **stored eaten**: food eaten after passing through a store, in lean / ordinary days;
- **prod / non-prod**: adult founders with goods made > 0 / = 0, with their descendants and survival.

| Arm | alive | births | hunger | starv | deaths | cooked / meat made | processed eaten | processed share | stored eaten lean / ord | food in stores per seed-day | prod: n, desc, surv | non-prod: n, desc, surv |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| today's defaults | 1,544 | 993 | 232.7 | 2 | 25 | 178 / 129 | 302 | 0.33% | 0 / 302 | 0.1 | 181, 3.71, 0.99 | 395, 3.91, 0.99 |
| F + provision (FP) | 1,449 | 943 | 296.9 | 9 | 70 | 194 / 164 | 356 | 0.43% | 115 / 241 | 0.1 | 241, 3.42, 0.99 | 335, 3.74, 0.99 |
| FP + 2 portions | 1,408 | 920 | 299.9 | 19 | 88 | 442 / 248 | 669 | 0.81% | 225 / 444 | 0.5 | 227, 3.40, 0.98 | 349, 3.56, 0.96 |
| FP + 3 portions | 1,386 | 879 | 292.4 | 9 | 69 | 621 / 423 | 970 | 1.19% | 362 / 608 | 1.2 | 228, 3.09, 0.98 | 348, 3.57, 0.99 |
| FP + 4 portions | 1,417 | 911 | 289.5 | 11 | 70 | 1,112 / 556 | 1,517 | 1.86% | 540 / 977 | 3.5 | 230, 3.18, 0.98 | 346, 3.64, 0.99 |
| FP + 6 portions | 1,458 | 954 | 287.2 | 11 | 72 | 1,650 / 960 | 2,389 | 2.92% | 843 / 1,546 | 8.9 | 252, 3.33, 0.98 | 324, 3.98, 0.98 |
| FP + 8 portions | 1,415 | 910 | 279.6 | 10 | 71 | 2,584 / 1,472 | 3,478 | 4.31% | 1,178 / 2,300 | 15.3 | 256, 3.41, 0.96 | 320, 3.52, 0.97 |
| FP + lean reserve 2 | 1,436 | 936 | 302.5 | 15 | 76 | 262 / 114 | 374 | 0.45% | 124 / 250 | 0.0 | 226, 3.29, 1.00 | 350, 3.83, 0.98 |
| FP + 3 portions + lean reserve 2 | 1,447 | 944 | 293.2 | 12 | 73 | 798 / 459 | 1,172 | 1.42% | 429 / 743 | 1.5 | 251, 3.40, 0.98 | 325, 3.79, 0.99 |
| FP + 4 portions + lean reserve 2 | 1,450 | 929 | 286.0 | 6 | 55 | 1,416 / 688 | 1,960 | 2.41% | 691 / 1,269 | 5.0 | 254, 3.29, 1.00 | 322, 3.72, 0.99 |
| **R = FP + 6 portions + lean reserve 2** | **1,462** | **938** | **284.7** | **10** | **52** | **2,052 / 882** | **2,655** | **3.25%** | **918 / 1,737** | **9.4** | **246, 3.38, 1.00** | **330, 3.78, 0.97** |

Against FP, R gives:
- processed food eaten x7.5 (356 to 2,655; share 0.43% to 3.25%);
- stored food eaten on lean days x8 (115 to 918);
- food lying in stores 0.1 to 9.4 units per seed-day;
- all deaths 70 to 52;
- alive +0.9% and births -0.5%, which is within the run-to-run spread of these arms (1,386-1,462).

**The task-1 target is met mechanically and missed in outcome:**
- Met: a producer's food now yields more relief per tick of total work than foraging (estimate above), it keeps, and it is stored and eaten in the lean season.
- Missed: processed food stays a small share of eating (3-4%). Producers still have fewer descendants than non-producers in every arm (3.38 against 3.78 in R).

Why the share stays small (measured):
1. **Fish spoils in stores before anyone cooks it.** In R, 1,951 fish spoiled and 342 were cooked. Fish is collected far from the halls and carried to stores.
2. **The brain values a portion only when hungry, or below its reserve.** A Make candidate for food has value only while hunger > 250 or the hand reserve is short (or, with the lean reserve, the kept food is short). Foraging food is almost always in hand, so cooking stays a top-up.
3. **Walking dominates a batch** (median ~600 active ticks, mostly fetching fish from far nodes). Without the portion multiplier, cooking feeds less per tick than foraging.

## Task 2: specialisation audit (D18.3)

### Offer and answer reasons (30 days, 900001-900008)

| Counter | today's defaults | FP | R |
|---|---|---|---|
| decisions with no want (nothing its plans need that trade could supply, and not hungry with no food) | 1,956,601 | 1,682,725 | 1,709,013 |
| ... of which it carried a surplus of a made good | 118 | 740 | 18,790 |
| no spare good to give | 208,663 | 377,999 | 364,603 |
| spare good valued too close to the want | 1,738 | 3,952 | 3,210 |
| no trusted, awake, carrying partner within 4 edges | 63,172 | 110,843 | 114,950 |
| ... a partner was seen beyond 4 edges | 25,504 | 55,330 | 52,611 |
| offer score below the opportunity cost | 110,572 | 146,605 | 153,846 |
| **offer candidates** | **41,003** | **26,046** | **34,650** |
| ... giving a made good | 27,111 | 16,454 | 24,977 |
| ... the partner was seen carrying the wanted ware | 20,339 | 11,211 | 14,284 |
| **offers made (chosen and gestured)** | **233** | **82** | **80** |
| answers: accepted / promised | 69 / 1 | 16 / 0 | 10 / 0 |
| answers: refused, no gain | 35 | 23 | 7 |
| **answers: refused, the asked ware is needed by its own plan** | **180** | **98** | **123** |
| answers: refused, cannot bring it | 5 | 1 | 3 |
| answers: refused, distrust / broken promise | 0 / 0 | 0 / 0 | 0 / 0 |
| exchanges observed | 28 | 7 | 9 |

Answers are counted per decision while the offer waits, so an offer can be counted more than once.

### Blockers found (generic, ranked by size)

1. **No want.** At 1.7-2.0 million of about 2.4 million decisions, the person wants nothing that trade could supply. Every raw is collectable and every food is foragable by anyone, with no skill or tool gate. A person's plans therefore obtain each input themselves, and a specialist's product has no buyer who needs it.
2. **Offers lose the choice.** 26-41 thousand decisions had an offer candidate, but only 80-233 offers were made. The offer score, (want - give) / 3 + reciprocity / 10 + sociability / 10 + 150 if the partner shows the ware, minus the full opportunity cost, is below the person's other intentions almost always.
3. **The asked ware is needed by its carrier.** Partners are chosen among people seen carrying the wanted ware. They mostly carry it for their own plan, so 55-80% of answers refuse because the receiver's plan needs it (`StackNeeds`, +400 to its value).
4. **A made good is worth a flat 100 to the other party** (+150 if it used one as a tool), unless the good is food. So a producer's goods buy little.
5. **Trust, distance and carry are not binding:**
   - no refusal for distrust or broken promises;
   - partners beyond 4 edges are about a third of the no-partner cases;
   - a spare good existed at most decisions with a want.

Is a producer's surplus ever offered?
- 58-72% of offer candidates give a made good (the giver's least valued carried ware).
- Surplus without a want rose from 118 decisions to 18,790 with portions: the cook holds portions and wants nothing for them.

### Fix options (each behind an option, default off) on R

| Arm | alive | births | deaths | offers made | accepted | refused (needed / no gain) | exchanges | hand-overs between / within birth tribes | food hand-overs | specialisation: mean top share (productive) |
|---|---|---|---|---|---|---|---|---|---|---|
| R | 1,462 | 938 | 52 | 80 | 9 | 123 / 7 | 9 | 2 / 17 | 8 | 0.788 (0.751) |
| R + surplus offers | 1,440 | 932 | 68 | 80 | 5 | 155 / 14 | 5 | 7 / 7 | 7 | 0.790 (0.745) |
| R + trade reach 6 | 1,398 | 915 | 93 | 72 | 6 | 76 / 16 | 6 | 9 / 5 | 3 | 0.788 (0.750) |
| R + trade value by needs | 1,444 | 915 | 47 | 85 | 11 | 135 / 9 | 10 | 2 / 20 | 10 | 0.786 (0.752) |
| R + all three | 1,455 | 951 | 72 | 76 | 6 | 128 / 9 | 6 | 8 / 6 | 3 | 0.794 (0.756) |
| today's defaults (for scale) | 1,544 | 993 | 25 | 233 | 30 | 180 / 35 | 28 | 16 / 46 | 18 | 0.762 (0.782) |

The specialisation index is the mean share of each person's top work activity over the first 40-day window (persons with 10+ work acts); "productive" counts persons who made goods.

**No option measurably raises exchange or specialisation.** Exchanges stay at 5-10 per 8 seeds, within noise of R. The fixes open the paths they target:
- surplus offers: 6,524 surplus-offer candidates;
- trade reach 6: partner-too-far 52,611 to 19,041.

But blockers 1-3 decide the outcome. None of the three options is recommended. They stay as options with today's defaults.

The structural reason, beyond the brain, is that the world gives no specialist an advantage that another person cannot get by doing the work itself:
- no tool or skill gates a collection or recipe;
- practice speeds only the person's own work;
- inputs lie everywhere.

So exchange can only save walking, and the walking saved is smaller than an offer's opportunity cost. This is an owner question (below), not a brain defect.

## Task 3: D18 gate (paired 6 x 12, 900001-900008)

The gate asks: in the recommended configuration R, do productive founders out-survive AND out-reproduce pure foragers on most seeds?

Columns:
- **out-survive**: treated survival >= untreated;
- **out-reproduce**: treated mean descendants (through either parent) > untreated.

### 30 days

Knowledge 1 in 3 (`$R --know-every 3`; treated = adult founders who know the recipes at the start):

| seed | treated n | surv | desc | children | made | untreated n | surv | desc | children | made | out-survive | out-reproduce |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 900001 | 24 | 1.00 | 2.33 | 1.71 | 8.62 | 48 | 0.98 | 3.00 | 2.44 | 0.02 | yes | no |
| 900002 | 24 | 1.00 | 3.21 | 2.67 | 3.33 | 48 | 1.00 | 4.08 | 3.23 | 1.02 | yes | no |
| 900003 | 24 | 0.96 | 3.50 | 2.12 | 10.38 | 48 | 1.00 | 3.92 | 2.94 | 2.50 | no | no |
| 900004 | 24 | 1.00 | 3.71 | 2.96 | 9.83 | 48 | 1.00 | 4.00 | 2.98 | 1.46 | yes | no |
| 900005 | 24 | 0.96 | 4.12 | 2.92 | 15.79 | 48 | 1.00 | 3.06 | 2.31 | 0.85 | no | yes |
| 900006 | 24 | 1.00 | 3.58 | 2.79 | 16.42 | 48 | 1.00 | 3.54 | 2.77 | 0.65 | yes | yes |
| 900007 | 24 | 1.00 | 3.25 | 2.62 | 4.46 | 48 | 1.00 | 3.79 | 2.88 | 0.90 | yes | no |
| 900008 | 24 | 1.00 | 3.62 | 2.75 | 6.96 | 48 | 0.96 | 4.54 | 3.54 | 1.25 | yes | no |
| all | 192 | 0.99 | 3.42 | 2.57 | 9.47 | 384 | 0.99 | 3.74 | 2.89 | 1.08 | **both on 1/8** | |

Gear 1 in 6 (`$R --gear-every 6`; Spear and StoneHammer):

| seed | treated n | surv | desc | children | made | untreated n | surv | desc | children | made | out-survive | out-reproduce |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 900001 | 12 | 1.00 | 2.17 | 1.83 | 4.50 | 60 | 0.97 | 2.98 | 2.33 | 8.63 | yes | no |
| 900002 | 12 | 1.00 | 3.50 | 2.50 | 0.83 | 60 | 1.00 | 3.95 | 2.98 | 4.68 | yes | no |
| 900003 | 12 | 1.00 | 3.50 | 2.25 | 15.33 | 60 | 0.98 | 3.78 | 2.85 | 6.40 | yes | no |
| 900004 | 12 | 1.00 | 2.92 | 2.08 | 5.83 | 60 | 1.00 | 3.27 | 2.42 | 7.42 | yes | no |
| 900005 | 12 | 1.00 | 2.83 | 2.58 | 6.92 | 60 | 1.00 | 3.62 | 2.77 | 8.90 | yes | no |
| 900006 | 12 | 1.00 | 3.08 | 2.00 | 9.17 | 60 | 1.00 | 3.37 | 2.48 | 7.98 | yes | no |
| 900007 | 12 | 1.00 | 3.58 | 2.50 | 5.33 | 60 | 1.00 | 4.12 | 2.92 | 6.82 | yes | no |
| 900008 | 12 | 0.92 | 3.75 | 3.00 | 4.58 | 60 | 0.85 | 3.40 | 2.67 | 4.70 | yes | yes |
| all | 96 | 0.99 | 3.17 | 2.34 | 6.56 | 480 | 0.97 | 3.56 | 2.68 | 6.94 | **both on 1/8** | |

Producers (goods made > 0) against non-producers, R baseline arm (no treatment):

| seed | prod n | surv | desc | children | made | non-prod n | surv | desc | children | out-survive | out-reproduce |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 900001 | 33 | 1.00 | 2.64 | 2.24 | 15.09 | 39 | 0.95 | 2.97 | 2.49 | yes | no |
| 900002 | 28 | 1.00 | 3.21 | 2.50 | 5.86 | 44 | 0.98 | 4.05 | 2.93 | yes | no |
| 900003 | 22 | 1.00 | 3.23 | 2.36 | 24.36 | 50 | 0.98 | 4.30 | 3.24 | yes | no |
| 900004 | 35 | 1.00 | 3.31 | 2.46 | 17.80 | 37 | 0.97 | 3.57 | 2.70 | yes | no |
| 900005 | 31 | 0.97 | 3.10 | 2.29 | 12.58 | 41 | 0.95 | 3.51 | 2.51 | yes | no |
| 900006 | 40 | 1.00 | 4.22 | 3.00 | 14.60 | 32 | 0.94 | 3.59 | 2.69 | yes | yes |
| 900007 | 25 | 1.00 | 3.56 | 2.68 | 17.88 | 47 | 1.00 | 3.68 | 2.87 | yes | no |
| 900008 | 32 | 1.00 | 3.56 | 2.59 | 12.94 | 40 | 1.00 | 4.35 | 3.48 | yes | no |
| all | 246 | 1.00 | 3.38 | 2.53 | 14.86 | 330 | 0.97 | 3.78 | 2.88 | **both on 1/8** | |

For comparison, today's defaults (no D18 options) give producers against non-producers both on 2/8 seeds: 3.71 against 3.91 descendants, 0.99 against 0.99 survival.

### 60 days

Summary per arm:

| Arm (60 d) | alive | births | starv | deaths | processed share | treated: n, surv, desc, children, made | untreated: n, surv, desc, children, made | seeds with both |
|---|---|---|---|---|---|---|---|---|
| R: producers against non-producers | 1,715 | 1,922 | 397 | 783 | 2.90% | 344, 0.46, 8.52, 3.56, 20.1 | 232, 0.51, 9.69, 4.06, 0 | 1/8 |
| R + knowledge 1 in 3 | 1,699 | 1,892 | 363 | 769 | 2.02% | 192, 0.46, 7.82, 3.45, 17.1 | 384, 0.60, 9.22, 3.90, 2.6 | 0/8 |
| R + gear 1 in 6 | 1,725 | 1,862 | 354 | 713 | 2.83% | 96, 0.48, 8.23, 3.20, 10.6 | 480, 0.50, 9.05, 3.73, 11.8 | 2/8 |

Per seed, knowledge 1 in 3 (treated against untreated; survival includes deaths of old age):

| seed | treated surv / desc | untreated surv / desc | out-survive | out-reproduce |
|---|---|---|---|---|
| 900001 | 0.46 / 7.04 | 0.75 / 7.75 | no | no |
| 900002 | 0.58 / 7.00 | 0.56 / 10.21 | yes | no |
| 900003 | 0.71 / 8.17 | 0.62 / 9.48 | yes | no |
| 900004 | 0.29 / 7.92 | 0.50 / 9.58 | no | no |
| 900005 | 0.42 / 8.08 | 0.65 / 7.60 | no | yes |
| 900006 | 0.29 / 7.38 | 0.62 / 8.81 | no | no |
| 900007 | 0.50 / 8.08 | 0.60 / 9.83 | no | no |
| 900008 | 0.46 / 8.88 | 0.50 / 10.46 | no | no |

Per seed, gear 1 in 6:

| seed | treated surv / desc | untreated surv / desc | out-survive | out-reproduce |
|---|---|---|---|---|
| 900001 | 0.50 / 5.08 | 0.55 / 8.52 | no | no |
| 900002 | 0.42 / 8.58 | 0.48 / 9.70 | no | no |
| 900003 | 0.50 / 11.75 | 0.50 / 10.40 | yes | yes |
| 900004 | 0.33 / 5.00 | 0.48 / 7.42 | no | no |
| 900005 | 0.67 / 8.58 | 0.55 / 9.47 | yes | no |
| 900006 | 0.58 / 10.25 | 0.43 / 8.57 | yes | yes |
| 900007 | 0.33 / 8.42 | 0.58 / 9.53 | no | no |
| 900008 | 0.50 / 8.17 | 0.45 / 8.82 | yes | no |

Per seed, producers against non-producers in R:

| seed | prod surv / desc | non-prod surv / desc | out-survive | out-reproduce |
|---|---|---|---|---|
| 900001 | 0.45 / 6.21 | 0.53 / 8.73 | no | no |
| 900002 | 0.53 / 8.07 | 0.31 / 10.59 | yes | no |
| 900003 | 0.53 / 9.67 | 0.56 / 9.42 | no | yes |
| 900004 | 0.35 / 8.82 | 0.52 / 8.30 | no | yes |
| 900005 | 0.50 / 9.74 | 0.40 / 8.80 | yes | yes |
| 900006 | 0.35 / 8.10 | 0.57 / 9.33 | no | no |
| 900007 | 0.56 / 9.87 | 0.61 / 11.24 | no | no |
| 900008 | 0.43 / 8.02 | 0.60 / 10.57 | no | no |

**Gate not met.** Productive founders do not out-survive and out-reproduce pure foragers on most seeds:
- 30 days: 1/8 in every arm;
- 60 days: 0-2/8.

Between days 30 and 60 under F the population levels off at about 190-260 per world, with 354-397 starvation deaths per 8 seeds. In that famine, founders who know recipes survive less than those who do not (0.46 against 0.60).

### Why treated founders have fewer children (measured, 30 days)

The runner records, for each fertile founder woman on each day, the first unmet condition of the conception rule (`UnifiedLife.Conceive`). It is written to the per-founder rows as `conception_days`.

This is runner observation only. Rerunning `$R --know-every 3` with it gives the same 8 final hashes as `G30know` (`C30know.json`).

| Founder women (R + knowledge 1 in 3) | n | children | fertile days | no mate close the day before | different buildings at night | nursing | ready (the daily chance decides) |
|---|---|---|---|---|---|---|---|
| know recipes | 109 | 2.50 | 2,561 | **41.9%** | 23.8% | 22.6% | **8.8%** |
| do not | 199 | 2.72 | 4,519 | 36.8% | 21.7% | 26.9% | 11.8% |
| producers (any goods made) | 60 | 2.53 | 1,398 | 38.8% | **27.0%** | 21.1% | 10.2% |
| non-producers | 248 | 2.67 | 5,682 | 38.6% | 21.4% | 26.4% | 10.9% |

Conception needs:
- enough time near the mate on the previous day (`PairCloseTicks`);
- the same building at night;
- both fed and rested.

Women who know recipes fail the closeness condition more often (41.9% against 36.8% of fertile days) and are ready on fewer days (8.8% against 11.8%). Producers more often sleep in a different building from their mate (27.0% against 21.4%).

Making happens at stations away from the mate and the shared dwelling. The time spent making is time taken from pairing. The biology rewards presence, not production. Nothing in the chain turns a producer's goods into more conception or infant survival.

## Task 4: validation (120 days, held-out 900001-900020, 6 x 12, mask 0xFFF)

Arms:
- today's defaults;
- **P** = `--provision 1 --food-portions 6 --lean-reserve 2` on today's infinite world. The lean reserve is inert without bare places.
- **R** = F + P, the D18_WORLD world with the food chain;
- **R12** = R with the milder world `--forage-stock 12 --forage-regen 8`.

Gates follow S7/E1. S5 is pooled per R103: each mechanism is counted on the seeds where it occurred, and the mechanism gate needs at least 5 seeds per mechanism.

| | today's defaults | P | R | R12 |
|---|---|---|---|---|
| S3 seeds | 20 | 20 | 20 | 20 |
| S4 seeds | 20 | 20 | 18 | 20 |
| S5 per-seed (reported per R103) | 5 | 0 | 0 | 0 |
| S5 pooled, seeds with: disputes without strike / retaliations / kin defences / collective defence / strikes after day 10 | 14 / 8 / 5 / 6 / 9 | 16 / 2 / 0 / 0 / 7 | 15 / 0 / 0 / 0 / 2 | 16 / 0 / 0 / 0 / 1 |
| S5 pooled met (all >= 5 seeds) | yes | no (peace) | no (peace) | no (peace) |
| wound share of deaths | 0.2% | 0.0% | 0.0% | 0.0% |
| S6 settlement criterion (new settlement occupied last night) | 20 | 19 | 20 | 20 |
| R98 kept (d120 >= 85% of d60) | 20 | 20 | **15** | **13** |
| mean alive d60 / d120 | 351 / 549 | 343 / 546 | **213 / 200** | **270 / 250** |
| births | 16,756 | 16,695 | 9,033 | 10,784 |
| max generation, mean (max) | 7.05 (8) | 7.15 (8) | 6.80 (7) | 6.80 (8) |
| deaths: old age / thirst / starvation / exposure / childbirth / wound | 5,222 / 1,145 / 422 / 242 / 103 / 12 | 5,079 / 1,221 / 497 / 236 / 107 / 2 | 3,302 / 1,254 / **1,623** / 209 / 54 / 0 | 3,970 / 1,570 / **1,375** / 203 / 58 / 0 |
| goods made / used | 10,316 / 32,095 | 37,202 / 82,082 | 39,846 / 81,646 | 42,902 / 94,275 |
| processed food eaten (share of food eaten) | 3,048 (0.14%) | 26,325 (1.20%) | 32,447 (2.67%) | 34,380 (2.37%) |
| stored food eaten, lean / ordinary days | 0 / 3,048 | 0 / 26,476 | 10,832 / 21,623 | 11,004 / 23,411 |
| exchanges observed | 953 | 768 | 93 | 186 |
| acquired lots: ordinary / unfamiliar / coercive | 38,213 / 19,462 / 8,086 | 54,629 / 31,573 / 15,310 | 58,846 / 29,036 / 11,788 | 61,468 / 32,549 / 13,633 |

The defaults arm reproduces the E1 slice 2 gate run:
- d60 / d120 alive 351 / 549 (E1: 352 / 547);
- births 16,756 (16,731);
- S5 per seed 5.

**Founders at 120 days.** Every adult founder has died of old age by day 120 in all arms, so survival does not separate them.

| Arm | producers: n, descendants, children | non-producers: n, descendants, children | seeds where producers have more descendants |
|---|---|---|---|
| today's defaults | 636, 45.1, 3.97 | 804, 55.7, 4.36 | 7/20 |
| P | 710, 43.1, 3.76 | 730, 58.8, 4.43 | 3/20 |
| R | 848, 24.2, 3.57 | 592, 27.7, 4.00 | 7/20 |

**300 days, R, 900001-900005** (`out/d18g/V300R.json`, built from `cff8340`'s runner; the sim is identical to `a73632c`):
- all 5 seeds persist;
- alive at day 300 is 161-204 per seed (204 / 161 / 183 / 201 / 184);
- the population stays flat at about 160-245 from day 50 on;
- max generation 14-15;
- 5,256 births; starvation 640, thirst 821, old age 3,052;
- processed food 1.7% of food eaten (13,139 of 779,812);
- 35 exchanges.

Findings:
- **F (and the milder R12) caps the population.** At d120 there are 200 alive in R and 250 in R12, against 549, with starvation x3-4. R98 is lost on 5-7 seeds. The cap holds flat to day 300.
- **The food options alone (P) are population-neutral on today's world** (546 against 549 at d120, R98 20/20). They raise processed food eaten x8.6 and goods made x3.6. Exchanges fall from 953 to 768.
- **Under scarcity exchange almost stops** (93 and 186 against 953), and conflict mechanisms fall below the pooled S5 bar. The S5 pooled gate is met only by today's defaults.

## Recommended configuration (owner decision; defaults NOT changed)

Nothing here closes the D18 chain. The gate is not met in any configuration. The options do what they say mechanically, and they are kept with today's defaults.

**Candidate for the unified default: P = `--provision 1 --food-portions 6 --lean-reserve 2` on today's world.** (`HeuristicPolicy.Provision` on, `D18.MadeFoodPortions` 6, `HeuristicPolicy.LeanReserve` 2.)

Why:
- it is the only tested configuration that keeps every population gate of today's defaults at 120 days: alive 546 against 549, R98 20/20, S3 / S4 / S6-settlement 20 / 20 / 19;
- it makes processed food a real (if small) part of eating: 1.2% against 0.14%, with goods made x3.6;
- per tick of work, a cooked batch then out-feeds foraging (estimate in task 1).

Its costs:
- the pooled S5 gate is lost (peace: retaliations on 2 seeds, kin defence on 0);
- exchanges fall 953 to 768.

**Scarcity variant: R = F + P.** Use it only if the owner wants D15.2 scarcity now. It is the only configuration where stored food carries people through lean days (10,832 portions eaten from stores on lean days). It costs:
- 64% of the d120 population;
- R98 on 5 of 20 seeds;
- starvation x3.8.

It should not become the default without a production chain that raises the carrying capacity. The measured blockers are spoiling fish, cooking only as a top-up, and production competing with pairing.

Not recommended: `--surplus-offers`, `--trade-reach`, `--trade-value`. No measurable effect on exchange or specialisation.

## Owner questions (with the defaults kept until decided)

1. **Should the food chain become unified physics?**
   - The options: `D18.MadeFoodPortions` 6 (default 1) and `HeuristicPolicy.LeanReserve` 2 (default 0), with F and provisioning as in `D18_WORLD.md`.
   - Alternatively, the catalogue's recipe outputs could carry the portions themselves (cooked fish x6, meat x6). The world would be the same, but it would be a catalogue edit.
   - Default: off.
2. **Fish spoils before it is cooked** (1,951 spoiled against 342 cooked in R). Should the catalogue gain a keeping form of raw fish, or a cooking station near fishing shelters? Or should the collection goal stop carrying spoiling raw food to stores nobody cooks from?
   - Default: unchanged. This is a catalogue and design decision.
3. **Specialisation has no physical basis.** Every raw is collectable and every food is foragable by anyone; no tool or skill gates a collection or recipe; practice speeds only the person's own work. So exchange can only save walking, which is less than an offer's opportunity cost.
   - Should some collections need a tool, as fishing needs a spear or net? Or should practice raise the yield of the same work, so that a practised maker's goods are worth asking for?
   - Default: unchanged. The trade options `--surplus-offers`, `--trade-reach` and `--trade-value` stay off.
4. **Production competes with reproduction.** Conception rewards time near the mate and a shared roof. Time spent making at stations reduces both. The gate as worded ("productive founders out-reproduce foragers") therefore fails by the biology, not by a brain or trade defect.
   - Should production feed into reproduction physically, for example infant survival or fertility rising with stored food or with housing quality (D15.3)?
   - Or should the gate accept, per D16.4, that a producing life and a pairing life trade off?
   - Default: no change. The gate is recorded as not met.
5. **F caps the population.** At 60 days it holds about 190-260 per world, with about 50 starvation deaths per seed.
   - Is that the intended scarcity, or should regrowth be higher (stock 12, regen 8 binds less: `D18_WORLD.md`)?
   - Default: the `D18_WORLD.md` proposal F, still an option.

## Not done

- **The gate is not met.** Productive founders do not out-survive and out-reproduce foragers on most seeds:
  - 30 days: 1/8 in each arm;
  - 60 days: 0-2/8;
  - 120 days: 3-7/20 on descendants.
  The measured mechanism is the conception rule (time near the mate, same roof). Changing it is an owner decision, so it is not changed here.
- **No generic trade fix moved exchange.** The blockers are recorded with counts (no want, offers losing the choice, the asked ware needed by its carrier). The structural one, that no specialist advantage exists, is an owner question.
- The relief per tick of work for the cooking chain is an estimate from a 5-batch trace plus catalogue ticks, not a per-person time budget.
- The conception-condition diagnostic covers founder women only, over 30 days.
- 300 days was run for R only, not for P or the defaults.
- No viewer check.
- Checklist items not ticked; the lead decides.
