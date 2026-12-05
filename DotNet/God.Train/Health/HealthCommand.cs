using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using God.Sim;
using God.Sim.Population;
using God.Sim.Population.Households;
using God.Sim.Unified;
using God.Train.Research;
using Newtonsoft.Json;

namespace God.Train.Health
{
    /// <summary>
    /// <c>god-train health [--out DIR] [--size normal|tiny] [--keep-work] [--fault CHECK]</c>: one command that says whether the
    /// simulation is functional. Every check compares a run against another run of this build (never a pinned hash, so a physics
    /// change that moves every pin leaves the check meaningful). The runs are <see cref="ResearchRunner"/> runs in this process, one
    /// at a time, with its observers; the checks only read their outputs, events and state.
    /// <list type="number">
    /// <item>Determinism: the same spec and seed twice give the same day-end state hashes and the same deterministic files (a small
    /// wilderness world and <c>developed3,stock:2</c>).</item>
    /// <item>Save / load: a run stopped at a checkpoint (a day boundary, and mid-day) and resumed equals the continuous run, file for file.</item>
    /// <item>Cross-checks: the same run with <c>--memo-check 1</c> (planner memos, map hashes, living roster, body buckets, lookups,
    /// each recomputed and compared, throwing on a difference) completes with the same hashes and files.</item>
    /// <item>Release of the dead and overlay off (the research defaults) against the dead retained with the overlay: equal live
    /// hashes every day and identical lineage, statistics and event files, over a run with deaths and releases.</item>
    /// <item>Invariants: <see cref="SimInvariants.Check"/> (ledger and source/sink conservation, one holder per lot, carry and bin
    /// limits, a dead person holds nothing, ...) plus the id allocators, at every day end of every run above.</item>
    /// <item>Vital signs of a 10-day <c>developed3,stock:2</c> run (information; only obviously broken values fail).</item>
    /// </list>
    /// <c>--fault CHECK</c> corrupts one byte of the second run's output before the named comparison (determinism, saveload,
    /// crosscheck, release): the self-test that a broken comparison is reported as FAIL. Exit code 0 only if every check passes.
    /// </summary>
    public static class HealthCommand
    {
        public sealed class Check
        {
            public string Name, Detail;
            public bool Pass;
            public double Seconds;
        }

        public sealed class Report
        {
            public List<Check> Checks = new List<Check>();
            public SortedDictionary<string, object> Vitals = new SortedDictionary<string, object>(StringComparer.Ordinal);
            public List<string> VitalLines = new List<string>();
            public List<string> Violations = new List<string>();
            public double Seconds;
            public string Size;
            public bool Pass => Checks.Count > 0 && Checks.All(c => c.Pass);
        }

        private static readonly string[] Files = ResearchRunner.DeterministicFiles.Concat(new[] { "events_tail.jsonl" }).ToArray();
        /// <summary>The files that do not depend on release or the overlay (hashes.csv holds the full state hash, which does by design).</summary>
        private static readonly string[] ReleaseFiles = { "lineage.jsonl", "stats.csv", "stats_long.csv", "events_daily.csv", "population_daily.csv" };

        public static int Command(Dictionary<string, string> a, TextWriter o, TextWriter e)
        {
            string outDir = a.TryGetValue("out", out var od) ? od : "out/health";
            string size = a.TryGetValue("size", out var sz) ? sz : "normal";
            if (size != "normal" && size != "tiny") { e.WriteLine("health: --size normal|tiny"); return Cli.Usage; }
            var r = Run(outDir, size == "tiny", a.TryGetValue("fault", out var f) ? f : null, a.ContainsKey("keep-work"), o);
            o.Write(Text(r));
            o.WriteLine("written: " + Path.Combine(outDir, "health.md") + ", " + Path.Combine(outDir, "health.json"));
            return r.Pass ? Cli.Ok : Cli.Refused;
        }

        // ---------------------------------------------------------------- the run

        private sealed class Ctx
        {
            public string Work, Fault;
            public TextWriter Log;
            public int DaysChecked;
            public List<string> Broken = new List<string>();
        }

