# P2-0 ware-id widening, v2: beyond 256 (read-only study, 3 Dec 2026)

Repo `wt-lrs` (unity/poc, HEAD `b6f5e39`). Nothing was built, run or edited except this file. It supersedes section 3 of
`P20_WIDEN_DESIGN.md` (1 Dec, "widen to 256"). Sections 0, 2 and 4 of that study still hold, with the corrections below.
Owner request (3 Dec): an id range that is future-proof for prehistoric, historical, modern and futuristic economies. Prefer
more than 256 ids. Keep stable ids, legacy neutrality, deterministic hashing, save compatibility and efficient structures.
Note: the working tree had uncommitted edits by another session during this study (HeuristicMind, HeuristicPolicy*, Percept.UN2, among others). Line numbers are as read on 3 Dec and may drift by a few lines.

## 0. Recommendation

- **`Wares.PersonalCount = 1024`** (ids 0-1023, 10 bits). This is the dense table width.
- **Every pack, key and mask is written for 12 bits (4096).** Add `Wares.IdBits = 12` and `Wares.IdLimit = 1 << IdBits`.
  A later step to 4096 then changes one constant, is hash-neutral and needs no format change.
- **The hash key is independent of the width** (section 2). The widening commit moves no pin: legacy, unified and D18.
- **No per-person or per-building table depends on W today** (section 3). Memory and speed costs are therefore per world only:
  about 0.4 MiB at 1024. Keep it that way with a scan test (section 5).
- **Why not 4096 now.** The extra capacity cannot be used yet. The catalogue can name at most 999 objects
  (`CatId.ObjectMax = 1999`, `Schema/CatalogueDefs.cs:9`), and the brain knowledge bitsets are 128/128/256
  (`Schema/BrainState.cs:49`). Those are now the binding ceilings, not the ware id. 4096 would cost about 1.6 MiB more per
  world and about 250 KB more per save, for ids nothing can describe. Reach 4096 later, together with a CatId widening.
- **Era blocks** (section 6): prehistoric 72-255, historical 256-511, modern 512-767, futuristic 768-991, reserved 992-1023.
  The catalogue tool allocates the lowest free id in the row's era block.

## 1. Dependency audit (re-verified; NEW = missed by the 1 Dec study)

The enum `Ware` has the default underlying type `int` (`Economy/Wares.cs:11`). All enum-typed fields hold any width.
In what follows, Sim = `Assets/God/Sim`.

### 1a. Sized by `Wares.PersonalCount` (these follow the constant; all are per world)
| Site | Shape | Note |
|---|---|---|
| `Population/PopulationState.cs:103,107-116` | `Produced`/`Consumed` long[16 x W], index `r*W+w` | saved, hashed (1c) |
| `Divinity/DivinityState.D3.cs:77-82` | MiracleLedger long[(gods+1) x W] x2 | saved, hashed (1c) |
| `Divinity/DivineLedger.cs:29,43,58` | index `god*W+w`; `Check` loops W x rows | invariant only |
| `Orgs/InstitutionDirector.cs:36,101-102` | `_stockBuf` int[W], copied into `_stock` per org decision | reader `Policy/InstitutionPolicies.cs:25` sums foods only |
| `Orgs/OrgRecords.cs:86-96` | bounds-checked `w >= into.Length` | fine |
| `Population/PopulationInvariants.cs:21,80,99` | transient long[W] per check | fine |
| `Unified/Invariants.cs:31`, `Divinity/Miracles.cs:555` | length checks | follow the constant |
| `Unified/UnifiedModule.cs:52-61,70` | `Widen` | **must change** (1d) |
| DotNet: `Demog/DemogRecorder.cs:240`, `DemogReportTests.cs:65`, `WarehouseTests.cs:550`, `D25FoundingTests.cs:106,232-252`, `God.Train/Heuristic/FoundingObserver.cs:192` | index `r*W+w` | follow the constant |

