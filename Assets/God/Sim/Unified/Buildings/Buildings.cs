using System.Collections.Generic;
using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// UN3b (contracts 23.8, §D9.4 b, §D9.5 A, amendment §2): the <see cref="Building"/> API. A building is a physical place: a node,
    /// a condition, a level and the bins its <see cref="BuildingDef"/> level row gives it (Storage 7, Fixtures 9, WorkInput 10,
    /// WorkOutput 11), plus its occupants. It has <b>no owner, right or permission</b>: <see cref="Building.Founder"/> and
    /// <see cref="Building.Contributors"/> are provenance copied from the site. Any physically able person may use any accessible
    /// store, place or workstation; capacity, reach, occupancy and a ruined condition are the only limits.
    /// <para>Created only through <see cref="Create"/> (UN4's completion, UN5's hall, fixtures); <see cref="SetLevel"/> on upgrade
    /// completion (the building keeps operating); <see cref="Remove"/> after UN4's destruction emptied the bins.</para>
    /// </summary>
    public static class Buildings
    {
        /// <summary>The definition of a building in the world's interaction book (the generated catalogue in a game), or null.</summary>
        public static BuildingDef DefOf(GodState s, Building b) => b == null ? null : s.Unification.Book.Building(b.Cat);

        /// <summary>The level row of a building (levels count from 1; a level beyond the rows reads the last row), or null.</summary>
        public static BuildingLevelDef LevelOf(GodState s, Building b)
        {
            var d = DefOf(s, b);
            if (d == null || d.Levels.Count == 0) return null;
            int i = b.Level - 1;
            if (i < 0) i = 0;
            if (i >= d.Levels.Count) i = d.Levels.Count - 1;
            return d.Levels[i];
        }

        public static bool Has(GodState s, Building b, Capabilities cap) { var d = DefOf(s, b); return d != null && (d.Capabilities & cap) != 0; }

        /// <summary>Operational: condition at or above <c>MinOperational</c> (at least 1). A building at 0 is ruined.</summary>
        public static bool Operational(GodState s, Building b) => b != null && b.Condition >= System.Math.Max(1, s.Tuning.Unification.UN3.MinOperational);

        /// <summary>The storage capacity in units (the level row's <c>Storage</c>).</summary>
        public static int Capacity(GodState s, Building b) => LevelOf(s, b)?.Storage ?? 0;

        /// <summary>Units in a bin (0 for none).</summary>
        public static int Units(GodState s, int bin)
        {
            if (bin == 0) return 0;
            var x = Goods.BinById(s.Population, bin);
            if (x == null) return 0;
            int n = 0;
            foreach (var l in x.Lots) if (!l.Empty) n += l.Count;
            return n;
        }

        public static int Stored(GodState s, Building b) => Units(s, b.Storage);

        /// <summary>Storage room in units, counting every open reservation (U-C6): never negative.</summary>
        public static int Room(GodState s, Building b)
        {
            if (b.Storage == 0) return 0;
            int r = Capacity(s, b) - Stored(s, b) - Reservations.Held(s.Unification, b.Id);
            return r < 0 ? 0 : r;
        }

        /// <summary>True when the bin belongs to a ruined building (its storage, fixtures, workstation bins or an installed container): its goods are <c>Blocked</c>.</summary>
        public static bool BinRuined(GodState s, int bin)
        {
            var u = s.Unification;
            if (u == null || bin == 0) return false;
            foreach (var b in u.Buildings)
                if (b.Storage == bin || b.Fixtures == bin || b.WorkIn == bin || b.WorkOut == bin) return !Operational(s, b);
            foreach (var c in u.Containers) if (c.Bin == bin) return !Operational(s, ById(u, c.Building));
            return false;
        }

        /// <summary>The building by id (binary search: ids ascend in creation order), or null.</summary>
        public static Building ById(UnifiedState u, int id)
        {
            var l = u.Buildings; int lo = 0, hi = l.Count - 1;
            while (lo <= hi) { int m = (lo + hi) >> 1; int v = l[m].Id; if (v == id) return l[m]; if (v < id) lo = m + 1; else hi = m - 1; }
            return null;
        }

        /// <summary>
        /// A finished building of design <paramref name="cat"/> at <paramref name="level"/> (1 = new): a fresh id from the
        /// <see cref="UnifiedState"/> counter (never reused), the condition <c>NewCondition</c>, the bins of the level row and the
        /// design's capabilities (storage when the design stores; fixtures when it has the capability; workstation input and output);
        /// a hearth's burning state; a well's fresh water point (<see cref="World.AddWaterPoint"/>). Founder and contributors are
        /// provenance (at most <see cref="ConstructionSite.MaxContributors"/>). Throws for an unknown design.
        /// </summary>
        public static Building Create(GodState s, EventBuffer ev, ushort cat, byte level, int node, byte facing, int founder,
            IList<Contribution> contributors, long completed)
        {
            var u = s.Unification;
            var def = u.Book.Building(cat) ?? throw new System.ArgumentException("unknown building design " + cat);
            var b = new Building
            {
                Id = u.NextBuildingId++, Cat = cat, Level = level < 1 ? (byte)1 : level, Node = node, Facing = facing,
                Condition = s.Tuning.Unification.UN3.NewCondition, Founder = founder, Completed = completed,
            };
            if (contributors != null)
                for (int i = 0; i < contributors.Count && i < ConstructionSite.MaxContributors; i++) b.Contributors.Add(contributors[i]);
            u.Buildings.Add(b); // ids ascend, so the list stays sorted
            EnsureBins(s, b, def);
            if ((def.Capabilities & Capabilities.Hearth) != 0) Workstations.AddHearth(s, b, def);
            if ((def.Capabilities & Capabilities.Water) != 0) World.AddWaterPoint(s, node, true, b.Id);
            u.Index.Reset();
            return b;
        }

        /// <summary>The bins the building's level and capabilities need and it does not have yet (a level never takes a bin away).</summary>
        private static void EnsureBins(GodState s, Building b, BuildingDef def)
        {
            var lv = LevelOf(s, b);
            if (b.Storage == 0 && lv != null && (lv.Storage > 0 || (def.Capabilities & Capabilities.Storage) != 0)) b.Storage = Goods.NewBin(s, BinKind.Storage, Owner.None, b.Node, 0);
            if (b.Fixtures == 0 && (def.Capabilities & Capabilities.Fixtures) != 0) b.Fixtures = Goods.NewBin(s, BinKind.Fixtures, Owner.None, b.Node, 0);
            if ((def.Capabilities & (Capabilities.Workstation | Capabilities.Field)) != 0) // P2-3: a field takes seed in and gives the harvest out like a bench
            {
                if (b.WorkIn == 0) b.WorkIn = Goods.NewBin(s, BinKind.WorkInput, Owner.None, b.Node, 0);
                if (b.WorkOut == 0) b.WorkOut = Goods.NewBin(s, BinKind.WorkOutput, Owner.None, b.Node, 0);
            }
        }

        /// <summary>UN4's upgrade completion: the new level's storage and spots apply at once; the building keeps operating; open reservations stay.</summary>
        public static void SetLevel(GodState s, Building b, byte level)
        {
            b.Level = level < 1 ? (byte)1 : level;
            var def = DefOf(s, b);
            if (def != null) EnsureBins(s, b, def);
        }

        /// <summary>
        /// UN4's damage and repair: sets the physical condition. A ruined building (below <c>MinOperational</c>) loses its occupants at
        /// the next interaction tick and a ruined well its water point; a repaired well gets a water point again.
        /// </summary>
        public static void SetCondition(GodState s, Building b, int condition)
        {
            b.Condition = condition < 0 ? 0 : condition;
            if (!Has(s, b, Capabilities.Water)) return;
            bool has = false;
            var w = s.Unification.WaterPoints;
            for (int i = w.Count - 1; i >= 0; i--)
                if (w[i].Building == b.Id) { if (Operational(s, b)) has = true; else w.RemoveAt(i); }
            if (Operational(s, b) && !has) World.AddWaterPoint(s, b.Node, true, b.Id);
            s.Unification.Index.Reset();
        }

        /// <summary>
        /// Removes a building after UN4's destruction emptied its bins (false, nothing changed, while any of its bins or installed
        /// containers holds goods: goods are never deleted). Open reservations lapse (<see cref="ReservationExpired"/>; the goods stay in
        /// the collectors' carries), occupants leave, a well's water point goes.
        /// </summary>
        public static bool Remove(GodState s, EventBuffer ev, Building b)
        {
            var u = s.Unification;
            var p = s.Population;
            if (Units(s, b.Storage) > 0 || Units(s, b.Fixtures) > 0 || Units(s, b.WorkIn) > 0 || Units(s, b.WorkOut) > 0) return false;
            foreach (var c in u.Containers) if (c.Building == b.Id && Units(s, c.Bin) > 0) return false;
            Reservations.LapseAt(s, ev, b.Id);
            for (int i = u.Occupancy.Count - 1; i >= 0; i--) if (u.Occupancy[i].Building == b.Id) Occupancy.Leave(s, ev, u.Occupancy[i].Npc, ControlOrigin.Fixture);
            for (int i = u.Containers.Count - 1; i >= 0; i--) if (u.Containers[i].Building == b.Id) { Goods.RemoveBin(s, u.Containers[i].Bin); u.Containers.RemoveAt(i); }
            for (int i = u.Hearths.Count - 1; i >= 0; i--) if (u.Hearths[i].Building == b.Id) u.Hearths.RemoveAt(i);
            for (int i = u.WorkRuns.Count - 1; i >= 0; i--) if (u.WorkRuns[i].Building == b.Id) u.WorkRuns.RemoveAt(i);
            if (u.Crops.Count > 0) Crops.Lose(s, ev, b.Id); // P2-3: the crops of a removed field are lost (CropRotted)
            var w = u.WaterPoints;
            for (int i = w.Count - 1; i >= 0; i--) if (w[i].Building == b.Id) w.RemoveAt(i);
            if (b.Storage != 0 && Goods.BinById(p, b.Storage) != null) Goods.RemoveBin(s, b.Storage);
            if (b.Fixtures != 0 && Goods.BinById(p, b.Fixtures) != null) Goods.RemoveBin(s, b.Fixtures);
            if (b.WorkIn != 0 && Goods.BinById(p, b.WorkIn) != null) Goods.RemoveBin(s, b.WorkIn);
            if (b.WorkOut != 0 && Goods.BinById(p, b.WorkOut) != null) Goods.RemoveBin(s, b.WorkOut);
            u.Buildings.Remove(b);
            u.Index.Reset();
            return true;
        }
    }
}
