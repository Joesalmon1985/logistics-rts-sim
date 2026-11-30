# D18 runner options and acquisition counters (30 Nov 2026)

D18.6 experiment options and D18.4 acquisition counters for `god-train heuristic` (commits `a25f867`, `39916c8`). Heuristic reference brain: mechanical/reference evidence (scripted reasoning), never learned or emergent. Raw JSON is local only (`out/d18/`, gitignored).

## Options (D18.6)

Every option is carried in `HRunSpec` and passed to world setup or to `HeuristicPolicy.Personality` as a plain parameter. No sim source reads the environment. If an option is absent, behaviour is the same as before (`d18_options.default` = true in the JSON).

| Option | Default | Effect |
|---|---|---|
| `--forage-places N` | tuning value (4) | `UN1.ForagePlacesPerHex` |
| `--forage-stock N`, `--forage-regen N` | 0 (infinite places) | **Not built.** Any non-zero value is refused (exit 2) until finite forage exists (D18.2, the next task). |
| `--gear-every N` | 0 (off) | 1 in N founders (founder id % N == 0) starts carrying one lot of each `--gear-wares` ware. The lot is made like a crafted lot: no owner, no use limit. |
| `--gear-wares A,B` | `Spear,StoneHammer` | the gear wares (an unknown name is refused) |
| `--know-every N` | 1 (every adult founder) | Only adult founders with id % N == 0 start knowing `--know-what`; the others start without it. |
| `--know-what` | `recipes` | `recipes`, `designs` or `both` |
| `--archetypes 0\|1` | 0 (seeded personalities) | 1 = experiment-only hawk/dove/retaliator mix: one extra keyed draw, values as in `SENSITIVITY_HOOKS_2026-11-29.patch` (D18.7: never a default) |
| `--pers-spread P` | 0 (unchanged) | Each personality value v becomes 500 + (v - 500) x P / 1000. |
| `--pers-offset k=v,...` | none | Population-wide offsets, clamped to 0-1000. Keys: aggression, riskaversion, reciprocity, forgiveness, sociability, curiosity, nurturing, patience, trust. |

Personality options apply to every mind seeded during the run, newborns included, as in the 29 Nov hooks. A save/load continuation (`--saveday`) of an arm with personality options would seed newborn minds in the loaded sim without them. Use `--saveday` only with default personality options.

Commands (baseline, then the two arms of the paired table):

```
dotnet DotNet/God.Train/bin/Release/net10.0/god-train.dll heuristic --seeds 900001-900008 --tribes 6 --days 30 --needmask FFF --workers 8 --json out/d18/base_8.json
... same --gear-every 6 --json out/d18/gear_8.json
... same --know-every 3 --json out/d18/know_8.json
```

New JSON:
- per run: `Founders` (treatment: gear, knows_recipes, knows_designs, archetype; outcome: alive_end, children, descendants through either parent, goods_made, made_goods_used, exchanges, acquired) and `Acquisition`;
- per arm summary: `d18_founders` (founders grouped by treatment) and `d18_acquisition`.

## Byte-identity evidence

- **30-day probe, 900001-900008, 6 x 12, mask 0xFFF**, before (5b4659e) and after both commits. All final hashes are equal: 6d57a5a45e930f09, 255454ee67425f22, df0ddbc6a86556da, 7d7744d3b53f5db0, 5510ecc2d5952e1a, 2709861daafcf8f8, 86d7cb284ca8de39, 381a20780b86cc37. A recursive comparison of every key in the 5b4659e JSON (per run and summary, `seconds` excluded) found 0 differences, after `a25f867` and again with the counters of `39916c8`.
- **Pinned test** `D18_DefaultSpec_ReproducesThePinnedHash`: the 2-day default run (900001, 6 x 12) gives `6e77f230fca02912`. That value was measured on a build of 5b4659e. The test runs both the default `HRunSpec` and the options parsed from an empty command line, with the counters observing.
- **The options change the run:** on 900001-900004 the final hash of 900001 is 48edf244... (gear 1 in 6), 4111c769... (archetypes), de3c2d4e... (aggression +300, risk aversion -300), d9a279fd... (forage places 1) and 0e96040a... (knowledge 1 in 3), all different from 6d57a5a4.... Of these 4-seed checks, the archetype arm reproduces the sensitivity finding: per adult founder, survival is hawk 44%, dove 91%, retaliator 78%; descendants are 2.0 / 2.9 / 3.1; goods made are 2.1 / 1.5 / 3.7. Strikes are 1,268, against 0 for the same 4 seeds at baseline.

## Acquisition counters (D18.4)

`AcquisitionObserver` works on the runner side only. It reads events, plus a few physical facts at the moment of the event; it never uses ownership.

Every lot entering a person's carry is classified by how it got there:

- **ordinary**
  - `store_familiar`: from a store or workstation bin of a building the taker deposited into, made goods at, or slept in on its last night
  - `store_unstocked`: from a building nobody was seen stocking
  - `ground_pickup`
  - `handed_voluntarily`: a held-out lot, with no threat between the two in the last day
- **unfamiliar**
  - `store_others_absent`: others stocked the building, the taker never did, and none of the stockers is awake within 2 edges
