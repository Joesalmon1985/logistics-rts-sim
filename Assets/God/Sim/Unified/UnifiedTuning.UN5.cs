namespace God.Sim.Unified
{
    /// <summary><c>Unification.UN5</c>: OWNER UN5 (start). Fields only in this file; written only when changed.</summary>
    public sealed partial class UN5Tuning : IOmitWhenDefault
    {
        // ---- P1 / R90 (3): founder ages in a unified world (legacy founder mix unchanged; life speed unchanged) ----
        /// <summary>1 (R90 default): unified founders use the ages below instead of the scenario's adult/elder ages; 0 keeps the scenario mix.</summary>
        public int YoungFounders = 1;
        /// <summary>Adult founder age range (milli-years). The adult stage starts at 1000; with 10 days per year a founder of 1000 reaches the
        /// base maximum age 3500 only after 25 days, so the range is kept at the bottom of adulthood.</summary>
        public int FounderAgeMinMilli = 1000, FounderAgeMaxMilli = 1050;
        /// <summary>Elder founders (permille). R90: none, so no founder starts within days of old age.</summary>
        public int FounderElderPermille = 0;
    }
}
