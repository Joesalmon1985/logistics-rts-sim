using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using God.Sim;
using God.Sim.Population;
using God.Train.Heuristic;
using NUnit.Framework;

namespace God.Runner.Tests
{
    /// <summary>
    /// D28 WP2 batch 2 (W3-1): the living roster, the binary-search lookups and the dropped dead-holder scan are exact, and
    /// the per-tick cost no longer grows with the dead.
    /// </summary>
    [Parallelizable(ParallelScope.None)]
    public class D28RosterTests
    {
        static (HRunResult r, GodSim sim) Run(Dictionary<string, string> a, System.Action<GodSim> start = null)
        {
            var spec = HeuristicRun.FromArgs(a, 900001, "heuristic");
            GodSim sim = null;
            spec.OnStart = x => { sim = x; start?.Invoke(x); };
            var r = HeuristicRun.Run(spec);
            return (r, sim);
        }

        /// <summary>After a run with births and deaths, the roster equals the living, every lookup list holds unique ascending
        /// ids (which keeps the binary searches exact), and no dead body carries anything (U-C4, which the take and lot
        /// lookups rely on).</summary>
        [TestCase("developed3,stock:2", 0, 3)]
        [TestCase(null, 6, 12)]
        public void D28_Roster_Ids_DeadCarry_AfterRun(string scenario, int tribes, int days)
        {
            var a = new Dictionary<string, string> { ["days"] = days.ToString(), ["memo-check"] = "1" };
            if (scenario != null) a["scenario"] = scenario; else a["tribes"] = tribes.ToString();
            var (r, sim) = Run(a);
            var p = sim.State.Population; var u = sim.State.Unification;
            Assert.IsNotNull(r.Hash, "the run finished under every cross-check");
            Assert.IsTrue(p.LivingCheck && u.LookupCheck, "the cross-checks were on");
            CollectionAssert.AreEqual(p.Npcs.Where(n => n.Alive).ToList(), p.Living.Where(n => n.Alive).ToList());
            int dead = p.Npcs.Count(n => !n.Alive);
            TestContext.WriteLine("npcs " + p.Npcs.Count + " dead " + dead + " buildings " + u.Buildings.Count + " bins " + p.Bins.Count);
            if (scenario == null) Assert.Greater(dead, 0, "someone died, so the roster was compacted and the dead were skipped");
            void Ascending(string what, IList<int> ids) { for (int i = 1; i < ids.Count; i++) Assert.Less(ids[i - 1], ids[i], what + " ids ascending and unique at " + i); }
            Ascending("npcs", p.Npcs.Select(x => x.Id).ToList());
            Ascending("bins", p.Bins.Select(x => x.Id).ToList());
            Ascending("buildings", u.Buildings.Select(x => x.Id).ToList());
            Ascending("sites", u.Sites.Select(x => x.Id).ToList());
            Ascending("water points", u.WaterPoints.Select(x => x.Id).ToList());
            Ascending("forage places", u.ForagePlaces.Select(x => x.Id).ToList());
            if (scenario != null) { Assert.Greater(u.Buildings.Count, 10); Assert.Greater(p.Bins.Count, 10); }
            foreach (var n in p.Npcs.Where(n => !n.Alive)) Assert.IsTrue(n.Carry.All(l => l.Empty), "dead " + n.Id + " carries nothing");
            var bad = new List<string>(); God.Sim.Unified.UnifiedInvariants.Check(sim.State, bad);
            Assert.IsEmpty(bad.Where(b => b.StartsWith("U-C4")).ToList());
        }

        /// <summary>The draw key is the old key for every id below 4096, so no run of fewer people changes, and larger ids stop aliasing.</summary>
        [Test]
        public void D28_DrawKey_EqualsOldKeyBelow4096()
        {
            foreach (long tick in new long[] { 0, 1, 1199, 36_000_000, 1L << 30 })
            {
                for (int id = -5; id < 4096; id++) Assert.AreEqual(tick * 4096 + (id & 4095), DrawKey.TickId(tick, id));
                Assert.AreNotEqual(DrawKey.TickId(tick, 0), DrawKey.TickId(tick, 4096));
                Assert.AreNotEqual(DrawKey.TickId(tick, 5), DrawKey.TickId(tick, 4096 + 5));
            }
        }

        /// <summary>
        /// Audit T10: pad a 12-person world with 20,000 dead bodies (ids above everyone's, so nobody's draws change) and run a day.
        /// Before W3-1 every tick scanned all of them several times (the person loop, who-is-where, the spatial index, social
        /// contacts, life cycle). Now the roster skips them. The padded day may cost at most 3x the unpadded day plus 2 s, a
        /// generous bound: the old scans made it many times slower. The living run the same day in both worlds.
        /// </summary>
        [Test]
        public void D28_DeadPadding_DoesNotSlowTheTick()
        {
            var args = new Dictionary<string, string> { ["tribes"] = "1", ["days"] = "1" };
            Run(args); // warm up
            var sw = Stopwatch.StartNew();
            var (plain, simA) = Run(args);
            double tPlain = sw.Elapsed.TotalSeconds;
            sw.Restart();
            var (padded, simB) = Run(args, sim =>
            {
                var p = sim.State.Population;
                int node = p.Npcs[0].Node;
                for (int k = 0; k < 20000; k++)
                {
                    int id = p.NextNpcId + 100000 + k;
                    p.Npcs.Add(new Npc { Id = id, Alive = false, Node = node, Carry = new God.Sim.Population.ItemLot[p.Npcs[0].Carry.Length], DeathCause = DeathCause.Starvation });
                }
            });
            double tPadded = sw.Elapsed.TotalSeconds;
            TestContext.WriteLine($"plain {tPlain:F2} s, padded {tPadded:F2} s, living {simB.State.Population.Living.Count} of {simB.State.Population.Npcs.Count}");
            Assert.LessOrEqual(simB.State.Population.Living.Count, 40, "the roster holds the living, not the padding");
            Assert.Less(tPadded, 3 * tPlain + 2.0, "per-tick cost does not grow with the dead");
            // the living lived the same day (a birth takes the same NextNpcId in both worlds): same nodes and health
            var a = simA.State.Population.Npcs.Where(n => n.Alive).Select(n => (n.Id, n.Node, n.Health)).ToList();
            var b = simB.State.Population.Npcs.Where(n => n.Alive).Select(n => (n.Id, n.Node, n.Health)).ToList();
            CollectionAssert.AreEqual(a, b);
        }
    }
}
