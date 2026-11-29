using God.Train;
using God.Train.Env;
using God.Train.Trace;
using NUnit.Framework;

namespace God.Runner.Tests
{
    /// <summary>The replay trace exporter (tools/replay-viewer) only reads state: its output is deterministic and it never changes the world hash.</summary>
    public class TraceExporterTests
    {
        private static TraceOptions Opt(string brain, long seed)
        {
            var o = new TraceOptions { Seed = seed, Persons = 4, Days = 1, Every = 50 };
            Assert.IsTrue(TraceExporter.ParseBrain(brain, o, out var err), err);
            o.Designs = true;
            return o;
        }

        [TestCase("untrained", 11L)]
        [TestCase("v3", 12L)]
        public void Trace_DeterministicAndHashNeutral(string brain, long seed)
        {
            string a = TraceExporter.Run(Opt(brain, seed), out ulong ha);
            string b = TraceExporter.Run(Opt(brain, seed), out ulong hb);
            Assert.AreEqual(a, b, "the same seed gives the same trace");
            Assert.AreEqual(ha, hb);
            // the same episode without tracing (the evaluation's own rollout loop) ends in the same world hash
            var o = Opt(brain, seed);
            var w = TraceExporter.NewWorld(o);
            var plain = Rollout.Run(w, new GameBrainActor(), seed, (long)o.Days * w.TicksPerDay, evaluation: false);
            Assert.AreEqual(plain.FinalHash, ha, "tracing must not alter the world hash");
            StringAssert.Contains("\"frames\":[", a);
            StringAssert.Contains("\"static\":{", a);
        }

        [Test]
        public void Trace_ShortUnifiedHeuristicRunExportsAndParses()
        {
            var o = Opt("untrained", 21L);
            string a = TraceExporter.Run(o, out _);
            using var doc = System.Text.Json.JsonDocument.Parse(a);
            Assert.IsTrue(doc.RootElement.GetProperty("events").GetArrayLength() >= 0);
            foreach (var e in doc.RootElement.GetProperty("events").EnumerateArray())
            {
                string k = e[1].GetString();
                if (k == "gesture" || k == "learned") Assert.AreEqual(System.Text.Json.JsonValueKind.String, e[3].ValueKind);
                if (k == "handover") Assert.AreEqual(System.Text.Json.JsonValueKind.String, e[4].ValueKind);
            }
        }

        [Test]
        public void Trace_CompactAndMaxMbKeepHashAndParse()
        {
            string full = TraceExporter.Run(Opt("untrained", 31L), out ulong hf);
            var o = Opt("untrained", 31L); o.Compact = 1; o.MaxMb = 1;
            string small = TraceExporter.Run(o, out ulong hc);
            Assert.AreEqual(hf, hc, "compaction must not alter the world hash");
            Assert.LessOrEqual(small.Length, full.Length);
            using var doc = System.Text.Json.JsonDocument.Parse(small);
            Assert.IsTrue(doc.RootElement.GetProperty("meta").TryGetProperty("dropped", out _));
            Assert.IsTrue(doc.RootElement.GetProperty("frames").GetArrayLength() >= 2);
        }

        [Test]
        public void Trace_UnknownBrainListsChoices()
        {
            Assert.IsFalse(TraceExporter.ParseBrain("nonesuch", new TraceOptions(), out var err));
            StringAssert.Contains("untrained", err);
        }
    }
}
