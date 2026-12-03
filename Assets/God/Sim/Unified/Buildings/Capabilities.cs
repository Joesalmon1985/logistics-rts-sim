namespace God.Sim.Unified
{
    /// <summary>
    /// UN3b (§D9.1 b 7, amendment §3): the physical extraction gate. Raw extraction needs a <b>completed, operational</b> collection
    /// building whose design (or whose level's <c>CollectWare</c>) matches the node, within its collection radius of the node, whose
    /// store can take the units counting open reservations. Found through the spatial index (a radius query: no scan of all
    /// buildings). There is no permission, group, founder or owner check: any able person may collect near any such building.
    /// </summary>
    public static class CollectionGate
    {
        /// <summary>The query radius: the largest of the configured radius and the level rows' radii seen (rows default to 2).</summary>
        private static int QueryRadius(GodState s) => System.Math.Max(1, s.Tuning.Unification.UN3.CollectRadius);

        /// <summary>True when the building collects raw <paramref name="ware"/> (design <paramref name="design"/> when not 0).</summary>
        public static bool Collects(GodState s, Building b, Ware ware, ushort design)
        {
            if (design != 0 && b.Cat != design) return false;
            var def = Buildings.DefOf(s, b);
            if (def == null || (def.Capabilities & Capabilities.Collect) == 0) return false;
            var lv = Buildings.LevelOf(s, b);
            return lv != null && lv.CollectWare == ware;
        }

        /// <summary>P2-1 (D25.14): a secondary deposit is collectable only by its own collection design (the one whose
        /// <see cref="BuildingDef.Deposit"/> generated it), a primary node only by designs without a deposit, so a granite mine never
        /// drains the Catan stone books and a stonecutter's shelter never a granite deposit.</summary>
        public static bool Matches(GodState s, Building b, RawNode raw)
        {
            if (raw.Kind != 0) return b.Cat == raw.Design;
            var def = Buildings.DefOf(s, b);
            return def == null || def.Deposit == null;
        }

        /// <summary>
        /// The building a collection of <paramref name="units"/> at <paramref name="raw"/> reserves room in: the nearest compatible,
        /// operational building in radius with room (ties by id). <see cref="MotorStatus.Accepted"/>, or <see cref="MotorStatus.Full"/>
        /// (compatible and operational, but no room counting reservations), or <see cref="MotorStatus.Blocked"/> (none in radius, or
        /// only ruined ones).
        /// </summary>
        public static MotorStatus Find(GodState s, RawNode raw, ushort design, int units, out Building best) => Find(s, raw, design, units, false, out best, out _);

        /// <summary>D27 WP2 (batch A): as <see cref="Find(GodState, RawNode, ushort, int, out Building)"/> for a collect row of
        /// <paramref name="rowUnits"/>; each candidate is asked for the units its level yields (<see cref="BuildingLevelDef.CollectUnits"/>,
        /// 0 = the row's), and <paramref name="units"/> returns those of the building found (the row's when none is found).</summary>
        public static MotorStatus FindForRow(GodState s, RawNode raw, ushort design, int rowUnits, out Building best, out int units) => Find(s, raw, design, rowUnits, true, out best, out units);

        static MotorStatus Find(GodState s, RawNode raw, ushort design, int units, bool byLevel, out Building best, out int found)
        {
            best = null; found = units;
            var u = s.Unification;
            var hits = u.Scratch;
            var g = s.Territory.Grid;
            int n = u.Index.Nearest(s, raw.Node, QueryRadius(s), SpatialKind.Building, hits);
            bool full = false;
            for (int i = 0; i < n; i++)
            {
                var b = Buildings.ById(u, hits[i].Id);
                if (b == null || !Collects(s, b, (Ware)raw.Ware, design)) continue;
                if (!Matches(s, b, raw)) continue; // P2-1: deposits only by their own design, primary nodes never by a deposit design
                var lv = Buildings.LevelOf(s, b);
                int radius = lv.CollectRadius > 0 ? lv.CollectRadius : s.Tuning.Unification.UN3.CollectRadius;
                if (g.Distance(b.Node, raw.Node) > radius) continue;
                if (!Buildings.Operational(s, b)) continue;
                int need = byLevel && lv.CollectUnits > 0 ? lv.CollectUnits : units;
                if (Buildings.Room(s, b) < need) { full = true; continue; }
                best = b; found = need;
                return MotorStatus.Accepted;
            }
            return full ? MotorStatus.Full : MotorStatus.Blocked;
        }
    }
}
