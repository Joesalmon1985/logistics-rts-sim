# Behavioural sensitivity experiments, 29 Nov 2026

These were exploratory 10-minute sweeps on unity/poc at 063d4d0 with the heuristic brain (`Brain.Kind` 3). The results are reference evidence from scripted reasoning, not learned or emergent behaviour, and they make no claim of evolutionary stability. The raw JSON is local-only, in `out/experiments/2026-11-29-sensitivity/` (gitignored). `SENSITIVITY_HOOKS_2026-11-29.patch` holds the temporary hooks driven by environment variables. They were reverted and are to be reused as runner options (D18.6). `SENSITIVITY_SWEEP2_SUMMARY.txt` holds the full sweep 2 numbers.

Caveat: each change shifts the random draws that follow it. The arms share their seeds and starting state, not their trajectories. Repeating the baseline gave identical hashes.

## Sweep 1: population-wide personality offsets (2 tribes of 12, seeds 900001-900004, 30 days)

Offsets were added to every person's seeded personality.

| Arm | Alive | Strikes | Takes | Exchanges | Gini of deposits | Top 10% share of deposits |
|---|---|---|---|---|---|---|
| baseline | 274 | 0 | 1400 | 0 | 0.70 | 51% |
| aggression +300, risk aversion -300 | 259 | 70 | 1079 | 2 | 0.68 | 46% |
| aggression -300, risk aversion +300 | 240 | 0 | 993 | 3 | 0.72 | 54% |
| forgiveness -400, reciprocity +300 | 270 | 0 | 1006 | 0 | 0.68 | 46% |
| reciprocity and sociability +300 | 258 | 18 | 1439 | 2 | 0.71 | 52% |
| personality spread x2.5 | 255 | 0 | 464 | 0 | 0.69 | 48% |

Deposit inequality (Gini about 0.70) is already present at baseline, and no arm moved it by more than 0.03. Grudges have no effect when nothing starts a fight.

## Sweep 2: environment and unequal starts (6 tribes of 12, seeds 900001-900003, 30 days)

| Arm | Alive | Births | Goods made | Made goods used | Exchanges | Hand-overs | Takes | Strikes |
|---|---|---|---|---|---|---|---|---|
| baseline | 568 | 363 | 434 | 257 | 2 | 11 | 2707 | 50 |
| forage places per hex 4 -> 1 | 562 | 360 | 447 | 284 | 6 | 44 | 2860 | 43 |
| spear and stone hammer for 1 in 6 founders | 581 | 372 | 446 | 137 | 8 | 26 | 2875 | 39 |
| mixed hawk/dove/retaliator archetypes | 430 | 285 | 769 (+77%) | 508 | 8 | 17 | 6326 | 898 (about 18x) |
| recipes known by 1 in 3 founders | 575 | 364 | 233 | 247 | 8 | 24 | 1333 | 49 |

Findings:
1. Mixed personalities had the largest effect of any arm. Per founder:

   | Archetype | Goods made | Survival | Descendants |
   |---|---|---|---|
   | Hawk | 4.0 | 62% | 2.2 |
   | Dove | 1.7 | 92% | 3.1 |
   | Retaliator | 4.9 | 84% | 3.4 |
2. Fewer forage places barely mattered: forage actions fell only 3%, because the remaining places do not meaningfully deplete. Hand-overs rose from 11 to 44.
3. Starting gear gave no demonstrated lasting advantage. Founders with gear made no more goods than others and had fewer descendants (3.3 vs 3.9), and use of made goods across the population fell from 257 to 137.
4. Knowledge concentrated production but did not raise reproduction. Founders who knew recipes made 2.18 goods each against 0.50 for the rest, with the same number of descendants (3.8 vs 3.7).
5. Voluntary trade stays at 2-8 exchanges in every arm.
6. Production is highly concentrated (Gini about 0.94), while descendants are much more even (Gini about 0.40). Most top-descendant founders made nothing; they were cautious foragers. The causal chain from goods to prosperity to children does not pay yet (D15).
7. Measurement gap: `takes_submitted` mixes ordinary store withdrawals with coercive acquisition, and goods acquired by force are not followed to their later use.
