namespace God.Sim.Unified
{
    /// <summary>
    /// <c>Unification.UN3</c>: OWNER UN3a/UN3b (interactions, buildings, reservations). Fields only in this file; written only when
    /// changed. Every number is configuration (D10); the per-row numbers (ticks, relief amounts, recipes, capacities) are catalogue data.
    /// </summary>
    public sealed partial class UN3Tuning : IOmitWhenDefault
    {
        /// <summary>A collection reservation's life in ticks (§D9.4 b): a capacity hold that always expires.</summary>
        public int ReserveTicks = 600;
        /// <summary>A building is operational at this condition or above; 0 is ruined (its stores are <c>Blocked</c>).</summary>
        public int MinOperational = 1;
        /// <summary>The condition of a newly completed building.</summary>
        public int NewCondition = 1000;
        /// <summary>The collection radius (lattice nodes) when a level row gives none (0).</summary>
        public int CollectRadius = 2;
        /// <summary>Workstation input and output bins: units each holds.</summary>
        public int WorkInCap = 20, WorkOutCap = 20;
        /// <summary>A lit hearth: how much burning time it can hold at most (ticks), and how often it warms the persons near it.</summary>
        public int MaxFuelTicks = 12000, WarmthPeriodTicks = 100;
        /// <summary>Defaults of a hearth whose building has no Fuel row (ticks per wood, radius, relief per period).</summary>
        public int FuelTicksPerWood = 1200, WarmthRadius = 2, WarmthRelief = 100;
        /// <summary>Outdoor relief (G8): persons within this radius gain Hygiene and Room pressure (and a Waste lot lies on the ground).</summary>
        public int OutdoorRadius = 2, OutdoorHygiene = 50, OutdoorRoom = 50;
        /// <summary>E1b: days until waste left in the open has decomposed (it is gone at that day start like spoiled food); a latrine keeps it.</summary>
        public int OutdoorWasteDays = 3;
        /// <summary>Shared play: another person's Play within <see cref="PlayNodes"/> in the last <see cref="PlayWindowTicks"/> relieves Social by <see cref="PlaySocialRelief"/>.</summary>
        public int PlayNodes = 2, PlayWindowTicks = 120, PlaySocialRelief = 150;
    }
}
