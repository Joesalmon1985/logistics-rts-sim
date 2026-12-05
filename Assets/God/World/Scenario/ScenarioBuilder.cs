using System;
using System.Collections.Generic;
using System.Linq;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;

namespace God.Train.Scenario
{
    /// <summary>One placed settlement of a developed faction.</summary>
    public sealed class SettlementPlan
    {
        /// <summary>D27 WP3 (<c>full:1</c>): buildings <see cref="ScenarioBuilder.PlaceRemaining"/> put in this settlement (after the dwellings: the 15-building quota is unchanged).</summary>
        public int Extras;
        public int Faction, Index, Corner, Hall, HallId, Room;
        public CornerCand Cand;
        public List<(ushort cat, int node, int id, int hallDist)> Buildings = new List<(ushort, int, int, int)>();
        public List<int> Founders = new List<int>();
        public List<int> ExtractorDistances = new List<int>();
        /// <summary>D20: extractors placed per adjoining productive hex group (the sea once), in group order.</summary>
        public List<int> ExtractorsPerHex = new List<int>();
        /// <summary>D20: the HQ record of this settlement (0 before D20).</summary>
        public int HqId;
        public int WaterCleared;
        public int Resources => Cand.Resources;
        /// <summary>D25.7: road links of this settlement in its faction's tree (both ends counted); the city has the most.</summary>
        public int Links;
        /// <summary>D25.7: this settlement's hall was upgraded to level 2 (Hq.Citadel): radius 10, production weight 2.</summary>
        public bool City;
        /// <summary>D25.7: dwellings placed in the faction's city because this settlement had no room left for its 15 (reported, never silent).</summary>
        public int OverflowToCity;
        /// <summary>D25.7: dwellings this city holds for other settlements of its faction (overflow received).</summary>
        public int OverflowIn;
        /// <summary>D25.7: the development radius of this settlement (city 10, settlement 6).</summary>
        public int Radius(GodState s) => HqRules.RadiusOf(s, s.Territory.HqOf(HqId));
    }

    /// <summary>What a scenario built (runner side; read by the JSON blocks, scenario-check and tests).</summary>
    public sealed partial class ScenarioReport
    {
        public ScenarioSpec Spec;
        public CornerSearch.Result Search;
        public int LandCorners, Needed;
        public SortedDictionary<string, int> Rejects = new SortedDictionary<string, int>(StringComparer.Ordinal);
        public List<SettlementPlan> Settlements = new List<SettlementPlan>();
        public bool AllLegal = true;
        /// <summary>D23: the completed roads the builder made (faction, road id, hex edge), and the link predicate it used.</summary>
        public List<(int faction, int road, int edge)> Roads = new List<(int, int, int)>();
        public Func<int, int, bool> EdgeOk;
        public List<string> Problems = new List<string>();
        /// <summary>P2-1 (D22.6, <c>deposits:1</c>): the deposit buildings placed (faction, design, node, building id) and the designs a
        /// faction's area could not take (no deposit of that design within reach of a legal node in the area).</summary>
        public List<(int faction, ushort cat, int node, int id)> DepositBuildings = new List<(int, ushort, int, int)>();
        public List<string> DepositMissing = new List<string>();
        /// <summary>P2-4/QW-B/C (D22.6, <c>metal:1</c>): the metal-working buildings placed (faction, design, node, building id).</summary>
        public List<(int faction, ushort cat, int node, int id)> MetalBuildings = new List<(int, ushort, int, int)>();
        /// <summary>P2-2 (D22.6, <c>pottery:1</c>): the pottery buildings placed (faction, design, node, building id).</summary>
        public List<(int faction, ushort cat, int node, int id)> PotteryBuildings = new List<(int, ushort, int, int)>();
        /// <summary>P2-3 (D22.6, <c>farm:1</c>): the farms placed (faction, design, node, building id).</summary>
        public List<(int faction, ushort cat, int node, int id)> FarmBuildings = new List<(int, ushort, int, int)>();
        public int Placed => Settlements.Count;
        public bool Fits => Placed == Needed && Settlements.All(x => x.Founders.Count == Spec.FoundersEach);

        /// <summary>The developed halls as (node, faction) for the settlement observer's home settlements.</summary>
        public List<(int node, int faction)> Halls => Settlements.Select(x => (x.Hall, x.Faction)).ToList();
        public HashSet<int> DevFactions => new HashSet<int>(Enumerable.Range(0, Spec.Dev));

        static readonly Ware[] RawSix = { Ware.Log, Ware.Stone, Ware.Clay, Ware.Sheep, Ware.Hay, Ware.Fish };

