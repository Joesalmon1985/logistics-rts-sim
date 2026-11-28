using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using God.Recording;
using God.Runner.Warehouse;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using Microsoft.Data.Sqlite;
using Newtonsoft.Json;
using NUnit.Framework;

namespace God.Runner.Tests
{
    /// <summary>
    /// UN9 (UN9 spec 13): the run-level proof that a unified game contains no legacy decision or economy path. T1 system list and no
    /// faction AI, T2 U-P3 runtime (no title, theft, use-right or estate event; every owner None), T5 the runner and the player recipe
    /// give equal hashes, T7 the Stage 3 regression pins and the refusal of a unified Stage 3 setup, T8 no flags, carriers or walkers
    /// (the Stage 3 parts never change) and every goods move names a person, T9 the prescriptive paths are unreachable (static over
    /// <c>Unified/</c> and at run time), T10 the legacy-only warehouse tables stay empty. OWNER: UN9.
    /// <para>Every unified result here is mechanical: the people of a UN9 game only live their bodies until UN2 (motor) and UN6
    /// (brain) land; nothing is presented as autonomous behaviour.</para>
    /// </summary>
    [Parallelizable(ParallelScope.None)]
    public class UN9RunTests
    {
        private const long Days20 = 20 * 1200;
        private string _dir;
        [SetUp] public void SetUp() { _dir = TestUtil.TempDir("un9"); }
        [TearDown] public void TearDown() { SqliteConnection.ClearAllPools(); TestUtil.Cleanup(_dir); }

        private static long Q(string db, string sql) { using (var d = WarehouseDb.OpenRead(db)) return Convert.ToInt64(d.Scalar(sql) ?? 0L); }

        private (RunResult res, CaptureRecorder cap) RunUnified(ulong seed, long ticks, bool sqlite)
        {
            var spec = TestUtil.Spec("unif_un9", seed, ticks);
            spec.Level = RecordingLevel.Full;
            if (sqlite) spec.Sqlite = new WarehouseOptions { ForeignKeys = true };
            spec.RunDir = Path.Combine(_dir, "s" + seed); spec.OutRoot = _dir; spec.SkipJsonl = true;
            var cap = new CaptureRecorder();
            spec.ExtraRecorders.Add(() => cap);
            var res = RunEngine.Run(spec);
            Assert.IsNull(res.Error, res.Error);
            Assert.AreEqual(0, res.ExitCode, string.Join("; ", res.Messages));
            return (res, cap);
        }

        // ---------------------------------------------------------------- T1, T2, T8, T9 (run time), T10

