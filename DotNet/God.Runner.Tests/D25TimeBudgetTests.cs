using System.Linq;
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

        [Test]
        public void D25_TimeBudget_NeedsTableHasTwelveChannelsEachWithBasicReliefOrFlag()
        {
            var rows = NeedsTable.Build(out int tpd, out double sf, out double sfh);
            Assert.That(rows.Count, Is.EqualTo(12));
            Assert.That(tpd, Is.GreaterThan(0));
            Assert.That(sf, Is.InRange(0.05, 0.6)); Assert.That(sfh, Is.LessThan(sf));
            foreach (var r in rows) Assert.That(r.Best != null || !string.IsNullOrEmpty(r.Flag), r.Channel + " has a basic relief or is flagged");
            Assert.That(rows.Single(r => r.Channel == "Thirst").Best, Is.Not.Null);
            Assert.That(rows.Single(r => r.Channel == "Energy").Best.Owner, Does.Contain("SLEEP"));
            NeedsTable.PhysicalByCategory(rows, out double total);
            Assert.That(total, Is.GreaterThan(0).And.LessThan(tpd));
            var again = NeedsTable.Build(out _, out _, out _);
            Assert.That(NeedsTable.Markdown(again, tpd, sf, sfh), Is.EqualTo(NeedsTable.Markdown(rows, tpd, sf, sfh)), "deterministic");
        }
    }
}
