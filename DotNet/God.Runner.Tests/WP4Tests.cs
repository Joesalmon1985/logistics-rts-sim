using System.Collections.Generic;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Learning;
using God.Sim.Population;
using God.Sim.Unified;
using God.Train.Heuristic;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;
using UBuilding = God.Sim.Unified.Building;

namespace God.Runner.Tests
{
    /// <summary>D19 WP4 (D19.4, D19.5, R109): paternity by encounter, infant hydration through the carer, and the old default kept reproducible.</summary>
    [Parallelizable(ParallelScope.None)]
    public class WP4Tests
    {
        /// <summary>A fixture with three adults: a woman and two men (sexes set), fed and rested, the encounter rule on, at the start of a night.</summary>
        static PrimitiveFixture Family(out Npc w, out Npc near, out Npc bed, out UBuilding home)
        {
            var f = Make(61, 3);
            f.S.Tuning.Unification.UN5.Paternity = 1;
            w = f.Person(0); near = f.Person(1); bed = f.Person(2);
            w.Life.Sex = 0; near.Life.Sex = 1; bed.Life.Sex = 1;
            foreach (var n in new[] { w, near, bed }) { n.Stage = LifeStage.Adult; n.Nutrition = 1000000; n.Health = 1000000; }
            int tpd = SimCalendar.Of(f.S).TicksPerDay;
            f.S.Tick = 5L * tpd + tpd * 800 / 1000; // day 5, night
            home = Build(f, (ushort)ShelterOf(Ware.Log), w.Node);
            return f;
        }

        static void Sleep(PrimitiveFixture f, Npc n, UBuilding b)
        {
            Occupancy.Enter(f.S, null, n, b, 0, b.Occupants.Count, null, ControlOrigin.Fixture);
            n.Action.Asleep = true;
        }

        /// <summary>Tallies the woman every 10 ticks from now for <paramref name="ticks"/> ticks.</summary>
        static void Night(PrimitiveFixture f, Npc w, int ticks)
        {
            var u = f.U.PersonOf(w.Id);
            for (int k = 0; k < ticks; k += UnifiedLife.CloseEvery) { UnifiedLife.Tally(f.S, w, u); f.S.Tick += UnifiedLife.CloseEvery; }
        }

        /// <summary>Runs the mother's daily conception check on successive day keys (the daily chance) until she conceives or 60 tries pass.</summary>
        static bool TryConceive(PrimitiveFixture f, Npc w)
        {
            long age = Bodies.AgeMilli(SimCalendar.Of(f.S), w, f.S.Tick);
            for (int d = 0; d < 60; d++) if (UnifiedLife.Conceive(f.S, new EventBuffer(), w, 1000 + d, age)) return true;
            return false;
        }

        [Test]
        public void D19_4_TheFatherIsTheEncounterPartner_NotTheManNearestByDay()
        {
            var f = Family(out var w, out var near, out var bed, out var home);
            var u = f.U.PersonOf(w.Id);
            // the man nearest her by day (yesterday's closest, as the old rule credits) sleeps elsewhere
            u.PrevMate = near.Id; u.PrevMateTicks = 900;
            // the man she has a bond with (company and shared nights before) sleeps in the same building
            UnifiedLife.Bond(u, bed.Id, 3000, f.S.Tuning.Unification.UN5.BondCap); u.BondDay = (int)SimCalendar.Of(f.S).Day(f.S.Tick);
            Sleep(f, w, home); Sleep(f, bed, home);
            Night(f, w, 50);
            Assert.AreEqual(bed.Id, u.EncounterMate, "the bonded man asleep in her building is her encounter partner");
            Assert.IsTrue(TryConceive(f, w), "she conceives (the daily chance, fed and rested)");
            Assert.AreEqual(bed.Id, w.Life.PregFather, "the father is the encounter partner, not the man nearest by day");
        }

        [Test]
        public void D19_4_AStrangerInTheBuilding_FirstNight_NoConception_ButABondGrowsOverNights()
        {
            var f = Family(out var w, out var near, out var bed, out var home);
            var u = f.U.PersonOf(w.Id);
            var cal = SimCalendar.Of(f.S);
            int tpd = cal.TicksPerDay;
            f.S.Tick = 5L * tpd + tpd * 650 / 1000; // dusk of day 5: they lie down together for the first time
            Sleep(f, w, home); Sleep(f, bed, home);
            Night(f, w, tpd * 350 / 1000); // dusk and night, to the day boundary
            Assert.AreEqual(0, u.EncounterMate, "no bond yet: a stranger is no encounter partner on the first night");
            Assert.IsFalse(TryConceive(f, w), "no conception after the first night");
            Assert.Greater(UnifiedLife.BondOf(u, bed.Id), 0, "the shared night built a bond");
            // the following nights in the same building: the bond reaches the threshold within a few nights
            int nights = 0;
            for (int d = 6; d < 12 && u.EncounterMate == 0; d++) { f.S.Tick = d * (long)tpd + tpd * 650 / 1000; Night(f, w, tpd * 350 / 1000); nights++; }
            Assert.AreEqual(bed.Id, u.EncounterMate);
            Assert.LessOrEqual(nights, 3, "a bond from shared sleeping reaches the threshold within a few nights");
        }

