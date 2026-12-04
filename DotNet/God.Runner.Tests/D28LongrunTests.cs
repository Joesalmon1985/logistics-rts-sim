using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using God.Sim;
using God.Train.Heuristic;
using God.Train.Research;
using NUnit.Framework;

namespace God.Runner.Tests
{
    /// <summary>
    /// D28 WP3 batch 1 (W3-3 streaming checkpoint, W3-4 research runner). The world is the D18 default heuristic world cut to one tribe
    /// of 12 (cheap); 3 sim days. Equivalence: a continuous run against one checkpointed and resumed at a day boundary and mid-day,
    /// in this process and from a second process: the state hash at every day end and the bytes of every deterministic output file
    /// are equal.
    /// </summary>
    [TestFixture]
    public class D28LongrunTests
    {
        private const int Days = 3;
        private static readonly string[] World = { "--tribes", "1", "--days", Days.ToString(), "--stats-every", "1", "--hash-every", "1", "--quiet", "1" };

        private static Dictionary<string, string> Args(string outDir, params string[] more)
        {
            var d = new Dictionary<string, string>(StringComparer.Ordinal);
            var all = World.Concat(more).ToArray();
            for (int i = 0; i < all.Length; i += 2) d[all[i].Substring(2)] = all[i + 1];
            d["out"] = outDir;
            return d;
        }

        private static ResearchRunner RunIn(Dictionary<string, string> a) { var r = ResearchRunner.FromArgs(a); r.Run(); return r; }

        private static string _continuous; private static ResearchRunner _cont;
        private static string Continuous()
        {
            if (_continuous != null) return _continuous;
            _continuous = TestUtil.TempDir("d28-cont");
            _cont = RunIn(Args(_continuous, "--checkpoint-every", "1", "--keep", "5"));
            return _continuous;
        }

        private static void AssertSameFiles(string a, string b, string what)
        {
            foreach (var f in ResearchRunner.DeterministicFiles.Concat(new[] { "events_tail.jsonl" }))
                CollectionAssert.AreEqual(File.ReadAllBytes(Path.Combine(a, f)), File.ReadAllBytes(Path.Combine(b, f)), what + ": " + f);
        }

        // ---------------- streaming save ----------------

        [Test]
        public void StreamingSave_WritesTheSameJsonAsToJson_AndReadsBackToTheSameHash()
        {
            var spec = HeuristicRun.FromArgs(new Dictionary<string, string> { ["tribes"] = "1" }, 900001, "heuristic", 1);
            var sim = ResearchWorld.Build(spec);
            var ev = new List<SimEvent>();
            for (int t = 0; t < 300; t++) { sim.Step(1); ev.Clear(); sim.DrainInto(ev); }
            var save = SaveFile.From(sim);
            string json = save.ToJson();
            var sw = new StringWriter();
            save.WriteTo(sw);
            Assert.AreEqual(json, sw.ToString(), "WriteTo must write exactly ToJson's text");
            var back = SaveFile.ReadFrom(new StringReader(json)).ToSim();
            Assert.AreEqual(sim.StateHash(), back.StateHash());
            Assert.AreEqual(SaveFile.FromJson(json).ToSim().StateHash(), back.StateHash());
            Assert.Throws<SaveException>(() => SaveFile.ReadFrom(new StringReader("")));
            Assert.Throws<SaveException>(() => SaveFile.ReadFrom(new StringReader(json.Substring(0, json.Length / 2))));
            Assert.Throws<SaveException>(() => SaveFile.ReadFrom(new StringReader(json.Replace("\"Version\":6", "\"Version\":5"))));
        }

        [Test]
        public void IdAllocator_IsNextPlusPlus_AndThrowsAtTheEndOfTheRange()
        {
            int next = 7;
            Assert.AreEqual(7, Ids.Next(ref next, "x")); Assert.AreEqual(8, next);
            next = int.MaxValue - 1;
            Assert.AreEqual(int.MaxValue - 1, Ids.Next(ref next, "x")); Assert.AreEqual(int.MaxValue, next);
            var e = Assert.Throws<InvalidOperationException>(() => Ids.Next(ref next, "lot"));
            StringAssert.Contains("lot", e.Message);
            Assert.AreEqual(int.MaxValue, next, "a failed allocation leaves the counter alone");
        }

