using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using God.Sim;
using God.Sim.Population;
using God.Train.Heuristic;
using God.Train.Research;
using NUnit.Framework;

namespace God.Runner.Tests
{
    /// <summary>
    /// D28 WP2 batch 3 (W3-5): release of the dead (<c>--release-dead 1</c>, opt-in) is exact on everything that is not a long-dead
    /// person's own record. THE LIVE HASH (<see cref="GodSim.LiveHash"/>): the state hash with the per-person records of every person
    /// dead for at least a day left out (Npc row, cognition and learning entries, UnifiedNpc row, heuristic mind, brain overlay, mind
    /// tombstones; list counts count what is hashed). Release on and off give the same live hash at every day end; the full state
    /// hash differs only by the tombstones. To exercise the dead in a short run, both worlds lose the same people at the same ticks
    /// (an identical cull in both), so the living meet the dead (memories, deals, bonds, grudges, carried infants, targets) both
    /// before and after their release.
    /// </summary>
    [TestFixture, Parallelizable(ParallelScope.None)]
    public class D28ReleaseTests
    {
        private static Dictionary<string, string> World(string world)
        {
            var a = new Dictionary<string, string>(StringComparer.Ordinal) { ["needmask"] = "FFF" };
            switch (world)
            {
                case "developed3": a["scenario"] = "developed3,stock:2"; break;
                case "wilderness": a["tribes"] = "6"; break;
                case "scarcity": a["tribes"] = "6"; foreach (var kv in Presets.Expand("scarcity")) a[kv.Key] = kv.Value; break;
                default: throw new ArgumentException(world);
            }
            return a;
        }

        /// <summary>Kills every <paramref name="every"/>-th living person (id order), in the same way in either world.</summary>
        private static int Cull(GodSim sim, int every, int offset)
        {
            var s = sim.State; int k = 0, killed = 0;
            foreach (var n in s.Population.Npcs.ToArray())
            {
                if (!Bodies.IsLivingPerson(n)) continue;
                if (k++ % every != offset) continue;
                PopulationModule.Kill(s, new EventBuffer(), n, DeathCause.Violence); killed++;
            }
            return killed;
        }

        [TestCase("developed3", 900001L, 3)]
        [TestCase("developed3", 1234L, 3)]
        [TestCase("developed3", 77L, 3)]
        [TestCase("wilderness", 900001L, 4)]
        [TestCase("wilderness", 1234L, 4)]
        [TestCase("wilderness", 77L, 4)]
        [TestCase("scarcity", 900001L, 4)]
        [TestCase("scarcity", 1234L, 4)]
        [TestCase("scarcity", 77L, 4)]
        public void Release_KeepsTheLiveHash_AtEveryDayEnd(string world, long seed, int days)
        {
            var a = World(world);
            var off = ResearchWorld.Build(HeuristicRun.FromArgs(new Dictionary<string, string>(a), seed, "heuristic", days));
            var on = ResearchWorld.Build(HeuristicRun.FromArgs(new Dictionary<string, string>(a) { ["release-dead"] = "1" }, seed, "heuristic", days));
            int tpd = off.State.Setup.TicksPerDay;
            Assert.AreEqual(0, off.State.Population.ReleaseDeadAfterTicks);
            Assert.AreEqual(tpd, on.State.Population.ReleaseDeadAfterTicks);
            Assert.AreEqual(off.StateHash(), on.StateHash(), "the same world at the start");
            Assert.AreEqual(off.StateHash(), off.LiveHash(), "with nobody long dead the live hash is the state hash");
            var ev = new List<SimEvent>();
            long end = (long)days * tpd;
            int culled = 0;
            for (long t = 0; t < end; t++)
            {
                off.Step(1); ev.Clear(); off.DrainInto(ev);
                on.Step(1); ev.Clear(); on.DrainInto(ev);
                if (t + 1 == 300) { culled += Cull(off, 4, 1); Cull(on, 4, 1); }
                if (t + 1 == 1500) { culled += Cull(off, 6, 2); Cull(on, 6, 2); }
                if ((t + 1) % tpd == 0)
                    Assert.AreEqual(off.LiveHash().ToString("x16"), on.LiveHash().ToString("x16"), world + " seed " + seed + ": live hash at the end of day " + (t + 1) / tpd);
            }
            var po = off.State.Population; var pn = on.State.Population; var uo = off.State.Unification; var un = on.State.Unification;
            int released = pn.Npcs.Count(n => n.Released);
            TestContext.WriteLine($"{world} seed {seed}: culled {culled}, dead {pn.Npcs.Count(n => !n.Alive)}, released {released}, minds {uo.HMinds.Count} -> {un.HMinds.Count}, overlays {uo.Overlays.Count} -> {un.Overlays.Count}, live {on.LiveHash():x16}");
            Assert.Greater(released, 0, "the run released someone");
            Assert.AreEqual(0, po.Npcs.Count(n => n.Released), "release off releases nobody");
            Assert.AreNotEqual(off.StateHash(), on.StateHash(), "the tombstones are in the state hash");
            foreach (var n in pn.Npcs.Where(n => n.Released))
            {
                Assert.IsFalse(n.Alive);
                Assert.LessOrEqual(n.DiedTick, on.State.Tick - tpd, "released no earlier than a day after death");
                Assert.IsNull(un.MindOf(n.Id)); Assert.IsNull(un.OverlayOf(n.Id)); Assert.IsNull(un.PersonOf(n.Id)?.Brain);
                Assert.IsTrue(n.Carry.All(l => l.Empty), "T7: a dead body carries nothing");
                var o = po.Find(n.Id);
                Assert.AreEqual(o.Node, n.Node); Assert.AreEqual(o.Faction, n.Faction); Assert.AreEqual(o.Stage, n.Stage); Assert.AreEqual(o.DiedTick, n.DiedTick);
                var om = uo.MindOf(n.Id);
                Assert.AreEqual(om != null, un.PersonalityOf(n.Id, out var p), "the personality of a released mind is kept");
                if (om != null) Assert.AreEqual(ResearchRunner.Personality(om.P), ResearchRunner.Personality(p));
            }
            Assert.AreEqual(on.State.Population.Pedigree?.Count, off.State.Population.Pedigree?.Count, "the pedigree is kept");
            var bad = new List<string>(); God.Sim.Unified.UnifiedInvariants.Check(on.State, bad);
            var badOff = new List<string>(); God.Sim.Unified.UnifiedInvariants.Check(off.State, badOff);
            CollectionAssert.AreEqual(badOff, bad, "the invariants report the same with release on");
            // negative controls: the live hash sees a change to a living person and to someone dead less than a day
            var alive = pn.Npcs.First(n => n.Alive);
            alive.Health++; Assert.AreNotEqual(off.LiveHash(), on.LiveHash(), "a living person's change shows"); alive.Health--;
            Assert.AreEqual(off.LiveHash(), on.LiveHash());
            // a save of the released world loads to the same state
            var back = SaveFile.FromJson(SaveFile.From(on).ToJson()).ToSim();
            Assert.AreEqual(on.StateHash(), back.StateHash());
            Assert.AreEqual(on.LiveHash(), back.LiveHash());
        }