        [Test]
        public void D19_4_BondsDecayApart()
        {
            var t = new UN5Tuning();
            var u = new UnifiedNpc();
            UnifiedLife.Bond(u, 7, 1000, t.BondCap); u.BondDay = 5;
            UnifiedLife.DecayBonds(u, 7, t);
            Assert.AreEqual(902, UnifiedLife.BondOf(u, 7), "two days apart: 1000 x 0.95 x 0.95");
            UnifiedLife.DecayBonds(u, 7 + 200, t);
            Assert.AreEqual(0, UnifiedLife.BondOf(u, 7), "a long time apart: the bond is gone and its slot freed");
            Assert.AreEqual(t.BondCap, UnifiedLife.Bond(u, 9, 100000, t.BondCap), "bonds are capped");
        }

        [Test]
        public void D19_4_Paternity0_KeepsTheOldRule_AndSetsNoBonds()
        {
            var f = Family(out var w, out var near, out var bed, out var home);
            f.S.Tuning.Unification.UN5.Paternity = 0;
            var u = f.U.PersonOf(w.Id);
            Sleep(f, w, home); Sleep(f, bed, home);
            Night(f, w, 200);
            Assert.IsNull(u.BondId, "the old rule keeps no bonds (its hash is unchanged)");
            Assert.AreEqual(0, u.EncounterMate);
        }

        [Test]
        public void D19_5_Nursing_TheInfantsDropEqualsTheCarersRise()
        {
            var f = Make(61, 3);
            f.S.Tuning.Unification.Needs.ActiveMask = 0xFFF;
            f.S.Tuning.Unification.UN5.NurseEvery = 30;
            var mother = f.Person(0); var other = f.Person(1); var baby = f.Person(2);
            baby.Stage = LifeStage.Child; baby.BornTick = f.S.Tick; baby.BioAgeOffset = 0;
            baby.Life.Mother = mother.Id;
            var bu = f.U.PersonOf(baby.Id);
            void Thirst(Npc n, int v) => Needs.Apply(f.S, n, NeedChannel.Thirst, v - Needs.Pressure(f.S, n.Id, NeedChannel.Thirst));
            int T(Npc n) => Needs.Pressure(f.S, n.Id, NeedChannel.Thirst);

            // held by another carer: the infant's drop equals the carer's rise; no hunger charge (not the mother)
            f.Place(other, baby.Node);
            bu.CarriedBy = other.Id;
            Thirst(baby, 500); Thirst(other, 200);
            int hunger0 = other.DriveOf(Drive.Hunger);
            UnifiedLife.Nurse(f.S, baby, bu);
            Assert.AreEqual(500 - 40, T(baby)); Assert.AreEqual(200 + 40, T(other), "the carer pays the same points");
            Assert.AreEqual(hunger0, other.DriveOf(Drive.Hunger));

            // a carer at 700 or more gives nothing
            Thirst(other, 700);
            UnifiedLife.Nurse(f.S, baby, bu);
            Assert.AreEqual(460, T(baby)); Assert.AreEqual(700, T(other));

            // unheld, the mother out of reach: nothing
            bu.CarriedBy = 0;
            f.Place(mother, FarFrom(f, baby.Node));
            Thirst(mother, 100);
            UnifiedLife.Nurse(f.S, baby, bu);
            Assert.AreEqual(460, T(baby));

            // unheld, the mother within touch reach: she nurses, paying thirst and hunger
            f.Place(mother, baby.Node);
            long given0 = f.U.NurseGiven, charged0 = f.U.NurseChargedThirst;
            int mh = mother.DriveOf(Drive.Hunger);
            UnifiedLife.Nurse(f.S, baby, bu);
            Assert.AreEqual(420, T(baby)); Assert.AreEqual(140, T(mother));
            Assert.Greater(mother.DriveOf(Drive.Hunger), mh, "a nursing mother pays hunger too");
            Assert.AreEqual(40, f.U.NurseGiven - given0); Assert.AreEqual(40, f.U.NurseChargedThirst - charged0, "given equals charged");

            // never below NurseTo
            f.S.Tuning.Unification.UN5.NurseStep = 500;
            Thirst(baby, 260);
            UnifiedLife.Nurse(f.S, baby, bu);
            Assert.AreEqual(100, T(baby));
        }

        [Test]
        public void WP4_OldDefault_StillReproducesThePreviousPin()
        {
            var a = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 2 }.OldDefault());
            Assert.That(a.Hash, Is.EqualTo(D18Tests.PinnedOldDefault2dValue), "--econ 0 --provision 0 --food-portions 1 --lean-reserve 0 --paternity 0 --nurse 0 --food-accounting legacy --blow-by-body 0");
            var o = HeuristicRun.D18Options(new Dictionary<string, string> { ["econ"] = "0", ["provision"] = "0", ["food-portions"] = "1", ["lean-reserve"] = "0", ["paternity"] = "0", ["nurse"] = "0", ["hq"] = "0", ["policy"] = "legacy", ["food-accounting"] = "legacy", ["blow-by-body"] = "0" }); // D30: the planner before D30 too, the historical food accounting (portions 1) and the historical flat blow
            Assert.IsFalse(o.D18Default);
            var b = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 2 }.WorldFrom(o));
            Assert.That(b.Hash, Is.EqualTo(D18Tests.PinnedOldDefault2dValue), "the parsed off flags");
        }
    }
}
