using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Learning;
using God.Sim.Population;
using God.Sim.Unified;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;
using Cat = God.Sim.Unified.Catalogue;
using TargetKind = God.Sim.Unified.TargetKind;

namespace God.Runner.Tests
{
    /// <summary>
    /// P2-3 catalogue rows (design docs/unification/catalogue/P2_TIERS_DESIGN.md 5.2, 5.3): hay is extracted from its own source (a
    /// fields node at the hay gatherer's shelter, no recipe makes it), wheat seed is collected wild at the seed plot (a regenerating
    /// fields deposit, no longer made from hay), the farm grows wheat on plots over days, the scythe and shovel shorten its rows, and the
    /// upgrade goods are recipes of a station level (OQ-3 default). Per-row mechanics are the generic CatalogueMechanicsTests cases
    /// (recipes, crops, every row and tool entry); the crop mechanic itself is P23CropTests. Scripted fixture mechanics; no brain.
    /// </summary>
    [Parallelizable(ParallelScope.None)]
    public class P23CatalogueTests
    {
        const ushort HayShelter = 2053, SeedPlot = 2064, Farm = 2033, Brewery = 2018, Tavern = 2022, HayCat = 1043;

        static int FreeNear(PrimitiveFixture f, int node, int within)
        {
            var g = f.Grid;
            for (int n = 0; n < g.Count; n++)
                if (n != node && g.Distance(n, node) <= within && g.IsLand(n) && Motor.Passable(f.S, n) && !f.U.Index.Any(f.S, n, SpatialKind.RawNode | SpatialKind.ForagePlace | SpatialKind.Building)) return n;
            Assert.Fail("no free node near " + node); return -1;
        }

        static int StandBy(PrimitiveFixture f, int node, int not)
        {
            var g = f.Grid;
            for (int d = 0; d < 6; d++) { int w = g.Neighbour(node, d); if (w >= 0 && w != not && g.IsLand(w) && Motor.Passable(f.S, w)) return w; }
            Assert.Fail("no place next to " + node); return -1;
        }

        // ---------------------------------------------------------------- WP1: independent hay extraction

