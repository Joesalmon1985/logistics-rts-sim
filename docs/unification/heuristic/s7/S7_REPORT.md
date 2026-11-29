# S7 report: infant thirst, long run, P7 scorecard, small recordings, life histories

Branch `unity/poc` (R91: one agent plus one Sonnet helper on the trace exporter and viewer). From `1a221f9`. Unified mode only; legacy untouched. The heuristic brain is scripted reasoning over the percept (mechanical/reference evidence), never learned. Numbers: `S7_NUMBERS.json`. Full suite: `FULL_TEST_OUTPUT.txt`.

## 1. Infant thirst (R100)

**Measured cause** (runner diagnosis added in `468496d`; S6 build, held-out 900001-900020, 6 x 12, 120 d; same results as S6 final: 592 thirst deaths, 566 of run-born):

| Thirst deaths of run-born, by age | count |
|---|---|
| infant (under 0.3 y, helpless) | 255 |
| 0.3-0.6 y (just walking) | 120 |
| 0.6-1 y | 21 |
| 1-2 y | 34 |
| born in the run, already adult | 136 |

- Infants: 236 of 255 were **held** when they died; 203 had been **fed within a day** (90 within a quarter day); 16 never fed; 19 had no holder.
- So carers were present and feeding, but not often enough for thirst. The infant's food is its drink (R97 default 2), and carers feed an infant **when it cries**. Crying came only from hunger or cold (`Percept.LookOf`). Thirst rises faster than hunger, so a thirsty infant that was not yet hungry was silent.
- Walkers (0.3 y and older, 311): 114 never drank in the run, 187 last drank 1-3 days before death. 199 had not been fed by anyone for over 2 days. This is the child-after-infancy gap (no one carries or feeds them, and they drink too rarely); not changed in S7.

**Fix (`952b87e`, generic physics, percept look):** an infant also cries when its thirst pressure is at or above the cry threshold (300). Nothing else changes: the carers' existing Care rule answers crying with a feed, and the feed relieves thirst by the food's nutrition. Tests: `S7Tests` (2): a thirsty infant cries, a quenched one does not; a walking child does not cry.

**Before/after** (held-out 900001-900020, 6 x 12, 120 d, S6 runner and gate; sums or means over 20 seeds):

| | S6 (before) | **S7 (thirst cry)** |
|---|---|---|
| S3 / S4 / S5 / S6 gate seeds | 20 / 20 / 18 / 18 | **20 / 20 / 20 / 20** |
| Surviving founded settlement (seeds) | 20 | 20 |
| R98: d120 >= 85% of d60 | 16 | **20** |
| Mean alive d60 / d120 | 244 / 240 | **358 / 581** |
| Births | 8,624 | **17,214** |
| Infant deaths (all causes) / child deaths | 277 / 236 | **214 / 143** |
| Thirst deaths of infants | 255 | **156** (held 127, fed within a day 52, never fed 51) |
| Thirst deaths of run-born, all ages | 566 | 777 |
| ... of them 0.3-2 y / born adults | 175 / 136 | 204 / **417** |
| All thirst deaths | 592 | 837 |
| Starvation deaths | 26 | 225 |
| Founded / surviving settlements | 214 / 53 | 289 / 85 |
| Exchanges / landed strikes / wound deaths | 647 / 2,290 / 177 | 1,181 / 5,183 / 244 |

**Reading:**
- The infant fix works where it acts: infant thirst deaths fell 255 -> 156 and all infant deaths 277 -> 214 while births doubled. Per birth, infant thirst deaths fell from 3.0% to 0.9%.
- More infants survive, mothers wean sooner (nursing blocks conception), and the population **grows** instead of holding: 240 -> 581 at d120, still rising at d120 on every seed (generation 7 on all seeds).
- Thirst deaths in absolute numbers rose (592 -> 837) because there are 2.4x as many people. They moved to **born adults and walking children** (417 and 204). Most of them last drank over 3 days before (244) or 1-3 days (349), and 611 had not been fed by anyone for 2 days. This is crowding at water and the post-infancy gap again, not infant care. Starvation rose too (26 -> 225).
- Wound deaths rose with population (177 -> 244; 2.4x the people). Strikes 2,290 -> 5,183.
- The S5 kin-defence criterion is met again on 900003 and 900016: more people, more conflict.