### 1b. Hard 8-bit or old-width assumptions (each must change)
| Site | Today | Change |
|---|---|---|
| `Economy/Wares.cs:159,171` | `PersonalCount = 160`, `UnifiedLast = 159` | 1024 / 991 (6); add `UN0PersonalCount = 160`, `IdBits = 12`, `IdLimit`, era constants |
| `Divinity/Miracles.cs:61-63` | `PackCreate` puts ware<<8 and count&255; `CreateWare` takes `(m>>8)&255` | mask `(IdLimit-1)`. Values for ids < 256 do not change. `CanCreate` (`:66`) still allows 5 legacy wares |
| `Unified/Brain/Heuristic/HeuristicPolicy.Make.cs:313,320` | `_costMemo[256]`, `_costAt[256]`, `k = w & 255` | size `PersonalCount`, `k = (int)w`. **Ids >= 256 would otherwise alias the memo: a wrong cost, a behaviour bug** |
| `HeuristicPolicy.Conflict.cs:37,310,338` | `...ByWare = new long[256]`, `& 255` | size `PersonalCount`, no mask (diagnostic counters) |
| **NEW** `DotNet/God.Train/Heuristic/HeuristicRun.cs:648` | `for (wi5 < 256)` reads those counters | `< heur.DisputeStartsByWare.Length` |
| `Unified/UnifiedGoods.cs:61` | `LedTable = new bool[256]`, bounds-checked at `:18` | `PersonalCount`. **Above 255 a led animal would silently be "not led"** |
| **NEW** `Unified/Brain/Heuristic/CatalogueMeans.cs:308` | `WareOfClass` accepts `cls < ClassWareBase + 1000`, i.e. ware < 1000 | `< ClassWareBase + Wares.IdLimit`. Without this, wares 1000-1023 without a catalogue row decode to `None` |
| **NEW** `Core/GodState.Social.cs:81`, `Social/SocialMind.cs:243` | hash word `AWare \| (BWare << 8)` | Correct today (legacy deals, wares < 32), but A >= 256 would overlap B's bits (a hash-quality collision, not a logic bug). Neutral fix: keep the word, and add `h.Add(a ^ (b << 16))` only when either is >= 256 |
| `DotNet/God.Catalogue/Generator.cs:183` | Weights filter `72..159` | `UnifiedFirst..UnifiedLast` parsed from Wares.cs. **Otherwise ids >= 160 silently get DefaultWeight 2** |
| `DotNet/God.Catalogue/Importer.cs:133-149` | `next = 94`, `Wares159 = 159`; only `Stage=="UB"` | era allocator (6) |
| `God.Catalogue/Report.cs:31,95`, `Model.cs:52`, `Unified/Schema/UnifiedWares.cs:4`, `Wares.cs:63-68,150-171` | the text "94-159" / "72-159" | wording |
| `God.Catalogue/Audits.cs:133` | only `wares.Has(name)` | new `Audits.WareIds` (6) |

### 1c. Verified safe at 1024 and at 4096 (no change)
- **Short fields.** `Referent.Ware` short (`Schema/Primitives.cs:45`). Its hash `Kind | (Ware << 8)` (`:47`) is collision-free
  up to 32767 because Kind is a byte. `(short)` casts at `Percept.UN2.cs:129,140` and `HeuristicPolicy.Conflict.cs:312`.
  `EffectDef.A/B/C` short (`CatalogueDefs.cs:39-43`; `Catalogue.Buildings.g.cs` uses `(short)Ware.X`). All fit 4095.
- **Percept class values.** Ranges: 1-3 specials, objects 1001-1999, buildings 2001-2999 (`CatalogueDefs.cs:9`), wares
  `3000 + w` (`Percept.UN2.cs:26,187-191`; `CatalogueMeans.cs:315-320`). At 1024 the wares take 3000-4023; at 4096, 3000-7095.
  Nothing else in Sim or God.Train (`Env/StubWorld.cs:33` uses 1-4) uses 4000+. `S()` clamps to short (`Percept.UN2.cs:211`);
  7095 < 32767. The class value occupies one `short` slot, so **ObsSchema.Length, ObsHash, ActSchema and the QNet artifacts do
  not change**. Reserve classes 3000-7095 for wares (the 4096 ceiling) in a comment at `Percept.UN2.cs:26`.
