using System.Collections.Generic;
using System.Linq;
using God.Sim;
using God.Sim.Unified;
using God.Train.Heuristic;
using NUnit.Framework;

namespace God.Runner.Tests
{
    /// <summary>
    /// D28 WP2 (batch 1): the planner's memos and catalogue indexes are exact. With <c>--memo-check 1</c> every memo hit and index
    /// answer is recomputed by the original code and a difference throws; the runs below finish (no mismatch) with the same hash as
    /// the pin or the unchecked run. The Phase 3 switches run the same cross-check after merging.
    /// </summary>
    [Parallelizable(ParallelScope.None)]
    public class D28MemoTests
    {
        static (HRunResult r, HeuristicPolicy pol) Run(Dictionary<string, string> a)
        {
            var spec = HeuristicRun.FromArgs(a, 900001, "heuristic");
            GodSim sim = null;
            spec.OnStart = x => sim = x;
            var r = HeuristicRun.Run(spec);
            return (r, sim.State.Unification.BrainRuntime.Policy as HeuristicPolicy);
        }

        [Test]
        public void D28_MemoCrossCheck_Developed3Stock2_2Days_EqualsPin()
        {
            var (r, pol) = Run(new Dictionary<string, string> { ["scenario"] = "developed3,stock:2", ["days"] = "2", ["memo-check"] = "1" });
            TestContext.WriteLine("hits " + pol.MemoHits + " misses " + pol.MemoMisses + " checks " + pol.MemoChecks);
            Assert.IsTrue(pol.MemoCrossCheck);
            Assert.Greater(pol.MemoChecks, 100000, "the cross-check ran");
            Assert.That(r.Hash, Is.EqualTo(D27ScenarioTests.PinnedDev3FullStock2d), "the checked run is the pinned run");
        }

        [Test]
        public void D28_MemoCrossCheck_Wilderness_3Days_EqualsUnchecked()
        {
            var on = Run(new Dictionary<string, string> { ["tribes"] = "6", ["days"] = "3", ["memo-check"] = "1" });
            var off = Run(new Dictionary<string, string> { ["tribes"] = "6", ["days"] = "3" });
            TestContext.WriteLine("hits " + on.pol.MemoHits + " misses " + on.pol.MemoMisses + " checks " + on.pol.MemoChecks + " hash " + on.r.Hash);
            Assert.Greater(on.pol.MemoChecks, 10000, "the cross-check ran");
            Assert.AreEqual(0, off.pol.MemoChecks, "off by default");
            Assert.That(on.r.Hash, Is.EqualTo(off.r.Hash), "the cross-check changes nothing");
            Assert.AreEqual(on.pol.PreserveChosen, off.pol.PreserveChosen, "replayed counters unchanged");
            Assert.AreEqual(on.pol.MakeCandidates, off.pol.MakeCandidates);
        }

        [Test]
        public void D28_CatalogueIndexes_EqualLinearScans()
        {
            var m = new CatalogueMeans();
            for (int w = 0; w < Wares.IdLimit; w++) Assert.AreEqual(CatalogueMeans.ClassOfWareLinear((Ware)w), CatalogueMeans.ClassOfWare((Ware)w), "class of ware " + w);
            foreach (var r in God.Sim.Unified.Catalogue.Recipes) Assert.AreEqual(UnifiedLife.RecipeIndexLinear(r), UnifiedLife.RecipeIndex(r), "recipe " + r.Id);
            for (int d = 0; d <= CatId.BuildingMax + 1; d++) Assert.AreSame(m.DesignLinear((ushort)d), m.Design((ushort)d), "design " + d);
            foreach (var tr in m.ToolRows)
                CollectionAssert.AreEqual(m.ToolRows.Where(t => t.Kind == tr.Kind && t.Cat == tr.Cat && t.Effect == tr.Effect && t.Tool != tr.Tool).ToArray(), m.ToolPeers(tr));
            for (int w = 0; w < Wares.IdLimit; w++)
            {
                var ware = (Ware)w;
                CollectionAssert.AreEqual(m.ToolRows.Where(t => t.Tool == ware).ToArray(), m.ToolRowsOf(ware), "tool rows of " + w);
                // material designs: (design, levels naming the ware) in catalogue order
                var mat = new List<int>();
                foreach (var b in God.Sim.Unified.Catalogue.Buildings)
                {
                    int n = b.Levels.Count(l => l.Materials.Any(q => q.Ware == ware));
                    if (n > 0) { mat.Add(b.CatId); mat.Add(n); }
                }
                CollectionAssert.AreEqual(mat, m.MaterialDesigns(ware), "material designs of " + w);
                // recipe users: per made ware other than it, its RecipeWork producers taking the ware and the units taken
                var users = m.UsersOf(ware);
                int k = 0;
                foreach (var mw in m.Made)
                {
                    if (mw == ware) continue;
                    var prs = m.Producers(mw).Where(pr => pr.Effect == EffectKind.RecipeWork && pr.Recipe != null && pr.Recipe.Inputs.Any(q => q.Ware == ware)).ToArray();
                    if (prs.Length == 0) continue;
                    Assert.Less(k, users.Length, "users of " + w);
                    Assert.AreEqual(mw, users[k].Made);
                    CollectionAssert.AreEqual(prs, users[k].Producers);
                    CollectionAssert.AreEqual(prs.Select(pr => pr.Recipe.Inputs.Where(q => q.Ware == ware).Sum(q => q.Count)).ToArray(), users[k].Units);
                    k++;
                }
                Assert.AreEqual(k, users.Length, "users of " + w);
            }
        }
    }
}