        [Test]
        public void Hay_ExtractedFromItsOwnFieldsNodes_NoRecipeMakesIt()
        {
            Assert.IsFalse(Cat.Recipes.Any(r => r.Outputs.Any(q => q.Ware == Ware.Hay)), "no recipe produces hay (not a side-product)");
            var row = Cat.Object(HayCat).Interactions.Single(i => i.Effects[0].Kind == EffectKind.CollectRaw);
            Assert.AreEqual((short)Ware.Hay, row.Effects[0].A);
            Assert.AreEqual(HayShelter, (ushort)row.Effects[0].C, "collected at the hay gatherer's shelter");
            PrimitiveFixture f = null; RawNode node = null;
            for (ulong seed = 61; seed < 120 && f == null; seed++)
            {
                var x = PrimitiveFixture.Create(seed, 2);
                node = x.U.RawNodes.Where(r => r.Kind == 0 && r.Ware == (short)Ware.Hay).OrderBy(r => r.Id).FirstOrDefault();
                if (node != null) { Rest(x); f = x; }
            }
            Assert.IsNotNull(node, "a primary hay node of the dice books (fields hexes)");
            Assert.AreEqual(HexType.Fields, f.U.HexKinds[node.Hex], "on fields");
            var sup = f.U.Supply.First(x => x.Hex == node.Hex); // fixture: the fields rolls have materialised two units (books and stock together, Geo-2)
            int add = 2 - node.Stock; node.Stock += add; sup.IssuedEver += add; sup.MaterialisedEver += add;
            var a = f.Person(0);
            SendAway(f, node.Node, a);
            f.Place(a, StandBy(f, node.Node, -1)); f.U.Index.MarkDirty();
            Assert.AreNotEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.RawNode, node.Id), 0, row.Slot), "no shelter in reach: refused");
            int at = FreeNear(f, node.Node, 2);
            Build(f, HayShelter, at);
            f.Place(a, StandBy(f, node.Node, at)); f.U.Index.MarkDirty();
            int hay0 = CarryCount(a, Ware.Hay), stock0 = node.Stock;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.RawNode, node.Id), 0, row.Slot), "collect hay");
            Assert.AreEqual(hay0 + 1, CarryCount(a, Ware.Hay));
            Assert.AreEqual(stock0 - 1, node.Stock, "taken from the node");
            Assert.IsEmpty(Bad(f));
        }

        // ---------------------------------------------------------------- the seed plot: wild field seed, never hay

        [Test]
        public void SeedPlot_OnFields_CollectsWildSeed_FromARegeneratingDeposit()
        {
            var def = Cat.Building(SeedPlot);
            Assert.IsNotNull(def.Deposit, "a deposit design");
            Assert.AreEqual(DepositKind.Regenerating, def.Deposit.Kind);
            Assert.AreEqual(Ware.WheatSeed, def.Deposit.Ware);
            Assert.IsFalse(Cat.Recipes.Any(r => r.Outputs.Any(q => q.Ware == Ware.WheatSeed) && !r.Crop), "seed is collected or harvested, never made from hay");
            PrimitiveFixture f = null;
            for (ulong seed = 61; seed < 120 && f == null; seed++)
            {
                var x = PrimitiveFixture.Create(seed, 2, t => { t.Population.CarryWeight = 40; t.Unification.UN5.CarryStrength = 40; });
                if (x.U.RawNodes.Any(r => r.Kind != 0 && r.Design == SeedPlot)) { Rest(x); f = x; }
            }
            Assert.IsNotNull(f, "a seed with wild field seed plants");
            var dep = f.U.RawNodes.Where(r => r.Kind != 0 && r.Design == SeedPlot).OrderBy(r => r.Id).First();
            Assert.AreEqual(HexType.Fields, f.U.HexKinds[dep.Hex], "on fields");
            int at = FreeNear(f, dep.Node, 2);
            var b = Build(f, SeedPlot, at);
            var a = f.Person(0);
            SendAway(f, dep.Node, a); f.Place(a, StandBy(f, dep.Node, at)); f.U.Index.MarkDirty();
            GiveBin(f, b.Storage, Ware.Mushroom, 1); // operating food (one unit per FoodPerUnits seed, eaten by the collector)
            a.Drives[Drive.Hunger] = 500000;
            int seed0 = CarryCount(a, Ware.WheatSeed), stock0 = dep.Stock;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.RawNode, dep.Id), 0, 1), "collect wheat seed");
            Assert.AreEqual(seed0 + 1, CarryCount(a, Ware.WheatSeed));
            Assert.AreEqual(stock0 - 1, dep.Stock);
            Assert.IsEmpty(Bad(f));
        }

        // ---------------------------------------------------------------- the farm, its tools, the station levels

        [Test]
        public void Farm_IsAField_WheatGrowsOverDays_ToolsTargetIt()
        {
            var farm = Cat.Building(Farm);
            Assert.IsTrue((farm.Capabilities & Capabilities.Field) != 0, "a field");
            Assert.AreEqual(4, farm.Levels[0].Plots);
            var r = farm.Recipes.Single();
            Assert.IsTrue(r.Crop);
            Assert.GreaterOrEqual(r.GrowTicks, SimCalendar.DefaultTicksPerDay * 3, "three days in the ground");
            Assert.AreEqual(6, r.Outputs.Single(q => q.Ware == Ware.Wheat).Count, "6 wheat a fully tended plot (D29 set C; 3 before)");
            Assert.AreEqual(1, r.Outputs.Single(q => q.Ware == Ware.WheatSeed).Count, "the seed comes back (workbook)");
            foreach (var (tool, kind) in new[] { (Ware.Scythe, EffectKind.Harvest), (Ware.Shovel, EffectKind.Plant) })
            {
                var o = InteractionBook.Default.OfWare(tool);
                Assert.IsNotNull(o, tool + " is a catalogue object");
                Assert.IsTrue(farm.Interactions.Any(i => i.Source == SourceReq.Tool && i.SourceArg == o.CatId && i.Effects[0].Kind == kind), tool + " has its generated " + kind + " row on the farm");
                Assert.IsTrue(Cat.Recipes.Any(x => x.Station == 2017 && x.Outputs.Any(q => q.Ware == tool)), tool + " is made at the metal workshop");
            }
        }

        [Test]
        public void UpgradeGoods_AreRecipesOfAStationLevel()
        {
            foreach (var (station, ware, level) in new[] { (Brewery, Ware.StrongBeer, 2), (Tavern, Ware.Snack, 2), (Tavern, Ware.Meal, 3) })
            {
                var b = Cat.Building(station);
                Assert.GreaterOrEqual(b.Levels.Count, level, CatId.Code(station) + " has level " + level);
                var rs = b.Recipes.Where(x => x.Outputs.Any(q => q.Ware == ware)).ToList();
                Assert.IsNotEmpty(rs, ware + " is made at " + CatId.Code(station));
                Assert.IsTrue(rs.All(x => x.MinLevel == level), ware + " needs level " + level);
            }
        }
    }
}
