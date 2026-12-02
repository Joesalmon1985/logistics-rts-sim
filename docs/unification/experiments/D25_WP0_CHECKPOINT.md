# D25 WP0 checkpoint (2 Dec 2026)

The lead's full suite on HEAD `22fe5d1` (Debug, run alone, `out/suite_start.txt`) had four failures. They are listed below, each with its cause, the introducing commit, its classification, the action taken and the tests run.

Method:
- Old commits were checked in temporary `git archive` copies under the session scratchpad, never by checkout.
- One test was built and run per copy (`dotnet test -c Debug --filter`).
- The timing tests were run alone, with nothing else building.

## 1. `UN1ForageTests.World_Scale_NoAllPairs`: machine or environment, not a regression

- **At `2e7b778`** (the last green full suite, 30 Nov), run alone today on this machine, it fails: 1.691 ms/tick against the 0.5 limit. HEAD measured 1.59-1.61 ms.
- **Classification:** machine or environment. The old commit is as slow as HEAD, so no commit since 30 Nov caused it. Per the WP0 brief, the investigation stops here.
- **Earlier record:** R100 already lists this test as load-sensitive. Past measurements were 0.27-0.34 ms (29 Nov), then 0.61 ms and 0.847 ms under load (S6, S7 reports).
- **Conditions today:**
  - Ryzen 7 5800X on the Balanced power plan.
  - Other processes were resident: Docker backend, several claude processes, MuseHub.
  - In the same run, `Create` took 331 ms, against 58 ms in the S7 record. The whole machine is slower today, not this one code path.
- **Action:** none. Re-measure on a quiet machine if the lead wants a number.

## 2. `LabRunnerTests.LabAll_UnderSixtySecondsOnOneCore_M2_17`: machine or environment, not a regression

- **At `2e7b778`**, run alone today, it fails: 114.6 s against the 60 s limit. HEAD measured 116 s.
- **Classification:** machine or environment, the same finding as item 1. This test is also on the known load-sensitive list (NEXT_RUN_PROMPT, OWNER_REVIEW_2026-12-01).
- **Action:** none.

## 3. `S2PhysicsTests.ByInputs_Mismatch_Refused`: a catalogue row matches the test's inputs; the D25.16 fix is tried, not applied (lead decides)

- **Introducing commit:** `bd97206`, Phase 2 T4 (furniture and domestic rows).
  - The test passes at its parent `790f7dc` and fails at `bd97206`, each checked in an archive copy.
- **Cause:** the code was not at fault. `Workstations.ByInputs` still refuses a bench whose contents match no recipe exactly. The T0 `RecipeOf` change is not involved, because the test names no design.
  - T4 activated *Toy box* (OBJ-133, recipe 1133) at the carpenter as **1 Log + 1 Hay**.
  - The test's "mismatch" bench is exactly 1 Log + 1 Hay, so the carpenter correctly made a toy box (`Accepted`).
- **Why the data was wrong:** the catalogue's own reason for that row says:
  > the workbook 1 plank is the toy's input set
  - `CATALOGUE_MANIFEST.md` confirms the workbook recipe: `Carpenter: 1 planks -> 1`.
  - So T4 substituted the ingredients only to avoid sharing an input set with the toy (recipe 1132, 1 Plank).
  - D25.16 (2 Dec) rules exactly this case: "Never change ingredients only because two recipes share an input set … Restore dependencies that were substituted only to avoid ambiguity."
- **Classification:** a data regression against D25.16 (2 Dec), which came after T4 (1 Dec). The physical rule the test asserts still holds in code.
- **Fix tried: restore the workbook recipe.**
  - In a scratch copy of HEAD, recipe 1133 in `catalogue.json` was set to **1 Plank → 1 Toy box**, then regenerated with `God.Catalogue format` and `generate`.
  - CatalogueHash `3778cd88…` → `f2a8b0c0…`.
  - Generated diff: one `RecipeDef` line and the hash constant.