- `BrainInput.cs:43-48`: class fields are `Small` (x300 only below 100), so class values pass through raw. No width dependency
  (but see 7.4).
- `Learning/Features.cs:151-153`: 24-bit values. Ware-derived classes (<= 7095) fit. `HeuristicMind.cs:458`
  `Give << 16` fits 15 bits.
- **Per-world catalogue lookups are sparse.** `CatalogueMeans.ByWare/Furnishing/FeedRows/SelfUse/Worn` are
  `Dictionary<int,...>` (`CatalogueMeans.cs:85-108`). `Resolver._byWare` uses binary search (`Interactions/Resolver.cs:247,334`).
  `UnifiedWares.Weight` and `Wares.Name` and `Wares.IsUnique` are switches.
- **Messages, divinity and events.** `MsgTopic.Id` int (`Comms/Message.cs:30`). `DivineTarget.Radius` int
  (`Divinity/DivineTypes.cs:30`); the Give bound stays F1 40 (`DivineActs.cs:135`, `DivinityHooks.D4.cs:29`). Events carry
  `Ware` or int.
- **Tools.** Trace: `God.Train/Trace/TraceExporter.cs:406` builds the name map from `Enum.GetValues`. The replay viewer falls
  back to "ware N" (`tools/replay-viewer/index.html:88,181`). Warehouse: `dim_ware` comes from the enum
  (`WarehouseRecorder.cs:131`, `Tables.cs:46`), ware_key is INTEGER, and the tests (`WarehouseTests.cs:550-551`) follow it.
  `God.Train/Teacher/SurvivalTeacher.cs:208` and `God.Train/Heuristic/RowStatus.cs:161` use dictionaries.
- **Legacy stage-3 arrays** are sized `Wares.Count = 28` (EconomyState, Trade, AiBrain/AiTrader, SnapshotBuilder,
  BuildingDefs). `SocialMind.Price[32]` (`Social/SocialMind.cs:129,142`) and `Valuation.cs:42` are bounds-checked. None
  depends on W.
- `docs/unification/catalogue/ids.golden.tsv` maps OBJ/BLD rows to workbook rows, not to ware ids. Unaffected.
- `Assets/God/Game` and `Editor` contain no ware-width code (the only `& 255` is a colour, `GodHud.Divine.Toolbar.cs:45`).

### 1d. Save / load (UnifiedModule.Loaded, called from `Core/GodSim.cs:165`)
`Widen` (`Unified/UnifiedModule.cs:66-76`) knows only old width 40. **A 160-wide save (every unified save to date) throws
today against any new width.** For 16 x 160 = 2560: 2560/40 = 64 > 16 rows, so oldWidth = 0. The miracle widening at `:57`
fires only for `gods*40`. A `gods*160` ledger would then be read at stride W and trip `Miracles.cs:555`. Fix it in 4, step 4.
No 256-wide save was ever committed, because v1 was never implemented (`Wares.cs:159` is still 160).

## 2. Hash keys: a neutral widening commit (legacy, unified and the D18 pins)
Legacy hashes do not depend on W: `PopulationModule.cs:428-447` hashes values of the 8 x 40 window, and
`DivinityState.D3.cs:89-94` hashes `rows*F1` plus the F1 window. Only the two "UNIF" tails hash the **raw index**
`i = r*W + w` (`PopulationModule.cs:444,446`; `D3.cs:98`). Replace `h.Add(i)` there with a key that is independent of W:

