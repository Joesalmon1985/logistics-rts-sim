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
            return Build(seed, sc, perTribe, out state, out _);
        }

        public static ScenarioReport Build(long seed, ScenarioSpec sc, int perTribe, out GodState state, out HRunSpec spec)
        {
            spec = new HRunSpec { Seed = seed, Scenario = sc, Tribes = sc.Total, PerTribe = perTribe };
            var tuning = new SimTuning();
            HeuristicRun.ApplyTuning(spec, tuning);
            tuning.Unification.Brain.Kind = BrainKind.Heuristic;
            var setup = new GameSetup((ulong)seed, GameSetup.NoHuman, Math.Max(2, spec.Tribes)) { Population = true, StartNpcsPerFaction = perTribe, Victory = VictorySpec.SandboxOnly() };
            ScenarioBuilder.Configure(sc, setup, perTribe);
            var sim = GodSim.Create(setup, tuning);
            state = sim.State;
            return ScenarioBuilder.Apply(sc, state);
        }

        /// <summary>D27 WP3: designs placed and missing per faction, recipes reachable, start-input totals, knowledge.</summary>
        static void D27Summary(Dictionary<string, object>[] rows, int[] counts, System.IO.TextWriter o)
        {
            foreach (int n in counts)
            {
                var rs = rows.Where(d => (int)d["developed_factions"] == n && d.ContainsKey("designs_placed")).ToList();
                if (rs.Count == 0) continue;
                o.WriteLine($"  dev:{n} D27 developed economy ({rs.Count} seeds):");
                foreach (var d in rs)
                {
                    var pl = (List<Dictionary<string, object>>)d["designs_placed"];
                    var ca = (List<Dictionary<string, object>>)d["chain_access"];
                    var mi = (List<Dictionary<string, object>>)d["designs_missing"];
                    string fac = string.Join(" ", pl.Select((p, i) => $"{((List<string>)p["designs"]).Count}/{mi.Count(m => (int)m["faction"] == i)}/{ca[i]["reachable"]}of{ca[i]["recipes"]}"));
                    var tot = (SortedDictionary<string, int>)d["start_inputs_total"];
                    o.WriteLine($"    {d["seed"]} designs held/missing/recipes reachable per faction: {fac} | start inputs {tot.Values.Sum()} units in {tot.Count} wares | know-all {d["knowledge_all"]}/{d["knowledge_checked"]}");
                }
                var miss = new SortedDictionary<string, (int n, string why)>(StringComparer.Ordinal);
                foreach (var d in rs) foreach (var m in (List<Dictionary<string, object>>)d["designs_missing"]) { string k = (string)m["design"]; miss[k] = miss.TryGetValue(k, out var v) ? (v.n + 1, v.why) : (1, (string)m["reason"]); }
                o.WriteLine($"    missing designs (faction-seeds of {rs.Sum(d => (int)d["developed_factions"])}):");
                foreach (var kv in miss) o.WriteLine($"      {kv.Key} x{kv.Value.n}: {kv.Value.why}");
                var blocked = new SortedDictionary<string, int>(StringComparer.Ordinal);
                foreach (var d in rs) foreach (var c in (List<Dictionary<string, object>>)d["chain_access"]) foreach (var b in (List<Dictionary<string, object>>)c["blocked"]) { string k = $"{b["station"]} R{b["recipe"]} missing {string.Join("+", (List<string>)b["missing"])}"; blocked[k] = (blocked.TryGetValue(k, out int v) ? v : 0) + 1; }
                o.WriteLine($"    blocked recipes (faction-seeds):");
                foreach (var kv in blocked) o.WriteLine($"      {kv.Key} x{kv.Value}");
                var st = new SortedDictionary<string, int>(StringComparer.Ordinal);
                foreach (var d in rs) foreach (var kv in (SortedDictionary<string, int>)d["start_inputs_total"]) st[kv.Key] = (st.TryGetValue(kv.Key, out int v) ? v : 0) + kv.Value;
                o.WriteLine($"    start inputs total: {string.Join(", ", st.Select(kv => kv.Key + " " + kv.Value))}");
            }
        }

        public static int Command(Dictionary<string, string> a, System.IO.TextWriter o, System.IO.TextWriter e)
        {
            var seeds = God.Train.Honesty.SeedPolicy.ParseSeeds(a.TryGetValue("seeds", out var sv) ? sv : "900001-900020");
            var counts = (a.TryGetValue("factions", out var fv) ? fv : "1,2,3,6").Split(',').Select(x => int.Parse(x.Trim())).ToArray();
            int prim = a.TryGetValue("prim", out var pv) ? int.Parse(pv) : 0;
            int per = a.TryGetValue("persons", out var pp) ? int.Parse(pp) : 12;
            int workers = a.TryGetValue("workers", out var wv) ? int.Parse(wv) : 4;
            string with = a.TryGetValue("with", out var wthv) ? wthv : ""; // D27 WP3: more scenario options, e.g. full:1,stock:2
            var jobs = new List<(long seed, int n)>();
            foreach (int n in counts) foreach (long sd in seeds) jobs.Add((sd, n));
            var rows = new Dictionary<string, object>[jobs.Count];
            var sw = System.Diagnostics.Stopwatch.StartNew();
            Parallel.For(0, jobs.Count, new ParallelOptions { MaxDegreeOfParallelism = workers }, j =>
            {
                var t0 = System.Diagnostics.Stopwatch.StartNew();
                var sc = with.Length == 0 ? new ScenarioSpec { Dev = jobs[j].n, Prim = prim } : ScenarioSpec.Parse("dev:" + jobs[j].n + ",prim:" + prim + "," + with);
                var rep = Build(jobs[j].seed, sc, per, out var s, out var hs);
                if (sc.Full != 0 || sc.Stock != 0) ScenarioBuilder.KnowledgeCheck(s, rep, hs, true); // D27 WP3: GrantStart as the run does, then count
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
            // D23: roads, connection, buildings per settlement, extractors per productive hex
            foreach (int n in counts)
            {
                var rs = rows.Where(d => (int)d["developed_factions"] == n).ToList();
                var ss = rs.SelectMany(d => (List<Dictionary<string, object>>)d["settlements"]).ToList();
                var bs = ss.Select(x => (int)x["buildings"]).ToList();
                var ex = ss.SelectMany(x => (List<int>)x["extractors_per_hex"]).ToList();
                int hqs = rs.Sum(d => (int)d["hqs_completed_dev"]), founders = rs.Sum(d => (int)d["founders_adult"]);
                o.WriteLine($"  dev:{n} D23: HQs {hqs} ({(rs.Count > 0 ? hqs / (double)rs.Count : 0):0.0}/seed), adult founders {founders} ({(rs.Count > 0 ? founders / (double)rs.Count : 0):0.0}/seed), roads {rs.Sum(d => (int)d["roads_dev"])}, seeds with every network connected {rs.Count(d => (int)d["networks_connected"] == n)}/{rs.Count}, roads at foreign HQ {rs.Sum(d => (int)d["roads_at_foreign_hq"])}, buildings on roads {rs.Sum(d => (int)d["buildings_on_roads"])}, outside area {rs.Sum(d => (int)d["buildings_outside_area"])}");
                if (bs.Count > 0) o.WriteLine($"    buildings per settlement min {bs.Min()} mean {bs.Average():0.0}, short of 15: {bs.Count(b => b < 15)}/{bs.Count}; corridor buildings {ss.Sum(x => (int)x["corridor_buildings"])}; room (r) min {ss.Min(x => (int)x["room"])} median {ss.Select(x => (int)x["room"]).OrderBy(v => v).ElementAt(ss.Count / 2)}");
                // D25.7: cities, overflow, own buildings, room left in each radius
                if (ss.Count > 0 && ss[0].ContainsKey("city"))
                {
                    var own = ss.Select(x => (int)x["buildings_own"]).ToList();
                    var tot = ss.Select(x => (int)x["buildings_own"] + (int)x["overflow_to_city"]).ToList();
                    var left = ss.Select(x => (int)x["room_left"]).OrderBy(v => v).ToList();
                    var cityLeft = ss.Where(x => (bool)x["city"]).Select(x => (int)x["room_left"]).OrderBy(v => v).ToList();
                    o.WriteLine($"    D25.7: cities {rs.Sum(d => (int)d["cities_dev"])} (Citadel and L2 {rs.Sum(d => (int)d["cities_citadel_l2"])}), seeds with {n} cities {rs.Count(d => (int)d["cities_dev"] == n)}/{rs.Count}, Citadel/level mismatches {rs.Sum(d => (int)d["citadel_level_mismatch"])}, roll weight max {rs.Max(d => (int)d["roll_weight_max"])}");
                    o.WriteLine($"    own buildings per settlement min {own.Min()} mean {own.Average():0.00}, short of 15 {own.Count(b => b < 15)}/{own.Count}; with overflow to the city min {tot.Min()} mean {tot.Average():0.00}, short of 15 {tot.Count(b => b < 15)}; overflow dwellings {ss.Sum(x => (int)x["overflow_to_city"])}");
                    o.WriteLine($"    room left in the radius (free dwelling sites at the end): settlements min {left.First()} median {left[left.Count / 2]}; cities min {(cityLeft.Count > 0 ? cityLeft.First() : 0)} median {(cityLeft.Count > 0 ? cityLeft[cityLeft.Count / 2] : 0)}");
                    foreach (var d in rs) foreach (var x in (List<Dictionary<string, object>>)d["settlements"]) if ((int)x["buildings_own"] + (int)x["overflow_to_city"] < 15 || (int)x["overflow_to_city"] > 0) o.WriteLine($"      seed {d["seed"]} {x["faction"]}/{x["index"]}: own {x["buildings_own"]}, overflow to city {x["overflow_to_city"]}{((bool)x["city"] ? " (city)" : "")}");
                }
                if (ex.Count > 0) o.WriteLine($"    extractors per productive hex: mean {ex.Average():0.00}, =2 {100.0 * ex.Count(v => v >= 2) / ex.Count:0}%, =1 {100.0 * ex.Count(v => v == 1) / ex.Count:0}%, =0 {100.0 * ex.Count(v => v == 0) / ex.Count:0}%");
            }
            if (with.Length > 0) D27Summary(rows, counts, o);
            o.WriteLine($"  {sw.Elapsed.TotalSeconds:0.0} s");
            if (a.TryGetValue("json", out var jf))
                System.IO.File.WriteAllText(jf, Newtonsoft.Json.JsonConvert.SerializeObject(new Dictionary<string, object> { ["fits"] = foot, ["rows"] = rows }, Newtonsoft.Json.Formatting.Indented));
            return 0;
        }
    }
}
