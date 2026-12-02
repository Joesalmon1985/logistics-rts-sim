using System.Collections.Generic;

namespace God.Sim.Unified
{
    /// <summary>
    /// D23 geometry (derived, never saved): every hex edge of the board is a straight run of 13 lattice nodes (12 steps, one lattice
    /// direction) from its lower corner's node to its higher corner's node. Interior nodes (11) belong to that edge only; the midpoint
    /// (index 6) is the canonical node of a road site.
    /// </summary>
    public sealed class RoadGeometry
    {
        public const int Steps = 12;
        /// <summary>Per hex edge: its 13 nodes from corner A to corner B, or null when the edge is not a straight lattice run on the grid.</summary>
        public readonly int[][] EdgeNodes;
        /// <summary>Per node: the hex edge it is an interior node of, else -1.</summary>
        public readonly int[] EdgeOfNode;

        public RoadGeometry(BoardTopology topo, NodeGrid g)
        {
            EdgeNodes = new int[topo.HexEdgeCount][];
            EdgeOfNode = new int[g.Count];
            for (int n = 0; n < EdgeOfNode.Length; n++) EdgeOfNode[n] = -1;
            for (int e = 0; e < EdgeNodes.Length; e++)
            {
                int na = g.CornerNode(topo.HexEdgeCornerA(e)), nb = g.CornerNode(topo.HexEdgeCornerB(e));
                if (na < 0 || nb < 0) continue;
                int di = g.I(nb) - g.I(na), dj = g.J(nb) - g.J(na);
                if (di % Steps != 0 || dj % Steps != 0) continue;
                int ui = di / Steps, uj = dj / Steps;
                if (ui * ui + ui * uj + uj * uj != 1) continue;
                var nodes = new int[Steps + 1];
                bool ok = true;
                for (int k = 0; k <= Steps && ok; k++) { nodes[k] = g.Id(g.I(na) + k * ui, g.J(na) + k * uj); if (nodes[k] < 0) ok = false; }
                if (!ok) continue;
                EdgeNodes[e] = nodes;
                for (int k = 1; k < Steps; k++) EdgeOfNode[nodes[k]] = e;
            }
        }
    }

    /// <summary>
    /// D23.4 (owner): roads along hex edges in the unified sim, only with <c>D20.HqMode = 1</c>. One representation: a completed road is
    /// the legacy <see cref="Road"/> record (<see cref="TerritoryState.Roads"/>) with no flags (<c>FlagA = FlagB = 0</c>) and the 13 nodes
    /// of its edge; its interior nodes carry <see cref="TerritoryState.NodeRoad"/>. An unfinished road is a <see cref="ConstructionSite"/>
    /// of BLD-063 on the edge's midpoint and gives nothing.
    /// <list type="bullet">
    /// <item>Network of a faction: the corners reached from its completed HQs over its completed roads (ascending ids); a corner holding
    /// another faction's HQ or HQ site is reached but not passed (Catan blocking).</item>
    /// <item>A road site is legal on a land edge with no road or road site, no building or site on an interior node, and one end corner
    /// in the placer's network that holds no foreign HQ.</item>
    /// <item>A new HQ needs its vertex in the network (a completed own road reaching it); start HQs and scenario roots are put down
    /// directly.</item>
    /// <item>Completed own roads extend the development area by <see cref="D20Tuning.RoadCorridor"/> steps. D25.10: no speed bonus
    /// (<see cref="SameRoad"/> is unused since D25.10; kept for Phase 3 road-weighted pathing).</item>
    /// </list>
    /// Affiliation (<c>Road.Faction</c>) is not ownership: anyone walks any road.
    /// </summary>
    public static class RoadRules
    {
        public static readonly ushort RoadDesign = CatId.Building(63);

        public static RoadGeometry Geometry(GodState s)
        {
            var t = s.Territory;
            return t.RoadGeometryCache ?? (t.RoadGeometryCache = new RoadGeometry(s.Board.Topology, t.Grid));
        }

        public static bool IsRoad(GodState s, ushort design)
        {
            var d = s.Unification?.Book.Building(design);
            return d != null && d.Placement == PlacementRule.Road;
        }

