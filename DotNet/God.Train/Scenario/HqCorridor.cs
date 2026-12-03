using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using God.Sim;
using God.Sim.Unified;

namespace God.Train.Scenario
{
    /// <summary>
    /// D23 / D25 WP2.3 / D26.5 corridor-access report: <c>god-train hq-geometry --d23 [--seeds 900001-900020] [--workers N] [--json f]</c>.
    /// Read-only on a throwaway state built like <see cref="HqGeometry"/> (the wilderness start: 6 primitive tribes, one completed HQ
    /// each, nothing stepped). Per start HQ (faction) it measures, with the real sim rules (<see cref="Sites.SiteStatus"/>,
    /// <see cref="RoadRules.RoadStatus"/>, <see cref="HqRules.InArea"/>, <see cref="CollectionGate"/>'s need of a collector within its
    /// CollectRadius of the raw node):
    /// <list type="bullet">
    /// <item>legal first road edges from the start corner;</item>
    /// <item>for each stage (S0 start r=6; R1 one completed own road, every legal edge; R2 two roads, every legal path; R3 three roads;
    /// H2 a second completed HQ on a road-connected distance-2 vertex; C a city at the start, r=10, no roads) which raw types are
    /// <b>accessible</b>: a legal collector site for that ware inside the faction's area within the collector's CollectRadius of one of
    /// its raw nodes (raw collection needs a collector there, so this is the physical access rule);</item>
    /// <item>for a type not accessible after 2 roads, the cause: a raw node within reach of the area but every collector site refused
    /// (<c>blocked</c>), or no raw node within reach (<c>none</c>);</item>
    /// <item>self-sufficient expansion: Log and Clay accessible at S0 (the first road) and, on one 2-road path that ends on a connectable HQ
    /// vertex, Log, Clay, Sheep and Hay all accessible (the HQ);</item>
    /// <item>the lattice distance from the HQ node to the nearest raw node of each type, and whether another faction's start area has the
    /// type (an exchange or cooperation route).</item>
    /// </list>
    /// Roads and the second HQ are put down on the throwaway state and removed again; nothing is stepped. Deterministic: ascending ids.
    /// </summary>
    public static class HqCorridor
    {
        public static readonly Ware[] Types = { Ware.Log, Ware.Clay, Ware.Sheep, Ware.Hay, Ware.Stone, Ware.Fish };
        public static readonly Ware[] HqMats = { Ware.Log, Ware.Clay, Ware.Sheep, Ware.Hay };
        static readonly string[] Stages = { "S0", "R1", "R2", "R3", "H2", "C" };

        public static string Letter(Ware w) => w == Ware.Log ? "L" : w == Ware.Clay ? "C" : w == Ware.Sheep ? "S" : w == Ware.Hay ? "H" : w == Ware.Stone ? "O" : w == Ware.Fish ? "F" : "?";
        static string Set(IEnumerable<Ware> ws) { var s = string.Concat(Types.Where(ws.Contains).Select(Letter)); return s.Length == 0 ? "-" : s; }

