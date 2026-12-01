namespace God.Sim.Unified
{
    public sealed partial class UnifiedState
    {
        /// <summary>D20 measurement (runner reports; not saved, not hashed): HQ sites placed through PlaceSite, HQ sites completed, HQ sites expired.</summary>
        [Newtonsoft.Json.JsonIgnore] public long HqSitesPlaced, HqsCompleted, HqSitesExpired;
    }
}
