using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Population;

using God.Sim.Unified;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;
using Cat = God.Sim.Unified.Catalogue;
using TargetKind = God.Sim.Unified.TargetKind;

namespace God.Runner.Tests
{
    /// <summary>
    /// D30 catalogue B (owner D30 WP1): draught (a led animal pulls the plough), water transport (ferry, ship, ferry yard, shipyard,
    /// port: the Transport effect 40) and live fish. Every test here is a SCRIPTED FIXTURE: the controls are submitted by the test
    /// through the twelve primitive controls (USE, TAKE, DROP and steps); buildings are placed by the fixture (their construction rows
    /// are the generic CatalogueMechanicsTests cases); no brain is involved and nothing here is autonomous behaviour.
    /// </summary>
    [Parallelizable(ParallelScope.None)]
    public class D30CatalogueBTests
    {
        const ushort Farm = 2033, FerryYard = 2015, Shipyard = 2020, Port = 2050, Warehouse = 2024;
        const ushort FerryCat = 1073, ShipCat = 1074;
        static Ware CattleWare => Cat.Object(1072).Ware;

        static PrimitiveFixture World(ulong seed = 61) => Make(seed, 3, carry: 12);

        static int InteriorFree(PrimitiveFixture f, int skip = 0)
        {
            for (int x = 0; x < f.Grid.Count; x++)
                if (Interior(f, x, 3) && Motor.Passable(f.S, x) && !f.U.Index.Any(f.S, x, SpatialKind.RawNode | SpatialKind.ForagePlace | SpatialKind.Building) && skip-- <= 0) return x;
            Assert.Fail("no interior node"); return -1;
        }

        /// <summary>Two coast nodes (water next to both) at least <paramref name="apart"/> apart, free of features, each with a passable neighbour.</summary>
        static (int A, int B) Berths(PrimitiveFixture f, int apart)
        {
            var g = f.Grid;
            bool Ok(int n) => WaterRoutes.OnWater(g, n) && Motor.Passable(f.S, n) && !f.U.Index.Any(f.S, n, SpatialKind.RawNode | SpatialKind.ForagePlace | SpatialKind.Building | SpatialKind.WaterPoint)
                && Enumerable.Range(0, 6).Any(d => { int v = g.Neighbour(n, d); return v >= 0 && Motor.Passable(f.S, v); });
            var coast = Enumerable.Range(0, g.Count).Where(Ok).ToList();
            Assert.Greater(coast.Count, 10, "coast nodes");
            int a = coast[0];
            int b = coast.Where(x => g.Distance(x, a) >= apart).OrderBy(x => x).First();
            return (a, b);
        }

        // ---------------------------------------------------------------- draught

