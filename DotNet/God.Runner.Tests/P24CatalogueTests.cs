using System.Collections.Generic;
using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Learning;
using God.Sim.Population;
using God.Sim.Unified;
using God.Train.Scenario;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;
using Cat = God.Sim.Unified.Catalogue;
using TargetKind = God.Sim.Unified.TargetKind;
using UBuilding = God.Sim.Unified.Building;

namespace God.Runner.Tests
{
    /// <summary>
    /// P2-4 / QW-B/C catalogue rows (design docs/unification/catalogue/P2_TIERS_DESIGN.md 3.3, 6): tools with catalogue targets, the
    /// iron and gold chain, metal tools, weapons and armour. Per-row mechanics are the generic CatalogueMechanicsTests cases (recipes,
    /// strike and equip rows, every tool multiplier entry); here: the recorded benefit of every tool (labour ticks saved per use against
    /// its acquisition cost, D24-c / D25.19), the combat values, wear of a made tool on a generated tool row, the ore mines, and the
    /// developed-scenario placement of the new buildings (D22.6). Scripted fixture mechanics; no brain is involved.
    /// </summary>
    [Parallelizable(ParallelScope.None)]
    public class P24CatalogueTests
    {
        const ushort Forge = 2061, Smelting = 2021, MetalWorkshop = 2017, HelmSmithy = 2035, IronMine = 2043, GoldMine = 2041;

        // ---------------------------------------------------------------- cost model (labour ticks; travel and operating food excluded)

        /// <summary>
        /// The acquisition cost of one unit of a ware in labour ticks: a collected raw costs its empty-hand collect row's ticks, a forage
        /// its forage row's ticks, a made good the cheapest recipe's labour plus its inputs' costs, divided by the units it yields. Travel,
        /// transport, operating food and construction of the stations are excluded (recorded as such).
        /// </summary>
        static int Cost(Ware w, Dictionary<Ware, int> memo, HashSet<Ware> open)
        {
            if (memo.TryGetValue(w, out int c)) return c;
            if (!open.Add(w)) return int.MaxValue / 4;
            int best = int.MaxValue / 4;
            var o = InteractionBook.Default.OfWare(w);
            if (o != null)
                foreach (var r in Cat.Objects.SelectMany(x => x.Interactions))
                    if (r.Source == SourceReq.EmptyHand && r.Effects.Count > 0 && (r.Effects[0].Kind == EffectKind.CollectRaw || r.Effects[0].Kind == EffectKind.Forage) && r.Effects[0].A == (short)w)
                        best = System.Math.Min(best, r.Ticks / System.Math.Max(1, (int)r.Effects[0].B));
            foreach (var r in Cat.Recipes)
            {
                var outQ = r.Outputs.FirstOrDefault(q => q.Ware == w);
                if (outQ.Count <= 0) continue;
                long sum = r.LabourTicks;
                foreach (var q in r.Inputs) sum += (long)q.Count * Cost(q.Ware, memo, open);
                best = (int)System.Math.Min(best, sum / outQ.Count);
            }
            open.Remove(w);
            memo[w] = best;
            return best;
        }

