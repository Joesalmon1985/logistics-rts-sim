using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using God.Train.Heuristic;
using Newtonsoft.Json.Linq;

namespace God.Train.Research
{
    /// <summary>
    /// D28 WP3: <c>god-train research-summary --run DIR [--cohort-days 10] [--out DIR]</c>: offline tables from a research run's files
    /// (lineage.jsonl, stats.csv, stats_long.csv, population_daily.csv, run.json); it never touches the sim. Written to the out
    /// directory (default DIR/summary):
    /// <list type="bullet">
    /// <item><c>cohorts.csv</c>: per birth cohort (born in the same <c>--cohort-days</c> window; founders are cohort -1): born, reached
    /// adulthood and its share, died, living, mean lifespan of the dead (days), mean children and children reaching adulthood, deaths by
    /// cause.</item>
    /// <item><c>generations.csv</c>: per generation: the same, plus personality means (labelled by provenance), inherited phenotype
    /// means, assigned archetype counts and observed-strategy counts.</item>
    /// <item><c>lineages.csv</c>: per founder line (descendants through both parents): founder's tribe and assigned archetype,
    /// descendants ever, deepest generation, living at the end, extinct and the day the last member died.</item>
    /// <item><c>personality_time.csv</c>: the living's and the window's newborns' personality per statistics row, by provenance.</item>
    /// <item><c>observed_strategy.csv</c>: assigned archetype x observed strategy (D27 classifier) of the closed records, per period.</item>
    /// <item><c>production.csv</c> (units crafted per ware per window and per 10 days), <c>territory.csv</c>, <c>stability.csv</c>
    /// (per 100 days: min, max, mean, CV of the living persons; births, deaths), <c>learned.csv</c> (knowledge acquired by source and
    /// the kin share of taught and told) and <c>summary.md</c>.</item>
    /// </list>
    /// A person without a death (D) or end (A) record is counted as living (a run still going, or stopped).
    /// <para>Provenance labels: <c>assigned_archetype_*</c> = the archetype a person was given (archetype arm);
    /// <c>pers_genetic_draw_*</c> = personality from 0.6 x the inherited trait + 0.4 x a keyed draw (normal arm);
    /// <c>pers_assigned_*</c> = personality weights the archetype set (archetype arm); <c>inherited_pheno_*</c> = phenotype from the
    /// genome; <c>observed_*</c> = classified from what the person did (arbitrary D27 thresholds); <c>learned_*</c> = knowledge
    /// acquired during life.</para>
    /// </summary>
    public static class Summariser
    {
        private sealed class P
        {
            public int Id, Mother, Father, Gen, Children, AdultChildren, Tribe; public long Born; public bool Founder, Adult, Closed, Dead; public long Died; public string Cause, Kind; public int[] Pers, Pheno; public string Arch, Observed;
        }

        /// <summary>The figures of one run for the batch table and report.</summary>
        public sealed class RunSummary
        {
            public string Dir, Preset, Scenario, PersonalitySource, FinalHash, Note; public long Seed; public bool Finished, Extinct;
            public int DaysRequested, DaysCompleted, ExtinctDay = -1, FinalAlive, Founders, Births, Deaths, MaxGeneration, LinesSurviving, LinesTotal;
            public double WallSeconds, PeakWorkingSetMb;
            public SortedDictionary<string, int> DeathsByCause = new SortedDictionary<string, int>(StringComparer.Ordinal);
            public SortedDictionary<string, string> SpecArgs = new SortedDictionary<string, string>(StringComparer.Ordinal);
            public string Markdown;
        }

        public static int Command(Dictionary<string, string> a, TextWriter o, TextWriter e)
        {
            if (!a.TryGetValue("run", out var dir)) { e.WriteLine("research-summary --run DIR [--cohort-days 10] [--out DIR]"); return Cli.Usage; }
            int cohortDays = a.TryGetValue("cohort-days", out var cd) ? int.Parse(cd, CultureInfo.InvariantCulture) : 10;
            string outDir = a.TryGetValue("out", out var od) ? od : Path.Combine(dir, "summary");
            o.WriteLine(Summarise(dir, cohortDays, outDir));
            return Cli.Ok;
        }

        public static string Summarise(string dir, int cohortDays, string outDir) => Analyse(dir, cohortDays, outDir).Note;

        private static readonly CultureInfo Ci = CultureInfo.InvariantCulture;
        private static string F(double v, string fmt = "0.0") => double.IsNaN(v) ? "" : v.ToString(fmt, Ci);

