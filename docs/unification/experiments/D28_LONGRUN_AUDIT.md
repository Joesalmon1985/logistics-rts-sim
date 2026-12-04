# D28 WP3 long-run audit: integers, serialization, retention, history-scaled cost

Status: read-only code audit, 4 Dec 2026, of HEAD `b1d98b9` (`unity/poc`). No build, test or run was made. Line numbers are HEAD's. During the audit the working tree held uncommitted D28 WP1 probe edits (`GodSim.cs`, `PopulationSystem.cs`, `UnifiedHooks.cs`, `SimpleSpatialIndex.cs`, `HeuristicPolicy.cs`, `BrainDecider.cs`, `Motor.cs`, `HeuristicRun.cs`, `ScenarioBuilder.cs`, `ScenarioSpec.cs`), so some working-tree line numbers are shifted by a few lines. Estimates that need a run are marked **(est.)**, and each has a matching test in section 6.

**Scale assumptions.** A day is 1,200 ticks, so 30,000 days are 36,000,000 ticks. Lifespan is about 60 days (D27_BEHAVIOUR). In steady state the births per day are about L/60 for L living people:
- L = 1,200: 20 births/day, so E (ever-born) is about 20k at day 1,000, 60k at day 3,000 and 600k at day 30,000.
- L = 225: about 3.75 births/day, so E is about 112k at day 30,000.

The lattice has 47,961 nodes on the default board (`docs/unification/heuristic/world_probe_heldout.txt:1`) and 99,225 on the board cited in `PHASE2_REPORT.md:326`.

## 1. Ranked findings

