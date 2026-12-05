using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using God.Catalogue;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Unified;
using NUnit.Framework;
using Cat = God.Sim.Unified.Catalogue;
using TargetKind = God.Sim.Unified.TargetKind;

namespace God.Runner.Tests
{
    /// <summary>
    /// UN3a acceptance tests T1-T13 (spec section 13). Behavioural: the importer, generator and audits are run, their output is parsed and
    /// compared with the committed files, and seeded violations must fail. The generated tables are checked through the UN0 facade.
    /// </summary>
    [TestFixture]
    public class Catalogue_Tests
    {
        static Paths P => Paths.Find(TestContext.CurrentContext.TestDirectory);

        static CatalogueDoc Doc() => P.Load();

        /// <summary>
        /// D30 WP6: every retired row (an alias, a duplicate, a level folded into its design) names the one row that survives it; the
        /// validator refuses an active alias, an alias of an alias and a retired row without a survivor, and counts aliases nowhere.
        /// </summary>
        [Test]
        public void Catalogue_Aliases_NameTheirSurvivingRow()
        {
            var d = Doc();
            var expect = new Dictionary<string, string>
            {
                ["OBJ-120"] = "OBJ-116", ["BLD-026"] = "BLD-017", ["BLD-027"] = "BLD-022", ["BLD-028"] = "BLD-018", ["BLD-029"] = "BLD-022", ["BLD-030"] = "BLD-017",
                ["BLD-039"] = "BLD-034", ["BLD-044"] = "BLD-040", ["BLD-045"] = "BLD-041", ["BLD-046"] = "BLD-043", ["BLD-047"] = "BLD-040", ["BLD-048"] = "BLD-041",
                ["BLD-049"] = "BLD-043", ["BLD-062"] = "BLD-001",
            };
            var aliases = d.Objects.Cast<RowBase>().Concat(d.Buildings).Where(r => r.AliasOf != null).ToDictionary(r => r.Id, r => r.AliasOf);
            CollectionAssert.AreEquivalent(expect, aliases);
            Assert.AreEqual(d.Objects.Count + d.Buildings.Count - expect.Count, Audits.Distinct(d).Count(), "aliases are not rows of their own");
            Assert.IsEmpty(Audits.Counts(d));
            var active = Store.Clone(d); active.Objects.First(o => o.Id == "OBJ-120").Status = "implemented";
            Assert.IsTrue(Audits.Counts(active).Any(x => x.Contains("OBJ-120")), "an active alias is refused");
            var chain = Store.Clone(d); chain.Buildings.First(b => b.Id == "BLD-047").AliasOf = "BLD-044";
            Assert.IsTrue(Audits.Counts(chain).Any(x => x.Contains("BLD-047")), "an alias of an alias is refused");
            var orphan = Store.Clone(d); orphan.Buildings.First(b => b.Id == "BLD-062").AliasOf = null;
            Assert.IsTrue(Audits.Counts(orphan).Any(x => x.Contains("BLD-062")), "a retired row without its survivor is refused");
            StringAssert.Contains("| BLD-062 | Settlement | BLD-001 Communal hall |", File.ReadAllText(Path.Combine(P.Root, "docs/unification/catalogue/CATALOG1_REPORT.md")));
        }

        // ---------- T1 ----------
        [Test]
        public void Catalogue_WorkbookShaPinned()
        {
            var p = P;
            Assert.AreEqual("f764df01de6b98aa5cc61e612b300446cf87366bda971804428544d9455405a0", Workbook.Sha(p.Workbook));
            Assert.AreEqual(Workbook.PinnedSha256, Doc().WorkbookSha256);
            Assert.AreEqual(Workbook.PinnedSha256, Cat.WorkbookSha, "the generated tables record the workbook hash they come from");

            // a changed workbook fails and says the manifest must be re-reviewed
            string tmp = Path.Combine(Path.GetTempPath(), "un3a_" + Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                var bytes = File.ReadAllBytes(p.Workbook).ToList(); bytes.Add(0);
                File.WriteAllBytes(tmp, bytes.ToArray());
                var ex = Assert.Throws<InvalidOperationException>(() => Importer.Import(tmp, p.Manifest, p.WaresCs));
                StringAssert.Contains("re-reviewed", ex.Message);
            }
            finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }

        // ---------- T2 ----------
        [Test]
        public void Catalogue_RowCounts()
        {
            var p = P; var d = Doc();
            Assert.AreEqual(12, d.Controls.Count); Assert.AreEqual(12, d.Needs.Count);
            // D30 WP1: the workbook rows stay exactly 138 objects and 65 buildings; supplement rows (workbook row 0) follow them
            var wbObjects = d.Objects.Where(o => !Audits.Supplement(o)).ToList(); var wbBuildings = d.Buildings.Where(b => !Audits.Supplement(b)).ToList();
            Assert.AreEqual(138, wbObjects.Count); Assert.AreEqual(65, wbBuildings.Count);
            CollectionAssert.AreEqual(new[] { "OBJ-139" }, d.Objects.Where(o => Audits.Supplement(o)).Select(o => o.Id).ToArray(), "the supplement objects (D30 WP1: the arrow)");
            Assert.AreEqual(0, d.Buildings.Count(b => Audits.Supplement(b)), "no supplement buildings");
            Assert.AreEqual(29, wbObjects.Count(o => o.Stage == "UA-initial")); Assert.AreEqual(54, wbObjects.Count(o => o.Stage == "UB")); Assert.AreEqual(55, wbObjects.Count(o => o.Stage == "Later"));
            Assert.AreEqual(11, wbBuildings.Count(o => o.Stage == "UA-initial")); Assert.AreEqual(13, wbBuildings.Count(o => o.Stage == "UB")); Assert.AreEqual(41, wbBuildings.Count(o => o.Stage == "Later"));
            Assert.IsEmpty(Audits.Counts(d));
            // a supplement row between workbook rows, or one without 'supplement' in its reason, is caught
            var misplaced = Store.Clone(d); var sup = misplaced.Objects[138]; misplaced.Objects.RemoveAt(138); misplaced.Objects.Insert(5, sup);
            Assert.IsNotEmpty(Audits.Counts(misplaced));
            var unnamed = Store.Clone(d); unnamed.Objects[138].Reason = "no reason given";
            Assert.IsNotEmpty(Audits.Counts(unnamed));
            foreach (var r in Audits.AllRows(d))
            {
                Assert.IsNotEmpty(r.Id); if (Audits.Supplement(r)) Assert.AreEqual(0, r.WorkbookRow, r.Id); else Assert.Greater(r.WorkbookRow, 0, r.Id);
                Assert.IsNotEmpty(r.Stage, r.Id); Assert.IsNotEmpty(r.Status, r.Id); Assert.IsNotEmpty(r.Reason, r.Id);
                Assert.AreEqual(d.WorkbookSha256, r.WorkbookSha256, r.Id);
            }
            foreach (var r in d.Objects.Cast<RowBase>().Concat(d.Buildings)) Assert.Greater(r.CatId, 1000, r.Id);

            // the workbook itself (read independently of catalogue.json) has the expected row counts
            var wb = Workbook.Read(p.Workbook);
            Assert.AreEqual(138, wb.Sheets["Objects"].Count(kv => kv.Key >= 5 && kv.Key <= 142 && kv.Value.ContainsKey("A")));
            Assert.AreEqual(65, wb.Sheets["Buildings"].Count(kv => kv.Key >= 5 && kv.Key <= 69 && kv.Value.ContainsKey("A")));
            Assert.AreEqual(12, wb.Sheets["NPC Actions"].Count(kv => kv.Key >= 5 && kv.Key <= 16 && kv.Value.ContainsKey("A")));
            Assert.AreEqual(12, wb.Sheets["NPC Actions"].Count(kv => kv.Key >= 21 && kv.Key <= 32 && kv.Value.ContainsKey("A")));
        }

        // ---------- T3 ----------
        [Test]
        public void Catalogue_ManifestMatchesSource()
        {
            var p = P; var d = Doc();
            Assert.IsEmpty(Audits.ManifestJoin(d, p.Manifest));
            var om = Manifest.Parse(p.Manifest, "OBJ"); var bm = Manifest.Parse(p.Manifest, "BLD");
            Assert.AreEqual(138, om.Count(m => m.WorkbookRow > 0)); Assert.AreEqual(65, bm.Count(m => m.WorkbookRow > 0)); // D30 WP1: the workbook rows
            Assert.AreEqual(d.Objects.Count, om.Count); Assert.AreEqual(d.Buildings.Count, bm.Count); // + the supplement rows (section 3.4)
            // the manifest's own status column equals the catalogue's
            foreach (var m in om.Concat(bm)) Assert.AreEqual(d.Objects.Cast<RowBase>().Concat(d.Buildings).First(r => r.Id == m.Id).Status, m.Cells[9], m.Id + " status column");
            // a seeded mismatch (a renamed row, a changed stage) is caught
            var bad = Store.Clone(d); bad.Objects[10].Name += "X"; bad.Buildings[3].Stage = "Later";
            Assert.AreEqual(2, Audits.ManifestJoin(bad, p.Manifest).Count);
        }

