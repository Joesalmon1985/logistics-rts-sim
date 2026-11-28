using System.Linq;
using God.Sim;
using God.Sim.Learning;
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
        private static GodSim Unified(ulong seed, int per = 12, bool guarantee = true)
        {
            var tuning = new SimTuning();
            tuning.Unification.Enabled = 1;
            if (!guarantee) tuning.Unification.UN1.GuaranteeShelterSites = 0;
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

        /// <summary>Runs one night (the last quarter of day 0) with every person's body only; returns (peak cold, health lost) of one person.</summary>
        private static (int peak, int lost) OneNight(bool covered, bool unified)
        {
            var tuning = new SimTuning();
            if (unified) tuning.Unification.Enabled = 1;
            tuning.Unification.Brain.Kind = BrainKind.Heuristic;
            var sim = GodSim.Create(new GameSetup(500002, GameSetup.NoHuman, 2) { Population = true, StartNpcsPerFaction = 2, Victory = VictorySpec.SandboxOnly() }, tuning);
            var s = sim.State; var cal = SimCalendar.Of(s);
            var n = s.Population.Npcs.First(x => x.Alive && Bodies.IsPerson(x) && x.Stage == LifeStage.Adult);
            int peak = 0; int h0 = -1;
            for (long t = 0; t < cal.TicksPerDay; t++)
            {
                if (covered) s.Unification.PersonOf(n.Id).Occupying = 1;
                n.Drives[Drive.Hunger] = 0; n.Nutrition = 400000; // no starvation or recovery noise
                if (t == cal.TicksPerDay * 3 / 4 - 1) h0 = n.Health;
                sim.Step();
                if (!n.Alive) break;
                peak = System.Math.Max(peak, n.DriveOf(Drive.Cold));
            }
            return (peak, h0 - n.Health);
        }

        [Test]
        public void P1b_NightCold_OpenReachesExposure_CoveredDoesNot_LegacyUnchanged()
        {
            var open = OneNight(false, true);
            Assert.That(open.peak, Is.GreaterThanOrEqualTo(new SimTuning().Population.BandPain), "open night reaches the exposure band");
            Assert.That(open.lost, Is.GreaterThan(0), "exposure damage in the open");
            var cov = OneNight(true, true);
            Assert.That(cov.peak, Is.LessThan(new SimTuning().Population.BandPain));
            Assert.That(cov.lost, Is.LessThanOrEqualTo(0), "no exposure while occupying a shelter place or bedding");
            var legacy = OneNight(false, false);
            Assert.That(legacy.peak, Is.LessThan(new SimTuning().Population.BandPain), "legacy night stays under the band");
        }

        [Test]
        public void P1c_L1CollectionShelters_OfferFourPlaces()
        {
            int shelters = 0;
            foreach (ushort cat in new ushort[] { 2002, 2005, 2006, 2051, 2052, 2053 })
            {
                var d = God.Sim.Unified.Catalogue.Building(cat);
                Assert.That(d, Is.Not.Null, cat.ToString());
                Assert.That(d.Levels[0].SleepSpots, Is.EqualTo(4), cat + " L1 places");
                shelters++;
            }
            Assert.That(shelters, Is.EqualTo(6));
        }

        [Test]
        public void P1d_EveryRawCluster_HasAFreeLegalShelterSite_InRadius()
        {
            Assert.That(Missing(500001, false), Is.GreaterThan(0), "without the guarantee some clusters have no site (H0-H3 finding 2)");
            foreach (ulong seed in new ulong[] { 500001, 500002, 500003, 900001, 900002 }) Assert.That(Missing(seed, true), Is.EqualTo(0), "seed " + seed);
        }

        private static int Missing(ulong seed, bool guarantee)
        {
            int missing = 0;
            {
                var s = Unified(seed, 12, guarantee).State; var u = s.Unification; var g = s.Territory.Grid;
                Assert.That(u.Supply.Count, Is.GreaterThan(0));
                foreach (var sup in u.Supply)
                {
                    var ware = (Ware)u.RawNodes[sup.NodeFirst - 1].Ware;
                    var def = World.CollectorOf(ware);
                    Assert.That(def, Is.Not.Null, ware.ToString());
                    int radius = def.Levels[0].CollectRadius;
                    bool ok = false;
                    for (int k = 0; k < sup.NodeCount && !ok; k++)
                    {
                        int raw = u.RawNodes[sup.NodeFirst - 1 + k].Node;
                        for (int n = 0; n < g.Count && !ok; n++)
                            if (g.Distance(raw, n) <= radius && Sites.SiteStatus(s, def.CatId, n) == MotorStatus.Accepted) ok = true;
                    }
                    if (!ok) missing++;
                }
            }
            return missing;
        }
    }
}
