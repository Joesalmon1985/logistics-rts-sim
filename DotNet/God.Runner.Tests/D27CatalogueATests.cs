using System.Collections.Generic;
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
    /// D27 WP2 catalogue batch A (owner D27.3; R129): copper and tin mines on finite mountain deposits, copper, tin and bronze at the
    /// smelting works, the metal workshop's levels 2 (ax workshop) and 3 (war mill) with their axes, and the deep mines as levels 2-3 of
    /// the coal, gold and iron mines with 2 and 3 units per collect (<see cref="BuildingLevelDef.CollectUnits"/>). Per-recipe mechanics
    /// (inputs in, outputs out, MinLevel refused one level lower) and strike/arm rows are the generic CatalogueMechanicsTests cases.
    /// Scripted fixture mechanics; no brain is involved.
    /// </summary>
    [Parallelizable(ParallelScope.None)]
    public class D27CatalogueATests
    {
        const ushort CopperMine = 2060, TinMine = 2065, CoalMine = 2040, GoldMine = 2041, IronMine = 2043, MetalWorkshop = 2017, Smelting = 2021;

        static PrimitiveFixture Fx(ulong seed) =>
            PrimitiveFixture.Create(seed, 2, t => { t.Population.CarryWeight = 40; t.Unification.UN5.CarryStrength = 40; });

        static List<RawNode> Deposits(PrimitiveFixture f, ushort design) => f.U.RawNodes.Where(r => r.Kind != 0 && r.Design == design).OrderBy(r => r.Id).ToList();

        static PrimitiveFixture WorldWith(params ushort[] designs)
        {
            for (ulong seed = 61; seed < 120; seed++)
            {
                var f = Fx(seed);
                if (designs.All(d => Deposits(f, d).Count > 0)) { Rest(f); return f; }
            }
            Assert.Fail("no seed with deposits of " + string.Join(", ", designs.Select(d => CatId.Code(d))));
            return null;
        }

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

        [Test]
        public void CopperAndTinMines_OnMountainFiniteDeposits_CollectOre_SmeltedAndAlloyedToBronze()
        {
            var f = WorldWith(CopperMine, TinMine); var s = f.S;
            foreach (var (mineCat, oreCat) in new[] { (CopperMine, (ushort)1057), (TinMine, (ushort)1059) })
            {
                var def = Cat.Building(mineCat);
                Assert.AreEqual((byte)Terrain.Mountain, def.PlacementArg, CatId.Code(mineCat) + " on mountain");
                Assert.AreEqual(DepositKind.Finite, def.Deposit.Kind);
                Assert.AreEqual(Cat.Object(oreCat).Ware, def.Levels[0].CollectWare);
                foreach (var r in Deposits(f, mineCat)) Assert.AreEqual(HexType.Mountain, f.U.HexKinds[r.Hex], "deposits only on mountain");
                var dep = Deposits(f, mineCat)[0];
                var mine = Build(f, mineCat, AnyNear(f, dep.Node));
                GiveBin(f, mine.Storage, Ware.Mushroom, 1);
                var a = f.Person(0);
                SendAway(f, dep.Node, a); f.Place(a, StandBy(f, dep.Node, mine.Node));
                int before = dep.Stock;
                Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.RawNode, dep.Id)), "collect " + Cat.Object(oreCat).Ware);
                Assert.AreEqual(1, CarryCount(a, Cat.Object(oreCat).Ware));
                Assert.AreEqual(before - 1, dep.Stock, "a finite deposit does not regrow");
            }
            // the smelting works: 2 ore + 1 charcoal -> 2 metal; bronze 2 copper + 1 tin + 1 charcoal -> 1 (workbook)
            var sw = Cat.Building(Smelting);
            var copper = sw.Recipes.Single(r => r.Id == 1058); var tin = sw.Recipes.Single(r => r.Id == 1060); var bronze = sw.Recipes.Single(r => r.Id == 1061);
            Assert.AreEqual(2, copper.Outputs[0].Count); Assert.AreEqual(2, tin.Outputs[0].Count);
            CollectionAssert.AreEquivalent(new[] { (Cat.Object(1058).Ware, 2), (Cat.Object(1060).Ware, 1), (Ware.Charcoal, 1) }, bronze.Inputs.Select(q => (q.Ware, (int)q.Count)).ToArray());
            Assert.AreEqual(Cat.Object(1061).Ware, bronze.Outputs[0].Ware);
            Assert.AreNotEqual(Ware.Bronze, Cat.Object(1061).Ware, "a new id; the legacy stage-3 Bronze stays (R125)");
            Assert.IsTrue(Cat.Building(MetalWorkshop).Recipes.Any(r => r.Inputs.Any(q => q.Ware == Cat.Object(1061).Ware)), "bronze has its consumer (the bronze axe)");
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void DeepMines_AreLevels_YieldTwoAndThreePerCollect_LastUnitsStillTaken()
        {
            foreach (var m in new[] { CoalMine, GoldMine, IronMine })
            {
                var def = Cat.Building(m);
                Assert.AreEqual(3, def.Levels.Count, CatId.Code(m));
                Assert.AreEqual(0, def.Levels[0].CollectUnits, "level 1: the row's units");
                Assert.AreEqual(2, def.Levels[1].CollectUnits); Assert.AreEqual(3, def.Levels[2].CollectUnits);
                Assert.IsTrue(def.Interactions.Any(r => r.Effects.Count > 0 && r.Effects[0].Kind == EffectKind.PlaceSite && r.Effects[0].B == 3), "an upgrade row to level 3");
            }
            foreach (var code in new[] { 2044, 2045, 2046, 2047, 2048, 2049, 2026, 2030 })
                Assert.IsFalse(Cat.Buildings.Any(b => b.CatId == code), CatId.Code((ushort)code) + " is a level, not a design");

            var f = WorldWith(IronMine); var s = f.S;
            var dep = Deposits(f, IronMine)[0];
            var mine = Build(f, IronMine, AnyNear(f, dep.Node));
            GiveBin(f, mine.Storage, Ware.Mushroom, 3); // the store (10) holds the food, the open reservations and a level-3 collect
            var a = f.Person(0);
            SendAway(f, dep.Node, a); f.Place(a, StandBy(f, dep.Node, mine.Node));
            var ore = Cat.Object(1022).Ware;
            int carried = 0;
            for (byte lvl = 1; lvl <= 3; lvl++)
            {
                Buildings.SetLevel(s, mine, lvl);
                int before = dep.Stock;
                Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.RawNode, dep.Id)), "collect at level " + lvl);
                carried += lvl;
                Assert.AreEqual(carried, CarryCount(a, ore), "level " + lvl + " yields " + lvl);
                Assert.AreEqual(before - lvl, dep.Stock);
            }
            Assert.AreEqual(6, s.Population.Ledger.ProducedBy(ProduceReason.Collected, ore));
            Assert.AreEqual(2, s.Population.Ledger.ConsumedBy(ConsumeReason.Eaten, Ware.Mushroom), "one food unit per 3 units extracted (6 units)");
            // a deeper mine takes the last unit of a nearly spent deposit
            dep.TakenEver += dep.Stock - 1; dep.Stock = 1; // fixture: the deposit spent down to its last unit (Geo-6 kept)
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.RawNode, dep.Id)), "the last unit at level 3");
            Assert.AreEqual(carried + 1, CarryCount(a, ore), "one unit, not three");
            Assert.AreEqual(0, dep.Stock);
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void Axes_AtWorkshopLevels_DistinctCombatValues_OffensiveSlot()
        {
            var ws = Cat.Building(MetalWorkshop);
            Assert.AreEqual(3, ws.Levels.Count, "level 2 the ax workshop, level 3 the war mill");
            var axes = new (ushort obj, int level)[] { (1001, 2), (1033, 2), (1006, 2), (1007, 3), (1002, 3), (1038, 3) };
            var attacks = new HashSet<int>();
            var book = InteractionBook.Default;
            foreach (var (obj, level) in axes)
            {
                var o = Cat.Object(obj);
                var r = ws.Recipes.Single(x => x.Id == obj);
                Assert.AreEqual(level, r.MinLevel, CatId.Code(obj));
                Assert.AreEqual(o.Ware, r.Outputs[0].Ware);
                Assert.IsTrue(r.Inputs.Any(q => q.Ware == Ware.Charcoal) && r.Inputs.Any(q => q.Ware == Ware.Log), "workbook ingredients: wood and charcoal");
                Assert.IsTrue(attacks.Add(o.StrikeAttack), CatId.Code(obj) + ": a distinct attack " + o.StrikeAttack);
                Assert.AreEqual(WornSlot.Offensive, EquipHandler.SlotOf(book, o.Ware));
                Assert.AreEqual(0, o.ToolMultiplier.Count, "a weapon in the workbook, not a felling tool");
                TestContext.WriteLine(CatId.Code(obj) + " " + o.Ware + ": level " + level + ", attack " + o.StrikeAttack);
            }
            var steel = Cat.Object(1062).Ware; var gold = Cat.Object(1014).Ware; var bronze = Cat.Object(1061).Ware;
            foreach (var w in new[] { steel, gold, bronze })
                Assert.IsTrue(ws.Recipes.Any(r => r.MinLevel == 3 && r.Inputs.Any(q => q.Ware == w)), w + " consumed at the war mill");
        }
    }
}
