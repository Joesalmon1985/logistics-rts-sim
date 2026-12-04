using System;
using System.Collections.Generic;
using System.Linq;
using God.Sim;
using God.Sim.Unified;

namespace God.Train.Scenario
{
    /// <summary>One legal settlement corner: its node, adjoining productive hexes (sea counts once, as fish) and room.</summary>
    public sealed class CornerCand
    {
        public int Corner, Node, Flag, Colour, Room;
        /// <summary>Adjoining productive land hexes (ascending) and the adjoining sea hexes (fish; counted as one resource).</summary>
        public List<int> LandHexes = new List<int>(), SeaHexes = new List<int>(), AllHexes = new List<int>();
        public SortedSet<Ware> Wares = new SortedSet<Ware>();
        public int Resources => LandHexes.Count + (SeaHexes.Count > 0 ? 1 : 0);
    }

    /// <summary>
    /// D19 WP2: legal settlement corners and the choice of N connected groups of 5 under the Catan distance rule (no two chosen corners
    /// one hex edge apart; a group is connected by links of corner distance 2). Pure and deterministic: sorted lists, no draws.
    /// The search is depth first over the factions with pruning (a faction's reachable free component, the free components' capacity)
    /// and a budget; it tries the mixed corner set first, then each colour class of the (bipartite) corner graph alone.
    /// </summary>
    public static class CornerSearch
    {
        public const int MinResources = 2, MinRoom = 8;

        /// <summary>The nodes within <paramref name="r"/> lattice steps of <paramref name="centre"/>, by distance then id.</summary>
        public static List<int> Within(NodeGrid g, int centre, int r)
        {
            var l = new List<(int d, int n)>();
            int ci = g.I(centre), cj = g.J(centre);
            for (int di = -r; di <= r; di++)
                for (int dj = -r; dj <= r; dj++)
                {
                    int n = g.Id(ci + di, cj + dj);
                    if (n < 0) continue;
                    int d = g.Distance(centre, n);
                    if (d <= r) l.Add((d, n));
                }
            l.Sort((a, b) => a.d != b.d ? a.d.CompareTo(b.d) : a.n.CompareTo(b.n));
            return l.Select(x => x.n).ToList();
        }

        /// <summary>The node takes a building by occupancy (land, nothing on it, no building or site next to it); water points block unless <paramref name="ignoreWater"/>.</summary>
        public static bool Free(GodState s, int node, bool ignoreWater = false)
        {
            var g = s.Territory.Grid; var ix = s.Unification.Index;
            if (!g.IsValid(node) || !g.IsLand(node)) return false;
            var kinds = SpatialKind.Building | SpatialKind.Site | SpatialKind.ForagePlace | SpatialKind.RawNode | (ignoreWater ? 0 : SpatialKind.WaterPoint);
            if (ix.Any(s, node, kinds)) return false;
            for (int d = 0; d < 6; d++) { int n = g.Neighbour(node, d); if (n >= 0 && ix.Any(s, n, SpatialKind.Building | SpatialKind.Site)) return false; }
            return true;
        }

        /// <summary>Room: a greedy count of building sites (free nodes, pairwise not adjacent) within the settlement radius of a node.</summary>
        public static int Room(GodState s, int centre)
        {
            var g = s.Territory.Grid; bool hqm = HqRules.On(s); int r = hqm ? HqRules.Radius(s) : s.Tuning.Unification.UN5.SettlementRadius;
            var got = new List<int>();
            foreach (int n in Within(g, centre, r))
            {
                if (hqm && (!g.InCircle(centre, n, r) || n == centre)) continue; // D20: the development circle, the hall's own node excepted
                if (!Free(s, n)) continue;
                bool ok = true;
                foreach (int o in got) if (g.Distance(n, o) <= 1) { ok = false; break; }
                if (ok) got.Add(n);
            }
            return got.Count;
        }

