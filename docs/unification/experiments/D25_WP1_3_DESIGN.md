# WP1-WP3 design note (Opus, read-only, 2 Dec, at 0d6fd4c)

Paths are under wt-lrs. Line numbers are at 0d6fd4c. I built nothing, ran nothing and edited nothing. The numbers marked "est." are analytic, not measured.

## 0. Scope and order

- WP1 has about 4.5 h of work against a 2.5 h slot. In priority order:
  1. costs;
  2. speed removal;
  3. roll accounting;
  4. city;
  5. scenario cities and dev:6;
  6. BLD-062;
  7. expiry.
- Cut expiry first: implement only its counter and defer the rule.
- Re-pin the unified default once, at the end of WP1. `--hq 0` and OldDefault must hold; the gates are listed in 1.3 and 1.4.

---------------------------------------------------------------------------------------------------------

## WP1.1 D25.6 costs (20 min)

`docs/unification/catalogue/catalogue.json`, hand-edited. Then run the Slice 1 pipeline: God.Catalogue format, generate, validate, report, manifest-status, and `god-train row-status`.

- **BLD-063** (line about 14237), `def.levels[0].materials`: Log 1→3, Clay 1→3. Labour stays 120 (4 units of the 30-tick labour row). No new rows: `contribute-log` and `contribute-clay` exist.
  - In `reason`, change "1 log + 1 clay" to "3 log + 3 clay", and drop "steps along it take 4 ticks against 6" (see 1.2).
- **BLD-001** (line 6884), L1: Log 5, Clay 5, Sheep 5, Hay 5. Labour stays 600 (20 units). Update `reason` to D25.6.
  - No new contribute rows: clay, sheep and hay were added in Slice 1, and stone is kept for L2 (1.3).
- **Sheep × 5:** `CollectRawHandler(lead:true)` (Effects.UN3b.cs:159ff) leads one animal at a time with empty hands, so each sheep is its own herd → walk → contribute trip.
  - This is physical and intended, but it is the dominant cost of an HQ. Record it in D20_HQ.md.
- **Tests that move:**
  - `D23Tests`:
    - `D23_RoadLegality...`, lines 161-166: give 3 Log + 3 Clay; one contribute moves min(need, lot count).
    - `D23_Hall_CompletesFrom...` (225): 5 of each; 5 separate sheep lots, or one lot of 5 if Give allows it.
  - `D20Tests` lines 236 and 251 use Log 1. Check whether these complete a hall or only exercise refusal.
  - `Catalogue_Tests`: row counts change only with 1.3 and 1.5.

## WP1.2 Remove the road speed bonus (D25.10) (15 min)

- **Remove the code:** delete `Assets/God/Sim/Unified/Motor/Steps.cs:64`, the `RoadRules.SameRoad` branch. Removing it is cleaner than a tuning knob that would sit off for good.
  - Keep `UN2Tuning.RoadStepTicks` (UnifiedTuning.UN2.cs:10). It predates D23, and removing it touches the JSON shape.
  - Keep `RoadRules.SameRoad` (RoadRules.cs:208), or delete it together with its two test uses. I recommend keeping it, marked "unused since D25.10", for Phase 3 road-weighted pathing.
- **Tests:**
  - Rewrite `D23_StepTicks_4OnACompletedRoad_6BesideIt_HaulStillSlows` (D23Tests.cs:285) as `D25_NoRoadSpeed`. It asserts `StepTicks` 6 along the road, onto its end corner and beside it, and that the haul permille still applies (6×permille).
  - Keep the `SameRoad` assertion at D23Tests.cs:159 only if SameRoad stays.
- **Pins:**
  - No effect on the unified default: no road is ever completed in that run, because founding is refused and the brain skips Road (HeuristicPolicy.cs:483).
  - No effect on `--hq 0` or OldDefault: the bonus was gated by `HqRules.On`.
  - Dev scenarios are not hash-pinned.
- **Risk (view):** `Assets/God/Game/Models/NpcLayer.cs:226` animates `NodeRoad != 0` at `Population.RoadStepTicks` 4.
  - Unified edge roads set NodeRoad, so if NpcLayer draws unified NPCs, the view now runs 4 against the sim's 6.
  - Gate it to non-unified games (Game layer, read-only). Check this before the dev:6 recording.

## WP1.3 City = BLD-001 level 2 (D25.7) (50 min)

**Catalogue (BLD-001):**
- Add level 2 to `def.levels`:
  `{level 2, labour 900, materials [Hay 10, Stone 15], storage 80, sleepSpots 20, fixtureSlots 20, collectRadius 0}`.