        [Test]
        public void UN9_Unified_NoLegacyPath_Runtime_Seeds1To3()
        {
            for (ulong seed = 1; seed <= 3; seed++)
            {
                var start = UnifiedHost.BuildAsPlayer(UnifiedHost.Setup(seed), UnifiedHost.Tuning()).Sim.StateHashParts();
                var (res, cap) = RunUnified(seed, Days20, sqlite: true);
                var sim = res.Sim; var s = sim.State;
                string at = "seed " + seed + ": ";
                // T1: the built system list and the attached directors
                CollectionAssert.IsEmpty(LegacyIsolation.LegacySystemsIn(sim), at + "legacy systems");
                Assert.IsTrue(sim.Systems.Any(x => x is UnifiedSystem), at + "the unified system runs");
                Assert.IsNull(s.Civ, at); Assert.IsNull(s.Organisations, at);
                // T2 (U-P3 runtime): no title, theft, use-right or estate event; every owner None
                var title = cap.Events.Where(e => LegacyIsolation.TitleEvents.Contains(e.GetType())).GroupBy(e => e.GetType().Name).Select(g => g.Key + " x" + g.Count()).ToList();
                CollectionAssert.IsEmpty(title, at + "title events");
                var p = s.Population;
                Assert.IsTrue(p.Npcs.All(n => n.Carry.All(l => l.Empty || l.Owner.Kind == OwnerKind.None)), at + "carry owners");
                Assert.IsTrue(p.Lots.All(g => g.Lot.Owner.Kind == OwnerKind.None), at + "ground owners");
                Assert.IsTrue(p.Bins.All(b => b.Owner.Kind == OwnerKind.None && b.Lots.All(l => l.Owner.Kind == OwnerKind.None)), at + "bin owners");
                Assert.IsTrue(p.Huts.All(h => h.Rights.All(r => r == 0)), at + "no bed right");
                // no event of a legacy economic, ownership, estate, crime, employment, organisation or military domain
                var legacyDomains = new[] { TelemetryDomain.Ownership, TelemetryDomain.Estate, TelemetryDomain.Crime, TelemetryDomain.Justice, TelemetryDomain.Employment,
                    TelemetryDomain.Organisation, TelemetryDomain.Service, TelemetryDomain.Lending, TelemetryDomain.Institutions, TelemetryDomain.Production, TelemetryDomain.Military };
                var byDomain = cap.Events.Where(e => EventCatalog.TryOf(e.GetType(), out var i) && legacyDomains.Contains(i.Domain)).Select(e => e.GetType().Name).Distinct().ToList();
                CollectionAssert.IsEmpty(byDomain, at + "legacy-domain events");
                // T8: no flag, road segment, carrier or walker; the Stage 3 parts (territory, economy, military, factions, trade) never change
                for (int i = 0; i < 5; i++) Assert.AreEqual(start[i], res.FinalParts[i], at + "Stage 3 part " + GodSim.AllHashPartNames[i] + " is inert");
                Assert.AreEqual(0, s.Economy.Walkers.Count, at + "walkers");
                Assert.IsFalse(s.Factions.GameOverTick > 0 || s.IsGameOver, at + "no victory, no elimination");
                foreach (var m in cap.Events.OfType<ItemMoved>())
                {
                    var mover = p.Find(m.Actor);
                    Assert.IsTrue(mover != null && Bodies.IsPerson(mover), at + "goods move " + m.Reason + " of lot " + m.Lot + " names a person mover (actor " + m.Actor + ")");
                }
                // T9 (run time): the legacy think (candidates, instinct tables, verbs) never ran
                Assert.AreEqual(0, SimBuilder.PopulationOf(sim).Thinks, at + "legacy thinks");
                // T10: the legacy-only warehouse tables are empty
                foreach (var t in new[] { "fact_theft", "fact_ownership_spell", "fact_use_right", "fact_inheritance" })
                    Assert.AreEqual(0, Q(res.WarehousePath, "SELECT COUNT(*) FROM " + t), at + t + " is legacy-only");
                TestContext.WriteLine("unif_un9 seed " + seed + " 20 days: hash " + Hex.Of(res.FinalHash) + ", events " + cap.Events.Count + ", moves " + cap.Events.OfType<ItemMoved>().Count()
                    + ", alive " + p.Npcs.Count(n => n.Alive && Bodies.IsPerson(n)));
            }
        }

        // ---------------------------------------------------------------- T5: hosts give equal hashes

        [Test]
        public void UN9_Hosts_Equal_Hash()
        {
            var sc = TestUtil.Load("unif_un9");
            Assert.AreEqual(JsonConvert.SerializeObject(UnifiedHost.Setup(5)), JsonConvert.SerializeObject(sc.ToSetup(5)), "the runner scenario is the player's setup");
            Assert.AreEqual(UnifiedHost.Tuning().ToJson(), sc.ToTuning().ToJson(), "and its tuning");
            var spec = TestUtil.Spec("unif_un9", 5, 3 * 1200);
            spec.CheckpointEvery = 600;
            var runner = TestUtil.RunAll(new[] { spec })[0];
            Assert.AreEqual(0, runner.ExitCode, runner.Error);
            var player = UnifiedHost.BuildAsPlayer(UnifiedHost.Setup(5), UnifiedHost.Tuning());
            Assert.IsNull(player.Director, "AiHost attaches nothing");
            var seq = new List<(long, ulong)>();
            while (player.Sim.State.Tick < 3 * 1200) { player.Sim.Step(); if (player.Sim.State.Tick % 600 == 0) seq.Add((player.Sim.State.Tick, player.Sim.StateHash())); }
            var want = TestUtil.Seq(runner).Where(c => c.Item1 > 0).ToList();
            CollectionAssert.AreEqual(want, seq.Where(c => want.Any(w => w.Item1 == c.Item1)).ToList(), "player and runner agree at every checkpoint");
            Assert.AreEqual(runner.FinalHash, player.Sim.StateHash());
            TestContext.WriteLine("unif_un9 seed 5 tick 3600: runner " + Hex.Of(runner.FinalHash) + " player " + Hex.Of(player.Sim.StateHash()));
        }

