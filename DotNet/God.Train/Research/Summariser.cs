using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace God.Train.Research
{
    /// <summary>
    /// D28 WP3 W3-4: <c>god-train research-summary --run DIR [--cohort-days 10] [--out DIR]</c>: offline tables from a research
    /// run's lineage.jsonl and stats_long.csv (it never touches the sim):
    /// <list type="bullet">
    /// <item><c>cohorts.csv</c>: per birth cohort (born in the same <c>--cohort-days</c> window): born, reached adulthood, died, still
    /// living, mean age at death (days), mean children and children reaching adulthood, deaths by cause.</item>
    /// <item><c>generations.csv</c>: per generation: the same, plus the mean of the 9 personality values and 5 key phenotypes (from
    /// death or end-of-run records), and archetype counts.</item>
    /// <item><c>lineages.csv</c>: per founder: descendants ever born (through both parents), deepest generation, living descendants at
    /// the last statistics row, and the last row day with a living descendant.</item>
    /// </list>
    /// A person without a death (D) or end (A) record is counted as living (a run still going, or stopped).
    /// </summary>
    public static class Summariser
    {
        private sealed class P
        {
            public int Id, Mother, Father, Gen, Children, AdultChildren; public long Born; public bool Founder, Adult, Closed, Dead; public long Died; public string Cause; public int[] Pers, Pheno; public string Arch;
        }

        public static int Command(Dictionary<string, string> a, TextWriter o, TextWriter e)
        {
            if (!a.TryGetValue("run", out var dir)) { e.WriteLine("research-summary --run DIR [--cohort-days 10] [--out DIR]"); return Cli.Usage; }
            int cohortDays = a.TryGetValue("cohort-days", out var cd) ? int.Parse(cd, CultureInfo.InvariantCulture) : 10;
            string outDir = a.TryGetValue("out", out var od) ? od : dir;
            var r = Summarise(dir, cohortDays, outDir);
            o.WriteLine(r);
            return Cli.Ok;
        }

        public static string Summarise(string dir, int cohortDays, string outDir)
        {
            var ci = CultureInfo.InvariantCulture;
            int tpd = God.Sim.SimCalendar.DefaultTicksPerDay;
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
                        people[id] = new P { Id = id, Mother = (int)j["mother"], Father = (int)j["bio_father"], Gen = (int)j["gen"], Born = (long)j["born"], Founder = (int)j["founder"] == 1, Adult = (int)j["founder"] == 1 && (int)j["stage"] != 1 };
                        break;
                    case "M": if (people.TryGetValue(id, out var pm)) pm.Adult = true; break;
                    case "D": case "A":
                        if (!people.TryGetValue(id, out var pd)) break;
                        pd.Closed = true; pd.Dead = (string)j["k"] == "D"; pd.Died = (long)j["t"]; pd.Cause = (string)j["cause"];
                        if (j["pers"] is JArray pa) pd.Pers = pa.Select(x => (int)x).ToArray();
                        if (j["pheno"] is JArray ph) pd.Pheno = new[] { (int)ph[4], (int)ph[3], (int)ph[5], (int)ph[16], (int)ph[14] };
                        pd.Arch = (string)j["arch"];
                        break;
                }
            }
            foreach (var p in people.Values)
                foreach (int par in new[] { p.Mother, p.Father })
                    if (par != 0 && people.TryGetValue(par, out var pp)) { pp.Children++; if (p.Adult) pp.AdultChildren++; }
            Directory.CreateDirectory(outDir);
            // cohorts and generations
            string[] causes = ResearchRunner.Causes.Skip(1).ToArray();
            void Table(string file, string keyName, Func<P, int> key, bool traits)
            {
                using (var w = new StreamWriter(Path.Combine(outDir, file)) { NewLine = "\n" })
                {
                    var head = new List<string> { keyName, "born", "reached_adult", "died", "living", "mean_age_at_death_days", "mean_children", "mean_adult_children" };
                    head.AddRange(causes.Select(c => "d_" + c));
                    if (traits) { head.Add("with_traits"); head.AddRange(ResearchRunner.PersonalityNames.Select(x => x + "_mean")); head.AddRange(new[] { "fertility_mean", "health_mean", "lifespan_mean", "curiosity_mean", "learn_rate_mean", "hawk", "dove", "retaliator" }); }
                    w.WriteLine(string.Join(",", head));
                    foreach (var g in people.Values.GroupBy(key).OrderBy(x => x.Key))
                    {
                        var l = g.ToList(); var dead = l.Where(x => x.Dead).ToList();
                        var row = new List<string> { g.Key.ToString(ci), l.Count.ToString(ci), l.Count(x => x.Adult).ToString(ci), dead.Count.ToString(ci), l.Count(x => !x.Dead).ToString(ci),
                            dead.Count == 0 ? "" : (dead.Average(x => (x.Died - x.Born) / (double)tpd)).ToString("0.0", ci), l.Average(x => x.Children).ToString("0.000", ci), l.Average(x => x.AdultChildren).ToString("0.000", ci) };
                        row.AddRange(causes.Select(c => dead.Count(x => x.Cause == c).ToString(ci)));
                        if (traits)
                        {
                            var tp = l.Where(x => x.Pers != null).ToList(); var tf = l.Where(x => x.Pheno != null).ToList();
                            row.Add(tp.Count.ToString(ci));
                            for (int k = 0; k < 9; k++) row.Add(tp.Count == 0 ? "" : tp.Average(x => x.Pers[k]).ToString("0.0", ci));
                            for (int k = 0; k < 5; k++) row.Add(tf.Count == 0 ? "" : tf.Average(x => x.Pheno[k]).ToString("0.0", ci));
                            foreach (var arch in new[] { "hawk", "dove", "retaliator" }) row.Add(l.Count(x => x.Arch == arch).ToString(ci));
                        }
                        w.WriteLine(string.Join(",", row));
                    }
                }
            }
            Table("cohorts.csv", "cohort_day", p => p.Founder ? -1 : (int)(p.Born / tpd / cohortDays * cohortDays), false); // -1: the founders (born before tick 0)
            Table("generations.csv", "generation", p => p.Gen, true);
            // lineages: descendants ever (both parents), ids ascending so parents come first
            var founders = people.Values.Where(p => p.Founder).Select(p => p.Id).OrderBy(x => x).ToList();
            var fi = new Dictionary<int, int>(); for (int i = 0; i < founders.Count; i++) fi[founders[i]] = i;
            int words = (founders.Count + 63) / 64; var bits = new Dictionary<int, ulong[]>();
            var desc = new int[founders.Count]; var deep = new int[founders.Count];
            foreach (var p in people.Values.OrderBy(x => x.Id))
            {
                ulong[] b = null;
                if (fi.TryGetValue(p.Id, out int k0)) { b = new ulong[words]; b[k0 >> 6] |= 1UL << (k0 & 63); }
                foreach (int par in new[] { p.Mother, p.Father }) if (par != 0 && bits.TryGetValue(par, out var pb)) { if (b == null) b = new ulong[words]; for (int k = 0; k < words; k++) b[k] |= pb[k]; }
                if (b == null) continue;
                bits[p.Id] = b;
                if (p.Founder) continue;
                for (int k = 0; k < founders.Count; k++) if ((b[k >> 6] & (1UL << (k & 63))) != 0) { desc[k]++; if (p.Gen > deep[k]) deep[k] = p.Gen; }
            }
            var lastLiving = new Dictionary<int, (int day, long n)>(); int lastDay = -1; var lastDayCount = new Dictionary<int, long>();
            var sl = Path.Combine(dir, "stats_long.csv");
            if (File.Exists(sl))
                foreach (var line in File.ReadLines(sl).Skip(1))
                {
                    var parts = line.Split(','); if (parts.Length != 3 || !parts[1].StartsWith("line.")) { if (parts.Length == 3 && int.TryParse(parts[0], out int dd) && dd > lastDay) { lastDay = dd; lastDayCount.Clear(); } continue; }
                    int day = int.Parse(parts[0], ci), f = int.Parse(parts[1].Substring(5), ci); long n = long.Parse(parts[2], ci);
                    if (day > lastDay) { lastDay = day; lastDayCount.Clear(); }
                    lastDayCount[f] = n; lastLiving[f] = (day, n);
                }
            using (var w = new StreamWriter(Path.Combine(outDir, "lineages.csv")) { NewLine = "\n" })
            {
                w.WriteLine("founder,descendants_ever,deepest_generation,living_at_last_row,last_row_day,last_day_with_living");
                for (int k = 0; k < founders.Count; k++)
                {
                    int f = founders[k];
                    w.WriteLine(string.Join(",", f.ToString(ci), desc[k].ToString(ci), deep[k].ToString(ci), (lastDayCount.TryGetValue(f, out var ln) ? ln : 0).ToString(ci), lastDay.ToString(ci),
                        (lastLiving.TryGetValue(f, out var ll) ? ll.day : -1).ToString(ci)));
                }
            }
            return $"research-summary: {records} lineage records, {people.Count} persons ({founders.Count} founders), {people.Values.Count(p => p.Dead)} dead; wrote cohorts.csv, generations.csv, lineages.csv to {outDir}";
        }
    }
}
