using System;
using System.Collections.Generic;
using God.Sim;
using God.Sim.Unified;
using God.Train.Heuristic;
using NUnit.Framework;

namespace God.Runner.Tests
{
    /// <summary>
    /// D28 day-3 hash investigation. Build B1 (8942737) and build B2 (bfe88de) gave equal day-end hashes on preset C1 (developed3,
    /// stock:2, needmask FFF, seed 900001) except at the end of day 3. The cause was a state difference, not the hash: a9c0824
    /// (Phase 3 batch 2) costed the walk into the "tend" plan step even with TendWorth off, so one mind's recorded
    /// <c>Step.Cost</c> was 67 instead of 60 at tick 3600 (a field the next decision overwrites). The walk is now costed only with
    /// TendWorth on. These tests pinned the four day-end hashes to B1's (set C, D29, moved them; see the test), and check the run-folded mind-map hash against the plain
    /// walk over random maps (run lengths, values, page boundaries).
    /// </summary>
    public class D28Day3HashTests
    {
        [Test]
        public void C1_DayEndHashes_EqualBuildB1_Day3Included()
        {
            var spec = HeuristicRun.FromArgs(new Dictionary<string, string> { ["scenario"] = "developed3,stock:2", ["needmask"] = "FFF", ["days"] = "4" }, 900001, "heuristic", 4);
            var got = new List<string>();
            spec.AfterTick = (sim, t) => { if ((t + 1) % sim.State.Setup.TicksPerDay == 0) got.Add(sim.StateHash().ToString("x16")); };
            HeuristicRun.Run(spec);
            TestContext.WriteLine("C1 day-end hashes: " + string.Join(", ", got));
            // Set C (owner D29, catalogue commit e4a291c: bread 800, wheat 6 a tended plot, labour halved on 1029/11029/1110/1051) moved
            // all four from B1's values (8942737, research --preset C1 --seed 900001 --hash-every 1): 97ff838c2d0a3db6,
            // cfd51207d9a9f5c2, 08e31a1e4be09a2a, 2afb1f0130956e95 -> the values below (re-pinned on d28-phase3 after e4a291c).
            // D30 WP1 carry-sized TAKE mask (runner default) moved all four: a2ab29e805ab39b4, 9956381d589349c5, b7de507663d7695d,
            // 457a3e66c4c7296a -> the values below; --take-mask whole reproduces the set C values (R151, D30_MECHANICS.md).
            // D30 catalogue A batch 1 (ranged: Shoot rows, the supplement arrow and its recipe) moved all four: eb0c6e022a763b64,
            // a41d6b4dd7e4aaf2, 3d937bbbee4093f9, 805bd8ba219fa7df -> the values below.
            // D30 WP2 reference policy default (R160) moved all four: 0470941b2539cdb1, cbf6d93ffe4424a5, dd551b4a0be0c33f, 6bd607df04afc328
            // -> the values below (on f88ffc8 the same step was eb0c6e022a763b64.. -> 62390f17ce7affc9..); --policy legacy keeps the old run.
            // D30 WP1 explicit food accounting (runner default) and the R161 ration batch (11030, 21030: 2 inputs) moved all four:
            // 27627f04e898899b, 8b8c46995b0235e9, 18cdac4604b3eb48, 42ec446737eb1410 -> the values below (D30_MECHANICS.md).
            CollectionAssert.AreEqual(new[] { "6cac749b3c78b3e7", "40ffae2e1865b0f3", "fc14d8db66148aec", "d6d427e675fff12b" }, got); // R162 (D30 catalogue B, Coast designs may stand on a water point): a scenario change, the scenario builder sites through the same rule and now places berths; developed3 seed 900001 gains a shipyard and 110 of 276 building positions shift: 3cff1fc8ec234d1b, b83e87e68bad29b8, b18f2b555bee8cf6, e4ee85b921e8282d -> 6cac749b3c78b3e7, 40ffae2e1865b0f3, fc14d8db66148aec, d6d427e675fff12b; catalogue A job 3: market BLD-036 building and rows, memorial stone rows: 22b200145aa158c7, 2415682c173986f0, f3891ba9bba9750e, 8db7196c438e95b0 -> these; D30 WP4 blow by body (age stage and health) is the runner default; --blow-by-body 0 reproduces the previous value (R151 C1/C6 on a9068d7c): a60a0da6a73a31aa, 01209e1c53b1e68d, 28260fea281ae144, 8468b64d03bf2534 -> 22b200145aa158c7, 2415682c173986f0, f3891ba9bba9750e, 8db7196c438e95b0; D30 BRAIN checkpoint 3 on b3b80c04 (reference policy: CropPays, made food first, SpoilSaving, deposit food at the seed plot, crop cover; --policy legacy and OldDefault unchanged): f478c2a6ed0a0dc1, 817e72cc4784020a, d11c9de664523f41, 20e9349b1c2251a6 -> a60a0da6a73a31aa, 01209e1c53b1e68d, 28260fea281ae144, 8468b64d03bf2534; D30 catalogue B merged on a56d117b (ferry, ship, port, ferry yard, shipyard, fish basin, living fish rows and recipes 1073/1074/1086; the cattle draught row at the farm; passengers; shearing keeps the sheep): 931e068418decda4, 5c95575c7776111d, 71c4ff2255220918, 5802b5bde05cd41a -> f478c2a6ed0a0dc1, 817e72cc4784020a, d11c9de664523f41, 20e9349b1c2251a6; D30 catalogue A merged on 54e1e72e (batches 2-4 and the hunting spear forage tool row): 8939ec8a48a15bf5, 92ff42fc85a70ceb, 7f88402b519430c9, eb325b5f64e9ccb9 -> these
        }

