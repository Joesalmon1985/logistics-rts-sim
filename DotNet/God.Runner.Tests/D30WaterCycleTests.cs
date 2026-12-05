using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using God.Train.Bound;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;
using Cat = God.Sim.Unified.Catalogue;
using TargetKind = God.Sim.Unified.TargetKind;

namespace God.Runner.Tests
{
    /// <summary>
    /// D30 WP1 (owner: reusable vessels and physically accounted water): one full water cycle on the real catalogue (the WaterJug and
    /// its Fill row, the Water object's drink row, the bakery's recipe 1029), driven only by the primitive controls (USE, TAKE, DROP).
    /// Water is created only at a declared source (a fresh water point, booked <c>Drawn</c>, up to the vessel's room), leaves only by
    /// <c>Drunk</c>, <c>Poured</c> or <c>ProcessInput</c> in exact units, the ledger balances at every step, and the same jug lot is
    /// empty afterwards and filled again.
    /// </summary>
    [Parallelizable(ParallelScope.None)]
    public class D30WaterCycleTests
    {
        const byte DrinkSlot = 1;

        static long Drawn(PrimitiveFixture f) => f.S.Population.Ledger.ProducedBy(ProduceReason.Drawn, Ware.Water);
        static long Spent(PrimitiveFixture f, ConsumeReason r) => f.S.Population.Ledger.ConsumedBy(r, Ware.Water);

        static int Held(PrimitiveFixture f)
        {
            var p = f.S.Population;
            int n = p.Npcs.Sum(x => Vessels.Held(x)) + p.Lots.Where(g => g.Lot.Ware == Ware.Water).Sum(g => g.Lot.Count);
            foreach (var b in p.Bins) n += b.Lots.Where(l => !l.Empty && l.Ware == Ware.Water).Sum(l => l.Count);
            return n;
        }

        static void Balanced(PrimitiveFixture f, string at)
        {
            long gone = Spent(f, ConsumeReason.Drunk) + Spent(f, ConsumeReason.Washed) + Spent(f, ConsumeReason.ProcessInput) + Spent(f, ConsumeReason.Poured);
            Assert.AreEqual(Drawn(f) - gone, Held(f), at + ": Drawn - Drunk - Washed - ProcessInput - Poured == held");
            foreach (ProduceReason r in System.Enum.GetValues(typeof(ProduceReason)))
                if (r != ProduceReason.Drawn) Assert.AreEqual(0, f.S.Population.Ledger.ProducedBy(r, Ware.Water), at + ": water created only by Drawn (not " + r + ")");
            Assert.IsEmpty(Bad(f), at + ": invariants (ledger, Water-1)");
        }

        [Test]
        public void D30_Water_FullCycle_RealCatalogue_ReusableJug()
        {
            var f = PrimitiveFixture.Create(61, 2, t =>
            {
                t.Unification.Needs.ActiveMask = 0xFFF;
                t.Population.CarryWeight = 40; t.Unification.UN5.CarryStrength = 40;
            });
            Rest(f);
            var a = f.Person(0);
            var jugDef = Cat.OfWare(Ware.WaterJug);
            var fillRow = jugDef.Interactions.First(r => r.Effects.Count > 0 && r.Effects[0].Kind == EffectKind.Fill);
            int holds = Vessels.CapOf(f.U.Book, Ware.WaterJug);
            Assert.AreEqual(fillRow.Effects[0].B, holds, "the jug holds what its Fill row states");
            Assert.AreEqual(0, jugDef.Uses, "WaterJug Uses 0: the jug never wears (no Wear consumption)");

            // a fresh water point with a standing place, and a bakery in reach of another standing place
            var w = f.U.WaterPoints.First(x => x.Fresh && f.Grid.IsLand(Stand(f, x.Node)));
            int v = -1;
            for (int x = 0; x < f.Grid.Count && v < 0; x++) if (Interior(f, x, 4) && Motor.Passable(f.S, x) && f.Grid.Distance(x, w.Node) > 3) v = x;
            Assert.GreaterOrEqual(v, 0);
            SendAway(f, v, a);
            var bakery = Build(f, ChainBound.B(11), f.Grid.Neighbour(v, 2));
            foreach (var l in a.Carry.Where(l => !l.Empty).ToList()) Goods.Consume(f.S, null, Holder.Carry(a.Id), l.Id, l.Count, ConsumeReason.Eaten, a.Id); // setup: empty hands
            var wT = T(TargetKind.WaterPoint, w.Id); var bT = T(TargetKind.Building, bakery.Id);
            void AtPoint() { f.Place(a, Stand(f, w.Node)); f.U.Index.MarkDirty(); }
            void AtBakery() { f.Place(a, v); f.U.Index.MarkDirty(); }

            // 1. no vessel: no water
            AtPoint();
            Assert.AreEqual(MotorStatus.NoInteraction, Use(f, a, wT, 0, fillRow.Slot), "no vessel in hand: the Fill row does not match");
            int jug = Give(f, a, Ware.WaterJug, 1);
            Balanced(f, "start");

            // 2. fill: created at the declared source, up to the vessel
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, wT, jug, fillRow.Slot), "fill");
            Assert.AreEqual(holds, CarryCount(a, Ware.Water), "filled to the jug's capacity");
            Assert.AreEqual(holds, Drawn(f), "booked Drawn");
            Assert.AreEqual(MotorStatus.NoRoom, Use(f, a, wT, jug, fillRow.Slot), "a full jug draws no more");
            Balanced(f, "filled");

