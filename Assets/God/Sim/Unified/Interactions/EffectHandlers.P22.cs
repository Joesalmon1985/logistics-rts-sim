using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// P2-2 (owner: water is finite and physical; design docs/unification/catalogue/P2_TIERS_DESIGN.md 4.1): water lives only in
    /// vessels. It is an ordinary lot of <see cref="Ware.Water"/>; a person may hold only as many units as the vessels in their carry
    /// hold (<see cref="CapOf"/>: the largest <see cref="EffectKind.Fill"/> B among the vessel object's own Source Tool rows, per unit
    /// carried). No per-lot fill state and no new hashed state: the capacity is derived from what is carried. Water outside a vessel
    /// runs away (<see cref="ConsumeReason.Poured"/>): a move onto the ground pours it (<c>Goods.Move</c>), and when a vessel leaves a
    /// carry the water it held beyond the remaining capacity is poured (<see cref="PourExcess"/>). Water may also lie in a workstation's
    /// input bin (a recipe input) and in an installed container whose Fixture Deposit row names Water (a wash basin). Pure functions
    /// of the state and the frozen catalogue; legacy games never hold water.
    /// </summary>
    public static class Vessels
    {
        /// <summary>Units of water one unit of <paramref name="w"/> holds (0: not a vessel): its own Fill rows' largest B.</summary>
        public static int CapOf(InteractionBook book, Ware w)
        {
            if (w == Ware.Water || w == Ware.None || book == null) return 0;
            var o = book.OfWare(w);
            if (o == null) return 0;
            int cap = 0;
            foreach (var r in o.Interactions)
            {
                if (r.Source != SourceReq.Tool || r.SourceArg != o.CatId) continue;
                foreach (var e in r.Effects) if (e.Kind == EffectKind.Fill && e.B > cap) cap = e.B;
            }
            return cap;
        }

        /// <summary>The water the carried vessels hold at most (vessel capacity x units carried).</summary>
        public static int Capacity(GodState s, Npc npc)
        {
            if (npc?.Carry == null || s.Unification == null) return 0;
            var book = s.Unification.Book;
            int cap = 0;
            foreach (var l in npc.Carry) if (!l.Empty && l.Ware != Ware.Water) cap += CapOf(book, l.Ware) * l.Count;
            return cap;
        }

        /// <summary>Water units carried.</summary>
        public static int Held(Npc npc)
        {
            if (npc?.Carry == null) return 0;
            int n = 0;
            foreach (var l in npc.Carry) if (!l.Empty && l.Ware == Ware.Water) n += l.Count;
            return n;
        }

        /// <summary>Water units that still fit in the carried vessels (weight and hands are <c>PopulationModule.Room</c>'s).</summary>
        public static int Room(GodState s, Npc npc)
        {
            int r = Capacity(s, npc) - Held(npc);
            return r > 0 ? r : 0;
        }

        /// <summary>
        /// A vessel left the carry of <paramref name="npcId"/> (or was used up): the water beyond what the remaining vessels hold runs
        /// away (<see cref="ConsumeReason.Poured"/>), from the first water lot on. Does nothing when no water is carried.
        /// </summary>
        public static void PourExcess(GodState s, EventBuffer ev, int npcId)
        {
            var npc = s.Population.Find(npcId);
            if (npc?.Carry == null) return;
            int held = Held(npc);
            if (held == 0) return;
            int excess = held - Capacity(s, npc);
            for (int i = 0; i < npc.Carry.Length && excess > 0; i++)
            {
                var l = npc.Carry[i];
                if (l.Empty || l.Ware != Ware.Water) continue;
                int k = l.Count < excess ? l.Count : excess;
                if (!Goods.Consume(s, ev, Holder.Carry(npc.Id), l.Id, k, ConsumeReason.Poured, npc.Id)) break;
                excess -= k;
            }
        }

        /// <summary>True when an installed <paramref name="w"/> is a water container: a Fixture row targeting it deposits Water.</summary>
        public static bool TakesWater(InteractionBook book, Ware w)
        {
            var o = book?.OfWare(w);
            if (o == null) return false;
            int first = book.RowsOf(TargetKind.Fixture, o.CatId, out int n);
            for (int i = first; i < first + n; i++)
                foreach (var e in book.Row(i).Effects)
                    if (e.Kind == EffectKind.Deposit && e.A == (short)Ware.Water) return true;
            return false;
        }

        /// <summary>Water units in a bin.</summary>
        public static int InBin(GodState s, int bin)
        {
            var b = Goods.BinById(s.Population, bin);
            if (b == null) return 0;
            int n = 0;
            foreach (var l in b.Lots) if (!l.Empty && l.Ware == Ware.Water) n += l.Count;
            return n;
        }
    }

    /// <summary>
    /// Fill (22, owner UN1): <c>USE</c> a carried vessel (Source Tool) on a fresh <see cref="WaterPoint"/>: A the Water ware, B the units
    /// one vessel holds. Draws as many units as fit (the vessels' free capacity, the carry's weight and hands; <c>NoRoom</c> when none),
    /// produced into the carry (<see cref="ProduceReason.Drawn"/>, origin the point). Salt water is not drawn (<c>NoInteraction</c>). The
    /// points stay inexhaustible (springs, wells): the finiteness is the vessel and the trip.
    /// </summary>
    public sealed class FillHandler : IEffectHandler
    {
        private static MotorStatus Check(GodState s, in EffectCall c, out Npc npc, out WaterPoint w, out int units)
        {
            npc = s.Population.Find(c.Actor); w = null; units = 0;
            if (npc == null || !npc.Alive) return MotorStatus.Dead;
            if (c.Target.Kind != TargetKind.WaterPoint) return MotorStatus.Invalid;
            w = World.WaterPointById(s.Unification, c.Target.Id);
            if (w == null) return MotorStatus.Invalid;
            if (c.Effect.A != (short)Ware.Water) return MotorStatus.Invalid;
            if (!PhysFx.Carried(npc, c.SourceLot, out var vessel)) return MotorStatus.Invalid;
            if (Vessels.CapOf(s.Unification.Book, vessel.Ware) <= 0) return MotorStatus.NoInteraction; // not a vessel
            if (!w.Fresh) return MotorStatus.NoInteraction; // salt water is not drawn
            int reach = c.Row != null ? c.Row.Reach : Reach.Touch;
            if (s.Territory.Grid.Distance(npc.Node, w.Node) > reach) return MotorStatus.OutOfReach;
            units = PopulationModule.Room(s, npc, Ware.Water); // vessels' free capacity, weight, hands
            return units > 0 ? MotorStatus.Accepted : MotorStatus.NoRoom;
        }

        public MotorStatus Validate(GodState s, in EffectCall c) => Check(s, in c, out _, out _, out _);

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Check(s, in c, out var npc, out var w, out int units);
            if (st != MotorStatus.Accepted) return st;
            int lot = Goods.Produce(s, ev, Holder.Carry(npc.Id), Ware.Water, units, -1, 0, Owner.None, ProduceReason.Drawn, npc.Id, w.Id);
            if (lot == 0) return MotorStatus.NoRoom; // never dropped silently
            UnifiedGoods.SetSource(s, lot, OriginSource.WaterPoint, w.Id);
            return MotorStatus.Accepted;
        }
    }
}
