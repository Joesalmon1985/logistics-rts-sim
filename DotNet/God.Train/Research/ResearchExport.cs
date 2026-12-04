using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;

namespace God.Train.Research
{
    /// <summary>
    /// D28 viewer: <c>god-train research-export --run DIR --out FILE.json [--name KEY] [--label TEXT] [--build TEXT] [--js 1]</c> writes ONE compact
    /// JSON with a research run's history for the replay viewer's History page (tools/replay-viewer/index.html): the daily population,
    /// the statistics windows (stats.csv: deaths by cause, generations, founder lines, assigned archetype counts, inherited newborn
    /// phenotype means, learned-by-source counts, territory), crafted units per ware class and window (stats_long made.*), the Phase 3
    /// observer's cumulative food by source where recorded, event counts per window (events_daily.csv) and the cost rows (memory.csv).
    /// It only reads the run's files and is deterministic: the same run directory gives byte-identical output.
    /// <c>--js 1</c> also writes FILE.json.js, which registers the history in <c>window.RESEARCH_HISTORY[KEY]</c> so a page opened
    /// from disk can load it with a script tag.
    /// </summary>
    public static class ResearchExport
    {
        private static readonly CultureInfo Ci = CultureInfo.InvariantCulture;

        /// <summary>The stats.csv columns exported, in this order (a missing column is written as null).</summary>
        public static readonly string[] WindowCols =
        {
            "day", "alive", "ever", "births", "deaths", "d_starvation", "d_wound", "d_disease", "d_old_age", "d_childbirth", "d_exposure", "d_violence", "d_accident",
            "gen_mean", "gen_max", "founders_alive", "lines_alive", "lines_total",
            "living_arch_hawk", "living_arch_dove", "living_arch_retaliator",
            "newborn_n", "newborn_pheno_fertility_mean", "newborn_pheno_health_mean", "newborn_pheno_lifespan_mean", "newborn_pheno_curiosity_mean", "newborn_pheno_learn_rate_mean",
            "learned_own", "learned_observed", "learned_taught", "learned_told", "learned_taught_kin", "learned_told_kin",
            "buildings", "sites", "hqs", "roads", "cities", "ground_units", "bin_units",
        };

        /// <summary>Phase 3 observer keys (cumulative) exported per window when present; a key ending in '.' is the sum of its family (per ware or crop).</summary>
        public static readonly string[] FoodKeys = { "obs.p3.nutrition_produced_forage", "obs.p3.nutrition_produced_made", "obs.p3.nutrition_eaten_forage", "obs.p3.nutrition_eaten_made",
            "obs.p3.crop_planted.", "obs.p3.crop_harvested.", "obs.p3.tool_use.", "obs.p3.units_spoiled." };
        private static string FoodKeyOf(string key) { foreach (var k in FoodKeys) if (k[k.Length - 1] == '.' ? key.StartsWith(k, StringComparison.Ordinal) : key == k) return k; return null; }

        public static int Command(Dictionary<string, string> a, TextWriter o, TextWriter e)
        {
            if (!a.TryGetValue("run", out var dir) || !a.TryGetValue("out", out var outFile)) { e.WriteLine("research-export --run DIR --out FILE.json [--name KEY] [--label TEXT] [--build TEXT] [--js 1]"); return Cli.Usage; }
            var enc = new UTF8Encoding(false);
            if (a.TryGetValue("recording", out var recFile))
            {
                // --recording REC.json: the lineage records of the persons in a replay recording (person panel), registered under the recording's file name
                if (!File.Exists(Path.Combine(dir, "lineage.jsonl"))) { e.WriteLine("research-export: no lineage.jsonl in " + dir); return Cli.Usage; }
                string lj = LineageFor(dir, recFile), key = a.TryGetValue("name", out var rn) ? rn : Path.GetFileName(recFile);
                var rd = Path.GetDirectoryName(Path.GetFullPath(outFile)); if (!string.IsNullOrEmpty(rd)) Directory.CreateDirectory(rd);
                File.WriteAllText(outFile, lj, enc);
                if (a.TryGetValue("js", out var rjs) && rjs != "0") File.WriteAllText(outFile + ".js", "(window.REPLAY_LINEAGE=window.REPLAY_LINEAGE||{})[" + Q(key) + "]=" + lj + ";\n", enc);
                o.WriteLine($"research-export: lineage of {key} -> {outFile} ({lj.Length / 1024} KB)");
                return Cli.Ok;
            }
            if (!File.Exists(Path.Combine(dir, "stats.csv"))) { e.WriteLine("research-export: no stats.csv in " + dir); return Cli.Usage; }
            string name = a.TryGetValue("name", out var n) ? n : Path.GetFileName(Path.GetFullPath(dir).TrimEnd('\\', '/'));
            string json = Export(dir, name, a.TryGetValue("label", out var l) ? l : null, a.TryGetValue("build", out var b) ? b : null);
            var od = Path.GetDirectoryName(Path.GetFullPath(outFile)); if (!string.IsNullOrEmpty(od)) Directory.CreateDirectory(od);
            File.WriteAllText(outFile, json, enc);
            if (a.TryGetValue("js", out var js) && js != "0")
                File.WriteAllText(outFile + ".js", "(window.RESEARCH_HISTORY=window.RESEARCH_HISTORY||{})[" + Q(name) + "]=" + json + ";\n", enc);
            o.WriteLine($"research-export: {name} -> {outFile} ({json.Length / 1024} KB)");
            return Cli.Ok;
        }

