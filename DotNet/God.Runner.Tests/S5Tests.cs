using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Comms;
using God.Sim.Population;
using God.Sim.Unified;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;
using TargetKind = God.Sim.Unified.TargetKind;

namespace God.Runner.Tests
{
    /// <summary>S5 (R98, D9.7, H11): the dwelling row; a blow is visible to others in view; a take from a sleeper's carry is found by
    /// the body; a yield (SURRENDER with a correlation id) holds the lot out like an offer.</summary>
    [Parallelizable(ParallelScope.None)]
    public class S5Tests
    {
        static Npc Beside(PrimitiveFixture f, Npc a, int k, int d = 1)
        {
            var b = f.Person(k);
            f.Place(b, At(f, a.Node, d));
            return b;
        }

        static int SlotOf(Percept p, int id) { for (int k = 0; k < p.EntityCount; k++) if (p.EntityKind[k] == SpatialKind.Npc && p.EntityId[k] == id) return k; Assert.Fail("not in view"); return -1; }

        static void EmptyHands(PrimitiveFixture f, params Npc[] ns)
        {
            foreach (var n in ns) for (int i = 0; i < n.Carry.Length; i++) if (!n.Carry[i].Empty) { f.Submit(new PrimitiveControl { Control = Prim.Drop, Actor = n.Id, SourceLot = n.Carry[i].Id }); f.Step(); }
        }

        [Test]
        public void Dwelling_IsAnActiveDesign_WithSleepingPlaces_InASettlement()
        {
            var d = God.Sim.Unified.Catalogue.Building(2008);
            Assert.IsNotNull(d, "BLD-008 is active (the dwelling default)");
            Assert.AreEqual(4, d.Levels[0].SleepSpots);
            Assert.AreEqual(PlacementRule.InSettlement, d.Placement);
            Assert.IsTrue(d.Interactions.Any(r => r.TargetKind == TargetKind.Placement && r.Effects[0].Kind == EffectKind.PlaceSite));
            Assert.IsTrue(d.Interactions.Any(r => r.TargetKind == TargetKind.Building && r.Effects[0].Kind == EffectKind.Occupy && r.Effects.Any(e => e.Kind == EffectKind.NeedRelief && e.A == (int)NeedChannel.Energy)));
            var means = new CatalogueMeans();
            Assert.IsNotNull(means.Design(2008)?.PlaceRow, "the planner sees it like any design (no per-object code)");
        }

        [Test]
        public void Strike_IsSeenByAnotherInView_ForAShortTime()
        {
            var f = Make(62, 3);
            var a = f.Person(0); var b = Beside(f, a, 1); var c = Beside(f, a, 2, 2);
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(f.C(Prim.Use, a, T(TargetKind.Npc, b.Id), 0, 3)));
            f.UntilIdle(a);
            Assert.AreEqual(1, f.Of<Struck>().Count());
            var p = new Percept(); Percept.Encode(f.S, c.Id, ref p);
            Assert.AreEqual(b.Id, p.EntityStruck[SlotOf(p, a.Id)], "the onlooker sees whom a struck");
            Assert.AreEqual(0, p.EntityStruck[SlotOf(p, b.Id)]);
            for (int i = 0; i <= f.S.Tuning.Unification.UN8.SeenStrikeTicks; i++) f.Step();
            Percept.Encode(f.S, c.Id, ref p);
            if (p.EntityCount > 0 && Enumerable.Range(0, p.EntityCount).Any(k => p.EntityKind[k] == SpatialKind.Npc && p.EntityId[k] == a.Id))
                Assert.AreEqual(0, p.EntityStruck[SlotOf(p, a.Id)], "the act is seen only while fresh");
        }

        [Test]
        public void Grab_FromASleeper_TheBodyFindsWhoTookIt()
        {
            var f = Make(63, 2);
            var a = f.Person(0); var b = Beside(f, a, 1);
            EmptyHands(f, a, b);
            Give(f, b, Ware.Clay, 1);
            b.Action.Asleep = true; // the body cannot hold on
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(f.C(Prim.Take, a, T(TargetKind.Npc, b.Id))));
            Assert.AreEqual(MoveReason.Grab, f.Of<ItemMoved>().Last().Reason);
            Assert.AreEqual(a.Id, f.S.Unification.PersonOf(b.Id).GrabbedBy);
            b.Action.Asleep = false;
            var p = new Percept(); Percept.Encode(f.S, b.Id, ref p);
            Assert.Greater(p.EntityTookMine[SlotOf(p, a.Id)], 0, "the body found its loss and who was at it");
            Assert.IsEmpty(f.Invariants());
        }

        [Test]
        public void Surrender_WithACorrelationId_HoldsTheLotOut_TheThreatenerTakesIt()
        {
            var f = Make(64, 2);
            var a = f.Person(0); var b = Beside(f, a, 1);
            EmptyHands(f, a, b);
            int clay = Give(f, b, Ware.Clay, 1);
            var threat = new PrimitiveControl { Control = Prim.Gesture, Actor = a.Id, Target = new TargetRef(TargetKind.Npc, b.Id), Gesture = (byte)GestureAct.Threaten, R2 = new Referent { Kind = ReferentKind.Ware, Ware = (short)Ware.Clay }, Corr = 91 };
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(threat));
            Assert.AreEqual(0, f.U.HoldOuts.Count, "a threat holds nothing out");
            f.Step();
            var yield = new PrimitiveControl { Control = Prim.Gesture, Actor = b.Id, Target = new TargetRef(TargetKind.Npc, a.Id), Gesture = (byte)GestureAct.Surrender, R1 = new Referent { Kind = ReferentKind.Lot, Id = clay, Ware = (short)Ware.Clay }, Corr = 91 };
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(yield));
            Assert.AreEqual(1, f.U.HoldOuts.Count); Assert.AreEqual(a.Id, f.U.HoldOuts[0].To);
            f.Step();
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(f.C(Prim.Take, a, T(TargetKind.Npc, b.Id))));
            Assert.AreEqual(MoveReason.HandOver, f.Of<ItemMoved>().Last().Reason);
            Assert.IsTrue(a.Carry.Any(x => !x.Empty && x.Ware == Ware.Clay));
            Assert.IsEmpty(f.Invariants());
        }
    }
}