        [Test]
        public void Fixture_Draught_LedCattle_PloughsAFarmPlot_SowingTakesFewerTicks()
        {
            var cattle = Cat.Object(1072);
            var mul = cattle.ToolMultiplier.Single(m => m.Effect == EffectKind.Plant);
            Assert.AreEqual(Farm, mul.Target, "at a farm");
            Assert.AreEqual(0, cattle.Uses, "a draught animal never wears out");
            var f = World();
            int v = InteriorFree(f);
            var farm = Build(f, Farm, v);
            var a = f.Person(0); var b = f.Person(1);
            SendAway(f, v, a, b);
            f.Place(a, f.Grid.Neighbour(v, 0)); f.Place(b, f.Grid.Neighbour(v, 3)); f.U.Index.MarkDirty();
            GiveBin(f, Workstations.InputBin(farm), Ware.WheatSeed, 2);
            int ox = Give(f, a, CattleWare, 1);
            Assert.IsTrue(UnifiedGoods.Led(CattleWare), "led on a lead, hands otherwise empty");
            long t0 = f.S.Tick;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, farm.Id), ox, 1), "plough and sow with the led animal");
            long ploughed = f.S.Tick - t0;
            t0 = f.S.Tick;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, b, T(TargetKind.Building, farm.Id), 0, 1), "sow by hand");
            long byHand = f.S.Tick - t0;
            var recipe = Cat.Building(Farm).Recipes.Single();
            Assert.AreEqual(recipe.LabourTicks, byHand, 1, "by hand: the recipe's labour");
            Assert.AreEqual(recipe.LabourTicks * mul.Permille / 1000, ploughed, 1, "ploughed: the draught multiplier");
            Assert.Less(ploughed, byHand);
            Assert.AreEqual(2, f.U.Crops.Count(c => c.Building == farm.Id), "two plots sown");
            Assert.AreEqual(1, CarryCount(a, CattleWare), "the animal is still on its lead");
            Assert.IsEmpty(Bad(f));
        }

        // ---------------------------------------------------------------- water transport

        static int SailTicks(PrimitiveFixture f, Npc a, int node, byte slot, out MotorStatus st)
        {
            long t0 = f.S.Tick;
            st = Use(f, a, T(TargetKind.Node, node), 0, slot);
            return (int)(f.S.Tick - t0);
        }

        [Test]
        public void Fixture_Ferry_MadeInstalledLoadedSailedUnloaded_ThroughPrimitiveControls()
        {
            var f = World();
            var g = f.Grid;
            var (ya, pb) = Berths(f, 40);
            var yard = Build(f, FerryYard, ya);
            var port = Build(f, Port, pb);
            var a = f.Person(0);
            SendAway(f, ya, a);
            int stand = Enumerable.Range(0, 6).Select(d => g.Neighbour(ya, d)).First(n => n >= 0 && Motor.Passable(f.S, n));
            f.Place(a, stand); f.U.Index.MarkDirty();
            // the ferry is made at the yard (inputs laid on its bench by the fixture)
            GiveBin(f, Workstations.InputBin(yard), Ware.Log, 6); GiveBin(f, Workstations.InputBin(yard), Ware.Cloth, 3);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, yard.Id), 0, 3, FerryCat), "build the ferry");
            Assert.AreEqual(1, Workstations.CountIn(f.S, Workstations.OutputBin(yard), Ware.Ferry));
            Assert.AreEqual(MotorStatus.Accepted, Take(f, a, T(TargetKind.Building, yard.Id)), "take it out (dragged: heavier than the carry strength)");
            int ferry = CarryLot(a, Ware.Ferry);
            Assert.Greater(ferry, 0);
            Assert.IsTrue(UnifiedGoods.Dragged(f.S, Ware.Ferry));
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, yard.Id), ferry, 2), "moor it at the yard's berth");
            var box = Fixtures.ContainerOf(f.U, ferry);
            Assert.IsNotNull(box, "a moored vessel is a hold");
            Assert.AreEqual(24, box.Cap);
            // four carries of three logs into the hold (a carry holds three logs: weight 4 each, strength 12; the hold takes more)
            for (int k = 0; k < 4; k++)
            {
                int logs = Give(f, a, Ware.Log, 3);
                Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Fixture, ferry), logs, 1), "load");
            }
            Assert.AreEqual(12, BinCount(f, box.Bin, Ware.Log));
            Assert.Greater(12 * PopulationModule.Weight(Ware.Log), Unified.CarryStrength(f.S), "the hold carries more than a person");
            int carried = Give(f, a, Ware.Stone, 2);
            // refusals first: a node with no berth; not standing at a berth
            Assert.AreEqual(MotorStatus.Invalid, Use(f, a, T(TargetKind.Node, stand), 0, 1), "no berth on that node");
            int steps = WaterRoutes.Steps(g, ya, pb);
            Assert.Greater(steps, 0, "a water route joins the berths");
            var row = Cat.Object(FerryCat).Interactions.Single(r => r.TargetKind == TargetKind.Node);
            int ticks = SailTicks(f, a, pb, 1, out var st);
            Assert.AreEqual(MotorStatus.Accepted, st, "sail to the port");
            Assert.AreEqual(row.Ticks + steps * row.Effects[0].B, ticks, 1, "boarding plus the route at the ferry's pace");
            Assert.AreEqual(1, g.Distance(a.Node, pb), "the operator landed beside the port");
            Assert.IsTrue(Fixtures.InstalledIn(f.S, port, ferry), "the ferry is moored at the port");
            Assert.IsFalse(Fixtures.InstalledIn(f.S, yard, ferry));
            box = Fixtures.ContainerOf(f.U, ferry);
            Assert.AreEqual(port.Id, box.Building);
            Assert.AreEqual(pb, Goods.BinById(f.S.Population, box.Bin).Node, "the hold came with it");
            Assert.AreEqual(12, BinCount(f, box.Bin, Ware.Log));
            Assert.AreEqual(2, CarryCount(a, Ware.Stone), "and what the operator carried");
            Assert.IsEmpty(Bad(f));
            // unload at the port: take the logs out of the hold, store them on the quay
            int hold = Goods.BinById(f.S.Population, box.Bin).Lots.First(l => l.Ware == Ware.Log).Id;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, port.Id), carried, 1), "the stone onto the quay");
            Assert.AreEqual(MotorStatus.Accepted, Take(f, a, T(TargetKind.Lot, hold), quantity: 3), "unload a carry of three logs");
            Assert.AreEqual(3, CarryCount(a, Ware.Log));
            Assert.AreEqual(9, BinCount(f, box.Bin, Ware.Log));
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, port.Id), CarryLot(a, Ware.Log), 1), "store them");
            Assert.AreEqual(3, BinCount(f, port.Storage, Ware.Log));
            // and back again (empty hold is fine); the vessel goes where it is sailed, nowhere else
            Rest(f); // fixture setup on the body: a long day of work would otherwise end in a collapse asleep mid-voyage
            int back = SailTicks(f, a, ya, 1, out var stBack);
            Assert.AreEqual(MotorStatus.Accepted, stBack, "sail back");
            Assert.AreEqual(row.Ticks + WaterRoutes.Steps(g, pb, ya) * row.Effects[0].B, back, 1, "the return voyage runs its full route");
            Assert.IsTrue(Fixtures.InstalledIn(f.S, yard, ferry));
            Assert.AreEqual(1, g.Distance(a.Node, ya));
            Assert.AreEqual(MotorStatus.NotEnough, Use(f, a, T(TargetKind.Node, pb), 0, 2), "no ship moored here");
            Assert.IsEmpty(Bad(f));
            // nothing was created or destroyed: 6 + 12 logs placed, 6 spent on the ferry
            int logsNow = BinCount(f, box.Bin, Ware.Log) + BinCount(f, port.Storage, Ware.Log) + CarryCount(a, Ware.Log);
            Assert.AreEqual(12, logsNow);
            Assert.AreEqual(6, f.S.Population.Ledger.ConsumedBy(ConsumeReason.ProcessInput, Ware.Log));
        }

        [Test]
        public void Fixture_Ferry_Refusals_FullBerth_InlandBerth_Dry()
        {
            var f = World();
            var g = f.Grid;
            var (ya, pb) = Berths(f, 30);
            var yard = Build(f, FerryYard, ya);
            var yard2 = Build(f, FerryYard, pb);
            int inland = InteriorFree(f);
            var store = Build(f, Warehouse, inland);
            var a = f.Person(0);
            SendAway(f, ya, a);
            f.Place(a, Enumerable.Range(0, 6).Select(d => g.Neighbour(ya, d)).First(n => n >= 0 && Motor.Passable(f.S, n))); f.U.Index.MarkDirty();
            int ferry = GiveBin(f, yard.Fixtures, Ware.Ferry, 1); // moored by the fixture (the full chain is the test above)
            int other = GiveBin(f, yard2.Fixtures, Ware.Ship, 1); // the far yard's only berth is taken
            Assert.AreEqual(MotorStatus.Full, Use(f, a, T(TargetKind.Node, pb), 0, 1), "no free berth there");
            Assert.AreEqual(MotorStatus.BadSite, Use(f, a, T(TargetKind.Node, inland), 0, 1), "an inland building is no berth");
            Assert.IsTrue(Fixtures.InstalledIn(f.S, yard, ferry), "nothing moved");
            Assert.Greater(other, 0);
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void Fixture_Ship_SailsFasterWithALargerHold_AndTheVoyageIsSaved()
        {
            var f = World();
            var g = f.Grid;
            var (ya, pb) = Berths(f, 40);
            var yard = Build(f, Shipyard, ya);
            var port = Build(f, Port, pb);
            var a = f.Person(0);
            SendAway(f, ya, a);
            f.Place(a, Enumerable.Range(0, 6).Select(d => g.Neighbour(ya, d)).First(n => n >= 0 && Motor.Passable(f.S, n))); f.U.Index.MarkDirty();
            GiveBin(f, Workstations.InputBin(yard), Ware.Blackwood, 10); GiveBin(f, Workstations.InputBin(yard), Ware.Cloth, 4); GiveBin(f, Workstations.InputBin(yard), Ware.Log, 2);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, yard.Id), 0, 3, ShipCat), "build the ship");
            Assert.AreEqual(MotorStatus.Accepted, Take(f, a, T(TargetKind.Building, yard.Id)));
            int ship = CarryLot(a, Ware.Ship);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, yard.Id), ship, 2), "moor it");
            Assert.AreEqual(60, Fixtures.ContainerOf(f.U, ship).Cap);
            int hay = Give(f, a, Ware.Hay, 10);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Fixture, ship), hay, 1), "load");
            var save = SaveFile.FromJson(SaveFile.From(f.Sim, "x").ToJson()).ToSim();
            Assert.AreEqual(f.Sim.StateHash(), save.StateHash(), "a moored, loaded ship is saved state");
            int steps = WaterRoutes.Steps(g, ya, pb);
            var row = Cat.Object(ShipCat).Interactions.Single(r => r.TargetKind == TargetKind.Node);
            ulong before = f.Sim.StateHash();
            int ticks = SailTicks(f, a, pb, 2, out var st);
            Assert.AreEqual(MotorStatus.Accepted, st);
            Assert.AreEqual(row.Ticks + steps * row.Effects[0].B, ticks, 1);
            Assert.Less(row.Effects[0].B, Cat.Object(FerryCat).Interactions.Single(r => r.TargetKind == TargetKind.Node).Effects[0].B, "a ship is faster per node");
            Assert.AreNotEqual(before, f.Sim.StateHash());
            Assert.IsTrue(Fixtures.InstalledIn(f.S, port, ship));
            Assert.AreEqual(10, BinCount(f, Fixtures.ContainerOf(f.U, ship).Bin, Ware.Hay));
            var loaded = SaveFile.FromJson(SaveFile.From(f.Sim, "y").ToJson()).ToSim();
            Assert.AreEqual(f.Sim.StateHash(), loaded.StateHash(), "and saved after the voyage");
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void Transport_Rows_AreCatalogueRows_WithAHandler()
        {
            Assert.IsTrue(EffectRegistry.Table.IsRegistered(EffectKind.Transport));
            foreach (var cat in new[] { FerryCat, ShipCat })
            {
                var o = Cat.Object(cat);
                Assert.IsNotNull(o, cat + " defined");
                Assert.IsTrue(Fixtures.IsFurnishing(InteractionBook.Default, o.Ware), "moored as a fixture");
                Assert.Greater(Fixtures.ContainerCap(InteractionBook.Default, o.Ware), 0, "a hold");
                Assert.AreEqual(1, o.Interactions.Count(r => r.TargetKind == TargetKind.Node && r.Effects[0].Kind == EffectKind.Transport));
            }
            foreach (var b in new[] { FerryYard, Shipyard, Port })
            {
                var d = Cat.Building(b);
                Assert.AreEqual(PlacementRule.Coast, d.Placement, b + " on the coast");
                Assert.Greater(d.Levels[0].FixtureSlots, 0, b + " has berths");
            }
        }
    
        // ---------------------------------------------------------------- living display fish

        const ushort FishBasinCat = 1086, LiveFishCat = 1087, FisherShelter = 2002;

        /// <summary>A stocked fish raw node, a fisher's shelter within its radius (distance 2) and a stand next to both.</summary>
        static (RawNode Raw, God.Sim.Unified.Building Shelter, int Stand) FishLayout(PrimitiveFixture f)
        {
            var g = f.Grid;
            foreach (var r in f.U.RawNodes.Where(x => x.Kind == 0 && x.Ware == (short)Ware.Fish).OrderBy(x => x.Id))
                for (int sh = 0; sh < g.Count; sh++)
                {
                    if (!g.IsLand(sh) || g.Distance(sh, r.Node) != 2 || !Motor.Passable(f.S, sh) || f.U.Index.Any(f.S, sh, SpatialKind.RawNode | SpatialKind.ForagePlace | SpatialKind.Building | SpatialKind.WaterPoint)) continue;
                    int stand = Enumerable.Range(0, g.Count).FirstOrDefault(v => v != sh && g.IsLand(v) && g.Distance(v, r.Node) == 1 && g.Distance(v, sh) == 1 && Motor.Passable(f.S, v), -1);
                    if (stand < 0) continue;
                    Materialise(f, r, 4);
                    var b = Build(f, FisherShelter, sh);
                    return (r, b, stand);
                }
            Assert.Fail("no fish layout"); return default;
        }

        static void ToDayEnd(PrimitiveFixture f)
        {
            var cal = SimCalendar.Of(f.S);
            long day = cal.Day(f.S.Tick);
            int k = 0;
            while (cal.Day(f.S.Tick) == day && k++ < 20000) { f.Step(); if (k % 500 == 0) Rest(f); }
            Assert.Greater(cal.Day(f.S.Tick), day, "a day ended");
        }

        [Test]
        public void Fixture_LiveFish_CapturedInWater_StockedInABasin_WatchedForFun_DiesWhenTheBasinRunsDry()
        {
            var f = World();
            var (raw, shelter, stand) = FishLayout(f);
            var a = f.Person(0);
            SendAway(f, shelter.Node, a);
            f.Place(a, stand); f.U.Index.MarkDirty();
            var cap = T(TargetKind.RawNode, raw.Id);
            int stock = raw.Stock;
            // the basin is installed at the fisher's shelter (made at the pottery: recipe 1086; the chain is CatalogueMechanicsTests' generic recipe case)
            Assert.AreEqual(Ware.FishBasin, Cat.Building(2056).Recipes.Single(r => r.Id == FishBasinCat).Outputs[0].Ware);
            int basin = Give(f, a, Ware.FishBasin, 1);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, shelter.Id), basin, 2), "install the basin");
            var fx = T(TargetKind.Fixture, basin);
            var box = Fixtures.ContainerOf(f.U, basin);
            Assert.IsNotNull(box, "the basin is a container");
            Assert.AreEqual(MotorStatus.NotEnough, Use(f, a, fx, 0, 3), "nothing to watch in an empty basin");
            // capture needs water in a carried vessel
            Assert.AreEqual(MotorStatus.NotEnough, Use(f, a, cap, 0, 2), "no water: no living capture");
            Assert.AreEqual(stock, raw.Stock);
            Give(f, a, Ware.WaterJug, 1); Give(f, a, Ware.Water, 2);
            long t0 = f.S.Tick;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, cap, 0, 2), "capture a fish alive into the jug's water");
            Assert.AreEqual(Cat.Object(LiveFishCat).Interactions.Single().Ticks, f.S.Tick - t0, 1);
            Assert.AreEqual(stock - 1, raw.Stock, "one unit of the node's stock");
            Assert.AreEqual(1, CarryCount(a, Ware.LiveFish));
            Assert.AreEqual(0, CarryCount(a, Ware.Fish), "never an edible fish lot at the same time");
            Assert.AreEqual(0, Cat.Object(LiveFishCat).Nutrition);
            // water in, fish in, watch
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, fx, CarryLot(a, Ware.Water), 1), "fill the basin");
            Assert.AreEqual(2, BinCount(f, box.Bin, Ware.Water));
            Assert.AreEqual(MotorStatus.NotEnough, Use(f, a, fx, 0, 3), "water but no fish: nothing to watch");
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, fx, CarryLot(a, Ware.LiveFish), 1), "stock the fish");
            Assert.AreEqual(1, BinCount(f, box.Bin, Ware.LiveFish));
            Needs.Apply(f.S, a, NeedChannel.Fun, 800);
            int fun = f.Rec(a).NeedOf(NeedChannel.Fun);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, fx, 0, 3), "watch the fish");
            Assert.Less(f.Rec(a).NeedOf(NeedChannel.Fun), fun, "Fun relieved");
            Assert.AreEqual(2, BinCount(f, box.Bin, Ware.Water), "watching spends no water");
            Assert.AreEqual(MotorStatus.Blocked, Use(f, a, fx, 0, 2), "a stocked basin is not uninstalled");
            var save = SaveFile.FromJson(SaveFile.From(f.Sim, "fish").ToJson()).ToSim();
            Assert.AreEqual(f.Sim.StateHash(), save.StateHash(), "a kept fish is saved state");
            // a day in water: it lives
            ToDayEnd(f);
            Assert.AreEqual(1, BinCount(f, box.Bin, Ware.LiveFish), "kept in water overnight");
            // the water taken out: at the day's end it dies, as one raw fish where it lay
            int water = Goods.BinById(f.S.Population, box.Bin).Lots.First(l => !l.Empty && l.Ware == Ware.Water).Id;
            Assert.AreEqual(MotorStatus.Accepted, Take(f, a, T(TargetKind.Lot, water), quantity: 2), "take the water back into the jug");
            Assert.AreEqual(MotorStatus.NotEnough, Use(f, a, fx, 0, 3), "a dry basin: nothing to watch");
            ToDayEnd(f);
            Assert.AreEqual(0, BinCount(f, box.Bin, Ware.LiveFish), "out of water it died");
            Assert.AreEqual(1, BinCount(f, box.Bin, Ware.Fish), "as one raw fish in the basin");
            var led = f.S.Population.Ledger;
            Assert.AreEqual(1, led.ProducedBy(ProduceReason.Collected, Ware.LiveFish));
            Assert.AreEqual(1, led.ConsumedBy(ConsumeReason.Died, Ware.LiveFish));
            Assert.AreEqual(1, led.ProducedBy(ProduceReason.Carcass, Ware.Fish));
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void Fixture_LiveFish_CarriedWithoutWater_DiesAtTheDayEnd_WithWaterLives()
        {
            var f = World();
            var (raw, shelter, stand) = FishLayout(f);
            var a = f.Person(0); var b = f.Person(1);
            SendAway(f, shelter.Node, a, b);
            f.Place(a, stand); f.Place(b, stand); f.U.Index.MarkDirty();
            Give(f, a, Ware.WaterJug, 1); Give(f, a, Ware.Water, 1);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.RawNode, raw.Id), 0, 2), "capture");
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.RawNode, raw.Id), 0, 2), "a second one");
            Assert.AreEqual(2, CarryCount(a, Ware.LiveFish), "two living fish, each its own lot");
            // one is handed over by dropping it and the other person taking it up: that person carries no water
            int one = CarryLot(a, Ware.LiveFish);
            Assert.AreEqual(MotorStatus.Accepted, Drop(f, a, one));
            Assert.AreEqual(MotorStatus.Accepted, Take(f, b, T(TargetKind.Lot, one)), "picked up dry");
            Assert.AreEqual(0, Vessels.Held(b));
            ToDayEnd(f);
            Assert.AreEqual(1, CarryCount(a, Ware.LiveFish), "in the jug's water it lives");
            Assert.AreEqual(0, CarryCount(b, Ware.LiveFish), "carried dry it died");
            Assert.AreEqual(1, CarryCount(b, Ware.Fish), "and is a raw fish in the same hands");
            var led = f.S.Population.Ledger;
            Assert.AreEqual(2, led.ProducedBy(ProduceReason.Collected, Ware.LiveFish));
            Assert.AreEqual(1, led.ConsumedBy(ConsumeReason.Died, Ware.LiveFish));
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void Capture_Rows_AreCatalogueRows_WithAHandler()
        {
            Assert.IsTrue(EffectRegistry.Table.IsRegistered(EffectKind.Capture));
            var fish = Cat.Object(LiveFishCat);
            Assert.AreEqual(Ware.LiveFish, fish.Ware);
            var cap = fish.Interactions.Single();
            Assert.AreEqual(TargetKind.RawNode, cap.TargetKind);
            Assert.AreEqual(1012, cap.TargetCat, "from the fish node");
            Assert.AreEqual(FisherShelter, cap.Effects[0].C, "within the fisher's shelter's radius");
            var basin = Cat.Object(FishBasinCat);
            Assert.IsTrue(Fixtures.IsFurnishing(InteractionBook.Default, basin.Ware));
            Assert.AreEqual(8, Fixtures.ContainerCap(InteractionBook.Default, basin.Ware));
            Assert.AreEqual(EffectKind.Capture, basin.Interactions.Single(r => r.Slot == 3).Effects[0].Kind, "watching needs a kept fish");
            Assert.AreEqual(Ware.Fish, LiveAnimals.DeadOf(Ware.LiveFish));
        }
    
        // ---------------------------------------------------------------- CatalogueMechanicsTests' generic row cases (coast rows)

        /// <summary>A Transport row: the vessel (the row's C object) installed at a ferry yard's berth sails to a port; operator and vessel arrive.</summary>
        public static void VoyageRow(ushort cat, InteractionDef row)
        {
            var e = row.Effects[0];
            Assert.AreEqual(TargetKind.Node, row.TargetKind);
            Assert.AreEqual(cat, e.C, "the row sails its own object");
            var f = World();
            var (ya, pb) = Berths(f, 20);
            var yard = Build(f, FerryYard, ya);
            var port = Build(f, Port, pb);
            var a = f.Person(0);
            SendAway(f, ya, a);
            f.Place(a, Enumerable.Range(0, 6).Select(d => f.Grid.Neighbour(ya, d)).First(n => n >= 0 && Motor.Passable(f.S, n))); f.U.Index.MarkDirty();
            int v = Give(f, a, Cat.Object(cat).Ware, 1);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, yard.Id), v, 2), "moor it");
            int ticks = SailTicks(f, a, pb, row.Slot, out var st);
            Assert.AreEqual(MotorStatus.Accepted, st, "sail " + CatId.Code(cat));
            Assert.AreEqual(row.Ticks + WaterRoutes.Steps(f.Grid, ya, pb) * e.B, ticks, 1);
            Assert.IsTrue(Fixtures.InstalledIn(f.S, port, v));
            Assert.AreEqual(1, f.Grid.Distance(a.Node, pb));
            Assert.IsEmpty(Bad(f));
        }

        /// <summary>A Capture row on a raw node: with water in a carried jug, one unit of the node's stock is carried away alive.</summary>
        public static void CaptureRow(ushort cat, InteractionDef row)
        {
            Assert.AreEqual(TargetKind.RawNode, row.TargetKind);
            var f = World();
            var (raw, shelter, stand) = FishLayout(f);
            Assert.AreEqual(row.Effects[0].C, shelter.Cat);
            var a = f.Person(0);
            SendAway(f, shelter.Node, a);
            f.Place(a, stand); f.U.Index.MarkDirty();
            int stock = raw.Stock;
            var live = (Ware)row.Effects[0].A;
            Assert.AreEqual(MotorStatus.NotEnough, Use(f, a, T(TargetKind.RawNode, raw.Id), 0, row.Slot), "no water carried");
            Give(f, a, Ware.WaterJug, 1); Give(f, a, Ware.Water, 1);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.RawNode, raw.Id), 0, row.Slot), "capture " + CatId.Code(cat));
            Assert.AreEqual(row.Effects[0].B, CarryCount(a, live));
            Assert.AreEqual(stock - row.Effects[0].B, raw.Stock);
            Assert.IsEmpty(Bad(f));
        }
    
        // ---------------------------------------------------------------- husbandry: living identity

        [Test]
        public void Fixture_Shearing_KeepsTheSameSheep_TwoWool_NoSheepConsumedOrMade()
        {
            const ushort Pen = 2058;
            var f = World();
            int v = InteriorFree(f);
            var pen = Build(f, Pen, v);
            var a = f.Person(0);
            SendAway(f, v, a);
            f.Place(a, f.Grid.Neighbour(v, 0)); f.U.Index.MarkDirty();
            int sheep = Give(f, a, Ware.Sheep, 1);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, pen.Id), sheep, 1), "lead the sheep onto the bench");
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, pen.Id), 0, 3), "shear");
            var outBin = Goods.BinById(f.S.Population, Workstations.OutputBin(pen));
            Assert.AreEqual(sheep, outBin.Lots.Single(l => !l.Empty && l.Ware == Ware.Sheep).Id, "the same animal (its lot id) comes back");
            Assert.AreEqual(2, BinCount(f, outBin.Id, Ware.Wool));
            var led = f.S.Population.Ledger;
            Assert.AreEqual(0, led.ConsumedBy(ConsumeReason.ProcessInput, Ware.Sheep), "not consumed");
            Assert.AreEqual(0, led.ProducedBy(ProduceReason.Crafted, Ware.Sheep), "not remade");
            Assert.AreEqual(2, led.ProducedBy(ProduceReason.Crafted, Ware.Wool));
            Assert.AreEqual(1, Workstations.Kept(Cat.Building(Pen).Recipes.Single(), Ware.Sheep));
            // taken out again on its lead, and shorn a second time: still the same animal
            Assert.AreEqual(MotorStatus.Accepted, Take(f, a, T(TargetKind.Lot, sheep)), "lead it out");
            Assert.AreEqual(1, CarryCount(a, Ware.Sheep));
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void Slaughter_StillConsumesTheAnimal_ByANamedReason()
        {
            var hut = Cat.Building(2004);
            foreach (var r in hut.Recipes.Where(r => r.Inputs.Any(q => UnifiedGoods.Led(q.Ware))))
                Assert.AreEqual(0, Workstations.Kept(r, r.Inputs.First(q => UnifiedGoods.Led(q.Ware)).Ware), r.Id + ": slaughter keeps nothing alive (ProcessInput)");
        }
    
        [Test]
        public void Fixture_Ferry_CarriesAPassengerAboard_TheOperatorWorksTheCrossing()
        {
            var f = World();
            var g = f.Grid;
            var (ya, pb) = Berths(f, 20);
            var yard = Build(f, FerryYard, ya);
            var port = Build(f, Port, pb);
            var a = f.Person(0); var b = f.Person(1);
            SendAway(f, ya, a, b);
            int stand = Enumerable.Range(0, 6).Select(d => g.Neighbour(ya, d)).First(n => n >= 0 && Motor.Passable(f.S, n));
            f.Place(a, stand); f.Place(b, stand); f.U.Index.MarkDirty();
            int ferry = Give(f, a, Ware.Ferry, 1);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, yard.Id), ferry, 2), "moor it");
            var board = Cat.Object(FerryCat).Interactions.Single(r => r.TargetKind == TargetKind.Fixture && r.Effects[0].Kind == EffectKind.Occupy);
            Assert.AreEqual(4, board.Effects[0].A, "four places aboard (provisional)");
            Assert.AreEqual(MotorStatus.Accepted, Use(f, b, T(TargetKind.Fixture, ferry), 0, board.Slot), "the passenger boards");
            Assert.AreEqual(yard.Id, Occupancy.Of(f.U, b.Id).Building);
            int carried = Give(f, b, Ware.Stone, 2);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Node, pb), 0, 1), "the operator sails");
            Assert.IsTrue(Fixtures.InstalledIn(f.S, port, ferry));
            Assert.AreEqual(1, g.Distance(b.Node, pb), "the passenger landed beside the port");
            Assert.AreEqual(a.Node, b.Node, "on the operator's landing node");
            var rec = Occupancy.Of(f.U, b.Id);
            Assert.IsNotNull(rec, "still aboard");
            Assert.AreEqual(port.Id, rec.Building);
            Assert.AreEqual(ferry, rec.Fixture);
            Assert.IsTrue(port.Occupants.Contains(b.Id)); Assert.IsFalse(yard.Occupants.Contains(b.Id));
            Assert.AreEqual(2, CarryCount(b, Ware.Stone), "with what they carry");
            Assert.AreEqual(MotorStatus.Occupied, Use(f, a, T(TargetKind.Fixture, ferry), 0, 2), "a boarded vessel is not taken out of the water");
            f.Step(1);
            Assert.IsNotNull(Occupancy.Of(f.U, b.Id), "the next tick keeps them aboard (within touch of the berth)");
            Assert.IsEmpty(Bad(f));
        }
    }
}