        private static string Q(string s) => Newtonsoft.Json.JsonConvert.ToString(s ?? "");

        /// <summary>A number as JSON: integers as they are, others to 2 decimals; empty or unparsable cells as null.</summary>
        private static string Num(string cell)
        {
            if (string.IsNullOrEmpty(cell) || !double.TryParse(cell, NumberStyles.Float, Ci, out var v) || double.IsNaN(v) || double.IsInfinity(v)) return "null";
            return Num(v);
        }
        private static string Num(double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return "null";
            double r = Math.Round(v, 2, MidpointRounding.AwayFromZero);
            return r == Math.Floor(r) && Math.Abs(r) < 9e15 ? ((long)r).ToString(Ci) : r.ToString("0.##", Ci);
        }

        public static string Export(string dir, string name, string label, string build)
        {
            var sb = new StringBuilder(1 << 16);
            JObject run = File.Exists(Path.Combine(dir, "run.json")) ? JObject.Parse(File.ReadAllText(Path.Combine(dir, "run.json"))) : new JObject();
            string S(string k) => run[k] != null && run[k].Type != JTokenType.Null ? (string)run[k] : null;
            var spec = run["spec_args"] as JObject;
            string specStr = spec == null ? "" : string.Join(" ", spec.Properties().OrderBy(p => p.Name, StringComparer.Ordinal).Select(p => "--" + p.Name + " " + (string)p.Value));
            string SpecOr(string k, string dflt) => spec != null && spec[k] != null ? (string)spec[k] : dflt;

            var (pix, pop) = Summariser.ReadCsv(Path.Combine(dir, "population_daily.csv"));
            var (six, stats) = Summariser.ReadCsv(Path.Combine(dir, "stats.csv"));
            var (mix, mem) = Summariser.ReadCsv(Path.Combine(dir, "memory.csv"));
            var (eix, ev) = Summariser.ReadCsv(Path.Combine(dir, "events_daily.csv"));

            // stats_long: made.<ware> per window, cumulative Phase 3 food keys
            var made = new SortedDictionary<int, SortedDictionary<string, long>>();
            var food = new SortedDictionary<int, SortedDictionary<string, long>>();
            var sl = Path.Combine(dir, "stats_long.csv");
            if (File.Exists(sl))
                foreach (var line in File.ReadLines(sl).Skip(1))
                {
                    var p = line.Split(','); if (p.Length != 3) continue;
                    if (!int.TryParse(p[0], NumberStyles.Integer, Ci, out int d) || !long.TryParse(p[2], NumberStyles.Integer, Ci, out long v)) continue;
                    if (p[1].StartsWith("made.", StringComparison.Ordinal))
                    { if (!made.TryGetValue(d, out var m)) made[d] = m = new SortedDictionary<string, long>(StringComparer.Ordinal); m[p[1].Substring(5)] = v; }
                    else if (p[1].StartsWith("obs.p3.", StringComparison.Ordinal) && FoodKeyOf(p[1]) is string fk)
                    { if (!food.TryGetValue(d, out var f)) food[d] = f = new SortedDictionary<string, long>(StringComparer.Ordinal); f[fk] = (f.TryGetValue(fk, out long f0) ? f0 : 0) + v; }
                }

            int daysDone = pop.Count > 0 && pix.TryGetValue("day", out int pdi) ? int.Parse(pop[pop.Count - 1][pdi], Ci) : 0;
            sb.Append("{\"format\":\"god-research-history/1\"");
            sb.Append(",\"name\":").Append(Q(name)).Append(",\"label\":").Append(Q(label ?? name)).Append(",\"build\":").Append(Q(build ?? ""));
            sb.Append(",\"code_hash\":").Append(Q(S("code_hash") ?? "")).Append(",\"preset\":").Append(Q(S("preset") ?? "")).Append(",\"seed\":").Append(run["seed"] != null ? ((long)run["seed"]).ToString(Ci) : "0");
            sb.Append(",\"spec\":").Append(Q(specStr)).Append(",\"release_dead\":").Append(Q(SpecOr("release-dead", "0"))).Append(",\"overlay\":").Append(Q(SpecOr("overlay", "1")));
            sb.Append(",\"archetypes\":").Append(SpecOr("archetypes", "0") == "1" ? "true" : "false");
            sb.Append(",\"days_requested\":").Append(run["days"] != null ? ((int)run["days"]).ToString(Ci) : "0").Append(",\"days_completed\":").Append(daysDone.ToString(Ci));
            sb.Append(",\"extinct_day\":").Append(run["extinct_day"] != null && run["extinct_day"].Type != JTokenType.Null ? ((int)run["extinct_day"]).ToString(Ci) : "null");

            // daily population: day, alive, births, deaths
            sb.Append(",\"daily\":{\"cols\":[\"day\",\"alive\",\"births\",\"deaths\"],\"rows\":[");
            bool first = true;
            foreach (var r in pop)
            {
                if (!first) sb.Append(','); first = false;
                sb.Append('[').Append(Num(Cell(r, pix, "day"))).Append(',').Append(Num(Cell(r, pix, "alive"))).Append(',').Append(Num(Cell(r, pix, "births"))).Append(',').Append(Num(Cell(r, pix, "deaths"))).Append(']');
            }
            sb.Append("]}");

            // statistics windows, with crafted units per ware class and the food keys
            var classes = Comparison.WareClasses;
            sb.Append(",\"windows\":{\"cols\":[").Append(string.Join(",", WindowCols.Select(Q)));
            foreach (var c in classes) sb.Append(',').Append(Q("made_" + c));
            sb.Append(',').Append(Q("made_kinds"));
            foreach (var k in FoodKeys) sb.Append(',').Append(Q(k.Substring("obs.p3.".Length).TrimEnd('.')));
            sb.Append("],\"rows\":[");
            first = true;
            foreach (var r in stats)
            {
                if (!first) sb.Append(','); first = false;
                sb.Append('[').Append(string.Join(",", WindowCols.Select(c => Num(Cell(r, six, c)))));
                int day = int.TryParse(Cell(r, six, "day"), NumberStyles.Integer, Ci, out int dd) ? dd : -1;
                var byClass = classes.ToDictionary(c => c, c => 0L); int kinds = 0;
                if (made.TryGetValue(day, out var m)) foreach (var kv in m) { if (kv.Value > 0) { byClass[Comparison.ClassOf(kv.Key)] += kv.Value; kinds++; } }
                foreach (var c in classes) sb.Append(',').Append(byClass[c].ToString(Ci));
                sb.Append(',').Append(kinds.ToString(Ci));
                food.TryGetValue(day, out var f);
                foreach (var k in FoodKeys) sb.Append(',').Append(f != null && f.TryGetValue(k, out long fv) ? fv.ToString(Ci) : "null");
                sb.Append(']');
            }
            sb.Append("]}");

            // the ten wares made most over the run, per window (for the goods panel)
            var tot = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var m in made.Values) foreach (var kv in m) tot[kv.Key] = (tot.TryGetValue(kv.Key, out long t) ? t : 0) + kv.Value;
            var top = tot.Where(kv => kv.Value > 0).OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal).Take(10).Select(kv => kv.Key).ToList();
            sb.Append(",\"top_wares\":{\"names\":[").Append(string.Join(",", top.Select(Q))).Append("],\"class\":[").Append(string.Join(",", top.Select(w => Q(Comparison.ClassOf(w))))).Append("],\"rows\":[");
            first = true;
            foreach (var r in stats)
            {
                if (!first) sb.Append(','); first = false;
                int day = int.TryParse(Cell(r, six, "day"), NumberStyles.Integer, Ci, out int dd) ? dd : -1;
                made.TryGetValue(day, out var m);
                sb.Append('[').Append(day.ToString(Ci));
                foreach (var w in top) sb.Append(',').Append(m != null && m.TryGetValue(w, out long v) ? v.ToString(Ci) : "0");
                sb.Append(']');
            }
            sb.Append("]}");

