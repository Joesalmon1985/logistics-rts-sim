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
- **Rule added (batch 2, lead ruling):** `UN8.BlowByBody`: the damage of a blow x the striker's body permille: child 500,
  elder 750, and x 500 when its health is below 500 permille (provisional values, integers, factors multiplied). Tuning
  default 0 (the historical flat blow); the runner sets 1 unless `--blow-by-body 0`. Fixture tests:
  `D30BlowByBodyTests` (child, elder, wounded, historical, runner option). Hunger and energy do not scale blows.
  Shots (`EffectKind.Shoot`, catalogue agent A's ranged combat) use the same body permille: it is applied inside `StrikeHandler.Hit`, which a shot
  also goes through (no edit to `EffectHandlers.D30.cs`). In the quarrel odds a shown ware counts as arms when its first person-targeted
  row strikes or shoots (read from the catalogue row, so ranged arms count once the brain can use them).
- **What a decision sees:** its own life stage and health (self-knowledge), the other's visible arms (`EntityShows`) and
  visible life stage (`Look & StageMask`). Another's health, wounds and unconsciousness are not in the percept (not widened).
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
- Batch 2 adds `Blows` (blows dealt to a person since it last forgave them) and `Deposited` (building -> ware it put there),
  same cap, hashed behind `0x5D31` only when non-empty; `Blows` entries go when the grudge is forgiven, `Deposited` entries
  when it takes from that building or finds the ware gone.
- Cost per person: five empty dictionaries (~80 bytes each) + 28 bytes of scalars when unused (about 430 bytes); full
  maps 5 x 16 entries x ~24 bytes, about 2.3 KB at most.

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

## Batch 2 (checkpoint 2)

### Retaliation as an estimate (lead ruling 3)

`RetaliateScoreWp4` (SocialWP4 only): deterrence = grudge x (400 + reciprocity) x 2 / (2 + blows it has dealt that person since it
last forgave them) x (1 - forgiveness / 2), plus untied witnesses x 30 x reciprocity / (1 + blows); minus the chance of losing
the exchange (odds from visible arms, numbers and bodies) x risk aversion; minus the cooperation it would spend (help
received, trust, familiarity, believed relatedness x nurturing). A forgiven grudge clears the blow count.

Correction to checkpoint 1: `retaliations` counts planner choices (a Strike intention re-chosen at every decision while
walking up), not blows. The "84-210 retaliations" were choices; the longest quarrel then was about 10 blows between one pair.
Quarrel lengths are now counted from `Struck` events per pair.

6 days, seeds 900001-900005, median (min-max); arm 2 = SocialWP4 with the batch-1 (S5) retaliation rule (diagnostics only),
arm 1 = batch 2:

| Scenario | retaliation choices 2 -> 1 | pairs by blows (1 / 2-3 / 4-9 / 10-29 / 30+), 2 -> 1 | wound deaths 2 -> 1 (median) |
|---|---|---|---|
| b-plenty (12 mixed) | 151 (0-228) -> 58 (0-199) | 0/2/5/1/0 -> 2/1/3/1/0 | 1 -> 0 |
| c-nokin | 20 (0-92) -> 0 (0-60) | 0/0/2/0/0 -> 2/0/1/0/0 | 0 -> 0 |
| c-kin-ret | 26 (0-262) -> 19 (0-154) | 1/0/3/2/0 -> 4/3/4/0/0 | 0 -> 0 (max 3 -> 2) |
| c-hungry | 84 (0-169) -> 0 (0-88) | 0/0/3/0/0 -> 2/0/1/0/0 | 0 -> 0 |
| a3 | 0 (0-34) -> 0 (0-0) | 0/0/1/0/0 -> 1/0/0/0/0 | 0 -> 0 |

Rerun on the merged reference default policy (unity/poc 2db4d4f8 + this batch, blows by body on; `out/d30s/cp2.txt`),
6 days, seeds 900001-900005, arms 0 (off) / 2 (batch-1 retaliation) / 1 (batch 2), median (min-max):

| Scenario | retaliation choices 0 / 2 / 1 | pairs by blows 1 / 2-3 / 4-9 / 10-29 (arm 2 -> arm 1) | longest quarrel 2 -> 1 | deaths 0 / 2 / 1 |
|---|---|---|---|---|
| b-plenty | 0 / 207 (31-609) / 146 (9-321) | 1/0/7/6 -> 5/2/12/2 | 14 (7-16) -> 9 (7-13) | 0 / 1 (1-4) / 1 (0-4) |
| c-nokin | 0 / 0 (0-217) / 0 (0-35) | 0/0/2/0 -> 1/0/0/0 | 0 (0-8) -> 0 (0-1) | 0 / 0 (0-1) / 0 |
| c-kin-ret | 0 / 0 (0-223) / 0 (0-225) | 2/0/4/1 -> 2/3/5/0 | 0 (0-10) -> 0 (0-8) | 0 / 0 (0-2) / 0 (0-3) |
| c-hungry | 0 / 34 (0-169) / 0 (0-87) | 0/0/2/0 -> 2/0/1/0 | 0 (0-9) -> 1 (0-4) | 0 / 0 (0-1) / 0 |
| a3 | 0 / 0 (0-34) / 0 | 0/0/1/0 -> 1/0/0/0 | 0 (0-7) -> 0 (0-1) | 0 / 0 (0-1) / 0 |

Material consequences (mean per role over 5 seeds, nutrition in 6 days, off -> on): c-hungry exploiter 1018 -> 1574 (2.4
units handed over), victims 1464 -> 1325; a3 hawk 994 -> 1346, dove 2146 -> 1706; b-plenty hawks alive 1.00 -> 0.85,
retaliators 1.00 -> 0.75 (health 984 -> 608): in the 12-person plentiful world the quarrels cost the quarrellers, not the
doves. d (kin in need): shares to kin 0 (0-9) off, 0 (0-5) on; fetches 0 (0-56); no material change.

Quarrels are shorter (no pair reaches 10 blows except one in b-plenty) and more end after one blow; the remaining long
ones are between retaliators (reciprocity 900, forgiveness 100), as their assigned values imply.

### Kin-directed help (lead ruling 5)

Why the share gate bound: (1) the asker only asked people seen carrying food; (2) the provider shared only from food in hand,
and providers eat what they carry; (3) the request was forgotten after 300 ticks. What is visible: an infant's crying (hunger,
cold, thirst); an older child's or adult's hunger is not in the percept, only its asking (the NeedFood gesture). With
SocialWP4: a relative (r-hat >= 125) or a person who helped it before is asked even with empty hands; asked by such a person,
it fetches food (`FetchFood`, the same plan the infant-care goal uses, now one function) and shares it; the request is kept
900 ticks. Weight: relatedness x nurturing + help received x reciprocity + trust - coercion seen - fetching effort (80).
In scenario d (seed 900003) the provider chose to fetch 56 times but no share followed within the window in 4 days of famine
(the forage place it went to was empty); in the community worlds it fetched 9 (0-94) times per run (15 people).

