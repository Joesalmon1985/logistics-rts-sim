using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using God.Train.Heuristic;
using Newtonsoft.Json;

namespace God.Train.Competence
{
    /// <summary>
    /// D30 WP3: <c>god-train competence [--tier individual] [--chain a,b|all] [--seed N] [--days N] [--mode both|auto|mech]
    /// [--out DIR] [--build ID] [--full 1] [--p3 HEX ...any heuristic option]</c>. Individual tier: per chain (catalogue rows, see
    /// <see cref="CompetenceChains"/>) one world with one adult (<see cref="CompetenceWorld"/>), run twice and kept strictly apart:
    /// MECHANICAL (a scripted fixture drives the chain through the twelve controls, brain off: the physics allows it) and AUTONOMOUS
    /// (the heuristic person, unaided, for N days: PASS only when the final product was made and used by its own decisions).
    /// One screen; <c>competence.json</c> for the audit; exit 0 only when every selected autonomous chain passes.
    /// </summary>
    public static class CompetenceCommand
    {
        public sealed class RunResult
        {
            public string Mode, Chain;
            public bool Ran, Pass;
            /// <summary>D30 WP6 (lead ruling 3): PASS by the named rows and product only (<see cref="Pass"/>: the family, any declared
            /// alternative). Two columns, never pooled.</summary>
            public bool PassStrict;
            public long StrictUses;
            /// <summary>Units made of each product (named and alternative): which product was made.</summary>
            public SortedDictionary<string, long> MadeByWare = new SortedDictionary<string, long>();
            /// <summary>D30 WP6 (lead ruling 2): the END-use buildings of the world, the threat world's second adult and its setup strike.</summary>
            public List<string> Purposes = new List<string>();
            public int Second; public string Strike;
            public string FirstMissing, Error;
            public List<CompetenceObserver.LinkCount> Links = new List<CompetenceObserver.LinkCount>();
            public long Uses, MadeUnits, LabourTicks, LabourToFirstUse = -1, NutritionEaten, Ticks;
            public double DaysToUse = -1, DaysRun;
            public double? NutritionPerLabourTick, ForagePerForageTick, MadePerChainGoalTick;
            public long ToolUses, ToolTicks, BareUses, BareTicks;
            public bool Died;
            public ulong StateHash;
            public int Person, Settlement; public long WorldSeed;
            public List<string> Stations = new List<string>(), Stocked = new List<string>(), Missing = new List<string>();
            public List<string> Probe = new List<string>(), Goals = new List<string>(), Script = new List<string>();
            /// <summary>D30 WP6: the catalogue rows this run actually made, used, stored, worked at, placed and completed.</summary>
            public Evidence Evidence;
        }

        public sealed class ChainResult
        {
            public string Chain, Title, Use, SecondPerson, Note; public RunResult Mechanical, Autonomous;
            /// <summary>D30 WP6 (lead rulings 1-3): the declared alternatives (recipe ids and products), the END-use note, no-purpose world.</summary>
            public string Alternatives, Purpose; public bool NoPurpose;
        }

        public sealed class Report
        {
            public string Tier = "individual", Build, Options;
            public long Seed; public int Days;
            public List<ChainResult> Chains = new List<ChainResult>();
            public double Seconds;
            public bool AllAutonomousPass => Chains.Count > 0 && Chains.All(c => c.Autonomous != null && c.Autonomous.Pass);
            /// <summary>D30 WP6: the policy the table was run with (default = the reference policy; legacy = <c>--policy legacy</c>).</summary>
            public string Policy = "default";
        }

