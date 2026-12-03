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
    /// P2-1 (owner D22.3, D25.14; design docs/unification/catalogue/P2_TIERS_DESIGN.md 2.1-2.3): the generic secondary-deposit mechanic
    /// and its rows. A deposit is a raw node outside the dice books (Kind 1 regenerating, 2 finite) generated on its catalogue terrain;
    /// only its own collection design extracts it; extraction is labour (the collect row's ticks) plus physically accounted operating
    /// food from the collector's store, eaten by the collecting person (OQ-1 default). Scripted fixture mechanics; no brain is involved.
    /// </summary>
    [Parallelizable(ParallelScope.None)]
    public class P21DepositTests
    {
        const ushort ReedYard = 2019, CoalMine = 2040, GraniteMine = 2042, GoldMine = 2041, IronMine = 2043, SeedPlot = 2064, CopperMine = 2060, TinMine = 2065, CattleFarm = 2032, Stonecutter = 2006, Hearth = 2054;

        static PrimitiveFixture Fx(ulong seed = 61, bool deposits = true) =>
            PrimitiveFixture.Create(seed, 2, t =>
            {
                t.Population.CarryWeight = 40; t.Unification.UN5.CarryStrength = 40;
                if (!deposits) t.Unification.P21.Deposits = 0;
            });

        static List<RawNode> Deposits(PrimitiveFixture f, ushort design) => f.U.RawNodes.Where(r => r.Kind != 0 && r.Design == design).OrderBy(r => r.Id).ToList();

        static PrimitiveFixture WorldWith(params ushort[] designs)
        {
            for (ulong seed = 61; seed < 90; seed++)
            {
                var f = Fx(seed);
                if (designs.All(d => Deposits(f, d).Count > 0)) { Rest(f); return f; }
            }
            Assert.Fail("no seed with deposits of " + string.Join(", ", designs.Select(d => CatId.Code(d))));
            return null;
        }

        /// <summary>A free land node within <paramref name="radius"/> of <paramref name="raw"/> where <paramref name="cat"/> may stand
        /// (its placement rule and the occupancy rule, no faction area: HqMode 0), with a passable place to stand next to the raw node.</summary>
        static int SiteNear(PrimitiveFixture f, ushort cat, RawNode raw, int radius, out int stand)
        {
            var g = f.Grid; var def = Cat.Building(cat);
            stand = -1;
            for (int n = 0; n < g.Count; n++)
            {
                if (g.Distance(n, raw.Node) > radius || n == raw.Node) continue;
                if (!World.RuleFits(f.S, def, n) || Sites.SiteStatus(f.S, cat, n) != MotorStatus.Accepted) continue;
                for (int d = 0; d < 6; d++)
                {
                    int w = g.Neighbour(raw.Node, d);
                    if (w >= 0 && w != n && g.IsLand(w) && Motor.Passable(f.S, w) && g.Distance(w, n) > 0) { stand = w; return n; }
                }
            }
            return -1;
        }

        /// <summary>A land node within 2 of <paramref name="node"/> with nothing on it (any terrain: the gate does not read terrain).</summary>
        static int AnyNear(PrimitiveFixture f, int node)
        {
            var g = f.Grid;
            for (int n = 0; n < g.Count; n++)
                if (n != node && g.Distance(n, node) <= 2 && g.IsLand(n) && Motor.Passable(f.S, n) && !f.U.Index.Any(f.S, n, SpatialKind.RawNode | SpatialKind.ForagePlace | SpatialKind.Building)) return n;
            Assert.Fail("no node near " + node); return -1;
        }

        static int StandBy(PrimitiveFixture f, int node, int avoid)
        {
            var g = f.Grid;
            for (int d = 0; d < 6; d++) { int w = g.Neighbour(node, d); if (w >= 0 && w != avoid && g.IsLand(w) && Motor.Passable(f.S, w)) return w; }
            Assert.Fail("no place to stand next to " + node); return -1;
        }

        // ---------------------------------------------------------------- 1. generation

        [Test]
        public void Deposits_Generated_OnTheirTerrainOnly_AfterThePrimaryNodes()
        {
            var f = Fx(61); var s = f.S; var g = f.Grid;
            var designs = Cat.Buildings.Where(b => b.Deposit != null).Select(b => b.CatId).ToList();
            CollectionAssert.AreEquivalent(new[] { ReedYard, CoalMine, GoldMine, GraniteMine, IronMine, SeedPlot, CopperMine, TinMine, CattleFarm }, designs, "P2-1/QW-A deposit designs; QW-B: + the gold and iron mines; P2-3: + the seed plot (wild field seed); D27 batch A: + the copper and tin mines; batch B: + the cattle farm (wild herd on pasture)");
            int lastPrimary = f.U.RawNodes.Where(r => r.Kind == 0).Max(r => r.Id);
            Assert.Greater(Deposits(f, ReedYard).Count, 0, "reed on wetland");
            foreach (var r in f.U.RawNodes.Where(r => r.Kind != 0))
            {
                var d = Cat.Building(r.Design).Deposit;
                Assert.IsNotNull(d, "deposit " + r.Id);
                Assert.AreEqual((int)d.Kind, (int)r.Kind);
                Assert.AreEqual((short)d.Ware, r.Ware);
                Assert.AreEqual((int)d.Terrain, (int)s.Board.TerrainAt(g.HexOf(r.Node)), "deposit " + r.Id + " on its terrain");
                Assert.AreEqual(r.Hex, g.HexOf(r.Node));
                Assert.Greater(r.Id, lastPrimary, "deposit ids follow every primary node");
                Assert.AreEqual(d.Kind == DepositKind.Finite ? d.Cap : d.Start, r.Stock, "start stock");
                Assert.AreEqual(r.Stock, r.SuppliedEver);
            }
            foreach (var r in Deposits(f, ReedYard)) Assert.AreEqual(HexType.Wetland, f.U.HexKinds[r.Hex], "reed only on wetland");
            foreach (var r in Deposits(f, SeedPlot)) Assert.AreEqual(HexType.Fields, f.U.HexKinds[r.Hex], "wild field seed only on fields (P2-3)");
            foreach (var r in f.U.RawNodes.Where(r => r.Kind != 0 && r.Design != ReedYard && r.Design != SeedPlot && r.Design != CattleFarm)) Assert.AreEqual(HexType.Mountain, f.U.HexKinds[r.Hex], "mines only on mountain");
            // no two raw nodes, primary or deposit, on one node; none on a forage place
            Assert.AreEqual(f.U.RawNodes.Count, f.U.RawNodes.Select(r => r.Node).Distinct().Count());
            foreach (var r in f.U.RawNodes) Assert.IsNull(World.ForageAt(f.U, r.Node));
            // deposits off: the world before P2-1, byte for byte (primary nodes, books, water, forage)
            var off = Fx(61, deposits: false);
            Assert.IsFalse(off.U.RawNodes.Any(r => r.Kind != 0));
            Assert.AreEqual(Hash(off.U, false), Hash(f.U, false), "every primary node, hex book, water point and forage place unchanged");
            Assert.IsEmpty(Bad(f)); Assert.IsEmpty(Bad(off));
        }

        static ulong Hash(UnifiedState u, bool deposits)
        {
            var h = new StateHasher();
            foreach (var x in u.RawNodes) if (deposits || x.Kind == 0) x.AddTo(ref h);
            foreach (var x in u.Supply) x.AddTo(ref h);
            foreach (var x in u.WaterPoints) x.AddTo(ref h);
            foreach (var x in u.ForagePlaces) x.AddTo(ref h);
            return h.Value;
        }

        [Test]
        public void Deposits_Determinism_SameSeedSameWorld_OtherSeedOtherPlacement()
        {
            var a = Fx(61); var b = Fx(61); var c = Fx(62);
            Assert.AreEqual(Hash(a.U, true), Hash(b.U, true));
            Assert.AreEqual(a.Hash(), b.Hash());
            var pa = a.U.RawNodes.Where(r => r.Kind != 0).Select(r => r.Node).ToList();
            var pc = c.U.RawNodes.Where(r => r.Kind != 0).Select(r => r.Node).ToList();
            CollectionAssert.AreNotEqual(pa, pc, "another seed places its deposits elsewhere");
        }

        // ---------------------------------------------------------------- 2. the reed yard on wetland: built, fed, collecting

        [Test]
        public void ReedYard_OnWetlandOnly_PlacedBuilt_CollectsReed_FoodEatenByTheCollector()
        {
            var f = WorldWith(ReedYard); var s = f.S; var g = f.Grid;
            var def = Cat.Building(ReedYard);
            Assert.AreEqual(PlacementRule.Terrain, def.Placement); Assert.AreEqual((byte)Terrain.Hills, def.PlacementArg, "wetland (stored Hills)");
            Assert.IsTrue(Sites.IsRawCollector(def));
            Assert.AreEqual(0, def.Recipes.Count, "the interim 1 hay -> 2 reed recipe is gone");
            // the terrain rule: a forest node never takes a reed yard
            int forest = Enumerable.Range(0, g.Count).First(n => g.IsLand(n) && g.HexOf(n) >= 0 && s.Board.TerrainAt(g.HexOf(n)) == Terrain.Forest);
            Assert.IsFalse(World.RuleFits(s, def, forest));
            Assert.AreEqual(MotorStatus.BadSite, Sites.SiteStatus(s, ReedYard, forest));

            RawNode raw = null; int site = -1, stand = -1;
            foreach (var r in Deposits(f, ReedYard)) { site = SiteNear(f, ReedYard, r, def.Levels[0].CollectRadius, out stand); if (site >= 0) { raw = r; break; } }
            Assert.IsNotNull(raw, "a legal reed-yard node within reach of a reed deposit");
            var a = f.Person(0);
            SendAway(f, site, a);
            // place, contribute, labour through the motor until complete (D22.6 construction)
            Knowledge.Learn(f.Rec(a).Brain, KnowledgeKind.Design, CatId.Row(ReedYard));
            f.Place(a, StandBy(f, site, raw.Node));
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Placement, site), design: ReedYard), "place the reed yard");
            var x = f.U.Sites.Single(q => q.Design == ReedYard && q.Node == site);
            foreach (var m in def.Levels[0].Materials)
                for (int k = 0; k < m.Count; k++) { Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Site, x.Id), src: Give(f, a, m.Ware, 1)), "contribute " + m.Ware); }
            int uses = 0;
            while (f.U.Sites.Any(q => q.Id == x.Id)) { Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Site, x.Id))); Assert.Less(++uses, 100); }
            var yard = f.U.Buildings.Single(b => b.Cat == ReedYard && b.Node == site);
            Assert.AreNotEqual(0, yard.Storage, "the yard has a store");

            // no food in the store: the deposit refuses (operating food, D25.14)
            Rest(f); f.Place(a, stand);
            var target = T(TargetKind.RawNode, raw.Id);
            Assert.AreEqual(MotorStatus.NotEnough, f.Submit(f.C(Prim.Use, a, target)), "no operating food, no extraction");
            int food = GiveBin(f, yard.Storage, Ware.Mushroom, 2);
            var dep = def.Deposit;
            long supply0 = f.U.Supply.Sum(q => q.CollectedEver);
            for (int k = 1; k <= dep.FoodPerUnits + 1; k++)
            {
                Rest(f); a.Drives[Drive.Hunger] = 500000; f.Place(a, stand);
                int from = f.Events.Count;
                Assert.AreEqual(MotorStatus.Accepted, Use(f, a, target), "collect reed " + k);
                Assert.AreEqual(k, CarryCount(a, Ware.Reed));
                bool ate = k == 1 || k == dep.FoodPerUnits + 1; // one food unit pays for FoodPerUnits units
                Assert.AreEqual(ate ? 1 : 0, f.Events.Skip(from).OfType<NeedRelieved>().Count(e => e.Actor == a.Id && e.Channel == NeedChannel.Hunger), "collect " + k + ": the collector eats " + (ate ? "one unit" : "nothing"));
                Assert.IsEmpty(Bad(f), "invariants after collect " + k);
            }
            Assert.AreEqual(0, BinCount(f, yard.Storage, Ware.Mushroom), "two food units eaten for five reed");
            Assert.AreEqual(2, s.Population.Ledger.ConsumedBy(ConsumeReason.Eaten, Ware.Mushroom), "the ledger books the operating food as eaten");
            Assert.AreEqual(5, raw.TakenEver, "five units taken (the deposit regrows meanwhile)");
            Assert.AreEqual(raw.SuppliedEver, raw.Stock + raw.TakenEver, "Geo-6");
            Assert.AreEqual(supply0, f.U.Supply.Sum(q => q.CollectedEver), "the dice books never see a deposit");
            // the reed deposits into the yard's store
            Rest(f); f.Place(a, StandBy(f, site, -1));
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, yard.Id), CarryLot(a, Ware.Reed), 1), "deposit the reed");
            Assert.AreEqual(5, BinCount(f, yard.Storage, Ware.Reed));
            Assert.IsEmpty(Bad(f));
        }

        // ---------------------------------------------------------------- 3. regrowth and finiteness

        [Test]
        public void Deposit_Regenerating_Regrows_Finite_DoesNot_BooksClean()
        {
            var f = WorldWith(ReedYard, CoalMine); var s = f.S;
            var reed = Deposits(f, ReedYard)[0]; var coal = Deposits(f, CoalMine)[0];
            long col0 = f.U.Supply.Sum(q => q.CollectedEver);
            Assert.AreEqual(3, World.TakeRaw(s, reed.Id, 3));
            Assert.AreEqual(5, World.TakeRaw(s, coal.Id, 5));
            Assert.AreEqual(col0, f.U.Supply.Sum(q => q.CollectedEver), "deposits are outside the dice books (Geo-2 unchanged)");
            int r0 = reed.Stock, c0 = coal.Stock;
            int day = SimCalendar.Of(s).TicksPerDay;
            for (int k = 0; k < day; k += 100) { Rest(f); f.Step(100); }
            int regen = Cat.Building(ReedYard).Deposit.RegenPerDay;
            Assert.AreEqual(System.Math.Min(reed.Cap, r0 + regen), reed.Stock, "one day regrows RegenPerDay units");
            Assert.AreEqual(c0, coal.Stock, "a finite deposit never regrows");
            Assert.AreEqual(coal.Cap, coal.SuppliedEver);
            Assert.AreEqual(reed.SuppliedEver, reed.Stock + reed.TakenEver);
            Assert.IsEmpty(Bad(f), "Geo-2 and Geo-6 clean");
            // a drained finite deposit stays empty
            World.TakeRaw(s, coal.Id, coal.Stock);
            for (int k = 0; k < day; k += 100) { Rest(f); f.Step(100); }
            Assert.AreEqual(0, coal.Stock);
            Assert.IsEmpty(Bad(f));
            // a broken book is caught
            coal.TakenEver++;
            StringAssert.Contains("Geo-6", string.Join("\n", Bad(f)));
            coal.TakenEver--;
        }

        // ---------------------------------------------------------------- 4. the gate keeps primary and secondary apart

        [Test]
        public void GraniteMine_NeverTakesPrimaryStone_Stonecutter_NeverTakesADeposit()
        {
            var f = WorldWith(GraniteMine); var s = f.S;
            var a = f.Person(0);
            // a granite mine beside a primary stone node: the granite row is refused there (no extra Catan output)
            var prim = Raw(f, Ware.Stone);
            Materialise(f, prim, 4);
            var mine = Build(f, GraniteMine, AnyNear(f, prim.Node));
            GiveBin(f, mine.Storage, Ware.Mushroom, 2);
            SendAway(f, prim.Node, a); f.Place(a, StandBy(f, prim.Node, mine.Node));
            Assert.AreEqual(MotorStatus.Blocked, f.Submit(f.C(Prim.Use, a, T(TargetKind.RawNode, prim.Id), 0, 2)), "the granite row on a primary stone node");
            Assert.AreEqual(MotorStatus.Blocked, f.Submit(f.C(Prim.Use, a, T(TargetKind.RawNode, prim.Id), 0, 1)), "the stonecutter row: no stonecutter's shelter here");
            // a stonecutter's shelter beside a granite deposit: its row is refused there; the mine's row (slot 2) collects
            var dep = Deposits(f, GraniteMine)[0];
            var shelter = Build(f, Stonecutter, AnyNear(f, dep.Node));
            Rest(f); f.Place(a, StandBy(f, dep.Node, shelter.Node));
            Assert.AreEqual(MotorStatus.Blocked, f.Submit(f.C(Prim.Use, a, T(TargetKind.RawNode, dep.Id), 0, 1)), "the stonecutter row on a granite deposit");
            var mine2 = Build(f, GraniteMine, AnyNear(f, dep.Node));
            GiveBin(f, mine2.Storage, Ware.Mushroom, 1);
            int stone0 = CarryCount(a, Ware.Stone);
            Rest(f); f.Place(a, StandBy(f, dep.Node, mine2.Node));
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.RawNode, dep.Id), 0, 2), "the granite row (slot 2) at its own mine");
            Assert.AreEqual(stone0 + 1, CarryCount(a, Ware.Stone));
            Assert.AreEqual(1, dep.TakenEver);
            Assert.IsEmpty(Bad(f));
        }

        // ---------------------------------------------------------------- 5. the coal mine and coal as hearth fuel

        [Test]
        public void CoalMine_OnMountainOnly_CollectsCoal_CoalFuelsTheHearthTwiceALog()
        {
            var f = WorldWith(CoalMine); var s = f.S;
            var def = Cat.Building(CoalMine);
            Assert.AreEqual((byte)Terrain.Mountain, def.PlacementArg);
            Assert.AreEqual(DepositKind.Finite, def.Deposit.Kind);
            int forest = Enumerable.Range(0, f.Grid.Count).First(n => f.Grid.IsLand(n) && f.Grid.HexOf(n) >= 0 && s.Board.TerrainAt(f.Grid.HexOf(n)) == Terrain.Forest);
            Assert.AreEqual(MotorStatus.BadSite, Sites.SiteStatus(s, CoalMine, forest), "a mine needs mountain terrain");
            var dep = Deposits(f, CoalMine)[0];
            var mine = Build(f, CoalMine, AnyNear(f, dep.Node));
            GiveBin(f, mine.Storage, Ware.Mushroom, 1);
            var a = f.Person(0);
            SendAway(f, dep.Node, a); f.Place(a, StandBy(f, dep.Node, mine.Node));
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.RawNode, dep.Id)), "collect coal");
            Assert.AreEqual(1, CarryCount(a, Ware.Coal));
            Assert.AreEqual(1, s.Population.Ledger.ProducedBy(ProduceReason.Collected, Ware.Coal));
            // coal burns at the primitive hearth: 2400 fuel ticks a unit (a log 1200)
            var g = f.Grid;
            int v = Enumerable.Range(0, g.Count).First(n => Interior(f, n, 3) && Motor.Passable(s, n) && g.Distance(n, mine.Node) > 3 && g.Distance(n, dep.Node) > 3
                && !f.U.Index.Any(s, n, SpatialKind.RawNode | SpatialKind.ForagePlace | SpatialKind.Building));
            var hearth = Build(f, Hearth, v);
            Rest(f); f.Place(a, StandBy(f, hearth.Node, -1));
            var h = Workstations.HearthOf(f.U, hearth.Id);
            int fuel0 = h.FuelTicks;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, hearth.Id), CarryLot(a, Ware.Coal), 2), "fuel the hearth with coal (slot 2)");
            Assert.AreEqual(0, CarryCount(a, Ware.Coal));
            Assert.Greater(h.FuelTicks, fuel0 + 2000, "a coal unit adds 2400 fuel ticks (less the ticks burnt while fuelling)");
            Assert.AreEqual(1, s.Population.Ledger.ConsumedBy(ConsumeReason.ProcessInput, Ware.Coal));
            Assert.IsEmpty(Bad(f));
        }

        // ---------------------------------------------------------------- 6. the R116 recipes back on their workbook inputs

        [Test]
        public void RestoredRecipes_HaveTheirWorkbookInputs()
        {
            string Ins(ushort id) => string.Join("+", Cat.Recipes.First(r => r.Id == id).Inputs.Select(q => q.Count + " " + q.Ware));
            Assert.AreEqual("2 Hay+1 Reed", Ins(1093), "sleeping mat on reed");
            Assert.AreEqual("1 Log", Ins(1132), "toy");
            Assert.AreEqual("1 Log", Ins(1108), "carved ornament");
            Assert.AreEqual("1 Log+1 Stone", Ins(1070), "stone pick");
            Assert.AreEqual("1 Log+1 Stone", Ins(1069), "stone axe 1 + 1");
            Assert.IsFalse(Cat.Recipes.Any(r => r.Id == 1031), "no reed from hay");
            Assert.IsFalse(Cat.Recipes.Any(r => r.Outputs.Any(q => q.Ware == Ware.Reed)), "reed only from wetland collection");
            // each runs (inputs spent, outputs made) in CatalogueMechanicsTests.Recipe_InputsIn_OutputsOut (one case per recipe)
        }

        // ---------------------------------------------------------------- 7. developed scenario (D22.6)

        [Test]
        public void Scenario_DepositBuildings_PlacedInsideAnHqArea_Completed()
        {
            var placed = new HashSet<ushort>();
            foreach (long seed in new long[] { 900001, 900002, 900003 })
            {
                var rep = ScenarioCheck.Build(seed, ScenarioSpec.Parse("dev:3,deposits:1"), 12, out var s);
                Assert.IsTrue(rep.AllLegal, string.Join("; ", rep.Problems));
                var g = s.Territory.Grid;
                foreach (var (fac, cat, node, id) in rep.DepositBuildings)
                {
                    var b = Buildings.ById(s.Unification, id);
                    Assert.IsNotNull(b, CatId.Code(cat) + " exists");
                    Assert.AreEqual(cat, b.Cat); Assert.AreEqual(node, b.Node); Assert.AreEqual(1, b.Level, "completed at level 1");
                    Assert.IsFalse(s.Unification.Sites.Any(x => x.Node == node), "a building, not a site");
                    Assert.IsTrue(HqRules.InArea(s, fac, node), "inside the faction's completed HQ area");
                    Assert.IsTrue(World.RuleFits(s, Cat.Building(cat), node), "on its terrain");
                    int radius = Cat.Building(cat).Levels[0].CollectRadius;
                    Assert.IsTrue(s.Unification.RawNodes.Any(r => r.Kind != 0 && r.Design == cat && g.Distance(r.Node, node) <= radius), "within reach of its own deposit");
                    placed.Add(cat);
                }
                TestContext.WriteLine("seed " + seed + ": " + rep.DepositBuildings.Count + " deposit buildings; missing: " + string.Join(", ", rep.DepositMissing));
                // the option is off by default: no deposit building without it
                var plain = ScenarioCheck.Build(seed, ScenarioSpec.Parse("dev:3"), 12, out _);
                Assert.IsEmpty(plain.DepositBuildings);
            }
            CollectionAssert.AreEquivalent(new[] { ReedYard, CoalMine, GoldMine, GraniteMine, IronMine, SeedPlot, CopperMine, TinMine, CattleFarm }, placed.ToArray(), "every deposit design placed in some developed area");
        }
    }
}
