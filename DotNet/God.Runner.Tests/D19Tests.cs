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
    }
}