            // event counts per statistics window (events_daily.csv summed over the window's days)
            var kindsAll = new SortedSet<string>(StringComparer.Ordinal);
            var perDay = new SortedDictionary<int, Dictionary<string, long>>();
            if (eix.TryGetValue("day", out int edi) && eix.TryGetValue("kind", out int eki) && eix.TryGetValue("count", out int eci))
                foreach (var r in ev)
                {
                    if (r.Length <= Math.Max(edi, Math.Max(eki, eci))) continue;
                    int d = int.Parse(r[edi], Ci); kindsAll.Add(r[eki]);
                    if (!perDay.TryGetValue(d, out var dm)) perDay[d] = dm = new Dictionary<string, long>(StringComparer.Ordinal);
                    dm[r[eki]] = (dm.TryGetValue(r[eki], out long c0) ? c0 : 0) + long.Parse(r[eci], Ci);
                }
            var kl = kindsAll.ToList();
            sb.Append(",\"events\":{\"kinds\":[").Append(string.Join(",", kl.Select(Q))).Append("],\"rows\":[");
            first = true; int prev = 0;
            foreach (var r in stats)
            {
                int day = int.TryParse(Cell(r, six, "day"), NumberStyles.Integer, Ci, out int dd) ? dd : -1;
                if (day < 0) continue;
                var sum = new long[kl.Count];
                foreach (var kv in perDay) { if (kv.Key <= prev) continue; if (kv.Key > day) break; for (int i = 0; i < kl.Count; i++) if (kv.Value.TryGetValue(kl[i], out long c1)) sum[i] += c1; }
                if (!first) sb.Append(','); first = false;
                sb.Append('[').Append(day.ToString(Ci)); foreach (var x in sum) sb.Append(',').Append(x.ToString(Ci)); sb.Append(']');
                prev = day;
            }
            sb.Append("]}");

