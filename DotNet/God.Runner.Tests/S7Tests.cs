using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Learning;
using God.Sim.Population;
using God.Sim.Unified;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;

namespace God.Runner.Tests
{
    /// <summary>S7 (R100): infant thirst. An infant's food is its drink, but carers answer crying, and crying came only from hunger or cold:
    /// a fed-enough but thirsty infant was silent and died of thirst in its holder's arms. It now cries from thirst too.</summary>
    [Parallelizable(ParallelScope.None)]
    public class S7Tests
    {
        static void SetNeed(PrimitiveFixture f, Npc n, NeedChannel ch, int v) => f.Rec(n).Needs[(int)ch - NeedChannels.FirstExtension] = (short)v;

        [Test]
        public void ThirstyInfant_Cries_AndAQuenchedOneDoesNot()
        {
            var f = Make(61, 2);
            var a = f.Person(0); var b = f.Person(1);
            b.Stage = LifeStage.Child; b.BornTick = f.S.Tick; b.BioAgeOffset = 0;
            Assert.IsTrue(UnifiedLife.Helpless(f.S, b));
            Assert.IsTrue(Unified.NeedActive(f.S, NeedChannel.Thirst), "the fixture has thirst on");
            b.Drives[Drive.Hunger] = 0; b.Drives[Drive.Cold] = 0;
            SetNeed(f, b, NeedChannel.Thirst, 0);
            Assert.AreEqual(0, Percept.LookOf(f.S, a, b) & Percept.Look.Crying, "neither hungry, cold nor thirsty: quiet");
            SetNeed(f, b, NeedChannel.Thirst, 700);
            Assert.AreNotEqual(0, Percept.LookOf(f.S, a, b) & Percept.Look.Crying, "a thirsty infant cries");
            Assert.AreNotEqual(0, Percept.LookOf(f.S, a, b) & Percept.Look.Infant);
        }

        [Test]
        public void ThirstyWalkingChild_DoesNotCry()
        {
            var f = Make(61, 2);
            var a = f.Person(0); var b = f.Person(1);
            b.Stage = LifeStage.Child; // an adult-aged fixture body marked child: not helpless, so not an infant
            Assume.That(!UnifiedLife.Helpless(f.S, b));
            SetNeed(f, b, NeedChannel.Thirst, 900);
            Assert.AreEqual(0, Percept.LookOf(f.S, a, b) & Percept.Look.Crying, "only infants cry");
        }
    }
}
