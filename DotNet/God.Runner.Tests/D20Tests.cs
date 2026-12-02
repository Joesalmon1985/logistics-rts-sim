using System.Collections.Generic;
using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Learning;
using God.Sim.Population;
using God.Sim.Unified;
using God.Train.Heuristic;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;
using UBuilding = God.Sim.Unified.Building;
using TargetKind = God.Sim.Unified.TargetKind;

namespace God.Runner.Tests
{
    /// <summary>D20 (owner, R110): Catan HQ settlement mechanics in the unified sim (D20.HqMode 1): legal vertices, the distance rule over
    /// every HQ and HQ site, development areas of completed own-faction HQs, upgrades anywhere, the HQ built like any building, stale HQ
    /// sites expiring, affiliation that is not access control; and the runner pins.</summary>
    [Parallelizable(ParallelScope.None)]
    public class D20Tests
    {
        static readonly ushort Hall = HqRules.HallDesign, Dwelling = CatId.Building(8), Woodcutter = CatId.Building(5);

        static PrimitiveFixture Hq(ulong seed = 31, int per = 3)
        {
            var f = PrimitiveFixture.Create(seed, per, t => { t.Population.CarryWeight = 40; t.Unification.UN5.CarryStrength = 40; t.Unification.D20.HqMode = 1; });
            Rest(f);
            return f;
        }

        static void Know(PrimitiveFixture f, Npc a, ushort design) => Knowledge.Learn(f.Rec(a).Brain, KnowledgeKind.Design, CatId.Row(design));

        /// <summary>Stands the person on a passable neighbour of the node, facing it.</summary>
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

        /// <summary>A legal vertex whose HQ placement is accepted now, farthest from every existing HQ (the k-th such).</summary>
        static int FreeVertex(PrimitiveFixture f, int k = 0)
        {
            var g = f.Grid;
            var l = HqRules.LegalVertices(f.S).Select(c => g.CornerNode(c))
                .Where(n => Sites.SiteStatus(f.S, Hall, n) == MotorStatus.Accepted)
                .OrderByDescending(n => f.S.Territory.Hqs.Min(h => g.Distance(h.Node, n))).ThenBy(n => n).ToList();
            Assert.Greater(l.Count, k, "free legal vertices");
            return l[k];
        }

        static int LandOf(PrimitiveFixture f, int corner) => f.S.Board.Topology.VertexHexes(corner).Count(h => f.U.HexKinds[h] != HexType.Sea);

        // ---------------- runner pins ----------------

