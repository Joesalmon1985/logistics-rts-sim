using System;
using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using God.Train.Bound;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;

namespace God.Runner.Tests
{
    /// <summary>D28 batch 2 / owner addendum A3: the chain-bound calculator (<c>god-train chain-bound</c>) cross-checked against a scripted
    /// fixture that executes the wheat -> bread chain perfectly with the real catalogue and measures the same ratio.</summary>
    [Parallelizable(ParallelScope.None)]
    public class D28BoundTests
    {
        static readonly ushort Farm = ChainBound.B(33), Bakery = ChainBound.B(11), Hearth = ChainBound.B(54);

        [Test]
        public void D28_Bound_PerfectBreadChain_MatchesTheCalculator()
        {
            // everything adjacent to one stand (no walking), logs and water handed over, eating not counted, no tools, no practice,
            // 6 portions: one plot of wheat tended twice (6 wheat since set C, D29; two plots of 3 before), 3 charcoal burnt, 3 batches of bread (1029). The busy ticks of every scripted
            // USE and TAKE per bread nutrition must match the calculator's (same flags, distances 0) within 10%.
            const int Portions = 6;
            var f = PrimitiveFixture.Create(61, 2, t =>
            {
                t.Unification.UN5.PracticeGain = 0;
                t.Unification.D18.MadeFoodPortions = Portions;
                t.Population.CarryWeight = 60; t.Unification.UN5.CarryStrength = 60; // room for the bread made (setting down is not chain work)
            });
            Rest(f);
            int stand = -1;
            for (int x = 0; x < f.Grid.Count && stand < 0; x++)
            {
                if (!Interior(f, x, 4) || !Motor.Passable(f.S, x)) continue;
                stand = x;
            }
            Assert.GreaterOrEqual(stand, 0);
            var a = f.Person(0);
            SendAway(f, stand, a);
            var farm = Build(f, Farm, f.Grid.Neighbour(stand, 0));
            var bakery = Build(f, Bakery, f.Grid.Neighbour(stand, 2));
            var hearth = Build(f, Hearth, f.Grid.Neighbour(stand, 4));
            f.Place(a, stand);
            foreach (var l in a.Carry.Where(l => !l.Empty).ToList()) Goods.Consume(f.S, null, Holder.Carry(a.Id), l.Id, l.Count, ConsumeReason.Eaten, a.Id); // setup: empty hands
            f.U.Index.MarkDirty();
            var fT = T(God.Sim.Unified.TargetKind.Building, farm.Id); var bT = T(God.Sim.Unified.TargetKind.Building, bakery.Id); var hT = T(God.Sim.Unified.TargetKind.Building, hearth.Id);
            byte Slot(ushort b, EffectKind k) => ChainBound.Row(b, k).Slot;
            long busy = 0;
            void Do(Func<MotorStatus> act, string what)
            {
                long t0 = f.S.Tick;
                Assert.AreEqual(MotorStatus.Accepted, act(), what);
                busy += f.S.Tick - t0;
            }
            void SetDown(Ware w) { int lot; while ((lot = CarryLot(a, w)) != 0) Assert.AreEqual(MotorStatus.Accepted, Drop(f, a, lot)); }
            int day = SimCalendar.Of(f.S).TicksPerDay;

            // the field: a seed laid out and planted on 1 plot (set C, D29: 6 wheat a tended plot; 2 plots of 3 before), tended on 2 days,
            // harvested, the harvest taken: the 6 wheat the 3 batches use, as the calculator counts the crop work per wheat
            const int Plots = 1;
            for (int k = 0; k < Plots; k++)
            {
                int seed = Give(f, a, Ware.WheatSeed, 1);
                Do(() => Use(f, a, fT, seed, Slot(Farm, EffectKind.WorkInput)), "seed on the bench");
                Do(() => Use(f, a, fT, 0, Slot(Farm, EffectKind.Plant)), "plant");
            }
            for (int d = 0; d < 2; d++)
            {
                P23CropTests.Pass(f, day);
                for (int k = 0; k < Plots; k++) Do(() => Use(f, a, fT, 0, Slot(Farm, EffectKind.Tend)), "tend, day " + d);
            }
            P23CropTests.Pass(f, (int)(f.U.Crops.Max(c => c.Ripe) - f.S.Tick));
            for (int k = 0; k < Plots; k++) Do(() => Use(f, a, fT, 0, Slot(Farm, EffectKind.Harvest)), "harvest");
            while (BinCount(f, Workstations.OutputBin(farm)) > 0) Do(() => Take(f, a, fT), "take the harvest");
            Assert.AreEqual(6, CarryCount(a, Ware.Wheat), "one tended plot of 6 wheat (set C)");
            SetDown(Ware.WheatSeed); SetDown(Ware.Wheat);

            // three batches: charcoal burnt from 2 logs, then bread from 2 wheat, 1 water and the charcoal
            int made = 0;
            for (int k = 0; k < 3; k++)
            {
                int logs = Give(f, a, Ware.Log, 2);
                Do(() => Use(f, a, hT, logs, Slot(Hearth, EffectKind.WorkInput)), "logs on the hearth");
                Do(() => Use(f, a, hT, 0, Slot(Hearth, EffectKind.RecipeWork), 1051), "burn charcoal");
                Do(() => Take(f, a, hT), "take the charcoal");
                int wheat = Give(f, a, Ware.Wheat, 2); // the harvest's own wheat, set down after counting (handed back 2 a batch)
                Do(() => Use(f, a, bT, wheat, Slot(Bakery, EffectKind.WorkInput)), "wheat on the bench");
                // water travels only in a vessel: it is put on the bench directly and its lay-out counted at the row's ticks
                GiveBin(f, Workstations.InputBin(bakery), Ware.Water, 1);
                busy += ChainBound.Row(Bakery, EffectKind.WorkInput).Ticks;
                int coal = CarryLot(a, Ware.Charcoal);
                Do(() => Use(f, a, bT, coal, Slot(Bakery, EffectKind.WorkInput)), "charcoal on the bench");
                Do(() => Use(f, a, bT, 0, Slot(Bakery, EffectKind.RecipeWork), 1029), "bake");
                while (BinCount(f, Workstations.OutputBin(bakery), Ware.Bread) > 0) { Do(() => Take(f, a, bT), "take the bread"); made += CarryCount(a, Ware.Bread); SetDown(Ware.Bread); }
            }
            Assert.AreEqual(3 * 2 * Portions, made, "3 batches of 2 bread x portions");

            double measured = made * (double)God.Sim.Unified.Catalogue.OfWare(Ware.Bread).Nutrition / busy;
            var p = new BoundParams
            {
                Portions = Portions, HandedRaw = true, NoEat = true,
                HomeField = 0, FieldBakery = 0, BakeryWater = 0, BakeryWood = 0, BakeryHearth = 0, FieldMill = 0, MillBakery = 0,
            };
            var bound = ChainBound.BreadDirect(p);
            TestContext.WriteLine($"fixture: {made} bread in {busy} busy ticks = {measured:0.000} per tick; calculator {bound.Ticks * 3:0} ticks for 3 batches = {bound.Marginal:0.000}");
            foreach (var x in bound.Parts) TestContext.WriteLine($"  {x.part}: {x.ticks:0.#}");
            Assert.AreEqual(bound.Marginal, measured, bound.Marginal * 0.10, "the perfect chain measured within 10% of the calculator");
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void D28_Bound_ReadsTheCatalogue()
        {
            // the calculator's inputs are the catalogue's: the crop's yield formula is the sim's, the farm's rows, bread's nutrition
            var r = God.Sim.Unified.Catalogue.Building(Farm).Recipes.First(x => x.Crop);
            var wheat = r.Outputs.First(q => q.Ware == Ware.Wheat);
            var f = PrimitiveFixture.Create(61, 2);
            for (int t = 0; t <= 3; t++) Assert.AreEqual(Crops.Yield(f.S, r, wheat, t, 2), ChainBound.YieldOf(r, wheat, t, 2), "tends " + t);
            var p = new BoundParams { Portions = 1 };
            var c = ChainBound.BreadDirect(p);
            Assert.AreEqual(2 * God.Sim.Unified.Catalogue.OfWare(Ware.Bread).Nutrition, c.Nutrition, "two bread a batch at 1 portion");
            var six = ChainBound.BreadDirect(new BoundParams { Portions = 6 });
            Assert.AreEqual(6 * c.Nutrition, six.Nutrition, "portions scale the made food");
            Assert.Greater(ChainBound.BreadFlour(new BoundParams { Portions = 6 }).Marginal, six.Marginal * 0.9, "flour bread is within reach of direct bread");
        }

        [Test]
        public void D28_Scenario_FarmsN_AddsFarms_LeavesTheRestUnchanged()
        {
            // R140: farms:N places N more farms per developed faction after every other building; everything else is placed as without it
            God.Train.Scenario.ScenarioCheck.Build(900001, God.Train.Scenario.ScenarioSpec.Parse("developed3,stock:2"), 12, out var s0);
            God.Train.Scenario.ScenarioCheck.Build(900001, God.Train.Scenario.ScenarioSpec.Parse("developed3,stock:2,farms:2"), 12, out var s2);
            var b0 = s0.Unification.Buildings.Select(b => (b.Cat, b.Node)).ToList();
            var b2 = s2.Unification.Buildings.Select(b => (b.Cat, b.Node)).ToList();
            CollectionAssert.IsSubsetOf(b0, b2, "every building of the plain scenario is placed the same");
            int farms0 = b0.Count(b => b.Cat == Farm), farms2 = b2.Count(b => b.Cat == Farm);
            Assert.Greater(farms2, farms0, "more farms");
            Assert.LessOrEqual(farms2 - farms0, 2 * 3, "at most 2 more per developed faction");
            Assert.IsTrue(b2.Skip(b0.Count).All(b => b.Cat == Farm), "only farms are added");
        }
    }
}
