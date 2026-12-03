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
    /// <summary>D25.7: the city is BLD-001 level 2 (10 hay + 15 stone + 900 labour; storage 80, sleep 20, fixtures 20), only for a hall
    /// bound to an HQ with HqMode 1; it sets the legacy <c>Hq.Citadel</c>, which gives radius 10 (<c>D20.CityDevRadius</c>) and roll
    /// weight 2 (D25.8).</summary>
    [Parallelizable(ParallelScope.None)]
    public class D25CityTests
    {
        static readonly ushort Hall = HqRules.HallDesign;

        static PrimitiveFixture Hq(int hqMode = 1)
        {
            var f = PrimitiveFixture.Create(31, 3, t => { t.Population.CarryWeight = 40; t.Unification.UN5.CarryStrength = 40; t.Unification.D20.HqMode = hqMode; });
            Rest(f);
            return f;
        }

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

        static (God.Sim.Unified.Building hall, Npc a) HallAndPerson(PrimitiveFixture f)
        {
            var hall = f.U.Buildings.First(b => b.Cat == Hall && b.Hq != 0 && b.Faction == 0);
            var a = f.People().First(x => (int)x.Faction == 0);
            Knowledge.Learn(f.Rec(a).Brain, KnowledgeKind.Design, CatId.Row(Hall));
            Stand(f, a, hall.Node);
            return (hall, a);
        }

        [Test]
        public void D25_City_ContributedAndLaboured_Level2_Citadel_Radius10_Weight2()
        {
            var f = Hq();
            var g = f.Grid; var t = f.S.Territory;
            var (hall, a) = HallAndPerson(f);
            var hq = t.HqOf(hall.Hq);
            Assert.IsFalse(hq.Citadel);
            Assert.AreEqual(6, HqRules.RadiusOf(f.S, hq));
            int in10 = Enumerable.Range(0, g.Count).First(n => g.IsLand(n) && g.InCircle(hall.Node, n, 10) && !g.InCircle(hall.Node, n, 9) && !HqRules.InArea(f.S, 0, n));
            int out11 = Enumerable.Range(0, g.Count).First(n => g.IsLand(n) && g.InCircle(hall.Node, n, 11) && !g.InCircle(hall.Node, n, 10) && !HqRules.InArea(f.S, 0, n));
            int out7 = Enumerable.Range(0, g.Count).First(n => g.IsLand(n) && g.InCircle(hall.Node, n, 7) && !g.InCircle(hall.Node, n, 6) && !HqRules.InArea(f.S, 0, n));
            var hexes = f.S.Board.Topology.VertexHexes(hq.Corner).ToArray();
            var w0 = hexes.Select(h => AllowanceRules.Weight(f.S, h)).ToArray();

            // the upgrade site (the hall's upgrade-l2 row, slot 3)
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, hall.Id), 0, 3));
            var x = f.U.Sites.Single(s => s.UpgradeOf == hall.Id);
            Assert.AreEqual(2, x.Level); Assert.AreEqual(900, x.LabourNeed);
            var site = T(TargetKind.Site, x.Id);
            for (int i = 0; i < 10; i++) { Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, site, Give(f, a, Ware.Hay, 1)), "hay " + i); }
            for (int i = 0; i < 14; i++) { Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, site, Give(f, a, Ware.Stone, 1)), "stone " + i); }
            int units = 0;
            while (x.LabourDone < x.LabourNeed) { Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, site)); Assert.Less(++units, 100); }
            Assert.AreEqual(30, units, "900 labour ticks in 30-tick units");
            // partial materials: no city
            Assert.IsTrue(f.U.Sites.Contains(x), "14 stone of 15: not complete");
            Assert.AreEqual(1, hall.Level); Assert.IsFalse(hq.Citadel);
            Assert.IsFalse(HqRules.InArea(f.S, 0, in10), "still radius 6");
            // D26.1 (was: upgrade sites never expire): a city site expires progress-scaled; at 980 permille it survives 15 idle days
            // (4 x (1 + 3 x 0.98) = 15.76); D26Tests cover the expiry itself
            Assert.AreEqual(980, HqRules.Progress(f.S, x));
            int tpd = SimCalendar.Of(f.S).TicksPerDay;
            long saved = f.S.Tick;
            f.S.Tick = ((x.LastWork / tpd) + 15) * tpd; HqRules.ExpireSites(f.S, null);
            Assert.IsTrue(f.U.Sites.Contains(x), "a nearly done city site survives 15 idle days");
            f.S.Tick = saved;
            Rest(f);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, site, Give(f, a, Ware.Stone, 1)), "the 15th stone");
            Assert.IsFalse(f.U.Sites.Contains(x), "complete");
            Assert.AreEqual(2, hall.Level);
            Assert.IsTrue(hq.Citadel, "a bound hall at level 2 is a city");
            Assert.AreEqual(80, Buildings.Capacity(f.S, hall));
            Assert.AreEqual(20, Fixtures.Slots(f.S, hall));
            Assert.AreEqual(20, f.U.Book.Building(Hall).Levels[1].SleepSpots);
            Assert.AreEqual(10, HqRules.RadiusOf(f.S, hq));
            Assert.IsTrue(HqRules.InArea(f.S, 0, in10), "radius 10: in");
            Assert.IsFalse(HqRules.InArea(f.S, 0, out11), "radius 10: 11 out");
            Assert.IsTrue(HqRules.InArea(f.S, 0, out7), "7 was out before, in now");
            for (int i = 0; i < hexes.Length; i++) Assert.AreEqual(w0[i] + 1, AllowanceRules.Weight(f.S, hexes[i]), "roll weight 2 (was 1) on each hex of the corner");
            Assert.AreEqual(2, AllowanceRules.HqWeight(hq));
            Assert.AreEqual(1, f.Of<SiteCompleted>().Count(e => e.Site == x.Id && e.Building == hall.Id && e.Level == 2));
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void D25_City_Disabled_ForAnUnboundHall_AndWithHqMode0()
        {
            var f = Hq();
            var g = f.Grid;
            var (hall, a) = HallAndPerson(f);
            Assert.AreEqual(MotorStatus.Accepted, Sites.UpgradeLegal(f.S, Hall, 2, hall.Id), "a bound hall, HqMode 1");
            // an unbound hall (no HQ)
            int free = Enumerable.Range(0, g.Count).First(n => g.IsLand(n) && Motor.Passable(f.S, n) && g.Distance(n, hall.Node) > 20 && Sites.SiteStatus(f.S, CatId.Building(8), n) == MotorStatus.Accepted);
            var loose = Buildings.Create(f.S, null, Hall, 1, free, 0, 0, null, f.S.Tick);
            f.U.Index.Reset();
            Assert.AreEqual(0, loose.Hq);
            Assert.AreEqual(MotorStatus.Disabled, Sites.UpgradeLegal(f.S, Hall, 2, loose.Id), "an unbound hall never becomes a city");
            // HqMode 0: no hall upgrades at all (even one bound to an HQ record)
            var f0 = Hq(0);
            var h0 = f0.S.Territory.Hqs.First(h => !h.Site);
            int n0 = Enumerable.Range(0, f0.Grid.Count).First(n => f0.Grid.IsLand(n) && Motor.Passable(f0.S, n));
            var b0 = Buildings.Create(f0.S, null, Hall, 1, n0, 0, 0, null, f0.S.Tick);
            b0.Hq = h0.Id; f0.U.Index.Reset();
            Assert.AreEqual(MotorStatus.Disabled, Sites.UpgradeLegal(f0.S, Hall, 2, b0.Id), "HqMode 0: Disabled");
            // SyncCity keeps Citadel == (level >= 2) and ignores unbound halls
            HqRules.SyncCity(f.S, loose);
            Assert.IsFalse(f.S.Territory.Hqs.Any(h => h.Citadel));
        }
    }
}
