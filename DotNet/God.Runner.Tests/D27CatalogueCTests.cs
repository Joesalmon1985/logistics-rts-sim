using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Learning;
using God.Sim.Population;
using God.Sim.Unified;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;
using Cat = God.Sim.Unified.Catalogue;
using TargetKind = God.Sim.Unified.TargetKind;

namespace God.Runner.Tests
{
    /// <summary>
    /// D27 WP2 catalogue batch C (owner D27.3; R131): cover (a level's Defence taken off every blow at its occupants), vantage (a
    /// level's Vantage added to its occupants' sight) and training (Train rows: strike or evasion practice for Energy, read by every
    /// blow). Barrier, sentry, tower, fortress (citadel = level 2), training camp, battle arena, training stone. Scripted mechanics.
    /// </summary>
    [Parallelizable(ParallelScope.None)]
    public class D27CatalogueCTests
    {
        const ushort Sentry = 2009, Barrier = 2013, Tower = 2023, Arena = 2031, Fortress = 2034, Camp = 2037, Citadel = 2039;

        static PrimitiveFixture Fx() => PrimitiveFixture.Create(61, 2, t => { t.Population.CarryWeight = 40; t.Unification.UN5.CarryStrength = 40; });

        static int Site(PrimitiveFixture f) { int v = -1; for (int x = 0; x < f.Grid.Count && v < 0; x++) if (Interior(f, x, 3) && Motor.Passable(f.S, x)) v = x; return v; }

