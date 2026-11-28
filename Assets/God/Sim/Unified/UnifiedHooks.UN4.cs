namespace God.Sim.Unified
{
    /// <summary>UN4's slots (slice 2): the placement rule behind <see cref="LegalPlacement"/>. Sites need no per-tick work (no decay in UA).</summary>
    public static partial class UnifiedHooks
    {
        static partial void LegalPlacementUN4(GodState s, int actor, ushort design, int node, byte facing, ref MotorStatus status)
        {
            status = Sites.Legal(s, actor, design, node);
        }
    }
}
