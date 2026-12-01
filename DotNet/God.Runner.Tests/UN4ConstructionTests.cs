using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;
using TargetKind = God.Sim.Unified.TargetKind;

namespace God.Runner.Tests
{
    /// <summary>
    /// UN4 (slice 2 subset, spec 13: T1, T2, T3, T5, T6, T7 and a material/conservation case): construction by the generic USE control
    /// on the generated catalogue's rows. Every control here is a scripted fixture (origin Fixture): mechanics, never autonomous
    /// behaviour.
    /// </summary>
    [Parallelizable(ParallelScope.None)]
    public class UN4ConstructionTests
    {
        const ushort Woodcutter = 2005;

        static void Know(PrimitiveFixture f, Npc a, ushort design) => Assert.IsTrue(Knowledge.Learn(f.Rec(a).Brain, KnowledgeKind.Design, CatId.Row(design)));

        /// <summary>A stocked log node, a legal woodcutter placement within its collection radius, the builder on a neighbour facing it.</summary>
        static PrimitiveFixture Setup(out Npc a, out Npc b, out RawNode raw, out int site, bool know = true)
        {
            var f = Make(31, 3, carry: 30);
            raw = Raw(f, Ware.Log);
            Materialise(f, raw, 6);
            a = f.Person(0); b = f.Person(1);
            SendAway(f, raw.Node, a, b);
            var g = f.Grid;
            site = -1; int stand = -1; byte dir = 0;
            for (int v = 0; v < g.Count && site < 0; v++)
            {
                if (!g.IsLand(v) || g.Distance(v, raw.Node) > 2 || g.Distance(v, raw.Node) == 0) continue;
                for (int d = 0; d < 6 && site < 0; d++)
                {
                    int w = g.Neighbour(v, d);
                    if (w < 0 || !g.IsLand(w) || !Motor.Passable(f.S, w) || w == raw.Node) continue;
                    f.Place(a, w);
                    if (Sites.Legal(f.S, a.Id, Woodcutter, v) != MotorStatus.Accepted) continue;
                    int back = -1; for (int k = 0; k < 6; k++) if (g.Neighbour(w, k) == v) back = k;
                    site = v; stand = w; dir = (byte)back;
                }
            }
            Assert.GreaterOrEqual(site, 0, "a legal woodcutter placement near the log node");
            f.Place(a, stand, dir);
            f.Place(b, stand, dir);
            if (know) Know(f, a, Woodcutter);
            return f;
        }

        static TargetRef Placement(int node) => T(TargetKind.Placement, node);