```
// Wares: UN0PersonalCount = 160, IdBits = 12
internal static int LedgerKey(int row, int ware) =>
    ware < Wares.UN0PersonalCount ? row * Wares.UN0PersonalCount + ware        // = the 160-wide index: unchanged
                                  : (1 << 20) + (row << Wares.IdBits) + ware;   // disjoint (>= 2^20 > 16*160, > gods*160)
```
Call it with `(i / W, i % W)`; the miracle ledger uses g for the row. The emission order is still the index order. At any W
that is (row, ware) ascending, so every existing pair comes out in the same order with the same key and value. **Any game
whose non-zero slots all have ware < 160 hashes identically at 160, 1024 or 4096.** That covers every legacy game and every
unified game today (max id 142, `Wares.cs:136`). The D18 pins (`DotNet/God.Runner.Tests/D18Tests.cs:22,25,27`) and all
C1/C3/F1/M5/SmokeParity pins hold. So do recorded replays and their checkpoint hashes. The key is unique for row < 2^8 and
ware < 4096, and it stays the same through a later step to 4096. `Wide(i)` (`PopulationModule.cs:450`) keeps its meaning
(row >= 8 or ware >= 40) at the new W.

Cost: `HashLedger` scans 2 x 16 x W slots per `StateHash`; the miracle tail scans (gods+1) x W. At 1024 that is about 33k long
reads (< 0.1 ms). `StateHash` runs only at checkpoints and run ends (`HeuristicRun.cs:615,758`; `Bench.cs:79`; `Verify.cs:51`).
It is not per tick.

## 3. Memory: dense where per world, sparse where per entity
Ware-indexed state found by an exhaustive grep (`[(int)...ware]` and `new T[...]` over Sim):

| Table | Scope | Bytes | W=256 | W=1024 | W=4096 |
|---|---|---|---|---|---|
| GoodsLedger | world | 2x16xWx8 | 64 KiB | 256 KiB | 1 MiB |
| MiracleLedger (6 tribes: 7 rows) | world, Divinity on | 2x7xWx8 | 28 KiB | 112 KiB | 448 KiB |
| HeuristicPolicy memo + counters + LedTable | world (one policy, `BrainRuntime.cs:93`) | ~29xW | 7 KiB | 29 KiB | 116 KiB |
| InstitutionDirector buf + list | world | ~8xW | 2 KiB | 8 KiB | 32 KiB |
| **Per person, dense by W** | 300 / 1,200 / 2,400 persons | **0** | 0 | 0 | 0 |
| Per building / store / bin | lot lists (`Goods` bins), legacy `[Wares.Count]` | **0** | 0 | 0 | 0 |

The only per-person ware arrays are fixed size and do not depend on W: `HeuristicMind.CollectedOf[64]`
(`HeuristicMind.cs:292`) and the legacy `SocialMind.Price[32]`. Every other per-person ware memory is a dictionary or a list
(`HeuristicMind.cs:300-410`). Save JSON grows by about 2 bytes per zero: the ledger adds about 64 KiB at 1024 (256 KiB at
4096); the miracle ledger adds about 28 KiB.

**What not to do.** Making `CollectedOf` dense at W would cost 4W per person: 2,400 x 4 KiB = 9.4 MiB at 1024 and 37.5 MiB
at 4096, all hashed per person. **Rule: no new per-person, per-building or per-store array of length PersonalCount.** Use
`Dictionary<int,int>` with sorted-key hashing (`HeuristicMind.cs:491-492` `AddMap`), or a small fixed ring. Dense W arrays
are allowed only per world, in an allowlist that the scan test enforces (5).

Two latent bugs, independent of the widening (they are already wrong at 160). Fix each in its **own commit that moves the
pins**, after the widening:
- `HeuristicMind.CollectedOf[64]`: unified raw wares (>= 72) never count (`HeuristicPolicy.cs:214,511-512`). As in the 1 Dec
  study, the fix is a `Dictionary<int,int>`.
- **NEW** `TakeMiss` key `storeId * 64 + ware` (`HeuristicPolicy.cs:392,1244`; `.Make.cs:299,535,735,767,1031`;
  `.Conflict.cs:156`; `.Stock.cs:65`), and the same pattern in the new `StoreFull` key (`.Stock.cs:134,146`, uncommitted
  D26 work). Every ware >= 64 collides with (store+1, ware-64). Fix: a `Dictionary<long,long>` with
  key `((long)id << Wares.IdBits) | ware`. That needs an `AddMap(long)` overload.