        public Dictionary<string, object> Faction(GodState s, int f)
        {
            var topo = s.Board.Topology;
            var mine = Settlements.Where(x => x.Faction == f).ToList();
            var cov = new SortedSet<Ware>(); foreach (var x in mine) cov.UnionWith(x.Cand.Wares);
            var intra = new List<int>();
            for (int i = 0; i < mine.Count; i++) for (int j = i + 1; j < mine.Count; j++) intra.Add(topo.CornerDistance(mine[i].Corner, mine[j].Corner));
            int inter = int.MaxValue;
            foreach (var x in mine) foreach (var o in Settlements) if (o.Faction != f) inter = Math.Min(inter, topo.CornerDistance(x.Corner, o.Corner));
            var myHex = new HashSet<int>(mine.SelectMany(x => x.Cand.AllHexes));
            var otherHex = new HashSet<int>(Settlements.Where(o => o.Faction != f).SelectMany(x => x.Cand.AllHexes));
            var procs = mine.SelectMany(x => x.Buildings).Select(b => CatId.Code(b.cat)).Where(c => ScenarioBuilder.ProcessorCodes.Contains(c)).Distinct().OrderBy(c => c, StringComparer.Ordinal).ToList();
            return new Dictionary<string, object>
            {
                ["faction"] = f, ["settlements"] = mine.Count, ["corners"] = mine.Select(x => x.Corner).ToList(),
                ["raw_coverage"] = cov.Count(w => RawSix.Contains(w)), ["raw"] = cov.Select(w => w.ToString()).ToList(),
                ["intra_corner_distance_min"] = intra.Count > 0 ? intra.Min() : 0, ["intra_corner_distance_max"] = intra.Count > 0 ? intra.Max() : 0,
                ["inter_corner_distance_min"] = inter == int.MaxValue ? -1 : inter, ["shared_hexes"] = myHex.Count(otherHex.Contains),
                ["processors"] = procs, ["founders"] = mine.Sum(x => x.Founders.Count), ["buildings"] = mine.Sum(x => x.Buildings.Count),
                ["roads"] = Roads.Count(r => r.faction == f), ["network_connected"] = NetworkConnected(s, f),
            };
        }

        /// <summary>D25.7 invariant: bound halls whose HQ's Citadel differs from (level &gt;= 2).</summary>
        public static int CitadelMismatch(GodState s)
        {
            int n = 0;
            foreach (var b in s.Unification.Buildings)
            {
                if (b.Cat != ScenarioBuilder.Hall || b.Hq == 0) continue;
                var h = s.Territory.HqOf(b.Hq);
                if (h != null && h.Citadel != (b.Level >= 2)) n++;
            }
            return n;
        }

        /// <summary>D25.7: free legal dwelling sites left inside the settlement's own radius (nearest this hall, the hall ring kept free), at the end.</summary>
        public int RoomLeft(GodState s, SettlementPlan x)
        {
            if (x.HallId == 0 || !HqRules.On(s)) return 0;
            var g = s.Territory.Grid; int r = x.Radius(s), n = 0;
            foreach (int v in CornerSearch.Within(g, x.Hall, r))
                if (g.InCircle(x.Hall, v, r) && g.Distance(v, x.Hall) > 1 && ScenarioBuilder.Nearest(s, this, x.Faction, v) == x && Sites.SiteStatus(s, ScenarioBuilder.Dwelling, v, x.Faction) == MotorStatus.Accepted) n++;
            return n;
        }

        public Dictionary<string, object> Settlement(GodState s, SettlementPlan x) => new Dictionary<string, object>
        {
            ["room_left"] = RoomLeft(s, x),
            ["faction"] = x.Faction, ["index"] = x.Index, ["corner"] = x.Corner, ["hall_node"] = x.Hall, ["hall_id"] = x.HallId,
            ["hexes"] = x.Cand.AllHexes.Select(h => s.Unification.HexKinds[h].ToString()).ToList(), ["resources"] = x.Resources,
            ["raw"] = x.Cand.Wares.Select(w => w.ToString()).ToList(), ["room"] = x.Room, ["buildings"] = x.Buildings.Count,
            ["designs"] = x.Buildings.Select(b => CatId.Code(b.cat)).ToList(), ["extractor_hall_distances"] = x.ExtractorDistances,
            ["corridor_buildings"] = HqRules.On(s) ? x.Buildings.Count(b => !s.Territory.Grid.InCircle(x.Hall, b.node, x.Radius(s))) : 0,
            ["radius"] = HqRules.On(s) ? x.Radius(s) : 0, ["city"] = x.City, ["links"] = x.Links, ["overflow_to_city"] = x.OverflowToCity, ["overflow_in"] = x.OverflowIn, ["buildings_own"] = x.Buildings.Count - x.OverflowIn,
            ["water_points_cleared"] = x.WaterCleared, ["founders"] = x.Founders.Count, ["hq_id"] = x.HqId, ["extractors_per_hex"] = x.ExtractorsPerHex,
            ["fresh_water_distance"] = s.Unification.WaterPoints.Where(w => w.Fresh).Select(w => s.Territory.Grid.Distance(w.Node, x.Hall)).DefaultIfEmpty(-1).Min(),
        };

        public Dictionary<string, object> ToJson(GodState s) { var d = ToJsonBase(s); if (Spec.Full != 0 || Spec.Stock != 0) AddD27(s, d); return d; }