        [Test]
        public void EC01_Level1_ZeroMaterials_RealWork()
        {
            var f = Setup(out var a, out _, out _, out int node);
            long builtBefore = f.Of<Consumed>().Count(x => x.Reason == ConsumeReason.Built);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, Placement(node), design: Woodcutter, check: true));
            var x = f.U.Sites.Single();
            Assert.AreEqual(Woodcutter, x.Design); Assert.AreEqual(node, x.Node); Assert.AreEqual(600, x.LabourNeed); Assert.AreEqual(a.Id, x.Founder);
            Assert.AreEqual(0, BinCount(f, x.Bin), "the site bin stays empty");
            Assert.AreEqual(0, f.U.Buildings.Count, "no building before completion");
            int units = 0;
            while (f.U.Sites.Count > 0)
            {
                Assert.AreEqual(0, f.U.Buildings.Count, "no building before the last unit");
                Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Site, x.Id), check: true));
                units++;
                Assert.Less(units, 100);
            }
            Assert.AreEqual(20, units, "600 labour ticks in 30-tick units");
            var bld = f.U.Buildings.Single();
            Assert.AreEqual(Woodcutter, bld.Cat); Assert.AreEqual(node, bld.Node); Assert.AreEqual(1, bld.Level); Assert.AreEqual(a.Id, bld.Founder);
            Assert.Greater(bld.Storage, 0, "storage appears at completion");
            Assert.AreEqual(builtBefore, f.Of<Consumed>().Count(c => c.Reason == ConsumeReason.Built), "a level-1 shelter consumes no material");
            Assert.AreEqual(1, f.Of<SitePlaced>().Count()); Assert.AreEqual(20, f.Of<LabourContributed>().Count()); Assert.AreEqual(1, f.Of<SiteCompleted>().Count());
            Assert.IsFalse(Motor.Passable(f.S, node), "the finished footprint blocks the node");
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void Placement_RequiresKnownDesign()
        {
            var f = Setup(out var a, out var b, out _, out int node, know: false);
            ulong h = f.HashIgnoringLastResult();
            Assert.AreEqual(MotorStatus.NotKnown, f.Submit(Ctl(f, a, node)));
            Assert.AreEqual(0, f.U.Sites.Count);
            Assert.AreEqual(h, f.HashIgnoringLastResult(), "a refusal changes nothing");
            Know(f, a, Woodcutter);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, Placement(node), design: Woodcutter));
            // working a site needs no knowledge: b (who knows no design) adds labour
            Assert.IsFalse(Knowledge.KnowsDesign(f.Rec(b).Brain, Woodcutter));
            Assert.AreEqual(MotorStatus.Accepted, Use(f, b, T(TargetKind.Site, f.U.Sites[0].Id)));
            Assert.AreEqual(30, f.U.Sites[0].LabourDone);
        }

        static PrimitiveControl Ctl(PrimitiveFixture f, Npc a, int node) { var c = f.C(Prim.Use, a, Placement(node)); c.Design = Woodcutter; return c; }

        [Test]
        public void Placement_Rules()
        {
            var f = Setup(out var a, out _, out var raw, out int node);
            var g = f.Grid;
            // out of reach: a node at distance 3
            int far = -1; for (int v = 0; v < g.Count && far < 0; v++) if (g.IsLand(v) && g.Distance(v, a.Node) == 3) far = v;
            Assert.AreNotEqual(MotorStatus.Accepted, Sites.Legal(f.S, a.Id, Woodcutter, far), "never beyond touch");
            // wrong terrain: a node whose hex is not forest
            int wrong = -1; for (int v = 0; v < g.Count && wrong < 0; v++) if (g.IsLand(v) && (int)f.S.Board.TerrainAt(g.HexOf(v)) != 1 && Motor.Passable(f.S, v)) wrong = v;
            Assert.AreEqual(MotorStatus.BadSite, Sites.Legal(f.S, a.Id, Woodcutter, wrong));
            // the raw node itself is occupied ground
            Assert.AreEqual(MotorStatus.Occupied, Sites.Legal(f.S, a.Id, Woodcutter, raw.Node));
            // a placed site blocks itself and its neighbours
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, Placement(node), design: Woodcutter));
            Assert.AreEqual(MotorStatus.Occupied, Sites.Legal(f.S, a.Id, Woodcutter, node));
            for (int d = 0; d < 6; d++) { int n = g.Neighbour(node, d); if (n >= 0 && g.IsLand(n)) Assert.AreNotEqual(MotorStatus.Accepted, Sites.Legal(f.S, a.Id, Woodcutter, n), "neighbour " + n); }
            // the seam agrees
            Assert.AreEqual(Sites.Legal(f.S, a.Id, Woodcutter, wrong), UnifiedHooks.LegalPlacement(f.S, a.Id, Woodcutter, wrong, 0));
            // D20: the hall is the HQ (placement Settlement), placeable only with Unification.D20.HqMode 1 (D20Tests); off here
            Assert.AreEqual(MotorStatus.Disabled, Sites.Legal(f.S, a.Id, 2001, wrong));
        }

        [Test]
        public void Site_NoTitle_InterruptedAndResumedByAnother()
        {
            var f = Setup(out var a, out var b, out _, out int node);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, Placement(node), design: Woodcutter));
            var x = f.U.Sites.Single();
            var site = T(TargetKind.Site, x.Id);
            for (int i = 0; i < 5; i++) Assert.AreEqual(MotorStatus.Accepted, Use(f, a, site));
            // an application interrupted half-way adds nothing; earlier units persist
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(f.C(Prim.Use, a, site)));
            f.Step(10);
            Motor.Interrupt(f.S, null, a.Id, InterruptReason.Divine);
            f.Step(1);
            Assert.AreEqual(150, x.LabourDone, "5 completed units, the interrupted one lost");
            // left alone for 2 days: unchanged
            ulong h = Part(f);
            f.Step(2 * f.S.Setup.TicksPerDay);
            Assert.AreEqual(150, x.LabourDone); Assert.AreEqual(h, Part(f), "an abandoned site stays as it is");
            // b (not the founder, knows no design) finishes it
            UN3bWorld.Rest(f);
            while (f.U.Sites.Count > 0) Assert.AreEqual(MotorStatus.Accepted, Use(f, b, site));
            var bld = f.U.Buildings.Single();
            Assert.AreEqual(a.Id, bld.Founder, "founder is provenance");
            Assert.AreEqual(150, bld.Contributors.Single(c => c.Npc == a.Id).Labour);
            Assert.AreEqual(450, bld.Contributors.Single(c => c.Npc == b.Id).Labour);
            Assert.IsEmpty(Bad(f));
        }

        static ulong Part(PrimitiveFixture f) { var h = new StateHasher(); foreach (var s in f.U.Sites) s.AddTo(ref h); return h.Value; }

        [Test]
        public void Construction_MaterialsConserved_SurplusRefused()
        {
            var f = Setup(out var a, out _, out _, out int node);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, Placement(node), design: Woodcutter));
            var x = f.U.Sites.Single();
            // the level-2 row of the same design (S2: 4 logs + 6 planks, 300 ticks) on this site: the material path of an upgrade
            x.Level = 2; x.LabourNeed = 300;
            var site = T(TargetKind.Site, x.Id);
            for (int trip = 0; trip < 4; trip++)
            {
                int lot = Give(f, a, Ware.Log, 3);
                Assert.AreEqual(MotorStatus.Accepted, Use(f, a, site, src: lot), "trip " + trip);
                Assert.LessOrEqual(BinCount(f, x.Bin, Ware.Log), 4, "never above the requirement");
                if (CarryCount(a, Ware.Log) > 0) break;
            }
            Assert.AreEqual(4, BinCount(f, x.Bin, Ware.Log));
            Assert.AreEqual(2, CarryCount(a, Ware.Log), "the surplus stays carried");
            Assert.AreEqual(MotorStatus.Full, f.Submit(f.C(Prim.Use, a, site, CarryLot(a, Ware.Log))), "nothing more is needed");
            for (int trip = 0; trip < 3; trip++) Assert.AreEqual(MotorStatus.Accepted, Use(f, a, site, src: Give(f, a, Ware.Plank, 2)), "plank trip " + trip);
            Assert.AreEqual(6, BinCount(f, x.Bin, Ware.Plank));
            Assert.AreEqual(0, f.Of<Consumed>().Count(c => c.Reason == ConsumeReason.Built), "nothing consumed before completion");
            for (int i = 0; i < 10; i++) Assert.AreEqual(MotorStatus.Accepted, Use(f, a, site));
            Assert.AreEqual(0, f.U.Sites.Count);
            Assert.AreEqual(10, f.Of<Consumed>().Where(c => c.Reason == ConsumeReason.Built).Sum(c => c.Count), "exactly the requirement consumed Built");
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void EC01_BuildThenCollectAndDeposit()
        {
            var f = Setup(out var a, out _, out var raw, out int node);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, Placement(node), design: Woodcutter));
            var site = T(TargetKind.Site, f.U.Sites[0].Id);
            Walk(f, a, raw.Node, 1);
            Assert.AreEqual(MotorStatus.Blocked, f.Submit(f.C(Prim.Use, a, T(TargetKind.RawNode, raw.Id))), "an unfinished site collects nothing");
            Walk(f, a, node, 1);
            while (f.U.Sites.Count > 0) Assert.AreEqual(MotorStatus.Accepted, Use(f, a, site));
            var bld = f.U.Buildings.Single();
            Walk(f, a, raw.Node, 1);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.RawNode, raw.Id)));
            Assert.AreEqual(1, CarryCount(a, Ware.Log));
            Walk(f, a, bld.Node, 1);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, bld.Id), src: CarryLot(a, Ware.Log)));
            Assert.AreEqual(1, BinCount(f, bld.Storage, Ware.Log));
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void Legal_AllowsUseForAPlaceableKnownDesign()
        {
            var f = Setup(out var a, out _, out _, out int node, know: false);
            var p = default(Percept); var m = default(ActMask);
            Percept.Encode(f.S, a.Id, ref p);
            Motor.Legal(f.S, a.Id, in p, ref m);
            bool before = ActMask.Allows(m.Control, (int)Prim.Use);
            Know(f, a, Woodcutter);
            Percept.Encode(f.S, a.Id, ref p);
            Motor.Legal(f.S, a.Id, in p, ref m);
            Assert.IsTrue(ActMask.Allows(m.Control, (int)Prim.Use), "USE legal: a known design is placeable on the facing cell (before: " + before + ")");
            var c = Percept.ControlOf(f.S, in p, (int)Prim.Use, Motor.TargetFacing, Motor.SourceEmpty, 0, 0, 0, 0, 0, 0);
            Assert.AreEqual(TargetKind.Placement, c.Target.Kind); Assert.AreEqual(node, c.Target.Id); Assert.AreEqual(Woodcutter, c.Design);
        }
    }
}
