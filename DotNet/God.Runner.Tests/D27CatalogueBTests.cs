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
    /// D27 WP2 catalogue batch B (owner D27.3; R130): cattle (a wild herd deposit on pasture, herded on a lead), breeding at the cattle
    /// farm with the P2-3 crop mechanic (2 cattle + 2 hay -> 3 cattle after days), cattle slaughter, the warehouse and barracks, and
    /// the water fixtures and potted plant on P2-2 water containers (DrinkWash A 2: the fixture uses up its own water). Per-recipe
    /// mechanics are the generic CatalogueMechanicsTests cases. Scripted fixture mechanics; no brain is involved.
    /// </summary>
    [Parallelizable(ParallelScope.None)]
    public class D27CatalogueBTests
    {
        const ushort CattleFarm = 2032, Warehouse = 2024, Barracks = 2012, HunterHut = 2004, Market = 2036;
        static Ware CattleWare => Cat.Object(1072).Ware;

        static PrimitiveFixture Fx(ulong seed) =>
            PrimitiveFixture.Create(seed, 2, t => { t.Population.CarryWeight = 40; t.Unification.UN5.CarryStrength = 40; });

        [Test]
        public void Cattle_HerdedFromAWildPastureHerd_AtTheCattleFarm()
        {
            var def = Cat.Building(CattleFarm);
            Assert.AreEqual((byte)Terrain.Pasture, def.PlacementArg);
            Assert.AreEqual(DepositKind.Regenerating, def.Deposit.Kind);
            Assert.AreEqual(CattleWare, def.Levels[0].CollectWare);
            Assert.IsTrue(Wares.IsUnique(CattleWare), "a live animal, never merged");
            PrimitiveFixture f = null; RawNode dep = null;
            for (ulong seed = 61; seed < 120 && dep == null; seed++)
            {
                f = Fx(seed);
                dep = f.U.RawNodes.Where(r => r.Kind != 0 && r.Design == CattleFarm).OrderBy(r => r.Id).FirstOrDefault();
            }
            Assert.IsNotNull(dep, "a wild cattle deposit");
            Rest(f);
            foreach (var r in f.U.RawNodes.Where(r => r.Kind != 0 && r.Design == CattleFarm)) Assert.AreEqual(HexType.Pastures, f.U.HexKinds[r.Hex], "on pasture");
            var g = f.Grid;
            int site = Enumerable.Range(0, g.Count).First(n => n != dep.Node && g.Distance(n, dep.Node) <= 2 && g.IsLand(n) && Motor.Passable(f.S, n)
                && !f.U.Index.Any(f.S, n, SpatialKind.RawNode | SpatialKind.ForagePlace | SpatialKind.Building));
            var farm = Build(f, CattleFarm, site);
            var a = f.Person(0);
            SendAway(f, dep.Node, a);
            int stand = Enumerable.Range(0, 6).Select(d => g.Neighbour(dep.Node, d)).First(w => w >= 0 && w != site && g.IsLand(w) && Motor.Passable(f.S, w));
            f.Place(a, stand); f.U.Index.MarkDirty();
            int before = dep.Stock;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.RawNode, dep.Id)), "herd one animal on a lead");
            Assert.AreEqual(1, CarryCount(a, CattleWare));
            Assert.AreEqual(before - 1, dep.Stock);
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void CattleFarm_Breeds_TwoCattleAndTwoHay_ThreeCattleAfterDays_NothingBeforeRipe()
        {
            var def = Cat.Building(CattleFarm);
            Assert.IsTrue((def.Capabilities & Capabilities.Field) != 0, "breeding pens are Field plots");
            var r = def.Recipes.Single();
            Assert.GreaterOrEqual(r.GrowTicks, SimCalendar.DefaultTicksPerDay * 3, "days pass");
            var f = Fx(61); Rest(f);
            int v = -1; for (int x = 0; x < f.Grid.Count && v < 0; x++) if (Interior(f, x, 3) && Motor.Passable(f.S, x)) v = x;
            var farm = Build(f, CattleFarm, v);
            var a = f.Person(0);
            SendAway(f, v, a); f.Place(a, f.Grid.Neighbour(v, 0)); f.U.Index.MarkDirty();
            GiveBin(f, Workstations.InputBin(farm), CattleWare, 2); GiveBin(f, Workstations.InputBin(farm), Ware.Hay, 2);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, farm.Id), 0, 1), "put the pair in a pen with hay");
            Assert.AreEqual(0, Workstations.CountIn(f.S, Workstations.InputBin(farm), CattleWare));
            Assert.AreEqual(MotorStatus.NotEnough, Use(f, a, T(TargetKind.Building, farm.Id), 0, 3), "no calf yet");
            P23CropTests.Pass(f, r.GrowTicks);
            f.Place(a, f.Grid.Neighbour(v, 0)); f.U.Index.MarkDirty();
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, farm.Id), 0, 3), "take the animals out");
            Assert.AreEqual(3, Workstations.CountIn(f.S, Workstations.OutputBin(farm), CattleWare), "the pair and a calf");
            Assert.AreEqual(2, f.S.Population.Ledger.ConsumedBy(ConsumeReason.ProcessInput, Ware.Hay));
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void Slaughter_Storage_Barracks_Blocked()
        {
            var slaughter = Cat.Building(HunterHut).Recipes.Single(x => x.Inputs.Any(q => q.Ware == CattleWare));
            Assert.AreEqual(4, slaughter.Outputs.Single(q => q.Ware == Ware.RawMeat).Count);
            Assert.AreEqual(2, slaughter.Outputs.Single(q => q.Ware == Ware.Hide).Count);
            Assert.AreEqual(80, Cat.Building(Warehouse).Levels[0].Storage);
            Assert.AreEqual(0, Cat.Building(Warehouse).Levels[0].SleepSpots, "sheltered goods, not a dormitory");
            var b = Cat.Building(Barracks).Levels[0];
            Assert.AreEqual(8, b.SleepSpots); Assert.Greater(b.Storage, 0);
            // D30 catalogue A job 3: the market is active (R130 superseded by the 5 Dec direction); it stays a venue, never a store or a trader
            var market = Cat.Building(Market);
            Assert.IsNotNull(market, "the market is a venue (D30CatalogueATests.Fixture_Market_StrangersExchange_OfferSeenByEveryonePresent)");
            Assert.AreEqual(0, market.Levels[0].Storage, "no store"); Assert.AreEqual(0, market.Recipes.Count, "no automatic trade");
            Assert.IsFalse(Cat.Objects.Any(x => x.CatId == 1120), "the unusual plant is an alias of the potted plant");
        }

        /// <summary>A water fixture installed in the warehouse, filled from a jug; its use relieves its need and spends its water.</summary>
        static void WaterFixture(ushort obj, NeedChannel need, int holds)
        {
            var f = Fx(61); Rest(f);
            var a = f.Person(0);
            int v = -1; for (int x = 0; x < f.Grid.Count && v < 0; x++) if (Interior(f, x, 3) && Motor.Passable(f.S, x)) v = x;
            var host = Build(f, Warehouse, v);
            SendAway(f, v, a); f.Place(a, f.Grid.Neighbour(v, 0)); f.U.Index.MarkDirty();
            var o = Cat.Object(obj);
            int lot = Give(f, a, o.Ware, 1);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, host.Id), lot, 2), "install " + o.Ware);
            var fx = T(TargetKind.Fixture, lot);
            var box = Fixtures.ContainerOf(f.U, lot);
            Assert.IsNotNull(box, o.Ware + " is a water container");
            Assert.AreEqual(MotorStatus.NotEnough, Use(f, a, fx, 0, 3), "dry: no use");
            Give(f, a, Ware.WaterJug, 1); Give(f, a, Ware.Water, 2);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, fx, CarryLot(a, Ware.Water), 1), "pour water in");
            Assert.AreEqual(2, Vessels.InBin(f.S, box.Bin));
            Assert.AreEqual(holds, Fixtures.ContainerOf(f.U, lot) != null ? o.Interactions.First(x => x.Slot == 1).Effects[0].B : 0);
            Needs.Apply(f.S, a, need, 800);
            int lv = f.Rec(a).NeedOf(need);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, fx, 0, 3), "use " + o.Ware);
            Assert.Less(f.Rec(a).NeedOf(need), lv, need + " relieved");
            Assert.AreEqual(1, Vessels.InBin(f.S, box.Bin), "one unit of its water used");
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, fx, 0, 3));
            Assert.AreEqual(MotorStatus.NotEnough, Use(f, a, fx, 0, 3), "dry again");
            Assert.IsEmpty(Bad(f));
        }

        [Test] public void WaterFeature_FilledEnjoyed_SpendsItsWater() => WaterFixture(1112, NeedChannel.Fun, 6);
        [Test] public void BathingPool_Bathe_HygieneAndFun_SpendsItsWater() => WaterFixture(1129, NeedChannel.Hygiene, 12);
        [Test] public void PottedPlant_Watered_TendedForFun_TakesUpWater() => WaterFixture(1116, NeedChannel.Fun, 2);
    }
}