| # | Sev | Finding | Breaks at | Evidence | Fix | Hash |
|---|---|---|---|---|---|---|
| 1 | Critical | Dead people's heuristic minds are never released. Each mind holds three per-node arrays: Terrain (sbyte), Passable (byte) and Visited (long), 10 B/node, i.e. 0.48 MB (47,961 nodes) to 0.99 MB (99,225). The legacy mind is released on death; the heuristic mind is not. | L=1,200: +10-20 MB/day, so a 16 GB budget is gone by about day 750-1,600 (300-600 GB at day 30k). L=225: about day 4,000-8,500. | `HeuristicPolicy.cs:73-76` allocates; `HeuristicMind.cs:265-267`; `UnifiedState.S3.cs:45,64-69` (add only, no remove anywhere); `PopulationModule.cs:111` releases only `npc.Mind` | (a) Sparse maps, hash-neutral (§3.2). (b) Release dead minds after a grace day, once the lineage record is written (§5, slice W3-5). | (a) none; (b) moves pins |
| 2 | Critical | A save is one in-memory JSON string. A .NET string holds at most 1,073,741,791 chars. Per mind: Terrain is a JSON int array, Passable is base64, Visited is a long array, about 300K chars (47,961 nodes) or 620K (99,225) **(est.)**. | About 3,500 or 1,700 minds in total (living + dead). L=1,200: about day 115 on 47,961 nodes, and at once on 99,225. L=225: about day 870. With minds released, the dead Npc+UnifiedNpc rows (about 2-4K chars each **(est.)**) still overflow at E ≈ 300-500k (about day 15-25k). | `SaveFile.cs:108` (`ToJson` returns a string), `:115`; `HeuristicRun.cs:640` | Stream to a FileStream: `JsonTextWriter`/`JsonTextReader` with the same `Settings`, optionally gzip. | none (same content) |
| 3 | Critical | The sim makes O(ever-born) scans every tick, and O(living × ever-born) scans at think ticks. Details in §4. | Cost grows linearly with E. At day 3,000 (E≈60k, L=1,200), Contacts alone tests about 7.2M persons per tick, against 144k at day 0 (50×). Not a crash; it defeats long runs. | `SocialSim.cs:220` (Contacts, every think tick); `LifeCycle.cs:117` (Attend, every 10 ticks per child); `Messages.cs:93,110` (each gesture × each listener); `PopulationSystem.cs:161,249,251`; `People.cs:98`; `SimpleSpatialIndex.cs:56` (each rebuild); `SocialSystem.cs:21`; `LifeCycle.cs:37,71,300` | Keep a living roster in ascending id order (a cache, rebuilt on load, never saved). Each scan visits the same persons in the same order. | none |
| 4 | High | The runner keeps a record per ever-born person and per event, and loops over all ever-born ids every tick and every 100 ticks. | Memory O(E + events). For example, `EvidenceObserver._origin` keeps one entry per lot ever produced (tens to hundreds of millions at 30k days **(est.)**). Time: (E log E)/tick. | `HeuristicRun.cs:343` craftedLots, `:348` lives, `:355` handOvers, `:357` act, `:360` attacks, `:354` toldKnow, `:544`, `:560-586` (per tick, `Find` per id), `:604-609` (daily rows of nested dicts); `EvidenceObserver.cs:123`; `AcquisitionObserver.cs:183`; `TimeBudgetObserver.cs:97` (per tick, all Npcs); `FoundingObserver.cs:151-153` (per tick, all ids) | A research-mode runner with fixed-size aggregates, a living-only iteration, a streamed lineage file and a bounded event log (§5). Keep `heuristic` for short runs. | none |
| 5 | High | Dead `Npc`, `UnifiedNpc` and `NpcLife` rows are kept in full, and every StateHash hashes them. That is about 2.5 KB in memory per dead person **(est.)**: drive/day/trait arrays, carry slots, 3 Rng objects, genome, and BrainState (recurrent, places, claims, bitsets). | E=600k: about 1.5 GB, plus the hash cost and save size of finding 2. | `PopulationState.cs:281-288` ("every NPC ever made"); `UnifiedState.cs:26,79`; `PopulationModule.cs:372-396` (hash of every Npc, dead too) | Tombstones (§3.3) after a grace period, staged with a LiveHash proof (W3-5). | moves pins |
| 6 | High | `NextLotId` is an `int`. A new id is taken for every produce and for every partial move (split). | Day ≈ 2.147e9 / (L × r), where r is lot ids per person-day. L=1,200: r=50 gives day 35,800, r=100 gives day 17,900, r=200 gives day 8,950. **r unmeasured.** The symptom: an id wraps negative, `ItemLot.Empty` (`Id == 0`) and invariant C2 break, and Goods throws. | `PopulationState.cs:288`; `Goods.cs:205`; `PopulationModule.cs:167` | Measure r first (T1). Until then use a checked increment that fails loudly. If needed, widen lot ids to `long`. That is hash-neutral, because `StateHasher` has only `Add(long)` (`GodSim.cs:380`), but it touches many files. | none (widening); checked: none |
| 7 | High | A checkpoint is incomplete as a resume point. Not saved: counters marked `[JsonIgnore]`, the policy's counters, the brain options (configuration), observer state and recording position. There is no code or catalogue identity in the save: `Layout` is never bumped, and `MissingMemberHandling.Ignore` silently defaults new fields. Catalogue rows are saved by index, so another catalogue order loads different rows. | At the first resume across a code change: silent divergence. For runs within one code version: report counters reset to 0 at resume. | `UnifiedState.D20.cs:6-12`; `UnifiedState.S3.cs:49`; `HeuristicPolicy.cs:40-41` and the counters in Combat/Conflict/Social/Make/Found/Stock; `HeuristicRun.cs:641` (ApplyBrain re-run); `SaveFile.cs:62,186`; `UnifiedState.cs:17`; `UnifiedState.S3.cs:87-146` (CatalogueRefConverter) | A checkpoint envelope (§2.3) with identity checks, a state hash verified after load, and counters in an `ISaveExtra`. | none |
| 8 | Medium | Long-run ecology: ordinary building sites never expire, and buildings are never removed (`Buildings.Remove` has no caller in unified code). Land around dead lineages' settlements never comes back. Buildings, Sites and Bins are looked up by linear scan. | The world saturates; the slope is unmeasured. Lookup cost grows with structures, which are bounded by land (13,189 walkable nodes on the default board). | `HqRules.cs:205` ("ordinary building sites ... never"); `Buildings.cs:148` (no caller); `UnifiedState.cs:70-71` (`BuildingById`/`SiteById` linear); `Goods.cs:290-294` (`BinById` linear) | Binary search (the lists are kept sorted by id): none. Site expiry or building decay is a **mechanics question for the owner**. | lookups none; mechanics move pins |
| 9 | Medium | RNG keys alias once person ids pass 4,095. `npc.Id & 4095` and `actor & 4095` let two demonstrators or tellers in the same tick share one learning draw. | E > 4,096 (L=1,200: about day 200). The symptom is correlated told/observed learning, not a crash. | `Social4.cs:44`; `Brain.cs:128`; also `SocialSim.cs:186` (`seenId & 0xFFFFF`, aliases only at E > 1,048,576) | Key `id < 4096 ? tick*4096+id : (1L<<62)|(tick<<24)|id`. This is identical for small ids, so every current pin keeps its value. | none for current pins |
| 10 | Medium | `SocialState.NextMessageId` is an `int`; every unified GESTURE takes one. | Day ≈ 2.147e9 / (L × g), for g gestures per person-day; g=60 at L=1,200 gives day 29,800 **(est.)**. | `GodState.Social.cs:48`; `Messages.cs:67`; `Gesture.cs:27` | Measure g (T2), then widen (hash-neutral) or use a checked increment. | none |
| 11 | Low | Report counters overflow: `UsesByEffect` is `int`, and `UnifiedDay.Foraged` casts the cumulative long to `int`. | About day 35,800 at 50 uses per person-day for one effect, earlier for high-volume effects. The report goes negative. | `HeuristicPolicy.cs:40`; `Allowance.cs:120` | Make them `long`. | none |
| 12 | Low | Narrow time stamps: legacy learning days are `ushort`; kin, social-relation, deal and message ticks are `int`. | `ushort` days wrap at day 65,536 (beyond 30k; matters only if the overlay or legacy learner runs). `int` ticks wrap at day 1,789,569. | `AssociationStore.cs:24,38,44,73`; `Learner.cs:201,608`; `Kin.cs:24,36`; `SocialSim.cs:324,522`; `Messages.cs:139` | None needed for 30k days; record the ceiling. | none |
| 13 | Low | `EventBuffer` grows without bound unless the host drains it. The runner drains every tick; a headless host that does not drain leaks. | Immediately, in a non-draining host. | `Events.cs:41-52`; `HeuristicRun.cs:391` | Research mode drains or discards every tick. | none |
| 14 | Low | Mind maps keyed by person or site are never pruned of expired entries (ThreatenedAt, OfferedTo, ToldTo, Trust, Broken, MakeGaveUp, NoFixtureRoom, BenchAvoided, TakeMiss, GaveUpUntil). | Bounded by one lifetime once finding 1 is fixed. | `HeuristicMind.cs:304-350,383`; pruning exists only for StoreFull, LabourFull and SiteMiss (`HeuristicPolicy.Stock.cs:142,239,357`) | Leave them. A later expiry pass would be hashed. | moves pins |
| 15 | Low | The trace exporter holds the whole run in memory, and every frame carries every person ever present. | Fine at 30 days; useless at 1,000+. | `TraceExporter.cs:214,288-297` | Selective replay from a checkpoint (W3-7). | none |