        private Dictionary<string, object> ToJsonBase(GodState s) => new Dictionary<string, object>
        {
            ["spec"] = Spec.ToString(), ["developed_factions"] = Spec.Dev, ["primitive_factions"] = Spec.Prim,
            ["placed"] = Placed, ["needed"] = Needed, ["fits"] = Fits, ["all_legal"] = AllLegal, ["problems"] = Problems,
            ["land_corners"] = LandCorners, ["corner_rejects"] = Rejects, ["candidates"] = Search?.Candidates ?? 0, ["class_sizes"] = new[] { Search?.ClassA ?? 0, Search?.ClassB ?? 0 },
            ["search_mode"] = Search?.Mode ?? "", ["search_expansions"] = Search?.Expansions ?? 0, ["search_backtracks"] = Search?.Backtracks ?? 0,
            ["factions"] = Enumerable.Range(0, Spec.Dev).Select(f => Faction(s, f)).ToList(),
            ["hq_mode"] = s.Tuning.Unification.D20.HqMode, ["hqs_completed_dev"] = s.Territory.Hqs.Count(h => !h.Site && (int)h.Faction < Spec.Dev),
            ["hqs_completed_all"] = s.Territory.Hqs.Count(h => !h.Site), ["buildings_outside_area"] = OutsideArea(s),
            ["roads_dev"] = Roads.Count, ["networks_connected"] = Enumerable.Range(0, Spec.Dev).Count(f => NetworkConnected(s, f)),
            ["roads_at_foreign_hq"] = RoadsAtForeignHq(s), ["buildings_on_roads"] = OnRoads(s),
            ["cities_dev"] = Settlements.Count(x => x.City), ["cities_citadel_l2"] = Settlements.Count(x => x.City && s.Territory.HqOf(x.HqId)?.Citadel == true && Buildings.ById(s.Unification, x.HallId)?.Level == 2),
            ["citadel_level_mismatch"] = CitadelMismatch(s), ["roll_weight_max"] = HqRules.On(s) ? AllowanceRules.Weights(s).DefaultIfEmpty(0).Max() : 0,
            ["overflow_to_city"] = Settlements.Sum(x => x.OverflowToCity),
            ["settlements"] = Settlements.Select(x => Settlement(s, x)).ToList(),
        };

        /// <summary>D23: every placed HQ of the faction is in its road network (BFS from its completed HQs over its completed roads) and the
        /// network from any one of them reaches all (one component: the roads alone connect them).</summary>
        public bool NetworkConnected(GodState s, int f)
        {
            var mine = Settlements.Where(x => x.Faction == f && x.HqId != 0).ToList();
            if (mine.Count == 0) return false;
            var topo = s.Board.Topology;
            // BFS from the first HQ's corner over the faction's completed roads only
            var seen = new HashSet<int> { mine[0].Corner }; var q = new Queue<int>(); q.Enqueue(mine[0].Corner);
            while (q.Count > 0)
            {
                int c = q.Dequeue();
                if (RoadRules.ForeignHq(s, f, c)) continue;
                foreach (int e in topo.CornerHexEdges(c))
                {
                    var r = RoadRules.RoadOn(s, e);
                    if (r == null || (int)r.Faction != f) continue;
                    int o = topo.HexEdgeCornerA(e) == c ? topo.HexEdgeCornerB(e) : topo.HexEdgeCornerA(e);
                    if (seen.Add(o)) q.Enqueue(o);
                }
            }
            return mine.All(x => seen.Contains(x.Corner) && RoadRules.Connected(s, f, x.Corner));
        }

        /// <summary>D23: completed roads with an end corner holding another faction's HQ (must be 0).</summary>
        public int RoadsAtForeignHq(GodState s)
        {
            int n = 0;
            foreach (var r in Roads) { RoadRules.Corners(s, r.edge, out int a, out int b); if (RoadRules.ForeignHq(s, r.faction, a) || RoadRules.ForeignHq(s, r.faction, b)) n++; }
            return n;
        }

        /// <summary>D23: buildings of the developed settlements standing on a road node (must be 0).</summary>
        public int OnRoads(GodState s)
        {
            int n = 0;
            foreach (var x in Settlements) foreach (var b in x.Buildings) if (RoadRules.OnRoad(s, b.node)) n++;
            return n;
        }

        /// <summary>D20: buildings of the developed settlements (halls excepted) that do not stand in a completed HQ area of their faction.</summary>
        public int OutsideArea(GodState s)
        {
            if (!HqRules.On(s)) return 0;
            int n = 0;
            foreach (var x in Settlements) foreach (var b in x.Buildings) if (b.cat != ScenarioBuilder.Hall && !HqRules.InArea(s, x.Faction, b.node)) n++;
            return n;
        }

        /// <summary>Per developed settlement: living persons asleep within the settlement radius of its hall, and living persons there at all.</summary>
        public List<Dictionary<string, object>> Occupancy(GodState s)
        {
            var g = s.Territory.Grid;
            var rows = new List<Dictionary<string, object>>();
            foreach (var x in Settlements)
            {
                int r = HqRules.On(s) ? x.Radius(s) : s.Tuning.Unification.UN5.SettlementRadius; // D25.7: per HQ
                int asleep = 0, here = 0, founders = 0;
                foreach (var n in s.Population.Npcs)
                {
                    if (!n.Alive || !Bodies.IsPerson(n) || g.Distance(n.Node, x.Hall) > r) continue;
                    here++; if (n.Action.Asleep) asleep++;
                }
                foreach (int id in x.Founders) { var n = s.Population.Find(id); if (n != null && n.Alive) founders++; }
                rows.Add(new Dictionary<string, object> { ["faction"] = x.Faction, ["index"] = x.Index, ["asleep"] = asleep, ["present"] = here, ["founders_alive"] = founders });
            }
            return rows;
        }
    }

    /// <summary>
    /// D19 WP2: the developed-start builder (runner side). <see cref="Configure"/> sets the founder counts before <c>GodSim.Create</c>
    /// (the default-neutral seam <c>GameSetup.StartNpcsByFaction</c>); <see cref="Apply"/> then chooses the settlement corners, completes
    /// the buildings instantly with the sim's own placement legality (<c>Sites.SiteStatus</c>, <c>Buildings.Create</c>: empty bins, no
    /// owner, founder 0) and moves each faction's founders, 15 per settlement in id order. No faction stock, no assigned work, no draws.
    /// A null spec does nothing, so the wilderness default stays byte-identical.
    /// </summary>
    public static partial class ScenarioBuilder
    {
        public static readonly ushort Hall = CatId.Building(1), Hearth = CatId.Building(54), Dwelling = CatId.Building(8);
        /// <summary>The five processors one each per faction (carpenter, hunter's hut, sheep pen, tannery, weaving mill).</summary>
        public static readonly ushort[] Processors = { CatId.Building(55), CatId.Building(4), CatId.Building(58), CatId.Building(59), CatId.Building(38) };
        public static readonly HashSet<string> ProcessorCodes = new HashSet<string>(new[] { 54, 55, 4, 58, 59, 38 }.Select(k => CatId.Code(CatId.Building(k))));

