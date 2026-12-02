using God.Train.Heuristic;
using NUnit.Framework;

namespace God.Runner.Tests
{
    /// <summary>D25 WP3 / D24: the time-budget observer is runner-side and read-only; every living person-tick lands in exactly one category.</summary>
    [Parallelizable(ParallelScope.None)]
    public class D25TimeBudgetTests
    {
        [Test]
        public void D25_TimeBudget_CategoriesSumToLivingTicksPerPersonDay()
        {
            var r = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 1, Days = 3, TimeBudget = true });
            var f = r.Family;
            Assert.IsTrue(f.ContainsKey("d24_living_ticks"));
            long sum = 0; foreach (var n in TimeBudgetObserver.Names) sum += f["d24_" + n + "_ticks"];
            Assert.That(sum, Is.EqualTo(f["d24_living_ticks"]), "grand total");
            Assert.That(f["d24_living_ticks"], Is.GreaterThan(0));
            Assert.That(f["d24_person_days"], Is.GreaterThan(0));
            Assert.That(f["d24_day_sum_violations"], Is.EqualTo(0), "per person and day, the categories sum to the ticks lived (at most a day)");
            Assert.That(f["d24_sleep_ticks"], Is.GreaterThan(0));
        }

        [Test]
        public void D25_TimeBudget_ObserveWithoutChangingTheRun()
        {
            var plain = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 1, Days = 3 });
            var obs = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 1, Days = 3, TimeBudget = true });
            Assert.That(obs.Hash, Is.EqualTo(plain.Hash), "the hash with the observer equals the hash without it");
            var two = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 2, TimeBudget = true });
            Assert.That(two.Hash, Is.EqualTo(God.Runner.Tests.D18Tests.PinnedDefault2dValue), "the pinned default holds with the observer attached");
        }
    }
}
