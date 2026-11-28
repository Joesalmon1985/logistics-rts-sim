namespace God.Sim.Unified
{
    /// <summary>UN8a's rows of the event catalogue (contracts 23.10, 23.12, block 1300-1319, domain Conflict). OWNER: UN8a.</summary>
    public static partial class UnifiedEvents
    {
        // A property (not a field), so the concatenation never depends on the initialisation order of partial files.
        // Tables "generic" until UN11a's 0045_unification_social.sql (strikes as events, perception as observations; DEV_LOG UN8a record).
        private static ReadOnlyArray<EventInfo> UN8a => new ReadOnlyArray<EventInfo>(
            new EventInfo(typeof(StrikeAttempted), 1300, 1, TelemetryDomain.Conflict, EventCatalog.Generic, false,
                "a USE strike was delivered (the swing completed); intended table fact_strike"),
            new EventInfo(typeof(StrikeResolved), 1301, 1, TelemetryDomain.Conflict, EventCatalog.Generic, false,
                "the physical result of a strike (Duel maths, keyed Rng); intended table fact_strike"),
            new EventInfo(typeof(StrikeWitnessed), 1302, 1, TelemetryDomain.Conflict, EventCatalog.Generic, true,
                "Full: one person perceived a strike (actor 0 when the actor was not perceived); intended table fact_observation"),
            new EventInfo(typeof(FearFromViolence), 1303, 1, TelemetryDomain.Conflict, EventCatalog.Generic, true,
                "fear raised in a person who perceived a strike"),
            new EventInfo(typeof(RemedyApplied), 1304, 1, TelemetryDomain.Conflict, EventCatalog.Generic, false,
                "a USE treatment healed a person (Bodies.Heal Injury); intended table fact_remedy"));
    }

    /// <summary>What physically happened to a delivered blow.</summary>
    public enum StrikeOutcome : byte
    {
        None = 0, Miss = 1, Blocked = 2, Hit = 3, Crit = 4,
        /// <summary>The target was out of reach when the blow landed (it stepped away first).</summary>
        Evaded = 5,
        /// <summary>The target was dead (or gone) when the blow landed.</summary>
        NoTarget = 6,
    }

    /// <summary>1300: a strike was delivered by <see cref="Actor"/> at <see cref="Target"/> with <see cref="Ware"/> (0 = empty hand).</summary>
    public sealed class StrikeAttempted : DomainEvent
    {
        public int Actor, Target;
        public short Ware;
        public short Attack;
        public ControlOrigin Origin;
    }

    /// <summary>1301: the physical result (<see cref="Damage"/> micro actually taken; <see cref="Killed"/> when the blow ended a life).</summary>
    public sealed class StrikeResolved : DomainEvent
    {
        public int Actor, Target;
        public StrikeOutcome Outcome;
        public int Damage;
        public bool Killed;
        /// <summary>Whether the target perceived the act (awake, conscious) and the actor (within its sight).</summary>
        public bool TargetAware, ActorSeen;
        public ControlOrigin Origin;
    }

    /// <summary>1302 (Full): <see cref="Witness"/> perceived a strike on <see cref="Victim"/>; <see cref="Actor"/> is 0 when the actor was not perceived.</summary>
    public sealed class StrikeWitnessed : DomainEvent
    {
        public int Witness, Actor, Victim;
        public StrikeOutcome Outcome;
        public short Distance;
    }

    /// <summary>1303 (HV): fear raised in <see cref="Npc"/> (victim or witness) by a perceived strike; <see cref="Fear"/> the drive after (permille).</summary>
    public sealed class FearFromViolence : DomainEvent
    {
        public int Npc;
        public bool Victim;
        public int Added, Fear;
    }

    /// <summary>1304: <see cref="Actor"/> treated <see cref="Patient"/> with <see cref="Ware"/>: injury healed and pain relieved (micro).</summary>
    public sealed class RemedyApplied : DomainEvent
    {
        public int Actor, Patient;
        public short Ware;
        public int Healed, PainRelieved;
        public ControlOrigin Origin;
    }
}
