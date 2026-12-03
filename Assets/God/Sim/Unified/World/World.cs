using System.Collections.Generic;

namespace God.Sim.Unified
{
    /// <summary>
    /// UN1 (contracts 23.8, spec 5): the unified world's data and its API. Generated once at the unified start (<see cref="Generate"/>) from
    /// keyed streams, then saved (never regenerated on load): infinite forage places, water points, raw nodes and the per-hex raw books.
    /// Nothing here is an item, a title or a permission. Raw nodes are not lots and cannot be picked up: <see cref="TakeRaw"/> is the only
    /// way a stock falls (UN3b's collection calls it).
    /// </summary>
    public static partial class World
    {
        // ---------------- lookups (ascending ids: binary search) ----------------

        public static ForagePlace ForagePlaceById(UnifiedState u, int id)
        {
            var l = u.ForagePlaces; int lo = 0, hi = l.Count - 1;
            while (lo <= hi) { int m = (lo + hi) >> 1; int v = l[m].Id; if (v == id) return l[m]; if (v < id) lo = m + 1; else hi = m - 1; }
            return null;
        }

        public static WaterPoint WaterPointById(UnifiedState u, int id)
        {
            var l = u.WaterPoints; int lo = 0, hi = l.Count - 1;
            while (lo <= hi) { int m = (lo + hi) >> 1; int v = l[m].Id; if (v == id) return l[m]; if (v < id) lo = m + 1; else hi = m - 1; }
            return null;
        }

        public static RawNode RawNodeById(UnifiedState u, int id)
        {
            var l = u.RawNodes; int lo = 0, hi = l.Count - 1;
            while (lo <= hi) { int m = (lo + hi) >> 1; int v = l[m].Id; if (v == id) return l[m]; if (v < id) lo = m + 1; else hi = m - 1; }
            return null;
        }

        public static HexSupply SupplyOf(UnifiedState u, int hex)
        {
            var l = u.Supply; int lo = 0, hi = l.Count - 1;
            while (lo <= hi) { int m = (lo + hi) >> 1; int v = l[m].Hex; if (v == hex) return l[m]; if (v < hex) lo = m + 1; else hi = m - 1; }
            return null;
        }

        /// <summary>The forage place standing on <paramref name="node"/>, or null (at most one place per node).</summary>
        public static ForagePlace ForageAt(UnifiedState u, int node)
        {
            foreach (var p in u.ForagePlaces) if (p.Node == node) return p;
            return null;
        }

        /// <summary>The water point on <paramref name="node"/>, or null.</summary>
        public static WaterPoint WaterAt(UnifiedState u, int node)
        {
            foreach (var p in u.WaterPoints) if (p.Node == node) return p;
            return null;
        }

        // ---------------- water API (UN3b's Well, UN4's destruction) ----------------

        /// <summary>Adds a water point (a well when <paramref name="building"/> is not 0); ids ascend, so the list stays sorted.</summary>
        public static WaterPoint AddWaterPoint(GodState s, int node, bool fresh, int building = 0)
        {
            var u = s.Unification;
            var w = new WaterPoint { Id = u.NextWaterId++, Node = node, Fresh = fresh, Building = building };
            u.WaterPoints.Add(w);
            return w;
        }

        public static bool RemoveWaterPoint(GodState s, int id)
        {
            var l = s.Unification.WaterPoints;
            for (int i = 0; i < l.Count; i++) if (l[i].Id == id) { l.RemoveAt(i); return true; }
            return false;
        }

        // ---------------- raw API (UN3b's CollectRaw) ----------------

        /// <summary>
        /// Takes up to <paramref name="n"/> units from a raw node (the only way a stock falls): returns how many were taken. The books
        /// (<see cref="HexSupply.CollectedEver"/>) move with it, so <c>Geo-2</c> holds. P2-1: a secondary deposit (Kind != 0) is outside
        /// the dice books: its own <see cref="RawNode.TakenEver"/> moves instead (<c>Geo-6</c>).
        /// </summary>
        public static int TakeRaw(GodState s, int nodeId, int n)
        {
            var u = s.Unification;
            var r = RawNodeById(u, nodeId);
            if (r == null || n <= 0) return 0;
            int take = n < r.Stock ? n : r.Stock;
            if (take <= 0) return 0;
            r.Stock -= take;
            if (r.Kind != 0) { r.TakenEver += take; return take; } // P2-1: never the hex's dice books
            var sup = SupplyOf(u, r.Hex);
            if (sup != null) sup.CollectedEver += take;
            return take;
        }

        /// <summary>P2-1: true for a primary raw node of the dice books (Kind 0); false for a secondary deposit.</summary>
        public static bool IsPrimary(RawNode r) => r != null && r.Kind == 0;

