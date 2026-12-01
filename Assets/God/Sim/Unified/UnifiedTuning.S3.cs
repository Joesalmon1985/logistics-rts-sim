namespace God.Sim.Unified
{
    /// <summary>S3 (D15.3, D16.2 stage 3): families, housing and generations in a unified world. Lead defaults (owner decisions); legacy unchanged.</summary>
    public sealed partial class UN5Tuning
    {
        /// <summary>An infant (younger than this, milli-years) is helpless: it cannot walk, turn, take, drop or use; it is held by the
        /// person who last fed it (its mother at birth) and moves with that person. 0 = no helpless stage.</summary>
        public int InfantMilli = 300;
        /// <summary>Conception (physics and biology, no script): the mother's daily check needs a man she spent at least this many ticks with the day before (within
        /// touch reach awake, or asleep in places of the same building), both of them asleep in places of the same building the night before, both fed and rested.</summary>
        public int PairCloseTicks = 120;
        /// <summary>Both partners' nutrition (permille) at least this, health at least <see cref="ConceiveHealthPermille"/>, fatigue below <see cref="ConceiveFatigueBelow"/>.</summary>
        public int ConceiveNutritionPermille = 450, ConceiveHealthPermille = 400, ConceiveFatigueBelow = 800;
        /// <summary>R94 (2): 1 = the elder stage and the end of the fertile window scale with the longer unified life (the same fraction of
        /// the maximum age as in legacy); 0 = the legacy milli-year boundaries.</summary>
        public int StagesFollowLife = 1;
        /// <summary>An infant's exposure damage in the open at night (permille of an adult's): a roof (a place in a building) is what keeps it alive.</summary>
        public int InfantExposurePermille = 3000;
        // ---- D19.4 paternity by encounter (R106(d); the heuristic runner turns it on, the sim default stays legacy) ----
        /// <summary>0 = conception credits yesterday's closest man (S3); 1 = the father is the woman's encounter partner: the man of highest
        /// bond (at least <see cref="EncounterBondTicks"/>) asleep in a place of the same building as she at night.</summary>
        public int Paternity;
        /// <summary>A bond grows by the ticks spent within touch reach (shared sleeping in one building counts <see cref="BondSleepPermille"/> permille
        /// of that), capped at <see cref="BondCap"/>, and keeps this permille of itself each day (decay apart).</summary>
        public int BondCap = 6000, BondSleepPermille = 1000, BondDecayPermille = 950, EncounterBondTicks = 500;
        /// <summary>1: the encounter is chosen only at night (TimeOfDay.Night); 0: whenever both sleep in places of the same building.</summary>
        public int EncounterNightOnly = 1;
        // ---- D19.5 infant hydration through the carer (0 = off; the heuristic runner turns it on) ----
        /// <summary>Every this many ticks a helpless infant held by a carer (or with its mother within touch reach) whose thirst is at least
        /// <see cref="NurseFrom"/> is given up to <see cref="NurseStep"/> points (down to <see cref="NurseTo"/>) by a carer whose own thirst is
        /// below <see cref="NurseCarerMax"/>; the carer's thirst rises by the same points x <see cref="NurseThirstCostPermille"/> and a nursing
        /// mother's hunger by x <see cref="NurseHungerPermille"/>. The carer drinks real water later: the water comes from the world.</summary>
        public int NurseEvery;
        public int NurseFrom = 250, NurseTo = 100, NurseStep = 40, NurseCarerMax = 700, NurseThirstCostPermille = 1000, NurseHungerPermille = 300;
    }
}
