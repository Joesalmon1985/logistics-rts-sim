using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Learning;
using God.Sim.Policy;
using God.Sim.Population;
using God.Sim.Unified;
using NUnit.Framework;
using TargetKind = God.Sim.Unified.TargetKind;

namespace God.Runner.Tests
{
    /// <summary>P5 minimal combat (D9 physics only): strike damage, death by wound, injury slows work, determinism. Scripted fixture controls only.</summary>
    [Parallelizable(ParallelScope.None)]
    public class P5CombatTests
    {
        private static int Swing(PrimitiveFixture f, Npc a, Npc b, int lot = 0)
        {
            var st = f.Submit(f.C(Prim.Use, a, PrimitiveFixture.T(TargetKind.Npc, b.Id), lot, 3));
            Assert.AreEqual(MotorStatus.Accepted, st, "strike accepted");
            f.UntilIdle(a);
            return st == MotorStatus.Accepted ? 1 : 0;
        }

        [Test]
        public void EmptyHandAndStoneStrikeDamageAndPain()
        {
            var f = UN2MotorTests.Two(5, out var a, out var b);
            int dpa = f.S.Tuning.Unification.UN8.DamagePerAttack;
            int h0 = b.Health;
            Swing(f, a, b);
            var ev = f.Of<Struck>().Single();
            Assert.AreEqual(God.Sim.Unified.Catalogue.EmptyHandStrikeAttack, ev.Attack);
            Assert.AreEqual(dpa, ev.Damage);
            Assert.LessOrEqual(b.Health, h0 - dpa + 1000, "health fell by the blow (allowing one tick of body upkeep)");
            Assert.GreaterOrEqual(b.Injury, dpa - 5000);
            Assert.AreEqual(a.Id, f.Rec(b).StruckBy);
            Assert.Greater(b.DriveOf(Drive.Pain), 0);
            int lot = f.InCarry(a, Ware.Axe);
            int before = f.Of<Struck>().Count();
            Swing(f, a, b, lot);
            var ev2 = f.Of<Struck>().Skip(before).Single();
            Assert.AreEqual(2, ev2.Attack, "the stone axe strikes 2");
            Assert.AreEqual(2 * dpa, ev2.Damage);
        }

        [Test]
        public void RepeatedBlowsKillWithCauseWound()
        {
            var f = UN2MotorTests.Two(6, out var a, out var b);
            int lot = f.InCarry(a, Ware.StoneHammer);
            f.InCarry(b, Ware.Berries);
            for (int i = 0; i < 20 && b.Alive; i++) Swing(f, a, b, lot);
            Assert.IsFalse(b.Alive);
            Assert.AreEqual(DeathCause.Wound, b.DeathCause);
            Assert.IsTrue(f.Of<Struck>().Last().Killed);
            var st = f.Submit(f.C(Prim.Use, a, PrimitiveFixture.T(TargetKind.Npc, b.Id), lot, 3));
            Assert.AreEqual(MotorStatus.Dead, st, "a dead body cannot be struck");
            // the dead body's carry can be taken (physical TAKE: Grab)
            var tk = f.Submit(f.C(Prim.Take, a, PrimitiveFixture.T(TargetKind.Npc, b.Id)));
            Assert.AreNotEqual(MotorStatus.Resisted, tk, "a dead body does not resist");
            TestContext.WriteLine("take from the dead: " + tk);
        }

        [Test]
        public void InjurySlowsThenStopsWork()
        {
            var f = UN2MotorTests.Two(7, out var a, out var b);
            var row = new InteractionDef(TargetKind.Node, 0, 1, SourceReq.EmptyHand, 0, 1, 30, new EffectDef(EffectKind.CollectRaw, 0, 0, 0));
            Assert.AreEqual(30, Resolver.InjuredDuration(f.S, b, row, 30));
            b.Injury = 500000;
            Assert.AreEqual(30 * 2000 / 1000, Resolver.InjuredDuration(f.S, b, row, 30));
            Assert.IsFalse(Resolver.TooInjured(f.S, b, row));
            b.Injury = 800000;
            Assert.IsTrue(Resolver.TooInjured(f.S, b, row));
            Assert.IsFalse(Resolver.TooInjured(f.S, b, ConflictRows.EmptyHandStrike), "a hurt body can still strike");
        }

        [Test]
        public void StrikesAreDeterministic()
        {
            ulong H()
            {
                var f = UN2MotorTests.Two(8, out var a, out var b);
                int lot = f.InCarry(a, Ware.Axe);
                for (int i = 0; i < 4; i++) Swing(f, a, b, lot);
                Swing(f, b, a);
                f.Step(50);
                return f.Hash();
            }
            Assert.AreEqual(H(), H());
        }
    }
}
