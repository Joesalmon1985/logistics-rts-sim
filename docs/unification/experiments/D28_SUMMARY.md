# D28 summary for the owner (4 Dec 2026)

What you asked for (owner direction D28, WP1-WP6, and the mid-run addendum A1-A7; register D28.1-D28.16), what was done, and what needs your decision. Every number below comes from the document named next to it (all under `docs/unification/experiments/`). Current `unity/poc` head: see `git log` (the daytime D28 work ended at 311edfc; set C, the bread-chain diagnosis, BreadPlan, the set C long runs and the evening work are in the sections "Set C" and "Evening of 4 Dec").

The brain in every run is the hand-written heuristic reference brain. Nothing here is learned, evolved or emergent behaviour. Long-run results come from at most two seeds per arm and one 3,000-day run.

## Against each work package

| item | asked | result | status |
|---|---|---|---|
| WP1 | Profile the real sim at 12-1,200 people, minimal against fully instrumented | Done on six sizes and six modes (`D28_PERF_BASELINE.md`). Cost per person-tick is flat (about 23-28 us), so cost is linear in population. The heuristic planner was about 84% of a tick. Each ever-lived person kept 0.49 MB that was never released, so a 30,000-day run could not finish for memory (about 70 GB at 350 living). | met |
| WP2 / A5 | Exact optimisations of measured bottlenecks | Three batches; every bench hash equal to the WP1 baseline at all six sizes (`D28_PERF_OPTIMISATION.md`). Planner memos and indexes, sparse mind maps, the living roster, history-independent ticks. Every cache has a cross-check mode (`--memo-check 1`). No approximation and no reduced intelligence. Idle like-for-like result in A6 below. | met |
| WP3 | Long-duration research mode | `god-train research` with streamed, resumable, identity-checked checkpoints, lineage records, statistics, a bounded event log, a memory monitor, presets; parallel batches, cross-run comparison tables, replay from a checkpoint, summaries (`D28_LONGRUN_AUDIT.md`, `D28_LONGRUN_RUNBOOK.md`). A resumed run writes the same files as the continuous run. | met |
| A1 | Release of the dead in research mode, after proof | Proven and on by default in research mode only: 15 lockstep test cases; 300-day runs on three worlds with the live hash equal on 300 of 300 day ends and output files byte-identical (`d28/b3_release_evidence.md`); at 1,000 days all compared files byte-equal against the retained build (`D28_LONG_EXPERIMENTS.md` section 3). Off for ordinary runs, tests and pins, so no pin moved. | met |
| A2 | Overlay off in heuristic-only research, only if inert | The overlay draws no random numbers, is read by no rule or decision and emits no events; tests confirm it. Off by default in research mode only, refused for mixed and trained brains, code preserved. | met |
| WP4 / A3 | Phase 3 planner; agricultural upper bound first | Bound (`god-train chain-bound`): a perfect wheat -> flour -> bread chain gives **5.8 nutrition per labour tick at 6 portions** (2.6x infinite forage), **1.27 at 1 portion** (0.57x infinite forage). Candidate sets A-D for you (R139). Planner slices behind switches, all off by default; six retired; the rest form P' (`D28_PHASE3_RESULTS.md`). | bound met; productive economy **not met** |
| WP5 / A4 | 300-, 1,000-, 3,000-day experiments on frozen builds | 12 runs to 300 days, 5 to 1,000 days, 1 to **3,000 days**; no extinction; builds labelled B1-B4 (`D28_LONG_EXPERIMENTS.md`). Results below. | met |
| A6 | Idle-machine benchmark, 30,000-day estimates at 72/450/600/1,200 | Done at 575d72e against the WP1 binary rerun idle on the same machine (`D28_PERF_OPTIMISATION.md` "Final idle-machine benchmark (A6)", `d28/a6_*.csv`). Supersedes all earlier loaded-machine timings and `d28/b3_estimate_30k.md`. | met |
| A7 | Event-driven processing or exact batching? | Neither is worthwhile now: per-tick work outside decisions is about 3-4% of a day. The next gains are exact work inside decisions (planner residue, perception, path reuse). | met |
| WP6 | Audit genetics, learning and culture | Done (`D28_EVOLUTION_AUDIT.md`). Heritable variation that reaches behaviour is almost only fertility, health, lifespan and curiosity; the Hawk/Dove label is redrawn for every newborn; a trait-scale mismatch keeps the genetic share of personality near 1-2%. Most readiness gates for neural work are not met. Neural training stayed paused. | met (audit) |
| Acceptance | Final full suite | At 575d72e, run alone (`wt-lrs-d28-perf/out/suite_final2.txt`): God.Sim 684/684; God.Runner 1,006 passed, 1 skipped, 2 failed: the known gate `H1_H2_H3` and the machine-sensitive `Motor_Scale_NoAllPairs` (ratio 2.3005 against 2.3; fails the same way on the WP1 binary; R153). Neither weakened. Re-checked at 311edfc. No pin moved. | **met with two recorded exceptions**, not clean |

