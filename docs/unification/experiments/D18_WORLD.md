# D18 world economy: finite forage, tools and processed food, storage (30 Nov 2026)

These are E1-D18 checklist sub-items 3-5 (D15.2, D15.4, D18.2). All the evidence comes from the heuristic reference brain. It is mechanical/reference evidence from scripted reasoning; nothing here is learned or emergent. Raw JSON is local only, in `out/d18w/` (gitignored).

Commits: `d00afaa` (finite forage), `eaaa662` (tool yield and processed-food nutrition), `f4379bf` (provisioning). Every world change is behind an option, and every default is today's behaviour:

- `D18_DefaultSpec_ReproducesThePinnedHash` passes (`6e77f230fca02912`).
- The 8-seed 30-day baseline gives the same 8 final hashes as before (6d57a5a4..., 255454ee..., ...; `base.json` = `base2.json`).
- The new tuning block `Unification.D18` is omitted from the JSON at its defaults.
- `ForagePlace` stock fields are hashed only when a place is finite.

Hash caveat: in a non-default run the whole D18 block is written into the tuning JSON, and that JSON is part of the state hash. Adding fields to the block therefore changes the hash of finite-forage runs even when the trajectory is the same. The finite arm F gave different hashes before and after `eaaa662`, with every counter identical (`f10r6l3.json` vs `F2.json`). Compare non-default arms by their counters, never by hashes across commits.

## Options

| Runner option | Tuning / brain field | Default (today) | Effect |
|---|---|---|---|
| `--forage-stock N` | `Unification.D18.ForageStock` | 0 = infinite | A place holds N units and starts full. Each forage takes 1. A bare place refuses with `NotEnough`. |
| `--forage-regen N` | `D18.ForageRegenPerDay` | 0 | Units regrown per place per day, up to the stock. The regrowth is counted in milli-units every `ForageRegenIntervalTicks` (60). |
| `--lean-days N` | `D18.LeanDays` | 0 | The last N days of each 10-day sim year are the lean season. |
| `--lean-regen P` | `D18.LeanRegenPermille` | 1000 | Regrowth in the lean season, in permille of the normal rate. |
| `--bare-rest T` | `HeuristicPolicy.BareRestTicks` | 1200 (1 day) | How long a person avoids a place it saw or found bare. Only a finite world shows bare places. |
| `--tool-yield P` | `D18.ToolYieldPermille` | 0 | A raw collection made with a tool (its Tool row, the tool lot in hand) yields P permille of the row's units more. It is limited by the node's stock, the carry and the room in the collection shelter. |
| `--made-food P` | `D18.MadeFoodNutritionPermille` | 1000 | A processed food (a food with no forage place: cooked fish, meat) relieves P permille of its catalogue nutrition, at most 1000. The brain's belief of what a food relieves follows this value (`CatalogueMeans.ScaleMadeFood`). |
| `--provision 0\|1` | `HeuristicPolicy.Provision` | off | A person stores processed food beyond its hand reserve in a store it knows. When hungry, it takes a food it saw in a store if that costs less than foraging. |

Percepts stay local:
- A finite place that is bare carries the `Bare` percept bit (2048) for anyone who has it in sight.
- The brain marks such a place empty and avoids it for `BareRestTicks`. A refusal with `NotEnough` at a place has the same effect.
- When the person sees the place bearing again, the mark and the wait are dropped.
- No world state is read beyond the percept.

