using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace God.Train.Heuristic
{
    /// <summary>D24 baseline: <c>god-train time-budget --tribes 1 --persons 12 --days 10 --seeds 900001-900020 [--know-every N --know-what both] [--json path]</c>.
    /// Runs the heuristic runner with the TimeBudgetObserver; emits per-seed category ticks and shares, mean and range. Observer only.</summary>
    public static class TimeBudgetCommand
    {
        public static int Command(Dictionary<string, string> a, TextWriter o, TextWriter e)
        {
            if (a.ContainsKey("needs")) return NeedsTable.Command(a, o, e);
            var seeds = God.Train.Honesty.SeedPolicy.ParseSeeds(a.TryGetValue("seeds", out var sv) ? sv : "900001-900020");
            int workers = a.TryGetValue("workers", out var wv) ? int.Parse(wv) : 4;
            string outFile = a.TryGetValue("json", out var jv) ? jv : "out/time_budget.json";
            var jobs = seeds.Select(sd => { var sp = HeuristicRun.FromArgs(a, sd, "heuristic", 10, 1); sp.TimeBudget = true; return sp; }).ToList();
            var res = new HRunResult[jobs.Count];
            Parallel.For(0, jobs.Count, new ParallelOptions { MaxDegreeOfParallelism = workers }, j => res[j] = HeuristicRun.Run(jobs[j]));
            var N = TimeBudgetObserver.Names;
            var perSeed = new List<Dictionary<string, object>>();
            var shares = new List<double[]>();
            for (int j = 0; j < res.Length; j++)
            {
                var f = res[j].Family; long live = f.TryGetValue("d24_living_ticks", out var lv) ? lv : 0;
                var sh = N.Select(n => live > 0 ? (double)f["d24_" + n + "_ticks"] / live : 0).ToArray(); shares.Add(sh);
                var d = new Dictionary<string, object> { ["seed"] = jobs[j].Seed, ["living_ticks"] = live, ["person_days"] = f["d24_person_days"], ["day_sum_violations"] = f["d24_day_sum_violations"], ["alive_end"] = res[j].AliveEnd, ["hash"] = res[j].Hash.ToString() };
                for (int i = 0; i < N.Length; i++) { d[N[i] + "_ticks"] = f["d24_" + N[i] + "_ticks"]; d[N[i] + "_share"] = Math.Round(sh[i], 4); }
                d["mean_need"] = f.Where(k => k.Key.StartsWith("d26_need_sum_")).ToDictionary(k => k.Key.Substring(13), k => live > 0 ? Math.Round((double)k.Value / live, 1) : 0);
                d["bare_play_ticks"] = f.TryGetValue("d26_bare_play_ticks", out var bp) ? bp : 0; d["bare_rest_ticks"] = f.TryGetValue("d26_bare_rest_ticks", out var br) ? br : 0;
                d["travel_by_goal"] = f.Where(k => k.Key.StartsWith("d24_travel_goal_")).ToDictionary(k => k.Key.Substring(16), k => k.Value);
                perSeed.Add(d);
            }
            var summary = new Dictionary<string, object>();
            for (int i = 0; i < N.Length; i++) summary[N[i]] = new Dictionary<string, double> { ["mean"] = Math.Round(shares.Average(s => s[i]), 4), ["min"] = Math.Round(shares.Min(s => s[i]), 4), ["max"] = Math.Round(shares.Max(s => s[i]), 4) };
            var doc = new Dictionary<string, object>
            {
                ["label"] = "D24 time budget: observer counts of person-ticks by category (heuristic reference brain, mechanical evidence, not learned or emergent)",
                ["args"] = a, ["seeds"] = seeds, ["summary_share_of_living_ticks"] = summary, ["runs"] = perSeed,
            };
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outFile)));
            File.WriteAllText(outFile, Newtonsoft.Json.JsonConvert.SerializeObject(doc, Newtonsoft.Json.Formatting.Indented));
            foreach (var n in N) { var s = (Dictionary<string, double>)summary[n]; o.WriteLine(n.PadRight(28) + " mean " + (s["mean"] * 100).ToString("F1") + "%  range " + (s["min"] * 100).ToString("F1") + "-" + (s["max"] * 100).ToString("F1") + "%"); }
            o.WriteLine("mean pressure per living person-tick (0-1000), mean over seeds:");
            foreach (var ch in ((Dictionary<string, double>)perSeed[0]["mean_need"]).Keys) o.WriteLine("  " + ch.PadRight(10) + " " + perSeed.Average(d => ((Dictionary<string, double>)d["mean_need"])[ch]).ToString("F0"));
            o.WriteLine("bare play ticks per person-day " + (perSeed.Sum(d => Convert.ToDouble(d["bare_play_ticks"])) / Math.Max(1, perSeed.Sum(d => Convert.ToDouble(d["person_days"])))).ToString("F1")
                + ", bare rest ticks per person-day " + (perSeed.Sum(d => Convert.ToDouble(d["bare_rest_ticks"])) / Math.Max(1, perSeed.Sum(d => Convert.ToDouble(d["person_days"])))).ToString("F1"));
            o.WriteLine("seeds " + seeds.Count() + ", day-sum violations " + perSeed.Sum(d => Convert.ToInt64(d["day_sum_violations"])));
            return 0;
        }
    }
}
