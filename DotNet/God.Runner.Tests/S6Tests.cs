using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Unified;
using God.Train.Heuristic;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;

namespace God.Runner.Tests
{
    /// <summary>S6 (H15, P6): the runner's new-settlement observer (a cluster of 2+ buildings beyond every earlier settlement, 3+
    /// asleep in it), and the heuristic mind hashes its crowding and founding state.</summary>
    [Parallelizable(ParallelScope.None)]
    public class S6Tests
    {
        const ushort Shelter = 2005;

        [Test]
        public void Observer_FoundsANewSettlement_OnlyWhenTwoBuildingsAreSleptInByThree()
        {
            var f = Make(71, 3);
            var people = f.People().ToList();
            Assert.GreaterOrEqual(people.Count, 3);
            int v = FarFrom(f, people[0].Node);
            var obs = new SettlementObserver(); obs.Init(f.S);
            int homes = obs.All.Count;
            var a = Build(f, Shelter, v);
            obs.Night(f.S, 1);
            Assert.AreEqual(0, obs.FoundedCount, "one building is no settlement");
            var b = Build(f, Shelter, At(f, v, 2));
            a.Occupants.Add(people[0].Id); a.Occupants.Add(people[1].Id); // records set directly: an observer test, not behaviour
            obs.Night(f.S, 2);
            Assert.AreEqual(0, obs.FoundedCount, "two asleep are not enough");
            b.Occupants.Add(people[2].Id);
            obs.Night(f.S, 3);
            if (homes > 0 && obs.All.Take(homes).Any(h => h.LastBuildings > 0)) Assert.Inconclusive("the far node is within a start hall's radius in this fixture");
            Assert.AreEqual(1, obs.FoundedCount);
            Assert.AreEqual(1, obs.Surviving(3));
            a.Occupants.Clear(); b.Occupants.Clear();
            obs.Night(f.S, 4);
            Assert.AreEqual(1, obs.FoundedCount, "founded once");
            Assert.AreEqual(0, obs.Surviving(4), "empty on the last night: not surviving");
        }

        [Test]
        public void Mind_HashesCrowdingAndFounding()
        {
            var m = new HeuristicMind { Id = 5, P = new HeuristicPersonality() };
            var h0 = new StateHasher(); m.AddTo(ref h0);
            m.Crowd = 400; m.Frontier = 12;
            var h1 = new StateHasher(); m.AddTo(ref h1);
            Assert.AreNotEqual(h0.Value, h1.Value);
        }
    }
}
