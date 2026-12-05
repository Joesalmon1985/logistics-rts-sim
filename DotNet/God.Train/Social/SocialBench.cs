using System;
using System.Collections.Generic;
using System.Linq;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using God.Train.Heuristic;

namespace God.Train.Social
{
    /// <summary>
    /// D30 WP4: small, fast social benchmarks (<c>god-train social</c>). Each scenario is a wilderness world (one group, the run setup of
    /// <c>god-train heuristic</c>) with a FIXTURE applied at tick 0: who is armed, which people believe each other siblings, food in a
    /// store or in hands, hunger, and the assigned personality of each person (hawk / dove / retaliator values of the D18.7 arm, written
    /// over the seeded personality once every founder has a mind). Everything after that is the sim and the heuristic brain. Each
    /// scenario runs with the social option off and on (<c>HeuristicPolicy.SocialWP4</c>), several seeds. Observer only: nothing here
    /// writes sim state after the fixture.
    /// <para>Reported per role (the fixture's label: assigned personality, armed or not, kin group): survivors, nutrition eaten, busy ticks
    /// (labour: the body was in an action other than waiting or sleeping), nutrition per 100 busy ticks, units held at the end, health,
    /// blows received and dealt, goods received and given by hand-over (after a yield or in an exchange) and by grab (from a sleeper).
    /// Per run: the Gini of nutrition eaten and of holdings, births, deaths, and the brain's own counters (threats, yields, refusals,
    /// escalations, stand-bys, flees, exchanges, shares to kin and others). "Observed strategy" is what a person did, never its label.</para>
    /// </summary>
    public static class SocialBench
    {
        private static readonly (string name, int aggr, int risk, int forg, int rec)[] Arche =
        {
            ("hawk", 900, 100, 500, 300), ("dove", 100, 900, 900, 700), ("retaliator", 300, 500, 100, 900),
        };

        private sealed class Role { public string Label; public string Arche; public bool Armed; public int KinGroup; public int Hunger; public Ware Food = Ware.None; public int FoodN; public Ware Hold = Ware.None; public int HoldN; }

        private sealed class Scen
        {
            public string Key, What;
            public int Persons;
            public bool Scarce, Famine; // scarce: 2 units a forage place, 1 a day regrowth; famine: 1 forage place a hex, 1 unit, no regrowth
            public int StoreFood; // units of the store food placed in the store nearest the first person (0 none)
            public Func<int, Role> RoleOf; // by index among founders (id order)
        }

        /// <summary>The arms of an "armed" role: the stone axe (unified strike attack 2 against the empty hand 1). The Spear has no unified strike row.</summary>
        private const Ware ArmsWare = Ware.Axe;

        private static Role R(string label, string arche, bool armed = false, int kin = 0) => new Role { Label = label, Arche = arche, Armed = armed, KinGroup = kin };

