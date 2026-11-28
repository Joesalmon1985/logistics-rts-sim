namespace God.Sim.Unified
{
    /// <summary>
    /// <c>Unification.UN8</c>: OWNER UN8a/UN8b (UN8a: conflict, UN8b: groups). Fields only in this file; written only when changed.
    /// The UN8a block below holds the conflict slice's physical numbers (contracts 23.10, UN8a spec 5): every value is a tuning
    /// default (L), recorded in the DEV_LOG UN8a record. Identity never enters any of them.
    /// </summary>
    public sealed partial class UN8Tuning : IOmitWhenDefault
    {
        // ---------------- UN8a: strike (Duel maths on stats built from the body) ----------------
        /// <summary>Duel damage points per unit of attack (empty hand 1, stone axe or hammer 2: <c>ObjectDef.StrikeAttack</c>).</summary>
        public int DamagePerAttack = 5;
        /// <summary>Health and injury (micro, 0-1,000,000) per Duel damage point: 10,000 = 1 % of a body per point.</summary>
        public int MicroPerPoint = 10000;
        /// <summary>Hit chance of a rested, unhurt striker (percent), before the target's dodge.</summary>
        public int HitPct = 70;
        /// <summary>Dodge of an awake, rested target (percent); an asleep or unconscious target has none.</summary>
        public int DodgePct = 10;
        /// <summary>Hit chance (and dodge) lost at full fatigue, in percent points (linear in the fatigue drive).</summary>
        public int FatigueHitLossPct = 30;
        /// <summary>Damage lost at full injury, in percent (linear in the striker's injury).</summary>
        public int InjuryDamageLossPct = 50;
        /// <summary>The strength of a body without an M4 phenotype (0-1000); damage scales by <c>(500 + strength) / 1000</c>.</summary>
        public int DefaultStrength = 500;
        /// <summary>1 = a blow that does damage interrupts the victim's action (pain); 0 = never.</summary>
        public int InterruptOnHit = 1;

        // ---------------- UN8a: fear (only in those who perceive the act) ----------------
        /// <summary>Fear (permille of the drive) added to an aware victim of a strike, hit or not.</summary>
        public int FearVictimPermille = 300;
        /// <summary>Fear (permille) added to every witness who perceives the strike.</summary>
        public int FearWitnessPermille = 150;
        /// <summary>Witnesses considered per strike (nearest first, through the spatial index): a bound, never a scan of everyone.</summary>
        public int MaxWitnesses = 64;

        // ---------------- UN8a: memory of strikes (victim, witness and actor records stay distinct) ----------------
        /// <summary>How long a strike record stays (ticks; 2400 = two default days).</summary>
        public int MemoryTicks = 2400;
        /// <summary>Records kept per person (the oldest goes first).</summary>
        public int MemoryPerPerson = 8;

        // ---------------- UN8a: treatment (USE herbs) ----------------
        /// <summary>Injury (micro) healed per "injury step" of a Treat effect (its argument C).</summary>
        public int TreatInjuryStepMicro = 100000;
    }
}
