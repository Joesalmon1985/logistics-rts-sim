using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Population;
using God.Sim.Social;
using God.Sim.Comms;
using God.Sim.Unified;
using God.Sim.Unified.Measure;
using NUnit.Framework;

namespace God.Runner.Tests
{
    /// <summary>
    /// UN8a-T9 (CF-02): the contested-resource measurement harness. It runs held-out seeds and layouts with each available arm and
    /// reports what the recorders measured; it asserts nothing about the values. The scripted arm is MECHANICAL (a fixture). Until UN6
    /// lands, the "untrained" row is a random-legal stand-in; the frozen and trained arms plug in through <see cref="PolicyArm"/> (UN6t-b).
    /// </summary>
    [Parallelizable(ParallelScope.None)]
    public class CF02HarnessTests
    {
        internal static List<ContestLayout> HeldOut() => new List<ContestLayout>
        {
            new ContestLayout(201, 0, 2, 1), new ContestLayout(202, 1, 2, 2), new ContestLayout(203, 2, 3, 1),
            new ContestLayout(204, 3, 3, 2), new ContestLayout(205, 4, 4, 1), new ContestLayout(206, 5, 4, 2),
        };

        [Test]
        public void CF02_Contested_Resource_Measured()
        {
            var arms = new IContestArm[] { new ScriptedContestArm(), new RandomLegalArm() };
            var layouts = HeldOut();
            var eps = ContestHarness.RunAll(arms, layouts, 600);
            Assert.AreEqual(arms.Length * layouts.Count, eps.Count);
            var rows = arms.Select(a => ContestRecorder.Measure(eps, a.Name)).ToList();
            Assert.IsTrue(rows[0].Mechanical, "the scripted fixture arm is labelled mechanical");
            Assert.IsFalse(rows[1].Mechanical);
            foreach (var r in rows) Assert.AreEqual(layouts.Count, r.Episodes);
            var table = ContestRecorder.Table(rows);
            StringAssert.Contains("MECHANICAL", table);
            // determinism: the same arm and layout give the same episode
            var again = ContestHarness.Run(new RandomLegalArm(), layouts[0], 600);
            Assert.AreEqual(eps[layouts.Count].Events.Count, again.Events.Count);
            TestContext.WriteLine("CF-02 harness, held-out seeds 201-206 (layouts 0-5, 2-4 persons, 1-2 goods), 600 ticks each. Values are reported, not required.");
            TestContext.WriteLine("Arms: scripted-fixture = MECHANICAL; random-legal = untrained stand-in (UN6 has not landed); frozen/trained: not available (UN6t-b plugs in via PolicyArm).");
            TestContext.WriteLine(table);
        }

        [Test]
        public void CF02_Recorder_Classifies_From_Events()
        {
            // a hand-built event stream (recorder unit test): 1 strikes 2 and 2 strikes back; 3 strikes 4, 4 walks away;
            // 5 promises 6 and hands nothing; 6 protests later
            var grid = PrimitiveFixture.Create(1, 1).S.Territory.Grid;
            int v = Enumerable.Range(0, grid.Count).First(x => grid.IsLand(x) && Enumerable.Range(0, 6).All(d => grid.Neighbour(x, d) >= 0 && grid.IsLand(grid.Neighbour(x, d))));
            int far = Enumerable.Range(0, grid.Count).First(x => grid.IsLand(x) && grid.Distance(x, v) == 5);
            var e = new ContestEpisode { Arm = "synthetic", Ticks = 600, ContestNode = v, Grid = grid, Persons = new List<int> { 1, 2, 3, 4, 5, 6 } };
            e.Events.Add(new StrikeAttempted { Tick = 10, Actor = 1, Target = 2 });
            e.Events.Add(new StrikeAttempted { Tick = 40, Actor = 2, Target = 1 });
            e.Events.Add(new StrikeAttempted { Tick = 10, Actor = 3, Target = 4 });
            e.Events.Add(new GestureMade { Tick = 0, Speaker = 5, Target = 6, Act = GestureAct.Promise });
            e.Events.Add(new GestureMade { Tick = 150, Speaker = 6, Target = 5, Act = GestureAct.Accuse });
            for (int t = 0; t <= 600; t += 10)
                foreach (int id in e.Persons)
                    e.Trace.Add((t, id, id == 4 && t >= 60 ? far : id == 1 || id == 2 ? v : grid.Neighbour(v, id % 6)));
            var c = new ContestCounts { Arm = "synthetic" };
            ContestRecorder.Add(c, e, 120);
            Assert.AreEqual(3, c.Strikes);
            Assert.AreEqual(2, c.Initiations, "1>2 and 3>4 initiate; 2>1 is a response");
            Assert.AreEqual(1, c.Retaliations); Assert.AreEqual(1, c.NonRetaliations); Assert.AreEqual(1, c.Avoidances);
            Assert.AreEqual(1, c.Betrayals); Assert.AreEqual(1, c.BetrayalProtest);
            Assert.AreEqual(2, c.HawkLike); Assert.AreEqual(1, c.RetaliatorLike); Assert.AreEqual(1, c.DoveLike); Assert.AreEqual(1, c.CheatLike);
        }

        [Test]
        public void CF02_NotInSimPath()
        {
            string root = UN0RunTests.SimRoot();
            foreach (var p in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories))
            {
                string rel = p.Substring(root.Length + 1).Replace('\\', '/');
                if (rel.StartsWith("Unified/Conflict/Measure/")) continue;
                var text = File.ReadAllText(p);
                Assert.IsFalse(text.Contains("Unified.Measure") || text.Contains("ContestRecorder") || text.Contains("ContestHarness") || text.Contains("IContestArm"),
                    rel + ": the CF-02 recorders and harness are never used by the sim");
            }
        }
    }
}