        public static Report Run(string outDir, bool tiny, string fault, bool keepWork, TextWriter log)
        {
            var total = Stopwatch.StartNew();
            Directory.CreateDirectory(outDir);
            var c = new Ctx { Work = Path.Combine(outDir, "work"), Fault = fault, Log = log ?? TextWriter.Null };
            if (Directory.Exists(c.Work)) Directory.Delete(c.Work, true);
            var rep = new Report { Size = tiny ? "tiny" : "normal" };

            // worlds: W a small wilderness world, D the developed3 world (the developed check is skipped at the tiny size), R a world with deaths
            var W = tiny ? new[] { "tribes", "2", "persons", "6" } : new[] { "tribes", "2" }; // two tribes: a one-tribe world removes the second faction at tick 0 (dead without a cause)
            int wDays = tiny ? 2 : 3;
            var D = new[] { "scenario", "developed3,stock:2" };
            int dDays = 2;
            var R = tiny ? new[] { "tribes", "2", "persons", "6", "lifescale", "2200" } : new[] { "tribes", "2", "lifescale", "1800" };
            int rDays = tiny ? 5 : 6;

            // 1 determinism
            Step(c, rep, "determinism: wilderness (" + W[1] + " tribes x " + (tiny ? 6 : 12) + ", " + wDays + " days)", () =>
            {
                var a = Go(c, "w1", W, wDays); var b = Go(c, "w2", W, wDays);
                return Same(c, "determinism", a, b, Files, "two runs of one spec and seed");
            });
            string wA = Path.Combine(c.Work, "w1");
            if (!tiny)
                Step(c, rep, "determinism: developed3,stock:2 (225 persons, " + dDays + " days)", () =>
                {
                    var a = Go(c, "d1", D, dDays); var b = Go(c, "d2", D, dDays);
                    return Same(c, "determinism", a, b, Files, "two runs of one spec and seed");
                });

            // 2 save / load continuation (in this process)
            int tpd = 0;
            Step(c, rep, "save/load: checkpoint at a day boundary, resume", () =>
            {
                tpd = TicksPerDay(W);
                long k = tpd;
                Go(c, "sl-day", W, wDays, "checkpoint-ticks", k.ToString(CultureInfo.InvariantCulture), "stop-at-tick", k.ToString(CultureInfo.InvariantCulture));
                var res = Resume(c, "sl-day", k);
                return Same(c, "saveload", wA, res, Files, "continuous run against stopped at tick " + k + " and resumed");
            });
            Step(c, rep, "save/load: checkpoint mid-day, resume", () =>
            {
                long k = tpd + tpd / 2 + 77;
                Go(c, "sl-mid", W, wDays, "checkpoint-ticks", k.ToString(CultureInfo.InvariantCulture), "stop-at-tick", k.ToString(CultureInfo.InvariantCulture));
                var res = Resume(c, "sl-mid", k);
                return Same(c, "saveload", wA, res, Files, "continuous run against stopped at tick " + k + " and resumed");
            });

            // 3 exactness cross-checks
            Step(c, rep, "cross-checks: --memo-check 1 (memos, map hashes, roster, buckets, lookups)", () =>
            {
                var m = Go(c, "w-memo", W, wDays, "memo-check", "1");
                return Same(c, "crosscheck", wA, m, Files, "no mismatch thrown; same hashes and files as without the checks");
            });

            // 4 release of the dead and overlay off against retained
            Step(c, rep, "release of the dead + overlay off vs retained (" + R[1] + " tribes, fast ageing, " + rDays + " days)", () =>
            {
                int deaths = 0, released = 0;
                var on = Go(c, "rel-on", R, rDays, "live-hash-every", "1", "release-dead", "1", "overlay", "0");
                var onRun = _last;
                foreach (var n in onRun.Sim.State.Population.Npcs) { if (!n.Alive) deaths++; if (n.Released) released++; }
                var off = Go(c, "rel-off", R, rDays, "live-hash-every", "1", "release-dead", "0", "overlay", "1");
                var la = LiveHashes(Path.Combine(on, ResearchRunner.LiveHashFile));
                var lb = LiveHashes(Path.Combine(off, ResearchRunner.LiveHashFile));
                if (c.Fault == "release" && lb.Count > 0) lb[lb.Count - 1] += "x";
                var files = Same(c, "release", on, off, ReleaseFiles, "");
                if (!files.Pass) return files;
                if (la.Count == 0 || !la.SequenceEqual(lb)) return (false, "live hashes differ: " + Diff(la, lb));
                if (deaths == 0 || released == 0) return (false, "the run had " + deaths + " deaths and " + released + " releases: nothing was compared");
                return (true, la.Count + " day-end live hashes equal, " + ReleaseFiles.Length + " files identical; " + deaths + " deaths, " + released + " released");
            });

            // 6 vital signs (the invariants of 5 run inside every run, including this one)
            Step(c, rep, "vital signs: nothing obviously broken", () => Vitals(c, tiny ? W : D, tiny ? 3 : 10, rep));

            // 5 invariants (reported last: they ran at every day end of every run above)
            var inv = new Check { Name = "invariants at every day end (all runs above)", Pass = c.DaysChecked > 0 && c.Broken.Count == 0 };
            inv.Detail = c.Broken.Count == 0 ? c.DaysChecked + " day ends checked: SimInvariants (ledger and source/sink conservation, lots, carries, bins, dead hold nothing) and id allocators"
                                             : c.Broken.Count + " violations, first: " + string.Join(" | ", c.Broken.Take(3));
            rep.Checks.Insert(rep.Checks.Count - 1, inv);
            rep.Violations.AddRange(c.Broken);

            rep.Seconds = total.Elapsed.TotalSeconds;
            File.WriteAllText(Path.Combine(outDir, "health.md"), Markdown(rep));
            File.WriteAllText(Path.Combine(outDir, "health.json"), JsonConvert.SerializeObject(new
            {
                pass = rep.Pass, size = rep.Size, seconds = Math.Round(rep.Seconds, 1),
                checks = rep.Checks.Select(x => new { name = x.Name, pass = x.Pass, detail = x.Detail, seconds = Math.Round(x.Seconds, 1) }),
                vitals = rep.Vitals,
                invariant_violations = rep.Violations, // the first 200, with the run's day
            }, Formatting.Indented));
            if (!keepWork && rep.Pass) { try { Directory.Delete(c.Work, true); } catch (IOException) { } }
            return rep;
        }

