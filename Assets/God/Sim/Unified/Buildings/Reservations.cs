namespace God.Sim.Unified
{
    /// <summary>
    /// UN3b (U-C6, §D9.4 b, amendment §3): collection reservations. A reservation is a temporary <b>capacity hold</b> at one
    /// building's store: it keeps open reservations plus stored units within the store's room, it confers nothing (no title, no
    /// exclusivity: two collectors may both carry collected units) and it always expires (<c>ReserveTicks</c>). On expiry, a full store
    /// or the building's removal, the goods stay exactly where they physically are (the collector's carry, the ground, the store).
    /// <para>Kept in <see cref="UnifiedState.Reservations"/> sorted by (building, npc, expiry) with one serial per reservation in the
    /// parallel <see cref="UnifiedState.ReservationIds"/> (the events' id). All mutation goes through this class.</para>
    /// </summary>
    public static class Reservations
    {
        /// <summary>The first index of a building's reservations (binary search; the count of all when none).</summary>
        private static int First(UnifiedState u, int building)
        {
            var l = u.Reservations; int lo = 0, hi = l.Count;
            while (lo < hi) { int m = (lo + hi) >> 1; if (l[m].Building < building) lo = m + 1; else hi = m; }
            return lo;
        }

        /// <summary>Units held by every open reservation at a building.</summary>
        public static int Held(UnifiedState u, int building)
        {
            int n = 0;
            for (int i = First(u, building); i < u.Reservations.Count && u.Reservations[i].Building == building; i++) n += u.Reservations[i].Units;
            return n;
        }

        /// <summary>Units held by one person's reservations at a building.</summary>
        public static int HeldBy(UnifiedState u, int building, int npc)
        {
            int n = 0;
            for (int i = First(u, building); i < u.Reservations.Count && u.Reservations[i].Building == building; i++)
                if (u.Reservations[i].Npc == npc) n += u.Reservations[i].Units;
            return n;
        }

        private static int Compare(in Reservation a, in Reservation b)
        {
            if (a.Building != b.Building) return a.Building < b.Building ? -1 : 1;
            if (a.Npc != b.Npc) return a.Npc < b.Npc ? -1 : 1;
            return a.Expires.CompareTo(b.Expires);
        }

        /// <summary>Opens a reservation of <paramref name="units"/> at a building for <c>ReserveTicks</c>; returns its serial (the caller checked the room).</summary>
        public static long Open(GodState s, EventBuffer ev, int building, int npc, int units)
        {
            var u = s.Unification;
            var r = new Reservation { Building = building, Npc = npc, Units = (short)units, Expires = s.Tick + System.Math.Max(1, s.Tuning.Unification.UN3.ReserveTicks) };
            long id = u.NextReservationId++;
            int at = u.Reservations.Count;
            while (at > 0 && Compare(u.Reservations[at - 1], r) > 0) at--;
            u.Reservations.Insert(at, r);
            u.ReservationIds.Insert(at, id);
            ev?.Add(new ReservationOpened { Reservation = id, Building = building, Actor = npc, Units = units, Expires = r.Expires });
            return id;
        }

        /// <summary>A deposit by <paramref name="npc"/> uses up to <paramref name="units"/> of its own reservations at the building (earliest expiry first); returns how many it used.</summary>
        public static int Consume(GodState s, int building, int npc, int units)
        {
            var u = s.Unification;
            int used = 0;
            for (int i = First(u, building); i < u.Reservations.Count && u.Reservations[i].Building == building && used < units;)
            {
                var r = u.Reservations[i];
                if (r.Npc != npc) { i++; continue; }
                int take = System.Math.Min(units - used, r.Units);
                used += take;
                r.Units -= (short)take;
                if (r.Units <= 0) { u.Reservations.RemoveAt(i); u.ReservationIds.RemoveAt(i); }
                else { u.Reservations[i] = r; i++; }
            }
            return used;
        }

        /// <summary>The interaction tick: every reservation whose expiry has come lapses (<see cref="ReservationExpired"/>). The goods are not touched.</summary>
        public static void Expire(GodState s, EventBuffer ev)
        {
            var u = s.Unification;
            for (int i = 0; i < u.Reservations.Count;)
            {
                var r = u.Reservations[i];
                if (r.Expires > s.Tick) { i++; continue; }
                Lapse(u, ev, i);
            }
        }

        /// <summary>Every reservation at a building lapses (the building is removed).</summary>
        public static void LapseAt(GodState s, EventBuffer ev, int building)
        {
            var u = s.Unification;
            int i = First(u, building);
            while (i < u.Reservations.Count && u.Reservations[i].Building == building) Lapse(u, ev, i);
        }

        private static void Lapse(UnifiedState u, EventBuffer ev, int i)
        {
            var r = u.Reservations[i];
            long id = u.ReservationIds[i];
            u.Reservations.RemoveAt(i); u.ReservationIds.RemoveAt(i);
            ev?.Add(new ReservationExpired { Reservation = id, Building = r.Building, Actor = r.Npc, Units = r.Units });
        }
    }
}