        private static List<Scen> Scenarios() => new List<Scen>
        {
            new Scen { Key = "a", What = "dyad: armed hawk and unarmed dove, famine forage, one food store", Persons = 2, Scarce = true, Famine = true, StoreFood = 8,
                RoleOf = i => i == 0 ? R("strong hawk (armed)", "hawk", true) : R("weak dove", "dove") },
            new Scen { Key = "a2", What = "dyad: armed hawk and unarmed retaliator, famine forage, one food store", Persons = 2, Scarce = true, Famine = true, StoreFood = 8,
                RoleOf = i => i == 0 ? R("strong hawk (armed)", "hawk", true) : R("weak retaliator", "retaliator") },
            new Scen { Key = "b-plenty", What = "12 people, assigned thirds, infinite forage", Persons = 12, Scarce = false,
                RoleOf = i => R(Arche[i % 3].name, Arche[i % 3].name) },
            new Scen { Key = "b-scarce", What = "12 people, assigned thirds, scarce forage", Persons = 12, Scarce = true,
                RoleOf = i => R(Arche[i % 3].name, Arche[i % 3].name) },
            new Scen { Key = "b-famine", What = "12 people, assigned thirds, famine forage", Persons = 12, Scarce = true, Famine = true,
                RoleOf = i => R(Arche[i % 3].name, Arche[i % 3].name) },
            new Scen { Key = "c-nokin", What = "one armed hawk, five unarmed doves (unrelated), famine forage, food in hands", Persons = 6, Scarce = true, Famine = true,
                RoleOf = i => i == 0 ? Fed(R("exploiter (armed hawk)", "hawk", true), 1) : Fed(R("victim dove", "dove"), 3) },
            new Scen { Key = "c-kin", What = "as c-nokin, the five doves believe each other siblings", Persons = 6, Scarce = true, Famine = true,
                RoleOf = i => i == 0 ? Fed(R("exploiter (armed hawk)", "hawk", true), 1) : Fed(R("victim dove (kin)", "dove", false, 1), 3) },
            new Scen { Key = "c-kin-ret", What = "as c-kin, the five victims are retaliators", Persons = 6, Scarce = true, Famine = true,
                RoleOf = i => i == 0 ? Fed(R("exploiter (armed hawk)", "hawk", true), 1) : Fed(R("victim retaliator (kin)", "retaliator", false, 1), 3) },
            new Scen { Key = "c-hungry", What = "as c-nokin, but the exploiter starts hungry with no food", Persons = 6, Scarce = true, Famine = true,
                RoleOf = i => i == 0 ? Hungry(R("exploiter (armed hawk, hungry)", "hawk", true)) : Fed(R("victim dove", "dove"), 3) },
            new Scen { Key = "a3", What = "dyad: hungry armed hawk, unarmed dove holding 4 food, famine forage", Persons = 2, Scarce = true, Famine = true,
                RoleOf = i => i == 0 ? Hungry(R("strong hawk (armed, hungry)", "hawk", true)) : Fed(R("weak dove (holds food)", "dove"), 4) },
            new Scen { Key = "d", What = "kin and non-kin in need: 2 fed providers, 2 hungry siblings of provider 1, 2 hungry strangers", Persons = 6, Scarce = true, Famine = true,
                RoleOf = i => i == 0 ? Fed(R("provider (kin of 2,3)", "dove", false, 1), 6) : i == 1 ? Fed(R("provider (no kin)", "dove"), 6) : i < 4 ? Hungry(R("hungry kin", "dove", false, 1)) : Hungry(R("hungry stranger", "dove")) },
            new Scen { Key = "e", What = "complementary goods: one holds food and is fed, one holds logs and is hungry (famine forage)", Persons = 2, Scarce = true, Famine = true,
                RoleOf = i => i == 0 ? Fed(R("food holder", "retaliator"), 5) : Holds(Hungry(R("log holder (hungry)", "retaliator")), Ware.Log, 4) },
        };

        private static Role Fed(Role r, int n) { r.Food = Ware.Roots; r.FoodN = n; return r; }
        private static Role Hungry(Role r) { r.Hunger = 650; return r; }
        private static Role Holds(Role r, Ware w, int n) { r.Hold = w; r.HoldN = n; return r; }

        private sealed class PStat
        {
            public long Nutrition, Busy, Living, WoundsIn, StrikesOut, HandIn, HandOut, GrabIn, GrabOut;
            public int Held, Health; public bool Alive;
        }

        private sealed class RunOut
        {
            public string Scen; public long Seed; public int Social;
            public Dictionary<int, Role> Roles = new Dictionary<int, Role>();
            public Dictionary<int, PStat> P = new Dictionary<int, PStat>();
            public int Births, Deaths, WoundDeaths;
            public SortedDictionary<string, long> C = new SortedDictionary<string, long>(StringComparer.Ordinal);
            public double GiniNutrition, GiniHeld;
        }