        // ---------------------------------------------------------------- T7: the Stage 3 regression scenario

        /// <summary>The Stage 3 regression set (docs/unification/STAGE3_REGRESSION.md): watch6 smoke hashes of PolicyRunTests seeds 1-3.</summary>
        private static readonly (ulong seed, string hash)[] Stage3 = { (1, "12be0f64cefc59f1"), (2, "4bd54b271857a803"), (3, "0a66415b389d7a87") };

        [Test]
        public void UN9_Stage3_Regression_Pins_AndIsolation()
        {
            var runs = TestUtil.RunAll(Stage3.Select(b => TestUtil.Spec("watch6", b.seed, 40000)).ToList());
            for (int i = 0; i < runs.Length; i++)
            {
                Assert.AreEqual(Stage3[i].hash, Hex.Of(runs[i].FinalHash), "Stage 3 seed " + Stage3[i].seed);
                Assert.IsNull(runs[i].Sim.State.Unification, "Stage 3 is never unified");
                CollectionAssert.IsNotEmpty(LegacyIsolation.LegacySystemsIn(runs[i].Sim), "Stage 3 keeps its systems and AI");
            }
            // a unified tuning refuses the Stage 3 setups (no population; a human seat; VP victory)
            var w = TestUtil.Spec("watch6", 1, 100, "tuning.Unification.Enabled=1");
            var r = TestUtil.RunAll(new[] { w })[0];
            Assert.AreNotEqual(0, r.ExitCode, "watch6 cannot be unified");
            StringAssert.Contains("population", r.Error + string.Join(" ", r.Messages));
            var vp = TestUtil.Load("unif_un9").ToSetup(1); vp.Victory = VictorySpec.Stage3Default();
            StringAssert.Contains("sandbox", Assert.Throws<ArgumentException>(() => SimBuilder.Create(vp, TestUtil.Load("unif_un9").ToTuning())).Message);
        }

        // ---------------------------------------------------------------- T9 (static) and the gated-site list (U-P3 extended)

        /// <summary>Legacy decision and economy symbols no code under <c>Unified/</c> may name (the call-graph roots of audit 4 and 5).</summary>
        internal static readonly string[] LegacySymbols =
        {
            @"\bThinker\b", @"\bInstinct\w*", @"\bCanFound\b", @"\bAssets\.Create\b", @"\bEmployment\.", @"\bEstates\.", @"\bHouseholdActs\b", @"\bHouseholdHooks\b",
            @"\bSocialSim\b", @"\bSocialCandidates\b", @"\bWork\.", @"\bCommunalStore\b", @"\bNodePather\b", @"\bAiDirector\b", @"\bAiBrain\w*", @"\bEconomySystem\b",
            @"\bTradeSystem\b", @"\bMilitarySystem\b", @"\bFactionSystem\b", @"\bCivMindHooks\b", @"\bOrgMindHooks\b", @"\bOwnership\.", @"\bBuildCandidates\b",
            @"\bAiTrader\b", @"\bFounders\.FreeNode\b", @"\bHutRights\b", @"\bStoreAccess\b",
        };