        /// <summary>P2-1: the deposit definition of a secondary raw node (its collection design's <see cref="BuildingDef.Deposit"/>), or null.</summary>
        public static DepositDef DepositOf(GodState s, RawNode r) => r == null || r.Kind == 0 ? null : s.Unification.Book.Building(r.Design)?.Deposit;

        // ---------------- generation ----------------

        /// <summary>Picks up to <paramref name="count"/> nodes from <paramref name="cands"/> in a seeded order, at least <paramref name="spacing"/> apart, clear of the hall sites and of nodes already used.</summary>
        static List<int> Pick(NodeGrid g, List<int> cands, Rng rng, int count, int spacing, List<int> halls, int clearance, HashSet<int> used, HashSet<int> reserved = null)
        {
            var order = new List<int>(cands);
            rng.Shuffle(order);
            var got = new List<int>();
            foreach (int n in order)
            {
                if (got.Count >= count) break;
                if (used.Contains(n) || reserved != null && reserved.Contains(n)) continue;
                bool ok = true;
                foreach (int h in halls) if (g.Distance(n, h) <= clearance) { ok = false; break; }
                if (!ok) continue;
                foreach (int o in got) if (g.Distance(n, o) < spacing) { ok = false; break; }
                if (ok) got.Add(n);
            }
            return got;
        }

        /// <summary>
        /// The unified world's start (spec 5): hex types; forage places (one food per hex type, seaweed on coast nodes only; herbs on
        /// Forest and Mountain); water points (every wetland node fresh, one spring per Forest, Mountain, Pastures and Fields hex, salt on
        /// the other coast nodes); raw nodes and the per-hex books. Keyed streams <c>forageplaces</c>, <c>springs</c>, <c>rawnodes</c> per hex.
        /// </summary>
        public static void Generate(GodState s)
        {
            var u = s.Unification; var b = s.Board; var g = s.Territory.Grid; var t = s.Tuning.Unification.UN1;
            int hexes = b.HexTerrain.Length;
            u.HexKinds = UnifiedBoard.TypesOf(b);
            var halls = new List<int>();
            foreach (var hq in s.Territory.Hqs) halls.Add(hq.Node);
            var nodesOf = new List<int>[hexes];
            for (int h = 0; h < hexes; h++) nodesOf[h] = new List<int>();
            for (int n = 0; n < g.Count; n++) { int h = g.HexOf(n); if (h >= 0) nodesOf[h].Add(n); }
            var coast = new bool[g.Count];
            for (int n = 0; n < g.Count; n++) coast[n] = UnifiedBoard.IsCoast(g, n);
            var seaShore = new List<int>[hexes];
            for (int h = 0; h < hexes; h++) if (u.HexKinds[h] == HexType.Sea) seaShore[h] = UnifiedBoard.ShoreNodes(b, g, h);
            // D20 / R110: with HqMode 1 every legal HQ vertex is a settlement site: no forage place, water point or raw node on its node or a
            // neighbour (features are drawn from the hex's other nodes). Null (HqMode 0) changes nothing.
            HashSet<int> res = null;
            if (HqRules.On(s))
            {
                res = new HashSet<int>();
                foreach (int c in HqRules.LegalVertices(s))
                {
                    int cn = g.CornerNode(c); res.Add(cn);
                    for (int d = 0; d < 6; d++) { int nb = g.Neighbour(cn, d); if (nb >= 0) res.Add(nb); }
                }
            }

            var forageUsed = new HashSet<int>();
            // ---- forage places ----
            for (int h = 0; h < hexes; h++)
            {
                var type = u.HexKinds[h];
                var cands = type == HexType.Sea ? seaShore[h] : nodesOf[h];
                if (cands.Count == 0) continue;
                var rng = s.Rng.Fork("forageplaces", h);
                var food = HexTypes.ForageOf(type);
                foreach (int n in Pick(g, cands, rng, t.ForagePlacesPerHex, t.ForageSpacing, halls, t.StartClearance, forageUsed, res))
                {
                    forageUsed.Add(n);
                    u.ForagePlaces.Add(new ForagePlace { Id = u.NextForageId++, Node = n, Ware = (short)food, Ticks = t.ForageTicks[HexTypes.ForageIndex(food)] });
                }
                if (type == HexType.Forest || type == HexType.Mountain)
                    foreach (int n in Pick(g, cands, rng, t.HerbPlacesPerHex, t.ForageSpacing, halls, t.StartClearance, forageUsed, res))
                    {
                        forageUsed.Add(n);
                        u.ForagePlaces.Add(new ForagePlace { Id = u.NextForageId++, Node = n, Ware = (short)Ware.Herbs, Ticks = t.ForageTicks[HexTypes.ForageIndex(Ware.Herbs)] });
                    }
            }

            // ---- water points ----
            var hasWater = new bool[g.Count];
            for (int h = 0; h < hexes; h++)
            {
                var type = u.HexKinds[h];
                if (type == HexType.Wetland)
                {
                    foreach (int n in nodesOf[h]) { if (res != null && res.Contains(n)) continue; AddWaterPoint(s, n, true); hasWater[n] = true; }
                }
                else if (type == HexType.Forest || type == HexType.Mountain || type == HexType.Pastures || type == HexType.Fields)
                {
                    var inland = new List<int>();
                    foreach (int n in nodesOf[h]) if (!coast[n]) inland.Add(n);
                    var rng = s.Rng.Fork("springs", h);
                    var one = Pick(g, inland.Count > 0 ? inland : nodesOf[h], rng, 1, 1, halls, t.StartClearance, new HashSet<int>(), res);
                    if (one.Count == 0) one = Pick(g, nodesOf[h], rng, 1, 1, new List<int>(), 0, new HashSet<int>(), res);
                    foreach (int n in one) { AddWaterPoint(s, n, true); hasWater[n] = true; }
                }
            }
            for (int n = 0; n < g.Count; n++) if (coast[n] && !hasWater[n] && (res == null || !res.Contains(n))) AddWaterPoint(s, n, false); // salt: wash only

            // ---- raw nodes and the per-hex books ----
            var rawUsed = new HashSet<int>(forageUsed);
            for (int h = 0; h < hexes; h++)
            {
                var type = u.HexKinds[h];
                var ware = HexTypes.RawOf(type);
                if (ware == Ware.None) continue;
                var cands = type == HexType.Sea ? seaShore[h] : nodesOf[h];
                if (cands.Count == 0) continue;
                var rng = s.Rng.Fork("rawnodes", h);
                var picked = Pick(g, cands, rng, t.NodesPerHex, t.RawNodeSpacing, halls, t.StartClearance, rawUsed, res);
                if (picked.Count == 0) continue;
                var sup = new HexSupply { Hex = h, Type = (byte)type, NodeFirst = u.NextRawNodeId, NodeCount = picked.Count };
                foreach (int n in picked) { rawUsed.Add(n); u.RawNodes.Add(new RawNode { Id = u.NextRawNodeId++, Hex = h, Node = n, Ware = (short)ware, Stock = 0, Cap = t.RawNodeCap }); }
                u.Supply.Add(sup);
            }
            if (t.GuaranteeShelterSites != 0) GuaranteeShelterSites(s, halls, rawUsed);
            int stock = s.Tuning.Unification.D18.ForageStock; // D18.2: finite places start full (0 = infinite, today's world)
            if (stock > 0) foreach (var fp in u.ForagePlaces) { fp.Cap = stock; fp.Stock = stock; }
            if (s.Tuning.Unification.P21.Deposits != 0) GenerateDeposits(s, nodesOf, halls, rawUsed, res); // P2-1: last, so nothing above moves
        }