        // ---------- T4 ----------
        [Test]
        public void Catalogue_IdsImmutable()
        {
            var p = P; var d = Doc();
            var golden = Store.ReadLf(p.Golden).Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.Split('\t')).ToList();
            Assert.AreEqual(203, golden.Count);
            var wb = Workbook.Read(p.Workbook);
            for (int i = 0; i < 138; i++)
            {
                Assert.AreEqual("OBJ-" + (i + 1).ToString("D3"), golden[i][0]);
                Assert.AreEqual(wb.Cell("Objects", 5 + i, "A"), golden[i][2], "golden name equals workbook sheet order at row " + (5 + i));
                Assert.AreEqual(golden[i][2], d.Objects[i].Name); Assert.AreEqual(golden[i][0], d.Objects[i].Id); Assert.AreEqual(1001 + i, d.Objects[i].CatId);
            }
            for (int i = 0; i < 65; i++)
            {
                Assert.AreEqual("BLD-" + (i + 1).ToString("D3"), golden[138 + i][0]);
                Assert.AreEqual(wb.Cell("Buildings", 5 + i, "A"), golden[138 + i][2]);
                Assert.AreEqual(golden[138 + i][2], d.Buildings[i].Name); Assert.AreEqual(2001 + i, d.Buildings[i].CatId);
            }
            Assert.IsEmpty(Audits.Ids(d));

            // aliases resolve to exactly one id (the generated binary search agrees with the source)
            Assert.AreEqual(1093, Cat.ObjectIdOfName("bedding mat")); Assert.AreEqual(1093, Cat.ObjectIdOfName("sleeping mat"));
            Assert.AreEqual(1091, Cat.ObjectIdOfName("target ball")); Assert.AreEqual(1091, Cat.ObjectIdOfName("hoop"));
            Assert.AreEqual(1105, Cat.ObjectIdOfName("jump platform")); Assert.AreEqual(1126, Cat.ObjectIdOfName("cool storage"));
            Assert.AreEqual(1128, Cat.ObjectIdOfName("fire watch")); Assert.AreEqual(1085, Cat.ObjectIdOfName("painting board")); Assert.AreEqual(1099, Cat.ObjectIdOfName("sundial"));
            Assert.AreEqual(1112, Cat.ObjectIdOfName("water basin")); Assert.AreEqual(2056, Cat.BuildingIdOfName("pottery")); Assert.AreEqual(1064, Cat.ObjectIdOfName("pottery"));
            Assert.AreEqual(CatId.None, Cat.ObjectIdOfName("no such thing"));
            foreach (var r in d.Objects) { Assert.AreEqual(r.CatId, Cat.ObjectIdOfName(r.Name.ToLowerInvariant()), r.Id); foreach (var a in r.Aliases) Assert.AreEqual(r.CatId, Cat.ObjectIdOfName(a.ToLowerInvariant())); }
            foreach (var r in d.Buildings) Assert.AreEqual(r.CatId, Cat.BuildingIdOfName(r.Name.ToLowerInvariant()), r.Id);

            // every name the manifest's Carpenter row lists resolves to exactly one object (the G aliases)
            var produces = d.Buildings.First(b => b.Id == "BLD-055").Workbook["produces"].Split(';');
            foreach (var t in produces)
            {
                string name = Regex.Replace(t.Trim(), @"^\d+\s+", "").ToLowerInvariant();
                Assert.AreNotEqual(CatId.None, Cat.ObjectIdOfName(name), "carpenter product '" + name + "'");
            }

            // a duplicate or reused id, and an alias that resolves twice, fail
            var dup = Store.Clone(d); dup.Objects[5].Id = dup.Objects[4].Id; Assert.IsNotEmpty(Audits.Ids(dup));
            var al = Store.Clone(d); al.Objects[7].Aliases.Add("Coal"); Assert.IsNotEmpty(Audits.Ids(al));
        }

        // ---------- T5 ----------
        [Test]
        public void Catalogue_GeneratedMatchesSource()
        {
            var p = P; var d = Doc(); var wares = p.Wares();
            var a = Generator.Generate(d, wares); var b = Generator.Generate(Store.Clone(d), wares);
            Assert.AreEqual(5, a.Count);
            foreach (var kv in a)
            {
                Assert.AreEqual(kv.Value, b[kv.Key], kv.Key + " differs between two runs");
                Assert.AreEqual(Store.ReadLf(Path.Combine(p.Root, kv.Key)), kv.Value, kv.Key + " differs from the committed file: run `God.Catalogue generate`");
                Assert.IsFalse(kv.Value.Contains('\r'), kv.Key + " has CR");
                Assert.IsFalse(Regex.IsMatch(kv.Value, @"20\d\d-\d\d-\d\d"), kv.Key + " has a date");
                Assert.IsFalse(Regex.IsMatch(kv.Value, @"[0-9]\.[0-9]"), kv.Key + " has a culture-formatted decimal");
            }
            // on disk the generated files use LF (the directory's .gitattributes pins it)
            foreach (var kv in a) Assert.IsFalse(File.ReadAllText(Path.Combine(p.Root, kv.Key)).Contains('\r'), kv.Key + " on disk has CR");
            // the catalogue.json text round-trips byte for byte
            Assert.AreEqual(Store.ReadLf(p.Json), Store.ToText(d));
            // CatalogueHash is the SHA-256 of the canonical active rows
            string canon = Generator.CanonicalActiveJson(d);
            string hash = Workbook.Hex(SHA256.HashData(Encoding.UTF8.GetBytes(canon)));
            Assert.AreEqual(hash, Generator.CatalogueHash(d));
            Assert.AreEqual(hash, Cat.CatalogueHash, "the generated constant equals the hash of catalogue.json");
            Assert.AreEqual(64, hash.Length);
            // the hash covers content: changing a number changes it, changing a reason does not
            var c = Store.Clone(d); c.Buildings.First(x => x.Id == "BLD-010").Def.Levels[0].Labour = 301;
            Assert.AreNotEqual(hash, Generator.CatalogueHash(c));
            var r = Store.Clone(d); r.Buildings.First(x => x.Id == "BLD-010").Reason += " (reworded)";
            Assert.AreEqual(hash, Generator.CatalogueHash(r));
        }

        // ---------- T6 ----------
        [Test]
        public void Catalogue_UAClosure()
        {
            var d = Doc();
            Assert.IsEmpty(Audits.Closure(d));
            // an input from a Later row, an input that is no catalogue object, and an input whose row was moved out of UA all fail
            var a = Store.Clone(d); a.Buildings.First(b => b.Id == "BLD-055").Def.Recipes[0].Inputs[0].Ware = "Iron";
            Assert.IsNotEmpty(Audits.Closure(a));
            var b2 = Store.Clone(d); b2.Buildings.First(b => b.Id == "BLD-010").Def.Levels[0].Materials.Add(new WareQtyData { Ware = "Steel", Count = 1 });
            Assert.IsNotEmpty(Audits.Closure(b2));
            var c = Store.Clone(d); c.Objects.First(o => o.Id == "OBJ-016").Stage = "Later"; c.Objects.First(o => o.Id == "OBJ-016").Status = "deferred"; // E1: an implemented row closes whatever its stage
            StringAssert.Contains("OBJ-016", string.Join("\n", Audits.Closure(c)));
            // every material and input of the shipped rows is a UA object
            var uaWares = d.Objects.Where(o => o.Stage == "UA-initial" || o.Status == "implemented" || (o.Def != null && o.Def.EndowmentOnly)).Select(o => o.Def.Ware).ToHashSet(); // E1: activated rows close too
            foreach (var bld in d.Buildings.Where(x => x.Def != null))
            {
                foreach (var m in bld.Def.Levels.SelectMany(l => l.Materials)) Assert.Contains(m.Ware, uaWares.ToList(), bld.Id);
                foreach (var q in bld.Def.Recipes.SelectMany(r => r.Inputs)) Assert.Contains(q.Ware, uaWares.ToList(), bld.Id);
            }
        }