        public static int Command(Dictionary<string, string> a, TextWriter o, TextWriter e)
        {
            var ci = CultureInfo.InvariantCulture;
            string Opt(string k, string def) => a.TryGetValue(k, out var v) ? v : def;
            string tier = Opt("tier", "individual");
            if (tier == "community" || tier == "settlement") return CommunityCommand.Command(tier, a, o, e);
            if (tier == "wp5") return Wp5Command.Command(a, o, e); // D30 WP5: the integrated scenarios
            if (tier != "individual") { e.WriteLine("competence: --tier individual|community|settlement|wp5"); return 2; }
            long seed = long.Parse(Opt("seed", "900001"), ci);
            var seeds = a.TryGetValue("seeds", out var sv) ? sv.Split(',').Select(x => long.Parse(x.Trim(), ci)).ToList() : new List<long> { seed };
            int days = int.Parse(Opt("days", "0"), ci);
            string mode = Opt("mode", "both");
            bool full = Opt("full", "0") != "0";
            var keys = Opt("chain", "all");
            var chains = keys == "all" ? CompetenceChains.All() : keys == "stations" ? CompetenceChains.Families() : keys.Split(',').Select(k => CompetenceChains.Get(k.Trim())).ToList();
            string stem = keys == "stations" ? "competence_stations" : "competence"; // D30 WP6: the station families are their own table and file
            var pass = new Dictionary<string, string>(a, StringComparer.Ordinal);
            foreach (var k in new[] { "tier", "chain", "seed", "seeds", "days", "mode", "out", "build", "full" }) pass.Remove(k);
            // D30 WP6 (lead): --policy both runs every table for the default (reference) policy and for --policy legacy, one after the other
            if (Opt("policy", "") == "both")
            {
                int rc = 0;
                foreach (var pol in new[] { "default", "legacy" })
                {
                    var b = new Dictionary<string, string>(a, StringComparer.Ordinal);
                    if (pol == "default") b.Remove("policy"); else b["policy"] = "legacy";
                    if (b.TryGetValue("out", out var od)) b["out"] = Path.Combine(od, pol);
                    o.WriteLine("==== policy " + pol + (pol == "default" ? " (reference)" : " (--policy legacy)") + " ====");
                    rc |= Command(b, o, e);
                    o.WriteLine();
                }
                return rc;
            }
            var sw = Stopwatch.StartNew();
            if (seeds.Count > 1) return MultiSeed(chains, seeds, days, mode, full, pass, Opt("build", "unlabelled"), Opt("out", null), o, sw, stem);
            var rep = Run(chains, seed, days, mode, full, pass);
            rep.Build = Opt("build", "unlabelled");
            rep.Seconds = sw.Elapsed.TotalSeconds;
            o.Write(Text(rep));
            string outDir = Opt("out", null);
            if (outDir != null)
            {
                Directory.CreateDirectory(outDir);
                File.WriteAllText(Path.Combine(outDir, stem + ".json"), JsonConvert.SerializeObject(rep, Formatting.Indented));
                File.WriteAllText(Path.Combine(outDir, stem + ".txt"), Text(rep));
            }
            return mode == "mech" ? (rep.Chains.All(c => c.Mechanical != null && c.Mechanical.Pass) ? 0 : 1) : rep.AllAutonomousPass ? 0 : 1;
        }

        /// <summary>D30: several seeds (one seed can flatter or damn a policy): per chain K/N PASS per mode and each seed's cell; every report in the JSON.</summary>
        static int MultiSeed(List<ChainDef> chains, List<long> seeds, int days, string mode, bool full, Dictionary<string, string> pass, string build, string outDir, TextWriter o, Stopwatch sw, string stem)
        {
            var reps = seeds.Select(sd => { var r = Run(chains, sd, days, mode, full, pass); r.Build = build; return r; }).ToList();
            // (Run sets each report's Policy from the options)
            double secs = sw.Elapsed.TotalSeconds;
            foreach (var r in reps) r.Seconds = secs;
            var text = MultiText(reps, secs);
            o.Write(text);
            if (outDir != null)
            {
                Directory.CreateDirectory(outDir);
                File.WriteAllText(Path.Combine(outDir, stem + ".json"), JsonConvert.SerializeObject(reps, Formatting.Indented));
                File.WriteAllText(Path.Combine(outDir, stem + ".txt"), text);
            }
            bool all = mode == "mech" ? reps.All(r => r.Chains.All(c => c.Mechanical != null && c.Mechanical.Pass)) : reps.All(r => r.AllAutonomousPass);
            return all ? 0 : 1;
        }