        /// <summary>Colour (0/1) of every corner in the two-colouring of the corner graph (BFS from the lowest corner of each part).</summary>
        public static int[] Colours(BoardTopology topo)
        {
            var col = new int[topo.CornerCount];
            for (int i = 0; i < col.Length; i++) col[i] = -1;
            foreach (int c0 in topo.Corners)
            {
                if (col[c0] >= 0) continue;
                col[c0] = 0; var q = new Queue<int>(); q.Enqueue(c0);
                while (q.Count > 0) { int c = q.Dequeue(); foreach (int o in topo.CornerNeighbours(c)) if (col[o] < 0) { col[o] = 1 - col[c]; q.Enqueue(o); } }
            }
            return col;
        }

        /// <summary>Every legal settlement corner: corner and flag node on land, at least <see cref="MinResources"/> resources, room at least
        /// <see cref="MinRoom"/>, and not on or next to a <paramref name="blocked"/> corner (a primitive faction's start).</summary>
        public static List<CornerCand> Candidates(GodState s, ICollection<int> blocked, out int landCorners, SortedDictionary<string, int> rejects = null)
        {
            void Rej(string why) { if (rejects != null) rejects[why] = (rejects.TryGetValue(why, out int v) ? v : 0) + 1; }
            var g = s.Territory.Grid; var topo = s.Board.Topology; var u = s.Unification;
            var col = Colours(topo);
            var list = new List<CornerCand>(); landCorners = 0;
            var hasRaw = new HashSet<int>(); foreach (var r in u.RawNodes) if (r.Kind == 0) hasRaw.Add(r.Hex); // P2-1: primary nodes only
            foreach (int c in topo.Corners)
            {
                var hexes = topo.VertexHexes(c);
                bool anyLand = false; foreach (int h in hexes) if (u.HexKinds[h] != HexType.Sea) anyLand = true;
                if (!anyLand) continue;
                landCorners++;
                if (blocked != null && (blocked.Contains(c) || topo.CornerNeighbours(c).Any(blocked.Contains))) { Rej("blocked"); continue; }
                int node = g.CornerNode(c);
                if (node < 0 || !g.IsLand(node)) { Rej("node_not_land"); continue; }
                int flag = g.FlagNodeOf(node);
                if (HqRules.On(s))
                {
                    // D20: a legal vertex (3 hexes, 1-3 land), free under the sim's Settlement rule (distance rule, occupancy); no flag
                    if (!HqRules.LegalVertex(s, c)) { Rej("not_legal_vertex"); continue; }
                    if (Sites.SiteStatus(s, ScenarioBuilder.Hall, node) != MotorStatus.Accepted) { Rej("vertex_not_free"); continue; }
                }
                else if (flag < 0 || !g.IsLand(flag)) { Rej("flag_not_land"); continue; }
                var cand = new CornerCand { Corner = c, Node = node, Flag = flag, Colour = col[c] };
                foreach (int h in hexes)
                {
                    var t = u.HexKinds[h]; var w = HexTypes.RawOf(t);
                    if (w == Ware.None || !hasRaw.Contains(h)) continue;
                    if (t == HexType.Sea) cand.SeaHexes.Add(h); else cand.LandHexes.Add(h);
                    cand.AllHexes.Add(h); cand.Wares.Add(w);
                }
                if (cand.Resources < MinResources) { Rej("resources"); continue; }
                cand.Room = Room(s, node);
                if (cand.Room < MinRoom) { Rej("room"); continue; }
                list.Add(cand);
            }
            return list;
        }

        /// <summary>D23: the middle corner of a corner-distance-2 link whose two hex edges both pass <paramref name="edgeOk"/> (ascending), else -1.</summary>
        public static int Middle(BoardTopology topo, int a, int b, Func<int, int, bool> edgeOk)
        {
            foreach (int o in topo.CornerNeighbours(a))
                if (o != b && topo.CornerNeighbours(o).Contains(b) && (edgeOk == null || edgeOk(a, o) && edgeOk(o, b))) return o;
            return -1;
        }

        public sealed class Result
        {
            public List<int>[] Groups; // candidate corners per faction (placed ones; a failed search keeps its best partial)
            public bool Ok; public string Mode = ""; public long Expansions, Backtracks; public int Candidates, ClassA, ClassB;
        }