The runner's `FoodObserver` (output in `Food` and `d18_food`) records:
- distance from home for each forage (home is the building the forager last slept in, else its tribe's hall);
- food eaten fresh or from a store (a lot that passed through a bin), split into lean and ordinary days;
- refusals at bare places;
- daily forage stock and bare places, and food lying in stores;
- raw wares near each start hall (within 6 and 10 edges);
- raw units carried within or between hall areas (the area of the nearest start hall);
- hand-overs within or between birth tribes.

Commands (6 tribes x 12, mask 0xFFF, 30 days, seeds 900001-900008; two arms ran at a time with `--workers 8`):

```
dotnet build DotNet/God.Train -c Release
G="dotnet DotNet/God.Train/bin/Release/net10.0/god-train.dll heuristic --seeds 900001-900008 --tribes 6 --days 30 --needmask FFF --workers 8"
F="--forage-stock 10 --forage-regen 6 --lean-days 3 --lean-regen 250"
P="--tool-yield 1000 --made-food 2000"
$G --json out/d18w/base2.json                                     # baseline
$G $F --json out/d18w/F2.json                                     # step 1 setting
$G $F --gear-every 6 --json out/d18w/Fgear.json                   # step 2 arms (also: --gear-wares Axe,StoneHammer; --know-every 3; with $P)
$G $F --provision 1 --json out/d18w/Fprov.json                    # step 3 arms (also with $P)
```

The trajectories of different arms diverge after the first changed draw. Pairs share their seeds and their start, not their trajectories.

## Step 1: finite regenerating forage

There are about 218-270 forage places per seed. Baseline consumption is about 400 forages per seed-day, which is 2-3 per person per day.

Table columns:
- **alive** and **births**: totals at day 30 over the 8 seeds;
- **hunger**: mean of the sampled Hunger level;
- **starv**: starvation deaths, including thirst+starvation;
- **dist**: mean distance in edges from home to each forage;
- **stored eaten**: food units eaten after passing through a store (all of them processed food).

| Arm | alive | births | forages | bare refusals | hunger | starv | all deaths | dist | stored eaten | made / used |
|---|---|---|---|---|---|---|---|---|---|---|
| baseline | 1,544 | 993 | 95,102 | 0 | 232.7 | 2 | 25 | 6.89 | 302 | 1,299 / 2,709 |
| stock 5, regen 1, lean 3 d @250 | 132 | 260 | 27,132 | 5,464 | 576.7 | 510 | 704 | 16.40 | 124 | 527 / 650 |
| stock 5, regen 2, lean 3 d @250 | 541 | 416 | 49,121 | 10,435 | 440.5 | 279 | 451 | 13.91 | 251 | 856 / 1,081 |
| stock 5, regen 3, lean 3 d @250 | 863 | 590 | 62,275 | 14,536 | 397.5 | 148 | 303 | 12.87 | 240 | 1,015 / 1,207 |
| stock 10, regen 4, lean 3 d @250 | 1,231 | 814 | 76,691 | 13,207 | 333.0 | 58 | 159 | 11.30 | 343 | 1,271 / 1,738 |
| **F: stock 10, regen 6, lean 3 d @250** | **1,411** | **902** | **83,376** | **12,906** | **298.3** | **10** | **67** | **10.14** | **304** | **1,170 / 1,943** |
| stock 10, regen 6, lean 3 d @500 | 1,454 | 935 | 86,582 | 13,310 | 281.3 | 8 | 57 | 9.66 | 372 | 1,357 / 2,067 |
| stock 12, regen 8, lean 3 d @250 | 1,507 | 967 | 86,830 | 8,770 | 267.2 | 7 | 36 | 9.24 | 395 | 1,504 / 2,469 |
| F with `--bare-rest 1` (no memory of bare places) | 806 | 605 | 52,395 | 17,321 | 379.9 | 259 | 375 | 8.26 | 282 | 990 / 1,272 |

Results for F against the baseline:
- **Fewer forages, more hunger and travel:** forages -12%, mean hunger +28%, distance from home +47% (6.9 to 10.1 edges), 12,906 refusals at bare places.
- **Population:** alive at day 30 is -8.6% (1,411 vs 1,544). Per seed the ratio is 0.84-0.97; 900001 and 900004 fall more than 10% (0.85, 0.84).
- **Deaths:** starvation 2 -> 10; thirst 15 -> 46.
- **Stock over time (seed 900001):** the stock falls from 2,180 to about 1,450 by each lean season's last day, with up to 30 places bare, and recovers in between.
- **Memory matters:** without the generic memory of bare places (`--bare-rest 1`), the same world loses 48% of the population. Remembering and avoiding depleted places is what keeps F viable.

**Not met in step 1: stored and processed food does not gain value.** At F, food eaten from stores is 304 units against 82,204 eaten in all (0.4%), and all of it is processed food. Food in stores averages 0.1 units per seed-day. The lean season does not lower forage per day: 2,820 a day in lean days against 2,761 on ordinary days. A stock of 10 carries the places through 3 lean days, so the lean season shows mainly as a drawn-down stock and more bare refusals, not as hunger confined to those days.

## Step 2: tool benefits and productive food chains (under F)

### Why producers do not gain (measured)

1. **Baseline founders:** producers (goods made > 0, n=181) have 3.71 descendants and 98.9% survival. Non-producers (n=395) have 3.91 and 98.7%.
2. **Tools are used, but on little of the work:**
   - Under F, the endowment axe is used for collection 506 times and the stone hammer for labour 612 times.
   - In the gear arm, the endowment hammer is used for labour 3,057 times.
   - Raw collection is only about 6,900 units per 8 seeds, against 83,000 forages. The catalogue time multipliers (axe 600, hammer 700) save about 24 of 60 ticks on a small share of the day.
   - Labour builds shared buildings, so the time saved is not the holder's gain.
   - The spear (default gear) has no productive row.
3. **Processed food is a negligible part of eating:**
   - Under F, 191 cooked fish and 119 meat were made over 8 seeds, against 82,204 food units eaten.
   - Per unit of work, cooked fish (400 nutrition) costs a fish collection (60 ticks at a fisher's shelter), a log (60), the recipe (60) and the walks between them. Roots (200) cost 45 ticks at the place. That is about 2.2 against 4.4 hunger points per tick before walking, so forage out-feeds cooking.
4. **Spoilage already favours processed food:**
   - Forage spoils in 1-6 days (`UN1.ForageSpoilDays`); 2,682 raw units spoiled under F.
   - Crafted food keeps (`PhysFx.SpoilDayOf`: only legacy fish spoils), so no spoilage option was needed.

### Paired arms (all with F)

| Arm | alive | births | hunger | starv | processed eaten | made / used | collected units / actions |
|---|---|---|---|---|---|---|---|
| F | 1,411 | 902 | 298.3 | 10 | 304 | 1,170 / 1,943 | 6,924 / 6,924 |
| F + P (`--tool-yield 1000 --made-food 2000`) | 1,420 | 895 | 291.2 | 5 | 349 | 1,469 / 2,315 | 7,533 / 7,321 |
| F + gear 1 in 6 (Spear, StoneHammer) | 1,445 | 920 | 286.9 | 9 | 407 | 1,336 / 1,946 | 7,079 / 7,079 |
| F + P + gear 1 in 6 (Spear, StoneHammer) | 1,419 | 913 | 284.4 | 6 | 375 | 1,463 / 2,147 | 7,239 / 7,108 |
| F + gear 1 in 6 (Axe, StoneHammer) | 1,413 | 891 | 287.3 | 6 | 361 | 1,487 / 2,302 | 7,150 / 7,150 |
| F + P + gear 1 in 6 (Axe, StoneHammer) | 1,465 | 949 | 285.9 | 9 | 389 | 1,332 / 1,985 | 7,070 / 6,920 |
| F + knowledge 1 in 3 | 1,471 | 948 | 276.7 | 4 | 197 | 654 / 1,215 | 6,273 / 6,273 |
| F + P + knowledge 1 in 3 | 1,461 | 939 | 276.7 | 10 | 257 | 854 / 1,469 | 6,610 / 6,437 |

The table below compares treated with untreated adult founders. "Advantage seeds" counts the seeds on which treated founders made more goods and also had more descendants or higher survival.

| Arm | treated: made, survival, descendants, children | untreated: made, survival, descendants, children | advantage seeds |
|---|---|---|---|
| F + gear (Spear, Hammer) | 2.29, 97%, 3.41, 2.43 | 2.21, 99%, 3.56, 2.72 | 2/8 |
| F + P + gear (Spear, Hammer) | 2.22, 98%, 3.26, 2.41 | 2.51, 98%, 3.56, 2.71 | 1/8 |
| F + gear (Axe, Hammer) | 2.59, 97%, 3.14, 2.29 | 2.43, 99%, 3.45, 2.70 | 1/8 |
| F + P + gear (Axe, Hammer) | 1.94, 95%, 3.48, 2.56 | 2.27, 99%, 3.66, 2.81 | 2/8 |
| F + knowledge 1 in 3 | 2.97, 98%, 3.48, 2.70 | 0.17, 100%, 3.72, 2.82 | 3/8 |
| F + P + knowledge 1 in 3 | 3.87, 97%, 3.52, 2.60 | 0.17, 100%, 3.65, 2.77 | 2/8 |

**Target not met.** Treated founders show no lasting advantage on most seeds in any arm; at best 3 of 8 seeds.
- **The options work but move little:** `--tool-yield 1000` adds 150-210 units per 8 seeds, and `--made-food 2000` doubles the relief of the few processed foods eaten.
- **Gear is a cost to its holder:** treated founders have fewer children in every gear arm (2.29-2.56 against 2.70-2.81). One likely mechanism, not verified: gear takes carry weight (strength 12) that would otherwise hold food.
- **Knowledge raises goods made 17-23x but not descendants.**

The blocker is structural. Production does not turn into the producer's own food or housing: processed food is under 0.5% of what is eaten, and tools speed shared work. Larger multipliers alone would not change this.

## Step 3: storage and geographical interdependence

**Geography** (world generation, baseline, 48 start halls over 8 seeds):

| Raw wares with a node near the hall | 0 | 1 | 2 | 3 | 4-6 |
|---|---|---|---|---|---|
| Halls (within 6 edges, the settlement radius) | 21 | 18 | 7 | 2 | 0 |
| Halls (within 10 edges) | 0 | 14 | 25 | 9 | 0 |

No start hall is self-sufficient in raws, even within 10 edges. Fish is missing near every hall at both radii. Raws are already spread, so no spread option was added.

**Interdependence is low anyway.** Raw units carried from one hall area into a store in another:

| Arm | carried between hall areas | carried within | exchanges | hand-overs between / within birth tribes | hand-overs of food |
|---|---|---|---|---|---|
| baseline | 250 (3.0%) | 8,142 | 28 | 16 / 46 | 18 |
| F | 213 (3.9%) | 5,184 | 7 | 5 / 13 | 8 |
| F + provision | 221 | 5,326 | 7 | 6 / 11 | 9 |
| F + P + provision | 226 | 5,237 | 7 | 4 / 12 | 7 |

Scarcity lowers trade: exchanges fall from 28 to 7 and hand-overs from 62 to 18. People move to the forage rather than exchanging goods.

**Storage through the lean season:**

| Arm | alive | births | hunger | starv | eaten from stores: lean / ordinary days | stored share of food eaten on lean days | food in stores per seed-day |
|---|---|---|---|---|---|---|---|
| F | 1,411 | 902 | 298.3 | 10 | 97 / 207 | 0.4% | 0.1 |
| F + provision | 1,449 | 943 | 296.9 | 9 | 115 / 241 | 0.4% | 0.1 |
| F + P + provision | 1,440 | 945 | 297.4 | 7 | 130 / 308 | 0.5% | 0.1 |

**Not met.** Stored food does not carry people through the lean season: 0.4-0.5% of what they eat on lean days. Provisioning works mechanically (more stored food is eaten, and the population is +2.7% against F), but there is almost no keeping food to store. Raw forage spoils in 1-6 days, and processed food is made in the hundreds against eighty thousand forages.

## Recommended configuration (owner question; defaults not changed)

**Proposed as the unified default for finite forage:** `--forage-stock 10 --forage-regen 6 --lean-days 3 --lean-regen 250` (F), with the bare-place memory (`BareRestTicks` 1200).

Why:
- It is the mildest tested setting that measurably binds (forages -12%, hunger +28%, travel +47%, 12.9k bare refusals).
- It keeps the population within 10% of the baseline (-8.6% overall; 6 of 8 seeds within 10%).
- Settings below it (stock 5, or regen at or below 4) collapse the population by 20-91%.
- Stock 12 with regen 8 binds less: hunger +15%, and bare refusals fall by a third.

Also proposed: `--provision 1`. It is generic and harmless (+2.7% alive against F), and it is the storage path that processed food would need.

The step-2 physics are not proposed as defaults on this evidence: `--tool-yield 1000` and `--made-food 2000` move nothing measurable. Keep them as options until a production chain feeds people at scale.

### Next agent's 120-300 d validation command

```
dotnet DotNet/God.Train/bin/Release/net10.0/god-train.dll heuristic --seeds 900001-900008 --tribes 6 --days 120 --needmask FFF --workers 16 --forage-stock 10 --forage-regen 6 --lean-days 3 --lean-regen 250 --provision 1 --json out/d18w/val120_F_prov.json
```

Run it paired with the same command without the five world options (the baseline). For 300 days, use `--days 300` on 900001-900005, as in S7.

## Owner questions (all constants with their defaults)

1. Should finite forage become the unified default at F?
   - `D18.ForageStock` 10 (default 0 = infinite)
   - `ForageRegenPerDay` 6 (default 0)
   - `LeanDays` 3 (default 0)
   - `LeanRegenPermille` 250 (default 1000)
   - `ForageRegenIntervalTicks` 60
2. `HeuristicPolicy.BareRestTicks` 1200: a person avoids a bare place for one day, its own expectation of regrowth. It drops the wait on seeing the place bearing again. Should the expectation be learned from what the person sees instead?
3. Should provisioning (`HeuristicPolicy.Provision`) be on by default? The hand reserve stays 1 + RiskAversion/400. The store-deposit score is 250 + RiskAversion/10 + Patience/20 - opportunity. Store sightings are trusted for `StoreBeliefTicks` 3600.
4. Tools and processed food: should `D18.ToolYieldPermille` (default 0) and `D18.MadeFoodNutritionPermille` (default 1000) stay off? The measured blocker is structural:
   - Processed food is under 0.5% of food eaten, and tools mostly speed shared labour.
   - A real productive food chain probably needs a staple that is produced, not foraged. Examples: fields of grain to bread, fish as a forage-like staple near the coast, or a raw-food spoilage that cooking prevents at scale.
   - That is a catalogue and design decision for the owner. Which staple?
5. Geography needs no spread option: no start hall has more than 3 of the 6 raw wares within 10 edges, and fish is never near a hall. Keep world generation as it is?
6. The lean season at F lowers stock but not forage per day. Should it bite harder (`LeanRegenPermille` 0, or `LeanDays` 4)? Stock 5 with regen 3 already loses 44% of the population.

## Not done

- Step 2's target is not met: no treated-founder advantage on most seeds. Neither is step 3's: stored food is not a lean-season channel. Both are reported with their measured blockers. Only option-level physics were added.
- The lean-season effect on hunger by day was not separated. Only 10-day hunger windows exist; forage per day is split by season.
- There is no multi-generation validation (120-300 d) and no viewer check.
- The gear cost mechanism (carry weight) is a hypothesis, not measured.
