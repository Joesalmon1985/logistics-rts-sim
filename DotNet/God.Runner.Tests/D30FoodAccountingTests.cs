using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;

namespace God.Runner.Tests
{
    /// <summary>D30 WP1 (owner): explicit food accounting. Every made-food recipe output states its servings in the catalogue; under
    /// <c>D18.FoodAccounting</c> 1 (the runner default) a recipe gives exactly those servings, with no portions multiplier and so no
    /// compounding through successive recipes; a made food keeps the catalogue's days, then spoils as a recorded sink.</summary>
    [Parallelizable(ParallelScope.None)]
    public class D30FoodAccountingTests
    {
        static int Nut(Ware w) => God.Sim.Unified.Catalogue.OfWare(w)?.Nutrition ?? 0;

        [Test]
        public void D30_Food_Static_EveryMadeFoodOutputStatesServings_NoFoodToFoodGain()
        {
            // the static audit: every made-food output has servings (exactly what the catalogue says); a recipe that turns made
            // food into made food never outputs more nutrition than its inputs contain (also the catalogue validator's
            // FoodServings audit); raw -> food rows are listed
            int rows = 0, foodToFood = 0;
            TestContext.WriteLine("| recipe | inputs (nutrition) | output | servings | out nutrition | legacy x6 nutrition |");
            foreach (var b in God.Sim.Unified.Catalogue.Buildings)
                foreach (var r in b.Recipes)
                    foreach (var q in r.Outputs)
                    {
                        if (!Workstations.IsMadeFood(q.Ware)) continue;
                        rows++;
                        Assert.Greater(q.Servings, 0, $"recipe {r.Id}: made food {q.Ware} has no servings");
                        int inNut = r.Inputs.Sum(i => i.Count * Nut(i.Ware));
                        bool ff = r.Inputs.Any(i => Workstations.IsMadeFood(i.Ware));
                        TestContext.WriteLine($"| {r.Id} | {string.Join(" + ", r.Inputs.Select(i => i.Count + " " + i.Ware))} ({inNut}) | {q.Ware} | {q.Servings} | {q.Servings * Nut(q.Ware)} | {q.Count * 6 * Nut(q.Ware)} |");
                        if (!ff) continue;
                        foodToFood++;
                        // no compounding: a food -> food recipe never outputs more nutrition than its food inputs contain
                        int outNut = r.Outputs.Where(x => Workstations.IsMadeFood(x.Ware)).Sum(x => x.Servings * Nut(x.Ware));
                        Assert.LessOrEqual(outNut, inNut, $"recipe {r.Id}: servings x nutrition exceed the food inputs'");
                    }
            Assert.Greater(rows, 10); Assert.Greater(foodToFood, 5);
            // every made food produced by a recipe has a catalogue keeping time (provisional values)
            foreach (var b in God.Sim.Unified.Catalogue.Buildings)
                foreach (var r in b.Recipes)
                    foreach (var q in r.Outputs)
                        if (Workstations.IsMadeFood(q.Ware)) Assert.Greater((int)God.Sim.Unified.Catalogue.OfWare(q.Ware).KeepDays, 0, q.Ware + " keep days");
        }

        [Test]
        public void D30_Food_Explicit_IgnoresPortions_LegacyKeepsThem()
        {
            var bread = God.Sim.Unified.Catalogue.Buildings.SelectMany(b => b.Recipes).First(r => r.Id == 1029).Outputs.First(q => q.Ware == Ware.Bread);
            var ration = God.Sim.Unified.Catalogue.Buildings.SelectMany(b => b.Recipes).First(r => r.Id == 1030).Outputs.First(q => q.Ware == Ware.Ration);
            foreach (int portions in new[] { 1, 6 })
            {
                var e = PrimitiveFixture.Create(61, 1, t => { t.Unification.D18.MadeFoodPortions = portions; t.Unification.D18.FoodAccounting = 1; });
                Assert.AreEqual((int)bread.Servings, Workstations.OutCount(e.S, bread), "explicit bread, portions " + portions);
                Assert.AreEqual((int)ration.Servings, Workstations.OutCount(e.S, ration), "explicit ration, portions " + portions);
                var l = PrimitiveFixture.Create(61, 1, t => t.Unification.D18.MadeFoodPortions = portions);
                Assert.AreEqual(portions > 1 ? bread.Count * portions : bread.Count, Workstations.OutCount(l.S, bread), "legacy bread, portions " + portions);
                Assert.AreEqual(portions > 1 ? ration.Count * portions : ration.Count, Workstations.OutCount(l.S, ration), "legacy ration, portions " + portions);
            }
            // a non-food output is its count under both
            var charcoal = God.Sim.Unified.Catalogue.Buildings.SelectMany(b => b.Recipes).First(r => r.Id == 1051).Outputs[0];
            Assert.AreEqual(charcoal.Count, Workstations.ExplicitOut(charcoal));
        }

        [Test]
        public void D30_Food_MadeFoodSpoilsOnTheCatalogueDay_RecordedSink()
        {
            // explicit: bread keeps the catalogue's days, then spoils from the carry as Consumed(Spoiled); the ledger balances throughout
            var f = PrimitiveFixture.Create(61, 1, t => t.Unification.D18.FoodAccounting = 1);
            Rest(f);
            int keep = HeuristicPolicy.KeepDays(f.S, Ware.Bread);
            Assert.AreEqual((int)God.Sim.Unified.Catalogue.OfWare(Ware.Bread).KeepDays, keep, "catalogue keep days");
            var legacy = PrimitiveFixture.Create(61, 1);
            TestContext.WriteLine($"bread keeps {keep} days explicit, {HeuristicPolicy.KeepDays(legacy.S, Ware.Bread)} legacy (-1 = keeps)");
            var a = f.Person(0);
            long spoiled0 = f.S.Population.Ledger.ConsumedBy(ConsumeReason.Spoiled, Ware.Bread);
            int lot = Goods.Produce(f.S, null, Holder.Carry(a.Id), Ware.Bread, 3, (int)SimCalendar.Of(f.S).Day(f.S.Tick) + keep /* PhysFx.SpoilDayOf */, 0, Owner.None, ProduceReason.Crafted, a.Id, 0);
            Assert.Greater(lot, 0);
            Assert.IsEmpty(Bad(f));
            int day = SimCalendar.Of(f.S).TicksPerDay;
            for (int d = 0; d < keep - 1; d++) P23CropTests.Pass(f, day);
            Assert.AreEqual(3, CarryCount(a, Ware.Bread), "still good before its day");
            for (int d = 0; d < 3; d++) P23CropTests.Pass(f, day);
            Assert.AreEqual(0, CarryCount(a, Ware.Bread), "spoiled after its day");
            Assert.AreEqual(3, f.S.Population.Ledger.ConsumedBy(ConsumeReason.Spoiled, Ware.Bread) - spoiled0, "the spoilage is a recorded sink");
            Assert.IsEmpty(Bad(f));
        }
    }
}