        [Test]
        public void ToolBenefit_TicksSavedPerUse_AgainstAcquisitionCost_PaysBackWithinItsUses()
        {
            var memo = new Dictionary<Ware, int>(); var book = InteractionBook.Default;
            var lines = new List<string>();
            int checkedTools = 0;
            foreach (var o in Cat.Objects.Where(x => x.ToolMultiplier.Count > 0))
            {
                int cost = Cost(o.Ware, memo, new HashSet<Ware>());
                var rows = Cat.Objects.SelectMany(x => x.Interactions).Concat(Cat.Buildings.SelectMany(x => x.Interactions)).Where(r => r.Source == SourceReq.Tool && r.SourceArg == o.CatId).ToList();
                int minSave = int.MaxValue, maxSave = 0, uses = 0;
                foreach (var r in rows)
                {
                    bool recipeRow = r.Ticks == 0 && r.Effects.Count > 0 && r.Effects[0].Kind == EffectKind.RecipeWork;
                    var recipes = recipeRow ? Cat.Building(r.TargetCat).Recipes.Select(x => (x.Id, x.LabourTicks)).ToList() : new List<(ushort, int)> { (0, r.Ticks) };
                    foreach (var (rid, b) in recipes)
                    {
                        int with = Resolver.ToolTicks(book, r, o.Ware, 1, r.TargetCat, rid, b);
                        if (with >= b) continue; // not a target of this tool (another recipe of the station)
                        minSave = System.Math.Min(minSave, b - with); maxSave = System.Math.Max(maxSave, b - with); uses++;
                    }
                }
                if (uses == 0) continue; // a strike-only object
                Assert.Greater(minSave, 0, CatId.Code(o.CatId));
                int payback = (cost + minSave - 1) / minSave;
                string life = o.Uses > 0 ? (o.Uses * (long)minSave - cost) + " ticks net over " + o.Uses + " uses (at the smallest saving)" : "no wear (0 uses): unbounded";
                lines.Add(CatId.Code(o.CatId) + " " + o.Ware + ": cost " + cost + " ticks; saves " + minSave + "-" + maxSave + " ticks per use on " + uses + " row/recipe targets; payback " + payback + " uses; " + life);
                if (o.Uses > 0) Assert.Less(payback, o.Uses, CatId.Code(o.CatId) + ": pays back within its uses (positive return, D24-c)");
                checkedTools++;
            }
            foreach (var l in lines) TestContext.WriteLine(l);
            Assert.GreaterOrEqual(checkedTools, 13, "stone tools + P2-4 + QW-C tools");
        }

        [Test]
        public void CombatValues_WeaponsOffensive_ArmourDefensive_Recorded()
        {
            var book = InteractionBook.Default; int dmg = new SimTuning().Unification.UN8.DamagePerAttack;
            foreach (var o in Cat.Objects)
            {
                bool arm = o.Interactions.Any(r => r.TargetKind == TargetKind.Self && r.Effects.Count > 0 && r.Effects[0].Kind == EffectKind.Equip);
                if (!arm && o.StrikeAttack == 0) continue;
                var slot = EquipHandler.SlotOf(book, o.Ware);
                if (arm && o.Defence > 0) Assert.AreEqual(WornSlot.Defensive, slot, CatId.Code(o.CatId));
                if (arm && o.Defence == 0 && o.StrikeAttack > 0) Assert.AreEqual(WornSlot.Offensive, slot, CatId.Code(o.CatId));
                var strike = o.Interactions.FirstOrDefault(r => r.Effects.Count > 0 && r.Effects[0].Kind == EffectKind.Strike);
                if (strike != null) Assert.AreEqual(o.StrikeAttack, strike.Effects[0].A, CatId.Code(o.CatId) + ": the strike row uses the object's attack");
                int blows = o.StrikeAttack > 0 ? (1000000 + o.StrikeAttack * dmg - 1) / (o.StrikeAttack * dmg) : 0;
                TestContext.WriteLine(CatId.Code(o.CatId) + " " + o.Ware + ": " + (arm ? slot.ToString().ToLowerInvariant() + " slot" : "held only") + ", attack " + o.StrikeAttack
                    + (strike != null ? " reach " + strike.Reach + " (" + strike.Ticks + " ticks)" : "") + (blows > 0 ? ", " + blows + " blows fell an unarmoured body" : "")
                    + (o.Defence > 0 ? ", defence " + o.Defence + " (a sword blow lands " + System.Math.Max(1, Cat.Object(1076).StrikeAttack - o.Defence) + ")" : ""));
            }
            Assert.AreEqual(5, Cat.Object(1076).StrikeAttack, "sword");
            Assert.AreEqual(WornSlot.Offensive, EquipHandler.SlotOf(book, Cat.Object(1076).Ware));
            Assert.AreEqual(WornSlot.Defensive, EquipHandler.SlotOf(book, Cat.Object(1037).Ware), "warhelm");
        }

        // ---------------------------------------------------------------- a made tool on its generated row, and its wear