Not a problem: `Rng` is SplitMix64 with a `ulong` state, keyed forks with `long` ids, no counter (`Rng.cs`). `GodState.Tick` and the age/birth/death/pregnancy ticks are `long` (`PopulationState.cs:206`, `HouseholdState.cs:195-198`). Calendar arithmetic is in `long` (`SimCalendar.cs:66-78`). The dice clock is safe: a roll every 60 ticks is 600k rolls in 30k days, `int`. These are safe at 30k days: `NextReservationId` (long), `NextCorr` (uint, analytics), Site/Building/Bin/Raw/Forage/Water ids (bounded by land), `HexSupply.Wasted`, `RawNode.SuppliedEver`/`TakenEver` (int, at most about 3M per node). `SimpleSpatialIndex._stamp` wraps safely (`SimpleSpatialIndex.cs:51`). `SiteMiss` packs (tick << 20) | known into a long: fine. The tick-delta products in the heuristic are small (`HeuristicPolicy.*`). Faction count is fixed (`FactionInfo.Max`); there is no max-people array.

## 2. Serialization

### 2.1 What exists
- `SaveFile` (version 6) holds the whole `GodState` (public fields, Newtonsoft), the pending commands and named `Extras` (`SaveFile.cs:49-91`).
- The unified state rides inside it: People, HMinds, Overlays, Crops, Origins and the rest (`UnifiedState*.cs`).
- Every random stream is in the state: the root `Rng.State` never advances, and the per-Npc streams are saved. The scratch streams are re-derived with `SetToFork` (`Rng.cs:119`, `Brain.cs:128`). So state plus pending commands is enough for a bit-identical continuation of the simulation itself. S7 shows hash equality after load (`HeuristicRun.cs:638-643,845-856`), but only at small scale.

### 2.2 Gaps for long runs
1. **One string** (finding 2). A long-run save must stream.
2. **Grows without bound inside the save:**
   - minds, 0.3-0.6M chars each **(est.)**;
   - dead Npc/UnifiedNpc rows;
   - `Pedigree`: 20 B/person, keep it (§3.4);
   - ground lots and bins, if they accumulate (T5).
3. **Width:** JSON numbers carry long values exactly; field widths are those in §1. Byte arrays are base64; sbyte and long arrays are decimal text, the bulk of the size.
4. **Not saved but needed for statistics continuity (not for the hash):**
   - the `[JsonIgnore]` counters in `UnifiedState.D20.cs` and `.S3.cs`;
   - every policy counter (`StrikesTried` … `TradeAudit`, `UsesByEffect`, `PlanCalls`);
   - `BrainRuntime.Decisions`;
   - all runner observer state;
   - the recorder or lineage file positions.
5. **Configuration that is not state:** the brain options (`ApplyBrain`, `HeuristicRun.cs:234-258`) and the observer options. These must come back from the stored run spec, not from defaults.
6. **Versioning:**
   - `CurrentVersion` 6 covers the legacy layout only.
   - Unified packages add fields without a bump (`UnifiedState.cs:16-17`).
   - Missing members are ignored on load (`SaveFile.cs:186`).
   - Catalogue rows are saved as indexes into the current catalogue order (`UnifiedState.S3.cs:87-146`).

   So a checkpoint resumed by a different commit or catalogue can load "successfully" and diverge.

### 2.3 A resumable checkpoint needs
- **Envelope**, written first so it can be read cheaply:
  - format version, git commit, `Catalogue.WorkbookSha` / CatalogueHash and row count, `SaveFile.CurrentVersion`, `UnifiedState.Layout`;
  - a hash of the `SimTuning` JSON;
  - the full run spec (args string) and seed;
  - tick, day and `StateHash()` at save.

  On load, refuse any identity mismatch (an override flag is allowed only for analysis), then recompute `StateHash()` and refuse when it differs.
- The streamed `SaveFile` body (state + pending commands).
- `Extras`:
  - `"counters"`: every report counter listed in 2.2 item 4;
  - `"stats"`: the research-mode aggregate state;
  - `"lineage"`: file name, byte offset and record count at save;
  - `"events"`: the ring contents and the event-log offset;
  - `"monitor"`: the last memory sample.
- On resume, truncate the lineage and event files to their recorded offsets, then append. Write the checkpoint to `*.tmp`, fsync, rename, and keep the last N.

## 3. Retention and unbounded growth