        /// <summary>Files under Unified/ allowed to name a legacy symbol, with the reason (the list only shrinks).</summary>
        internal static readonly Dictionary<string, string> LegacyAllowed = new Dictionary<string, string>
        {
            ["LegacyIsolation.cs"] = "the list of legacy systems and events the guards check (typeof only, never called)",
        };

        /// <summary>
        /// The audit 8 sites with a unified-only gate (file, minimum count of <c>Unified.Unified.On</c>), and the sites unreachable by
        /// construction in a unified game (the reason; proven at run time above: no Civ or Orgs state, no estate system, no legacy think).
        /// </summary>
        internal static readonly (string file, int gates)[] GatedSites =
        {
            ("Core/SimBuilder.cs", 2), ("Population/Households/Households.cs", 2), ("Population/PopulationModule.cs", 2), ("Divinity/DivinityHooks.D2.cs", 1),
            ("Divinity/DivinityHooks.D4.cs", 1), ("Divinity/Miracles.cs", 2), ("Social/SocialSim.cs", 1), ("Population/Households/HouseholdHooks.cs", 2),
        };

        internal static readonly string[] Unreachable =
        {
            "Civ/* (Work owner gates, Employment, CivMindHooks Permits, Ownership.Classify, DayStart lost property, Property.Claim, Assets): Civ state never created (UN0)",
            "Orgs/* (CommunalStore, OrgMindHooks.C6, Orgs.Dissolve/Truth, ORG4): Orgs state never created (UN0)",
            "Estate/Estates.cs (Open, EstateSystem, executors, EstateOut): not installed, death hook skipped (UN0)",
            "Population/Households/HouseholdActs.cs and HouseholdHooks SenseBins/UsableFood, StoreAccess.MayTake: reached only from the legacy think/act (Thinks = 0)",
            "Social/SocialCandidates.Held, DivineActs.OwnLotOf, DivinityMindHooks.D4 FirstCarried: candidate builders of the legacy think (Thinks = 0)",
            "Learning/Instincts.cs (InstinctTable.Core, the shelter rows), Cognition/Thinker.BuildCandidates: the legacy think (Thinks = 0)",
            "PopulationSystem FinishHut/CanFound/hut sleep rights/forage owner/pick-up: the legacy act (UnifiedHooks.PersonTick replaces it, UN0)",
        };

        [Test]
        public void UN9_Prescriptive_Unreachable_Static_AndGatedSites()
        {
            string root = UN0RunTests.SimRoot();
            var bad = new List<string>();
            int files = 0;
            foreach (var path in Directory.GetFiles(Path.Combine(root, "Unified"), "*.cs", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.Ordinal))
            {
                files++;
                if (LegacyAllowed.ContainsKey(Path.GetFileName(path))) continue;
                var lines = UN0RunTests.CodeLines(File.ReadAllText(path));
                for (int i = 0; i < lines.Length; i++)
                    foreach (var sym in LegacySymbols)
                        if (Regex.IsMatch(lines[i], sym)) bad.Add(path.Substring(root.Length + 1) + ":" + (i + 1) + " " + sym);
            }
            Assert.Greater(files, 30);
            CollectionAssert.IsEmpty(bad, "legacy decision or economy symbols on the unified path:\n" + string.Join("\n", bad));
            Assert.IsTrue(Regex.IsMatch("var c = Thinker.BuildCandidates(s);", LegacySymbols[0]), "the guard catches a seeded violation");
            foreach (var (file, gates) in GatedSites)
            {
                var code = string.Join("\n", UN0RunTests.CodeLines(File.ReadAllText(Path.Combine(root, file))));
                Assert.GreaterOrEqual(Regex.Matches(code, @"Unified\.Unified\.On\(").Count, gates, file + ": its unified-only gates");
                CollectionAssert.IsEmpty(UN0RunTests.ScanShared(file, File.ReadAllText(Path.Combine(root, file))), file + ": U-P3 over its unified branches");
            }
            Assert.AreEqual(7, Unreachable.Length);
        }
    }
}
