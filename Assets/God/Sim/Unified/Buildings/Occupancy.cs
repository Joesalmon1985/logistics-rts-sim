using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// UN3b (§D9.5 A, §5.5, amendment §2): sleeping and seating places. A building offers its level's basic spots (the Occupy row's
    /// A, 0 = the level's <c>SleepSpots</c>); each installed bed, mat, stool, bench or cradle offers its own places (its Occupy row's
    /// A, 0 = 1). One body per spot, <b>first come first served</b>; no right, no builder privilege, no reservation of a bed. The
    /// body leaves on its next step, when it moves out of reach, dies, or the place goes (a ruined building, a fixture taken away).
    /// While a body occupies a place, the Occupy row's <c>NeedRelief</c> effects apply every row <c>Ticks</c> (catalogue
    /// convention), through <see cref="Needs.Apply"/>, on top of the existing sleep recovery.
    /// </summary>
    public static class Occupancy
    {
        public static OccupancyRec Of(UnifiedState u, int npc)
        {
            var l = u.Occupancy; int lo = 0, hi = l.Count - 1;
            while (lo <= hi) { int m = (lo + hi) >> 1; int v = l[m].Npc; if (v == npc) return l[m]; if (v < npc) lo = m + 1; else hi = m - 1; }
            return null;
        }

        /// <summary>D27 batch C: the level of the building a person occupies (null: none). Its Defence is cover, its Vantage extra sight.</summary>
        public static BuildingLevelDef LevelOccupied(GodState s, Npc npc)
        {
            var o = Of(s.Unification, npc.Id);
            if (o == null) return null;
            var b = Buildings.ById(s.Unification, o.Building);
            return b == null ? null : Buildings.LevelOf(s, b);
        }

        /// <summary>
        /// D30 WP2: the extra sight of a person's place: the occupied building level's Vantage plus, on an installed fixture place
        /// (the fire warning station), that fixture's Occupy row B. 0 when the person occupies nothing.
        /// </summary>
        public static int Vantage(GodState s, Npc npc)
        {
            var o = Of(s.Unification, npc.Id);
            if (o == null) return 0;
            var b = Buildings.ById(s.Unification, o.Building);
            int v = b == null ? 0 : Buildings.LevelOf(s, b)?.Vantage ?? 0;
            if (o.Fixture != 0)
            {
                var def = s.Unification.Book.Object((ushort)Fixtures.CatOfLot(s, o.Fixture));
                if (def != null)
                    foreach (var r in def.Interactions)
                        if (r.TargetKind == TargetKind.Fixture) foreach (var e in r.Effects) if (e.Kind == EffectKind.Occupy && e.B > 0) { v += e.B; goto done; }
            }
            done:
            return v;
        }

        /// <summary>The places one target offers: a building's basic spots (<paramref name="fixture"/> 0) or one fixture's.</summary>
        public static int PlacesOf(GodState s, Building b, int fixture, int rowPlaces)
        {
            if (rowPlaces > 0) return rowPlaces;
            if (fixture != 0) return 1;
            return Buildings.LevelOf(s, b)?.SleepSpots ?? 0;
        }

        /// <summary>The places an installed fixture's ware offers (its Fixture Occupy row's A; 0 when it offers none).</summary>
        public static int FixturePlaces(InteractionBook book, Ware w)
        {
            var o = book.OfWare(w);
            if (o == null) return 0;
            foreach (var r in o.Interactions)
                if (r.TargetKind == TargetKind.Fixture)
                    foreach (var e in r.Effects) if (e.Kind == EffectKind.Occupy) return e.A > 0 ? e.A : 1;
            return 0;
        }

        /// <summary>The basic spots plus the installed fixtures' places (the bound of <see cref="Building.Occupants"/>, Unif-6).</summary>
        public static int TotalSpots(GodState s, Building b)
        {
            int n = Buildings.LevelOf(s, b)?.SleepSpots ?? 0;
            var bin = b.Fixtures != 0 ? Goods.BinById(s.Population, b.Fixtures) : null;
            if (bin != null) foreach (var l in bin.Lots) if (!l.Empty) n += FixturePlaces(s.Unification.Book, l.Ware);
            return n;
        }

        /// <summary>How many bodies occupy one place (a building's basic spots, or one fixture).</summary>
        public static int Taken(UnifiedState u, int building, int fixture, out int freeSpot, int places)
        {
            int n = 0; ulong used = 0;
            foreach (var o in u.Occupancy)
                if (o.Building == building && o.Fixture == fixture) { n++; if (o.Spot < 64) used |= 1UL << o.Spot; }
            freeSpot = -1;
            for (int k = 0; k < places && k < 64; k++) if ((used & (1UL << k)) == 0) { freeSpot = k; break; }
            return n;
        }

        /// <summary>Takes a place (the caller validated it): the record, <see cref="Building.Occupants"/>, <see cref="UnifiedNpc.Occupying"/>, the event.</summary>
        public static void Enter(GodState s, EventBuffer ev, Npc npc, Building b, int fixture, int spot, InteractionDef row, ControlOrigin origin)
        {
            var u = s.Unification;
            if (Of(u, npc.Id) != null) Leave(s, ev, npc.Id, origin);
            int pairs = 0;
            if (row != null) foreach (var e in row.Effects) if (e.Kind == EffectKind.NeedRelief) pairs++;
            var relief = new short[pairs * 2];
            int k = 0;
            if (row != null) foreach (var e in row.Effects) if (e.Kind == EffectKind.NeedRelief) { relief[k++] = e.A; relief[k++] = e.B; }
            int period = row != null && row.Ticks > 0 ? row.Ticks : 100;
            var rec = new OccupancyRec { Npc = npc.Id, Building = b.Id, Fixture = fixture, Spot = (byte)spot, Period = period, Since = s.Tick, Next = s.Tick + period, Relief = relief };
            int at = 0;
            while (at < u.Occupancy.Count && u.Occupancy[at].Npc < npc.Id) at++;
            u.Occupancy.Insert(at, rec);
            int oi = 0;
            while (oi < b.Occupants.Count && b.Occupants[oi] < npc.Id) oi++;
            b.Occupants.Insert(oi, npc.Id);
            var p = u.PersonOf(npc.Id);
            if (p != null) { p.Occupying = b.Id; p.OccupyingSpot = (byte)spot; }
            ev?.Add(new OccupancyChanged { Building = b.Id, Actor = npc.Id, Fixture = fixture, Spot = (byte)spot, Entered = true, Origin = origin });
        }

        /// <summary>The body leaves its place (false when it occupied none).</summary>
        public static bool Leave(GodState s, EventBuffer ev, int npc, ControlOrigin origin)
        {
            var u = s.Unification;
            int i = -1;
            for (int k = 0; k < u.Occupancy.Count; k++) if (u.Occupancy[k].Npc == npc) { i = k; break; }
            if (i < 0) return false;
            var rec = u.Occupancy[i];
            u.Occupancy.RemoveAt(i);
            var b = Buildings.ById(u, rec.Building);
            if (b != null) b.Occupants.Remove(npc);
            var p = u.PersonOf(npc);
            if (p != null) { p.Occupying = 0; p.OccupyingSpot = 0; }
            ev?.Add(new OccupancyChanged { Building = rec.Building, Actor = npc, Fixture = rec.Fixture, Spot = rec.Spot, Entered = false, Origin = origin });
            return true;
        }

        /// <summary>E1b: another person occupies the same building (company is physical presence, never a consent flag).</summary>
        private static bool Company(UnifiedState u, OccupancyRec o)
        {
            foreach (var x in u.Occupancy) if (x.Building == o.Building && x.Npc != o.Npc) return true;
            return false;
        }

        private static bool Stepping(Prim k) => k == Prim.StepForward || k == Prim.StepBack || k == Prim.StepLeft || k == Prim.StepRight;

        /// <summary>
        /// The interaction tick over the occupants only (O(occupants)): the physical leaving rules, then the periodic relief.
        /// </summary>
        public static void Tick(GodState s, EventBuffer ev)
        {
            var u = s.Unification;
            var g = s.Territory.Grid;
            for (int i = 0; i < u.Occupancy.Count;)
            {
                var o = u.Occupancy[i];
                var npc = s.Population.Find(o.Npc);
                var b = Buildings.ById(u, o.Building);
                var p = u.PersonOf(o.Npc);
                bool leave = npc == null || !npc.Alive || p == null || b == null || !Buildings.Operational(s, b)
                    || g.Distance(npc.Node, b.Node) > Reach.Touch || Stepping(p.ActionKind)
                    || o.Fixture != 0 && !Fixtures.InstalledIn(s, b, o.Fixture);
                if (leave)
                {
                    Leave(s, ev, o.Npc, p != null ? p.ActionOrigin : ControlOrigin.Policy);
                    continue; // the list shrank at i
                }
                if (s.Tick >= o.Next)
                {
                    for (int k = 0; k + 1 < o.Relief.Length; k += 2)
                    {
                        var ch = (NeedChannel)o.Relief[k];
                        int amount = o.Relief[k + 1];
                        if (ch == NeedChannel.Social && !Company(u, o)) continue; // E1b: company needs a second body in the same place
                        if (amount > 0 && Needs.Apply(s, npc, ch, -amount))
                            ev?.Add(new NeedRelieved { Actor = o.Npc, Channel = ch, Amount = amount, Source = o.Fixture != 0 ? Fixtures.CatOfLot(s, o.Fixture) : b.Cat, Origin = p.ActionOrigin });
                    }
                    o.Next += o.Period;
                }
                i++;
            }
        }
    }
}
