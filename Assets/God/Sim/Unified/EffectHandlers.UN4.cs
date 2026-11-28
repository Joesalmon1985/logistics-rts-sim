namespace God.Sim.Unified
{
    /// <summary>UN4's effect handlers (slice 2): place a site, contribute material, labour. Stateless.</summary>
    public static partial class EffectRegistry
    {
        static partial void RegisterUN4(EffectRegistrar r)
        {
            r.Register(EffectKind.PlaceSite, new PlaceSiteHandler());
            r.Register(EffectKind.Contribute, new ContributeHandler());
            r.Register(EffectKind.Labour, new LabourHandler());
        }
    }
}
