using System;
using System.Collections.Generic;
using System.Linq;

namespace God.Train.Research
{
    /// <summary>
    /// D28 WP3: named experiment arms for the research runner and the batch matrix (<c>--preset a+b+...</c>). A preset is only a set of
    /// heuristic options (the same ones <c>god-train heuristic</c> takes); presets combine left to right and options given explicitly
    /// on the command line (or in a batch matrix) win over them. The expansion goes into the run spec, so it is what run.json and the
    /// checkpoint envelope record; the preset names are recorded beside it.
    /// <para>The D27 configurations (docs/unification/experiments/D27_BEHAVIOUR.md) are C1..C6; the D27 X and Y arms are the same
    /// presets with other seeds and days. D27 also gave <c>--lives 1 --time-budget 1 --workers 3</c>: these are heuristic-run
    /// observers and threads and do not change the world, so they are not part of any preset.</para>
    /// </summary>
    public static class Presets
    {
        public static readonly SortedDictionary<string, (string what, string[] args)> All = new SortedDictionary<string, (string, string[])>(StringComparer.Ordinal)
        {
            // worlds
            ["developed3"] = ("3 developed factions x 75 (225 persons)", new[] { "needmask", "FFF", "scenario", "developed3,stock:2" }),
            ["developed"] = ("6 developed factions x 75 (450 persons)", new[] { "needmask", "FFF", "scenario", "developed,stock:2" }),
            ["wilderness"] = ("no scenario, 6 tribes x 75 (450 persons)", new[] { "needmask", "FFF", "tribes", "6", "persons", "75" }),
            ["unequal"] = ("3 developed + 3 primitive factions x 75 (450 persons)", new[] { "needmask", "FFF", "scenario", "dev:3,prim:3,full:1,stock:2", "persons", "75" }),
            // modifiers
            ["scarcity"] = ("the D18 R finite-forage world as D27 C3 used it", new[] { "forage-stock", "10", "forage-regen", "6", "lean-days", "3", "lean-regen", "250" }),
            // personality arms
            ["normal"] = ("genetic + keyed-draw personalities (the default)", new string[0]),
            ["hdr"] = ("Hawk/Dove/Retaliator thirds by one keyed draw (--archetypes 1)", new[] { "archetypes", "1" }),
            // the D27 configurations
            ["C1"] = ("D27 C1 developed baseline = developed3+normal", null),
            ["C2"] = ("D27 C2 developed, mixed personalities = developed3+hdr", null),
            ["C3"] = ("D27 C3 C2 + finite scarcity = developed3+hdr+scarcity", null),
            ["C4"] = ("D27 C4 unequal technology = unequal+hdr", null),
            ["C5"] = ("D27 C5 six developed factions = developed+hdr", null),
            ["C6"] = ("D27 C6 wilderness control = wilderness+hdr", null),
        };

        private static readonly Dictionary<string, string> Combined = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["C1"] = "developed3+normal", ["C2"] = "developed3+hdr", ["C3"] = "developed3+hdr+scarcity", ["C4"] = "unequal+hdr", ["C5"] = "developed+hdr", ["C6"] = "wilderness+hdr",
        };

        /// <summary>The options a preset expression (<c>a+b+c</c>) gives, later names winning.</summary>
        public static SortedDictionary<string, string> Expand(string expr)
        {
            var d = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var name in (expr ?? "").Split('+').Select(x => x.Trim()).Where(x => x.Length > 0)) // netstandard2.1 (Unity): the same as RemoveEmptyEntries | TrimEntries
            {
                if (Combined.TryGetValue(name, out var c)) { foreach (var kv in Expand(c)) d[kv.Key] = kv.Value; continue; }
                if (!All.TryGetValue(name, out var p)) throw new ArgumentException("unknown preset '" + name + "' (known: " + string.Join(", ", All.Keys) + ")");
                for (int i = 0; i + 1 < p.args.Length; i += 2) d[p.args[i]] = p.args[i + 1];
            }
            return d;
        }

        /// <summary>The arguments with <c>--preset</c> expanded; explicit options win. The preset key itself is kept.</summary>
        public static Dictionary<string, string> Apply(Dictionary<string, string> a)
        {
            if (!a.TryGetValue("preset", out var expr)) return a;
            var r = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var kv in Expand(expr)) r[kv.Key] = kv.Value;
            foreach (var kv in a) r[kv.Key] = kv.Value;
            return r;
        }

        /// <summary>One line per preset with its expansion, for the runbook and <c>research-batch --list-presets</c>.</summary>
        public static IEnumerable<string> Describe() =>
            All.Select(kv => kv.Key + ": " + kv.Value.what + " -> " + string.Join(" ", Expand(kv.Key).Select(x => "--" + x.Key + " " + x.Value)));
    }
}