        private static Check Step(Ctx c, Report rep, string name, Func<(bool Pass, string Detail)> f)
        {
            var sw = Stopwatch.StartNew();
            c.Log.WriteLine("health: " + name + " ...");
            var ch = new Check { Name = name };
            try { var (p, d) = f(); ch.Pass = p; ch.Detail = d; }
            catch (Exception x) { ch.Pass = false; ch.Detail = x.GetType().Name + ": " + x.Message; }
            ch.Seconds = sw.Elapsed.TotalSeconds;
            rep.Checks.Add(ch);
            return ch;
        }

        // ---------------------------------------------------------------- runs

        [ThreadStatic] private static ResearchRunner _last;

        private static Dictionary<string, string> Args(string dir, string[] world, int days, string[] more)
        {
            var d = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 0; i + 1 < world.Length; i += 2) d[world[i]] = world[i + 1];
            for (int i = 0; i + 1 < more.Length; i += 2) d[more[i]] = more[i + 1];
            d["days"] = days.ToString(CultureInfo.InvariantCulture); d["stats-every"] = "1"; d["hash-every"] = "1"; d["quiet"] = "1"; d["out"] = dir;
            return d;
        }

        private static string Go(Ctx c, string name, string[] world, int days, params string[] more)
        {
            var dir = Path.Combine(c.Work, name);
            var r = ResearchRunner.FromArgs(Args(dir, world, days, more));
            Hook(c, r);
            r.Run();
            _last = r;
            return dir;
        }

        private static string Resume(Ctx c, string name, long tick)
        {
            var dir = Path.Combine(c.Work, name);
            var ck = Path.Combine(dir, "checkpoints", ResearchCheckpoint.NameFor(tick, true));
            if (!File.Exists(ck)) throw new InvalidOperationException("no checkpoint at tick " + tick);
            var r = ResearchRunner.FromArgs(new Dictionary<string, string>(StringComparer.Ordinal) { ["resume"] = ck });
            Hook(c, r);
            r.Run();
            _last = r;
            return dir;
        }

