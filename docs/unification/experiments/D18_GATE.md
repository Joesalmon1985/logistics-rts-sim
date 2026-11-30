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

## Prosperity to children (30 Nov 2026, later run)

This section asks why the chain prosperity -> children does not close, measures each link per founder, and tests three generic brain options. Each option is off by default. All evidence is mechanical/reference evidence from the scripted heuristic brain, never learned or emergent. Raw JSON is local only (`out/d18k/`, gitignored).

Configurations (6 tribes x 12, mask 0xFFF, seeds 900001-900008):
- **P** = `--provision 1 --food-portions 6 --lean-reserve 2` (today's infinite forage);
- **R** = P plus `--forage-stock 10 --forage-regen 6 --lean-days 3 --lean-regen 250` (the D18_WORLD finite world; the same arm as `R` above).

"Producers" are adult founders who made at least one good (`goods_made > 0`). This grouping follows the founder's own behaviour, so it is not a randomised treatment. "Knowledge 1 in 3" (`--know-every 3`) is the randomised arm.

### Commits

- `6a6c073`: runner-side observer `KinObserver` (measurement only).
  - It follows food lots (who crafted them, whether they passed through a store, who carries them) to every meal a child of the run eats.
  - Once a night it records where each adult founder sleeps relative to its mate, and its goal on nights apart. The mate is the other parent of its latest child; failing that, the man of a woman's conception tally, or a woman whose tally names a man.
  - Founder rows gain `mate_nights`, `fed_own_children` and `children_outcome`; the run gains `Kin.counts`.
  - R 30 d gives the same 8 hashes as `out/d18g/FPk6lr2.json`.
- `b502935`: brain option `--mate-home N` (`HeuristicPolicy.MateHome`, 0 = off).
- `d4444dd`: brain options `--kin-food 0|1` (`HeuristicPolicy.KinFood`) and `--survival-first N` (`HeuristicPolicy.SurvivalFirst`, permille, 0 = off); founder rows gain `died_day` and `cause`.
- The last commit (with this section) adds the founder `death_note` (its goal at death and the time since it last drank). It is observer only: P 60 d gives the same 8 hashes with and without it.

Each default run is byte-identical. `D18_DefaultSpec_ReproducesThePinnedHash` (`6e77f230fca02912`) passes after every commit, and the P and R 60-day arms rerun on the later runner give the same 8 hashes as before (`P60c` = `P60`, `R60c` = `G60R`).

### Options added (default off)

| Runner option | Field | Default | Effect |
|---|---|---|---|
| `--mate-home N` | `HeuristicPolicy.MateHome` (+ `MateHomeDays` 3) | 0 (off) | At night, a person with company (the S3 bond: the most familiar adult of the other sex) walks up to N edges to sleep in the building where it last saw that person lying, within 3 days. This applies when no roof is near the place where it last saw that person. At dusk, out of sight of its company, the company intention may take it back there. The person uses its own sight only; nobody is assigned a home. |
| `--kin-food 0\|1` | `HeuristicPolicy.KinFood` | 0 (off) | When caring for an infant, a person may fetch food it saw in a store, or make food that has a feed row, as well as forage. With its own infant in its care, it keeps one more portion in hand. |
| `--survival-first N` | `HeuristicPolicy.SurvivalFirst` | 0 (off) | Making goods and upgrading (with their commitment and persistence bonuses) rank below thirst or hunger projected at N permille or more. The work keeps its stack. |

### Commands

```
dotnet build DotNet/God.Train -c Release
G="dotnet DotNet/God.Train/bin/Release/net10.0/god-train.dll heuristic --tribes 6 --needmask FFF --workers 8 --seeds 900001-900008"
P="--provision 1 --food-portions 6 --lean-reserve 2"
F="--forage-stock 10 --forage-regen 6 --lean-days 3 --lean-regen 250"
$G --days 30|60 $P [--mate-home 30] [--kin-food 1] [--survival-first 500|600|750] --json out/d18k/P30*.json / P60*.json
$G --days 30|60 $F $P [--know-every 3] [--mate-home 30|60] [--kin-food 1] [--survival-first 500|600|750] --json out/d18k/R30*.json / R60*.json
```

Two to four arms ran at a time (`--workers 4` or `8`, 16 cores).

Table scripts (local):
- `out/d18k/kin.py`: the links;
- `sumtab.py`: arm summary and gate;
- `gate.py`: per seed (as `out/d18g`);
- `sex.py`: by sex;
- `fcause.py`: founder deaths.

### Task 1: the chain, link by link (no option; P and R)

**Where producers sleep relative to their mate** (adult founders, nights with a living mate):

| arm | group | n | nights | same building | different building (near <= 6 / far) | self outside | mate outside | both outside |
|---|---|---|---|---|---|---|---|---|
| P 30 d | producers | 205 | 5,036 | **18.3%** | 44.4% (10.1 / 34.2) | 16.1% | 15.9% | 5.4% |
| P 30 d | non-producers | 371 | 8,803 | **20.9%** | 46.0% (13.9 / 32.1) | 14.7% | 14.2% | 4.2% |
| R 30 d | producers | 246 | 6,084 | **15.0%** | 45.6% (6.6 / 39.0) | 15.9% | 17.4% | 6.0% |
| R 30 d | non-producers | 330 | 8,030 | **20.0%** | 45.9% (7.2 / 38.7) | 15.0% | 14.6% | 4.5% |
| P 60 d | producers | 263 | 12,891 | 12.8% | 42.8% | 17.7% | 18.0% | 8.7% |
| P 60 d | non-producers | 313 | 16,002 | 15.3% | 41.7% | 18.0% | 16.8% | 8.2% |
| R 60 d | producers | 344 | 16,557 | 11.2% | 43.6% | 18.4% | 18.6% | 8.3% |
| R 60 d | non-producers | 232 | 11,140 | 14.3% | 45.6% | 17.1% | 16.2% | 6.7% |

Goals of founders on nights apart from their mate (shares of apart nights; "Relieve/Make" means relieving a need, usually sleep, with a Make intention held on its stack):

| arm | producers | non-producers |
|---|---|---|
| P 30 d | **Relieve/Make 68.3%**, Relieve/House 13.0%, Relieve/Found 9.1%, Relieve 7.2% | Relieve/House 46.2%, Relieve/Found 23.6%, Relieve 23.1%, Relieve/Make 4.8% |
| R 30 d | **Relieve/Make 73.0%**, Relieve/House 11.2%, Relieve 7.9%, Relieve/Found 5.9% | Relieve/House 40.1%, Relieve 29.9%, Relieve/Found 17.1%, Relieve/Make 11.3% |
| R 60 d | **Relieve/Make 70.3%**, Relieve/House 12.3%, Relieve/Found 8.8% | Relieve/House 40.1%, Relieve/Found 28.2%, Relieve 17.7%, Relieve/Make 12.9% |

**Fertile days lost per conception condition** (founder women; first unmet condition per fertile, unpregnant day):

| arm | group | n | children | fertile days | no mate close | different buildings | outside (she/he/both) | nursing | not fed/rested | ready |
|---|---|---|---|---|---|---|---|---|---|---|
| P 30 d | producers | 99 | 2.76 | 2,219 | 32.1% | **28.8%** | 0.9/1.0/0.1% | 24.9% | 0.7% | 11.2% |
| P 30 d | non-producers | 209 | 2.69 | 4,757 | 37.9% | **22.3%** | 0.9/0.6/0.2% | 24.0% | 0.1% | 13.9% |
| R 30 d | producers | 126 | 2.47 | 2,936 | 37.3% | **26.5%** | 1.3/1.2/0.3% | 23.2% | 1.0% | 9.2% |
| R 30 d | non-producers | 182 | 2.64 | 4,182 | 40.1% | **20.3%** | 1.3/0.8/0.2% | 25.3% | 0.5% | 11.4% |
| P 60 d | producers | 125 | 3.57 | 3,585 | 32.4% | 29.7% | 1.6/1.1/0.1% | 22.6% | 0.8% | 11.5% |
| P 60 d | non-producers | 183 | 3.66 | 5,261 | 36.0% | 25.3% | 1.0/0.7/0.2% | 22.9% | 0.3% | 13.6% |

**The gap is among the men** (children and descendants per adult founder, survival to the end):

| arm | women producers | women non-producers | men producers | men non-producers |
|---|---|---|---|---|
| P 30 d: n, children, desc, surv | 99, 2.76, 3.70, 0.95 | 209, 2.69, 3.66, 0.98 | 106, **2.78**, 3.84, 0.97 | 162, **3.06**, 4.37, 1.00 |
| R 30 d | 126, 2.47, 3.32, 1.00 | 182, 2.64, 3.41, 0.97 | 120, **2.60**, 3.45, 0.99 | 148, **3.18**, 4.24, 0.98 |
| P 60 d | 125, 3.57, 11.01, 0.61 | 183, 3.66, 12.60, 0.66 | 138, **4.07**, 12.09, **0.52** | 130, **5.11**, 15.40, **0.72** |
| R 60 d | 179, 3.37, 8.32, 0.45 | 129, 3.33, 8.22, 0.47 | 165, **3.76**, 8.74, 0.47 | 103, **4.99**, 11.51, 0.56 |

Producer women have about as many children as other women. Producer men father fewer:
- P 60 d: 4.07 against 5.11;
- R 60 d: 3.76 against 4.99.

The conception rule credits the man who was nearest the woman on the previous day, and that man must have slept under the same roof. A man away at a station loses paternity to men who stayed near the dwelling. A woman away at a station still conceives with whoever is near her at night.

**Founder deaths by cause** (60 d):

| arm | group | n | died | old age | thirst | starvation | other |
|---|---|---|---|---|---|---|---|
| P | producers | 263 | 115 | 43 | **54** | 15 | 3 |
| P | non-producers | 313 | 99 | 77 | **11** | 9 | 2 |
| R | producers | 344 | 187 | 47 | 18 | **119** | 3 |
| R | non-producers | 232 | 113 | 48 | 1 | **60** | 4 |

Under P, 54 producer founders die of thirst against 11 non-producers. Of those 54, 45 died while relieving a need with a Make intention held on their stack. 39 of the 54 had last drunk more than 2 days before (`death_note`, P 60 d). Under R, producers starve more often: 119 of 344, against 60 of 232. This is the survival half of the gate: producers die younger, of thirst and hunger, not old age.

**Children: outcomes, meals, feeding by parents** (children of founders; all children of the run for meals):

| arm | founder group | children | died as infant | died as child | reached adulthood | causes |
|---|---|---|---|---|---|---|
| P 30 d | producers | 568 | 13 (2.3%) | 8 (1.4%) | 349 (61.4%) | thirst 20, childbirth 1 |
| P 30 d | non-producers | 1,058 | 8 (0.8%) | 9 (0.9%) | 643 (60.8%) | thirst 11, childbirth 6 |
| R 30 d | producers | 623 | 26 (4.2%) | 6 (1.0%) | 391 (62.8%) | thirst 24, exposure 4, childbirth 4 |
| R 30 d | non-producers | 951 | 23 (2.4%) | 4 (0.4%) | 581 (61.1%) | thirst 20, exposure 5, childbirth 2 |
| P 60 d | producers | 1,008 | 19 (1.9%) | 21 (2.1%) | 810 (80.4%) | thirst 35, exposure 3, childbirth 2 |
| P 60 d | non-producers | 1,334 | 10 (0.7%) | 12 (0.9%) | 1,199 (89.9%) | thirst 13, childbirth 8, exposure 1 |
| R 60 d | producers | 1,225 | 98 (8.0%) | 41 (3.3%) | 830 (67.8%) | thirst 112, exposure 17, starvation 5, childbirth 5 |
| R 60 d | non-producers | 943 | 66 (7.0%) | 9 (1.0%) | 676 (71.7%) | thirst 63, exposure 7, starvation 3, childbirth 2 |

Children of producers die more often, almost all of thirst as infants. An infant drinks only through the food it is fed (`UnifiedLife.Fed`). Of the infant thirst deaths (R + mate-home 60 d, `Family.thirst_infant_*`):
- 273 of 275 were held by someone;
- 127 had never been fed.

Meals of children (every child of the run, 60 d):

| arm | parents | children | meals per child | eaten by itself | fed by mother / father / other | forage | made by a parent | made by others | from a store |
|---|---|---|---|---|---|---|---|---|---|
| P | a producer parent | 964 | 31.4 | 99.4% | 0.4 / 0.0 / 0.2% | 97.6% | 0.5% | 1.9% | 0.6% |
| P | no producer parent | 1,583 | 32.4 | 99.9% | 0.0 / 0.0 / 0.0% | 99.9% | 0 | 0.1% | 0.0% |
| R | a producer parent | 974 | 26.6 | 99.3% | 0.4 / 0.0 / 0.2% | 97.3% | 0.6% | 2.1% | 1.0% |
| R | no producer parent | 948 | 24.5 | 99.9% | 0.1 / 0.0 / 0.1% | 99.6% | 0 | 0.4% | 0.1% |

Feeds of own children by parents over 60 days (all 8 seeds):

| arm | by producer parents | by non-producer parents |
|---|---|---|
| P | 116 | 29 |
| R | 114 | 27 |

The made food that reaches a producer's own children is a fraction of a percent of their meals (made by a parent 0.5-0.6%). Children feed themselves on forage once they walk. Feeding of infants by parents is rare: 0.4% of child meals, about 14 feeds per seed in 60 days.

**What blocks the chain (measured):**
1. **Work keeps producers away at night.** Producers sleep in the same building as their mate on 15.0-18.3% of nights, against 20.0-20.9% for non-producers (30 d). About 70% of their nights apart are spent sleeping with a Make intention held. The S3 rule of sleeping beside one's company looks only within 10 edges of where the company was last seen, and only within 2,400 ticks.
2. **Paternity follows presence.** Producer men father about 20-25% fewer children (60 d). Producer women do not lose children.
3. **Producers die of thirst (P) or hunger (R) with work on hold.** P 60 d: 54 against 11 thirst deaths.
4. **Prosperity does not reach children.** Made or stored food is under 2% of children's meals, and infants die of thirst while held, unfed.

### Task 2: the options (paired, same seeds)

30 days (P and R; treated = producers; last block: knowledge 1 in 3, treated = founders who know recipes):

| arm | alive | births | infant / child deaths | starvation / thirst deaths | producers: n, surv, desc, children | non-producers: n, surv, desc, children | same-building rate (prod / non) | seeds both |
|---|---|---|---|---|---|---|---|---|
| P | 1,533 | 1,002 | 13 / 11 | 2 / 34 | 205, 0.96, 3.77, 2.77 | 371, 0.99, 3.97, 2.85 | 0.183 / 0.209 | 1/8 |
| P + mate-home 30 | 1,574 | 1,044 | 19 / 3 | 3 / 32 | 187, 0.96, 3.82, 2.85 | 389, 0.98, 4.04, 3.12 | 0.211 / 0.296 | 2/8 |
| P + mate-home + kin-food | 1,548 | 1,044 | 26 / 12 | 3 / 55 | 192, 0.94, 3.92, 2.87 | 384, 0.98, 4.03, 3.07 | 0.217 / 0.273 | 3/8 |
| P + survival-first 600 | 1,531 | 987 | 14 / 4 | 3 / 19 | 202, 0.97, 3.94, 2.92 | 374, 0.98, 3.70, 2.75 | 0.180 / 0.207 | **4/8** |
| P + survival-first 500 | 1,499 | 954 | 8 / 7 | 5 / 18 | 217, 0.97, 3.60, 2.75 | 359, 0.98, 3.67, 2.75 | 0.156 / 0.206 | 1/8 |
| P + all three (survival-first 600) | 1,578 | 1,029 | 15 / 4 | 2 / 18 | 193, 0.99, 3.62, 2.82 | 383, 0.99, 4.10, 3.03 | 0.222 / 0.280 | 1/8 |
| R | 1,462 | 938 | 33 / 6 | 10 / 29 | 246, 1.00, 3.38, 2.53 | 330, 0.97, 3.78, 2.88 | 0.150 / 0.200 | 1/8 |
| R + mate-home 30 | 1,462 | 979 | 72 / 10 | 8 / 73 | 237, 0.98, 3.67, 2.76 | 339, 0.99, 3.75, 2.93 | 0.221 / 0.271 | 2/8 |
| R + mate-home 60 | 1,478 | 1,022 | 90 / 10 | 15 / 93 | 234, 0.97, 3.53, 2.68 | 342, 0.98, 4.11, 3.16 | 0.211 / 0.288 | 2/8 |
| R + kin-food | 1,428 | 917 | 45 / 8 | 12 / 43 | 256, 0.99, 3.57, 2.65 | 320, 0.98, 3.48, 2.65 | 0.149 / 0.196 | 3/8 |
| R + mate-home + kin-food | 1,466 | 987 | 57 / 11 | 23 / 54 | 231, 0.98, 3.53, 2.73 | 345, 0.94, 3.91, 2.97 | 0.225 / 0.275 | 2/8 |
| R + survival-first 600 | 1,420 | 910 | 35 / 16 | 4 / 53 | 252, 0.96, 3.25, 2.52 | 324, 0.99, 3.66, 2.81 | 0.149 / 0.197 | 3/8 |
| R + survival-first 500 | 1,442 | 925 | 40 / 10 | 7 / 42 | 236, 1.00, 3.25, 2.47 | 340, 0.99, 3.72, 2.87 | 0.152 / 0.203 | 3/8 |
| R + all three (survival-first 600) | 1,477 | 994 | 65 / 9 | 13 / 68 | 214, 0.98, 3.57, 2.85 | 362, 0.97, 3.84, 2.97 | 0.232 / 0.267 | 2/8 |
| R + know 1/3 (`G30know`) | 1,481 | 953 | 32 / 8 | 6 / 30 | 192, 0.99, 3.42, 2.57 | 384, 0.99, 3.74, 2.89 | - | 1/8 |
| R + know 1/3 + mate-home | 1,476 | 1,003 | 67 / 14 | 16 / 68 | 192, 0.95, 3.73, 2.86 | 384, 0.98, 3.82, 2.97 | 0.252 / 0.288 | 1/8 |
| R + know 1/3 + mate-home + kin-food | 1,487 | 1,021 | 72 / 23 | 12 / 79 | 192, 0.96, 3.74, 2.85 | 384, 1.00, 3.94, 3.05 | 0.240 / 0.263 | 2/8 |

60 days:

| arm | alive | births | infant / child deaths | starvation / thirst deaths | producers: n, surv, desc, children | non-producers: n, surv, desc, children | same-building rate (prod / non) | seeds both |
|---|---|---|---|---|---|---|---|---|
| P | 2,730 | 2,547 | 38 / 42 | 42 / 198 | 263, 0.56, 11.57, 3.83 | 313, 0.68, 13.76, 4.26 | 0.128 / 0.153 | 0/8 |
| P + mate-home 30 | 2,683 | 2,607 | 50 / 44 | 57 / 293 | 240, 0.44, 11.82, 4.20 | 336, 0.68, 13.00, 4.33 | 0.184 / 0.198 | 1/8 |
| P + mate-home + kin-food | 2,796 | 2,611 | 64 / 29 | 61 / 180 | 247, 0.57, 11.90, **4.29** | 329, 0.66, 13.05, **4.28** | 0.169 / 0.200 | 1/8 |
| P + survival-first 600 | 2,672 | 2,523 | 53 / 43 | 26 / 252 | 252, 0.56, 12.44, 3.87 | 324, 0.69, 12.53, 4.14 | 0.124 / 0.145 | 0/8 |
| P + survival-first 600 + kin-food | 2,751 | 2,457 | 37 / 15 | 27 / 103 | 277, 0.63, 11.50, 3.75 | 299, 0.72, 12.85, 4.25 | 0.112 / 0.151 | 0/8 |
| R | 1,715 | 1,922 | 194 / 56 | 397 / 240 | 344, 0.46, 8.52, 3.56 | 232, 0.51, 9.69, 4.06 | 0.112 / 0.143 | 1/8 |
| R + mate-home 30 | 1,589 | 1,905 | 281 / 55 | 444 / 301 | 318, 0.42, 8.47, 3.63 | 258, 0.47, 8.84, 4.05 | 0.174 / 0.204 | 2/8 |
| R + kin-food | 1,630 | 1,834 | 212 / 54 | 411 / 233 | 332, 0.44, 8.30, 3.57 | 244, 0.56, 8.71, 3.72 | 0.109 / 0.139 | 1/8 |
| R + mate-home + kin-food | 1,639 | 1,932 | 257 / 44 | 431 / 281 | 321, 0.39, 8.56, 3.73 | 255, 0.44, 9.05, 4.02 | 0.169 / 0.214 | 2/8 |
| R + survival-first 600 | 1,730 | 1,899 | 225 / 47 | 355 / 260 | 357, 0.46, 8.61, 3.57 | 219, 0.56, 9.50, 3.81 | 0.115 / 0.136 | 2/8 |
| R + survival-first 600 + kin-food | 1,645 | 1,880 | 235 / 50 | 408 / 269 | 336, 0.51, 8.52, 3.58 | 240, 0.51, 9.24, 3.82 | 0.114 / 0.145 | 2/8 |
| R + know 1/3 (`G60know`) | 1,699 | 1,892 | 230 / 43 | 363 / 235 | 192, 0.46, 7.82, 3.45 | 384, 0.60, 9.22, 3.90 | - | 0/8 |
| R + know 1/3 + mate-home | 1,585 | 1,890 | 280 / 52 | 435 / 291 | 192, 0.35, 7.82, 3.58 | 384, 0.60, 8.62, 4.09 | 0.196 / 0.215 | 0/8 |
| R + know 1/3 + mate-home + kin-food | 1,604 | 1,968 | 302 / 64 | 456 / 321 | 192, 0.39, 8.53, 3.69 | 384, 0.59, 8.98, 4.22 | 0.185 / 0.196 | 0/8 |

In the knowledge rows, "producers" means treated founders (who know recipes) and "non-producers" means untreated founders.

By sex, 60 days, mate-home + kin-food against no option (n, children, descendants, survival):

| arm | women producers | women non-producers | men producers | men non-producers |
|---|---|---|---|---|
| P | 125, 3.57, 11.01, 0.61 | 183, 3.66, 12.60, 0.66 | 138, 4.07, 12.09, 0.52 | 130, 5.11, 15.40, 0.72 |
| P + mate-home + kin-food | 126, 3.79, 11.54, 0.61 | 182, 3.72, 11.75, 0.63 | 121, **4.82**, 12.27, 0.53 | 147, **4.98**, 14.65, 0.70 |
| R | 179, 3.37, 8.32, 0.45 | 129, 3.33, 8.22, 0.47 | 165, 3.76, 8.74, 0.47 | 103, 4.99, 11.51, 0.56 |
| R + mate-home + kin-food | 168, 3.44, 7.87, 0.42 | 140, 3.57, 8.44, 0.37 | 153, 4.05, 9.33, 0.35 | 115, 4.57, 9.78, 0.53 |

What each option does (measured):
- **mate-home** raises the same-building rate by 3-9 points for everyone, for example P 30 d producers 0.183 -> 0.211 and non-producers 0.209 -> 0.296. Births rise 2-6% at 30 d. It narrows the producer men's paternity gap (P 60 d: 4.45 against 5.12 children, from 4.07 against 5.11). It does not close the producers' gap in same-building nights, because their nights apart are still spent at work.
  - Costs: more nights in the open (self outside 16% -> 19-21%) and walks at night.
  - Infant deaths rise: R 30 d 33 -> 72; R 60 d 194 -> 281. These are mostly infant thirst deaths while held. Under P, thirst deaths rise from 198 to 293 at 60 d.
- **kin-food** triples the feeds of own children by producer parents: R 60 d 114 -> 326 with mate-home, P 60 d 116 -> 233. Combined with mate-home under P, it brings producers' children per founder to parity at 60 d (4.29 against 4.28, from 3.83 against 4.26). It also lowers thirst deaths against mate-home alone (293 -> 180). It does not lower infant deaths under R.
- **survival-first** at 750 has no effect at 30 d: P is byte-identical, and R moves by one or two deaths. At 600 it gives the best 30-day result (P 4/8). At 60 d it is 0/8 (P) and 2/8 (R).
  - Producer thirst deaths are unchanged (P 60 d: 51 against 54). The work goal is not what outbids drinking at that level.
  - A first build (not committed) capped making whenever thirst, hunger, energy or warmth was an intention, and also capped building and housing. It removed production entirely: 0-1 producers of 576 founders. Founder deaths under P rose to 540 of 576, mostly from causes other than thirst and hunger. A second uncommitted build, limited to making and upgrading under any thirst or hunger intention, also left 1 producer in P 30 d. So in this brain, goods are made mainly while the maker's own thirst or hunger is already an intention.

### Task 3: the D18 gate

The gate asks for seeds where producers (or treated founders) both out-survive and out-reproduce the others:

| arm | 30 d | 60 d |
|---|---|---|
| P, no option | 1/8 | 0/8 |
| P + mate-home 30 | 2/8 | 1/8 |
| P + mate-home + kin-food | 3/8 | 1/8 |
| P + survival-first 600 | 4/8 | 0/8 |
| P + survival-first 600 + kin-food | - | 0/8 |
| R, no option | 1/8 | 1/8 |
| R + mate-home 30 | 2/8 | 2/8 |
| R + kin-food | 3/8 | 1/8 |
| R + mate-home + kin-food | 2/8 | 2/8 |
| R + survival-first 600 | 3/8 | 2/8 |
| R + know 1/3, no option | 1/8 | 0/8 |
| R + know 1/3 + mate-home | 1/8 | 0/8 |
| R + know 1/3 + mate-home + kin-food | 2/8 | 0/8 |

**Gate not met.** No configuration reaches most seeds (5/8) at 30 or 60 days. So the 120-day held-out validation on 900001-900020 (S3, S4, S5 pooled, S6, R98, alive d60/d120) was not run, as the task specified. The one 4/8 (P + survival-first 600 at 30 d) falls to 0/8 at 60 d. With 8 seeds and an endogenous grouping, a difference of 1-2 seeds is within the spread between neighbouring settings (survival-first 500: 1/8; 600: 4/8).

### Recommendation

- Keep all three options off (today's defaults).
- **mate-home + kin-food** is the only combination that moves a measured link without a large cost under P:
  - producer children per founder reach parity at 60 d (4.29 against 4.28);
  - producer men's paternity gap shrinks from 1.04 to 0.16 children;
  - alive 2,796 against 2,730, births 2,611 against 2,547.

  The descendants gap remains (11.90 against 13.05), because producers still die younger. Under R it raises infant thirst deaths. It is a candidate only for P, and only if the owner accepts the infant cost, which is about +26 infant deaths per 8 seeds over 60 days.
- **survival-first** is not recommended. It does not reduce producers' thirst deaths. In its broad form it removes production.
- The remaining blockers are in the body rules and the survival of producers, not in pairing:
  - producers die of thirst (P) or hunger (R) with work held on the stack, and their last drink was more than 2 days earlier. This was not traced to its step in the time available; see "Not done";
  - infants drink only by being fed, and are seldom fed.

### Owner questions (with the defaults kept until decided)

1. **Paternity follows presence.** The conception rule credits the man nearest the woman on the previous day, so men who work away lose paternity to those who stay. Producer men father 20-25% fewer children; women do not lose any.
   - Should a pair bond (the S3 company) carry paternity, or should the woman's tally weigh the night under one roof over the day's closeness?
   - Default: unchanged (biology is the owner's).
2. **Infant thirst.** An infant drinks only through food it is fed. 127 of the 275 infant thirst deaths in R + mate-home 60 d had never been fed, although 273 of the 275 were held.
   - Should a held, nursing infant drink through its holder (nursing), or should water be a feed row?
   - Default: unchanged.
3. **Should mate-home and kin-food become unified defaults?** They are generic behaviour, not physics.
   - Default: off. Candidate pair for P: `--mate-home 30 --kin-food 1`.
4. **Gate wording.** The per-founder gate compares founders by their own later behaviour (goods made). That grouping is endogenous: those who die early or pair early make less.
   - Should the gate use the randomised treatment (knowledge 1 in 3) only, or compare lines (descendants of a founder's whole household) instead of individual founders?
   - Default: both reported, as here.

### Not done

- **Gate not met** (best 4/8 at 30 d, 2/8 at 60 d), so no 120-day 20-seed validation was run.
- The step at which producers fail to drink was not traced. A decision trace of one case (900007, founder 64) shows only stack frames; the Relieve decisions are not traced, so an extra trace would be needed. The measured facts:
  - 45 of 54 producer thirst deaths under P happen during Relieve, with a Make intention held;
  - 39 of the 54 had last drunk more than 2 days before.
- The kin observer's mate is the other parent of the latest child, which is not necessarily the brain's company (bond). Same-building rates are therefore lower than the conception tally's own view.
- Child meals are counted from lots eaten. Forage eaten in hand at the source has no lot and is counted as forage eaten by the child itself.
- No viewer check. The checklist, register and rulings are not edited.

## Producer thirst (30 Nov 2026, later run)

This section traces why adult founders who make goods died of thirst far more often than other founders under P, and fixes the cause. The evidence comes from the scripted heuristic brain. It is mechanical and reference evidence, never learned or emergent. Raw JSON is local only (`out/d18t/`, gitignored).

### Cause: a navigation livelock at a crowded water point

The cause is not need arbitration. Seed 900007, founder 64 (P, died of thirst on day 11), traced with the new decision trace:

- From tick 11,517 until death at tick 13,790, **thirst wins arbitration at every decision** (Relieve:Thirst score 1,149 rising to 2,130, against hunger at 1,706 and the held Make stack far below). The planner picks the remembered water point 1808 at node 30356 every time.
- The person stands at node 30357, at distance 1 (in reach), but the water point is **not among its 16 perceived entities**. Each entity slot is filled by people and ground lots at distance 0-1. For example, at tick 10,366: `[Npc@0 Npc@1 x8 Lot@1 x7]`. Perception lists the nearest entities and orders those at equal distance by kind, so a water point comes after people and lots.
- `ExecUse` handled "in reach but not in view" with a random sidestep. Its comment says "move within reach to see it", but the sidestep usually left reach (to 30139, distance 2). The next decision's `Navigate` then took the shortest path back to the nearest node within reach, which was the same crowded node 30357. The person oscillated 30357 <-> 30139 (or 30576) for 2,270 ticks and died with thirst 1,000. Earlier in its life, drinks succeeded only when a sidestep happened to land on 30138, another node within reach with a clear view.
- Producers suffer more because their work keeps a Make stack and brings them back to the dwelling and store cluster where people and lots gather. Of the 54 producer thirst deaths, 45 had the death note "Relieve/Make". That note records the stack that was held, not the decision that failed. The failing step is the motor execution of a thirst intention that had already won.

The decision is the brain's own design (relieve the winning need), but the execution contradicts the comment "move within reach to see it". This is a brain defect, so it is fixed generically in unified mode.

### Fix (commit `b176eeb`)

`HeuristicPolicy.Reposition` is used by `ExecUse` and by the TAKE executor (`HeuristicPolicy.Combat.cs`) when the target is in reach but not in view:
- the person walks to the nearest other node within reach of the target (by path over its own map, up to 12 edges) that it has not stood on in the last 240 ticks (its own `Visited` memory);
- the path is kept, so the next decisions follow it;
- if no such node is left, the target is avoided for 600 ticks, in the same way as a refused target (`AvoidUntil`, see `Judge`). The planner then turns to another means: another water point it knows, or a search;
- the percept, the 12 controls, `Motor.Submit`/`Motor.Legal` and the physics are unchanged. No oracle is used: the person uses only its own map, its own memory of where it stood, and what it perceives.

Variants measured on the way (P, 8 seeds; thirst deaths include `thirst+starvation`):

| variant | P 30 d thirst deaths | P 60 d thirst deaths | P 60 d alive |
|---|---|---|---|
| before | 34 | 209 | 2,730 |
| v1: a step to a neighbouring node within reach, else a turn toward one, else a sidestep | 7 | 70 | 2,905 |
| v2: path to the farthest other node within reach | 15 | 196 | 2,770 |
| v3: v2 plus "not stood on lately" plus avoid when none is left | 3 | 19 | 3,050 |
| **v4 (committed): nearest unvisited node within reach by path, plus avoid** | **4** | **7** | **3,011** |

v2 alone ping-ponged between two crowded nodes within reach (seed 900006: four founders died on day 17 between nodes 34898 and 35116). The "not stood on lately" rule plus the fallback that avoids the target removes that loop. v4 has the fewest deaths at 60 d. The v1 60-day file was overwritten by mistake; its row comes from the summary printed before the overwrite.

Tests (`DotNet/God.Runner.Tests/D18ThirstTests.cs`, heuristic brain deciding in a fixture world):
- `D18_Thirst_InReachButHidden_GoesToAnotherNodeWithinReach`: a well with only its near side (r0) and far side (r3) open, and 16 lots on r0. A thirsty person arriving from beyond r0 drinks after 70 ticks, having spent 8 ticks on r0. At HEAD it never drinks in 600 ticks (298 ticks on r0).
- `D18_Thirst_HiddenFromEveryNodeWithinReach_TurnsToAnotherWater`: only r0 is open, so the well cannot be seen from any node within reach. The person gives it up and drinks at another water point within half a day (tick 250). At HEAD it drinks nowhere within 600 ticks.

Diagnostics (no behaviour change): when `S2DEBUG=<id>` is set, the brain trace now writes every decision as `CHOOSE` (goal, score, step, thirst, hunger, energy, health, node, thirst rate, relief efficacy, held stack, top 6 candidates). For a USE step it also writes the target, its distance, its view slot and the kinds and distances of the perceived entities. Candidates that cannot be planned are written as `NOPLAN`. A traced run gives the same hash as an untraced one (900007, 12 d: `18237963599028001427` both).

### P before / after (6 x 12, mask 0xFFF, 900001-900008)

"Producers" are adult founders with `goods_made > 0`. Groups are given as n: died, thirst deaths, starvation deaths, survival, descendants. The gate counts seeds where producers both out-survive (>=) and out-reproduce (descendants >).

| arm | alive | births | drinks | deaths thirst / starvation (everyone) | goods made (non-raw lots) | producers | non-producers | gate seeds |
|---|---|---|---|---|---|---|---|---|
| P 30 d before | 1,533 | 1,002 | 157,220 | 34 / 2 | 3,268 | 205: 8, 4, 2, 0.96, 3.77 | 371: 4, 2, 0, 0.99, 3.97 | 1/8 |
| P 30 d after | 1,538 | 976 | 160,148 | 4 / 0 | 2,871 | 201: 4, 0, 0, 0.98, 3.52 | 375: 3, 0, 0, 0.99, 3.87 | 2/8 |
| P 60 d before | 2,730 | 2,547 | 463,419 | 209 / 31 | 6,671 | 263: 115, 54, 15, 0.56, 11.57 | 313: 99, 11, 9, 0.68, 13.76 | 0/8 |
| P 60 d after | **3,011** | 2,618 | 502,252 | **7 / 10** | 7,249 | 280: 79, **0**, 9, **0.72**, 12.79 | 296: 82, **0**, 1, **0.72**, 13.66 | 1/8 |

Thirst deaths in the first column include `thirst+starvation`.

Founder deaths by cause, P 60 d (`fcause.py`):

| arm | group | n | died | old age | thirst | starvation | other |
|---|---|---|---|---|---|---|---|
| before | producers | 263 | 115 | 43 | 54 | 15 | 3 |
| before | non-producers | 313 | 99 | 77 | 11 | 9 | 2 |
| after | producers | 280 | 79 | 65 | **0** | 9 | 5 |
| after | non-producers | 296 | 82 | 77 | **0** | 1 | 4 |

Children, P 60 d: infant / child deaths 38 / 42 before, **17 / 1** after. A large part of the earlier "infant thirst while held" deaths came from the same livelock, of the holders or of the walking children.

Per seed, P 60 d after (`gate.py producer`), producers against non-producers as survival and descendants:
- 900001: 0.75 / 9.47 against 0.78 / 10.97;
- 900002: 0.74 / 12.94 against 0.68 / 15.17;
- 900003: 0.82 / 15.65 against 0.71 / 15.29 (both);
- 900004: 0.52 / 10.93 against 0.69 / 12.71;
- 900005: 0.70 / 12.30 against 0.80 / 13.34;
- 900006: 0.75 / 12.98 against 0.75 / 13.12;
- 900007: 0.62 / 12.77 against 0.72 / 13.00;
- 900008: 0.76 / 14.66 against 0.68 / 15.94.

Producers out-survive or tie on 4/8 seeds, but out-reproduce on only 1/8.

**What the fix settles and what it does not.**
- The survival half of the producer gap is gone under P at 60 d: survival is 0.72 against 0.72 (from 0.56 against 0.68), and producer thirst deaths fall from 54 to 0.
- The D18 gate is still not met (1/8 at 60 d, 2/8 at 30 d). What remains is reproduction: 12.79 against 13.66 descendants, and 4.04 against 4.27 children. That is the paternity-by-presence and specialisation question of R104 (owner questions 3 and 5), not a brain defect found here.

### 120 days, today's default world (900001-900020, 6 x 12, mask 0xFFF)

The unified default brain changed, so the S7/E1 gate run was repeated on today's default world (no D18 option). "Before" is `out/d18g/V120def.json` (the D18 gate record; it reproduces the E1 slice 2 run: d60 / d120 351 / 549 against 352 / 547).

| | before (`V120def`) | after (`V120fix`) |
|---|---|---|
| S3 seeds | 20 | 20 |
| S4 seeds | 20 | 20 |
| S5 per seed (reported per R103) | 5 | 6 |
| S5 pooled, seeds with: disputes without strike / retaliations / kin defences / collective defence / strikes after day 10 | 14 / 8 / 5 / 6 / 9 | 20 / 10 / 6 / 7 / 13 |
| S5 pooled met (each >= 5 seeds) | yes | yes |
| wound share of deaths | 0.2% | 0.1% |
| S6 settlement criterion | 20 | 20 |
| R98 kept (d120 >= 85% of d60) | 20 | 20 |
| mean alive d60 / d120 | 351 / 549 | **384 / 716** |
| births | 16,756 | 19,560 |
| infant / child deaths | 361 / 228 | 152 / 48 |
| deaths: old age / thirst (incl. thirst+starvation) / starvation / exposure / childbirth / wound | 5,222 / 1,172 / 422 / 242 / 103 / 12 | 6,143 / 126 / 190 / 70 / 128 / 6 |
| drinks | 3,410,705 | 4,155,994 |
| goods made / used (all lots) | 10,316 / 32,095 | 15,767 / 50,242 |
| distinct made-and-used goods per seed, seeds with 10+ | 5/20 | 8/20 |
| exchanges observed | 953 | 2,144 |
| acquired lots ordinary / unfamiliar / coercive | 38,213 / 19,462 / 8,086 | 63,841 / 42,321 / 16,525 |
| max generation, mean (max) | 7.05 (8) | 7.10 (8) |
| producers with more descendants than non-producers (founders, per seed) | 7/20 | 9/20 |

Every gate held or improved: S3/S4 20/20, S5 pooled met, S6 settlement 20/20, R98 20/20. Thirst had been the main cause of death (R103: 1,192 in E1 slice 2). It falls to 126. The population at d120 rises by 30% (716 against 549). The larger, longer-lived population also raises unfamiliar and coercive acquisitions in proportion (coercive 8,086 -> 16,525; S5 strikes after day 10 on 13 seeds against 9). `V120def` ran on an earlier runner build with the same sim. Its founder rows lack the cause fields, so the per-founder death table is not given for 120 d.

### Commands

```
dotnet build DotNet/God.Train -c Release
G="dotnet DotNet/God.Train/bin/Release/net10.0/god-train.dll heuristic --tribes 6 --needmask FFF"
P="--provision 1 --food-portions 6 --lean-reserve 2"
S2DEBUG=64 $G --workers 1 --seeds 900007-900007 --days 12 $P --json out/d18t/t12.json 2> out/d18t/trace64.txt   # the trace
$G --workers 8 --seeds 900001-900008 --days 30|60 $P --json out/d18t/{B,D}{30,60}.json   # B = HEAD c95b520 build, D = the fix
$G --workers 16 --seeds 900001-900020 --days 120 --json out/d18t/V120fix.json
python out/d18t/pt.py ...; python out/d18k/gate.py producer ...; python out/d18k/fcause.py producer ...; python out/d18g/val.py ...
dotnet test DotNet/God.Runner.Tests -c Release --filter "FullyQualifiedName~D18ThirstTests"
```

The "before" runs reproduce the earlier record exactly: B30 has the same 8 hashes as `out/d18k/P30.json`, and B60 the same 8 as `out/d18k/P60d.json`.

### Pins

No pin changed:
- `D18_DefaultSpec_ReproducesThePinnedHash` still gives `6e77f230fca02912`. Its 2-day run on 900001 never reaches the case, and the test passes unchanged.
- No other pinned hash in the targeted suite changed (Legacy, Golden, Neutral, Determinism, Save and S3/S5/S6/E1 all pass with their pins as they were). No legacy pin moved: legacy brains do not run this code.
- Longer unified heuristic runs do change, as measured above (for example, P 30 d hashes differ from `out/d18k/P30.json`). No other test pins such a run.

### Owner questions (defaults as committed)

1. **Crowded water.** A water point beside a dwelling floor can still be hidden from every node within reach, by 16 nearer people and ground lots. The brain then gives it up for 600 ticks and looks elsewhere.
   - Should perception rank a need-relevant fixed source (water) before ground lots at equal distance, or should ground litter at dwellings decay or be stored?
   - Default: the percept is unchanged (same percept rule); only the brain's handling changed.
2. **Constants.** `RepositionRecent` 240 ticks, `RepositionAvoid` 600 ticks, `RepositionDepth` 12 edges are defaults chosen from the variants above. They are not tuned further.

### Not done

- The D18 gate is still not met: P 1/8 at 60 d and 2/8 at 30 d. The fix removes the survival gap (0.72 against 0.72), but producers still have fewer descendants (12.79 against 13.66). The paternity and specialisation questions of R104 remain open.
- R (finite forage) was not rerun with the fix, and neither was the 300-day run.
- The "before" for 120 d is the stored `V120def`; it was not rerun on the HEAD build. HEAD's default 2-day pin equals the one that file was made with.
- No full test suite was run, only the targeted filter: Sim 68/68, Runner 93/93, including the 2 new tests. No viewer check.
- The checklist, register, rulings, DEV_LOG and NEXT_RUN_PROMPT are not edited.

## Review at 2e7b778 (30 Nov 2026, late)

Read-only review, recorded in full in `REVIEW_2026-11-30_2e7b778.md`. All results come from the scripted heuristic brain. The window is 30 d on 4 seeds (900001-900004), plus one 120 d recording of seed 900001.

What it adds to this record:
- The thirst fix holds: thirst deaths are 3 by default and 1 under P (30 d, 4 seeds).
- On seed 900001, founders who made goods averaged 1.03 children and those who made none 1.21. The three most productive founders had 0 children. This agrees with the reproduction mechanism measured above, but the founders' sex was not checked.
- Under P, stored food is still 1.9% of meals and 0% on lean days.
- Coercion is still rare (3 threats, 2 yields, 0 strikes over 4 seeds). Store withdrawals are counted separately.

None of this changes the D18 gate. The owner answered R104 questions 3-5 and 7 with D19.4-D19.7 (register), and the complementary D19 gate is in the checklist.
