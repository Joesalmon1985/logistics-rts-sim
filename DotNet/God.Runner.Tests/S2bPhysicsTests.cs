using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;
using TargetKind = God.Sim.Unified.TargetKind;
using UBuilding = God.Sim.Unified.Building;

namespace God.Runner.Tests
{
    /// <summary>S2b (R95 a-d): carry strength 12, dragging what is heavier, TAKE of what fits or of a seen ware, L1 fixture slot. Scripted fixture mechanics.</summary>
    [Parallelizable(ParallelScope.None)]
    public class S2bPhysicsTests
    {
        const ushort Carpenter = 2055, Shelter = 2005;
        static TargetRef B(UBuilding b) => T(TargetKind.Building, b.Id);

        static int Interior0(PrimitiveFixture f) { for (int x = 0; x < f.Grid.Count; x++) if (Interior(f, x, 3) && Motor.Passable(f.S, x)) return x; Assert.Fail("interior node"); return -1; }

        static PrimitiveFixture At(ushort design, out UBuilding b, out Npc a)
        {
            var f = Make(61, 2);
            int v = Interior0(f);
            b = Build(f, design, v);
            a = f.Person(0);
            SendAway(f, v, a);
            f.Place(a, f.Grid.Neighbour(v, 0));
            return f;
        }

        static MotorStatus TakeSlot(PrimitiveFixture f, Npc a, TargetRef t, byte slot)
        {
            var c = f.C(Prim.Take, a, t); c.Slot = slot;
            var st = f.Submit(c);
            if (st == MotorStatus.Accepted) Run(f, a, false);
            return st;
        }

        [Test]
        public void Strength_Unified12_LegacyUnchanged()
        {
            var f = Make(61, 2);
            Assert.AreEqual(12, Unified.CarryStrength(f.S), "R95 (a)");
            Assert.AreEqual(6, new SimTuning().Population.CarryWeight, "legacy carry weight unchanged");
        }

        [Test]
        public void Carry_TwelveUnitsOfWeight()
        {
            var f = At(Shelter, out var sh, out var a);
            GiveBin(f, sh.Storage, Ware.Log, 3);
            Assert.AreEqual(MotorStatus.Accepted, Take(f, a, B(sh)));
            Assert.AreEqual(3, CarryCount(a, Ware.Log), "three logs (weight 9) fit a strength of 12");
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void Take_PassesOverWhatDoesNotFit()
        {
            var f = At(Carpenter, out var carp, out var a);
            GiveBin(f, carp.WorkOut, Ware.Bench, 1);
            GiveBin(f, carp.WorkIn, Ware.Log, 1);
            Give(f, a, Ware.Log, 1);
            Assert.AreEqual(MotorStatus.Accepted, Take(f, a, B(carp)), "the bench (10) does not fit beside a log (3): the log is taken");
            Assert.AreEqual(2, CarryCount(a, Ware.Log)); Assert.AreEqual(0, CarryCount(a, Ware.Bench));
            Assert.AreEqual(1, BinCount(f, carp.WorkOut, Ware.Bench));
            Assert.AreEqual(MotorStatus.NoRoom, Take(f, a, B(carp)), "only the bench is left");
        }

        [Test]
        public void Bench_CanLeaveTheCarpenter()
        {
            var f = At(Carpenter, out var carp, out var a);
            GiveBin(f, carp.WorkOut, Ware.Bench, 1);
            Assert.AreEqual(MotorStatus.Accepted, Take(f, a, B(carp)));
            Assert.AreEqual(1, CarryCount(a, Ware.Bench));
            Assert.AreEqual(0, BinCount(f, carp.WorkOut));
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void Drag_HeavierThanStrength_EmptyHandsOnly_Slower()
        {
            Assert.Greater(PopulationModule.Weight(Ware.Latrine), 12, "fixture premise: the latrine is heavier than the strength");
            var f = At(Carpenter, out var carp, out var a);
            GiveBin(f, carp.WorkOut, Ware.Latrine, 1);
            Assert.IsTrue(UnifiedGoods.Dragged(f.S, Ware.Latrine));
            Assert.IsFalse(UnifiedGoods.Dragged(f.S, Ware.Bench));
            int hay = Give(f, a, Ware.Hay, 1);
            Assert.AreEqual(MotorStatus.NoRoom, Take(f, a, B(carp)), "hands must be empty to drag");
            Assert.AreEqual(MotorStatus.Accepted, Drop(f, a, hay));
            Assert.AreEqual(MotorStatus.Accepted, Take(f, a, B(carp)));
            Assert.AreEqual(1, CarryCount(a, Ware.Latrine));
            Assert.IsTrue(UnifiedGoods.Dragging(f.S, a));
            Assert.AreEqual(MotorStatus.NoRoom, Take(f, a, T(TargetKind.Lot, f.Ground(a.Node, Ware.Hay, 1))), "nothing is lifted beside it");
            Assert.IsEmpty(Bad(f), "a dragged load may weigh more than the strength");
        }

        [Test]
        public void Drag_StepTakesLonger()
        {
            var f = At(Carpenter, out var carp, out var a);
            int normal = StepTicks(f, a);
            GiveBin(f, carp.WorkOut, Ware.Latrine, 1);
            Walk(f, a, carp.Node, 1);
            Assert.AreEqual(MotorStatus.Accepted, Take(f, a, B(carp)));
            int dragged = StepTicks(f, a);
            Assert.Greater(normal, 0);
            Assert.AreEqual(normal * f.S.Tuning.Unification.UN5.DragStepPermille / 1000, dragged);
        }

        /// <summary>Ticks until one accepted step completes (the first passable direction).</summary>
        static int StepTicks(PrimitiveFixture f, Npc a)
        {
            var u = f.S.Unification.PersonOf(a.Id);
            for (int turn = 0; turn < 6; turn++)
            {
                int from = a.Node;
                var st = f.Submit(f.C(Prim.StepForward, a, default));
                if (st == MotorStatus.Accepted)
                {
                    int n = 0;
                    while (a.Node == from && n < 200) { f.Step(); n++; }
                    return n;
                }
                f.Submit(f.C(Prim.TurnRight, a, default)); Run(f, a, false);
            }
            Assert.Fail("no step possible");
            return -1;
        }

        [Test]
        public void Take_SlotReachesTheSeenWare()
        {
            var f = At(Shelter, out var sh, out var a);
            GiveBin(f, sh.Storage, Ware.Log, 1);
            GiveBin(f, sh.Storage, Ware.Stone, 1);
            var seen = new Ware[3];
            Assert.AreEqual(2, Motor.StoreWares(f.S, sh, seen, 0, 3));
            Assert.AreEqual(Ware.Log, seen[0]); Assert.AreEqual(Ware.Stone, seen[1]);
            Assert.AreEqual(MotorStatus.NotEnough, TakeSlot(f, a, B(sh), 3), "no third ware lies there");
            Assert.AreEqual(MotorStatus.Accepted, TakeSlot(f, a, B(sh), 2));
            Assert.AreEqual(1, CarryCount(a, Ware.Stone)); Assert.AreEqual(0, CarryCount(a, Ware.Log));
            Assert.AreEqual(MotorStatus.Accepted, TakeSlot(f, a, B(sh), 0), "slot 0: any ware that fits");
            Assert.AreEqual(1, CarryCount(a, Ware.Log));
        }

        [Test]
        public void L1Shelter_HasOneFixtureSlot()
        {
            var f = At(Shelter, out var sh, out _);
            Assert.AreEqual(1, sh.Level);
            Assert.AreEqual(1, Fixtures.Slots(f.S, sh), "R95 (c)");
        }
    }
}