        // ---------- T7 ----------
        [Test]
        public void Catalogue_NoCycleWithoutBootstrap()
        {
            var d = Doc();
            var errors = Audits.Cycles(d, out var cycles);
            Assert.IsEmpty(errors); Assert.IsEmpty(cycles, "the UA recipes form no cycle");
            // a bootstrap cycle (Log <-> Plank, both producible from raws) is allowed; a cycle of unproducible wares is not
            var ok = Store.Clone(d);
            ok.Buildings.First(b => b.Id == "BLD-055").Def.Recipes.Add(new RecipeData { Id = 15001, Name = "Unplane", LabourTicks = 10, Inputs = { new WareQtyData { Ware = "Plank", Count = 1 } }, Outputs = { new WareQtyData { Ware = "Log", Count = 1 } } });
            Assert.IsEmpty(Audits.Cycles(ok, out var found)); Assert.AreEqual(1, found.Count);
            var bad = Store.Clone(d);
            var carp = bad.Buildings.First(b => b.Id == "BLD-055").Def;
            carp.Recipes.Add(new RecipeData { Id = 15002, Name = "A", LabourTicks = 10, Inputs = { new WareQtyData { Ware = "Iron", Count = 1 } }, Outputs = { new WareQtyData { Ware = "Steel", Count = 1 } } });
            carp.Recipes.Add(new RecipeData { Id = 15003, Name = "B", LabourTicks = 10, Inputs = { new WareQtyData { Ware = "Steel", Count = 1 } }, Outputs = { new WareQtyData { Ware = "Iron", Count = 1 } } });
            StringAssert.Contains("no bootstrap path", string.Join("\n", Audits.Cycles(bad, out _)));
            // mines and deposit goods are Later rows; P2-1 (D25.14): an active one has a deposit block (an active mine with its deposit),
            // a deferred one says why ("no bootstrap path" or "staged until" its consumer tier)
            var mines = d.Buildings.Where(b => b.Name.EndsWith("Mine")).ToList();
            Assert.AreEqual(12, mines.Count);
            foreach (var m in mines)
            {
                Assert.AreEqual("Later", m.Stage, m.Id);
                if (m.Status == "implemented") Assert.IsNotNull(m.Def.Deposit, m.Id);
                else if (m.Status == "rejected") Assert.IsTrue(m.Reason.Contains("level"), m.Id + ": D27 batch A, a deep mine is a level of its mine");
                else { Assert.AreEqual("deferred", m.Status); Assert.IsTrue(m.Reason.Contains("no bootstrap path") || m.Reason.Contains("staged until"), m.Id); }
            }
            CollectionAssert.AreEquivalent(new[] { "BLD-040", "BLD-041", "BLD-042", "BLD-043", "BLD-060", "BLD-065" }, mines.Where(m => m.Status == "implemented").Select(m => m.Id).ToArray(), "QW-A: coal and granite mines; QW-B: gold and iron mines; D27 batch A: copper and tin mines");
            CollectionAssert.AreEquivalent(new[] { "BLD-044", "BLD-045", "BLD-046", "BLD-047", "BLD-048", "BLD-049" }, mines.Where(m => m.Status == "rejected").Select(m => m.Id).ToArray(), "D27 batch A: deep and deeper mines are levels 2-3");
            var deposits = d.Objects.Where(o => o.Stage != "UA-initial" && o.Workbook["source"].Contains("deposit")).ToList();
            Assert.AreEqual(5, deposits.Count);
            foreach (var o in deposits) { Assert.AreEqual("Later", o.Stage); if (o.Status != "implemented") StringAssert.Contains("staged until", o.Reason, o.Id); }
            var seeded = Store.Clone(d); var cu = seeded.Buildings.First(b => b.Id == "BLD-060"); cu.Status = "deferred"; cu.Reason = "Later: someday"; // D27 batch A: every mine is active or a level; a deferred one must still say why
            Assert.IsNotEmpty(Audits.Cycles(seeded, out _));
            var noDeposit = Store.Clone(d); noDeposit.Buildings.First(b => b.Id == "BLD-040").Def.Deposit = null;
            Assert.IsNotEmpty(Audits.Cycles(noDeposit, out _), "an active mine without a deposit block");
        }

        // ---------- T8 ----------
        [Test]
        public void Catalogue_Reachability()
        {
            var d = Doc();
            var errors = Audits.Reachability(d, out var order);
            Assert.IsEmpty(errors);
            // the order lists every UA building (all levels) and every UA object with a producing step
            var text = string.Join("\n", order.Select(s => s.Text));
            foreach (var b in d.Buildings.Where(b => b.Stage == "UA-initial" && !b.Def.Founder))
                for (int l = 1; l <= b.Def.Levels.Count; l++) StringAssert.Contains("build " + b.Id + " ", text);
            // labour-only L1 shelters come first; the carpenter needs wood and stone, so it comes later
            int round(string needle) => order.First(s => s.Text.StartsWith(needle)).Round;
            Assert.AreEqual(1, round("build BLD-005 Woodcutter's shelter level 1"));
            Assert.Greater(round("build BLD-055"), round("collect Log at BLD-005"));
            Assert.Greater(round("craft Bed at BLD-055"), round("craft Bedding at BLD-055"));
            // the unresolved UB dependencies are reed and seeds (and deposits)
            var deps = string.Join("\n", Audits.UnresolvedDependencies(d));
            StringAssert.Contains("reed", deps); StringAssert.Contains("seed", deps); StringAssert.Contains("finite deposit", deps);
            // a recipe removed from the carpenter makes its product unreachable
            var bad = Store.Clone(d); foreach (var bb in bad.Buildings.Where(b => b.Def != null)) bb.Def.Recipes.RemoveAll(r => r.Name.StartsWith("Bedding")); // Phase 2: the carpenter's and the tannery's
            var err = Audits.Reachability(bad, out _);
            StringAssert.Contains("Bedding", string.Join("\n", err)); StringAssert.Contains("Bed", string.Join("\n", err));
        }

        // ---------- T9 ----------
        [Test]
        public void Catalogue_NoOwnershipWording()
        {
            var p = P; var d = Doc();
            Assert.IsEmpty(Audits.Wording(d));
            var active = Rows.ActiveObjects(d).Count() + Rows.ActiveBuildings(d).Count();
            Assert.AreEqual(187, active); // D30 catalogue A Job 3: + the market (BLD-036); D30 catalogue B: + ferry, ship, fish basin, living display fish, ferry yard, shipyard, port; D30 WP2: + rattle alarm (OBJ-096), fire warning station (OBJ-128); D30 WP1: + the supplement arrow (OBJ-139); D27 WP2 batch C: + training stone, barrier, sentry, tower, fortress, training camp, battle arena (citadel rejected as the fortress's level 2); D27 WP2 batch B: + cattle, water feature, potted plant, bathing pool, cattle farm, warehouse, barracks (unusual plant an alias, market blocked); D27 WP2 batch A: + 11 objects (copper ore, copper, tin ore, tin, bronze, six axes), copper and tin mines (BLD-026/030/044-049 rejected as levels); P2-3: + scythe, shovel, strong beer, snack, meal (BLD-027/028/029 rejected as station levels, staged before); P2-2: + fired pottery, brick, building block, infusion pot, wash basin, water jug, the pottery (BLD-056); QW-B/C: + 20 objects, 6 buildings; P2-4: + wood tongs, bread paddle, grinding stone; P2-1/QW-A: + coal, coal mine, granite mine; D23: + the road (BLD-063); S5: + the dwelling (BLD-008); E1 tier 1: + 8 objects, 4 buildings; Phase 2 T3: + 7 objects; T4: + 17 objects; T5: + 7 objects, 5 buildings
            // every UA row with fix codes has them applied, with a recorded correction each
            foreach (var r in d.Objects.Cast<RowBase>().Concat(d.Buildings).Where(r => r.Stage == "UA-initial"))
            {
                CollectionAssert.AreEqual(r.Fix, r.FixApplied, r.Id); Assert.AreEqual(r.Fix.Count, r.Corrections.Count, r.Id);
            }
            // the generated tables and the csv carry none of the terms either
            foreach (var kv in Generator.Generate(d, p.Wares()).Where(k => k.Key.EndsWith(".g.cs")))
                Assert.IsFalse(Audits.Banned.IsMatch(kv.Value), kv.Key + ": " + Audits.Banned.Match(kv.Value).Value);
            // the control row keeps the corrected wording (N1) and the superseded word only in the workbook cell
            var use = d.Controls.First(c => c.Name == "Use");
            CollectionAssert.AreEqual(new[] { "N1" }, use.FixApplied);
            Assert.IsFalse(Audits.Banned.IsMatch(use.Corrections[0]));
            StringAssert.Contains("rights", use.Workbook["requirements"]);
            // seeded violations fail: a wording term in a reason, a field text, an unapplied fix, a UA row left unresolved
            var a = Store.Clone(d); a.Objects.First(o => o.Id == "OBJ-092").Reason += " Only the owner may sleep in it.";
            StringAssert.Contains("owner", string.Join("\n", Audits.Wording(a)));
            var b = Store.Clone(d); b.Objects.First(o => o.Id == "OBJ-075").Def.Interactions[1].Name = "treat with consent";
            Assert.IsNotEmpty(Audits.Wording(b));
            var c2 = Store.Clone(d); c2.Buildings.First(x => x.Id == "BLD-001").FixApplied.Clear();
            Assert.IsNotEmpty(Audits.Wording(c2));
            var e = Store.Clone(d); e.Objects.First(o => o.Id == "OBJ-132").Status = "staged";
            Assert.IsNotEmpty(Audits.Wording(e));
            foreach (var w in new[] { "permission", "right", "recruit", "employ", "membership" })
            { var f = Store.Clone(d); f.Buildings.First(x => x.Id == "BLD-054").Reason += " " + w; Assert.IsNotEmpty(Audits.Wording(f), w); }
        }

