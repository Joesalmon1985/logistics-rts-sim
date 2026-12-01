using System.Collections.Generic;
using System.Linq;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using God.Train.Eval;
using God.Train.Heuristic;
using God.Train.Honesty;
using God.Train.Scenario;
using God.Train.Trace;
using NUnit.Framework;

namespace God.Runner.Tests
{
    /// <summary>D19 WP2: developed starts (<c>--scenario dev:N[,prim:M]</c>). Runner-side only; the empty scenario keeps the pinned default.</summary>
    [Parallelizable(ParallelScope.None)]
    public class D19ScenarioTests
    {
        static ScenarioReport Build(long seed, string scenario, out GodState s) => ScenarioCheck.Build(seed, ScenarioSpec.Parse(scenario), 12, out s);

        [Test]
        public void D19S_EmptyScenario_KeepsThePin()
        {
            Assert.IsNull(ScenarioSpec.Parse(null)); Assert.IsNull(ScenarioSpec.Parse(""));
            var spec = HeuristicRun.FromArgs(new Dictionary<string, string> { ["tribes"] = "6", ["days"] = "2" }, 900001, "heuristic");
            Assert.IsNull(spec.Scenario);
            var r = HeuristicRun.Run(spec);
            Assert.That(r.Hash, Is.EqualTo(D18Tests.PinnedDefault2dValue));
            Assert.IsNull(r.Scenario);
            Assert.IsNull(new GameSetup(1).StartNpcsByFaction, "the sim seam is null by default");
        }

        [Test]
        public void D19S_Parse()
        {
            var a = ScenarioSpec.Parse("dev:3,prim:3"); Assert.AreEqual(3, a.Dev); Assert.AreEqual(3, a.Prim); Assert.AreEqual("dev:3,prim:3", a.ToString());
            Assert.Throws<System.ArgumentException>(() => ScenarioSpec.Parse("dev:5,prim:2"));
            Assert.Throws<System.ArgumentException>(() => ScenarioSpec.Parse("dev:x"));
            var spec = HeuristicRun.FromArgs(new Dictionary<string, string> { ["scenario"] = "dev:2,prim:1" }, 900001, "heuristic");
            Assert.AreEqual(3, spec.Tribes);
        }

        [Test]
        public void D19S_Dev3_PlacementIsLegal()
        {
            var rep = Build(900001, "dev:3", out var s);
            var g = s.Territory.Grid; var topo = s.Board.Topology;
            Assert.IsTrue(rep.Fits && rep.AllLegal, string.Join("; ", rep.Problems));
            Assert.AreEqual(15, rep.Settlements.Count);
            // the distance rule: no two settlement corners one hex edge apart (any faction)
            foreach (var x in rep.Settlements) foreach (var y in rep.Settlements) if (x != y) Assert.GreaterOrEqual(topo.CornerDistance(x.Corner, y.Corner), 2);
            // each faction's five corners are connected by corner-distance-2 links
            for (int f = 0; f < 3; f++)
            {
                var cs = rep.Settlements.Where(x => x.Faction == f).Select(x => x.Corner).ToList();
                Assert.AreEqual(5, cs.Count);
                var seen = new HashSet<int> { cs[0] }; var q = new Queue<int>(); q.Enqueue(cs[0]);
                while (q.Count > 0) { int c = q.Dequeue(); foreach (int o in cs) if (!seen.Contains(o) && topo.CornerDistance(c, o) == 2) { seen.Add(o); q.Enqueue(o); } }
                Assert.AreEqual(5, seen.Count, "faction " + f + " is connected");
            }
            foreach (var x in rep.Settlements)
            {
                Assert.GreaterOrEqual(x.Cand.Resources, 2);
                Assert.IsTrue(g.IsLand(x.Cand.Node));
                // D20: a completed HQ of the faction on a legal vertex, its hall exactly on the corner node (no flag in the unified sim)
                Assert.IsTrue(HqRules.LegalVertex(s, x.Corner));
                var hq = s.Territory.HqOf(x.HqId);
                Assert.IsNotNull(hq); Assert.IsFalse(hq.Site); Assert.AreEqual(x.Faction, (int)hq.Faction); Assert.AreEqual(x.Corner, hq.Corner);
                Assert.AreEqual(x.Cand.Node, x.Hall);
                foreach (var b in x.Buildings) if (b.cat != ScenarioBuilder.Hall) Assert.IsTrue(HqRules.InArea(s, x.Faction, b.node), "inside an own completed HQ area");
                Assert.LessOrEqual(x.Buildings.Count, 15);
                Assert.AreEqual(ScenarioBuilder.Hall, x.Buildings[0].cat);
                Assert.AreEqual(15, x.Founders.Count);
                foreach (int id in x.Founders) { var n = s.Population.Find(id); Assert.AreEqual(LifeStage.Adult, n.Stage); Assert.LessOrEqual(g.Distance(n.Node, x.Hall), 3); }
            }
            // no building stands on or next to another
            var bs = s.Unification.Buildings;
            for (int i = 0; i < bs.Count; i++) for (int j = i + 1; j < bs.Count; j++) Assert.Greater(g.Distance(bs[i].Node, bs[j].Node), 1);
        }