        /// <summary>The hex edge a node is an interior node of, else -1.</summary>
        public static int EdgeAt(GodState s, int node)
        {
            var geo = Geometry(s);
            return node >= 0 && node < geo.EdgeOfNode.Length ? geo.EdgeOfNode[node] : -1;
        }

        /// <summary>The 13 nodes of a hex edge (corner A first), or null.</summary>
        public static int[] EdgeNodes(GodState s, int edge)
        {
            var geo = Geometry(s);
            return edge >= 0 && edge < geo.EdgeNodes.Length ? geo.EdgeNodes[edge] : null;
        }

        /// <summary>The midpoint node of a hex edge (the node of its road site), or -1.</summary>
        public static int Midpoint(GodState s, int edge)
        {
            var n = EdgeNodes(s, edge);
            return n != null ? n[RoadGeometry.Steps / 2] : -1;
        }

        /// <summary>A land edge: all 13 nodes on land (a coastal edge counts; an edge between two sea hexes does not).</summary>
        public static bool LandEdge(GodState s, int edge)
        {
            var n = EdgeNodes(s, edge);
            if (n == null) return false;
            var g = s.Territory.Grid;
            foreach (int v in n) if (!g.IsLand(v)) return false;
            return true;
        }

        /// <summary>The completed road on a hex edge, or null.</summary>
        public static Road RoadOn(GodState s, int edge)
        {
            var n = EdgeNodes(s, edge);
            if (n == null) return null;
            int id = s.Territory.NodeRoad[n[1]];
            return id == 0 ? null : s.Territory.RoadById(id);
        }

        /// <summary>The unfinished road site on a hex edge, or null.</summary>
        public static ConstructionSite SiteOn(GodState s, int edge)
        {
            int mid = Midpoint(s, edge);
            if (mid < 0) return null;
            foreach (var x in s.Unification.Sites) if (x.Node == mid && x.UpgradeOf == 0 && IsRoad(s, x.Design)) return x;
            return null;
        }

        /// <summary>True when the node is an interior node of a completed road or of a road site (no other building may stand there).</summary>
        public static bool OnRoad(GodState s, int node)
        {
            var t = s.Territory;
            if (node < 0 || node >= t.NodeRoad.Length) return false;
            if (t.NodeRoad[node] != 0) return true;
            int e = EdgeAt(s, node);
            return e >= 0 && SiteOn(s, e) != null;
        }

        /// <summary>The corners of a hex edge (A, B).</summary>
        public static void Corners(GodState s, int edge, out int a, out int b)
        {
            var topo = s.Board.Topology;
            a = topo.HexEdgeCornerA(edge); b = topo.HexEdgeCornerB(edge);
        }

        /// <summary>True when an HQ or HQ site of another faction stands on the corner.</summary>
        public static bool ForeignHq(GodState s, int faction, int corner)
        {
            foreach (var h in s.Territory.Hqs) if (h.Corner == corner && (int)h.Faction != faction) return true;
            return false;
        }

        /// <summary>The faction's road network: per corner, reached from a completed own HQ over completed own roads (a foreign HQ corner
        /// is reached but not passed). Deterministic: seeds and edges in ascending order.</summary>
        public static bool[] Network(GodState s, int faction)
        {
            var topo = s.Board.Topology; var t = s.Territory;
            var seen = new bool[topo.CornerCount];
            var q = new Queue<int>();
            foreach (var h in t.Hqs)
                if ((int)h.Faction == faction && !h.Site && h.Corner >= 0 && h.Corner < seen.Length && !seen[h.Corner]) { seen[h.Corner] = true; q.Enqueue(h.Corner); }
            while (q.Count > 0)
            {
                int c = q.Dequeue();
                if (ForeignHq(s, faction, c)) continue; // reached, not passed
                foreach (int e in topo.CornerHexEdges(c))
                {
                    var r = RoadOn(s, e);
                    if (r == null || (int)r.Faction != faction) continue;
                    int o = topo.HexEdgeCornerA(e) == c ? topo.HexEdgeCornerB(e) : topo.HexEdgeCornerA(e);
                    if (!seen[o]) { seen[o] = true; q.Enqueue(o); }
                }
            }
            return seen;
        }