        private static int TicksPerDay(string[] world)
        {
            var spec = God.Train.Heuristic.HeuristicRun.FromArgs(Args("x", world, 1, new string[0]), 900001, "heuristic", 1);
            return ResearchWorld.Build(spec).State.Setup.TicksPerDay;
        }

        /// <summary>5: the invariants at every day end of every run.</summary>
        private static void Hook(Ctx c, ResearchRunner r)
        {
            r.DayEndHook = (s, day) =>
            {
                c.DaysChecked++;
                var bad = SimInvariants.Check(s);
                var p = s.Population;
                int maxId = 0;
                foreach (var n in p.Npcs) if (n.Id > maxId) maxId = n.Id;
                if (p.NextNpcId <= maxId) bad.Add("id allocator: NextNpcId " + p.NextNpcId + " is not above the largest id " + maxId);
                foreach (var b in bad) if (c.Broken.Count < 200) c.Broken.Add(Path.GetFileName(r.Out) + " day " + day + ": " + b);
            };
        }

        // ---------------------------------------------------------------- comparisons

        private static (bool Pass, string Detail) Same(Ctx c, string key, string a, string b, string[] files, string what)
        {
            int days = 0;
            foreach (var f in files)
            {
                var pa = Path.Combine(a, f); var pb = Path.Combine(b, f);
                if (!File.Exists(pa) || !File.Exists(pb)) return (false, f + " missing in " + (File.Exists(pa) ? b : a));
                var x = File.ReadAllBytes(pa); var y = File.ReadAllBytes(pb);
                if (c.Fault == key && f == files[0] && y.Length > 0) { y = (byte[])y.Clone(); y[y.Length / 2] ^= 1; }
                if (!x.AsSpan().SequenceEqual(y))
                {
                    var la = File.ReadAllLines(pa).ToList(); var lb = Encoding.UTF8.GetString(y).Replace("\r\n", "\n").Split('\n').Where(l => l.Length > 0).ToList();
                    return (false, f + " differs: " + Diff(la, lb));
                }
                if (f == "hashes.csv") days = File.ReadAllLines(pa).Length - 1;
            }
            string h = days > 0 ? days + " day-end state hashes equal, " : "";
            return (true, (what.Length > 0 ? what + ": " : "") + h + files.Length + " files byte-identical");
        }

        private static string Diff(List<string> a, List<string> b)
        {
            int n = Math.Min(a.Count, b.Count);
            for (int i = 0; i < n; i++)
                if (a[i] != b[i])
                {
                    int k = 0; while (k < a[i].Length && k < b[i].Length && a[i][k] == b[i][k]) k++;
                    int from = Math.Max(0, k - 30);
                    return "first difference at line " + (i + 1) + ", column " + (k + 1) + ": '" + Cut(a[i].Substring(from)) + "' vs '" + Cut(b[i].Substring(Math.Min(from, b[i].Length))) + "'";
                }
            return a.Count == b.Count ? "same lines, different bytes" : "lengths " + a.Count + " and " + b.Count;
        }

        private static string Cut(string s) => s.Length > 60 ? s.Substring(0, 60) + "..." : s;

        /// <summary>day,live_hash from live_hashes.csv (the timing columns dropped).</summary>
        private static List<string> LiveHashes(string path)
        {
            if (!File.Exists(path)) return new List<string>();
            return File.ReadAllLines(path).Skip(1).Select(l => l.Split(',')).Where(p => p.Length >= 3).Select(p => p[0] + "," + p[2]).ToList();
        }

        // ---------------------------------------------------------------- vital signs

