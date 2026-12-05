using System.Collections.Generic;
using God.Sim.Learning;
using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// D30 WP2 (catalogue agent A): a record written on a token lot (a tally token, a message token). The token is a unique ware, so
    /// its lot id never changes (it never merges or splits); the record follows the lot wherever it is carried, given, stored or laid,
    /// and ends with it. <see cref="Kind"/> 0 marks a place (the node and the catalogue class of what stood there, as the percept
    /// classes it), 1 counts a lot (its node, its ware's class, the ware and the count at the time), 2 names a dead person on an
    /// installed memorial stone (<see cref="Person"/>, and <see cref="Role"/>: the writer's believed kin role of that person, 0 not
    /// kin). Information only: reading a record changes the reader's memory, never the world.
    /// </summary>
    public struct Inscription
    {
        public const byte Place = 0, Count = 1, Identity = 2;
        public int Lot;
        public byte Kind;
        public int Node;
        public int Class;
        public short Ware;
        public short Amount;
        public int Writer;
        public long Tick;
        /// <summary>Identity records only: the dead person named, and the writer's believed <c>KinRole</c> of that person (0 none).</summary>
        public int Person;
        public byte Role;

        public void AddTo(ref StateHasher h)
        {
            h.Add(Lot); h.Add(Kind | (Ware << 8)); h.Add(Node); h.Add(Class); h.Add(Amount); h.Add(Writer); h.Add(Tick);
            if (Kind == Identity) { h.Add(Person); h.Add(Role); } // the earlier kinds hash as before
        }
    }

    /// <summary>D30 WP2: the records on token lots, sorted by lot id (saved; hashed only when one exists, so older games hash as before).</summary>
    public sealed partial class UnifiedState
    {
        public List<Inscription> Inscriptions = new List<Inscription>();

        internal void AddInscriptionsTo(ref StateHasher h)
        {
            if (Inscriptions.Count == 0) return;
            h.Add(0x494E53); h.Add(Inscriptions.Count);
            foreach (var x in Inscriptions) x.AddTo(ref h);
        }
    }

    /// <summary>D30 WP2: lookups over <see cref="UnifiedState.Inscriptions"/> (binary search by lot id).</summary>
    public static class Inscriptions
    {
        public static int Find(List<Inscription> l, int lot)
        {
            int lo = 0, hi = l.Count - 1;
            while (lo <= hi) { int m = (lo + hi) >> 1; int v = l[m].Lot; if (v == lot) return m; if (v < lot) lo = m + 1; else hi = m - 1; }
            return -1;
        }

        public static bool Of(GodState s, int lot, out Inscription x)
        {
            x = default;
            var l = s.Unification?.Inscriptions;
            if (l == null) return false;
            int i = Find(l, lot);
            if (i < 0) return false;
            x = l[i]; return true;
        }

        /// <summary>Writes (or writes over) the record of a lot.</summary>
        public static void Put(GodState s, Inscription x)
        {
            var l = s.Unification.Inscriptions;
            int lo = 0, hi = l.Count - 1;
            while (lo <= hi) { int m = (lo + hi) >> 1; int v = l[m].Lot; if (v == x.Lot) { l[m] = x; return; } if (v < x.Lot) lo = m + 1; else hi = m - 1; }
            l.Insert(lo, x);
        }

        /// <summary>The lot ended (consumed, destroyed): its record goes with it (called by <c>UnifiedGoods.Ended</c>).</summary>
        internal static void Ended(GodState s, int lot)
        {
            var l = s.Unification?.Inscriptions;
            if (l == null || l.Count == 0) return;
            int i = Find(l, lot);
            if (i >= 0) l.RemoveAt(i);
        }

        /// <summary>
        /// The catalogue class of what stands at <paramref name="node"/>, as the percept classes entities: the building (lowest id),
        /// else a raw node's or a forage place's ware class, else a water point (fresh 2, salt 3); 0 when nothing is there.
        /// </summary>
        public static int ClassAt(GodState s, int node)
        {
            var w = s.Unification; var book = w.Book;
            foreach (var b in w.Buildings) if (b.Node == node) return b.Cat;
            foreach (var x in w.RawNodes) if (x.Node == node) return Percept.ClassOfWare(book, (Ware)x.Ware);
            foreach (var x in w.ForagePlaces) if (x.Node == node) return Percept.ClassOfWare(book, (Ware)x.Ware);
            foreach (var x in w.WaterPoints) if (x.Node == node) return x.Fresh ? Percept.ClassFreshWater : Percept.ClassSaltWater;
            return 0;
        }

        /// <summary>
        /// Puts (node, class) into the person's place memory, as the brain's own memory does: the slot already holding that class,
        /// else an empty slot, else the oldest. The tick is now (the memory is as fresh as the reading).
        /// </summary>
        public static void Remember(GodState s, int npc, int node, int cls)
        {
            var u = s.Unification.PersonOf(npc);
            if (u == null || cls <= 0) return;
            var p = u.Brain.Places;
            int at = -1, empty = -1, old = 0;
            for (int i = 0; i < p.Length; i++)
            {
                if (p[i].Class == cls) { at = i; break; }
                if (empty < 0 && p[i].Class == 0 && p[i].Tick == 0 && p[i].Node == 0) empty = i;
                if (p[i].Tick < p[old].Tick) old = i;
            }
            if (at < 0) at = empty >= 0 ? empty : old;
            p[at] = new MemPlace { Node = node, Class = (ushort)cls, Tick = s.Tick };
        }
    }
}
