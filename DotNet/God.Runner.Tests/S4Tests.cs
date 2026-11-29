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
    /// <summary>S4 (D9.5, R97 point 7, H12): teaching by gesture, hold-out and hand-over by an offer with a correlation id, practice, and the heard referents in the percept.</summary>
    [Parallelizable(ParallelScope.None)]
    public class S4Tests
    {
        static Npc Beside(PrimitiveFixture f, Npc a, int k)
        {
            var b = f.Person(k);
            f.Place(b, At(f, a.Node, 1));
            return b;
        }

        static PrimitiveControl Gesture(Npc a, Npc to, GestureAct act, Referent r1, Referent r2 = default, uint corr = 0) =>
            new PrimitiveControl { Control = Prim.Gesture, Actor = a.Id, Target = new TargetRef(TargetKind.Npc, to.Id), Gesture = (byte)act, R1 = r1, R2 = r2, Corr = corr };

        [Test]
        public void Teach_ADesignItKnows_TheAddresseeLearnsIt_AndCannotTeachWhatItDoesNotKnow()
        {
            var f = Make(61, 3);
            f.S.Tuning.Unification.UN5.TellChance = 5000; // the chance is capped at 1000 permille: certain for the fixture
            var a = f.Person(0); var b = Beside(f, a, 1);
            var designs = God.Sim.Unified.Catalogue.Buildings.Select(d => d.CatId).Take(2).ToArray();
            var ua = f.S.Unification.PersonOf(a.Id); var ub = f.S.Unification.PersonOf(b.Id);
            for (int i = 0; i < God.Sim.Unified.BrainState.DesignBits / 64; i++) { ua.Brain.Designs[i] = 0; ub.Brain.Designs[i] = 0; }
            Knowledge.Learn(ua.Brain, KnowledgeKind.Design, CatId.Row(designs[0]));
            Assert.AreEqual(MotorStatus.NotKnown, f.Submit(Gesture(a, b, GestureAct.Teach, new Referent { Kind = ReferentKind.Design, Id = designs[1] })), "one cannot teach what one does not know");
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(Gesture(a, b, GestureAct.Teach, new Referent { Kind = ReferentKind.Design, Id = designs[0] })));
            Assert.IsTrue(Knowledge.KnowsDesign(ub.Brain, designs[0]), "the addressee learned the design");
            var ka = f.Of<KnowledgeAcquired>().Last();
            Assert.AreEqual(KnowledgeSource.Told, ka.Source); Assert.AreEqual(a.Id, ka.From);
            Assert.IsFalse(Knowledge.KnowsDesign(ub.Brain, designs[1]));
        }

        [Test]
        public void Report_APlace_TheListenerHearsItsReferents()
        {
            var f = Make(61, 3);
            var a = f.Person(0); var b = Beside(f, a, 1);
            int node = At(f, a.Node, 3);
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(Gesture(a, b, GestureAct.Report, new Referent { Kind = ReferentKind.Place, Id = node }, new Referent { Kind = ReferentKind.Class, Id = 2, Ware = 0 })));
            var p = new Percept(); Percept.Encode(f.S, b.Id, ref p);
            Assert.Greater(p.HeardCount, 0, "the gesture is in the listener's percept");
            var h = p.Heard[0];
            Assert.AreEqual(a.Id, h.Speaker); Assert.AreEqual((byte)GestureAct.Report, h.Act); Assert.IsTrue(h.ToMe);
            Assert.AreEqual(ReferentKind.Place, h.R1.Kind); Assert.AreEqual(node, h.R1.Id); Assert.AreEqual(ReferentKind.Class, h.R2.Kind); Assert.AreEqual(2, h.R2.Id);
        }

        [Test]
        public void Offer_WithACorrelationId_HoldsTheLotOut_TheAddresseesTakeIsAHandOver()
        {
            var f = Make(61, 3);
            var a = f.Person(0); var b = Beside(f, a, 1);
            foreach (var n in new[] { a, b }) for (int i = 0; i < n.Carry.Length; i++) if (!n.Carry[i].Empty) { f.Submit(new PrimitiveControl { Control = Prim.Drop, Actor = n.Id, SourceLot = n.Carry[i].Id }); f.Step(); }
            int clay = Give(f, a, Ware.Clay, 1);
            // no correlation id: a plain gesture moves nothing and holds nothing out (the neural Act v1 heads never set one)
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(Gesture(a, b, GestureAct.Offer, new Referent { Kind = ReferentKind.Lot, Id = clay, Ware = (short)Ware.Clay })));
            Assert.AreEqual(0, f.U.HoldOuts.Count);
            f.Step();
            Assert.AreEqual(MotorStatus.Resisted, f.Submit(f.C(Prim.Take, b, T(TargetKind.Npc, a.Id))), "not held out: an awake holder keeps hold");
            f.Step();
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(Gesture(a, b, GestureAct.Offer, new Referent { Kind = ReferentKind.Lot, Id = clay, Ware = (short)Ware.Clay }, new Referent { Kind = ReferentKind.Ware, Ware = (short)Ware.Fish }, 77)));
            Assert.AreEqual(1, f.U.HoldOuts.Count); Assert.AreEqual(b.Id, f.U.HoldOuts[0].To); Assert.AreEqual(77u, f.U.HoldOuts[0].Corr);
            var p = new Percept(); Percept.Encode(f.S, b.Id, ref p);
            int e = Enumerable.Range(0, p.EntityCount).Single(k => p.EntityKind[k] == SpatialKind.Npc && p.EntityId[k] == a.Id);
            Assert.AreNotEqual(0, p.V[ObsSchema.OffsetOf("entities") + e * ObsSchema.EntityFields + 3] & Percept.Bits.HeldOutToMe, "the addressee sees it held out");
            Assert.AreEqual(Ware.Clay, p.EntityShows[e * Percept.StoreShows], "and sees what the offerer carries");
            f.Step();
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(f.C(Prim.Take, b, T(TargetKind.Npc, a.Id))), "a unified ware's hand-over (no legacy price belief) completes");
            Assert.AreEqual(MoveReason.HandOver, f.Of<ItemMoved>().Last().Reason);
            Assert.IsTrue(b.Carry.Any(x => !x.Empty && x.Ware == Ware.Clay));
            Assert.IsEmpty(f.Invariants());
        }

        [Test]
        public void Practice_RepeatedWork_GoesFaster_AndOnlyThatActivity()
        {
            var f = Make(61, 2);
            var u = f.S.Unification.PersonOf(f.Person(0).Id);
            InteractionDef row = null; ushort cat = 0;
            foreach (var o in God.Sim.Unified.Catalogue.Objects)
                foreach (var r in o.Interactions)
                    if (row == null && r.Effects.Count > 0 && r.Effects[0].Kind == EffectKind.CollectRaw && r.Ticks > 10) { row = r; cat = o.CatId; }
            Assert.IsNotNull(row, "a collection row");
            int before = Practice.Duration(f.S, u, row, cat, row.Ticks);
            Assert.AreEqual(row.Ticks, before);
            for (int i = 0; i < 200; i++) Practice.Gain(f.S, u, row, cat, MotorStatus.Accepted);
            Assert.AreEqual(1000, Practice.Level(u, Practice.KeyOf(EffectKind.CollectRaw, cat)));
            int after = Practice.Duration(f.S, u, row, cat, row.Ticks);
            Assert.AreEqual(row.Ticks * (1000 - f.S.Tuning.Unification.UN5.PracticeSpeedup) / 1000, after);
            Assert.AreEqual(row.Ticks, Practice.Duration(f.S, u, row, (ushort)(cat + 1), row.Ticks), "another activity is not practised");
            Practice.Gain(f.S, u, row, cat + 1, MotorStatus.Full);
            Assert.AreEqual(0, Practice.Level(u, Practice.KeyOf(EffectKind.CollectRaw, cat + 1)), "a refused completion is no practice");
        }
    }
}
