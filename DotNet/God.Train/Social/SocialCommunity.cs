using System;
using System.Collections.Generic;
using System.Linq;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using God.Train.Competence;

namespace God.Train.Social
{
    /// <summary>
    /// D30 WP4: <c>god-train social --community N|one|two|three [--seeds 900001-900005] [--days 20] [--workers 2] [--arms 0,1] [--json F]</c>.
    /// The WP3 community world (<see cref="CommunityWorld.Build"/>; 3-15 people in families, a settlement, a stocked hall store) or a
    /// settlement world, run with SocialWP4 off (0) and on (1); the sharing ledger (<see cref="SocialLedger"/>) and per-person physical outcomes.
    /// Per person three separate kinds of fact: ASSIGNED personality (the mind's values when the run starts), OBSERVED strategy (a label
    /// from what it did: blows dealt, grabs, goods given and taken, with fixed, arbitrary thresholds), and INHERITED (whether it was born in
    /// the run; a person born in the run has the personality the sim's birth rule gave it). Medians and ranges over seeds.
    /// </summary>
    public static class SocialCommunity
    {
        private sealed class P
        {
            public int Aggr, Risk, Forg, Rec, Pat, Nur, Soc; public bool Child, BornInRun, Alive; public long Nutr, WoundsIn, StrikesOut, GrabIn, GaveUnits, GotUnits, GotFromStoreOthers; public int Held, Health;
            public string Observed;
        }

        private sealed class Out
        {
            public long Seed; public int Arm, Deaths, WoundDeaths, Births;
            public double GiniNutr, GiniHeld;
            public Dictionary<int, P> People = new Dictionary<int, P>();
            public SortedDictionary<string, long> C = new SortedDictionary<string, long>(StringComparer.Ordinal);
            public SortedDictionary<string, long> Ledger;
            public SortedDictionary<string, long> StrikesByClass = new SortedDictionary<string, long>(StringComparer.Ordinal); // "striker-class -> target-class"
        }

        private static string AClass(int aggr) => aggr >= 600 ? "high-aggr" : aggr <= 400 ? "low-aggr" : "mid-aggr";

        public static int Command(Dictionary<string, string> a, System.IO.TextWriter o, System.IO.TextWriter e)
        {
            string world = a["community"];
            var seeds = God.Train.Honesty.SeedPolicy.ParseSeeds(a.TryGetValue("seeds", out var sv) ? sv : "900001-900005").ToList();
            int days = a.TryGetValue("days", out var dv) ? int.Parse(dv) : 20;
            int workers = a.TryGetValue("workers", out var wv) ? int.Parse(wv) : 2;
            var arms = (a.TryGetValue("arms", out var av) ? av : "0,1").Split(',').Select(int.Parse).ToArray();
            bool scarce = a.TryGetValue("scarce", out var scv) && scv == "1";
            var jobs = new List<(long seed, int arm)>();
            foreach (int arm in arms) foreach (var sd in seeds) jobs.Add((sd, arm));
            var outs = new Out[jobs.Count];
            System.Threading.Tasks.Parallel.For(0, jobs.Count, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = workers }, j => outs[j] = Run(world, jobs[j].seed, jobs[j].arm, days, scarce));
            Print(o, world + (scarce ? " (scarce forage)" : ""), outs, days, seeds.Count);
            if (a.TryGetValue("json", out var jf)) System.IO.File.WriteAllText(jf, Newtonsoft.Json.JsonConvert.SerializeObject(outs, Newtonsoft.Json.Formatting.Indented));
            return 0;
        }