        // ---------- T10 ----------
        [Test]
        public void Catalogue_DefsRoundTrip()
        {
            var p = P; var d = Doc(); var wares = p.Wares();
            Assert.IsEmpty(Audits.Effects(d, wares));
            Assert.AreEqual(137, Cat.Objects.Count); Assert.AreEqual(50, Cat.Buildings.Count); Assert.AreEqual(128, Cat.Recipes.Count); // D30 catalogue A Job 3: + the market (BLD-036), no recipe; D30 catalogue B: + 4 objects, 3 buildings, recipes 1073, 1074, 1086 (128 of the 128 recipe knowledge bits); D30 WP2: + rattle alarm, fire warning station and their carpenter recipes 1096, 1128; D30 WP1: + the arrow (OBJ-139) and its carpenter recipe 1139; D27 WP2 batch C: + training stone, 6 buildings, 1 recipe (training stone); D27 WP2 batch B: + 4 objects, 3 buildings, 5 recipes (breeding, cattle slaughter, water feature, potted plant, bathing pool); D27 WP2 batch A: + 11 objects, 2 mines, 9 recipes (copper, tin, bronze, six axes); P2-3: + 5 objects, + 7 recipes (scythe, shovel, strong beer, snack 2, meal 2), - the seed plot's hay recipe 1052; P2-2: + 6 objects, the pottery, 7 recipes (5 pottery, building block, lime kiln coal mortar 21017); QW-B/C: + 20 objects (ores, metals, iron tools, weapons, armour, cooking grate), 6 buildings (iron and gold mines, forge, smelting works, metal workshop, helm smithy), 20 recipes; P2-4: + wood tongs, bread paddle, grinding stone and their 3 recipes; P2-1/QW-A: + coal, + coal mine and granite mine, - the reed yard's hay recipe 1031; D23: + the road; Phase 2 T5: + 7 objects, 5 stations, 10 recipes; E1 tier 1: + 8 objects, 4 stations, 8 recipes; Phase 2 T3: + 7 objects (sleeping mat now implemented), 10 recipes; T1/T2: + 10 objects, 5 stations, 13 recipes; T4: + 17 objects, 17 recipes
            Assert.IsFalse(Cat.IsEmpty);
            for (int i = 1; i < Cat.Objects.Count; i++) Assert.Less(Cat.Objects[i - 1].CatId, Cat.Objects[i].CatId);
            for (int i = 1; i < Cat.Buildings.Count; i++) Assert.Less(Cat.Buildings[i - 1].CatId, Cat.Buildings[i].CatId);
            for (int i = 1; i < Cat.Recipes.Count; i++) Assert.Less(Cat.Recipes[i - 1].Id, Cat.Recipes[i].Id);
            var all = new List<(string who, InteractionDef row)>();
            foreach (var o in Cat.Objects)
            {
                Assert.AreSame(o, Cat.Object(o.CatId)); Assert.IsTrue(CatId.IsObject(o.CatId));
                Assert.AreEqual(Wares.IsUnique(o.Ware), o.Unique, CatId.Code(o.CatId));
                Assert.Greater(o.Weight, 0);
                foreach (var t in o.ToolMultiplier) { Assert.IsTrue(Enum.IsDefined(typeof(EffectKind), t.Effect)); Assert.That(t.Permille, Is.InRange(1, 1000)); }
                foreach (var r in o.Interactions) all.Add((CatId.Code(o.CatId), r));
            }
            foreach (var b in Cat.Buildings)
            {
                Assert.AreSame(b, Cat.Building(b.CatId)); Assert.IsTrue(CatId.IsBuilding(b.CatId));
                Assert.Greater(b.Levels.Count, 0); Assert.IsTrue(Enum.IsDefined(typeof(PlacementRule), b.Placement));
                foreach (var r in b.Interactions) all.Add((CatId.Code(b.CatId), r));
                foreach (var rec in b.Recipes) { Assert.AreEqual(b.CatId, rec.Station); Assert.IsTrue(Cat.Recipes.Contains(rec) || Cat.Recipes.Any(x => x.Id == rec.Id)); Assert.Greater(rec.LabourTicks, 0); }
            }
            Assert.IsNull(Cat.Object(1012 + 500)); Assert.IsNull(Cat.Building(2999));
            // every row: a valid target kind, source requirement, slot 0-3, effect kinds 1-21 only (Herd 21: P1 / R90.1), args within the int16 range
            int rows = 0;
            foreach (var (who, row) in all)
            {
                rows++;
                Assert.IsTrue(Enum.IsDefined(typeof(TargetKind), row.TargetKind) && row.TargetKind != TargetKind.None, who);
                Assert.IsTrue(Enum.IsDefined(typeof(SourceReq), row.Source), who);
                Assert.LessOrEqual(row.Slot, 3, who);
                Assert.Greater(row.Effects.Count, 0, who);
                foreach (var e in row.Effects)
                {
                    bool d30 = e.Kind == EffectKind.Transport || e.Kind == EffectKind.Capture; // D30 catalogue B: 40 and 41 (31-39 reserved)
                    Assert.IsTrue(Enum.IsDefined(typeof(EffectKind), e.Kind) && (e.Kind >= EffectKind.Forage && e.Kind <= EffectKind.Sound || d30), who + " " + e.Kind);
                    Assert.That((int)e.Kind, d30 ? Is.InRange(40, 41) : Is.InRange(1, 30)); // D30 catalogue B: + Transport 40, Capture 41 (31-39 reserved); D30 WP2: + Inscribe, ReadRecord, Sound; D30 WP1: + Shoot; P2-2: + Fill; P2-3: + Plant, Tend, Harvest; D27 batch C: + Train
                }
                if (row.Source == SourceReq.Ware) Assert.IsTrue(Enum.IsDefined(typeof(Ware), (Ware)row.SourceArg), who);
                if (row.Source == SourceReq.Tool) { var tool = Cat.Object((ushort)row.SourceArg); Assert.IsNotNull(tool, who); Assert.IsTrue(tool.ToolMultiplier.Count > 0 || tool.StrikeAttack > 0 || Vessels.CapOf(InteractionBook.Default, tool.Ware) > 0, who); } // P2-2: or a vessel (its own Fill row)
                if (row.TargetCat != 0) Assert.IsTrue(CatId.IsObject(row.TargetCat) || CatId.IsBuilding(row.TargetCat), who);
            }
            Assert.AreEqual(732, rows); // D30 catalogue A Job 3: +11 (the memorial stone's name row; the market's place, 5 contribute, labour, labour-tool and install rows); D30 catalogue B: +49 (ferry load, uninstall, sail, board and ship the same; fish basin fill, stock, uninstall, watch; living fish capture; ferry yard and shipyard 11 each; port);  D30 hunting: +1 (the hunting spear's generated rabbit forage tool row); D30 WP2: +8 (tally count, read; message mark, read; rattle alarm shake, uninstall; fire warning station watch, uninstall); D27 WP2 batch C: +59 (training stone uninstall, lift 2; barrier 6, sentry 5, tower 7, fortress 11 (incl. contribute-buildingblock, deposit, upgrade-l2), training camp 12, battle arena 10 construction, cover, store and drill rows, each + 1 generated hammer row); D27 WP2 batch B: +43 (cattle herd 1; cattle farm 10, warehouse 10, barracks 10 construction, store, pen and dormitory rows, each + 1 generated hammer row; water feature, bathing pool, potted plant 3 each); D27 WP2 batch A: +44 (copper and tin mines 6 each; copper and tin ore collect 2; six axes strike and arm 12; metal workshop upgrade-l2, upgrade-l3, contribute-plank, contribute-buildingblock 4; coal, gold and iron mines the same 4 each 12; 2 generated hammer rows on the new mine sites); P2-3: +17 (seed plot -1: input and work out, deposit in; wheat seed collect +1; farm +2: work out, plant, tend, harvest in, input kept; scythe and shovel strike 2 and their generated harvest and plant rows on the farm 2; brewery upgrade-l2 and contribute-plank 2; tavern upgrade-l2, upgrade-l3, contribute-plank, contribute-buildingblock 4; strong beer drink 1; snack and meal eat and feed 4); P2-2: +26 (pottery station 7 construction and work rows; vessel Fill rows on the jug and the infusion pot 2; wash basin 3 (fill, uninstall, wash) and pottery store 2 (store, uninstall); water drink-carried and wash-carried 2; shelters +1 each (contribute-stone replaced by contribute-buildingblock and contribute-firedbrick); 4 generated tool rows: wood and fire tongs at the pottery, the infusion pot at the hearth, the hammer on the pottery site); QW-B/C: +117 (4 stations x 7-10 construction and work rows, iron and gold mines 6 each, ore collect 2, strike rows on 4 iron tools and 2 weapons, 2 arm rows, 5 armour wear rows; 53 generated tool rows: hammer on the 34 site labour rows, fire tongs on 8 stations, pick on 5 mineral rows, kitchen tools 2, felling axe, fishing rod, hunting spear, cooking grate 1 each); P2-4: +8 (arm rows on bow and sling; 6 generated tool rows: wood tongs on 4 heated stations, bread paddle at the bakery, grinding stone at the stone workshop); P2-1/QW-A: +16 (reed yard -1: input and work rows out, deposit row in; reed collect +1; coal collect +1; coal mine and granite mine +6 each; stone granite collect +2; hearth coal fuel +1); D25.7: +1 hall row (upgrade-l2, the city); D23: +5 road rows (BLD-063: place, 2 contribute, 2 labour), +3 hall contribute rows (clay, sheep, hay); Phase 2 T5: +47 rows (5 buildings x 8-9 construction and work rows, bread/ration eat and feed, beer and infusion drink); Phase 2 T4: +29 rows (fixture, deposit, uninstall and play rows); Phase 2 T1/T2: +48 rows (5 buildings x 8-9 construction and work rows, 5 object rows) ; Phase 2 T3: +8 object rows (hide ball, drum, cleaning cloth, painting board 2, shield, sling, bow). D20: +5 hall construction rows (BLD-001: place, 2 contribute, 2 labour). E1b: +1 waste row (relieve outdoors, Self). E1 tier 1: +5 object rows (meat eat/feed, pick strike, garment wear, stone collect-tool), +27 station rows; S2: +2 bedding fixture rows, +6 contribute-plank rows; S3: +8 feed rows (a food used on another person); S5: +7 dwelling rows (BLD-008: install, occupy, place, 2 contribute, 2 labour)
            // slots are distinct per (target, source) in the generated tables too
            foreach (var g in all.GroupBy(x => (x.row.TargetKind, x.row.TargetCat)))
            {
                var l = g.ToList();
                for (int i = 0; i < l.Count; i++) for (int j = i + 1; j < l.Count; j++)
                    {
                        var x = l[i].row; var y = l[j].row;
                        if (x.Slot != y.Slot) continue;
                        bool same = x.Source == y.Source && x.SourceArg == y.SourceArg;
                        bool anyClash = (x.Source == SourceReq.Any && y.Source != SourceReq.EmptyHand) || (y.Source == SourceReq.Any && x.Source != SourceReq.EmptyHand);
                        Assert.IsFalse(same || anyClash, l[i].who + "/" + l[j].who + " slot " + x.Slot);
                    }
            }
            // the weights fill UN0's slot
            Assert.AreEqual(12, UnifiedWares.Weight(Ware.Bed)); Assert.AreEqual(1, UnifiedWares.Weight(Ware.Mushroom)); Assert.AreEqual(15, UnifiedWares.Weight(Ware.Latrine));
            Assert.AreEqual(UnifiedWares.DefaultWeight, UnifiedWares.Weight(Ware.Log), "wares outside the unified block keep the default");
            // the JSON names exist in the enums
            foreach (var o in d.Objects.Where(x => x.Def != null)) Assert.IsTrue(Enum.TryParse<Ware>(o.Def.Ware, out _), o.Id);
            foreach (var b in d.Buildings.Where(x => x.Def != null)) { Assert.IsTrue(Enum.TryParse<PlacementRule>(b.Def.Placement, out _)); foreach (var c in b.Def.Capabilities) Assert.IsTrue(Enum.TryParse<Capabilities>(c, out _)); }
            foreach (var k in Spec.EffectKinds.Where(k => k != null)) Assert.IsTrue(Enum.TryParse<EffectKind>(k, out _), k);
            // seeded violations in the source fail the audit: kind 21 (unknown), slot 4, a missing ware argument, two rows on one slot
            var bad = Store.Clone(d);
            bad.Objects.First(o => o.Id == "OBJ-044").Def.Interactions[0].Effects[0].Kind = "Teleport";
            bad.Objects.First(o => o.Id == "OBJ-045").Def.Interactions[0].Slot = 4;
            bad.Objects.First(o => o.Id == "OBJ-046").Def.Interactions[0].Effects[0].A = null;
            var bld = bad.Buildings.First(b => b.Id == "BLD-054").Def; bld.Interactions.Add(bld.Interactions.First(i => i.Name == "input"));
            Assert.GreaterOrEqual(Audits.Effects(bad, wares).Count, 4);
        }

