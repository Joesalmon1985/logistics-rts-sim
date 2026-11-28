namespace God.Runner.Warehouse
{
    /// <summary>
    /// UN3b's warehouse mappers (OWNER: UN3b; UN11a completes), called by UN0's <c>UnifiedMappings.Register</c>. Stub: the events
    /// 1250-1251 and 1260-1269 go to the generic table until UN11a lands migration 0044; the intended tables and their grain are
    /// listed here (columns in the DEV_LOG UN3b record). No table has an owner or permission column.
    /// </summary>
    public static class UN3bMappings
    {
        /// <summary>The grain of each intended UN3b table (written to <c>meta_table_grain</c> once UN11a maps them).</summary>
        public static readonly (string table, string grain, string events)[] Grains =
        {
            ("fact_interaction", "one row per started or completed USE (actor, target, slot, tick)", "InteractionStarted, InteractionCompleted"),
            ("fact_raw_collected", "one row per collection (actor, raw node, ware, units, building, reservation, tick)", "RawCollected"),
            ("fact_deposit", "one row per deposit (actor, building, lot, ware, units, tick)", "Deposited"),
            ("fact_reservation", "one row per reservation opened or lapsed (reservation, building, actor, units, expires, tick)", "ReservationOpened, ReservationExpired"),
            ("fact_recipe", "one row per completed recipe (building, actor, recipe, outputs, tick)", "RecipeCompleted"),
            ("fact_occupancy", "one row per spot entered or left (building, actor, fixture, spot, entered, tick)", "OccupancyChanged"),
            ("fact_need_relief", "one row per relief or waste unit (actor, channel, amount, source, tick)", "NeedRelieved, WasteProduced"),
            ("fact_fixture", "one row per installed or removed fixture (building, actor, lot, ware, slot, tick)", "FixtureInstalled, FixtureRemoved"),
        };

        public static void Register(EventMapRegistry r)
        {
        }
    }
}
