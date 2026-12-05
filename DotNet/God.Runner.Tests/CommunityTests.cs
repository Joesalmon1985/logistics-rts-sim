using System.Collections.Generic;
using System.Linq;
using God.Sim;
using God.Sim.Population;
using God.Sim.Population.Households;
using God.Sim.Unified;
using God.Train.Competence;
using God.Train.Heuristic;
using Newtonsoft.Json;
using NUnit.Framework;

namespace God.Runner.Tests
{
    /// <summary>
    /// D30 WP3 (competence benchmarks, community and settlement tiers): the harness, not the brain. The community worlds (the people,
    /// the families and their children, the stations, the stock), the forage-only control (the same world, only arm F differs), the
    /// read-only observer (no state hash moves) and the determinism of the table. The results are measurements and are never asserted.
    /// </summary>
    [TestFixture]
    public class CommunityTests
    {
        const long Seed = 900001;

        [Test]
        public void CommunityWorld_People_Families_Stations_Stock()
        {
            foreach (int n in new[] { 3, 6, 15 })
            {
                var w = CommunityWorld.Build(n, Seed, 1, false);
                var s = w.Sim.State;
                var living = s.Population.Npcs.Where(Bodies.IsLivingPerson).Select(p => p.Id).OrderBy(i => i).ToList();
                CollectionAssert.AreEqual(w.People.OrderBy(i => i).ToList(), living, n + ": the community and nobody else");
                Assert.AreEqual(n, living.Count, n + " people");
                var (families, kids) = CommunityWorld.FamilyShape(n);
                Assert.AreEqual(families, w.Families.Count, n + ": families");
                var ledger = new SocialLedger(s);
                foreach (var (mother, father, children) in w.Families)
                {
                    var mo = s.Population.Find(mother); var fa = s.Population.Find(father);
                    Assert.AreEqual(LifeStage.Adult, mo.Stage); Assert.AreEqual(LifeStage.Adult, fa.Stage);
                    Assert.IsNotNull(Partnerships.Between(s, mother, father), n + ": the couple are partners");
                    Assert.AreEqual(mo.Household, fa.Household, n + ": one household");
                    Assert.AreEqual(kids, children.Count);
                    for (int k = 0; k < children.Count; k++)
                    {
                        var c = s.Population.Find(children[k]);
                        Assert.AreEqual(LifeStage.Child, c.Stage, n + ": a child");
                        Assert.AreEqual(mother, c.Life.Mother); Assert.AreEqual(father, c.Life.BioFather);
                        Assert.AreEqual(mo.Household, c.Household, n + ": the child lives with its parents");
                        Assert.IsTrue(ledger.Kin(mother, c.Id) && ledger.Kin(c.Id, father), n + ": kin");
                    }
                }
                var stranger = w.Adults.FirstOrDefault(a => w.Families.All(f => f.mother != a && f.father != a));
                if (stranger != 0) Assert.IsFalse(ledger.Kin(stranger, w.Families[0].mother), n + ": a founder outside the family is not kin");
                foreach (var d in CommunityWorld.CommunityChains.SelectMany(k => CompetenceChains.Stations(CompetenceChains.Get(k))).Distinct())
                    Assert.IsTrue(w.Stations.Any(x => x.design == d), n + ": station " + CatId.Code(d));
                Assert.GreaterOrEqual(w.Stations.Count(x => x.design == CatId.Building(33)), (n + 5) / 6, n + ": one farm per 6 people");
                Assert.IsTrue(w.Stocked.Any(x => x.ware == Ware.WheatSeed) && w.Stocked.Any(x => x.ware == Ware.WaterJug), n + ": seed and vessels stocked");
                Assert.IsEmpty(SimInvariants.Check(s), n + ": invariants at tick 0");
            }
        }

        [Test]
        public void Control_IsTheSameWorld_OnlyArmFDiffers()
        {
            var main = CommunityWorld.Build(6, Seed, 1, false);
            var ctrl = CommunityWorld.Build(6, Seed, 1, true);
            Assert.AreEqual(main.Sim.StateHash(), ctrl.Sim.StateHash(), "the same world at tick 0");
            Assert.IsFalse(((HeuristicPolicy)main.Sim.State.Unification.BrainRuntime.Policy).ForageOnlyFood);
            Assert.IsTrue(((HeuristicPolicy)ctrl.Sim.State.Unification.BrainRuntime.Policy).ForageOnlyFood, "the control is arm F");
        }

