using System.Collections.Generic;
using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// UN3b's slots of the unified dispatch (contracts 23.3, 23.11, 23.12): the interaction tick (reservation expiry, occupancy and its
    /// relief, hearth fuel and warmth, workers in progress, orphaned containers, the play window), the 1260/1261 emitters behind UN2's
    /// seams, the end of a dead body's occupancy, and the building invariants (Unif-5, Unif-6, Building_NoOverCapacity, U-C6's
    /// reservation part). Cost per tick: O(open reservations + occupants + hearths + workers + containers + recent plays): no scan of
    /// idle buildings.
    /// </summary>
    public static partial class UnifiedHooks
    {
        static partial void TickInteractions(GodState s, EventBuffer ev)
        {
            var u = s.Unification;
            if (u == null || s.Population == null) return;
            Reservations.Expire(s, ev); // always: a reservation never outlives its expiry, even with the sub-switch off
            if (!Unified.InteractionsOn(s)) return;
            Occupancy.Tick(s, ev);
            Workstations.TickHearths(s, ev);
            Workstations.Prune(u);
            if (u.Containers.Count > 0) Fixtures.Tick(s, ev);
            if (u.Crops.Count > 0) Crops.Tick(s, ev); // P2-3: a ripe crop left too long rots (growth itself is elapsed time, no work)
            long since = s.Tick - s.Tuning.Unification.UN3.PlayWindowTicks;
            int drop = 0;
            while (drop < u.Plays.Count && u.Plays[drop].Tick < since) drop++;
            if (drop > 0) u.Plays.RemoveRange(0, drop);
        }

        static partial void OnInteractionStartedUN3b(GodState s, EventBuffer ev, in EffectCall c)
        {
            var p = s.Unification.PersonOf(c.Actor);
            if (c.Row != null && c.Row.Effects.Count > 0 && c.Row.Effects[0].Kind == EffectKind.RecipeWork && c.Target.Kind == TargetKind.Building)
                Workstations.Began(s.Unification, c.Target.Id, c.Actor);
            ev?.Add(new InteractionStarted
            {
                Actor = c.Actor, Control = c.Control.Control, TargetKind = c.Target.Kind, Target = c.Target.Id, Slot = c.Control.Slot,
                Ticks = p != null ? p.ActionTotal : 0, Origin = c.Origin,
            });
        }

        static partial void OnInteractionCompletedUN3b(GodState s, EventBuffer ev, in EffectCall c, MotorStatus result)
        {
            if (c.Target.Kind == TargetKind.Building) Workstations.Ended(s.Unification, c.Target.Id, c.Actor);
            if (ev == null) return;
            var tool = Ware.None; int toolLot = 0;
            if (c.Row != null && c.Row.Source == SourceReq.Tool && c.SourceLot != 0)
            {
                var npc = s.Population.Find(c.Actor);
                if (npc != null && PhysFx.Carried(npc, c.SourceLot, out var tl)) { tool = tl.Ware; toolLot = tl.Id; }
            }
            ev.Add(new InteractionCompleted
            {
                Actor = c.Actor, Control = c.Control.Control, TargetKind = c.Target.Kind, Target = c.Target.Id, Slot = c.Control.Slot,
                Effects = (byte)(c.Row != null ? c.Row.Effects.Count : 0), Status = result, Origin = c.Origin,
                Effect = c.Row != null && c.Row.Effects.Count > 0 ? c.Row.Effects[0].Kind : EffectKind.None, Tool = tool, ToolLot = toolLot,
            });
        }

        /// <summary>A dead body leaves its place (the physical rule); its reservations simply run to their expiry (the goods spill with the body).</summary>
        static partial void OnDeathUN3(GodState s, EventBuffer ev, Npc npc)
        {
            Occupancy.Leave(s, ev, npc.Id, ControlOrigin.Policy); // a recipe in progress ended with the action (UN2); Prune drops its run
        }

        static partial void CheckUN3(GodState s, List<string> bad)
        {
            var u = s.Unification;
            var p = s.Population;
            // reservations: sorted, parallel ids, at a storing building, within its room (Unif-5 / U-C6)
            if (u.ReservationIds.Count != u.Reservations.Count) bad.Add("U-C6: reservation ids do not run parallel to the reservations");
            for (int i = 1; i < u.Reservations.Count; i++)
            {
                var a = u.Reservations[i - 1]; var b = u.Reservations[i];
                if (a.Building > b.Building || a.Building == b.Building && (a.Npc > b.Npc || a.Npc == b.Npc && a.Expires > b.Expires)) { bad.Add("U-C6: reservations not sorted at " + i); break; }
            }
            int last = 0;
            foreach (var b in u.Buildings)
            {
                if (b.Id <= last) bad.Add("Unif: buildings not sorted at " + b.Id);
                last = b.Id;
                int held = Reservations.Held(u, b.Id);
                if (held > 0 && b.Storage == 0) bad.Add("Unif-5: reservation at building " + b.Id + " without storage");
                if (b.Storage != 0)
                {
                    int cap = Buildings.Capacity(s, b), stored = Buildings.Stored(s, b);
                    if (stored + held > cap) bad.Add("Unif-5: building " + b.Id + " stores " + stored + " + reserved " + held + " > capacity " + cap);
                    var sb = Goods.BinById(p, b.Storage);
                    if (sb == null || sb.Kind != BinKind.Storage) bad.Add("Building_NoOverCapacity: building " + b.Id + " storage bin " + b.Storage + " is not a Storage bin");
                }
                if (b.Fixtures != 0)
                {
                    var fb = Goods.BinById(p, b.Fixtures);
                    if (fb == null || fb.Kind != BinKind.Fixtures) bad.Add("Building_NoOverCapacity: building " + b.Id + " fixtures bin is not a Fixtures bin");
                    else if (Fixtures.Count(s, b) > Fixtures.Slots(s, b)) bad.Add("Building_NoOverCapacity: building " + b.Id + " has " + Fixtures.Count(s, b) + " fixtures in " + Fixtures.Slots(s, b) + " slots");
                }
                if (b.WorkIn != 0 && Buildings.Units(s, b.WorkIn) > s.Tuning.Unification.UN3.WorkInCap) bad.Add("Building_NoOverCapacity: building " + b.Id + " work input over its cap");
                if (b.WorkOut != 0 && Buildings.Units(s, b.WorkOut) > s.Tuning.Unification.UN3.WorkOutCap) bad.Add("Building_NoOverCapacity: building " + b.Id + " work output over its cap");
                // Unif-6: sleepers at most spots, the occupant list mirrors the occupancy records
                int spots = Occupancy.TotalSpots(s, b);
                if (b.Occupants.Count > spots) bad.Add("Unif-6: building " + b.Id + " has " + b.Occupants.Count + " occupants on " + spots + " spots");
                for (int i = 1; i < b.Occupants.Count; i++) if (b.Occupants[i - 1] >= b.Occupants[i]) { bad.Add("Unif-6: occupants of building " + b.Id + " not sorted"); break; }
                foreach (int o in b.Occupants)
                {
                    var r = Occupancy.Of(u, o);
                    if (r == null || r.Building != b.Id) bad.Add("Unif-6: occupant " + o + " of building " + b.Id + " has no occupancy record");
                }
            }
            int lastNpc = 0;
            foreach (var r in u.Occupancy)
            {
                if (r.Npc <= lastNpc) bad.Add("Unif-6: occupancy not sorted at " + r.Npc);
                lastNpc = r.Npc;
                var b = Buildings.ById(u, r.Building);
                if (b == null || !b.Occupants.Contains(r.Npc)) { bad.Add("Unif-6: occupancy of " + r.Npc + " at a building that does not list it"); continue; }
                int places = r.Fixture != 0 ? System.Math.Max(1, Occupancy.FixturePlaces(u.Book, WareOfFixture(s, b, r.Fixture))) : Buildings.LevelOf(s, b)?.SleepSpots ?? 0;
                if (r.Spot >= places) bad.Add("Unif-6: " + r.Npc + " occupies spot " + r.Spot + " of " + places);
                foreach (var o in u.Occupancy) if (o != r && o.Building == r.Building && o.Fixture == r.Fixture && o.Spot == r.Spot) { bad.Add("Unif-6: two bodies on one spot at building " + r.Building); break; }
                var pr = u.PersonOf(r.Npc);
                if (pr == null || pr.Occupying != r.Building) bad.Add("Unif-6: person " + r.Npc + " does not record its occupancy");
            }
            foreach (var pr in u.People) if (pr.Occupying != 0 && Occupancy.Of(u, pr.Npc) == null) bad.Add("Unif-6: person " + pr.Npc + " occupies " + pr.Occupying + " without a record");
            foreach (var c in u.Containers)
            {
                var cb = Goods.BinById(p, c.Bin);
                if (cb == null || cb.Kind != BinKind.Container) bad.Add("Building_NoOverCapacity: container of " + c.Lot + " is not a Container bin");
                else if (Buildings.Units(s, c.Bin) > c.Cap) bad.Add("Building_NoOverCapacity: container of " + c.Lot + " holds " + Buildings.Units(s, c.Bin) + " > " + c.Cap);
            }
            foreach (var h in u.Hearths)
                if (h.FuelTicks < 0 || h.FuelTicks > s.Tuning.Unification.UN3.MaxFuelTicks) bad.Add("Building_NoOverCapacity: hearth " + h.Building + " fuel " + h.FuelTicks);
        }

        private static Ware WareOfFixture(GodState s, Building b, int lot)
        {
            var bin = b.Fixtures != 0 ? Goods.BinById(s.Population, b.Fixtures) : null;
            if (bin != null) foreach (var l in bin.Lots) if (l.Id == lot) return l.Ware;
            return Ware.None;
        }
    }
}