        /// <summary>Chooses <paramref name="factions"/> connected groups of <paramref name="size"/> corners.</summary>
        /// D23: <paramref name="edgeOk"/> (when given) keeps only links whose two hex edges can carry a road (corner a, corner b).
        public static Result Choose(BoardTopology topo, List<CornerCand> cands, int factions, int size = ScenarioSpec.SettlementsPerFaction, long budget = 200000, Func<int, int, bool> edgeOk = null)
        {
            var res = new Result { Candidates = cands.Count, ClassA = cands.Count(c => c.Colour == 0), ClassB = cands.Count(c => c.Colour == 1) };
            if (factions <= 0) { res.Ok = true; res.Groups = new List<int>[0]; res.Mode = "none"; return res; }
            Result best = null;
            foreach (var mode in new[] { "mixed", "class0", "class1" })
            {
                var sub = mode == "mixed" ? cands : cands.Where(c => c.Colour == (mode == "class0" ? 0 : 1)).ToList();
                var r = new Dfs(topo, sub, factions, size, budget, edgeOk).Run();
                r.Mode = mode; r.Candidates = res.Candidates; r.ClassA = res.ClassA; r.ClassB = res.ClassB;
                if (best != null) { r.Expansions += best.Expansions; r.Backtracks += best.Backtracks; }
                if (r.Ok) return r;
                if (best == null || Placed(r) > Placed(best)) { long e = r.Expansions, b = r.Backtracks; best = r; best.Expansions = e; best.Backtracks = b; }
                else { best.Expansions = r.Expansions; best.Backtracks = r.Backtracks; }
            }
            return best;
        }

        static int Placed(Result r) => r.Groups.Sum(gp => gp.Count);

        private sealed class Dfs
        {
            readonly BoardTopology _topo; readonly List<CornerCand> _c; readonly int _f, _size; readonly long _budget;
            readonly int[] _owner, _block; // per candidate: faction or -1; number of chosen candidates on it or next to it
            readonly List<int>[] _adj, _two; // per candidate: candidates one hex edge away; candidates at corner distance 2
            readonly List<int>[] _groups;
            readonly HashSet<string>[] _seen;
            long _exp, _back; bool _out;
            List<int>[] _bestGroups; int _bestPlaced = -1;

            public Dfs(BoardTopology topo, List<CornerCand> cands, int factions, int size, long budget, Func<int, int, bool> edgeOk)
            {
                _topo = topo; _c = cands.OrderBy(x => x.Corner).ToList(); _f = factions; _size = size; _budget = budget;
                int n = _c.Count; _owner = new int[n]; _block = new int[n];
                for (int i = 0; i < n; i++) _owner[i] = -1;
                var idx = new Dictionary<int, int>(); for (int i = 0; i < n; i++) idx[_c[i].Corner] = i;
                _adj = new List<int>[n]; _two = new List<int>[n];
                for (int i = 0; i < n; i++)
                {
                    var a = new SortedSet<int>(); var t = new SortedSet<int>();
                    foreach (int o in topo.CornerNeighbours(_c[i].Corner))
                    {
                        if (idx.TryGetValue(o, out int oi)) a.Add(oi);
                        foreach (int p in topo.CornerNeighbours(o)) if (p != _c[i].Corner && idx.TryGetValue(p, out int pi) && topo.CornerDistance(_c[i].Corner, p) == 2 && (edgeOk == null || edgeOk(_c[i].Corner, o) && edgeOk(o, p))) t.Add(pi);
                    }
                    _adj[i] = a.ToList(); _two[i] = t.ToList();
                }
                _groups = new List<int>[factions]; _seen = new HashSet<string>[factions];
                for (int f = 0; f < factions; f++) { _groups[f] = new List<int>(); _seen[f] = new HashSet<string>(); }
            }

            bool Avail(int i) => _owner[i] < 0 && _block[i] == 0;

            void Set(int i, int f, int d)
            {
                _owner[i] = d > 0 ? f : -1; _block[i] += d;
                foreach (int o in _adj[i]) _block[o] += d;
            }

