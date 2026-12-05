using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// D30 WP3 (catalogue agent A): exchange at a stall. A lot that lies in an installed container (the food stall, OBJ-111, or any
    /// other installed container) is <b>displayed</b> by a person who stands within touch of that container's building. A displayed
    /// lot may be held out like a carried one: a GESTURE Offer, Accept, Promise or Surrender with a correlation id and the lot as
    /// referent 1 (S4, <see cref="Social4"/>). The addressee (or anyone, when the gesture named no person) then TAKEs the lot
    /// (target Lot) as a hand-over (<see cref="MoveReason.HandOver"/>, observed as one from the displaying person). What is asked in
    /// return is only what the gesture says (referent 2 and the quantity, heard by those in sight); nothing is priced, enforced or
    /// settled by the code. A displayed lot that is not held out can still be withdrawn (no title): the stall is a place, not a lock.
    /// Read-only helpers.
    /// </summary>
    public static class Stalls
    {
        /// <summary>The installed container whose bin holds <paramref name="lot"/>, when its building lies within touch of <paramref name="node"/> (else null).</summary>
        public static ContainerRec DisplayAt(GodState s, int lot, int node)
        {
            var u = s.Unification;
            if (u == null || u.Containers.Count == 0 || lot <= 0) return null;
            var p = s.Population;
            foreach (var c in u.Containers)
            {
                var bin = Goods.BinById(p, c.Bin);
                if (bin == null) continue;
                bool has = false;
                foreach (var l in bin.Lots) if (!l.Empty && l.Id == lot) { has = true; break; }
                if (!has) continue;
                var b = u.BuildingById(c.Building);
                return b != null && s.Territory.Grid.Distance(b.Node, node) <= Reach.Touch ? c : null;
            }
            return null;
        }

        /// <summary>True when the living person stands within touch of the installed container that holds the lot.</summary>
        public static bool Displayed(GodState s, Npc holder, int lot) => holder != null && holder.Alive && DisplayAt(s, lot, holder.Node) != null;

        /// <summary>The lot is in the person's hands or displayed by it at a stall (what a hold-out may name).</summary>
        public static bool Holds(GodState s, Npc holder, int lot) => holder != null && (Motor.CarrySlotOf(holder, lot) >= 0 || Displayed(s, holder, lot));
    }
}