        [Test]
        public void SettlementWorld_OneFaction()
        {
            var w = CommunityWorld.BuildSettlement("one", Seed, 1, false);
            Assert.AreEqual(50, w.People.Count, "five settlements of 10 founders");
            Assert.AreEqual(5, w.Report.Settlements.Count);
            Assert.IsEmpty(SimInvariants.Check(w.Sim.State));
        }

        /// <summary>D30 WP5: the world keys <c>agri</c> and <c>metal</c> build, and have the stations and deposits they claim.</summary>
        [Test]
        public void SettlementWorld_Wp5Keys_HaveTheirStations()
        {
            var one = CommunityWorld.BuildSettlement("one", Seed, 1, false);
            var agri = CommunityWorld.BuildSettlement("agri", Seed, 1, false);
            var farm = CatId.Building(33);
            Assert.AreEqual(one.Report.FarmBuildings.Count + 2, agri.Report.FarmBuildings.Count, "farms:2: two more farms in the one faction (full:1 places the first)");
            foreach (var f in agri.Report.FarmBuildings) Assert.IsTrue(agri.Stations.Any(x => x.id == f.id && x.design == farm), "the added farm is a station");
            Assert.AreEqual(one.Stations.Count(x => x.design == farm) + 2, agri.Stations.Count(x => x.design == farm), "agri = one plus two farms");
            Assert.IsFalse(agri.Missing.Any(m => m.StartsWith("farms:")), string.Join("; ", agri.Missing));
            Assert.IsEmpty(SimInvariants.Check(agri.Sim.State), "agri: invariants");

            foreach (long seed in new long[] { 900001, 900002, 900003 })
            {
                var metal = CommunityWorld.BuildSettlement("metal", seed, 1, false);
                foreach (var d in God.Train.Scenario.ScenarioBuilder.MetalDesigns)
                {
                    if (God.Sim.Unified.Catalogue.Building(d) == null) continue;
                    Assert.IsTrue(metal.Report.MetalBuildings.Any(b => b.cat == d), seed + ": metal:1 placed " + CatId.Code(d));
                    Assert.IsTrue(metal.Stations.Any(x => x.design == d), seed + ": a station: " + CatId.Code(d));
                }
                foreach (var b in metal.Report.DepositBuildings) Assert.IsTrue(metal.Stations.Any(x => x.id == b.id && x.design == b.cat), seed + ": the deposit building is a station");
                int depositDesigns = God.Sim.Unified.Catalogue.Buildings.Count(d => d.Deposit != null && d.Levels.Count > 0);
                Assert.AreEqual(depositDesigns, metal.Report.DepositBuildings.Count + metal.Report.DepositMissing.Count, seed + ": every deposit design is placed or reported missing");
                if (seed == Seed) Assert.Greater(metal.Report.DepositBuildings.Count, 0, "deposits:1 placed deposit buildings");
                Assert.IsEmpty(SimInvariants.Check(metal.Sim.State), seed + ": metal: invariants");
                TestContext.WriteLine("metal " + seed + ": placed " + string.Join(", ", metal.Report.DepositBuildings.Select(b => CatId.Code(b.cat))) + "; geography lacks: " + string.Join(", ", metal.Report.DepositMissing));
            }
        }

        [Test]
        public void Observer_DoesNotChangeTheStateHash()
        {
            var observed = CommunityCommand.RunArm(CommunityWorld.Build(6, Seed, 1, false), 1, null, observe: true);
            var bare = CommunityCommand.RunArm(CommunityWorld.Build(6, Seed, 1, false), 1, null, observe: false);
            Assert.AreEqual(bare.StateHash, observed.StateHash, "the community observer and the social ledger are read-only");
        }

