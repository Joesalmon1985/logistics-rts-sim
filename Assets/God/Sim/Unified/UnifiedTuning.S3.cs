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
    }
}
