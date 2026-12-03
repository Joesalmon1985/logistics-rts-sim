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
    /// D20 geometry experiment: <c>god-train hq-geometry --seeds 900001-900020 --radii 6,8,10,12 [--workers N] [--json f]</c>
    /// (with <c>--d23</c>: the corridor-access report, <see cref="HqCorridor"/>).
    /// Read-only: builds the state like scenario-check (6 primitive tribes, nothing stepped) and measures, per seed and development
    /// radius r, where a settlement HQ may stand (D20.2: exactly 3 hexes meet, 1-3 land), how many fit under the distance rule,
    /// the room, water and extractor sites inside the circle of radius r (NodeGrid InCircle formula di^2+di*dj+dj^2 &lt;= r^2),
    /// the overlap of neighbouring areas, a dev:6 layout (30 HQs, CornerSearch.Choose) and the 6 primitive start HQs.
    /// Extractor site = Coast/Terrain rule (World.RuleFits) + occupancy (Sites.SiteStatus: nothing on the node, no building or site adjacent),
    /// inside the circle and within the collector's CollectRadius of a raw node of that hex. The HQ's own corner node and its six
    /// neighbours are reserved for the HQ building. Deterministic: sorted enumeration, no draws.
    /// </summary>
    public static class HqGeometry
    {
        sealed class Grp { public List<int> Hexes = new List<int>(); public Ware Ware; public bool Sea; }

        /// <summary>Everything one seed needs, built once.</summary>
        sealed class Ctx
        {
            public GodState S; public NodeGrid G; public BoardTopology T; public UnifiedState U;
            public int[] Col; public Dictionary<int, List<int>> RawByHex = new Dictionary<int, List<int>>();
            public List<int> Corners = new List<int>(); // topologically legal vertices (3 hexes, 1-3 land)
            public Dictionary<int, int> Type = new Dictionary<int, int>(); // corner -> land hex count
            public List<int> Free = new List<int>();   // legal vertices whose corner node is free apart from a (clearable) water point
            public List<int> Relaxed = new List<int>(); // legal vertices with a land corner node (raw/forage/water on it would be cleared)
            public List<int> FreeStrict = new List<int>(); // ... and with no water point on it either
            public Dictionary<(int, int), List<int>> AreaCache = new Dictionary<(int, int), List<int>>();
            public HashSet<int> StartCorners = new HashSet<int>();
        }

        static bool InCircle(NodeGrid g, int c, int n, int r)
        {
            int di = g.I(n) - g.I(c), dj = g.J(n) - g.J(c);
            return di * di + di * dj + dj * dj <= r * r;
        }

        /// <summary>Land nodes inside the circle of radius r around the corner node, by squared distance then id.</summary>
        static List<int> Area(Ctx x, int centre, int r)
        {
            if (x.AreaCache.TryGetValue((centre, r), out var hit)) return hit;
            var g = x.G; var l = new List<(int d, int n)>();
            int ci = g.I(centre), cj = g.J(centre);
            for (int di = -r; di <= r; di++)
                for (int dj = -r; dj <= r; dj++)
                {
                    int d2 = di * di + di * dj + dj * dj;
                    if (d2 > r * r) continue;
                    int n = g.Id(ci + di, cj + dj);
                    if (n < 0 || !g.IsLand(n)) continue;
                    l.Add((d2, n));
                }
            l.Sort((a, b) => a.d != b.d ? a.d.CompareTo(b.d) : a.n.CompareTo(b.n));
            var res = l.Select(t => t.n).ToList();
            x.AreaCache[(centre, r)] = res;
            return res;
        }

        static int CircleNodeCount(NodeGrid g, int centre, int r)
        {
            int ci = g.I(centre), cj = g.J(centre), k = 0;
            for (int di = -r; di <= r; di++)
                for (int dj = -r; dj <= r; dj++)
                    if (di * di + di * dj + dj * dj <= r * r && g.Id(ci + di, cj + dj) >= 0) k++;
            return k;
        }

        /// <summary>Node and its six neighbours: reserved for the HQ building.</summary>
        static HashSet<int> Zone(Ctx x, int cornerNode)
        {
            var z = new HashSet<int> { cornerNode };
            for (int d = 0; d < 6; d++) { int n = x.G.Neighbour(cornerNode, d); if (n >= 0) z.Add(n); }
            return z;
        }

        static bool Occ(Ctx x, int node, bool ignoreWater) => x.G.IsLand(node) && x.U.Index.Walkable(x.S, node) && CornerSearch.Free(x.S, node, ignoreWater);

        static Ctx Make(long seed)
        {
            var sc = new ScenarioSpec { Dev = 0, Prim = 6 };
            ScenarioCheck.Build(seed, sc, 12, out var s);
            var x = new Ctx { S = s, G = s.Territory.Grid, T = s.Board.Topology, U = s.Unification };
            x.Col = CornerSearch.Colours(x.T);
            foreach (var r in x.U.RawNodes.Where(World.IsPrimary).OrderBy(r => r.Id)) { if (!x.RawByHex.TryGetValue(r.Hex, out var l)) x.RawByHex[r.Hex] = l = new List<int>(); l.Add(r.Node); } // P2-1: primary nodes only
            foreach (var h in s.Territory.Hqs) x.StartCorners.Add(h.Corner);
            foreach (int c in x.T.Corners)
            {
                var hx = x.T.VertexHexes(c);
                if (hx.Count != 3) continue;
                int land = hx.Count(h => x.U.HexKinds[h] != HexType.Sea);
                if (land < 1) continue;
                x.Corners.Add(c); x.Type[c] = land;
            }
            x.Corners.Sort();
            foreach (int c in x.Corners) { int n = x.G.CornerNode(c); if (n >= 0 && x.G.IsLand(n)) x.Relaxed.Add(c); if (n >= 0 && x.G.IsLand(n) && CornerSearch.Free(x.S, n, true)) { x.Free.Add(c); if (CornerSearch.Free(x.S, n)) x.FreeStrict.Add(c); } }
            return x;
        }

        /// <summary>Adjoining productive groups: each land hex with raw nodes, and the sea hexes with raw nodes once (fish).</summary>
        static List<Grp> Groups(Ctx x, int corner)
        {
            var res = new List<Grp>(); Grp sea = null;
            foreach (int h in x.T.VertexHexes(corner).OrderBy(h => h))
            {
                var t = x.U.HexKinds[h]; var w = HexTypes.RawOf(t);
                if (w == Ware.None || !x.RawByHex.ContainsKey(h)) continue;
                if (t == HexType.Sea) { if (sea == null) { sea = new Grp { Ware = w, Sea = true }; res.Add(sea); } sea.Hexes.Add(h); }
                else res.Add(new Grp { Hexes = new List<int> { h }, Ware = w });
            }
            return res;
        }

        static bool NearTaken(NodeGrid g, int n, HashSet<int> taken)
        {
            if (taken == null) return false;
            if (taken.Contains(n)) return true;
            for (int d = 0; d < 6; d++) { int m = g.Neighbour(n, d); if (m >= 0 && taken.Contains(m)) return true; }
            return false;
        }

        /// <summary>Legal extractor sites of a group inside the circle (sorted by distance to the corner node), excluding <paramref name="taken"/> and its neighbours.</summary>
        static List<int> Sites(Ctx x, int corner, int r, Grp gp, bool ignoreWater, HashSet<int> zone, HashSet<int> taken)
        {
            var def = World.CollectorOf(gp.Ware); var res = new List<int>();
            if (def == null) return res;
            int cr = def.Levels[0].CollectRadius; var g = x.G;
            var raws = gp.Hexes.SelectMany(h => x.RawByHex[h]).ToList();
            foreach (int n in Area(x, g.CornerNode(corner), r))
            {
                if (zone.Contains(n) || !World.RuleFits(x.S, def, n) || !Occ(x, n, ignoreWater)) continue;
                if (NearTaken(g, n, taken)) continue;
                if (!raws.Any(rn => g.Distance(rn, n) <= cr)) continue;
                res.Add(n);
            }
            return res;
        }

        static List<int> GreedyNonAdjacent(NodeGrid g, List<int> nodes, int cap = int.MaxValue)
        {
            var got = new List<int>();
            foreach (int n in nodes)
            {
                if (got.Count >= cap) break;
                if (got.Any(o => g.Distance(n, o) <= 1)) continue;
                got.Add(n);
            }
            return got;
        }

        static List<int> RoomNodes(Ctx x, int corner, int r, bool ignoreWater, HashSet<int> zone, HashSet<int> taken)
        {
            var g = x.G; var cand = new List<int>();
            foreach (int n in Area(x, g.CornerNode(corner), r))
            {
                if (zone.Contains(n) || !Occ(x, n, ignoreWater) || NearTaken(g, n, taken)) continue;
                cand.Add(n);
            }
            return GreedyNonAdjacent(g, cand);
        }

        // ---- distance rule: greedy and exact independent set ----

        static int GreedyMis(BoardTopology t, List<int> set)
        {
            var alive = new HashSet<int>(set); int k = 0;
            while (alive.Count > 0)
            {
                int pick = alive.OrderBy(c => t.CornerNeighbours(c).Count(alive.Contains)).ThenBy(c => c).First();
                k++; alive.Remove(pick);
                foreach (int o in t.CornerNeighbours(pick)) alive.Remove(o);
            }
            return k;
        }

        static int ExactMis(Ctx x, List<int> set)
        {
            var inSet = new HashSet<int>(set);
            var left = set.Where(c => x.Col[c] == 0).OrderBy(c => c).ToList();
            var match = new Dictionary<int, int>(); // right corner -> left corner
            int m = 0;
            foreach (int u in left)
            {
                var seen = new HashSet<int>();
                if (Aug(x.T, inSet, u, match, seen)) m++;
            }
            return set.Count - m;
        }

        static bool Aug(BoardTopology t, HashSet<int> inSet, int u, Dictionary<int, int> match, HashSet<int> seen)
        {
            foreach (int v in t.CornerNeighbours(u))
            {
                if (!inSet.Contains(v) || !seen.Add(v)) continue;
                if (!match.TryGetValue(v, out int w) || Aug(t, inSet, w, match, seen)) { match[v] = u; return true; }
            }
            return false;
        }

        static double Median(IEnumerable<double> v)
        {
            var l = v.OrderBy(d => d).ToList(); if (l.Count == 0) return 0;
            return l.Count % 2 == 1 ? l[l.Count / 2] : (l[l.Count / 2 - 1] + l[l.Count / 2]) / 2.0;
        }

        static double Mean(IEnumerable<double> v) { var l = v.ToList(); return l.Count == 0 ? 0 : l.Sum() / l.Count; }

        // ---- per seed ----

        static Dictionary<string, object> Seed(long seed, int[] radii)
        {
            var x = Make(seed); var g = x.G; var t = x.T;
            var row = new Dictionary<string, object> { ["seed"] = seed };
            // 1. legal vertices
            var leg = new int[4]; var free = new int[4];
            foreach (int c in x.Corners) { leg[x.Type[c]]++; }
            foreach (int c in x.Free) free[x.Type[c]]++;
            int nodeWater = 0, onRaw = 0, onForage = 0, onWater = 0, nbrBlocked = 0;
            foreach (int c in x.Corners)
            {
                int n = g.CornerNode(c);
                if (n < 0 || !g.IsLand(n)) { nodeWater++; continue; }
                var ix = x.U.Index;
                if (ix.Any(x.S, n, SpatialKind.RawNode)) onRaw++;
                if (ix.Any(x.S, n, SpatialKind.ForagePlace)) onForage++;
                if (ix.Any(x.S, n, SpatialKind.WaterPoint)) onWater++;
                bool nb = false;
                for (int d = 0; d < 6; d++) { int m = g.Neighbour(n, d); if (m >= 0 && ix.Any(x.S, m, SpatialKind.RawNode | SpatialKind.ForagePlace | SpatialKind.WaterPoint)) nb = true; }
                if (nb) nbrBlocked++;
            }
            row["legal"] = new[] { leg[3], leg[2], leg[1] }; row["free"] = new[] { free[3], free[2], free[1] };
            row["node_not_land"] = nodeWater; row["node_raw"] = onRaw; row["node_forage"] = onForage; row["node_water"] = onWater; row["nbr_blocked"] = nbrBlocked;
            row["free_total"] = x.Free.Count; row["free_strict_total"] = x.FreeStrict.Count; row["free_strict"] = new[] { x.FreeStrict.Count(c => x.Type[c] == 3), x.FreeStrict.Count(c => x.Type[c] == 2), x.FreeStrict.Count(c => x.Type[c] == 1) }; row["topo_total"] = x.Corners.Count;
            // 2. max HQs
            var notStart = x.Free.Where(c => !x.StartCorners.Contains(c) && !t.CornerNeighbours(c).Any(x.StartCorners.Contains)).ToList();
            row["relaxed_total"] = x.Relaxed.Count; row["max_exact_relaxed"] = ExactMis(x, x.Relaxed); row["max_greedy"] = GreedyMis(t, x.Free); row["max_exact"] = ExactMis(x, x.Free);
            row["max_greedy_blocked"] = GreedyMis(t, notStart); row["max_exact_blocked"] = ExactMis(x, notStart);
            var per = new Dictionary<string, Dictionary<string, object>>();
            foreach (int r in radii) per[r.ToString()] = Radius(x, r);
            row["radii"] = per;
            return row;
        }

        static Dictionary<string, object> Radius(Ctx x, int r)
        {
            var g = x.G; var t = x.T; var d = new Dictionary<string, object>();
            var nodes = new List<double>(); var land = new List<double>(); var room = new List<double>(); var roomNw = new List<double>();
            var fresh = new List<double>(); var nearest = new List<double>();
            var fw = x.U.WaterPoints.Where(w => w.Fresh).ToList();
            int pairs = 0, ge2 = 0, ge1 = 0, ge2w = 0, ge1w = 0, noRaw = 0; var raws0 = new List<double>(); var raws2 = new List<double>(); var siteCt = new List<double>();
            foreach (int c in x.Free)
            {
                int cn = g.CornerNode(c); var zone = Zone(x, cn);
                nodes.Add(CircleNodeCount(g, cn, r)); land.Add(Area(x, cn, r).Count);
                room.Add(RoomNodes(x, c, r, false, zone, null).Count); roomNw.Add(RoomNodes(x, c, r, true, zone, null).Count);
                fresh.Add(fw.Count(w => InCircle(g, cn, w.Node, r)));
                nearest.Add(fw.Count == 0 ? 99 : fw.Min(w => g.Distance(cn, w.Node)));
                foreach (var gp in Groups(x, c))
                {
                    pairs++;
                    var rn = gp.Hexes.SelectMany(h => x.RawByHex[h]).ToList();
                    int a = rn.Count(n => InCircle(g, cn, n, r)), b = rn.Count(n => InCircle(g, cn, n, r + 2));
                    raws0.Add(a); raws2.Add(b); if (b == 0) noRaw++;
                    int k = GreedyNonAdjacent(g, Sites(x, c, r, gp, false, zone, null)).Count;
                    int kw = GreedyNonAdjacent(g, Sites(x, c, r, gp, true, zone, null)).Count;
                    siteCt.Add(k); if (k >= 2) ge2++; if (k >= 1) ge1++; if (kw >= 2) ge2w++; if (kw >= 1) ge1w++;
                }
            }
            d["nodes_med"] = Median(nodes); d["land_med"] = Median(land); d["room_med"] = Median(room); d["room_min"] = room.Count > 0 ? room.Min() : 0;
            d["room_nowater_med"] = Median(roomNw); d["fresh_med"] = Median(fresh); d["nearest_fresh_med"] = Median(nearest); d["nearest_fresh_max"] = nearest.Count > 0 ? nearest.Max() : 0;
            d["pairs"] = pairs; d["raws_r_med"] = Median(raws0); d["raws_r2_med"] = Median(raws2); d["sites_med"] = Median(siteCt);
            d["share_ge2"] = pairs == 0 ? 0 : 100.0 * ge2 / pairs; d["share_ge1"] = pairs == 0 ? 0 : 100.0 * ge1 / pairs;
            d["share_ge2_water_cleared"] = pairs == 0 ? 0 : 100.0 * ge2w / pairs; d["share_ge1_water_cleared"] = pairs == 0 ? 0 : 100.0 * ge1w / pairs;
            d["share_no_raw_r2"] = pairs == 0 ? 0 : 100.0 * noRaw / pairs;
            // 5. overlap (land nodes in both circles) for corner distance 2 and 3 pairs among free legal vertices
            foreach (int dist in new[] { 2, 3 })
            {
                var ov = new List<double>(); var pct = new List<double>();
                for (int i = 0; i < x.Free.Count; i++)
                    for (int j = i + 1; j < x.Free.Count; j++)
                    {
                        if (t.CornerDistance(x.Free[i], x.Free[j]) != dist) continue;
                        var a = Area(x, g.CornerNode(x.Free[i]), r); var bset = new HashSet<int>(Area(x, g.CornerNode(x.Free[j]), r));
                        int both = a.Count(bset.Contains); ov.Add(both); pct.Add(100.0 * both / Math.Max(1, Math.Min(a.Count, bset.Count)));
                    }
                d["overlap" + dist + "_med"] = Median(ov); d["overlap" + dist + "_pct_med"] = Median(pct); d["overlap" + dist + "_pairs"] = ov.Count;
            }
            Layout(x, r, d, false, false); Layout(x, r, d, true, false); Layout(x, r, d, true, true);
            Starts(x, r, d);
            return d;
        }

        // ---- 6. dev:6 layout ----

        static void Layout(Ctx x, int r, Dictionary<string, object> d, bool ignoreWater, bool relaxed)
        {
            string sfx = relaxed ? "_rx" : ignoreWater ? "_wc" : "";
            var g = x.G; var t = x.T;
            var blocked = new HashSet<int>(); // dev:6: the legacy start HQs are removed first (design f), nothing blocks
            var cands = new List<CornerCand>();
            foreach (int c in relaxed ? x.Relaxed : x.Free)
            {
                if (blocked.Contains(c) || t.CornerNeighbours(c).Any(blocked.Contains)) continue;
                int cn = g.CornerNode(c); var zone = Zone(x, cn);
                var cand = new CornerCand { Corner = c, Node = cn, Flag = cn, Colour = x.Col[c] };
                foreach (var gp in Groups(x, c))
                {
                    foreach (int h in gp.Hexes) { if (gp.Sea) cand.SeaHexes.Add(h); else cand.LandHexes.Add(h); cand.AllHexes.Add(h); }
                    cand.Wares.Add(gp.Ware);
                }
                if (cand.Resources < CornerSearch.MinResources) continue;
                cand.Room = RoomNodes(x, c, r, ignoreWater, zone, null).Count;
                if (cand.Room < CornerSearch.MinRoom) continue;
                cands.Add(cand);
            }
            var res = CornerSearch.Choose(t, cands, 6);
            int placed = res.Groups.Sum(gp => gp.Count);
            d["cand" + sfx] = cands.Count; d["feat_nodes" + sfx] = res.Groups.Sum(gp => gp.Count(c => x.U.Index.Any(x.S, g.CornerNode(c), SpatialKind.RawNode | SpatialKind.ForagePlace))); d["placed" + sfx] = placed; d["fits" + sfx] = res.Ok ? 1 : 0;
            if (placed == 0) return;
            var hqs = new List<(int f, int c)>();
            for (int f = 0; f < res.Groups.Length; f++) foreach (int c in res.Groups[f]) hqs.Add((f, c));
            var zones = new HashSet<int>(); foreach (var (_, c) in hqs) zones.UnionWith(Zone(x, g.CornerNode(c)));
            var taken = new HashSet<int>(); // extractor nodes claimed so far (first come)
            var perGroup = new List<double>(); var capacity = new List<double>(); var remain = new List<double>();
            int groups = 0, ok2 = 0;
            var ext = new Dictionary<int, int>();
            foreach (var (f, c) in hqs)
            {
                int e = 0;
                foreach (var gp in Groups(x, c))
                {
                    var pick = GreedyNonAdjacent(g, Sites(x, c, r, gp, ignoreWater, zones, taken), 2);
                    foreach (int n in pick) taken.Add(n);
                    perGroup.Add(pick.Count); groups++; if (pick.Count >= 2) ok2++; e += pick.Count;
                }
                ext[c] = e;
            }
            foreach (var (f, c) in hqs)
            {
                int rm = RoomNodes(x, c, r, ignoreWater, zones, taken).Count;
                remain.Add(rm); capacity.Add(1 + ext[c] + rm);
            }
            var cover = new Dictionary<int, List<int>>(); // node -> hq indices
            for (int i = 0; i < hqs.Count; i++) foreach (int n in Area(x, g.CornerNode(hqs[i].c), r)) { if (!cover.TryGetValue(n, out var l)) cover[n] = l = new List<int>(); l.Add(i); }
            int contested = cover.Values.Count(l => l.Count > 1), crossFaction = cover.Values.Count(l => l.Select(i => hqs[i].f).Distinct().Count() > 1);
            var contestPerHq = new List<double>();
            for (int i = 0; i < hqs.Count; i++) { var a = Area(x, g.CornerNode(hqs[i].c), r); contestPerHq.Add(100.0 * a.Count(n => cover[n].Count > 1) / Math.Max(1, a.Count)); }
            d["ext_per_group_min" + sfx] = perGroup.Count > 0 ? perGroup.Min() : 0; d["ext_per_group_mean" + sfx] = Mean(perGroup);
            d["groups" + sfx] = groups; d["groups_ge2" + sfx] = ok2;
            d["capacity_min" + sfx] = capacity.Count > 0 ? capacity.Min() : 0; d["capacity_mean" + sfx] = Mean(capacity); d["capacity_ge30" + sfx] = capacity.Count(v => v >= 30);
            d["remain_min" + sfx] = remain.Count > 0 ? remain.Min() : 0; d["remain_mean" + sfx] = Mean(remain);
            d["contested" + sfx] = contested; d["contested_cross_faction" + sfx] = crossFaction; d["area_nodes_union" + sfx] = cover.Count;
            d["contested_pct_per_hq_mean" + sfx] = Mean(contestPerHq); d["contested_pct_per_hq_max" + sfx] = contestPerHq.Count > 0 ? contestPerHq.Max() : 0;
        }

        // ---- 7. start HQs ----

        static void Starts(Ctx x, int r, Dictionary<string, object> d)
        {
            var g = x.G; int hqs = 0, all1 = 0, groups = 0, g2 = 0, g1 = 0, g2w = 0, g1w = 0; var rooms = new List<double>();
            foreach (var hq in x.S.Territory.Hqs.OrderBy(h => h.Corner))
            {
                int cn = g.CornerNode(hq.Corner); if (cn < 0) continue;
                hqs++; var zone = Zone(x, cn); bool all = true;
                rooms.Add(RoomNodes(x, hq.Corner, r, false, zone, null).Count);
                foreach (var gp in Groups(x, hq.Corner))
                {
                    int k = GreedyNonAdjacent(g, Sites(x, hq.Corner, r, gp, false, zone, null)).Count;
                    int kw = GreedyNonAdjacent(g, Sites(x, hq.Corner, r, gp, true, zone, null)).Count;
                    groups++; if (k >= 2) g2++; if (k >= 1) g1++; else all = false; if (kw >= 2) g2w++; if (kw >= 1) g1w++;
                }
                if (all) all1++;
            }
            d["start_hqs"] = hqs; d["start_all_groups_ge1"] = all1; d["start_groups"] = groups; d["start_ge2"] = g2; d["start_ge1"] = g1;
            d["start_ge2_wc"] = g2w; d["start_ge1_wc"] = g1w; d["start_room_med"] = Median(rooms); d["start_room_min"] = rooms.Count > 0 ? rooms.Min() : 0;
        }

        // ---- command ----

        static double V(Dictionary<string, object> d, string k) => d.TryGetValue(k, out var v) ? Convert.ToDouble(v, CultureInfo.InvariantCulture) : double.NaN;
        static string F(double v) => double.IsNaN(v) ? "-" : v.ToString("0.#", CultureInfo.InvariantCulture);
        static string MM(IEnumerable<double> vals) { var l = vals.Where(v => !double.IsNaN(v)).ToList(); return l.Count == 0 ? "-" : F(Median(l)) + " (min " + F(l.Min()) + ")"; }

        public static int Command(Dictionary<string, string> a, System.IO.TextWriter o, System.IO.TextWriter e)
        {
            if (a.ContainsKey("d23")) return HqCorridor.Command(a, o, e); // D23 / WP2.3 corridor-access report
            var seeds = God.Train.Honesty.SeedPolicy.ParseSeeds(a.TryGetValue("seeds", out var sv) ? sv : "900001-900020");
            var radii = (a.TryGetValue("radii", out var rv) ? rv : "6,8,10,12").Split(',').Select(v => int.Parse(v.Trim())).ToArray();
            int workers = a.TryGetValue("workers", out var wv) ? int.Parse(wv) : 4;
            var rows = new Dictionary<string, object>[seeds.Length];
            var sw = System.Diagnostics.Stopwatch.StartNew();
            Parallel.For(0, seeds.Length, new ParallelOptions { MaxDegreeOfParallelism = workers }, i => rows[i] = Seed(seeds[i], radii));
            o.WriteLine("D20 hq-geometry: " + seeds.Length + " seeds, radii " + string.Join(",", radii) + "  (cells: median over seeds (min over seeds))");
            o.WriteLine("1. legal vertices (3L/2L1S/1L2S): topological " + string.Join("/", Enumerable.Range(0, 3).Select(k => MM(rows.Select(rw => (double)((int[])rw["legal"])[k])))) + "  corner node free (water point clearable) " + string.Join("/", Enumerable.Range(0, 3).Select(k => MM(rows.Select(rw => (double)((int[])rw["free"])[k])))));
            o.WriteLine("   corner node: water " + MM(rows.Select(rw => V(rw, "node_not_land"))) + ", raw " + MM(rows.Select(rw => V(rw, "node_raw"))) + ", forage " + MM(rows.Select(rw => V(rw, "node_forage"))) + ", waterpoint " + MM(rows.Select(rw => V(rw, "node_water"))) + ", a neighbour blocked " + MM(rows.Select(rw => V(rw, "nbr_blocked"))));
            o.WriteLine("2. max HQs: greedy " + MM(rows.Select(rw => V(rw, "max_greedy"))) + "  exact " + MM(rows.Select(rw => V(rw, "max_exact"))) + "  | start HQs blocked: greedy " + MM(rows.Select(rw => V(rw, "max_greedy_blocked"))) + "  exact " + MM(rows.Select(rw => V(rw, "max_exact_blocked"))) + "  | relaxed (land corner node) " + MM(rows.Select(rw => V(rw, "relaxed_total"))) + " exact max " + MM(rows.Select(rw => V(rw, "max_exact_relaxed"))) + "  | free legal vertices " + MM(rows.Select(rw => V(rw, "free_total"))) + ", strict (no water point on node) " + MM(rows.Select(rw => V(rw, "free_strict_total"))) + " by type " + string.Join("/", Enumerable.Range(0, 3).Select(k => MM(rows.Select(rw => (double)((int[])rw["free_strict"])[k])))));
            foreach (int r in radii)
            {
                var ds = rows.Select(rw => ((Dictionary<string, Dictionary<string, object>>)rw["radii"])[r.ToString()]).ToList();
                string M(string k) => MM(ds.Select(dd => V(dd, k)));
                o.WriteLine("---- r=" + r + " ----");
                o.WriteLine("3. circle nodes " + M("nodes_med") + ", land " + M("land_med") + ", greedy room " + M("room_med") + " (worst vertex " + M("room_min") + "), room ignoring water " + M("room_nowater_med") + ", fresh water points in circle " + M("fresh_med") + ", nearest fresh " + M("nearest_fresh_med") + " (worst " + M("nearest_fresh_max") + ")");
                o.WriteLine("4. raw nodes of a hex within r " + M("raws_r_med") + ", within r+2 " + M("raws_r2_med") + "; sites " + M("sites_med") + "; pairs with >=2 sites " + M("share_ge2") + "%, >=1 " + M("share_ge1") + "%; water points cleared: >=2 " + M("share_ge2_water_cleared") + "%, >=1 " + M("share_ge1_water_cleared") + "%; no raw within r+2 " + M("share_no_raw_r2") + "%");
                o.WriteLine("5. overlap of land nodes: corner distance 2 " + M("overlap2_med") + " nodes (" + M("overlap2_pct_med") + "% of the smaller), distance 3 " + M("overlap3_med") + " (" + M("overlap3_pct_med") + "%)");
                foreach (var sfx in new[] { "", "_wc", "_rx" })
                    o.WriteLine("6" + (sfx == "" ? "  " : sfx.Substring(1)) + " dev:6 cand " + M("cand" + sfx) + ", chosen HQs on a raw/forage node " + M("feat_nodes" + sfx) + ", placed " + M("placed" + sfx) + "/30, fits " + ds.Count(dd => V(dd, "fits" + sfx) == 1) + "/" + ds.Count + "; extractors per productive hex (cap 2) min " + M("ext_per_group_min" + sfx) + " mean " + M("ext_per_group_mean" + sfx) + " groups>=2 " + MM(ds.Select(dd => 100.0 * V(dd, "groups_ge2" + sfx) / Math.Max(1, V(dd, "groups" + sfx)))) + "%; capacity (hall+ext+room) min " + M("capacity_min" + sfx) + " mean " + M("capacity_mean" + sfx) + " HQs>=30: " + M("capacity_ge30" + sfx) + "; room left min " + M("remain_min" + sfx) + " mean " + M("remain_mean" + sfx) + "; contested nodes " + M("contested" + sfx) + " (cross-faction " + M("contested_cross_faction" + sfx) + ", per HQ mean " + M("contested_pct_per_hq_mean" + sfx) + "% max " + M("contested_pct_per_hq_max" + sfx) + "%)");
                o.WriteLine("7. 6 start HQs: groups with >=2 sites " + M("start_ge2") + "/" + M("start_groups") + ", >=1 " + M("start_ge1") + "; HQs with every group >=1 " + M("start_all_groups_ge1") + "/6; water cleared >=2 " + M("start_ge2_wc") + ", >=1 " + M("start_ge1_wc") + "; room median " + M("start_room_med") + " (min " + M("start_room_min") + ")");
            }
            o.WriteLine("  " + sw.Elapsed.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture) + " s");
            if (a.TryGetValue("json", out var jf))
                System.IO.File.WriteAllText(jf, Newtonsoft.Json.JsonConvert.SerializeObject(new Dictionary<string, object> { ["radii"] = radii, ["rows"] = rows }, Newtonsoft.Json.Formatting.Indented));
            return 0;
        }
    }
}
