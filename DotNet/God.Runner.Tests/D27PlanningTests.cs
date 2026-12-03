using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Population;
using God.Sim.Learning;
using God.Sim.Unified;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;
using TargetKind = God.Sim.Unified.TargetKind;
using UBuilding = God.Sim.Unified.Building;

namespace God.Runner.Tests
{
    /// <summary>R132 (D27.5 narrow planning fixes): heuristic-brain fixtures where a person autonomously smelts, plants and harvests.</summary>
    [Parallelizable(ParallelScope.None)]
    public class D27PlanningTests
    {
        const ushort SmeltingWorks = 2021, MetalWorkshop = 2017, Farm = 2033, SeedPlot = 2064;

        static int Interior0(PrimitiveFixture f) { for (int x = 0; x < f.Grid.Count; x++) if (Interior(f, x, 3) && Motor.Passable(f.S, x)) return x; Assert.Fail("interior node"); return -1; }

        static void Calm(PrimitiveFixture f, Npc a)
        {
            a.Drives[Drive.Hunger] = 100000; a.Drives[Drive.Fatigue] = 100000; a.Drives[Drive.Cold] = 0;
            for (int c = 0; c < NeedChannels.Extensions; c++) f.Rec(a).Needs[c] = 0; // fixture setup on the body: no need presses
        }

        [Test]
        public void R132_Brain_ToolPaysBack_SmeltsIronThenMakesTheAxe()
        {
            Assert.AreEqual((1, 1), SmeltRun(true), "two bars smelted (one Produced event), then the felling axe made");
            Assert.AreEqual(0, SmeltRun(false).axes, "without the R132 nested-make fix the axe goal is dropped once the ore is in the smelter's bin");
        }

        static (int bars, int axes) SmeltRun(bool on)
        {
            // autonomous (heuristic brain): one person beside a smelting works and a metal workshop, carrying 2 iron ore, 1 charcoal
            // and 1 log, who has felled by hand often enough that a felling axe pays back; it smelts the ore and makes the axe
            var f = PrimitiveFixture.Create(61, 2, t => t.Unification.Brain.Kind = BrainKind.Heuristic);
            Rest(f);
            int v = Interior0(f);
            Build(f, SmeltingWorks, v);
            int w = f.Grid.Neighbour(v, 1);
            Build(f, MetalWorkshop, w);
            var a = f.Person(0);
            SendAway(f, v, a);
            f.Place(a, f.Grid.Neighbour(v, 0));
            UnifiedLife.KnowAllRecipes(f.Rec(a).Brain);
            Give(f, a, Ware.IronOre, 2); Give(f, a, Ware.Charcoal, 1); Give(f, a, Ware.Log, 1);
            f.S.Tuning.Unification.UN6.Decide = 1;
            var pol = (HeuristicPolicy)f.S.Unification.BrainRuntime.Policy;
            pol.NestedMakes = on;
            int bars = 0, axes = 0;
            for (int k = 0; k < 4000 && axes == 0; k++)
            {
                Calm(f, a);
                var m = pol.MindOf(a.Id);
                if (m != null && !m.ToolableUses.ContainsKey((int)Ware.FellingAxe)) m.ToolableUses[(int)Ware.FellingAxe] = 20; // its past felling by hand (fixture memory)
                f.Step();
                bars = f.Of<Produced>().Count(e => e.Ware == Ware.IronBar && e.Reason == ProduceReason.Crafted);
                axes = f.Of<Produced>().Count(e => e.Ware == Ware.FellingAxe && e.Reason == ProduceReason.Crafted);
            }
            Assert.IsEmpty(Bad(f));
            return (bars, axes);
        }

        [Test]
        public void R132_Brain_HungerStanding_PlantsCarriedSeed_HarvestsWhenPassing()
        {
            // autonomous (heuristic brain): one person beside a farm, carrying a wheat seed and no food (Hunger a standing concern); it lays the
            // seed out and plants it (tends it if at the field a day on), and harvests the crop once it believes it ripe
            var (planted, tended, harvested) = FarmRun(true);
            Assert.AreEqual(1, planted, "the seed planted");
            TestContext.WriteLine("tends " + tended); // tending only when it happens to be at the field a day on (cheap): not asserted
            Assert.AreEqual(1, harvested, "the ripe crop harvested");
            var off = FarmRun(false);
            Assert.AreEqual(0, off.planted + off.harvested, "without the R132 crop route nobody plants");
        }

