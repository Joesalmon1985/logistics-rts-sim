using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using God.Sim;
using God.Sim.Population;
using God.Train.Heuristic;
using God.Train.Research;
using Newtonsoft.Json;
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

        [TestCase("developed3", 900001L, 3, "release")]
        [TestCase("developed3", 1234L, 3, "release")]
        [TestCase("developed3", 77L, 3, "release")]
        [TestCase("wilderness", 900001L, 4, "release")]
        [TestCase("wilderness", 1234L, 4, "release")]
        [TestCase("wilderness", 77L, 4, "release")]
        [TestCase("scarcity", 900001L, 4, "release")]
        [TestCase("scarcity", 1234L, 4, "release")]
        [TestCase("scarcity", 77L, 4, "release")]
        [TestCase("developed3", 900001L, 3, "overlay")]
        [TestCase("wilderness", 1234L, 4, "overlay")]
        [TestCase("scarcity", 77L, 4, "overlay")]
        [TestCase("developed3", 1234L, 3, "both")]
        [TestCase("wilderness", 77L, 4, "both")]
        [TestCase("scarcity", 900001L, 4, "both")]
        public void Release_KeepsTheLiveHash_AtEveryDayEnd(string world, long seed, int days, string mode)
        {
            // mode: "release" (--release-dead 1), "overlay" (--overlay 0, A2) or "both" (the research default)
            bool rel = mode != "overlay", noOv = mode != "release";
            var a = World(world);
            var b = new Dictionary<string, string>(a);
            if (rel) b["release-dead"] = "1";
            if (noOv) b["overlay"] = "0";
            var off = ResearchWorld.Build(HeuristicRun.FromArgs(new Dictionary<string, string>(a), seed, "heuristic", days));
            var on = ResearchWorld.Build(HeuristicRun.FromArgs(b, seed, "heuristic", days));
            int tpd = off.State.Setup.TicksPerDay;
            Func<GodSim, ulong> H = sim => mode == "overlay" ? sim.HashWithoutOverlays() : sim.LiveHash(-1, noOv);
            Assert.AreEqual(0, off.State.Population.ReleaseDeadAfterTicks);
            Assert.AreEqual(rel ? tpd : 0, on.State.Population.ReleaseDeadAfterTicks);
            Assert.AreEqual(noOv, on.State.Unification.OverlayOff);
            if (!noOv) Assert.AreEqual(off.StateHash(), on.StateHash(), "the same world at the start");
            else Assert.AreEqual(0, on.State.Unification.Overlays.Count, "the founders' overlays are dropped");
            Assert.AreEqual(H(off), H(on), "the same world at the start, overlays aside");
            Assert.AreEqual(off.StateHash(), off.LiveHash(), "with nobody long dead the live hash is the state hash");
            var evOff = new List<SimEvent>(); var evOn = new List<SimEvent>();
            long end = (long)days * tpd;
            int culled = 0, events = 0, deadTargets = 0;
            var deadIds = new HashSet<int>();
            for (long t = 0; t < end; t++)
            {
                off.Step(1); evOff.Clear(); off.DrainInto(evOff);
                on.Step(1); evOn.Clear(); on.DrainInto(evOn);
                // the event stream (every decision, control, birth, death, message ...) is the same, event for event
                Assert.AreEqual(evOff.Count, evOn.Count, "events at tick " + (t + 1));
                for (int i = 0; i < evOff.Count; i++)
                {
                    string x = evOff[i].GetType().Name + JsonConvert.SerializeObject(evOff[i], SaveFile.Settings), y = evOn[i].GetType().Name + JsonConvert.SerializeObject(evOn[i], SaveFile.Settings);
                    if (x != y) Assert.AreEqual(x, y, world + " seed " + seed + " " + mode + ": event " + i + " at tick " + (t + 1));
                    if (evOff[i] is God.Sim.Unified.ControlApplied ca && ca.TargetKind == God.Sim.Unified.TargetKind.Npc && deadIds.Contains(ca.TargetId)) deadTargets++;
                }
                events += evOff.Count;
                if (t + 1 == 300) { culled += Cull(off, 4, 1); Cull(on, 4, 1); }
                if (t + 1 == 1500) { culled += Cull(off, 6, 2); Cull(on, 6, 2); }
                foreach (var n in off.State.Population.Npcs) if (!n.Alive && n.DiedTick <= off.State.Tick - tpd) deadIds.Add(n.Id);
                if ((t + 1) % tpd == 0)
                    Assert.AreEqual(H(off).ToString("x16"), H(on).ToString("x16"), world + " seed " + seed + " " + mode + ": live hash at the end of day " + (t + 1) / tpd);
            }
            var po = off.State.Population; var pn = on.State.Population; var uo = off.State.Unification; var un = on.State.Unification;
            int released = pn.Npcs.Count(n => n.Released);
            // relationships: what the living minds hold about people who are now long dead (released when release is on)
            int refs = 0;
            foreach (var m in un.HMinds)
            {
                if (!pn.Find(m.Id).Alive) continue;
                foreach (int id in deadIds)
                {
                    if (m.Familiar.ContainsKey(id)) refs++;
                    if (m.Grudge.ContainsKey(id)) refs++;
                    if (m.Trust.ContainsKey(id)) refs++;
                    if (m.ToldTo.ContainsKey(id)) refs++;
                    if (m.Bond == id || m.Ward == id) refs++;
                }
                foreach (var x in m.Memory) if (x.Kind == God.Sim.Unified.TargetKind.Npc && deadIds.Contains(x.Id)) refs++;
                foreach (var d in m.Deals) if (deadIds.Contains(d.Partner)) refs++;
            }
            TestContext.WriteLine($"{world} seed {seed} {mode}: culled {culled}, dead {pn.Npcs.Count(n => !n.Alive)}, released {released}, minds {uo.HMinds.Count} -> {un.HMinds.Count}, overlays {uo.Overlays.Count} -> {un.Overlays.Count}, events {events}, controls on the long dead {deadTargets}, living minds' entries on the long dead {refs}, hash {H(on):x16}");
            Assert.Greater(refs, 0, "living minds still hold entries about the long dead (the relationships part of the proof is exercised)");
            Assert.AreEqual(0, po.Npcs.Count(n => n.Released), "release off releases nobody");
            Assert.AreNotEqual(off.StateHash(), on.StateHash(), "the tombstones (or the missing overlays) are in the state hash");
            if (noOv) Assert.AreEqual(0, un.Overlays.Count, "no overlay store was made");
            if (!rel) Assert.AreEqual(0, released);
            else
            {
                Assert.Greater(released, 0, "the run released someone");
                foreach (var n in pn.Npcs.Where(n => n.Released))
                {
                    Assert.IsFalse(n.Alive);
                    Assert.LessOrEqual(n.DiedTick, on.State.Tick - tpd, "released no earlier than a day after death");
                    Assert.IsNull(un.MindOf(n.Id)); Assert.IsNull(un.OverlayOf(n.Id)); Assert.IsNull(un.PersonOf(n.Id)?.Brain);
                    Assert.IsTrue(n.Carry.All(l => l.Empty), "T7: a dead body carries nothing");
                    var o = po.Find(n.Id);
                    Assert.AreEqual(o.Node, n.Node); Assert.AreEqual(o.Faction, n.Faction); Assert.AreEqual(o.Stage, n.Stage); Assert.AreEqual(o.DiedTick, n.DiedTick);
                    Assert.AreEqual(JsonConvert.SerializeObject(o.Life, SaveFile.Settings), JsonConvert.SerializeObject(n.Life, SaveFile.Settings), "the life record (genome, phenotype, parents) is kept");
                    var om = uo.MindOf(n.Id);
                    Assert.AreEqual(om != null, un.PersonalityOf(n.Id, out var p), "the personality of a released mind is kept");
                    if (om != null) Assert.AreEqual(ResearchRunner.Personality(om.P), ResearchRunner.Personality(p));
                }
            }
            Assert.AreEqual(JsonConvert.SerializeObject(po.Pedigree, SaveFile.Settings), JsonConvert.SerializeObject(pn.Pedigree, SaveFile.Settings), "the pedigree is kept");
            var bad = new List<string>(); God.Sim.Unified.UnifiedInvariants.Check(on.State, bad);
            var badOff = new List<string>(); God.Sim.Unified.UnifiedInvariants.Check(off.State, badOff);
            CollectionAssert.AreEqual(badOff, bad, "the invariants report the same");
            // negative control: the hash sees a change to a living person
            var alive = pn.Npcs.First(n => n.Alive);
            alive.Health++; Assert.AreNotEqual(H(off), H(on), "a living person's change shows"); alive.Health--;
            Assert.AreEqual(H(off), H(on));
            // a save of the released world loads to the same state
            var back = SaveFile.FromJson(SaveFile.From(on).ToJson()).ToSim();
            Assert.AreEqual(on.StateHash(), back.StateHash());
            Assert.AreEqual(H(on), H(back));
        }
        // ---------------- the research runner: defaults, run.json, byte-equal files, checkpoint and resume ----------------

        private static readonly string[] Runner = { "--tribes", "6", "--needmask", "FFF", "--days", "12", "--stats-every", "5", "--hash-every", "1", "--live-hash-every", "1", "--quiet", "1" };

        private static Dictionary<string, string> Args(string outDir, params string[] more)
        {
            var d = new Dictionary<string, string>(StringComparer.Ordinal);
            var all = Runner.Concat(more).ToArray();
            for (int i = 0; i < all.Length; i += 2) d[all[i].Substring(2)] = all[i + 1];
            d["out"] = outDir;
            return d;
        }

        private static ResearchRunner RunIn(Dictionary<string, string> a) { var r = ResearchRunner.FromArgs(a); r.Run(); return r; }

        private static void Exec(string args)
        {
            string dll = typeof(ResearchRunner).Assembly.Location;
            var psi = new System.Diagnostics.ProcessStartInfo("dotnet", "\"" + dll + "\" " + args) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
            using (var p = System.Diagnostics.Process.Start(psi))
            {
                string o = p.StandardOutput.ReadToEnd(), e = p.StandardError.ReadToEnd(); p.WaitForExit();
                Assert.AreEqual(0, p.ExitCode, args + "\n" + o + "\n" + e);
            }
        }

        private static readonly string[] Files = ResearchRunner.DeterministicFiles.Concat(new[] { "events_tail.jsonl" }).ToArray();

        /// <summary>The live column of live_hashes.csv (day, tick, live hash): the long dead and the overlay stores left out.</summary>
        private static List<string> LiveColumn(string dir) => File.ReadAllLines(Path.Combine(dir, ResearchRunner.LiveHashFile)).Skip(1).Select(l => string.Join(",", l.Split(',').Take(3))).ToList();

        /// <summary>
        /// Twelve wilderness days of 6 x 12 (natural deaths on days 5 and 9 (tick 5851, a mother in childbirth; tick 10051, a newborn),
        /// births from day 4). The research default (release on, overlay off) against <c>--release-dead 0 --overlay 1</c> (the old run):
        /// lineage (births with both fathers, genomes, generations; deaths with personality, strikes, knowledge), statistics, events
        /// and population files byte-equal and the live hash equal at every day end. Recorded in run.json. Then resumed in a fresh
        /// process from a checkpoint at a day boundary (day 7, after the first release) and mid-day inside the grace period of the
        /// second death (tick 10500: died 10051, released at 11251): each equals the continuous default run file for file (state hashes
        /// included) and the old run on the live hash and every file but the state hashes.
        /// </summary>
        [Test]
        public void Research_DefaultReleasesAndDropsTheOverlay_SameFiles_AndResumesInAFreshProcess()
        {
            string old = TestUtil.TempDir("d28-rel-old"), on = TestUtil.TempDir("d28-rel-on"), day = TestUtil.TempDir("d28-rel-day"), mid = TestUtil.TempDir("d28-rel-mid");
            try
            {
                var rOld = RunIn(Args(old, "--release-dead", "0", "--overlay", "1"));
                var rOn = RunIn(Args(on));
                Assert.AreEqual("1", rOn.SpecArgs["release-dead"]); Assert.AreEqual("0", rOn.SpecArgs["overlay"]);
                Assert.IsTrue(rOn.Sim.State.Unification.OverlayOff);
                Assert.AreEqual(0, rOn.Sim.State.Unification.Overlays.Count);
                var released = rOn.Sim.State.Population.Npcs.Where(n => n.Released).Select(n => n.Id).ToList();
                Assert.Greater(released.Count, 0, "someone was released");
                foreach (var f in Files)
                {
                    if (f == "hashes.csv") continue; // the full state hash differs by the tombstones and the overlays
                    CollectionAssert.AreEqual(File.ReadAllBytes(Path.Combine(old, f)), File.ReadAllBytes(Path.Combine(on, f)), "default vs old run: " + f);
                }
                CollectionAssert.AreEqual(LiveColumn(old), LiveColumn(on), "the live hash at every day end");
                var rj = File.ReadAllText(Path.Combine(on, "run.json"));
                StringAssert.Contains("\"release-dead\": \"1\"", rj); StringAssert.Contains("\"overlay\": \"0\"", rj);
                // the death records of the released were written whole (before release): personality, behaviour, knowledge, strikes
                var deaths = File.ReadAllLines(Path.Combine(on, "lineage.jsonl")).Where(l => l.Contains("\"k\":\"D\"")).ToList();
                Assert.AreEqual(2, deaths.Count);
                foreach (var l in deaths) { StringAssert.Contains("\"pheno\"", l); StringAssert.Contains("\"known\"", l); StringAssert.Contains("\"strikes\"", l); }
                StringAssert.Contains("\"pers\"", deaths[0]); // the adult had a mind; the newborn never decided

                string common = string.Join(" ", Runner);
                Exec("research " + common + " --out \"" + day + "\" --checkpoint-ticks 8400 --stop-at-tick 8400");
                Exec("research --resume \"" + Path.Combine(day, "checkpoints", ResearchCheckpoint.NameFor(8400, true)) + "\"");
                Exec("research " + common + " --out \"" + mid + "\" --checkpoint-ticks 10500 --stop-at-tick 10500");
                var env = ResearchCheckpoint.ReadEnvelope(Path.Combine(mid, "checkpoints", ResearchCheckpoint.NameFor(10500, true)));
                Exec("research --resume \"" + Path.Combine(mid, "checkpoints", ResearchCheckpoint.NameFor(10500, true)) + "\"");
                foreach (var dir in new[] { day, mid })
                {
                    foreach (var f in Files)
                    {
                        CollectionAssert.AreEqual(File.ReadAllBytes(Path.Combine(on, f)), File.ReadAllBytes(Path.Combine(dir, f)), "resumed vs continuous default (" + dir + "): " + f);
                        if (f != "hashes.csv") CollectionAssert.AreEqual(File.ReadAllBytes(Path.Combine(old, f)), File.ReadAllBytes(Path.Combine(dir, f)), "resumed vs old run (" + dir + "): " + f);
                    }
                    CollectionAssert.AreEqual(LiveColumn(old), LiveColumn(dir), "resumed vs old run: live hash (" + dir + ")");
                    CollectionAssert.AreEqual(LiveColumn(on), LiveColumn(dir));
                }
                Assert.AreEqual("1", env.SpecArgs["release-dead"]); Assert.AreEqual("0", env.SpecArgs["overlay"]);
            }
            finally { TestUtil.Cleanup(old); TestUtil.Cleanup(on); TestUtil.Cleanup(day); TestUtil.Cleanup(mid); }
        }

        /// <summary>The overlay switch is refused for a brain that reads the overlay (the mixed heuristic + trained population).</summary>
        [Test]
        public void OverlayOff_IsRefusedForTheMixedBrain()
        {
            var spec = HeuristicRun.FromArgs(new Dictionary<string, string> { ["tribes"] = "1", ["days"] = "1", ["overlay"] = "0" }, 900001, "mixed", 1);
            Assert.Throws<ArgumentException>(() => HeuristicRun.Run(spec));
            Assert.Throws<ArgumentException>(() => HeuristicRun.FromArgs(new Dictionary<string, string> { ["overlay"] = "2" }, 1, "heuristic"));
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