        // ---------- T11 ----------
        [Test]
        public void Catalogue_UARowsMatchDecisions()
        {
            Assert.IsNotNull(Cat.Object(1012));
            // the six collection shelters: 600 ticks labour only, storage 10/30/60, spots 2/4/6, radius 2 rings; L2 10 wood + 300 ticks; L3 20 wood + 10 stone + 600 ticks, since P2-2 (OQ-2 lead default, R127) 20 wood + 4 building block + 4 brick + 300 ticks
            foreach (var (id, ware) in new[] { (2002, Ware.Fish), (2005, Ware.Log), (2006, Ware.Stone), (2051, Ware.Clay), (2052, Ware.Sheep), (2053, Ware.Hay) })
            {
                var b = Cat.Building((ushort)id);
                Assert.AreEqual(3, b.Levels.Count, id.ToString());
                Assert.AreEqual(600, b.Levels[0].Labour); Assert.AreEqual(0, b.Levels[0].Materials.Count);
                Assert.AreEqual(300, b.Levels[1].Labour); Assert.AreEqual(2, b.Levels[1].Materials.Count); Assert.AreEqual(Ware.Log, b.Levels[1].Materials[0].Ware); Assert.AreEqual(4, b.Levels[1].Materials[0].Count); Assert.AreEqual(Ware.Plank, b.Levels[1].Materials[1].Ware); Assert.AreEqual(6, b.Levels[1].Materials[1].Count); // S2: 4 logs + 6 planks (was 10 logs)
                Assert.AreEqual(300, b.Levels[2].Labour); Assert.AreEqual(3, b.Levels[2].Materials.Count); // P2-2 / OQ-2 (lead default)
                Assert.AreEqual(Ware.Log, b.Levels[2].Materials[0].Ware); Assert.AreEqual(20, b.Levels[2].Materials[0].Count);
                Assert.AreEqual(Ware.BuildingBlock, b.Levels[2].Materials[1].Ware); Assert.AreEqual(4, b.Levels[2].Materials[1].Count);
                Assert.AreEqual(Ware.FiredBrick, b.Levels[2].Materials[2].Ware); Assert.AreEqual(4, b.Levels[2].Materials[2].Count);
                CollectionAssert.AreEqual(new[] { 10, 30, 60 }, b.Levels.Select(l => l.Storage).ToArray());
                CollectionAssert.AreEqual(new[] { 4, 4, 6 }, b.Levels.Select(l => (int)l.SleepSpots).ToArray()); // P1 / R90.5: L1 4 places (D9.4 b had 2)
                foreach (var l in b.Levels) { Assert.AreEqual(2, l.CollectRadius); Assert.AreEqual(ware, l.CollectWare); }
                Assert.IsTrue((b.Capabilities & Capabilities.Collect) != 0 && (b.Capabilities & Capabilities.Sleep) != 0 && (b.Capabilities & Capabilities.Storage) != 0);
            }
            Assert.AreEqual(PlacementRule.Coast, Cat.Building(2002).Placement);
            Assert.AreEqual((byte)1, Cat.Building(2005).PlacementArg, "forest"); Assert.AreEqual((byte)4, Cat.Building(2006).PlacementArg, "mountain");
            // the hall: founder building, storage 40, 12 sleeping spots, integral hearth, fixture slots for 12 mats + 2 benches + 1 chest
            var hall = Cat.Building(2001);
            Assert.AreEqual(40, hall.Levels[0].Storage); Assert.AreEqual(12, hall.Levels[0].SleepSpots); Assert.AreEqual(15, hall.Levels[0].FixtureSlots);
            Assert.IsTrue((hall.Capabilities & Capabilities.Hearth) != 0);
            // D20: the hall is the settlement HQ: placement Settlement (a legal vertex); D25.6 (owner, provisional): 5 log + 5 clay + 5 sheep + 5 hay + 600 labour ticks
            Assert.AreEqual(PlacementRule.Settlement, hall.Placement);
            Assert.AreEqual(600, hall.Levels[0].Labour);
            CollectionAssert.AreEqual(new[] { (Ware.Log, 5), (Ware.Clay, 5), (Ware.Sheep, 5), (Ware.Hay, 5) }, hall.Levels[0].Materials.Select(m => (m.Ware, (int)m.Count)).ToArray());
            // D23.4: the road: placement Road (a hex edge), D25.6: 3 log + 3 clay + 120 labour ticks, no building capabilities
            var road = Cat.Building(2063);
            Assert.AreEqual(PlacementRule.Road, road.Placement); Assert.AreEqual(120, road.Levels[0].Labour);
            CollectionAssert.AreEqual(new[] { (Ware.Log, 3), (Ware.Clay, 3) }, road.Levels[0].Materials.Select(m => (m.Ware, (int)m.Count)).ToArray());
            Assert.AreEqual(1, hall.Interactions.Count(i => i.TargetKind == TargetKind.Placement && i.Effects.Any(e => e.Kind == EffectKind.PlaceSite)), "one placement row");
            // D25.7 (owner, provisional): level 2 is the city: 10 hay + 15 stone + 900 labour ticks, storage 80, 20 sleeping spots, 20 fixture slots; one upgrade row (slot 3, empty hand)
            Assert.AreEqual(2, hall.Levels.Count);
            Assert.AreEqual(900, hall.Levels[1].Labour); Assert.AreEqual(80, hall.Levels[1].Storage); Assert.AreEqual(20, hall.Levels[1].SleepSpots); Assert.AreEqual(20, hall.Levels[1].FixtureSlots);
            CollectionAssert.AreEqual(new[] { (Ware.Hay, 10), (Ware.Stone, 15) }, hall.Levels[1].Materials.Select(m => (m.Ware, (int)m.Count)).ToArray());
            Assert.AreEqual(1, hall.Interactions.Count(i => i.TargetKind == TargetKind.Building && i.Slot == 3 && i.Effects.Any(e => e.Kind == EffectKind.PlaceSite && e.B == 2)), "one upgrade row");
            // the hearth: 1 stone, 120 ticks; cook slot 60 ticks; fish and wood in, cooked fish out; fuel 1 wood per 1,200 ticks; warms within 2 nodes
            var hearth = Cat.Building(2054);
            Assert.AreEqual(120, hearth.Levels[0].Labour); Assert.AreEqual(1, hearth.Levels[0].Materials.Count); Assert.AreEqual(Ware.Stone, hearth.Levels[0].Materials[0].Ware); Assert.AreEqual(1, hearth.Levels[0].Materials[0].Count);
            Assert.AreEqual(5, hearth.Recipes.Count); var cook = hearth.Recipes[0]; // E1: + meat
            Assert.AreEqual(60, cook.LabourTicks); Assert.AreEqual(Ware.CookedFish, cook.Outputs[0].Ware);
            CollectionAssert.AreEquivalent(new[] { Ware.Fish, Ware.Log }, cook.Inputs.Select(q => q.Ware).ToArray());
            var fuel = hearth.Interactions.First(i => i.Effects.Any(e => e.Kind == EffectKind.Fuel)).Effects[0];
            Assert.AreEqual(1200, fuel.A); Assert.AreEqual(2, fuel.B);
            Assert.IsTrue((hearth.Capabilities & Capabilities.Hearth) != 0);
            // the well: 4 wood, 300 ticks, a fresh-water point
            var well = Cat.Building(2010);
            Assert.AreEqual(300, well.Levels[0].Labour); Assert.AreEqual(Ware.Log, well.Levels[0].Materials[0].Ware); Assert.AreEqual(4, well.Levels[0].Materials[0].Count);
            Assert.IsTrue((well.Capabilities & Capabilities.Water) != 0);
            // the carpenter: 3 wood + 1 stone; the twelve UA products are separate recipes
            var carp = Cat.Building(2055);
            Assert.AreEqual(2, carp.Levels[0].Materials.Count); Assert.AreEqual(39, carp.Recipes.Count); // D30 WP2: + rattle alarm (1096), fire warning station (1128); D30 WP1: + arrow (1139); P2-4: + wood tongs, bread paddle; Phase 2 T4: + 16 furniture, toy and token recipes; Phase 2 T2: + wall art; E1: + stone pick; Phase 2 T3: + sleeping mat, drum, painting board, bow
            CollectionAssert.AreEquivalent(new[] { 1063, 1084, 1092, 1097, 1127, 1132, 1108, 1107, 1103, 1136, 1068, 1069, 1070, 1093, 1124, 1085, 1078, 1123, 1102, 1088, 1121, 1095, 1118, 1133, 1119, 1106, 1117, 1105, 1091, 1098, 1126, 1094, 1130, 1111, 1071, 1005, 1139, 1096, 1128 }, carp.Recipes.Select(r => (int)r.Id).ToArray());
            var latrine = carp.Recipes.First(r => r.Id == 1136); Assert.AreEqual(2, latrine.Inputs.First(q => q.Ware == Ware.Log).Count); Assert.AreEqual(1, latrine.Inputs.First(q => q.Ware == Ware.Clay).Count);
            var planks = carp.Recipes.First(r => r.Id == 1063); Assert.AreEqual(1, planks.Inputs[0].Count); Assert.AreEqual(2, planks.Outputs[0].Count);
            var bed = carp.Recipes.First(r => r.Id == 1092); Assert.AreEqual(3, bed.Inputs.First(q => q.Ware == Ware.Log).Count); Assert.AreEqual(1, bed.Inputs.First(q => q.Ware == Ware.Bedding).Count);
            // latrine: stores 20 waste, slot relieve; tool multipliers 0.6 / 0.7; strike attack 2, empty hand 1
            var relieve = Cat.Object(1136).Interactions.First(i => i.Effects[0].Kind == EffectKind.Relieve);
            Assert.AreEqual(20, relieve.Effects[0].C); Assert.AreEqual(3, relieve.Slot);
            var axe = Cat.Object(1069); var hammer = Cat.Object(1068);
            Assert.AreEqual(Ware.Axe, axe.Ware); Assert.AreEqual(Ware.StoneHammer, hammer.Ware);
            Assert.AreEqual(600, axe.ToolMultiplier.First(t => t.Effect == EffectKind.CollectRaw).Permille);
            Assert.AreEqual(700, hammer.ToolMultiplier.First(t => t.Effect == EffectKind.Labour).Permille);
            Assert.AreEqual(2, axe.StrikeAttack); Assert.AreEqual(2, hammer.StrikeAttack); Assert.AreEqual(1, Cat.EmptyHandStrikeAttack);
            Assert.IsTrue(Doc().Defaults.Any(n => n.Text.Contains("stone pick 0.7 on stone collection")), "the UB pick multiplier is recorded");
            // every shelter's wood collection also accepts the axe as a source (a duration multiplier only: no gate)
            var wood = Cat.Object(1024);
            Assert.AreEqual(1, wood.Interactions.Count(i => i.Source == SourceReq.EmptyHand)); Assert.AreEqual(1, wood.Interactions.Count(i => i.Source == SourceReq.Tool && i.SourceArg == 1069));
            // foods: raw fish gives no nutrition and has no Eat row; cooked fish and the forages do; raw rabbit forage takes 3x the mushroom time
            Assert.AreEqual(0, Cat.Object(1012).Nutrition); Assert.IsFalse(Cat.Object(1012).Interactions.Any(i => i.Effects.Any(e => e.Kind == EffectKind.Eat)));
            Assert.Greater(Cat.Object(1054).Nutrition, 0);
            foreach (var f in new[] { 1044, 1045, 1046, 1047, 1048, 1049, 1050 }) Assert.Greater(Cat.Object((ushort)f).Nutrition, 0, f.ToString());
            Assert.AreEqual(3 * Cat.Object(1044).Interactions.First(i => i.Effects[0].Kind == EffectKind.Forage).Ticks, Cat.Object(1047).Interactions.First(i => i.Effects[0].Kind == EffectKind.Forage).Ticks);
            // water: drink and wash are separate slots; UN1 reads A 0 as drink (fresh water only) and A 1 as wash
            var water = Cat.Object(1039);
            var drink = water.Interactions.First(i => i.Slot == 1).Effects[0]; var wash = water.Interactions.First(i => i.Slot == 2).Effects[0];
            Assert.AreEqual(EffectKind.DrinkWash, drink.Kind); Assert.AreEqual(0, drink.A, "UN1: A 0 = drink"); Assert.AreEqual(1, wash.A, "UN1: A 1 = wash"); Assert.AreEqual(400, drink.B); Assert.AreEqual(400, wash.B);
            // herbs treat pain on another person or on self; no flag
            Assert.IsTrue(Cat.Object(1075).Interactions.Any(i => i.TargetKind == TargetKind.Npc && i.Effects[0].Kind == EffectKind.Treat));
            Assert.IsTrue(Cat.Object(1075).Interactions.Any(i => i.TargetKind == TargetKind.Self && i.Effects[0].Kind == EffectKind.Treat));
        }

