namespace God.Sim.Unified
{
    /// <summary>
    /// <c>Unification.P23</c> (P2-3, owner: wheat grows over days; design <c>docs/unification/catalogue/P2_TIERS_DESIGN.md</c> 5.1): crops.
    /// The numbers of each crop live in the catalogue (the recipe's GrowTicks and labour, the level's plots, the Tend/Harvest rows' A);
    /// this block holds the one world number. Written to the JSON only when changed. Legacy worlds never read it.
    /// </summary>
    public sealed class P23Tuning : IOmitWhenDefault
    {
        /// <summary>Ticks a ripe crop waits for its harvest; later it rots in the ground (removed, <c>CropRotted</c>). 2400 = two days.</summary>
        public int CropRotTicks = 2400;
    }
}