- Append the interaction `upgrade-l2`:
  `target Building, targetCat BLD-001, slot 1, source EmptyHand, reach 1, ticks 10, effects [PlaceSite a BLD-001 b 2]`.
  - It goes **last**, after `contribute-hay`.
  - `contribute-hay` and `contribute-stone` already exist; contribute rows are per design, not per level.
  - The L2 labour is 30 units of the 30-tick labour row.
- Row count 332→333 (`Catalogue_Tests.cs:320`; extend the comment). Building counts are unchanged.

**Frozen index (this is what keeps `--hq 0`):**
- `Resolver.cs:278 LateRow` currently treats only Placement and Site rows of 2001/2063 as late. A Building-target row of 2001 would be numbered early and shift every later row.
  - Extend it: `|| r.TargetCat == 2001 && r.TargetKind == TargetKind.Building && r.Effects[0].Kind == EffectKind.PlaceSite`.
  - Check the field names on InteractionDef.
- `UnifiedState.S3.cs:114 Late(b, j)` already covers it: hall rows at j ≥ HallFrozenRows are late, provided the row is appended last.

**Sim:**
- **`Sites.UpgradeStatus`** (Sites.cs:129): after line 136, add `if (design == HqRules.HallDesign && (!HqRules.On(s) || b.Hq == 0)) return MotorStatus.Disabled;`.
  - Only a bound HQ hall becomes a city.
  - With HqMode 0 the hall never upgrades.
- **`Sites.TryComplete` upgrade branch** (Sites.cs:232-237): after `Buildings.SetLevel`, add `if (b.Hq != 0 && b.Cat == HqRules.HallDesign && x.Level >= 2) { var h = s.Territory.HqOf(b.Hq); if (h != null) h.Citadel = true; }`.
  - Reuse the legacy `Hq.Citadel` (TerritoryState.cs:18). It is already hashed and is inert in unified games, because the military and factions modules are not installed (GodSim.cs:135-151).
  - `Hq.Citadel` is authoritative for area and roll. The hall's `Level` is authoritative for storage, sleep and fixtures (SetLevel → EnsureBins, Buildings.cs:120).
  - Invariant to test: `Citadel == (hall.Level >= 2)`.
- **Tuning:** add `D20Tuning.CityDevRadius = 10` (UnifiedTuning.D20.cs). This is IOmitWhenDefault-safe only if the omit logic compares to the defaults; it does today.
- **`HqRules`:**
  - Add `RadiusOf(s, Hq h) => h.Citadel ? CityDevRadius : HqDevRadius`.
  - `InArea` (HqRules.cs:73) loops `s.Territory.Hqs` itself (faction, `!h.Site`, `g.InCircle(h.Node, node, RadiusOf(h))`) instead of calling `TerritoryState.InDevArea`. Leave the legacy InDevArea untouched.
  - Remaining `HqRules.Radius(s)` callers to switch to per-HQ: ScenarioBuilder.cs:77, 148 and 433; CornerSearch.cs:60, which may stay at the settlement radius for room; HeuristicRun.cs:713.
- **Upgrade sites never expire** (`x.UpgradeOf != 0`, HqRules.cs:116). Keep it that way.

**Brain:**
- Guard `HeuristicPolicy.Make.cs:396`: `if (!HqOn && x.Class == HqRules.HallDesign) continue;`.
  - Without this, `--hq 0` brains see `UpgradeRow[2]` on the hall (CatalogueMeans.cs:172) and the pin moves.
  - This applies if halls exist with HqMode 0. Verify; keep the guard regardless.