        private static Out Run(string world, long seed, int arm, int days, bool scarce)
        {
            var args = new Dictionary<string, string> { ["social"] = arm.ToString() };
            if (scarce) { args["forage-stock"] = "2"; args["forage-regen"] = "1"; } // --scarce 1: finite forage places (2 units, 1 a day regrowth)
            var w = int.TryParse(world, out int n) ? CommunityWorld.Build(n, seed, days, false, args) : CommunityWorld.BuildSettlement(world, seed, days, false, args);
            var sim = w.Sim; var s = sim.State;
            var heur = s.Unification.BrainRuntime.Policy as HeuristicPolicy;
            var dbg = Environment.GetEnvironmentVariable("SOCIALDEBUG"); if (!string.IsNullOrEmpty(dbg) && heur != null) heur.Trace = (id, line) => { if (line.Contains(dbg)) Console.Error.WriteLine(seed + " s" + arm + " " + id + " " + line); };
            var r = new Out { Seed = seed, Arm = arm };
            var start = new HashSet<int>(w.People);
            var ledger = new SocialLedger(s);
            var book = InteractionBook.Default;
            var events = new List<SimEvent>();
            var putBy = new Dictionary<int, int>(); // lot -> who put it in a bin (for "took from a store what someone else put there")
            long end = s.Tick + (long)days * s.Setup.TicksPerDay;
            bool personality = false;
            P Get(int id)
            {
                if (r.People.TryGetValue(id, out var p)) return p;
                var npc = s.Population.Find(id);
                if (npc == null || !Bodies.IsPerson(npc)) return null;
                p = new P { BornInRun = !start.Contains(id) };
                r.People[id] = p; return p;
            }
            foreach (int id in w.People) Get(id);
            while (s.Tick < end)
            {
                sim.Step(1);
                if (!personality)
                {
                    bool all = true;
                    foreach (var kv in r.People) { var m = heur?.MindOf(kv.Key); if (m == null) { all = false; break; } }
                    if (all) { foreach (var kv in r.People) { var m = heur.MindOf(kv.Key); kv.Value.Aggr = m.P.Aggression; kv.Value.Risk = m.P.RiskAversion; kv.Value.Forg = m.P.Forgiveness; kv.Value.Rec = m.P.Reciprocity; kv.Value.Pat = m.P.Patience; kv.Value.Nur = m.P.Nurturing; kv.Value.Soc = m.P.Sociability; } personality = true; }
                }
                events.Clear(); sim.DrainInto(events);
                foreach (var ev in events)
                {
                    ledger.OnEvent(ev);
                    switch (ev)
                    {
                        case Consumed c when c.Reason == ConsumeReason.Eaten: { var p = Get(c.Npc); if (p != null) p.Nutr += (long)c.Count * (book.OfWare(c.Ware)?.Nutrition ?? 0); break; }
                        case Struck st:
                        {
                            var pt = Get(st.Target); var pa = Get(st.Actor);
                            if (pt != null) pt.WoundsIn++;
                            if (pa != null) pa.StrikesOut++;
                            if (pt != null && pa != null) { string k = AClass(pa.Aggr) + " -> " + AClass(pt.Aggr); r.StrikesByClass[k] = (r.StrikesByClass.TryGetValue(k, out var v) ? v : 0) + 1; }
                            break;
                        }
                        case ItemMoved im when im.FromKind == HolderKind.Carry && im.ToKind == HolderKind.Carry && im.Reason == MoveReason.Grab: { var p = Get(im.ToId); if (p != null) p.GrabIn += im.Count; break; }
                        case God.Sim.Population.Households.NpcBorn: r.Births++; break;
                    }
                }
            }
            foreach (var pr in ledger.Pairs)
            {
                var g = Get(pr.Giver); var rc = Get(pr.Receiver);
                if (g != null) g.GaveUnits += pr.Units;
                if (rc != null) { rc.GotUnits += pr.Units; if (pr.Via == "store") rc.GotFromStoreOthers += pr.Units; }
            }
            foreach (var kv in r.People)
            {
                var npc = s.Population.Find(kv.Key); var p = kv.Value;
                p.Alive = npc != null && npc.Alive;
                p.Child = npc != null && npc.Stage == LifeStage.Child;
                p.Health = p.Alive ? npc.HealthPermille : 0;
                p.Held = p.Alive && npc.Carry != null ? npc.Carry.Where(l => !l.Empty).Sum(l => l.Count) : 0;
                if (!p.Alive) { r.Deaths++; if (npc != null && npc.DeathCause == DeathCause.Wound) r.WoundDeaths++; }
                // observed strategy (arbitrary fixed thresholds; a label of what it did, not of what it is)
                p.Observed = p.StrikesOut >= 3 ? "violent" : p.GrabIn > 0 || p.GotFromStoreOthers > p.GaveUnits + 5 ? "taker" : p.GaveUnits > p.GotUnits + 5 ? "giver" : "self-reliant";
            }
            var ps = r.People.Values.ToList();
            r.GiniNutr = Gini(ps.Select(p => (double)p.Nutr)); r.GiniHeld = Gini(ps.Select(p => (double)p.Held));
            r.Ledger = ledger.Summary();
            if (heur != null)
            {
                void C(string k, long v) => r.C[k] = v;
                C("threats", heur.Threats); C("yields", heur.Yields); C("refusals", heur.Refusals5); C("escalations", heur.Escalations); C("retaliations_chosen", heur.RetaliationsChosen);
                C("takes", heur.TakesTried); C("offers", heur.OffersMade); C("exchanges", heur.ExchangesDone); C("food_asked", heur.FoodAsked); C("shares_kin", heur.SharesToKin); C("shares_other", heur.SharesToOther);
                C("kin_fetches", heur.Wp4KinFetches); C("stand_bys", heur.Wp4StandBys); C("defends", heur.DefendsChosen + heur.KinDefendsChosen); C("blows_seen", heur.Wp4BlowsWitnessed); C("harm_defend_calls", heur.Wp4BullyDefends); C("harm_recorded", heur.Wp4HarmRecorded); C("resist_worked", heur.Wp4Checks); C("resist_failed", heur.Wp4CheckFails); C("deter_flees", heur.Wp4DeterFlees); C("exch_routes", heur.Wp4ExchangeRoutes); C("exch_no_give", heur.Wp4ExchangeNoGive); C("exch_no_holder", heur.Wp4ExchangeNoHolder); C("exch_dearer", heur.Wp4ExchangeDearer); C("reneged", heur.Wp4Reneged); C("kept_word", heur.Wp4KeptWord); C("reneged_on", heur.Wp4RenegedOn); C("seen_take_costs", heur.Wp4SeenTakeCosts); C("kin_returns", heur.Wp4KinReturns); C("defend_not_worth", heur.Wp4DefendNotWorth); C("witnessed", heur.Wp4ThreatsWitnessed); C("stand_set", heur.Wp4StandSet); C("stand_gone", heur.Wp4StandGone); C("stand_adjacent", heur.Wp4StandAdjacent); C("stand_not_worth", heur.Wp4StandNotWorth); C("ret_declined", heur.Wp4RetaliateDeclined);
            }
            return r;
        }

