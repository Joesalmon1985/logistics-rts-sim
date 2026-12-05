# D30 catalogue mechanics, agent A

Branch `d30-cata`. Scope: ranged combat, information and alarm objects, markets and exchange, recreation, the never-used
buildings, aliases and duplicates. Every fixture below runs only through the twelve primitive controls (USE, TAKE, DROP,
GESTURE, SLEEP, turns and steps); setup puts goods and buildings in place directly and says so.

All new numbers are provisional.

## Row evidence

| Row | Now functional | Fixture test (`D30CatalogueATests` unless named) | What the planner needs |
|---|---|---|---|
| OBJ-078 Bow | `shoot` row: Shoot arrows, 1 per shot, range 3 | `Fixture_Bow_ArrowsCrafted_ShotInRange_RefusedOutOfRange_ArrowPickedUp`, `Fixture_Shot_AtATargetBehindCover_TakesTheCoverOff`, `Fixture_Shot_SaveLoadSameHash` | A Shoot branch next to `StrikeRow()`: a carried launcher, its ammunition (effect A, B units) in the carry, the target within `row.Reach`, step Effect = Shoot |
| OBJ-079 Sling | `shoot` row: Shoot stones, range 2 | `Fixture_Sling_NeedsAStone_RangeTwo_WrongAmmunitionRefused` | as the bow |
| OBJ-139 Arrow (supplement row) | carpenter recipe 1139: 1 log + 1 stone -> 4 arrows (provisional); a spent arrow lies on the target's node and can be taken back | as the bow | make arrows when a bow is carried and none are |
| Weapons and armour (all) | every object with an attack has a Strike or Shoot row; every object with a defence has an Equip row; founder gear refuses legacy wares with no catalogue object; default gear is now `IronSpear,StoneHammer` | `Weapons_AndArmour_HaveTheirRows_FounderGearIsFunctional` | none |
| OBJ-130 Message token | `mark` (Inscribe 0 on a Node, reach 6) writes the node and the class of what stands there; `read` (ReadRecord on Self) copies it into place memory | `Fixture_MessageToken_Marked_HandedOver_Read`, `Fixture_Record_HashedAndSaved` | carry a marked token to a person who lacks the place; read a token one carries |
| OBJ-094 Tally token | `count` (Inscribe 1 on a Lot, reach 1) writes node, ware and count; `read` as above | `Fixture_TallyToken_CountsALot_RecordEndsWithTheToken` | count a store before leaving it |
| OBJ-096 Rattle alarm | was staged; carpenter 1 log + 1 reed + 1 fired pottery; installed, `shake` (Sound, range 6, Safety 200) wakes and alarms every other person within 6, who remember the alarm's place | `Fixture_RattleAlarm_WakesAndAlarmsWithinRange_NotBeyond` | shake it when an attacker is seen near the settlement |
| OBJ-128 Fire warning station | was Later/deferred; carpenter 1 log + 1 reed; installed, `watch` (Occupy 1, B vantage 4) adds 4 to the watcher's sight | `Fixture_FireWatch_TheWatcherSeesFurther` | stand watch; the warning itself is the existing GESTURE or the rattle alarm |
| OBJ-098 Strategy board | shared play was already the Play rule (a second person's own game within PlayNodes and the window relieves Social for both); the stale "not modelled" reason corrected | `Fixture_StrategyBoard_SharedPlayNeedsASecondPlayer` | play next to someone who plays |
| OBJ-095 Record rack | stored tokens keep their records (reason corrected) | the token fixtures | none |
| OBJ-111 Food stall | a person at the stall holds out its displayed lots (Offer with a correlation id); the addressee's TAKE from the stall is a hand-over | `Fixture_Stall_OfferDisplayed_AcceptHeldOut_BothTakesAreHandOvers`, `Fixture_Stall_OfferNeedsTheSellerAtTheStall_OtherTakesAreWithdrawals` | see "Exchange entry points" |
| OBJ-020 Hunting spear | the workbook's only game tool ("hunting / handling game"); a Forage tool multiplier x0.7 on OBJ-047 Rabbit (provisional) generates the tool forage row; the forage handler accepts a source only on a Tool row; the spear is kept | `Fixture_HuntingSpear_CatchesRabbitsFaster` | USE the spear on a rabbit forage place; the hunter's hut makes raw meat of the rabbit |
| BLD-036 Market | was deferred (R130); the workbook row says "Physical meeting and exchange location; not automatic trade", furnishings "Food stalls; notice board; work surfaces", cost 3 blackwood + 5 stone + 3 mortar + 3 wood + 4 reed. Now: a settlement building built as a normal site (that cost + 500 labour, provisional) whose function is 6 fixture slots (provisional) for those furnishings. No store, no recipe, no price. Stalls in it work as any stall: an offer made there is held out to everyone present | `Catalogue_Market_AFixtureVenue_WorkbookCost`, `Fixture_Market_StrangersExchange_OfferSeenByEveryonePresent` (built through place/contribute/labour; two strangers of two factions trade; a third person present sees the offer, one far away does not) | go to a known market to offer or look for offers. It needs Mortar and Blackwood, so the brain's depth-2 material gate keeps it out of reach today (see "Never-used buildings") |
| OBJ-115 Memorial stone | `name-the-dead` (slot 3, Inscribe 2 on the installed stone, empty hand) records one dead person the writer knows, from its own kin beliefs and social memory (most related, then any kin, then most familiar, then lowest id), with the writer's believed kin role; nobody dead known: NotEnough. The existing `remember-installed` row (slot 1) now ends with ReadRecord: the reader keeps the stone's place and the named person in social memory (familiarity +100, provisional); a blank stone reads nothing and still relieves | `Fixture_MemorialStone_NamesTheDead_ReaderRemembers`; `CatalogueMechanicsTests` Inscribe fixture case | name a dead relative; remember at a stone |

The generic catalogue case `CatalogueMechanicsTests.Row_UseHasItsEffect` now has checks for Shoot, Inscribe, ReadRecord and
(fixtures) Sound, so every new row also runs through it.

## Rules decided here

- **Shoot has no miss chance.** That is the deterministic rule (accepted). A shot is the launcher's attack plus strike practice,
  less armour, cover and evasion, exactly as a melee blow. One unit of ammunition always leaves the carry and lands on the
  target's node, where anyone can TAKE it. Out of range: OutOfReach and nothing moves.
- Arrow recipe 1139: 1 log + 1 stone -> 4 arrows, 120 ticks (provisional). Bow range 3, sling range 2 (provisional).
- A record (tally or message) is state on the token lot (`UnifiedState.Inscriptions`). It is hashed only when one exists,
  saved, follows the lot through every move and ends with it (invariant). Tokens are unique wares, so the lot id never changes.
  Reading writes the place memory exactly as the brain's own memory does (same class slot, else empty, else oldest).
- The alarm is sound, not sight: no attention or line rule. The shaker is not alarmed by its own alarm.
- Exchange prices nothing and enforces nothing. What is asked is only what the gesture says (referent 2, quantity), heard by
  those in sight. The heard quantity keeps the existing 0-9 message cap.

## Exchange entry points

1. **Offer:** stand at an installed stall (within touch of its building) or hold the lot in hand, and GESTURE Offer with a
   correlation id, referent 1 = the lot, referent 2 = the ware asked, quantity = how many; target a person, or none for anyone.
2. **Accept:** GESTURE Accept with the same correlation id, holding out the payment lot (referent 1) to the seller.
3. **Goods move:** each side TAKEs what is held out to it (target Lot for a stall lot, target Npc for a carried one). Both are
   `MoveReason.HandOver` and reach `SocialHooks.OnHandOver`. A stall lot not held out to the taker is a plain withdrawal.

## Hunting

- Game in the catalogue: OBJ-047 Rabbit (pasture forage place; BLD-004 hunter's hut recipe 1 rabbit -> 1 raw meat). Raw meat
  comes only from that recipe (and from domestic animals, agent B). Sheep and cattle are agent B's.
- The workbook names one hunting tool: OBJ-020 Hunting spear ("Tool; USE tool on compatible target; Hunting / handling game").
  It now catches rabbits x0.7 faster (provisional) through the generic tool row; no new effect kind, no hit or miss rule.
- Owner question: OBJ-077 Spear (iron), OBJ-078 Bow and OBJ-079 Sling say "Protection or combat / training, future NPC military"
  in the workbook, not hunting. They have no game row. Whether weapons should also hunt is for the owner.

## Generic hooks added outside my own files (reported)

- `SocialHooks.OnMemorialRead` (`Assets/God/Sim/Social/SocialHooks.cs`, M5's file): a reader of a name on a memorial gets a
  relation to that person through M5's own `RelationOf` (first contact and eviction rules unchanged), familiarity + the amount.
  Called only by `ReadRecordHandler` on an Identity record. The reader's kin beliefs are not written (M4 writes them alone);
  the writer's believed role stays on the record.
- `Inscription` gains `Person` and `Role` (hashed only for Identity records, so earlier records hash as before).
- `ForageHandler.Validate` (`EffectHandlers.UN1.cs`): a source lot is accepted only when the matched row is a Tool row (before:
  always NoInteraction). No other Forage tool row exists.

- `Occupancy.Vantage(s, npc)`: the occupied level's Vantage plus the occupied fixture's Occupy B. Used at
  `Percept.UN2.cs` (sight). No existing Occupy row has B > 0 (asserted).
- `Stalls.Holds/Displayed` (new file `Motor/Stalls.D30.cs`), used in `Social4.Gestured` (what may be held out, and the prune),
  `Take.cs` (a held-out stall lot is a hand-over) and `Percept.UN2.cs` (the HeldOutToMe bit).
- `UnifiedGoods.Ended` calls `Inscriptions.Ended`; `Invariants.cs` checks the records.
- `InterruptReason.Alarm = 7`.
- Effect kinds Inscribe 28, ReadRecord 29, Sound 30 (owner UN3b); Occupy gains its B argument (every existing row states 0).

## Aliases and duplicates

Catalogue rows now carry `aliasOf`. The validator (`Audits.Counts`) requires it on every rejected row and refuses an active
alias, an alias of an alias, or an alias of the other row kind. The report lists them (section 10) and counts rows without
aliases. Test: `Catalogue_Tests.Catalogue_Aliases_NameTheirSurvivingRow`.

| Retired row | Survives as | Why |
|---|---|---|
| OBJ-120 Unusual plant | OBJ-116 Potted plant | same recipe, use and needs (D27 batch B) |
| BLD-062 Settlement | BLD-001 Communal hall | one settlement mechanic (D25.11) |
| BLD-026 Ax Workshop, BLD-030 War Mill | BLD-017 Metal Workshop | its levels 2 and 3 |
| BLD-029 Inn, BLD-027 Big Inn | BLD-022 Tavern | its levels 2 and 3 |
| BLD-028 Brewery | BLD-018 Micro Brewery | its level 2 |
| BLD-039 Citadel | BLD-034 Fortress | its level 2 |
| BLD-044/047, 045/048, 046/049 deep mines | BLD-040 Coal, BLD-041 Gold, BLD-043 Iron Mine | their levels 2 and 3 |

Checked and kept as separate rows (not duplicates): tally vs message token (count a lot vs mark a place); hoop vs target game.
Functional duplicates kept active, with the blocker that would separate them:
- Charcoal kiln recipe 11051 (2 log -> 1 charcoal, 90 ticks, a station needing 2 mortar) is dominated by the hearth's 1051
  (same ratio, 45 ticks). A better kiln yield is a productivity change, which is out of scope here.
- Iron bread paddle 11005 vs carpenter 1005: two routes to one ware, by design (tool tiers).
- Cool storage chest is plain storage until a spoilage-slowing mechanic exists.
- Drink counter is a stand-at Social fixture; it cannot serve stored drinks because it has no container row.

## Never-used buildings

Diagnosis from reading code; no run was made for this.

- **Common cause.** A station is built only from a Make frame. As an investment, a station with no Occupy or Collect row
  scores at most 0 (`HeuristicPolicy.cs` ~698-708).
- **Common blocker.** `StationReachableCore` needs every level-1 material to be known at depth 2 (`HeuristicPolicy.Make.cs:117`).
  `WareKnownCore` stops before recipes at depth 2 (`Make.cs:140`). So any design needing Mortar (charcoal kiln, helm smithy,
  smelting works, barracks) or unseen Blackwood (lime kiln, micro brewery) is never reachable.
- **Also.** The D28 "used" count reads only accepted interactions that target a building (`DotNet/God.Train/Heuristic/Phase3Observer.cs` ~102).

| Building | Cause | Precise blocker | Smallest fix (owner) |
|---|---|---|---|
| BLD-010 Well | brain, plus counting | no recipe, negative investment value, nothing in the brain values a new water point; a built well has no Building row, so it is never counted as "used" | value a well when fresh water is far (brain); count water drawn at its point (observer) |
| BLD-014 Charcoal kiln | brain, plus data | needs Mortar (depth-2 gate); its recipe is dominated by the hearth's | deeper material lookup (brain); kiln yield (catalogue, productivity, out of scope) |
| BLD-016 Lime kiln | brain | Mortar has no use of its own, so it is wanted only as a material, which the depth-2 gate never reaches; the kiln itself needs Blackwood | deeper material lookup (brain) |
| BLD-018 Micro brewery | brain | Beer is indexed by its first effect (Eat 150) only; its NeedRelief is ignored (`CatalogueMeans.cs` ~223-243); D28 measured that beer never pays; it needs Blackwood | index every NeedRelief on a Self row (brain) |
| BLD-035 Helm smithy | mechanical chain, plus brain | needs Mortar, and IronBar from smelting works (Mortar again); helmets are Equip with B 0 and no strike, so the brain values them at 0 | deeper material lookup, armour value from Defence (brain) |
| BLD-057 Stone workshop | brain | Flour was valued only through BreadPlan (off by default); BreadPlan was later deleted under R160, so flour now has no value route of its own (corrected 5 Dec close-out); the grinding stone is valued only after 3 flour runs (circular); its furnishings compete for fixture slots | a flour value (brain); BreadPlan no longer exists (R160) (corrected 5 Dec close-out) |
| BLD-063 Road | none (counting) | built only in HQ mode (founders learn it when `HqMode != 0`); it has no Building row, so it is never counted as "used"; HQ runs build 24-27 roads | count completed roads (observer) |

Hand-off list (one line each, by owner):

| Building | Hand to | Cause |
|---|---|---|
| BLD-010 Well | brain, bench | brain: no value for a new water point; bench: a well has no Building row, so the "used" count misses it |
| BLD-014 Charcoal kiln | brain | the depth-2 material gate (Mortar); its recipe is dominated by the hearth's (data, productivity: out of scope) |
| BLD-016 Lime kiln | brain | the depth-2 material gate (Mortar wanted only as a material; the kiln needs Blackwood) |
| BLD-018 Micro brewery | brain | Beer valued by its first effect only (NeedRelief ignored); needs Blackwood |
| BLD-035 Helm smithy | brain | the depth-2 material gate (Mortar, IronBar via smelting works); helmets valued 0 (Equip with no strike) |
| BLD-057 Stone workshop | brain | Flour valued only through BreadPlan (off; deleted under R160 (corrected 5 Dec close-out)); grinding stone valued only after 3 flour runs |
| BLD-063 Road | bench | usage counting only: built in HQ runs, but it has no Building row, so never counted as "used" |

The market (BLD-036, now active) joins the first group: Mortar and Blackwood keep it behind the same depth-2 gate.

None of these is a mechanical gap in my scope. Every one physically builds and works in the fixtures (CatalogueMechanicsTests
recipe cases and the D27 fixtures).

## Numbering

Effect kinds 27-30 are used (Shoot, Inscribe, ReadRecord, Sound); 31-39 stay reserved for agent A. Move reasons: 19 (Shot)
is used; 20-29 are reserved for agent A. Catalogue agent B starts at 40 and 30.

## Outstanding, with precise blockers

- OBJ-099 Sun marker: blocked. The brain reads the exact tick (HeuristicPolicy uses `TicksPerDay`), so a sun marker would add
  nothing a person does not already know. Accepted by the coordinator; stays deferred.
- BLD-036 Market: implemented (Job 3, superseding R130 under the direction of 5 Dec): its function is the place: six stall
  slots in one known building where offers are seen by everyone present. Not reachable by the brain today (Mortar, Blackwood:
  the depth-2 material gate below).
- Recreation details still listed as not modelled. Each is a relief fixture that already works; the missing part needs a
  mechanic outside this scope:
  - OBJ-117 Climbing frame: no energy cost. Relief cannot raise a need; that would need a need-cost effect.
  - OBJ-105 Low jump platform: its water-play placement needs a placement-on-water rule (agent B, environment).
  - OBJ-131 Story circle: no stories or music. It would need a content or skill mechanic.
  - OBJ-115 Memorial stone: done in Job 3 (see the row table). Still open: the reader learns who, not whether the dead was its
    own kin; kin beliefs are M4's and nothing here writes them.
- OBJ-087 Living display fish, OBJ-086 Fish basin, ferries and ships: agent B.

## Pins

| Pin | Old | New | Cause |
|---|---|---|---|
| D18 default | 1e297072d98f6f75 | e939234d138f3563 | batch 1 (bow and sling Shoot rows, arrow and its recipe) |
| D18 OldDefault | d89ada54bc1c947f | b28906f0fcd91834 | batch 1 |
| D18 `--hq 0` | f45b0998050998d0 | 933742264b9d91c5 | batch 1 |
| D27 dev3 | 11825726178623531762 | 14697173302842238117 | batch 1 |
| D28 day ends | eb0c6e02..., a41d6b4d..., 3d937bbb..., 805bd8ba... | 0470941b..., cbf6d93f..., dd551b4a..., 6bd607df... | batch 1 |
| D18 default | 9a99607603016970 | 7f67116e647d1702 | batches 2-4 on top of unity/poc 2db4d4f8 (reference policy default) |
| D27 dev3 | 10055489692482287081 | 1079553580462990063 | batches 2-4 |
| D28 day ends | 27627f04e898899b, 8b8c46995b0235e9, 18cdac4604b3eb48, 42ec446737eb1410 | 51c322ba23c315d0, 0efb5842ff7f62ef, 27c415173f491e3c, 845fadef08fb99d9 | batches 2-4 |

| D18 default | 0842c397573cd894 | da55ee86c5fdf7ef | catalogue A (batches 2-4 and the hunting spear row) merged on unity/poc 54e1e72e (food accounting, R161) |
| D27 dev3 | 10592258500940205291 | 6671334477672091933 | same |
| D28 day ends | 8939ec8a48a15bf5, 92ff42fc85a70ceb, 7f88402b519430c9, eb325b5f64e9ccb9 | 931e068418decda4, 5c95575c7776111d, 71c4ff2255220918, 5802b5bde05cd41a | same |

| D18 default | f22dc021b8011923 | 1acf42fb04342d6d | catalogue A job 3 (market BLD-036 building and rows, memorial stone rows) merged on unity/poc 59776f69 |
| D18 OldDefault | 7b1a76aef9be2349 | 407f3b562133d6c4 | same (catalogue rows reach every mode) |
| D18 `--hq 0` | 838cf1571a9e0413 | a7f783398798413f | same |
| D27 dev3 / D28_MemoCrossCheck | 2600098898453825264 | 13276198175790410168 | same |
| D28 day ends | 22b200145aa158c7, 2415682c173986f0, f3891ba9bba9750e, 8db7196c438e95b0 | 3cff1fc8ec234d1b, b83e87e68bad29b8, b18f2b555bee8cf6, e4ee85b921e8282d | same |

Job 3 adds no recipe (recipe knowledge stays at 128 of 128 bits).

D18 OldDefault (b28906f0fcd91834) and `--hq 0` (4f3ef0cb5bd67fd6) did not move with batches 2-4. On 54e1e72e they still equal
the coordinator's values (b28906f0fcd91834, 01effb08e8aeeb70).
Legacy pins (M4, M5, F1, Demog*) are byte-identical after every batch and merge.