        public static string MultiText(List<Report> reps, double secs)
        {
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            var r0 = reps[0];
            int pa = reps.Sum(r => r.Chains.Count(c => c.Autonomous != null && c.Autonomous.Pass)), na = reps.Sum(r => r.Chains.Count(c => c.Autonomous != null));
            int pm = reps.Sum(r => r.Chains.Count(c => c.Mechanical != null && c.Mechanical.Pass)), nm = reps.Sum(r => r.Chains.Count(c => c.Mechanical != null));
            sb.AppendLine($"COMPETENCE, individual tier, {reps.Count} seeds: autonomous {pa}/{na} PASS, mechanical {pm}/{nm} PASS   (seeds {string.Join(",", reps.Select(r => r.Seed))}, build {r0.Build}, {secs.ToString("0", ci)} s{(r0.Options.Length > 0 ? ", " + r0.Options : "")})");
            sb.AppendLine("MECHANICAL = scripted fixture through the twelve controls (brain off). AUTONOMOUS = the heuristic person alone. Never pooled.");
            sb.AppendLine("Per seed: P = autonomous PASS, else the first failing link.");
            sb.AppendLine();
            int ps = reps.Sum(r => r.Chains.Count(c => c.Autonomous != null && c.Autonomous.PassStrict));
            sb.AppendLine($"auto = family count (a make link accepts the declared alternatives at its station; the use of any of them counts); strict = the named product only: {ps}/{na}. Never pooled.");
            int cw = Math.Max(13, r0.Chains.Max(c => c.Chain.Length) + 2);
            string fmt = "{0,-" + cw + "}{1,-7}{2,-7}{3,-8}  {4}";
            sb.AppendLine(string.Format(ci, fmt, "chain", "mech", "auto", "strict", "per seed (autonomous; P = PASS, else the first failing link; made: products made)"));
            for (int i = 0; i < r0.Chains.Count; i++)
            {
                var cs = reps.Select(r => r.Chains[i]).ToList();
                int km = cs.Count(c => c.Mechanical != null && c.Mechanical.Pass), ka = cs.Count(c => c.Autonomous != null && c.Autonomous.Pass), kst = cs.Count(c => c.Autonomous != null && c.Autonomous.PassStrict);
                string M(int k, Func<ChainResult, RunResult> f) => cs.All(c => f(c) == null) ? "-" : k + "/" + cs.Count;
                var cells = reps.Select(r => { var c = r.Chains[i]; var a = c.Autonomous; return a == null ? "-" : !a.Ran ? "error" : (a.Pass ? "P" : NoPurposeCell(c) ?? a.FirstMissing) + Made(c); });
                sb.AppendLine(string.Format(ci, fmt, r0.Chains[i].Chain, M(km, c => c.Mechanical), M(ka, c => c.Autonomous), M(kst, c => c.Autonomous), string.Join(" | ", cells)));
            }
            sb.Append(Notes(r0));
            return sb.ToString();
        }

        /// <summary>D30 WP6 (lead ruling 2): the cell of a no-purpose world whose product was not made: a correct outcome, never a PASS.</summary>
        static string NoPurposeCell(ChainResult c) => c.NoPurpose && c.Autonomous != null && c.Autonomous.Ran && c.Autonomous.MadeUnits == 0 ? "no purpose: not made" : null;

        /// <summary>Which product was made (only where alternatives are declared): " [made StrongBeer 2]".</summary>
        static string Made(ChainResult c) => string.IsNullOrEmpty(c.Alternatives) || c.Autonomous == null || c.Autonomous.MadeByWare.Count == 0 ? "" : " [made " + string.Join(", ", c.Autonomous.MadeByWare.Select(kv => kv.Key + " " + kv.Value)) + "]";

