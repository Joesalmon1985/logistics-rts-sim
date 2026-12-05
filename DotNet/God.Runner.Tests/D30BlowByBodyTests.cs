using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;

namespace God.Runner.Tests
{
    /// <summary>D30 WP4 (lead ruling): a blow's damage by the striker's body (life stage, health). Scripted fixture mechanics.</summary>
    [Parallelizable(ParallelScope.None)]
    public class D30BlowByBodyTests
    {
        /// <summary>The damage person <paramref name="striker"/> deals person 1 with attack 2, from full health.</summary>
        private static int Damage(PrimitiveFixture f, Npc striker, Npc target)
        {
            target.Health = 1000000; target.Injury = 0;
            int h0 = target.Health;
            StrikeHandler.Hit(f.S, null, striker, target, 2, 0, ControlOrigin.Fixture); // the blow applies the striker's body itself
            return h0 - target.Health;
        }

        [Test]
        public void ChildAndElder_StrikeWeaker_ThanAdult()
        {
            var f = Make(71, 2);
            f.S.Tuning.Unification.UN8.BlowByBody = 1;
            var a = f.Person(0); var t = f.Person(1);
            a.Stage = LifeStage.Adult; a.Health = 1000000;
            int adult = Damage(f, a, t);
            a.Stage = LifeStage.Child;
            int child = Damage(f, a, t);
            a.Stage = LifeStage.Elder;
            int elder = Damage(f, a, t);
            var tu = f.S.Tuning.Unification.UN8;
            Assert.Greater(adult, 0);
            Assert.AreEqual(adult * tu.ChildBlowPermille / 1000, child, "a child's blow");
            Assert.AreEqual(adult * tu.ElderBlowPermille / 1000, elder, "an elder's blow");
        }

        [Test]
        public void WoundedStriker_StrikesWeaker_ThanHealthy()
        {
            var f = Make(72, 2);
            f.S.Tuning.Unification.UN8.BlowByBody = 1;
            var a = f.Person(0); var t = f.Person(1);
            a.Stage = LifeStage.Adult;
            a.Health = 1000000;
            int healthy = Damage(f, a, t);
            a.Health = 400000; // 400 permille: below WeakBelowHealthPermille (500)
            int wounded = Damage(f, a, t);
            Assert.AreEqual(healthy * f.S.Tuning.Unification.UN8.WeakBlowPermille / 1000, wounded);
            a.Stage = LifeStage.Child; // the factors multiply
            Assert.AreEqual(healthy * 500 / 1000 * 500 / 1000, Damage(f, a, t));
        }

        [Test]
        public void Historical_TuningDefault_DoesNotScale()
        {
            var f = Make(73, 2);
            Assert.AreEqual(0, f.S.Tuning.Unification.UN8.BlowByBody, "the tuning default is the historical blow");
            var a = f.Person(0); var t = f.Person(1);
            a.Stage = LifeStage.Adult; a.Health = 1000000;
            int adult = Damage(f, a, t);
            a.Stage = LifeStage.Child; a.Health = 300000;
            Assert.AreEqual(1000, StrikeHandler.BodyPermille(f.S, a));
            Assert.AreEqual(adult, Damage(f, a, t));
        }

        [Test]
        public void RunnerDefault_ScalesBlows_AndOptionKeepsHistorical()
        {
            var on = God.Train.Heuristic.RunSetup.FromArgs(new System.Collections.Generic.Dictionary<string, string> { ["tribes"] = "1", ["persons"] = "2", ["days"] = "1" }, 1, "heuristic");
            var off = God.Train.Heuristic.RunSetup.FromArgs(new System.Collections.Generic.Dictionary<string, string> { ["tribes"] = "1", ["persons"] = "2", ["days"] = "1", ["blow-by-body"] = "0" }, 1, "heuristic");
            Assert.AreEqual(1, God.Train.Heuristic.RunSetup.Build(on).State.Tuning.Unification.UN8.BlowByBody);
            Assert.AreEqual(0, God.Train.Heuristic.RunSetup.Build(off).State.Tuning.Unification.UN8.BlowByBody);
        }
    }
}