            // cost: every 10th day of memory.csv (and every day with a live-heap sample)
            sb.Append(",\"cost\":{\"cols\":[\"day\",\"alive\",\"ever\",\"day_s\",\"heap_mb\",\"live_heap_mb\",\"working_set_mb\",\"checkpoint_s\"],\"rows\":[");
            first = true;
            foreach (var r in mem)
            {
                int day = int.TryParse(Cell(r, mix, "day"), NumberStyles.Integer, Ci, out int dd) ? dd : -1;
                if (day < 0 || day % 10 != 0 && string.IsNullOrEmpty(Cell(r, mix, "live_heap_mb"))) continue;
                if (!first) sb.Append(','); first = false;
                sb.Append('[').Append(string.Join(",", new[] { "day", "alive", "npcs", "day_s", "heap_mb", "live_heap_mb", "working_set_mb", "checkpoint_s" }.Select(c => Num(Cell(r, mix, c))))).Append(']');
            }
            sb.Append("]}");
            sb.Append("}");
            return sb.ToString();
        }

        private static string Cell(string[] r, Dictionary<string, int> ix, string col) => ix.TryGetValue(col, out int i) && i < r.Length ? r[i] : "";

        private sealed class Rec { public int Id, Mother, Father, Gen, Tribe; public long Born; public bool Founder; public long Ended = -1; public string Cause = "", Arch = "", Obs = ""; public bool Dead; public List<int> Children = new List<int>(); }

        /// <summary>
        /// The lineage records (lineage.jsonl of the research run) of every person who appears in a replay recording, for the viewer's
        /// person panel: <c>{"format":"god-replay-lineage/1","run_end_tick":T,"cols":[...],"persons":{"id":[...]}}</c>. Each row: mother, biological
        /// father, generation, birth tick, tribe, founder (1/0), maternal founder line (the founder reached by following mothers), number of
        /// distinct founder ancestors (either parent), end tick (death, or the run's end for the living, -1 if unknown), dead (1/0), cause,
        /// assigned archetype, observed strategy class, children (ids). Deterministic: ids in ascending order.
        /// </summary>
        public static string LineageFor(string runDir, string recordingJson)
        {
            var rec = JObject.Parse(File.ReadAllText(recordingJson));
            var ids = new SortedSet<int>();
            foreach (var f in (JArray)rec["frames"]) foreach (JArray p in (JArray)f["p"]) ids.Add((int)p[0]);
            if (rec["events"] is JArray evs) foreach (JArray e in evs) if ((string)e[1] == "born") { ids.Add((int)e[2]); ids.Add((int)e[3]); }
            var all = new Dictionary<int, Rec>(); long endTick = 0;
            foreach (var line in File.ReadLines(Path.Combine(runDir, "lineage.jsonl")))
            {
                if (line.Length == 0) continue;
                var j = JObject.Parse(line); int id = (int)j["id"]; string k = (string)j["k"];
                long t = (long?)j["t"] ?? 0; if (t > endTick) endTick = t;
                if (k == "B") all[id] = new Rec { Id = id, Mother = (int)j["mother"], Father = (int)j["bio_father"], Gen = (int)j["gen"], Tribe = (int?)j["tribe"] ?? -1, Born = (long)j["born"], Founder = (int)j["founder"] == 1 };
                else if ((k == "D" || k == "A") && all.TryGetValue(id, out var r))
                { r.Ended = t; r.Dead = k == "D"; r.Cause = (string)j["cause"] ?? ""; r.Arch = (string)j["arch"] ?? ""; r.Obs = (string)j["observed_strategy"] ?? ""; }
            }
            foreach (var r in all.Values.OrderBy(x => x.Id)) { if (all.TryGetValue(r.Mother, out var m)) m.Children.Add(r.Id); if (r.Father != r.Mother && all.TryGetValue(r.Father, out var fa)) fa.Children.Add(r.Id); }
            var matri = new Dictionary<int, int>(); var anc = new Dictionary<int, HashSet<int>>();
            int Matri(int id) { var path = new List<int>(); int x = id; while (all.TryGetValue(x, out var r) && !r.Founder && !matri.ContainsKey(x)) { path.Add(x); x = r.Mother; } int top = matri.TryGetValue(x, out int mt) ? mt : all.TryGetValue(x, out var rr) && rr.Founder ? x : 0; foreach (var p in path) matri[p] = top; if (all.ContainsKey(x)) matri[x] = top; return top; }
            HashSet<int> Anc(int id)
            {
                if (anc.TryGetValue(id, out var s)) return s;
                // iterative post-order so 100+ generations do not recurse deeply
                var stack = new Stack<(int id, bool done)>(); stack.Push((id, false));
                while (stack.Count > 0)
                {
                    var (x, done) = stack.Pop(); if (anc.ContainsKey(x)) continue;
                    if (!all.TryGetValue(x, out var r)) { anc[x] = new HashSet<int>(); continue; }
                    if (r.Founder) { anc[x] = new HashSet<int> { x }; continue; }
                    if (!done) { stack.Push((x, true)); if (!anc.ContainsKey(r.Mother)) stack.Push((r.Mother, false)); if (!anc.ContainsKey(r.Father)) stack.Push((r.Father, false)); continue; }
                    var u = new HashSet<int>(anc.TryGetValue(r.Mother, out var a1) ? a1 : new HashSet<int>()); if (anc.TryGetValue(r.Father, out var a2)) u.UnionWith(a2); anc[x] = u;
                }
                return anc[id];
            }
            var sb = new StringBuilder();
            sb.Append("{\"format\":\"god-replay-lineage/1\",\"run_end_tick\":").Append(endTick.ToString(Ci))
              .Append(",\"cols\":[\"mother\",\"father\",\"gen\",\"born\",\"tribe\",\"founder\",\"maternal_founder\",\"founder_ancestors\",\"end\",\"dead\",\"cause\",\"arch\",\"observed\",\"children\"],\"persons\":{");
            bool first = true;
            foreach (int id in ids)
            {
                if (!all.TryGetValue(id, out var r)) continue;
                if (!first) sb.Append(','); first = false;
                sb.Append('"').Append(id.ToString(Ci)).Append("\":[").Append(r.Mother.ToString(Ci)).Append(',').Append(r.Father.ToString(Ci)).Append(',').Append(r.Gen.ToString(Ci)).Append(',').Append(r.Born.ToString(Ci))
                  .Append(',').Append(r.Tribe.ToString(Ci)).Append(',').Append(r.Founder ? "1" : "0").Append(',').Append(Matri(id).ToString(Ci)).Append(',').Append(Anc(id).Count.ToString(Ci))
                  .Append(',').Append(r.Ended.ToString(Ci)).Append(',').Append(r.Dead ? "1" : "0").Append(',').Append(Q(r.Cause)).Append(',').Append(Q(r.Arch)).Append(',').Append(Q(r.Obs))
                  .Append(",[").Append(string.Join(",", r.Children.Select(c => c.ToString(Ci)))).Append("]]");
            }
            sb.Append("}}");
            return sb.ToString();
        }
    }
}
