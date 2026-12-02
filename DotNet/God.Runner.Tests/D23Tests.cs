using System.Collections.Generic;
using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Learning;
using God.Sim.Population;
using God.Sim.Unified;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;
using TargetKind = God.Sim.Unified.TargetKind;

namespace God.Runner.Tests
{
    /// <summary>D23 Slice 1 (owner D23.1-D23.4, 8): roads on hex edges as the legacy territory road record, their legality (connection to
    /// the faction's network, Catan blocking), completion from materials and labour, no benefit while unfinished, the HQ connection rule,
    /// the corridor extension of the development area, the road step bonus, the developed scenarios' road networks, and a sheep as an
    /// HQ material.</summary>
    [Parallelizable(ParallelScope.None)]
    public class D23Tests
    {
        static readonly ushort Hall = HqRules.HallDesign, Road = RoadRules.RoadDesign, Dwelling = CatId.Building(8);

        static PrimitiveFixture Hq(ulong seed = 31, int per = 3)
        {
            var f = PrimitiveFixture.Create(seed, per, t => { t.Population.CarryWeight = 40; t.Unification.UN5.CarryStrength = 40; t.Unification.D20.HqMode = 1; });
            Rest(f);
            return f;
        }

        static void Know(PrimitiveFixture f, Npc a, ushort design) => Knowledge.Learn(f.Rec(a).Brain, KnowledgeKind.Design, CatId.Row(design));

        static void Stand(PrimitiveFixture f, Npc a, int node)
        {
            var g = f.Grid;
            for (int d = 0; d < 6; d++)
            {
                int w = g.Neighbour(node, d);
                if (w < 0 || !g.IsLand(w) || !Motor.Passable(f.S, w)) continue;
                int back = -1; for (int k = 0; k < 6; k++) if (g.Neighbour(w, k) == node) back = k;
                f.Place(a, w, (byte)back);
                return;
            }
            Assert.Fail("no place to stand next to " + node);
        }

        static int Edge(PrimitiveFixture f, int a, int b) => f.S.Board.Topology.HexEdgeBetween(a, b);

        /// <summary>A link from a completed HQ of the faction: (HQ corner, middle corner, far corner) with both edges land, both roads legal
        /// now (actor-free) and the far corner a free legal vertex; ascending corners.</summary>
        public static (int c, int m, int p) Link(GodState s, int faction)
        {
            var topo = s.Board.Topology; var g = s.Territory.Grid;
            foreach (var h in s.Territory.Hqs.Where(h => (int)h.Faction == faction && !h.Site).OrderBy(h => h.Corner))
                foreach (int m in topo.CornerNeighbours(h.Corner))
                {
                    int e1 = topo.HexEdgeBetween(h.Corner, m);
                    if (!RoadRules.LandEdge(s, e1) || RoadRules.RoadStatus(s, -1, RoadRules.Midpoint(s, e1)) != MotorStatus.Accepted) continue;
                    foreach (int p in topo.CornerNeighbours(m))
                    {
                        if (p == h.Corner || topo.CornerDistance(h.Corner, p) != 2) continue;
                        int e2 = topo.HexEdgeBetween(m, p);
                        if (!RoadRules.LandEdge(s, e2) || RoadRules.RoadStatus(s, -1, RoadRules.Midpoint(s, e2)) != MotorStatus.Accepted) continue;
                        if (!HqRules.LegalVertex(s, p) || HqRules.VertexStatus(s, g.CornerNode(p)) != MotorStatus.Accepted) continue;
                        if (Sites.SiteStatus(s, Hall, g.CornerNode(p), -1) != MotorStatus.Accepted) continue;
                        return (h.Corner, m, p);
                    }
                }
            Assert.Fail("no road link from a completed HQ of faction " + faction);
            return (-1, -1, -1);
        }

        /// <summary>D23 test support (also for D20Tests): a free legal vertex two completed own roads away from a completed HQ of the
        /// faction (the roads are put down directly); returns its node.</summary>
        public static int ConnectedVertex(PrimitiveFixture f, int faction)
        {
            var (c, m, p) = Link(f.S, faction);
            TerritoryRules.AddEdgeRoad(f.S, (Faction)faction, RoadRules.EdgeNodes(f.S, Edge(f, c, m)), null);
            TerritoryRules.AddEdgeRoad(f.S, (Faction)faction, RoadRules.EdgeNodes(f.S, Edge(f, m, p)), null);
            f.U.Index.Reset();
            return f.Grid.CornerNode(p);
        }