        /// <summary>Before <c>GodSim.Create</c>: developed factions get 75 founders each, the others <paramref name="perTribe"/>.</summary>
        public static void Configure(ScenarioSpec sc, GameSetup setup, int perTribe)
        {
            if (sc == null) return;
            var a = new int[setup.FactionCount];
            for (int f = 0; f < a.Length; f++) a[f] = f < sc.Dev ? sc.FoundersPerDevFaction : perTribe;
            setup.StartNpcsByFaction = a;
        }

        /// <summary>After <c>GodSim.Create</c>, before tick 0 and before the runner's founder loop.</summary>
        public static ScenarioReport Apply(ScenarioSpec sc, GodState s)
        {
            if (sc == null) return null;
            var rep = new ScenarioReport { Spec = sc, Needed = sc.Dev * ScenarioSpec.SettlementsPerFaction };
            if (sc.Dev == 0) return rep;
            var g = s.Territory.Grid; var u = s.Unification; var topo = s.Board.Topology;
            bool hqm = HqRules.On(s);
            if (hqm)
            {
                // D20 / R110: the developed factions' own start HQs (and their halls) are removed first; their settlements are new HQs
                foreach (var hq in s.Territory.Hqs.Where(h => (int)h.Faction < sc.Dev).ToList())
                {
                    var hall = HqRules.HallOf(s, hq.Id);
                    if (hall != null) Buildings.Remove(s, null, hall);
                    TerritoryRules.RemoveHq(s, hq.Id);
                }
                u.Index.Reset();
            }
            // primitive factions keep their game starts: no settlement on or next to their HQ corner
            var blocked = new HashSet<int>();
            foreach (var hq in s.Territory.Hqs) if ((int)hq.Faction >= sc.Dev && (int)hq.Faction < sc.Total) blocked.Add(hq.Corner);
            var cands = CornerSearch.Candidates(s, blocked, out int land, rep.Rejects);
            rep.LandCorners = land;
            Func<int, int, bool> edgeOk = null;
            if (hqm) edgeOk = (a, b) => { int e = topo.HexEdgeBetween(a, b); return e >= 0 && RoadRules.LandEdge(s, e); }; // D23: links must carry roads
            rep.EdgeOk = edgeOk;
            rep.Search = CornerSearch.Choose(topo, cands, sc.Dev, edgeOk: edgeOk);
            var byCorner = cands.ToDictionary(c => c.Corner);
            for (int f = 0; f < sc.Dev; f++)
            {
                var corners = rep.Search.Groups[f];
                for (int k = 0; k < corners.Count; k++) rep.Settlements.Add(new SettlementPlan { Faction = f, Index = k, Corner = corners[k], Cand = byCorner[corners[k]], Room = byCorner[corners[k]].Room });
            }
            if (rep.Placed < rep.Needed) rep.Problems.Add("placed " + rep.Placed + " of " + rep.Needed + " settlements");

            // 1. halls: D20: a completed HQ and its hall exactly on the vertex (the sim's Settlement rule); before D20 the free node nearest the corner.
            // D23: per developed faction the lowest corner's HQ is put down as a start HQ; then a spanning tree of the group's links (BFS from
            // it, ascending corners) builds two completed roads per link (RoadRules legality) and the next HQ (its vertex now connected).
            if (hqm) for (int f = 0; f < sc.Dev; f++) BuildNetwork(s, rep, f);
            // D25.7: one city per developed faction, the settlement with the most road links (ties: most room, then the lowest corner),
            // through the sim's upgrade legality (Sites.UpgradeLegal) and the completion path (Buildings.SetLevel + HqRules.SyncCity)
            if (hqm) for (int f = 0; f < sc.Dev; f++) MakeCity(s, rep, f);
            foreach (var x in rep.Settlements)
            {
                if (hqm) continue;
                int node = CornerSearch.Within(g, x.Cand.Node, 3).Where(n => CornerSearch.Free(s, n)).DefaultIfEmpty(-1).First(); // netstandard2.1 (Unity): the same as FirstOrDefault(pred, -1)
                if (node < 0) { rep.Problems.Add("no hall node at corner " + x.Corner); rep.AllLegal = false; continue; }
                var b = Buildings.Create(s, null, Hall, 1, node, 0, 0, null, s.Tick);
                x.Hall = node; x.HallId = b.Id; x.Buildings.Add((Hall, node, b.Id, 0));
            }
            // 2. extractors: two matching collection shelters per adjoining productive hex (the sea once), near that hex's raw nodes
            var served = new HashSet<int>(); // raw node ids within collection reach of a placed shelter
            foreach (var x in rep.Settlements)
            {
                var groups = x.Cand.LandHexes.Select(h => new List<int> { h }).ToList();
                if (x.Cand.SeaHexes.Count > 0) groups.Add(new List<int>(x.Cand.SeaHexes));
                if (x.HallId == 0) continue;
                foreach (var hexes in groups)
                {
                    var ware = HexTypes.RawOf(u.HexKinds[hexes[0]]);
                    var def = World.CollectorOf(ware);
                    if (def == null) continue;
                    int placed = 0;
                    int radius = def.Levels[0].CollectRadius;
                    var raws = u.RawNodes.Where(r => r.Kind == 0 && hexes.Contains(r.Hex)).OrderBy(r => r.Id).ToList(); // P2-1: primary nodes only
                    for (int k = 0; k < 2; k++)
                    {
                        int best = -1; (int, int, int, int) bestKey = (int.MaxValue, 0, 0, 0);
                        var seen = new HashSet<int>();
                        foreach (var rn in raws)
                            foreach (int n in CornerSearch.Within(g, rn.Node, radius))
                            {
                                if (!seen.Add(n) || !World.RuleFits(s, def, n) || !CornerSearch.Free(s, n, ignoreWater: true)) continue;
                                if (hqm && (!HqRules.InArea(s, x.Faction, n) || Nearest(s, rep, x.Faction, n) != x || RoadRules.OnRoad(s, n))) continue; // D20.3 / D23: in the faction's area (corridors too), nearest this settlement, off the roads
                                var wp = World.WaterAt(u, n);
                                int fresh = raws.Count(r2 => g.Distance(r2.Node, n) <= radius && !served.Contains(r2.Id)) > 0 ? 0 : 1;
                                var key = (g.Distance(n, x.Hall), fresh, wp == null ? 0 : wp.Fresh ? 2 : 1, n);
                                if (key.CompareTo(bestKey) < 0) { bestKey = key; best = n; }
                            }
                        if (best < 0) { if (!hqm) rep.Problems.Add("no " + CatId.Code(def.CatId) + " site for settlement " + x.Faction + "/" + x.Index); break; } // D20: where the area allows (reported per hex)
                        var w0 = World.WaterAt(u, best);
                        if (w0 != null) { World.RemoveWaterPoint(s, w0.Id); u.Index.Reset(); x.WaterCleared++; }
                        if (!Place(s, rep, x, def.CatId, best)) break;
                        placed++;
                        x.ExtractorDistances.Add(g.Distance(best, x.Hall));
                        foreach (var rn in raws) if (g.Distance(rn.Node, best) <= radius) served.Add(rn.Id);
                    }
                    x.ExtractorsPerHex.Add(placed);
                }
            }
            // 2b. P2-1 (D22.6): with deposits:1, one completed building of every deposit design per developed faction
            if (sc.DepositsOn) PlaceDeposits(s, rep);
            if (sc.MetalOn) PlaceMetal(s, rep); // P2-4/QW-B/C (D22.6)
            if (sc.PotteryOn) PlacePottery(s, rep); // P2-2 (D22.6)
            if (sc.FarmOn) PlaceFarm(s, rep); // P2-3 (D22.6)
            // 3. processors: a hearth in each; the five others one per settlement by local inputs (exact best permutation); a duplicate if room
            for (int f = 0; f < sc.Dev; f++)
            {
                var mine = rep.Settlements.Where(x => x.Faction == f).ToList();
                foreach (var x in mine) PlaceInside(s, rep, x, Hearth);
                var aff = mine.Select(x => Processors.Select(p => Affinity(s, p, x)).ToArray()).ToList();
                var perm = BestPermutation(aff, Processors.Length);
                for (int k = 0; k < mine.Count; k++) if (perm[k] >= 0) PlaceInside(s, rep, mine[k], Processors[perm[k]]);
                // a processor not yet placed (fewer than five settlements) goes to the settlement with the most room left
                for (int p = 0; p < Processors.Length; p++)
                    if (!perm.Contains(p) && mine.Count > 0) PlaceInside(s, rep, mine.OrderBy(x => x.Buildings.Count).ThenBy(x => x.Index).First(), Processors[p]);
                for (int k = 0; k < mine.Count; k++)
                {
                    var x = mine[k];
                    int dup = Enumerable.Range(0, Processors.Length).Where(p => p != perm[k]).OrderByDescending(p => aff[k][p]).ThenBy(p => p).First();
                    if (x.Buildings.Count < ScenarioSpec.BuildingsPerSettlement - 1) PlaceInside(s, rep, x, Processors[dup]);
                }
            }
            // 4. dwellings up to 15 buildings
            foreach (var x in rep.Settlements)
                while (x.Buildings.Count < ScenarioSpec.BuildingsPerSettlement && PlaceInside(s, rep, x, Dwelling)) { }
            // D25.7: a settlement still short of 15 places the remainder as dwellings in its faction's city (inside the city's legal area
            // only), reported per settlement as overflow_to_city; what does not fit stays short
            if (hqm)
                foreach (var x in rep.Settlements)
                {
                    var city = rep.Settlements.FirstOrDefault(c => c.Faction == x.Faction && c.City);
                    if (city == null || city == x) continue;
                    while (x.Buildings.Count + x.OverflowToCity < ScenarioSpec.BuildingsPerSettlement && PlaceInside(s, rep, city, Dwelling, overflow: true)) { x.OverflowToCity++; city.OverflowIn++; }
                }
            // D27 WP3: full:1 places one building of every other active design per faction (site rules unchanged, refusals reported)
            if (sc.Full != 0) PlaceRemaining(s, rep);
            if (sc.Farms > 0) PlaceMoreFarms(s, rep, sc.Farms); // D28 batch 3 (R140): land for the food chain
            // 5. founders: each developed faction's founders in id order, 15 per settlement, spread on free nodes near the hall
            for (int f = 0; f < sc.Dev; f++)
            {
                var ids = s.Population.Npcs.Where(n => (int)n.Faction == f && n.Alive && Bodies.IsPerson(n)).Select(n => n.Id).OrderBy(i => i).ToList();
                var mine = rep.Settlements.Where(x => x.Faction == f).ToList();
                for (int k = 0; k < mine.Count; k++)
                {
                    var x = mine[k];
                    var spots = CornerSearch.Within(g, x.Hall, 3).Where(n => n != x.Hall && g.IsLand(n) && !u.Index.Any(s, n, SpatialKind.Building)).ToList();
                    int per = sc.FoundersEach; // D28 WP1: founders:N (default 15)
                    for (int i = 0; i < per && k * per + i < ids.Count; i++)
                    {
                        var n = s.Population.Find(ids[k * per + i]);
                        n.Node = spots.Count > 0 ? spots[i % spots.Count] : x.Hall; n.Path = null; n.PathIdx = 0;
                        x.Founders.Add(n.Id);
                    }
                }
            }
            if (sc.Stock > 0) PlaceStock(s, rep); // D27 WP3: start inputs in the halls' storage (ProduceReason.Founder, no owner)
            s.Population.IndexDirty = true;
            u.Index.MarkDirty();
            u.Index.Reset();
            return rep;
        }

