using System.Collections.Generic;
using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Learning;
using God.Sim.Population;
using God.Sim.Unified;
using God.Train.Competence;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;
using TargetKind = God.Sim.Unified.TargetKind;
using Cat = God.Sim.Unified.Catalogue;

namespace God.Runner.Tests
{
    /// <summary>
    /// R162 (D30 catalogue B, job 2): a design placed by the Coast rule may stand on a natural water point, as a raw collector may
    /// (R122), and the point stays usable. Before R162, no ferry yard, shipyard or port had a legal node on any of 20 seeds of the
    /// shipped worlds: most shore nodes hold a water point (D30_CATALOGUE_B.md, "Coast sites in shipped worlds").
    /// </summary>
    [Parallelizable(ParallelScope.None)]
    public class D30CoastSiteTests
    {
        static readonly ushort FerryYard = CatId.Building(15), Shipyard = CatId.Building(20), Port = CatId.Building(50), Dwelling = CatId.Building(8);

        [Test]
        public void Waiver_IsByPlacementRule_CoastDesignsYes_OtherDesignsNo()
        {
            foreach (var d in Cat.Buildings)
            {
                bool coast = d.Placement == PlacementRule.Coast;
                Assert.AreEqual(coast || Sites.IsRawCollector(d), Sites.WaivesWaterPoint(d), CatId.Code(d.CatId));
            }
            Assert.IsTrue(Sites.WaivesWaterPoint(Cat.Building(FerryYard)));
            Assert.IsTrue(Sites.WaivesWaterPoint(Cat.Building(Shipyard)));
            Assert.IsTrue(Sites.WaivesWaterPoint(Cat.Building(Port)));
            Assert.IsFalse(Sites.WaivesWaterPoint(Cat.Building(Dwelling)));
        }

        [Test]
        public void Fixture_FerryYard_SitedOnAShoreWaterPoint_Built_TheWaterStillServes_ADwellingStillRefused()
        {
            var yard = Cat.Building(FerryYard);
            PrimitiveFixture f = null; WaterPoint wp = null;
            for (ulong seed = 31; seed < 80 && wp == null; seed++)
            {
                f = PrimitiveFixture.Create(seed, 3, t => { t.Population.CarryWeight = 40; t.Unification.UN5.CarryStrength = 40; });
                Rest(f);
                foreach (var w in f.U.WaterPoints.Where(x => x.Fresh).OrderBy(x => x.Id))
                    if (UnifiedBoard.IsCoast(f.Grid, w.Node) && WaterRoutes.OnWater(f.Grid, w.Node)
                        && Sites.SiteStatus(f.S, FerryYard, w.Node) == MotorStatus.Accepted) { wp = w; break; }
            }
            Assert.IsNotNull(wp, "a fresh water point on a free shore node");
            var s = f.S;
            Assert.IsTrue(f.U.Index.Any(s, wp.Node, SpatialKind.WaterPoint));
            // a non-coast design whose rule the node satisfies (Land or Any) is still refused there by the water point alone
            var land = Cat.Buildings.First(d => (d.Placement == PlacementRule.Land || d.Placement == PlacementRule.Any) && d.Levels.Count > 0 && !Sites.WaivesWaterPoint(d));
            Assert.AreEqual(MotorStatus.Occupied, Sites.SiteStatus(s, land.CatId, wp.Node), CatId.Code(land.CatId) + " still refuses the water-point node");

            // through the normal site path: USE Placement, contributions, labour
            var a = f.People().First();
            Knowledge.Learn(f.Rec(a).Brain, KnowledgeKind.Design, CatId.Row(FerryYard));
            f.Place(a, StandBy(f, a, wp.Node));
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Placement, wp.Node), design: FerryYard), "place the ferry yard on the shore water point");
            var x = f.U.Sites.Single(q => q.Design == FerryYard && q.Node == wp.Node);
            foreach (var m in yard.Levels[0].Materials)
                for (int k = 0; k < m.Count; k++) { Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Site, x.Id), src: Give(f, a, m.Ware, 1)), m.Ware.ToString()); }
            int units = 0;
            while (f.U.Sites.Any(q => q.Id == x.Id)) { Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Site, x.Id))); Assert.Less(++units, 400); }
            Assert.IsTrue(f.U.Buildings.Any(b => b.Cat == FerryYard && b.Node == wp.Node), "the ferry yard stands on the water-point node");
            Assert.IsNotNull(World.WaterPointById(f.U, wp.Id), "the water point is still there");

            // the point stays usable: drink and wash at it, standing next to the yard
            Rest(f); f.Place(a, StandBy(f, a, wp.Node));
            f.Rec(a).Needs[(int)NeedChannel.Thirst - NeedChannels.FirstExtension] = 900;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.WaterPoint, wp.Id), 0, 1), "drink at the yard's water point");
            Assert.Less(Needs.Pressure(s, a.Id, NeedChannel.Thirst), 900, "thirst relieved");
            f.Rec(a).Needs[(int)NeedChannel.Hygiene - NeedChannels.FirstExtension] = 900;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.WaterPoint, wp.Id), 0, 2), "wash at the yard's water point");
            Assert.IsEmpty(Bad(f));
        }

        /// <summary>
        /// Regression (R162): the berths a shipped settlement world lets exist, standing at tick 0 or with a legal free node for one
        /// of its factions, summed over the ferry yard, shipyard and port. The floors are the counts measured with R162 on 5 Dec;
        /// before R162 they were one 1/0/0, two 2/2/0, three 3/4/2 and no world had any legal free berth node.
        /// </summary>
        [TestCase("one", 900001, 1), TestCase("one", 900002, 1), TestCase("one", 900003, 0)]
        [TestCase("two", 900001, 2), TestCase("two", 900002, 2), TestCase("two", 900003, 2)]
        [TestCase("three", 900001, 4), TestCase("three", 900002, 4), TestCase("three", 900003, 4)]
        public void ShippedWorlds_Berths_StandOrHaveALegalNode_AtLeastTheMeasuredCount(string world, long seed, int floor)
        {
            var w = CommunityWorld.BuildSettlement(world, seed, 1, false);
            var s = w.Sim.State; var u = s.Unification; var g = s.Territory.Grid;
            var factions = new SortedSet<int>(w.People.Select(id => s.Population.Find(id)).Where(n => n != null).Select(n => (int)n.Faction));
            var berths = new[] { FerryYard, Shipyard, Port };
            int standing = u.Buildings.Count(b => berths.Contains(b.Cat));
            int legal = 0;
            foreach (var d in berths)
                for (int n = 0; n < g.Count; n++)
                    if (UnifiedBoard.IsCoast(g, n) && factions.Any(fa => Sites.SiteStatus(s, d, n, fa) == MotorStatus.Accepted)) legal++;
            TestContext.WriteLine(world + " " + seed + ": standing berths " + standing + ", legal free berth nodes " + legal);
            Assert.GreaterOrEqual(standing + legal, floor);
        }

        static int StandBy(PrimitiveFixture f, Npc a, int node)
        {
            var g = f.Grid;
            for (int d = 0; d < 6; d++)
            {
                int w = g.Neighbour(node, d);
                if (w >= 0 && g.IsLand(w) && Motor.Passable(f.S, w) && !f.People().Any(p => p.Id != a.Id && p.Node == w)) return w;
            }
            Assert.Fail("no place to stand next to " + node);
            return -1;
        }
    }
}