## Set C (owner D29, late 4 Dec; `D28_PHASE3_RESULTS.md` "Set C")

**What changed:**
- Bread nutrition 400 -> 800.
- Wheat 3 -> 6 a tended plot.
- Labour halved on the bread chain's four recipes: bread, bread from flour, flour and charcoal.

**Bound:** a perfect flour-bread chain now gives 14.0 nutrition per labour tick at 6 portions (6.25x infinite forage) and 3.29 at 1 portion (1.47x), as predicted.

**What did not change:** the economy. The autonomous economy still does not out-feed foraging in either forage regime.
- Bread was baked on 3 of 140 seed-runs; flour never.
- Made food stays 2-4% of eating.
- The default brain's survival and births moved within seed noise.

**What blocks it** (planner agent's link-by-link trace, evening of 4 Dec; `D28_PHASE3_RESULTS.md` "Set C diagnosis"; no code, switch or pin changed):
- **With default behaviour, the chain stops before anyone touches the wheat.** Bread is never even considered on the traced seed: the bakery is not known or reachable (63%), an input is unknown (30%; water needs a known vessel, which the planner looks for one level too deep), or the recipe is unknown (7%). 73% of the harvested wheat is still in the field bins at day 30 (farms:4, 10 seeds).
- **With the planner bundle P', it stops at the take.** People who planned to take wheat stood at a field bin with wheat on 199 person-ticks, and on every one the wheat lot (14-18 units) was too heavy to lift whole; the rule only allows taking a whole lot. This is the carry-sized TAKE question (question 2), now measured.
- **With the WaterCarry switch,** wheat is taken, then the chain stalls at making a water vessel (needs clay) and bread loses to resting and crop work.
- **No one mills flour** because flour has no value as a goal in the hand-written brain.
- **No switch or combination helps:** 11 arms on the plain world and 4 on farms:4, 5 seeds x 15 days, both regimes: bread on at most 2 of 5 seeds, never with finite forage, never flour. Nothing flipped.
- **The forage-only arm moved** because its valuation reads the new catalogue (bread worth more, cheaper labour) and changes its non-food choices from day 1; forage physics did not change.

**The brain change was then tried (BreadPlan, agent report; `D28_PHASE3_RESULTS.md` D7).** A new switch, off by default, lets a person plan the water vessel as an ordinary step and gives flour and other in-between goods a value from what they are used to make. It opened the first links: flour was milled for the first time (on 3 of 5 seeds) and many more people went for the wheat (39 takes against 5). But **no bread was baked** (36 units on 1 seed before, 0 after), people spent their time on charcoal, clay and logs instead, and survival and births fell a little. It stays an experiment, not part of any default.

**Why it still stops: the take rule.** Even with the planning fixed, people who wanted wheat found every lot in the field bin too heavy to lift whole (427 times against 6 times it fitted); only 15 of 285 planned takes happened.

**The one decision that unblocks bread: may a person take a carry-sized part of a lot instead of the whole lot (question 2)?** Today the rule only allows taking a whole lot, and field-bin wheat lots grow beyond what one person can carry from about day 8. *Default: unchanged.*

**Long runs on set C (build B5, agent report; `D28_LONG_EXPERIMENTS.md` section 6):** C2 (seed 900002) ran to day 806 and C1 (seed 900001) to day 702; no extinction. **No flour or bread was made in either run**, no crop was planted after day 300, and goods made per person still fall after the founders. Living at day 300 was 464 and 466, against 437 and 442 in the earlier runs, but those were on other builds with one seed each, so the difference cannot be put down to set C.

**Pins:** one recorded re-pin (R158); nothing else changed. No default behaviour was switched on.

## Evening of 4 Dec: what you can now look at

- **Watch the island in Unity.** A 3D view that replays recordings or runs the real simulation live (the same code and the same state hash as god-train, proven by a test). How to start it, controls and first-minute checks: `docs/unification/UNITY_LIVE_VIEW.md`. **No one has run it in a window yet**; it was checked in the editor and headless. The developed world runs at about 140 ticks/s in the player, about 9 s per sim day (agent report, shared machine).
- **History of the long runs in the browser.** The replay viewer has a History tab (population, deaths by cause, generations, founder lines, goods per person, food, territory, archetype shares, inherited traits, learning, cost) for the 3,000-day and 1,000-day runs, each labelled with its build, and seven 5-day replays of eras of the 3,000-day run that open from the chart. How to open it: `tools/replay-viewer/README.md`. The lead checked it in a browser.
  - The set C runs (build B5) are in it too, labelled "B5 (set C)", with a "compare with" control that draws the earlier run of the same seed dashed on the population, made-food and crafted-goods charts, and an eighth replay, days 801-805 of the set C run (generation about 32). The long-run agent checked these in the browser; the lead checks them again after merging.
- **One health command.** `AgentScripts/sim-health.ps1` checks determinism, save/load, the cross-checks, release of the dead, the invariants every day and the vital signs in about two minutes and says PASS or FAIL. PASS before and after set C. It found two invariant checks that were themselves wrong (fixed, no simulation change; R154, R155).
- **Questions for you from this evening:** try the windowed player; incremental GC off (+13% speed, possible stutter) and IL2CPP (not installed); whether to commit about 100 Unity-generated `.meta` files.

## Headline numbers

- **Speed, like for like on an idle machine** (steady s/day, final code against the WP1 binary rerun straight after; `D28_PERF_OPTIMISATION.md` A6): 72 people 2.342 -> 1.131 minimal (2.07x), 0.896 research (2.61x); 450 people 16.553 -> 5.506 (3.01x), 5.162 (3.21x); 600 people 20.642 -> 7.174 (2.88x), 6.746 (3.06x); 1,200 people 39.814 -> 14.352 (2.77x), 13.166 (3.02x). Final hashes equal WP1 at all six sizes.
- **Memory:** live heap at 1,200 people 604.3 -> 99.6 MB (minimal). Over 1,000 days of C2 the research build stays flat at 53-55 MB, against 87 -> 427 MB with the dead retained; checkpoints 8.8-9.4 MB against 99-112 MB (`D28_LONG_EXPERIMENTS.md` section 3).
- **30,000-day estimates, research configuration, idle** (A6, one process, a checkpoint every 100 days): 72 living 8 h; 450 living 44 h (1.8 days); 600 living 57 h (2.4 days); 1,200 living 112 h (4.7 days), with heap 1.1 GB and a 105 MB gzipped checkpoint at day 30,000. WP1 needed 303 h at 1,200 and could not finish for memory; with the dead retained the 1,200 case would need about 38 GB.
- **Longest completed simulation: 3,000 days** (C2, seed 900002, build B2): 118 generations, 14,153 persons ever, 216 living at the end, 3.80 h, peak working set 1.17 GB (`D28_LONG_EXPERIMENTS.md` section 5). Before D28: 300 days.

## What the long runs show (`D28_LONG_EXPERIMENTS.md`)

- **Population plateaus and drifts down; nothing went extinct.** Worlds peak around day 60, fall back by day 120 and plateau. C1 lost 17% and 25% over days 300-1,000; the 3,000-day run went 437 -> 345 -> 236 -> 216 living at days 300 / 1,000 / 2,000 / 3,000.
- **Production collapses and people revert to foraging.** Crafted units per person per 10 days in C1: 0.24 -> 0.01; made food is 0% of nutrition by day 300 in every run; no crop is planted after day 120; no tool ever wears out; territory is frozen from about day 30.
- **Archetype shares return to about thirds** (doves 40-42% -> 30-34%) because every newborn's label is a fresh draw: survival of label holders, not inheritance.
- **Newborn health falls** in every run (32-57 points by day 1,000) and levels off at about 490-530 in the 3,000-day run.
- **The planner arm's early lead does not last:** P' had +20 and +10 alive at day 60, +12 and -12 at day 300; made food still 0% by day 300.

## What did not work

- **Set C did not start a bread economy** (late 4 Dec): no bread in the default brain on most seeds, none in the 300-800-day set C runs, and the BreadPlan experiment made flour but no bread. The take rule is the measured block (question 2).
- **The developed economy does not sustain itself across generations.** This is the main finding. The founders produce; their descendants forage. Why is not yet known; the hypotheses (recipe and station knowledge not passed on in usable form, tools not replaced, crops not replanted, chains not paying against infinite forage) are untested.
- **The productive economy does not out-feed foraging even with the founders.** Final paired runs, 10 seeds x 30 days (`D28_PHASE3_RESULTS.md` section 6): nutrition per food-work tick F (forage only) 2.24, B (defaults) 1.94, P' 2.06. P' loses survival under finite forage (91.5 against 99.0 alive at day 30). No bread in P': wheat stays in field bins because the legality mask tests a TAKE against the whole merged lot. Seven of 46 building types were never used in any final run.
- **Process miss 1: a "default-off" change was not off** (R151). A planner batch 2 line (a9c0824) changed a transient tend-step cost outside its switch until e46a56b. No pin caught it and every output file stayed byte-identical; only the every-day full-state hash comparison between builds found it, and a checkpoint diff localised it. Builds B2-B4 carry it; their simulations are valid but their full-state hashes on those days are not comparable with B1's. Rule now: a default-off change must be proven by an every-day hash comparison against the build before it on at least two presets.
- **Process miss 2: the targeted test sets skipped the static audits** (R152). Every batch merge was verified with targeted filters that did not include the `Static*` audits or `Brain_Budget`; two of them broke in perf batches 2-3 and were caught only by the final full suite at cd9e80b (fixed in 575d72e). Rule now: every targeted set includes all `Static*` audits and `Brain_Budget`, and merge reports name their filter.
- **Earlier timings were taken on a loaded machine** and had to be replaced by the A6 idle benchmark; the loaded 30,000-day figures were 1.3-1.7x the idle estimates (13/73/72/179 h against 8/44/57/112 h).

## Decisions needed from you (defaults in force until you answer)

The full numbered list (thirteen questions) is in `docs/unification/NEXT_RUN_PROMPT.md` "State at hand-over (4 Dec)", "Owner questions to raise". The ones that unblock the most:

1. **Food-chain physics (R139): answered, set C (D29), applied late on 4 Dec** (see "Set C" above). Still open: should portions compound (bread -> ration; a ration is now worth less than its bread), and 8 plots for about 225 founders. *Default: unchanged.*
2. **Take legality:** may the motor's legality mask test a carry-sized TAKE rather than the whole lot? *Default: unchanged.* Now measured: in P' the whole-lot rule forbade every wheat take tried at a field bin (199 of 199 person-ticks); with BreadPlan, 15 of 285 planned takes happened (lots too heavy on 427 person-ticks, liftable on 6). **This is now the first decision to make**: it is the block that stops bread once the planning links are open.
3. **Release of the dead everywhere** (one re-pin batch), and **overlay off outside research mode**? *Default: research mode only.*
4. **Trait scale and heritable personality:** fix the mismatch (moves every pin); then run experiment E1 (heritable heuristic temperament with a null control, 10 seeds x 1,000 days)? *Default: not fixed; E1 not run.*
5. **Land turnover** in long runs? *Default: none.*

## Recommended next steps

1. Your answer on the carry-sized TAKE (question 2); a first windowed look at the Unity live view.
2. A bounded version of BreadPlan's in-between value: value an intermediate only while one of the person's own plans needs it (not tried yet), so labour is not pulled into charcoal, clay and logs.
3. Continue the two set C long runs from day 800 and day 700, and compare set C before and after on one build with at least three seeds.
4. Find out why production collapses after the founders, testing the hypotheses one at a time.
5. Next 1,000-day matrix on a frozen set C build, after steps 1-3: C1, C2, C3, C6 and C1 with `--p3 0x3bfccf`, seeds 900001-900003.
6. Exact decision-path optimisation (not event-driven processing).
7. Trait-scale fix and E1 only after your decision; neural training stays paused.