        static (int planted, int tended, int harvested) FarmRun(bool on)
        {
            var f = PrimitiveFixture.Create(61, 2, t => t.Unification.Brain.Kind = BrainKind.Heuristic);
            Rest(f);
            int v = Interior0(f);
            var b = Build(f, Farm, v);
            var a = f.Person(0);
            SendAway(f, v, a);
            f.Place(a, f.Grid.Neighbour(v, 0));
            UnifiedLife.KnowAllRecipes(f.Rec(a).Brain);
            f.S.Tuning.Unification.UN6.Decide = 1;
            var pol = (HeuristicPolicy)f.S.Unification.BrainRuntime.Policy;
            pol.CropRoute = on;
            // first it lives a while unhungry (learns water and food nearby), then it stands by the field again with a seed
            for (int k = 0; k < 600; k++) { Calm(f, a); f.Step(); }
            f.Place(a, f.Grid.Neighbour(v, 0));
            foreach (var l in a.Carry.Where(l => !l.Empty).ToList()) Goods.Consume(f.S, null, Holder.Carry(a.Id), l.Id, l.Count, ConsumeReason.Eaten, a.Id); // it ate what it stocked: no food in hand
            Give(f, a, Ware.WheatSeed, 1);
            f.U.Index.MarkDirty();
            int harvested = 0; bool passed = false;
            for (int k = 0; k < 9000 && harvested == 0; k++)
            {
                Calm(f, a);
                var crop = f.U.Crops.FirstOrDefault(x => x.Building == b.Id);
                if (!passed && crop != null && f.S.Tick >= crop.Ripe) { f.Place(a, f.Grid.Neighbour(v, 0)); f.U.Index.MarkDirty(); passed = true; } // it passes by its field once the crop is ripe
                f.Step();
                harvested = f.Of<CropHarvested>().Count(e => e.Building == b.Id);
            }
            Assert.IsEmpty(Bad(f));
            return (f.Of<CropPlanted>().Count(e => e.Building == b.Id && e.Actor == a.Id), (int)pol.CropsTended, harvested);
        }

        [Test]
        public void R133_Brain_HungerStanding_TakesSeedFromAStore_ThenPlants()
        {
            // autonomous (heuristic brain): one person beside a farm and an unaffiliated seed plot whose store holds wheat seed; it carries no
            // seed and no food (Hunger a standing concern). It takes a seed from the store (an ordinary withdrawal) and plants it.
            var (planted, fetched) = SeedRun(true);
            Assert.AreEqual(1, planted, "a seed taken from the store and planted");
            Assert.GreaterOrEqual(fetched, 1, "the seed was fetched by the crop route");
            Assert.AreEqual(0, SeedRun(false).planted, "without the R133 seed fetch nobody plants (the R132 route starts from a carried seed)");
        }

        static (int planted, long fetched) SeedRun(bool on)
        {
            var f = PrimitiveFixture.Create(61, 2, t => t.Unification.Brain.Kind = BrainKind.Heuristic);
            Rest(f);
            int v = Interior0(f);
            var b = Build(f, Farm, v);
            var sp = Build(f, SeedPlot, f.Grid.Neighbour(v, 1));
            Assert.Greater(Goods.Produce(f.S, null, Holder.Bin(sp.Storage), Ware.WheatSeed, 2, -1, 0, Owner.None, ProduceReason.Placed, 0, 0), 0, "seed in the store");
            var a = f.Person(0);
            SendAway(f, v, a);
            f.Place(a, f.Grid.Neighbour(v, 0));
            UnifiedLife.KnowAllRecipes(f.Rec(a).Brain);
            f.S.Tuning.Unification.UN6.Decide = 1;
            var pol = (HeuristicPolicy)f.S.Unification.BrainRuntime.Policy;
            pol.SeedFetch = on;
            for (int k = 0; k < 600; k++) { Calm(f, a); f.Step(); }
            f.Place(a, f.Grid.Neighbour(v, 0));
            foreach (var l in a.Carry.Where(l => !l.Empty).ToList()) Goods.Consume(f.S, null, Holder.Carry(a.Id), l.Id, l.Count, ConsumeReason.Eaten, a.Id); // it ate what it stocked: no food in hand
            f.U.Index.MarkDirty();
            int planted = 0;
            for (int k = 0; k < 3000 && planted == 0; k++)
            {
                Calm(f, a);
                f.Step();
                planted = f.Of<CropPlanted>().Count(e => e.Building == b.Id && e.Actor == a.Id);
            }
            Assert.IsEmpty(Bad(f));
            return (planted, pol.SeedsFetched);
        }
    }
}