### Possession by memory (lead ruling 4)

No ownership is invented. A deposit is remembered (`Deposited`: building -> ware). Seen from within 2 with the store's shown
wares a complete list (fewer than 3) and its ware missing, the deposit is taken as gone; an untied awake person at the store
(within 1) is taken for the taker: a theft grudge (400 x (1 - forgiveness / 2)), less trust, coercion remembered. Taking from
the building itself forgets the deposit. Not done: guarding by presence and accumulation for expected scarcity (no estimate yet
of takers about; listed for the next batch).

### Exchange (lead ruling 6)

The offer logic has two wants only: a raw ware its current plans need, or food when hungry (>= 450) with none in hand. In e the
hungry log holder wants food and offers when the food holder is within reach and the score clears; audit over 3 seeds x 4 days:
`offer_no_want` 108-732, `offer_no_give` 0-983, `offer_partner_too_far` 0-289, `offer_score_low` 0-92, 0 offers made. A real
double coincidence needs the food holder to want logs for a plan at that moment, which the fixture cannot force; left to the
market work of catalogue agent A.

### Voluntary exchange and reneging: design against catalogue A's entry points (not wired yet)

Catalogue A (d30-cata 537eea05, not on unity/poc yet) gives: GESTURE Offer (correlation id, R1 = lot offered, R2 = ware
asked, Quantity heard 0-9; to a person or to anyone, from a stall within touch or a lot in hand), GESTURE Accept (same id,
R1 = own payment lot held out), then each side TAKEs what is held out to it (both moves `MoveReason.HandOver`, reported to
`SocialHooks.OnHandOver`); a stall lot not held out to the taker is a plain Withdraw. Planned use, wired and measured on my
turn in the merge order, all behind SocialWP4 and all from the person's own estimates:

