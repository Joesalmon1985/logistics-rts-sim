namespace God.Sim.Unified
{
    /// <summary>UN8a's rows of the event catalogue (contracts 23.12, block 1300-1319, domain Conflict). OWNER: UN8a (P5 minimal combat).</summary>
    public static partial class UnifiedEvents
    {
        // A property (not a field), so the concatenation never depends on the initialisation order of partial files.
        private static ReadOnlyArray<EventInfo> UN8a => new ReadOnlyArray<EventInfo>(
            new EventInfo(typeof(Struck), 1300, 1, TelemetryDomain.Conflict, EventCatalog.Generic, false,
                "a USE strike landed: damage taken, killed or not (intended table fact_strike)"));
    }

    /// <summary>1300: <see cref="Actor"/> struck <see cref="Target"/> with <see cref="Ware"/> (0 = empty hand) for <see cref="Damage"/> micro health.</summary>
    public sealed class Struck : DomainEvent
    {
        public int Actor, Target;
        public short Ware, Attack;
        public int Damage, HealthAfter;
        public bool Killed;
        public ControlOrigin Origin;
    }
}