- **Results of the fix tried** (`S2Physics|D18Tests|Catalogue*` filter, 221 tests): 218 passed, 3 failed.
  - `ByInputs_Mismatch_Refused` passes, and S2Physics is 16/16.
  - D18 pins all pass, so the unified default pin did not move.
  - `Catalogue_Report` failed only because the scratch copy had not regenerated the report (expected).
  - **`Catalogue_StationRecipesTakeDistinctInputs`** and **`Catalogue_ValidateCommand_RunsClean`** fail on the E1b audit `Audits.RecipeInputsDistinct` (DotNet/God.Catalogue/Audits.cs:204-222):
    > recipe Toy box takes the same inputs (1 Plank) as Toy: it can never be made there
- **Why it was not applied (stop and explain, per the brief):** the restore needs three decisions beyond WP0.
  - **The audit test's premise is gone.** The E1b audit and its test assert that one station's recipes must have distinct inputs. D25.16 now allows shared inputs with explicit recipe selection. Changing that audit or test is a test-premise change, which the lead decides.
  - **The audit's claim is still behaviourally true for the brain.**
    - Mechanically, `Workstations.RecipeOf` already selects a recipe by its exact id (T0), so a USE naming design 1133 makes a toy box.
    - But the heuristic's work USE names no design: the bench decides, per the T0 comment.
    - With shared inputs, the brain would always make the Toy (first in catalogue order) and never a Toy box.
    - So restoring the recipe needs the brain to select recipes by id (D25.16 "explicit recipe selection through USE and recipe ids"). That is a behaviour change and may move pins.
  - **Other rows may need the same restore.** Other T1-T5 rows may have been substituted for the same reason, so a single restore now would be piecemeal.
  - The repo is unchanged for this item (the trial edit was reverted).
- **Options for the lead:**
  - (a) A D25.16 package:
    - restore Toy box to 1 Plank, and audit the other rows' `reason` fields for substitutions;
    - replace `RecipeInputsDistinct` with a check that each recipe is selectable by id;
    - make the brain's work USE name the recipe id;
    - re-pin once.
    - `ByInputs_Mismatch_Refused` then passes unchanged.
  - (b) Keep Log + Hay for now and record the test as failing until (a).
  - (c) Change the test fixture's bench to a set that matches no recipe (the assertion unchanged). This was not done: the brief forbids editing the test, and the lead decides.

## 4. `HeuristicBrainTests.H1_H2_H3_…`: classification (i), no legal site, so geography at r=6

- **Introducing commit:** `afe4b4a`, D23 Slice 1 (radius 10 → 6).
  - The test passes at `b348e5d` and fails at `afe4b4a`, checked in archive copies.
  - The failing assert is `Collected.Count >= 2` (raw **types**). The run collected 1 type (Log).
- **Diagnostics:** a scratch probe and a dump, not committed. Seed 500001, 1 tribe × 12, 3 days, faction 0's start HQ at node 18760.
  - The probe ran `Sites.SiteStatus(design, node, faction 0)` at tick 0 over every node, for each raw-collecting design.
  - A legal site was counted only if a raw node of that ware lies within the design's collect radius (2).

| design (raw) | r=6: legal nodes in area / legal with a raw node in reach / raw nodes reachable | r=10: same |
|---|---|---|
| BLD-005 woodcutter (Log) | 39 / **5** / 1 | 117 / 14 / 1 |
| BLD-053 hay (Hay) | 35 / **0** / 0 | 107 / **26** / 2 |
| BLD-002 fish (Fish, coast) | 0 / 0 / 0 | 0 / 0 / 0 |
| BLD-006 stone, BLD-051 clay, BLD-052 sheep | 0 / 0 / 0 | 0 / 0 / 0 |

- The reachable raw nodes all held stock within 3 days at both radii: Log max 5, and at r=10 Hay max 6. So stock is not the limit.

**Test spec run at r=6 against r=10** (`HeuristicRun.Run`, seed 500001, 3 days):

| | r=6 (default) | r=10 |
|---|---|---|
| sites placed / completed | 4 / 1 | 9 / 6 |
| completed by design | BLD-005 ×1 | BLD-005 ×4, BLD-053 ×2 |
| collected (types) | Log 9 (**1**) | Log 9, Hay 2 (**2**) |
| deposited | Log 9 | Log 8, Hay 2 |
| refusals | Use:NotEnough 42, Occupied 13, Invalid 6, Full 5 | NotEnough 25, Invalid 17, Occupied 9, Full 2 |
| findings (selection) | BLD-005 gave up 1, BLD-006 gave up 2, BLD-053 frame failed 4 | BLD-053 still searching 20, BLD-006 gave up 2 |
| hash | `3e561d06f6859a1c` | `288c26a12e56230f` |

