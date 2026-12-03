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

        /// <summary>The settlement radius (<see cref="D20Tuning.HqDevRadius"/>). A city's is <see cref="RadiusOf"/>.</summary>
        public static int Radius(GodState s) => s.Tuning.Unification.D20.HqDevRadius;

        /// <summary>D25.7: the development radius of one HQ: <see cref="D20Tuning.CityDevRadius"/> for a city (<c>Hq.Citadel</c>), else
        /// <see cref="D20Tuning.HqDevRadius"/>.</summary>
        public static int RadiusOf(GodState s, Hq h) => h != null && h.Citadel ? s.Tuning.Unification.D20.CityDevRadius : s.Tuning.Unification.D20.HqDevRadius;

        /// <summary>D25.7: a hall bound to an HQ is a city at level 2 or more; keeps <c>Hq.Citadel == (hall.Level &gt;= 2)</c>. The legacy
        /// <c>Hq.Citadel</c> is authoritative for area and production weight, the hall's level for storage, sleep and fixtures.</summary>
        public static void SyncCity(GodState s, Building b)
        {
            if (b == null || b.Hq == 0 || b.Cat != HallDesign) return;
            var h = s.Territory.HqOf(b.Hq);
            if (h != null) h.Citadel = b.Level >= 2;
        }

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
            faction >= 0 && (InHqCircle(s, faction, node) || RoadRules.InCorridor(s, faction, node, s.Tuning.Unification.D20.RoadCorridor));

        /// <summary>D25.7: inside the circle of a completed own HQ, at that HQ's radius (<see cref="RadiusOf"/>; city 10, settlement 6).
        /// The legacy <c>TerritoryState.InDevArea</c> is untouched.</summary>
        public static bool InHqCircle(GodState s, int faction, int node)
        {
            var g = s.Territory.Grid;
            if (node < 0 || node >= g.Count) return false;
            foreach (var h in s.Territory.Hqs) if ((int)h.Faction == faction && !h.Site && g.InCircle(h.Node, node, RadiusOf(s, h))) return true;
            return false;
        }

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
                if (s.Tuning.Unification.D20.StartEndowMissing != 0) EndowMissing(s, b, hq);
            }
            s.Unification.Index.Reset();
        }

        /// <summary>The wares the D25.9 endowment covers (the road and HQ materials).</summary>
        public static readonly ReadOnlyArray<Ware> EndowWares = new ReadOnlyArray<Ware>(Ware.Log, Ware.Clay, Ware.Sheep, Ware.Hay);

        /// <summary>D25.9 / WP2.2 (<c>StartEndowMissing</c> 1): for each of <see cref="EndowWares"/> that no hex of the HQ's vertex produces
        /// (<see cref="HexTypes.RawOf"/>), 2 x the road's and 1 x the hall's level-1 count of it into the hall's storage bin (the founders'
        /// endowment, ProduceReason.Founder). D26.2 (<c>StartEndowMissing</c> 2, diagnostic benchmark, not the default): the same counts
        /// for all four wares, whatever the vertex hexes (a physical stock for two roads and one more HQ).</summary>
        public static void EndowMissing(GodState s, Building hall, Hq hq)
        {
            bool all = s.Tuning.Unification.D20.StartEndowMissing == 2;
            var u = s.Unification; var kinds = u.HexKinds;
            var own = new System.Collections.Generic.HashSet<Ware>();
            foreach (int h in s.Board.Topology.VertexHexes(hq.Corner)) if (kinds != null && h >= 0 && h < kinds.Length) own.Add(HexTypes.RawOf(kinds[h]));
            var road = u.Book.Building(RoadRules.RoadDesign); var hd = u.Book.Building(HallDesign);
            foreach (var w in EndowWares)
            {
                if (!all && own.Contains(w)) continue;
                int n = 2 * LevelOneCount(road, w) + LevelOneCount(hd, w);
                if (n > 0) Goods.Produce(s, null, Holder.Bin(hall.Storage), w, n, -1, 0, Owner.None, ProduceReason.Founder, 0, 0);
            }
        }

        private static int LevelOneCount(BuildingDef d, Ware w)
        {
            if (d == null || d.Levels.Count == 0) return 0;
            int n = 0; foreach (var m in d.Levels[0].Materials) if (m.Ware == w) n += m.Count;
            return n;
        }

        /// <summary>The hall bound to an HQ, or null.</summary>
        public static Building HallOf(GodState s, int hqId)
        {
            foreach (var b in s.Unification.Buildings) if (b.Hq == hqId) return b;
            return null;
        }

        /// <summary>D25 WP1: a site's progress in permille: the mean of labour done / needed and material units held / needed (each 1000
        /// when nothing is needed). Integer, deterministic.</summary>
        public static int Progress(GodState s, ConstructionSite x)
        {
            int lab = x.LabourNeed > 0 ? (int)System.Math.Min(1000L, 1000L * x.LabourDone / x.LabourNeed) : 1000;
            var def = s.Unification.Book.Building(x.Design);
            int need = 0, held = 0;
            if (def != null && x.Level >= 1 && x.Level <= def.Levels.Count)
                foreach (var m in def.Levels[x.Level - 1].Materials) { need += m.Count; held += System.Math.Min((int)m.Count, Sites.Held(s, x.Bin, m.Ware)); }
            int mat = need > 0 ? 1000 * held / need : 1000;
            return (lab + mat) / 2;
        }

        /// <summary>D25.10 / WP1.6: the idle ticks after which a site of this progress (permille) expires:
        /// <c>days x dayTicks x (1000 + ExpireProgressScale x progress) / 1000</c>. Integer; scale 0 gives the flat rule.</summary>
        public static long ExpireAfterTicks(GodState s, int days, int dayTicks, int progressPermille)
        {
            long scale = System.Math.Max(0, s.Tuning.Unification.D20.ExpireProgressScale);
            int pm = System.Math.Max(0, System.Math.Min(1000, progressPermille));
            return (long)days * dayTicks * (1000L + scale * pm) / 1000L;
        }

        /// <summary>D26.1: an upgrade site on a hall bound to an HQ (the city upgrade, L2 and on).</summary>
        public static bool CityUpgradeSite(GodState s, ConstructionSite x)
        {
            if (x == null || x.UpgradeOf == 0 || x.Design != HallDesign) return false;
            var b = Buildings.ById(s.Unification, x.UpgradeOf);
            return b != null && b.Hq != 0;
        }

        /// <summary>
        /// Once a day (HqMode 1): an unfinished HQ or road site (new, level 1), or (D26.1) an unfinished city upgrade site of an HQ hall,
        /// with no labour or material contributed for <see cref="ExpireAfterTicks"/> (<see cref="D20Tuning.HqSiteExpireDays"/> days,
        /// scaled up by its progress, D25.10) is removed and its bin spilled on the ground at the site node. An HQ site's HQ record is
        /// removed (the vertex is free again); a city site's hall keeps its level and its HQ. Other building sites never expire (today's
        /// rule). Sites in id order: deterministic.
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
                if (s.Tick - x.LastWork < (long)days * dayTicks) continue;
                bool city = CityUpgradeSite(s, x); // D26.1: an unfinished hall (city) upgrade expires the same way
                bool road = !city && x.UpgradeOf == 0 && x.Hq == 0 && RoadRules.IsRoad(s, x.Design); // D23: an idle road site expires the same way
                bool hqSite = x.UpgradeOf == 0 && x.Hq != 0;
                if (!city && !road && !hqSite) continue; // ordinary building sites and other upgrades: today's rule (never)
                int pm = Progress(s, x);
                if (s.Tick - x.LastWork < ExpireAfterTicks(s, days, dayTicks, pm)) continue; // D25.10 / WP1.6: progress-scaled
                if (!city && u.ExpiredByProgress != null) u.ExpiredByProgress[pm >= 1000 ? 4 : pm / 200]++; // D25 WP1 buckets: HQ and road sites only (comparable with earlier runs)
                if (road) u.RoadSitesExpired++;
                if (city) u.CitySitesExpired++;
                var bin = Goods.BinById(s.Population, x.Bin);
                if (bin != null)
                    for (int k = bin.Lots.Count - 1; k >= 0; k--)
                    {
                        var l = bin.Lots[k];
                        if (!l.Empty) Goods.Move(s, ev, Holder.Bin(x.Bin), l.Id, l.Count, Holder.Ground(x.Node), MoveReason.Drop, 0);
                    }
                if (Buildings.Units(s, x.Bin) == 0) Goods.RemoveBin(s, x.Bin);
                if (hqSite) TerritoryRules.RemoveHq(s, x.Hq); // D26.1: a city site's hall keeps its level and its HQ record
                u.Sites.RemoveAt(i); i--;
                if (hqSite) u.HqSitesExpired++;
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