- Own value of a ware: what the person's own plans and needs give it now (hunger for food, a plan input, a tool for its
  work), minus what it already holds for that purpose. Surplus = held beyond that purpose.
- Offer: surplus ware X for ware Y when own value(Y) - own value(X) clears an effort margin; to a seen person who showed Y
  (EntityShows) and is trusted above a floor, else to anyone from a stall. Quantity from own estimate, capped at 9.
- Accept: when own value(X received) - own value(payment) > 0, scaled down by the offerer's grudge and up by trust and
  past exchanges kept; never when the offerer coerced me recently.
- Reneging (individual choice, never forced): after the other side has taken what I held out, keep my part when the gain of
  keeping x (1 - expected repeat dealings) beats the trust and reputation lost, weighted by being seen (witnesses within
  sight) and by assigned reciprocity; a hawkish or low-reciprocity personality reneges more often only through these numbers.
- Outcomes from `OnHandOver`: both moves completed -> trust up, `Helped`-like credit for the partner; I held out and the
  partner took without handing over -> theft grudge (same 400 x (1 - forgiveness / 2)), trust down, coercion remembered;
  witnesses who saw the one-sided move lower their trust in the reneger (reputation by sight, no broadcast).
- Measures: offers, accepts, completed, reneged, grudges from reneging, exchanges per pair over time; scenario e redone as
  a real double coincidence (each holder lacks what the other holds and wants it for its own plan).

### Collective defence: why stand-bys and defends were 0 (batch 3, measured before the next merge; re-measure on my turn)

Gate counters (`stand_set`, `stand_gone`, `stand_adjacent`, `stand_not_worth`, `blows_seen`, `bully_defend_calls`,
`defend_not_worth`) on 15 plentiful (12 days, seeds 900001-900003) and the bench scenarios (4 days) showed three causes:
1. Threats are rare (0-1 per run in the community worlds; takes from stores carry no risk), so a stand-by is rarely called
   for; when it was, the victim was out of sight (`stand_gone` 43). Now a person goes to where the threat was heard (its
   memory of the place, `StandNode`) and is counted `stand_not_worth` when the walk outweighs it (24).
2. A blow between strangers was never anyone's quarrel. Now a blow seen on one who is not striking back is remembered as
   coercion (`Coercer`, capped at 3); against one seen to coerce `BullyCoercions` (2) times, a stranger struck is worth
   defending (`bully_defend_calls` 0-24 per run).