        /// <summary>Per ware: 2 a legal collector site in the area within reach of a raw node; 1 a raw node within reach of the area but
        /// every site refused; 0 no raw node within reach.</summary>
        public static Dictionary<Ware, int> Access(GodState s, int faction, int centre, int bound, HashSet<int> exclude = null, Dictionary<string, int> why = null)
        {
            var u = s.Unification; var g = s.Territory.Grid;
            var res = new Dictionary<Ware, int>();
            foreach (var w in Types) res[w] = 0;
            foreach (var r in u.RawNodes.Where(World.IsPrimary).OrderBy(r => r.Id)) // P2-1: primary (Catan) raw nodes only
            {
                var w = (Ware)r.Ware;
                if (!res.ContainsKey(w) || res[w] == 2) continue;
                if (g.Distance(centre, r.Node) > bound) continue;
                var def = World.CollectorOf(w);
                if (def == null) continue;
                int cr = def.Levels[0].CollectRadius;
                foreach (int n in g.CircleNodes(r.Node, cr + 1).OrderBy(n => n))
                {
                    if (g.Distance(n, r.Node) > cr || !g.IsLand(n)) continue;
                    if (!HqRules.InArea(s, faction, n)) continue;
                    if (res[w] < 1) res[w] = 1;
                    if (exclude != null && exclude.Contains(n)) continue;
                    var ss = Sites.SiteStatus(s, def.CatId, n, faction);
                    if (ss == MotorStatus.Accepted) { res[w] = 2; break; }
                    if (why != null) { string k = Letter(w) + ":" + (ss == MotorStatus.Occupied && s.Unification.Index.Any(s, n, SpatialKind.WaterPoint) ? "WaterPoint" : ss == MotorStatus.Occupied && s.Unification.Index.Any(s, n, SpatialKind.RawNode | SpatialKind.ForagePlace) ? "RawOrForage" : ss.ToString()); why[k] = why.TryGetValue(k, out var q) ? q + 1 : 1; }
                }
            }
            return res;
        }

        static Road Lay(GodState s, int faction, int edge)
        {
            var r = TerritoryRules.AddEdgeRoad(s, (Faction)faction, RoadRules.EdgeNodes(s, edge), null);
            s.Unification.Index.Reset();
            return r;
        }

        static void Unlay(GodState s, Road r)
        {
            var t = s.Territory;
            t.Roads.Remove(r);
            for (int k = 1; k < r.Nodes.Length - 1; k++) if (t.NodeRoad[r.Nodes[k]] == r.Id) t.NodeRoad[r.Nodes[k]] = 0;
            s.Unification.Index.Reset();
        }

        static bool RoadOk(GodState s, int faction, int edge) => edge >= 0 && RoadRules.RoadStatus(s, faction, RoadRules.Midpoint(s, edge)) == MotorStatus.Accepted;

        static void Merge(Dictionary<Ware, int> into, Dictionary<Ware, int> a) { foreach (var w in Types) if (a[w] > into[w]) into[w] = a[w]; }
        static Dictionary<Ware, int> Zero() { var d = new Dictionary<Ware, int>(); foreach (var w in Types) d[w] = 0; return d; }
        static HashSet<Ware> Ok(Dictionary<Ware, int> d) => new HashSet<Ware>(Types.Where(w => d[w] == 2));