        [Test]
        public void D20_Hq0_ReproducesThePreviousDefault()
        {
            var a = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 2, Hq = 0 });
            Assert.That(a.Hash, Is.EqualTo(D18Tests.PinnedPreHq2dValue), "--hq 0: the D19 default before D20");
            var o = HeuristicRun.D18Options(new Dictionary<string, string> { ["hq"] = "0" });
            Assert.IsFalse(o.D18Default);
            var b = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 2 }.WorldFrom(o));
            Assert.That(b.Hash, Is.EqualTo(D18Tests.PinnedPreHq2dValue), "the parsed --hq 0");
        }

        [Test]
        public void D20_Dev6_ThirtyCompletedHqs_AllBuildingsInsideAreas()
        {
            foreach (long seed in new long[] { 900001, 900007, 900014 })
            {
                var rep = God.Train.Scenario.ScenarioCheck.Build(seed, new God.Train.Scenario.ScenarioSpec { Dev = 6 }, 12, out var s);
                Assert.IsTrue(rep.Fits && rep.AllLegal, seed + ": " + string.Join("; ", rep.Problems));
                Assert.AreEqual(30, s.Territory.Hqs.Count(h => !h.Site), "30 completed HQs, the start HQs replaced");
                Assert.AreEqual(450, rep.Settlements.Sum(x => x.Founders.Count));
                Assert.AreEqual(0, rep.OutsideArea(s));
                foreach (var h in s.Territory.Hqs) { var b = HqRules.HallOf(s, h.Id); Assert.IsNotNull(b); Assert.AreEqual(h.Node, b.Node); }
                foreach (var b in s.Unification.Buildings) Assert.AreEqual(MotorStatus.Accepted, b.Cat == Hall ? MotorStatus.Accepted : HqRules.InArea(s, b.Faction, b.Node) ? MotorStatus.Accepted : MotorStatus.BadSite, "building " + b.Id);
            }
        }

        // ---------------- start ----------------

        [Test]
        public void D20_StartHqs_GetABoundHall_AndTheirVerticesStayFree()
        {
            var f = Hq();
            var g = f.Grid;
            foreach (var h in f.S.Territory.Hqs)
            {
                Assert.IsFalse(h.Site);
                var b = HqRules.HallOf(f.S, h.Id);
                Assert.IsNotNull(b, "a hall on start HQ " + h.Id);
                Assert.AreEqual(Hall, b.Cat); Assert.AreEqual(h.Node, b.Node); Assert.AreEqual((int)h.Faction, b.Faction);
            }
            // R110: no feature on a legal vertex node or its neighbours
            foreach (int c in HqRules.LegalVertices(f.S))
            {
                int n = g.CornerNode(c);
                var near = new List<int> { n }; for (int d = 0; d < 6; d++) if (g.Neighbour(n, d) >= 0) near.Add(g.Neighbour(n, d));
                foreach (int x in near)
                    Assert.IsFalse(f.U.Index.Any(f.S, x, SpatialKind.RawNode | SpatialKind.ForagePlace | SpatialKind.WaterPoint), "feature next to vertex " + c);
            }
        }

        // ---------------- vertices and the distance rule ----------------

        [Test]
        public void D20_VertexTypes_3L_2L1S_1L2S_Legal_0L_Not()
        {
            var f = Hq();
            var topo = f.S.Board.Topology; var g = f.Grid;
            var seen = new HashSet<int>();
            bool zeroLand = false, twoHex = false;
            for (int c = 0; c < topo.CornerCount; c++)
            {
                var hx = topo.VertexHexes(c);
                if (hx.Count != 3) { if (!HqRules.LegalVertex(f.S, c)) twoHex = true; continue; }
                int land = LandOf(f, c);
                if (land == 0) { Assert.IsFalse(HqRules.LegalVertex(f.S, c), "0 land"); zeroLand = true; continue; }
                if (g.IsLand(g.CornerNode(c)) && HqRules.LegalVertex(f.S, c)) seen.Add(land);
            }
            CollectionAssert.AreEquivalent(new[] { 1, 2, 3 }, seen.OrderBy(x => x).ToArray(), "3L, 2L+1S and 1L+2S vertices are legal");
            Assert.IsTrue(zeroLand, "a 0-land vertex exists and is refused");
            Assert.IsTrue(twoHex, "a board-edge corner (fewer than 3 hexes) is refused");
            // a non-vertex node is refused
            int start = f.S.Territory.Hqs[0].Node;
            Assert.AreEqual(MotorStatus.BadSite, Sites.SiteStatus(f.S, Hall, g.Neighbour(start, 0) >= 0 ? g.Neighbour(start, 0) : start));
        }

        [Test]
        public void D20_DistanceRule_AcrossFactionsAndSites()
        {
            var f = Hq();
            var t = f.S.Territory; var topo = f.S.Board.Topology; var g = f.Grid;
            var h1 = t.Hqs.First(h => (int)h.Faction == 1);
            // a corner next to faction 1's HQ is refused for anyone (the rule is not per faction)
            int nb = topo.CornerNeighbours(h1.Corner).First(c => HqRules.LegalVertex(f.S, c));
            Assert.AreEqual(MotorStatus.Occupied, HqRules.VertexStatus(f.S, g.CornerNode(nb)));
            Assert.AreEqual(MotorStatus.Occupied, Sites.SiteStatus(f.S, Hall, g.CornerNode(nb), 0));
            // an unfinished HQ site blocks its neighbours too (D23: its vertex reached by two completed own roads)
            var a = f.Person(0);
            int v = D23Tests.ConnectedVertex(f, (int)a.Faction);
            int vc = g.CornerAtNode(v);
            Know(f, a, Hall); Stand(f, a, v);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Placement, v), design: Hall));
            var x = f.U.Sites.Single(s => s.Design == Hall);
            Assert.AreNotEqual(0, x.Hq); Assert.IsTrue(t.HqOf(x.Hq).Site);
            foreach (int c in topo.CornerNeighbours(vc).Where(c => HqRules.LegalVertex(f.S, c)))
                Assert.AreEqual(MotorStatus.Occupied, HqRules.VertexStatus(f.S, g.CornerNode(c)), "next to an HQ site");
            Assert.AreNotEqual(MotorStatus.Accepted, Sites.SiteStatus(f.S, Hall, v, 1), "the site's own vertex");
        }

        // ---------------- development areas ----------------

        [Test]
        public void D20_CompletedArea_OwnFactionOnly_UnfinishedGivesNone_ExtractorOutsideIllegal()
        {
            var f = Hq();
            var t = f.S.Territory; var g = f.Grid; int r = f.S.Tuning.Unification.D20.HqDevRadius;
            var h0 = t.Hqs.First(h => (int)h.Faction == 0);
            int inside = g.CircleNodes(h0.Node, r).First(n => Sites.SiteStatus(f.S, Dwelling, n) == MotorStatus.Accepted && !HqRules.InArea(f.S, 1, n));
            Assert.AreEqual(MotorStatus.Accepted, Sites.SiteStatus(f.S, Dwelling, inside, 0), "own completed area");
            Assert.AreEqual(MotorStatus.BadSite, Sites.SiteStatus(f.S, Dwelling, inside, 1), "another faction's area is not its own");
            // an extractor whose terrain fits but which lies outside every area of the faction is illegal; inside it is legal
            var def = f.U.Book.Building(Woodcutter);
            var fits = Enumerable.Range(0, g.Count).Where(n => World.RuleFits(f.S, def, n) && Sites.SiteStatus(f.S, Woodcutter, n) == MotorStatus.Accepted).ToList();
            int outside = fits.First(n => !HqRules.InArea(f.S, 0, n));
            Assert.AreEqual(MotorStatus.BadSite, Sites.SiteStatus(f.S, Woodcutter, outside, 0), "extractor outside any own area");
            // an unfinished HQ opens nothing; completed, it does
            // D23: at radius 6 a coastal vertex may hold no free dwelling node: the first free vertex that does
            bool Near(int x, int n) => n != x && g.Distance(n, x) > 1 && Sites.SiteStatus(f.S, Dwelling, n) == MotorStatus.Accepted && !HqRules.InArea(f.S, 0, n);
            int v = Enumerable.Range(0, 40).Select(k => FreeVertex(f, k)).First(x => g.CircleNodes(x, r).Any(n => Near(x, n)));
            var hq = TerritoryRules.AddHqNoFlag(f.S, (Faction)0, g.CornerAtNode(v), null, true);
            int near = g.CircleNodes(v, r).First(n => Near(v, n));
            Assert.IsFalse(t.InDevArea((Faction)0, near, r));
            Assert.AreEqual(MotorStatus.BadSite, Sites.SiteStatus(f.S, Dwelling, near, 0), "an unfinished HQ gives no area");
            TerritoryRules.CompleteHq(f.S, hq.Id, null);
            Assert.AreEqual(MotorStatus.Accepted, Sites.SiteStatus(f.S, Dwelling, near, 0), "the completed HQ's area");
            Assert.IsFalse(t.InDevArea((Faction)0, g.CircleNodes(v, r + 3).First(n => !g.InCircle(v, n, r) && !g.InCircle(h0.Node, n, r)), r), "the area ends at the radius");
        }

        [Test]
        public void D20_Upgrades_LegalAnywhere()
        {
            var f = Hq();
            var g = f.Grid;
            var def = f.U.Book.Building(Woodcutter);
            int outside = Enumerable.Range(0, g.Count).First(n => World.RuleFits(f.S, def, n) && Sites.SiteStatus(f.S, Woodcutter, n) == MotorStatus.Accepted && !HqRules.InArea(f.S, 0, n) && !HqRules.InArea(f.S, 1, n));
            var b = Build(f, Woodcutter, outside);
            var a = f.Person(0); Stand(f, a, outside);
            Assert.AreEqual(MotorStatus.Accepted, Sites.UpgradeStatus(f.S, a.Id, Woodcutter, 2, b.Id), "an upgrade needs no development area");
        }

        // ---------------- the HQ is built like any building ----------------

        [Test]
        public void D20_HqBuilt_PlaceContributeLabour_CompletesAndOpensArea()
        {
            var f = Hq();
            var t = f.S.Territory; var g = f.Grid; int r = f.S.Tuning.Unification.D20.HqDevRadius;
            var a = f.Person(0); var other = f.People().First(n => (int)n.Faction == 1);
            int v = D23Tests.ConnectedVertex(f, (int)a.Faction); // D23: a completed own road reaches the vertex
            Know(f, a, Hall); Stand(f, a, v); Stand(f, other, v);
            int hqs = t.Hqs.Count;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Placement, v), design: Hall));
            var x = f.U.Sites.Single(s => s.Design == Hall);
            Assert.AreEqual(600, x.LabourNeed); Assert.AreEqual((int)a.Faction, x.Faction);
            Assert.AreEqual(hqs + 1, t.Hqs.Count); Assert.IsTrue(t.HqOf(x.Hq).Site);
            int near = g.CircleNodes(v, r).First(n => g.Distance(n, v) > 2 && Sites.SiteStatus(f.S, Dwelling, n) == MotorStatus.Accepted && !HqRules.InArea(f.S, (int)a.Faction, n));
            Assert.AreEqual(MotorStatus.BadSite, Sites.SiteStatus(f.S, Dwelling, near, (int)a.Faction), "no area while unfinished");
            // D25.6 materials: 5 log, 5 clay, 5 sheep, 5 hay (one unit per trip); a person of the other faction contributes and labours too (affiliation is not access control)
            foreach (var (who, w) in new[] { (other, Ware.Log), (other, Ware.Sheep), (a, Ware.Clay), (a, Ware.Hay) })
            for (int k = 0; k < 5; k++)
            {
                Rest(f);
                int got = Give(f, who, w, 1);
                Assert.AreEqual(MotorStatus.Accepted, Use(f, who, T(TargetKind.Site, x.Id), src: got), "contribute " + w);
            }
            Assert.AreEqual(MotorStatus.Accepted, Use(f, other, T(TargetKind.Site, x.Id)), "anyone may labour on any site");
            int units = 1;
            while (f.U.Sites.Any(s => s.Id == x.Id)) { Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Site, x.Id))); Assert.Less(++units, 100); }
            Assert.AreEqual(20, units, "600 labour ticks in 30-tick units");
            var b = f.U.Buildings.Single(y => y.Node == v);
            Assert.AreEqual(Hall, b.Cat); Assert.AreEqual(x.Hq, b.Hq); Assert.AreEqual((int)a.Faction, b.Faction);
            Assert.IsFalse(t.HqOf(x.Hq).Site, "the HQ is complete");
            Assert.AreEqual(MotorStatus.Accepted, Sites.SiteStatus(f.S, Dwelling, near, (int)a.Faction), "its area is open");
            Assert.AreEqual(MotorStatus.BadSite, Sites.SiteStatus(f.S, Dwelling, near, (int)other.Faction), "for its own faction only");
            Assert.AreEqual(1, f.U.HqsCompleted);
            // the hall is a place like any: the other faction's person may store in it (no ownership)
            int lot = Give(f, other, Ware.Log, 1); Stand(f, other, v);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, other, T(TargetKind.Building, b.Id), src: lot, slot: 1), "affiliation is not access control");
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void D20_StaleHqSite_Expires_AndFreesTheVertex()
        {
            var f = Hq();
            var t = f.S.Territory; var g = f.Grid;
            var a = f.Person(0);
            int v = D23Tests.ConnectedVertex(f, (int)a.Faction); // D23: a completed own road reaches the vertex
            Know(f, a, Hall); Stand(f, a, v);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Placement, v), design: Hall));
            var x = f.U.Sites.Single(s => s.Design == Hall);
            int lot = Give(f, a, Ware.Log, 1);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Site, x.Id), src: lot));
            int tpd = SimCalendar.Of(f.S).TicksPerDay, days = f.S.Tuning.Unification.D20.HqSiteExpireDays;
            // D25.10: the idle time scales with progress (1 log of 20 units, no labour: 25 permille, 4 x 1.075 days); checked once a day
            long due = x.LastWork + HqRules.ExpireAfterTicks(f.S, days, tpd, HqRules.Progress(f.S, x));
            Assert.Greater(due - x.LastWork, (long)days * tpd, "a little progress: a little longer than the flat 4 days");
            long dueDay = (due + tpd - 1) / tpd * tpd;
            f.S.Tick = dueDay - tpd; HqRules.ExpireSites(f.S, null);
            Assert.IsTrue(f.U.Sites.Contains(x), "not yet stale");
            f.S.Tick = dueDay; HqRules.ExpireSites(f.S, null);
            Assert.IsFalse(f.U.Sites.Contains(x), "a stale HQ site is removed");
            Assert.IsNull(t.HqOf(x.Hq), "its HQ record too");
            Assert.AreEqual(MotorStatus.Accepted, Sites.SiteStatus(f.S, Hall, v), "the vertex is free again");
            Assert.AreEqual(1, f.S.Population.Lots.Where(l => l.Node == v && l.Lot.Ware == Ware.Log).Sum(l => l.Lot.Count), "its materials lie on the ground");
            Assert.AreEqual(1, f.U.HqSitesExpired);
        }
    }
}
