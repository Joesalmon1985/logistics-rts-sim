using System.Collections.Generic;
using System.Linq;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using God.Train.Eval;
using God.Train.Honesty;
using God.Train.Heuristic;
using God.Train.Scenario;
using God.Train.Trace;
using NUnit.Framework;

namespace God.Runner.Tests
{
    /// <summary>D27 WP3: the developed-economy scenario (<c>full:1</c>, <c>stock:N</c>, presets <c>developed</c>, <c>developed3</c>,
    /// <c>developed2</c>). Runner-side only; the existing options keep their pins (D19, D20, P21-P24 tests).</summary>
    [Parallelizable(ParallelScope.None)]
    public class D27ScenarioTests
    {
        /// <summary>The pinned 2-day run hash of dev:3,full:1,stock:2 on seed 900001 (D27 WP3).</summary>
        public const ulong PinnedDev3FullStock2d = 4683653650489651443UL; // R162 (D30 catalogue B, Coast designs may stand on a water point): a scenario change, the scenario builder sites through the same rule and now places berths; developed3 seed 900001 gains a shipyard and 110 of 276 building positions shift: 13276198175790410168 -> 4683653650489651443; catalogue A job 3: market BLD-036 building and rows, memorial stone rows: 2600098898453825264 -> 13276198175790410168; D30 WP4 blow by body (age stage and health) is the runner default; --blow-by-body 0 reproduces the previous value (R151 C1/C6 on a9068d7c): 81238637793109645 -> 2600098898453825264; D30 BRAIN checkpoint 3 on b3b80c04 (reference policy: CropPays, made food first, SpoilSaving, deposit food at the seed plot, crop cover; --policy legacy and OldDefault unchanged): 9331021699656974858 -> 81238637793109645; D30 catalogue B merged on a56d117b (ferry, ship, port, ferry yard, shipyard, fish basin, living fish rows and recipes 1073/1074/1086; the cattle draught row at the farm; passengers; shearing keeps the sheep): 6671334477672091933 -> 9331021699656974858; D30 catalogue A merged on 54e1e72e (batches 2-4 and the hunting spear forage tool row): 10592258500940205291 -> 6671334477672091933; D30 WP1 explicit food accounting and the R161 ration batch: 10055489692482287081 -> 10592258500940205291; D30 WP2 reference policy default (R160; on f88ffc8: 11825726178623531762 -> 18152962930788515312): 14697173302842238117 -> 10055489692482287081; D30 catalogue A batch 1 (ranged): 11825726178623531762 -> 14697173302842238117; D30 WP1 carry-sized TAKE mask (runner default): 11049080434491345349 -> 11825726178623531762; D29 set C (R139; bread 800, wheat 6 a tended plot, labour halved on 1029/11029/1110/1051; catalogue commit e4a291c): 14975895960816317890 -> 11049080434491345349; R133 (D27.5 seed fetch for the crop route): 11005710631659727258 -> 14975895960816317890; R132 (D27.5 nested make, better tools, crop route): 10595590888189749343 -> 11005710631659727258; re-pinned at the D27 merge (f82ab2e): catalogue batches A-C add designs PlaceRemaining places (was 4353801032223339810 on d27-scen)

        static ScenarioReport Build(long seed, string scenario, out GodState s) => ScenarioCheck.Build(seed, ScenarioSpec.Parse(scenario), 12, out s);

        [Test]
        public void D27S_Parse_PresetsAndToString()
        {
            Assert.AreEqual("dev:6,full:1", ScenarioSpec.Parse("developed").ToString());
            Assert.AreEqual("dev:3,full:1", ScenarioSpec.Parse("developed3").ToString());
            Assert.AreEqual("dev:2,full:1,stock:2", ScenarioSpec.Parse("developed2,stock:2").ToString());
            var a = ScenarioSpec.Parse("dev:2,full:1,stock:3");
            Assert.AreEqual(1, a.Full); Assert.AreEqual(3, a.Stock);
            Assert.IsTrue(a.DepositsOn && a.MetalOn && a.PotteryOn && a.FarmOn);
            Assert.AreEqual("dev:3,deposits:1", ScenarioSpec.Parse("dev:3,deposits:1").ToString(), "older options unchanged");
            Assert.Throws<System.ArgumentException>(() => ScenarioSpec.Parse("developed9"));
        }