        /// <summary>D30 WP6 (lead rulings 1-3): the declared alternatives, the END-use buildings, the no-purpose and threat worlds.</summary>
        static string Notes(Report rep)
        {
            var sb = new StringBuilder();
            var alts = rep.Chains.Where(c => !string.IsNullOrEmpty(c.Alternatives)).ToList();
            if (alts.Count > 0) { sb.AppendLine("declared alternatives (same station, same purpose, catalogue data):"); foreach (var c in alts) sb.AppendLine("  " + c.Chain + ": " + c.Alternatives); }
            var pur = rep.Chains.Where(c => !string.IsNullOrEmpty(c.Purpose)).ToList();
            if (pur.Count > 0)
            {
                sb.AppendLine("END use in the world (lead ruling 1):");
                foreach (var c in pur)
                {
                    sb.AppendLine("  " + c.Chain + ": " + c.Purpose);
                    var gaps = (c.Autonomous ?? c.Mechanical)?.Purposes.Where(x => x.Contains("(end use)")).ToList();
                    if (gaps != null && gaps.Count > 0) sb.AppendLine("    gaps in this world (seed " + ((c.Autonomous ?? c.Mechanical).WorldSeed) + "): " + string.Join("; ", gaps));
                }
            }
            foreach (var c in rep.Chains.Where(c => c.NoPurpose)) sb.AppendLine("  " + c.Chain + ": " + c.Note);
            foreach (var c in rep.Chains.Where(c => c.Autonomous != null && c.Autonomous.Second != 0)) sb.AppendLine("  " + c.Chain + ": " + c.SecondPerson + "; second adult " + c.Autonomous.Second + ", setup strike " + c.Autonomous.Strike);
            return sb.ToString();
        }

        public static Report Run(List<ChainDef> chains, long seed, int days, string mode, bool full, Dictionary<string, string> pass)
        {
            var rep = new Report { Seed = seed, Days = days, Options = string.Join(" ", pass.OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => "--" + kv.Key + " " + kv.Value)) };
            rep.Policy = pass.TryGetValue("policy", out var pv) && pv == "legacy" ? "legacy" : "default";
            foreach (var c in chains)
            {
                var cr = new ChainResult { Chain = c.Key, Title = c.Title, Use = c.Use.ToString(), SecondPerson = c.SecondPerson, Note = c.Note, NoPurpose = c.NoPurpose };
                var alt = c.Links.Where(k => k.Alternatives.Length > 0).Select(k => k.Name + " or " + string.Join(", ", k.Alternatives.Select(id => id + " " + string.Join("+", CompetenceChains.Recipe(id).Outputs.Select(q => q.Ware)) + (CompetenceChains.Recipe(id).MinLevel > 1 ? " (L" + CompetenceChains.Recipe(id).MinLevel + ")" : "")))).ToList();
                if (alt.Count > 0) cr.Alternatives = string.Join("; ", alt);
                if (c.PurposeDesigns.Count > 0) cr.Purpose = c.PurposeNote;
                int d = days > 0 ? days : c.Days;
                if (mode != "auto") cr.Mechanical = Safe("mechanical", c, () => ChainScript.Run(c, seed, pass));
                if (mode != "mech") cr.Autonomous = Safe("autonomous", c, () => Autonomous(c, seed, d, pass, full));
                rep.Chains.Add(cr);
            }
            return rep;
        }

        static RunResult Safe(string mode, ChainDef c, Func<RunResult> f)
        {
            try { return f(); }
            catch (Exception x) { return new RunResult { Mode = mode, Chain = c.Key, Ran = false, Error = x.GetType().Name + ": " + x.Message, FirstMissing = "error" }; }
        }

