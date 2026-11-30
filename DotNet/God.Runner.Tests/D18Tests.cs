using System.Collections.Generic;
using System.Linq;
using God.Sim;
using God.Sim.Comms;
using God.Sim.Population;
using God.Sim.Social;
using God.Sim.Unified;
using God.Train.Heuristic;
using NUnit.Framework;

namespace God.Runner.Tests
{
    /// <summary>D18.4 / D18.6: runner experiment options (defaults byte-identical) and the acquisition observer. Runner-side only.</summary>
    [Parallelizable(ParallelScope.None)]
    public class D18Tests
    {
        /// <summary>The default run (6 tribes of 12, mask 0xFFF, 2 days, seed 900001) as built before the D18 options and counters (5b4659e).</summary>
        const ulong PinnedDefault2d = PinnedDefault2dValue;
        public const ulong PinnedDefault2dValue = 0x6e77f230fca02912UL;

        [Test]
        public void D18_DefaultSpec_ReproducesThePinnedHash()
        {
            var a = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 2 });
            Assert.That(a.Hash, Is.EqualTo(PinnedDefault2d), "the default run, with the D18 counters observing it, is the run before D18");
            var o = HeuristicRun.D18Options(new Dictionary<string, string>());
            Assert.IsTrue(o.D18Default, "no option given: every D18 option at its default");
            var b = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 2, ForagePlaces = o.ForagePlaces, GearEvery = o.GearEvery, GearWares = o.GearWares, KnowEvery = o.KnowEvery, KnowWhat = o.KnowWhat, Personality = o.Personality });
            Assert.That(b.Hash, Is.EqualTo(PinnedDefault2d), "the parsed default options");
        }

        [Test]
        public void D18_Options_ChangeTheRunAndTreatTheNamedFounders()
        {
            var gear = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 1, GearEvery = 6 });
            Assert.That(gear.Hash, Is.Not.EqualTo(HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 1 }).Hash));
            Assert.IsTrue(gear.Founders.All(f => (bool)f["gear"] == ((int)f["id"] % 6 == 0)));
            Assert.Greater(gear.Founders.Count(f => (bool)f["gear"]), 0);
            var know = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 1, KnowEvery = 3 });
            var adults = know.Founders.Where(f => (bool)f["adult"]).ToList();
            Assert.IsTrue(adults.All(f => (bool)f["knows_recipes"] == ((int)f["id"] % 3 == 0)));
            Assert.IsTrue(adults.All(f => (bool)f["knows_designs"]), "know-what recipes: designs stay known");
            var p = new PersonalityOptions(); Assert.IsTrue(p.SetOffset("aggression", 300)); Assert.IsFalse(p.SetOffset("greed", 1));
            var hp = new HeuristicPersonality { Aggression = 900, RiskAversion = 200 }; p.Apply(ref hp);
            Assert.AreEqual(1000, hp.Aggression); Assert.AreEqual(200, hp.RiskAversion);
            Assert.Throws<System.NotSupportedException>(() => HeuristicRun.Run(new HRunSpec { Seed = 900001, Days = 1, ForageStock = 10 }), "finite forage is refused until it is built");
        }
    }
}
