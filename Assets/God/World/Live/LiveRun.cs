using System;
using System.Collections.Generic;
using God.Sim;
using God.Train.Heuristic;
using God.Train.Research;

namespace God.Train.Live
{
    /// <summary>
    /// D28 E5 stage 3: the one entry point the Unity live view uses to run the unified simulation. It builds the world with
    /// <see cref="RunSetup.Build"/> from a run spec parsed by <see cref="RunSetup.FromArgs"/> (the parser and the setup
    /// <c>god-train heuristic</c>, <c>bench</c> and <c>research</c> use) and steps it with <c>GodSim.Step(1)</c>, draining the
    /// events after each tick as the heuristic run does. Nothing here changes state except that one step call; the brain is the
    /// game's own (the hand-written heuristic, <c>Brain.Kind = Heuristic</c>). Equal state hashes with <c>HeuristicRun.Run</c> of
    /// the same spec are tested in <c>LiveRunEquivalenceTests</c> (God.Runner.Tests).
    /// </summary>
    public sealed class LiveRun
    {
        /// <summary>The worlds the live view offers: name, what it is. A name is a research preset (<see cref="Presets"/>) or "small".</summary>
        public static readonly IReadOnlyList<(string name, string what)> Worlds = new[]
        {
            ("developed3", "3 developed factions x 75 (225 persons)"),
            ("wilderness", "no scenario, 6 tribes x 75 (450 persons)"),
            ("small", "no scenario, 2 tribes x 12 (24 persons)"),
        };

        public const long DefaultSeed = 900001;

        public readonly string World;
        public readonly HRunSpec Spec;
        public readonly GodSim Sim;
        private readonly List<SimEvent> _events = new List<SimEvent>(1024);

        private LiveRun(string world, HRunSpec spec, GodSim sim) { World = world; Spec = spec; Sim = sim; }

        /// <summary>The run-spec options of a world: "small" is 2 tribes x 12, all needs; any other name is a preset expression.</summary>
        public static Dictionary<string, string> ArgsOf(string world)
        {
            if (string.IsNullOrEmpty(world)) world = "developed3";
            if (world == "small") return new Dictionary<string, string>(StringComparer.Ordinal) { ["needmask"] = "FFF", ["tribes"] = "2", ["persons"] = "12" };
            return new Dictionary<string, string>(Presets.Expand(world), StringComparer.Ordinal);
        }

        /// <summary>The run spec of a world and seed, parsed as <c>god-train heuristic --preset world --seed seed</c> parses it.</summary>
        public static HRunSpec SpecOf(string world, long seed) => RunSetup.FromArgs(ArgsOf(world), seed, "heuristic");

        /// <summary>Builds the world (before tick 1).</summary>
        public static LiveRun Start(string world, long seed)
        {
            var spec = SpecOf(world, seed);
            return new LiveRun(string.IsNullOrEmpty(world) ? "developed3" : world, spec, RunSetup.Build(spec));
        }

        public GodState State => Sim.State;
        public long Tick => Sim.State.Tick;
        public int TicksPerDay => Sim.State.Setup.TicksPerDay;

        /// <summary>One tick: <c>Sim.Step(1)</c>, then the tick's events are drained (and handed to <paramref name="sink"/>, read-only).</summary>
        public void Step(Action<IReadOnlyList<SimEvent>> sink = null)
        {
            Sim.Step(1);
            _events.Clear();
            Sim.DrainInto(_events);
            sink?.Invoke(_events);
        }

        public ulong StateHash() => Sim.StateHash();
    }
}