        /// <summary>The lattice spacing between two deposit nodes of one hex and design.</summary>
        const int DepositSpacing = 2;

        /// <summary>
        /// P2-1 (D25.14, P2_TIERS_DESIGN 2.1): the secondary deposits, after every primary node, water point and forage place (their ids
        /// follow the last primary node, so the hex books' contiguous ranges and <c>Materialise</c> never see them). Buildings with a
        /// <see cref="BuildingDef.Deposit"/> in CatId order, then hexes ascending; a hex of the deposit's terrain carries it with
        /// <see cref="DepositDef.HexPermille"/>; nodes from that hex not already used, clear of the halls and the HQ vertex reservation.
        /// Keyed streams <c>deposit&lt;cat&gt;</c> per hex (no other stream moves). Regenerating deposits start at Start, finite ones at Cap.
        /// </summary>
        public static void GenerateDeposits(GodState s, List<int>[] nodesOf, List<int> halls, HashSet<int> used, HashSet<int> reserved)
        {
            var u = s.Unification; var g = s.Territory.Grid; var t = s.Tuning.Unification.UN1;
            foreach (var def in Catalogue.Buildings)
            {
                var d = def.Deposit;
                if (d == null || d.Kind == DepositKind.Primary || d.NodesPerHex == 0) continue;
                string key = "deposit" + def.CatId;
                for (int h = 0; h < nodesOf.Length; h++)
                {
                    int hex = h;
                    if (hex >= s.Board.HexTerrain.Length || (int)s.Board.TerrainAt(hex) != d.Terrain || nodesOf[h].Count == 0) continue;
                    var rng = s.Rng.Fork(key, h);
                    if (d.HexPermille < 1000 && rng.NextRange(0, 1000) >= d.HexPermille) continue;
                    var picked = Pick(g, nodesOf[h], rng, d.NodesPerHex, DepositSpacing, halls, t.StartClearance, used, reserved);
                    foreach (int n in picked)
                    {
                        used.Add(n);
                        int start = d.Kind == DepositKind.Finite ? d.Cap : System.Math.Min(d.Start, d.Cap);
                        u.RawNodes.Add(new RawNode
                        {
                            Id = u.NextRawNodeId++, Hex = h, Node = n, Ware = (short)d.Ware, Stock = start, Cap = d.Cap,
                            Kind = (byte)d.Kind, Design = def.CatId, SuppliedEver = start,
                        });
                    }
                }
            }
        }