        public static RunSummary Analyse(string dir, int cohortDays, string outDir)
        {
            var ci = Ci;
            int tpd = God.Sim.SimCalendar.DefaultTicksPerDay;
            var rs = new RunSummary { Dir = dir };
            JObject run = null;
            var rj = Path.Combine(dir, "run.json");
            if (File.Exists(rj)) run = JObject.Parse(File.ReadAllText(rj));
            if (run != null)
            {
                rs.Seed = (long?)run["seed"] ?? 0; rs.Preset = (string)run["preset"]; rs.Scenario = (string)run["scenario"]; rs.PersonalitySource = (string)run["personality_source"];
                rs.Finished = (bool?)run["finished"] ?? false; rs.DaysRequested = (int?)run["days"] ?? 0; rs.FinalHash = (string)run["final_hash"];
                rs.WallSeconds = (double?)run["wall_seconds"] ?? 0; rs.PeakWorkingSetMb = (double?)run["peak_working_set_mb"] ?? 0;
                if (run["spec_args"] is JObject sa) foreach (var kv in sa) rs.SpecArgs[kv.Key] = (string)kv.Value;
                rs.DaysCompleted = (int?)run["days_completed"] ?? 0; rs.ExtinctDay = (int?)run["extinct_day"] ?? -1;
            }
            bool assignedArm = rs.SpecArgs.TryGetValue("archetypes", out var av) && av == "1";
            string persLabel = assignedArm ? "pers_assigned" : "pers_genetic_draw";

            var people = new Dictionary<int, P>();
            long records = 0;
            foreach (var line in File.ReadLines(Path.Combine(dir, "lineage.jsonl")))
            {
                if (line.Length == 0) continue;
                records++;
                var j = JObject.Parse(line);
                int id = (int)j["id"];
                switch ((string)j["k"])
                {
                    case "B":
                        people[id] = new P { Id = id, Mother = (int)j["mother"], Father = (int)j["bio_father"], Gen = (int)j["gen"], Born = (long)j["born"], Founder = (int)j["founder"] == 1, Adult = (int)j["founder"] == 1 && (int)j["stage"] != 1, Tribe = (int?)j["tribe"] ?? -1 };
                        break;
                    case "M": if (people.TryGetValue(id, out var pm)) pm.Adult = true; break;
                    case "D": case "A":
                        if (!people.TryGetValue(id, out var pd)) break;
                        pd.Closed = true; pd.Kind = (string)j["k"]; pd.Dead = pd.Kind == "D"; pd.Died = (long)j["t"]; pd.Cause = (string)j["cause"];
                        if (j["pers"] is JArray pa) pd.Pers = pa.Select(x => (int)x).ToArray();
                        if (j["pheno"] is JArray ph) pd.Pheno = new[] { (int)ph[4], (int)ph[3], (int)ph[5], (int)ph[16], (int)ph[14] };
                        pd.Arch = (string)j["arch"]; pd.Observed = (string)j["observed_strategy"];
                        break;
                }
            }
            foreach (var p in people.Values)
                foreach (int par in new[] { p.Mother, p.Father })
                    if (par != 0 && people.TryGetValue(par, out var pp)) { pp.Children++; if (p.Adult) pp.AdultChildren++; }
            Directory.CreateDirectory(outDir);
            var md = new StringBuilder();
            string[] causes = ResearchRunner.Causes.Skip(1).ToArray();
            string[] pheno = { "fertility", "health", "lifespan", "curiosity", "learn_rate" };
            string[] arches = { "hawk", "dove", "retaliator" };

            // ---------------- cohorts and generations ----------------
            void Table(string file, string keyName, Func<P, int> key, bool traits)
            {
                using (var w = new StreamWriter(Path.Combine(outDir, file)) { NewLine = "\n" })
                {
                    var head = new List<string> { keyName, "born", "reached_adult", "reached_adult_share", "died", "living", "mean_lifespan_of_dead_days", "mean_children", "mean_adult_children" };
                    head.AddRange(causes.Select(c => "d_" + c));
                    if (traits)
                    {
                        head.Add("with_closed_record");
                        head.AddRange(ResearchRunner.PersonalityNames.Select(x => persLabel + "_" + x + "_mean"));
                        head.AddRange(pheno.Select(x => "inherited_pheno_" + x + "_mean"));
                        head.AddRange(arches.Select(x => "assigned_archetype_" + x));
                        head.AddRange(FounderReport.Strategies.Select(x => "observed_" + x));
                    }
                    w.WriteLine(string.Join(",", head));
                    foreach (var g in people.Values.GroupBy(key).OrderBy(x => x.Key))
                    {
                        var l = g.ToList(); var dead = l.Where(x => x.Dead).ToList();
                        var row = new List<string> { g.Key.ToString(ci), l.Count.ToString(ci), l.Count(x => x.Adult).ToString(ci), F(l.Count(x => x.Adult) / (double)l.Count, "0.000"), dead.Count.ToString(ci), l.Count(x => !x.Dead).ToString(ci),
                            dead.Count == 0 ? "" : F(dead.Average(x => (x.Died - x.Born) / (double)tpd)), F(l.Average(x => x.Children), "0.000"), F(l.Average(x => x.AdultChildren), "0.000") };
                        row.AddRange(causes.Select(c => dead.Count(x => x.Cause == c).ToString(ci)));
                        if (traits)
                        {
                            var tp = l.Where(x => x.Pers != null).ToList(); var tf = l.Where(x => x.Pheno != null).ToList();
                            row.Add(l.Count(x => x.Closed).ToString(ci));
                            for (int k = 0; k < 9; k++) row.Add(tp.Count == 0 ? "" : F(tp.Average(x => x.Pers[k])));
                            for (int k = 0; k < 5; k++) row.Add(tf.Count == 0 ? "" : F(tf.Average(x => x.Pheno[k])));
                            foreach (var arch in arches) row.Add(l.Count(x => x.Arch == arch).ToString(ci));
                            foreach (var st in FounderReport.Strategies) row.Add(l.Count(x => x.Observed == st).ToString(ci));
                        }
                        w.WriteLine(string.Join(",", row));
                    }
                }
            }
            Table("cohorts.csv", "cohort_day", p => p.Founder ? -1 : (int)(p.Born / tpd / cohortDays * cohortDays), false); // -1: the founders (born before tick 0)
            Table("generations.csv", "generation", p => p.Gen, true);

            // ---------------- founder lines ----------------
            var founders = people.Values.Where(p => p.Founder).Select(p => p.Id).OrderBy(x => x).ToList();
            var fi = new Dictionary<int, int>(); for (int i = 0; i < founders.Count; i++) fi[founders[i]] = i;
            int words = (founders.Count + 63) / 64; var bits = new Dictionary<int, ulong[]>();
            var desc = new int[founders.Count]; var deep = new int[founders.Count]; var livingN = new int[founders.Count]; var lastDeath = new long[founders.Count];
            foreach (var p in people.Values.OrderBy(x => x.Id))
            {
                ulong[] b = null;
                if (fi.TryGetValue(p.Id, out int k0)) { b = new ulong[words]; b[k0 >> 6] |= 1UL << (k0 & 63); }
                foreach (int par in new[] { p.Mother, p.Father }) if (par != 0 && bits.TryGetValue(par, out var pb)) { if (b == null) b = new ulong[words]; for (int k = 0; k < words; k++) b[k] |= pb[k]; }
                if (b == null) continue;
                bits[p.Id] = b;
                for (int k = 0; k < founders.Count; k++)
                {
                    if ((b[k >> 6] & (1UL << (k & 63))) == 0) continue;
                    if (!p.Dead) livingN[k]++; else if (p.Died > lastDeath[k]) lastDeath[k] = p.Died;
                    if (p.Founder) continue;
                    desc[k]++; if (p.Gen > deep[k]) deep[k] = p.Gen;
                }
            }
            using (var w = new StreamWriter(Path.Combine(outDir, "lineages.csv")) { NewLine = "\n" })
            {
                w.WriteLine("founder,tribe,assigned_archetype,observed_strategy_of_founder,descendants_ever,deepest_generation,living_at_end,extinct,extinct_day");
                for (int k = 0; k < founders.Count; k++)
                {
                    var fp = people[founders[k]];
                    w.WriteLine(string.Join(",", fp.Id.ToString(ci), fp.Tribe.ToString(ci), fp.Arch ?? "", fp.Observed ?? "", desc[k].ToString(ci), deep[k].ToString(ci), livingN[k].ToString(ci),
                        livingN[k] == 0 ? "1" : "0", livingN[k] == 0 ? (lastDeath[k] / tpd).ToString(ci) : ""));
                }
            }
            rs.Founders = founders.Count; rs.LinesTotal = founders.Count; rs.LinesSurviving = livingN.Count(x => x > 0);
            rs.Births = people.Values.Count(p => !p.Founder); rs.Deaths = people.Values.Count(p => p.Dead);
            rs.MaxGeneration = people.Count == 0 ? 0 : people.Values.Max(p => p.Gen);
            foreach (var c in causes) rs.DeathsByCause[c] = people.Values.Count(p => p.Dead && p.Cause == c);
            rs.FinalAlive = people.Values.Count(p => !p.Dead);

            // ---------------- statistics rows ----------------
            var stats = ReadCsv(Path.Combine(dir, "stats.csv"));
            if (stats.ix.ContainsKey("living_pers_aggression_mean"))
            {
                using (var w = new StreamWriter(Path.Combine(outDir, "personality_time.csv")) { NewLine = "\n" })
                {
                    var head = new List<string> { "day" };
                    var src = new List<string>();
                    foreach (var who in new[] { "living", "newborn" })
                    {
                        head.Add(who + "_n"); src.Add(who + "_n");
                        foreach (var p in ResearchRunner.PersonalityNames) { head.Add(who + "_" + persLabel + "_" + p + "_mean"); head.Add(who + "_" + persLabel + "_" + p + "_sd"); src.Add(who + "_pers_" + p + "_mean"); src.Add(who + "_pers_" + p + "_sd"); }
                        foreach (var p in pheno) { head.Add(who + "_inherited_pheno_" + p + "_mean"); src.Add(who + "_pheno_" + p + "_mean"); }
                        foreach (var a in arches) { head.Add(who + "_assigned_archetype_" + a); src.Add(who + "_arch_" + a); }
                    }
                    w.WriteLine(string.Join(",", head));
                    foreach (var r in stats.rows) w.WriteLine(r[stats.ix["day"]] + "," + string.Join(",", src.Select(c => stats.ix.TryGetValue(c, out int i) ? r[i] : "")));
                }
                using (var w = new StreamWriter(Path.Combine(outDir, "territory.csv")) { NewLine = "\n" })
                {
                    string[] tc = { "buildings", "sites", "hqs", "hq_sites", "cities", "roads", "unified_hq_sites_placed", "unified_hqs_completed" };
                    w.WriteLine("day," + string.Join(",", tc));
                    foreach (var r in stats.rows) w.WriteLine(r[stats.ix["day"]] + "," + string.Join(",", tc.Select(c => stats.ix.TryGetValue(c, out int i) ? r[i] : "")));
                }
                using (var w = new StreamWriter(Path.Combine(outDir, "learned.csv")) { NewLine = "\n" })
                {
                    // learned_<source>: knowledge acquired in the window (own discovery, observed, taught, start, told); kin = parent, child or sibling
                    w.WriteLine("day,from_day,learned_own,learned_observed,learned_taught,learned_told,learned_start,share_own,share_observed,share_taught,share_told,taught_kin_share,told_kin_share");
                    foreach (var r in stats.rows)
                    {
                        long G(string c) => stats.ix.TryGetValue(c, out int i) && long.TryParse(r[i], NumberStyles.Integer, ci, out long v) ? v : 0;
                        long own = G("learned_own"), obs = G("learned_observed"), ta = G("learned_taught"), to = G("learned_told"), st = G("learned_start"), tk = G("learned_taught_kin"), tok = G("learned_told_kin");
                        double tot = own + obs + ta + to;
                        w.WriteLine(string.Join(",", r[stats.ix["day"]], r[stats.ix["from_day"]], own.ToString(ci), obs.ToString(ci), ta.ToString(ci), to.ToString(ci), st.ToString(ci),
                            F(tot > 0 ? own / tot : double.NaN, "0.000"), F(tot > 0 ? obs / tot : double.NaN, "0.000"), F(tot > 0 ? ta / tot : double.NaN, "0.000"), F(tot > 0 ? to / tot : double.NaN, "0.000"),
                            F(ta > 0 ? tk / (double)ta : double.NaN, "0.000"), F(to > 0 ? tok / (double)to : double.NaN, "0.000")));
                    }
                }
            }

            // ---------------- production (stats_long made.<ware>) ----------------
            var made = new SortedDictionary<int, SortedDictionary<string, long>>();
            var obsC = new SortedDictionary<int, SortedDictionary<string, long>>(); // observer counters, cumulative
            var sl = Path.Combine(dir, "stats_long.csv");
            if (File.Exists(sl))
                foreach (var line in File.ReadLines(sl).Skip(1))
                {
                    var parts = line.Split(',');
                    if (parts.Length != 3) continue;
                    if (parts[1].StartsWith("obs.", StringComparison.Ordinal))
                    {
                        int od = int.Parse(parts[0], ci);
                        if (!obsC.TryGetValue(od, out var om)) obsC[od] = om = new SortedDictionary<string, long>(StringComparer.Ordinal);
                        om[parts[1].Substring(4)] = long.Parse(parts[2], ci);
                        continue;
                    }
                    if (!parts[1].StartsWith("made.", StringComparison.Ordinal)) continue;
                    int day = int.Parse(parts[0], ci);
                    if (!made.TryGetValue(day, out var m)) made[day] = m = new SortedDictionary<string, long>(StringComparer.Ordinal);
                    m[parts[1].Substring(5)] = long.Parse(parts[2], ci);
                }
            var fromOf = new Dictionary<int, int>();
            if (stats.rows.Count > 0) foreach (var r in stats.rows) fromOf[int.Parse(r[stats.ix["day"]], ci)] = int.Parse(r[stats.ix["from_day"]], ci);
            var wareTotals = new SortedDictionary<string, long>(StringComparer.Ordinal);
            var aliveAt = new Dictionary<int, double>();
            if (stats.rows.Count > 0) foreach (var r in stats.rows) aliveAt[int.Parse(r[stats.ix["day"]], ci)] = double.Parse(r[stats.ix["alive"]], ci);
            using (var w = new StreamWriter(Path.Combine(outDir, "production.csv")) { NewLine = "\n" })
            {
                // units crafted (Produced, reason Crafted) in each statistics window; food by source needs the phase3 observer fields (not in this run's files)
                w.WriteLine("day,from_day,ware,units_made,units_made_per_10_days,units_made_per_living_person_per_10_days");
                foreach (var kv in made)
                {
                    int from = fromOf.TryGetValue(kv.Key, out var fd) ? fd : kv.Key; int span = Math.Max(1, kv.Key - from);
                    double alive = aliveAt.TryGetValue(kv.Key, out var al) ? al : double.NaN;
                    foreach (var x in kv.Value) { w.WriteLine(string.Join(",", kv.Key.ToString(ci), from.ToString(ci), x.Key, x.Value.ToString(ci), F(x.Value * 10.0 / span, "0.0"), F(alive > 0 ? x.Value * 10.0 / span / alive : double.NaN, "0.000"))); wareTotals[x.Key] = (wareTotals.TryGetValue(x.Key, out var q) ? q : 0) + x.Value; }
                }
            }

            // ---------------- observers (--phase3-obs / --time-budget): per-window deltas of the cumulative counters ----------------
            string foodLine = null, tbLine = null;
            if (obsC.Count > 0)
            {
                var prev = new SortedDictionary<string, long>(StringComparer.Ordinal);
                var deltas = new List<(int day, int from, SortedDictionary<string, long> d)>();
                foreach (var kv in obsC)
                {
                    var d = new SortedDictionary<string, long>(StringComparer.Ordinal);
                    foreach (var x in kv.Value) d[x.Key] = x.Value - (prev.TryGetValue(x.Key, out var pv) ? pv : 0);
                    deltas.Add((kv.Key, fromOf.TryGetValue(kv.Key, out var fd) ? fd : kv.Key, d)); prev = kv.Value;
                }
                long Sum(SortedDictionary<string, long> d, string prefix) { long t = 0; foreach (var x in d) if (x.Key.StartsWith(prefix, StringComparison.Ordinal)) t += x.Value; return t; }
                long G(SortedDictionary<string, long> d, string k) => d.TryGetValue(k, out var v) ? v : 0;
                using (var w = new StreamWriter(Path.Combine(outDir, "observers_long.csv")) { NewLine = "\n" })
                {
                    w.WriteLine("day,from_day,key,in_window");
                    foreach (var (day, from, d) in deltas) foreach (var x in d) if (x.Value != 0) w.WriteLine(day.ToString(ci) + "," + from.ToString(ci) + "," + x.Key + "," + x.Value.ToString(ci));
                }
                if (deltas.Any(x => x.d.Keys.Any(k => k.StartsWith("p3.", StringComparison.Ordinal))))
                    using (var w = new StreamWriter(Path.Combine(outDir, "food.csv")) { NewLine = "\n" })
                    {
                        // Phase3Observer: forage = Foraged/HandGathered/Collected foods (and crafted forage wares); made = crafted foods; nutrition in catalogue units
                        w.WriteLine("day,from_day,nutrition_produced_forage,nutrition_produced_made,made_share,food_work_forage_ticks,food_work_chain_ticks,nutrition_per_food_work_tick_permille,forage_nutrition_per_forage_tick_permille,made_nutrition_per_chain_tick_permille,nutrition_eaten_forage,nutrition_eaten_made,nutrition_spoiled,units_spoiled,water_drawn_units,water_point_drinks,tool_uses,tool_units_worn_out,crops_planted,crops_harvested,crop_harvest_units,crop_rotted_units");
                        long tnf = 0, tnm = 0, tft = 0, tct = 0;
                        foreach (var (day, from, d) in deltas)
                        {
                            long nf = G(d, "p3.nutrition_produced_forage"), nm = G(d, "p3.nutrition_produced_made"), ft = G(d, "p3.food_work_forage_ticks"), ct = G(d, "p3.food_work_chain_ticks");
                            tnf += nf; tnm += nm; tft += ft; tct += ct;
                            w.WriteLine(string.Join(",", day.ToString(ci), from.ToString(ci), nf.ToString(ci), nm.ToString(ci), F(nf + nm > 0 ? nm / (double)(nf + nm) : double.NaN, "0.000"), ft.ToString(ci), ct.ToString(ci),
                                (ft + ct > 0 ? (nf + nm) * 1000 / (ft + ct) : 0).ToString(ci), (ft > 0 ? nf * 1000 / ft : 0).ToString(ci), (ct > 0 ? nm * 1000 / ct : 0).ToString(ci),
                                G(d, "p3.nutrition_eaten_forage").ToString(ci), G(d, "p3.nutrition_eaten_made").ToString(ci), G(d, "p3.nutrition_spoiled").ToString(ci), Sum(d, "p3.units_spoiled.").ToString(ci),
                                G(d, "p3.water_drawn_units").ToString(ci), G(d, "p3.water_point_drinks").ToString(ci), Sum(d, "p3.tool_use.").ToString(ci), Sum(d, "p3.tool_worn_out.").ToString(ci),
                                Sum(d, "p3.crop_planted.").ToString(ci), Sum(d, "p3.crop_harvested.").ToString(ci), Sum(d, "p3.crop_harvest_units.").ToString(ci), G(d, "p3.crop_rotted_units").ToString(ci)));
                        }
                        foodLine = $"- Food (Phase3Observer, whole run): nutrition produced forage {tnf}, made {tnm} (made share {(tnf + tnm > 0 ? tnm * 100.0 / (tnf + tnm) : 0):0}%); food-work ticks forage {tft}, chain {tct}; nutrition per food-work tick {(tft + tct > 0 ? (tnf + tnm) * 1000 / (tft + tct) : 0)} permille.";
                    }
                if (deltas.Any(x => x.d.ContainsKey("tb.living_ticks")))
                    using (var w = new StreamWriter(Path.Combine(outDir, "time_budget.csv")) { NewLine = "\n" })
                    {
                        // TimeBudgetObserver (D24 classes): share of living person-ticks in each class in the window
                        w.WriteLine("day,from_day,living_ticks," + string.Join(",", TimeBudgetObserver.Names.Select(n => n + "_share")));
                        var tot = new long[TimeBudgetObserver.Count]; long tl = 0;
                        foreach (var (day, from, d) in deltas)
                        {
                            long lt = G(d, "tb.living_ticks"); tl += lt;
                            for (int i = 0; i < tot.Length; i++) tot[i] += G(d, "tb." + TimeBudgetObserver.Names[i]);
                            w.WriteLine(day.ToString(ci) + "," + from.ToString(ci) + "," + lt.ToString(ci) + "," + string.Join(",", TimeBudgetObserver.Names.Select(n => F(lt > 0 ? G(d, "tb." + n) / (double)lt : double.NaN, "0.000"))));
                        }
                        tbLine = "- Time budget (share of living person-ticks, whole run): " + string.Join(", ", TimeBudgetObserver.Names.Select((n, i) => $"{n} {(tl > 0 ? tot[i] * 100.0 / tl : 0):0}%")) + ".";
                    }
            }

            // ---------------- stability (population_daily.csv) ----------------
            var pop = ReadCsv(Path.Combine(dir, "population_daily.csv"));
            var stab = new List<string[]>();
            if (pop.rows.Count > 0)
            {
                int iDay = pop.ix["day"], iAl = pop.ix["alive"], iB = pop.ix["births"], iD = pop.ix["deaths"];
                using (var w = new StreamWriter(Path.Combine(outDir, "stability.csv")) { NewLine = "\n" })
                {
                    w.WriteLine("from_day,to_day,days,alive_min,alive_max,alive_mean,alive_cv,births,deaths");
                    foreach (var g in pop.rows.GroupBy(r => (int.Parse(r[iDay], ci) - 1) / 100))
                    {
                        var al = g.Select(r => double.Parse(r[iAl], ci)).ToList();
                        double mu = al.Average(), sd = al.Count > 1 ? Math.Sqrt(al.Sum(x => (x - mu) * (x - mu)) / (al.Count - 1)) : 0;
                        var row = new[] { (g.Key * 100 + 1).ToString(ci), g.Max(r => int.Parse(r[iDay], ci)).ToString(ci), al.Count.ToString(ci), al.Min().ToString(ci), al.Max().ToString(ci), F(mu), F(mu > 0 ? sd / mu : double.NaN, "0.000"),
                            g.Sum(r => long.Parse(r[iB], ci)).ToString(ci), g.Sum(r => long.Parse(r[iD], ci)).ToString(ci) };
                        stab.Add(row); w.WriteLine(string.Join(",", row));
                    }
                    w.WriteLine("# extinct_day," + (rs.ExtinctDay >= 0 ? rs.ExtinctDay.ToString(ci) : "none"));
                }
                var last = pop.rows[pop.rows.Count - 1];
                if (rs.DaysCompleted == 0) rs.DaysCompleted = int.Parse(last[iDay], ci);
                rs.FinalAlive = int.Parse(last[iAl], ci);
                if (rs.ExtinctDay < 0) { var z = pop.rows.FirstOrDefault(r => r[iAl] == "0"); if (z != null) rs.ExtinctDay = int.Parse(z[iDay], ci); }
            }
            rs.Extinct = rs.ExtinctDay >= 0;

            // ---------------- assigned archetype x observed strategy, per 100-day period of the closing record ----------------
            var closed = people.Values.Where(p => p.Observed != null).ToList();
            using (var w = new StreamWriter(Path.Combine(outDir, "observed_strategy.csv")) { NewLine = "\n" })
            {
                w.WriteLine("period_from_day,record,assigned_archetype,n," + string.Join(",", FounderReport.Strategies.Select(x => "observed_" + x)));
                foreach (var g in closed.GroupBy(p => (p.Died / tpd / 100 * 100, p.Kind, p.Arch ?? "none")).OrderBy(x => x.Key.Item1).ThenBy(x => x.Key.Kind, StringComparer.Ordinal).ThenBy(x => x.Key.Item3, StringComparer.Ordinal))
                    w.WriteLine(string.Join(",", g.Key.Item1.ToString(ci), g.Key.Kind == "D" ? "death" : "alive_at_end", g.Key.Item3, g.Count().ToString(ci)) + "," + string.Join(",", FounderReport.Strategies.Select(s => g.Count(p => p.Observed == s).ToString(ci))));
            }

            // ---------------- markdown ----------------
            string name = Path.GetFileName(Path.GetFullPath(dir).TrimEnd(Path.DirectorySeparatorChar));
            md.AppendLine("### " + name).AppendLine();
            md.AppendLine($"- Spec: preset `{rs.Preset ?? "-"}`, seed {rs.Seed}, options `{string.Join(" ", rs.SpecArgs.Select(kv => "--" + kv.Key + " " + kv.Value))}`; personality: {rs.PersonalitySource}.");
            md.AppendLine($"- Days {rs.DaysCompleted} of {rs.DaysRequested}{(rs.Finished ? "" : " (not finished)")}; founders {rs.Founders}; births {rs.Births}; deaths {rs.Deaths} ({string.Join(", ", rs.DeathsByCause.Where(kv => kv.Value > 0).Select(kv => kv.Key + " " + kv.Value))}); alive at end {rs.FinalAlive}; extinct {(rs.Extinct ? "day " + rs.ExtinctDay : "no")}.");
            md.AppendLine($"- Deepest generation {rs.MaxGeneration}; founder lines with a living member {rs.LinesSurviving} of {rs.LinesTotal}.");
            if (stab.Count > 0) md.AppendLine("- Stability (living persons per 100 days, min / max / CV): " + string.Join("; ", stab.Select(r => $"{r[0]}-{r[1]}: {r[3]} / {r[4]} / {r[6]}")) + ".");
            var coh = people.Values.Where(p => !p.Founder).ToList();
            if (coh.Count > 0) md.AppendLine($"- Born in the run: {coh.Count}; reached adulthood {coh.Count(p => p.Adult)} ({coh.Count(p => p.Adult) * 100.0 / coh.Count:0}%); dead {coh.Count(p => p.Dead)}.");
            if (foodLine != null) md.AppendLine(foodLine);
            if (tbLine != null) md.AppendLine(tbLine);
            if (wareTotals.Count > 0) md.AppendLine("- Crafted units (whole run): " + string.Join(", ", wareTotals.OrderByDescending(kv => kv.Value).Take(8).Select(kv => kv.Key + " " + kv.Value)) + ".");
            if (stats.rows.Count > 0 && stats.ix.ContainsKey("roads"))
            {
                var r = stats.rows[stats.rows.Count - 1]; string G(string c) => stats.ix.TryGetValue(c, out int i) ? r[i] : "?";
                md.AppendLine($"- Territory at day {G("day")}: HQs {G("hqs")}, HQ sites {G("hq_sites")}, roads {G("roads")}, buildings {G("buildings")}, sites {G("sites")}.");
                long tot = 0; var parts = new List<string>();
                foreach (var s in new[] { "own", "observed", "taught", "told" }) tot += stats.rows.Sum(x => stats.ix.TryGetValue("learned_" + s, out int i) && long.TryParse(x[i], out long v) ? v : 0);
                foreach (var s in new[] { "own", "observed", "taught", "told" }) { long v = stats.rows.Sum(x => stats.ix.TryGetValue("learned_" + s, out int i) && long.TryParse(x[i], out long q) ? q : 0); parts.Add($"{s} {(tot > 0 ? v * 100.0 / tot : 0):0}%"); }
                long ta = stats.rows.Sum(x => long.TryParse(x[stats.ix["learned_taught"]], out long v) ? v : 0), tk = stats.rows.Sum(x => long.TryParse(x[stats.ix["learned_taught_kin"]], out long v) ? v : 0);
                long to = stats.rows.Sum(x => long.TryParse(x[stats.ix["learned_told"]], out long v) ? v : 0), tok = stats.rows.Sum(x => long.TryParse(x[stats.ix["learned_told_kin"]], out long v) ? v : 0);
                md.AppendLine($"- Learned during life by source (all statistics rows): {string.Join(", ", parts)}; from kin: taught {(ta > 0 ? tk * 100.0 / ta : 0):0}%, told {(to > 0 ? tok * 100.0 / to : 0):0}%.");
            }
            if (closed.Count > 0)
                md.AppendLine("- Observed strategy (closed records, D27 classifier, arbitrary thresholds) by assigned archetype: " + string.Join("; ", closed.GroupBy(p => p.Arch ?? "none").OrderBy(g => g.Key, StringComparer.Ordinal)
                    .Select(g => g.Key + ": " + string.Join(", ", FounderReport.Strategies.Select(s => s + " " + g.Count(p => p.Observed == s))))) + ".");
            md.AppendLine();
            rs.Markdown = md.ToString();
            File.WriteAllText(Path.Combine(outDir, "summary.md"), "## Research run summary\n\n" + rs.Markdown + Labels);
            rs.Note = $"research-summary: {records} lineage records, {people.Count} persons ({founders.Count} founders), {people.Values.Count(p => p.Dead)} dead; wrote cohorts, generations, lineages, personality_time, observed_strategy, production, territory, stability, learned (.csv) and summary.md to {outDir}";
            return rs;
        }