        public static int Command(Dictionary<string, string> a, System.IO.TextWriter o, System.IO.TextWriter e)
        {
            if (a.ContainsKey("community")) return SocialCommunity.Command(a, o, e); // the WP3 community and settlement worlds
            var seeds = God.Train.Honesty.SeedPolicy.ParseSeeds(a.TryGetValue("seeds", out var sv) ? sv : "900001-900003");
            int days = a.TryGetValue("days", out var dv) ? int.Parse(dv) : 3;
            int workers = a.TryGetValue("workers", out var wv) ? int.Parse(wv) : 2;
            var only = a.TryGetValue("scen", out var scv) ? new HashSet<string>(scv.Split(',')) : null;
            var arms = (a.TryGetValue("arms", out var av) ? av : "0,1").Split(',').Select(int.Parse).ToArray();
            var scens = Scenarios().Where(x => only == null || only.Contains(x.Key)).ToList();
            var jobs = new List<(Scen sc, long seed, int social)>();
            foreach (var sc in scens) foreach (int arm in arms) foreach (var sd in seeds) jobs.Add((sc, sd, arm));
            var outs = new RunOut[jobs.Count];
            System.Threading.Tasks.Parallel.For(0, jobs.Count, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = workers }, j => outs[j] = Run(jobs[j].sc, jobs[j].seed, jobs[j].social, days));
            Print(o, scens, outs, days, seeds.Count());
            if (a.TryGetValue("json", out var jf)) System.IO.File.WriteAllText(jf, Newtonsoft.Json.JsonConvert.SerializeObject(outs, Newtonsoft.Json.Formatting.Indented));
            return 0;
        }

