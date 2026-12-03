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
    /// <summary>
    /// D26.5 (owner, 3 Dec 2026): the physical chain proven with controlled MECHANICAL fixtures. Every step under test is driven by
    /// scripted primitive controls (USE placement, contribution and labour, collection, deposit); no brain decides
    /// (<c>UN6.Decide = 0</c>). Materials are declared fixture goods (<see cref="ProduceReason.Placed"/>) so the goods ledger shows exactly
    /// what was consumed. Steps: (a) a road, (b) the development area extended through completed roads (and not before), (c) a collector
    /// and a collection in the newly accessible area, (d) a connected second HQ, (e) the city upgrade, (f) roll grants scaled by settlement
    /// and city weight, (g) two people of one faction or of two factions completing a site faster than one alone.
    /// </summary>
    [Parallelizable(ParallelScope.None)]
    public class D26ChainTests
    {
        static readonly ushort Hall = HqRules.HallDesign, Road = RoadRules.RoadDesign, Dwelling = CatId.Building(8);

        static PrimitiveFixture Hq(ulong seed = 31)
        {
            var f = PrimitiveFixture.Create(seed, 3, t => { t.Population.CarryWeight = 40; t.Unification.UN5.CarryStrength = 40; t.Unification.D20.HqMode = 1; });
            Rest(f);
            return f;
        }

        static void Know(PrimitiveFixture f, Npc a, ushort design) => Knowledge.Learn(f.Rec(a).Brain, KnowledgeKind.Design, CatId.Row(design));

        /// <summary>Places <paramref name="a"/> on the <paramref name="k"/>-th free neighbour of <paramref name="node"/>, facing it.</summary>
        static void Stand(PrimitiveFixture f, Npc a, int node, int k = 0)
        {
            var g = f.Grid;
            for (int d = 0; d < 6; d++)
            {
                int w = g.Neighbour(node, d);
                if (w < 0 || !g.IsLand(w) || !Motor.Passable(f.S, w) || f.People().Any(p => p.Id != a.Id && p.Node == w)) continue;
                if (k-- > 0) continue;
                int back = -1; for (int q = 0; q < 6; q++) if (g.Neighbour(w, q) == node) back = q;
                f.Place(a, w, (byte)back);
                return;
            }
            Assert.Fail("no place to stand next to " + node);
        }

        static int Edge(PrimitiveFixture f, int a, int b) => f.S.Board.Topology.HexEdgeBetween(a, b);

        /// <summary>Goods ledger snapshot of one ware: (Placed produced, Built consumed, Collected produced).</summary>
        static (long placed, long built, long collected) Books(PrimitiveFixture f, Ware w)
        {
            var l = f.S.Population.Ledger;
            return (l.ProducedBy(ProduceReason.Placed, w), l.ConsumedBy(ConsumeReason.Built, w), l.ProducedBy(ProduceReason.Collected, w));
        }

        static int Cost(PrimitiveFixture f, ushort design, int level, Ware w) =>
            f.U.Book.Building(design).Levels[level - 1].Materials.Where(m => m.Ware == w).Sum(m => (int)m.Count);

        static IEnumerable<Ware> Mats(PrimitiveFixture f, ushort design, int level) =>
            f.U.Book.Building(design).Levels[level - 1].Materials.Select(m => m.Ware).Distinct().OrderBy(w => (int)w);

        /// <summary>Contributes the level's full material list unit by unit (declared goods), then labours in 30-tick units until the
        /// site is gone; returns the labour units. The person stands next to the site node.</summary>
        static int Complete(PrimitiveFixture f, Npc a, ConstructionSite x)
        {
            var def = f.U.Book.Building(x.Design);
            foreach (var m in def.Levels[x.Level - 1].Materials)
                for (int k = 0; k < m.Count; k++)
                {
                    Rest(f); int lot = Give(f, a, m.Ware, 1);
                    Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Site, x.Id), src: lot), "contribute " + m.Ware + " " + k);
                }
            int units = 0;
            while (f.U.Sites.Any(s => s.Id == x.Id)) { Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Site, x.Id)), "labour"); Assert.Less(++units, 200); }
            return units;
        }

        /// <summary>(a) A road through the motor: USE of the road's place row on an interior node, 3 log + 3 clay, 120 labour.</summary>
        static Road BuildRoad(PrimitiveFixture f, Npc a, int edge)
        {
            var n = RoadRules.EdgeNodes(f.S, edge);
            Know(f, a, Road); Stand(f, a, n[3]);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Placement, n[3]), design: Road), "place a road site on edge " + edge);
            var x = f.U.Sites.Single(s => s.Design == Road && s.Node == n[6]);
            Stand(f, a, n[6]);
            int units = Complete(f, a, x);
            Assert.AreEqual(4, units, "120 labour in 30-tick units");
            var r = RoadRules.RoadOn(f.S, edge);
            Assert.IsNotNull(r, "a completed road on the edge");
            return r;
        }

        // ---------------- geometry search for (b) and (c) ----------------

        sealed class Corridor { public ulong Seed; public int Faction; public List<int> Edges = new List<int>(); public RawNode Raw; public int Site; public God.Sim.Unified.BuildingDef Collector; }

        /// <summary>A raw node outside a faction's start circle (r 6 + nothing else) and a legal collector site within its collect radius,
        /// also outside, that one or two completed own roads from the start corner bring into the faction's area. The roads are laid on
        /// the throwaway search state and removed (search only; the test then builds them through the motor). Log, clay, hay and stone
        /// (a led sheep or a fish is not deposited the same way).</summary>
        static Corridor Find(PrimitiveFixture f, ulong seed)
        {
            var s = f.S; var topo = s.Board.Topology; var g = f.Grid; var t = s.Territory;
            Road Lay(int fac, int e) { var r = TerritoryRules.AddEdgeRoad(s, (Faction)fac, RoadRules.EdgeNodes(s, e), null); f.U.Index.Reset(); return r; }
            void Unlay(Road r) { t.Roads.Remove(r); for (int k = 1; k < 12; k++) t.NodeRoad[r.Nodes[k]] = 0; f.U.Index.Reset(); }
            Corridor Probe(int fac, List<int> edges)
            {
                foreach (var r in f.U.RawNodes.Where(World.IsPrimary).OrderBy(r => r.Id)) // P2-1: the primary (Catan) nodes
                {
                    var w = (Ware)r.Ware;
                    if (w != Ware.Log && w != Ware.Clay && w != Ware.Hay && w != Ware.Stone) continue;
                    if (HqRules.InHqCircle(s, fac, r.Node) || !HqRules.InArea(s, fac, r.Node)) continue; // outside the circle, inside the corridor
                    var def = World.CollectorOf(w); int cr = def.Levels[0].CollectRadius;
                    foreach (int n in g.CircleNodes(r.Node, cr + 1).OrderBy(n => n))
                        if (g.Distance(n, r.Node) <= cr && !HqRules.InHqCircle(s, fac, n) && Sites.SiteStatus(s, def.CatId, n, fac) == MotorStatus.Accepted)
                            return new Corridor { Seed = seed, Faction = fac, Edges = new List<int>(edges), Raw = r, Site = n, Collector = def };
                }
                return null;
            }
            foreach (var hq in t.Hqs.Where(h => !h.Site).OrderBy(h => (int)h.Faction).ThenBy(h => h.Id).ToList())
            {
                int fac = (int)hq.Faction, c = hq.Corner;
                foreach (int e1 in topo.CornerHexEdges(c).OrderBy(e => e))
                {
                    if (RoadRules.RoadStatus(s, fac, RoadRules.Midpoint(s, e1)) != MotorStatus.Accepted) continue;
                    var r1 = Lay(fac, e1);
                    var hit = Probe(fac, new List<int> { e1 });
                    int m = topo.HexEdgeCornerA(e1) == c ? topo.HexEdgeCornerB(e1) : topo.HexEdgeCornerA(e1);
                    if (hit == null)
                        foreach (int e2 in topo.CornerHexEdges(m).OrderBy(e => e))
                        {
                            if (e2 == e1 || RoadRules.RoadStatus(s, fac, RoadRules.Midpoint(s, e2)) != MotorStatus.Accepted) continue;
                            var r2 = Lay(fac, e2);
                            hit = Probe(fac, new List<int> { e1, e2 });
                            Unlay(r2);
                            if (hit != null) break;
                        }
                    Unlay(r1);
                    if (hit != null) return hit;
                }
            }
            return null;
        }

        static readonly ulong[] Seeds = { 31, 7, 11, 13, 17, 19, 23, 29, 37, 41, 43, 47 };

        static (PrimitiveFixture f, Corridor k) CorridorWorld()
        {
            foreach (ulong sd in Seeds)
            {
                var f = Hq(sd);
                var k = Find(f, sd);
                if (k != null) { TestContext.WriteLine($"seed {sd}: faction {k.Faction}, roads {string.Join(",", k.Edges)}, raw {k.Raw.Id} ({(Ware)k.Raw.Ware}) at {k.Raw.Node}, collector site {k.Site}"); return (f, k); }
            }
            Assert.Fail("no corridor-only raw node with a collector site on seeds " + string.Join(",", Seeds));
            return (null, null);
        }

        // ---------------- (a) road ----------------

        [Test]
        public void Chain_a_Road_PlaceContribute3Log3ClayLabour120_CompletedEdge_LedgerBalanced()
        {
            var f = Hq();
            var (c, m, p) = D23Tests.Link(f.S, 0);
            int e1 = Edge(f, c, m);
            var a = f.People().First(x => (int)x.Faction == 0);
            Assert.AreEqual(3, Cost(f, Road, 1, Ware.Log)); Assert.AreEqual(3, Cost(f, Road, 1, Ware.Clay));
            Assert.AreEqual(120, f.U.Book.Building(Road).Levels[0].Labour);
            var log0 = Books(f, Ware.Log); var clay0 = Books(f, Ware.Clay);
            long t0 = f.S.Tick;
            var r = BuildRoad(f, a, e1);
            var n = RoadRules.EdgeNodes(f.S, e1);
            CollectionAssert.AreEqual(n, r.Nodes, "the 13 nodes of the edge");
            Assert.AreEqual((Faction)0, r.Faction); Assert.AreEqual(0, r.FlagA); Assert.AreEqual(0, r.FlagB);
            for (int k = 1; k < 12; k++) Assert.AreEqual(r.Id, f.S.Territory.NodeRoad[n[k]]);
            Assert.IsTrue(RoadRules.Network(f.S, 0)[m], "the far corner joins the network");
            var x = f.Of<SiteCompleted>().Single(e => e.Design == Road);
            Assert.AreEqual(120, f.Of<LabourContributed>().Where(e => e.Site == x.Site).Sum(e => e.Ticks), "labour 120");
            Assert.AreEqual(6, f.Of<MaterialContributed>().Where(e => e.Site == x.Site).Sum(e => e.Units));
            var log1 = Books(f, Ware.Log); var clay1 = Books(f, Ware.Clay);
            Assert.AreEqual(3, log1.placed - log0.placed); Assert.AreEqual(3, log1.built - log0.built, "3 log consumed Built");
            Assert.AreEqual(3, clay1.placed - clay0.placed); Assert.AreEqual(3, clay1.built - clay0.built, "3 clay consumed Built");
            Assert.AreEqual(0, CarryCount(a, Ware.Log) + CarryCount(a, Ware.Clay), "nothing left over");
            TestContext.WriteLine($"road: {f.S.Tick - t0} ticks by one person");
            Assert.IsEmpty(Bad(f), "C1 ledger and the other invariants");
        }

        // ---------------- (b) area through roads ----------------

        [Test]
        public void Chain_b_AreaExpansion_ThroughCompletedRoads_NotBefore()
        {
            var (f, k) = CorridorWorld();
            var a = f.People().First(x => (int)x.Faction == k.Faction);
            var s = f.S; var g = f.Grid;
            var hq = s.Territory.Hqs.First(h => (int)h.Faction == k.Faction && !h.Site);
            Assert.IsFalse(g.InCircle(hq.Node, k.Site, HqRules.RadiusOf(s, hq)), "the site lies outside the start circle (r 6)");
            Assert.IsFalse(HqRules.InArea(s, k.Faction, k.Site)); Assert.IsFalse(HqRules.InArea(s, k.Faction, k.Raw.Node));
            Assert.AreEqual(MotorStatus.BadSite, Sites.SiteStatus(s, k.Collector.CatId, k.Site, k.Faction), "not legal before the roads");
            Know(f, a, k.Collector.CatId); Stand(f, a, k.Site);
            Assert.AreEqual(MotorStatus.BadSite, Use(f, a, T(TargetKind.Placement, k.Site), design: k.Collector.CatId), "the motor refuses it too");
            // an unfinished road gives nothing: place the first road site, contribute everything but one clay
            var n0 = RoadRules.EdgeNodes(s, k.Edges[0]);
            for (int i = 0; i < k.Edges.Count; i++)
            {
                if (i == k.Edges.Count - 1)
                {
                    var n = RoadRules.EdgeNodes(s, k.Edges[i]);
                    Know(f, a, Road); Stand(f, a, n[3]);
                    Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Placement, n[3]), design: Road));
                    var x = f.U.Sites.Single(q => q.Design == Road && q.Node == n[6]);
                    Stand(f, a, n[6]);
                    for (int u = 0; u < 3; u++) { Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Site, x.Id), src: Give(f, a, Ware.Log, 1))); }
                    for (int u = 0; u < 2; u++) { Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Site, x.Id), src: Give(f, a, Ware.Clay, 1))); }
                    for (int u = 0; u < 4; u++) { Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Site, x.Id))); }
                    Assert.IsTrue(f.U.Sites.Contains(x), "one clay short: unfinished");
                    Assert.IsFalse(HqRules.InArea(s, k.Faction, k.Site), "an unfinished road extends nothing");
                    Assert.AreEqual(MotorStatus.BadSite, Sites.SiteStatus(s, k.Collector.CatId, k.Site, k.Faction));
                    Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Site, x.Id), src: Give(f, a, Ware.Clay, 1)));
                    Assert.IsFalse(f.U.Sites.Contains(x), "the last clay completes it");
                    Assert.IsNotNull(RoadRules.RoadOn(s, k.Edges[i]));
                }
                else BuildRoad(f, a, k.Edges[i]);
            }
            Assert.IsTrue(HqRules.InArea(s, k.Faction, k.Site), "inside the area through the completed road corridor");
            Assert.IsTrue(HqRules.InArea(s, k.Faction, k.Raw.Node), "and the raw node too");
            Assert.IsFalse(HqRules.InHqCircle(s, k.Faction, k.Site), "by the corridor, not the circle");
            Assert.AreEqual(MotorStatus.Accepted, Sites.SiteStatus(s, k.Collector.CatId, k.Site, k.Faction), "legal now");
            int other = 1 - k.Faction;
            Assert.AreEqual(MotorStatus.BadSite, Sites.SiteStatus(s, k.Collector.CatId, k.Site, other), "another faction gains nothing from it");
            Stand(f, a, k.Site);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Placement, k.Site), design: k.Collector.CatId), "the motor places it");
            Assert.IsTrue(f.U.Sites.Any(q => q.Design == k.Collector.CatId && q.Node == k.Site));
            Assert.IsEmpty(Bad(f));
        }

        // ---------------- (c) extraction in the new area ----------------

        [Test]
        public void Chain_c_CollectorAndCollection_InTheNewlyAccessibleArea_LedgerAndHexBooks()
        {
            var (f, k) = CorridorWorld();
            var s = f.S;
            var a = f.People().First(x => (int)x.Faction == k.Faction);
            foreach (int e in k.Edges) BuildRoad(f, a, e);
            Assert.IsTrue(HqRules.InArea(s, k.Faction, k.Site) && !HqRules.InHqCircle(s, k.Faction, k.Site));
            var w = (Ware)k.Raw.Ware;
            Know(f, a, k.Collector.CatId); Stand(f, a, k.Site);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Placement, k.Site), design: k.Collector.CatId), "place the collector in the corridor");
            var x = f.U.Sites.Single(q => q.Design == k.Collector.CatId && q.Node == k.Site);
            Complete(f, a, x);
            var b = f.U.Buildings.Single(y => y.Cat == k.Collector.CatId && y.Node == k.Site);
            Assert.AreEqual(1, b.Level); Assert.AreEqual(k.Faction, b.Faction);
            // a raw unit materialises (as the dice allowance would); the person collects it and deposits it in the collector
            if (k.Raw.Stock < 2) Materialise(f, k.Raw, 2 - k.Raw.Stock);
            var sup = World.SupplyOf(f.U, k.Raw.Hex);
            int stock = k.Raw.Stock; long collectedEver = sup.CollectedEver; var books0 = Books(f, w);
            Rest(f); Stand(f, a, k.Raw.Node);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.RawNode, k.Raw.Id)), "collect " + w + " from the raw node that was outside the area");
            int took = stock - k.Raw.Stock;
            Assert.Greater(took, 0);
            Assert.AreEqual(collectedEver + took, sup.CollectedEver, "the hex books: collected");
            Assert.AreEqual(took, Books(f, w).collected - books0.collected, "the goods ledger: produced Collected");
            var ev = f.Of<RawCollected>().Last();
            Assert.AreEqual(a.Id, ev.Actor); Assert.AreEqual(k.Raw.Id, ev.Node); Assert.AreEqual(b.Id, ev.Building, "reserved in the new collector");
            int lot = CarryLot(a, w);
            Assert.Greater(lot, 0);
            Rest(f); Stand(f, a, k.Site);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, b.Id), src: lot, slot: 1), "deposit");
            Assert.AreEqual(took, BinCount(f, b.Storage, w), "stored in the collector");
            // before the roads this was impossible: no collector could stand there (b), and collection needs one within its radius
            Assert.IsEmpty(Bad(f), "Geo-1/Geo-2 and C1 hold");
        }

        // ---------------- (d) connected HQ ----------------

        [Test]
        public void Chain_d_ConnectedHq_TwoRoadsThenHall_RealMaterialsAndLabour_Balanced()
        {
            var f = Hq();
            var s = f.S; var g = f.Grid; var t = s.Territory;
            var (c, m, p) = D23Tests.Link(s, 0);
            int pn = g.CornerNode(p);
            var a = f.People().First(x => (int)x.Faction == 0);
            Assert.AreEqual(MotorStatus.BadSite, Sites.SiteStatus(s, Hall, pn, 0), "no road: not connected");
            BuildRoad(f, a, Edge(f, c, m));
            Assert.AreEqual(MotorStatus.BadSite, Sites.SiteStatus(s, Hall, pn, 0), "one road of two");
            BuildRoad(f, a, Edge(f, m, p));
            Assert.AreEqual(MotorStatus.Accepted, Sites.SiteStatus(s, Hall, pn, 0), "connected by two completed own roads");
            var before = Mats(f, Hall, 1).ToDictionary(w => w, w => Books(f, w));
            Know(f, a, Hall); Stand(f, a, pn);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Placement, pn), design: Hall), "place the HQ site");
            var x = f.U.Sites.Single(q => q.Design == Hall && q.UpgradeOf == 0);
            var hq2 = t.HqOf(x.Hq);
            Assert.IsTrue(hq2.Site); Assert.AreEqual(p, hq2.Corner);
            int far = g.CircleNodes(pn, 6).First(n => g.IsLand(n) && g.InCircle(pn, n, 6) && !HqRules.InArea(s, 0, n));
            Assert.IsFalse(HqRules.InArea(s, 0, far), "an HQ site opens no area");
            int units = Complete(f, a, x);
            Assert.AreEqual(f.U.Book.Building(Hall).Levels[0].Labour / 30, units);
            Assert.IsFalse(hq2.Site, "the second HQ is complete");
            var hall2 = HqRules.HallOf(s, hq2.Id);
            Assert.IsNotNull(hall2); Assert.AreEqual(pn, hall2.Node); Assert.AreEqual(0, hall2.Faction);
            foreach (var w in Mats(f, Hall, 1))
            {
                var d = Books(f, w);
                Assert.AreEqual(Cost(f, Hall, 1, w), d.built - before[w].built, w + ": consumed = cost");
                Assert.AreEqual(d.placed - before[w].placed, d.built - before[w].built, w + ": every unit supplied was consumed");
            }
            Assert.AreEqual(Mats(f, Hall, 1).Sum(w => Cost(f, Hall, 1, w)), f.Of<Consumed>().Where(e => e.Reason == ConsumeReason.Built && e.RefId == x.Id).Sum(e => e.Count));
            Assert.IsNull(Goods.BinById(s.Population, x.Bin), "the site bin is gone");
            // the new HQ opens its own radius-6 area and adds production weight on its hexes
            Assert.IsTrue(HqRules.InHqCircle(s, 0, far), "its own radius-6 circle");
            var w8 = AllowanceRules.Weights(s);
            var shared = s.Board.Topology.VertexHexes(c).Intersect(s.Board.Topology.VertexHexes(p)).ToList();
            foreach (int h in s.Board.Topology.VertexHexes(p)) Assert.GreaterOrEqual(w8[h], 1);
            foreach (int h in shared) Assert.AreEqual(2, AllowanceRules.FactorOf(w8, h), "a hex touched by both settlements: k 2");
            TestContext.WriteLine($"shared hexes {shared.Count}");
            Assert.IsEmpty(Bad(f));
        }

        // ---------------- (e) city ----------------

        [Test]
        public void Chain_e_CityUpgrade_L1ToL2_Radius10_RealMaterials()
        {
            var f = Hq();
            var s = f.S; var g = f.Grid;
            var hall = f.U.Buildings.First(b => b.Cat == Hall && b.Hq != 0 && b.Faction == 0);
            var hq = s.Territory.HqOf(hall.Hq);
            var a = f.People().First(x => (int)x.Faction == 0);
            Know(f, a, Hall); Stand(f, a, hall.Node);
            int in10 = Enumerable.Range(0, g.Count).First(n => g.IsLand(n) && g.InCircle(hall.Node, n, 10) && !g.InCircle(hall.Node, n, 8) && !HqRules.InArea(s, 0, n));
            Assert.IsFalse(HqRules.InArea(s, 0, in10));
            var before = Mats(f, Hall, 2).ToDictionary(w => w, w => Books(f, w));
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, hall.Id), 0, 3), "place the city upgrade (hall row slot 3)");
            var x = f.U.Sites.Single(q => q.UpgradeOf == hall.Id);
            Assert.AreEqual(2, x.Level);
            Assert.AreEqual(10, Cost(f, Hall, 2, Ware.Hay)); Assert.AreEqual(15, Cost(f, Hall, 2, Ware.Stone));
            int units = Complete(f, a, x);
            Assert.AreEqual(f.U.Book.Building(Hall).Levels[1].Labour / 30, units);
            Assert.AreEqual(2, hall.Level); Assert.IsTrue(hq.Citadel);
            Assert.AreEqual(10, HqRules.RadiusOf(s, hq));
            Assert.IsTrue(HqRules.InArea(s, 0, in10), "radius 10");
            foreach (var w in Mats(f, Hall, 2)) Assert.AreEqual(Cost(f, Hall, 2, w), Books(f, w).built - before[w].built, w + ": consumed = cost");
            foreach (int h in s.Board.Topology.VertexHexes(hq.Corner)) Assert.AreEqual(2, AllowanceRules.Weight(s, h), "a city weighs 2 on each of its hexes");
            Assert.IsEmpty(Bad(f));
        }

        // ---------------- (f) production weighting ----------------

        /// <summary>A supplied land hex numbered 6 or 8, weight 0, with two corners not adjacent to each other whose hexes are all
        /// unclaimed and clear of HQs (so two settlements can stand on it under the distance rule).</summary>
        static (HexSupply sup, int c1, int c2) FreeHex(PrimitiveFixture f)
        {
            var s = f.S; var topo = s.Board.Topology; var w = AllowanceRules.Weights(s);
            foreach (var sup in f.U.Supply.OrderBy(x => x.Hex))
            {
                int n = s.Board.HexNumber[sup.Hex];
                if (n != 6 && n != 8 || w[sup.Hex] != 0 || sup.NodeCount == 0) continue;
                var cs = topo.HexCorners(sup.Hex).Where(c => topo.VertexHexes(c).All(h => w[h] == 0) && !s.Territory.HqNearCorner(c)).OrderBy(c => c).ToList();
                foreach (int c1 in cs) foreach (int c2 in cs) if (c2 > c1 && !topo.CornerNeighbours(c1).Contains(c2) && c1 != c2) return (sup, c1, c2);
            }
            Assert.Fail("no free 6/8 hex with two corners");
            return (null, -1, -1);
        }

        [Test]
        public void Chain_f_RollGrants_OneSettlement_TwoSettlements_City_CityPlusSettlement_1_2_2_3()
        {
            const int days = 6;
            var cases = new[] { "one", "two", "city", "city+one" };
            var fs = cases.Select(_ => PrimitiveFixture.Create(31, 2, t => { t.Unification.D20.HqMode = 1; })).ToArray();
            var (s0, c1, c2) = FreeHex(fs[0]); int hex = s0.Hex;
            for (int i = 0; i < fs.Length; i++)
            {
                var h1 = TerritoryRules.AddHqNoFlag(fs[i].S, (Faction)0, c1, null, false); // fixture: completed HQs (their construction is (d) and (e))
                if (cases[i] == "two" || cases[i] == "city+one") TerritoryRules.AddHqNoFlag(fs[i].S, (Faction)1, c2, null, false);
                if (cases[i].StartsWith("city")) h1.Citadel = true;
                var x = fs[i].U.Supply.Single(q => q.Hex == hex);
                x.Pending = 0; x.Wasted = 0; x.IssuedEver = 0; x.MaterialisedEver = 0; x.CollectedEver = 0;
                foreach (var r in fs[i].U.RawNodes.Where(r => r.Kind == 0 && r.Hex == hex)) r.Stock = 0; // books and stock from zero together (Geo-2)
            }
            CollectionAssert.AreEqual(new[] { 1, 2, 2, 3 }, fs.Select(f => AllowanceRules.FactorOf(AllowanceRules.FactorsOrNull(f.S), hex)).ToArray(), "k = max(1, Σ weights)");
            var issued = new long[fs.Length]; var mat = new long[fs.Length];
            for (int i = 0; i < fs.Length; i++)
            {
                var f = fs[i]; var sup = f.U.Supply.Single(q => q.Hex == hex);
                int ticks = days * SimCalendar.Of(f.S).TicksPerDay;
                for (int k = 0; k < ticks; k++)
                {
                    f.Step();
                    for (int q = 0; q < sup.NodeCount; q++) { var n = World.RawNodeById(f.U, sup.NodeFirst + q); if (n != null && n.Stock > 0) World.TakeRaw(f.S, n.Id, n.Stock); } // drained: no cap reached
                }
                issued[i] = sup.IssuedEver; mat[i] = sup.MaterialisedEver;
                Assert.AreEqual(sup.MaterialisedEver, sup.CollectedEver);
                Assert.IsEmpty(Bad(f), cases[i]);
            }
            TestContext.WriteLine("hex " + hex + " issued " + string.Join("/", issued) + " materialised " + string.Join("/", mat) + " over " + days + " days");
            Assert.Greater(issued[0], 0, "the number came up");
            Assert.AreEqual(2 * issued[0], issued[1], "two settlements: x2");
            Assert.AreEqual(2 * issued[0], issued[2], "a city: x2");
            Assert.AreEqual(3 * issued[0], issued[3], "a city and a settlement: x3");
            Assert.AreEqual(2 * mat[0], mat[1]); Assert.AreEqual(2 * mat[0], mat[2]); Assert.AreEqual(3 * mat[0], mat[3], "materialised with the same factor");
        }

        // ---------------- (g) cooperation ----------------

        /// <summary>Both persons act at once: each submits its control (if any), then the world steps until both are idle.</summary>
        static void Together(PrimitiveFixture f, Npc a, TargetRef ta, int srcA, Npc b, TargetRef tb, int srcB)
        {
            Rest(f);
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(f.C(Prim.Use, a, ta, srcA)), "a");
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(f.C(Prim.Use, b, tb, srcB)), "b");
            int k = 0;
            while ((Motor.Busy(f.S, a.Id) || Motor.Busy(f.S, b.Id)) && k++ < 5000) f.Step();
        }

        /// <summary>A road site on faction 0's first legal edge; returns (site, ticks from the first contribution to completion).</summary>
        static (ConstructionSite x, long ticks) RoadJob(PrimitiveFixture f, Npc a, Npc b)
        {
            var (c, m, _) = D23Tests.Link(f.S, 0);
            var n = RoadRules.EdgeNodes(f.S, Edge(f, c, m));
            var placer = f.People().First(x => (int)x.Faction == 0);
            Know(f, placer, Road); Stand(f, placer, n[3]);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, placer, T(TargetKind.Placement, n[3]), design: Road));
            var x = f.U.Sites.Single(s => s.Design == Road && s.Node == n[6]);
            var site = T(TargetKind.Site, x.Id);
            f.Place(placer, FarFrom(f, n[6]));
            Stand(f, a, n[6], 0);
            if (b != null) Stand(f, b, n[6], 1);
            long t0 = f.S.Tick;
            if (b == null)
            {
                for (int k = 0; k < 3; k++) { Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, site, Give(f, a, Ware.Log, 1))); }
                for (int k = 0; k < 3; k++) { Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, site, Give(f, a, Ware.Clay, 1))); }
                while (f.U.Sites.Contains(x)) { Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, site)); }
            }
            else
            {
                for (int k = 0; k < 3; k++) Together(f, a, site, Give(f, a, Ware.Log, 1), b, site, Give(f, b, Ware.Clay, 1)); // a brings the log, b the clay
                int guard = 0;
                while (f.U.Sites.Contains(x) && guard++ < 20) Together(f, a, site, 0, b, site, 0); // both labour
            }
            Assert.IsFalse(f.U.Sites.Contains(x), "complete");
            return (x, f.S.Tick - t0);
        }

        [Test]
        public void Chain_g_Cooperation_SameFaction_AndTwoFactions_CompleteFasterThanOneAlone_BothAccounted()
        {
            // one person alone
            var f1 = Hq();
            var a1 = f1.People().Where(x => (int)x.Faction == 0).ElementAt(1);
            var (x1, solo) = RoadJob(f1, a1, null);
            Assert.IsNotNull(RoadRules.RoadOn(f1.S, RoadRules.EdgeAt(f1.S, x1.Node)));
            foreach (bool sameFaction in new[] { true, false })
            {
                var f = Hq();
                var a = f.People().Where(x => (int)x.Faction == 0).ElementAt(1);
                var b = sameFaction ? f.People().Where(x => (int)x.Faction == 0).ElementAt(2) : f.People().First(x => (int)x.Faction == 1);
                var (x, duo) = RoadJob(f, a, b);
                string tag = sameFaction ? "same faction" : "two factions";
                TestContext.WriteLine($"{tag}: {duo} ticks together, {solo} alone");
                Assert.Less(duo, solo, tag + ": two complete the road faster than one alone");
                var road = RoadRules.RoadOn(f.S, RoadRules.EdgeAt(f.S, x.Node));
                Assert.IsNotNull(road); Assert.AreEqual((Faction)0, road.Faction, "the placer's affiliation");
                var mats = f.Of<MaterialContributed>().Where(e => e.Site == x.Id).ToList();
                Assert.AreEqual(3, mats.Where(e => e.Actor == a.Id && e.Ware == Ware.Log).Sum(e => e.Units), tag + ": a's log");
                Assert.AreEqual(3, mats.Where(e => e.Actor == b.Id && e.Ware == Ware.Clay).Sum(e => e.Units), tag + ": b's clay");
                var lab = f.Of<LabourContributed>().Where(e => e.Site == x.Id).ToList();
                int la = lab.Where(e => e.Actor == a.Id).Sum(e => e.Ticks), lb = lab.Where(e => e.Actor == b.Id).Sum(e => e.Ticks);
                Assert.Greater(la, 0, tag + ": a laboured"); Assert.Greater(lb, 0, tag + ": b laboured");
                Assert.AreEqual(x.LabourNeed, la + lb, tag + ": the labour adds up to the need");
                Assert.AreEqual(3, Books(f, Ware.Log).built, tag + ": 3 log consumed"); Assert.AreEqual(3, Books(f, Ware.Clay).built);
                Assert.IsTrue(x.Contributors.Any(q => q.Npc == a.Id) && x.Contributors.Any(q => q.Npc == b.Id), tag + ": both are provenance");
                Assert.IsEmpty(Bad(f));
            }
        }
    }
}
