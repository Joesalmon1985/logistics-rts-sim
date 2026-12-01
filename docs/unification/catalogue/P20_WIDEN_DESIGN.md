# P2-0 ware-id widening: design study (read-only, 1 Dec 2026)

Repo `wt-lrs` (unity/poc). Nothing was edited, built or run. Line numbers are as of today's tree.

## 0. Demand vs supply (computed from catalogue.json + Wares.cs)
- 59 objects are not implemented: 49 `deferred/Later` (no ware request at all) and 10 `staged/UB`.
- The 10 UB rows already hold ids: Pottery 14 and Brick 9 reuse legacy ids, and 8 hold R88 ids 101, 103, 110, 112, 115, 118, 135 and 136. Those are exactly the 8 holes in 72-142. **The UB rows need no new id.**
- 49 deferred rows: 8 have a plausible legacy twin (Iron 10, Bronze 13, Steel 15, Sword 18, Spear 19, Big shield 23, Helmet 24, Breastplate 26). So **41-49 new ids** are needed.
- Free today: 143-159 (17), plus 33-39 (7, F1 window), plus 40-71 (32, reserved for industry I1a, contracts §22.3, R75). Without widening, the block falls 24-32 short.

## 1. Everything that depends on PersonalCount / UnifiedLast / ware-indexed sizes
Sized by `Wares.PersonalCount` (these follow the constant automatically):
- `Population/PopulationState.cs:107-116`: GoodsLedger `Produced`/`Consumed`, 16 reasons x W, row-major `r*W+w`.
- `Divinity/DivinityState.D3.cs:77-82`: MiracleLedger `(gods+1)*W`. `DivineLedger.cs:29,43,58`.
- `Orgs/InstitutionDirector.cs:36,101-102`: `_stockBuf[W]` goes into `InstitutionView.StoreRecorded`. Its only reader is `Policy/InstitutionPolicies.cs:25`, which sums legacy foods, so extra zeros are harmless. `OrgRecords.cs:86-96` skips `w >= into.Length`.
- `Population/PopulationInvariants.cs:21,80`; `Unified/Invariants.cs:31` (length check); `Divinity/Miracles.cs:555` (length check).
- `DotNet/God.Runner/Demog/DemogRecorder.cs:240`; `God.Runner.Tests/DemogReportTests.cs:65`; `WarehouseTests.cs:550` (dim_ware <= W).

Bound by `UnifiedFirst/UnifiedLast`:
- `Unified/Schema/UnifiedWares.cs:12` `InBlock` decides `PopulationModule.Weight` (`PopulationModule.cs:171`). A ware above UnifiedLast silently falls back to the legacy weight rules.

**Hard-coded, and missed by a constant change:**
- `DotNet/God.Catalogue/Generator.cs:183`: Weights.g.cs is filtered to `72..159`. A ware >= 160 silently gets DefaultWeight 2. **Must change.**
- `DotNet/God.Catalogue/Importer.cs:133-149`: `next = 94`, `Wares159 = 159` ("block exhausted" throw). It requests ids only for `Stage=="UB"` rows, never for Later rows.
- `DotNet/God.Catalogue/Report.cs:31,55,95`: the text "94-159".
- `DotNet/God.Catalogue/Audits.cs:133`: checks only `wares.Has(name)`. There is no id-range check and no one-object-per-ware check (`:176` takes the first object silently).
- **8-bit ware packs (these set the ceiling at 255):** `Divinity/Miracles.cs:61-63` `PackCreate` puts the ware in bits 8-15 (`& 255`). `Unified/Brain/Heuristic/HeuristicPolicy.Make.cs:313,320` `_costMemo[256]`, `k = (int)w & 255`. `HeuristicPolicy.Conflict.cs:37,310,338` `...ByWare[256]`, `& 255`. `Unified/UnifiedGoods.cs:61` `LedTable = new bool[256]`.
- `HeuristicMind.cs:264` `CollectedOf[64]` (`HeuristicPolicy.cs:202,493-494`, bounds-checked). Every unified raw ware (>= 72) is already outside it, so the practice and curiosity bonus never applies to them. This is a latent bug, independent of P2-0. Leave it alone: fixing it moves D18.

