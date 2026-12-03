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
    /// R122 (lead, provisional; D26 corridor study): a raw collector is an open yard and may stand on a node that holds a natural water
    /// point; the water point stays usable. Other designs still refuse a water-point node. Mechanical fixture, no brain.
    /// </summary>
    [Parallelizable(ParallelScope.None)]
    public class D26ClayWaterTests
    {
        [Test]
        public void ClayCollector_OnAWaterPointNode_IsPlacedBuilt_AndTheWaterStillServesDrinking()
        {
            var clay = World.CollectorOf(Ware.Clay);
            Assert.IsNotNull(clay);
            Assert.IsTrue(Sites.IsRawCollector(clay));
            PrimitiveFixture f = null; WaterPoint wp = null; int fac = -1;
            for (ulong seed = 31; seed < 60 && wp == null; seed++)
            {
                f = PrimitiveFixture.Create(seed, 3, t => { t.Population.CarryWeight = 40; t.Unification.UN5.CarryStrength = 40; t.Unification.D20.HqMode = 1; });
                Rest(f);
                foreach (var w in f.U.WaterPoints.Where(x => x.Fresh).OrderBy(x => x.Id))
                {
                    if (!World.RuleFits(f.S, clay, w.Node)) continue;
                    for (int k = 0; k < 6 && fac < 0; k++)
                        if (f.People().Any(p => (int)p.Faction == k) && Sites.SiteStatus(f.S, clay.CatId, w.Node, k) == MotorStatus.Accepted) fac = k;
                    if (fac >= 0) { wp = w; break; }
                }
            }
            Assert.IsNotNull(wp, "a fresh water point on a clay-collector node inside some start area");
            var s = f.S;
            Assert.IsTrue(f.U.Index.Any(s, wp.Node, SpatialKind.WaterPoint));
            Assert.AreEqual(MotorStatus.Occupied, Sites.SiteStatus(s, CatId.Building(8), wp.Node, fac), "a dwelling still refuses a water-point node");

            var a = f.People().First(p => (int)p.Faction == fac);
            Knowledge.Learn(f.Rec(a).Brain, KnowledgeKind.Design, CatId.Row(clay.CatId));
            f.Place(a, StandBy(f, a, wp.Node));
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Placement, wp.Node), design: clay.CatId), "place the clay collector on the water point");
            var x = f.U.Sites.Single(q => q.Design == clay.CatId && q.Node == wp.Node);
            foreach (var m in clay.Levels[0].Materials)
                for (int k = 0; k < m.Count; k++) { Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Site, x.Id), src: Give(f, a, m.Ware, 1))); }
            int units = 0;
            while (f.U.Sites.Any(q => q.Id == x.Id)) { Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Site, x.Id))); Assert.Less(++units, 200); }
            Assert.IsTrue(f.U.Buildings.Any(b => b.Cat == clay.CatId && b.Node == wp.Node), "the collector stands on the water-point node");
            Assert.IsNotNull(World.WaterPointById(f.U, wp.Id), "the water point is still there");

            // drink and wash at the same point afterwards, standing next to the collector
            for (int r = 0; r < 2; r++)
            {
                Rest(f); f.Place(a, StandBy(f, a, wp.Node));
                f.Rec(a).Needs[(int)NeedChannel.Thirst - NeedChannels.FirstExtension] = 900;
                Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.WaterPoint, wp.Id), 0, 1), "drink at the collector's water point");
                Assert.Less(Needs.Pressure(s, a.Id, NeedChannel.Thirst), 900, "thirst relieved");
            }
            f.Rec(a).Needs[(int)NeedChannel.Hygiene - NeedChannels.FirstExtension] = 900;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.WaterPoint, wp.Id), 0, 2), "wash at the collector's water point");
            Assert.IsEmpty(Bad(f));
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