3. The defence value lost to routine goals. With SocialWP4 it is now the harm averted (`DefendHarm` 1000 = a blow to
   itself, in the units of its needs) x how much the victim matters to it (relatedness x nurturing, company or ward, a
   familiar x sociability, reciprocity against a coercer; capped at 1000) x its odds (itself, the victim and those tied to
   it near the attacker against the attacker and the attacker's group by sight; strangers it cannot place on neither side),
   less its own risk x risk aversion and the walk. Traced values for siblings: care 370-530, odds 500, value -160..+94,
   against routine goals at 250-900: defends stay 0 in these runs. That is the estimate's verdict, not a gate: a sibling's
   fight several steps away is worth less to these people than eating or building. Not forced.

### Deterrence: resisting, joining and fleeing from one estimate (batch 4, lead ruling on collective defence)

Batch 3 valued one blow averted against one blow risked. Batch 4 adds the main term, deterrence, from the person's own memory only:
- **Harm remembered** (`Harm`, per person, at most 16): a blow felt (fresh `FAggr`) 1000; a blow seen on someone it values
  1000 x care (care = relatedness x nurturing, company or ward, familiarity x sociability, capped at 1000); goods taken from its
  hands (fresh `TookMine`), its deposit gone with the person at the store, or a yield to a demand: 400, or the good's worth to it.
  Counted once per 120 ticks per person; the total fades by 900/1000 a day, so it holds about ten days of harm.
- **Expected loss** over its horizon (3 + patience / 100 days): the remembered harm / 10 (a day's rate) x horizon.
- **Chance resistance stops it**: 500, +150 for each time this person kept away for a day after being struck (by it or anyone),
  -150 for each time it harmed again within the day, +50 for each time it yielded to it (`Yielded`); clamped 100-900; x odds / 500.
- **Deterrence** = expected loss x chance. Used three ways (no gate, no bonus):
  - a victim answering (`RetaliateScoreWp4`: deterrence replaces the grudge term; the grudge only decides who is considered);
  - a bystander joining (defence = blow averted x care x odds + deterrence - risk - walk); a stranger struck by someone it remembers
    harming it or its own is now its quarrel too (this replaces the batch-3 `BullyCoercions` gate);
  - fleeing: when deterrence minus risk is not positive, keeping away is worth a day's expected loss x (500 + risk aversion) / 1000
    minus half the opportunity (`FleeWp4`, the existing retreat).

Traced values (b-plenty and c-kin-ret, 6 days, seeds 900001-900005; everyday goals choose at 250-900):

| term | n | p50 | p90 | max | positive |
|---|---|---|---|---|---|
| defence: deterrence term | 658 | 2 | 291 | 437 | 398 |
| defence: value | 658 | 61 | 255 | 581 | 402 |
| retaliation: deterrence term | 3487 | 85 | 294 | 570 | 3019 |
| retaliation: score | 3487 | 67 | 635 | 1666 | 2134 |
| flee: value | 1940 | -57 | 4 | 102 | 233 |

Counts (median (min-max) over 5 seeds):

| run | retaliations | defends | harm recorded | worked / failed | deterrence flees | longest quarrel |
|---|---|---|---|---|---|---|
| b-plenty, 6 days | 22 (0-69) | 0 (0-0) | 9 (0-31) | 1 / 1 | 12 (0-39) | 7 (0-10) |
| c-kin-ret, 6 days | 0 (0-104) | 0 (0-5) | 0 (0-12) | 0 / 0 | 0 (0-1) | 0 (0-10) |
| c-hungry, 6 days | 0 (0-4) | 0 | 1 (1-3) | 0 / 0 | 0 (0-2) | 0 (0-1) |
| community 15, 12 days | 0 (0-0) | 0 | 7 (3-24) | 0 / 0 | 13 (2-24) | - |

Reading:
- Defence now pays sometimes: 402 of 658 defence estimates are positive, with p90 255 and max 581. But it still usually loses
  to everyday goals at 250-900, so defends are 0 (0-5).
- The reason is the remembered harm rate. One blow in the last ten days predicts about 0.3 blows over a 3-day horizon, and
  bench people have patience 0, so their horizon is 3 days.
- Deterrence grows only with repeated harm by the same person, as the ruling intends; these runs have little of it
  (harm recorded 0-31 per run).
- Flight by estimate happens (13 per community run) and replaces some retaliation.
- These numbers were measured before the next merge; re-measure them on my turn.

## Checkpoint 2 (on unity/poc a9068d7c; merge 7f2365ad; code 27ae207e). Fresh measurements only

### Batch 5: exchange route, reneging, witness cost, kin share return

- **Exchange route** (`ExchangeRoute`, the hook in `HeuristicPolicy.Reference.cs`, body in `Social.cs`):
  - When obtaining ware W, the person may offer a carried ware G for it, to an awake person it sees carrying W, if it does not distrust them.
  - Condition: G's value to it is at least 100 below W's.
  - Cost on the resolver's tick scale: walk ×7 + 10 + 2 × DealWait. The route is used only when cheaper than the other routes.
  - The other party answers with its own valuation (`DealAction`). One open deal at a time.
  - Stalls are not sought yet.
- **Reneging** (`KeepWordWp4`): a person that took the other's goods on a promise brings its part only when what it would lose is at least what it would keep.
  - What it keeps: the good's value to it.
  - What it loses: cooperation with that person; its standing with untied witnesses (×WitnessCost, by reciprocity); the blow it may get back (the other's odds as it sees them, by risk aversion); reciprocity / 2.
  - The victim of a broken promise (`ReneggedOnWp4`) records harm (the good's value to it), a theft grudge and coercion.
- **Witness cost** (`SeenTakeCostWp4`, body in `Social.cs`): what being seen taking is expected to cost the taker. Each awake untied person within 4, and the carrier itself, adds:
  - WitnessCost 40;
  - the blow it may get (that person's visible arms and body, by risk aversion);
  - the cooperation at stake;
  - 20 per coercion seen from that person.
  
  An unwatched store or a weak lone carrier costs little. Hooks:
  - **`HeuristicPolicy.cs` `StoredFood`** (brain agent's file): one line, marked "D30 WP4 (social agent)". It applies to stores it did not stock.
  - **`Combat.cs`** (mine): stores and sleeping carriers in the take scoring.
  - Not hooked: the store route in `Make.cs` `ExpandObtain` (non-food takes), because the ruling allowed one hook in `HeuristicPolicy.cs`.
- **Kin share after a fetch:** the share needed the asker in sight and paid a -120 "last food in hand" penalty.
  - Now a relative or helper who asked is brought the food at the place it asked (`kin_returns`).
  - Food fetched for them is not counted as the provider's last reserve.

### Pins (one re-pin; cause: blow by body, by age stage and health, is the runner default)

- **OldDefault** (`HRunSpec.OldDefault()` and the parsed flags in WP4Tests) now keeps the historical flat blow (`BlowFlat = 1`). The legacy pin 7b1a76aef9be2349 is unchanged.
- With the runner's blow rule switched off, all six pins below reproduce a9068d7c exactly. So nothing behind `--social 1` moves them.
- R151: `--blow-by-body 0` reproduces a9068d7c on C1 and C6, 20 of 20 day hashes. Every output file is byte-identical except `memory.csv` and `run.json`.

| pin | a9068d7c | now |
|---|---|---|
| D18 default 2d | 57693053d312d215 | f22dc021b8011923 |
| D18 `--hq 0` (D20) | fd41d727e003f021 | 838cf1571a9e0413 |
| D27 dev3 stock 2 (and D28_MemoCrossCheck) | 81238637793109645 | 2600098898453825264 |
| D28 C1 day ends | a60a0da6…, 01209e1c…, 28260fea…, 8468b64d… | 22b20014…, 2415682c…, f3891ba9…, 8db7196c… |
| OldDefault (legacy) | 7b1a76aef9be2349 | unchanged |

### Assigned personality (the normal seeded spread; not set by the bench)

Founders in the community worlds (p10/p50/p90):
- aggression 33/213/338
- risk aversion 622/815/938
- forgiveness 51/193/360
- reciprocity 39/219/375
- patience 55/221/387 (horizon 3-6 days)
- nurturing 52/199/372
- sociability 41/214/374

Founder traits are drawn in -100..100 and mixed 60/40 with a uniform draw, so most people are low on everything except risk aversion. The bench scenarios overwrite only aggression, risk aversion, forgiveness and reciprocity with the hawk/dove/retaliator values.

### Community worlds, 12 days, 5 seeds, reference default (median (min-max))

| world | arm | deaths | births | Gini nutrition | takes | shares kin | kin returns | harm recorded | deterrence flees | exchange routes | exchanges done | defends |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 15 plentiful | off | 0 (0-0) | 7 (5-8) | 0.27 | 184 | 0 (0-12) | - | - | - | - | 0 | 0 |
| 15 plentiful | on | 0 (0-2) | 6 (5-10) | 0.29 | 238 | 8 (0-34) | 17 (0-218) | 8 (6-16) | 24 (0-56) | 1 (0-228) | 0 (0-1) | 0 |
| 15 scarce | off | 3 (2-5) | 4 (1-6) | 0.38 | 127 | 0 (0-6) | - | - | - | - | 0 | 0 |
| 15 scarce | on | 3 (0-5) | 3 (0-4) | 0.37 | 201 | 0 (0-8) | 1 (0-166) | 7 (3-55) | 2 (0-4) | 5 (0-6) | 0 | 0 |
| 9 scarce | off | 2 (0-4) | 2 (1-5) | 0.37 | 85 | 0 | - | - | - | - | 0 | 0 |
| 9 scarce | on | 1 (1-3) | 2 (1-4) | 0.30 | 96 | 0 (0-25) | 0 (0-27) | 1 (0-2) | 0 | 1 (0-15) | 0 (0-1) | 0 |

By observed strategy (all seeds; alive share, nutrition, health, goods held at the end):

| world, arm | giver | self-reliant | taker | violent |
|---|---|---|---|---|
| 15 plentiful, off | n 12: 1.00, 6141, 928, 2.3 | n 85: 1.00, 4446, 909, 1.5 | n 12: 1.00, 6060, 943, 2.2 | - |
| 15 plentiful, on | n 10: 1.00, 6317, 981, 2.4 | n 91: 0.98, 4511, 903, 1.7 | n 7: 1.00, 7123, 993, 2.9 | - |
| 15 scarce, off | n 8: 0.88, 4830, 765, 1.6 | n 76: 0.82, 2505, 337, 0.9 | n 8: 1.00, 4610, 786, 2.5 | - |
| 15 scarce, on | n 9: 0.78, 5087, 574, 1.2 | n 63: 0.87, 3025, 455, 0.9 | n 10: 0.80, 4419, 564, 1.1 | n 2: 0.00, 630, 0, 0 |
| 9 scarce, off | n 6: 0.83, 4553, 670, 1.5 | n 39: 0.79, 2707, 436, 0.9 | n 8: 1.00, 5041, 726, 2.0 | - |
| 9 scarce, on | n 5: 1.00, 3282, 461, 1.6 | n 41: 0.83, 3305, 522, 1.0 | n 5: 1.00, 5058, 686, 1.4 | - |

The full tables by assigned aggression class × inherited (founder, child at start, born in the run) × observed strategy are in `out/d30s/cp2_c15.txt`, `cp2_c15s.txt` and `cp2_c9s.txt` (`god-train social --community ...`).

Bench scenarios, 12 days, 5 seeds: `out/d30s/cp2_bench.txt`. With `--social 1`:
- **b-plenty:** retaliations 134 (0-234); quarrels 22 pairs, longest 7; harm recorded 46; deterrence flees 14; 1 death from wounds (0-2).
- **c-hungry:** threats 2, yields 1, escalations 1; retaliations 4 (0-120).
- **c-kin-ret:** retaliations 40 (0-70).
- **d:** kin returns 0 (0-30); shares to kin 0 (0-5); deaths 3 as with social off.
- **e:** nothing happens. The food holder has no use for logs, so it is still not a double coincidence.

WP5 entries (reference policy, 5 seeds, the scenario's own 4-day smoke):
- **acquisition:** cooperative PASS 5/5 with `--social 1` against 3/5 without (units handed over 1-10); aggressive 0/5 in both arms (no forced takes at all).
- **exchange:** with `--social 1`, two worlds 1/5 and three worlds 2/5; with `--social 0`, 1/5 and 1/5. The plain and trade variants are identical.

### Which behaviours occurred

- **Occurred:**
  - **Coercion** (threats: c-hungry 2 per run, b-plenty 0-2) and **yielding** (c-hungry 1).
  - **Retaliation:** b-plenty 134, c-kin-ret 40, community 0-1.
  - **Flight by estimate:** community 15: 24 (0-56); b-plenty 14.
  - **Theft unseen:** takes from stores the taker did not stock. Ledger "units store non-kin" 99 (43-189) with social on, 75 (67-188) off; takes 238 vs 184.
  - **Kin help after a fetch:** shares to kin 8 (0-34) vs 0 (0-12); kin returns 17.
  - **Reneging decisions:** 462 renege and 317 keep among 779 promise estimates traced in 3 seeds.
- **Rare:**
  - **Completed exchange:** 0 (0-1) per community run; WP5 acquisition 1-2 per seed.
  - **Partners finding they were reneged on:** 0-1. A reneged promise mostly lapses before the partner checks its carry.
- **Never:**
  - **Defence of another:** defends 0 everywhere. Traced over 3 seeds × 12 days: defence value p50 -103, p90 142, max 235, positive in 167 of 541, against everyday goals at 250-900. The deterrence term is p50 14, p90 102, max 279: harm is seldom repeated by the same person.
  - **Stand-bys:** 0, because threats are rare.

Other traced values:
- Retaliation: deterrence p50 99, p90 221; score p50 108, p90 459.
- Flee value: p50 -127, p90 -24, max 66.
- Reneging: keep p50 551 (a good its plans need is worth +400), lose p50 495.

Exchange routes fail mostly for lack of a holder showing the ware (`exch_no_holder` 1426 per run) or of something cheap enough to give (`exch_no_give` 2232).
