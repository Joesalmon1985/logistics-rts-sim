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
