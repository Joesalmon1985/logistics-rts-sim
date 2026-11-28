using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// UN3b (§D9.5 E, G13, manifest F): installed furnishings. A furnishing is an ordinary lot (identity, uses and provenance kept;
    /// unique wares never merge) that a <c>USE install</c> moves into a building's Fixtures bin (<c>MoveReason.Install</c>) up to the
    /// level's <c>FixtureSlots</c>, and a <c>USE uninstall</c> moves back into a carry (<c>MoveReason.Uninstall</c>). Anyone may
    /// install or remove; capacity is the only limit. A furnishing with a container (a chest's Deposit row, a latrine's Relieve
    /// row) gets a <c>BinKind.Container</c> bin while installed.
    /// </summary>
    public static class Fixtures
    {
        /// <summary>True when <paramref name="lot"/> lies in the building's Fixtures bin.</summary>
        public static bool InstalledIn(GodState s, Building b, int lot)
        {
            if (b == null || b.Fixtures == 0) return false;
            var bin = Goods.BinById(s.Population, b.Fixtures);
            if (bin == null) return false;
            foreach (var l in bin.Lots) if (l.Id == lot && !l.Empty) return true;
            return false;
        }

        /// <summary>The building whose Fixtures bin holds the lot, or null (a scan of the Fixtures bins).</summary>
        public static Building HolderOf(GodState s, int lot, out ItemLot l)
        {
            l = default;
            foreach (var b in s.Unification.Buildings)
            {
                if (b.Fixtures == 0) continue;
                var bin = Goods.BinById(s.Population, b.Fixtures);
                if (bin == null) continue;
                foreach (var x in bin.Lots) if (x.Id == lot && !x.Empty) { l = x; return b; }
            }
            return null;
        }

        public static int Count(GodState s, Building b) => Buildings.Units(s, b.Fixtures);

        public static int Slots(GodState s, Building b) => Buildings.LevelOf(s, b)?.FixtureSlots ?? 0;

        /// <summary>The catalogue id of the object a lot is (0 when it has none).</summary>
        public static int CatOfLot(GodState s, int lot)
        {
            if (!Resolver.LocateLot(s, lot, out _, out var w)) return 0;
            return s.Unification.Book.OfWare(w)?.CatId ?? 0;
        }

        /// <summary>True when the ware is a furnishing: its object offers interactions as an installed fixture.</summary>
        public static bool IsFurnishing(InteractionBook book, Ware w)
        {
            var o = book.OfWare(w);
            if (o == null) return false;
            foreach (var r in o.Interactions) if (r.TargetKind == TargetKind.Fixture) return true;
            return false;
        }

        /// <summary>The container capacity of a furnishing (its Fixture rows' Deposit B or Relieve C; 0 = no container).</summary>
        public static int ContainerCap(InteractionBook book, Ware w)
        {
            var o = book.OfWare(w);
            if (o == null) return 0;
            int cap = 0;
            // rows targeting this furnishing may be declared on other objects (waste deposited in a latrine): scan the book's key
            int first = book.RowsOf(TargetKind.Fixture, o.CatId, out int n);
            for (int i = first; i < first + n; i++)
                foreach (var e in book.Row(i).Effects)
                {
                    if (e.Kind == EffectKind.Deposit && e.B > cap) cap = e.B;
                    if (e.Kind == EffectKind.Relieve && e.C > cap) cap = e.C;
                }
            return cap;
        }

        public static ContainerRec ContainerOf(UnifiedState u, int lot)
        {
            var l = u.Containers; int lo = 0, hi = l.Count - 1;
            while (lo <= hi) { int m = (lo + hi) >> 1; int v = l[m].Lot; if (v == lot) return l[m]; if (v < lot) lo = m + 1; else hi = m - 1; }
            return null;
        }

        /// <summary>Installs a carried lot (the caller validated it): the move, a container if the furnishing has one, the event.</summary>
        public static MotorStatus Install(GodState s, EventBuffer ev, Npc npc, Building b, int lot, byte slot, ControlOrigin origin)
        {
            var r = Goods.Move(s, ev, Holder.Carry(npc.Id), lot, CountIn(npc, lot), Holder.Bin(b.Fixtures), MoveReason.Install, npc.Id);
            if (!r.Ok) return r.Status == MoveStatus.OutOfReach ? MotorStatus.OutOfReach : MotorStatus.NoRoom;
            var u = s.Unification;
            var bin = Goods.BinById(s.Population, b.Fixtures);
            Ware w = Ware.None;
            foreach (var l in bin.Lots) if (l.Id == r.IntoLot) w = l.Ware;
            int cap = ContainerCap(u.Book, w);
            if (cap > 0 && ContainerOf(u, r.IntoLot) == null)
            {
                var c = new ContainerRec { Lot = r.IntoLot, Building = b.Id, Bin = Goods.NewBin(s, BinKind.Container, Owner.None, b.Node, 0), Cap = cap };
                int at = 0;
                while (at < u.Containers.Count && u.Containers[at].Lot < c.Lot) at++;
                u.Containers.Insert(at, c);
            }
            ev?.Add(new FixtureInstalled { Building = b.Id, Actor = npc.Id, Lot = r.IntoLot, Ware = w, Slot = slot, Origin = origin });
            u.Index.Reset();
            return MotorStatus.Accepted;
        }

        /// <summary>Uninstalls a fixture into the actor's carry (the caller validated it: container empty, nobody on it, carry room).</summary>
        public static MotorStatus Uninstall(GodState s, EventBuffer ev, Npc npc, Building b, int lot, byte slot, ControlOrigin origin)
        {
            var bin = Goods.BinById(s.Population, b.Fixtures);
            ItemLot it = default;
            foreach (var l in bin.Lots) if (l.Id == lot) it = l;
            var r = Goods.Move(s, ev, Holder.Bin(b.Fixtures), lot, it.Count, Holder.Carry(npc.Id), MoveReason.Uninstall, npc.Id);
            if (!r.Ok) return r.Status == MoveStatus.OutOfReach ? MotorStatus.OutOfReach : MotorStatus.NoRoom;
            DropContainer(s, lot);
            ev?.Add(new FixtureRemoved { Building = b.Id, Actor = npc.Id, Lot = lot, Ware = it.Ware, Slot = slot, Origin = origin });
            s.Unification.Index.Reset();
            return MotorStatus.Accepted;
        }

        private static void DropContainer(GodState s, int lot)
        {
            var u = s.Unification;
            for (int i = 0; i < u.Containers.Count; i++)
                if (u.Containers[i].Lot == lot) { Goods.RemoveBin(s, u.Containers[i].Bin); u.Containers.RemoveAt(i); return; }
        }

        private static int CountIn(Npc npc, int lot)
        {
            foreach (var l in npc.Carry) if (!l.Empty && l.Id == lot) return l.Count;
            return 0;
        }

        /// <summary>
        /// The interaction tick over the containers only: a container whose furnishing left the Fixtures bin by another path (a TAKE)
        /// spills its contents on the ground at the building's node (an ordinary move, nothing deleted) and is removed.
        /// </summary>
        public static void Tick(GodState s, EventBuffer ev)
        {
            var u = s.Unification;
            for (int i = u.Containers.Count - 1; i >= 0; i--)
            {
                var c = u.Containers[i];
                var b = Buildings.ById(u, c.Building);
                if (b != null && InstalledIn(s, b, c.Lot)) continue;
                var bin = Goods.BinById(s.Population, c.Bin);
                int node = bin != null ? bin.Node : -1;
                while (bin != null && bin.Lots.Count > 0)
                {
                    var l = bin.Lots[0];
                    Goods.Move(s, ev, Holder.Bin(c.Bin), l.Id, l.Count, Holder.Ground(node), MoveReason.Drop, 0);
                }
                if (bin != null) Goods.RemoveBin(s, c.Bin);
                u.Containers.RemoveAt(i);
                ev?.Add(new FixtureRemoved { Building = c.Building, Actor = 0, Lot = c.Lot, Ware = Ware.None, Slot = 0, Origin = ControlOrigin.Policy });
                u.Index.Reset();
            }
        }
    }
}
