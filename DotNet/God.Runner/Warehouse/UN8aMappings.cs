namespace God.Runner.Warehouse
{
    /// <summary>
    /// UN8a's warehouse mappers (OWNER: UN8a; UN11a completes), called by UN0's <c>UnifiedMappings.Register</c>. Still a stub: events
    /// 1300-1304 map to the generic <c>fact_event</c> until UN11a lands <c>0045_unification_social.sql</c>, which keeps three kinds of
    /// row apart (contracts 23.13, QA-02): <b>events</b> (objective acts) <c>fact_strike</c> (grain: one row per delivered strike:
    /// tick, seq, actor, target, ware, attack, origin; from 1300, completed by 1301: outcome, damage, killed, target_aware, actor_seen)
    /// and <c>fact_remedy</c> (1304: tick, actor, patient, ware, healed, pain_relieved, origin); <b>observations</b> (who perceived
    /// what) <c>fact_observation</c> (1302: tick, witness, actor_or_0, victim, outcome, distance) and fear rows (1303: tick, npc,
    /// victim flag, added, fear after). No table named theft, crime, guilt or reputation exists in unified mode.
    /// </summary>
    public static class UN8aMappings
    {
        /// <summary>The grain of each UN8a table (written to <c>meta_table_grain</c>).</summary>
        public static readonly (string table, string grain, string events)[] Grains = { };

        public static void Register(EventMapRegistry r)
        {
        }
    }
}