        /// <summary>
        /// P2-1 (D22.6): per developed faction and every deposit design (catalogue CatId order), one completed building at the legal node
        /// (<see cref="Sites.SiteStatus"/> with the faction: inside its completed HQ area, on the design's terrain) within the design's level-1
        /// collection radius of one of that design's deposit nodes; the node nearest a settlement hall (ties: the lowest node). A design
        /// with no such node in a faction's area is reported in <see cref="ScenarioReport.DepositMissing"/> (geography, not a failure).
        /// </summary>
        public static void PlaceDeposits(GodState s, ScenarioReport rep)
        {
            var g = s.Territory.Grid; var u = s.Unification;
            foreach (var def in Catalogue.Buildings)
            {
                if (def.Deposit == null || def.Levels.Count == 0) continue;
                int radius = def.Levels[0].CollectRadius;
                var deps = u.RawNodes.Where(r => r.Kind != 0 && r.Design == def.CatId).OrderBy(r => r.Id).ToList();
                for (int f = 0; f < rep.Spec.Dev; f++)
                {
                    var mine = rep.Settlements.Where(x => x.Faction == f && x.HallId != 0).ToList();
                    int best = -1; (int, int) bestKey = (int.MaxValue, int.MaxValue); SettlementPlan at = null;
                    var seen = new HashSet<int>();
                    foreach (var rn in deps)
                        foreach (int n in CornerSearch.Within(g, rn.Node, radius))
                        {
                            if (!seen.Add(n) || Sites.SiteStatus(s, def.CatId, n, HqRules.On(s) ? f : -1) != MotorStatus.Accepted) continue;
                            if (HqRules.On(s) && !HqRules.InArea(s, f, n)) continue;
                            var x = mine.OrderBy(q => g.Distance(q.Hall, n)).ThenBy(q => q.Index).FirstOrDefault();
                            if (x == null) continue;
                            var key = (g.Distance(n, x.Hall), n);
                            if (key.CompareTo(bestKey) < 0) { bestKey = key; best = n; at = x; }
                        }
                    if (best < 0 || !Place(s, rep, at, def.CatId, best)) { rep.DepositMissing.Add(CatId.Code(def.CatId) + " faction " + f); continue; }
                    rep.DepositBuildings.Add((f, def.CatId, best, at.Buildings[at.Buildings.Count - 1].id));
                }
            }
        }

