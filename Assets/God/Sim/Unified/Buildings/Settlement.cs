namespace God.Sim.Unified
{
    /// <summary>
    /// S2 (lead default, D16.2 stage 2): the physical meaning of the <c>InSettlement</c> placement rule. A node lies in a settlement
    /// area when at least <see cref="UN5Tuning.SettlementMinBuildings"/> completed, operational buildings stand within
    /// <see cref="UN5Tuning.SettlementRadius"/> lattice nodes of it, or one building with at least
    /// <see cref="UN5Tuning.SettlementHallSpots"/> sleeping places (a communal building). Nothing names a tribe, a founder or an
    /// owner: a cluster of finished buildings is a settlement, whoever built them. A scan of the building list (placement checks
    /// only, never per tick).
    /// </summary>
    public static class Settlement
    {
        public static bool Inside(GodState s, int node)
        {
            var u = s.Unification;
            if (u == null || node < 0) return false;
            var t = s.Tuning.Unification.UN5;
            if (t.SettlementRadius <= 0) return false;
            var g = s.Territory.Grid;
            int n = 0;
            foreach (var b in u.Buildings)
            {
                if (!Buildings.Operational(s, b) || g.Distance(b.Node, node) > t.SettlementRadius) continue;
                n++;
                if (n >= t.SettlementMinBuildings) return true;
                var lv = Buildings.LevelOf(s, b);
                if (t.SettlementHallSpots > 0 && lv != null && lv.SleepSpots >= t.SettlementHallSpots) return true;
            }
            return false;
        }
    }

    public static partial class UnifiedHooks
    {
        static partial void DevelopmentAreaUN5(GodState s, int node, ref bool inside) { inside = Settlement.Inside(s, node); }
    }
}