        [Test]
        public void D19S_NoOwnerNoStock_AndEachFactionHoldsTheProcessors()
        {
            var rep = Build(900002, "dev:3", out var s);
            var u = s.Unification;
            Assert.AreEqual(rep.Settlements.Sum(x => x.Buildings.Count), u.Buildings.Count);
            foreach (var b in u.Buildings)
            {
                Assert.AreEqual(0, b.Founder, "no founder or owner");
                foreach (int bin in new[] { b.Storage, b.Fixtures, b.WorkIn, b.WorkOut }.Where(x => x != 0))
                {
                    var lb = Goods.BinById(s.Population, bin);
                    Assert.AreEqual(0, lb.Lots.Count(l => !l.Empty), "bins start empty");
                    Assert.AreEqual(Owner.None, lb.Owner, "no owner");
                }
            }
            for (int f = 0; f < 3; f++)
            {
                var codes = new HashSet<ushort>(rep.Settlements.Where(x => x.Faction == f).SelectMany(x => x.Buildings).Select(b => b.cat));
                foreach (var p in ScenarioBuilder.Processors.Concat(new[] { ScenarioBuilder.Hearth })) Assert.IsTrue(codes.Contains(p), "faction " + f + " holds " + CatId.Code(p));
                Assert.IsTrue(rep.Settlements.Where(x => x.Faction == f).All(x => x.Buildings.Any(b => b.cat == ScenarioBuilder.Hearth)), "a hearth in every settlement");
            }
        }

        [Test]
        public void D19S_ApplyTwice_IsIdentical()
        {
            var a = Build(900003, "dev:3", out var s1); var b = Build(900003, "dev:3", out var s2);
            Assert.AreEqual(a.Settlements.Select(x => x.Corner), b.Settlements.Select(x => x.Corner));
            Assert.AreEqual(s1.Unification.Buildings.Select(x => (x.Cat, x.Node)), s2.Unification.Buildings.Select(x => (x.Cat, x.Node)));
            Assert.AreEqual(s1.Population.Npcs.Select(n => n.Node), s2.Population.Npcs.Select(n => n.Node));
        }

        [Test]
        public void D19S_Dev6_PlacesThirty_OnHeldOutSeeds()
        {
            foreach (long seed in new long[] { 900001, 900005, 900009, 900013 })
            {
                var rep = Build(seed, "dev:6", out _);
                Assert.AreEqual(30, rep.Placed, "seed " + seed);
                Assert.IsTrue(rep.Fits && rep.AllLegal, seed + ": " + string.Join("; ", rep.Problems));
            }
        }

        [Test]
        public void D19S_Dev1Prim1_Counts()
        {
            var r = HeuristicRun.Run(HeuristicRun.FromArgs(new Dictionary<string, string> { ["scenario"] = "dev:1,prim:1", ["days"] = "1" }, 900001, "heuristic"));
            Assert.AreEqual(87, r.Persons);
            var rep = Build(900001, "dev:1,prim:1", out var s);
            Assert.AreEqual(75, s.Population.Npcs.Count(n => n.Faction == Faction.F0));
            Assert.AreEqual(12, s.Population.Npcs.Count(n => n.Faction == Faction.F1));
            Assert.AreEqual(5, rep.Placed);
            Assert.IsNotNull(r.Scenario);
        }

        [Test]
        public void D19S_Dev3_TraceHashEqualsRunner_2Days()
        {
            const long seed = 900001;
            var a = new Dictionary<string, string> { ["scenario"] = "dev:3", ["days"] = "2", ["needmask"] = "FFF" };
            var spec = HeuristicRun.FromArgs(a, seed, "heuristic");
            var run = HeuristicRun.Run(spec);
            Assert.AreEqual(run.Hash, HeuristicRun.Run(HeuristicRun.FromArgs(a, seed, "heuristic")).Hash, "deterministic");
            var o = new TraceOptions { Seed = seed, Persons = spec.PerTribe, Days = spec.Days, Every = 200, Tribes = spec.Tribes, NeedMask = spec.NeedMask, Designs = true, Compact = 1 };
            Assert.IsTrue(TraceExporter.ParseBrain("heuristic", o, out var err), err);
            var tspec = HeuristicRun.FromArgs(a, seed, "heuristic", 10, 1, 0x033);
            tspec.Tribes = o.Tribes; tspec.PerTribe = o.Persons; tspec.Days = o.Days; tspec.NeedMask = o.NeedMask; tspec.Designs = o.Designs;
            o.Spec = tspec;
            var t = Thresholds.Load();
            o.Access = Evaluator.Authorise(t, t.Hash);
            string json = TraceExporter.Run(o, out ulong hash);
            Assert.That(hash, Is.EqualTo(run.Hash), "the trace and the heuristic runner are the same run");
            StringAssert.Contains("\"scenario\":{", json);
        }
    }
}