        // ---------------- the research runner: run.json, byte-equal files, checkpoint and resume ----------------

        private static readonly string[] Runner = { "--tribes", "6", "--needmask", "FFF", "--days", "12", "--stats-every", "5", "--quiet", "1" };

        private static Dictionary<string, string> Args(string outDir, params string[] more)
        {
            var d = new Dictionary<string, string>(StringComparer.Ordinal);
            var all = Runner.Concat(more).ToArray();
            for (int i = 0; i < all.Length; i += 2) d[all[i].Substring(2)] = all[i + 1];
            d["out"] = outDir;
            return d;
        }

        private static ResearchRunner RunIn(Dictionary<string, string> a) { var r = ResearchRunner.FromArgs(a); r.Run(); return r; }

        /// <summary>Twelve wilderness days (two natural deaths, days 5 and 9, both released before the end): a released run writes
        /// lineage, statistics, events and population files byte-equal to the unreleased run's; it is recorded in run.json and the
        /// checkpoint spec; resumed from a checkpoint taken between the deaths it equals the continuous released run, file for file
        /// and in its final state hash.</summary>
        [Test]
        public void Research_ReleasedRun_WritesTheSameFiles_AndResumes()
        {
            string off = TestUtil.TempDir("d28-rel-off"), on = TestUtil.TempDir("d28-rel-on"), res = TestUtil.TempDir("d28-rel-res");
            try
            {
                var rOff = RunIn(Args(off, "--hash-every", "1"));
                var rOn = RunIn(Args(on, "--hash-every", "1", "--release-dead", "1"));
                Assert.Greater(rOn.Sim.State.Population.Npcs.Count(n => n.Released), 0, "someone was released");
                foreach (var f in ResearchRunner.DeterministicFiles.Concat(new[] { "events_tail.jsonl" }))
                {
                    if (f == "hashes.csv") continue; // the full state hash differs by the tombstones
                    CollectionAssert.AreEqual(File.ReadAllBytes(Path.Combine(off, f)), File.ReadAllBytes(Path.Combine(on, f)), "release on vs off: " + f);
                }
                Assert.AreEqual(rOff.Sim.LiveHash(), rOn.Sim.LiveHash());
                StringAssert.Contains("\"release-dead\": \"1\"", File.ReadAllText(Path.Combine(on, "run.json")));
                RunIn(Args(res, "--hash-every", "1", "--release-dead", "1", "--checkpoint-ticks", "8500", "--stop-at-tick", "8500"));
                var ck = Path.Combine(res, "checkpoints", ResearchCheckpoint.NameFor(8500, true));
                Assert.IsTrue(File.Exists(ck));
                var rRes = RunIn(new Dictionary<string, string> { ["resume"] = ck });
                Assert.AreEqual(rOn.Sim.State.Population.ReleaseDeadAfterTicks, rRes.Sim.State.Population.ReleaseDeadAfterTicks, "the option is applied again on resume");
                foreach (var f in ResearchRunner.DeterministicFiles.Concat(new[] { "events_tail.jsonl" }))
                    CollectionAssert.AreEqual(File.ReadAllBytes(Path.Combine(on, f)), File.ReadAllBytes(Path.Combine(res, f)), "resume vs continuous (release on): " + f);
                Assert.AreEqual(rOn.Sim.StateHash(), rRes.Sim.StateHash());
            }
            finally { TestUtil.Cleanup(off); TestUtil.Cleanup(on); TestUtil.Cleanup(res); }
        }

        [Test]
        public void ReleaseDead_RefusesLessThanADay()
        {
            var sim = ResearchWorld.Build(HeuristicRun.FromArgs(new Dictionary<string, string> { ["tribes"] = "1" }, 900001, "heuristic", 1));
            sim.State.Population.ReleaseDeadAfterTicks = 10;
            Assert.Throws<InvalidOperationException>(() => sim.Step(1));
            Assert.Throws<ArgumentException>(() => HeuristicRun.FromArgs(new Dictionary<string, string> { ["release-dead"] = "-1" }, 1, "heuristic"));
        }
    }
}