Not affected:
- **Save/load**: `Save/SaveFile.cs` is Newtonsoft JSON of GodState, so arrays round-trip at any length. `GodSim.cs:165` then calls `UnifiedModule.Loaded`. Its `Widen` (`UnifiedModule.cs:47-76`) only knows old width 40, so **a 160-wide unified save would throw**, and its miracle ledger would be left un-widened (`:57` tests only `gods*40`). Must change.
- **Percept / Obs (UN2)**: `Percept.UN2.cs:186-190` encodes a ware as a scalar class value: its catalogue CatId (1000+nnn) or `3000+ware`. That is one `short` field, and `S()` at `:210` clamps it. There is no one-hot or per-ware width. `BrainInput.cs:30-48` maps class fields as Raw/Small scalars. `ActSchema` has no ware dimension: a TAKE slot names store wares by position. So ObsSchema.Length, `ObsHash` (UN0FoundationTests:420), the 12-control Obs/Act layout and the QNet artifacts are **unchanged**. A new catalogue object changes a class value from 3000+w to its CatId, but that is a content change, not widening.
- **Trace exporter / viewer**: `God.Train/Trace/TraceExporter.cs:406` builds the `wares` map from `Enum.GetValues`, and events carry `(int)ware`. `tools/replay-viewer/index.html:88,181` looks names up in the map, with a fallback "ware N". No width assumption.
- `Percept.UN2.cs:128,139` `(short)ware`, `CatalogueDefs.cs` `Ware` fields, and `Resolver._byWare` / `CatalogueMeans.ByWare`: all fine up to 32767.

## 2. Why legacy hashes do not move (and unified ones would)
- `PopulationModule.HashLedger` (`PopulationModule.cs:428-447`) hashes **values only** for reasons 0-7 x wares 0-31. It then adds wares 32-39 ("HERB") only if any is non-zero. It reads `r*W+w`, but never hashes W or the array length. The "UNIF" tail is emitted only if a slot outside that window is non-zero. A legacy game never has such a slot, so the zeros are **not** hashed. **Legacy is independent of W.**
- `MiracleLedger.AddTo` (`DivinityState.D3.cs:89-99`) hashes `rows*F1` (F1 = 40, not W), then the F1 window, then "UNIF" only if a ware >= 40 is non-zero. **Independent of W.**
- C6 `_stock`, the invariants and Demog are not hashed (or only sum legacy foods).
- **Unified games do move**: the "UNIF" tails hash the raw index `i = r*W + w` (`PopulationModule.cs:443,445`; `D3.cs:98`). W 160 -> 256 changes every index, so the D18 pins (`D18Tests.cs:22,25,27`) would move.

## 3. Design: widen to 256 (ids 0-255)
256 is the natural size: every 8-bit pack and every `[256]` table above already fits ids <= 255. Ids 143-255 give 113 free ids plus 33-39, far more than 41-49. Going above 256 would mean changing `PackCreate`, `_costMemo`, `LedTable` and `ByWare` too. Not justified.

**Make the widening a fully neutral commit by keeping the hash key stable.** In both UNIF tails, hash a canonical key instead of `i`:
`Key(r,w) = w < 160 ? r*160 + w : 0x10000 + r*256 + w` (the miracle ledger uses g for r).
Emission order is still (r, w) ascending, so every existing pair is emitted in the same order with the same key. **The D18 pins then do not move at the widening commit.** That proves neutrality for unified as well as legacy. They move later, with the first content batch that uses ids >= 160, as every catalogue batch already does.
A simpler alternative: keep `h.Add(i)` and record a one-time move of the D18 pins. It is allowed, but it mixes a layout change into the pin history.

