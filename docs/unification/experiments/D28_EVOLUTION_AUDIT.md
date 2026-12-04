# D28 WP6: audit of the genetic, learning and cultural-transmission architecture

Read-only audit at HEAD b1d98b9 (unity/poc, 4 Dec 2026). Nothing was built, tested or run for this document; every claim comes from reading code and docs. Line numbers are at HEAD. The working tree had uncommitted D28 WP1 probe edits in BrainDecider.cs, HeuristicPolicy.cs and UnifiedHooks.cs, which shift lines there. Paths are relative to `Assets/God/Sim/` unless they start with `DotNet/` or `docs/`.

Status words used throughout:
- **RUNS**: exists in code and is active in the current D27-style heuristic runs (`god-train heuristic`, Brain.Kind 3).
- **DORMANT**: exists in code but has no behavioural effect in those runs (computed but unread, inert, or only reachable from tests or neural kinds).
- **DOC**: designed in docs/stage4 only.
- **ABSENT**: neither designed nor built.

## Summary table

| # | Mechanism | Status | Evidence |
|---|---|---|---|
| **Inheritance** | | | |
| 1 | Diploid genome (64 loci on 8 chromosomes), crossover, mutation (40 per 10k allele copies, step 1-24), keyed `Rng` forks | RUNS | `Population/Genetics/Genome.cs:100-148`; `GeneticsTuning.cs:11-17`; `Population/Households/LifeCycle.cs:401-414` |
| 2 | Genetic Fertility, Health and Lifespan phenotypes acting on conception, birth risk and maximum age | RUNS (the only heritable variation that clearly reaches fitness) | `Unified/UnifiedLife.cs:264,290`; `LifeCycle.cs:425,471-474`; `Households/Founders.cs:92-93` |
| 3 | Genetic Strength, Endurance, Size and Perception phenotypes | DORMANT in unified physics: computed, read by no unified rule; strike attack comes from the held item; carry strength is a constant | `Genome.cs:231-242`; `Unified/Interactions/EffectHandlers.UN8a.cs:73-80`; `Unified/UnifiedTuning.UN5.cs:24` |
| 4 | 12 genetic temperament traits (`Npc.Traits`, -100..100) feeding the heuristic personality | RUNS but nearly inert: a scale mismatch keeps the genetic share of personality variance near 1-2% (section 1.3) | `Genome.cs:218`; `Population/PopulationState.cs:180-184`; `Unified/Percept/Percept.UN2.cs:247`; `Unified/Brain/Heuristic/HeuristicMind.cs:22-36` |
| 5 | The same traits scaling need rates (Social, Fun, Comfort) | RUNS but saturated: the code assumes 0-1000, so every person gets the same clamp | `Unified/Needs/Needs.cs:66-74` |
| 6 | Genetic Curiosity phenotype setting the chance of learning by observation and by being taught | RUNS | `Founders.cs:90`; `Unified/Brain/Brain.cs:125`; `Unified/Motor/Social4.cs:42` |
| 7 | 40% of each heuristic personality value from a keyed per-person draw | RUNS: assigned, not heritable | `HeuristicMind.cs:24`; `Brain/Heuristic/HeuristicPolicy.cs:73` |
| 8 | Hawk/Dove/Retaliator archetype (`--archetypes 1`) | RUNS (experiment option only): assigned to founders **and to every newborn** by a fresh keyed draw, never inherited | `HeuristicMind.cs:37-45`; `HeuristicPolicy.cs:73` |
| 9 | Brain kind and network weights | Per game, not per person: one policy (or a `MixedPolicy` keyed by person id) with one weight set; not inherited | `Unified/Brain/BrainRuntime.cs:64-110`; `Brain/Heuristic/MixedPolicy.cs:10-30` |
| 10 | Pedigree, true relatedness r, generation, genome hash, `GeneMutated` and `NpcGenome` events | RUNS (measurement); hashed | `Genome.cs:247-303`; `Founders.cs:96-100`; `LifeCycle.cs:428-454`; `Population/PopulationModule.cs:417` |
| 11 | Paternity and mate formation: co-sleeping bond plus a night encounter (`--paternity 1`, the default), daily fertility draw, no kin-avoidance rule | RUNS | `UnifiedLife.cs:148-201,257-300`; `DotNet/God.Train/Heuristic/HeuristicRun.cs:74,218` |
| 12 | Faction (the mother's, fixed for life) and kin beliefs from birth cues | RUNS | `LifeCycle.cs:418,431-444` |
| 13 | Goods or title passed at death | ABSENT by design (D9.13): carry spills, buildings have no owner. Infrastructure persists physically ("niche inheritance" by place) | `Unified/UnifiedHooks.cs:64-71` |
| **Lifetime learning** | | | |
| 14 | Knowledge bits (interactions, recipes, designs) from own success; they gate action | RUNS | `Brain.cs:90-97`; `UnifiedLife.cs:335-341`; `HeuristicPolicy.Make.cs:145` |
| 15 | Practice (6 activity slots, +8 per use, up to 40% faster) | RUNS | `Unified/Interactions/Practice.cs:21-61`; `UnifiedTuning.S4.cs:18` |
| 16 | Strike and evade practice (D27 batch C) | DORMANT: the heuristic does not plan training (R128 (5)) | `EffectHandlers.UN8a.cs:102,141` |
| 17 | `BrainState.Skill` (8 groups) | DORMANT: written, read by no rule found | `Unified/Brain/BrainDecider.cs:245-246` |
| 18 | Heuristic beliefs: places, terrain map, told places, trust, grudges, familiarity, need-rate estimates, tool-use credit, refusal memory | RUNS | `HeuristicMind.cs:258-416`; `HeuristicPolicy.cs:287` |
| 19 | Personality changing with experience (D14.3 "by experience") | ABSENT: set once at the first decision, never written again | `HeuristicPolicy.cs:73` |
| 20 | Creatures-style association overlay (reward from change in own needs) | RUNS for every person (default on, cost paid) but inert under the heuristic, which ignores the bias; active only for neural kinds | `BrainDecider.cs:33-41,63-71,82`; `UnifiedTuning.UN6.cs:24-32` |
| 21 | Network weight updates within a life | ABSENT. Offline ES, BC and DAgger train one shared vector over short episodes | `DotNet/God.Train/Learn/Learners.cs:25,154-219` |
| 22 | Learning ends at death | Behaviourally yes; in memory no: `HMinds`, `Overlays` and dead `Npc` objects are never removed | `Unified/UnifiedState.S3.cs:45,64-69`; `UnifiedState.UN6.cs:35,56-68` (no remover found) |
| **Cultural transmission** | | | |
| 23 | Learning by observation (interaction, recipe or design completed within 6 nodes) | RUNS | `Brain.cs:108-135`; `UnifiedTuning.UN6.cs:38-40` |
| 24 | TEACH gesture naming a recipe or design (the heuristic chooses it) | RUNS | `Social4.cs:22-45`; `HeuristicPolicy.Social.cs:348-376` |
| 25 | Told places: decaying beliefs that keep their source | RUNS | `HeuristicMind.cs:153-160,338-340` |
| 26 | Imitation bias written into the overlay when taught | DORMANT under the heuristic (see row 20) | `Brain.cs:132,138-155` |
| 27 | Named cultural traits, norms, prestige and conformity bias (`CultureStore`) | DOC (M11); code has only `Culture/AdoptionTest.cs` | `docs/stage4/CULTURAL_TRANSMISSION_DESIGN.md` §3, §8 |
| 28 | Faction norms, shared doctrine, information tokens | ABSENT (tokens blocked: "information mechanic not built") | `docs/unification/NEXT_RUN_PROMPT.md` (3 Dec state, blocked rows) |

**One-line verdict.** The genome and the genetic pedigree are real and deterministic. The cultural channel for recipe and design knowledge is real. But the heritable variation that reaches behaviour today is almost only fertility, health, lifespan and curiosity. The hawk/dove label that drives the D27 differences is redrawn for every newborn, so nothing behavioural that is hand-assigned can respond to selection.

## 1. Inheritance today

### 1.1 What a child receives

- **Genome.** It is made at birth from one gamete of each parent.
  - Stream: `Rng.Fork("conceive", childId)` (`LifeCycle.cs:401-414`).
  - Each gamete picks a random starting copy per chromosome, crosses over with 150 permille per gap, then mutates each allele copy with 40 per 10,000 (biased down on the health loci) by a step of 1-24 (`Genome.cs:117-140`).
  - Expected mutations per child: 128 copies x 0.004 ≈ 0.5.
  - Fallback: if either parent lacks a genome, or `Genetics.Fixed` is set, the child gets a fixed founder genome (`LifeCycle.cs:406`).
- **Phenotype.**
  - Birth part (appearance, 12 temperament traits, instinct gains, LearnRate, ForgetRate, Curiosity): genotypic value plus developmental noise from `Fork("develop", id)` (`Founders.cs:82-90`, `Genome.cs:212-228`).
  - Physical part: fixed at adulthood, with a childhood-nutrition penalty (`LifeCycle.cs:188`).
  - Maximum age: `MaxAgeBase + Lifespan ± jitter` (`Founders.cs:92-93`).
- **Kin and faction.** The child takes the mother's faction (`LifeCycle.cs:418`). It joins her household. It gets kin beliefs from the birth cues, and the believed father may differ from the biological one (`LifeCycle.cs:430-444`).
- **Brain state.** It starts empty and innate: no recipes, designs, memory, skill or overlay entries. Nothing is copied from an adult (R83) (`BrainState.UN6.cs:43-51`; `UnifiedLife.cs:355-359`: "Children start with none").
- **Heuristic mind.** It is created at the child's first decision, with an empty memory and terrain map (`HeuristicPolicy.cs:71-77`). Its personality is seeded from the child's own trait observations (genetic) and a keyed draw on the child's id (not heritable).
- **Goods.** None. **Title.** None.

### 1.2 What the scenario assigns instead

- **Founders.**
  - Genomes are independent: `Fork("genome-founder", id)`, each allele a sum of 4 draws (`Founders.cs:31-32`).
  - Ages and sexes come from keyed draws, then households are formed.
  - Developed scenarios grant every recipe and the listed designs to adult founders (`HeuristicRun.cs:259-268`).
  - Gear goes to selected founders.
  - The experiment options set the personality: archetypes, offsets and spread (`HeuristicMind.cs:37-46,68-83`).
- **Archetype for children too.** The archetype arm applies to every mind seeded "from now on" (`HeuristicPolicy.cs:47-48,73`), newborns included, by an independent draw. A hawk's child is a hawk with probability 1/3, whatever its parents were.

### 1.3 The temperament scale mismatch (a finding; verify with a test before changing)

- **Producers:** the traits are -100..100 (`PopulationState.cs:180`, `Genome.cs:218`, and pre-M4 `PopulationModule.cs:71`). They go into Obs unchanged (`Percept.UN2.cs:247`).
- **Consumers:** three readers assume 0..1000 with a centre at 500:
  - `HeuristicPersonality.Seed` clamps the trait to 0..1000, which erases every negative value. It then mixes `0.6 x trait + 0.4 x draw(0..1000)` (`HeuristicMind.cs:23-24`).
  - `Needs.Multiplier` uses `(trait - 500)` (`Needs.cs:66-74`).
  - `BrainDecider.Temperature` also uses `(trait - 500)` (`BrainDecider.cs:139-143`; neural kinds only).
- **Consequences, by arithmetic:**
  - Aggression, Forgiveness, Patience, Trust and Nurturing lie in about 0..460. Risk aversion, built from `1000 - Boldness`, lies in about 540..1000.
  - The genetic term spans at most 60 permille; the draw spans 400.
  - Estimate: genetic sd ≈ 17 against draw sd ≈ 115. So genes explain about 2% of personality variance. Times a trait heritability of about 0.4-0.55 (the gene-map design, `Genome.cs:72-79`), the parent-offspring signal in personality is about 1%.
  - Need multipliers: the Social rate always gets the minimum temperament term; Fun and Comfort always get the maximum.
- **Why it matters:** heritable personality is functionally absent. That is why WP5 cannot expect inherited personality to change over generations, whatever selection does.
- **The fix is a mechanics change:** it moves the D18 and D27 pins and needs an owner decision (Q1).

### 1.4 Is anything heritable under selection in current runs?

- **Yes:**
  - Fertility (daily conception chance, end of the fertile window);
  - Health (newborn health, maternal and infant birth risk);
  - Lifespan (maximum age);
  - indirectly Curiosity (faster knowledge uptake);
  - inbreeding depression through the dominant health loci.
  Selection on these is real and physical. No observer measures it (section 4).
- **Not in practice:** behaviour. The behavioural differences D27 found (doves 0.91-0.92 survival against hawks 0.36-0.53) act on a label that is redrawn every birth. Differential survival shifts the archetype mix among the living within one generation only; each new cohort starts again at 1/3 each.
- **Generation time:** D27 Y2 reached 6 generations in 120 days (`docs/unification/experiments/D27_BEHAVIOUR.md:731-764`), about 20 days per generation. 1,000 days is about 50 generations; 30,000 days about 1,500.

## 2. Lifetime learning today

Everything below is built only from the person's own percept and results, and it dies with the person behaviourally.

- **Knowledge (RUNS).**
  - It is learned from own success (`UnifiedLife.cs:335-341`; `BrainDecider.cs:237-249`), by observation and by teaching (section 3).
  - It is never forgotten, and it gates action: an unknown design is NotKnown, and the heuristic's `KnowsRecipe` check applies.
  - Capacity: recipe bits 128, with 122 recipes in the catalogue (`Unified/Schema/BrainState.cs:49`). That leaves 6 bits of headroom before `Knowledge.Learn` silently returns false (`BrainState.cs:99-105`).
- **Practice (RUNS).** It speeds the practised activity by up to 40%. Six slots; the least practised is replaced (`Practice.cs:36-61`). Comparative advantage can come from it; nothing assigns it.
- **Heuristic beliefs (RUNS).** Memory of up to 192 places, terrain known per lattice node, told places (16), trust (-1000..1000) and broken promises per person, grudges with reasons, familiarity (12), need-rate estimates (`HeuristicPolicy.cs:287`), tool-use credit (R132, `HeuristicPolicy.Make.cs:957,983`), refusal and give-up timers, crop beliefs and road beliefs. These are learned world models. They do not change the decision weights.
- **Personality (ABSENT as learning).** `HeuristicMind.P` is written once (`HeuristicPolicy.cs:73`). Only `OutsiderHostility` and grudges move with experience (`HeuristicPolicy.Combat.cs:117-128`).
- **Overlay (RUNS, inert under the heuristic).**
  - The per-person `AssociationStore` is credited with the change in the person's own needs at every decision. Its traces open and decay (`BrainDecider.cs:63-71,93-100`), and it is saved and hashed.
  - The heuristic never reads `Bias`, so in D27 runs this learning has no effect but still costs time and memory.
  - Under the V2/V3 networks it biases the control head: the only lifetime learning that changes neural behaviour.
- **`BrainState.Skill` (DORMANT).** Incremented, never read (`BrainDecider.cs:245-246`).
- **Weights (ABSENT within a life).** The design doc fixes this: "the network never writes to the store, and its weights are fixed during a run" (`docs/stage4/NPC_LEARNING_DESIGN.md:454`).
- **After death.**
  - No removal path was found for `UnifiedState.HMinds`, `UnifiedState.Overlays` or `Population.Npcs` entries.
  - Each `HeuristicMind` holds three arrays per lattice node (`HeuristicPolicy.cs:74`; sbyte + byte + long = 10 B per node). At 47,961 nodes (`docs/unification/heuristic/s1/S1_REPORT.md:35`) that is about 0.48 MB per mind; at the 99,225 nodes named in PHASE2_REPORT:326, about 1 MB.
  - Estimate, not measured (WP1 should confirm): 1,200 living people is 0.6-1.2 GB of terrain arrays alone; 6,000 minds ever (about 1,000 days at D27 birth rates) is 3-6 GB if never dropped. This is the largest WP3 retention risk this audit found.

## 3. Cultural transmission today

- **Observation (RUNS).**
  - Trigger: an own success (an interaction kind), a recipe run or a site action (a design).
  - Who can learn: every awake person within 6 nodes who does not yet know it.
  - Chance: `300 x (7 - d)/7 x Curiosity/1000` permille, x2.5 inside a teaching window. The draw is keyed by observer, tick and actor (`Brain.cs:108-135`).
  - The source is recorded as Observed or Taught, with `From`.
- **TEACH (RUNS).** The heuristic's Tell goal picks a known recipe or design as its topic (`HeuristicPolicy.Social.cs:348-376`). The addressee must be within 2 nodes. It learns with `350 x Curiosity/1000`, recorded as source Told (`Social4.cs:34-45`; `UnifiedTuning.S4.cs:8-10`). D27 founder rows count teaches (`DotNet/God.Train/Heuristic/FounderReport.cs:57`).
- **Told places (RUNS).** A told place is kept as a belief with its source; it may be stale and it decays. Nothing is copied from the speaker's memory (`HeuristicMind.cs:153-160`).
- **Channels.** All three are vertical, oblique or horizontal by whoever is near: kin and non-kin alike. Founders' recipe knowledge is a scenario grant; children rebuild it only through these channels. This is the one place where something other than genes crosses generations and shapes behaviour.
- **Not present:**
  - copying of habits or values;
  - conformity or prestige bias;
  - norms;
  - faction-level beliefs;
  - innovation of new recipes (the catalogue is fixed);
  - information tokens.
  The Stage 4 `CultureStore` (M11) and the legacy `Learning/Imitation.Copy` (used by legacy `Orgs/Education.cs:159`) are not part of unified decisions.

## 4. Measurement for WP5

### 4.1 What the current observers can tell apart

| Quantity | Separable now? | Where | Gap |
|---|---|---|---|
| Assigned personality | Partly | Founder rows carry `archetype` (`HeuristicRun.cs:801-802`). The trace carries 5 of 9 personality values per person as first seen (`DotNet/God.Train/Trace/TraceExporter.cs:320-332`; recordings only) | No personality values in run JSON; no archetype for born persons; the draw part and the genetic part are not separated |
| Observed behaviour | Founders only | `FounderReport.Classify`, arbitrary thresholds (`FounderReport.cs:10-43`) | Not computed for born persons; no per-generation tally |
| Lifetime learning | Weakly | `KnowledgeAcquired` events carry `Source` and `From`, but the run consumes only `Told` (`HeuristicRun.cs:430-431`) | No per-person counts by source (Own, Observed, Taught, Told, Start); practice not reported |
| Inherited traits | No | `NpcBorn` has `Generation`, `GenomeHash` and `BioFather`; `NpcGenome` has 10 phenotype values; `GeneMutated` exists (`Population/Households/HouseholdEvents.cs:133-159`). God.Train consumes `Generation` only | No genotypic or phenotypic trait values per person; no parent-offspring table |
| Cultural transmission | Globally only | `res.Social["told_*_learned"]` | No kin and non-kin split of `From`; no spread curve per recipe |

`--lives 1` gives one record per born person: mother, father, maternal `line`, generation, born and died day, cause, children, made goods and strikes (`HeuristicRun.cs:836-845`). But it is held in in-memory dictionaries and written once at the end. `ScoreLine` scores maternal lines only (`HeuristicRun.cs:793`).

### 4.2 The missing fields (compact; each person written once)

1. **`LifeRecord`**, streamed as one NDJSON line at death, plus a closing line for the living at the end of the run. About 300-500 B each, so 6,000 lives is about 3 MB. Fields:
   - **Ids and pedigree:** id, mother, biological father, believed father, birth tribe, generation, born tick, death tick, cause, age at death.
   - **Genes:** genome hash, mutation count, genotypic values (12 temperament traits plus Fertility, Health, Lifespan, Curiosity, LearnRate) and the realised phenotype for the same set.
   - **Personality:** the 9 HeuristicPersonality values, a `personality_source` (genetic+draw, archetype:x, offsets) and the archetype.
   - **Reproduction:** children, children reaching adulthood, grandchildren at death.
   - **Learning:** knowledge counts by source (own, observed, taught, told, start), with taught or told split kin and non-kin by the pedigree; the top-6 practice keys and levels.
   - **Behaviour:** goods made, strikes given and received, coercive acquisitions, exchanges, teaches, the observed-strategy class.
2. **`DayAggregate`**, every N days (N = 10 default) as one row:
   - living by stage and generation;
   - births, and deaths by cause;
   - living descendants per founder line, counted through both parents (lineage survival and extinction);
   - mean and sd of each of the 9 personality values and the 5 key phenotypes, for the living and for the newborns of the window;
   - archetype shares among the living and the newborns;
   - the share of living adults who know each recipe and design (the cultural spread curve);
   - population per faction and territory.
3. **Offline only, from the LifeRecords:** birth-cohort tables (cohort size, survival to adulthood, mean lifetime reproductive success); parent-offspring regressions (realised heritability); selection differentials per trait per generation.
4. **Constraints:** observer-side only, reading events and minds without writing sim state (as `FounderReport` does). Nothing kept per tick per person. The records replace the in-memory `lives` and `per` dictionaries for long runs.

## 5. The neural side

**Schema state.**
- Obs v1 has 284 values. It includes the raw 12 traits and knowledge words: designs 5, recipes 4 and interactions 8, at 16 bits per value (`Unified/Schema/ObsSchema.cs:70-92`; `Percept.UN2.cs:415-416`).
- Act v1 has 9 heads, 166 logits (`ActSchema.cs:16-25`).
- Gaps from R119-R131 (NEXT_RUN_PROMPT):
  - the design head holds only 32 designs (`PatchPlace` covers for it in the heuristic);
  - no recipe or ware referent to choose among recipes that share inputs;
  - no Armed slot;
  - no vessel fill, crop ripeness or tends, practice, cover or vantage;
  - no per-site outstanding needs and no Site referent;
  - class inputs saturate.
- Gaps this audit adds:
  - (a) Obs shows knowledge of only the first 64 of 122 recipes (4 x 16 bits);
  - (b) the trait field is -100..100 while its consumers assume 0..1000 (section 1.3);
  - (c) the store-shows-3 limit (owner: "not yet") also caps what Obs can carry;
  - (d) recipe-bit headroom is 6.
- Any fix needs Obs v2 and Act v2 with new schema hashes, which invalidates the V1-V3 artifacts.

**Brain interface for per-individual parameters.**
- **Today:** `BrainRuntime` holds one `Policy` per game. `BrainNet` holds one `short[] W` (`Inference/BrainNet.cs:83`). Per-person state is `BrainState`: the recurrent state (64 x int16), memory slots, claims, knowledge bits and skill, capped at 4,096 B (`Unified/Schema/BrainState.cs:46-62`). The overlay store is the only per-person learnable parameter set.
- **What is needed:**
  1. A per-person `Genotype` reference: a heritable parameter vector stored next to the `NpcLife.Genome`, or derived from it (a "policy block" of loci).
  2. `IPrimitivePolicy.Decide` resolving its parameters from the actor id. `MixedPolicy` already shows the dispatch pattern by person (`MixedPolicy.cs:21-30`).
  3. Recombination and mutation of that vector in `LifeCycle.Birth`, from the same `Fork("conceive", childId)` stream.
  4. A separate per-person lifetime delta that starts at zero and is never copied back to the genotype (the Darwinian default, section 6).
- **Cost.** The default shape `284,24,32,64,166` has about 23k int16 weights; the V3 artifact has 23,038 (`Brain/Artifacts/FounderPolicyV3.g.cs`). That is 46 KB per person if every individual carries full weights: 21-55 MB at 450-1,200 living. A float master copy for in-life updates doubles it.
- **Compute.** About 11.7k recurrent multiply-accumulates (MACs) per decision, plus 64 per evaluated logit (`BrainNet.cs:39-42`). This does not change with individual weights, but the cache misses do (46 KB of distinct weights per decision instead of one hot set).
- **The cheaper first step:** a small heritable modulation vector, for example per-head bias or gain, about 100-300 int16, on top of one shared, offline-trained network. That is under 1 KB per person.
- **Dead individuals.** At death, append the genome (128 B) and the parameter vector (or its hash, and the delta from the parents' midpoint) to a lineage archive. Then drop the `HeuristicMind`, the overlay and any weights from live state. Keep the pedigree record (24 B each), which the hash already covers. Reconstruction for replay comes from checkpoints, not from retained minds.

## 6. Recommended architecture

1. **Four stores, kept apart** (`docs/stage4/DESIGN_CONVENTIONS.md:27-31`):
   - **Genome:** the only heritable carrier. Bodies, temperament, learning rates and, later, policy parameters.
   - **Lifetime store:** knowledge, practice, beliefs, overlay and the neural delta. Starts empty; dies.
   - **Culture:** knowledge passed by observation, TEACH and told places; later named norms.
   - **Material:** physical infrastructure only, with no title.

   `Gamete` keeps its contract: it takes a genome and a stream and nothing else (`Genome.cs:89-94`).
2. **Heritable policy parameters as loci, or as a vector that recombines like loci.**
   - For the heuristic: the 9 utility weights (and later the planning budget `MaxDepth`/`MaxExpansions` and the memory cap).
   - For a network: a modulation vector.
   - The operators are the existing crossover and keyed mutation. Mutation is biased toward neither "better" nor any strategy.
3. **Reproduction stays physical.** Who mates comes from co-sleeping bonds and encounters (`UnifiedLife.cs:148-201`), so mate choice falls out of brain decisions. Paternity is biological and can differ from the believed father. There is no fitness function anywhere in the sim; only births and deaths select.
4. **Determinism.**
   - Every draw is forked by a stable key (child id, mother id and day). No draw depends on iteration order or on worker count.
   - Lineage records are written in id order inside the tick.
   - The genome and parameter vectors join the state hash (the pedigree already does).
5. **Write-back rule: Darwinian by default.** Nothing learned is written to the genotype (M4.11, `LifeCycle.cs:388-391`).
   - The Baldwin effect follows without extra code once learning ability (LearnRate, Curiosity, overlay gain, practice gain) is heritable and learning pays physically: selection then favours genotypes that learn well, or that need less learning.
   - Lamarckian write-back (child genotype = parent genotype + a fraction of the parent's lifetime delta) only as a separately labelled experimental arm, never by default.
   - Reason for this default: it is the only option that keeps the owner's distinction between inherited, learned and cultural (D17.3, D21.5) measurable. A Lamarckian default would confound learning with genes, and with culture when the parent learned it from someone else.
6. **Culture stays knowledge, not genes.**
   - Extend it in order: knowledge (now) -> value-bearing items such as "this store is safe" or "this person cheats" (gossip on top of trust) -> named norms (M11), only once the owner wants them.
   - Track `From` kin and non-kin, so vertical and oblique transmission are measured separately from genes.
7. **The heuristic reference policy has four roles:**
   - the permanent baseline arm (D14.6);
   - the founder seed: initial parameter vectors drawn around the hand-tuned defaults;
   - the behaviour-cloning teacher for the Phase 4 shared network;
   - a control sub-population in mixed runs.

   It is not the target. A lineage that drifts away from the heuristic's defaults is a result, not an error.
8. **What the world selects for today** (D27): non-violence first (hawks die of wounds); enough food (scarcity collapses everything); fertility and housing (developed worlds give 1.9-2.5 times the births). Productivity raises survival at 30 days, but not children. By 60 days productive founders starve twice as often, and at 120 days the low-output non-violent lines are the largest (Y2: 18.3 against 12.0 descendants, one seed). So the world now rewards restraint and cheap subsistence, not economic competence.
9. **For selection to act on intelligence** rather than on a hand-assigned label:
   - (a) heritable variation must reach decision competence: planning budget, memory caps, learning rates, utility weights;
   - (b) competence must carry a physical cost, such as more decision time or more food (an owner decision; no free brains, no forced winner);
   - (c) the productive chain must pay in reproduction, which is the D18.1 chain still open in Phase 3 (crops, food storage, the iron chain);
   - (d) runs must last long enough for about 50 or more generations.

   None of these may set a fitness score or reward a strategy.

## 7. Readiness gates before large-scale neural training or evolution

| Gate | Status today | Evidence |
|---|---|---|
| Heuristic reference accepted (D21.3, D14.4) | **Not met** | H1_H2_H3 failing; smelting 0; crops only since R132/R133; 14-17 building types unused (NEXT_RUN_PROMPT, 3 Dec) |
| Obs v2 and Act v2 covering the gap list in section 5 | **Not met** | Act design head 33; recipes visible in Obs 64 of 122; no recipe or site referent |
| Trait scale consistent between producer and consumers | **Not met** | Section 1.3 |
| 1,000-day runs complete | **Not met** | Longest run so far: 120 days (D27 Y1, Y2) |
| Periodic resumable checkpoints and deterministic continuation in long runs | **Partial** | Save/load equality check exists for one save day (`HeuristicRun.cs:847-858`); periodic checkpoints are WP3 |
| Throughput (target: 1,000 days in hours, not days) | **Not met / unmeasured** | D27: 1,033 s and 1,919 s per 120 days, about 9-16 s per day at 340-480 people, instrumented. That puts 30,000 days at about 3-6 single-core days; WP1 will measure properly |
| Dead-state retention bounded | **Not met** | Section 2: minds, overlays and Npcs kept; 10 B per lattice node per mind |
| Compact lineage records written once per person | **Partial** | `--lives` exists, held in memory, no traits or personality |
| Heritable per-person policy parameters | **Not met** | Section 5 |
| Genetics deterministic, seeded and hashed | **Met** | Keyed forks (`LifeCycle.cs:401`; `Founders.cs:31,82`); pedigree hashed (`PopulationModule.cs:417`) |
| Honest brain labelling | **Met** | `Brain.cs:169-197` |
| Knowledge capacity for a growing catalogue | **At risk** | Recipe bits 128 against 122 recipes |

## 8. Proposal: a minimal first evolutionary experiment on the heuristic alone

**E1 "heritable heuristic temperament"** (for the owner; run only once 1,000-day runs work).

**Change, behind a runner option:**
- Default runs stay byte-identical; the change applies only when the option is on.
- The traits are mapped consistently, -100..100 to 0..1000.
- Each of the 9 HeuristicPersonality values is set from the person's genotypic temperament plus the existing developmental noise. The independent 40% keyed draw is dropped.
- Founder genomes stay as they are (independent, spread 64).
- Mutation stays at the existing 40 per 10k. Per trait that is about 1.6% of children with a step of up to about 47 permille.
- No archetypes.

**Arms, on the same seeds (10 seeds, 1,000 days, developed3 and wilderness):**
- **A, heritable:** as above.
- **B, a null control:** identical, except each newborn's 9 values are drawn from the current living adult distribution, so they are not heritable. This separates selection from demographic drift and from the scenario's own pull.
- Optionally **C, A with scarcity**, to see whether selection reverses.

**Measures:**
- mean and sd per value per generation, for the living and for newborns;
- the realised selection differential and the response;
- parent-offspring slope;
- lineage survival per founder line;
- the D27 behaviour counts per generation (strikes, takes, exchanges, teaches);
- population and extinction.

**What it would show:** whether the physical and social world, with no fitness function, moves the frequency distribution of the hand-written policy's utility weights over about 50 generations. For example, whether aggression falls, or whether risk aversion and nurturing rise under scarcity, and whether that differs from the null arm.

**What it would not show:**
- any new behaviour, strategy, plan or skill (the repertoire is the fixed heuristic);
- learning (no write-back);
- evolved intelligence (the decision procedure does not change, only its weights);
- cultural evolution.

A shift in weights is evolution of parameters of a hand-written policy, and must be reported as exactly that. Nothing in the arms names a target value or a winning strategy.

## 9. Owner questions (lead defaults in force until answered)

1. **Trait scale.** Map -100..100 to 0..1000 for the heuristic personality, the need multipliers and the neural temperature? It moves the D18 and D27 pins.
   *Default:* fix it in one labelled re-pin batch before any WP5 generational claim; report old -> new pins.
2. **Heritable heuristic personality.** Make it the default, or keep it as an experiment arm?
   *Default:* experiment arm E1 only; the default stays as is until E1 is reported.
3. **Write-back.** Darwinian default, Baldwin through heritable learning rates, Lamarckian only as a labelled arm?
   *Default:* yes.
4. **Dead-state policy.** Drop `HeuristicMind`, the overlay and the `Npc` working state at death, keeping a LifeRecord and the pedigree?
   *Default:* yes, as part of D28 WP3, with a hash-equivalence test against a run that keeps them.
5. **Body phenotypes.** Strength, Size, Endurance and Perception are heritable but unused; D15.5 says damage depends on strength.
   *Default:* record it as a Phase 3 mechanics gap; do not wire it before E1, so E1 isolates temperament.
6. **Neural heritable parameters.** Full per-person weights (46 KB) or a small modulation vector on a shared network?
   *Default:* the small vector first.
7. **Mutation rate.** 40 per 10k is the earlier owner Q4 "deliberately accelerated" value. Keep it for experiments?
   *Default:* keep it and report it with every result.
8. **The overlay under the heuristic.** It costs time and memory and has no effect. Turn it off for Kind 3 runs?
   *Default:* leave it on until WP1 shows its cost. If it is material, turn it off for Kind 3 only, labelled, with a re-pin.
9. **A cost of thinking.** Should a larger planning budget cost the body something physical (time or food), so that selection on competence has a trade-off?
   *Default:* not now; revisit after E1.