        private static double Gini(IEnumerable<double> xs)
        {
            var v = xs.OrderBy(x => x).ToArray(); int n = v.Length; double sum = v.Sum();
            if (n == 0 || sum <= 0) return 0;
            double acc = 0; for (int i = 0; i < n; i++) acc += (2.0 * (i + 1) - n - 1) * v[i];
            return acc / (n * sum);
        }

        private static void Print(System.IO.TextWriter o, string world, Out[] outs, int days, int nseeds)
        {
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            o.WriteLine("D30 WP4 social on the WP3 community world '" + world + "': " + days + " days, " + nseeds + " seeds per arm; social 0 = off, 1 = SocialWP4. Median (min-max) over seeds.");
            o.WriteLine("Assigned = personality values at the start; observed = label from acts (violent: >= 3 blows dealt; taker: any grab, or took from stores > gave + 5; giver: gave > got + 5; else self-reliant); inherited = born in the run.");
            foreach (int arm in outs.Select(x => x.Arm).Distinct().OrderBy(x => x))
            {
                var rs = outs.Where(x => x.Arm == arm).ToList();
                string M(Func<Out, double> f, string fmt = "0.#") { var vs = rs.Select(f).OrderBy(v => v).ToList(); double med = vs.Count % 2 == 1 ? vs[vs.Count / 2] : (vs[vs.Count / 2 - 1] + vs[vs.Count / 2]) / 2; return med.ToString(fmt, ci) + " (" + vs.Min().ToString(fmt, ci) + "-" + vs.Max().ToString(fmt, ci) + ")"; }
                long Cv(Out x, string k) => x.C.TryGetValue(k, out var v) ? v : 0;
                long Lv(Out x, string k) => x.Ledger != null && x.Ledger.TryGetValue(k, out var v) ? v : 0;
                o.WriteLine();
                o.WriteLine("social " + arm + ": deaths " + M(x => x.Deaths) + " (wound " + M(x => x.WoundDeaths) + "), births " + M(x => x.Births) + "; Gini nutrition " + M(x => x.GiniNutr, "0.00") + ", holdings " + M(x => x.GiniHeld, "0.00"));
                o.WriteLine("  acts: " + string.Join(", ", new[] { "threats", "yields", "refusals", "escalations", "retaliations_chosen", "takes", "offers", "exchanges", "food_asked", "shares_kin", "shares_other", "kin_fetches", "stand_bys", "witnessed", "stand_set", "stand_gone", "stand_adjacent", "stand_not_worth", "blows_seen", "harm_defend_calls", "defend_not_worth", "harm_recorded", "resist_worked", "resist_failed", "deter_flees", "exch_routes", "exch_no_give", "exch_no_holder", "exch_dearer", "reneged", "kept_word", "reneged_on", "kin_returns", "defends" }.Select(k => k + " " + M(x => Cv(x, k)))));
                o.WriteLine("  ledger units: " + string.Join(", ", new[] { "units direct kin", "units direct non-kin", "units store kin", "units store non-kin", "units ground kin", "units ground non-kin", "child fed units", "exchanges" }.Select(k => k + " " + M(x => Lv(x, k)))));
                o.WriteLine("  blows by assigned aggression (striker -> struck, summed over seeds): " + string.Join(", ", rs.SelectMany(x => x.StrikesByClass).GroupBy(kv => kv.Key).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => g.Key + " " + g.Sum(kv => kv.Value))));
                var fs = rs.SelectMany(x => x.People.Values).Where(p => !p.BornInRun).ToList();
                string Q(Func<P, int> f) { var v = fs.Select(f).OrderBy(x => x).ToList(); return v.Count == 0 ? "-" : v[v.Count / 10] + "/" + v[v.Count / 2] + "/" + v[v.Count * 9 / 10]; }
                o.WriteLine("  ASSIGNED personality of the people present at the start (p10/p50/p90 over seeds): aggression " + Q(p => p.Aggr) + ", risk aversion " + Q(p => p.Risk) + ", forgiveness " + Q(p => p.Forg) + ", reciprocity " + Q(p => p.Rec) + ", patience " + Q(p => p.Pat) + ", nurturing " + Q(p => p.Nur) + ", sociability " + Q(p => p.Soc));
                o.WriteLine("  by OBSERVED strategy alone (all seeds): n, alive share, nutrition, health, goods held at the end");
                foreach (var g in rs.SelectMany(x => x.People.Values).GroupBy(p => p.Observed).OrderBy(g => g.Key, StringComparer.Ordinal))
                {
                    var ps = g.ToList();
                    o.WriteLine("    {0,-12} n {1,4}  alive {2:0.00}  nutr {3,6:0}  hlth {4,5:0}  held {5,5:0.0}", g.Key, ps.Count, ps.Average(p => p.Alive ? 1.0 : 0.0), ps.Average(p => (double)p.Nutr), ps.Average(p => (double)p.Health), ps.Average(p => (double)p.Held));
                }
                o.WriteLine("  by ASSIGNED aggression class x INHERITED (founder / child at start / born in the run) x OBSERVED strategy:");
                o.WriteLine("    {0,-12} {1,-8} {2,-12} {3,5} {4,5} {5,7} {6,6} {7,6} {8,6} {9,6} {10,6} {11,6} {12,6}", "assigned", "inherit", "observed", "n", "alive", "nutr", "held", "hlth", "woundI", "strkO", "grabI", "gave", "got");
                var rows = rs.SelectMany(x => x.People.Values).GroupBy(p => (AClass(p.Aggr), p.BornInRun ? "born" : p.Child ? "child" : "founder", p.Observed)).OrderBy(g => g.Key.Item1, StringComparer.Ordinal).ThenBy(g => g.Key.Item2, StringComparer.Ordinal).ThenBy(g => g.Key.Item3, StringComparer.Ordinal);
                foreach (var g in rows)
                {
                    var ps = g.ToList();
                    double A(Func<P, double> f) => ps.Average(f);
                    o.WriteLine("    {0,-12} {1,-8} {2,-12} {3,5} {4,5} {5,7} {6,6} {7,6} {8,6} {9,6} {10,6} {11,6} {12,6}", g.Key.Item1, g.Key.Item2, g.Key.Item3, ps.Count,
                        A(p => p.Alive ? 1 : 0).ToString("0.00", ci), A(p => p.Nutr).ToString("0", ci), A(p => p.Held).ToString("0.0", ci), A(p => p.Health).ToString("0", ci),
                        A(p => p.WoundsIn).ToString("0.0", ci), A(p => p.StrikesOut).ToString("0.0", ci), A(p => p.GrabIn).ToString("0.0", ci), A(p => p.GaveUnits).ToString("0.0", ci), A(p => p.GotUnits).ToString("0.0", ci));
                }
            }
        }
    }
}
