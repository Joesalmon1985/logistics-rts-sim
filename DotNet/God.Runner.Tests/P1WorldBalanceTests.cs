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
            // S1 / R92: with the unified maximum age base (6500) every adult founder outlives 30 days
            Assert.That(oldAtThirty, Is.LessThanOrEqualTo(people.Count / 3), "most founders outlive 30 days");
        }

        [Test]
        public void R92_UnifiedFounders_LiveAboutSixtyDays_LegacyMaximumAgeUnchanged()
        {
            var sim = Unified(500001);
            var s = sim.State; var cal = SimCalendar.Of(s);
            var adults = s.Population.Npcs.Where(n => n.Founder && Bodies.IsPerson(n) && n.Life != null && n.Stage == LifeStage.Adult).ToList();
            Assert.That(adults.Count, Is.GreaterThan(0));
            var deathDay = adults.Select(n => (n.Life.MaxAgeMilli - Bodies.AgeMilli(cal, n, s.Tick)) * cal.DaysPerYear / 1000.0).ToList();
            TestContext.WriteLine($"R92: {adults.Count} adult founders, old-age day min {deathDay.Min():0.0} mean {deathDay.Average():0.0} max {deathDay.Max():0.0}");
            Assert.That(deathDay.Min(), Is.GreaterThan(50), "no adult founder ages out before day 50");
            Assert.That(deathDay.Average(), Is.InRange(55.0, 66.0), "a founder lives about 60 sim days");
            Assert.That(deathDay.Max(), Is.LessThan(75));
            // legacy: the base maximum age is the household tuning's (3500 + lifespan 0-1000 +- jitter 200)
            var lsim = GodSim.Create(new GameSetup(500001, GameSetup.NoHuman, 2) { Population = true, StartNpcsPerFaction = 12, Victory = VictorySpec.SandboxOnly() }, new SimTuning());
            var lt = lsim.State.Tuning.Households.Life;
            foreach (var n in lsim.State.Population.Npcs.Where(n => n.Life != null && Bodies.IsPerson(n)))
                Assert.That(n.Life.MaxAgeMilli, Is.InRange(lt.MaxAgeBaseMilli - lt.MaxAgeJitterMilli, lt.MaxAgeBaseMilli + 1000 + lt.MaxAgeJitterMilli), "legacy maximum age unchanged");
            Assert.That(lt.MaxAgeBaseMilli, Is.EqualTo(3500));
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
            // H0-H3 finding 2 was that without the guarantee some clusters had no site. Since R122 (dd617bc) a raw collector may stand on a
            // natural water point, which was the blocker: seeds 500001-500030 and 900001-900010 then have no missing cluster even without
            // the guarantee (checked 3 Dec). The guarantee stays (a safety net); the counterfactual now reads 0 on the reference seed.
            Assert.That(Missing(500001, false), Is.EqualTo(0), "R122: even without the guarantee every cluster has a site");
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
                    var ware = (Ware)World.RawNodeById(u, sup.NodeFirst).Ware;
                    var def = World.CollectorOf(ware);
                    Assert.That(def, Is.Not.Null, ware.ToString());
                    int radius = def.Levels[0].CollectRadius;
                    bool ok = false;
                    for (int k = 0; k < sup.NodeCount && !ok; k++)
                    {
                        int raw = World.RawNodeById(u, sup.NodeFirst + k).Node;
                        for (int n = 0; n < g.Count && !ok; n++)
                            if (g.Distance(raw, n) <= radius && Sites.SiteStatus(s, def.CatId, n) == MotorStatus.Accepted) ok = true;
                    }
                    if (!ok) missing++;
                }
            }
            return missing;
        }

        [Test]
        public void P1e_Sheep_AreHerded_ByAUseRow_WeightUnchanged()
        {
            var sheep = God.Sim.Unified.Catalogue.OfWare(Ware.Sheep);
            Assert.That(sheep.Weight, Is.EqualTo(10), "weight unchanged");
            Assert.That(sheep.Interactions.Count(r => r.Effects.Count > 0 && r.Effects[0].Kind == EffectKind.Herd), Is.EqualTo(1));
            Assert.That(new SimTuning().Population.CarryWeight, Is.LessThan(sheep.Weight), "a person still cannot carry a sheep");
            // the means table plans sheep as led, and the planner no longer calls sheep impossible
            var means = new CatalogueMeans();
            Assert.That(means.LedWares, Does.Contain(Ware.Sheep));
            Assert.That(means.Producers(Ware.Sheep).Any(p => p.Led), Is.True);
            var r = God.Train.Heuristic.HeuristicRun.Run(new God.Train.Heuristic.HRunSpec { Seed = 500001, Days = 3 });
            Assert.That(r.Findings.Keys.Any(k => k.Contains("Sheep") && k.Contains("impossible")), Is.False);
        }

        [Test]
        public void P1e_Herd_LeadsOneSheep_WithEmptyHands_ItFollows_AndIsDeposited()
        {
            var sim = Unified(500002);
            var s = sim.State; var u = s.Unification; var g = s.Territory.Grid;
            var raw = u.RawNodes.First(x => x.Ware == (short)Ware.Sheep);
            int site = -1;
            for (int n = 0; n < g.Count && site < 0; n++) if (g.Distance(raw.Node, n) <= 2 && n != raw.Node && Sites.SiteStatus(s, 2052, n) == MotorStatus.Accepted) site = n;
            Assert.That(site, Is.GreaterThanOrEqualTo(0));
            var shelter = Buildings.Create(s, null, 2052, 1, site, 0, 0, new System.Collections.Generic.List<Contribution>(), s.Tick);
            var n0 = s.Population.Npcs.First(x => x.Alive && Bodies.IsPerson(x) && x.Stage == LifeStage.Adult);
            var row = God.Sim.Unified.Catalogue.OfWare(Ware.Sheep).Interactions.First(x => x.Effects[0].Kind == EffectKind.Herd);
            n0.Node = raw.Node; raw.Stock = 2;
            var h = new CollectRawHandler(lead: true);
            var call = new EffectCall { Actor = n0.Id, Row = row, Effect = row.Effects[0], Target = new TargetRef { Kind = God.Sim.Unified.TargetKind.RawNode, Id = raw.Id }, Origin = ControlOrigin.Policy };
            bool emptyHands = n0.Carry.All(l => l.Empty);
            var st = h.Validate(s, in call);
            if (!emptyHands) Assert.That(st, Is.EqualTo(MotorStatus.NoRoom), "a lead needs empty hands");
            foreach (var l in n0.Carry.Where(l => !l.Empty).ToList()) Goods.Consume(s, null, Holder.Carry(n0.Id), l.Id, l.Count, ConsumeReason.Eaten, n0.Id);
            Assert.That(h.Validate(s, in call), Is.EqualTo(MotorStatus.Accepted), "empty hands: the sheep can be led although it weighs more than the carry strength");
            Assert.That(h.Apply(s, new EventBuffer(), in call), Is.EqualTo(MotorStatus.Accepted));
            var led = n0.Carry.Single(l => !l.Empty);
            Assert.That(led.Ware, Is.EqualTo(Ware.Sheep));
            Assert.That(h.Validate(s, in call), Is.EqualTo(MotorStatus.NoRoom), "one animal on the lead at a time");
            // it follows: the lot is held by the person wherever it walks; the shelter's deposit row takes it
            n0.Node = shelter.Node;
            var dep = God.Sim.Unified.Catalogue.Building(2052).Interactions.First(x => x.Effects[0].Kind == EffectKind.Deposit);
            var dc = new EffectCall { Actor = n0.Id, Row = dep, Effect = dep.Effects[0], Target = new TargetRef { Kind = God.Sim.Unified.TargetKind.Building, Id = shelter.Id }, SourceLot = led.Id, Origin = ControlOrigin.Policy };
            Assert.That(EffectRegistry.Validate(s, in dc), Is.EqualTo(MotorStatus.Accepted));
        }
    }
}