        /// <summary>The autonomous run: the heuristic person, unaided, <paramref name="days"/> days (stops at the first use unless <paramref name="full"/>).</summary>
        public static RunResult Autonomous(ChainDef c, long seed, int days, Dictionary<string, string> pass, bool full, bool probe = true, bool observe = true)
        {
            var w = CompetenceWorld.Build(c, seed, days, pass);
            var sim = w.Sim; var s = sim.State;
            var heur = s.Unification.BrainRuntime.Policy as HeuristicPolicy;
            if (probe && heur != null && c.Products.Length > 0) heur.ProbeWare = c.Products[0]; // counts only (D28 batch 2 diagnostics)
            var obs = observe ? new CompetenceObserver(s, c, w.Person, w.Stations.Select(x => x.id)) : null;
            var p3o = observe ? new Phase3Observer(s) : null;
            long tpd = s.Setup.TicksPerDay, end = days * tpd;
            var events = new List<SimEvent>();
            var person = s.Population.Find(w.Person);
            long t = 0;
            for (; t < end; t++)
            {
                sim.Step(1);
                if (!observe) continue;
                p3o.Tick(heur);
                obs.Sample(heur, person);
                events.Clear(); sim.DrainInto(events);
                foreach (var ev in events) { obs.OnEvent(ev, s.Tick); p3o.OnEvent(ev); }
                if (!full && obs.Passed && obs.PassedStrict) { t++; break; } // D30 WP6: both counts settled (an alternative's use first does not end the run)
                if (!person.Alive) { t++; break; }
            }
            var r = Result("autonomous", c, w, obs, t, tpd);
            r.StateHash = sim.StateHash();
            if (p3o != null)
            {
                long G(string k) => p3o.C.TryGetValue(k, out long v) ? v : 0;
                long ft = G("food_work_forage_ticks"), np = G("nutrition_produced_forage");
                r.ForagePerForageTick = ft > 0 ? (double)np / ft : (double?)null;
                long ct = G("food_work_chain_ticks");
                // the final product only (D30: intermediates such as ration's cooked fish are not counted), at the made-food permille; walking included, like the forage figure
                long nm = obs.NutritionMade * s.Tuning.Unification.D18.MadeFoodNutritionPermille / 1000;
                r.MadePerChainGoalTick = ct > 0 && c.Food ? (double)nm / ct : (double?)null;
            }
            if (heur != null && probe) r.Probe = heur.MakeProbe.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal).Take(8).Select(kv => kv.Key + " " + kv.Value).ToList();
            return r;
        }

        internal static RunResult Result(string mode, ChainDef c, CompetenceWorld w, CompetenceObserver obs, long ticks, long tpd)
        {
            var g = w.Sim.State.Territory.Grid;
            var r = new RunResult
            {
                Mode = mode, Chain = c.Key, Ran = true, Ticks = ticks, DaysRun = (double)ticks / tpd, Person = w.Person, Settlement = w.Settlement, WorldSeed = w.WorldSeed,
                Stations = w.Stations.Select(x => CatId.Code(x.design) + " d" + x.dist + (x.added ? " (added)" : "")).ToList(),
                Purposes = w.Purposes.Select(x => CatId.Code(x.design) + " d" + x.dist + (x.added ? " (added)" : "")).Concat(w.PurposeGaps).ToList(),
                Second = w.Second, Strike = w.Strike,
                Stocked = w.Stocked.Select(x => x.ware + " " + x.count).Concat(w.Carried.Select(x => x.ware + " " + x.count + " carried")).Concat(w.Grounded.Select(x => x + " of it on the ground at the hall (no store room)")).Concat(w.Raised.Select(x => "station raised to " + x)).ToList(),
                Missing = new List<string>(w.Missing),
            };
            if (obs == null) return r;
            r.Pass = obs.Passed;
            r.PassStrict = obs.PassedStrict; r.StrictUses = obs.StrictUses;
            r.MadeByWare = new SortedDictionary<string, long>(obs.MadeByWare);
            r.Evidence = obs.Ev;
            r.Links = obs.Links;
            r.FirstMissing = obs.Passed ? null : obs.FirstMissing() ?? "use (" + c.Use + ")";
            r.Uses = obs.UseCount; r.MadeUnits = obs.MadeUnits; r.LabourTicks = obs.LabourTicks; r.LabourToFirstUse = obs.LabourAtUse;
            r.DaysToUse = obs.UseFirstTick >= 0 ? Math.Round((double)obs.UseFirstTick / tpd, 2) : -1;
            r.NutritionEaten = obs.NutritionEaten;
            // the chain's own return: nutrition of the product made (portions included, at the made-food permille) per labour tick on the chain's stations
            if (c.Food && obs.LabourTicks > 0 && obs.NutritionMade > 0) r.NutritionPerLabourTick = (double)obs.NutritionMade * w.Sim.State.Tuning.Unification.D18.MadeFoodNutritionPermille / 1000 / obs.LabourTicks;
            r.ToolUses = obs.ToolUses; r.ToolTicks = obs.ToolTicks; r.BareUses = obs.BareUses; r.BareTicks = obs.BareTicks;
            r.Died = obs.DiedTick >= 0;
            r.Goals = obs.Goals.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal).Take(6).Select(kv => kv.Key + " " + kv.Value).ToList();
            return r;
        }

        // ---------------------------------------------------------------- output

        static string Cell(RunResult r)
        {
            if (r == null) return "-";
            if (!r.Ran) return "ERROR";
            return r.Pass ? "PASS" : "FAIL";
        }

        public static string Text(Report rep)
        {
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            int pa = rep.Chains.Count(c => c.Autonomous != null && c.Autonomous.Pass), na = rep.Chains.Count(c => c.Autonomous != null);
            int pm = rep.Chains.Count(c => c.Mechanical != null && c.Mechanical.Pass), nm = rep.Chains.Count(c => c.Mechanical != null);
            int pst = rep.Chains.Count(c => c.Autonomous != null && c.Autonomous.PassStrict);
            sb.AppendLine($"COMPETENCE, individual tier: autonomous {pa}/{na} PASS (strict, named product only: {pst}/{na}), mechanical {pm}/{nm} PASS   (seed {rep.Seed}, build {rep.Build}, {rep.Seconds.ToString("0", ci)} s{(rep.Options.Length > 0 ? ", " + rep.Options : "")})");
            sb.AppendLine("MECHANICAL = scripted fixture through the twelve controls (brain off). AUTONOMOUS = the heuristic person alone. Never pooled.");
            sb.AppendLine("labour = interaction ticks at the chain's stations, water points, raw nodes and sites (walking excluded); food: auto station = final product nutrition per labour tick;");
            sb.AppendLine("auto goal = final product nutrition per chain-goal tick (walking included) vs forage nutrition per forage-goal tick; mech = the fixture's per labour tick.");
            sb.AppendLine();
            sb.AppendLine(string.Format(ci, "{0,-13}{1,-6}{2,-6}{3,-26}{4,7}{5,8}{6,6}{7,7}  {8}", "chain", "mech", "auto", "first failing link (auto)", "days", "labour", "made", "uses", "food: auto station | auto goal vs forage | mech"));
            foreach (var c in rep.Chains)
            {
                var a = c.Autonomous;
                string fail = a == null ? "-" : !a.Ran ? "error" : a.Pass ? (a.PassStrict ? "" : "strict FAIL") + Made(c) : (NoPurposeCell(c) ?? a.FirstMissing);
                string mfail = c.Mechanical != null && c.Mechanical.Ran && !c.Mechanical.Pass ? " [mech fails at " + c.Mechanical.FirstMissing + "]" : c.Mechanical != null && !c.Mechanical.Ran ? " [mech error]" : "";
                string F(double? v) => v.HasValue ? v.Value.ToString("0.00", ci) : "-";
                string nut = !c.Use.Equals("Eaten") ? "" : F(a?.NutritionPerLabourTick) + " | " + F(a?.MadePerChainGoalTick) + " vs " + F(a?.ForagePerForageTick) + " | " + F(c.Mechanical?.NutritionPerLabourTick);
                sb.AppendLine(string.Format(ci, "{0,-13}{1,-6}{2,-6}{3,-26}{4,7}{5,8}{6,6}{7,7}  {8}{9}", c.Chain, Cell(c.Mechanical), Cell(a), Trunc(fail, 25),
                    a == null || !a.Ran ? "" : a.Pass ? a.DaysToUse.ToString("0.00", ci) : ">" + a.DaysRun.ToString("0", ci), a?.LabourTicks, a?.MadeUnits, a?.Uses, nut, mfail));
            }
            sb.AppendLine();
            sb.AppendLine("LINKS (autonomous: count; mechanical: count)");
            foreach (var c in rep.Chains)
            {
                var a = c.Autonomous; var m = c.Mechanical;
                var names = (a?.Links ?? m?.Links ?? new List<CompetenceObserver.LinkCount>()).Select(l => l.Name).ToList();
                var parts = new List<string>();
                for (int i = 0; i < names.Count; i++)
                    parts.Add(names[i] + " " + (a != null && a.Links.Count > i ? a.Links[i].Count.ToString(ci) : "-") + "/" + (m != null && m.Links.Count > i ? m.Links[i].Count.ToString(ci) : "-"));
                sb.AppendLine("  " + c.Chain.PadRight(13) + string.Join(", ", parts) + "; use " + c.Use + " " + (a?.Uses.ToString(ci) ?? "-") + "/" + (m?.Uses.ToString(ci) ?? "-"));
            }
            sb.AppendLine();
            sb.AppendLine("WHY (autonomous failures: planner probe of the product, the person's top goals, world limits)");
            foreach (var c in rep.Chains)
            {
                var a = c.Autonomous;
                if (a == null || a.Pass) continue;
                if (!a.Ran) { sb.AppendLine("  " + c.Chain + ": " + a.Error); continue; }
                sb.AppendLine("  " + c.Chain + (a.Died ? " (the person died)" : "") + (a.WorldSeed != rep.Seed ? " (world seed " + a.WorldSeed + ")" : "") + ":");
                if (a.Probe.Count > 0) sb.AppendLine("    probe: " + string.Join("; ", a.Probe));
                sb.AppendLine("    goals: " + string.Join("; ", a.Goals));
                if (a.Missing.Count > 0) sb.AppendLine("    world: " + string.Join("; ", a.Missing));
            }
            sb.Append(Notes(rep));
            foreach (var c in rep.Chains.Where(c => c.Mechanical != null && (!c.Mechanical.Ran || !c.Mechanical.Pass)))
                sb.AppendLine("  " + c.Chain + " mechanical: " + (c.Mechanical.Error ?? c.Mechanical.FirstMissing) + (c.Mechanical.Script.Count > 0 ? " | " + c.Mechanical.Script.Last() : ""));
            var tools = rep.Chains.FirstOrDefault(c => c.Chain == "tools");
            foreach (var r in new[] { tools?.Mechanical, tools?.Autonomous })
                if (r != null && r.Ran && (r.ToolUses > 0 || r.BareUses > 0))
                    sb.AppendLine($"  tool effect ({r.Mode}): log collection {(r.ToolUses > 0 ? (double)r.ToolTicks / r.ToolUses : 0):0.0} ticks with the axe ({r.ToolUses} uses), {(r.BareUses > 0 ? (double)r.BareTicks / r.BareUses : 0):0.0} bare-handed ({r.BareUses} uses)");
            return sb.ToString();
        }

        static string Trunc(string s, int n) => s == null ? "" : s.Length <= n ? s : s.Substring(0, n - 1) + "~";
    }
}