        /// <summary>Places a road site through the resolver (USE of the road's place row on an interior node), standing next to it.</summary>
        static ConstructionSite PlaceRoadSite(PrimitiveFixture f, Npc a, int edge, int k = 3)
        {
            var n = RoadRules.EdgeNodes(f.S, edge);
            Know(f, a, Road); Stand(f, a, n[k]);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Placement, n[k]), design: Road), "place a road site");
            var x = f.U.Sites.Single(s => s.Design == Road && s.Node == n[6]);
            Stand(f, a, n[6]); // within touch of the site (its bin) for contributions and labour
            return x;
        }

        static int StepTicksFrom(PrimitiveFixture f, Npc a, int from, int to)
        {
            var g = f.Grid; int dir = -1;
            for (int d = 0; d < 6; d++) if (g.Neighbour(from, d) == to) dir = d;
            Assert.GreaterOrEqual(dir, 0);
            f.Place(a, from, (byte)dir);
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(f.C(Prim.StepForward, a, default)), "step " + from + "->" + to + " dir " + dir + " stepnode " + Motor.StepNode(g, from, (byte)dir, Prim.StepForward) + " passable " + Motor.Passable(f.S, to) + " busy " + f.Rec(a).ActionKind + " bld " + string.Join(",", f.U.Buildings.Where(b => b.Node == to).Select(b => b.Cat)) + " land " + g.IsLand(to) + " road " + f.S.Territory.NodeRoad[to]);
            int k = 0;
            while (a.Node == from && k < 200) { f.Step(); k++; }
            Assert.AreEqual(to, a.Node);
            return k;
        }

        // ---------------- geometry ----------------

        [Test]
        public void D23_Geometry_EveryHexEdgeIsAStraight12StepRun()
        {
            var f = Hq();
            var topo = f.S.Board.Topology; var g = f.Grid;
            var seen = new HashSet<int>(); int edges = 0;
            for (int e = 0; e < topo.HexEdgeCount; e++)
            {
                int na = g.CornerNode(topo.HexEdgeCornerA(e)), nb = g.CornerNode(topo.HexEdgeCornerB(e));
                var n = RoadRules.EdgeNodes(f.S, e);
                if (na < 0 || nb < 0) { Assert.IsNull(n); continue; }
                Assert.IsNotNull(n, "edge " + e + " has its 13 nodes");
                edges++;
                Assert.AreEqual(13, n.Length); Assert.AreEqual(na, n[0]); Assert.AreEqual(nb, n[12]);
                for (int k = 1; k <= 12; k++) Assert.AreEqual(1, g.Distance(n[k - 1], n[k]));
                Assert.AreEqual(12, g.Distance(na, nb), "a straight run");
                for (int k = 1; k < 12; k++) { Assert.IsTrue(seen.Add(n[k]), "interior node of one edge only"); Assert.AreEqual(e, RoadRules.EdgeAt(f.S, n[k])); }
                Assert.AreEqual(n[6], RoadRules.Midpoint(f.S, e));
                Assert.AreEqual(-1, RoadRules.EdgeAt(f.S, na), "a corner node is no interior node");
            }
            Assert.Greater(edges, 100);
        }

        // ---------------- legality, completion, no benefit while unfinished ----------------

        [Test]
        public void D23_RoadLegality_Connection_Blocking_Occupancy_AndCompletion()
        {
            var f = Hq();
            var t = f.S.Territory; var topo = f.S.Board.Topology; var g = f.Grid;
            var (c, m, p) = Link(f.S, 0);
            int e1 = Edge(f, c, m), e2 = Edge(f, m, p);
            var n1 = RoadRules.EdgeNodes(f.S, e1);
            Assert.AreEqual(MotorStatus.Accepted, Sites.SiteStatus(f.S, Road, n1[2], 0), "an own completed HQ corner connects");
            Assert.AreEqual(MotorStatus.BadSite, Sites.SiteStatus(f.S, Road, n1[2], 1), "another faction is not connected there");
            Assert.AreEqual(MotorStatus.BadSite, Sites.SiteStatus(f.S, Road, RoadRules.Midpoint(f.S, e2), 0), "disconnected");
            Assert.AreEqual(MotorStatus.BadSite, Sites.SiteStatus(f.S, Road, g.CornerNode(c), 0), "a corner node is no road node");
            // a sea edge is no road site
            int sea = Enumerable.Range(0, topo.HexEdgeCount).First(e => RoadRules.EdgeNodes(f.S, e) != null && !RoadRules.LandEdge(f.S, e) && RoadRules.EdgeNodes(f.S, e).Skip(1).Take(11).All(v => !g.IsLand(v)));
            Assert.AreEqual(MotorStatus.BadSite, Sites.SiteStatus(f.S, Road, RoadRules.Midpoint(f.S, sea), -1), "a sea edge");
            Assert.AreEqual(MotorStatus.Disabled, HqModeZeroStatus(n1[2]), "no roads without HQ mode");

            // a road site (through the resolver): it sits on the midpoint, blocks the edge and building on its nodes, and gives nothing
            var a = f.People().First(x => (int)x.Faction == 0);
            var x1 = PlaceRoadSite(f, a, e1);
            Assert.AreEqual(n1[6], x1.Node); Assert.AreEqual(0, x1.Faction);
            Assert.AreEqual(MotorStatus.Occupied, Sites.SiteStatus(f.S, Road, n1[9], 0), "a road site on the edge");
            Assert.AreEqual(MotorStatus.Occupied, Sites.SiteStatus(f.S, Dwelling, n1[3], 0), "no building on a road site's node");
            Assert.AreEqual(MotorStatus.BadSite, Sites.SiteStatus(f.S, Road, RoadRules.Midpoint(f.S, e2), 0), "an unfinished road connects nothing");
            Assert.AreEqual(0, t.Roads.Count);
            Assert.IsFalse(RoadRules.SameRoad(f.S, n1[3], n1[4]), "an unfinished road gives no speed");
            // missing materials: labour alone completes nothing
            for (int i = 0; i < 4; i++) { Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Site, x1.Id))); }
            Assert.IsTrue(f.U.Sites.Contains(x1), "labour done, no materials: no road");
            for (int k = 0; k < 3; k++) { Rest(f); int log = Give(f, a, Ware.Log, 1); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Site, x1.Id), src: log)); }
            for (int k = 0; k < 2; k++) { Rest(f); int clay0 = Give(f, a, Ware.Clay, 1); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Site, x1.Id), src: clay0)); }
            Assert.IsTrue(f.U.Sites.Contains(x1), "D25.6: 3 log + 2 clay of 3: no road yet");
            Rest(f);
            int buildings = f.U.Buildings.Count;
            int clay = Give(f, a, Ware.Clay, 1); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Site, x1.Id), src: clay));
            Assert.IsFalse(f.U.Sites.Contains(x1), "3 log + 3 clay + 120 labour: complete");
            var r = t.Roads.Single();
            Assert.AreEqual(0, r.FlagA); Assert.AreEqual(0, r.FlagB); Assert.AreEqual((Faction)0, r.Faction);
            CollectionAssert.AreEqual(n1, r.Nodes);
            for (int k = 1; k < 12; k++) Assert.AreEqual(r.Id, t.NodeRoad[n1[k]]);
            Assert.AreEqual(0, t.NodeRoad[n1[0]]); Assert.AreEqual(0, t.NodeRoad[n1[12]]);
            Assert.AreEqual(buildings, f.U.Buildings.Count, "a road is no unified building");
            Assert.AreEqual(1, f.Of<SiteCompleted>().Count(e => e.Design == Road && e.Building == 0));
            Assert.AreEqual(1, f.Of<RoadBuilt>().Count(e => e.RoadId == r.Id));
            Assert.AreEqual(6, f.Of<Consumed>().Where(e => e.Reason == ConsumeReason.Built && e.RefId == x1.Id).Sum(e => e.Count), "3 log and 3 clay consumed Built");
            // the completed road connects the next edge; the same edge is occupied; a building on its node is refused
            Assert.AreEqual(MotorStatus.Accepted, Sites.SiteStatus(f.S, Road, RoadRules.Midpoint(f.S, e2), 0), "connected through the completed road");
            Assert.AreEqual(MotorStatus.Occupied, Sites.SiteStatus(f.S, Road, n1[5], 0), "a road on the edge");
            Assert.AreEqual(MotorStatus.Occupied, Sites.SiteStatus(f.S, Dwelling, n1[3], 0), "no building on a road node");
            Assert.IsTrue(RoadRules.Network(f.S, 0)[m]);
            // Catan blocking: another faction's HQ (or HQ site) on the middle corner: reached but not passed
            var foreign = TerritoryRules.AddHqNoFlag(f.S, (Faction)1, m, null, true);
            Assert.IsTrue(RoadRules.Network(f.S, 0)[m], "reached");
            Assert.AreEqual(MotorStatus.BadSite, Sites.SiteStatus(f.S, Road, RoadRules.Midpoint(f.S, e2), 0), "a foreign HQ corner blocks");
            TerritoryRules.RemoveHq(f.S, foreign.Id);
            Assert.AreEqual(MotorStatus.Accepted, Sites.SiteStatus(f.S, Road, RoadRules.Midpoint(f.S, e2), 0));
            Assert.IsEmpty(Bad(f));
        }

        static MotorStatus HqModeZeroStatus(int node)
        {
            var f0 = PrimitiveFixture.Create(31, 3);
            return Sites.SiteStatus(f0.S, Road, node, 0);
        }

        // ---------------- the HQ connection rule ----------------

        [Test]
        public void D23_NewHq_NeedsACompletedOwnRoadToItsVertex()
        {
            var f = Hq();
            var g = f.Grid;
            var (c, m, p) = Link(f.S, 0);
            int pn = g.CornerNode(p);
            Assert.AreEqual(MotorStatus.Accepted, Sites.SiteStatus(f.S, Hall, pn, -1), "a free legal vertex (actor-free)");
            Assert.AreEqual(MotorStatus.BadSite, Sites.SiteStatus(f.S, Hall, pn, 0), "no road: not connected");
            TerritoryRules.AddEdgeRoad(f.S, (Faction)0, RoadRules.EdgeNodes(f.S, Edge(f, c, m)), null);
            Assert.AreEqual(MotorStatus.BadSite, Sites.SiteStatus(f.S, Hall, pn, 0), "one road of two");
            // a road site on the second edge connects nothing
            var a = f.People().First(x => (int)x.Faction == 0);
            PlaceRoadSite(f, a, Edge(f, m, p));
            Assert.AreEqual(MotorStatus.BadSite, Sites.SiteStatus(f.S, Hall, pn, 0), "an unfinished road");
            f.U.Sites.RemoveAll(x => x.Design == Road); f.U.Index.Reset();
            TerritoryRules.AddEdgeRoad(f.S, (Faction)0, RoadRules.EdgeNodes(f.S, Edge(f, m, p)), null);
            Assert.AreEqual(MotorStatus.Accepted, Sites.SiteStatus(f.S, Hall, pn, 0), "two completed own roads");
            Assert.AreEqual(MotorStatus.BadSite, Sites.SiteStatus(f.S, Hall, pn, 1), "another faction's roads do not connect it");
            // the distance rule holds: the middle corner is next to the HQ
            Assert.AreNotEqual(MotorStatus.Accepted, Sites.SiteStatus(f.S, Hall, g.CornerNode(m), 0), "distance rule");
        }

        // ---------------- the hall from log, clay, a sheep and hay ----------------

        [Test]
        public void D23_Hall_CompletesFromLogClaySheepHay_TheSheepConsumedBuilt()
        {
            var f = Hq();
            var t = f.S.Territory;
            int v = ConnectedVertex(f, 0);
            var a = f.People().First(x => (int)x.Faction == 0);
            Know(f, a, Hall); Stand(f, a, v);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Placement, v), design: Hall));
            var x = f.U.Sites.Single(s => s.Design == Hall);
            Assert.AreEqual(600, x.LabourNeed);
            Assert.IsTrue(UnifiedGoods.Led(Ware.Sheep), "a sheep is led, carried with empty hands");
            int sheep = Give(f, a, Ware.Sheep, 1);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Site, x.Id), src: sheep), "the sheep is contributed");
            Assert.AreEqual(0, CarryCount(a, Ware.Sheep));
            Assert.AreEqual(1, Sites.Held(f.S, x.Bin, Ware.Sheep), "the sheep is in the site bin");
            // D25.6: 5 of each; every sheep is led on its own
            for (int k = 1; k < 5; k++) { Rest(f); int sh = Give(f, a, Ware.Sheep, 1); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Site, x.Id), src: sh), "sheep " + k); }
            foreach (var w in new[] { Ware.Log, Ware.Clay, Ware.Hay }) for (int k = 0; k < 5; k++) { Rest(f); int lot = Give(f, a, w, 1); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Site, x.Id), src: lot), "contribute " + w); }
            Assert.AreEqual(5, Sites.Held(f.S, x.Bin, Ware.Sheep));
            Assert.IsTrue(f.U.Sites.Any(s => s.Id == x.Id), "materials alone complete nothing");
            int units = 0;
            while (f.U.Sites.Any(s => s.Id == x.Id)) { Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Site, x.Id))); Assert.Less(++units, 100); }
            Assert.AreEqual(20, units, "600 labour ticks in 30-tick units");
            Assert.IsFalse(t.HqOf(x.Hq).Site, "the HQ is complete");
            Assert.AreEqual(5, f.Of<Consumed>().Where(e => e.Reason == ConsumeReason.Built && e.Ware == Ware.Sheep && e.RefId == x.Id).Sum(e => e.Count), "five sheep consumed Built");
            Assert.AreEqual(20, f.Of<Consumed>().Where(e => e.Reason == ConsumeReason.Built && e.RefId == x.Id).Sum(e => e.Count), "D25.6: 5 log + 5 clay + 5 sheep + 5 hay");
            Assert.IsEmpty(Bad(f));
        }

        // ---------------- areas: radius 6 and the corridor ----------------

        [Test]
        public void D23_Radius6_AndTheCorridorOfACompletedOwnRoad()
        {
            var f = Hq();
            var t = f.S.Territory; var g = f.Grid;
            Assert.AreEqual(6, HqRules.Radius(f.S)); Assert.AreEqual(2, f.S.Tuning.Unification.D20.RoadCorridor);
            var h0 = t.Hqs.First(h => (int)h.Faction == 0 && !h.Site);
            int in6 = g.CircleNodes(h0.Node, 7).First(n => g.InCircle(h0.Node, n, 6) && !g.InCircle(h0.Node, n, 5));
            int out7 = g.CircleNodes(h0.Node, 7).First(n => !g.InCircle(h0.Node, n, 6) && !HqRules.InArea(f.S, 1, n));
            Assert.IsTrue(HqRules.InArea(f.S, 0, in6), "radius 6 in"); Assert.IsFalse(HqRules.InArea(f.S, 0, out7), "7 out");

            var (c, m, p) = Link(f.S, 0);
            var road = RoadRules.EdgeNodes(f.S, Edge(f, c, m));
            int D2(int n) => road.Min(v => { int di = g.I(n) - g.I(v), dj = g.J(n) - g.J(v); return di * di + di * dj + dj * dj; });
            var near = g.CircleNodes(g.CornerNode(m), 4).Where(n => g.IsLand(n) && !t.InDevArea((Faction)0, n, 6) && !HqRules.InArea(f.S, 1, n)).ToList();
            int w2 = near.First(n => D2(n) == 4), w3 = near.First(n => D2(n) > 4 && D2(n) <= 9);
            Assert.IsFalse(HqRules.InArea(f.S, 0, w2), "no road yet");
            TerritoryRules.AddEdgeRoad(f.S, (Faction)1, road, null);
            Assert.IsFalse(HqRules.InArea(f.S, 0, w2), "another faction's road gives nothing");
            t.Roads.Clear(); for (int k = 1; k < 12; k++) t.NodeRoad[road[k]] = 0;
            TerritoryRules.AddEdgeRoad(f.S, (Faction)0, road, null); f.U.Index.Reset();
            Assert.IsTrue(HqRules.InArea(f.S, 0, w2), "within 2 of the completed own road");
            Assert.IsFalse(HqRules.InArea(f.S, 0, w3), "3 away: outside");
            Assert.IsFalse(HqRules.InArea(f.S, 1, w2), "own faction only");
            Assert.AreEqual(MotorStatus.Occupied, Sites.SiteStatus(f.S, Dwelling, road[10], 0), "the road's own node is refused");
            int legal = near.FirstOrDefault(n => D2(n) <= 4 && D2(n) > 0 && Sites.SiteStatus(f.S, Dwelling, n, 0) == MotorStatus.Accepted, -1);
            Assert.GreaterOrEqual(legal, 0, "a dwelling fits in the corridor");
            Assert.AreEqual(MotorStatus.BadSite, Sites.SiteStatus(f.S, Dwelling, legal, 1));
        }

        [Test]
        public void D23_Radius6_Extractor_PlaceContributeLabour_ThenCollect()
        {
            // D25 WP0 item 4 (mechanical coverage at the default radius 6): an extractor placed legally inside a faction's radius-6 start
            // area, within its collect radius of a raw node, is contributed and laboured to completion through the motor, then collects
            var f = Hq();
            var g = f.Grid;
            Assert.AreEqual(6, HqRules.Radius(f.S));
            ushort woodcutter = CatId.Building(5);
            var def = f.U.Book.Building(woodcutter);
            var l1 = def.Levels[0];
            Assert.AreEqual(Ware.Log, l1.CollectWare);
            int site = -1; RawNode raw = null;
            foreach (var r in f.U.RawNodes.Where(r => r.Ware == (short)Ware.Log).OrderBy(r => r.Id))
            {
                site = g.CircleNodes(r.Node, l1.CollectRadius).OrderBy(n => n).FirstOrDefault(n => n != r.Node && g.Distance(n, r.Node) <= l1.CollectRadius
                    && HqRules.InArea(f.S, 0, n) && World.RuleFits(f.S, def, n) && Sites.SiteStatus(f.S, woodcutter, n, 0) == MotorStatus.Accepted, -1);
                if (site >= 0) { raw = r; break; }
            }
            Assert.GreaterOrEqual(site, 0, "a legal woodcutter site inside faction 0's radius-6 area within reach of a log node");
            var a = f.People().First(x => (int)x.Faction == 0);
            Know(f, a, woodcutter); Stand(f, a, site);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Placement, site), design: woodcutter), "place the extractor");
            var x = f.U.Sites.Single(s => s.Design == woodcutter && s.Node == site);
            foreach (var m in l1.Materials)
                for (int k = 0; k < m.Count; k++) { Rest(f); int lot = Give(f, a, m.Ware, 1); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Site, x.Id), src: lot), "contribute " + m.Ware); }
            int units = 0;
            while (f.U.Sites.Any(s => s.Id == x.Id)) { Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Site, x.Id)), "labour"); Assert.Less(++units, 200); }
            var b = f.U.Buildings.Single(y => y.Cat == woodcutter && y.Node == site);
            Assert.AreEqual(1, b.Level);
            // collect: stock 1 on the raw node, the collector beside it; the unit is carried and deposited in the extractor
            if (raw.Stock < 1) Materialise(f, raw, 1 - raw.Stock);
            int stock = raw.Stock;
            Rest(f); Stand(f, a, raw.Node);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.RawNode, raw.Id)), "collect");
            Assert.AreEqual(stock - 1, raw.Stock);
            int log = CarryLot(a, Ware.Log);
            Assert.Greater(log, 0, "the log is carried");
            Rest(f); Stand(f, a, site);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, b.Id), src: log, slot: 1), "deposit into the extractor");
            Assert.AreEqual(1, BinCount(f, b.Storage, Ware.Log), "1 log in the building");
            Assert.IsEmpty(Bad(f));
        }

        // ---------------- D25.10: no road speed ----------------

        [Test]
        public void D25_NoRoadSpeed_StepTicks6OnAndBesideACompletedRoad_HaulStillSlows()
        {
            var f = Hq();
            var g = f.Grid;
            var (c, m, p) = Link(f.S, 0);
            var n = RoadRules.EdgeNodes(f.S, Edge(f, c, m));
            var a = f.Person(0); SendAway(f, n[6], a);
            int stepT = f.S.Tuning.Unification.UN2.StepTicks, roadT = f.S.Tuning.Unification.UN2.RoadStepTicks;
            Assert.AreEqual(6, stepT); Assert.AreEqual(4, roadT, "the tuning value predates D23 and stays; the motor no longer uses it");
            Assert.AreEqual(stepT, StepTicksFrom(f, a, n[4], n[5]), "no road yet");
            TerritoryRules.AddEdgeRoad(f.S, (Faction)0, n, null); f.U.Index.Reset();
            Assert.AreEqual(stepT, StepTicksFrom(f, a, n[4], n[5]), "D25.10: along the road, no bonus");
            bool mAtB = n[12] == g.CornerNode(m); // the middle corner (no hall) is the free end
            Assert.AreEqual(stepT, mAtB ? StepTicksFrom(f, a, n[11], n[12]) : StepTicksFrom(f, a, n[1], n[0]), "D25.10: onto its end corner, no bonus");
            // beside the road: a neighbour of n[5] not on the road, stepping to another node off it
            int off = -1, off2 = -1;
            for (int d = 0; d < 6 && off2 < 0; d++)
            {
                int o = g.Neighbour(n[5], d);
                if (o < 0 || !g.IsLand(o) || n.Contains(o)) continue;
                for (int d2 = 0; d2 < 6; d2++) { int o2 = g.Neighbour(o, d2); if (o2 >= 0 && g.IsLand(o2) && !n.Contains(o2) && Motor.Passable(f.S, o2)) { off = o; off2 = o2; break; } }
            }
            Assert.GreaterOrEqual(off2, 0);
            Assert.AreEqual(stepT, StepTicksFrom(f, a, off, off2), "beside the road");
            Assert.AreEqual(stepT, StepTicksFrom(f, a, off, n[5]), "onto the road from the side");
            Give(f, a, Ware.Sheep, 1);
            Assert.AreEqual(stepT * f.S.Tuning.Unification.UN5.DragStepPermille / 1000, StepTicksFrom(f, a, n[4], n[5]), "leading a sheep along the road: the haul permille still applies to the normal step");
        }

        // ---------------- road site expiry ----------------

        [Test]
        public void D23_StaleRoadSite_Expires()
        {
            var f = Hq();
            var (c, m, p) = Link(f.S, 0);
            var a = f.People().First(x => (int)x.Faction == 0);
            var x1 = PlaceRoadSite(f, a, Edge(f, c, m));
            int tpd = SimCalendar.Of(f.S).TicksPerDay, days = f.S.Tuning.Unification.D20.HqSiteExpireDays;
            long day0 = (x1.LastWork / tpd + 1) * tpd;
            f.S.Tick = day0 + (long)(days - 1) * tpd; HqRules.ExpireSites(f.S, null);
            Assert.IsTrue(f.U.Sites.Contains(x1));
            f.S.Tick = day0 + (long)days * tpd; HqRules.ExpireSites(f.S, null);
            Assert.IsFalse(f.U.Sites.Contains(x1), "a stale road site is removed");
            Assert.AreEqual(0, f.U.HqSitesExpired, "no HQ expired");
            Assert.AreEqual(1, f.U.RoadSitesExpired, "D25 WP1 counter: one road site expired");
            Assert.AreEqual(1, f.U.ExpiredByProgress[0], "with no work done: progress bucket 0-19%");
            Assert.AreEqual(MotorStatus.Accepted, Sites.SiteStatus(f.S, Road, RoadRules.Midpoint(f.S, Edge(f, c, m)), 0), "the edge is free again");
        }

        /// <summary>The day (after its last work) on which an idle site expires under ExpireSites, checked once a day; -1 if not by day 30.
        /// Its last work is set to the tick just before a day boundary, so "day N" is N whole idle days (plus one tick).</summary>
        static int ExpiryDay(PrimitiveFixture f, ConstructionSite x)
        {
            int tpd = SimCalendar.Of(f.S).TicksPerDay;
            long day0 = (f.S.Tick / tpd + 1) * tpd;
            x.LastWork = day0 - 1;
            for (int d = 1; d <= 30; d++)
            {
                f.S.Tick = day0 + (long)(d - 1) * tpd; HqRules.ExpireSites(f.S, null);
                if (!f.U.Sites.Contains(x)) return d - 1;
            }
            return -1;
        }

        /// <summary>D25.10 / WP1.6: an idle empty road site expires after HqSiteExpireDays (4) days, as before.</summary>
        [Test]
        public void D25_Expiry_EmptyRoadSite_ExpiresAtDay4()
        {
            var f = Hq();
            Assert.AreEqual(3, f.S.Tuning.Unification.D20.ExpireProgressScale, "D25.10 default scale");
            Assert.AreEqual(4, f.S.Tuning.Unification.D20.HqSiteExpireDays);
            var (c, m, _) = Link(f.S, 0);
            var x = PlaceRoadSite(f, f.People().First(p => (int)p.Faction == 0), Edge(f, c, m));
            Assert.AreEqual(0, HqRules.Progress(f.S, x));
            Assert.AreEqual(4, ExpiryDay(f, x), "an empty site: 4 idle days");
            Assert.AreEqual(1, f.U.ExpiredByProgress[0]);
        }

        /// <summary>D25.10 / WP1.6: a half-done road site (labour done, no materials: progress 500 permille) survives day 4 and expires
        /// after 4 x (1 + 3 x 0.5) = 10 idle days; with ExpireProgressScale 0 it expires at day 4 (the flat rule).</summary>
        [Test]
        public void D25_Expiry_HalfDoneRoadSite_SurvivesDay4_ExpiresAtDay10()
        {
            foreach (int scale in new[] { 3, 0 })
            {
                var f = Hq();
                f.S.Tuning.Unification.D20.ExpireProgressScale = scale;
                var (c, m, _) = Link(f.S, 0);
                var x = PlaceRoadSite(f, f.People().First(p => (int)p.Faction == 0), Edge(f, c, m));
                x.LabourDone = x.LabourNeed; // fixture: the labour half of the progress (no materials held)
                Assert.AreEqual(500, HqRules.Progress(f.S, x), "half done");
                Assert.AreEqual(scale == 3 ? 10 : 4, ExpiryDay(f, x), "scale " + scale);
                Assert.AreEqual(1, f.U.RoadSitesExpired);
                Assert.AreEqual(1, f.U.ExpiredByProgress[2], "counted in the 40-59% bucket");
            }
        }

        /// <summary>D25.10: the scale is written to the JSON only when it is not the default (3), so the D20 block of a run that never sets
        /// it is unchanged.</summary>
        [Test]
        public void D25_Expiry_ScaleOmittedFromJsonWhenDefault()
        {
            var d = new D20Tuning { HqMode = 1 };
            string a = Newtonsoft.Json.JsonConvert.SerializeObject(d);
            StringAssert.DoesNotContain("ExpireProgressScale", a);
            d.ExpireProgressScale = 0;
            StringAssert.Contains("\"ExpireProgressScale\":0", Newtonsoft.Json.JsonConvert.SerializeObject(d));
        }

        // ---------------- the developed scenarios ----------------

        [Test]
        public void D23_Dev6_ConnectedRoadNetworks_NoBuildingOnARoad()
        {
            foreach (long seed in new long[] { 900001, 900007, 900014 })
            {
                var rep = God.Train.Scenario.ScenarioCheck.Build(seed, new God.Train.Scenario.ScenarioSpec { Dev = 6 }, 12, out var s);
                Assert.IsTrue(rep.Fits && rep.AllLegal, seed + ": " + string.Join("; ", rep.Problems));
                Assert.AreEqual(30, s.Territory.Hqs.Count(h => !h.Site));
                Assert.AreEqual(450, rep.Settlements.Sum(x => x.Founders.Count));
                for (int f = 0; f < 6; f++)
                {
                    Assert.IsTrue(rep.NetworkConnected(s, f), seed + ": faction " + f + " connected by its roads");
                    int roads = rep.Roads.Count(r => r.faction == f);
                    Assert.That(roads, Is.InRange(5, 8), "a spanning tree of 4 links, 2 edges each (a shared edge counted once)");
                }
                Assert.AreEqual(rep.Roads.Count, s.Territory.Roads.Count);
                foreach (var r in s.Territory.Roads) { Assert.AreEqual(0, r.FlagA); Assert.AreEqual(13, r.Nodes.Length); }
                Assert.AreEqual(0, rep.RoadsAtForeignHq(s));
                Assert.AreEqual(0, rep.OnRoads(s));
                Assert.AreEqual(0, rep.OutsideArea(s));
                foreach (var b in s.Unification.Buildings) Assert.IsFalse(RoadRules.OnRoad(s, b.Node), "building " + b.Id + " on a road");
                // D25.7: one city per developed faction (the most road links), Citadel exactly at hall level 2
                Assert.AreEqual(6, rep.Settlements.Count(x => x.City), seed + ": 6 cities");
                for (int f = 0; f < 6; f++) Assert.AreEqual(1, rep.Settlements.Count(x => x.Faction == f && x.City));
                foreach (var x in rep.Settlements.Where(x => x.City)) { Assert.AreEqual(2, Buildings.ById(s.Unification, x.HallId).Level); Assert.IsTrue(s.Territory.HqOf(x.HqId).Citadel); Assert.AreEqual(10, x.Radius(s)); }
                Assert.AreEqual(0, God.Train.Scenario.ScenarioReport.CitadelMismatch(s));
            }
        }
    }
}