        /// <summary>P2-4/QW-B/C: the metal-working designs <c>metal:1</c> places (primitive forge, smelting works, metal workshop, helm smithy).</summary>
        public static readonly ushort[] MetalDesigns = { CatId.Building(61), CatId.Building(21), CatId.Building(17), CatId.Building(35) };

        /// <summary>
        /// P2-4/QW-B/C (D22.6): per developed faction and every active metal-working design, one completed building inside the faction's
        /// settlement with the fewest buildings (ties: the lowest index) where the sim's site rule accepts it (<c>PlaceInside</c>: in the
        /// faction's area, nearest that HQ). A design not in the active catalogue is skipped; one that finds no room is a problem.
        /// </summary>
        public static void PlaceMetal(GodState s, ScenarioReport rep) => PlaceEach(s, rep, MetalDesigns, rep.MetalBuildings);

        /// <summary>P2-2: the designs <c>pottery:1</c> places (the pottery).</summary>
        public static readonly ushort[] PotteryDesigns = { CatId.Building(56) };

        /// <summary>P2-2 (D22.6): per developed faction, one completed pottery inside one of its settlements (as <see cref="PlaceMetal"/>).</summary>
        public static void PlacePottery(GodState s, ScenarioReport rep) => PlaceEach(s, rep, PotteryDesigns, rep.PotteryBuildings);

        /// <summary>P2-3: the designs <c>farm:1</c> places (the farm, a Field on fields hexes; the seed plot is a deposit design: <c>deposits:1</c>).</summary>
        public static readonly ushort[] FarmDesigns = { CatId.Building(33) };

        /// <summary>P2-3 (D22.6): per developed faction, one completed farm inside one of its settlements where the site rule (Terrain Fields) allows (as <see cref="PlaceMetal"/>).</summary>
        public static void PlaceFarm(GodState s, ScenarioReport rep) => PlaceEach(s, rep, FarmDesigns, rep.FarmBuildings);