### 3.1 Inventory (growth; who reads it; safe release)
| Item | Growth | Read by (after death) | Release |
|---|---|---|---|
| `HeuristicMind` of the dead (`UnifiedState.S3.cs:45`) | 0.5-1 MB per birth | No sim rule: the policy reads only `MindOf(p.Actor)` (`HeuristicPolicy.cs:70`). Observers read it: `deathNote` in the same tick (`HeuristicRun.cs:576`), KinObserver/FounderReport (personality), FoundingObserver, EvidenceObserver. | Archive to the lineage record, then remove at the first DayStart at least 1 day after `DiedTick`. Moves pins. |
| Per-node arrays of living minds | 0.5-1 MB per living person | own policy | Sparse maps: an absent node gives the default, and the hash still emits all `g.Count` values in node order, so it is identical (`HeuristicMind.cs:431-433`). Save format changes; bump `CurrentVersion`. Hash: none. |
| `Npc` row of the dead | about 1.5 KB **(est.)** | `Population.Find(id)` callers. Most treat null like dead (`Held`, `Nurse`, Social4, Conceive). **Not identical:** `Resolver.cs:43` resolves a dead NPC target to its node, so a null would turn the motor status into a refusal (and `HeuristicPolicy.cs:196` drops a memory on Invalid). | A tombstone that keeps Id, Faction, Alive=false, Born/Died tick, cause, Node, Stage, Kind and an empty `Carry`. Null out Drives, RewardSnap, Day*, Traits, Rngs, Path and `Life.Genome`/`Noise` after archiving. Moves pins. |
| `UnifiedNpc` of the dead | about 1 KB **(est.)** | `Nursing` scans all People (`UnifiedLife.cs:305-310`) and filters by Alive. Occupancy and HoldOuts are already dropped at death (`UnifiedHooks.UN3b.cs:63-66`, `Social4.cs:52-57`). Reservations run to their expiry. | Remove after a grace period longer than every expiry window (reservations, `HoldOutTicks` 90, play window, the C4 3-day lot rule). Moves pins. |
| Legacy `NpcMind` (beliefs, association store, social relations, kin) | 0 after death | — | Already released (`PopulationModule.cs:111`). |
| Relationship edges among the living: `Grudge` (decays, `HeuristicPolicy.Combat.cs:114-115`), `Trust`/`Broken`/`ToldTo`/`OfferedTo`/`ThreatenedAt`/`Familiar` (cap 12), `KinMind` (cap 32), legacy `Rel` (slots with eviction), `BrainState.People` (4) | Bounded per lifetime | own mind | Nothing needed once dead minds go (finding 14). |
| `Pedigree` (`PopulationState.cs:296`) | 20 B per birth | Inbreeding checks (`HouseholdActs.cs:183,212`) | **Keep** (lineage). |
| Households, Partnerships, Unions, Care lists | Unknown in unified runs | `FirstPartner` scans linearly (`LifeCycle.cs:98-102`) | T9: count them over 300 days. |
| Ground lots (`PopulationState.cs:291`) | Durable spills and drops; food spoils | Spatial rebuild every tick (`SimpleSpatialIndex.cs:58`), `RebuildIndex` (`PopulationSystem.cs:118-127`), `LocateLot` per fixture percept (`Resolver.cs:69-76`, `Percept.UN2.cs:468`) | T5: measure. Decay of durable ground goods is a mechanics question. |
| Buildings, Sites, Bins | Monotonic: ordinary sites never expire, buildings are never removed | Every lookup, by linear scan | Finding 8. |
| `Origins`, `MessageExt` (cap 4,096, `Social4.cs:33`), `HoldOuts`, `Plays`, `Reservations`, `Crops`, `WorkRuns` | Bounded by live state | — | None. (`Origins.RemoveAt` is a memmove of O(live lots) per lot end, `UnifiedGoods.cs:134-139`.) |
| Runner and observers | O(E) and O(events) (finding 4) | reports | Research mode (§5). |

### 3.2 Dead-record release without changing behaviour, staged
1. Add a diagnostic `LiveHash`: the same parts as `StateHash`, but skipping (a) Npc, UnifiedNpc and HMind entries of persons dead for at least the grace period, and (b) `People.Count`, `HMinds.Count` and `Npcs.Count`.
2. Add a toggle `Retention.ReleaseDeadAfterDays` (0 = off, today), saved in tuning.
3. Test: on and off must give equal `LiveHash` at the end of every day for 300 days on wilderness, developed3 and scarcity (seeds 900001-900003), with equal report counters. Any difference names a rule that reads dead records; fix it as hash-neutral first.
4. Flip the default and re-pin in **one** recorded batch (D18Tests default, `--hq 0`, OldDefault, the D27 scenario pin; old → new), with a LEAD_RULINGS entry.

### 3.3 Lineage facts that must survive (appended at death; births appended at birth)
| Fields | Source |
|---|---|
| id, faction (at birth = at death; never changes), founder, sex | `Npc`, `NpcLife.Sex` |
| mother, bio father, generation | `NpcLife.Mother/BioFather/Generation` |
| born tick, died tick, cause of death; the runner's refined cause (thirst/starvation) and adult/child/infant at death | `Npc`, `HeuristicRun.cs:565-575` |
| genome, phenotype (fertility, max age): the inherited traits | `NpcLife.Genome/Pheno/MaxAgeMilli` |
| assigned personality and archetype | `HeuristicMind.P` incl. `Preference`; `HeuristicRun.cs:952` |
| observed behaviour | StrikesDealt/Taken, Strike/EvadePractice (`UnifiedState.UN8a.cs:11-20`); GoalDecisions[25], ThreatsMade, Exchanges, Kept, BrokeOwn, Shared, ToldUses (`HeuristicMind`) |
| lifetime learning | designs/recipes known at death (bitsets) with the counts learned Own/Observed/Told/Taught, counted from `KnowledgeAcquired` |
| home and settlement at death | `HeuristicMind.Home`, `UnifiedNpc.NightBuilding` |
| children count (derivable from births in the lineage file), age at death | — |

Write fixed-width binary or CSV, about 100-200 B per person: 600k people come to 60-120 MB on disk and nothing in memory.

## 4. Cost that grows with history
Per tick, O(E) scans whose bodies skip the dead:
- `PopulationSystem.cs:161`;
- `People.cs:98`;
- `SimpleSpatialIndex.cs:56`, run on **every** rebuild, which happens on every query after `MarkDirty`;
- `SocialSystem.cs:21`;
- `LifeCycle.cs:37`;
- `TimeBudgetObserver.cs:97`;
- `FoundingObserver.cs:151`;
- `HeuristicRun.cs:560` (plus a binary search per id).

O(living × E):
- `SocialSim.Contacts` (`SocialSim.cs:220`), for each living person every 10 ticks;
- `LifeCycle.Attend` (`LifeCycle.cs:117`), for each child every 10 ticks (`AttendCheckTicks` 10);
- `Messages.Deliver`/`Attends` (`Messages.cs:93,110`), E for each gesture plus E for each candidate listener.