        [Test]
        public void MadeHammer_ShortensSiteLabour_OnItsGeneratedRow_AndWears()
        {
            var f = PrimitiveFixture.Create(61, 2, t => { t.Population.CarryWeight = 40; t.Unification.UN5.CarryStrength = 40; t.Unification.UN5.PracticeGain = 0; });
            Rest(f);
            int v = -1; for (int x = 0; x < f.Grid.Count; x++) if (Interior(f, x, 3) && Motor.Passable(f.S, x)) { v = x; break; }
            var ws = Build(f, MetalWorkshop, v);
            var a = f.Person(0);
            SendAway(f, v, a); f.Place(a, f.Grid.Neighbour(v, 0)); f.U.Index.MarkDirty();
            var hammerDef = Cat.Object(1018);
            GiveBin(f, Workstations.InputBin(ws), Cat.Object(1021).Ware, 1); GiveBin(f, Workstations.InputBin(ws), Ware.Log, 1);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, ws.Id), 0, 3, 1018), "make a hammer (recipe 1018, selected by id)");
            var bin = Goods.BinById(f.S.Population, Workstations.OutputBin(ws));
            var made = bin.Lots.First(l => !l.Empty && l.Ware == hammerDef.Ware);
            Assert.AreEqual(hammerDef.Uses, made.Uses, "a made hammer lasts its uses");
            Assert.IsTrue(Goods.Move(f.S, null, Holder.Bin(bin.Id), made.Id, 1, Holder.Carry(a.Id), MoveReason.Withdraw, a.Id).Ok, "the made hammer into the hand (fixture move)");
            int lot = CarryLot(a, hammerDef.Ware);
            Assert.Greater(lot, 0);
            // a carpenter site: the hammer's generated labour row (Source Tool) halves each labour use
            var site = Sites.Place(f.S, null, a.Id, 2055, At(f, v, 3, a.Node), 0, ControlOrigin.Fixture);
            Assert.IsNotNull(site, "a carpenter site");
            f.U.Index.Reset();
            f.Place(a, StandNear(f, site.Node));
            var c = f.C(Prim.Use, a, T(TargetKind.Site, site.Id), lot, 1);
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(c), "labour with the hammer in hand");
            Assert.AreEqual(30 * 500 / 1000, f.Rec(a).ActionTicksLeft, "labour 30 x 0.5");
            Run(f, a, false);
            Assert.AreEqual(hammerDef.Uses - 1, a.Carry.First(l => l.Id == lot).Uses, "one use worn");
            Assert.IsEmpty(Bad(f));
        }

        static int StandNear(PrimitiveFixture f, int node)
        {
            var g = f.Grid;
            for (int d = 0; d < 6; d++) { int w = g.Neighbour(node, d); if (w >= 0 && g.IsLand(w) && Motor.Passable(f.S, w)) return w; }
            Assert.Fail("no place next to " + node); return -1;
        }

        // ---------------------------------------------------------------- the ore mines (P2-1 mechanic, QW-B rows)

        static PrimitiveFixture WorldWith(ushort design)
        {
            for (ulong seed = 61; seed < 120; seed++)
            {
                var f = PrimitiveFixture.Create(seed, 2, t => { t.Population.CarryWeight = 40; t.Unification.UN5.CarryStrength = 40; });
                if (f.U.RawNodes.Any(r => r.Kind != 0 && r.Design == design)) { Rest(f); return f; }
            }
            Assert.Fail("no seed with a deposit of " + CatId.Code(design)); return null;
        }

        [TestCase(IronMine), TestCase(GoldMine)]
        public void OreMine_OnMountain_CollectsOre_FoodEatenByTheCollector(ushort mine)
        {
            var def = Cat.Building(mine);
            Assert.IsNotNull(def.Deposit, "a deposit design");
            Assert.AreEqual(DepositKind.Finite, def.Deposit.Kind);
            var f = WorldWith(mine); var g = f.Grid;
            var dep = f.U.RawNodes.Where(r => r.Kind != 0 && r.Design == mine).OrderBy(r => r.Id).First();
            Assert.AreEqual(HexType.Mountain, f.U.HexKinds[dep.Hex], "on mountain");
            int at = -1;
            for (int n = 0; n < g.Count && at < 0; n++)
                if (n != dep.Node && g.Distance(n, dep.Node) <= 2 && g.IsLand(n) && Motor.Passable(f.S, n) && !f.U.Index.Any(f.S, n, SpatialKind.RawNode | SpatialKind.ForagePlace | SpatialKind.Building)) at = n;
            Assert.GreaterOrEqual(at, 0);
            var b = Build(f, mine, at);
            var a = f.Person(0);
            int stand = -1; for (int d = 0; d < 6 && stand < 0; d++) { int w = g.Neighbour(dep.Node, d); if (w >= 0 && w != at && g.IsLand(w) && Motor.Passable(f.S, w)) stand = w; }
            SendAway(f, dep.Node, a); f.Place(a, stand); f.U.Index.MarkDirty();
            Assert.AreEqual(MotorStatus.NotEnough, f.Submit(f.C(Prim.Use, a, T(TargetKind.RawNode, dep.Id), 0, 1)), "no food in the mine's store: refused");
            GiveBin(f, b.Storage, Ware.Mushroom, 1);
            a.Drives[Drive.Hunger] = 500000;
            int ore0 = CarryCount(a, def.Deposit.Ware), stock0 = dep.Stock;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.RawNode, dep.Id), 0, 1), "collect " + def.Deposit.Ware);
            Assert.AreEqual(ore0 + 1, CarryCount(a, def.Deposit.Ware));
            Assert.AreEqual(stock0 - 1, dep.Stock, "a finite deposit gives up one unit");
            Assert.AreEqual(0, BinCount(f, b.Storage, Ware.Mushroom), "one food unit eaten (one per " + def.Deposit.FoodPerUnits + " units)");
            Assert.Less(a.Drives[Drive.Hunger], 500000, "by the collector");
            Assert.IsEmpty(Bad(f));
        }

        // ---------------------------------------------------------------- developed scenario (D22.6)

        [Test]
        public void Scenario_MetalBuildingsAndOreMines_PlacedInsideAnHqArea_Completed()
        {
            var metal = new HashSet<ushort>(); var mines = new HashSet<ushort>();
            foreach (long seed in new long[] { 900001, 900002, 900003 })
            {
                var rep = ScenarioCheck.Build(seed, ScenarioSpec.Parse("dev:3,deposits:1,metal:1"), 12, out var s);
                Assert.IsTrue(rep.AllLegal, string.Join("; ", rep.Problems));
                foreach (var (fac, cat, node, id) in rep.MetalBuildings.Concat(rep.DepositBuildings))
                {
                    var b = Buildings.ById(s.Unification, id);
                    Assert.IsNotNull(b, CatId.Code(cat) + " exists");
                    Assert.AreEqual(cat, b.Cat); Assert.AreEqual(1, b.Level, "completed at level 1");
                    Assert.IsFalse(s.Unification.Sites.Any(x => x.Node == node), "a building, not a site");
                    Assert.IsTrue(HqRules.InArea(s, fac, node), CatId.Code(cat) + " inside the faction's completed HQ area");
                    if (Cat.Building(cat).Placement != PlacementRule.InSettlement) Assert.IsTrue(World.RuleFits(s, Cat.Building(cat), node), "its terrain rule"); // a settlement station: the HQ area check above
                    if (rep.MetalBuildings.Any(m => m.id == id)) metal.Add(cat); else mines.Add(cat);
                }
                Assert.AreEqual(3 * ScenarioBuilder.MetalDesigns.Length, rep.MetalBuildings.Count, "every metal design in every developed faction");
                TestContext.WriteLine("seed " + seed + ": " + rep.MetalBuildings.Count + " metal buildings, " + rep.DepositBuildings.Count + " deposit buildings; missing: " + string.Join(", ", rep.DepositMissing));
                Assert.IsEmpty(ScenarioCheck.Build(seed, ScenarioSpec.Parse("dev:3"), 12, out _).MetalBuildings, "off by default");
            }
            CollectionAssert.AreEquivalent(ScenarioBuilder.MetalDesigns, metal.ToArray());
            CollectionAssert.IsSubsetOf(new[] { IronMine, GoldMine }, mines.ToArray(), "the ore mines placed in some developed area");
        }
    }
}