Edit order (one commit for steps 1-5, then the catalogue commit, then content):
1. `Assets/God/Sim/Economy/Wares.cs:159,171`: `PersonalCount = 256`, `UnifiedLast = 255`. Add `public const int UN0PersonalCount = 160;` (the old width, used by Key and Widen). Update the doc comments (`:150-158`, `:67-68`).
2. `Population/PopulationModule.cs`: add `internal static int LedgerKey(int i)` next to `Wide` (`:450`). Use it at `:443` and `:445`. Update the doc comment `:420-427`.
3. `Divinity/DivinityState.D3.cs:98`: the same key, with `g = i / W`, `w = i % W`.
4. `Unified/UnifiedModule.cs:47-76`: `Widen` accepts an old width of 40 **or 160**, detected as `a.Length == rows*160` (or the old 40-wide rule for 8-reason F1 saves). The miracle condition at `:57` becomes `Length == gods*40 || Length == gods*160`. Keep the "unexpected size" throw.
5. Tests (EditMode, and also run under `dotnet test DotNet`):
   - `Unified/UN0FoundationTests.cs:336`: 160 -> 256, and keep "33-71 free". `:364`: `16*160` -> `16*Wares.PersonalCount`. Add slots `(7,255)` and `(15,200)` to the list at `:365`. `F1FoundationTests.cs:213`: 160 -> 256.
   - New `Ledger_UnifKeyStable`: fill slots < 160. Assert that HashLedger equals a hand-built hasher using the old `r*160+w` indices. Do the same for the miracle ledger.
   - New `Loaded_Widens160Ledgers`: narrow a populated ledger to 16x160 and a miracle ledger to gods x 160, call `Loaded`, then assert values and hash are equal.
   - New `Wares_FitByte`: every enum value <= 255 and `UnifiedLast < 256`. `Miracles.CreateWare(PackCreate((Ware)255, 3))` round-trips.
6. Catalogue tool (separate commit): `WareTable.Load` also parses `UnifiedFirst/UnifiedLast`. `Generator.cs:183` and `Importer.cs:145-149` use them instead of 72/159. `Report.cs` text. A new `Audits.WareIds`: each active object's ware is in the unified block or is a declared legacy twin, and no two active objects share a ware. Wire it in at `Program.cs:122`. Run `generate`: the generated files must be **byte-identical** (no new wares yet).
7. Gates: `AgentScripts/check-game-compile.ps1` with 0 errors. `dotnet test DotNet`: C1Run, C3Run, F1Neutrality, M5Neutrality, Demog*, M4LifeCycle, SmokeParity and **D18 unchanged**. Unity EditMode Unified + legacy suites. Record a lead ruling, since contracts §23.4 says 160. That is the R-entry in `docs/civdiv/LEAD_RULINGS.md` and a line in PHASE2_REPORT.
8. Only then append wares from 143 upward in manifest order. Settle twins first (a lead decision per row).

## 4. Risks and fallback
- **Saves**: without step 4, existing unified saves (160-wide) fail to load. Covered by `Loaded_Widens160Ledgers`.
- **Generator filter**: without step 6, wares >= 160 get weight 2 with no error. Covered by `WareIds` and a weights test.
- **Twins**: a reused legacy id (< 72) is outside `InBlock`, so its **catalogue weight is ignored**: `PopulationModule.Weight` applies legacy rules, e.g. gear weighs 2. `IsGear`, `TradeTuning.ValueOf` and the AiBrain economy arrays (`Wares.Count = 28`) also treat it as legacy. This already applies to the 10 existing twins. Decide each new twin deliberately.
- Save JSON grows by about 6 KB of zeros for a non-zero ledger; hashing touches 4096 slots instead of 2560. Negligible.
- `Wares_LayoutNeutral` must be edited: it asserts 160. That is a recorded pin change, not a neutrality break.
- **Fallback, no widening:** use 143-159 (17), plus the 8 twins, plus 33-39 (7 ids, inside the F1/HERB window, which contract F1.17 kept for later appends). That totals 32 against 49: still **17 short**. The remainder would need either industry 40-71, which requires an owner ruling withdrawing I1a (§22.3/R75), or deferring about 17 Later rows (ferry, ship, fish basin, display fish, potted plant and similar).
- **Reusing "unused" legacy ids**: only Kindling (8) is truly unused. Do not reuse it: it is a member of the `Wares.Count = 28` stage-3 arrays (EconomyState `Stock[28]`, SnapshotBuilder rows, TradeRules, AiTrader loops 1..27). A unified good there would leak into the legacy economy, HUD and trade code. Using 33-39 also widens what the legacy divine Give accepts as a real ware (`DivineActs.cs:135` bound 40). Widening is cleaner.

## 5. Estimate
- Steps 1-5 (sim + tests): about 1.5 h. Step 6 (catalogue tool + audit): about 1 h. Gates: the dotnet suite and Unity EditMode, about 1-1.5 h wall time, depending on the long runs.
- **Total about 3.5-4 h**, one session. Ware appends for the 41-49 rows belong to the content tiers, not to P2-0.