        private static (bool Pass, string Detail) Vitals(Ctx c, string[] world, int days, Report rep)
        {
            var dir = Path.Combine(c.Work, "vitals");
            var r = ResearchRunner.FromArgs(Args(dir, world, days, new[] { "phase3-obs", "1", "time-budget", "1" }));
            Hook(c, r);
            int births = 0, controls = 0, strikes = 0, crafted = 0;
            var deaths = new SortedDictionary<string, int>(StringComparer.Ordinal);
            var made = new Dictionary<string, long>(StringComparer.Ordinal);
            r.EventHook = ev =>
            {
                switch (ev)
                {
                    case NpcBorn _: births++; break;
                    case NpcDied d: { string k = ResearchRunner.Causes[Math.Min((int)d.Cause, 8)]; deaths[k] = (deaths.TryGetValue(k, out var q) ? q : 0) + 1; break; }
                    case ControlApplied _: controls++; break;
                    case InteractionCompleted ic when ic.Effect == EffectKind.Strike && ic.Status == MotorStatus.Accepted: strikes++; break;
                    case Produced p when p.Reason == ProduceReason.Crafted && p.Count > 0: crafted += p.Count; { string k = p.Ware.ToString(); made[k] = (made.TryGetValue(k, out var q) ? q : 0) + p.Count; } break;
                }
            };
            var sw = Stopwatch.StartNew();
            r.Run();
            double secs = sw.Elapsed.TotalSeconds;
            var s = r.Sim.State;
            int start = r.St.Founders.Count, end = s.Population.AliveCount;
            long heap = GC.GetTotalMemory(true);
            var P3 = r.Obs?.P3?.C ?? new SortedDictionary<string, long>();
            var Tb = r.Obs?.Tb;
            long G(string k) => P3.TryGetValue(k, out var v) ? v : 0;
            long Sum(string prefix) => P3.Where(kv => kv.Key.StartsWith(prefix, StringComparison.Ordinal)).Sum(kv => kv.Value);
            var V = rep.Vitals; var L = rep.VitalLines;
            string spec = string.Join(" ", world.Select((x, i) => i % 2 == 0 ? "--" + x : x)) + " --days " + days;
            V["spec"] = spec; V["living_start"] = start; V["living_end"] = end; V["births"] = births; V["deaths"] = deaths.Values.Sum(); V["deaths_by_cause"] = deaths;
            V["controls_applied"] = controls; V["strikes"] = strikes; V["s_per_day"] = Math.Round(secs / days, 2); V["heap_mb"] = Math.Round(heap / 1048576.0, 1);
            L.Add($"run: {spec} (seed 900001, research defaults: release of the dead 1, overlay 0), {secs:0.0} s = {secs / days:0.00} s per simulated day, heap {heap / 1048576.0:0} MB");
            L.Add($"people: living {start} at the start, {end} at the end; births {births}; deaths {deaths.Values.Sum()}" + (deaths.Count > 0 ? " (" + string.Join(", ", deaths.Select(kv => kv.Key + " " + kv.Value)) + ")" : ""));
            if (Tb != null && Tb.LivingTicks > 0)
            {
                long sleep = Tb.Ticks[0], awake = Tb.LivingTicks - sleep;
                var shares = new SortedDictionary<string, double>(StringComparer.Ordinal);
                var parts = new List<string>();
                for (int i = 1; i < God.Train.Heuristic.TimeBudgetObserver.Count; i++)
                {
                    double sh = awake > 0 ? Math.Round(100.0 * Tb.Ticks[i] / awake, 1) : 0;
                    shares[God.Train.Heuristic.TimeBudgetObserver.Names[i]] = sh;
                    parts.Add(God.Train.Heuristic.TimeBudgetObserver.Names[i].Replace('_', ' ') + " " + sh.ToString("0.0", CultureInfo.InvariantCulture) + "%");
                }
                V["awake_share_pct"] = shares; V["asleep_pct_of_living_time"] = Math.Round(100.0 * sleep / Tb.LivingTicks, 1);
                L.Add($"awake time ({100.0 * awake / Tb.LivingTicks:0}% of living time): " + string.Join(", ", parts));
            }
            long ef = G("nutrition_eaten_forage"), em = G("nutrition_eaten_made");
            V["nutrition_eaten_forage"] = ef; V["nutrition_eaten_made"] = em;
            L.Add($"food eaten (nutrition): forage {ef}, made {em} ({(ef + em > 0 ? 100.0 * em / (ef + em) : 0):0.0}% made); spoiled {G("nutrition_spoiled")}");
            var top = made.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal).ToList();
            V["goods_made_units"] = crafted; V["goods_made_kinds"] = made.Count;
            L.Add($"goods made: {crafted} units of {made.Count} kinds" + (top.Count > 0 ? " (most: " + string.Join(", ", top.Take(6).Select(kv => kv.Key + " " + kv.Value)) + ")" : ""));
            var bld = P3.Where(kv => kv.Key.StartsWith("bld_use ", StringComparison.Ordinal)).ToList();
            var bldTypes = bld.Select(kv => kv.Key.Split(' ')[1]).Distinct().Count();
            V["building_uses"] = bld.Sum(kv => kv.Value); V["building_types_used"] = bldTypes;
            L.Add($"buildings used: {bld.Sum(kv => kv.Value)} completed uses of {bldTypes} building types");
            long planted = Sum("crop_planted "), harvested = Sum("crop_harvested ");
            V["crops_planted"] = planted; V["crops_harvested"] = harvested;
            L.Add($"crops: {planted} planted, {harvested} harvested ({Sum("crop_harvest_units ")} units), {G("crop_rotted_units")} units rotted");
            L.Add($"conflict and activity: {strikes} strikes landed; {controls} motor controls applied");