        // ---------------- research runner ----------------

        [Test]
        public void Research_GivesTheHeuristicRunsStateHashes()
        {
            var spec = HeuristicRun.FromArgs(new Dictionary<string, string> { ["tribes"] = "1", ["days"] = Days.ToString() }, 900001, "heuristic", Days);
            var dayHashes = new List<string>();
            spec.AfterTick = (sim, t) => { if ((t + 1) % sim.State.Setup.TicksPerDay == 0) dayHashes.Add(((t + 1) / sim.State.Setup.TicksPerDay) + "," + (t + 1) + "," + sim.StateHash().ToString("x16")); };
            var res = HeuristicRun.Run(spec);
            var dir = Continuous();
            var lines = File.ReadAllLines(Path.Combine(dir, "hashes.csv")).Skip(1).ToList();
            CollectionAssert.AreEqual(dayHashes, lines);
            Assert.AreEqual(res.Hash, _cont.Sim.StateHash());
        }

        [Test]
        public void Resume_AtADayBoundary_InProcess_IsTheSameRun()
        {
            var dir = Continuous();
            var b = TestUtil.TempDir("d28-day");
            try
            {
                RunIn(Args(b, "--checkpoint-every", "1", "--keep", "5", "--stop-at-tick", "1200"));
                var ck = Path.Combine(b, "checkpoints", ResearchCheckpoint.NameFor(1200, true));
                Assert.IsTrue(File.Exists(ck));
                var r = RunIn(new Dictionary<string, string> { ["resume"] = ck });
                AssertSameFiles(dir, b, "day-boundary resume");
                Assert.AreEqual(_cont.Sim.StateHash(), r.Sim.StateHash());
                Assert.AreEqual(Counters.Save(_cont.Sim), Counters.Save(r.Sim), "the unsaved counters continue across the resume");
            }
            finally { TestUtil.Cleanup(b); }
        }

        [Test]
        public void Resume_MidDay_InProcess_IsTheSameRun()
        {
            var dir = Continuous();
            var b = TestUtil.TempDir("d28-mid");
            try
            {
                RunIn(Args(b, "--checkpoint-ticks", "1777", "--stop-at-tick", "1777"));
                var ck = Path.Combine(b, "checkpoints", ResearchCheckpoint.NameFor(1777, true));
                var r = RunIn(new Dictionary<string, string> { ["resume"] = ck });
                AssertSameFiles(dir, b, "mid-day resume");
                Assert.AreEqual(Counters.Save(_cont.Sim), Counters.Save(r.Sim));
            }
            finally { TestUtil.Cleanup(b); }
        }

        [Test]
        public void Resume_FromAnotherProcess_IsTheSameRun()
        {
            var dir = Continuous();
            var b = TestUtil.TempDir("d28-proc");
            try
            {
                string dll = typeof(ResearchRunner).Assembly.Location;
                string common = string.Join(" ", World) + " --out \"" + b + "\"";
                Exec(dll, "research " + common + " --checkpoint-ticks 1500,2400 --stop-at-tick 2400");
                Exec(dll, "research --resume \"" + Path.Combine(b, "checkpoints", ResearchCheckpoint.NameFor(1500, true)) + "\" --stop-at-tick 3000");
                Exec(dll, "research --resume \"" + Path.Combine(b, "checkpoints", ResearchCheckpoint.NameFor(2400, true)) + "\"");
                AssertSameFiles(dir, b, "two-process resume (a resume from an older checkpoint truncates the newer output)");
            }
            finally { TestUtil.Cleanup(b); }
        }

        private static void Exec(string dll, string args)
        {
            var psi = new ProcessStartInfo("dotnet", "\"" + dll + "\" " + args) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
            using (var p = Process.Start(psi))
            {
                string o = p.StandardOutput.ReadToEnd(), e = p.StandardError.ReadToEnd(); p.WaitForExit();
                Assert.AreEqual(0, p.ExitCode, args + "\n" + o + "\n" + e);
            }
        }

