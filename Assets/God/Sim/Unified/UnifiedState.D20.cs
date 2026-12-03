namespace God.Sim.Unified
{
    public sealed partial class UnifiedState
    {
        /// <summary>D20 measurement (runner reports; not saved, not hashed): HQ sites placed through PlaceSite, HQ sites completed, HQ sites expired.</summary>
        [Newtonsoft.Json.JsonIgnore] public long HqSitesPlaced, HqsCompleted, HqSitesExpired;
        /// <summary>D25 WP1 measurement (not saved, not hashed): road sites expired, and every expired HQ or road site by its progress
        /// (<see cref="HqRules.Progress"/>, buckets of 200 permille: 0-199, 200-399, 400-599, 600-799, 800-1000).</summary>
        [Newtonsoft.Json.JsonIgnore] public long RoadSitesExpired;
        /// <summary>D26.1 measurement (not saved, not hashed): unfinished city (HQ hall upgrade) sites expired.</summary>
        [Newtonsoft.Json.JsonIgnore] public long CitySitesExpired;
        [Newtonsoft.Json.JsonIgnore] public long[] ExpiredByProgress = new long[5];
    }
}
