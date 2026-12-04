using Newtonsoft.Json;

namespace God.Sim
{
    /// <summary>
    /// D28 WP1: the phases of one tick a host profiler can time (the runner's <c>god-train bench</c>). Phases nest: a host that
    /// keeps a stack attributes to each phase only its own (exclusive) time. Systems other than the ones split here are
    /// <see cref="SystemBase"/> + their index in <c>GodSim.Systems</c>.
    /// </summary>
    public static class SimPhase
    {
        public const int Commands = 0,
            PopDay = 1, PopIndex = 2, Body = 3,
            Needs = 4, MotorPerson = 5, CombatPerson = 6, Compulsion = 7, Life = 8,
            Brain = 9, Sense = 10, Memory = 11, Overlay = 12, Planner = 13, Policy = 14, Path = 15, Submit = 16,
            World = 17, MotorTick = 18, Effects = 19, Interactions = 20, Sites = 21, Exchange = 22, Conflict = 23, Settlements = 24,
            SpatialRebuild = 25;
        public const int Count = 26;
        /// <summary>A whole system's own time (what its nested phases do not claim) is phase <c>SystemBase + index</c>.</summary>
        public const int SystemBase = 64;
        public static readonly ReadOnlyArray<string> Names = new ReadOnlyArray<string>(
            "commands", "population day start", "population index rebuild", "body (Body, account)",
            "needs (UN1)", "motor person tick (UN2)", "combat person tick (UN8)", "compulsion (UN9)", "life (S3 infants, nights, closeness)",
            "brain other (UN6 due, bookkeeping)", "perception (percept encode, legality)", "memory (judge, remember)", "overlay learning", "planner", "policy (heuristic decide)", "pathfinding (heuristic BFS)", "motor submit",
            "world tick (UN1: dice, materialise, forage, crops)", "motor tick (action progress)", "interaction effects (resolver: recipes, takes, use)", "interactions tick (UN3b reservations, workstations)", "sites (UN4 construction)", "exchange (UN7)", "conflict (UN8a)", "settlements (UB)",
            "spatial index rebuild");
    }

    /// <summary>
    /// D28 WP1: a host hook (the bench), never state. The sim calls <see cref="Enter"/> and <see cref="Exit"/> around a phase and
    /// never reads a clock itself; the host may time the calls. With no probe set (games, tests, every run but the bench's timed
    /// arm) nothing is called, and nothing the probe does can change the state: hashes are equal with and without it.
    /// </summary>
    public interface ISimProbe
    {
        void Enter(int phase);
        void Exit(int phase);
    }

    public sealed partial class GodState
    {
        /// <summary>D28 WP1: the host's phase probe (<see cref="ISimProbe"/>); not state: never saved (a property, and the save writes
        /// public fields only), hashed or read by a rule. Null in games.</summary>
        [JsonIgnore] public ISimProbe Probe { get; set; }
    }
}
