using System;
using System.Collections.Generic;
using System.Linq;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using God.Train.Competence;
using God.Train.Heuristic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace God.Runner.Tests
{
    /// <summary>
    /// D30 WP3 (competence benchmarks, individual tier): the harness, not the brain. The one-tribe harness fix (a setup removal at tick 0
    /// passes the invariants; a later death with no cause still fails), the competence worlds (one adult, the chain's stations, the
    /// derived stock, nothing else given), the mechanical fixtures (the physics allows every chain), the determinism of the table and the
    /// read-only observer (no state hash moves). The autonomous results are measurements and are never asserted here.
    /// </summary>
    [TestFixture]
    public class CompetenceTests
    {
        const long Seed = 900001;

        [Test]
        public void OneTribe_World_PassesTheInvariants_ALaterCauselessDeathStillFails()
        {
            var spec = RunSetup.FromArgs(new Dictionary<string, string>(), Seed, "heuristic", 2); // --tribes 1 (the default): faction 1 removed at tick 0
            var sim = RunSetup.Build(spec);
            var s = sim.State;
            Assert.Greater(s.Population.Npcs.Count(n => Bodies.IsPerson(n) && !n.Alive && n.DeathCause == DeathCause.None && n.DiedTick == 0), 0, "the harness removed the second faction at tick 0");
            Assert.IsEmpty(SimInvariants.Check(s), "tick 0");
            for (int t = 0; t < s.Setup.TicksPerDay; t++) sim.Step(1);
            Assert.IsEmpty(SimInvariants.Check(s), "day 1 (failed before D30: 'dead npc N has no cause')");
            var victim = s.Population.Npcs.First(n => Bodies.IsLivingPerson(n));
            PopulationModule.Kill(s, new EventBuffer(), victim, DeathCause.None);
            CollectionAssert.Contains(SimInvariants.Check(s), "dead npc " + victim.Id + " has no cause", "a death after tick 0 still needs a cause");
        }

        [Test]
        public void Chains_AreDefinedByCatalogueRows()
        {
            foreach (var c in CompetenceChains.All())
            {
                Assert.Greater(c.Links.Count, 0, c.Key);
                foreach (var k in c.Links.Where(k => k.Kind == LinkKind.Recipe || k.Kind == LinkKind.Plant || k.Kind == LinkKind.Tend || k.Kind == LinkKind.Harvest))
                    foreach (var id in k.Recipes) Assert.IsNotNull(CompetenceChains.Recipe(id), c.Key + ": recipe " + id + " is a catalogue row");
                foreach (var k in c.Links.Where(k => k.Kind == LinkKind.Collect)) Assert.AreNotEqual(0, CompetenceChains.CollectorDesign(k.Ware), c.Key + ": a collector of " + k.Ware);
                Assert.IsFalse(CompetenceChains.Stock(c).Any(x => x.ware == Ware.Water), c.Key + ": water is never stocked (it travels only in a vessel)");
            }
            var agri = CompetenceChains.Get("agriculture");
            CollectionAssert.AreEquivalent(new[] { ScenarioIds.Farm, ScenarioIds.StoneWorkshop, ScenarioIds.Hearth, CompetenceChains.Well, ScenarioIds.Bakery }, CompetenceChains.Stations(agri));
            var st = CompetenceChains.Stock(agri).ToDictionary(x => x.ware, x => x.count);
            Assert.AreEqual(3, st[Ware.WheatSeed], "the crop's seed is stocked (3 batches)");
            Assert.AreEqual(6, st[Ware.Log], "the charcoal's logs");
            Assert.IsFalse(st.ContainsKey(Ware.Wheat) || st.ContainsKey(Ware.Flour) || st.ContainsKey(Ware.Charcoal), "what the chain makes is not stocked");
            Assert.AreEqual(3, CompetenceChains.Stock(CompetenceChains.Get("textiles")).Single(x => x.ware == Ware.Sheep).count, "a recipe that returns its input (sheep to wool) still needs it stocked");
        }

        [Test]
        public void World_OneAdult_TheChainsStations_TheDerivedStock()
        {
            foreach (var c in CompetenceChains.All())
            {
                var w = CompetenceWorld.Build(c, Seed, 2);
                var s = w.Sim.State;
                var living = s.Population.Npcs.Where(Bodies.IsLivingPerson).Where(n => n.Id != w.Second).ToList();
                Assert.AreEqual(1, living.Count, c.Key + ": one person (besides a threat world's declared second adult)");
                Assert.AreEqual(c.Threat, w.Second != 0, c.Key + ": a second adult only in a threat world");
                Assert.AreEqual(w.Person, living[0].Id);
                Assert.AreEqual(LifeStage.Adult, living[0].Stage, c.Key);
                Assert.IsEmpty(w.Missing, c.Key + ": the world holds the chain (world seed " + w.WorldSeed + ")");
                CollectionAssert.AreEquivalent(CompetenceChains.Stations(c), w.Stations.Select(x => x.design), c.Key + ": every station, once");
                foreach (var x in w.Stations)
                {
                    var b = Buildings.ById(s.Unification, x.id);
                    Assert.IsNotNull(b, c.Key + " " + CatId.Code(x.design));
                    Assert.AreEqual(x.design, b.Cat);
                }
                var hall = Buildings.ById(s.Unification, w.HallId);
                var bin = Goods.BinById(s.Population, hall.Storage);
                foreach (var (ware, count) in CompetenceChains.Stock(c))
                    Assert.GreaterOrEqual(bin.Lots.Where(l => l.Ware == ware).Sum(l => l.Count), count, c.Key + ": " + ware + " in the hall store");
                foreach (var (ware, count) in c.Carry)
                    Assert.GreaterOrEqual(living[0].Carry.Where(l => !l.Empty && l.Ware == ware).Sum(l => l.Count), count, c.Key + ": " + ware + " carried");
                Assert.IsEmpty(SimInvariants.Check(s), c.Key + ": invariants at tick 0");
            }
        }

        [Test]
        public void Mechanical_EveryChain_ThePhysicsAllowsIt()
        {
            // scripted fixtures (brain off, the twelve controls): a mechanical fact about the world, not autonomous behaviour
            var bad = new List<string>();
            foreach (var c in CompetenceChains.All())
            {
                var r = ChainScript.Run(c, Seed, new Dictionary<string, string>());
                TestContext.WriteLine(c.Key + ": " + (r.Pass ? "PASS" : "FAIL " + r.FirstMissing + " " + string.Join(" | ", r.Script)));
                if (!r.Pass) bad.Add(c.Key + ": " + r.FirstMissing + " " + string.Join(" | ", r.Script));
            }
            Assert.IsEmpty(bad);
        }

        [Test]
        public void Table_IsDeterministic()
        {
            var pass = new Dictionary<string, string>();
            var a = CompetenceCommand.Run(CompetenceChains.All(), Seed, 0, "both", false, pass);
            var b = CompetenceCommand.Run(CompetenceChains.All(), Seed, 0, "both", false, pass);
            Assert.AreEqual(CompetenceCommand.Text(a), CompetenceCommand.Text(b), "the same seed gives the same table");
            Assert.AreEqual(JsonConvert.SerializeObject(a), JsonConvert.SerializeObject(b), "and the same JSON (state hashes included)");
            TestContext.WriteLine(CompetenceCommand.Text(a));
        }

        [Test]
        public void Observer_AndProbe_DoNotChangeTheStateHash()
        {
            foreach (var key in new[] { "agriculture", "cook-fish", "construction" })
            {
                var c = CompetenceChains.Get(key);
                var observed = CompetenceCommand.Autonomous(c, Seed, 3, new Dictionary<string, string>(), full: true, probe: true, observe: true);
                var bare = CompetenceCommand.Autonomous(c, Seed, 3, new Dictionary<string, string>(), full: true, probe: false, observe: false);
                Assert.AreEqual(bare.Ticks, observed.Ticks, key);
                Assert.AreEqual(bare.StateHash, observed.StateHash, key + ": the observer and the planner probe are read-only");
            }
        }

        /// <summary>D30 WP6: one station family per building with recipes, every recipe of it a link (crop recipes planted and harvested);
        /// each family's links are independent (one failing link does not hide the others).</summary>
        [Test]
        public void StationFamilies_OnePerStation_EveryRecipeALink()
        {
            var fam = CompetenceChains.Families();
            var withRecipes = God.Sim.Unified.Catalogue.Buildings.Where(b => b.Recipes.Count > 0).Select(b => "station:" + CatId.Code(b.CatId)).ToList();
            CollectionAssert.AreEquivalent(withRecipes, fam.Select(c => c.Key));
            foreach (var c in fam)
            {
                Assert.IsTrue(c.Independent, c.Key);
                var b = God.Sim.Unified.Catalogue.Buildings.First(x => "station:" + CatId.Code(x.CatId) == c.Key);
                var linked = new HashSet<int>(c.Links.Where(k => k.Recipes != null).SelectMany(k => k.Recipes.Select(x => (int)x)));
                foreach (var r in b.Recipes) Assert.IsTrue(linked.Contains(r.Id), c.Key + ": recipe " + r.Id + " is a link");
                Assert.AreEqual(c.Key, CompetenceChains.Get(c.Key).Key, "a family is found by its key");
            }
        }

        /// <summary>D30 WP6: the audit with no run results reads "not measured" in the three run columns, never yes; it is deterministic;
        /// evidence of a fixture names the fixture and moves only the mechanical column.</summary>
        [Test]
        public void CatalogueAudit_NotMeasuredWithoutEvidence_EachColumnItsOwnSource()
        {
            var cat = CatalogueAudit.CatalogueJson();
            var worlds = new List<string> { "one" };
            var a = CatalogueAudit.Build(cat, new CatalogueAudit.Inputs(), worlds, Seed);
            var b = CatalogueAudit.Build(cat, new CatalogueAudit.Inputs(), worlds, Seed);
            Assert.AreEqual(a.ToString(), b.ToString(), "deterministic");
            Assert.AreEqual(cat["objects"].Count(), a["objects"].Count());
            Assert.AreEqual(cat["buildings"].Count(), a["buildings"].Count());
            Assert.Greater(a["recipes"].Count(), 100);
            foreach (var kind in new[] { "objects", "buildings", "recipes" })
                foreach (var row in a[kind])
                    foreach (var col in new[] { "mechanical", "autonomous", "integrated" })
                        CollectionAssert.Contains(new[] { CatalogueAudit.NotMeasured, "n/a" }, row[col]["value"].ToString(), kind + " " + row["id"] + " " + col);
            var bread = a["objects"].First(r => r["name"].ToString() == "Bread");
            Assert.AreEqual(CatalogueAudit.Yes, bread["defined"]["value"].ToString());

            var ev = new Evidence(); ev.Made.Add("Bread"); ev.Recipes.Add(1029);
            var inp = new CatalogueAudit.Inputs(); inp.Mech.Add(("bread-fixture seed 1", ev));
            var c = CatalogueAudit.Build(cat, inp, worlds, Seed);
            var bread2 = c["objects"].First(r => r["name"].ToString() == "Bread");
            Assert.AreEqual(CatalogueAudit.Yes, bread2["mechanical"]["value"].ToString());
            StringAssert.Contains("bread-fixture", bread2["mechanical"]["evidence"].ToString());
            foreach (var col in new[] { "defined", "reachable", "planner" }) Assert.AreEqual(bread[col].ToString(), bread2[col].ToString(), col + " does not read the fixture");
            Assert.AreEqual(CatalogueAudit.NotMeasured, bread2["autonomous"]["value"].ToString());
            Assert.AreEqual(CatalogueAudit.Yes, c["recipes"].First(r => r["id"].ToString() == "1029")["mechanical"]["value"].ToString());
            StringAssert.Contains("Outstanding rows per column", CatalogueAudit.Markdown(c));
        }

        /// <summary>D30 catalogue A and B in the audit: every named fixture exists as a test; a batch function makes its rows mechanically
        /// yes (naming the fixture) and nothing else; a row whose only function is a batch function reads planner no with its need, other
        /// rows keep their planner value; each function's planner, autonomous and integrated cells read no; alias rows are labelled and
        /// counted apart, never as rows; every owner decision is listed; the living fish is reachable through its capture row.</summary>
        [Test]
        public void CatalogueAudit_BatchFunctions_FixturesNamed_PlannerNo_AliasesCountedApart()
        {
            CollectionAssert.IsEmpty(CatalogueAudit.MissingFixtures(), "every named fixture is a test method");
            var cat = CatalogueAudit.CatalogueJson();
            var worlds = new List<string> { "one" };
            var a = CatalogueAudit.Build(cat, new CatalogueAudit.Inputs(), worlds, Seed);
            var inp = new CatalogueAudit.Inputs(); inp.Named.AddRange(CatalogueAudit.BatchFunctions);
            var b = CatalogueAudit.Build(cat, inp, worlds, Seed);
            JToken Row(JObject d, string kind, string id) => d[kind].First(r => r["id"].ToString() == id);

            var bow = Row(b, "objects", "OBJ-078");
            Assert.AreEqual(CatalogueAudit.Yes, bow["mechanical"]["value"].ToString());
            StringAssert.Contains("D30CatalogueATests.Fixture_Bow_", bow["mechanical"]["evidence"].ToString());
            Assert.AreEqual(CatalogueAudit.No, bow["planner"]["value"].ToString());
            StringAssert.Contains("planner need", bow["planner"]["evidence"].ToString());
            foreach (var col in new[] { "defined", "reachable", "autonomous", "integrated" }) Assert.AreEqual(Row(a, "objects", "OBJ-078")[col].ToString(), bow[col].ToString(), col);
            Assert.AreEqual(CatalogueAudit.Yes, Row(b, "buildings", "BLD-015")["mechanical"]["value"].ToString());
            Assert.AreEqual(CatalogueAudit.Yes, Row(b, "recipes", "1139")["mechanical"]["value"].ToString());
            Assert.AreEqual(Row(a, "objects", "OBJ-042")["planner"]["value"].ToString(), Row(b, "objects", "OBJ-042")["planner"]["value"].ToString(), "a row with other functions keeps its planner value");
            StringAssert.Contains("is not planned", Row(b, "objects", "OBJ-042")["planner"]["evidence"].ToString());
            StringAssert.StartsWith("world one: captured alive", Row(b, "objects", "OBJ-087")["reachable"]["evidence"].ToString());

            var fns = (JArray)b["batch_functions"];
            Assert.AreEqual(CatalogueAudit.BatchFunctions.Length, fns.Count);
            Assert.AreEqual(0, ((JArray)a["batch_functions"]).Count, "no named fixtures, no functions");
            foreach (var f in fns)
            {
                Assert.AreEqual(CatalogueAudit.Yes, f["mechanical"]["value"].ToString(), f["function"].ToString());
                foreach (var col in new[] { "planner", "autonomous", "integrated" }) Assert.AreEqual(CatalogueAudit.No, f[col]["value"].ToString(), f["function"] + " " + col);
            }

            int aliases = cat["objects"].Concat(cat["buildings"]).Count(r => r["aliasOf"] != null);
            Assert.Greater(aliases, 0);
            Assert.AreEqual(aliases, b["objects"].Concat(b["buildings"]).Count(r => r["alias_of"] != null));
            var counts = (JObject)b["counts"];
            int Sum(string prefix) => counts.Properties().Where(p => p.Name.StartsWith(prefix, StringComparison.Ordinal)).Sum(p => p.Value.Value<int>());
            Assert.AreEqual(cat["buildings"].Count(r => r["aliasOf"] == null), Sum("buildings.defined."), "alias rows are not counted as buildings");
            Assert.AreEqual(cat["objects"].Count(r => r["aliasOf"] == null), Sum("objects.defined."), "alias rows are not counted as objects");
            Assert.AreEqual(aliases, Sum("aliases.defined."));
            StringAssert.Contains(God.Sim.Unified.Catalogue.Objects.Count + " objects, " + God.Sim.Unified.Catalogue.Buildings.Count + " buildings, " + God.Sim.Unified.Catalogue.Recipes.Count + " recipes", b["catalogue_size"].ToString());

            Assert.AreEqual(11, ((JArray)b["owner_decisions"]).Count);
            var md = CatalogueAudit.Markdown(b);
            foreach (var (dec, _, _) in CatalogueAudit.OwnerDecisions) StringAssert.Contains("| " + dec + " |", md);
            StringAssert.Contains("[owner decision: Gamekeeper's Hut]", md);
            StringAssert.Contains("[alias of BLD-017]", md);
            StringAssert.Contains("Catalogue A and B functions", md);
        }

        /// <summary>D30 WP6 lead rulings: (1) the END use is in the world (an iron bar can become a tool: the smithy stands); (2) the
        /// weapon's threat world keeps a second adult whose setup strike is accepted, and the person then remembers a blow (its
        /// struck-by memory); the lone weapon world has no purpose; (3) alternatives are declared from catalogue data at the same station
        /// (jug or infusion pot, beer or strong beer), never for a chain whose product has no alternative.</summary>
        [Test]
        public void LeadRulings_EndUseInTheWorld_ThreatWorld_DeclaredAlternatives()
        {
            var met = CompetenceChains.Get("metallurgy");
            var w = CompetenceWorld.Build(met, Seed, 2);
            CollectionAssert.Contains(w.Purposes.Select(x => x.design), CompetenceChains.Smithy, "metallurgy: a smithy where the bar becomes a tool");
            foreach (var x in w.Purposes) Assert.IsNotNull(Buildings.ById(w.Sim.State.Unification, x.id));
            Assert.IsEmpty(SimInvariants.Check(w.Sim.State));

            Assert.IsTrue(CompetenceChains.Get("weapon").NoPurpose);
            var tw = CompetenceWorld.Build(CompetenceChains.Get("weapon-threat"), Seed, 2);
            Assert.AreNotEqual(0, tw.Second, "a second adult");
            Assert.AreEqual("Accepted", tw.Strike);
            var s = tw.Sim.State;
            Assert.AreEqual(2, s.Population.Npcs.Count(Bodies.IsLivingPerson));
            for (int t = 0; t < 30; t++) tw.Sim.Step(1);
            Assert.AreEqual(tw.Second, s.Unification.PersonOf(tw.Person).StruckBy, "the person was struck by the second adult");

            var pot = CompetenceChains.Get("pottery").Links.Single(k => k.Recipes.Contains((ushort)1137));
            CollectionAssert.Contains(pot.Alternatives, (ushort)1100);
            CollectionAssert.Contains(CompetenceChains.Get("beer").AltProducts, Ware.StrongBeer);
            Assert.IsEmpty(CompetenceChains.Get("agriculture").AltProducts);
            Assert.IsEmpty(CompetenceChains.Get("water").AltProducts);
        }

        static class ScenarioIds
        {
            public static readonly ushort Farm = CatId.Building(33), StoneWorkshop = CatId.Building(57), Hearth = CatId.Building(54), Bakery = CatId.Building(11);
        }
    }
}
