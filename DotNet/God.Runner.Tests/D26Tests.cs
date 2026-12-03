using System;
using System.Collections.Generic;
using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Comms;
using God.Sim.Learning;
using God.Sim.Population;
using God.Sim.Unified;
using God.Train.Heuristic;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;
using TargetKind = God.Sim.Unified.TargetKind;

namespace God.Runner.Tests
{
    /// <summary>D26 (owner, 3 Dec 2026): D26.1 city (hall L2) sites expire progress-scaled, their materials on the ground, the hall kept at
    /// its level with its HQ; D26.2 the diagnostic endowment (two roads + one HQ of all four wares); D26.3 construction-site perception
    /// (required, contributed, outstanding, labour; within sight only), the heuristic's memory of it and a gesture that carries it;
    /// D26.4 two people (of two factions) contributing to one site, every contribution an event with its contributor.</summary>
    [Parallelizable(ParallelScope.None)]
    public class D26Tests
    {
        static readonly ushort Hall = HqRules.HallDesign;

        static PrimitiveFixture Hq(int endow = 0)
        {
            var f = PrimitiveFixture.Create(31, 3, t => { t.Population.CarryWeight = 40; t.Unification.UN5.CarryStrength = 40; t.Unification.D20.HqMode = 1; t.Unification.D20.StartEndowMissing = endow; });
            Rest(f);
            return f;
        }

