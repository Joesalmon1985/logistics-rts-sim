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
            var spec = HeuristicRun.FromArgs(new Dictionary<string, string> { ["tribes"] = "1", ["days"] = Days.ToString(), ["release-dead"] = "1", ["overlay"] = "0" }, 900001, "heuristic", Days); // D28 A1/A2: the research defaults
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
            CollectionAssert.AreEquivalent(new[] { "memo-check", "provision", "tribes", "release-dead", "overlay" }, r.SpecArgs.Keys); // D28 A1/A2: research defaults, recorded
            Assert.AreEqual(1, r.Spec.ReleaseDead); Assert.AreEqual(0, r.Spec.Overlay);
            var old = ResearchRunner.FromArgs(new Dictionary<string, string> { ["tribes"] = "1", ["release-dead"] = "0", ["overlay"] = "1", ["out"] = "x" });
            Assert.AreEqual(0, old.Spec.ReleaseDead); Assert.AreEqual(1, old.Spec.Overlay); Assert.AreEqual("0", old.SpecArgs["release-dead"]);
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
                StringAssert.EndsWith(",0,0,1,0,", lin[1], "each founder alive at the end is its own living line (no descendants yet, not extinct)");
                foreach (var f in new[] { "cohorts.csv", "generations.csv", "personality_time.csv", "observed_strategy.csv", "production.csv", "territory.csv", "stability.csv", "learned.csv", "summary.md" })
                    Assert.IsTrue(File.Exists(Path.Combine(c, f)), f);
                StringAssert.Contains("pers_genetic_draw_aggression_mean", File.ReadAllText(Path.Combine(c, "generations.csv")), "personality labelled by provenance");
                Assert.AreEqual(Days + 1, File.ReadAllLines(Path.Combine(dir, "population_daily.csv")).Length);
                var lineage = File.ReadAllLines(Path.Combine(dir, "lineage.jsonl"));
                Assert.AreEqual(12, lineage.Count(l => l.StartsWith("{\"k\":\"B\"")));
                Assert.AreEqual(12, lineage.Count(l => l.StartsWith("{\"k\":\"A\"")), "the living are closed at the end of a finished run");
                Assert.AreEqual(Days + 1, File.ReadAllLines(Path.Combine(dir, "stats.csv")).Length);
            }
            finally { TestUtil.Cleanup(c); }
        }

        // ---------------- batch 2: presets, replay, batch ----------------

        [Test]
        public void Presets_GiveTheD27Options_ExplicitOptionsWin_UnknownOptionsPassThrough()
        {
            CollectionAssert.AreEqual(new Dictionary<string, string> { ["archetypes"] = "1", ["forage-regen"] = "6", ["forage-stock"] = "10", ["lean-days"] = "3", ["lean-regen"] = "250", ["needmask"] = "FFF", ["scenario"] = "developed3,stock:2" }, Presets.Expand("C3"));
            CollectionAssert.AreEqual(Presets.Expand("developed3+hdr+scarcity"), Presets.Expand("C3"));
            CollectionAssert.AreEqual(new Dictionary<string, string> { ["archetypes"] = "1", ["needmask"] = "FFF", ["persons"] = "75", ["tribes"] = "6" }, Presets.Expand("C6"));
            Assert.Throws<ArgumentException>(() => Presets.Expand("C9"));
            var r = ResearchRunner.FromArgs(new Dictionary<string, string> { ["preset"] = "C1", ["scenario"] = "developed,stock:2", ["p3"] = "7", ["out"] = "x" });
            Assert.AreEqual("developed,stock:2", r.SpecArgs["scenario"], "an explicit option wins over the preset");
            Assert.AreEqual("FFF", r.SpecArgs["needmask"]); Assert.AreEqual("7", r.SpecArgs["p3"], "an option the runner does not know goes into the spec");
            Assert.IsFalse(r.SpecArgs.ContainsKey("preset")); Assert.AreEqual("C1", r.Preset); Assert.AreEqual("C1", r.RunnerArgs["preset"]);
        }

        [Test]
        public void Observers_GiveTheHeuristicRunsCounters_AndResumeToTheSameBytes()
        {
            var a = TestUtil.TempDir("d28-obs-a"); var b = TestUtil.TempDir("d28-obs-b"); var c = TestUtil.TempDir("d28-obs-c");
            try
            {
                var ra = RunIn(Args(a, "--time-budget", "1"));
                RunIn(Args(b, "--time-budget", "1", "--checkpoint-ticks", "1777", "--stop-at-tick", "1777"));
                RunIn(new Dictionary<string, string> { ["resume"] = Path.Combine(b, "checkpoints", ResearchCheckpoint.NameFor(1777, true)) });
                AssertSameFiles(a, b, "observers across a mid-day resume");
                Assert.AreEqual(_contHash(), ra.Sim.StateHash(), "observers do not change the run");
                // the same counters as god-train heuristic --time-budget 1 (which also attaches the Phase 3 observer)
                var spec = HeuristicRun.FromArgs(new Dictionary<string, string> { ["tribes"] = "1", ["days"] = Days.ToString(), ["time-budget"] = "1" }, 900001, "heuristic", Days);
                var res = HeuristicRun.Run(spec);
                var last = File.ReadAllLines(Path.Combine(a, "stats_long.csv")).Where(l => l.StartsWith(Days + ",obs.")).ToDictionary(l => l.Split(',')[1], l => long.Parse(l.Split(',')[2]));
                Assert.AreEqual(Convert.ToInt64(res.Phase3["awake_ticks"]), last["obs.p3.awake_ticks"]);
                Assert.AreEqual(res.Family["d24_living_ticks"], last["obs.tb.living_ticks"]);
                Summariser.Summarise(a, 1, c);
                Assert.AreEqual(Days + 1, File.ReadAllLines(Path.Combine(c, "food.csv")).Length);
                Assert.AreEqual(Days + 1, File.ReadAllLines(Path.Combine(c, "time_budget.csv")).Length);
            }
            finally { TestUtil.Cleanup(a); TestUtil.Cleanup(b); TestUtil.Cleanup(c); }
        }

        private static ulong _contHash() { Continuous(); return _cont.Sim.StateHash(); }

        [Test]
        public void Replay_FromACheckpoint_HasTheRunsDayEndHashes_AndIsATrace()
        {
            var dir = Continuous();
            var c = TestUtil.TempDir("d28-replay");
            try
            {
                string rec = Path.Combine(c, "replay.json");
                var res = ResearchReplay.Replay(Path.Combine(dir, "checkpoints", ResearchCheckpoint.NameFor(1200, true)), 2, rec, 20, 0, 0, false);
                Assert.AreEqual(2, res.Compared); Assert.AreEqual(0, res.Mismatches, res.Message);
                var lines = File.ReadAllLines(Path.Combine(dir, "hashes.csv")).Skip(2).Select(l => l.Split(',')[2]).ToList();
                CollectionAssert.AreEqual(lines, res.Hashes.Select(h => h.hash).ToList());
                var j = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(rec));
                Assert.AreEqual(1200, (long)j["meta"]["start_tick"]);
            }
            finally { TestUtil.Cleanup(c); }
        }

        [Test]
        public void Export_IsDeterministic_AndCarriesTheRunsRowsAndCraftedTotals()
        {
            var dir = Continuous();
            string a = ResearchExport.Export(dir, "r", "label", "B-test"), b = ResearchExport.Export(dir, "r", "label", "B-test");
            Assert.AreEqual(a, b, "the same run gives byte-identical history JSON");
            var j = Newtonsoft.Json.Linq.JObject.Parse(a);
            Assert.AreEqual("god-research-history/1", (string)j["format"]);
            Assert.AreEqual(Days, ((Newtonsoft.Json.Linq.JArray)j["daily"]["rows"]).Count, "one daily row per day");
            Assert.AreEqual(Days, ((Newtonsoft.Json.Linq.JArray)j["windows"]["rows"]).Count, "one window per stats row (--stats-every 1)");
            var cols = ((Newtonsoft.Json.Linq.JArray)j["windows"]["cols"]).Select(x => (string)x).ToList();
            Assert.AreEqual(ResearchExport.WindowCols.Length + Comparison.WareClasses.Length + 1 + ResearchExport.FoodKeys.Length, cols.Count);
            foreach (Newtonsoft.Json.Linq.JArray r in j["windows"]["rows"]) Assert.AreEqual(cols.Count, r.Count);
            // crafted units per class add up to the stats_long made.* total of each window
            var made = File.ReadLines(Path.Combine(dir, "stats_long.csv")).Skip(1).Select(l => l.Split(',')).Where(p => p.Length == 3 && p[1].StartsWith("made.", StringComparison.Ordinal))
                .GroupBy(p => int.Parse(p[0])).ToDictionary(g => g.Key, g => g.Sum(p => long.Parse(p[2])));
            int dayCol = cols.IndexOf("day"), c0 = cols.IndexOf("made_food");
            foreach (Newtonsoft.Json.Linq.JArray r in j["windows"]["rows"])
            {
                long sum = 0; for (int k = 0; k < Comparison.WareClasses.Length; k++) sum += (long)r[c0 + k];
                Assert.AreEqual(made.TryGetValue((int)r[dayCol], out long m) ? m : 0, sum, "crafted units of day " + r[dayCol]);
            }
            long births = File.ReadLines(Path.Combine(dir, "population_daily.csv")).Skip(1).Sum(l => long.Parse(l.Split(',')[5]));
            Assert.AreEqual(births, ((Newtonsoft.Json.Linq.JArray)j["daily"]["rows"]).Sum(r => (long)r[2]));
        }

        [Test]
        public void LineageForARecording_CoversItsPersons_IsDeterministic_AndLinksParentsToChildren()
        {
            var dir = Continuous();
            var c = TestUtil.TempDir("d28-lin");
            try
            {
                string rec = Path.Combine(c, "replay.json");
                ResearchReplay.Replay(Path.Combine(dir, "checkpoints", ResearchCheckpoint.NameFor(1200, true)), 2, rec, 60, 0, 0, false);
                string a = ResearchExport.LineageFor(dir, rec), b = ResearchExport.LineageFor(dir, rec);
                Assert.AreEqual(a, b, "the same run and recording give byte-identical lineage JSON");
                var j = Newtonsoft.Json.Linq.JObject.Parse(a); var persons = (Newtonsoft.Json.Linq.JObject)j["persons"];
                var cols = ((Newtonsoft.Json.Linq.JArray)j["cols"]).Select(x => (string)x).ToList();
                int iM = cols.IndexOf("mother"), iF = cols.IndexOf("founder"), iMF = cols.IndexOf("maternal_founder"), iA = cols.IndexOf("founder_ancestors"), iC = cols.IndexOf("children");
                var r = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(rec));
                foreach (var f in (Newtonsoft.Json.Linq.JArray)r["frames"]) foreach (Newtonsoft.Json.Linq.JArray p in (Newtonsoft.Json.Linq.JArray)f["p"])
                    Assert.IsNotNull(persons[((int)p[0]).ToString()], "person " + p[0] + " of the recording has a lineage row");
                foreach (var kv in persons)
                {
                    var row = (Newtonsoft.Json.Linq.JArray)kv.Value; int id = int.Parse(kv.Key);
                    if ((int)row[iF] == 1) { Assert.AreEqual(id, (int)row[iMF], "a founder heads its own maternal line"); Assert.AreEqual(1, (int)row[iA]); }
                    var mother = persons[((int)row[iM]).ToString()] as Newtonsoft.Json.Linq.JArray;
                    if (mother != null) CollectionAssert.Contains(((Newtonsoft.Json.Linq.JArray)mother[iC]).Select(x => (int)x).ToList(), id, "the mother lists " + id + " as a child");
                }
            }
            finally { TestUtil.Cleanup(c); }
        }

        [Test]
        public void Batch_ARunInsideABatchIsTheSameRunAsAlone_AndTheBatchResumesAndSkips()
        {
            var dir = Continuous();
            var b = TestUtil.TempDir("d28-batch");
            try
            {
                var common = Args(b, "--checkpoint-every", "1", "--keep", "5"); common.Remove("out");
                List<ResearchBatch.RunEntry> Matrix(bool stop)
                {
                    var a = new Dictionary<string, string>(common) { ["presets"] = "normal,hdr", ["seeds"] = "900001" };
                    if (stop) a["stop-at-tick"] = "1800";
                    return ResearchBatch.Matrix(a);
                }
                // first invocation: both runs stop at tick 1800 (an interruption); the second resumes them from day 1; the third skips them
                var r1 = ResearchBatch.Run(b, Matrix(true), 2, 10, TextWriter.Null);
                Assert.AreEqual((2, 0, 0), r1);
                Assert.AreEqual("resume", ResearchBatch.Plan(b, Matrix(false)[0]).mode);
                var r2 = ResearchBatch.Run(b, Matrix(false), 2, 10, TextWriter.Null);
                Assert.AreEqual((2, 0, 0), r2);
                AssertSameFiles(dir, Path.Combine(b, "runs", "normal-s900001"), "a batch run (interrupted and resumed in other processes) against the run alone");
                var r3 = ResearchBatch.Run(b, Matrix(false), 2, 10, TextWriter.Null);
                Assert.AreEqual((0, 2, 0), r3);
                var sum = File.ReadAllLines(Path.Combine(b, "batch_summary.csv"));
                Assert.AreEqual(3, sum.Length);
                StringAssert.Contains(_cont.Sim.StateHash().ToString("x16"), sum[1]);
                StringAssert.Contains("normal-s900001", File.ReadAllText(Path.Combine(b, "batch_report.md")));
                var cmp = File.ReadAllText(Path.Combine(b, "batch_comparison.md"));
                StringAssert.Contains("| hdr-s900001 | hawk |", cmp, "observed strategy by assigned archetype");
                Assert.IsTrue(File.Exists(Path.Combine(b, "comparison_population.csv")));
                var man = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Path.Combine(b, "batch_manifest.json")));
                Assert.AreEqual(2, ((Newtonsoft.Json.Linq.JArray)man["runs"][0]["attempts"]).Count, "fresh, then resume");
                // a run directory holding another spec is refused, not overwritten
                var other = Matrix(false)[1]; other.Name = "normal-s900001";
                StringAssert.StartsWith("refused", ResearchBatch.Plan(b, other).mode);
            }
            finally { TestUtil.Cleanup(b); }
        }
    }
}