## 2. Long run (300 d) and save/load

Launched at 19:16 on the S7 build (`468496d`): 6 x 12 x 300 d on 900001-900005 with `--lives 1`, and 900001 with `--saveday 150` (saves at the end of day 150, loads a second sim, compares the state hash every 30 days to day 300). **They had not finished when the time budget closed** (the population at d120 is 2.4x S6's, so a 300-day run is far slower than estimated). Results: see the "Addendum" if added later; otherwise not shown in S7.

What is shown: the save/load continuation code itself, on 900001 at 6 x 12 for 12 days with a save at day 6: hash at day 12 `42325c0057895663` for both the uninterrupted and the loaded sim (equal). The S3 test `D16_8_HeuristicMinds_SaveLoad_ContinuationHashesEqual` passes as before.

## 3. P7 prosperity scorecard (observer only)

Runner keys `p7_scorecard[seed].by_birth_tribe` and `.by_founder_line`. A **founder line** is the maternal line: a founder is its own line; a child takes its mother's line. Per group:
- `members_ever`, `living`, `births` (members born in the run), `max_generation`;
- `goods_made` (crafted units), `made_goods_used` (crafted lots eaten, built in, processed or used as tools by members);
- `buildings_completed` (sites the member founded that were completed);
- `settlements_slept_in_now` (distinct observer settlements members slept in on the last night);
- `exchanges`, `strikes_given`;
- `mean_condition_health_permille` of the living.

## 4. Small recordings

**Cause of the size** (helper, measured on `s6_6x12_120d_500004.json`, 167.6 MB):
- Frames are 156.6 MB (93%): 7,201 frames at every 20 ticks, with the population growing from 72 to 564. Dead persons were still written at full width every frame. Bytes grow as frames x people.
- Events are only 10.8 MB: drink 199,795 events (5.6 MB), forage 84,835 (2.5 MB), gesture 38,381, take 17,659 (0.46 MB). The repeated takes were not the cause.

**Options added** (`f64e14a`; defaults byte-identical, final world hash unchanged with compaction, tested):
- `--compact 1`: drink, forage and collect events become per-day counts in `meta.dropped`; dead persons are short rows. Births, deaths, sites placed and completed, deposits, hand-overs, takes, gestures, strikes, learned and settlements founded are always kept.
- `--max-mb N`: when frames outgrow the cap, every other frame is dropped and the stride doubled (`meta.every`, `meta.baseEvery`).
- Viewer (`a14d984`): pads short rows, adds dropped counts, tolerates unknown kinds, labels compacted traces "S7: ".

**Recorded with the S7 fix** (build of `468496d`; local only, `s7_*` in `.git/info/exclude`):
- `tools/replay-viewer/samples/s7_6x100_40d_900003.json` (+ `.js`): 23.7 MB, 302 frames (stride 160 ticks), 80,206 events, 40 days, final hash `5033340648d683ae`.
- `tools/replay-viewer/samples/s7_6x12_300d_500004.json` (+ `.js`), re-recorded with the fix after the close: 25.1 MB, 143 frames (stride 2,560 ticks, about 2 days, because the population grew), 434,637 events, 300 days, final hash `578fbc9464cb163f`. It replaces the helper's earlier recording without the fix (`6f45c6f3525a1250`).

**Load test:** each file was parsed fully with node `JSON.parse`. No browser was opened; the viewer's rendering of these files has not been seen.

## 5. Life histories

Generated by the runner's `--lives 1` from the 300-day run (each person's observed birth, parents, settlements slept in, goods made, buildings, hand-overs and exchanges, strikes, children, death). That run had not finished at the close, so **no life history is given here**; none is invented. A 12-day smoke run shows the format, e.g. founder #29 of 900001: man, tribe 2; slept under a roof on 7 sampled nights (settlements 9, 10, 13) and in the open on 5; collected 5 raw units, gave 9 labour; made 1 CookedFish and used it; handed something to another once; struck #51 (tribe 4) twice and was struck by #51 twice; two children, born days 5 and 11.