        // ---------- D25.16 (replaces E1b's distinct-inputs premise) ----------
        [Test]
        public void Catalogue_StationRecipesSelectableByRecipeId_ByInputsDeterministic()
        {
            // D25.16 (owner, 2 Dec): keep the workbook's physical recipes; several recipes of one station may share an input set, and a
            // work USE selects one by its recipe id (the control's design). This replaces the E1b premise "recipes of one station take
            // distinct inputs" (an owner-directed premise change, not a weakening): the audit now asserts that every active recipe is
            // selectable by its id, and the bench rule for a USE that names no recipe stays deterministic (the first exact match in
            // catalogue order; no match is refused, S2PhysicsTests.ByInputs_Mismatch_Refused).
            var d = Doc();
            Assert.IsEmpty(Audits.RecipesSelectableById(d));
            var carp = d.Buildings.First(b => b.Id == "BLD-055").Def.Recipes;
            string Ins(int id) => string.Join("+", carp.First(r => r.Id == id).Inputs.Select(q => q.Count + " " + q.Ware));
            Assert.AreEqual("1 Plank", Ins(1133), "toy box: the workbook's 1 plank (D25.16 restored it)");
            Assert.AreEqual("1 Log", Ins(1132), "toy: the workbook's 1 log (P2-1 restored it, R116)");
            Assert.AreEqual(Ins(1063), Ins(1132), "the toy shares its input set with the planks");
            Assert.AreEqual(Ins(1068), Ins(1069), "the stone axe shares the stone hammer's 1 log + 1 stone (P2-1)");
            // seeded failures: a duplicated id, an id the design control cannot carry, a station whose only work row names another recipe
            var bad = Store.Clone(d);
            var bc = bad.Buildings.First(b => b.Id == "BLD-055").Def.Recipes;
            bc.First(r => r.Id == 1133).Id = 1132;
            var e = Audits.RecipesSelectableById(bad);
            Assert.AreEqual(1, e.Count, string.Join("; ", e)); StringAssert.Contains("Toy box", e[0]);
            bad = Store.Clone(d);
            bad.Buildings.First(b => b.Id == "BLD-055").Def.Recipes.First(r => r.Id == 1133).Id = 70000;
            e = Audits.RecipesSelectableById(bad);
            Assert.AreEqual(1, e.Count, string.Join("; ", e)); StringAssert.Contains("design control", e[0]);
            bad = Store.Clone(d);
            foreach (var i in bad.Buildings.First(b => b.Id == "BLD-055").Def.Interactions)
                if (i.Effects.Count > 0 && i.Effects[0].Kind == "RecipeWork") i.Effects[0].A = 1063;
            e = Audits.RecipesSelectableById(bad);
            Assert.AreEqual(carp.Count - 1, e.Count, string.Join("; ", e));

            // mechanics (scripted fixture): the same bench makes what the design names; unset, the first exact match in catalogue order
            var f = UN3bWorld.Make(61, 2, 30);
            int v = -1;
            for (int x = 0; x < f.Grid.Count && v < 0; x++) if (UN3bWorld.Interior(f, x, 3) && Motor.Passable(f.S, x)) v = x;
            Assert.GreaterOrEqual(v, 0);
            var station = UN3bWorld.Build(f, 2055, v);
            var a = f.Person(0);
            UN3bWorld.SendAway(f, v, a);
            f.Place(a, f.Grid.Neighbour(v, 0));
            var at = UN3bWorld.T(TargetKind.Building, station.Id);
            Ware Make(Ware w, int n, ushort design)
            {
                Assert.AreEqual(MotorStatus.Accepted, UN3bWorld.Use(f, a, at, UN3bWorld.Give(f, a, w, n), 1), "lay " + w);
                Assert.AreEqual(MotorStatus.Accepted, UN3bWorld.Use(f, a, at, 0, 3, design), "work, design " + design);
                Ware made = Ware.None;
                foreach (var l in God.Sim.Population.Goods.BinById(f.S.Population, station.WorkOut).Lots) if (!l.Empty) made = l.Ware;
                Assert.AreEqual(1, UN3bWorld.BinCount(f, station.WorkOut), "one product");
                Assert.AreEqual(0, UN3bWorld.BinCount(f, station.WorkIn), "inputs consumed");
                Assert.AreEqual(MotorStatus.Accepted, UN3bWorld.Take(f, a, at));
                Assert.AreEqual(MotorStatus.Accepted, UN3bWorld.Drop(f, a, UN3bWorld.CarryLot(a, made)), "set the product down (the carry has 4 slots)");
                return made;
            }
            // P2-1 (D25.16): the toy is back on 1 log (shared with planks 1063, the first 1-log match): its design id selects it
            Assert.AreEqual(Ware.Toy, Make(Ware.Log, 1, 1132), "design 1132 makes the toy from 1 log (planks unset)");
            Assert.AreEqual(Ware.CarvedOrnament, Make(Ware.Log, 1, 1108), "design 1108 makes the carved ornament from the same 1 log");
            Assert.AreEqual(Ware.ToyBox, Make(Ware.Plank, 1, 0), "unset: 1 plank makes the toy box (the only 1-plank recipe now)");
            Assert.AreEqual(Ware.ToyBox, Make(Ware.Plank, 1, 1133), "design 1133 makes the toy box from the same bench");
            Assert.AreEqual(Ware.StorageChest, Make(Ware.Plank, 2, 0), "unset: 2 planks make the storage chest (first in catalogue order)");
            Assert.AreEqual(Ware.NoticeBoard, Make(Ware.Plank, 2, 1121), "design 1121: the notice board");
            Assert.IsEmpty(UN3bWorld.Bad(f));
        }

