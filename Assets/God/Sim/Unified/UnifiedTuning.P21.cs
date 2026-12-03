namespace God.Sim.Unified
{
    /// <summary>
    /// <c>Unification.P21</c> (P2-1, D25.14; design <c>docs/unification/catalogue/P2_TIERS_DESIGN.md</c> 2.1): secondary deposits. The
    /// numbers of each deposit live in the catalogue (<see cref="DepositDef"/>); this block holds only the switch. Written to the JSON only
    /// when changed. Legacy worlds never read it.
    /// </summary>
    public sealed class P21Tuning : IOmitWhenDefault
    {
        /// <summary>1 = world generation places the catalogue's secondary deposits (<see cref="World.GenerateDeposits"/>); 0 = none (the
        /// world before P2-1, for tests and runner arms). Read only at generation.</summary>
        public int Deposits = 1;
    }
}
