using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Population;
using God.Sim.Learning;
using God.Sim.Unified;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;

namespace God.Runner.Tests
{
    /// <summary>
    /// D18 producer thirst (30 Nov): a person in reach of a water point it cannot see (its 16 entity slots filled by nearer lots and
    /// people at a crowded dwelling) must go to another node within reach, not step away at random and walk back to the same crowded
    /// node forever. Scripted fixture mechanics with the heuristic brain deciding (never autonomous evidence).
    /// </summary>
    [Parallelizable(ParallelScope.None)]
    public class D18ThirstTests
    {
        static void SetNeed(PrimitiveFixture f, Npc n, NeedChannel ch, int v) => f.Rec(n).Needs[(int)ch - NeedChannels.FirstExtension] = (short)v;

        [Test]
        public void D18_Thirst_InReachButHidden_GoesToAnotherNodeWithinReach()
        {
            var f = PrimitiveFixture.Create(81, 2, t => t.Unification.Brain.Kind = BrainKind.Heuristic);
            Rest(f);
            int v = -1;
            for (int x = 0; x < f.Grid.Count && v < 0; x++) if (Interior(f, x, 5) && Motor.Passable(f.S, x) && World.WaterAt(f.U, x) == null) v = x;
            Assert.GreaterOrEqual(v, 0, "an interior node");
            var well = Build(f, 2010, v); // a well: a fresh water point on its node, used from a neighbour
            var wp = f.U.WaterPoints.Single(w => w.Building == well.Id);
            // the well's ring: r0 (the near side) and r3 (the far side) open; r1, r2, r4, r5 closed by buildings
            int[] r = Enumerable.Range(0, 6).Select(d => f.Grid.Neighbour(v, d)).ToArray();
            foreach (int k in new[] { 1, 2, 4, 5 }) Build(f, 2005, r[k]);
            Assert.IsTrue(Motor.Passable(f.S, r[0]) && Motor.Passable(f.S, r[3]), "r0 and r3 open");
            Assert.IsFalse(Motor.Passable(f.S, r[1]) || Motor.Passable(f.S, r[5]), "r0's ring neighbours closed");
            var a = f.Person(0);
            SendAway(f, v, a);
            f.S.Tuning.Unification.UN6.Decide = 1;
            // it sees the water point first from the far side, not thirsty
            f.Place(a, r[3]);
            for (int k = 0; k < 5; k++) { Quiet(f, a, 0); f.Step(); }
            f.Place(a, FarFrom(f, v)); // and spends the next hours elsewhere
            for (int k = 0; k < 300; k++) { Quiet(f, a, 0); f.Step(); }
            Assert.IsFalse(f.Of<WaterUsed>().Any(e => e.Actor == a.Id), "not yet thirsty");
            // the near side becomes a crowded dwelling floor: 16 lots on r0 fill every entity slot there (they are nearer than the water)
            var wares = new[] { Ware.Plank, Ware.Brick, Ware.Iron, Ware.Mortar, Ware.Bronze, Ware.Pottery, Ware.Steel, Ware.Leather, Ware.Cloth, Ware.Breastplate, Ware.Helmet, Ware.BigShield, Ware.SmallShield, Ware.LightArmour, Ware.Bread, Ware.Kindling };
            for (int k = 0; k < 16; k++) f.Ground(r[0], wares[k % wares.Length], 1);
            Assert.GreaterOrEqual(f.S.Population.Lots.Count(g => g.Node == r[0]), 16, "16 lots on r0");
            // thirsty, two nodes out beyond the crowded near side: the nearest node within reach is r0
            int outside = f.Grid.Neighbour(r[0], 0);
            Assert.AreEqual(2, f.Grid.Distance(outside, v));
            f.Place(a, outside);
            int drank = -1, atR0 = 0;
            for (int k = 0; k < 600 && drank < 0; k++)
            {
                Quiet(f, a, 900);
                f.Step();
                if (a.Node == r[0]) atR0++;
                if (f.Of<WaterUsed>().Any(e => e.Actor == a.Id)) drank = k;
            }
            TestContext.WriteLine("drank at tick " + drank + ", ticks at the crowded node " + atR0);
            Assert.Greater(atR0, 0, "it came to the crowded node first");
            Assert.GreaterOrEqual(drank, 0, "it went round to the far side within reach and drank");
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void D18_Thirst_HiddenFromEveryNodeWithinReach_TurnsToAnotherWater()
        {
            // the same crowded well, but r0 is its only open side: no node within reach shows it, so the person must give it up for a
            // while (as a refused target) and drink elsewhere (a second well it knows, or other water)
            var f = PrimitiveFixture.Create(81, 2, t => t.Unification.Brain.Kind = BrainKind.Heuristic);
            Rest(f);
            int v = -1;
            for (int x = 0; x < f.Grid.Count && v < 0; x++) if (Interior(f, x, 5) && Motor.Passable(f.S, x) && World.WaterAt(f.U, x) == null) v = x;
            var well1 = Build(f, 2010, v);
            var wp1 = f.U.WaterPoints.Single(w => w.Building == well1.Id);
            int[] r = Enumerable.Range(0, 6).Select(d => f.Grid.Neighbour(v, d)).ToArray();
            int outside = f.Grid.Neighbour(r[0], 0);
            // the second well, 7 nodes from the first and farther from the person's start than the first
            int v2 = -1;
            for (int x = 0; x < f.Grid.Count && v2 < 0; x++)
                if (Interior(f, x, 3) && Motor.Passable(f.S, x) && World.WaterAt(f.U, x) == null && f.Grid.Distance(x, v) == 7 && f.Grid.Distance(x, outside) >= 7) v2 = x;
            Assert.GreaterOrEqual(v2, 0, "a second well site");
            var well2 = Build(f, 2010, v2);
            var wp2 = f.U.WaterPoints.Single(w => w.Building == well2.Id);
            var a = f.Person(0);
            SendAway(f, v, a);
            f.S.Tuning.Unification.UN6.Decide = 1;
            // it sees both wells, not thirsty (the first from r0, before the ring closes)
            f.Place(a, r[0]);
            for (int k = 0; k < 5; k++) { Quiet(f, a, 0); f.Step(); }
            f.Place(a, f.Grid.Neighbour(v2, 0));
            for (int k = 0; k < 5; k++) { Quiet(f, a, 0); f.Step(); }
            f.Place(a, FarFrom(f, v));
            for (int k = 0; k < 300; k++) { Quiet(f, a, 0); f.Step(); }
            Assert.IsFalse(f.Of<WaterUsed>().Any(e => e.Actor == a.Id), "not yet thirsty");
            foreach (int k in new[] { 1, 2, 3, 4, 5 }) Build(f, 2005, r[k]);
            var wares = new[] { Ware.Plank, Ware.Brick, Ware.Iron, Ware.Mortar, Ware.Bronze, Ware.Pottery, Ware.Steel, Ware.Leather, Ware.Cloth, Ware.Breastplate, Ware.Helmet, Ware.BigShield, Ware.SmallShield, Ware.LightArmour, Ware.Bread, Ware.Kindling };
            for (int k = 0; k < 16; k++) f.Ground(r[0], wares[k], 1);
            f.Place(a, outside);
            int drank = -1, atR0 = 0;
            for (int k = 0; k < 600 && drank < 0; k++)
            {
                Quiet(f, a, 900);
                f.Step();
                if (a.Node == r[0]) atR0++;
                if (f.Of<WaterUsed>().Any(e => e.Actor == a.Id)) drank = k;
            }
            TestContext.WriteLine("drank at tick " + drank + ", ticks at the crowded node " + atR0);
            Assert.Greater(atR0, 0, "it came to the crowded first well");
            Assert.GreaterOrEqual(drank, 0, "within half a day it gave that well up and drank elsewhere");
            int at = f.Of<WaterUsed>().First(e => e.Actor == a.Id).Point;
            TestContext.WriteLine("drank at water point " + at + " (second well " + wp2.Id + ")");
            Assert.AreNotEqual(wp1.Id, at, "not at the hidden well (at the second well or another water it found)");
            Assert.IsEmpty(Bad(f));
        }

        /// <summary>Only thirst presses (fixture setup on the body).</summary>
        static void Quiet(PrimitiveFixture f, Npc a, int thirst)
        {
            a.Drives[Drive.Hunger] = 100000; a.Drives[Drive.Fatigue] = 100000; a.Drives[Drive.Cold] = 0;
            for (int c = 0; c < NeedChannels.Extensions; c++) f.Rec(a).Needs[c] = 0;
            SetNeed(f, a, NeedChannel.Thirst, thirst);
        }
    }
}
