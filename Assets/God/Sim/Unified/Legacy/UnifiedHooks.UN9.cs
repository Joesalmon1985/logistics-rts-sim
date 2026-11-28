using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>UN9's slots of the unified dispatch sites: the compulsion goal driver in the person tick (after action progress, before UN6's decision).</summary>
    public static partial class UnifiedHooks
    {
        static partial void PersonTickUN9(GodState s, EventBuffer ev, Npc npc) => CompulsionDriver.Tick(s, ev, npc);
    }
}