        /// <summary>One start HQ's report.</summary>
        static Dictionary<string, object> Faction(GodState s, Hq hq, Dictionary<int, HashSet<Ware>> s0All)
        {
            int f = (int)hq.Faction, c = hq.Corner;
            var topo = s.Board.Topology; var g = s.Territory.Grid; var u = s.Unification;
            const int Bound = 60; // lattice steps from the start HQ node: beyond any 3-road corridor or r=10 circle
            var d = new Dictionary<string, object> { ["faction"] = f, ["corner"] = c };
            var kinds = u.HexKinds;
            d["own_hexes"] = Set(topo.VertexHexes(c).Where(h => h < kinds.Length).Select(h => HexTypes.RawOf(kinds[h])));
            var st = new Dictionary<string, Dictionary<Ware, int>>();
            var why = new Dictionary<string, int>();
            st["S0"] = Access(s, f, hq.Node, Bound, null, why);
            d["s0_refused_sites"] = string.Join(" ", why.OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => kv.Key + "=" + kv.Value));
            var firstEdges = topo.CornerHexEdges(c).OrderBy(e => e).ToList();
            var legal1 = firstEdges.Where(e => RoadOk(s, f, e)).ToList();
            d["road_edges"] = firstEdges.Count; d["road_edges_legal"] = legal1.Count;
            d["road_edges_refused"] = string.Join(",", firstEdges.Where(e => !legal1.Contains(e)).Select(e => !RoadRules.LandEdge(s, e) ? "sea" : RoadRules.RoadStatus(s, f, RoadRules.Midpoint(s, e)).ToString()));
            st["R1"] = Zero(); st["R2"] = Zero(); st["R3"] = Zero(); st["H2"] = Zero();
            int paths2 = 0, hqVertices = 0; bool self = false, four = false; string selfPath = "";
            var hqMatSets = new List<string>();
            var s0ok = Ok(st["S0"]);
            bool road1Self = s0ok.Contains(Ware.Log) && s0ok.Contains(Ware.Clay);
            foreach (int e1 in legal1)
            {
                var r1 = Lay(s, f, e1);
                Merge(st["R1"], Access(s, f, hq.Node, Bound));
                int m = topo.HexEdgeCornerA(e1) == c ? topo.HexEdgeCornerB(e1) : topo.HexEdgeCornerA(e1);
                foreach (int e2 in topo.CornerHexEdges(m).OrderBy(e => e))
                {
                    if (e2 == e1 || !RoadOk(s, f, e2)) continue;
                    var r2 = Lay(s, f, e2); paths2++;
                    var a2 = Access(s, f, hq.Node, Bound);
                    Merge(st["R2"], a2);
                    int p = topo.HexEdgeCornerA(e2) == m ? topo.HexEdgeCornerB(e2) : topo.HexEdgeCornerA(e2);
                    int pn = g.CornerNode(p);
                    if (pn >= 0 && topo.CornerDistance(c, p) == 2 && Sites.SiteStatus(s, HqRules.HallDesign, pn, f) == MotorStatus.Accepted)
                    {
                        hqVertices++;
                        var ok2 = Ok(a2);
                        hqMatSets.Add(Set(ok2.Where(HqMats.Contains)));
                        if (HqMats.All(ok2.Contains)) four = true;
                        if (road1Self && HqMats.All(ok2.Contains) && !self) { self = true; selfPath = c + ">" + m + ">" + p; }
                        // the second HQ completed on p (its hall node and neighbours kept free for the hall)
                        var h2 = TerritoryRules.AddHqNoFlag(s, (Faction)f, p, null, false);
                        u.Index.Reset();
                        var zone = new HashSet<int> { pn }; for (int k = 0; k < 6; k++) { int q = g.Neighbour(pn, k); if (q >= 0) zone.Add(q); }
                        Merge(st["H2"], Access(s, f, hq.Node, Bound, zone));
                        TerritoryRules.RemoveHq(s, h2.Id);
                        u.Index.Reset();
                    }
                    foreach (int e3 in topo.CornerHexEdges(p).OrderBy(e => e))
                    {
                        if (e3 == e2 || !RoadOk(s, f, e3)) continue;
                        var r3 = Lay(s, f, e3);
                        Merge(st["R3"], Access(s, f, hq.Node, Bound));
                        Unlay(s, r3);
                    }
                    Unlay(s, r2);
                }
                Unlay(s, r1);
            }
            // cumulative stages (a later stage includes the earlier ones)
            Merge(st["R1"], st["S0"]); Merge(st["R2"], st["R1"]); Merge(st["R3"], st["R2"]); Merge(st["H2"], st["R2"]);
            bool wasCity = hq.Citadel; hq.Citadel = true;
            st["C"] = Access(s, f, hq.Node, Bound);
            hq.Citadel = wasCity;
            foreach (var k in Stages) d[k] = Set(Ok(st[k]));
            d["paths2"] = paths2; d["hq_vertices"] = hqVertices; d["hq_mats_per_vertex"] = string.Join(" ", hqMatSets);
            d["road1_self"] = road1Self; d["hq_self"] = self; d["hq_four"] = four; d["hq_self_path"] = selfPath;
            // the first stage at which each type is accessible
            foreach (var w in Types) d["first_" + Letter(w)] = Stages.FirstOrDefault(k => st[k][w] == 2) ?? "-";
            // the cause for a type not accessible after 2 roads
            foreach (var w in Types) d["cause_" + Letter(w)] = st["R2"][w] == 2 ? "" : st["R2"][w] == 1 ? "blocked" : "none";
            // nearest raw node of each type (lattice steps from the HQ node)
            foreach (var w in Types) { var rs = u.RawNodes.Where(r => r.Kind == 0 && r.Ware == (short)w).ToList(); d["near_" + Letter(w)] = rs.Count == 0 ? -1 : rs.Min(r => g.Distance(hq.Node, r.Node)); }
            // another faction's start area has the type (exchange / cooperation)
            foreach (var w in HqMats) d["foreign_" + Letter(w)] = s0All.Where(kv => kv.Key != f).Any(kv => kv.Value.Contains(w));
            return d;
        }