        /// <summary>True when a completed own road (or a completed own HQ) connects the corner to the faction's network.</summary>
        public static bool Connected(GodState s, int faction, int corner)
        {
            var net = Network(s, faction);
            return corner >= 0 && corner < net.Length && net[corner];
        }

        /// <summary>
        /// The placement rule of a road site at <paramref name="node"/> (any interior node of the edge) for <paramref name="faction"/>
        /// (negative: no connection check, actor-free audits only).
        /// </summary>
        public static MotorStatus RoadStatus(GodState s, int faction, int node)
        {
            int e = EdgeAt(s, node);
            if (e < 0 || !LandEdge(s, e)) return MotorStatus.BadSite;
            var n = EdgeNodes(s, e);
            var u = s.Unification; var ix = u.Index;
            for (int k = 1; k < RoadGeometry.Steps; k++) if (!ix.Walkable(s, n[k])) return MotorStatus.BadSite;
            if (RoadOn(s, e) != null || SiteOn(s, e) != null) return MotorStatus.Occupied;
            for (int k = 1; k < RoadGeometry.Steps; k++) if (ix.Any(s, n[k], SpatialKind.Building | SpatialKind.Site)) return MotorStatus.Occupied;
            if (faction < 0) return MotorStatus.Accepted;
            Corners(s, e, out int a, out int b);
            var net = Network(s, faction);
            bool ok = net[a] && !ForeignHq(s, faction, a) || net[b] && !ForeignHq(s, faction, b);
            return ok ? MotorStatus.Accepted : MotorStatus.BadSite;
        }

        /// <summary>A road site is complete: the edge gets a completed road record of the site's faction (no unified building).</summary>
        public static Road Complete(GodState s, EventBuffer ev, ConstructionSite x)
        {
            int e = EdgeAt(s, x.Node);
            var n = EdgeNodes(s, e);
            return n == null ? null : TerritoryRules.AddEdgeRoad(s, (Faction)(x.Faction >= 0 ? x.Faction : 0), n, ev);
        }

        /// <summary>True when a step from <paramref name="a"/> to <paramref name="b"/> runs along one completed road (both interior
        /// nodes of it, or one interior and the other its end node). Unused by the motor since D25.10 (no road speed bonus).</summary>
        public static bool SameRoad(GodState s, int a, int b)
        {
            var t = s.Territory;
            if (t.Roads.Count == 0 || a < 0 || b < 0 || a >= t.NodeRoad.Length || b >= t.NodeRoad.Length) return false;
            int ra = t.NodeRoad[a], rb = t.NodeRoad[b];
            if (ra != 0 && ra == rb) return true;
            if (ra != 0 && IsEnd(t, ra, b)) return true;
            if (rb != 0 && IsEnd(t, rb, a)) return true;
            return false;
        }

        private static bool IsEnd(TerritoryState t, int road, int node)
        {
            var r = t.RoadById(road);
            return r != null && r.Nodes.Length > 0 && (r.Nodes[0] == node || r.Nodes[r.Nodes.Length - 1] == node);
        }

        /// <summary>True when the node lies within <paramref name="w"/> lattice steps of a node of a completed road of the faction.</summary>
        public static bool InCorridor(GodState s, int faction, int node, int w)
        {
            var t = s.Territory;
            if (w < 0 || t.Roads.Count == 0) return false;
            var g = t.Grid;
            if (node < 0 || node >= g.Count) return false;
            int half = RoadGeometry.Steps / 2;
            foreach (var r in t.Roads)
            {
                if ((int)r.Faction != faction || r.FlagA != 0 || r.FlagB != 0 || r.Nodes.Length != RoadGeometry.Steps + 1) continue;
                if (g.Distance(node, r.Nodes[half]) > half + 2 * w + 1) continue; // a safe bound (hex steps exceed Euclidean by at most 2/sqrt 3)
                foreach (int v in r.Nodes) if (g.InCircle(v, node, w)) return true;
            }
            return false;
        }
    }
}