        [Test]
        public void HeuristicOptions_PassThroughToTheRunSpec_RunnerOptionsDoNot()
        {
            var r = ResearchRunner.FromArgs(new Dictionary<string, string> { ["tribes"] = "1", ["memo-check"] = "1", ["provision"] = "0", ["stats-every"] = "5", ["out"] = "x" });
            Assert.IsTrue(r.Spec.MemoCheck); Assert.AreEqual(0, r.Spec.Provision);
            CollectionAssert.AreEquivalent(new[] { "memo-check", "provision", "tribes" }, r.SpecArgs.Keys);
            Assert.AreEqual("5", r.RunnerArgs["stats-every"]);
        }

        [Test]
        public void Resume_RefusesAChangedSpec_AndADamagedCheckpoint()
        {
            var dir = Continuous();
            var ck = Path.Combine(dir, "checkpoints", ResearchCheckpoint.NameFor(1200, true));
            Assert.Throws<ArgumentException>(() => ResearchRunner.FromArgs(new Dictionary<string, string> { ["resume"] = ck, ["tribes"] = "2" }));
            var b = TestUtil.TempDir("d28-bad");
            try
            {
                // a checkpoint whose envelope names another state hash is refused after the load
                var (env, save) = ResearchCheckpoint.Read(ck);
                env.StateHash = "0000000000000000";
                var bad = Path.Combine(b, "checkpoints", "ckpt-bad.json.gz");
                ResearchCheckpoint.Write(bad, env, save);
                foreach (var f in ResearchRunner.DeterministicFiles.Concat(new[] { "memory.csv" })) File.Copy(Path.Combine(dir, f), Path.Combine(b, f));
                var r = ResearchRunner.FromArgs(new Dictionary<string, string> { ["resume"] = bad });
                StringAssert.Contains("state hash", Assert.Throws<SaveException>(() => r.Run()).Message);
                // another catalogue or save version is refused before the load
                env.SaveVersion = 5;
                StringAssert.Contains("save version", ResearchCheckpoint.Mismatch(env, false));
                env.SaveVersion = SaveFile.CurrentVersion; env.CodeHash = "x";
                Assert.IsNotNull(ResearchCheckpoint.Mismatch(env, false)); Assert.IsNull(ResearchCheckpoint.Mismatch(env, true));
                Assert.Throws<SaveException>(() => ResearchCheckpoint.ReadEnvelope(Path.Combine(dir, "stats.csv")));
            }
            finally { TestUtil.Cleanup(b); }
        }

        [Test]
        public void Checkpoints_Rotate_AndTheSummariserReadsTheRun()
        {
            var dir = Continuous();
            var names = Directory.GetFiles(Path.Combine(dir, "checkpoints")).Select(Path.GetFileName).OrderBy(x => x, StringComparer.Ordinal).ToList();
            CollectionAssert.AreEqual(new[] { ResearchCheckpoint.NameFor(1200, true), ResearchCheckpoint.NameFor(2400, true), ResearchCheckpoint.NameFor(3600, true) }, names);
            var c = TestUtil.TempDir("d28-rot");
            try
            {
                foreach (var n in names) File.Copy(Path.Combine(dir, "checkpoints", n), Path.Combine(c, n));
                ResearchCheckpoint.Rotate(c, 2);
                Assert.AreEqual(2, Directory.GetFiles(c).Length);
                Assert.IsFalse(File.Exists(Path.Combine(c, names[0])), "the oldest goes first");
                string msg = Summariser.Summarise(dir, 1, c);
                StringAssert.Contains("12 founders", msg);
                var lin = File.ReadAllLines(Path.Combine(c, "lineages.csv"));
                Assert.AreEqual(13, lin.Length);
                StringAssert.EndsWith(",1," + Days + "," + Days, lin[1], "each founder alive at the last row is its own living line");
                var lineage = File.ReadAllLines(Path.Combine(dir, "lineage.jsonl"));
                Assert.AreEqual(12, lineage.Count(l => l.StartsWith("{\"k\":\"B\"")));
                Assert.AreEqual(12, lineage.Count(l => l.StartsWith("{\"k\":\"A\"")), "the living are closed at the end of a finished run");
                Assert.AreEqual(Days + 1, File.ReadAllLines(Path.Combine(dir, "stats.csv")).Length);
            }
            finally { TestUtil.Cleanup(c); }
        }
    }
}