Other O(E) or O(history) costs:
- per conception attempt: `UnifiedLife.Nursing` (`:305`);
- per TAKE that finds no living carrier: `Take.cs:263`, a scan of all dead bodies. Their carry is always empty, because `Kill` spills it (`PopulationModule.cs:97-103`), so the scan never matches;
- daily: `PopulationSystem.cs:249,251`, `Allowance.cs:115`, `LifeCycle.cs:71,300`, `SocialSim.cs:893-894`, and the runner's daily rows (`HeuristicRun.cs:601-609`).

Per lookup, O(structures): `BuildingById`, `SiteById`, `BinById`, and `LocateLot` (all ground lots and bins, per fixture percept).

Hash-neutral fix: a living roster, a `List<Npc>` in ascending id order. It is not saved, is rebuilt on load and when IndexDirty is set, gets births appended and deaths removed at the moment `Kill` runs. Iterate it wherever the code now iterates `p.Npcs` and skips the dead, keeping each loop's snapshot semantics:
- `LifeCycle` fixes `n` before the loop;
- `PopulationSystem` reads `Npcs.Count` live.

Two more hash-neutral fixes:
- delete the dead-holder scan (or keep a list of dead persons with a non-empty carry, which is always empty);
- binary-search the id-sorted lists.

## 5. WP3 design sketch (grounded in the code)

- **Research mode** (`god-train longrun`). It reuses `HeuristicRun.ApplyTuning`/`ApplyBrain`/`GrantStart` and the spec string, but has none of `Run`'s per-person dictionaries.
  - Each tick: `sim.Step(1)`, drain into a reused list, and feed a small set of `IStat` aggregates (fixed size; configurable by `--stats a,b,c`).
  - Each day: write one JSONL row of aggregates (alive, births, deaths by cause, conceptions, the generation histogram, the personality-archetype mix of the living, made and used goods, territory, settlements, structure counts).
- **Bounded events.**
  - A ring of the last M events (default 10k).
  - Per-kind reservoir samples, keyed by `Rng.Fork("rec", kind, day)` in the runner only.
  - Per-day counts of every kind.
  - Nothing unbounded stays in memory.
- **Lineage writer.** On `NpcBorn`, append a birth row; on `NpcDied`, append the §3.3 death row. It reads the dead mind in the same tick, which is why release waits at least 1 day. The file is append-only; its offset goes in the checkpoint.
- **Checkpoints** every C days (`--checkpoint-every`): the streamed envelope of §2.3, rotated. `--resume <file>` reloads, verifies identity and hash, truncates the logs to their offsets and continues.
- **Memory monitor** (per day, also in the JSONL row):
  - `GC.GetTotalMemory(false)`, `GC.CollectionCount(0..2)` and `Process.WorkingSet64`;
  - counts of Npcs (alive and dead), People, HMinds, Bins, ground lots, Buildings, Sites, Origins and MessageExt;
  - `NextLotId`, `NextMessageId`, and the sum of the living minds' map sizes.

  It warns when a count per living person rises over K consecutive days.
- **Selective replay.** `trace --from-checkpoint F --days D` loads F and records frames only for the persons living at load plus those born after (`TraceExporter` with ids from the loaded state).
- **Equivalence test** (two variants):
  - (a) In process: continuous N=20 days against a stream-checkpoint at K=7 (and at a mid-day tick K·1200+37), written to a temp file, loaded into a fresh `GodSim` and a fresh policy from the stored spec. Assert `StateHash` equal at every day end K..N, and the aggregate JSONL rows and lineage file equal byte for byte.
  - (b) Process level: two `god-train` invocations (run to N; run to K, exit, resume to N), comparing their outputs.
- **Parallel workers:**
  - For long runs, use one process per seed, `--procs P`, with the orchestrator only launching processes and merging their files. This isolates GC heaps and memory caps.
  - In-process `Parallel.For` already exists (`HeuristicRun.cs:1129`) and is safe, see below; keep it for short runs.
  - Mutable or shared static state, all safe today:
    - God.Sim has no mutable static fields (`StaticAuditTests.cs:19-26` allow-list). `BoardTopology.Cache` is locked (`BoardTopology.cs:91,97-108`), and so is `NodeGrid.Cache` (`NodeGrid.cs:22-23,51`). Per-instance lazy distance caches use `Volatile`/`Interlocked` (`BoardTopology.cs:443-460,575`).
    - `EconomyDefs.ByKind`, `EventCatalog.ByType` and `TutorialSteps.All` are filled once. `SaveFile.Settings` is a shared Newtonsoft settings and contract resolver; the resolver's cache is thread-safe.
    - Shared immutable instances: `InteractionBook.Default`, `EffectRegistry.Table`, `Catalogue.*`, `ConflictRows.EmptyHandStrike`, `PrimitiveRows.*`.
    - Per-state, not static: `BrainRuntime` and `HeuristicPolicy` (`BrainRuntime.cs:12,114`), `CatalogueMeans` (`CatalogueMeans.cs:85`), and the new `GodState.Probe` (`SimProbe.cs:44`).
    - Runner: `HeuristicRun.RawNames` (a static readonly HashSet, read only) and `S2DEBUG` writing to `Console.Error` (diagnostic only).
    - Gap: the static audit covers God.Sim only. Extend it to God.Recording and God.Train.