        /// <summary>The attack that lands when <paramref name="b"/> strikes <paramref name="a"/> with an empty hand (a Struck event).</summary>
        static int Blow(PrimitiveFixture f, Npc b, Npc a)
        {
            b.Injury = 0; b.Drives[Drive.Pain] = 0;
            if (f.Grid.Distance(a.Node, b.Node) > 1) { f.Place(b, f.Grid.Neighbour(a.Node, 3) >= 0 ? f.Grid.Neighbour(a.Node, 3) : f.Grid.Neighbour(a.Node, 0)); f.U.Index.MarkDirty(); }
            int from = f.Events.Count, h = a.Health;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, b, T(TargetKind.Npc, a.Id), 0, 3), "empty-hand strike");
            a.Health = h; a.Injury = 0; a.Drives[Drive.Pain] = 0; // the measure only: the struck body is restored
            return f.Events.Skip(from).OfType<Struck>().Single().Attack;
        }

        static void Fresh(Npc n, int health) { n.Drives[Drive.Hunger] = 0; n.Drives[Drive.Fatigue] = 0; n.Health = health; n.Injury = 0; n.Drives[Drive.Pain] = 0; }

        [Test]
        public void Cover_AnOccupantOfAFortifiedLevel_TakesItsDefenceOffTheBlow()
        {
            Assert.AreEqual(2, Cat.Building(Barrier).Levels[0].Defence);
            Assert.AreEqual(4, Cat.Building(Fortress).Levels[0].Defence);
            Assert.AreEqual(6, Cat.Building(Fortress).Levels[1].Defence, "the citadel is the fortress's level 2");
            Assert.IsFalse(Cat.Buildings.Any(x => x.CatId == Citadel), "retired as a design");
            var f = Fx(); Rest(f);
            int v = Site(f);
            var bar = Build(f, Barrier, v);
            var a = f.Person(0); var b = f.Person(1);
            SendAway(f, v, a, b); f.Place(a, f.Grid.Neighbour(v, 0)); f.Place(b, f.Grid.Neighbour(f.Grid.Neighbour(v, 0), 0)); f.U.Index.MarkDirty();
            int bow = Give(f, b, Ware.Bow); Assert.AreEqual(MotorStatus.Accepted, Use(f, b, T(TargetKind.Self, 0), bow, 1), "arm the striker (attack 3)");
            int open = Blow(f, b, a);
            Assert.AreEqual(Cat.Object(1078).StrikeAttack, open, "in the open: the full attack");
            f.Place(a, f.Grid.Neighbour(v, 0)); f.U.Index.MarkDirty();
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, bar.Id), 0, 1), "take cover behind the barrier");
            Assert.IsNotNull(Occupancy.Of(f.U, a.Id));
            Assert.AreEqual(System.Math.Max(1, open - 2), Blow(f, b, a), "cover 2 off the blow");
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void Vantage_AnOccupantOfASentryOrTower_SeesFurther()
        {
            Assert.AreEqual(3, Cat.Building(Sentry).Levels[0].Vantage);
            Assert.AreEqual(5, Cat.Building(Tower).Levels[0].Vantage);
            var f = Fx(); Rest(f);
            int v = Site(f);
            var tower = Build(f, Tower, v);
            var a = f.Person(0);
            SendAway(f, v, a); f.Place(a, f.Grid.Neighbour(v, 0)); f.U.Index.MarkDirty();
            var p = new Percept(); Percept.Encode(f.S, a.Id, ref p);
            int ground = p.Sight;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, tower.Id), 0, 1), "climb the tower");
            var q = new Percept(); Percept.Encode(f.S, a.Id, ref q);
            Assert.AreEqual(ground + 5, q.Sight, "vantage 5");
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void Training_CampAndArena_PracticeForEnergy_ReadByEveryBlow()
        {
            var f = Fx(); Rest(f);
            int v = Site(f);
            var camp = Build(f, Camp, v);
            var a = f.Person(0); var b = f.Person(1);
            SendAway(f, v, a, b); f.Place(a, f.Grid.Neighbour(v, 0)); f.Place(b, f.Grid.Neighbour(v, 1)); f.U.Index.MarkDirty();
            int full = b.Health; // the long drill (21 sessions) must not starve them: fed and healed between sessions
            var ua = f.U.PersonOf(a.Id);
            Assert.AreEqual(0, ua.StrikePractice);
            int e0 = a.Drives[Drive.Fatigue];
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, camp.Id), 0, 1), "drill strikes");
            Assert.AreEqual(25, ua.StrikePractice);
            Assert.GreaterOrEqual(a.Drives[Drive.Fatigue] - e0, 150 * 1000, "the session tires (C 150 Energy pressure)");
            int bare = Blow(f, a, b);
            Assert.AreEqual(Cat.EmptyHandStrikeAttack, bare, "25 practice: no attack point yet");
            for (int i = 0; i < 20; i++) { Fresh(a, full); Fresh(b, full); f.Place(a, f.Grid.Neighbour(v, 0)); f.U.Index.MarkDirty(); Use(f, a, T(TargetKind.Building, camp.Id), 0, 1); }
            Assert.AreEqual(TrainHandler.Cap, ua.StrikePractice, "practice is capped");
            Assert.AreEqual(Cat.EmptyHandStrikeAttack + TrainHandler.Cap / TrainHandler.PerPoint, Blow(f, a, b), "a practised striker hits harder");
            // evasion at the camp (slot 2) turns a point of each blow taken
            var ub = f.U.PersonOf(b.Id);
            for (int i = 0; i < 4; i++) { Fresh(a, full); Fresh(b, full); f.Place(b, f.Grid.Neighbour(v, 1)); f.U.Index.MarkDirty(); Assert.AreEqual(MotorStatus.Accepted, Use(f, b, T(TargetKind.Building, camp.Id), 0, 2), "drill guard"); }
            Assert.AreEqual(100, ub.EvadePractice);
            Assert.AreEqual(Cat.EmptyHandStrikeAttack + 3 - 1, Blow(f, a, b), "evasion 1 off the blow");
            Assert.IsTrue(Cat.Building(Arena).Interactions.Any(r => r.Effects.Any(e => e.Kind == EffectKind.Train && e.A == TrainHandler.Evade)), "the arena trains evasion");
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void TrainingStone_Installed_LiftedForStrikePractice()
        {
            var o = Cat.Object(1135);
            Assert.IsTrue(Wares.IsUnique(o.Ware));
            var f = Fx(); Rest(f);
            int v = Site(f);
            var camp = Build(f, Camp, v);
            var a = f.Person(0);
            SendAway(f, v, a); f.Place(a, f.Grid.Neighbour(v, 0)); f.U.Index.MarkDirty();
            int lot = Give(f, a, o.Ware, 1);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, camp.Id), lot, 2), "install the stone");
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Fixture, lot), 0, 3), "lift it");
            Assert.AreEqual(10, f.U.PersonOf(a.Id).StrikePractice);
            Assert.IsEmpty(Bad(f));
        }
    }
}
