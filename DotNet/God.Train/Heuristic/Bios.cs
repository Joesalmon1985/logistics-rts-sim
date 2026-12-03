using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;

namespace God.Train.Heuristic
{
    /// <summary>
    /// D27 WP5: <c>god-train bios --run run.json [--per 2] [--out file.md]</c>. Reads a <c>heuristic</c> run JSON (run with --archetypes 1 --lives 1) and writes Markdown
    /// biographies of representative founders for each archetype x observed-strategy group. Per group, candidates are picked by (in order) most descendants,
    /// most goods made, most strikes given and earliest death, skipping anyone already picked, until <c>--per</c> are chosen. Report code only.
    /// </summary>
    public static class Bios
    {
        public static int Command(Dictionary<string, string> a, TextWriter o, TextWriter e)
        {
            if (!a.TryGetValue("run", out var path)) { e.WriteLine("usage: god-train bios --run <run.json> [--per 2] [--out file.md]"); return 2; }
            int per = a.TryGetValue("per", out var pv) ? int.Parse(pv) : 2;
            var doc = JObject.Parse(File.ReadAllText(path));
            var sb = new StringBuilder();
            sb.AppendLine("# Founder biographies").AppendLine();
            sb.AppendLine("Observed strategy thresholds are arbitrary (see `d18_founders.strategy_thresholds` in the run JSON). Source: " + Path.GetFileName(path) + ".").AppendLine();
            foreach (var run in (doc["runs"] as JArray) ?? new JArray())
            {
                var founders = (run["Founders"] as JArray)?.OfType<JObject>().Where(f => (bool)f["adult"]).ToList() ?? new List<JObject>();
                var lives = new Dictionary<int, JObject>();
                foreach (var l in (run["Lives"] as JArray)?.OfType<JObject>() ?? Enumerable.Empty<JObject>()) lives[(int)l["id"]] = l;
                sb.AppendLine("## Seed " + run["Seed"] + " (" + run["Arm"] + ")").AppendLine();
                if (lives.Count == 0) sb.AppendLine("_No `Lives` data: run with `--lives 1`; biographies use the founder rows only._").AppendLine();
                foreach (var g in founders.GroupBy(f => Arch(f) + " / " + (string)f["observed_strategy"]).OrderBy(g => g.Key, StringComparer.Ordinal))
                {
                    var members = g.ToList();
                    sb.AppendLine("### " + g.Key + " (" + members.Count + " founders)").AppendLine();
                    var picks = new List<(JObject f, string why)>();
                    void Pick(string why, IEnumerable<JObject> ordered) { foreach (var f in ordered) { if (picks.Count >= per) return; if (picks.Any(p => p.f == f)) continue; picks.Add((f, why)); return; } }
                    var order = new (string, Func<IEnumerable<JObject>>)[]
                    {
                        ("most descendants", () => members.OrderByDescending(f => (int)f["descendants"]).ThenBy(f => (int)f["id"])),
                        ("most goods made", () => members.OrderByDescending(f => (int)f["goods_made"]).ThenBy(f => (int)f["id"])),
                        ("most strikes given", () => members.OrderByDescending(f => (int)f["strikes_given"]).ThenBy(f => (int)f["id"])),
                        ("earliest death", () => members.Where(f => (int)f["died_day"] >= 0).OrderBy(f => (int)f["died_day"]).ThenBy(f => (int)f["id"])),
                    };
                    foreach (var (why, ord) in order) Pick(why, ord());
                    // fill any remaining places with the lowest ids
                    foreach (var f in members.OrderBy(f => (int)f["id"])) { if (picks.Count >= per) break; if (picks.All(p => p.f != f)) picks.Add((f, "first by id")); }
                    foreach (var (f, why) in picks) Write(sb, f, why, lives.TryGetValue((int)f["id"], out var lv) ? lv : null);
                }
            }
            string text = sb.ToString();
            if (a.TryGetValue("out", out var outp)) { Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outp))); File.WriteAllText(outp, text); o.WriteLine("wrote " + outp); }
            else o.Write(text);
            return 0;
        }

        private static string Arch(JObject f) { var s = (string)f["archetype"]; return string.IsNullOrEmpty(s) ? "no archetype" : s; }

        private static string Dict(JToken t)
        {
            if (!(t is JObject jo) || !jo.Properties().Any()) return "none";
            return string.Join(", ", jo.Properties().Select(p => p.Name + " " + p.Value));
        }

        private static void Write(StringBuilder sb, JObject f, string why, JObject life)
        {
            int id = (int)f["id"];
            sb.AppendLine("**Founder " + id + "** (picked: " + why + ")").AppendLine();
            sb.AppendLine("- Faction " + f["faction"] + ", " + Arch(f) + ", " + ((bool)f["female"] ? "woman" : "man") + "; observed strategy " + f["observed_strategy"] + ".");
            sb.AppendLine("- Mind at the end: mean trust " + f["mind_mean_trust"] + " over " + f["mind_trust_known"] + " known, " + f["mind_grudges"] + " grudges, " + f["mind_broken_promise_memory"] + " broken-promise memory (" + f["mind_broken_promisers"] + " promisers).");
            sb.AppendLine("- Made: " + (life != null ? Dict(life["made"]) : (int)f["goods_made"] + " goods") + "; made goods used " + f["made_goods_used"] + "; labour " + f["labour"] + ".");
            sb.AppendLine("- Buildings: " + (life != null ? Dict(life["buildings"]) : "n/a (no --lives)") + ".");
            sb.AppendLine("- Exchanges " + f["exchanges"] + ", handed over " + f["hand_overs_given"] + ", received " + f["hand_overs_received"] + ", taught " + f["teaches"] + ", promises kept " + f["promises_kept"] + " / broken " + f["promises_broken"] + ".");
            sb.AppendLine("- Threats made " + f["threats_made"] + ", strikes given " + f["strikes_given"] + ", received " + f["strikes_received"] + ", takes from persons " + f["takes_from_persons"] + "; acquisitions " + Dict(f["acquired"]) + ".");
            sb.AppendLine("- Children " + f["children"] + ", descendants " + f["descendants"] + (life != null ? " (" + ((JArray)life["children"]).Count + " recorded)" : "") + ".");
            string fate = (bool)f["alive_end"] ? "alive at the end" : "died on day " + f["died_day"] + " of " + (string.IsNullOrEmpty((string)f["cause"]) ? "unknown cause" : (string)f["cause"]) + (string.IsNullOrEmpty((string)f["death_note"]) ? "" : " (" + (string)f["death_note"] + ")");
            sb.AppendLine("- Fate: " + fate + ".").AppendLine();
        }
    }
}