            public Result Run()
            {
                bool ok = Grow(0);
                var r = new Result { Ok = ok, Expansions = _exp, Backtracks = _back };
                var src = ok ? _groups : _bestGroups ?? _groups;
                r.Groups = src.Select(gp => gp.Select(i => _c[i].Corner).ToList()).ToArray();
                return r;
            }

            void Record()
            {
                int placed = _groups.Sum(gp => gp.Count);
                if (placed > _bestPlaced) { _bestPlaced = placed; _bestGroups = _groups.Select(gp => new List<int>(gp)).ToArray(); }
            }

            int FreeDeg(int i) { int k = 0; foreach (int o in _two[i]) if (Avail(o)) k++; return k; }

            /// <summary>Free candidates reachable from the group over corner-distance-2 links (the group's own members not counted).</summary>
            int Reachable(List<int> grp, int need)
            {
                var seen = new HashSet<int>(grp); var q = new Queue<int>(grp); int k = 0;
                while (q.Count > 0 && k < need)
                {
                    int x = q.Dequeue();
                    foreach (int o in _two[x]) if (Avail(o) && seen.Add(o)) { k++; q.Enqueue(o); }
                }
                return k;
            }

            /// <summary>Upper bound of the groups the free candidates can still hold (component sizes over corner-distance-2 links).</summary>
            int Capacity()
            {
                var seen = new bool[_c.Count]; int cap = 0;
                for (int i = 0; i < _c.Count; i++)
                {
                    if (seen[i] || !Avail(i)) continue;
                    int sz = 0; var q = new Queue<int>(); q.Enqueue(i); seen[i] = true;
                    while (q.Count > 0) { int x = q.Dequeue(); sz++; foreach (int o in _two[x]) if (!seen[o] && Avail(o)) { seen[o] = true; q.Enqueue(o); } }
                    cap += sz / _size;
                }
                return cap;
            }

            int Score(int f, int i)
            {
                var have = new HashSet<Ware>(); foreach (int x in _groups[f]) have.UnionWith(_c[x].Wares);
                int fresh = _c[i].Wares.Count(w => !have.Contains(w));
                int shared = 0;
                foreach (int h in _c[i].AllHexes)
                    for (int g = 0; g < _f; g++) if (g != f && _groups[g].Any(x => _c[x].AllHexes.Contains(h))) { shared++; break; }
                int cut = 0; foreach (int o in _adj[i]) if (Avail(o)) cut++;
                return 10 * fresh + _c[i].Resources - 2 * shared - 3 * cut - FreeDeg(i) + _c[i].Room / 3;
            }

            bool Grow(int f)
            {
                if (f == _f) return true;
                if (_out) return false;
                var grp = _groups[f];
                if (grp.Count == _size)
                {
                    if (f + 1 < _f && Capacity() < _f - f - 1) return false;
                    if (f + 1 < _f) _seen[f + 1].Clear();
                    return Grow(f + 1);
                }
                if (++_exp > _budget) { _out = true; return false; }
                string key = string.Join(",", grp.OrderBy(x => x));
                if (grp.Count > 0 && !_seen[f].Add(key)) return false;
                if (grp.Count > 0 && Reachable(grp, _size - grp.Count) < _size - grp.Count) return false;
                List<int> opts;
                if (grp.Count == 0)
                {
                    // seeds: the free candidates with the fewest free corner-distance-2 links first (pack from the edges inwards), at most 8
                    opts = Enumerable.Range(0, _c.Count).Where(Avail).OrderBy(FreeDeg).ThenBy(i => i).Take(8).ToList();
                }
                else
                {
                    var fr = new SortedSet<int>(); foreach (int x in grp) foreach (int o in _two[x]) if (Avail(o)) fr.Add(o);
                    opts = fr.Select(i => (i, sc: Score(f, i))).OrderByDescending(t => t.sc).ThenBy(t => t.i).Select(t => t.i).ToList();
                }
                foreach (int i in opts)
                {
                    grp.Add(i); Set(i, f, 1);
                    Record();
                    if (Grow(f)) return true;
                    Set(i, f, -1); grp.RemoveAt(grp.Count - 1); _back++;
                    if (_out) return false;
                }
                return false;
            }
        }
    }
}
