# Owner direction D28 (4 Dec 2026): long-duration simulation and Phase 3 foundations

Verbatim owner text. This is the authority for the 4 Dec run. Work packages are referred to as D28 WP1 to WP6.

Resume from the verified 3 December checkpoint on unity/poc. Read the latest handover and D27 results.

The next major objective is to make the simulation capable of efficient long-duration, multi-generational experiments, ultimately targeting 30,000 simulated days per run.

Authorise a substantial performance-engineering work package alongside initial Phase 3 heuristic improvements. Neural training remains paused.

## WP1 — Establish performance baselines

Profile the actual simulation on the final catalogue using Release builds.

Benchmark populations of 12, 72, 225, 450, 600 and 1,200, where practical.

Measure:

* Simulation ticks per second.
* Living person-ticks per second.
* Real seconds per simulated day.
* CPU utilisation.
* Memory consumption and growth.
* Allocations and garbage collection.
* Perception, pathfinding, planning, body, economy and relationship processing costs.
* Observer, recording, hashing and serialization overhead.

Compare minimal headless execution against fully instrumented execution.

Use identical seeds and configurations. Run performance benchmarks without competing workloads.

Do not assume bottlenecks before profiling.

## WP2 — Performance optimisation

Prioritise measured bottlenecks.

Investigate spatial indexing, incremental perception, cached recipe dependency graphs, path reuse, redundant planning, sparse relationship structures, indexed construction sites, allocation reduction and efficient inventory access.

Investigate mathematically equivalent batching of body, need, crop and resource updates.

Preserve deterministic state hashes for exact optimisations.

Do not change physical rules, reduce population artificially, reduce meaningful observations or weaken tests simply to improve benchmark results.

Investigate event-driven processing as a potential future architecture. Introduce it only with convincing equivalence tests or as a clearly distinguished experimental mode.

Report measured speedups after each meaningful optimisation.

## WP3 — Long-duration execution

Provide a minimal-output headless research/evolution mode that can run 1,000, 3,000 and eventually 30,000 simulation days.

Retain identical world physics and AI rules.

Support:

* Periodic resumable checkpoints.
* Deterministic save/load continuation.
* Configurable aggregate statistics.
* Bounded event recording.
* Compact historical NPC and lineage records.
* Memory growth monitoring.
* Selective detailed replay recording from saved checkpoints.
* Independent parallel simulation workers.

Investigate and eliminate unnecessary retention of dead NPC brains, obsolete relationships and historical working state, while preserving important lineage information and required mechanics.

Audit integer counters, identifiers, tick arithmetic and serialization for long-duration correctness.

Do not retain every tick of every person's history in memory.

## WP4 — Phase 3 productive intelligence

Authorise initial bounded Phase 3 work.

Prioritise generic planner support for:

* Planting, tending and harvesting crops.
* Complete food production chains.
* Physically accounted water.
* Food storage and spoilage.
* Tool selection and lifetime productivity.
* Level upgrades and MinLevel recipes.
* Smelting and metal production.

Use developed scenarios to isolate these capabilities before requiring primitive factions to bootstrap everything.

The objective is to demonstrate that an advanced economy can feed itself more efficiently than a population relying entirely on foraging.

Measure the resulting changes in time budgets, resource consumption, food productivity, survival and reproduction.

Do not assign professions or introduce central faction intelligence.

## WP5 — Longer experiments

Retain short regression experiments.

Run longer 300-day and 1,000-day experiments where the measured throughput permits. Attempt 3,000-day runs if practical.

Treat 30,000 days as the eventual engineering target, not a requirement to consume the entire current development budget.

Compare normal personalities, Hawk/Dove/Retaliator mixtures, scarcity, wilderness and developed scenarios.

Track successive birth cohorts, generations, lineage survival, personality distributions, production, territory, population stability and extinction.

Distinguish assigned personality, observed behaviour, lifetime learning, inherited traits and cultural transmission.

Do not describe repeated hand-written heuristic behaviour as evolved intelligence.

## WP6 — Future evolutionary infrastructure

Audit the existing genetic, learning and cultural transmission architecture.

Identify how inherited characteristics, mutable neural parameters, reproduction and lifetime learning should interact in future experiments.

The goal is eventual evolution of increasingly capable NPC intelligence through many generations of actual physical and social experience.

Do not resume large-scale neural training until the reference policies, observation/action encoding and long-duration execution infrastructure are ready.

## Acceptance and handover

Maintain all existing verification guarantees and regression thresholds.

Record:

* Before/after performance measurements.
* Memory scaling over population and duration.
* Determinism and save/load equivalence.
* Longest completed simulation.
* Long-term population, economy and lineage results.
* Updated autonomous catalogue coverage.
* Remaining physical mechanics and heuristic blockers.
* Estimated runtime for a 30,000-day simulation at measured throughput.

Prioritise meaningful verified speed improvements and functioning productive intelligence over adding further superficial catalogue content.

Update the existing register, checklist, DEV_LOG and NEXT_RUN_PROMPT. Push verified checkpoints to unity/poc.

Do not force a particular evolutionary outcome or economic strategy.

The ultimate objective remains a physically grounded, self-developing civilisation containing independently learning and evolving NPCs.
