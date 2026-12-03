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
    /// P2-2 (owner: water is finite and physical; design docs/unification/catalogue/P2_TIERS_DESIGN.md 4.1, 4.3): water lives only in
    /// vessels, on test books (the generated catalogue plus a test jug, a test basin and the carried-water rows), so the mechanic holds
    /// whatever the catalogue contains. Fill draws at a fresh point up to the vessels' room and the carry's weight; carried water is
    /// drunk or washed with one unit at a time; water set down is poured away; a vessel that leaves the carry pours what the rest cannot
    /// hold; a basin holds water up to its capacity and is used one unit at a time; water goes into no store. The ledger balances
    /// (Drawn = Drunk + Washed + ProcessInput + Poured + held) and Water-1 holds throughout. Scripted fixture mechanics; no brain.
    /// </summary>
    [Parallelizable(ParallelScope.None)]
    public class P22WaterTests
    {
        const ushort WaterCat = 1039, TestJug = 1991, TestBasin = 1992, Hall = 2001, Carpenter = 2055;
        const Ware JugWare = Ware.Kindling; // unused by any game since stage 3: a free ware for the test vessel
        const Ware BasinWare = Ware.Rock;   // never hauled in a unified game: a free ware for the test basin
        const short JugHolds = 4, BasinHolds = 6;
        const byte FillSlot = 3, DrinkSlot = 1, WashSlot = 2, BasinDeposit = 1, BasinUninstall = 2, BasinWash = 3;

        static InteractionBook Book()
        {
            var fill = new InteractionDef(TargetKind.WaterPoint, WaterCat, FillSlot, SourceReq.Tool, TestJug, 1, 20, new EffectDef(EffectKind.Fill, (short)Ware.Water, JugHolds));
            var jug = new ObjectDef(TestJug, JugWare, true, 2, 0, 0, 0, new ToolMul[0], new[] { fill });
            var basin = new ObjectDef(TestBasin, BasinWare, true, 4, 0, 0, 0, new ToolMul[0], new[]
            {
                new InteractionDef(TargetKind.Fixture, TestBasin, BasinDeposit, SourceReq.Ware, (int)Ware.Water, 1, 10, new EffectDef(EffectKind.Deposit, (short)Ware.Water, BasinHolds)),
                new InteractionDef(TargetKind.Fixture, TestBasin, BasinUninstall, SourceReq.EmptyHand, 0, 1, 15, new EffectDef(EffectKind.Install, 1)),
                new InteractionDef(TargetKind.Fixture, TestBasin, BasinWash, SourceReq.EmptyHand, 0, 1, 20, new EffectDef(EffectKind.DrinkWash, 1, 400)),
            });
            var drink = new InteractionDef(TargetKind.Self, 0, DrinkSlot, SourceReq.Ware, (int)Ware.Water, 0, 20, new EffectDef(EffectKind.DrinkWash, 0, 400));
            var wash = new InteractionDef(TargetKind.Self, 0, WashSlot, SourceReq.Ware, (int)Ware.Water, 0, 20, new EffectDef(EffectKind.DrinkWash, 1, 400));
            return new InteractionBook(Cat.Objects.Concat(new[] { jug, basin }), Cat.Buildings, drink, wash);
        }

        static PrimitiveFixture World(int strength = 40)
        {
            var f = PrimitiveFixture.Create(61, 2, t =>
            {
                t.Unification.Needs.ActiveMask = 0xFFF;
                t.Population.CarryWeight = strength; t.Unification.UN5.CarryStrength = strength;
            });
            Rest(f);
            f.UseTables(Book(), EffectRegistry.Table);
            return f;
        }

        static int StandNear(PrimitiveFixture f, int node)
        {
            var g = f.Grid;
            for (int n = 0; n < g.Count; n++) if (g.IsLand(n) && g.Distance(n, node) <= 1 && Motor.Passable(f.S, n)) return n;
            return -1;
        }

        /// <summary>The person stands in reach of the first fresh (or salt) water point with a standing place; returns the point.</summary>
        static WaterPoint AtPoint(PrimitiveFixture f, Npc a, bool fresh = true)
        {
            var w = f.U.WaterPoints.FirstOrDefault(x => x.Fresh == fresh && StandNear(f, x.Node) >= 0);
            Assert.IsNotNull(w, (fresh ? "a fresh" : "a salt") + " water point with a standing place");
            f.Place(a, StandNear(f, w.Node)); f.U.Index.MarkDirty();
            return w;
        }

        static int Jug(PrimitiveFixture f, Npc a) => Give(f, a, JugWare, 1);

        static MotorStatus Fill(PrimitiveFixture f, Npc a, WaterPoint w, int jug) => Use(f, a, T(TargetKind.WaterPoint, w.Id), jug, FillSlot);

        static long Ledger(PrimitiveFixture f, ProduceReason r) => f.S.Population.Ledger.ProducedBy(r, Ware.Water);
        static long Spent(PrimitiveFixture f, ConsumeReason r) => f.S.Population.Ledger.ConsumedBy(r, Ware.Water);

        /// <summary>Water anywhere: carries, ground and bins.</summary>
        static int Held(PrimitiveFixture f)
        {
            var p = f.S.Population;
            int n = p.Npcs.Sum(x => Vessels.Held(x)) + p.Lots.Where(g => g.Lot.Ware == Ware.Water).Sum(g => g.Lot.Count);
            foreach (var b in p.Bins) n += b.Lots.Where(l => !l.Empty && l.Ware == Ware.Water).Sum(l => l.Count);
            return n;
        }

        static void Balanced(PrimitiveFixture f)
        {
            long drawn = Ledger(f, ProduceReason.Drawn);
            long gone = Spent(f, ConsumeReason.Drunk) + Spent(f, ConsumeReason.Washed) + Spent(f, ConsumeReason.ProcessInput) + Spent(f, ConsumeReason.Poured);
            Assert.AreEqual(drawn - gone, Held(f), "Drawn - Drunk - Washed - ProcessInput - Poured == held");
            Assert.IsEmpty(Bad(f), "invariants (Water-1 among them)");
        }

        // ---------------------------------------------------------------- fill

        [Test]
        public void Fill_FreshPointOnly_UpToTheVessel()
        {
            var f = World();
            var a = f.Person(0);
            SendAway(f, 0, a);
            var w = AtPoint(f, a);
            Assert.AreEqual(0, PopulationModule.Room(f.S, a, Ware.Water), "no vessel: no room for water");
            Assert.AreEqual(MotorStatus.NoInteraction, Use(f, a, T(TargetKind.WaterPoint, w.Id), 0, FillSlot), "no vessel in hand: no fill row matches");
            int jug = Jug(f, a);
            Assert.AreEqual(JugHolds, Vessels.CapOf(f.U.Book, JugWare));
            Assert.AreEqual(MotorStatus.Accepted, Fill(f, a, w, jug));
            Assert.AreEqual(JugHolds, CarryCount(a, Ware.Water), "filled to what the jug holds");
            Assert.AreEqual(JugHolds, Ledger(f, ProduceReason.Drawn), "booked as drawn");
            Assert.IsTrue(UnifiedGoods.OriginOf(f.S, CarryLot(a, Ware.Water), out var o) && o.SourceKind == OriginSource.WaterPoint && o.SourceId == w.Id, "its origin is the point");
            Assert.AreEqual(MotorStatus.NoRoom, Fill(f, a, w, jug), "a full jug draws no more");
            Assert.AreEqual(JugHolds, CarryCount(a, Ware.Water));
            int jug2 = Jug(f, a);
            Assert.AreEqual(MotorStatus.Accepted, Fill(f, a, w, jug2), "a second vessel adds its room");
            Assert.AreEqual(2 * JugHolds, CarryCount(a, Ware.Water));
            Balanced(f);
        }

        [Test]
        public void Fill_SaltRefused_WeightBinds()
        {
            var f = World(strength: 5);
            var a = f.Person(0);
            SendAway(f, 0, a);
            int jug = Jug(f, a); // weight 2 (a legacy ware): 3 of the strength 5 remain
            var salt = f.U.WaterPoints.FirstOrDefault(x => !x.Fresh && StandNear(f, x.Node) >= 0);
            if (salt != null)
            {
                f.Place(a, StandNear(f, salt.Node)); f.U.Index.MarkDirty();
                Assert.AreEqual(MotorStatus.NoInteraction, Fill(f, a, salt, jug), "salt water is not drawn");
                Assert.AreEqual(0, CarryCount(a, Ware.Water));
            }
            var w = AtPoint(f, a);
            Assert.AreEqual(MotorStatus.Accepted, Fill(f, a, w, jug));
            Assert.AreEqual(3, CarryCount(a, Ware.Water), "the carry's strength binds before the jug's room");
            Balanced(f);
        }

        // ---------------------------------------------------------------- carried water

        [Test]
        public void Jug_Reusable_EmptiedThenRefilled_SameVessel()
        {
            // WP1 (D27): a container is reusable: the same jug lot is filled, emptied by use, and filled again; the ledger balances
            var f = World();
            var a = f.Person(0);
            SendAway(f, 0, a);
            var w = AtPoint(f, a);
            int jug = Jug(f, a);
            for (int round = 0; round < 2; round++)
            {
                Assert.AreEqual(MotorStatus.Accepted, Fill(f, a, w, jug), "fill " + round);
                Assert.AreEqual(JugHolds, CarryCount(a, Ware.Water));
                for (int i = 0; i < JugHolds; i++)
                {
                    Needs.Apply(f.S, a, NeedChannel.Thirst, 800);
                    Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Self, 0), CarryLot(a, Ware.Water), DrinkSlot), "drink " + round + "/" + i);
                }
                Assert.AreEqual(0, CarryCount(a, Ware.Water), "emptied");
                Assert.AreEqual(1, CarryCount(a, JugWare), "the jug itself stays");
            }
            Assert.AreEqual(2 * JugHolds, Ledger(f, ProduceReason.Drawn));
            Assert.AreEqual(2 * JugHolds, Spent(f, ConsumeReason.Drunk));
            Balanced(f);
        }

        [Test]
        public void CarriedWater_OneUnitPerUse_AJugIsNotAWell()
        {
            var f = World();
            var a = f.Person(0);
            SendAway(f, 0, a);
            var w = AtPoint(f, a);
            int jug = Jug(f, a);
            Assert.AreEqual(MotorStatus.Accepted, Fill(f, a, w, jug));
            for (int i = 0; i < JugHolds; i++)
            {
                bool drink = i % 2 == 0;
                var ch = drink ? NeedChannel.Thirst : NeedChannel.Hygiene;
                Needs.Apply(f.S, a, ch, 800);
                int lv = f.Rec(a).NeedOf(ch);
                Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Self, 0), CarryLot(a, Ware.Water), drink ? DrinkSlot : WashSlot), "use " + i);
                Assert.Less(f.Rec(a).NeedOf(ch), lv, ch + " fell");
                Assert.AreEqual(JugHolds - 1 - i, CarryCount(a, Ware.Water), "one unit per use");
            }
            Assert.AreEqual(JugHolds / 2, Spent(f, ConsumeReason.Drunk));
            Assert.AreEqual(JugHolds / 2, Spent(f, ConsumeReason.Washed));
            Assert.AreEqual(0, CarryLot(a, Ware.Water), "the jug is empty");
            Assert.AreEqual(MotorStatus.NoInteraction, Use(f, a, T(TargetKind.Self, 0), jug, DrinkSlot), "an empty jug relieves nothing: it is not a well");
            Balanced(f);
        }

        [Test]
        public void SetDown_Poured_VesselLeaving_PoursTheExcess()
        {
            var f = World();
            var a = f.Person(0); var b = f.Person(1);
            SendAway(f, 0, a);
            var w = AtPoint(f, a);
            Jug(f, a); Jug(f, a); // two jugs (one lot of two when the test ware stacks)
            Assert.AreEqual(MotorStatus.Accepted, Fill(f, a, w, CarryLot(a, JugWare)));
            Assert.AreEqual(2 * JugHolds, CarryCount(a, Ware.Water));
            // dropping two units: poured away, nothing lies on the ground
            var c = f.C(Prim.Drop, a, default, CarryLot(a, Ware.Water)); c.Quantity = 2;
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(c)); Run(f, a, true);
            Assert.AreEqual(2 * JugHolds - 2, CarryCount(a, Ware.Water));
            Assert.AreEqual(2, Spent(f, ConsumeReason.Poured), "poured");
            Assert.IsFalse(f.S.Population.Lots.Any(g => g.Lot.Ware == Ware.Water), "no water on the ground");
            // dropping one jug: the other holds 4 of the 6
            c = f.C(Prim.Drop, a, default, CarryLot(a, JugWare)); c.Quantity = 1;
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(c)); Run(f, a, false);
            Assert.AreEqual(1, CarryCount(a, JugWare));
            Assert.AreEqual(JugHolds, CarryCount(a, Ware.Water), "what the jug held beyond the rest ran away");
            Assert.AreEqual(4, Spent(f, ConsumeReason.Poured));
            Assert.AreEqual(1, GroundJugs(f), "the jug lies there, empty");
            // the last jug dropped: all of it
            Assert.AreEqual(MotorStatus.Accepted, Drop(f, a, CarryLot(a, JugWare)));
            Assert.AreEqual(0, CarryCount(a, Ware.Water));
            Assert.AreEqual(4 + JugHolds, Spent(f, ConsumeReason.Poured));
            Assert.AreEqual(2, GroundJugs(f));
            Balanced(f);
            // a death spills the carry: the water is poured, the jug lies on the ground
            f.Place(b, a.Node);
            var lying = f.S.Population.Lots.First(g => g.Lot.Ware == JugWare).Lot.Id;
            Assert.AreEqual(MotorStatus.Accepted, Take(f, b, T(TargetKind.Lot, lying), quantity: 1), "pick up a jug");
            Assert.AreEqual(MotorStatus.Accepted, Fill(f, b, w, CarryLot(b, JugWare)));
            PopulationModule.Kill(f.S, new EventBuffer { CurrentTick = f.S.Tick }, b, DeathCause.Accident);
            Assert.IsFalse(f.S.Population.Lots.Any(g => g.Lot.Ware == Ware.Water), "no water on the ground after the death spill");
            Assert.AreEqual(4 + 2 * JugHolds, Spent(f, ConsumeReason.Poured));
            Balanced(f);
        }

        [Test]
        public void Take_WithoutAVessel_NoRoom_StoreRefusesWater_BenchTakesIt()
        {
            var f = World();
            var a = f.Person(0);
            int v = -1;
            for (int x = 0; x < f.Grid.Count && v < 0; x++) if (Interior(f, x, 3) && Motor.Passable(f.S, x)) v = x;
            var bench = Build(f, Carpenter, v);
            var store = Build(f, 2005, f.Grid.Neighbour(v, 3)); // a woodcutter's shelter: a store
            SendAway(f, v, a);
            var w = AtPoint(f, a);
            int jug = Jug(f, a);
            Assert.AreEqual(MotorStatus.Accepted, Fill(f, a, w, jug));
            f.Place(a, NextToBoth(f, v, f.Grid.Neighbour(v, 3))); f.U.Index.MarkDirty();
            int water = CarryLot(a, Ware.Water);
            var storeRow = Cat.Building(2005).Interactions.First(r => r.TargetKind == TargetKind.Building && r.Effects[0].Kind == EffectKind.Deposit);
            Assert.AreEqual(MotorStatus.NoInteraction, Use(f, a, T(TargetKind.Building, store.Id), water, storeRow.Slot), "water goes into no store");
            var inRow = Cat.Building(Carpenter).Interactions.First(r => r.Effects[0].Kind == EffectKind.WorkInput);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, bench.Id), water, inRow.Slot), "water laid out on a bench (a recipe input)");
            Assert.AreEqual(JugHolds, BinCount(f, Workstations.InputBin(bench), Ware.Water));
            Balanced(f);
            // without a vessel it cannot be taken back; with the jug it can
            Assert.AreEqual(MotorStatus.Accepted, Drop(f, a, jug));
            Assert.AreEqual(MotorStatus.NoRoom, Take(f, a, T(TargetKind.Lot, BinLot(f, Workstations.InputBin(bench)))), "no vessel: no room");
            Assert.AreEqual(MotorStatus.Accepted, Take(f, a, T(TargetKind.Lot, jug)));
            Assert.AreEqual(MotorStatus.Accepted, Take(f, a, T(TargetKind.Lot, BinLot(f, Workstations.InputBin(bench)))), "into the jug");
            Assert.AreEqual(JugHolds, CarryCount(a, Ware.Water));
            Balanced(f);
        }

        static int NextToBoth(PrimitiveFixture f, int x, int y)
        {
            var g = f.Grid;
            for (int n = 0; n < g.Count; n++) if (n != x && n != y && g.IsLand(n) && g.Distance(n, x) <= 1 && g.Distance(n, y) <= 1 && Motor.Passable(f.S, n)) return n;
            Assert.Fail("no place next to both buildings"); return -1;
        }

        static int GroundJugs(PrimitiveFixture f) => f.S.Population.Lots.Where(g => g.Lot.Ware == JugWare).Sum(g => g.Lot.Count);

        static int BinLot(PrimitiveFixture f, int bin) => Goods.BinById(f.S.Population, bin).Lots.First(l => !l.Empty && l.Ware == Ware.Water).Id;

        // ---------------------------------------------------------------- a basin

        [Test]
        public void Basin_FilledToItsBrim_WashOneUnit_EmptyRefuses_UninstallNeedsItEmpty()
        {
            var f = World();
            var a = f.Person(0);
            int v = -1;
            for (int x = 0; x < f.Grid.Count && v < 0; x++) if (Interior(f, x, 3) && Motor.Passable(f.S, x)) v = x;
            var hall = Build(f, Hall, v);
            SendAway(f, v, a);
            var w = AtPoint(f, a);
            int jug = Jug(f, a);
            Assert.AreEqual(MotorStatus.Accepted, Fill(f, a, w, jug));
            f.Place(a, f.Grid.Neighbour(v, 0)); f.U.Index.MarkDirty();
            int basin = Give(f, a, BasinWare, 1);
            var install = Cat.Building(Hall).Interactions.First(r => r.Effects.Count > 0 && r.Effects[0].Kind == EffectKind.Install && r.Effects[0].A == 0);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, hall.Id), basin, install.Slot), "install the basin");
            var fx = T(TargetKind.Fixture, basin);
            var box = Fixtures.ContainerOf(f.U, basin);
            Assert.IsNotNull(box, "a water container");
            Assert.AreEqual(MotorStatus.NotEnough, Use(f, a, fx, 0, BasinWash), "empty: nothing to wash with");
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, fx, CarryLot(a, Ware.Water), BasinDeposit), "pour the jug in");
            Assert.AreEqual(JugHolds, Vessels.InBin(f.S, box.Bin));
            f.Place(a, StandNear(f, w.Node)); f.U.Index.MarkDirty();
            Assert.AreEqual(MotorStatus.Accepted, Fill(f, a, w, jug));
            f.Place(a, f.Grid.Neighbour(v, 0)); f.U.Index.MarkDirty();
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, fx, CarryLot(a, Ware.Water), BasinDeposit), "pour in up to the brim");
            Assert.AreEqual(BasinHolds, Vessels.InBin(f.S, box.Bin), "filled to its capacity");
            Assert.AreEqual(2 * JugHolds - BasinHolds, CarryCount(a, Ware.Water), "the rest stays in the jug");
            Assert.AreEqual(MotorStatus.Full, Use(f, a, fx, CarryLot(a, Ware.Water), BasinDeposit), "a full basin takes no more");
            Balanced(f);
            Needs.Apply(f.S, a, NeedChannel.Hygiene, 800);
            int lv = f.Rec(a).NeedOf(NeedChannel.Hygiene);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, fx, 0, BasinWash), "wash at home");
            Assert.Less(f.Rec(a).NeedOf(NeedChannel.Hygiene), lv);
            Assert.AreEqual(BasinHolds - 1, Vessels.InBin(f.S, box.Bin), "one unit used");
            Assert.AreEqual(MotorStatus.Blocked, Use(f, a, fx, 0, BasinUninstall), "a basin holding water is not taken down");
            for (int i = 1; i < BasinHolds; i++) Assert.AreEqual(MotorStatus.Accepted, Use(f, a, fx, 0, BasinWash));
            Assert.AreEqual(MotorStatus.NotEnough, Use(f, a, fx, 0, BasinWash), "used up");
            Assert.AreEqual(BasinHolds, Spent(f, ConsumeReason.Washed));
            Balanced(f);
        }

        [Test]
        public void WaterOne_FlagsWaterOutsideVessels()
        {
            var f = World();
            Assert.IsEmpty(Bad(f));
            Goods.Produce(f.S, null, Holder.Ground(f.Person(0).Node), Ware.Water, 1, -1, 0, Owner.None, ProduceReason.Placed, 0, 0);
            Assert.IsTrue(Bad(f).Any(x => x.StartsWith("Water-1")), "water lying on the ground breaks Water-1");
        }
    }
}