        static void AssertDevelopedWorld(ScenarioReport rep, GodState s, int dev, string what)
        {
            Assert.IsTrue(rep.Fits, what + ": fits; " + string.Join("; ", rep.Problems));
            Assert.IsTrue(rep.AllLegal, what + ": all legal; " + string.Join("; ", rep.Problems));
            Assert.AreEqual(dev * 5, s.Territory.Hqs.Count(h => !h.Site && (int)h.Faction < dev), what + ": HQs");
            Assert.AreEqual(dev * 75, rep.Settlements.SelectMany(x => x.Founders).Count(id => s.Population.Find(id).Stage == LifeStage.Adult), what + ": adult founders");
            for (int f = 0; f < dev; f++) Assert.IsTrue(rep.NetworkConnected(s, f), what + ": faction " + f + " connected");
            Assert.AreEqual(dev, rep.Settlements.Count(x => x.City), what + ": cities");
            Assert.AreEqual(0, rep.OutsideArea(s), what + ": outside area");
            Assert.AreEqual(0, rep.OnRoads(s), what + ": on roads");
            Assert.AreEqual(0, rep.RoadsAtForeignHq(s), what + ": roads at a foreign HQ");
            Assert.Greater(rep.ExtraBuildings.Count, 0, what + ": extras placed");
            // every active design (Settlement and Road placement aside) is held by each faction or listed missing with a reason
            for (int f = 0; f < dev; f++)
            {
                var held = new HashSet<ushort>(rep.DesignsHeld(f));
                foreach (var d in God.Sim.Unified.Catalogue.Buildings)
                {
                    if (d.Levels.Count == 0 || d.Placement == PlacementRule.Settlement || d.Placement == PlacementRule.Road) continue;
                    bool missing = rep.ExtraMissing.Any(m => m.faction == f && m.cat == d.CatId && !string.IsNullOrEmpty(m.reason));
                    Assert.IsTrue(held.Contains(d.CatId) ^ missing, what + ": faction " + f + " " + CatId.Code(d.CatId) + " held xor missing with a reason");
                }
            }
            // extras: the dwelling quota unchanged (extras counted apart), each one a completed building in its own faction's area
            foreach (var e in rep.ExtraBuildings)
            {
                var b = Buildings.ById(s.Unification, e.id);
                Assert.IsNotNull(b); Assert.AreEqual(e.faction, b.Faction); Assert.IsTrue(HqRules.InArea(s, e.faction, b.Node));
            }
            Assert.AreEqual(rep.ExtraBuildings.Count, rep.Settlements.Sum(x => x.Extras));
            // no building on or next to another (the sim's site rule)
            var bs = s.Unification.Buildings; var g = s.Territory.Grid;
            for (int i = 0; i < bs.Count; i++) for (int j = i + 1; j < bs.Count; j++) Assert.Greater(g.Distance(bs[i].Node, bs[j].Node), 1);
        }

        [Test]
        public void D27S_Dev6Full_DevelopedWorld_OnHeldOutSeeds()
        {
            foreach (long seed in new long[] { 900001, 900005, 900009, 900013 })
            {
                var rep = Build(seed, "dev:6,full:1", out var s);
                AssertDevelopedWorld(rep, s, 6, "seed " + seed);
            }
        }

        [Test]
        public void D27S_Dev2AndDev3Full_Fit()
        {
            foreach (var sc in new[] { "developed2", "developed3" })
                foreach (long seed in new long[] { 900001, 900002 })
                {
                    var rep = Build(seed, sc, out var s);
                    AssertDevelopedWorld(rep, s, rep.Spec.Dev, sc + " seed " + seed);
                }
        }

        [Test]
        public void D27S_ApplyTwice_IsIdentical()
        {
            var a = Build(900003, "dev:6,full:1,stock:2", out var s1); var b = Build(900003, "dev:6,full:1,stock:2", out var s2);
            Assert.AreEqual(s1.Unification.Buildings.Select(x => (x.Cat, x.Node, x.Level, x.Faction)), s2.Unification.Buildings.Select(x => (x.Cat, x.Node, x.Level, x.Faction)));
            Assert.AreEqual(s1.Population.Npcs.Select(n => n.Node), s2.Population.Npcs.Select(n => n.Node));
            Assert.AreEqual(a.ExtraMissing, b.ExtraMissing);
            Assert.AreEqual(a.StartInputs, b.StartInputs);
            Assert.AreEqual(Newtonsoft.Json.JsonConvert.SerializeObject(a.ToJson(s1)), Newtonsoft.Json.JsonConvert.SerializeObject(b.ToJson(s2)));
        }

