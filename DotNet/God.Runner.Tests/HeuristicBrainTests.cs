using System.Linq;
using God.Sim;
using God.Sim.Unified;
using God.Train.Heuristic;
using NUnit.Framework;

namespace God.Runner.Tests
{
    /// <summary>
    /// D14 H0-H3: the heuristic reference brain behind the policy seam (Brain.Kind 3), its catalogue means-ends tables, and short
    /// headless runs of the real world. Mechanical/reference evidence only: nothing here is learned.
    /// </summary>
    [TestFixture]
    public class HeuristicBrainTests
    {
        [Test]
        public void H0_Kind3_BuildsTheHeuristicPolicy_NeverTrained()
        {
            var tuning = new SimTuning();
            tuning.Unification.Enabled = 1;
            tuning.Unification.Brain.Kind = BrainKind.Heuristic;
            var sim = GodSim.Create(new GameSetup(11, GameSetup.NoHuman, 2) { Population = true, StartNpcsPerFaction = 3 }, tuning);
            var rt = sim.State.Unification.BrainRuntime;
            Assert.That(rt.Policy, Is.InstanceOf<HeuristicPolicy>());
            Assert.That(rt.Kind, Is.EqualTo(BrainKind.Heuristic));
            var badge = Brain.Badge(sim.State);
            Assert.That(badge.Trained, Is.False);
            Assert.That(Brain.Report(sim.State), Does.Contain("HEURISTIC"));
        }

        [Test]
        public void H0_CatalogueMeans_AreReadFromTheCatalogueOnly()
        {
            var CatalogueMeans = new God.Sim.Unified.CatalogueMeans();
            // water relieves thirst through its catalogue row; logs come from a CollectRaw row needing the woodcutter's shelter
            Assert.That(CatalogueMeans.ByNeed[(int)NeedChannel.Thirst].Any(m => m.Cat == CatalogueMeans.WaterCat && m.Amount > 0));
            var log = CatalogueMeans.Producers(Ware.Log).Single(p => p.Effect == EffectKind.CollectRaw);
            Assert.That(log.NeedsBuilding, Is.EqualTo((ushort)2005));
            Assert.That(log.Radius, Is.GreaterThan(0));
            // every food the catalogue can forage has an Eat means; every raw ware has a design that collects it
            foreach (var f in CatalogueMeans.ForageFoods) Assert.That(CatalogueMeans.ByNeed[(int)NeedChannel.Hunger].Any(m => m.Source == f), f.ToString());
            Assert.That(CatalogueMeans.RawWares.Count, Is.EqualTo(14)); // D27 WP2 batch B: + cattle (pasture herd deposit); D27 WP2 batch A: + copper ore, tin ore (mountain deposits); P2-3: + wheat seed (seed plot deposit); P2-1: + reed (wetland deposit), + coal (mountain deposit); QW-B: + iron ore, gold ore (mountain deposits)
            foreach (var w in CatalogueMeans.RawWares) Assert.That(CatalogueMeans.Designs.Any(d => d.Collects == w && d.PlaceRow != null && d.LabourRow != null), w.ToString());
            // occupying a collection shelter relieves Energy, Warmth and Comfort (catalogue rows, as the V4 record measured);
            // E1b: and Safety and Social (every Occupy row: shelter; company only while another person occupies it)
            var wood = CatalogueMeans.Design(2005);
            Assert.That(wood.Occupy.Select(o => o.Channel), Is.EquivalentTo(new[] { NeedChannel.Energy, NeedChannel.Warmth, NeedChannel.Comfort, NeedChannel.Safety, NeedChannel.Social }));
        }

        [Test]
        public void H1_H2_H3_TwelvePersons_ThreeDays_Survive_Build_Collect_Deposit()
        {
            var r = HeuristicRun.Run(new HRunSpec { Seed = 500001, Days = 3 });
            Assert.That(r.AliveEnd, Is.EqualTo(12));
            Assert.That(r.SitesCompleted, Is.GreaterThanOrEqualTo(1));
            Assert.That(r.OccupancyEntered, Is.GreaterThan(0));
            Assert.That(r.Collected.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(r.Deposited.Values.Sum(), Is.GreaterThan(0));
            Assert.That(r.Drinks, Is.GreaterThan(0));
            // P1 / R90.1: sheep are herded (a Herd row), so the old "sheep cannot be carried" finding is gone
            Assert.That(r.Findings.Keys.Any(k => k.Contains("Sheep") && k.Contains("impossible")), Is.False);
        }

        [Test]
        public void H0_Deterministic_SameSeedSameHash()
        {
            var a = HeuristicRun.Run(new HRunSpec { Seed = 500003, Days = 1 });
            var b = HeuristicRun.Run(new HRunSpec { Seed = 500003, Days = 1 });
            Assert.That(a.Hash, Is.EqualTo(b.Hash));
            Assert.That(a.Decisions, Is.EqualTo(b.Decisions));
        }

        [Test]
        public void H0_MixedHeuristicAndNeuralPopulation_Runs_Deterministically()
        {
            var a = HeuristicRun.Run(new HRunSpec { Seed = 500002, Days = 1, Arm = "mixed" });
            var b = HeuristicRun.Run(new HRunSpec { Seed = 500002, Days = 1, Arm = "mixed" });
            Assert.That(a.DecisionsHeuristic, Is.GreaterThan(0));
            Assert.That(a.DecisionsOther, Is.GreaterThan(0));
            Assert.That(a.Hash, Is.EqualTo(b.Hash));
        }
    }
}
