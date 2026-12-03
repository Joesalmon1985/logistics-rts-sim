using System.Collections.Generic;
using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using God.Sim.Learning;
using God.Train.Heuristic;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;
using TargetKind = God.Sim.Unified.TargetKind;

namespace God.Runner.Tests
{
    /// <summary>D19 WP3 (checklist D19-3): the stock-aware economy of the heuristic brain, behind options that are off by default
    /// (the default pin is D18_DefaultSpec_ReproducesThePinnedHash). One fixture per mechanism; fixture runs, never evidence.</summary>
    [Parallelizable(ParallelScope.None)]
    public class WP3Tests
    {
        static int Interior0(PrimitiveFixture f) { for (int x = 0; x < f.Grid.Count; x++) if (Interior(f, x, 3) && Motor.Passable(f.S, x)) return x; Assert.Fail("interior node"); return -1; }
        /// <summary>As <c>UN3bWorld.Lay</c> over any source of the ware (fish lies at the coast, never deep inland).</summary>
        static Layout LayAny(PrimitiveFixture f, Ware w, int stock)
        {
            var g = f.Grid;
            foreach (var r in f.U.RawNodes.Where(x => x.Kind == 0 && x.Ware == (short)w)) // P2-1: primary nodes (Materialise books the hex)
                for (int sh = 0; sh < g.Count; sh++)
                {
                    if (!g.IsLand(sh) || g.Distance(sh, r.Node) != 2 || !Motor.Passable(f.S, sh) || f.U.RawNodes.Any(x => x.Node == sh)) continue;
                    var common = new List<int>();
                    for (int v = 0; v < g.Count; v++)
                        if (g.IsLand(v) && g.Distance(v, r.Node) == 1 && g.Distance(v, sh) == 1 && Motor.Passable(f.S, v)) common.Add(v);
                    if (common.Count >= 2) { Materialise(f, r, stock); return new Layout { Raw = r, Shelter = sh, A = common[0], B = common[1] }; }
                }
            Assert.Fail("no layout for " + w); return default;
        }

        static HeuristicPolicy Pol(PrimitiveFixture f) => (HeuristicPolicy)f.S.Unification.BrainRuntime.Policy;
        static void Econ(HeuristicPolicy p, bool on) { p.StockAware = p.BinFlow = p.SiteMemo = on; }

        [Test]
        public void WP3_Options_ParseAndAreOffByDefault()
        {
            // WP4 (R109): econ is a runner default (the policy's own fields stay off); preserve stays an option
            var o = HeuristicRun.D18Options(new Dictionary<string, string>());
            Assert.AreEqual(1, o.Econ); Assert.AreEqual(0, o.Preserve); Assert.IsTrue(o.D18Default);
            var on = HeuristicRun.D18Options(new Dictionary<string, string> { ["econ"] = "0", ["preserve"] = "1" });
            Assert.AreEqual(0, on.Econ); Assert.AreEqual(1, on.Preserve); Assert.IsFalse(on.D18Default, "an econ-off run is not the default run");
            var p = new HeuristicPolicy();
            Assert.IsFalse(p.StockAware || p.BinFlow || p.SiteMemo || p.PreserveSpoiling, "the policy's own fields are off; the runner turns them on");
            HeuristicRun.ApplyBrain(new HRunSpec(), p);
            Assert.IsTrue(p.StockAware && p.BinFlow && p.SiteMemo); Assert.IsFalse(p.PreserveSpoiling);
            HeuristicRun.ApplyBrain(new HRunSpec { Econ = 0 }, p);
            Assert.IsFalse(p.StockAware || p.BinFlow || p.SiteMemo, "--econ 0 turns them off");
        }

        [Test]
        public void WP3_KeepDays_IsTheSpoilSource()
        {
            var f = Make(61, 1);
            Assert.AreEqual(f.S.Tuning.Ecology.FishSpoilDays, HeuristicPolicy.KeepDays(f.S, Ware.Fish), "collected fish: the ecology's days");
            Assert.AreEqual(-1, HeuristicPolicy.KeepDays(f.S, Ware.CookedFish), "a made food keeps");
            Assert.AreEqual(-1, HeuristicPolicy.KeepDays(f.S, Ware.Stone));
        }

        /// <summary>(a): an idle person beside a fisher's shelter and a stocked fish source collects fish for the store with the option
        /// off, and does not with it on (raw fish is no meal of its own and nothing it knows is worth cooking now: it would rot unused).</summary>
        [Test]
        public void WP3a_StockAware_DoesNotCollectWhatWouldRot()
        {
            int off = CollectedFish(false), on = CollectedFish(true);
            TestContext.WriteLine("fish collected: off " + off + ", on " + on);
            Assert.Greater(off, 0, "today: fish is collected for the store");
            Assert.AreEqual(0, on, "stock-aware: not collected to rot");
        }

