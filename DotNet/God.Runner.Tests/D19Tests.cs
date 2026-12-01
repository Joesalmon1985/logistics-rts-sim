using System.Collections.Generic;
using God.Train;
using God.Train.Eval;
using God.Train.Heuristic;
using God.Train.Honesty;
using God.Train.Trace;
using NUnit.Framework;

namespace God.Runner.Tests
{
    /// <summary>D19 WP1: the shared run spec (heuristic runner and trace exporter) and the evidence counters. Runner-side only.</summary>
    [Parallelizable(ParallelScope.None)]
    public class D19Tests
    {
        /// <summary>The trace of the same options (parsed by the same parser) ends in the heuristic runner's determinism hash.</summary>
        private static void AssertTraceEqualsRunner(Dictionary<string, string> a, int days)
        {
            const long seed = 900001;
            var spec = HeuristicRun.FromArgs(a, seed, "heuristic");
            Assert.AreEqual(days, spec.Days); Assert.AreEqual(6, spec.Tribes); Assert.AreEqual(0xFFF, spec.NeedMask);
            var run = HeuristicRun.Run(spec);
            var o = new TraceOptions { Seed = seed, Persons = spec.PerTribe, Days = spec.Days, Every = 200, Tribes = spec.Tribes, NeedMask = spec.NeedMask, Designs = true, Compact = 1 };
            Assert.IsTrue(TraceExporter.ParseBrain("heuristic", o, out var err), err);
            o.Designs = true;
            var tspec = HeuristicRun.FromArgs(a, seed, "heuristic", 10, 1, 0x033); // the trace command's defaults, then the explicit sizes
            tspec.Tribes = o.Tribes; tspec.PerTribe = o.Persons; tspec.Days = o.Days; tspec.NeedMask = o.NeedMask; tspec.Designs = o.Designs;
            o.Spec = tspec;
            var t = Thresholds.Load();
            o.Access = Evaluator.Authorise(t, t.Hash);
            string json = TraceExporter.Run(o, out ulong hash);
            Assert.That(hash, Is.EqualTo(run.Hash), "the trace and the heuristic runner are the same run");
            StringAssert.Contains("\"spec\":{", json);
        }

        [Test]
        public void D19_Trace_P_Options_HashEqualsRunner()
        {
            AssertTraceEqualsRunner(new Dictionary<string, string> { ["tribes"] = "6", ["days"] = "10", ["needmask"] = "FFF", ["provision"] = "1", ["food-portions"] = "6", ["lean-reserve"] = "2" }, 10);
        }

        [Test]
        public void D19_Trace_DefaultSpec_HashEqualsRunner()
        {
            AssertTraceEqualsRunner(new Dictionary<string, string> { ["tribes"] = "6", ["days"] = "10", ["needmask"] = "FFF" }, 10);
        }

        [Test]
        public void D19_EvidenceCounters_ObserveWithoutChangingTheRun()
        {
            var r = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 12 });
            var again = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 12 });
            Assert.That(again.Hash, Is.EqualTo(r.Hash), "deterministic");
            var two = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 2 });
            Assert.That(two.Hash, Is.EqualTo(D18Tests.PinnedDefault2dValue), "the pinned default is unchanged with the evidence observer attached");
            Assert.IsNotNull(r.Evidence);
            foreach (var k in new[] { "goods_moved", "buildings", "tool_productivity", "prosperity" }) Assert.IsTrue(r.Evidence.ContainsKey(k), k);
            var merged = HeuristicRun.SummaryEvidence(new List<HRunResult> { r, again });
            var b = (Dictionary<string, object>)merged["buildings"];
            Assert.IsTrue(b.Count > 0, "buildings were completed");
            var hh = (Dictionary<string, object>)((Dictionary<string, object>)merged["prosperity"])["household"];
            Assert.That(System.Convert.ToInt64(hh["groups"]), Is.GreaterThan(0));
            Assert.That(System.Convert.ToInt64(hh["members_at_baseline"]), Is.EqualTo(2 * System.Convert.ToInt64(((Dictionary<string, object>)((Dictionary<string, object>)r.Evidence["prosperity"])["household"])["members_at_baseline"])), "two identical runs sum");
        }
    }
}
