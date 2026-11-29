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
        public void Observer_FoundsANewSettlement_WhenPeopleMoveToTwoBuildingsBeyondTheirHome()
        {
            var f = Make(71, 3);
            var people = f.People().ToList();
            Assert.GreaterOrEqual(people.Count, 3);
            int home = people[0].Node, v = FarFrom(f, home);
            var obs = new SettlementObserver { HomeDays = 2 }; obs.Init(f.S);
            // records set directly below: an observer test, not behaviour
            var h1 = Build(f, Shelter, At(f, home, 1)); var h2 = Build(f, Shelter, At(f, home, 3));
            h1.Occupants.Add(people[0].Id); h1.Occupants.Add(people[1].Id); h2.Occupants.Add(people[2].Id);
            obs.Night(f.S, 1);
            Assert.AreEqual(0, obs.FoundedCount, "a cluster of the first days is a home settlement");
            h1.Occupants.Clear(); h2.Occupants.Clear();
            var a = Build(f, Shelter, v);
            a.Occupants.Add(people[0].Id); a.Occupants.Add(people[1].Id); a.Occupants.Add(people[2].Id);
            obs.Night(f.S, 3);
            Assert.AreEqual(0, obs.FoundedCount, "one building is no settlement");
            var b = Build(f, Shelter, At(f, v, 2));
            a.Occupants.Remove(people[2].Id); b.Occupants.Add(people[2].Id);
            obs.Night(f.S, 4);
            Assert.AreEqual(1, obs.FoundedCount, "2 buildings beyond the home, 3 asleep who slept at home before");
            Assert.AreEqual(1, obs.Surviving(4));
            a.Occupants.Clear(); b.Occupants.Clear();
            obs.Night(f.S, 5);
            Assert.AreEqual(1, obs.FoundedCount, "founded once");
            Assert.AreEqual(0, obs.Surviving(5), "empty on the last night: not surviving");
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