### WP3 implementation slices, in order
1. **W3-0 Measure** (no sim change). Add a `longrun-probe` mode: per-day counts and memory as in the monitor, plus a save-size sample (chars per mind, per dead row). Run tests T1-T5 and T9. Calibrate every **(est.)** above.
2. **W3-1 Hash-neutral cost fixes.** The living roster at every site in §4; binary search in `BuildingById`, `SiteById` and `BinById`; drop the dead-holder scan; `long` report counters; the RNG de-aliasing key. Gate: full suite, D18 pins and the D27 pin unchanged, S7 equal.
3. **W3-2 Sparse mind maps** (hash-neutral; save version 7). Gate: the same, plus a save/load round trip.
4. **W3-3 Streaming checkpoint**, envelope and resume, with the equivalence tests (a) and (b). Checked id allocators that throw with a clear message.
5. **W3-4 Research-mode runner:** stats registry, bounded event log, lineage writer, memory monitor, rotation.
6. **W3-5 Release of dead records** (moves pins): LiveHash, the toggle off, the on/off equality over 300 days in 3 scenarios, then flip the default and re-pin in one recorded batch.
7. **W3-6 Widen lot or message ids** only if T1 or T2 shows a ceiling before day 30k (hash-neutral).
8. **W3-7 Selective replay** from a checkpoint.
9. **W3-8 Process-level parallel orchestrator.**
10. **Owner questions** (mechanics; they move pins):
    - expiry of ordinary sites;
    - decay and removal of buildings;
    - decay of durable ground goods for long-run land turnover (finding 8).

## 6. To verify by test
| # | Question | Test |
|---|---|---|
| T1 | Lot ids per person-day (r) | 30 days on developed3, wilderness and scarcity: log `NextLotId` and living count per day; fit r; compute the overflow day. |
| T2 | Gestures per person-day (g) | The same run, logging `Social.NextMessageId`. |
| T3 | Save chars per mind and per dead row; failure point | Save at day 30 of developed6 (784 persons) with `ToJson`; record length and peak memory; then a synthetic 4,000-mind state must throw on `ToJson` and pass with the streaming writer. |
| T4 | Node count per scenario | Assert or print `s.Territory.Grid.Count` for default, developed and developed6. |
| T5 | Growth of ground lots, Buildings, Sites and Bins | 300-day runs (S7 length) on 3 scenarios: per-day counts; the slope per day and per death. |
| T6 | Do rules read dead records? | The LiveHash on/off equality of §3.2 (W3-5 gate). |
| T7 | Dead carry is always empty after `Kill` | An invariant `UnifiedInvariants`: no dead person's `Carry` holds a non-empty lot. If it holds, `Take.cs:263` can go. |
| T8 | Minds targeting dead persons (`Resolver.cs:43` path) | Count USE/TAKE/GESTURE submissions whose NPC target is dead over 30 days; decides the tombstone fields. |
| T9 | Households, Partnerships, Unions and Care in unified runs | Their sizes per day over 300 days. |
| T10 | Per-tick cost against E (bench machine, later) | Pad a world with 50k dead Npc/UnifiedNpc/HMind records at tick 0; ms/tick before and after W3-1. Hashes must equal the unpadded run's LiveHash. |
| T11 | Legacy learner or overlay in heuristic runs (ushort days) | Assert `Learner.OpenTrace` is never called with Brain.Kind 3 over 10 days. |
| T12 | Living mind map sizes | At day 60, the sum of `Trust`, `ToldTo`, `OfferedTo` and `ThreatenedAt` entries per living mind (finding 14). |

## 7. Measured (WP3 batch 1, W3-0, 4 Dec)

All runs below were made with `god-train longrun-probe` (DotNet/God.Train/Research/LongrunProbe.cs). The probe changes nothing in the sim: it steps the heuristic run's world (`ResearchWorld.Build`, hash-equal to `HeuristicRun.Run`) and logs at each day end. Setup: seed 900001, `--needmask FFF`, 30 days, Release, three processes in parallel on the shared machine, so the times are indicative only.

- **developed3:** `--scenario developed3,stock:2`.
- **wilderness:** `--tribes 6 --persons 75`.
- **scarcity:** developed3 plus `--forage-stock 10 --forage-regen 6 --lean-days 3 --lean-regen 250`.

Raw outputs (daily.csv, probe.json) are in out/d28lr/p-* and are not committed.