        [Test]
        public void FoldedMapHash_EqualsDenseWalk_Randomised()
        {
            var r = new Random(20261204);
            int ps = NodeMap<int>.PageSize;
            for (int trial = 0; trial < 300; trial++)
            {
                int count = r.Next(4) switch { 0 => r.Next(1, 3 * ps), 1 => ps * r.Next(1, 40) + r.Next(-1, 2), 2 => r.Next(1, 5000), _ => 47961 };
                if (count < 1) count = 1;
                var m = new HeuristicMind { Id = trial, P = new HeuristicPersonality() };
                m.NewMaps(count);
                var t = new sbyte[count]; var p = new byte[count]; var v = new long[count];
                for (int i = 0; i < count; i++) t[i] = -1;
                int writes = r.Next(0, 3) == 0 ? 0 : r.Next(1, Math.Min(count, 400) + 1);
                for (int k = 0; k < writes; k++)
                {
                    // runs of writes (a page filled, a run ending on a page boundary), defaults written back, values other than 0 / -1
                    int start = r.Next(count), len = r.Next(3) == 0 ? r.Next(1, 2 * ps + 2) : 1;
                    for (int n = start; n < Math.Min(count, start + len); n++)
                    {
                        sbyte tv = (sbyte)(r.Next(4) == 0 ? -1 : r.Next(-2, 9));
                        byte pv = (byte)(r.Next(4) == 0 ? 0 : r.Next(0, 3));
                        long vv = r.Next(4) == 0 ? 0 : r.Next(3) == 0 ? -1 : r.Next(1, 1 << 20) * (long)r.Next(1, 4000);
                        t[n] = tv; m.Terrain[n] = tv; p[n] = pv; m.Passable[n] = pv; v[n] = vv; m.Visited[n] = vv;
                    }
                }
                var dense = new StateHasher(); dense.Add(trial);
                foreach (var x in t) dense.Add(x); foreach (var x in p) dense.Add(x); foreach (var x in v) dense.Add(x);
                var fast = new StateHasher(); fast.Add(trial); m.AddMaps(ref fast);
                var slow = new StateHasher(); slow.Add(trial); m.AddMapsNodeByNode(ref slow);
                Assert.AreEqual(dense.Value, slow.Value, "walk, trial " + trial + " count " + count);
                Assert.AreEqual(dense.Value, fast.Value, "folded, trial " + trial + " count " + count);
            }
            // AddRepeat against Add for random values and run lengths, after random prefixes
            for (int trial = 0; trial < 2000; trial++)
            {
                long val = r.Next(5) switch { 0 => 0, 1 => -1, 2 => r.Next(-3, 4), 3 => (long)r.Next() << r.Next(0, 32), _ => -(long)r.Next() };
                long n = r.Next(3) == 0 ? r.Next(0, 5) : r.Next(0, 3000);
                var a = new StateHasher(); var b = new StateHasher();
                for (int i = r.Next(3); i > 0; i--) { long x = r.Next() - (long)r.Next(); a.Add(x); b.Add(x); }
                for (long i = 0; i < n; i++) a.Add(val);
                b.AddRepeat(val, n);
                a.Add(trial); b.Add(trial);
                Assert.AreEqual(a.Value, b.Value, "AddRepeat " + val + " x " + n);
            }
        }
    }
}