        /// <summary>D30 WP6: the C3/S3 breakdown accounts for every food-work tick exactly once; the investment phase is the same run read at
        /// day 4; the observer (breakdown, evidence, the day-4 snapshot included) leaves the state hash unchanged.</summary>
        [Test]
        public void FoodWorkBreakdown_AccountsForEveryFoodWorkTick_InvestmentPhaseIsTheSameRun()
        {
            Assert.GreaterOrEqual(CommunityCommand.CommunityDays, 12, "two crop-to-food cycles (lead correction)");
            Assert.GreaterOrEqual(CommunityCommand.SettlementDays, 12);
            var observed = CommunityCommand.RunArm(CommunityWorld.Build(3, Seed, 1, false), 5, null, observe: true);
            var bare = CommunityCommand.RunArm(CommunityWorld.Build(3, Seed, 1, false), 5, null, observe: false);
            Assert.AreEqual(bare.StateHash, observed.StateHash, "the breakdown, the evidence and the day-4 snapshot are read-only");
            foreach (var a in new[] { observed, observed.Short })
            {
                Assert.IsNotNull(a);
                Assert.AreEqual(a.FoodWorkTicks, a.FoodWorkForageSide.Values.Sum() + a.FoodWorkChainSide.Values.Sum(), "every food-work tick in exactly one class");
                Assert.Greater(a.FoodWorkTicks, 0);
                Assert.AreEqual(a.ChainEpisodesAbandoned, a.AbandonedByCause.Values.Sum(), "every abandoned episode has exactly one cause");
                Assert.AreEqual(a.AbandonedTicks, a.AbandonedTicksByCause.Values.Sum(), "and its ticks");
            }
            TestContext.WriteLine("abandoned by cause: " + string.Join(", ", observed.AbandonedByCause.Select(kv => kv.Key + " " + kv.Value)));
            Assert.AreEqual(CommunityCommand.ShortDays, observed.Short.Days);
            Assert.LessOrEqual(observed.Short.FoodWorkTicks, observed.FoodWorkTicks, "the investment phase is a prefix of the same run");
            Assert.Greater(observed.NutritionByClass.Values.Sum(), 0);
            Assert.Greater(observed.Evidence.Made.Count, 0, "the run's rows are recorded for the audit");
        }

        /// <summary>D30 WP5 investment arm: <c>--know-every 0</c> gives every adult founder every recipe (it is the default, not "nobody");
        /// <c>--know-every</c> <see cref="Wp5Command.NoRecipesEvery"/> gives none any recipe, and still every design.</summary>
        [Test]
        public void KnowEvery_ZeroIsEverybody_LargeIsNobody()
        {
            int Recipes(BrainState b) { int r = 0; for (int i = 0; i < God.Sim.Unified.Catalogue.Recipes.Count; i++) if (Knowledge.Knows(b, KnowledgeKind.Recipe, i)) r++; return r; }
            int Designs(BrainState b) { int d = 0; foreach (var x in God.Sim.Unified.Catalogue.Buildings) if (Knowledge.KnowsDesign(b, x.CatId)) d++; return d; }
            foreach (var (every, all) in new[] { ("0", true), ("1", true), (Wp5Command.NoRecipesEvery, false) })
            {
                var w = CommunityWorld.BuildSettlement("one", Seed, 1, false, new Dictionary<string, string> { ["know-every"] = every });
                var s = w.Sim.State; int adults = 0;
                foreach (int id in w.Adults)
                {
                    var b = s.Unification.PersonOf(id).Brain; adults++;
                    if (all) Assert.AreEqual(God.Sim.Unified.Catalogue.Recipes.Count, Recipes(b), "--know-every " + every + ": founder " + id + " knows every recipe");
                    else Assert.AreEqual(0, Recipes(b), "--know-every " + every + ": founder " + id + " knows no recipe");
                    Assert.Greater(Designs(b), 0, "--know-every " + every + ": designs are still given (--know-what recipes)");
                }
                Assert.Greater(adults, 0);
                Assert.Less(w.People.Max(), int.Parse(Wp5Command.NoRecipesEvery), "every person id is below N, so no id is a multiple of N");
            }
        }

        /// <summary>D30 WP5: <c>god-train heuristic --community-obs 1</c> is read-only: the same day hashes and end hash with and without it
        /// on the developed world one; the measures appear only with it (the result JSON is otherwise unchanged).</summary>
        [Test]
        public void HeuristicRun_CommunityObs_SameDayHashes()
        {
            List<string> Hashes(bool on, out HRunResult res)
            {
                var a = new Dictionary<string, string> { ["scenario"] = "dev:1,full:1,stock:6,founders:10", ["days"] = "2" };
                if (on) a["community-obs"] = "1";
                var spec = HeuristicRun.FromArgs(a, Seed, "heuristic", 2);
                var got = new List<string>();
                spec.AfterTick = (sim, t) => { if ((t + 1) % sim.State.Setup.TicksPerDay == 0) got.Add(sim.StateHash().ToString("x16")); };
                res = HeuristicRun.Run(spec);
                return got;
            }
            var off = Hashes(false, out var r0); var on = Hashes(true, out var r1);
            Assert.AreEqual(2, off.Count);
            CollectionAssert.AreEqual(off, on, "day hashes with and without --community-obs 1");
            Assert.AreEqual(r0.Hash, r1.Hash);
            Assert.IsNull(r0.Community); Assert.IsFalse(JsonConvert.SerializeObject(r0).Contains("\"Community\""), "absent from the JSON without the option");
            Assert.IsNotNull(r1.Community); Assert.IsNotNull(r1.Community.Groups, "founders split from the later-born");
            Assert.AreEqual(r1.Community.PeopleStart, r1.Community.Groups["founders"]);
            TestContext.WriteLine("groups: " + string.Join(", ", r1.Community.Groups.Select(kv => kv.Key + " " + kv.Value)));
        }

