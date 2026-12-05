using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// UN0 (contracts 23.4): the unified branch of <see cref="Goods"/>, called only from <c>Goods</c> and only while
    /// <see cref="Unified.On"/>. Goods have no title: every owner is <see cref="Owner.None"/>; lots merge on ware, spoil day and uses
    /// (never a unique ware); the origin table (<see cref="UnifiedState.Origins"/>) records provenance and follows every lot id.
    /// Nothing here pays a learning reward.
    /// </summary>
    public static class UnifiedGoods
    {
        /// <summary>P1 / R90.1: a ware led on a lead (its catalogue object has a Herd row): it walks beside the person, so the person
        /// needs empty hands to take it, not the strength to carry its weight (the weight is unchanged and still fills the carry).</summary>
        public static bool Led(Ware w)
        {
            int i = (int)w;
            return i >= 0 && i < LedTable.Length && LedTable[i];
        }

        /// <summary>S2b / R95 (b): an object heavier than the carry strength is dragged (when <c>UN5.DragStepPermille</c> is above 0).</summary>
        public static bool Dragged(GodState s, Ware w) =>
            !Led(w) && s.Tuning.Unification.UN5.DragStepPermille > 0 && PopulationModule.Weight(w) > Unified.CarryStrength(s);

        /// <summary>
        /// S2b / R95 (b): a ware moved by hauling rather than lifting: led (a Herd row) or dragged (heavier than the strength). One
        /// unit at a time, with empty hands; its weight is unchanged and still fills the carry (nothing else is lifted beside it
        /// when it is at or over the strength).
        /// </summary>
        public static bool Hauled(GodState s, Ware w) => Led(w) || Dragged(s, w);

        /// <summary>The room rule of a hauled ware: one unit, and every hand empty.</summary>
        public static bool HaulFits(Npc npc, int count)
        {
            if (count != 1) return false;
            foreach (var l in npc.Carry) if (!l.Empty) return false;
            return true;
        }

        /// <summary>True when the person drags something (its steps are slower: <c>UN5.DragStepPermille</c>).</summary>
        public static bool Dragging(GodState s, Npc npc)
        {
            if (npc?.Carry == null) return false;
            foreach (var l in npc.Carry) if (!l.Empty && Dragged(s, l.Ware)) return true;
            return false;
        }

        /// <summary>True when the person hauls something (led or dragged): its carry may then weigh more than its strength.</summary>
        public static bool Hauling(GodState s, Npc npc)
        {
            if (npc?.Carry == null) return false;
            foreach (var l in npc.Carry) if (!l.Empty && Hauled(s, l.Ware)) return true;
            return false;
        }

        /// <summary>S1: a pure function of the frozen catalogue, built once by the type initialiser (no mutable static).</summary>
        private static readonly ReadOnlyArray<bool> LedTable = BuildLed();

        private static ReadOnlyArray<bool> BuildLed()
        {
            var a = new bool[Wares.PersonalCount];
            foreach (var o in Catalogue.Objects)
                foreach (var r in o.Interactions)
                    if (r.Effects.Count > 0 && r.Effects[0].Kind == EffectKind.Herd && (int)o.Ware >= 0 && (int)o.Ware < a.Length) a[(int)o.Ware] = true;
            return new ReadOnlyArray<bool>(a);
        }

        /// <summary>The merge rule of unified mode: same ware, spoil day and uses, and not a unique ware. Owner and provenance never block a merge.</summary>
        public static bool Mergeable(in ItemLot a, in ItemLot b) =>
            !a.Empty && a.Ware == b.Ware && a.SpoilDay == b.SpoilDay && a.Uses == b.Uses && !Wares.IsUnique(b.Ware);

        /// <summary>The origin of a live lot (false when none is recorded).</summary>
        public static bool OriginOf(GodState s, int lot, out LotOrigin o)
        {
            o = default;
            var l = s.Unification?.Origins;
            if (l == null) return false;
            int i = Find(l, lot);
            if (i < 0) return false;
            o = l[i];
            return true;
        }

        /// <summary>
        /// Sets where a just-produced lot came from (the producing package calls this right after <c>Goods.Produce</c>, with the id
        /// it returned). Leaves a merged (<see cref="LotOrigin.Mixed"/>) origin's source as it is.
        /// </summary>
        public static void SetSource(GodState s, int lot, byte sourceKind, int sourceId)
        {
            var l = s.Unification?.Origins;
            if (l == null) return;
            int i = Find(l, lot);
            if (i < 0) return;
            var o = l[i];
            if (o.Mixed) return;
            o.SourceKind = sourceKind; o.SourceId = sourceId;
            l[i] = o;
        }

        // ---------------- called by Goods ----------------

        internal static void Produced(GodState s, int lot, int producer, ProduceReason why, int source)
        {
            Put(s, new LotOrigin { Lot = lot, Producer = producer, Reason = (byte)why, Tick = s.Tick, SourceKind = OriginSource.None, SourceId = source });
        }

        /// <summary>A split: the moved part (<paramref name="child"/>) takes the parent's origin.</summary>
        internal static void Split(GodState s, int parent, int child)
        {
            var l = s.Unification.Origins;
            int i = Find(l, parent);
            var o = i >= 0 ? l[i] : new LotOrigin { Tick = s.Tick };
            o.Lot = child;
            Put(s, o);
        }

        /// <summary>A merge: the surviving (lower) id <paramref name="into"/> keeps the combined origin; <paramref name="ended"/> is gone.</summary>
        internal static void Merged(GodState s, int into, int ended)
        {
            if (ended == 0 || ended == into) return;
            var l = s.Unification.Origins;
            int a = Find(l, into), b = Find(l, ended);
            if (b < 0) return;
            var ob = l[b];
            l.RemoveAt(b);
            if (a < 0) { ob.Lot = into; Put(s, ob); return; }
            a = Find(l, into);
            var oa = l[a];
            bool same = oa.Producer == ob.Producer && oa.Reason == ob.Reason && oa.SourceKind == ob.SourceKind && oa.SourceId == ob.SourceId;
            if (!same || ob.Mixed) oa.Mixed = true;
            if (ob.Tick < oa.Tick) oa.Tick = ob.Tick;
            l[a] = oa;
        }

        /// <summary>A lot ended (consumed in full).</summary>
        internal static void Ended(GodState s, int lot)
        {
            var l = s.Unification.Origins;
            int i = Find(l, lot);
            if (i >= 0) l.RemoveAt(i);
            Inscriptions.Ended(s, lot); // D30 WP2: a token's record ends with it
        }

        private static void Put(GodState s, LotOrigin o)
        {
            var l = s.Unification.Origins;
            int lo = 0, hi = l.Count - 1;
            while (lo <= hi)
            {
                int mid = (lo + hi) >> 1;
                int v = l[mid].Lot;
                if (v == o.Lot) { l[mid] = o; return; }
                if (v < o.Lot) lo = mid + 1; else hi = mid - 1;
            }
            l.Insert(lo, o);
        }

        private static int Find(System.Collections.Generic.List<LotOrigin> l, int lot)
        {
            int lo = 0, hi = l.Count - 1;
            while (lo <= hi)
            {
                int mid = (lo + hi) >> 1;
                int v = l[mid].Lot;
                if (v == lot) return mid;
                if (v < lot) lo = mid + 1; else hi = mid - 1;
            }
            return -1;
        }
    }
}