        [Test]
        public void D27S_Stock_IsLedgeredFounderGoods_NoOwner()
        {
            var rep = Build(900001, "dev:6,full:1,stock:2", out var s);
            Assert.Greater(rep.StartInputs.Count, 0);
            var L = s.Population.Ledger;
            var sum = new Dictionary<Ware, long>();
            foreach (var x in rep.StartInputs) { Assert.Greater(x.units, 0); Assert.LessOrEqual(x.units, 2); sum[x.ware] = (sum.TryGetValue(x.ware, out long v) ? v : 0) + x.units; }
            Build(900001, "dev:6,full:1", out var s0); // the same world without stock: founder goods the world generation makes (gear) are the baseline
            var L0 = s0.Population.Ledger;
            for (int w = 1; w < Wares.PersonalCount; w++)
                Assert.AreEqual(sum.TryGetValue((Ware)w, out long n) ? n : 0, L.ProducedBy(ProduceReason.Founder, (Ware)w) - L0.ProducedBy(ProduceReason.Founder, (Ware)w), "founder-produced " + (Ware)w + " beyond the baseline");
            foreach (var x in rep.Settlements)
            {
                var hall = Buildings.ById(s.Unification, x.HallId);
                var bin = Goods.BinById(s.Population, hall.Storage);
                Assert.AreEqual(Owner.None, bin.Owner, "no owner");
                Assert.LessOrEqual(Buildings.Stored(s, hall), Buildings.Capacity(s, hall), "within bin capacity");
                int want = rep.StartInputs.Where(i => i.building == x.HallId).Sum(i => i.units);
                Assert.AreEqual(want, Buildings.Stored(s, hall), "the hall holds exactly its start inputs");
            }
            // no other building starts with goods
            foreach (var b in s.Unification.Buildings)
                if (b.Cat != ScenarioBuilder.Hall)
                    foreach (int bn in new[] { b.Storage, b.Fixtures, b.WorkIn, b.WorkOut }.Where(z => z != 0))
                        Assert.AreEqual(0, Goods.BinById(s.Population, bn).Lots.Count(l => !l.Empty));
        }

        [Test]
        public void D27S_ChainAccessAndKnowledge()
        {
            var rep = ScenarioCheck.Build(900001, ScenarioSpec.Parse("dev:3,full:1,stock:2"), 12, out var s, out var hs);
            ScenarioBuilder.KnowledgeCheck(s, rep, hs, true);
            Assert.AreEqual(225, rep.KnowChecked);
            Assert.AreEqual(225, rep.KnowAll, "every adult founder knows every placed design and recipe");
            for (int f = 0; f < 3; f++)
            {
                var ca = rep.ChainAccess(s, f);
                Assert.Greater(ca.Count, 50);
                foreach (var r in ca) if (!r.Reachable) Assert.Greater(r.Missing.Count, 0, "a blocked recipe names what it misses");
            }
            var d = rep.ToJson(s);
            foreach (var k in new[] { "designs_placed", "designs_missing", "start_inputs", "chain_access" }) Assert.IsTrue(d.ContainsKey(k), k);
            Assert.IsFalse(Build(900001, "dev:3", out var s0).ToJson(s0).ContainsKey("designs_placed"), "older options write the same JSON");
        }

        [Test]
        public void D27S_Dev3Full_TraceHashEqualsRunner_2Days()
        {
            const long seed = 900001;
            var a = new Dictionary<string, string> { ["scenario"] = "dev:3,full:1", ["days"] = "2", ["needmask"] = "FFF" };
            var spec = HeuristicRun.FromArgs(a, seed, "heuristic");
            var run = HeuristicRun.Run(spec);
            var o = new TraceOptions { Seed = seed, Persons = spec.PerTribe, Days = spec.Days, Every = 200, Tribes = spec.Tribes, NeedMask = spec.NeedMask, Designs = true, Compact = 1 };
            Assert.IsTrue(TraceExporter.ParseBrain("heuristic", o, out var err), err);
            var tspec = HeuristicRun.FromArgs(a, seed, "heuristic", 10, 1, 0x033);
            tspec.Tribes = o.Tribes; tspec.PerTribe = o.Persons; tspec.Days = o.Days; tspec.NeedMask = o.NeedMask; tspec.Designs = o.Designs;
            o.Spec = tspec;
            var t = Thresholds.Load();
            o.Access = Evaluator.Authorise(t, t.Hash);
            string json = TraceExporter.Run(o, out ulong hash);
            Assert.That(hash, Is.EqualTo(run.Hash), "the trace and the heuristic runner are the same run");
            StringAssert.Contains("\"designs_placed\"", json);
        }

        [Test]
        public void D27S_Dev3FullStock2_RunHashPinned_2Days()
        {
            var a = new Dictionary<string, string> { ["scenario"] = "dev:3,full:1,stock:2", ["days"] = "2" };
            var r = HeuristicRun.Run(HeuristicRun.FromArgs(a, 900001, "heuristic"));
            TestContext.WriteLine("dev:3,full:1,stock:2 2d hash " + r.Hash + " seconds " + r.Seconds);
            Assert.That(r.Hash, Is.EqualTo(PinnedDev3FullStock2d));
            Assert.AreEqual(225, (int)r.Scenario["knowledge_all"]);
        }
    }
}