## Owner questions (defaults applied)

| # | Question | Default |
|---|---|---|
| S7-1 | An infant cries from thirst as well as hunger and cold (same threshold, 300). Changes unified-mode hashes (behaviour), not the catalogue or legacy | on, as built |
| S7-2 | After the fix the population grows without a plateau to d120 (581 mean, still rising). Should there be a limiting factor beyond water and housing (P2 scarcity, disease with density)? | none added |
| S7-3 | Children after infancy (0.3-2 y) and born adults now carry most thirst deaths: no one feeds a walker, and walkers drink rarely at crowded water. A care rule for walking children (feed or lead to water), or food-as-drink up to a later age? | not changed |
| S7-4 | P7 founder line = maternal line; condition = mean health permille of the living | as built |
| S7-5 | Trace compaction: drink, forage and collect become per-day counts; dead persons short rows; `--max-mb` halves frames | as built (helper) |

## Tests

- `check-game-compile.ps1`: 0 errors before each commit.
- New `S7Tests` (2) pass; S3Tests (incl. save/load) pass.
- Targeted run (Audit, Percept_LocalOnly, Brain_Budget, S3-S7, pins, SmokeParity, Legacy, HeuristicBrainTests, Trace): 54 passed, 1 failed: `Brain_Budget`, which passed when run alone a minute later. That run was beside the 20-seed arm, the long runs and two traces, so the failure was a wall-clock budget under load.
- Full suite (`FULL_TEST_OUTPUT.txt`, started 19:21 on `468496d`, beside the same jobs): God.Sim.Tests 674/675. The failure is `World_Scale_NoAllPairs`, a known load-sensitive test (R100). God.Runner.Tests: 439 passed, 1 skipped, 0 failed (44 min).

## Not done

- The 300-day long run, the save at day 150 / load / continue to day 300, the P7 scorecard numbers and the life histories had not finished. The code is in (`468496d`) and the runs were launched.
- The thirst of walking children and born adults (S7-3).
- P7's "run after each of P1-P6".

## Addendum (after the close): 300-day run, P7 scorecard, life histories

Finished after the budget on the S7 build (`468496d`): 6 x 12 x 300 d, held-out 900001-900005, `--lives 1`. The day-150 save/load continuation (900001, `--saveday 150`) was still running when this was written: **not shown**.

**Population** (alive at day 30/60/90/120/150/180/210/240/270/300) and generations reached:

| Seed | Alive by 30 days | Births | Max generation |
|---|---|---|---|
| 900001 | 165/311/433/581/666/771/771/843/916/1016 | 3,110 | 16 |
| 900002 | 190/371/443/601/724/825/798/766/803/810 | 3,027 | 15 |
| 900003 | 202/419/588/765/967/952/962/954/993/1033 | 3,748 | 15 |
| 900004 | 192/338/454/543/592/678/683/736/794/760 | 2,741 | 15 |
| 900005 | 202/377/452/618/695/733/732/698/774/772 | 2,964 | 16 |

- **The society persists** on 5/5 seeds: 760-1,033 alive at day 300. Growth slows after about day 180 and flattens on 900002, 900004 and 900005. One birth tribe died out (900004, tribe 4: 63 births, none alive at d300).
- Deaths (5 seeds): old age 9,869, thirst 706 (+7 with starvation), exposure 416, starvation 268, wound 113, childbirth 102, disease 78.
- Exchanges observed 933; landed strikes 2,517. S3 gate 5/5; S6 gate met on 5/5 seeds.
- Founded / surviving settlements per seed: 11/3, 11/2, 25/7, 19/8, 13/4.

**P7 scorecard** (day 300; per birth tribe: living, births, made goods used, buildings completed, settlements slept in on the last night, mean health permille). Full tables: `p7_scorecard` in `S7_NUMBERS.json`.
- Founder lines (maternal) still living at d300: 21, 20, 23, 17 and 19 of 72 per seed.
- Example, 900001: tribe 0 62 / 303 / 49 / 108 / 1 / 857; tribe 1 235 / 720 / 1,010 / 178 / 1 / 850; tribe 2 174 / 668 / 703 / 158 / 4 / 894; tribe 3 230 / 575 / 545 / 127 / 7 / 732; tribe 4 110 / 324 / 243 / 67 / 3 / 836; tribe 5 205 / 520 / 1,211 / 81 / 4 / 770.
- Made-goods use differs widely between tribes of one seed. In 900003 it is 1,370-1,388 for tribes 1 and 5 and 1-5 for tribes 2-4. Living members and settlements are not ranked the same way.