        /// <summary>D30 WP5: <c>god-train research --community-obs 1 --era-days 1</c> writes one line per era and the same hashes.csv.</summary>
        [Test]
        public void Research_CommunityObs_SameHashes_OneLinePerEra()
        {
            string Run(bool on)
            {
                var dir = TestUtil.TempDir(on ? "wp5-research-on" : "wp5-research-off");
                var a = new Dictionary<string, string> { ["tribes"] = "1", ["days"] = "2", ["hash-every"] = "1", ["quiet"] = "1", ["out"] = dir };
                if (on) { a["community-obs"] = "1"; a["era-days"] = "1"; }
                God.Train.Research.ResearchRunner.FromArgs(a).Run();
                return dir;
            }
            var off = Run(false); var on = Run(true);
            CollectionAssert.AreEqual(System.IO.File.ReadAllLines(System.IO.Path.Combine(off, "hashes.csv")), System.IO.File.ReadAllLines(System.IO.Path.Combine(on, "hashes.csv")), "hashes.csv with and without --community-obs 1");
            Assert.IsFalse(System.IO.File.Exists(System.IO.Path.Combine(off, God.Train.Research.ResearchRunner.CommunityFile)));
            var eras = System.IO.File.ReadAllLines(System.IO.Path.Combine(on, God.Train.Research.ResearchRunner.CommunityFile));
            Assert.AreEqual(2, eras.Length, "one line per 1-day era");
            StringAssert.Contains("\"from_day\":1", eras[1]);
            StringAssert.Contains("founders alive", eras[0]);
        }

        /// <summary>D30 WP5: every scenario names valid worlds and a fixed criterion; one smoke seed of the wilderness runs end to end
        /// (plumbing only; the verdict is a measurement, never asserted).</summary>
        [Test]
        public void Wp5_Scenarios_AreWellFormed_AndRun()
        {
            var keys = new HashSet<string>(CommunityWorld.SettlementWorlds.Select(x => x.key)) { "wilderness" };
            Assert.AreEqual(10, Wp5Command.All.Length, "the nine WP5 scenarios, the first as two entries (developed, wilderness)");
            foreach (var sc in Wp5Command.All)
            {
                Assert.IsNotEmpty(sc.Criterion, sc.Name); Assert.Greater(sc.Smoke, 0); Assert.LessOrEqual(sc.Smoke, 4, sc.Name + ": smoke is 2-4 days");
                foreach (var wk in sc.Worlds) Assert.IsTrue(keys.Contains(wk), sc.Name + ": world " + wk);
                Assert.AreEqual(1, sc.Variants.Select(v => v.label).Distinct().Count() == sc.Variants.Length ? 1 : 0, sc.Name + ": variant labels unique");
            }
            var r = Wp5Command.RunSeed(Wp5Command.Get("wilderness"), "reference", "wilderness", Seed, 1, new Dictionary<string, string>());
            Assert.AreNotEqual("ERROR", r.Verdict, string.Join("; ", r.Lines ?? new List<string>()));
            Assert.AreEqual(2, r.Runs.Count, "main and control");
            var main = r.Runs.First(x => !x.ForageOnly); Assert.IsTrue(r.Runs.Any(x => x.ForageOnly), "the control is arm F");
            Assert.AreEqual(16, main.Arm.PeopleStart);
            Assert.AreEqual(1, main.Daily.Count);
            TestContext.WriteLine(r.Verdict + ": " + string.Join(" | ", r.Lines));
        }

        [Test]
        public void Table_IsDeterministic()
        {
            var a = CommunityCommand.RunCommunity(new List<int> { 3 }, new List<long> { Seed }, 1, false, new Dictionary<string, string>());
            var b = CommunityCommand.RunCommunity(new List<int> { 3 }, new List<long> { Seed }, 1, false, new Dictionary<string, string>());
            Assert.AreEqual(CommunityCommand.Text(a), CommunityCommand.Text(b));
            Assert.AreEqual(JsonConvert.SerializeObject(a), JsonConvert.SerializeObject(b));
            TestContext.WriteLine(CommunityCommand.Text(a));
        }
    }
}