            // 3. drunk: one unit
            Needs.Apply(f.S, a, NeedChannel.Thirst, 800);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Self, 0), CarryLot(a, Ware.Water), DrinkSlot), "drink from the jug");
            Assert.AreEqual(holds - 1, CarryCount(a, Ware.Water)); Assert.AreEqual(1, Spent(f, ConsumeReason.Drunk));
            Balanced(f, "drunk");

            // 4. poured: one unit set down runs away
            var c = f.C(Prim.Drop, a, default, CarryLot(a, Ware.Water)); c.Quantity = 1;
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(c)); Run(f, a, true);
            Assert.AreEqual(holds - 2, CarryCount(a, Ware.Water)); Assert.AreEqual(1, Spent(f, ConsumeReason.Poured));
            Assert.IsFalse(f.S.Population.Lots.Any(g => g.Lot.Ware == Ware.Water), "no water on the ground");
            Balanced(f, "poured");

            // 5. a recipe input: the rest laid out on the bakery's bench; bread 1029 uses exactly its one unit (ProcessInput)
            AtBakery();
            byte Slot(EffectKind k) => ChainBound.Row(ChainBound.B(11), k).Slot;
            int rest = CarryCount(a, Ware.Water);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, bT, CarryLot(a, Ware.Water), Slot(EffectKind.WorkInput)), "water laid out on the bench");
            Assert.AreEqual(rest, BinCount(f, Workstations.InputBin(bakery), Ware.Water));
            int wheat = Give(f, a, Ware.Wheat, 2);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, bT, wheat, Slot(EffectKind.WorkInput)));
            int coal = Give(f, a, Ware.Charcoal, 1);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, bT, coal, Slot(EffectKind.WorkInput)));
            Balanced(f, "laid out");
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, bT, 0, Slot(EffectKind.RecipeWork), 1029), "bake");
            Assert.AreEqual(1, Spent(f, ConsumeReason.ProcessInput), "the recipe used one unit");
            Assert.AreEqual(rest - 1, BinCount(f, Workstations.InputBin(bakery), Ware.Water));
            Balanced(f, "baked");

            // 6. the leftover taken back into the same jug, drunk; the jug is empty and still the same lot
            while (BinCount(f, Workstations.InputBin(bakery), Ware.Water) > 0)
            {
                int lot = Goods.BinById(f.S.Population, Workstations.InputBin(bakery)).Lots.First(l => !l.Empty && l.Ware == Ware.Water).Id;
                Assert.AreEqual(MotorStatus.Accepted, Take(f, a, T(TargetKind.Lot, lot)), "back into the jug");
            }
            while (CarryCount(a, Ware.Water) > 0)
            {
                Needs.Apply(f.S, a, NeedChannel.Thirst, 800);
                Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Self, 0), CarryLot(a, Ware.Water), DrinkSlot));
            }
            Assert.AreEqual(jug, CarryLot(a, Ware.WaterJug), "the same jug lot");
            Assert.AreEqual(1, CarryCount(a, Ware.WaterJug));
            Assert.AreEqual(MotorStatus.NoInteraction, Use(f, a, T(TargetKind.Self, 0), jug, DrinkSlot), "an empty jug relieves nothing");
            Balanced(f, "emptied");

            // 7. refilled: the same vessel, to its capacity again
            AtPoint();
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, wT, jug, fillRow.Slot), "refill");
            Assert.AreEqual(holds, CarryCount(a, Ware.Water));
            Assert.AreEqual(2 * holds, Drawn(f));
            Assert.AreEqual(holds, Spent(f, ConsumeReason.Drunk) + Spent(f, ConsumeReason.Poured) + Spent(f, ConsumeReason.ProcessInput), "every unit of the first fill left by Drunk, Poured or ProcessInput");
            Balanced(f, "refilled");
        }

        static int Stand(PrimitiveFixture f, int node)
        {
            var g = f.Grid;
            for (int n = 0; n < g.Count; n++) if (g.IsLand(n) && g.Distance(n, node) <= 1 && Motor.Passable(f.S, n)) return n;
            return 0;
        }
    }
}