## 4. Ordered edit list
**Commit A, the widening (must be hash-neutral):**
1. `Economy/Wares.cs:159` sets `PersonalCount = 1024`. `:171` sets `UnifiedLast = 991`, which covers every era block; 992-1023
   stays reserved. Add `UN0PersonalCount = 160`, `IdBits = 12`, `IdLimit = 1 << IdBits`, and the era block constants (6).
   Update the doc comments `:63-68,:150-158`. Keep 33-71 as they are (F1 window, industry reservation).
2. `Population/PopulationModule.cs`: add `LedgerKey` next to `Wide` (`:450`). Use it at `:444,:446`. Update the doc at
   `:420-427`.
3. `Divinity/DivinityState.D3.cs:98`: use `LedgerKey(i / W, i % W)`. Update the doc at `:84-87`.
4. `Unified/UnifiedModule.cs:47-76`. `Widen(a, rows, width)` chooses the old width: `a.Length == rows*160` gives 160, else
   the F1 rule (`%40 == 0 && /40 <= rows`) gives 40, else it throws. Test the exact 160 match first: 320 = 8x40 is also
   2x160, and 8x40 is the real F1 layout. The miracle condition at `:57` becomes
   `Length == gods*40 || Length == gods*160`. Update the doc at `:41-45`.
5. `Divinity/Miracles.cs:60-63`: mask `Wares.IdLimit - 1`; update the doc.
6. `HeuristicPolicy.Make.cs:313,320`; `HeuristicPolicy.Conflict.cs:37,310,338`; `UnifiedGoods.cs:61`: use `PersonalCount`
   sizes, no `& 255`. `HeuristicRun.cs:648`: loop to `.Length`.
7. `CatalogueMeans.cs:308`: `cls < Percept.ClassWareBase + Wares.IdLimit`. `Percept.UN2.cs:26`: add a comment reserving
   3000-7095.
8. `GodState.Social.cs:81`, `SocialMind.cs:243`: the conditional extra word (1b).
9. Tests (6a). Edit `UN0FoundationTests.cs:336` (160 -> 1024), `:362` (`16*Wares.PersonalCount`), `:364` (add slots
   `(7,1023)`, `(15,500)`, `(0,160)`), `:399` (text); `F1FoundationTests.cs:213` (160 -> 1024). These are recorded test
   edits, not neutrality breaks.

**Commit B, the catalogue tool.** Generated files must be byte-identical: there are no new wares yet.
10. `God.Catalogue/WareTable.cs:14-31`: parse `UnifiedFirst`, `UnifiedLast` and the era constants from Wares.cs. Keep the
    rule that values are decimal only (the regex at `:19`).
11. `Generator.cs:183`: filter on `wares.UnifiedFirst..UnifiedLast`. `Importer.cs:133-149`: the era allocator (6).
    `Report.cs:31,95` and `Model.cs:52`: wording.
12. `Audits.cs`: add `WareIds(doc, wares)` and wire it in at `Program.cs:122-131`.

**Commits C and D, later, each moving pins:** the `CollectedOf` and `TakeMiss` fixes (3). Then content appends from 143 upward
in the prehistoric block.

## 5. Tests to add
- `Ledger_UnifKeyStable` (EditMode, next to `UN0FoundationTests.cs:386`). Fill wide slots with ware < 160 in all 16 reasons,
  and fill the miracle ledger likewise. Assert that `HashLedger` and `MiracleLedger.AddTo` equal a hand-built
  `StateHasher` that uses the old `r*160+w` index. Also assert that a slot at ware 160 or 1023 changes the hash, and that
  `LedgerKey` is injective over 16 x 4096.
- `Loaded_Widens160Ledgers`. Narrow a populated ledger to 16x160 and the miracle ledger to gods x 160, then call
  `UnifiedModule.Loaded`. Assert that every value is at its (r, w), the hash equals the unsaved state's hash, and
  `SimInvariants.Check` is empty. Keep `Loaded_WidensF1Ledgers` (`:403`) for the 8x40 width. Add `Loaded_Rejects` for a
  4100-long ledger.