        // ---------- Phase 2 (D21.2) ----------
        [Test]
        public void Catalogue_EveryActiveObjectHasASourceAndAUse()
        {
            var d = Doc();
            Assert.IsEmpty(Audits.SourceSink(d));
            // an active object nothing makes, or nothing uses, is reported
            var bad = Store.Clone(d);
            var carp = bad.Buildings.First(b => b.Id == "BLD-055").Def.Recipes;
            carp.RemoveAll(r => r.Name == "Toy");
            var e = Audits.SourceSink(bad);
            Assert.AreEqual(1, e.Count, string.Join("; ", e)); StringAssert.Contains("OBJ-132", e[0]); StringAssert.Contains("nothing makes", e[0]);
            bad = Store.Clone(d);
            bad.Objects.First(o => o.Id == "OBJ-090").Def.Interactions.Clear(); // the hide ball: nothing else takes it (the toy is stored in the toy box since Phase 2 T4)
            e = Audits.SourceSink(bad);
            Assert.AreEqual(1, e.Count, string.Join("; ", e)); StringAssert.Contains("nothing uses", e[0]);
        }

        // ---------- T12 ----------
        [Test]
        public void Catalogue_NeedReliefCoverage()
        {
            var p = P; var d = Doc(); var wares = p.Wares();
            Assert.IsEmpty(Audits.Needs(d, wares));
            var cov = Audits.NeedCoverage(d, wares);
            string[] names = UaContent.Channels;
            for (int ch = 0; ch < 12; ch++)
            {
                var need = d.Needs.First(n => n.Channel == ch);
                // E1b: Social and Safety now have catalogue rows (every Occupy row: shelter and company); their workbook relief text is kept
                if (ch == 8 || ch == 3) { CollectionAssert.Contains(cov[ch], "BLD-005", names[ch]); StringAssert.Contains("no catalogue row", need.ReliefSource, names[ch]); }
                else { Assert.Greater(cov[ch].Count, 0, names[ch] + " has no relief row"); Assert.IsTrue(string.IsNullOrEmpty(need.ReliefSource), names[ch]); }
            }
            // the relief paths of the manifest 3.3: Hunger forage + cooked fish; Thirst water; Energy bed, hall, shelter; Comfort stool, bench, bed; Warmth hearth, shelter; Hygiene water; Bladder latrine; Room ornament, chest, waste; Fun toy; Pain herbs
            CollectionAssert.IsSupersetOf(cov[0], new[] { "OBJ-044", "OBJ-054" }); CollectionAssert.Contains(cov[5], "OBJ-039");
            CollectionAssert.IsSupersetOf(cov[1], new[] { "OBJ-092", "BLD-001", "BLD-005" }); CollectionAssert.IsSupersetOf(cov[10], new[] { "OBJ-097", "OBJ-127", "OBJ-092" });
            CollectionAssert.IsSupersetOf(cov[2], new[] { "BLD-054", "BLD-005" }); CollectionAssert.Contains(cov[6], "OBJ-039"); CollectionAssert.Contains(cov[7], "OBJ-136");
            CollectionAssert.IsSupersetOf(cov[11], new[] { "OBJ-108", "OBJ-107", "OBJ-114" }); CollectionAssert.Contains(cov[9], "OBJ-132"); CollectionAssert.Contains(cov[4], "OBJ-075");
            // a channel loses its only relief rows (E1b: the latrine's and the outdoor row on waste): the audit fails
            var bad = Store.Clone(d); foreach (var id in new[] { "OBJ-136", "OBJ-114", "OBJ-134" }) bad.Objects.First(o => o.Id == id).Def.Interactions.RemoveAll(i => i.Effects.Any(e => e.Kind == "Relieve"));
            StringAssert.Contains("Bladder", string.Join("\n", Audits.Needs(bad, wares)));
        }