        private static RunOut Run(Scen sc, long seed, int social, int days)
        {
            var args = new Dictionary<string, string> { ["tribes"] = "1", ["persons"] = sc.Persons.ToString(), ["days"] = days.ToString(), ["social"] = (social == 2 ? 1 : social).ToString() }; // arm 2: SocialWP4 with the batch-1 retaliation rule (diagnostics)
            if (sc.Famine) { args["forage-stock"] = "1"; args["forage-regen"] = "0"; args["forage-places"] = "1"; } else if (sc.Scarce) { args["forage-stock"] = "2"; args["forage-regen"] = "1"; }
            var spec = RunSetup.FromArgs(args, seed, "heuristic");
            var sim = RunSetup.Build(spec);
            var s = sim.State;
            var heur = s.Unification.BrainRuntime.Policy as HeuristicPolicy;
            if (social == 2) heur.Wp4BatchOneRetaliation = true;
            var dbg = Environment.GetEnvironmentVariable("SOCIALDEBUG"); if (!string.IsNullOrEmpty(dbg)) heur.Trace = (id, line) => { if (line.Contains(dbg)) Console.Error.WriteLine(sc.Key + " " + seed + " s" + social + " " + id + " " + line); };
            var ids = s.Population.Npcs.Where(n => Bodies.IsLivingPerson(n) && s.Unification.PersonOf(n.Id) != null).Select(n => n.Id).OrderBy(x => x).ToList();
            var r = new RunOut { Scen = sc.Key, Seed = seed, Social = social };
            for (int i = 0; i < ids.Count; i++) r.Roles[ids[i]] = sc.RoleOf(i);
            // ---- fixture at tick 0 ----
            foreach (int id in ids)
            {
                var role = r.Roles[id]; var n = s.Population.Find(id);
                if (role.Armed) Goods.Produce(s, null, Holder.Carry(id), ArmsWare, 1, -1, 0, Owner.None, ProduceReason.Founder, id, 0);
                if (role.FoodN > 0) Goods.Produce(s, null, Holder.Carry(id), role.Food, role.FoodN, -1, 0, Owner.None, ProduceReason.Founder, id, 0);
                if (role.HoldN > 0) Goods.Produce(s, null, Holder.Carry(id), role.Hold, role.HoldN, -1, 0, Owner.None, ProduceReason.Founder, id, 0);
                if (role.Hunger > 0) Needs.Apply(s, n, NeedChannel.Hunger, role.Hunger);
            }
            foreach (int id in ids)
            {
                // kin beliefs (fixture): members of the same kin group > 0 believe each other full siblings
                int g = r.Roles[id].KinGroup; if (g == 0) continue;
                var mind = s.Population.Find(id).Mind; if (mind == null) continue;
                if (mind.Kin == null) mind.Kin = new KinMind();
                foreach (int o2 in ids)
                {
                    if (o2 == id || r.Roles[o2].KinGroup != g || mind.Kin.IndexOf(o2) >= 0) continue;
                    var b = new KinBelief { Other = o2, Role = KinRole.FullSibling, Confidence = 1000, Source = KinSource.Told, Tick = 0 };
                    int at = 0; while (at < mind.Kin.Beliefs.Count && mind.Kin.Beliefs[at].Other < o2) at++;
                    mind.Kin.Beliefs.Insert(at, b);
                }
            }
            if (sc.StoreFood > 0)
            {
                var first = s.Population.Find(ids[0]);
                God.Sim.Unified.Building best = null; int bd = int.MaxValue;
                foreach (var b in s.Unification.Buildings) { if (b.Storage == 0) continue; int d = s.Territory.Grid.Distance(first.Node, b.Node); if (d < bd) { bd = d; best = b; } }
                if (best != null) { Goods.Produce(s, null, Holder.Bin(best.Storage), Ware.Roots, sc.StoreFood, -1, 0, Owner.None, ProduceReason.Founder, 0, 0); r.C["fixture_store_distance"] = bd; }
                else r.C["fixture_no_store"] = 1;
            }
            foreach (int id in ids) r.P[id] = new PStat();
            var idset = new HashSet<int>(ids);
            bool personalitySet = false;
            var events = new List<SimEvent>();
            var pairs = new Dictionary<long, int>(); // blows per unordered pair of people (a quarrel's length)
            long end = (long)days * s.Setup.TicksPerDay;
            var book = InteractionBook.Default;
            for (long t = 0; t < end; t++)
            {
                sim.Step(1);
                if (!personalitySet && ids.All(id => heur.MindOf(id) != null))
                {
                    foreach (int id in ids)
                    {
                        var ar = Arche.First(x => x.name == r.Roles[id].Arche); var m = heur.MindOf(id);
                        m.P.Aggression = ar.aggr; m.P.RiskAversion = ar.risk; m.P.Forgiveness = ar.forg; m.P.Reciprocity = ar.rec;
                    }
                    personalitySet = true; r.C["fixture_personality_tick"] = s.Tick;
                }
                events.Clear(); sim.DrainInto(events);
                foreach (var ev in events)
                {
                    if (ev is Consumed c && c.Reason == ConsumeReason.Eaten && r.P.TryGetValue(c.Npc, out var pc))
                    {
                        pc.Nutrition += (long)c.Count * (book.OfWare(c.Ware)?.Nutrition ?? 0);
                        string ek = "eat_" + c.Ware; r.C[ek] = (r.C.TryGetValue(ek, out var ev0) ? ev0 : 0) + c.Count;
                    }
                    else if (ev is Struck st)
                    {
                        if (r.P.TryGetValue(st.Target, out var pt)) pt.WoundsIn++;
                        if (r.P.TryGetValue(st.Actor, out var pa)) pa.StrikesOut++;
                        long pk = Math.Min(st.Actor, st.Target) * 1000000L + Math.Max(st.Actor, st.Target); pairs[pk] = (pairs.TryGetValue(pk, out var pv) ? pv : 0) + 1;
                    }
                    else if (ev is ItemMoved im && im.FromKind == HolderKind.Carry && im.ToKind == HolderKind.Carry)
                    {
                        bool grab = im.Reason == MoveReason.Grab;
                        if (r.P.TryGetValue(im.ToId, out var pin)) { if (grab) pin.GrabIn += im.Count; else pin.HandIn += im.Count; }
                        if (r.P.TryGetValue(im.FromId, out var pout)) { if (grab) pout.GrabOut += im.Count; else pout.HandOut += im.Count; }
                    }
                    else if (ev is God.Sim.Population.Households.NpcBorn) r.Births++;
                }
                foreach (int id in ids)
                {
                    var n = s.Population.Find(id);
                    if (n == null || !n.Alive) continue;
                    var p = r.P[id]; p.Living++;
                    var u = s.Unification.PersonOf(id);
                    if (u != null && u.Busy && !n.Action.Asleep) p.Busy++;
                }
            }
            foreach (int id in ids)
            {
                var n = s.Population.Find(id); var p = r.P[id];
                p.Alive = n != null && n.Alive; p.Health = p.Alive ? n.HealthPermille : 0;
                p.Held = p.Alive && n.Carry != null ? n.Carry.Where(l => !l.Empty && l.Ware != ArmsWare).Sum(l => l.Count) : 0;
                if (!p.Alive) { r.Deaths++; if (n != null && n.DeathCause == DeathCause.Wound) r.WoundDeaths++; }
            }
            foreach (var pv2 in pairs.Values) { string b = pv2 == 1 ? "q_1" : pv2 <= 3 ? "q_2_3" : pv2 <= 9 ? "q_4_9" : pv2 <= 29 ? "q_10_29" : "q_30up"; r.C[b] = (r.C.TryGetValue(b, out var bv) ? bv : 0) + 1; }
            r.C["q_max"] = pairs.Count == 0 ? 0 : pairs.Values.Max(); r.C["q_pairs"] = pairs.Count;
            r.GiniNutrition = Gini(ids.Select(id => (double)r.P[id].Nutrition));
            r.GiniHeld = Gini(ids.Select(id => (double)r.P[id].Held));
            void C(string k, long v) => r.C[k] = v;
            C("threats", heur.Threats); C("yields", heur.Yields); C("refusals", heur.Refusals5); C("escalations", heur.Escalations); C("back_offs", heur.BackOffs);
            C("retaliations", heur.RetaliationsChosen); C("defends", heur.DefendsChosen + heur.KinDefendsChosen); C("takes", heur.TakesTried); C("retreats", heur.RetreatEpisodes);
            C("offers", heur.OffersMade); C("exchanges", heur.ExchangesDone); C("food_asked", heur.FoodAsked); C("shares_kin", heur.SharesToKin); C("shares_other", heur.SharesToOther);
            C("stand_bys", heur.Wp4StandBys); C("blows_seen", heur.Wp4BlowsWitnessed); C("harm_defend_calls", heur.Wp4BullyDefends); C("harm_recorded", heur.Wp4HarmRecorded); C("resist_worked", heur.Wp4Checks); C("resist_failed", heur.Wp4CheckFails); C("deter_flees", heur.Wp4DeterFlees); C("exch_routes", heur.Wp4ExchangeRoutes); C("exch_no_give", heur.Wp4ExchangeNoGive); C("exch_no_holder", heur.Wp4ExchangeNoHolder); C("exch_dearer", heur.Wp4ExchangeDearer); C("reneged", heur.Wp4Reneged); C("kept_word", heur.Wp4KeptWord); C("reneged_on", heur.Wp4RenegedOn); C("seen_take_costs", heur.Wp4SeenTakeCosts); C("kin_returns", heur.Wp4KinReturns); C("defend_not_worth", heur.Wp4DefendNotWorth); C("stand_set", heur.Wp4StandSet); C("stand_gone", heur.Wp4StandGone); C("stand_adjacent", heur.Wp4StandAdjacent); C("stand_not_worth", heur.Wp4StandNotWorth); C("flees", heur.Wp4Flees); C("witnessed", heur.Wp4ThreatsWitnessed); C("yield_grudges", heur.Wp4YieldGrudges); C("dem_near", heur.Wp4DemandNear); C("dem_wanted", heur.Wp4DemandWanted); C("dem_positive", heur.Wp4DemandPositive); C("ret_declined", heur.Wp4RetaliateDeclined); C("kin_fetches", heur.Wp4KinFetches);
            for (int i = 0; i < HeuristicPolicy.TradeAuditNames.Length; i++) if (heur.TradeAudit[i] > 0) C("trade_" + HeuristicPolicy.TradeAuditNames[i], heur.TradeAudit[i]);
            return r;
        }