- `Ware_MaxIdRoundTrips` with `w = (Ware)(Wares.PersonalCount-1)`. Check `CreateWare`/`CreateCount` after `PackCreate(w,9)`.
  Check `Produce`/`ProducedBy`/`ConsumedBy` and `MiracleLedger.CreatedBy`. Check `WareOfClass(ClassWareBase + 1023) == w`,
  and `S(ClassWareBase + Wares.IdLimit - 1)` is not clamped. Check that `UnifiedGoods.Led(w)` does not throw, that
  `Messages.OfWare(w).Id` holds, and that the Referent hash differs from the hash with Ware 0. Repeat at `IdLimit-1` (4095)
  for every pack that claims 12 bits.
- `Wares_FitWidth`: every enum value < `PersonalCount`; `UnifiedLast < 992`; each era block lies inside the width; `IdLimit
  >= PersonalCount`; `ClassWareBase + IdLimit <= short.MaxValue`; no enum value lies in 33-71 or 992-1023.
- **`WareWidthScan`** (DotNet, `God.Runner.Tests`; Unity EditMode should not read sources). Scan `Assets/God/Sim/**/*.cs`
  excluding `Generated/`. Fail on regexes that combine a ware with `& 255`/`0xFF`, `<< 8`/`>> 8` or `(byte)`; on
  `new \w+\[(256|160)\]`; on `* 64 + (int)` with a ware; and on `new T[Wares.PersonalCount]` outside the allowlist
  (PopulationState, DivinityState.D3, InstitutionDirector, PopulationInvariants, HeuristicPolicy*, UnifiedGoods). The
  allowlist is explicit text with a reason for each entry. This is the "fails if any new 8-bit assumption is introduced"
  gate.
- Catalogue (`Catalogue_Tests.cs`): `generate` is byte-identical after commit B. A test for `WareIds`: a synthetic row whose
  ware lies outside its era block fails, and so do two active objects with one ware. The allocator is deterministic: same
  manifest, same ids.

**Gates** (none were run for this study): `AgentScripts/check-game-compile.ps1` with 0 errors. Then `dotnet test DotNet`, in
full: C1Run, C3Run, F1Neutrality, M5Neutrality, Demog*, M4LifeCycle, SmokeParity, WarehouseTests, Catalogue_Tests, and
**D18Tests with no pin edit**. Then Unity EditMode: the Unified suite and the legacy suites. Record a lead ruling (the next
R-entry in `docs/civdiv/LEAD_RULINGS.md`), because contracts §23.4 says 160, and add a line in PHASE2_REPORT.

## 6. Id reservation and catalogue allocation
| Block | Ids | Size | Use |
|---|---|---|---|
| legacy | 0-32 | | fixed stage 1-4 / F1 wares |
| F1 spare, industry | 33-39, 40-71 | 39 | unchanged reservations (contracts F1.17, §22.3/R75) |
| **prehistoric** | 72-255 | 184 | UN0 block 72-159 (in use up to 142) + 160-255 for the 41-49 Later rows |
| **historical** | 256-511 | 256 | bronze/iron age, classical, medieval |
| **modern** | 512-767 | 256 | early modern, industrial, electric |
| **futuristic** | 768-991 | 224 | |
| reserved | 992-1023 | 32 | test sentinels (max-id tests), never allocated by the tool |

- Era is where **new** ids come from, not where a ware belongs. A cross-era good (water, bread) keeps its first id forever.
  Ids are append-only: never renumbered, never reused. A legacy twin stays a deliberate lead decision per row, as in the
  1 Dec study §4.
- Allocator. The manifest gains an `Era` column (default prehistoric). `Importer` keeps the ids already in Wares.cs. For each
  new active row in manifest order, it takes the lowest free id in the era block, and throws "era block exhausted" with
  counts. It writes `WareRequests` exactly as today, and the lead still appends to Wares.cs by hand (UN3a never edits it).