        // ---------- T13 ----------
        [Test]
        public void Catalogue_Report()
        {
            var p = P; var d = Doc(); var wares = p.Wares();
            string a = Report.Make(d, wares), b = Report.Make(Store.Clone(d), wares);
            Assert.AreEqual(a, b);
            Assert.AreEqual(Store.ReadLf(Path.Combine(p.Root, Report.Path)), a, "CATALOG1_REPORT.md differs: run `God.Catalogue report`");
            // counts equal T2
            StringAssert.Contains("| Controls | 12 | 12 | 0 | 0 | 0 | 12 | 0 | 0 | 0 |", a);
            StringAssert.Contains("| Needs | 12 | 12 | 0 | 0 | 0 | 12 | 0 | 0 | 0 |", a);
            StringAssert.Contains("| Objects | 139 | 29 | 55 | 55 | 0 | 137 | 0 | 1 | 1 |", a); // D30 catalogue B: + ferry, ship, fish basin, living display fish; D30 WP2: + rattle alarm (UB staged -> implemented), fire warning station (Later deferred -> implemented); D30 WP1: + the supplement arrow OBJ-139 (UB implemented; the workbook rows stay 138, Catalogue_RowCounts); D27 WP2 batch C: + the training stone (UB staged); D27 WP2 batch B: + 4, the unusual plant rejected (alias); D27 WP2 batch A: + 11; P2-3: + scythe, shovel, strong beer, snack, meal; P2-2: + 6 (all six from UB staged); QW-B/C: + 20; P2-4: + wood tongs, bread paddle, grinding stone; E1: 8 UB rows implemented; Phase 2 T3: + 8; P2-1 QW-A: + coal
            StringAssert.Contains("| Buildings | 65 | 11 | 13 | 41 | 0 | 50 | 0 | 2 | 13 |", a); // D30 catalogue A Job 3: the market (BLD-036) implemented; D30 catalogue B: + ferry yard, shipyard, port; D27 WP2 batch C: + barrier, sentry, tower, fortress, training camp, battle arena; BLD-039 (citadel) rejected as the fortress's level 2; D27 WP2 batch B: + cattle farm, warehouse, barracks; D27 WP2 batch A: + copper and tin mines, BLD-026/030 (metal workshop L2/L3) and BLD-044-049 (mine L2/L3) rejected as levels; P2-3: BLD-027/028/029 rejected (levels of the tavern and the micro brewery, OQ-3); P2-2: + the pottery (UB staged); QW-B/C: + iron and gold mines, forge, smelting works, metal workshop, helm smithy; P2-1 QW-A: + coal mine, granite mine; D25.11: BLD-062 rejected (retired duplicate of BLD-001); D23: + the road (BLD-063); E1: 4 UB rows implemented
            // every row appears with its status
            foreach (var r in d.Objects.Cast<RowBase>().Concat(d.Buildings))
                StringAssert.Contains("| " + r.Id + " | " + r.CatId + " | " + r.WorkbookRow + " | " + r.Name.Replace("|", "/") + " | " + r.Stage + " | " + r.Status + " |", a, r.Id);
            foreach (var c in d.Controls) StringAssert.Contains("| " + c.Id + " | " + c.Name + " |", a);
            foreach (var n in d.Needs) StringAssert.Contains("| " + n.Id + " | " + n.Name + " |", a);
            // the report names the hash, the production order, the unresolved dependencies, the ware requests and the open decisions
            StringAssert.Contains(Cat.CatalogueHash, a);
            StringAssert.Contains("Computed production order", a); StringAssert.Contains("Unresolved bootstrap dependencies", a); StringAssert.Contains("Ware ids requested", a); StringAssert.Contains("owner or lead decision", a);
            StringAssert.Contains("Social and Safety have no catalogue relief row", a);
            // the manifest status column equals the report's status
            var csv = Store.ReadLf(p.Json.Replace("catalogue.json", "catalogue.csv")).Split('\n', StringSplitOptions.RemoveEmptyEntries);
            Assert.AreEqual(1 + 138 + 1 + 65, csv.Length); // D30 WP1: + the supplement arrow (OBJ-139)
        }


        // ---------- reconciliation with UN1's world and needs (merged on unity/poc) ----------
        [Test]
        public void Catalogue_MatchesUN1Defaults()
        {
            var t = new UN1Tuning();
            var foods = new[] { (Ware.Mushroom, 1044), (Ware.Roots, 1045), (Ware.WildEgg, 1046), (Ware.Rabbit, 1047), (Ware.WildVeg, 1048), (Ware.CactusFruit, 1049), (Ware.Seaweed, 1050), (Ware.Herbs, 1075) };
            foreach (var (ware, id) in foods)
            {
                int idx = HexTypes.ForageIndex(ware);
                var o = Cat.Object((ushort)id);
                Assert.AreEqual(ware, o.Ware);
                var row = o.Interactions.First(i => i.Effects[0].Kind == EffectKind.Forage);
                Assert.AreEqual(t.ForageTicks[idx], row.Ticks, ware + " forage ticks equal UN1's default");
                Assert.AreEqual(t.ForageNutrition[idx], o.Nutrition, ware + " nutrition equals UN1's default");
                Assert.AreEqual((short)ware, row.Effects[0].A); Assert.AreEqual(TargetKind.ForagePlace, row.TargetKind);
            }
            var water = Cat.Object(1039);
            Assert.AreEqual(t.DrinkTicks, water.Interactions.First(i => i.Slot == 1).Ticks); Assert.AreEqual(t.WashTicks, water.Interactions.First(i => i.Slot == 2).Ticks);
            Assert.AreEqual(t.DrinkRelief, water.Interactions.First(i => i.Slot == 1).Effects[0].B); Assert.AreEqual(t.WashRelief, water.Interactions.First(i => i.Slot == 2).Effects[0].B);
            // the raws of UN1's hex types are the wares of the collection shelters
            foreach (var (h, shelter) in new[] { (HexType.Forest, 2005), (HexType.Mountain, 2006), (HexType.Wetland, 2051), (HexType.Pastures, 2052), (HexType.Fields, 2053), (HexType.Sea, 2002) })
                Assert.AreEqual(HexTypes.RawOf(h), Cat.Building((ushort)shelter).Levels[0].CollectWare, h.ToString());
            // the terrain a shelter stands on is the stored terrain of its hex type
            Assert.AreEqual((byte)HexTypes.TerrainOf(HexType.Wetland), Cat.Building(2051).PlacementArg);
            Assert.AreEqual((byte)HexTypes.TerrainOf(HexType.Forest), Cat.Building(2005).PlacementArg);
            Assert.AreEqual((byte)HexTypes.TerrainOf(HexType.Pastures), Cat.Building(2052).PlacementArg);
            // every need channel a row names exists in UN1's NeedChannel order
            foreach (var n in Doc().Needs) Assert.AreEqual(n.Name == "Freedom from pain" ? "Pain" : n.Name, ((NeedChannel)n.Channel).ToString());
        }

        // ---------- the command line ----------
        [Test]
        public void Catalogue_ValidateCommand_RunsClean()
        {
            var o = new StringWriter(); var e = new StringWriter();
            int code = God.Catalogue.Program.Run(new[] { "validate", "--root", P.Root }, o, e);
            Assert.AreEqual(0, code, e.ToString());
            StringAssert.Contains("validate: OK", o.ToString()); StringAssert.Contains("CatalogueHash " + Cat.CatalogueHash, o.ToString());
            Assert.AreEqual(1, God.Catalogue.Program.Run(new[] { "import-workbook", "--root", P.Root }, o, e), "import refuses to overwrite the reviewed source without --force");
        }
    }
}