        /// <summary>D28 batch 3 (R140, <c>farms:N</c>): N more completed farms per developed faction, each in the settlement with the fewest
        /// farms so far (then the fewest buildings, then the lower index) where the site rule allows; a farm with no room is reported.</summary>
        public static void PlaceMoreFarms(GodState s, ScenarioReport rep, int n)
        {
            foreach (var cat in FarmDesigns)
            {
                if (Catalogue.Building(cat) == null) continue;
                for (int f = 0; f < rep.Spec.Dev; f++)
                    for (int k = 0; k < n; k++)
                    {
                        bool done = false;
                        foreach (var x in rep.Settlements.Where(q => q.Faction == f && q.HallId != 0).OrderBy(q => q.Buildings.Count(b => b.cat == cat)).ThenBy(q => q.Buildings.Count).ThenBy(q => q.Index).ToList())
                        {
                            int before = x.Buildings.Count;
                            if (!PlaceInside(s, rep, x, cat, overflow: true)) continue;
                            var b = x.Buildings[before];
                            rep.FarmBuildings.Add((f, cat, b.node, b.id));
                            done = true;
                            break;
                        }
                        if (!done) { rep.Problems.Add("farms: no room for farm " + (k + 1) + " of " + n + " in faction " + f); break; }
                    }
            }
        }

        private static void PlaceEach(GodState s, ScenarioReport rep, ushort[] designs, List<(int faction, ushort cat, int node, int id)> placed)
        {
            foreach (var cat in designs)
            {
                if (Catalogue.Building(cat) == null) continue;
                for (int f = 0; f < rep.Spec.Dev; f++)
                {
                    bool done = false;
                    foreach (var x in rep.Settlements.Where(q => q.Faction == f && q.HallId != 0).OrderBy(q => q.Buildings.Count).ThenBy(q => q.Index).ToList())
                    {
                        int before = x.Buildings.Count;
                        if (!PlaceInside(s, rep, x, cat, overflow: true)) continue;
                        var b = x.Buildings[before];
                        placed.Add((f, cat, b.node, b.id));
                        done = true;
                        break;
                    }
                    if (!done) rep.Problems.Add("no room for " + CatId.Code(cat) + " in faction " + f);
                }
            }
        }

        /// <summary>D23: the faction's settlement whose hall is nearest the node (ties: the lower index), or null.</summary>
        public static SettlementPlan Nearest(GodState s, ScenarioReport rep, int f, int node)
        {
            var g = s.Territory.Grid; SettlementPlan best = null; int bd = int.MaxValue;
            foreach (var x in rep.Settlements)
            {
                if (x.Faction != f || x.HallId == 0) continue;
                int d = g.Distance(node, x.Hall);
                if (d < bd) { bd = d; best = x; }
            }
            return best;
        }

        /// <summary>D23: puts down one settlement's completed HQ and hall through the sim's Settlement rule (<paramref name="faction"/> -1: no
        /// road connection needed, the faction's root as a start HQ).</summary>
        static bool PlaceHall(GodState s, ScenarioReport rep, SettlementPlan x, int faction)
        {
            var u = s.Unification;
            var st = Sites.SiteStatus(s, Hall, x.Cand.Node, faction);
            if (st != MotorStatus.Accepted) { rep.Problems.Add("HQ at corner " + x.Corner + ": " + st); rep.AllLegal = false; return false; }
            var hq = TerritoryRules.AddHqNoFlag(s, (Faction)x.Faction, x.Corner, null, false);
            var hb = Buildings.Create(s, null, Hall, 1, x.Cand.Node, 0, 0, null, s.Tick);
            hb.Faction = x.Faction; hb.Hq = hq.Id;
            u.Index.Reset();
            x.Hall = x.Cand.Node; x.HallId = hb.Id; x.HqId = hq.Id; x.Buildings.Add((Hall, x.Hall, hb.Id, 0));
            return true;
        }

        /// <summary>D23: one completed road on the hex edge between two corners for the faction, checked by the sim's road rule.</summary>
        static bool PlaceRoad(GodState s, ScenarioReport rep, int f, int a, int b)
        {
            int e = s.Board.Topology.HexEdgeBetween(a, b);
            if (e < 0) { rep.Problems.Add("no hex edge " + a + "-" + b); rep.AllLegal = false; return false; }
            var have = RoadRules.RoadOn(s, e);
            if (have != null && (int)have.Faction == f) return true; // two links of the tree share this edge
            var st = RoadRules.RoadStatus(s, f, RoadRules.Midpoint(s, e));
            if (st != MotorStatus.Accepted) { rep.Problems.Add("road " + a + "-" + b + " of faction " + f + ": " + st); rep.AllLegal = false; return false; }
            var r = TerritoryRules.AddEdgeRoad(s, (Faction)f, RoadRules.EdgeNodes(s, e), null);
            rep.Roads.Add((f, r.Id, e));
            s.Unification.Index.Reset();
            return true;
        }

