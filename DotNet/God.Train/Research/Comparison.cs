using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using God.Sim;
using God.Sim.Unified;
using God.Train.Heuristic;
using Newtonsoft.Json.Linq;

namespace God.Train.Research
{
    /// <summary>
    /// D28 WP5: <c>god-train research-compare --batch DIR [--out FILE.md]</c> (also written by research-batch as batch_comparison.md):
    /// side-by-side tables across the runs of a batch, grouped by preset then seed. Offline; reads each run's files only.
    /// Population over time, births and deaths by cause per 100 days, generations and founder lines (and the share of the living
    /// descended from the top 1/5/10 lines), 50-day birth cohorts, assigned archetype shares among the living, newborn personality and
    /// inherited phenotype means per 50 days, observed strategy by assigned archetype, crafted units per living person per 10 days by
    /// ware class, territory, learned-by-source shares. Every table also goes to a CSV next to the report (comparison_*.csv).
    /// </summary>
    public static class Comparison
    {
        private static readonly CultureInfo Ci = CultureInfo.InvariantCulture;
        private static string F(double v, string fmt = "0.0") => double.IsNaN(v) || double.IsInfinity(v) ? "-" : v.ToString(fmt, Ci);
        private static readonly int[] PopDays = { 30, 60, 120, 200, 300, 1000, 2000, 3000 };
        public static readonly string[] WareClasses = { "food", "tools_weapons", "wearables", "materials_goods" };

        public static int Command(Dictionary<string, string> a, TextWriter o, TextWriter e)
        {
            if (!a.TryGetValue("batch", out var dir)) { e.WriteLine("research-compare --batch DIR [--out FILE.md]"); return Cli.Usage; }
            string outFile = a.TryGetValue("out", out var of) ? of : Path.Combine(dir, "batch_comparison.md");
            o.WriteLine(Write(dir, outFile));
            return Cli.Ok;
        }

        /// <summary>Ware class from catalogue fields: food (nutrition), tools and weapons (tool multipliers or strike attack), wearables (defence), else materials and goods.</summary>
        public static string ClassOf(string ware)
        {
            if (!Enum.TryParse<Ware>(ware, out var w)) return "materials_goods";
            var o = Catalogue.OfWare(w);
            if (o == null) return "materials_goods";
            if (o.Nutrition > 0) return "food";
            if (o.ToolMultiplier.Count > 0 || o.StrikeAttack > 0) return "tools_weapons";
            if (o.Defence > 0) return "wearables";
            return "materials_goods";
        }

        private sealed class P { public int Id, Mother, Father, Gen; public long Born, T, Died; public bool Founder, Adult, Dead; public string Cause, Arch, Obs; }

        private sealed class Run
        {
            public string Name, Preset, Dir, Code = "?"; public double Wall, HashS, CkS, Peak; public long Seed; public bool Hdr; public int DaysDone, ExtinctDay = -1;
            public List<string[]> Pop = new List<string[]>(); public Dictionary<string, int> PopIx;
            public List<string[]> Stats = new List<string[]>(); public Dictionary<string, int> SIx; public List<string[]> Mem = new List<string[]>(); public Dictionary<string, int> MemIx;
            public SortedDictionary<int, SortedDictionary<string, long>> Long = new SortedDictionary<int, SortedDictionary<string, long>>();
            public Dictionary<int, P> People = new Dictionary<int, P>();
            public SortedDictionary<int, SortedDictionary<string, long>> Made = new SortedDictionary<int, SortedDictionary<string, long>>();
            public string S(string[] r, string c) => SIx != null && SIx.TryGetValue(c, out int i) && i < r.Length ? r[i] : "";
            public double D(string[] r, string c) => double.TryParse(S(r, c), NumberStyles.Float, Ci, out var v) ? v : double.NaN;
        }

