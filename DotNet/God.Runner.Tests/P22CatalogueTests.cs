using System.Collections.Generic;
using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using God.Train.Scenario;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;
using Cat = God.Sim.Unified.Catalogue;
using TargetKind = God.Sim.Unified.TargetKind;

namespace God.Runner.Tests
{
    /// <summary>
    /// P2-2 catalogue rows (design docs/unification/catalogue/P2_TIERS_DESIGN.md 4.2): the pottery station and its products, the
    /// vessels (water jug, infusion pot), the wash basin, water restored to its recipes, and the OQ-2 shelter level 3 (lead default).
    /// Per-row mechanics are the generic CatalogueMechanicsTests cases (Fill, carried water, basin, every recipe); the mechanic on test
    /// books is P22WaterTests. Here: the catalogue facts, a made jug carrying water into a station input that a recipe spends, and the
    /// developed-scenario placement of the pottery (D22.6). Scripted fixture mechanics; no brain is involved.
    /// </summary>
    [Parallelizable(ParallelScope.None)]
    public class P22CatalogueTests
    {
        const ushort Pottery = 2056, Tannery = 2059, StoneWorkshop = 2057;

        static ObjectDef Obj(int n) => Cat.Object((ushort)(1000 + n));

        [Test]
        public void Vessels_And_Containers_FromTheCatalogue()
        {
            var book = InteractionBook.Default;
            Assert.AreEqual(4, Vessels.CapOf(book, Obj(137).Ware), "water jug: 4 units");
            Assert.AreEqual(3, Vessels.CapOf(book, Obj(100).Ware), "infusion pot: 3 units");
            Assert.AreEqual(0, Vessels.CapOf(book, Obj(64).Ware), "fired pottery stores dry goods: not a vessel");
            Assert.AreEqual(0, Vessels.CapOf(book, Obj(104).Ware), "a basin is installed, not carried");
            Assert.IsTrue(Vessels.TakesWater(book, Obj(104).Ware), "the wash basin is a water container");
            Assert.IsFalse(Vessels.TakesWater(book, Obj(64).Ware), "the pottery store refuses water");
            Assert.IsFalse(Vessels.TakesWater(book, Obj(107).Ware), "the storage chest refuses water");
            foreach (var o in Cat.Objects.Where(x => Vessels.CapOf(book, x.Ware) > 0))
                TestContext.WriteLine(CatId.Code(o.CatId) + " " + o.Ware + ": holds " + Vessels.CapOf(book, o.Ware) + " water (" + Vessels.CapOf(book, o.Ware) + " drinks or washes per trip), weight " + o.Weight);
            CollectionAssert.AreEquivalent(new[] { Obj(137).Ware, Obj(100).Ware }, Cat.Objects.Where(x => Vessels.CapOf(book, x.Ware) > 0).Select(x => x.Ware).ToArray(), "the two vessels");
            // the carried-water rows on Water
            var water = Obj(39);
            Assert.IsTrue(water.Interactions.Any(r => r.TargetKind == TargetKind.Self && r.Source == SourceReq.Ware && r.SourceArg == (int)Ware.Water && r.Effects[0].Kind == EffectKind.DrinkWash && r.Effects[0].A == 0), "drink-carried");
            Assert.IsTrue(water.Interactions.Any(r => r.TargetKind == TargetKind.Self && r.Source == SourceReq.Ware && r.SourceArg == (int)Ware.Water && r.Effects[0].Kind == EffectKind.DrinkWash && r.Effects[0].A == 1), "wash-carried");
        }

        static RecipeDef RecipeOf(ushort id) => Cat.Recipes.First(r => r.Id == id);
        static int In(ushort id, Ware w) => RecipeOf(id).Inputs.Where(q => q.Ware == w).Sum(q => q.Count);

        [Test]
        public void WaterRestored_ToItsRecipes_SelectedById()
        {
            foreach (ushort id in new ushort[] { 1017, 11017, 21017, 1029, 11029, 1101, 1067 }) Assert.AreEqual(1, In(id, Ware.Water), "recipe " + id + " takes one water");
            Assert.AreEqual(2, In(1003, Ware.Water), "beer takes two water");
            Assert.AreEqual(0, In(1067, Ware.Log), "leather: the log input removed");
            Assert.AreEqual(1, In(21017, Obj(9).Ware), "the lime kiln's coal recipe");
            // three pottery recipes share 2 clay + 1 charcoal: a design names the recipe id
            var shared = Cat.Building(Pottery).Recipes.Where(r => In(r.Id, Ware.Clay) == 2 && r.Inputs.Any(q => q.Ware == Obj(51).Ware)).Select(r => r.Id).ToArray();
            CollectionAssert.AreEquivalent(new ushort[] { 1065, 1100, 1104 }, shared);
            Assert.AreEqual(2, RecipeOf(1065).Outputs.Single().Count, "brick: 2 per batch");
        }

        [Test]
        public void Shelters_Level3_TakeBlockAndBrick_SiteLabourHalved()
        {
            foreach (int n in new[] { 2, 5, 6, 51, 52, 53 })
            {
                var b = Cat.Building((ushort)(2000 + n));
                var l3 = b.Levels[2];
                Assert.AreEqual(300, l3.Labour, CatId.Code(b.CatId));
                var m = l3.Materials.ToDictionary(q => q.Ware, q => q.Count);
                Assert.AreEqual(20, m[Ware.Log]); Assert.AreEqual(4, m[Obj(66).Ware]); Assert.AreEqual(4, m[Obj(65).Ware]);
                Assert.IsFalse(m.ContainsKey(Ware.Stone), "no stone at level 3");
                foreach (var w in new[] { Obj(66).Ware, Obj(65).Ware })
                    Assert.IsTrue(b.Interactions.Any(r => r.TargetKind == TargetKind.Site && r.Source == SourceReq.Ware && r.SourceArg == (int)w), CatId.Code(b.CatId) + " contribute " + w);
            }
        }