        /// <summary>The nodes within <paramref name="radius"/> steps of a node (breadth first over neighbours, ascending node order).</summary>
        private static List<int> Within(NodeGrid g, int from, int radius)
        {
            var seen = new HashSet<int> { from }; var frontier = new List<int> { from };
            for (int r = 0; r < radius; r++)
            {
                var next = new List<int>();
                foreach (int n in frontier) for (int d = 0; d < 6; d++) { int m = g.Neighbour(n, d); if (m >= 0 && seen.Add(m)) next.Add(m); }
                frontier = next;
            }
            var all = new List<int>(seen); all.Sort(); return all;
        }

        /// <summary>The L1 collection shelter that collects a raw ware (the lowest CatId whose level 1 collects it), or null.</summary>
        public static BuildingDef CollectorOf(Ware ware)
        {
            foreach (var d in Catalogue.Buildings)
                if (d.Levels.Count > 0 && d.Levels[0].CollectWare == ware && (d.Placement == PlacementRule.Coast || d.Placement == PlacementRule.Terrain)) return d;
            return null;
        }

        /// <summary>True when the node satisfies a design's placement rule by its terrain alone (land; coast node or the hex's terrain).</summary>
        public static bool RuleFits(GodState s, BuildingDef def, int node)
        {
            var g = s.Territory.Grid;
            if (!g.IsValid(node) || !g.IsLand(node)) return false;
            if (def.Placement == PlacementRule.Coast) return UnifiedBoard.IsCoast(g, node);
            int hex = g.HexOf(node);
            return def.Placement == PlacementRule.Terrain && hex >= 0 && (int)s.Board.TerrainAt(hex) == def.PlacementArg;
        }

        /// <summary>
        /// P1 / R90 (2): every raw cluster (the raw nodes of one hex) gets at least one free node that its collection shelter's placement
        /// rule accepts within the shelter's collection radius of one of its raw nodes. When every such node holds a water point (wetland
        /// nodes are all fresh water, coast nodes salt), the nearest candidate's water point is removed (salt before fresh; ties to the
        /// lowest node id). Nodes with a forage place or raw node, or touching a hall, are never cleared. Deterministic: no draws.
        /// </summary>
        private static void GuaranteeShelterSites(GodState s, List<int> halls, HashSet<int> taken)
        {
            var u = s.Unification; var g = s.Territory.Grid;
            var waterAt = new Dictionary<int, WaterPoint>();
            foreach (var w in u.WaterPoints) if (!waterAt.ContainsKey(w.Node)) waterAt[w.Node] = w;
            foreach (var sup in u.Supply)
            {
                if (sup.NodeCount == 0) continue;
                var first = RawNodeById(u, sup.NodeFirst);
                if (first == null) continue;
                var ware = (Ware)first.Ware;
                var def = CollectorOf(ware);
                if (def == null) continue;
                int radius = def.Levels[0].CollectRadius;
                int best = -1, bestKey = int.MaxValue;
                bool free = false;
                for (int k = 0; k < sup.NodeCount && !free; k++)
                {
                    var rn = RawNodeById(u, sup.NodeFirst + k);
                    if (rn == null) continue;
                    int raw = rn.Node;
                    foreach (int n in Within(g, raw, radius))
                    {
                        int d = g.Distance(raw, n);
                        if (d > radius || taken.Contains(n) || !RuleFits(s, def, n)) continue;
                        bool nearHall = false;
                        foreach (int hq in halls) if (g.Distance(n, hq) <= 1) { nearHall = true; break; }
                        if (nearHall) continue;
                        if (!waterAt.TryGetValue(n, out var wp)) { free = true; break; }
                        int key = ((wp.Fresh ? 1 : 0) * 64 + d) * 1000000 + n;
                        if (key < bestKey) { bestKey = key; best = n; }
                    }
                }
                if (free || best < 0) continue;
                RemoveWaterPoint(s, waterAt[best].Id);
                waterAt.Remove(best);
            }
        }
    }
}
