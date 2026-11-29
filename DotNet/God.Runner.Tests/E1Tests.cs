using System.Linq;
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
    /// <summary>E1 (D17.1): full-catalogue slice. Scripted fixture mechanics (never autonomous evidence).</summary>
    [Parallelizable(ParallelScope.None)]
    public class E1Tests
    {
        const ushort Shelter = 2005;

        static int Interior0(PrimitiveFixture f) { for (int x = 0; x < f.Grid.Count; x++) if (Interior(f, x, 3) && Motor.Passable(f.S, x)) return x; Assert.Fail("interior node"); return -1; }

        [Test]
        public void TakeEvent_NamesTheWareTaken()
        {
            var f = Make(61, 2);
            int v = Interior0(f);
            var sh = Build(f, Shelter, v);
            var a = f.Person(0);
            SendAway(f, v, a);
            f.Place(a, f.Grid.Neighbour(v, 0));
            GiveBin(f, sh.Storage, Ware.Log, 2);
            int before = f.Events.Count;
            Assert.AreEqual(MotorStatus.Accepted, Take(f, a, T(TargetKind.Building, sh.Id)));
            var applied = f.Events.Skip(before).OfType<ControlApplied>().Where(e => e.Control == Prim.Take && e.Actor == a.Id).ToList();
            Assert.AreEqual(1, applied.Count, "one applied take");
            Assert.AreEqual((short)Ware.Log, applied[0].Ware, "E1: the take event records the ware moved into the hands");
        }
    }
}