            var broken = new List<string>();
            if (end == 0) broken.Add("everyone is dead");
            if (controls == 0) broken.Add("no decisions (no motor control applied)");
            if (!(days < 10) && births == 0) broken.Add("no births in " + days + " days");
            if (Tb != null && Tb.LivingTicks == 0) broken.Add("no living person-ticks");
            if (ef + em == 0) broken.Add("nobody ate");
            return broken.Count == 0 ? (true, $"living {start} -> {end}, births {births}, deaths {deaths.Values.Sum()}, {controls} controls, food eaten {ef + em}") : (false, string.Join("; ", broken));
        }

        // ---------------------------------------------------------------- output

        public const string OneTribeNote = "Note: worlds built with --tribes 1 remove the unused faction at tick 0 without a death cause; since D30 the invariants accept a death at tick 0 with no cause (setup removal) and still flag any later one. The health worlds use two tribes.";

        public static string Text(Report r)
        {
            var sb = new StringBuilder();
            sb.AppendLine("SIMULATION HEALTH (" + r.Size + "): " + (r.Pass ? "PASS" : "FAIL") + "   (" + r.Seconds.ToString("0", CultureInfo.InvariantCulture) + " s)");
            int w = r.Checks.Max(c => c.Name.Length);
            foreach (var c in r.Checks) sb.AppendLine((c.Pass ? "PASS  " : "FAIL  ") + c.Name.PadRight(w) + "  " + c.Detail);
            sb.AppendLine();
            sb.AppendLine("VITAL SIGNS");
            foreach (var l in r.VitalLines) sb.AppendLine("  " + l);
            sb.AppendLine();
            sb.AppendLine(OneTribeNote);
            return sb.ToString();
        }

        public static string Markdown(Report r)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Simulation health: " + (r.Pass ? "PASS" : "FAIL"));
            sb.AppendLine();
            sb.AppendLine("Size " + r.Size + ", " + r.Seconds.ToString("0", CultureInfo.InvariantCulture) + " s, " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC. Every check compares runs of this build against each other (no pinned hash).");
            sb.AppendLine();
            sb.AppendLine("| result | check | detail | s |");
            sb.AppendLine("|---|---|---|---|");
            foreach (var c in r.Checks) sb.AppendLine("| " + (c.Pass ? "PASS" : "**FAIL**") + " | " + c.Name + " | " + c.Detail.Replace("|", "/") + " | " + c.Seconds.ToString("0", CultureInfo.InvariantCulture) + " |");
            sb.AppendLine();
            sb.AppendLine("## Vital signs");
            sb.AppendLine();
            foreach (var l in r.VitalLines) sb.AppendLine("- " + l);
            sb.AppendLine();
            sb.AppendLine(OneTribeNote);
            return sb.ToString();
        }
    }
}