- **`god-train hq-geometry --seeds 500001 --radii 6,10`.** The tool has no per-HQ flag; it reports over the 6 start HQs.

| row 7 of the report | r=6 | r=10 |
|---|---|---|
| adjoining-hex groups with ≥1 extractor site | 3/15 | 11/15 |
| groups with ≥2 extractor sites | 3/15 | 8/15 |
| start HQs where every group has ≥1 site | 0/6 | 4/6 |

- **Classification under D25.5:** **(i) no legal site, a world/geography problem.**
  - At r=6, faction 0's area holds a legal extractor site within reach of a raw node for only one raw type (Log).
  - No placement, heuristic or economy could collect 2 raw types in this run.
  - The heuristic does build what is legal: the woodcutter completed, and Log was collected and deposited.
  - Not (ii): stock is available in reach.
  - Not (iii): no legal site exists for a second type.
- **Owner rules:** the r=6 outcome follows from the owner rules, not from a Slice 1 bug.
  - D25.5 keeps radius 6.
  - The area grows only by a completed own road's corridor (D23.4) or a second HQ.
  - The heuristic has no road step yet (D25.1 allows a minimal one; it is WP2 scope).
  - So no mechanical fix is proposed.
- **Not done (per D25.5):** the radius was not changed, and the test was neither weakened nor marked Ignored.
- **Open for the lead to decide:**
  - (a) Record `HqRadius = 10` in this test as a stated test condition (the Slice 1 precedent used for other pre-D23 tests). This is the design note's option, but D25.5 says never raise the radius to make the heuristic pass, so it needs the lead's or owner's ruling.
  - (b) Split the test:
    - a mechanical test on a fixture with ≥2 reachable raw types at r=6;
    - this run kept as an explicitly **open behavioural gate**: "1 tribe at r=6 reaches a second raw type in 3 days", expected to need the WP2 road step.
  - (c) Re-check this seed after WP2's road step.
- **Mechanical coverage at r=6, a proposal (not added, because this is classification (i), not (iii)):**
  - Existing tests:
    - `D20_HqBuilt_PlaceContributeLabour_CompletesAndOpensArea` builds an HQ through place, contribute and labour.
    - `D23_Hall_CompletesFromLogClaySheepHay…` does the same for the hall.
    - `D20_CompletedArea_…ExtractorOutsideIllegal` checks only the legality of an extractor in the area.
  - No test places an **extractor** inside a radius-6 start area, contributes, labours it to completion and then collects.
  - Proposed `D23_Radius6_Extractor_PlaceContributeLabour_ThenCollect` in D23Tests, on the `Hq()` fixture:
    1. Pick a node with `World.RuleFits` (woodcutter) and `SiteStatus(...,0) == Accepted`, inside `InArea(0)` at radius 6 and within CollectRadius of a Log raw node.
    2. Place it, contribute its materials, and labour until the site is gone.
    3. Give the raw node stock 1, then CollectRaw: expect `Accepted` and 1 Log in the building.

## Commits

- This note only. There was no code or data change; no fix was verified that could be committed under the brief.

## What remains open

- Items 1 and 2: timing tests that fail at `2e7b778` too, a machine/environment matter. No code action. Re-measure on a quiet machine or rule them as load-sensitive (R100).
- Item 3: the lead chooses (a), (b) or (c). Recommended: (a), as a D25.16 package (recipe-id selection in the brain, audit replaced, rows restored, one re-pin), probably folded into WP1's re-pin.
- Item 4: the lead decides (a), (b) or (c). The behavioural gate stays explicitly open, and the proposed r=6 extractor mechanical test has not been added.
- Not run: legacy neutrality pins (C1Run, C3Run, F1Neutrality, M5Neutrality, SmokeParity, Wares_LayoutNeutral). No shared code changed in the repo, so they were not needed.