        private static double Gini(IEnumerable<double> xs)
        {
            var v = xs.OrderBy(x => x).ToArray(); int n = v.Length; double sum = v.Sum();
            if (n == 0 || sum <= 0) return 0;
            double acc = 0; for (int i = 0; i < n; i++) acc += (2.0 * (i + 1) - n - 1) * v[i];
            return acc / (n * sum);
        }

        private static long Sum(List<RunOut> rs, string k) => rs.Sum(x => x.C.TryGetValue(k, out var v) ? v : 0);

        private static readonly string[] Shown = { "threats", "yields", "refusals", "escalations", "retaliations", "defends", "stand_bys", "blows_seen", "harm_defend_calls", "defend_not_worth", "harm_recorded", "resist_worked", "resist_failed", "deter_flees", "exch_routes", "exch_no_give", "exch_no_holder", "exch_dearer", "reneged", "kept_word", "reneged_on", "kin_returns", "flees", "takes", "exchanges", "shares_kin", "shares_other", "kin_fetches", "food_asked", "offers" };

        private static void Print(System.IO.TextWriter o, List<Scen> scens, RunOut[] outs, int days, int nseeds)
        {
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            o.WriteLine("D30 WP4 social benchmarks: " + days + " days, " + nseeds + " seeds per arm; social 0 = SocialWP4 off (dc439fc behaviour), 1 = on. Per run: median (min-max) over seeds. Hand-written heuristic: assigned personality (label) vs what happened.");
            foreach (var sc in scens)
            {
                o.WriteLine();
                o.WriteLine("[" + sc.Key + "] " + sc.What);
                foreach (int arm in outs.Where(x => x.Scen == sc.Key).Select(x => x.Social).Distinct().OrderBy(x => x))
                {
                    var rs = outs.Where(x => x.Scen == sc.Key && x.Social == arm).ToList();
                    string Range(Func<RunOut, double> f, string fmt) { var vs = rs.Select(f).OrderBy(v => v).ToList(); double med = vs.Count % 2 == 1 ? vs[vs.Count / 2] : (vs[vs.Count / 2 - 1] + vs[vs.Count / 2]) / 2; return med.ToString(fmt, ci) + " (" + vs.Min().ToString(fmt, ci) + "-" + vs.Max().ToString(fmt, ci) + ")"; }
                    o.WriteLine("  social " + arm + ": " + string.Join(", ", Shown.Select(k => k + " " + Range(x => x.C.TryGetValue(k, out var v) ? v : 0, "0.#")))
                        + "; deaths " + Range(x => x.Deaths, "0.#") + " (wound " + Range(x => x.WoundDeaths, "0.#") + "), births " + Range(x => x.Births, "0.#")
                        + "; Gini nutrition " + Range(x => x.GiniNutrition, "0.00") + ", holdings " + Range(x => x.GiniHeld, "0.00"));
                    o.WriteLine("    quarrels (pairs by blows exchanged, summed over seeds): 1: " + Sum(rs, "q_1") + ", 2-3: " + Sum(rs, "q_2_3") + ", 4-9: " + Sum(rs, "q_4_9") + ", 10-29: " + Sum(rs, "q_10_29") + ", 30+: " + Sum(rs, "q_30up") + "; longest " + Range(x => x.C.TryGetValue("q_max", out var v) ? v : 0, "0") + "; retaliations declined " + Range(x => x.C.TryGetValue("ret_declined", out var v) ? v : 0, "0"));
                    o.WriteLine("    {0,-26} {1,5} {2,7} {3,8} {4,7} {5,7} {6,6} {7,6} {8,6} {9,6} {10,6} {11,6}", "role (per person, mean over seeds)", "alive", "nutr", "busy", "n/100b", "held", "hlth", "woundI", "strkO", "handI", "handO", "grabI/O");
                    foreach (var lab in rs.SelectMany(x => x.Roles.Values.Select(v => v.Label)).Distinct())
                    {
                        var ps = rs.SelectMany(x => x.Roles.Where(kv => kv.Value.Label == lab).Select(kv => x.P[kv.Key])).ToList();
                        double A(Func<PStat, double> f) => ps.Count > 0 ? ps.Average(f) : 0;
                        double nb = ps.Sum(p => p.Busy) > 0 ? 100.0 * ps.Sum(p => p.Nutrition) / ps.Sum(p => p.Busy) : 0;
                        o.WriteLine("    {0,-26} {1,5} {2,7} {3,8} {4,7} {5,7} {6,6} {7,6} {8,6} {9,6} {10,6} {11,6}", lab.Length > 26 ? lab.Substring(0, 26) : lab,
                            A(p => p.Alive ? 1 : 0).ToString("0.00", ci), A(p => p.Nutrition).ToString("0", ci), A(p => p.Busy).ToString("0", ci), nb.ToString("0.0", ci), A(p => p.Held).ToString("0.0", ci),
                            A(p => p.Health).ToString("0", ci), A(p => p.WoundsIn).ToString("0.0", ci), A(p => p.StrikesOut).ToString("0.0", ci), A(p => p.HandIn).ToString("0.0", ci), A(p => p.HandOut).ToString("0.0", ci),
                            A(p => p.GrabIn).ToString("0.0", ci) + "/" + A(p => p.GrabOut).ToString("0.0", ci));
                    }
                }
            }
        }
    }
}
