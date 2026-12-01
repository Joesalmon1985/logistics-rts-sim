using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// D20 (owner, R110): the Catan HQ rules of the unified sim, on the one authoritative territory system (<see cref="TerritoryState"/>
    /// HQs, <see cref="BoardTopology"/> corners). Only with <c>D20.HqMode = 1</c>.
    /// <list type="bullet">
    /// <item>An HQ is the communal hall (BLD-001, placement rule <c>Settlement</c>) on the node of a <b>legal vertex</b>: a corner where
    /// exactly three hexes meet, 1 to 3 of them land, whose node is land.</item>
    /// <item>Distance rule: no HQ or HQ site of any faction on the corner or on a corner one hex edge away.</item>
    /// <item>A completed HQ opens its faction's development area (<see cref="D20Tuning.HqDevRadius"/>); an unfinished one nothing.
    /// Every other new (level-1) building must stand inside a completed area of the placer's faction; upgrades are legal anywhere.</item>
    /// <item>Affiliation (<c>Building.Faction</c>, <c>ConstructionSite.Faction</c>, <c>Building.Hq</c>) is not ownership: nothing checks it
    /// for access, use, contribution or labour. There is no capture.</item>
    /// </list>
    /// </summary>
    public static class HqRules
    {
        public static readonly ushort HallDesign = CatId.Building(1);

        public static bool On(GodState s) => s.Unification != null && s.Tuning.Unification.D20.HqMode != 0;

        public static int Radius(GodState s) => s.Tuning.Unification.D20.HqDevRadius;

        private static bool LandHex(GodState s, int hex)
        {
            var k = s.Unification?.HexKinds;
            if (k != null && hex < k.Length) return k[hex] != HexType.Sea;
            return UnifiedBoard.IsLandHex(s.Board.Topology.Hex(hex), s.Board.Radius);
        }

        /// <summary>A legal HQ vertex: exactly three hexes, 1-3 land, and its corner node on land (the occupancy of the node is not checked here).</summary>
        public static bool LegalVertex(GodState s, int corner)
        {
            var topo = s.Board.Topology; var g = s.Territory.Grid;
            if (corner < 0 || corner >= topo.CornerCount) return false;
            var hexes = topo.VertexHexes(corner);
            if (hexes.Count != 3) return false;
            int land = 0; foreach (int h in hexes) if (LandHex(s, h)) land++;
            if (land < 1) return false;
            int node = g.CornerNode(corner);
            return node >= 0 && g.IsLand(node);
        }

        /// <summary>The legal vertex whose node this is, else -1.</summary>
        public static int VertexAt(GodState s, int node)
        {
            int c = s.Territory.Grid.CornerAtNode(node);
            return c >= 0 && LegalVertex(s, c) ? c : -1;
        }

        /// <summary>Every legal vertex (ascending corner id).</summary>
        public static System.Collections.Generic.List<int> LegalVertices(GodState s)
        {
            var l = new System.Collections.Generic.List<int>();
            var topo = s.Board.Topology;
            for (int c = 0; c < topo.CornerCount; c++) if (LegalVertex(s, c)) l.Add(c);
            return l;
        }

        /// <summary>The vertex part of a Settlement placement at a node: a legal vertex clear of every HQ and HQ site (distance rule).</summary>
        public static MotorStatus VertexStatus(GodState s, int node)
        {
            int c = VertexAt(s, node);
            if (c < 0) return MotorStatus.BadSite;
            if (s.Territory.HqNearCorner(c)) return MotorStatus.Occupied;
            return MotorStatus.Accepted;
        }

        /// <summary>The development-area part: a node inside a completed HQ area of the faction, or (D23.4) within
        /// <see cref="D20Tuning.RoadCorridor"/> steps of a node of a completed own road (the corridor).</summary>
        public static bool InArea(GodState s, int faction, int node) =>
            faction >= 0 && (s.Territory.InDevArea((Faction)faction, node, Radius(s)) || RoadRules.InCorridor(s, faction, node, s.Tuning.Unification.D20.RoadCorridor));

        /// <summary>
        /// The hall standing on each completed start HQ (game start, HqMode 1): BLD-001 on the HQ node, bound to it (<c>Building.Hq</c>) and
        /// affiliated with its faction. Called after the world is generated (the node is kept free of features).
        /// </summary>
        public static void StartHalls(GodState s)
        {
            if (!On(s)) return;
            foreach (var hq in s.Territory.Hqs)
            {
                if (hq.Site) continue;
                var b = Buildings.Create(s, null, HallDesign, 1, hq.Node, 0, 0, null, s.Tick);
                b.Faction = (int)hq.Faction; b.Hq = hq.Id;
            }
            s.Unification.Index.Reset();
        }

        /// <summary>The hall bound to an HQ, or null.</summary>
        public static Building HallOf(GodState s, int hqId)
        {
            foreach (var b in s.Unification.Buildings) if (b.Hq == hqId) return b;
            return null;
        }

        /// <summary>
        /// Once a day (HqMode 1): an unfinished HQ site (new, level 1) with no labour or material contributed for
        /// <see cref="D20Tuning.HqSiteExpireDays"/> days is removed, its bin spilled on the ground, its HQ record removed (the vertex is free
        /// again). Sites in id order: deterministic.
        /// </summary>
        public static void ExpireSites(GodState s, EventBuffer ev)
        {
            if (!On(s)) return;
            int days = s.Tuning.Unification.D20.HqSiteExpireDays;
            if (days <= 0) return;
            int dayTicks = SimCalendar.Of(s).TicksPerDay;
            if (dayTicks <= 0 || s.Tick % dayTicks != 0) return;
            var u = s.Unification;
            for (int i = 0; i < u.Sites.Count; i++)
            {
                var x = u.Sites[i];
                bool road = x.Hq == 0 && RoadRules.IsRoad(s, x.Design); // D23: an idle road site expires the same way
                if (x.Hq == 0 && !road || x.UpgradeOf != 0 || s.Tick - x.LastWork < (long)days * dayTicks) continue;
                var bin = Goods.BinById(s.Population, x.Bin);
                if (bin != null)
                    for (int k = bin.Lots.Count - 1; k >= 0; k--)
                    {
                        var l = bin.Lots[k];
                        if (!l.Empty) Goods.Move(s, ev, Holder.Bin(x.Bin), l.Id, l.Count, Holder.Ground(x.Node), MoveReason.Drop, 0);
                    }
                if (Buildings.Units(s, x.Bin) == 0) Goods.RemoveBin(s, x.Bin);
                if (!road) TerritoryRules.RemoveHq(s, x.Hq);
                u.Sites.RemoveAt(i); i--;
                if (!road) u.HqSitesExpired++;
                u.Index.Reset();
            }
        }
    }

    public static partial class UnifiedHooks
    {
        static partial void TickSites(GodState s, EventBuffer ev) { HqRules.ExpireSites(s, ev); }
    }

    public static partial class UnifiedModule
    {
        static partial void StartUN5(GodState s) { HqRules.StartHalls(s); }
    }
}