        static int CollectedFish(bool on)
        {
            var f = PrimitiveFixture.Create(61, 2, t => t.Unification.Brain.Kind = BrainKind.Heuristic);
            Rest(f);
            var lay = LayAny(f, Ware.Fish, 12);
            Build(f, (ushort)ShelterOf(Ware.Fish), lay.Shelter);
            var a = f.Person(0);
            SendAway(f, lay.A, a);
            f.Place(a, lay.A);
            f.S.Tuning.Unification.UN6.Decide = 1;
            Econ(Pol(f), on);
            for (int k = 0; k < 1500; k++)
            {
                a.Drives[Drive.Hunger] = 100000; a.Drives[Drive.Fatigue] = 100000; a.Drives[Drive.Cold] = 0;
                for (int c = 0; c < NeedChannels.Extensions; c++) f.Rec(a).Needs[c] = 0; // nothing presses (fixture setup on the body)
                f.Step();
            }
            Assert.IsEmpty(Bad(f));
            return f.Of<Produced>().Where(e => e.Ware == Ware.Fish && e.Reason == ProduceReason.Collected).Sum(e => e.Count);
        }

        /// <summary>(c): a carpenter whose output bin is full of stools (its own make, not the toy's input): the toy's work is refused
        /// Full. With the output-bin flow the person takes a stool out (stores or sets it down) and works again; without it no toy.</summary>
        [Test]
        public void WP3c_BinFlow_ClearsAFullOutputBin_ThenMakes()
        {
            var on = ToyBesideAFullBin(true);
            var off = ToyBesideAFullBin(false);
            TestContext.WriteLine("on: toys " + on.toys + ", stools left " + on.stools + "; off: toys " + off.toys + ", stools " + off.stools);
            Assert.AreEqual(1, on.toys, "the bin is cleared, then the toy is made");
            Assert.Less(on.stools, 20, "a stool was taken out of the output bin");
            Assert.AreEqual(0, off.toys, "today: the full bin blocks the work");
        }

        static (int toys, int stools) ToyBesideAFullBin(bool on)
        {
            const ushort Carpenter = 2055;
            var f = PrimitiveFixture.Create(61, 2, t => { t.Unification.Brain.Kind = BrainKind.Heuristic; t.Unification.D26.BareRows = 0; }); // the toy route alone: with D26 bare-hands play on, a log (a valued building material since P2-1 restored the toy to it) is kept and Fun is played bare-handed (D26PrimitiveReliefTests)
            Rest(f);
            int v = Interior0(f);
            var h = Build(f, Carpenter, v);
            var a = f.Person(0);
            SendAway(f, v, a);
            f.Place(a, f.Grid.Neighbour(v, 0));
            UnifiedLife.KnowAllRecipes(f.Rec(a).Brain);
            Give(f, a, Ware.Log, 1); // the toy's workbook input (P2-1, D25.16; it was a plank)
            int outBin = Workstations.OutputBin(h);
            GiveBin(f, outBin, Ware.Stool, f.S.Tuning.Unification.UN3.WorkOutCap);
            f.S.Tuning.Unification.UN6.Decide = 1;
            Econ(Pol(f), on);
            int toys = 0;
            // P2-1 (R124): both arms run 1,500 ticks (was 3,000). With bare-hands play off, the off arm is blocked until another route
            // takes a stool out near tick 2,240; the on arm clears the bin and makes the toy near tick 400 (measured 3 Dec)
            for (int k = 0; k < 1500 && toys == 0; k++)
            {
                a.Drives[Drive.Hunger] = 100000; a.Drives[Drive.Fatigue] = 100000; a.Drives[Drive.Cold] = 0;
                for (int c = 0; c < NeedChannels.Extensions; c++) f.Rec(a).Needs[c] = 0;
                f.Rec(a).Needs[(int)NeedChannel.Fun - NeedChannels.FirstExtension] = 800; // only Fun presses
                f.Step();
                toys = f.Of<Produced>().Count(e => e.Ware == Ware.Toy && e.Reason == ProduceReason.Crafted);
            }
            Assert.IsEmpty(Bad(f));
            return (toys, BinCount(f, outBin, Ware.Stool));
        }

        /// <summary>(a)/(c)/(d) in a short run: the counters move, the site memo replaces repeated searches, the mind state it adds is
        /// saved and loaded (the continuation hashes equal), and the run is deterministic.</summary>
        [Test]
        public void WP3_EconRun_MemoCounts_SaveLoadEqual_Deterministic()
        {
            var off = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 2, Econ = 0 }); // WP4: econ is the default; off is --econ 0
            var on = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 2, Econ = 1, SaveDay = 1 });
            var again = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 2, Econ = 1 });
            Assert.AreEqual(on.Hash, again.Hash, "deterministic");
            Assert.AreNotEqual(off.Hash, on.Hash, "the option changes behaviour");
            Assert.IsTrue((bool)on.SaveLoad["all_equal"], "the WP3 mind state survives save and load");
            long Search(HRunResult r) => r.Findings.Where(kv => kv.Key.Contains("(searching)")).Sum(kv => (long)kv.Value);
            TestContext.WriteLine("searching findings off " + Search(off) + ", on " + Search(on) + "; memo hits " + on.Stack["wp3_site_memo_hits"] + ", stock skips " + on.Stack["wp3_stock_skips"]);
            Assert.LessOrEqual(Search(on), Search(off));
            Assert.AreEqual(0, off.Stack["wp3_site_memo_hits"] + off.Stack["wp3_stock_skips"], "off: no WP3 mechanism runs");
        }
    }
}