        // ---------------------------------------------------------------- a made jug carries water to a recipe

        [Test]
        public void MadeJug_FilledAtAPoint_PouredIntoTheTannery_LeatherSpendsIt()
        {
            var f = PrimitiveFixture.Create(61, 2, t => { t.Population.CarryWeight = 40; t.Unification.UN5.CarryStrength = 40; t.Unification.UN5.PracticeGain = 0; });
            Rest(f);
            var g = f.Grid;
            int v = -1, v2 = -1;
            for (int x = 0; x < g.Count; x++) if (Interior(f, x, 3) && Motor.Passable(f.S, x)) { if (v < 0) v = x; else if (g.Distance(x, v) >= 4) { v2 = x; break; } }
            Assert.GreaterOrEqual(v2, 0, "two station places");
            var pot = Build(f, Pottery, v);
            var a = f.Person(0);
            SendAway(f, v, a); f.Place(a, g.Neighbour(v, 0)); f.U.Index.MarkDirty();
            var jugWare = Obj(137).Ware; var brick = Obj(65).Ware;
            GiveBin(f, Workstations.InputBin(pot), Ware.Clay, 3); GiveBin(f, Workstations.InputBin(pot), Obj(51).Ware, 2);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, pot.Id), 0, 3, 1137), "make a jug (recipe 1137)");
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, pot.Id), 0, 3, 1065), "make bricks (recipe 1065, selected by id among three)");
            var outBin = Goods.BinById(f.S.Population, Workstations.OutputBin(pot));
            Assert.AreEqual(1, BinCount(f, outBin.Id, jugWare));
            Assert.AreEqual(2, BinCount(f, outBin.Id, brick), "2 bricks per batch");
            var jug = outBin.Lots.First(l => !l.Empty && l.Ware == jugWare);
            Assert.IsTrue(Goods.Move(f.S, null, Holder.Bin(outBin.Id), jug.Id, 1, Holder.Carry(a.Id), MoveReason.Withdraw, a.Id).Ok, "the jug into the hand");
            // fill at a fresh point
            var w = f.U.WaterPoints.First(x => x.Fresh && Near(f, x.Node) >= 0);
            f.Place(a, Near(f, w.Node)); f.U.Index.MarkDirty();
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.WaterPoint, w.Id), CarryLot(a, jugWare), 3), "fill the made jug");
            Assert.AreEqual(4, CarryCount(a, Ware.Water));
            // into the tannery's input, then leather
            var tan = Build(f, Tannery, v2);
            f.Place(a, g.Neighbour(v2, 0)); f.U.Index.MarkDirty();
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, tan.Id), CarryLot(a, Ware.Water), 1), "pour the water into the station input");
            int inBin = Workstations.InputBin(tan);
            int poured = BinCount(f, inBin, Ware.Water);
            Assert.Greater(poured, 0);
            Assert.AreEqual(4, poured + CarryCount(a, Ware.Water), "no water lost on the way");
            GiveBin(f, inBin, Obj(55).Ware, 1);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, tan.Id), 0, 3, 1067), "leather: 1 hide + 1 water");
            Assert.AreEqual(poured - 1, BinCount(f, inBin, Ware.Water), "the recipe spent one water");
            Assert.AreEqual(1, BinCount(f, Workstations.OutputBin(tan), Obj(67).Ware));
            Assert.AreEqual(1, f.S.Population.Ledger.ConsumedBy(ConsumeReason.ProcessInput, Ware.Water));
            Assert.IsEmpty(Bad(f), "invariants (Water-1 among them)");
        }

        static int Near(PrimitiveFixture f, int node)
        {
            var g = f.Grid;
            for (int d = 0; d < 6; d++) { int x = g.Neighbour(node, d); if (x >= 0 && g.IsLand(x) && Motor.Passable(f.S, x)) return x; }
            return -1;
        }

        // ---------------------------------------------------------------- developed scenario (D22.6)

        [Test]
        public void Scenario_Pottery_PlacedInsideAnHqArea_Completed()
        {
            foreach (long seed in new long[] { 900001, 900002, 900003 })
            {
                var rep = ScenarioCheck.Build(seed, ScenarioSpec.Parse("dev:3,pottery:1"), 12, out var s);
                Assert.IsTrue(rep.AllLegal, string.Join("; ", rep.Problems));
                Assert.AreEqual(3 * ScenarioBuilder.PotteryDesigns.Length, rep.PotteryBuildings.Count, "a pottery in every developed faction");
                foreach (var (fac, cat, node, id) in rep.PotteryBuildings)
                {
                    var b = Buildings.ById(s.Unification, id);
                    Assert.IsNotNull(b); Assert.AreEqual(Pottery, b.Cat); Assert.AreEqual(1, b.Level, "completed at level 1");
                    Assert.IsTrue(HqRules.InArea(s, fac, node), "inside the faction's completed HQ area");
                }
                Assert.IsEmpty(ScenarioCheck.Build(seed, ScenarioSpec.Parse("dev:3"), 12, out _).PotteryBuildings, "off by default");
            }
        }
    }
}