- With HqMode 1 the city competes as an ordinary upgrade, valued on storage, fixtures and places (Make.cs:401). Radius and roll weight are not valued; that is Phase 3.
- `InDevBelief` (Found.cs:209): `r = LevelOf(x.Id) >= 2 ? CityR : HqR` (the brain's own level belief).

**Tests (`D25CityTests`):**
- (a) Place `upgrade-l2` on a bound hall, contribute 10 Hay and 15 Stone, then do 30 labour units. Expect level 2, Citadel, storage 80, sleep 20, fixtures 20.
- (b) Partial materials give no Citadel.
- (c) `--hq 0` / HqMode 0: UpgradeStatus is Disabled.
- (d) An unbound hall is Disabled.
- (e) Radius: 10 in and 11 out after the upgrade; 7 out before it.
- (f) Roll weight 2 (see 1.4).
- (g) The upgrade site does not expire.

## WP1.4 Roll accounting (D25.8) (60 min)

### Today (`Assets/God/Sim/Unified/World/Allowance.cs`, UN1Tuning in UnifiedTuning.UN1.cs:30-32)

- **Roll** (Allowance.cs:45-64): every `DiceIntervalTicks` = 60 ticks, which is 20 rolls a day at 1,200 ticks/day.
  - 2d6 from `Rng.Fork("dice", RollCount)`; nothing happens on a 7.
  - Every `HexSupply` whose `HexNumber == total` gets `amount = AllowancePerRoll` 6 (Pastures: `SheepAllowancePerRoll` 2).
  - `grant = min(amount, AllowanceCap 30 - Pending)`; the rest is `Wasted`.
  - `IssuedEver += amount`.
  - The roll happens with or without HQs and settlers. Settlements, cities and extractors play no part.
- **Materialise** (66-85): every `MaterialiseIntervalTicks` = 30, each hex with Pending moves `min(MaterialiseUnits 1, Pending, space)` to its emptiest raw node.
  - Nodes: `NodesPerHex` 4, `RawNodeCap` 12, so at most 48 in stock per hex.
  - If every node is full the unit waits in Pending. Further rolls then waste above the 30 cap.
  - The ceiling is 40 units/day per hex.
- **Collection:** `CollectRawHandler` (Effects.UN3b.cs:170-205) → `World.TakeRaw` (World.cs:81).
  - It takes `min(n, Stock)` and refuses `NotEnough` on `Stock < units`.
  - `CollectionGate.Find` (Capabilities.cs:30) needs an operational matching shelter within its CollectRadius (2) of the raw node, with room.
  - The D18 tool yield takes its extra from the **same** node stock, capped by stock, carry and shelter room.
- **So:** extractors create nothing, and there is no output from empty stock. Both already hold and only need tests.
- **Expected yield per hex:** `20 × p(n) × 6`, with p = (6-|7-n|)/36.
  - Numbers 6 and 8: 16.7/day. Numbers 2 and 12: 3.3/day.

### Proposed rule (only when `HqRules.On`; the HqMode 0 code path stays literally unchanged)

- **Weight:** `W(hex) = Σ over completed HQs h (!h.Site) with hex ∈ topo.VertexHexes(h.Corner) of (h.Citadel ? 2 : 1)`.
  - HQ sites count 0.
  - Iterate `s.Territory.Hqs` in list order. The result is commutative, so the order is deterministic.
- **Neutral baseline:** `k(hex) = max(1, W)`. The grant is `AllowancePerRoll × k` (Sheep `SheepAllowancePerRoll × k`).
  - Unclaimed hex: k=1, so 6 as today.
  - One settlement: 6, so founding never lowers production.
  - Two settlements on one hex: 12. City: 12. City plus settlement: 18.
  - This is "6 × Σw with a settlement-equivalent floor".
  - Do not use the additive form (1+Σw): it gives settlement 12 and city 18, a ratio of 1.5 rather than ×2.
  - Do not use the review's "unclaimed 2": it lets a settlement reduce a hex from 12 to 6.
- **Caps scale with k**, so they cannot nullify ×2:
  - `cap = AllowanceCap × k`, which is still 5 rolls' worth.
  - `units per materialise = MaterialiseUnits × k`, a ceiling of 40k/day. The expected yield at k=4 on 6/8 is 66.7/day, which would otherwise be throttled at 40.
  - Keep `RawNodeCap` 12: it is physical stock room. A full hex that nobody collects from is a storage limit, not a production one.
  - A city's ×2 is realised once collection drains faster than 16.7/day. Extractors therefore matter for throughput only (D25.8).
- **Code:** a new static `AllowanceRules` (new file in World/):
  - `int Weight(GodState s, int hex)`;
  - `int[] Weights(GodState s)`, one pass over Hqs that allocates an array per call. Called once per roll and once per materialise, so at most 60 calls a day; fine.
  - Roll (line 57) and Materialise (line 79) call it under `HqRules.On(s)`.
  - Add **no** hashed field (`HexSupply.AddTo`, UnifiedState.UN1.cs:15).
  - For "issued per weight" counters, add an int `Weight` to the `AllowanceGranted` event. Check first that events are not hashed or counted in a pinned event table. Otherwise derive the counters in the observer from LastTotal plus Weights.
- **Sea and desert:** Sea hex supplies (fish) get weights like land; Desert has no supply. Record this as a ruling (LEAD_RULINGS).

**Tests (`D25RollTests`):** test `AllowanceRules` directly, plus one integration.
1. Unclaimed hex k=1, so grant 6 and sheep 2, both with HqMode 1 and with HqMode 0.
2. A founded settlement leaves the grant unchanged, on the same roll stream (IssuedEver equal over 10 days with and without the HQ).
3. Two settlements on one hex give 12. A city gives 12. City plus settlement gives 18. Sheep 4 and 6.
4. An HQ site counts 0.
5. Caps: pending 25 on a k=2 hex takes a 12 grant without waste up to 60. k=1 behaviour is identical to today.
6. Draining every node each tick for 30 days: MaterialisedEver on a city hex equals 2× a settlement hex of the same number, exactly (same rolls, k scaled).
7. A shelter beside a hex changes neither IssuedEver nor MaterialisedEver.
8. Empty stock: CollectRaw gives `NotEnough` and no lot; the tool yield never exceeds stock.
9. HQ list order makes no difference.
10. The `--hq 0` pin (existing `D20_Hq0...`).

**Legacy:** the legacy `DiceSystem` / `Territory.Piles` is not installed in unified games and is untouched. With HqMode 0, Allowance.cs is byte-identical.

**Pin:** the HqMode 1 default moves if any two start HQs share a hex, and it moves anyway through 1.1 and 1.3.

## WP1.5 BLD-062 retired (D25.11) (15 min)

- In catalogue.json, BLD-062:
  - keep `id`, `catId`, `stage "UB"`, `workbookRow`, `name`;
  - set `status: "rejected"`;
  - set `reason: "D25.11: retired duplicate of BLD-001 (the settlement HQ, placement Settlement); one settlement mechanic"`;
  - leave `fix [A,F]` as it is. The Wording audit only checks active rows (Audits.cs:398).
- **Why this is safe:**
  - `Audits.Counts` (Audits.cs:18-41) counts **stages** (UB stays 13) and accepts the status "rejected" (line 36).
  - `Audits.Ids` checks positions and catIds, which are unchanged.
  - Do **not** add "Settlement" as an alias of BLD-001: the name/alias audit (Audits.cs:56-64) would find it resolving to two ids. Record the alias relation in the reason text only.
- **Expected changes:**
  - `Catalogue_Tests.cs:502` report line `| Buildings | 65 | 11 | 13 | 41 | 0 | 26 | 2 | 37 | 0 |` becomes `... | 26 | 1 | 37 | 1 |`.
  - Optionally update the conventions text "rejected: none yet" in catalogue.json and Importer.cs:156. Importer.cs:209 maps only Superseded to rejected. That is fine because the hand-edited json is the source after import.
  - Check that `RowStatus` (god-train row-status) prints rejected rows.
  - No sim hash effect.

## WP1.6 Road and HQ site expiry (25 min; the rule may slip, the counter may not)

- **Today:** `HqRules.ExpireSites` (HqRules.cs:104-130) runs once a day.
  - It removes an L1 HQ or road site when `Tick - LastWork >= 4 days`.
  - LastWork is set by labour (Sites.cs:305) and contribution (345), so the rule is already "no contribution for 4 days".
  - The bin is spilled on the ground (materials survive as ground lots; check ground spoilage and a dropped Sheep lot), the HQ record is removed, and the labour is lost.
- **Viable progress at risk:** at D25.6 costs, an HQ needs 20 lots including 5 separately led sheep, often from a foreign or corridor hex. An idle gap of 4 days or more while the last sheep or hay is sourced is plausible, and expiry then destroys up to 600 labour ticks.
- **Proposed rule:** expire when `idle >= HqSiteExpireDays × (1 + 3 × progress‰ / 1000)`.
  - `progress‰ = (1000 × LabourDone / LabourNeed + 1000 × unitsHeld / unitsNeeded) / 2`.
  - An empty site expires after 4 days, a half-done site after 10, a nearly done one after 16.
  - New tuning `D20.ExpireProgressScale = 3`. 0 gives today's rule.
  - Integer and deterministic.
- **Measure first** (WP2 runs): the observer records each L1 site that disappears without SiteCompleted, with its progress‰, idle days and spilled units.
  - Rule of thumb: if no expired site had progress ≥ 30%, keep today's rule and record that.
- **Test:** an idle empty site expires at day 4. A half-done one survives day 4 and expires at day 10.

## WP1.7 Scenario cities and dev:6 (45 min + 20 min run)

- **ScenarioBuilder.Apply** (ScenarioBuilder.cs:189):
  - After `BuildNetwork` (line 227) and before the extractors (236), choose **1 city per developed faction**: the settlement with the most tree links (count the links in `BuildNetwork`, 365-387). Ties go to the most room at r=10, then the lowest corner.
  - Make it the city: `Buildings.SetLevel(hall, 2)` and `HqOf(x.HqId).Citadel = true`, behind the same legality as 1.3 (HqMode 1, hall bound, L1, operational). Add `SettlementPlan.City`.
  - The extractors (259) and `PlaceInside` (433-437) then see radius 10 through `HqRules.InArea`.
  - Use per-HQ radius in `PlaceInside` reach (434) and the observer radius (148).
  - `Nearest()` stays as it is. Settlements at corner distance 2 are about 20.8 steps apart, more than 10 + 6, so circles never overlap.
- **Overflow:** in step 4 (294), if a settlement ends short of 15, place the remainder as dwellings in its faction's city and report `overflow_to_city` per settlement. Never fill silently.
- **ScenarioCheck / JSON additions:**
  - `cities_dev` (must be 6 per seed);
  - every city Citadel and L2;
  - `Citadel == level 2` for every hall;
  - per settlement `radius`, `city`, `overflow_to_city`;
  - extractors per productive hex split city / settlement;
  - roll weights per hex (max k).
  - Every existing D23 check stays.
- **Command:** `god-train scenario-check --factions 6 --seeds 900001-900020` (the flag as in the Slice 1 run).
- **Accept:**
  - 20/20 fits, problems 0;
  - 30 HQs and 6 cities per seed;
  - roads 45-48 with every network connected;
  - 0 buildings on roads, outside areas, or at foreign HQ corners;
  - shortfalls reported. Expect the 6 of 600 to be absorbed by city overflow.
- **Extend `D23_Dev6_...`** (D23Tests.cs:336) with 6 cities and Citadel == L2.

---------------------------------------------------------------------------------------------------------

## WP2.1 Minimal heuristic road step (Slice 3; Opus, about 2 h)

**Policy hooks** (all in `HeuristicPolicy`):
- `ChooseHqVertex` (Found.cs:252);
- `PlanFound` (Found.cs:163);
- the `PlanBuild` guard (HeuristicPolicy.cs:1104);
- `RuleHolds` (1252) / `SiteNear` (1236);
- the PlanBuild radius line (1142).

**The percept is the constraint (D25.22):**
- Completed roads are not entities, and the 6-cell observation carries terrain only (Perceive, HeuristicPolicy.cs:211-225).
- Do not change the shared observation schema while the neural brains are paused: it would change the input dimensions.
- The minimal belief therefore uses only what the person already perceives:
  - (a) Road **sites** are Site entities: Class BLD-063 with their faction.
  - (b) A remembered own road site, at a node now in sight but no longer perceived, becomes a believed road on that edge. Hook: the memory-forget path in Perceive.
  - (c) A believed road that the motor refuses (PlaceSite `BadSite` on the next edge or the HQ) is dropped. This is physical feedback, like `BadPlacement`.
  - (d) A completed own road the person walks along is not detectable today. Accept that; note it as a Phase 3 percept item.
- **Store:** `HeuristicMind.RoadBelief`, a sorted `List<int>` of edge ids. Hash it in `AddTo` (HeuristicMind.cs:389 area) and save it.

**Steps:**
1. `ChooseHqVertex`: keep candidates whose corner is at `topo.CornerDistance` 2 from a remembered own hall's corner, via a middle corner whose two edges are `RoadRules.LandEdge`.
   - Map geometry is allowed, like `VertexAt`.
   - Score: `-150 × (edges not in RoadBelief)`.
   - Also add `2 × (road labour / FoundHqLabourDiv + 6 × FoundHqUnitCost)` to the founding cost at Found.cs:89.
2. `PlanFound`: before walking to the frontier (Found.cs:168), set `path = topo.FindCornerPath(hallCorner, vCorner)`. Take the first edge e of the path not in RoadBelief and `return PlanBuild(RoadDesign, anchor = RoadRules.Midpoint(State, e), ...)`.
   - If every edge is believed built, fall through to today's walk and the hall frame.
3. The `PlanBuild` guard (1104) admits Road when `HqOn`. The radius for Road is 6 around the midpoint (1142). `RuleHolds` gets a Road case: `RoadRules.EdgeAt(State, n) == RoadRules.EdgeAt(State, anchor)`, an interior node.
   - The begun-site branch (1110-1135) already works road sites; contributions get Log and Clay through `PlanWare`.
4. `InDevBelief` adds the corridor of believed own roads (w=2) and the city radius (1.3).

**Fixture test `D25_FoundingFixture`:**
- 12 HqMode 1 adults with Frontier forced on a distance-2 vertex.
- Log, Clay, Sheep and Hay given in the hall bin.
- Within N days: road site, road completed, second road, HQ site, HQ completed.
- This proves reachability, not motivation.

**Behaviour gate:** `AddFound` only fires at `Crowd >= CrowdFound 450` (Found.cs:79).
- 12 adults per hall with 12 sleep spots may never crowd.
- Report the Crowd distribution in WP2. If it never crosses 450, A/B measures "no motive", which is heuristic, not "no materials".
- Do not lower the threshold without a ruling.

## WP2.2 Bootstrapping experiment (D25.9) (Sonnet, about 1.5 h runs)

**Runs:**
- `god-train heuristic --tribes 6 --persons 12 --days 60 --hq 1 --seeds 900001-900020 [--endow-missing 0|1]`.
- 30-day runs first if time is short.
- Check that the founders are adults: HRunResult.Adults should be 72.

**New flag `--endow-missing`:**
- Spec: `HRunSpec.EndowMissing`, parsed at HeuristicRun.cs:1119. Add it to `WorldFrom`, `D18Default` (== 0) and SpecMeta.
- Sim: `D20Tuning.StartEndowMissing` (default 0, omitted from JSON).
- **Sim hook:** `HqRules.StartHalls` (HqRules.cs:80), after the hall is created:
  - Compute the faction's own raw types: `HexTypes.RawOf` over `VertexHexes(hq.Corner)`.
  - For each of {Log, Clay, Sheep, Hay} not produced: `Goods.Produce` into the hall's storage bin, with the UN5 endowment reason (ledger G6).
  - Amount = 2 × BLD-063 L1 + 1 × BLD-001 L1 from the Book, so it follows the costs automatically: 11 Log, 11 Clay, 5 Sheep, 5 Hay, 32 units at most. That fits hall storage 40.
- **Risk:** Sheep lots in a hall bin (a live animal stored). Test it: no death or spoilage, and Withdraw then lead works. If that fails, place the sheep as ground lots at the hall node.
- Per D25.9, A is no endowment and B is endowment by **hex type**. Also report **B-access** (types with no reachable extractor site), as a measurement only.

**Metrics, per faction and seed** (observer only):
- road sites placed, completed and expired, with their progress‰;
- day of the first road and of the second HQ;
- HQ sites placed, completed and expired;
- refusals of Road and Settlement placement by reason (`SitePlaceFailed`);
- the material sources of everything Consumed Built, by lot origin: collected by own faction, collected by another faction then withdrawn or handed over, or endowment;
- endowment units consumed against those left;
- city upgrades;
- foreign-bin takes and exchanges between factions;
- the daily Crowd maximum;
- alive at day 10 and at the end;
- wares collected per type.

**Summary:** factions with ≥1 new HQ by day 30 and by day 60, A against B. Expansion is never guaranteed and is reported honestly.

## WP2.3 Corridor access (geometry; compute with `hq-geometry --d23`, est. here)

**Facts from topology:**
- Each edge from a start corner c borders two of c's own hexes H1 and H2.
- Its far corner m has a third hex H3 not among c's.
- Any second edge m→b borders H3 and one of H1/H2.
- So **2 roads reach exactly 1 new hex**, H3. One road reaches only a radius-2 ball around node m inside H3, minus the reserved vertex ring.
- Two branches (4 roads) reach at most 2 new hexes.
- New hexes beyond H3 open only with the second HQ (b's third hex).

**Estimates** (est.; raw nodes are uniform in a hex of about 430 nodes, 4 per hex; extractor reach 2):
- Own hex at r=6 + 2: about 77 nodes, 18% per node, so **P(some raw node reachable) ≈ 55%**.
- H3 strip after 2 roads (12 steps × depth 4): about 55 nodes, so ≈ **40%**.
- H3 after 1 road: ≈ 15%.
- The chance that H3 is a specific missing type is about 3/18 to 4/18.
- **Prediction for A:** corridors rarely supply a missing raw before the second HQ. Expansion in A depends on exchange or foreign withdrawals, if it happens at all.

**The tool:** extend `DotNet/God.Train/Scenario/HqGeometry.cs` with `--d23`, read-only, per start HQ:
- (a) own types;
- (b) types with a legal extractor site in r=6;
- (c) new types reachable through the corridor after 1 and after 2 roads, for every legal path;
- (d) whether a distance-2 vertex is connectable, and its union of types;
- (e) the minimum roads to cover {Log, Clay, Sheep, Hay};
- (f) a foreign area containing each missing type within 2-3 corners.

**Estimate:** 1 h (Sonnet). D23_DESIGN §6 has the spec.

---------------------------------------------------------------------------------------------------------

## WP3 D24 time budget (Opus note → Sonnet, about 1.5 h)

**Sources that exist:**
- **State, read each tick:** best. It is complete, deterministic and independent of the recording level.
  - `UnifiedNpc.ActionKind`, `ActionTicksLeft`, `ActionTarget` and `LastResult` (Records.cs:158-162).
  - `ActionRow` / `ActionCat` / `ActionTotal` (UnifiedState.UN2.cs:12-21): the row gives the effect kinds.
  - `Npc.Action.Asleep`.
  - The heuristic mind's `Goal` / `StackGoal` (HeuristicMind.cs:243, 269; HGoal enum at 149).
- **Events:**
  - `InteractionStarted` (Ticks) and `InteractionCompleted` (Status, Effect, Tool) (UnifiedEvents.UN3b.cs:45-72);
  - `ControlApplied`, `ControlFailed`, `ActionInterrupted` (TicksDone) (UnifiedEvents.UN2.cs:19-50; check whether the "Full recording" flag suppresses them in headless runs);
  - `NeedRelieved` (channel, amount, source), RawCollected, Deposited, Ate, WaterUsed, ForageCollected, SitePlaced/Completed, LabourContributed.
- **Existing consumers:**
  - `HeuristicRun.Act()` (HeuristicRun.cs:352): per-person activity counts per window, counting events rather than ticks;
  - `EvidenceObserver` (God.Train/Heuristic/EvidenceObserver.cs);
  - `TraceExporter` (God.Train/Trace/TraceExporter.cs:151-199).
- None of them gives ticks per category. **A new `TimeBudgetObserver` (runner side)** is needed. It reads state after each step, in NPC id order, with integer counters and no sim change.

**Classification, one category per NPC-tick** (priority order, so no double counting):
1. Asleep (or Prim Sleep) → **sleep**.
2. A Use in progress → the first effect kind of its row:
   - Eat, Drink, WaterUse, Forage of a food ware → **food and water**;
   - NeedRelief / Occupy awake / wash / relieve / play → **other needs**. Occupy relieves several channels; it is counted once.
   - Feed of another person, care, company → **childcare and social**;
   - CollectRaw, Herd, Forage of a non-food ware → **extraction**;
   - RecipeWork, lay-out, Install → **manufacturing**;
   - PlaceSite, Contribute, Labour → **construction**;
   - HandOver, offer or accept gestures → **exchange**;
   - Deposit / Take → the current Goal (Collect→extraction, Make→manufacturing, Build/Found/Upgrade→construction, StockFood→food, else travel).
3. Step or Turn → **travel**, tagged with its Goal. Explore with no target, and site searching (the `SiteSearch` counter rising) → **failed and searching**.
4. Retroactive: ticks of an action ending with `LastResult != Accepted`, and the travel of a goal episode that ended without success (frame failed, give-up, refusal at the target) → **failed and searching**.
   - Keep a per-NPC buffer for each goal episode.
   - Also record detour travel: path ticks minus `Distance × StepTicks` beyond 1.5×.
5. Wait, None or idle → **waiting and discretionary**.

**Invariant test:** the categories sum to the NPC's living ticks each day. Also: the hash with the observer equals the hash without it (as D19Tests:54).

**Per-need table** (`god-train time-budget --needs`, static; no stepping beyond a 1-tick world). For the 12 channels:
- rate per day (`UN1.NeedRatesPerDay` for the extensions, Needs.cs:97 × `NeedMul`; core channels from their tuning);
- the asleep permille;
- age and personality modifiers (NeedMul range);
- activity and environment modifiers (night cold, haul);
- basic reliefs: catalogue rows with NeedRelief on the channel and no made-object or building prerequisite;
- advanced reliefs;
- relief per use (Amount ‰), duration (row Ticks), relief per tick;
- typical travel: the median distance to the nearest source, from the run.

**10-day primitive baseline:**
- `god-train time-budget --tribes 1 --persons 12 --days 10 --seeds 900001-900020 --know-every 1000000 --know-what both`. No initial recipes or designs, which makes it primitive. The start hall remains: say so.
- **Physical:** per need, `uses/day = rate/day ÷ relief per use` with the best basic row, and `ticks = uses × (row ticks + 2 × median source distance × StepTicks / uses per trip)`.
  - Multi-channel actions (occupy, sleep) are counted once: credit their side reliefs before sizing the other needs.
- **Actual:** the observer categories.
- **Waste:** failed and searching, plus failed-episode travel, plus detours.
- **Per-need state:** ticks at critical pressure (≥ 800) per person, preventable deaths by cause, and vulnerable individuals named (children, the old, low NeedMul margin).
- **Output:** JSON plus a markdown table into `docs/unification/experiments/D24_BASELINE.md`. Compare with the D24.3 85% target and the D25.18 10-20% discretionary.
- **Estimates:** observer 60 min, needs table 30 min, physical model 30 min, runs 20 min.

---------------------------------------------------------------------------------------------------------

## H1_H2_H3 (HeuristicBrainTests.cs:51): likely causes of the regression, from code only

The test runs seed 500001, 1 tribe × 12, 3 days, with the default `HqRadius` (now 6). It asserts `Collected.Count >= 2` (raw **types**), `SitesCompleted >= 1`, and more. The causes below are ranked.

1. **r=6 leaves few raw nodes within extractor reach** → *no legal site* (geography).
   - A shelter is `Terrain` of its hex (or Coast), inside `InArea` r=6 (Sites.cs:84), off neighbours of buildings, and within CollectRadius 2 of a raw node (Capabilities.cs:30).
   - The reachable zone is a 120° wedge of radius 8 per own hex, about 18% of the hex: est. 55% of hexes have any reachable raw node, against about 85-90% at r=10.
   - D20 at r=6 measured dev extractors per hex =0 on 29% of hexes.
   - The brain filters the same way: `NearOwnArea(x.Node, d.Radius)` (HeuristicPolicy.cs:1145) with HqR = 6.
2. **Legal nodes in the wedge are consumed** (hall ring, forage, water, raw nodes on nodes, the reserved vertex ring) → *no legal site*.
3. **Rolled stock:** a reachable hex whose number does not come up in 3 days has stock 0 (raw nodes start at 0, World.cs:203).
   - The result is `NotEnough` → *materials inaccessible* (economy). It is not new, but r=6 removes the alternatives.
4. **Brain search budget and memo** (`SiteMissFresh`, `SearchBudget`, HeuristicPolicy.cs:1150-1175) give up after misses in a smaller area → *heuristic*, if a legal site existed.
5. **Not causes in this run:**
   - HQ costs (the start hall is put down, and founding needs Crowd 450);
   - road speed and corridors (no roads exist);
   - catalogue rows (all late-frozen).

**Diagnostic for the lead, after the suite (read-only tools, then 2 runs):**
- `god-train hq-geometry --seeds 500001 --radii 6,10`: per start HQ, extractor sites per adjoining hex at r=6 against r=10. Check that faction 0's start HQ is the one used in the 1-tribe run.
- Run the test spec twice (seed 500001, 3 days) with `HRunSpec.HqRadius = 0` and with `10`. Compare:
  - `CompletedByDesign`;
  - `Collected` by ware;
  - the `Findings` "no remembered node satisfies its placement rule";
  - CollectRaw refusals by status (Blocked = no shelter, NotEnough = empty stock).
- **Classify:**
  - fewer than 2 reachable raw types at r=6 → **no legal site**;
  - shelters for 2 or more types completed but collection refused `NotEnough` → **materials inaccessible**;
  - legal sites for 2 or more types but no shelter placed (search give-ups) → **heuristic**.
- **Under D25.5:** do not raise the radius in the test. Either keep `HqRadius = 10` as a recorded test condition (the Slice 1 precedent), or split the test:
  - a mechanical test on a seed or vertex with ≥2 reachable types;
  - an explicitly open behavioural gate at r=6.

---------------------------------------------------------------------------------------------------------

## Pins and legacy

| Change | Unified default `506b6c17` | `--hq 0` `79dd4f3e` | OldDefault `df82536c` | Legacy (F1/M5, Demog*) |
|---|---|---|---|---|
| Costs (1.1) | may move (founding cost score) | holds (Settlement placement Disabled) | holds | untouched |
| Speed removal (1.2) | holds (no roads) | holds | holds | untouched |
| City (1.3) | moves (upgrade candidate) | holds **only with** LateRow + UpgradeStatus + Make.cs guard | same | untouched |
| Roll (1.4) | moves if start HQs share a hex | holds (gated) | holds | DiceSystem untouched |
| BLD-062 (1.5) | holds | holds | holds | n/a |
| Expiry (1.6) | moves if a site expires in 2 days (unlikely) | holds | holds | untouched |

- **Re-pin once:** D18Tests.cs:25. D19ScenarioTests:28 and D19Tests:54 reference it.
- **Record in D20_HQ.md:** CatalogueHash 3778cd88 → new.

## Risks

- Hall L2 in `--hq 0`: any path that reads `Levels.Count` or `UpgradeRow` for the hall. Grep `UpgradeRow`, `Levels.Count` and `PlaceSite` B ≥ 2 before running D20_Hq0.
- `AllowanceGranted.Weight`: if events feed a pinned table (Warehouse or EventMapping, UN6Golden), add nothing; derive in the observer.
- Sheep: a Sheep in a hall bin (the endowment), and dropped site bins with sheep (expiry).
- Scenario cities placed with `SetLevel`, not by labour: allowed as builder state (as for halls), but they must pass the same legality check.
- WP2 may show 0 founding for reasons of motive (Crowd), not mechanics. The fixture test separates the two.
- NpcLayer road animation (1.2).

## Estimates

| Item | Time |
|---|---|
| WP1.1 costs | 20 min |
| WP1.2 speed removal | 15 min |
| WP1.3 city | 50 min |
| WP1.4 roll | 60 min |
| WP1.5 BLD-062 | 15 min |
| WP1.6 expiry | 25 min |
| WP1.7 scenario cities | 45 min |
| WP1.7 scenario-check run | 20 min |
| WP1 tests, pins, docs | 30 min |
| **WP1 total** | **about 4.7 h** (cut 1.6 rule, then 1.5) |
| WP2.1 road step | 2 h |
| WP2.2 flag and observer | 45 min |
| WP2.2 runs | 1 h |
| WP2.3 geometry tool | 1 h |
| WP3 | about 2.3 h |