        public const string Labels =
            "Column provenance: `assigned_archetype_*` is the archetype a person was given (archetype arm); `pers_assigned_*` are the personality weights that archetype sets; " +
            "`pers_genetic_draw_*` is personality from 0.6 x the inherited trait + 0.4 x a keyed draw (normal arm); `inherited_pheno_*` is phenotype from the genome; " +
            "`observed_*` is a class from what the person did (D27 classifier, arbitrary thresholds: hostile = threats + strikes + takes from persons, cooperative = hand-overs given + exchanges + teaches + promises kept, productive = goods made >= 3 or labour >= 20); " +
            "`learned_*` is knowledge acquired during life by source (kin = parent, child or sibling).\n";

        public static (Dictionary<string, int> ix, List<string[]> rows) ReadCsv(string path)
        {
            var ix = new Dictionary<string, int>(StringComparer.Ordinal); var rows = new List<string[]>();
            if (!File.Exists(path)) return (ix, rows);
            bool first = true;
            foreach (var line in File.ReadLines(path))
            {
                if (line.Length == 0 || line[0] == '#') continue;
                var p = line.Split(',');
                if (first) { for (int i = 0; i < p.Length; i++) if (!ix.ContainsKey(p[i])) ix[p[i]] = i; first = false; continue; }
                rows.Add(p);
            }
            return (ix, rows);
        }
    }
}
