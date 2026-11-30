namespace God.Sim.Unified
{
    /// <summary><c>Unification.UN8</c>: OWNER UN8a/UN8b (UN8a/UN8b: conflict, groups). Fields only in this file; written only when changed.
    /// P5 minimal combat (D9, D14, D15.5): physics only; every number here is a body or a blow, never a strategy.</summary>
    public sealed partial class UN8Tuning : IOmitWhenDefault
    {
        /// <summary>Health (micro) one point of strike attack removes; the same amount is added to injury (and so to pain).</summary>
        public int DamagePerAttack = 90000;
        /// <summary>Injury permille from which work (any USE but a strike, eat or drink) takes proportionally longer; at <see cref="InjuryStopsWork"/> it is refused.</summary>
        public int InjurySlowsWork = 200, InjuryStopsWork = 800;
        /// <summary>Pain permille from which a struck body breaks off what it is doing (an interruption: the body, not the brain).</summary>
        public int PainBreaksOff = 400;
        /// <summary>How long (ticks) a blow stays in the struck body's perception of its attacker (entity field "aggression seen").</summary>
        public int StruckMemoryTicks = 2400;
        /// <summary>1: a perceived person of the perceiver's own faction carries kin 1 in the entity slot (tribe recognition by sight).</summary>
        public int PerceiveKin = 1;
        /// <summary>S5: how long (ticks) others in view see whom a person struck (the act is visible while it is fresh).</summary>
        public int SeenStrikeTicks = 90;
        /// <summary>E1: injury (micro) one treatment step heals (a Treat row's C steps; herbs 1 = 100,000 of 1,000,000).</summary>
        public int TreatInjuryStep = 100000;
        /// <summary>E1b: Safety (fear) pressure points a blow adds to the struck body when the Safety channel is active (shelter and company relieve it).</summary>
        public int FearPerBlow = 300;
        /// <summary>E1b: Safety pressure points a blow adds to every other awake person within sight of the struck body (seen, not felt).</summary>
        public int FearPerSeenBlow = 150;
    }
}