**Life histories** (seed 900001, generated by `--lives 1` and `scratchpad lives.js` from the runner's observed lives; nothing added). Nights are the observer's nightly sample. A life is short here: about 60-80 days on the calendar life scale.

A. Person #100, man, birth tribe 2, founder line #25, generation 1. Born on day 11 to mother #25 (tribe 2, founder) and father #29 (tribe 2, founder). Slept under a roof on 35 sampled nights and in the open on 37; settlements: settlement 13 17 nights; settlement 4 16 nights; settlement 10 2 nights. First 13, last 4. Collected 8 raw units, gave 6 labour; made nothing; used 0 made goods; completed buildings as founder: none. Handed things to others 0 times, received 0; 0 observed exchanges. Landed 2 strikes on #93 (tribe 4, born day 8); was struck 0 times. Children: 15 (born days 26, 29, 32, 33, 37, 38, 39, 43, 44, 46, 50, 51, 58, 66, 77; 0 alive at day 300; deaths: oldage d98, oldage d102, oldage d104, oldage d103, oldage d109, oldage d107, oldage d110, disease d95, oldage d116, oldage d117, exposure d113, oldage d120, wound d103, oldage d138, oldage d147). Died on day 83 (oldage).

B. Person #29, man, birth tribe 2, founder line #29, generation 0. A founder, present at day 0. Slept under a roof on 45 sampled nights and in the open on 18; settlements: settlement 10 21 nights; settlement 9 18 nights; settlement 13 4 nights; settlement 4 2 nights. First 9, last 9. Collected 24 raw units, gave 9 labour; made 17 CookedFish; used 14 made goods; completed buildings as founder: none. Handed things to others 1 times, received 3; 0 observed exchanges. Landed 6 strikes on #51 (tribe 4, founder), #52 (tribe 4, founder), #55 (tribe 4, founder), #93 (tribe 4, born day 8); was struck 6 times by #51 (tribe 4, founder), #55 (tribe 4, founder), #93 (tribe 4, born day 8). Children: 14 (born days 5, 11, 14, 20, 23, 28, 28, 30, 39, 43, 45, 51, 55, 60; 0 alive at day 300; deaths: oldage d75, oldage d83, oldage d89, oldage d93, oldage d93, oldage d99, oldage d97, oldage d102, oldage d111, oldage d117, oldage d119, oldage d126, oldage d125, oldage d132). Died on day 63 (oldage).

C. Person #391, man, birth tribe 2, founder line #30, generation 3. Born on day 67 to mother #272 (tribe 2, born day 49) and father #107 (tribe 4, born day 14). Slept under a roof on 53 sampled nights and in the open on 18; settlements: settlement 10 49 nights; settlement 4 3 nights; settlement 9 1 nights. First 10, last 10. Collected 2 raw units, gave 18 labour; made nothing; used 1 made goods; completed buildings as founder: 2 BLD-053. Handed things to others 0 times, received 0; 0 observed exchanges. Landed 0 strikes; was struck 0 times. Children: 12 (born days 81, 83, 85, 85, 91, 93, 100, 100, 107, 113, 117, 129; 0 alive at day 300; deaths: oldage d151, oldage d155, oldage d159, oldage d158, oldage d167, oldage d169, oldage d174, oldage d172, oldage d176, oldage d184, oldage d187, oldage d202). Died on day 138 (oldage).

**Save/load at day 150 (900001, 6 x 12):** the run was saved at the end of day 150 (minds included) and loaded as a second sim. That sim ran on to day 300. The state hashes of the loaded and the uninterrupted sim are equal at days 180, 210, 240, 270 and 300 (day 300: `186786e36c98344d`). The final hash also equals that of the 5-seed run without a save, so saving does not disturb the run.
