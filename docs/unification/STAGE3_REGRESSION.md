# Stage 3 regression scenario and legacy isolation (UN9)

Owner: UN9 (contracts §23.3, §23.13, §23.15; LEAD_RULINGS R79, R86). This is the only place the Stage 3 game is described as running.

## The two worlds

| | Stage 3 / legacy game | Unified game |
|---|---|---|
| Switch | `Unification.Enabled = 0` (omitted from the tuning JSON) | `Unification.Enabled = 1`, saved in the game's tuning |
| Systems | dice, economy (HQ stock, walkers, carriers), military, trade, factions (VP, elimination), estates, Civ, Orgs | none of these (`GodSim.InstallModules`, UN0); `LegacyIsolation.LegacySystems` lists them |
| Host-attached | `AiDirector` (faction AI, `AiTrader`), `InstitutionDirector`, `GodDirector` | `GodDirector` only: `SimBuilder.AttachAi`, `AttachPolicies` and `AiHost.StartForGame` attach nothing (UN9) |
| People | legacy think/act (candidates, instincts, verbs) | `UnifiedHooks.PersonTick` (UN0 site; UN2 motor, UN6 brain) |
| Goods | title, use rights, estates, theft classification | physical holder only (UN0 `Goods` branch); no bed rights (UN9) |
| Victory | VP and last standing (watch6, vp_duel) or sandbox | sandbox only: a VP or last-standing setup is refused (`UnifiedHost.Refusal`) |
| Start | menu "Play as Amber", "Watch 6 AIs", "Tutorial"; `-godonly` (Stage 3 AI + 20 per faction) | `GodBootstrap.StartUnified`, `-godunified`; the menu's "Living island (you as a god)" once the lead sets `GameMenu.LivingIslandUnified = true` at UA-mech (R86: labelled UNTRAINED) |

The switch selects the world (design §13.8): no state is written by both. A unified save is refused where a legacy game is expected and vice versa (`SimBuilder.FromSave(..., expectUnified)`).

## The regression set (`Unification.Enabled = 0`, never edited)

`watch6`, `sandbox_watch6`, `vp_duel`, `bench_stage3_watch6`, and the smoke hashes of `watch6` seeds 1-3: `12be0f64cefc59f1`, `4bd54b271857a803`, `0a66415b389d7a87` (`PolicyRunTests`, re-asserted by `UN9RunTests.UN9_Stage3_Regression_Pins_AndIsolation`), the Unity batch smoke `-godsmoke 60000 -godseed 2` (`4bd54b271857a803`). Population scenarios that include the Stage 3 AI implicitly (`band_6x20`, `civ_assets`, audit R15) are not edited; unified equivalents are new `unif_*` files (UN9: `unif_un9`).

## Legacy-only warehouse tables (QA-02)

`fact_theft`, `fact_ownership_spell`, `fact_use_right`, `fact_inheritance` are legacy-only: a unified run writes zero rows to them (`UN9RunTests`). No schema change (UN11a owns migrations).