        private static Run Load(string dir, string name, string preset, long seed)
        {
            var r = new Run { Name = name, Dir = dir, Preset = preset, Seed = seed };
            var rj = Path.Combine(dir, "run.json");
            if (File.Exists(rj))
            {
                var j = JObject.Parse(File.ReadAllText(rj));
                r.Preset = r.Preset ?? (string)j["preset"]; r.Seed = (long?)j["seed"] ?? seed; r.DaysDone = (int?)j["days_completed"] ?? 0; r.ExtinctDay = (int?)j["extinct_day"] ?? -1;
                r.Hdr = j["spec_args"] is JObject sa && (string)sa["archetypes"] == "1";
                r.Code = ((string)j["code_hash"] ?? "?").Substring(0, Math.Min(8, ((string)j["code_hash"] ?? "?").Length));
                r.Wall = (double?)j["wall_seconds"] ?? double.NaN; r.HashS = (double?)j["hash_seconds"] ?? double.NaN; r.CkS = (double?)j["checkpoint_seconds"] ?? double.NaN; r.Peak = (double?)j["peak_working_set_mb"] ?? double.NaN;
            }
            (r.PopIx, r.Pop) = Summariser.ReadCsv(Path.Combine(dir, "population_daily.csv"));
            (r.SIx, r.Stats) = Summariser.ReadCsv(Path.Combine(dir, "stats.csv"));
            (r.MemIx, r.Mem) = Summariser.ReadCsv(Path.Combine(dir, "memory.csv"));
            if (r.Pop.Count > 0) r.DaysDone = Math.Max(r.DaysDone, int.Parse(r.Pop[r.Pop.Count - 1][0], Ci));
            var lf = Path.Combine(dir, "lineage.jsonl");
            if (File.Exists(lf))
                foreach (var line in File.ReadLines(lf))
                {
                    if (line.Length == 0) continue;
                    var j = JObject.Parse(line); int id = (int)j["id"];
                    switch ((string)j["k"])
                    {
                        case "B": r.People[id] = new P { Id = id, Mother = (int)j["mother"], Father = (int)j["bio_father"], Gen = (int)j["gen"], Born = (long)j["born"], T = (long)j["t"], Founder = (int)j["founder"] == 1, Adult = (int)j["founder"] == 1 && (int)j["stage"] != 1 }; break;
                        case "M": if (r.People.TryGetValue(id, out var pm)) pm.Adult = true; break;
                        case "D": case "A":
                            if (!r.People.TryGetValue(id, out var pd)) break;
                            pd.Dead = (string)j["k"] == "D"; pd.Died = (long)j["t"]; pd.Cause = (string)j["cause"]; pd.Arch = (string)j["arch"]; pd.Obs = (string)j["observed_strategy"];
                            break;
                    }
                }
            var sl = Path.Combine(dir, "stats_long.csv");
            if (File.Exists(sl))
                foreach (var line in File.ReadLines(sl).Skip(1))
                {
                    var p = line.Split(','); if (p.Length != 3) continue;
                    if (p[1].StartsWith("res.", StringComparison.Ordinal) || p[1].StartsWith("obs.p3.", StringComparison.Ordinal))
                    {
                        int ld = int.Parse(p[0], Ci); if (!r.Long.TryGetValue(ld, out var lm)) r.Long[ld] = lm = new SortedDictionary<string, long>(StringComparer.Ordinal);
                        lm[p[1]] = long.Parse(p[2], Ci); continue;
                    }
                    if (!p[1].StartsWith("made.", StringComparison.Ordinal)) continue;
                    int d = int.Parse(p[0], Ci); if (!r.Made.TryGetValue(d, out var m)) r.Made[d] = m = new SortedDictionary<string, long>(StringComparer.Ordinal);
                    m[p[1].Substring(5)] = long.Parse(p[2], Ci);
                }
            return r;
        }

        private static List<Run> Runs(string batchDir)
        {
            var runs = new List<Run>();
            var man = Path.Combine(batchDir, "batch_manifest.json");
            if (File.Exists(man))
                foreach (JObject x in (JArray)JObject.Parse(File.ReadAllText(man))["runs"])
                {
                    string d = Path.Combine(batchDir, "runs", (string)x["name"]);
                    if (Directory.Exists(d) && File.Exists(Path.Combine(d, "lineage.jsonl"))) runs.Add(Load(d, (string)x["name"], (string)x["preset"], (long?)x["seed"] ?? 0));
                }
            else foreach (var d in Directory.GetDirectories(Path.Combine(batchDir, "runs")).OrderBy(x => x, StringComparer.Ordinal)) runs.Add(Load(d, Path.GetFileName(d), null, 0));
            return runs.OrderBy(r => r.Preset ?? "", StringComparer.Ordinal).ThenBy(r => r.Seed).ToList();
        }

