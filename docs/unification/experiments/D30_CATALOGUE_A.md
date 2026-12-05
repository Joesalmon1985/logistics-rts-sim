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
| OBJ-111 Food stall | a person at the stall holds out its displayed lots (Offer with a correlation id); the addressee's TAKE from the stall is a hand-over | `Fixture_Stall_OfferDisplayed_AcceptHeldOut_BothTakesAreHandOvers`, `Fixture_Stall_OfferNeedsTheSellerAtTheStall_OtherTakesAreWithdrawals` | see "Exchange entry points" |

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
  those in sight.

## Exchange entry points

1. **Offer:** stand at an installed stall (within touch of its building) or hold the lot in hand, and GESTURE Offer with a
   correlation id, referent 1 = the lot, referent 2 = the ware asked, quantity = how many; target a person, or none for anyone.
2. **Accept:** GESTURE Accept with the same correlation id, holding out the payment lot (referent 1) to the seller.
3. **Goods move:** each side TAKEs what is held out to it (target Lot for a stall lot, target Npc for a carried one). Both are
   `MoveReason.HandOver` and reach `SocialHooks.OnHandOver`. A stall lot not held out to the taker is a plain withdrawal.

## Generic hooks added outside my own files (reported)

- `Occupancy.Vantage(s, npc)`: the occupied level's Vantage plus the occupied fixture's Occupy B. Used at
  `Percept.UN2.cs` (sight). No existing Occupy row has B > 0 (asserted).
- `Stalls.Holds/Displayed` (new file `Motor/Stalls.D30.cs`), used in `Social4.Gestured` (what may be held out, and the prune),
  `Take.cs` (a held-out stall lot is a hand-over) and `Percept.UN2.cs` (the HeldOutToMe bit).
- `UnifiedGoods.Ended` calls `Inscriptions.Ended`; `Invariants.cs` checks the records.
- `InterruptReason.Alarm = 7`.
- Effect kinds Inscribe 28, ReadRecord 29, Sound 30 (owner UN3b); Occupy gains its B argument (every existing row states 0).

## Outstanding, with precise blockers

- OBJ-099 Sun marker: blocked. The brain reads the exact tick (HeuristicPolicy uses `TicksPerDay`), so a sun marker would add
  nothing a person does not already know. Accepted by the coordinator; stays deferred.
- BLD-036 Market: stays deferred (R130). Exchange at a stall works in any building with a free fixture slot; a market building
  would add no physical function a hall lacks.

## Pins

| Pin | Old | New | Cause |
|---|---|---|---|
| D18 default | 1e297072d98f6f75 | e939234d138f3563 | batch 1 (bow and sling Shoot rows, arrow and its recipe) |
| D18 OldDefault | d89ada54bc1c947f | b28906f0fcd91834 | batch 1 |
| D18 `--hq 0` | f45b0998050998d0 | 933742264b9d91c5 | batch 1 |
| D27 dev3 | 11825726178623531762 | 14697173302842238117 | batch 1 |
| D28 day ends | eb0c6e02..., a41d6b4d..., 3d937bbb..., 805bd8ba... | 0470941b..., cbf6d93f..., dd551b4a..., 6bd607df... | batch 1 |

Legacy pins (M4, M5, F1, Demog*) are byte-identical after every batch and merge.