- `Audits.WareIds`: every active object's ware lies in its era block or is a declared legacy twin; no two active objects share
  a ware (`Audits.cs:176` silently takes the first today); no enum value lies in the reserved block. Optional: a pinned
  `wares.golden.tsv` (name, id), checked by `validate`, so a renumbering fails loudly.

## 7. Neural action encoding: open changes recorded for later (none in this widening)
Owner rule: the neural encoding must be able to select explicitly every recipe and interaction the heuristic can select. Gaps
today (Act v1, `Schema/ActSchema.cs:16-25`):
1. **Recipes.** The heuristic names a recipe by patching `c.Design = recipe id` after decoding (`PatchRecipe`,
   `HeuristicPolicy.cs:1436-1447`; set at `.Make.cs:621`; resolved by `Buildings/Workstations.cs:22-36`). The neural design
   head (33) indexes known **buildings** only (`Percept.UN2.cs:147-154`). So a network can produce only the bench-contents
   default (`ByInputs`). Act v2 needs a recipe head over `RecipeBits` known recipes, or a design head over known
   designs and recipes together.
2. **Gesture referents.** `PatchGesture` (`HeuristicPolicy.Social.cs:45`; `HeuristicPolicy.cs:90`) sets referents directly: a
   remote place, a design, or a ware (`Conflict.cs:312` `ReferentKind.Ware`). The referent heads (22) cover only entity slots,
   carry slots and self.
3. **Interactions.** The slot head has 4 options; the catalogue audits `Slot 0-3` (`God.Catalogue/Audits.cs:85`), so parity
   holds while no target has more than 4 rows per source. TAKE names a store ware by its position among `StoreShows = 3`
   (`Percept.UN2.cs:36`; `HeuristicPolicy.Combat.cs:260`). Heuristic and network share that limit, but stores with many wares
   (later eras) will need a pointer over the visible store contents.
4. **Ware identity in Obs.** Class values are raw scalars that the input map passes unscaled and then clamps
   (`BrainInput.cs:43-62`): 1000+ and 3000+ classes saturate, so a network cannot tell wares apart. With hundreds of ids, use
   a learned or hashed embedding of the class (CatId or 3000+w). This is an Obs v2 change.
5. Principle for all of these: **no head and no Obs field may be W wide.** Ware or recipe choice must be a pointer over
   perceived or known candidates. Widening W then never changes ActSchema, ObsSchema or the artifacts.
6. Adjacent ceilings that matter more than ware ids for later eras: `DesignBits = 128`, `RecipeBits = 128`,
   `InteractionBits = 256` (`BrainState.cs:49`, hashed over the full arrays at `:71-73`; widen them with the same "zero tail
   only" trick as section 2); `PrevInteraction` is a byte (`BrainState.UN6.cs:18`); `CatId.ObjectMax/BuildingMax` give 999
   rows each (`CatalogueDefs.cs:9`); recipe ids `10000k + CatId` must fit a ushort (`Workstations.cs:27`, audited at
   `Audits.cs:222`).

## 8. Risks
- Saves: without step 4, every unified save fails to load. Covered by `Loaded_Widens160Ledgers`.
- Silent wrong behaviour above 255 (the cost memo, `LedTable`) or above 999 (`WareOfClass`). Covered by the max-id test and
  the scan test.
- Generator weights above 159. Covered by commit B and `WareIds`.
- `Widen` ambiguity (320 = 8x40 = 2x160). Covered by the exact-match order in step 4.
- Contracts §23.4 says 160, so a lead ruling is needed. D18 pins must **not** be edited in commit A: if one moves, the key
  is wrong.

## 9. Effort
Commit A (sim and tests): about 2.5 h. Commit B (catalogue allocator and audit): about 1.5 h. Gates (full dotnet suite and
Unity EditMode): about 1.5 h wall time. **Total about 5.5 h, one session.** Commits C and D (the latent-bug fixes, each moving
the D18 pins once): about 1 h each, plus a re-pin run.