| # | Result | Verdict |
|---|---|---|
| T1 lot ids | Per living person-day: 4.18 (developed3), 3.38 (wilderness), 2.96 (scarcity; 3.76 over the last third). At the day-30 rate (2,020 and 2,119 lots/day at 496 and 643 alive) `int` overflows at about **day 1.0-1.1 million**. At 350 alive, about day 1.5-1.9 million. Even 5,000 alive at 4.2 lots/person-day overflows only after about 100,000 days. | No ceiling before day 30,000. **W3-6 is not needed.** The allocator is now checked (`Ids.Next`: it throws at `int.MaxValue` and never wraps). |
| T2 message ids (gestures) | Per living person-day: 1.65, 1.52 and 0.79. At the day-30 rate: overflow at about **day 2.7-3.2 million** (developed3, wilderness); about 61 million (scarcity). | No ceiling. Checked allocator. |
| other ids | Npc ids: 0.01-0.03 per person-day. Bin ids: 0.002-0.02. Deal ids: 0 (no deals in unified runs). | No ceiling; all checked. |
| T3 save size | Streamed save: 103 M chars at day 10 of developed3 (301 persons ever) and 176 M at day 30 (513). Wilderness: 222 M at day 30 (644). The **chars per person ever** are flat at 342-349K. Per record: a heuristic mind 313-334K chars (living or dead: the maps are written in full); an Npc 13.3-13.8K living, 2.5K dead; a dead UnifiedNpc 2.4-2.7K; a dead overlay 0.3-1.9K; a ground lot 101. | As estimated. The mind is 96% of a person's save. |
| T3 failure point | `longrun-probe --tribes 1 --days 1 --pad-minds 4000` gives 4,012 minds (312K chars each). `ToJson` throws **OutOfMemoryException** after 17.8 s. The streaming writer counts 1,253,671,442 chars (over the 1,073,741,791 string limit) in 14.8 s. The gzip checkpoint is 23.7 MB, written in 27 s and read back in 28 s. The reloaded state hash equals the padded state's. Peak working set 7.0 GB, most of it the failed `ToJson`. | Confirmed: the string save fails at about 3,400 minds on this board. The streaming checkpoint passes. |
| T4 nodes | 47,961 for the default board, developed (`developed,stock:2`, also with `founders:20`), developed3 and wilderness (`--tribes 6`). | One board for every runner scenario today. The 99,225-node board is not reachable from `god-train` scenarios. |
| T5 growth (30 days, not 300) | Ground lots (days 1/10/20/30): developed3 91/481/645/807; wilderness 175/682/688/686; scarcity 92/367/352/382. Bins: 439→572, 40→93, 439→481. Buildings: 274→329, 16→31, 274→287. Sites: 17→45, 8→31, 17→33. `Origins` 580→1,674 (developed3). `MessageExt` stays under its cap of 4,096. Occupancy, Reservations and HoldOuts are small. | Ground lots plateau in the wilderness and in scarcity, but still grow in developed3 (+16/day at day 30). Only the developed world grows Buildings and Sites. The 300-day slope is left for the lead's W3-5 runs. |
| T9 households | In all three unified scenarios, Partnerships, Unions, Care, Economic and Estates are **0 every day**. Households only shrink: 225→217 (developed3), 450 (wilderness), 225→75 (scarcity). | Bounded: births do not create households in unified runs. Nothing to release. |
| T12 mind maps (day 30) | Entries per living mind (mean, max):<br>- ToldTo: 11.9 (58) developed3, 18.4 (93) wilderness, 6.0 (30) scarcity.<br>- Familiar: 12 (cap 12).<br>- Memory: 103-159 (cap 192).<br>- Trust: 0.2-0.7 (max 7).<br>- OfferedTo: 0.0-0.6 (max 11).<br>- ThreatenedAt: about 0 (max 4).<br>Over all minds, the sum of map entries is 72K (developed3) at day 30. Day 60: see §8. | ToldTo is the only unbounded per-person map that is material; it grows with acquaintances (finding 14). It is still small next to the 0.48 MB node maps. |
| T10 | Not run: it waits for the lead's quiet machine. | |

Not measured in this batch: T6, T7, T8 and T11 (they belong to W3-1 and W3-5).

## 8. Research runner smoke (WP3 batch 1, W3-3/W3-4, 4 Dec)

The run: `god-train research --scenario developed3,stock:2 --needmask FFF --seed 900001 --days 100 --checkpoint-every 10 --keep 20 --stats-every 10 --hash-every 1 --live-every 10`.

- **Run A** went uninterrupted.
- **Run B** was the same command with `--stop-at-tick 60000`. A fresh process then ran `god-train research --resume <B>/checkpoints/ckpt-t0000060000.json.gz`. Loading and verifying the hash took 8.1 s.
- A and B ran in parallel with one other process of mine on the shared machine.

**Equality.**
- The state hash matches at all 100 day ends (`hashes.csv`). The final hash is `51c9a4d194e0e975`.
- These files are byte-identical between A and B: `lineage.jsonl` (968 KB, 3,149 records), `stats.csv`, `stats_long.csv`, `events_daily.csv`, `hashes.csv` and `events_tail.jsonl`.

**Population.** 225 → 748 alive (day 60) → 651 (day 100). 1,151 persons ever, 500 dead, 5 generations.

**Cost.**
- Wall time 2,552 s for A (25.5 s/day on average, 35 s/day near day 45).
- That includes 174 s of daily state hashes, 57 s for 10 checkpoints (5-8 s each) and 0.1 s of statistics rows.

**Memory.** Live heap after a full GC (MB) on days 10/20/.../100:

| day | 10 | 20 | 30 | 40 | 50 | 60 | 70 | 80 | 90 | 100 |
|---|---|---|---|---|---|---|---|---|---|---|
| live heap (MB) | 159 | 209 | 269 | 328 | 378 | 424 | 460 | 508 | 545 | 580 |

- That is 0.50 MB per person ever lived. The heap kept growing from day 60 to day 100 while the living count fell from 748 to 651: the dead are still held (finding 1, W3-5).
- Peak working set 685 MB (A) and 714 MB (B).

**Files.**
- Gzip checkpoints: 9.3 MB at day 50 and 15.5 MB at day 100. The 10 checkpoints total 96 MB. The streamed JSON is about 345K chars per person ever, mostly zero-filled maps.
- `stats_long.csv` 74 KB; `events_daily.csv` 106 KB.

