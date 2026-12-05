# D30 WP4: social behaviour of the reference heuristic (SocialWP4)

Branch `d30-social` (from unity/poc dc439fc). Owner: the social behaviour agent. Status: first checkpoint (5 Dec 2026).

Everything here is the hand-written heuristic policy. Personality values (aggression, risk aversion, forgiveness, reciprocity,
sociability, nurturing) are **assigned**; "hawk", "dove" and "retaliator" below are labels for assigned personality values,
not observed strategies and not inherited characteristics. What a person did in a run is reported as observed counts. Nothing
here is learned or evolved.

## The option

One named policy option: `HeuristicPolicy.SocialWP4` (run spec `Social`, command line `--social 1`, default 0). No new
`--p3` bit. With it off, every changed code path is skipped and the new mind fields stay empty, so state hashes are unchanged
(see "Neutral when off").

## Gap table (what the reference intelligence could and could not do at dc439fc)

| Behaviour | At dc439fc | With SocialWP4 |
|---|---|---|
| Coercion (threaten, yield, refuse, escalate) | Only against other factions: anyone with the same faction field (`FKin`, "kin by sight") was exempt. One tribe = no coercion at all. | Exemption is by real relatedness from kin beliefs (`KinData.RHat` >= 125, i.e. cousin or closer) or a bond, not faction. Faction is one input (it decides who joins whose side), never a blanket exemption. |
| Hawk / Dove / Retaliator | Assigned personality only scaled the one-faction rule. | Demand: gain = value x P(yield) x aggression; cost = P(refuse) x (fight risk) x risk aversion + cooperation value lost + witnesses + reciprocity. Answer: yield cost vs refusal cost (P(escalation) from odds and the threatener's past coercion). Escalation after a refusal is weighed again with what it sees. |
| Odds of a quarrel | Own weapon against the other's (or none). | `QuarrelOdds`: own best strike + tied people within 2 (own group against an outsider) against the target's visible arms (`EntityShows`, the 3 shown wares) + others within 2; same-group unrelated bystanders count half. |
| Reputation, witnesses | None. | Overheard threats (`HeardMsg.ToMe = false`) lower trust in the threatener and count as coercion seen (`Coercer`); untied awake people within 4 of the target are witnesses and raise the cost of demanding and escalating. |
| Grudges from coercion | Strikes only. | A yield to an unrelated person leaves a grudge scaled by (1 - forgiveness) and reciprocity. |
| Memory of who yields | None. | `Yielded` (+1 yield, -1 refusal) moves the estimated chance of yielding next time. |
| Collective defence | Defend kin only when struck. | Stand by a threatened tied or familiar person (Follow to them; counted `stand_bys`). |
| Kin-directed help | Sharing by faction. | Share weight = relatedness x nurturing + reciprocal help received (`Helped`) + trust - coercion seen. |
| Reciprocal cooperation | Deals existed. | A hand-over received in a deal counts in `Helped`, which lowers the will to coerce that person and raises sharing with them. |
| Theft (taking from sleepers) | From other factions only. | From any unrelated non-infant sleeper; valued at net `DisputeGain` of the visible wares (not a flat value), so cheap goods are not worth the retaliation. |
| Investment in arms | Weapons valued only as tools. | `ArmsValue`: a better weapon is worth (conflicts it has been in, capped 20) x 20 x relative gain x aggression. Zero until it has met conflict. |
| Trade / specialisation | Offers, exchanges exist (D18). | Not changed by WP4 (see limitations). |
| Guarding stores, accumulation for power | Not modelled. | Not added (see limitations). |

## Physical modulation of conflict (coordinator note 2)

What changes the outcome of a blow, a wound or resistance in the sim as it is (checked in `EffectHandlers.UN8a.cs`,
`EffectHandlers.E1.cs`, `Catalogue`):

- **Does:** the held or armed weapon's `StrikeAttack` (empty hand 1, stone hammer and axe 2); training (strike bonus, evasion);
  worn armour (`Defence`); fortified cover; health (only as remaining hit points: blows until unconscious and death); pain
  >= `PainBreaksOff` interrupts the action; unconscious, asleep or dead bodies can be grabbed; numbers only as separate
  individual blows.
- **Does not:** age stage (children past infancy and elders strike exactly as adults; infants are Helpless and can only wait,
  sleep or gesture), hunger, energy, health level, wounds, pain below the break-off. Carry strength is one global value.
- **Not perceived by others:** another person's health or injury.
- **Precise missing rule (not implemented; the lead decides):** blow attack scaled by the striker's age stage and health, the
  smallest candidate being child x0.5, elder x0.75, health below 500 permille x0.5 (integer, in the strike resolution).
- Decisions therefore use only visible arms, numbers nearby and the own injury.
- **The Spear has no unified strike row** (only `Military` stats); `StrikeRow(Spear)` is null and it adds nothing to a blow.
  The benchmark arms "armed" roles with a stone axe (attack 2) for that reason. Earlier benchmark runs that used a spear were
  in fact unarmed and are not reported.

## Mind state added (coordinator note 3)

`HeuristicMind`: three maps `Yielded`, `Coercer`, `Helped` (person id -> -20..20) and four scalars (`StandAgainst`,
`StandVictim`, `StandSeen`, `ArmsUse`).

- Bounded: each map holds at most `SocialCap` = 16 entries; a new entry evicts the weakest |value| (ties: the highest id).
- Hashed: in `HeuristicMind.AddTo` behind marker `0x5D30`, only when any of them is non-empty or non-zero (so off-runs keep
  their hashes).
- Saved: minds are saved as JSON; the readonly dictionaries are populated on load.
- Released with the dead: the whole mind is released by `UnifiedState.Release`.
- Cost per person: three empty dictionaries (~80 bytes each) + 28 bytes of scalars when unused (about 270 bytes); full
  maps 3 x 16 entries x ~24 bytes, about 1.4 KB at most.

## Benchmarks: `god-train social`

`god-train social [--seeds 900001-900003] [--days 3] [--workers 2] [--scen a,b-plenty,...] [--arms 0,1] [--json FILE]`.
Wilderness, one tribe; the fixture at tick 0 places goods, hunger, kin beliefs (told, full siblings) and overwrites the
assigned personality (hawk 900/100/500/300, dove 100/900/900/700, retaliator 300/500/100/900 for aggression, risk aversion,
forgiveness, reciprocity). Famine = 1 forage place a hex, stock 1, no regrowth.

Columns per role (mean over seeds): alive fraction, nutrition eaten, busy ticks (awake and working), nutrition per 100 busy
ticks, units held at the end (arms excluded), health, blows received, blows dealt, units received/given by hand-over (a
yield or a deal) and by grab (from a sleeper, unconscious or dead body). Per run: Gini of nutrition and of holdings, deaths
(by wound), births. Ranges in brackets are min-max over the seeds.

### Checkpoint 1 results (4 days, seeds 900001-900003, both arms)

Output: `out/d30s/cp1.txt`, `out/d30s/cp1.json` (not committed).

Behaviour counts per run (mean, min-max over 3 seeds), social 0 (dc439fc behaviour) -> social 1:

| Scenario | threats | yields | refusals | escalations | retaliations | takes | deaths (wound) |
|---|---|---|---|---|---|---|---|
| a dyad hawk(axe)/dove, store 8 | 0 -> 0 | 0 -> 0 | 0 -> 0 | 0 -> 0 | 0 -> 0 | 7 -> 7 | 0 -> 0 |
| a2 dyad hawk(axe)/retaliator | 0 -> 0 | 0 -> 0 | 0 -> 0 | 0 -> 0 | 0 -> 0 | 7.3 -> 7.3 | 0 -> 0 |
| a3 hungry hawk(axe)/dove with 4 food | 0 -> 0.7 (0-1) | 0 -> 0.3 | 0 -> 0 | 0 -> 0.3 | 0 -> 11.3 (0-34) | 0 -> 1.3 | 0 -> 0.3 (0.3) |
| b-plenty 12 mixed | 0 -> 0.7 | 0 -> 0 | 0 -> 0 | 0 -> 0.3 | 0 -> 32.7 (0-56) | 3 -> 3.3 | 0 -> 0.3 (0.3) |
| b-scarce 12 mixed | 0 -> 0.3 | 0 -> 0 | 0 -> 0 | 0 -> 0 | 0 -> 0 | 2.7 -> 2.3 | 0 -> 0 |
| b-famine 12 mixed | 0 -> 0 | 0 -> 0 | 0 -> 0 | 0 -> 0 | 0 -> 0 | 3.3 -> 3.7 | 0 -> 0 |
| c-nokin exploiter + 5 doves | 0 -> 0.3 | 0 -> 0 | 0 -> 0 | 0 -> 0.3 | 0 -> 24.3 (0-53) | 1 -> 1.3 | 0 -> 0 |
| c-kin (doves siblings) | 0 -> 0.3 | 0 -> 0 | 0 -> 0 | 0 -> 0.3 | 0 -> 0.3 | 1 -> 2 | 0 -> 0 |
| c-kin-ret (retaliator siblings) | 0 -> 0.3 | 0 -> 0 | 0 -> 0.3 | 0 -> 0.3 | 0 -> 70 (0-210) | 1 -> 1 | 0 -> 1 (0-3, all wounds) |
| c-hungry (exploiter hungry) | 0 -> 1.7 (1-2) | 0 -> 1.3 (1-2) | 0 -> 0 | 0 -> 0.3 | 0 -> 28 (0-84) | 0.7 -> 2.3 | 0 -> 0.3 (0.3) |
| d kin / non-kin in need | 0 -> 0 | | | | 0 -> 0 | 0.3 -> 1 | 0 -> 0 (shares to kin 0.3 -> 0.3, to others 1 -> 1) |
| e complementary goods | 0 -> 0 | | | | 0 -> 0 | 0 -> 0 | 0 -> 0 (exchanges 0 -> 0) |

Material consequences (per role, mean over seeds; nutrition eaten in 4 days, health permille, alive fraction):

| Scenario, role | social 0: nutr / health / alive | social 1: nutr / health / alive | received (hand / grab) |
|---|---|---|---|
| a3 hungry armed hawk | 1050 / 970 / 1.00 | 1607 / 934 / 1.00 | 1.3 / 1.3 |
| a3 dove holding food | 1693 / 973 / 1.00 | 960 / 647 / 0.67 | gave 1.3 grabbed |
| c-hungry exploiter | 1160 / 998 / 1.00 | 1817 / 900 / 1.00 | 3.0 / 0.7 |
| c-hungry victims | 1385 / 990 / 1.00 | 1231 / 925 / 0.93 | gave 0.6 / 0.1 |
| c-kin-ret exploiter | 1263 / 971 / 1.00 | 1263 / 643 / 0.67 | - |
| c-kin-ret victims (retaliators) | 1371 / 988 / 1.00 | 1351 / 838 / 0.87 | - |
| c-nokin exploiter (fed) | 1013 / 988 / 1.00 | 1133 / 885 / 1.00 | grab 0.7 |
| b-plenty hawks | 1749 / 986 / 1.00 | 1653 / 894 / 0.92 | - |

Gini of nutrition: a3 0.12 -> 0.19; c-hungry 0.07 -> 0.13; others within the seed spread.

Reading: coercion appears where it materially pays: a hungry person with visibly better arms near an unrelated person
holding food. There the coercer gains about 550-650 nutrition over 4 days and the holder loses, sometimes dies. A fed
exploiter rarely demands; the demand loses to building and foraging because the food's value to it (`DisputeGain`) is
small while it is not hungry. Against relatives of each other who are retaliators (c-kin-ret), one coercion started a
retaliation chain that killed the exploiter in one of three seeds: an outcome, not a rule. Variation between seeds is large
(most counts are 0 in one seed and several in another); 3 seeds of 4 days are a smoke test, not a measurement.

## Limitations and what is never chosen

- **Stand-bys and flees** are implemented but were chosen 0 times in the benchmarks (one flee in c-kin-ret). A stand-by needs
  a witness to overhear a threat to a tied person within reach; with so few threats this barely arises.
- **Kin-directed sharing** (d): unchanged by WP4 (0.3 shares to kin, 1 to others per run). Sharing is limited by the
  existing share gate (surplus in hand, the other asks), not by the weight WP4 changes.
- **Exchange** (e): 0 in both arms. The food holder has no use for logs, so no offer is worth making; a hungry person never
  offers labour or future food. Missing: a way to offer a service or a promise for food (not added).
- **Dyads a/a2** (fed hawk, store food): no threats. Both eat from the store and forage; nothing in the other's hands is worth
  more than its forage cost.
- **Retaliation chains** (b-plenty, c-nokin, c-kin-ret): one sleeper theft or one blow sets off tens of retaliations between
  the same two people. This is the existing retaliation rule now able to fire inside one tribe; it is the main cost WP4 adds
  and the main cause of the deaths. Not damped here (a change to the shared retaliation rule belongs to the BRAIN agent).
- **Guarding stores, accumulation for power, investment in productive advantage:** not added. Stores have no ownership in
  the sim (TAKE from any store), so guarding would be a pure policy invention; reported as a gap, not filled.
- **Arms investment** (`ArmsValue`) is wired into the worth of a weapon but no benchmark ran long enough for anyone to make
  one; not yet observed.
- **Missing physical rule** (blow strength by age stage and health): see above. Until it exists a child with an axe is as
  dangerous as an adult with one, and exploiting the physically weak can only mean exploiting the unarmed and the alone.

## Neutral when off

- R151: `research --preset C1|C6 --seed 900001 --days 20 --hash-every 1`, dc439fc (clean scratch worktree build) against
  this branch with SocialWP4 off: C1 20/20 and C6 20/20 day hashes identical; every output file byte-identical except
  `memory.csv` (wall clock) and `run.json` (code hash and timings).
- With it on (`--preset C1 --social 1`, 6 days): `--memo-check 1` completes clean; hashes differ from the off run from day 1
  (the option is active); a resume from the day-3 checkpoint reproduces the continuous run file for file (hashes, lineage,
  statistics, events).
- `god-train health` (sim-health.ps1) runs the default (off) configuration only; it has no option to pass `--social 1`.