        public static Dictionary<string, object> Seed(long seed)
        {
            var sc = new ScenarioSpec { Dev = 0, Prim = 6 };
            ScenarioCheck.Build(seed, sc, 12, out var s);
            if (!HqRules.On(s)) throw new InvalidOperationException("HqMode 0");
            var starts = s.Territory.Hqs.Where(h => !h.Site).OrderBy(h => (int)h.Faction).ThenBy(h => h.Id).ToList();
            var s0All = new Dictionary<int, HashSet<Ware>>();
            foreach (var h in starts) s0All[(int)h.Faction] = Ok(Access(s, (int)h.Faction, h.Node, 60));
            var rows = starts.Select(h => Faction(s, h, s0All)).ToList();
            return new Dictionary<string, object> { ["seed"] = seed, ["factions"] = rows };
        }

        public static int Command(Dictionary<string, string> a, System.IO.TextWriter o, System.IO.TextWriter e)
        {
            var seeds = God.Train.Honesty.SeedPolicy.ParseSeeds(a.TryGetValue("seeds", out var sv) ? sv : "900001-900020");
            int workers = a.TryGetValue("workers", out var wv) ? int.Parse(wv) : 4;
            var rows = new Dictionary<string, object>[seeds.Length];
            var sw = System.Diagnostics.Stopwatch.StartNew();
            Parallel.For(0, seeds.Length, new ParallelOptions { MaxDegreeOfParallelism = workers }, i => rows[i] = Seed(seeds[i]));
            o.WriteLine("D23 corridor access (hq-geometry --d23): " + seeds.Length + " seeds, wilderness 6-faction start (primitive, 12 per tribe)");
            o.WriteLine("types: L Log, C Clay, S Sheep, H Hay, O Stone, F Fish. Accessible = a legal collector site in the area within reach of a raw node.");
            o.WriteLine("stages: S0 start r6 | R1 +1 road | R2 +2 roads | R3 +3 roads | H2 +2nd HQ at a connected vertex | C start as city r10");
            o.WriteLine("seed     f own  edges  S0     R1     R2     R3     H2     C      road1 hqV hq-self  first(L,C,S,H,O)  cause@R2(L,C,S,H)  nearest(L,C,S,H,O)");
            var all = new List<Dictionary<string, object>>();
            foreach (var row in rows)
                foreach (var d in (List<Dictionary<string, object>>)row["factions"])
                {
                    all.Add(d);
                    string P(string k) => (d[k]?.ToString() ?? "").PadRight(7);
                    o.WriteLine(row["seed"] + "  " + d["faction"] + " " + d["own_hexes"].ToString().PadRight(4) + " " + (d["road_edges_legal"] + "/" + d["road_edges"]).PadRight(6) + " "
                        + P("S0") + P("R1") + P("R2") + P("R3") + P("H2") + P("C")
                        + ((bool)d["road1_self"] ? "yes   " : "no    ") + d["hq_vertices"].ToString().PadRight(4) + ((bool)d["hq_self"] ? "yes      " : "no       ")
                        + string.Join(",", new[] { "L", "C", "S", "H", "O" }.Select(k => d["first_" + k])).PadRight(18)
                        + string.Join(",", new[] { "L", "C", "S", "H" }.Select(k => d["cause_" + k] is string sx && sx.Length > 0 ? sx : "ok")).PadRight(19)
                        + string.Join(",", new[] { "L", "C", "S", "H", "O" }.Select(k => d["near_" + k])));
                }
            int n = all.Count;
            string Pct(int k) => k + "/" + n + " (" + (100.0 * k / Math.Max(1, n)).ToString("0", CultureInfo.InvariantCulture) + "%)";
            o.WriteLine("---- summary over " + n + " start HQs ----");
            o.WriteLine("no legal first road edge: " + Pct(all.Count(d => (int)d["road_edges_legal"] == 0)) + "; mean legal edges " + all.Average(d => (int)d["road_edges_legal"]).ToString("0.00", CultureInfo.InvariantCulture));
            o.WriteLine("no connectable HQ vertex after 2 roads: " + Pct(all.Count(d => (int)d["hq_vertices"] == 0)));
            foreach (var st in Stages)
                o.WriteLine(st.PadRight(3) + " accessible: " + string.Join("  ", Types.Select(w => Letter(w) + " " + all.Count(d => d[st].ToString().Contains(Letter(w))))) + "   all four HQ materials " + all.Count(d => HqMats.All(w => d[st].ToString().Contains(Letter(w)))) + "/" + n + "   road (L+C) " + all.Count(d => d[st].ToString().Contains("L") && d[st].ToString().Contains("C")) + "/" + n);
            o.WriteLine("first road from own access (L and C at S0): " + Pct(all.Count(d => (bool)d["road1_self"])));
            o.WriteLine("a 2-road path to a connectable vertex with L,C,S,H all accessible on it (road materials aside): " + Pct(all.Count(d => (bool)d["hq_four"])));
            o.WriteLine("self-sufficient second HQ (L,C at S0 and L,C,S,H on one 2-road path to a connectable vertex): " + Pct(all.Count(d => (bool)d["hq_self"])));
            o.WriteLine("city materials (H and O) accessible at S0: " + Pct(all.Count(d => d["S0"].ToString().Contains("H") && d["S0"].ToString().Contains("O"))) + ", within 2 roads: " + Pct(all.Count(d => d["R2"].ToString().Contains("H") && d["R2"].ToString().Contains("O"))));
            foreach (var w in HqMats)
            {
                string L = Letter(w);
                o.WriteLine("  " + w.ToString().PadRight(6) + " missing after 2 roads: " + Pct(all.Count(d => (string)d["cause_" + L] != "")) + " (blocked " + all.Count(d => (string)d["cause_" + L] == "blocked") + ", no raw in reach " + all.Count(d => (string)d["cause_" + L] == "none") + "); of those, in another faction's start area " + all.Count(d => (string)d["cause_" + L] != "" && (bool)d["foreign_" + L]) + "; nearest raw median " + Med(all.Select(d => (int)d["near_" + L])));
            }
            var tally = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (var d in all) foreach (var part in ((string)d["s0_refused_sites"]).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) { var kv = part.Split('='); tally[kv[0]] = (tally.TryGetValue(kv[0], out var q) ? q : 0) + int.Parse(kv[1]); }
            o.WriteLine("refused in-area collector candidate nodes at S0 (type:status=nodes): " + string.Join(" ", tally.Select(kv => kv.Key + "=" + kv.Value)));
            o.WriteLine("  " + sw.Elapsed.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture) + " s");
            if (a.TryGetValue("json", out var jf))
                System.IO.File.WriteAllText(jf, Newtonsoft.Json.JsonConvert.SerializeObject(new Dictionary<string, object> { ["rows"] = rows }, Newtonsoft.Json.Formatting.Indented));
            return 0;
        }

        static string Med(IEnumerable<int> v) { var l = v.Where(x => x >= 0).OrderBy(x => x).ToList(); return l.Count == 0 ? "-" : l[l.Count / 2].ToString(CultureInfo.InvariantCulture); }
    }
}
