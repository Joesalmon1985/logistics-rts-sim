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
        /// <summary>S1 / R92: the base maximum age (milli-years) in a unified world, replacing <c>Households.Life.MaxAgeBaseMilli</c> (3500)
        /// for everyone born or founded there; the lifespan phenotype (0-1000) and jitter still add. 6500 + ~500 lets a founder of
        /// 1000-1050 live about 6 sim years = 60 sim days at 10 days per year. 0 keeps the legacy base. Life speed is unchanged.</summary>
        public int MaxAgeBaseMilli = 6500;
        // ---- S2 (lead default): the settlement area of the InSettlement placement rule (Settlement.Inside) ----
        /// <summary>A node is in a settlement area when this many completed buildings stand within <see cref="SettlementRadius"/> nodes of it
        /// (or one with at least <see cref="SettlementHallSpots"/> sleeping places). Radius 0 disables the area (no InSettlement site is legal).</summary>
        public int SettlementRadius = 6, SettlementMinBuildings = 2, SettlementHallSpots = 8;
        // ---- S2b / R95 (a, b): carry strength and hauling ----
        /// <summary>A person's carry strength in a unified world (weight units; legacy <c>Population.CarryWeight</c> is 6). 0 keeps the legacy value.</summary>
        public int CarryStrength = 12;
        /// <summary>An object heavier than the carry strength is dragged (empty hands, one at a time, like a led animal): each step then
        /// takes this permille of the normal step ticks. 0 disables dragging (such an object cannot be taken).</summary>
        public int DragStepPermille = 2500;
    }
}
