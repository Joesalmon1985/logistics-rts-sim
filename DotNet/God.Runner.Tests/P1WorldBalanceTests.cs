using System.Linq;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using NUnit.Framework;

namespace God.Runner.Tests
{
    /// <summary>
    /// P1 (R90): the lead's world-balance defaults in a unified world only. Legacy worlds keep their numbers (the neutrality pins).
    /// </summary>
    [TestFixture]
    public class P1WorldBalanceTests
    {
        private static GodSim Unified(ulong seed, int per = 12)
        {
            var tuning = new SimTuning();
            tuning.Unification.Enabled = 1;
            return GodSim.Create(new GameSetup(seed, GameSetup.NoHuman, 2) { Population = true, StartNpcsPerFaction = per, Victory = VictorySpec.SandboxOnly() }, tuning);
        }

        [Test]
        public void P1a_UnifiedFounders_StartYoung_AndOutliveThirtyDays()
        {
            var sim = Unified(500001);
            var s = sim.State; var cal = SimCalendar.Of(s); var u5 = s.Tuning.Unification.UN5;
            var people = s.Population.Npcs.Where(n => n.Founder && Bodies.IsPerson(n) && n.Life != null).ToList();
            Assert.That(people.Count, Is.GreaterThan(0));
            long thirtyDays = 30L * cal.TicksPerDay;
            foreach (var n in people)
            {
                long age = Bodies.AgeMilli(cal, n, s.Tick);
                Assert.That(age, Is.LessThan(SimCalendar.ElderFromMilli), "no elder founders");
                if (age >= SimCalendar.AdultFromMilli) Assert.That(age, Is.InRange(u5.FounderAgeMinMilli, u5.FounderAgeMaxMilli));
                // life speed unchanged: the calendar is the default one
                Assert.That(cal.DaysPerYear, Is.EqualTo(SimCalendar.DefaultDaysPerYear));
                Assert.That(cal.LifeScale, Is.EqualTo(SimCalendar.DefaultLifeScale));
            }
            int oldAtThirty = people.Count(n => Bodies.AgeMilli(cal, n, s.Tick + thirtyDays) >= n.Life.MaxAgeMilli);
            // founders of the minimum adult age still reach a short maximum age (3500 +- lifespan) near day 25-30: most, not all, outlive 30 days
            Assert.That(oldAtThirty, Is.LessThanOrEqualTo(people.Count / 3), "most founders outlive 30 days");
        }

        [Test]
        public void P1a_LegacyFounders_KeepTheScenarioAges()
        {
            var sim = GodSim.Create(new GameSetup(500001, GameSetup.NoHuman, 2) { Population = true, StartNpcsPerFaction = 12, Victory = VictorySpec.SandboxOnly() }, new SimTuning());
            var s = sim.State; var cal = SimCalendar.Of(s); var ft = s.Tuning.Households.Founders;
            var ages = s.Population.Npcs.Where(n => n.Founder && Bodies.IsPerson(n) && n.Life != null).Select(n => Bodies.AgeMilli(cal, n, s.Tick)).ToList();
            Assert.That(ages.Any(a => a > 1050 && a < SimCalendar.ElderFromMilli), Is.True, "legacy adult ages span the scenario range");
            Assert.That(ages.All(a => a <= System.Math.Max(ft.AgeMaxMilli, 3300)), Is.True);
        }
    }
}
