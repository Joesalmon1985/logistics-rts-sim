# Slice 2 held-out report: FounderPolicyV3 (unified world, construction and collection)

FounderPolicyV3 was trained and selected on training and validation seeds only, frozen INTERIM (commit `cba2e4d`, weights `b98d3dbb3d70a9ca25f20e894e57683b0914fa9daa3825b81d90cc0b85f9e672`) and then run **once** on held-out seeds 900001-900020, teacher-free, no oracle, divinity off, with the arms untrained (same 300-wide shape, init seed 1), frozen (last BC checkpoint) and trained (the artifact run by the game's own brain, `Brain.Kind = 1`). Thresholds file unchanged (`TRAINING_THRESHOLDS.md`, hash `b4a5136240c7db9e...`, v1); the 12-person T1-T4 scenario it defines is used as is, so no new thresholds file was needed. Results: `eval_v3_12p.json`; console `eval_console.txt`.

## Held-out result (12 persons, 10 days; T3 by day 5, T4 by day 8)

| Arm | T1 survival | T2 pain share | T3 L1 shelter by day 5 | T4 raw collected and deposited by day 8 |
|---|---|---|---|---|
| untrained | 0.071 | 0.747 | 0/20 | 0/20 |
| frozen (last BC checkpoint) | 0.933 | 0.051 | 19/20 | 12/20 |
| **trained (FounderPolicyV3)** | **1.000 met** (untrained + 0.929) | **0.038 met** | **11/20 not met** (needs 14) | **6/20 not met** (needs 10) |

T5 not evaluable (the interruption fixture run is not implemented); T6 not evaluable (needs UN5's 72-person start, not merged); T7 not evaluable (hand-overs need UN7). **TR-01: not passed; UA-learned: not green** (T3, T4 not met; T6 not evaluable). V1 and V2 results stand.

The trained arm completes a level-1 collection shelter on 18/20 held-out seeds within 10 days and deposits collected raw material on 6/20 (all by day 8), but too slowly for T3 (11 of the 18 shelters by day 5) and T4; the frozen BC arm meets both thresholds, but the frozen arm is a comparison, never the gated arm, and is not relabelled.

## Measured cause of the T3/T4 failure

ES fine-tuning optimises the thresholds file's need-only return (§6: no reward for buildings or goods), so it carries no signal for construction and drifted away from it. Validation (12 persons, seeds 500001-500032): frozen shelter by day 5 1.000, raw deposited 0.781; ES chunk 1 0.656 (alive 0.984, pain 0.034); chunk 2 0.813 (alive 0.974, pain 0.046). The predeclared selection rule (DEV_LOG, commit `1365e7d`) excluded both chunks for falling more than 0.10 below the frozen checkpoint's shelter share and, as written, then took the best by alive share (chunk 1). The held-out run shows the same drift (trained 11/20 and 6/20 against frozen 19/20 and 12/20). The trained arm survives better (no deaths; frozen 16 deaths). No further sweep was run (budget rule).

## What the behaviour is and is not

Construction and collection are reached only through the generic USE control on the game's own resolver: USE of a known design on the facing cell places a site (physical placement rule), empty-hand USE on the site adds labour units until 600 labour ticks, empty-hand USE on a raw node next to a completed compatible shelter collects (UN3b's physical gate: completed building in radius and store room), USE of the carried lot on the shelter deposits. There is no build order, goal or ownership in the game. The network learned it by behaviour cloning and DAgger from a **training-only, percept-only teacher** (labelled `ControlOrigin.Teacher`; an evaluation that meets it aborts). This is imitation of a scripted demonstrator, executed teacher-free on unseen seeds; it is not emergence, and ES (the only reward-driven step) did not add to it.

## Training record (training seeds < 500000; validation 500001-500032)

- Start: FounderPolicyV2's ES chunk 2 (`26df24c0...`) widened to input map 3 (`god-train widen`: zero weights on the 16 new/reused inputs, so it acts as V2 until a map-3 input is non-zero).
- Environment: adults know the six level-1 collection shelter designs at tick 0 (UN5's founder-knowledge rule, D9.5 Start, applied by the environment; children none); need mask 0x033 (S3/S4 needs not trained); varied starts.
- Teacher (`SurvivalTeacher.Builds`, percept only): V2's survival rules first; while thirst and hunger are low it places a known design whose terrain the facing cell has, next to a perceived raw node of that design's ware, with fresh water perceived or remembered within 6; labours on a perceived site; collects next to a perceived compatible shelter; deposits; returns to a remembered shelter; rests a raw node after a refusal; skips raw wares heavier than the carry (sheep). Teacher probes, 12 persons x 8 days: shelter and deposit on 6/6 training seeds.
- Demos 12p x 10d (seeds 40001-40064), 4p x 6d (41001-41128), 1p x 8d (42001-42128); BC 8 epochs; 12 DAgger rounds (seeds 50101-51224; beta 0.2 twice, then 0; network-acting 12p x 10d rollouts reached shelter 24/24 and deposit 19/24 by round 12); ES 2 chunks x 5 iterations (seeds 60001-60200, 16 pairs, 1 episode 12p x 10d, sigma 0.005, lr 0.0005).
- Stage criteria (validation): S1 met (accepted 0.92, cells 105.7), S2 met (alive 1.000, pain 0.009), S5 met on the frozen checkpoint (0.81 at 6p x 5d; 1.00 at 12p), S6 **criteria not met** (raw deposited 0.44 at 6p x 8d, recipes not trained); S3, S4, S7, S8 not trained.
- Compute: about 1 hour on 15 workers (probes, demos, BC, DAgger, ES, validation; held-out run 15 s).

## Changes recorded for the owner

- **Input map 3** (owner to confirm, like map 2 / R89): 14 percept-only derived inputs (nearest perceived collection shelter, site and raw node with turn/distance/reach; carrying a raw ware; the known design whose terrain the facing cell has; raw/shelter compatibility). To stay within the 20,000-MAC budget, 12 of them **replace** observation positions that are always 0 in slices 1-2 (claim counts, recipe words, divine inputs) and 2 are appended (input 300). A later slice that uses claims, recipes or divinity needs another map.
- **Designs known at tick 0** for adults (the UN5 rule) is an environment start condition until UN5 lands.
- **Need mask 0x033** for S5/S6 instead of the stage files' 0xFFF (S3/S4 needs untrained).
- **Catalogue finding:** the shepherd's shelter collects sheep (weight 10) but the carry capacity is 6, so it can never be used by carrying; the teacher skips it.
- Artifact label: INTERIM (as frozen); FAILED-TR01 is the alternative, since T3 and T4 were missed.

## Generated held-out tables (god-train s1-report of eval_v3_12p.json)

## Measures by arm

| Arm | Brain | T1 survival | T2 pain share | T3 shelter | T4 collection | T5 interruption | T6 full start | T7 hand-over |
|---|---|---|---|---|---|---|---|---|
| untrained | untrained (same shape, init seed 1, injected) | 0.071 | 0.747 | 0/20 | 0/20 | not evaluable | not evaluable | not evaluable |
| frozen | frozen (last BC checkpoint, injected) | 0.933 | 0.051 | 19/20 | 12/20 | not evaluable | not evaluable | not evaluable |
| trained | trained (FounderPolicyV3 INTERIM (game Brain.Kind = 1)) | 1.000 met | 0.038 met | 11/20 **not met** | 6/20 **not met** | not evaluable | not evaluable | not evaluable |


## Survival

| Arm | adults alive at day 10 | mean survival days per person | deaths by day 1/2/3/4/5/6/7/8/9/10 |
|---|---|---|---|
| untrained | 17/240 | 4.64 | 0 0 0 156 15 21 16 5 2 8 |
| frozen | 224/240 | 9.83 | 0 0 0 1 0 3 3 2 2 5 |
| trained | 240/240 | 10.00 | 0 0 0 0 0 0 0 0 0 0 |

Survival days per person (each seed: the persons in id order; 10.0 = alive at the end):

| Seed | Layout | untrained | frozen | trained |
|---|---|---|---|---|
| 900001 | rotated | 3.3 3.3 3.3 7.5 3.3 3.3 5.0 3.3 3.5 3.5 5.5 3.4 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 9.9 10.0 10.0 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 |
| 900002 | regenerated | 5.8 4.9 6.0 7.4 5.6 4.5 3.3 5.4 5.6 5.5 4.0 5.2 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 |
| 900003 | unfamiliar_start | 3.3 5.9 10.0 10.0 5.1 9.2 7.4 10.0 9.6 10.0 4.0 9.7 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 |
| 900004 | mirrored | 4.6 8.3 4.2 4.3 3.7 9.0 6.2 6.1 4.0 8.9 4.0 7.5 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 |
| 900005 | rotated | 3.8 3.3 3.5 3.8 3.3 3.3 3.3 3.3 3.5 3.5 3.5 3.5 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 |
| 900006 | regenerated | 4.7 3.3 4.5 5.3 5.2 5.0 6.6 4.4 4.5 6.1 4.9 6.5 | 10.0 6.5 10.0 10.0 8.2 10.0 10.0 10.0 10.0 10.0 10.0 10.0 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 |
| 900007 | unfamiliar_start | 6.9 6.9 6.7 3.3 3.3 9.5 6.6 3.3 9.8 3.5 7.0 6.4 | 10.0 10.0 10.0 5.7 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 |
| 900008 | mirrored | 3.3 3.3 3.3 3.3 3.3 3.7 3.8 3.3 3.5 3.5 3.5 3.5 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 |
| 900009 | rotated | 4.9 5.3 3.3 5.4 3.3 5.0 5.7 5.0 6.7 4.0 3.5 3.7 | 10.0 8.9 7.0 10.0 10.0 10.0 10.0 7.2 10.0 10.0 10.0 6.9 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 |
| 900010 | regenerated | 3.3 4.3 3.3 4.2 3.7 3.3 3.3 5.4 3.5 3.5 3.5 6.2 | 10.0 10.0 10.0 9.2 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 |
| 900011 | unfamiliar_start | 3.4 3.3 3.3 3.7 3.3 3.7 3.3 3.3 3.5 3.5 3.5 3.5 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 |
| 900012 | mirrored | 3.3 3.3 3.3 3.3 3.3 3.3 3.3 3.3 3.5 3.5 3.5 3.5 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 |
| 900013 | rotated | 3.4 3.4 3.3 3.3 3.3 3.3 3.3 3.3 3.5 3.5 3.5 3.5 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 |
| 900014 | regenerated | 3.4 3.4 3.3 3.3 3.3 3.3 3.3 3.3 3.5 3.5 3.5 3.5 | 7.1 10.0 10.0 10.0 10.0 10.0 10.0 9.1 10.0 10.0 10.0 10.0 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 |
| 900015 | unfamiliar_start | 5.5 6.2 9.4 10.0 10.0 10.0 10.0 3.3 10.0 10.0 10.0 10.0 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 |
| 900016 | mirrored | 3.3 3.4 3.3 3.3 3.3 3.3 3.3 3.3 3.5 3.5 3.5 3.5 | 3.6 10.0 5.8 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 |
| 900017 | rotated | 10.0 10.0 10.0 3.3 5.0 7.0 6.0 10.0 10.0 9.3 3.5 3.5 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 |
| 900018 | regenerated | 3.3 3.4 5.6 3.3 3.3 3.3 3.3 3.3 3.5 3.5 3.5 3.5 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 |
| 900019 | unfamiliar_start | 3.3 3.3 3.3 3.3 3.3 3.3 3.3 3.3 3.5 3.5 3.5 3.5 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 |
| 900020 | mirrored | 3.3 3.3 3.3 3.3 3.3 3.3 3.3 3.3 3.5 3.5 3.5 3.5 | 10.0 10.0 10.0 9.8 10.0 10.0 10.0 10.0 10.0 5.6 9.4 10.0 | 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 10.0 |

## Need levels over time

Mean pressure (permille) of the living persons at the end of each day; share of person-ticks in the hunger-or-thirst pain band in the last column.

**Hunger**

| Arm | d1 | d2 | d3 | d4 | d5 | d6 | d7 | d8 | d9 | d10 |
|---|---|---|---|---|---|---|---|---|---|---|
| untrained | 691 | 999 | 1000 | 1000 | 1000 | 1000 | 1000 | 1000 | 1000 | 1000 |
| frozen | 299 | 285 | 309 | 308 | 318 | 326 | 326 | 326 | 325 | 317 |
| trained | 280 | 272 | 280 | 293 | 301 | 306 | 314 | 329 | 335 | 332 |

**Thirst**

| Arm | d1 | d2 | d3 | d4 | d5 | d6 | d7 | d8 | d9 | d10 |
|---|---|---|---|---|---|---|---|---|---|---|
| untrained | 594 | 825 | 816 | 489 | 485 | 395 | 285 | 233 | 321 | 233 |
| frozen | 228 | 211 | 198 | 206 | 208 | 204 | 207 | 202 | 210 | 182 |
| trained | 201 | 189 | 181 | 176 | 188 | 179 | 166 | 174 | 169 | 175 |

**Energy (fatigue)**

| Arm | d1 | d2 | d3 | d4 | d5 | d6 | d7 | d8 | d9 | d10 |
|---|---|---|---|---|---|---|---|---|---|---|
| untrained | 149 | 461 | 453 | 445 | 450 | 466 | 473 | 460 | 474 | 465 |
| frozen | 307 | 443 | 415 | 417 | 418 | 436 | 452 | 421 | 411 | 409 |
| trained | 210 | 279 | 280 | 296 | 277 | 270 | 310 | 308 | 302 | 319 |

| Arm | person-ticks in hunger-or-thirst pain band |
|---|---|
| untrained | 998580/1335926 = 0.747 |
| frozen | 143570/2831715 = 0.051 |
| trained | 109945/2880000 = 0.038 |

## Accepted controls by control

Totals over the 20 episodes (per living person-day in brackets).

| Arm | TurnLeft | TurnRight | StepForward | StepBack | StepLeft | StepRight | Take | Drop | Use | Gesture | Sleep | Wait | decisions |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| untrained | 20318 (18.3) | 24426 (21.9) | 22331 (20.1) | 26096 (23.4) | 27403 (24.6) | 16424 (14.8) | 494 (0.4) | 951 (0.9) | 2215 (2.0) | 26986 (24.2) | 25373 (22.8) | 25378 (22.8) | 247482 |
| frozen | 20290 (8.6) | 47645 (20.2) | 110127 (46.7) | 0 (0.0) | 48 (0.0) | 586 (0.2) | 0 (0.0) | 0 (0.0) | 25394 (10.8) | 0 (0.0) | 2452 (1.0) | 45016 (19.1) | 364352 |
| trained | 19000 (7.9) | 59777 (24.9) | 183413 (76.4) | 0 (0.0) | 51 (0.0) | 398 (0.2) | 0 (0.0) | 0 (0.0) | 24230 (10.1) | 0 (0.0) | 2749 (1.1) | 22540 (9.4) | 346638 |

## Causes of death

Read from the last living tick (thirst at UN1's damage level 900, nutrition below the starvation level, both, else the legacy cause); the legacy body labels every health loss "starvation".

| Arm | deaths | causes |
|---|---|---|
| untrained | 223 | thirst 157, thirst+starvation 44, starvation 22 |
| frozen | 16 | thirst 12, thirst+starvation 4 |
| trained | 0 | none |

Weights: untrained `3450f17619db4f65...`; frozen `e361f5740869bb4f...`; trained `b98d3dbb3d70a9ca...`. Rollout time 15 s.