        /// <summary>Places <paramref name="a"/> on the <paramref name="k"/>-th free neighbour of <paramref name="node"/>, facing it.</summary>
        static void StandAt(PrimitiveFixture f, Npc a, int node, int k = 0)
        {
            var g = f.Grid;
            for (int d = 0; d < 6; d++)
            {
                int w = g.Neighbour(node, d);
                if (w < 0 || !g.IsLand(w) || !Motor.Passable(f.S, w)) continue;
                if (k-- > 0) continue;
                int back = -1; for (int q = 0; q < 6; q++) if (g.Neighbour(w, q) == node) back = q;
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
            StandAt(f, a, hall.Node);
            return (hall, a);
        }

        /// <summary>A city (L2) site on the faction-0 hall, placed by its first person through the hall's upgrade row (slot 3).</summary>
        static ConstructionSite CitySite(PrimitiveFixture f, God.Sim.Unified.Building hall, Npc a)
        {
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, hall.Id), 0, 3));
            return f.U.Sites.Single(s => s.UpgradeOf == hall.Id);
        }

        static int GroundAt(PrimitiveFixture f, int node, Ware w) => f.S.Population.Lots.Where(l => l.Node == node && l.Lot.Ware == w).Sum(l => l.Lot.Count);

        /// <summary>Whole idle days after which an idle site expires under ExpireSites (checked once a day); -1 if not by day 30 (as D23Tests).</summary>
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

        // ---------------- D26.1 ----------------

        [Test]
        public void D26_1_CitySite_Expires_MaterialsOnTheGround_HallStaysL1_WithItsHq()
        {
            var f = Hq();
            var (hall, a) = HallAndPerson(f);
            var hq = f.S.Territory.HqOf(hall.Hq);
            int hay0 = GroundAt(f, hall.Node, Ware.Hay), stone0 = GroundAt(f, hall.Node, Ware.Stone);
            var x = CitySite(f, hall, a);
            Assert.IsTrue(HqRules.CityUpgradeSite(f.S, x));
            var site = T(TargetKind.Site, x.Id);
            for (int i = 0; i < 3; i++) { Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, site, Give(f, a, Ware.Hay, 1)), "hay " + i); }
            for (int i = 0; i < 2; i++) { Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, site, Give(f, a, Ware.Stone, 1)), "stone " + i); }
            Assert.AreEqual(100, HqRules.Progress(f.S, x), "5 of 25 units, no labour: (0 + 200) / 2");
            int bin = x.Bin;
            // 4 x (1 + 3 x 0.1) = 5.2 idle days: survives day 5, gone at day 6
            Assert.AreEqual(6, ExpiryDay(f, x));
            Assert.IsFalse(f.U.Sites.Contains(x), "the stale city site is removed");
            Assert.AreEqual(3, GroundAt(f, hall.Node, Ware.Hay) - hay0, "its hay lies on the ground at the site node");
            Assert.AreEqual(2, GroundAt(f, hall.Node, Ware.Stone) - stone0, "its stone too");
            Assert.IsNull(Goods.BinById(f.S.Population, bin), "the empty site bin is gone");
            Assert.AreEqual(1, hall.Level, "the hall stays at level 1");
            Assert.IsTrue(f.U.Buildings.Contains(hall));
            Assert.AreSame(hq, f.S.Territory.HqOf(hall.Hq), "the hall keeps its HQ record");
            Assert.IsFalse(hq.Site); Assert.IsFalse(hq.Citadel, "no city");
            Assert.AreEqual(1, f.U.CitySitesExpired, "D26.1 counter");
            Assert.AreEqual(0, f.U.HqSitesExpired); Assert.AreEqual(0, f.U.RoadSitesExpired);
            Assert.AreEqual(0, f.U.ExpiredByProgress.Sum(), "the D25 WP1 buckets count HQ and road sites only");
            Assert.AreEqual(MotorStatus.Accepted, Sites.UpgradeLegal(f.S, Hall, 2, hall.Id), "a new city upgrade may begin (not prohibited)");
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void D26_1_CitySite_ExpiryIsProgressScaled_LikeRoadAndHqSites()
        {
            foreach (int scale in new[] { 3, 0 })
            {
                // empty: 4 days
                var f = Hq();
                f.S.Tuning.Unification.D20.ExpireProgressScale = scale;
                var (hall, a) = HallAndPerson(f);
                var x = CitySite(f, hall, a);
                Assert.AreEqual(0, HqRules.Progress(f.S, x));
                Assert.AreEqual(4, ExpiryDay(f, x), "empty, scale " + scale);
                // labour done, no materials (500 permille): 4 x (1 + 3 x 0.5) = 10 days; the flat rule (scale 0) 4
                var g = Hq();
                g.S.Tuning.Unification.D20.ExpireProgressScale = scale;
                var (hall2, a2) = HallAndPerson(g);
                var y = CitySite(g, hall2, a2);
                y.LabourDone = y.LabourNeed; // fixture: the labour half of the progress
                Assert.AreEqual(500, HqRules.Progress(g.S, y));
                Assert.AreEqual(scale == 3 ? 10 : 4, ExpiryDay(g, y), "half done, scale " + scale);
                Assert.AreEqual(1, g.U.CitySitesExpired);
                Assert.AreEqual(1, hall2.Level);
            }
        }

        [Test]
        public void D26_1_OrdinaryUpgradeSites_KeepTodaysRule_NeverExpire()
        {
            var f = Hq();
            var (hall, a) = HallAndPerson(f);
            var g = f.Grid; var book = f.U.Book;
            ushort design = 0;
            for (int r = 2; r < 400 && design == 0; r++) { var d = book.Building(CatId.Building(r)); if (d != null && d.Levels.Count >= 2 && CatId.Building(r) != Hall) design = CatId.Building(r); }
            Assert.AreNotEqual(0, design, "a non-hall design with a level 2");
            int free = Enumerable.Range(0, g.Count).First(n => g.IsLand(n) && Motor.Passable(f.S, n) && g.Distance(n, hall.Node) > 20 && Sites.SiteStatus(f.S, CatId.Building(8), n) == MotorStatus.Accepted);
            var b = Build(f, design, free);
            var x = Sites.PlaceUpgrade(f.S, null, a.Id, b, 2, ControlOrigin.Fixture);
            Assert.IsFalse(HqRules.CityUpgradeSite(f.S, x));
            Assert.AreEqual(-1, ExpiryDay(f, x), "an ordinary upgrade site does not expire (D26.1 is the city only)");
            Assert.AreEqual(0, f.U.CitySitesExpired);
        }

        // ---------------- D26.2 ----------------

        [Test]
        public void D26_2_Endow2_AllFourWares_TwoRoadsAndOneHq_WhateverTheHexes()
        {
            var f0 = Hq(0); var f1 = Hq(1); var f2 = Hq(2);
            var road = f2.U.Book.Building(RoadRules.RoadDesign); var hd = f2.U.Book.Building(Hall);
            int halls = 0;
            foreach (var hq in f2.S.Territory.Hqs.Where(h => !h.Site))
            {
                var h0 = HqRules.HallOf(f0.S, hq.Id); var h1 = HqRules.HallOf(f1.S, hq.Id); var h2 = HqRules.HallOf(f2.S, hq.Id);
                halls++;
                foreach (var w in HqRules.EndowWares)
                {
                    int need = 2 * road.Levels[0].Materials.Where(m => m.Ware == w).Sum(m => (int)m.Count) + hd.Levels[0].Materials.Where(m => m.Ware == w).Sum(m => (int)m.Count);
                    Assert.Greater(need, 0, w + " is a road or HQ material");
                    Assert.AreEqual(need, BinCount(f2, h2.Storage, w) - BinCount(f0, h0.Storage, w), "hall " + h2.Id + " " + w + ": 2 roads + 1 HQ");
                    int d1 = BinCount(f1, h1.Storage, w) - BinCount(f0, h0.Storage, w);
                    Assert.IsTrue(d1 == 0 || d1 == need, "endow 1 unchanged: none or the missing type's count");
                }
            }
            Assert.Greater(halls, 0);
            Assert.AreEqual(11, 2 * 3 + 5, "Log 11, Clay 11 (2 x 3 + 5), Sheep 5, Hay 5 (D25.6 costs)");
            // the runner: --endow-missing 2 is a diagnostic arm, not the default; 3 is refused
            var p2 = HeuristicRun.D18Options(new Dictionary<string, string> { ["endow-missing"] = "2" });
            Assert.IsFalse(p2.D18Default);
            var t = new SimTuning(); HeuristicRun.ApplyTuning(new HRunSpec().WorldFrom(p2), t);
            Assert.AreEqual(2, t.Unification.D20.StartEndowMissing);
            Assert.Throws<ArgumentException>(() => HeuristicRun.ApplyTuning(new HRunSpec { EndowMissing = 3 }, new SimTuning()));
            Assert.AreEqual(0, new SimTuning().Unification.D20.StartEndowMissing, "the default is none");
        }

        // ---------------- D26.3 ----------------

        [Test]
        public void D26_3_SitePercept_RequiredContributedOutstandingLabour_InSightOnly()
        {
            var f = Hq();
            var (hall, a) = HallAndPerson(f);
            var x = CitySite(f, hall, a);
            var site = T(TargetKind.Site, x.Id);
            for (int i = 0; i < 3; i++) { Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, site, Give(f, a, Ware.Hay, 1))); }
            for (int i = 0; i < 2; i++) { Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, site, Give(f, a, Ware.Stone, 1))); }
            Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, site));
            int done = x.LabourDone;
            Assert.Greater(done, 0);
            var p = new Percept(); Percept.Encode(f.S, a.Id, ref p);
            int e = p.SlotOfSite(x.Id);
            Assert.GreaterOrEqual(e, 0, "the site beside it is perceived");
            Assert.IsTrue(p.SiteSeen[e]);
            Assert.AreEqual(2, p.SiteLevel[e]);
            int k = e * Percept.SiteMats;
            Assert.AreEqual(Ware.Hay, p.SiteWare[k]); Assert.AreEqual(10, p.SiteRequired[k]); Assert.AreEqual(3, p.SiteHeld[k]); Assert.AreEqual(7, p.SiteOutstanding(e, 0));
            Assert.AreEqual(Ware.Stone, p.SiteWare[k + 1]); Assert.AreEqual(15, p.SiteRequired[k + 1]); Assert.AreEqual(2, p.SiteHeld[k + 1]); Assert.AreEqual(13, p.SiteOutstanding(e, 1));
            Assert.AreEqual(Ware.None, p.SiteWare[k + 2]);
            Assert.AreEqual(7, p.SiteOutstandingOf(e, Ware.Hay)); Assert.AreEqual(-1, p.SiteOutstandingOf(e, Ware.Log), "not required");
            Assert.AreEqual(x.LabourNeed - done, p.SiteLabourLeft(e));
            Assert.AreEqual(x.LabourNeed, p.SiteLabourNeed[e]); Assert.AreEqual(done, p.SiteLabourDone[e]);
            for (int q = 0; q < p.EntityCount; q++) Assert.AreEqual(p.EntityKind[q] == SpatialKind.Site, p.SiteSeen[q], "only sites carry site facts");
            // Obs v1 is unchanged: the site's entity fields 4-7 stay 0 (struct only; the neural encoding is a Phase 4 change)
            int o = ObsSchema.OffsetOf("entities") + e * ObsSchema.EntityFields;
            for (int q = 4; q < 8; q++) Assert.AreEqual(0, p.V[o + q]);
            // out of sight: nothing
            var b = f.People().First(n => n.Id != a.Id);
            var g = f.Grid;
            int far = Enumerable.Range(0, g.Count).First(n => g.IsLand(n) && Motor.Passable(f.S, n) && g.Distance(n, x.Node) > p.Sight + 2);
            f.Place(b, far);
            var pb = new Percept(); Percept.Encode(f.S, b.Id, ref pb);
            Assert.AreEqual(-1, pb.SlotOfSite(x.Id), "a site beyond sight is not perceived");
            for (int q = 0; q < pb.EntityCount; q++) if (pb.SiteSeen[q]) Assert.LessOrEqual(g.Distance(far, pb.EntityNode[q]), pb.Sight);
        }

        [Test]
        public void D26_3_Heuristic_RemembersSiteNeeds_OnlyWithSiteNeeds()
        {
            foreach (int on in new[] { 1, 0 })
            {
                var (sim, heur, ids) = D25FoundingTests.World(900001, 12, sp => sp.SiteNeeds = on);
                var s = sim.State;
                Assert.AreEqual(on != 0, heur.SiteNeeds);
                var hq = s.Territory.Hqs.First(h => (int)h.Faction == 0 && !h.Site);
                var hall = HqRules.HallOf(s, hq.Id);
                var x = Sites.PlaceUpgrade(s, null, ids[0], hall, 2, ControlOrigin.Fixture);
                Assert.Greater(Goods.Produce(s, null, Holder.Bin(x.Bin), Ware.Hay, 3, -1, 0, Owner.None, ProduceReason.Placed, 0, 0), 0);
                for (int k = 0; k < 120; k++) sim.Step(1);
                var seen = ids.Select(id => heur.MindOf(id)).Where(m => m != null).SelectMany(m => m.SitesSeen).Where(q => q.Site == x.Id).ToList();
                if (on == 0) { Assert.IsEmpty(ids.Select(id => heur.MindOf(id)).Where(m => m != null).SelectMany(m => m.SitesSeen), "off: nothing remembered"); continue; }
                Assert.IsNotEmpty(seen, "someone near the hall saw the city site and remembers it");
                foreach (var q in seen)
                {
                    Assert.AreEqual(x.Node, q.Node);
                    Assert.That(q.Outstanding(Ware.Hay), Is.InRange(0, 7), "at most 7 hay outstanding (3 of 10 held when placed)");
                    Assert.That(q.Outstanding(Ware.Stone), Is.InRange(0, 15));
                    Assert.AreEqual(-1, q.Outstanding(Ware.Log), "not a city material");
                }
            }
            Assert.IsTrue(HeuristicRun.D18Options(new Dictionary<string, string> { ["site-needs"] = "0" }).D18Default, "--site-needs 0 is the default");
            Assert.IsFalse(HeuristicRun.D18Options(new Dictionary<string, string> { ["site-needs"] = "1" }).D18Default);
        }

        [Test]
        public void D26_3_ASiteNeed_IsCommunicable_PlaceWareQuantity()
        {
            var f = Hq();
            var (hall, a) = HallAndPerson(f);
            var x = CitySite(f, hall, a);
            var b = f.People().First(n => n.Id != a.Id);
            StandAt(f, b, hall.Node, 1);
            Rest(f);
            var c = new PrimitiveControl { Control = Prim.Gesture, Actor = a.Id, Target = new TargetRef(TargetKind.Npc, b.Id), Gesture = (byte)GestureAct.Report,
                R1 = new Referent { Kind = ReferentKind.Place, Id = x.Node }, R2 = new Referent { Kind = ReferentKind.Ware, Ware = (short)Ware.Stone }, Quantity = 15 };
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(c));
            var p = new Percept(); Percept.Encode(f.S, b.Id, ref p);
            Assert.Greater(p.HeardCount, 0);
            var h = p.Heard[0];
            Assert.AreEqual(a.Id, h.Speaker); Assert.AreEqual((byte)GestureAct.Report, h.Act);
            Assert.AreEqual(ReferentKind.Place, h.R1.Kind); Assert.AreEqual(x.Node, h.R1.Id);
            Assert.AreEqual(ReferentKind.Ware, h.R2.Kind); Assert.AreEqual((short)Ware.Stone, h.R2.Ware);
            Assert.AreEqual(15, h.Quantity, "the site's outstanding stone, told");
        }

        // ---------------- D26.4 ----------------

        [Test]
        public void D26_4_TwoPeopleOfTwoFactions_ContributeToOneSite_BothRecorded()
        {
            var f = Hq();
            var (hall, a) = HallAndPerson(f);
            var c = f.People().First(n => (int)n.Faction != (int)a.Faction);
            StandAt(f, c, hall.Node, 1);
            var x = CitySite(f, hall, a);
            var site = T(TargetKind.Site, x.Id);
            Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, site, Give(f, a, Ware.Hay, 2)), "a: hay");
            Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, c, site, Give(f, c, Ware.Stone, 3)), "c (another faction): stone");
            Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, site), "a: labour");
            Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, c, site), "c: labour");
            var mats = f.Of<MaterialContributed>().Where(e => e.Site == x.Id).ToList();
            Assert.IsTrue(mats.Any(e => e.Actor == a.Id && e.Ware == Ware.Hay && e.Units == 2), "a's hay, with its contributor");
            Assert.IsTrue(mats.Any(e => e.Actor == c.Id && e.Ware == Ware.Stone && e.Units == 3), "c's stone, with its contributor");
            var lab = f.Of<LabourContributed>().Where(e => e.Site == x.Id).ToList();
            Assert.IsTrue(lab.Any(e => e.Actor == a.Id) && lab.Any(e => e.Actor == c.Id), "both laboured");
            Assert.IsTrue(x.Contributors.Any(q => q.Npc == a.Id) && x.Contributors.Any(q => q.Npc == c.Id), "both are provenance on the site");
            Assert.AreEqual(2, Sites.Held(f.S, x.Bin, Ware.Hay)); Assert.AreEqual(3, Sites.Held(f.S, x.Bin, Ware.Stone));
            // a third person in sight sees the joint progress
            var o = f.People().First(n => n.Id != a.Id && n.Id != c.Id);
            StandAt(f, o, hall.Node, 2);
            var p = new Percept(); Percept.Encode(f.S, o.Id, ref p);
            int e1 = p.SlotOfSite(x.Id);
            Assert.GreaterOrEqual(e1, 0);
            Assert.AreEqual(8, p.SiteOutstandingOf(e1, Ware.Hay)); Assert.AreEqual(12, p.SiteOutstandingOf(e1, Ware.Stone));
            Assert.AreEqual(x.LabourNeed - x.LabourDone, p.SiteLabourLeft(e1));
            Assert.IsEmpty(Bad(f));
        }
    }
}
