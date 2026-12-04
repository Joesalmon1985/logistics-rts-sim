using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace God.Train.Research
{
    /// <summary>
    /// D28 WP3 W3-8: <c>god-train research-batch --out DIR (--presets P1,P2 [--arms normal,hdr] --seeds 900001-900003 | --matrix FILE.json)
    /// [--days N] [--workers N] [--cohort-days 10] [--dry-run 1] [runner and heuristic options for every run]</c>.
    /// Runs a matrix of research runs (preset x arm x seed) as separate <c>god-train research</c> processes, N at a time, each in its own
    /// directory DIR/runs/NAME with its own checkpoints. The batch is resumable: a finished run (run.json finished, the days asked for)
    /// is skipped, an interrupted one resumes from its newest checkpoint, the rest start afresh. A run directory whose recorded spec
    /// differs from the one asked for is refused, not overwritten. Writes DIR/batch_manifest.json (the matrix and every attempt: mode,
    /// exit code, wall time, peak working set), and after the runs DIR/batch_summary.csv (one row per run), each run's summary
    /// (DIR/runs/NAME/summary) and DIR/batch_report.md.
    /// <para>A run inside a batch is the same process with the same arguments as the run alone, so its hashes and deterministic files
    /// are the same bytes (D28LongrunTests.Batch_*).</para>
    /// <para>Matrix file: <c>{"days":300,"common":{"checkpoint-every":"10"},"runs":[{"name":"c3-s1","preset":"C3","seed":900001,"args":{"p3":"..."}}]}</c>;
    /// every key in "common" and "args" is passed as <c>--key value</c> (heuristic options pass through to the spec).</para>
    /// </summary>
    public static class ResearchBatch
    {
        private static readonly string[] BatchKeys = { "out", "presets", "arms", "seeds", "matrix", "workers", "cohort-days", "dry-run", "list-presets" };

        public sealed class RunEntry
        {
            public string Name, Preset; public long Seed;
            public SortedDictionary<string, string> Args = new SortedDictionary<string, string>(StringComparer.Ordinal);
            public string Status = "pending";
            public List<Dictionary<string, object>> Attempts = new List<Dictionary<string, object>>();
        }

        public static int Command(Dictionary<string, string> a, TextWriter o, TextWriter e)
        {
            if (a.ContainsKey("list-presets")) { foreach (var l in Presets.Describe()) o.WriteLine(l); return Cli.Ok; }
            if (!a.TryGetValue("out", out var outDir) || !(a.ContainsKey("presets") || a.ContainsKey("matrix")))
            {
                e.WriteLine("research-batch --out DIR (--presets P1,P2 [--arms normal,hdr] --seeds 900001-900003 | --matrix FILE.json) [--days N] [--workers N] [--dry-run 1] [options for every run]; --list-presets");
                return Cli.Usage;
            }
            List<RunEntry> runs;
            try { runs = Matrix(a); }
            catch (Exception x) when (x is ArgumentException || x is FormatException || x is IOException || x is JsonException) { e.WriteLine("research-batch: " + x.Message); return Cli.Usage; }
            int workers = a.TryGetValue("workers", out var wv) ? Math.Max(1, int.Parse(wv, CultureInfo.InvariantCulture)) : DefaultWorkers();
            int cohortDays = a.TryGetValue("cohort-days", out var cd) ? int.Parse(cd, CultureInfo.InvariantCulture) : 10;
            if (a.TryGetValue("dry-run", out var dr) && dr != "0")
            {
                foreach (var r in runs) { var (mode, args) = Plan(outDir, r); o.WriteLine(r.Name + ": " + mode + ": research " + string.Join(" ", args)); }
                return Cli.Ok;
            }
            var res = Run(outDir, runs, workers, cohortDays, o);
            return res.failed > 0 ? Cli.Refused : Cli.Ok;
        }

        /// <summary>Leaves cores free on a shared machine: half the logical processors less one, at least 1.</summary>
        public static int DefaultWorkers() => Math.Max(1, Environment.ProcessorCount / 2 - 1);

        public static List<RunEntry> Matrix(Dictionary<string, string> a)
        {
            var ci = CultureInfo.InvariantCulture;
            var common = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var kv in a) if (!BatchKeys.Contains(kv.Key)) common[kv.Key] = kv.Value;
            var runs = new List<RunEntry>();
            if (a.TryGetValue("matrix", out var mf))
            {
                var j = JObject.Parse(File.ReadAllText(mf));
                if (j["days"] != null && !common.ContainsKey("days")) common["days"] = ((long)j["days"]).ToString(ci);
                var mc = new SortedDictionary<string, string>(StringComparer.Ordinal);
                if (j["common"] is JObject cj) foreach (var kv in cj) mc[kv.Key] = (string)kv.Value;
                foreach (var kv in common) mc[kv.Key] = kv.Value; // the command line wins over the file
                foreach (JObject rj in (JArray)j["runs"])
                {
                    var r = new RunEntry { Name = (string)rj["name"], Preset = (string)rj["preset"], Seed = (long?)rj["seed"] ?? 900001 };
                    foreach (var kv in mc) r.Args[kv.Key] = kv.Value;
                    if (rj["args"] is JObject ra) foreach (var kv in ra) r.Args[kv.Key] = (string)kv.Value;
                    if (r.Name == null) r.Name = Name(r.Preset, r.Seed);
                    runs.Add(r);
                }
            }
            else
            {
                var presets = a["presets"].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                var arms = a.TryGetValue("arms", out var av) ? av.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) : new[] { "" };
                var seeds = Seeds(a.TryGetValue("seeds", out var sv) ? sv : "900001");
                foreach (var p in presets) foreach (var arm in arms) foreach (var s in seeds)
                {
                    string preset = arm.Length == 0 ? p : p + "+" + arm;
                    var r = new RunEntry { Name = Name(preset, s), Preset = preset, Seed = s };
                    foreach (var kv in common) r.Args[kv.Key] = kv.Value;
                    runs.Add(r);
                }
            }
            foreach (var r in runs) { if (r.Preset != null) Presets.Expand(r.Preset); r.Args.Remove("seed"); r.Args.Remove("preset"); r.Args.Remove("out"); r.Args.Remove("resume"); }
            var dup = runs.GroupBy(r => r.Name).FirstOrDefault(g => g.Count() > 1);
            if (dup != null) throw new ArgumentException("two runs are named " + dup.Key);
            return runs;
        }

        public static string Name(string preset, long seed) => (preset ?? "spec").Replace('+', '_').Replace(':', '-').Replace(',', '-') + "-s" + seed.ToString(CultureInfo.InvariantCulture);

        public static List<long> Seeds(string s)
        {
            var l = new List<long>();
            foreach (var part in s.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                int dash = part.IndexOf('-', 1);
                if (dash > 0) { long x = long.Parse(part.Substring(0, dash), CultureInfo.InvariantCulture), y = long.Parse(part.Substring(dash + 1), CultureInfo.InvariantCulture); for (long k = x; k <= y; k++) l.Add(k); }
                else l.Add(long.Parse(part, CultureInfo.InvariantCulture));
            }
            return l;
        }

        /// <summary>The research arguments a fresh run of this entry takes.</summary>
        public static Dictionary<string, string> FreshArgs(string runDir, RunEntry r)
        {
            var d = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var kv in r.Args) d[kv.Key] = kv.Value;
            if (r.Preset != null) d["preset"] = r.Preset;
            d["seed"] = r.Seed.ToString(CultureInfo.InvariantCulture); d["out"] = runDir;
            return d;
        }

        /// <summary>What a batch invocation does with a run now: skip, resume (from the newest checkpoint) or fresh; and the arguments.</summary>
        public static (string mode, List<string> args) Plan(string outDir, RunEntry r)
        {
            string runDir = Path.Combine(outDir, "runs", r.Name);
            var fresh = FreshArgs(runDir, r);
            var want = ResearchRunner.FromArgs(new Dictionary<string, string>(fresh)); // the spec and days this entry asks for
            int days = want.Days;
            string rj = Path.Combine(runDir, "run.json");
            if (File.Exists(rj))
            {
                var j = JObject.Parse(File.ReadAllText(rj));
                var had = new SortedDictionary<string, string>(StringComparer.Ordinal);
                if (j["spec_args"] is JObject sa) foreach (var kv in sa) had[kv.Key] = (string)kv.Value;
                if ((long?)j["seed"] != r.Seed || !had.SequenceEqual(want.SpecArgs))
                    return ("refused: " + runDir + " holds another run spec (seed " + (long?)j["seed"] + ", " + string.Join(" ", had.Select(kv => "--" + kv.Key + " " + kv.Value)) + ")", null);
                bool finished = (bool?)j["finished"] ?? false; int hadDays = (int?)j["days"] ?? 0; int done = (int?)j["days_completed"] ?? 0; int ext = (int?)j["extinct_day"] ?? -1;
                if (finished && (hadDays == days || ext >= 0 && done <= days)) return ("skip", new List<string>());
            }
            var ck = Directory.Exists(Path.Combine(runDir, "checkpoints")) ? Directory.GetFiles(Path.Combine(runDir, "checkpoints"), "ckpt-t*").OrderBy(x => x, StringComparer.Ordinal).LastOrDefault() : null;
            if (ck != null)
            {
                // a resume takes runner options only (the spec comes from the checkpoint); days and the cadences are given again
                var l = new List<string> { "--resume", ck };
                foreach (var kv in fresh) if (ResearchRunner.RunnerKeys.Contains(kv.Key) && kv.Key != "out" && kv.Key != "seed" && kv.Key != "preset") { l.Add("--" + kv.Key); l.Add(kv.Value); }
                return ("resume", l);
            }
            return ("fresh", fresh.SelectMany(kv => new[] { "--" + kv.Key, kv.Value }).ToList());
        }

        public static (int done, int skipped, int failed) Run(string outDir, List<RunEntry> runs, int workers, int cohortDays, TextWriter log)
        {
            Directory.CreateDirectory(Path.Combine(outDir, "runs"));
            string manifestPath = Path.Combine(outDir, "batch_manifest.json");
            // keep the attempt history of earlier invocations
            if (File.Exists(manifestPath))
            {
                try
                {
                    var old = JObject.Parse(File.ReadAllText(manifestPath));
                    var byName = ((JArray)old["runs"]).ToDictionary(x => (string)x["name"], x => x);
                    foreach (var r in runs) if (byName.TryGetValue(r.Name, out var x) && x["attempts"] is JArray at) r.Attempts.AddRange(at.ToObject<List<Dictionary<string, object>>>());
                }
                catch (JsonException) { }
            }
            var gate = new object();
            var invocations = new List<object>();
            void WriteManifest()
            {
                lock (gate)
                {
                    var doc = new Dictionary<string, object>
                    {
                        ["format"] = "god-research-batch/1", ["updated"] = DateTime.UtcNow.ToString("o"), ["workers"] = workers, ["code_hash"] = ResearchWorld.CodeHash(), ["git_commit"] = ResearchWorld.GitCommit(),
                        ["runs"] = runs.Select(r => new Dictionary<string, object> { ["name"] = r.Name, ["preset"] = r.Preset, ["preset_args"] = r.Preset != null ? Presets.Expand(r.Preset) : null, ["seed"] = r.Seed, ["args"] = r.Args, ["dir"] = Path.Combine("runs", r.Name), ["status"] = r.Status, ["attempts"] = r.Attempts }).ToList(),
                    };
                    File.WriteAllText(manifestPath + ".tmp", JsonConvert.SerializeObject(doc, Formatting.Indented));
                    File.Move(manifestPath + ".tmp", manifestPath, true);
                }
            }
            var queue = new Queue<RunEntry>(runs);
            int done = 0, skipped = 0, failed = 0;
            WriteManifest();
            var threads = new List<Thread>();
            for (int w = 0; w < Math.Min(workers, Math.Max(1, runs.Count)); w++)
            {
                var th = new Thread(() =>
                {
                    while (true)
                    {
                        RunEntry r;
                        lock (gate) { if (queue.Count == 0) return; r = queue.Dequeue(); }
                        var (mode, args) = Plan(outDir, r);
                        var at = new Dictionary<string, object> { ["mode"] = mode.StartsWith("refused") ? "refused" : mode, ["started"] = DateTime.UtcNow.ToString("o") };
                        if (mode == "skip" || args == null)
                        {
                            lock (gate) { r.Status = args == null ? mode : "finished"; if (args == null) failed++; else skipped++; log.WriteLine($"research-batch: {r.Name}: {mode}"); }
                            if (args == null) { at["why"] = mode; lock (gate) r.Attempts.Add(at); WriteManifest(); }
                            continue;
                        }
                        at["args"] = args;
                        lock (gate) { r.Status = "running"; log.WriteLine($"research-batch: {r.Name}: {mode} ({string.Join(" ", args)})"); }
                        WriteManifest();
                        var (exit, wall, peak) = Child(Path.Combine(outDir, "runs", r.Name), args);
                        at["exit"] = exit; at["wall_seconds"] = Math.Round(wall, 1); at["peak_working_set_mb"] = Math.Round(peak, 0); at["ended"] = DateTime.UtcNow.ToString("o");
                        lock (gate)
                        {
                            r.Attempts.Add(at);
                            r.Status = exit == 0 ? "finished" : "failed (exit " + exit + ")";
                            if (exit == 0) done++; else failed++;
                            log.WriteLine($"research-batch: {r.Name}: exit {exit}, {wall:0.0} s, peak {peak:0} MB");
                        }
                        WriteManifest();
                    }
                }) { IsBackground = false, Name = "batch-" + w };
                threads.Add(th); th.Start();
            }
            foreach (var th in threads) th.Join();
            WriteManifest();
            Report(outDir, runs, cohortDays);
            log.WriteLine($"research-batch: {runs.Count} runs: {done} run now, {skipped} already finished, {failed} failed or refused; {Path.Combine(outDir, "batch_summary.csv")}, {Path.Combine(outDir, "batch_report.md")}");
            return (done, skipped, failed);
        }

        /// <summary>Starts <c>god-train research ARGS</c> as a child process (this same build), its output appended to RUN/console.log.</summary>
        private static (int exit, double wall, double peakMb) Child(string runDir, List<string> args)
        {
            Directory.CreateDirectory(runDir);
            string self = Environment.ProcessPath;
            string dll = typeof(ResearchBatch).Assembly.Location;
            bool viaDotnet = self == null || Path.GetFileNameWithoutExtension(self).Equals("dotnet", StringComparison.OrdinalIgnoreCase) || !Path.GetFileNameWithoutExtension(self).StartsWith("god-train", StringComparison.OrdinalIgnoreCase);
            var psi = new ProcessStartInfo(viaDotnet ? "dotnet" : self) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
            if (viaDotnet) psi.ArgumentList.Add(dll);
            psi.ArgumentList.Add("research");
            foreach (var x in args) psi.ArgumentList.Add(x);
            var sw = Stopwatch.StartNew();
            double peak = 0;
            using (var logw = new StreamWriter(Path.Combine(runDir, "console.log"), true, new UTF8Encoding(false)) { AutoFlush = true })
            using (var p = new Process { StartInfo = psi })
            {
                object lk = new object();
                logw.WriteLine("# " + DateTime.UtcNow.ToString("o") + " research " + string.Join(" ", args));
                p.OutputDataReceived += (_, ev) => { if (ev.Data != null) lock (lk) logw.WriteLine(ev.Data); };
                p.ErrorDataReceived += (_, ev) => { if (ev.Data != null) lock (lk) logw.WriteLine("ERR " + ev.Data); };
                p.Start(); p.BeginOutputReadLine(); p.BeginErrorReadLine();
                while (!p.WaitForExit(1000)) { try { p.Refresh(); peak = Math.Max(peak, p.PeakWorkingSet64 / 1048576.0); } catch (InvalidOperationException) { } }
                p.WaitForExit();
                lock (lk) logw.WriteLine("# exit " + p.ExitCode + " after " + sw.Elapsed.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture) + " s");
                // the child records its own peak in run.json at the end; take the larger
                try { var j = JObject.Parse(File.ReadAllText(Path.Combine(runDir, "run.json"))); peak = Math.Max(peak, (double?)j["peak_working_set_mb"] ?? 0); } catch (Exception x) when (x is IOException || x is JsonException) { }
                return (p.ExitCode, sw.Elapsed.TotalSeconds, peak);
            }
        }

        /// <summary>batch_summary.csv (one row per run), each run's summary directory, batch_report.md.</summary>
        public static void Report(string outDir, List<RunEntry> runs, int cohortDays)
        {
            var ci = CultureInfo.InvariantCulture;
            var causes = ResearchRunner.Causes.Skip(1).ToArray();
            var csv = new StringBuilder();
            csv.Append("run,preset,seed,spec,status,finished,days_requested,days_completed,final_alive,extinct,extinct_day,founders,births,deaths," + string.Join(",", causes.Select(c => "d_" + c)) + ",max_generation,founder_lines_surviving,founder_lines,wall_seconds,attempts,peak_working_set_mb,final_hash\n");
            var md = new StringBuilder();
            md.Append("# Research batch report\n\n");
            md.Append($"Batch `{Path.GetFullPath(outDir)}`, {runs.Count} runs, written {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC by god-train research-batch (code {ResearchWorld.CodeHash()}, commit {ResearchWorld.GitCommit()}).\n\n");
            md.Append("| run | preset | seed | days | alive at end | extinct | births | deaths | max gen | lines surviving | wall s | peak MB | final hash |\n|---|---|---|---|---|---|---|---|---|---|---|---|---|\n");
            var sections = new StringBuilder();
            foreach (var r in runs)
            {
                string runDir = Path.Combine(outDir, "runs", r.Name);
                double wall = r.Attempts.Sum(x => x.TryGetValue("wall_seconds", out var v) && v != null ? Convert.ToDouble(v, ci) : 0);
                double peak = r.Attempts.Select(x => x.TryGetValue("peak_working_set_mb", out var v) && v != null ? Convert.ToDouble(v, ci) : 0).DefaultIfEmpty(0).Max();
                int attempts = r.Attempts.Count(x => (string)x["mode"] == "fresh" || (string)x["mode"] == "resume");
                string spec = r.Preset != null ? string.Join(" ", Presets.Expand(r.Preset).Concat(r.Args.Where(kv => !ResearchRunner.RunnerKeys.Contains(kv.Key))).GroupBy(kv => kv.Key).Select(g => "--" + g.Key + " " + g.Last().Value))
                    : string.Join(" ", r.Args.Where(kv => !ResearchRunner.RunnerKeys.Contains(kv.Key)).Select(kv => "--" + kv.Key + " " + kv.Value));
                if (!File.Exists(Path.Combine(runDir, "lineage.jsonl")))
                {
                    csv.Append(string.Join(",", r.Name, r.Preset ?? "", r.Seed.ToString(ci), "\"" + spec + "\"", r.Status) + "\n");
                    md.Append($"| {r.Name} | {r.Preset} | {r.Seed} | - | - | - | - | - | - | - | - | - | {r.Status} |\n");
                    continue;
                }
                Summariser.RunSummary s;
                try { s = Summariser.Analyse(runDir, cohortDays, Path.Combine(runDir, "summary")); }
                catch (Exception x) when (x is IOException || x is JsonException || x is FormatException) { csv.Append(string.Join(",", r.Name, r.Preset ?? "", r.Seed.ToString(ci), "\"" + spec + "\"", "summary failed: " + x.Message.Replace(',', ';')) + "\n"); continue; }
                if (wall == 0) wall = s.WallSeconds;
                if (peak == 0) peak = s.PeakWorkingSetMb;
                csv.Append(string.Join(",", r.Name, r.Preset ?? "", r.Seed.ToString(ci), "\"" + spec + "\"", r.Status, s.Finished ? "1" : "0", s.DaysRequested.ToString(ci), s.DaysCompleted.ToString(ci), s.FinalAlive.ToString(ci), s.Extinct ? "1" : "0", s.Extinct ? s.ExtinctDay.ToString(ci) : "",
                    s.Founders.ToString(ci), s.Births.ToString(ci), s.Deaths.ToString(ci), string.Join(",", causes.Select(c => s.DeathsByCause.TryGetValue(c, out var n) ? n.ToString(ci) : "0")), s.MaxGeneration.ToString(ci),
                    s.LinesSurviving.ToString(ci), s.LinesTotal.ToString(ci), wall.ToString("0.0", ci), attempts.ToString(ci), peak.ToString("0", ci), s.FinalHash ?? "") + "\n");
                md.Append($"| {r.Name} | {r.Preset} | {r.Seed} | {s.DaysCompleted}/{s.DaysRequested} | {s.FinalAlive} | {(s.Extinct ? "day " + s.ExtinctDay : "no")} | {s.Births} | {s.Deaths} | {s.MaxGeneration} | {s.LinesSurviving}/{s.LinesTotal} | {wall:0} | {peak:0} | `{s.FinalHash}` |\n");
                sections.Append(s.Markdown.Replace("### " + r.Name, "### " + r.Name + " (runs/" + r.Name + "/summary)"));
            }
            md.Append("\n## Runs\n\n").Append(sections).Append("\n## Labels\n\n").Append(Summariser.Labels);
            md.Append("\nPer-run tables (cohorts, generations, lineages, personality_time, observed_strategy, production, territory, stability, learned) are in each run's summary directory; batch_summary.csv has one row per run; batch_manifest.json has every attempt.\n");
            File.WriteAllText(Path.Combine(outDir, "batch_summary.csv"), csv.ToString());
            File.WriteAllText(Path.Combine(outDir, "batch_report.md"), md.ToString());
            Comparison.Write(outDir, Path.Combine(outDir, "batch_comparison.md"));
        }
    }
}