- **coercive**
  - `store_others_present`: the same, but a stocker is awake within 2 edges
  - `yielded_under_threat`: a hand-over within one day of a Threaten gesture by the taker, or of a Surrender gesture to it
  - `grab_from_sleeper`: from the carry of a living person who is asleep or unconscious
- **other**
  - `grab_from_dead`

An awake person's carry cannot be taken (the motor resists), so no other "from another's carry" case exists.

Acquired units are followed to their first fate: consumed (eaten, drunk, treated), recipe_input, built_in (site contribution or Built), installed, equipped, used_as_tool, worn_out, handed_on, deposited, dropped, lost_on_death, spoiled, taken_from_taker, or held_at_end. If acquired units merge with other units of the same ware in a carry, the acquired units are assumed to leave first.

Value is measured in embodied raw milli-units, computed from catalogue recipes: raw or forage 1000, a plank 500, cooked fish 2000.

Check: `handed_voluntarily` lots equal the existing `hand_overs` counter in every arm (62 / 26+1 / 77).

**Caveat:** `store_others_present` follows the definition given for this task (a store taken from while its stockers are present). It measures presence, not threat. On these seeds it is almost all of the coercive group, while threat-backed yields (1 in the gear arm) and grabs (0) were rare. Read it as an upper bound on store coercion.

## Paired demonstration (30 d, 900001-900008, 6 x 12, mask 0xFFF; same seeds and start, different trajectories)

| | baseline | gear 1 in 6 | knowledge 1 in 3 |
|---|---|---|---|
| Alive at day 30 (8 seeds) | 1,544 | 1,535 | 1,489 |
| Births | 993 | 976 | 954 |
| Goods made / made goods used | 1,299 / 2,709 | 1,459 / 2,688 | 780 / 1,814 |
| Exchanges observed / hand-overs | 28 / 62 | 11 / 27 | 34 / 77 |
| Takes submitted / strikes landed | 6,832 / 7 | 6,472 / 0 | 2,930 / 0 |
| Acquired lots: ordinary / unfamiliar / coercive | 4,291 / 1,429 / 809 | 4,128 / 1,267 / 679 | 1,938 / 327 / 332 |
| of which store_familiar / store_others_present / yielded / grabs | 3,952 / 809 / 0 / 0 | 3,855 / 678 / 1 / 0 | 1,838 / 332 / 0 / 0 |
| Value acquired (raw units): ordinary / unfamiliar / coercive | 5,011 / 1,504 / 865 | 4,882 / 1,320 / 723 | 2,537 / 385 / 427 |
| Coercive units' fates | recipe input 491, deposited 173, built in 98, dropped 60, held 42, spoiled 10, consumed 4, handed on 3, lost 1, tool 1 | recipe input 402, deposited 144, built in 88, held 40, dropped 29, consumed 9, spoiled 9, tool 1 | recipe input 143, built in 129, deposited 102, held 22, tool 7, consumed 6, dropped 5, lost 1, spoiled 1 |
| Ordinary units' fates (top) | recipe input 2,245, deposited 941, built in 409, dropped 405, consumed 326, held 276, tool 93 | recipe input 2,026, deposited 971, built in 481, consumed 395, dropped 383, held 286, tool 73 | recipe input 709, deposited 583, built in 466, consumed 276, dropped 170, held 137, tool 36 |
| Adult founders: descendants per founder | 3.85 (576) | treated 3.68 (96), untreated 3.77 (480) | treated (knows recipes) 3.34 (192), untreated 3.75 (384) |
| Adult founders: survival, goods made per founder | 98.8%, 2.10 | treated 99.0%, 2.60; untreated 99.6%, 2.30 | treated 95.3%, 3.18; untreated 97.9%, 0.26 |
| Adult founders: made goods used per founder | 4.18 | treated 3.55, untreated 4.21 | treated 5.70, untreated 1.55 |

Per seed, ordinary / coercive lots at baseline: 900001 836/113, 900002 245/52, 900003 384/53, 900004 487/99, 900005 941/186, 900006 531/121, 900007 452/91, 900008 415/94 (`d18_acquisition.per_seed_groups`).

Reading, without interpretation beyond the numbers:
1. As in the 29 Nov sweep, starting gear and initial knowledge give their holders no reproductive advantage on these seeds. Gear founders have 3.68 descendants against 3.77. Founders who know recipes make 12x the goods of those who do not, but have fewer descendants (3.34 against 3.75) and slightly lower survival.
2. Most acquisitions are ordinary store withdrawals: about 66% of lots at baseline, and 61% are `store_familiar` alone. Acquired goods mostly become recipe inputs, building material or deposits. Few are eaten: 326 of 4,383 familiar-store units, 4 of 883 coercive units.
3. When only 1 in 3 founders knows recipes, takes fall by more than half (6,832 to 2,930), and so do withdrawals from others' stores (1,429 to 327). Store traffic is driven by make plans.

## Not done

- Finite forage stock and regeneration (D18.2) are not implemented. The options exist but are refused if non-zero, and the next agent implements them.
- No multi-generation validation (D18.5 step 2); 30-day arms only.
- `store_others_present` treats presence as coercion. If the lead wants threat-backed store coercion separately, a nearby-threat condition (a Threaten gesture from or to the taker near the store) can be added to the observer without any sim change.
