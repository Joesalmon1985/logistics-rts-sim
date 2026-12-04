using System;
using System.Collections.Generic;
using God.Train.Heuristic;
using God.Train.Research;
using God.Train.Live;
using NUnit.Framework;

namespace God.Runner.Tests
{
    /// <summary>
    /// D28 E5 stage 3: the Unity live view runs the real simulation. A world built and stepped through <see cref="LiveRun"/> (the
    /// entry point the Unity LiveSim calls) reaches the same day-1 state hash as <c>god-train heuristic</c>
    /// (<see cref="HeuristicRun.Run"/>) of the same world and seed.
    /// </summary>
    public class LiveRunEquivalenceTests
    {
        private static ulong Live(string world, long seed, int ticks)
        {
            var run = LiveRun.Start(world, seed);
            Assert.AreEqual(0, run.Tick);
            for (int t = 0; t < ticks; t++) run.Step();
            Assert.AreEqual(ticks, run.Tick);
            return run.StateHash();
        }

        private static ulong GodTrain(Dictionary<string, string> args, long seed, int days)
        {
            var a = new Dictionary<string, string>(args, StringComparer.Ordinal) { ["days"] = days.ToString() };
            var r = HeuristicRun.Run(HeuristicRun.FromArgs(a, seed, "heuristic"));
            return r.Hash;
        }

        [Test]
        public void Live_Developed3_Day1_HashEqualsGodTrainHeuristic()
        {
            var args = new Dictionary<string, string>(Presets.Expand("developed3"), StringComparer.Ordinal);
            Assert.AreEqual("developed3,stock:2", args["scenario"]);
            ulong live = Live("developed3", 900001, 1200);
            ulong train = GodTrain(args, 900001, 1);
            TestContext.WriteLine("developed3 seed 900001 day 1: live " + live.ToString("x16") + ", god-train heuristic " + train.ToString("x16"));
            Assert.AreEqual(train, live);
        }

        [Test]
        public void Live_SmallWilderness_Day1_HashEqualsGodTrainHeuristic()
        {
            var args = new Dictionary<string, string>(StringComparer.Ordinal) { ["needmask"] = "FFF", ["tribes"] = "2", ["persons"] = "12" };
            CollectionAssert.AreEquivalent(args, LiveRun.ArgsOf("small"));
            ulong live = Live("small", 900001, 1200);
            ulong train = GodTrain(args, 900001, 1);
            TestContext.WriteLine("small (2x12 wilderness) seed 900001 day 1: live " + live.ToString("x16") + ", god-train heuristic " + train.ToString("x16"));
            Assert.AreEqual(train, live);
        }

        [Test]
        public void Live_StartIsTheBenchAndResearchWorld()
        {
            var spec = LiveRun.SpecOf("developed3", 900001);
            Assert.AreEqual(LiveRun.Start("developed3", 900001).StateHash(), God.Train.Bench.BenchCommand.Build(spec).StateHash());
        }
    }
}