        public static string Write(string batchDir, string outFile)
        {
            var runs = Runs(batchDir);
            int tpd = SimCalendar.DefaultTicksPerDay;
            var md = new StringBuilder();
            string outDir = Path.GetDirectoryName(Path.GetFullPath(outFile));
            md.Append("# Batch comparison\n\nBatch `").Append(Path.GetFullPath(batchDir)).Append("`, ").Append(runs.Count).Append(" runs, grouped by preset then seed. Generated by `god-train research-compare` from the runs' files.\n\n");
            void Table(string title, string note, string csv, string[] head, IEnumerable<string[]> rows)
            {
                var list = rows.ToList();
                md.Append("## ").Append(title).Append("\n\n"); if (note != null) md.Append(note).Append("\n\n");
                md.Append("| ").Append(string.Join(" | ", head)).Append(" |\n|").Append(string.Concat(head.Select(_ => "---|"))).Append('\n');
                foreach (var r in list) md.Append("| ").Append(string.Join(" | ", r)).Append(" |\n");
                md.Append('\n');
                File.WriteAllText(Path.Combine(outDir, "comparison_" + csv + ".csv"), string.Join(",", head) + "\n" + string.Concat(list.Select(r => string.Join(",", r.Select(x => x.Replace(',', ';'))) + "\n")));
            }

            // 1. population over time
            Table("Population (living persons)", "Alive at the day end; `-` = not reached; min / max / CV over the whole run (daily); extinction day if any.", "population",
                new[] { "run", "build (code hash)", "preset", "seed", "days" }.Concat(PopDays.Select(d => "day " + d)).Concat(new[] { "min", "max", "CV", "extinct" }).ToArray(),
                runs.Select(r =>
                {
                    var al = r.Pop.Select(x => double.Parse(x[r.PopIx["alive"]], Ci)).ToList();
                    double mu = al.Count > 0 ? al.Average() : double.NaN, sd = al.Count > 1 ? Math.Sqrt(al.Sum(x => (x - mu) * (x - mu)) / (al.Count - 1)) : double.NaN;
                    var row = new List<string> { r.Name, r.Code, r.Preset, r.Seed.ToString(Ci), r.DaysDone.ToString(Ci) };
                    foreach (int d in PopDays) { var x = r.Pop.FirstOrDefault(q => q[0] == d.ToString(Ci)); row.Add(x != null ? x[r.PopIx["alive"]] : r.ExtinctDay >= 0 && d > r.ExtinctDay ? "0" : "-"); }
                    row.Add(al.Count > 0 ? al.Min().ToString(Ci) : "-"); row.Add(al.Count > 0 ? al.Max().ToString(Ci) : "-"); row.Add(F(sd / mu, "0.00")); row.Add(r.ExtinctDay >= 0 ? "day " + r.ExtinctDay : "no");
                    return row.ToArray();
                }));

            // 2. births and deaths by cause per 100 days
            var causes = ResearchRunner.Causes.Skip(1).ToArray();
            Table("Births and deaths per 100 days", "From the lineage records; deaths by cause.", "births_deaths",
                new[] { "run", "days", "births", "deaths" }.Concat(causes).ToArray(),
                runs.SelectMany(r => Enumerable.Range(0, Math.Max(1, (r.DaysDone + 99) / 100)).Select(b =>
                {
                    long lo = (long)b * 100 * tpd, hi = (long)(b + 1) * 100 * tpd;
                    var dead = r.People.Values.Where(p => p.Dead && p.Died > lo && p.Died <= hi).ToList();
                    return new[] { r.Name, (b * 100 + 1) + "-" + Math.Min(r.DaysDone, (b + 1) * 100), r.People.Values.Count(p => !p.Founder && p.T > lo && p.T <= hi).ToString(Ci), dead.Count.ToString(Ci) }
                        .Concat(causes.Select(c => dead.Count(p => p.Cause == c).ToString(Ci))).ToArray();
                })));

            // 3. generations and founder lines
            Table("Generations and founder lines", "A founder line is everyone descended from that founder through either parent (the founder included). Top-k: the k lines with the most living members at the end; share of the living who belong to at least one of them.", "lines",
                new[] { "run", "deepest generation", "lines with a living member", "living", "top 1 line share", "top 5 lines share", "top 10 lines share" },
                runs.Select(r =>
                {
                    var founders = r.People.Values.Where(p => p.Founder).Select(p => p.Id).OrderBy(x => x).ToList();
                    var fi = new Dictionary<int, int>(); for (int i = 0; i < founders.Count; i++) fi[founders[i]] = i;
                    int words = (founders.Count + 63) / 64; var bits = new Dictionary<int, ulong[]>(); var livingCount = new int[founders.Count];
                    var living = new List<ulong[]>();
                    foreach (var p in r.People.Values.OrderBy(x => x.Id))
                    {
                        ulong[] b = null;
                        if (fi.TryGetValue(p.Id, out int k0)) { b = new ulong[words]; b[k0 >> 6] |= 1UL << (k0 & 63); }
                        foreach (int par in new[] { p.Mother, p.Father }) if (par != 0 && bits.TryGetValue(par, out var pb)) { if (b == null) b = new ulong[words]; for (int k = 0; k < words; k++) b[k] |= pb[k]; }
                        if (b == null) continue;
                        bits[p.Id] = b;
                        if (p.Dead) continue;
                        living.Add(b);
                        for (int k = 0; k < founders.Count; k++) if ((b[k >> 6] & (1UL << (k & 63))) != 0) livingCount[k]++;
                    }
                    var order = Enumerable.Range(0, founders.Count).OrderByDescending(k => livingCount[k]).ThenBy(k => k).ToList();
                    string Share(int top)
                    {
                        if (living.Count == 0) return "-";
                        var mask = new ulong[words]; foreach (int k in order.Take(top)) mask[k >> 6] |= 1UL << (k & 63);
                        int n = living.Count(b => { for (int w = 0; w < words; w++) if ((b[w] & mask[w]) != 0) return true; return false; });
                        return F(n * 100.0 / living.Count, "0") + "%";
                    }
                    return new[] { r.Name, (r.People.Count == 0 ? 0 : r.People.Values.Max(p => p.Gen)).ToString(Ci), livingCount.Count(x => x > 0) + "/" + founders.Count, living.Count.ToString(Ci), Share(1), Share(5), Share(10) };
                }));

            // 4. birth cohorts (50 days)
            Table("Birth cohorts (50 days)", "Founders are cohort `founders`. Survival to adulthood counts those who matured; late cohorts are right-censored (their members are young or still alive at the end), so their shares and lifespans are not comparable with early cohorts.", "cohorts",
                new[] { "run", "cohort (birth day)", "born", "reached adulthood", "died", "mean lifespan of the dead (days)", "mean children" },
                runs.SelectMany(r =>
                {
                    var kids = new Dictionary<int, int>();
                    foreach (var p in r.People.Values) foreach (int par in new[] { p.Mother, p.Father }) if (par != 0) kids[par] = (kids.TryGetValue(par, out var c) ? c : 0) + 1;
                    return r.People.Values.GroupBy(p => p.Founder ? -1 : (int)(p.Born / tpd / 50)).OrderBy(g => g.Key).Select(g =>
                    {
                        var l = g.ToList(); var dead = l.Where(p => p.Dead).ToList();
                        return new[] { r.Name, g.Key < 0 ? "founders" : (g.Key * 50) + "-" + (g.Key * 50 + 49), l.Count.ToString(Ci), F(l.Count(p => p.Adult) * 100.0 / l.Count, "0") + "%", dead.Count.ToString(Ci),
                            F(dead.Count > 0 ? dead.Average(p => (p.Died - p.Born) / (double)tpd) : double.NaN), F(l.Average(p => kids.TryGetValue(p.Id, out var c) ? c : 0), "0.00") };
                    });
                }));

            // 5. assigned archetype shares among the living
            Table("Assigned archetype shares among the living (archetype arms)", "The archetype is an ASSIGNED label: every newborn gets a fresh keyed draw (equal thirds), not its parents' archetype. A change in these shares is differential survival and reproduction of the label's holders within a generation, not inheritance.", "archetype_shares",
                new[] { "run", "day", "living", "hawk", "dove", "retaliator" },
                runs.Where(r => r.Hdr).SelectMany(r => r.Stats.Where(x => new[] { 10, 30, 60, 120, 200, 300, 600, 1000, 2000, 3000 }.Contains((int)r.D(x, "day"))).Select(x =>
                {
                    double n = r.D(x, "living_arch_hawk") + r.D(x, "living_arch_dove") + r.D(x, "living_arch_retaliator");
                    return new[] { r.Name, r.S(x, "day"), r.S(x, "living_n"), F(r.D(x, "living_arch_hawk") * 100 / n, "0") + "%", F(r.D(x, "living_arch_dove") * 100 / n, "0") + "%", F(r.D(x, "living_arch_retaliator") * 100 / n, "0") + "%" };
                })));

            // 6. newborn personality and inherited phenotype per 50 days
            string[] pers = { "aggression", "risk_aversion", "reciprocity", "forgiveness", "sociability", "trust" };
            string[] ph = { "fertility", "health", "lifespan", "curiosity" };
            Table("Newborn personality and inherited phenotype (per 50 days)", "Means over the persons born in each 50-day block (weighted by the statistics windows). Personality: in the normal arm (C1) the GENETIC+DRAW value (0.6 x inherited trait + 0.4 x keyed draw); in the archetype arms (C2-C6) the ASSIGNED archetype weights, so it only mirrors the draw. Phenotype: INHERITED (from the genome).", "newborn_means",
                new[] { "run", "personality source", "born in days", "newborns" }.Concat(pers.Select(p => "pers " + p)).Concat(ph.Select(p => "pheno " + p)).ToArray(),
                runs.SelectMany(r => r.Stats.GroupBy(x => ((int)r.D(x, "day") - 1) / 50).OrderBy(g => g.Key).Select(g =>
                {
                    double n = g.Sum(x => r.D(x, "newborn_n"));
                    string M(string col) => n > 0 ? F(g.Where(x => r.D(x, "newborn_n") > 0 && !double.IsNaN(r.D(x, col))).Sum(x => r.D(x, col) * r.D(x, "newborn_n")) / n) : "-";
                    return new[] { r.Name, r.Hdr ? "assigned" : "genetic+draw", (g.Key * 50 + 1) + "-" + (g.Key * 50 + 50), n.ToString(Ci) }.Concat(pers.Select(p => M("newborn_pers_" + p + "_mean"))).Concat(ph.Select(p => M("newborn_pheno_" + p + "_mean"))).ToArray();
                })));

            // 7. observed strategy by assigned archetype
            Table("Observed strategy by assigned archetype", "OBSERVED class from what each person did over their life (D27 classifier, arbitrary thresholds), for every closed record (deaths and the living at the end). `none` = normal arm (no archetype assigned).", "observed_strategy",
                new[] { "run", "assigned archetype", "persons" }.Concat(FounderReport.Strategies).ToArray(),
                runs.SelectMany(r => r.People.Values.Where(p => p.Obs != null).GroupBy(p => p.Arch ?? "none").OrderBy(g => g.Key, StringComparer.Ordinal).Select(g =>
                    new[] { r.Name, g.Key, g.Count().ToString(Ci) }.Concat(FounderReport.Strategies.Select(s => F(g.Count(p => p.Obs == s) * 100.0 / g.Count(), "0") + "%")).ToArray())));

            // 8. production per living person per 10 days by ware class
            Table("Crafted units per living person per 10 days, by ware class", "Units Produced with reason Crafted (butchering and cooking included), per 100 days, divided by the living person-days of the statistics windows. Class from catalogue fields: food (nutrition), tools_weapons (tool multipliers or strike attack), wearables (defence), materials_goods (the rest).", "production",
                new[] { "run", "days" }.Concat(WareClasses).ToArray(),
                runs.SelectMany(r => r.Stats.GroupBy(x => ((int)r.D(x, "day") - 1) / 100).OrderBy(g => g.Key).Select(g =>
                {
                    double pd = g.Sum(x => r.D(x, "alive") * Math.Max(1, r.D(x, "day") - r.D(x, "from_day")));
                    var byClass = WareClasses.ToDictionary(c => c, c => 0L);
                    foreach (var x in g) if (r.Made.TryGetValue((int)r.D(x, "day"), out var m)) foreach (var kv in m) byClass[ClassOf(kv.Key)] += kv.Value;
                    return new[] { r.Name, (g.Key * 100 + 1) + "-" + (g.Key * 100 + 100) }.Concat(WareClasses.Select(c => F(pd > 0 ? byClass[c] * 10.0 / pd : double.NaN, "0.00"))).ToArray();
                })));

            // 9. territory
            Table("Territory", "HQs (completed), roads and buildings at the statistics row of each day.", "territory",
                new[] { "run", "day", "HQs", "HQ sites", "roads", "buildings", "sites" },
                runs.SelectMany(r => r.Stats.Where(x => new[] { 30, 120, 300, 1000, 2000, 3000 }.Contains((int)r.D(x, "day")) || (int)r.D(x, "day") == (r.DaysDone / 10 * 10)).Select(x => (int)r.D(x, "day")).Distinct().Select(d => r.Stats.First(x => (int)r.D(x, "day") == d))
                    .Select(x => new[] { r.Name, r.S(x, "day"), r.S(x, "hqs"), r.S(x, "hq_sites"), r.S(x, "roads"), r.S(x, "buildings"), r.S(x, "sites") })));

            // 10. learned by source
            Table("Knowledge learned during life, by source", "LIFETIME LEARNING (recipes, designs, interactions acquired by the living over the run): own discovery, observed, taught, told; kin = parent, child or sibling. Taught and told by kin are cultural transmission inside the family; neither is genetic.", "learned",
                new[] { "run", "acquisitions", "own", "observed", "taught", "told", "taught by kin (of taught)", "told by kin (of told)" },
                runs.Select(r =>
                {
                    double G(string c) => r.Stats.Sum(x => double.IsNaN(r.D(x, c)) ? 0 : r.D(x, c));
                    double own = G("learned_own"), ob = G("learned_observed"), ta = G("learned_taught"), to = G("learned_told"), t = own + ob + ta + to;
                    string S(double v, double of) => of > 0 ? F(v * 100 / of, "0") + "%" : "-";
                    return new[] { r.Name, t.ToString(Ci), S(own, t), S(ob, t), S(ta, t), S(to, t), S(G("learned_taught_kin"), ta), S(G("learned_told_kin"), to) };
                }));

            // 11. resources
            Table("Resources", "Finite forage (scarcity arm only: stock / cap summed over finite places), raw nodes (stock / cap, taken ever), ground lots and stored units (bins), at chosen days. Spoilage is in the Phase 3 table when the observer was on.", "resources",
                new[] { "run", "day", "finite forage stock/cap", "raw node stock/cap", "raw taken ever", "ground lots", "ground units", "bins", "bin units" },
                runs.SelectMany(r => r.Stats.Where(x => new[] { 30, 120, 300, 1000, 2000, 3000 }.Contains((int)r.D(x, "day")) || (int)r.D(x, "day") == (r.DaysDone / 10 * 10)).Select(x => (int)r.D(x, "day")).Distinct().Select(d =>
                {
                    var x = r.Stats.First(q => (int)r.D(q, "day") == d);
                    r.Long.TryGetValue(d, out var l); long G(string k) => l != null && l.TryGetValue(k, out var v) ? v : 0;
                    bool has = l != null && l.Keys.Any(k => k.StartsWith("res.", StringComparison.Ordinal));
                    return new[] { r.Name, d.ToString(Ci), !has ? "n/a" : G("res.forage.finite_places") > 0 ? G("res.forage.finite_stock") + "/" + G("res.forage.finite_cap") : "infinite",
                        has ? G("res.raw.stock") + "/" + G("res.raw.cap") : "n/a", has ? G("res.raw.taken_ever").ToString(Ci) : "n/a", r.S(x, "ground_lots"), r.S(x, "ground_units"), r.S(x, "bins"), r.S(x, "bin_units") };
                })));

            // 12. kinds of goods made
            Table("Kinds of goods made", "Distinct wares crafted at least once in each 100 days, and the total units.", "kinds",
                new[] { "run", "days", "kinds", "units", "top wares" },
                runs.SelectMany(r => r.Made.GroupBy(kv => (kv.Key - 1) / 100).OrderBy(g => g.Key).Select(g =>
                {
                    var t = new SortedDictionary<string, long>(StringComparer.Ordinal); foreach (var kv in g) foreach (var x in kv.Value) t[x.Key] = (t.TryGetValue(x.Key, out var q) ? q : 0) + x.Value;
                    return new[] { r.Name, (g.Key * 100 + 1) + "-" + (g.Key * 100 + 100), t.Count.ToString(Ci), t.Values.Sum().ToString(Ci), string.Join(" ", t.OrderByDescending(x => x.Value).Take(5).Select(x => x.Key + ":" + x.Value)) };
                })));

            // 13. Phase 3 observer (when on)
            if (runs.Any(r => r.Long.Values.Any(l => l.Keys.Any(k => k.StartsWith("obs.p3.", StringComparison.Ordinal)))))
                Table("Food, tools and crops (Phase 3 observer)", "Cumulative to the day: nutrition produced by foraging vs crafted (made) food and the made share; nutrition per food-work tick; tool uses and units worn out; crops planted and harvested; spoiled units.", "phase3",
                    new[] { "run", "day", "nutrition forage", "nutrition made", "made share", "nutrition per food-work tick (permille)", "tool uses", "tools worn out", "crops planted", "crops harvested", "spoiled units" },
                    runs.SelectMany(r => r.Long.Where(kv => kv.Value.Keys.Any(k => k.StartsWith("obs.p3.", StringComparison.Ordinal)) && (new[] { 30, 120, 300, 1000, 2000, 3000 }.Contains(kv.Key) || kv.Key == r.DaysDone / 10 * 10)).Select(kv =>
                    {
                        var l = kv.Value; long G(string k) => l.TryGetValue(k, out var v) ? v : 0; long S(string pre) => l.Where(x => x.Key.StartsWith(pre, StringComparison.Ordinal)).Sum(x => x.Value);
                        long nf = G("obs.p3.nutrition_produced_forage"), nm = G("obs.p3.nutrition_produced_made"), ft = G("obs.p3.food_work_forage_ticks") + G("obs.p3.food_work_chain_ticks");
                        return new[] { r.Name, kv.Key.ToString(Ci), nf.ToString(Ci), nm.ToString(Ci), F(nf + nm > 0 ? nm * 100.0 / (nf + nm) : double.NaN, "0") + "%", (ft > 0 ? (nf + nm) * 1000 / ft : 0).ToString(Ci),
                            S("obs.p3.tool_use.").ToString(Ci), S("obs.p3.tool_worn_out.").ToString(Ci), S("obs.p3.crop_planted.").ToString(Ci), S("obs.p3.crop_harvested.").ToString(Ci), S("obs.p3.units_spoiled.").ToString(Ci) };
                    })));

            // 14. cost: memory and time
            Table("Cost: memory and time", "Wall time is indicative (shared machine). s/day = mean wall seconds per sim day over the first, middle and last third of the run (memory.csv). Live heap after a full GC on the days sampled (--live-every); heap per person ever = live heap / persons ever at the last sample. Hash and checkpoint seconds are totals.", "cost",
                new[] { "run", "build (code hash)", "days", "wall h", "s/day early", "s/day middle", "s/day late", "live heap MB d100", "d300", "d1000", "d3000", "last live heap MB / persons ever", "MB per person ever", "peak WS MB", "hash s", "checkpoint s" },
                runs.Select(r =>
                {
                    var m = r.Mem; int n = m.Count;
                    double Avg(int a, int b) { var xs = m.Skip(a).Take(b - a).Select(x => double.Parse(x[r.MemIx["day_s"]], Ci)).ToList(); return xs.Count > 0 ? xs.Average() : double.NaN; }
                    string Live(int d) { var x = m.FirstOrDefault(q => q[0] == d.ToString(Ci)); return x != null && x[r.MemIx["live_heap_mb"]].Length > 0 ? x[r.MemIx["live_heap_mb"]] : "-"; }
                    var lastLive = m.LastOrDefault(q => q[r.MemIx["live_heap_mb"]].Length > 0);
                    double lh = lastLive != null ? double.Parse(lastLive[r.MemIx["live_heap_mb"]], Ci) : double.NaN, pe = lastLive != null ? double.Parse(lastLive[r.MemIx["npcs"]], Ci) : double.NaN;
                    return new[] { r.Name, r.Code, r.DaysDone.ToString(Ci), F(r.Wall / 3600, "0.00"), F(Avg(0, n / 3), "0.0"), F(Avg(n / 3, 2 * n / 3), "0.0"), F(Avg(2 * n / 3, n), "0.0"), Live(100), Live(300), Live(1000), Live(3000),
                        lastLive != null ? F(lh, "0") + " / " + F(pe, "0") + " (day " + lastLive[0] + ")" : "-", F(lh / pe, "0.000"), F(r.Peak, "0"), F(r.HashS, "0"), F(r.CkS, "0") };
                }));

            File.WriteAllText(outFile, md.ToString());
            return $"research-compare: {runs.Count} runs -> {outFile} (and comparison_*.csv)";
        }
    }
}