**T12 at day 60** (`longrun-probe --checkpoint` on A's day-60 checkpoint; 748 alive): entries per living mind, mean (max):
- ToldTo: 19.2 (104);
- Trust: 1.7 (11);
- OfferedTo: 0.7 (20);
- ThreatenedAt: 0.0 (4);
- Familiar: 12 (cap);
- Memory: 117 (cap 192).

ToldTo grows slowly with acquaintances (11.9 at day 30). Other day-60 counts: ground lots 1,114, bins 611, Buildings 351, Sites 48. NextLotId was 120,131 (about 4.3 lots per living person-day over the run).

**Summariser.** `god-train research-summary --run <A>` read the 1,151 persons and 225 founder lines. At day 100, 194 lines had living descendants. Generation 0 had a mean of 3.4 children; generation 1 had 1.96 (its members are still alive and reproducing).

## 9. WP3 batch 2: to-verify items, the evidence batch and the replay (4 Dec)

### T-items

Sources:

- the probe on the smoke A checkpoints of §8 (days 20, 40, 60, 80, 100);
- a 30-day `longrun-probe --scenario developed3,stock:2 --needmask FFF --seed 900001`. The new probe counters are below. It reached state hash `4b03b98…` at day 30.

| # | Result | Verdict |
|---|---|---|
| T5 growth to day 100 (smoke A) | Days 20/40/60/80/100:<br>- ground lots 645 / 950 / 1,114 / 1,188 / 1,307;<br>- bins 541 / 586 / 611 / 618 / 619;<br>- Buildings 313 / 337 / 351 / 354 / 355;<br>- Sites 42 / 46 / 48 / 50 / 50;<br>- `Origins` 1,396 / 1,948 / 2,199 / 2,186 / 2,346. | Ground lots still grow in developed3 but are slowing: +16/day at day 30, +6/day over days 80-100. Bins, Buildings and Sites level off. The 300-day slope is still the lead's W3-5 run. |
| T7 carry of the dead | Non-empty lots in a dead person's `Carry`: **0** on every measured day. That is 3/15/17 dead at days 10/20/30 of the probe and 15/19/78/295/500 dead at days 20-100 of smoke A. | The invariant holds in every sample. It is a candidate for a `UnifiedInvariants` check before `Take.cs:263` is removed. That removal is a W3-1 change with its own test, not made here. |
| T8 minds targeting the dead | The 30-day probe counts every `ControlApplied` with an NPC target, by whether the target was alive:<br>- living targets: Gesture 16,800, Use 2,112, Take 57;<br>- dead targets: **0**.<br>`ControlFailed` carries no target. The refusals that could be a dead target are at most `Use:Invalid` 46 in 30 days; the other refusal statuses (Occupied, NotEnough, Full and so on) do not depend on the target. | Minds do not act on dead persons. A tombstone needs only what `Resolver.cs:43` reads (`Kind` and `Node`) to keep the motor status the same. |
| T9 households to day 100 (smoke A) | Partnerships, Unions, Care, Economic and Estates are **0** at every measured day. Households: 218 / 218 / 233 / 183 / 183. | Bounded and small. Households can also grow (+15 by day 60), so "only shrink" in §7 is corrected. Nothing to release. |
| T11 learner in heuristic runs | The legacy `Npc.Mind.Store` stays **empty and unchanged**: 0 entries and the same content hash every day. The **UN6 overlay store does run in heuristic runs** (`BrainDecider.cs:113-116`: `Learner.Step`/`OpenTrace` whenever `Brain.Overlay != 0`). Overlay entries grow, for example 591 → 767 → 768 over days 1-3 for 12 persons, and the founders' overlay hash changes every day. In smoke A there are 72,369 entries at day 100. There is one overlay per person ever, and **the dead keep theirs** (overlays = Npcs: 1,151 at day 100). | The assumption behind T11 is false: the overlay learner is active with the heuristic brain. Its `ushort` days (`AssociationStore.cs:24,38,44`) wrap at day 65,536, which is still beyond the 30k horizon, so there is no ceiling to fix. The dead's overlays are retained state for W3-5. Whether the heuristic should run the overlay at all is an owner/lead question; I propose nothing. |

### Evidence batch (W3-8)

The command (binaries copied to `out/d28lr/binb2`, built from 2361330 plus the probe change):

```
god-train research-batch --out out/d28lr/ev25 --presets C1,C3 --seeds 900001 --days 25 --workers 2 --checkpoint-every 5 --keep 10 --hash-every 1 --stats-every 5 --live-every 5 --quiet
```

| run | spec | days | alive at end | births | deaths (starvation / wound / childbirth / other) | max gen | founder lines surviving | wall | peak WS | final hash |
|---|---|---|---|---|---|---|---|---|---|---|
| C1-s900001 | `--needmask FFF --scenario developed3,stock:2` | 25 | 435 | 227 | 17 (11 / 1 / 5 / 0) | 2 | 221/225 | 163 s | 333 MB | `babd7f89af252f91` |
| C3-s900001 | C1 + `--archetypes 1 --forage-stock 10 --forage-regen 6 --lean-days 3 --lean-regen 250` | 25 | 95 | 60 | 190 (142 / 41 / 0 / 7) | 2 | 82/225 | 114 s | 258 MB | `9e4384e3f06adac3` |

- **The same run alone.** C1's `hashes.csv` (all 25 days) is identical to days 1-25 of the standalone smoke run A of §8. Run A was a single `god-train research` process at commit fcd3560, before performance batch 1.
- The unit test `D28LongrunTests.Batch_ARunInsideABatchIsTheSameRunAsAlone_AndTheBatchResumesAndSkips` covers three invocations of one batch:
  - the first is interrupted by `--stop-at-tick`;
  - the second resumes in other processes;
  - the third skips.
  The batch run's deterministic files are byte-equal to the run alone.
- Wall time: C1 averaged 6.5 s per day, against 25 s per day in the smoke run before performance batch 1. Live heap was 239 MB at day 25 with 452 persons ever (0.53 MB per person ever, as in §8).

### Replay (W3-7)

```
god-train research-replay --from out/d28lr/ev25/runs/C1-s900001/checkpoints/ckpt-t0000024000.json.gz --days 2 --out out/d28lr/ev25/replay-c1-d20.json
```

- Replay of days 20-22 of C1: 396 persons, 3.8 MB, 24 s including the load.
- Both day-end hashes equal the run's `hashes.csv`.
- `node tools/replay-viewer/check-trace.js` reports "all checks passed".