        /// <summary>D23: a developed faction's HQs and their road network: the lowest corner first (no road needed), then BFS over the
        /// group's corner-distance-2 links in ascending corner order, two roads per link, then the HQ at the far end.</summary>
        static void BuildNetwork(GodState s, ScenarioReport rep, int f)
        {
            var topo = s.Board.Topology;
            var mine = rep.Settlements.Where(x => x.Faction == f).OrderBy(x => x.Corner).ToList();
            if (mine.Count == 0) return;
            if (!PlaceHall(s, rep, mine[0], -1)) return;
            var done = new HashSet<int> { mine[0].Corner };
            var q = new Queue<SettlementPlan>(); q.Enqueue(mine[0]);
            while (q.Count > 0)
            {
                var x = q.Dequeue();
                foreach (var y in mine)
                {
                    if (done.Contains(y.Corner) || topo.CornerDistance(x.Corner, y.Corner) != 2) continue;
                    int m = CornerSearch.Middle(topo, x.Corner, y.Corner, rep.EdgeOk);
                    if (m < 0) continue;
                    if (!PlaceRoad(s, rep, f, x.Corner, m) || !PlaceRoad(s, rep, f, m, y.Corner)) continue;
                    done.Add(y.Corner); x.Links++; y.Links++;
                    if (PlaceHall(s, rep, y, f)) q.Enqueue(y);
                }
            }
            foreach (var y in mine) if (!done.Contains(y.Corner)) { rep.Problems.Add("settlement at corner " + y.Corner + " not connected by road"); rep.AllLegal = false; }
        }

        /// <summary>D25.7: the faction's city: its settlement with the most road links (ties: most room, then the lowest corner), upgraded to
        /// BLD-001 level 2 when the sim's upgrade rule allows it (HqMode 1, the hall bound to a completed HQ, level 1, operational).</summary>
        static void MakeCity(GodState s, ScenarioReport rep, int f)
        {
            var x = rep.Settlements.Where(y => y.Faction == f && y.HallId != 0).OrderByDescending(y => y.Links).ThenByDescending(y => y.Room).ThenBy(y => y.Corner).FirstOrDefault();
            if (x == null) return;
            var st = Sites.UpgradeLegal(s, Hall, 2, x.HallId);
            if (st != MotorStatus.Accepted) { rep.Problems.Add("city at corner " + x.Corner + ": " + st); rep.AllLegal = false; return; }
            var b = Buildings.ById(s.Unification, x.HallId);
            Buildings.SetLevel(s, b, 2);
            HqRules.SyncCity(s, b);
            s.Unification.Index.Reset();
            x.City = true;
        }

        /// <summary>Distinct recipe inputs of a processor that are raw wares collected at the settlement's own hexes.</summary>
        public static int Affinity(GodState s, ushort cat, SettlementPlan x)
        {
            var def = s.Unification.Book.Building(cat);
            if (def == null) return 0;
            var ins = new HashSet<Ware>();
            foreach (var r in def.Recipes) foreach (var q in r.Inputs) ins.Add(q.Ware);
            return ins.Count(x.Cand.Wares.Contains);
        }

        /// <summary>The assignment of designs to settlements (one each, every design at most once) with the largest summed affinity; ties: the lexicographically first.</summary>
        public static int[] BestPermutation(List<int[]> aff, int designs)
        {
            int n = aff.Count; var best = new int[n]; for (int i = 0; i < n; i++) best[i] = -1;
            int bestSum = -1; var cur = new int[n]; var used = new bool[designs];
            void Rec(int i, int sum)
            {
                if (i == n) { if (sum > bestSum) { bestSum = sum; Array.Copy(cur, best, n); } return; }
                for (int p = 0; p < designs; p++)
                {
                    if (used[p]) continue;
                    used[p] = true; cur[i] = p; Rec(i + 1, sum + aff[i][p]); used[p] = false;
                }
                if (n > designs) { cur[i] = -1; Rec(i + 1, sum); }
            }
            Rec(0, 0);
            return best;
        }

        internal static bool Place(GodState s, ScenarioReport rep, SettlementPlan x, ushort cat, int node)
        {
            var st = Sites.SiteStatus(s, cat, node, HqRules.On(s) ? x.Faction : -1); // D20: inside a completed own-faction HQ area
            if (st != MotorStatus.Accepted) { rep.AllLegal = false; rep.Problems.Add(CatId.Code(cat) + " at " + node + ": " + st); return false; }
            var b = Buildings.Create(s, null, cat, 1, node, 0, 0, null, s.Tick);
            if (HqRules.On(s)) b.Faction = x.Faction; // D20 affiliation (not ownership)
            s.Unification.Index.Reset();
            x.Buildings.Add((cat, node, b.Id, s.Territory.Grid.Distance(node, x.Hall)));
            return true;
        }

        /// <summary>An in-settlement building at the legal node nearest the hall (within the settlement radius); false when none is left.</summary>
        internal static bool PlaceInside(GodState s, ScenarioReport rep, SettlementPlan x, ushort cat, bool overflow = false)
        {
            if (x.HallId == 0) return false;
            var g = s.Territory.Grid; bool hqm = HqRules.On(s); int r = hqm ? x.Radius(s) : s.Tuning.Unification.UN5.SettlementRadius; // D25.7: per HQ
            int reach = hqm ? Math.Max(r, RoadGeometry.Steps + s.Tuning.Unification.D20.RoadCorridor) : r; // D23: the corridors of its roads too
            foreach (int n in CornerSearch.Within(g, x.Hall, reach))
            {
                if (hqm && (!HqRules.InArea(s, x.Faction, n) || g.Distance(n, x.Hall) <= 1 || Nearest(s, rep, x.Faction, n) != x)) continue; // D20/D23: in the faction's area (circle or corridor) nearest this HQ, the hall's ring kept free
                if (Sites.SiteStatus(s, cat, n, hqm ? x.Faction : -1) == MotorStatus.Accepted) return Place(s, rep, x, cat, n);
            }
            if (cat != Dwelling && !overflow) rep.Problems.Add("no room for " + CatId.Code(cat) + " in settlement " + x.Faction + "/" + x.Index);
            return false;
        }
    }
}
