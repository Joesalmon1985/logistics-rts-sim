using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using God.Sim;
using God.Sim.Unified;
using God.Train.Heuristic;

namespace God.Train.Scenario
{
    /// <summary>
    /// D19 WP2: <c>god-train scenario-check --seeds 900001-900020 --factions 1,2,3,6 [--prim M] [--persons 12] [--json f]</c>. For each seed and
    /// developed faction count it builds the same setup the run builds (<see cref="HeuristicRun.ApplyTuning"/>, <see cref="ScenarioBuilder"/>)
    /// before tick 0 and reports the placement: settlements placed of needed, per faction raw coverage (of 6), corner distances inside and
    /// between factions, shared hexes, per settlement resources, room (legal sites in the settlement radius) and extractor distances.
    /// Nothing is stepped; the footer counts the seeds that fit per faction count.
    /// </summary>
    public static class ScenarioCheck
    {
        public static ScenarioReport Build(long seed, ScenarioSpec sc, int perTribe, out GodState state)
        {
            var spec = new HRunSpec { Seed = seed, Scenario = sc, Tribes = sc.Total, PerTribe = perTribe };
            var tuning = new SimTuning();
            HeuristicRun.ApplyTuning(spec, tuning);
            tuning.Unification.Brain.Kind = BrainKind.Heuristic;
            var setup = new GameSetup((ulong)seed, GameSetup.NoHuman, Math.Max(2, spec.Tribes)) { Population = true, StartNpcsPerFaction = perTribe, Victory = VictorySpec.SandboxOnly() };
            ScenarioBuilder.Configure(sc, setup, perTribe);
            var sim = GodSim.Create(setup, tuning);
            state = sim.State;
            return ScenarioBuilder.Apply(sc, state);
        }

        public static int Command(Dictionary<string, string> a, System.IO.TextWriter o, System.IO.TextWriter e)
        {
            var seeds = God.Train.Honesty.SeedPolicy.ParseSeeds(a.TryGetValue("seeds", out var sv) ? sv : "900001-900020");
            var counts = (a.TryGetValue("factions", out var fv) ? fv : "1,2,3,6").Split(',').Select(x => int.Parse(x.Trim())).ToArray();
            int prim = a.TryGetValue("prim", out var pv) ? int.Parse(pv) : 0;
            int per = a.TryGetValue("persons", out var pp) ? int.Parse(pp) : 12;
            int workers = a.TryGetValue("workers", out var wv) ? int.Parse(wv) : 4;
            var jobs = new List<(long seed, int n)>();
            foreach (int n in counts) foreach (long sd in seeds) jobs.Add((sd, n));
            var rows = new Dictionary<string, object>[jobs.Count];
            var sw = System.Diagnostics.Stopwatch.StartNew();
            Parallel.For(0, jobs.Count, new ParallelOptions { MaxDegreeOfParallelism = workers }, j =>
            {
                var t0 = System.Diagnostics.Stopwatch.StartNew();
                var sc = new ScenarioSpec { Dev = jobs[j].n, Prim = prim };
                var rep = Build(jobs[j].seed, sc, per, out var s);
                var d = rep.ToJson(s);
                d["seed"] = jobs[j].seed; d["ms"] = t0.ElapsedMilliseconds;
                d["founders_adult"] = rep.Settlements.SelectMany(x => x.Founders).Count(id => s.Population.Find(id).Stage == LifeStage.Adult);
                rows[j] = d;
            });
            o.WriteLine("seed     dev  placed  cand(A/B)  mode    backtr  per faction: raw/6 intra(min-max) inter shared | rooms | extractor dist max | buildings min");
            foreach (var d in rows)
            {
                var fs = (List<Dictionary<string, object>>)d["factions"];
                var ss = (List<Dictionary<string, object>>)d["settlements"];
                string fac = string.Join(" ", fs.Select(f => $"{f["raw_coverage"]}/{f["intra_corner_distance_min"]}-{f["intra_corner_distance_max"]}/{f["inter_corner_distance_min"]}/{f["shared_hexes"]}"));
                string rooms = ss.Count > 0 ? $"{ss.Min(x => (int)x["room"])}-{ss.Max(x => (int)x["room"])}" : "-";
                int exMax = ss.Count > 0 ? ss.Max(x => ((List<int>)x["extractor_hall_distances"]).DefaultIfEmpty(0).Max()) : 0;
                int bMin = ss.Count > 0 ? ss.Min(x => (int)x["buildings"]) : 0;
                var cls = (int[])d["class_sizes"];
                o.WriteLine($"{d["seed"]}  {d["developed_factions"],2}  {d["placed"],3}/{d["needed"],-3} {d["candidates"],3}({cls[0]}/{cls[1]})  {d["search_mode"],-6} {d["search_backtracks"],6}  {fac} | {rooms} | {exMax} | {bMin}{((List<string>)d["problems"]).Count switch { 0 => "", int k => " problems " + k }}");
            }
            o.WriteLine("fits per developed faction count (placed == needed, 15 founders each, all sites legal):");
            var foot = new Dictionary<string, object>();
            foreach (int n in counts)
            {
                var rs = rows.Where(d => (int)d["developed_factions"] == n).ToList();
                int fit = rs.Count(d => (bool)d["fits"] && (bool)d["all_legal"]);
                o.WriteLine($"  dev:{n}{(prim > 0 ? ",prim:" + prim : "")}  {fit}/{rs.Count}");
                foot["dev" + n] = fit + "/" + rs.Count;
            }
            o.WriteLine($"  {sw.Elapsed.TotalSeconds:0.0} s");
            if (a.TryGetValue("json", out var jf))
                System.IO.File.WriteAllText(jf, Newtonsoft.Json.JsonConvert.SerializeObject(new Dictionary<string, object> { ["fits"] = foot, ["rows"] = rows }, Newtonsoft.Json.Formatting.Indented));
            return 0;
        }
    }
}
