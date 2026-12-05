using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// D30 catalogue B (owner D30 WP1): water routes for <see cref="TransportHandler"/>. A route is a breadth-first search over the
    /// lattice's water nodes (a node that is no land node: sea hexes own no node) from the water next to one coast node to the water next
    /// to another, in fixed direction order (deterministic). Pure functions of the immutable <see cref="NodeGrid"/>; called only when a
    /// voyage starts or completes (never per tick, never over all pairs).
    /// </summary>
    public static class WaterRoutes
    {
        /// <summary>True when a node has a water neighbour inside the lattice (a coast node a vessel can leave from).</summary>
        public static bool OnWater(NodeGrid g, int node)
        {
            if (!g.IsLand(node)) return false;
            for (int d = 0; d < 6; d++) { int v = g.Neighbour(node, d); if (v >= 0 && !g.IsLand(v)) return true; }
            return false;
        }

        /// <summary>
        /// The water nodes a vessel crosses from coast node <paramref name="from"/> to coast node <paramref name="to"/> (at least 1:
        /// the water both touch), or -1 when no water route joins them (or either is not on water).
        /// </summary>
        public static int Steps(NodeGrid g, int from, int to)
        {
            if (!OnWater(g, from) || !OnWater(g, to)) return -1;
            int n = g.Count;
            var dist = new int[n];
            var queue = new int[n];
            int head = 0, tail = 0;
            for (int d = 0; d < 6; d++)
            {
                int w = g.Neighbour(from, d);
                if (w < 0 || g.IsLand(w) || dist[w] != 0) continue;
                dist[w] = 1; queue[tail++] = w;
            }
            while (head < tail)
            {
                int v = queue[head++];
                if (g.Distance(v, to) == 1) return dist[v];
                for (int d = 0; d < 6; d++)
                {
                    int w = g.Neighbour(v, d);
                    if (w < 0 || g.IsLand(w) || dist[w] != 0) continue;
                    dist[w] = dist[v] + 1; queue[tail++] = w;
                }
            }
            return -1;
        }
    }

    /// <summary>
    /// Transport (40, D30 catalogue B; owner UN3b): a vessel carries its operator, what the operator carries and its hold from one berth
    /// to another over water. <c>USE(empty hand, Node = the destination berth's node, slot)</c> on a row declared by the vessel object: A
    /// the medium (1 water; 0 land is not built: no vehicle row exists for it), B the ticks per water node crossed, C the vessel's object
    /// CatId. Physical rules, nothing else: the actor stands within touch of a berth (any operational building whose Fixtures bin holds
    /// a vessel of that object: the lowest building id, then the lowest lot id); the destination is the operational building standing on
    /// the target node, with a free fixture slot, a passable landing node next to it, and both berths on water joined by a water route
    /// (<see cref="WaterRoutes"/>). The duration is the row's ticks (boarding and landing) plus B per water node
    /// (<see cref="Duration"/>). At completion the vessel lot moves into the destination's Fixtures bin
    /// (<see cref="MoveReason.Transport"/>), its hold (the vessel's installed container) moves with it unchanged, and the operator, with
    /// their carry and a held infant, stands on the landing node. Capacity is the hold's (the vessel's Fixture Deposit row) and the
    /// operator's own carry. Nothing is created or destroyed; there is no new state (a vessel's place is its lot's bin).
    /// <para>Passengers (D30, workbook "transport people or goods"): the people occupying the vessel (its "board" row, a Fixture Occupy
    /// with the vessel's places) cross with it and land on the same node, still aboard; they leave by stepping, as from any place.</para>
    /// <para>Limits (recorded): the operator is not a passenger (they work the crossing); the operator stays at the departure berth until the
    /// crossing completes (an interruption leaves everything where it was); the hold can be loaded and unloaded by anyone at a berth.</para>
    /// </summary>
    public sealed class TransportHandler : IEffectHandler
    {
        public const short Land = 0, Water = 1;

        internal struct Plan
        {
            public Npc Npc;
            public Building From, To;
            public int Vessel, Steps, Arrive;
        }

        /// <summary>The lowest-id lot of <paramref name="w"/> in a building's Fixtures bin (0: none).</summary>
        static int VesselIn(GodState s, Building b, Ware w)
        {
            if (b == null || b.Fixtures == 0) return 0;
            var bin = Goods.BinById(s.Population, b.Fixtures);
            if (bin == null) return 0;
            int best = 0;
            foreach (var l in bin.Lots) if (!l.Empty && l.Ware == w && (best == 0 || l.Id < best)) best = l.Id;
            return best;
        }

        /// <summary>The node a person lands on beside a berth: its flag node when passable, else the first passable neighbour by direction; -1 none.</summary>
        static int LandingNode(GodState s, int node)
        {
            var g = s.Territory.Grid;
            int flag = g.FlagNodeOf(node);
            if (flag >= 0 && Motor.Passable(s, flag)) return flag;
            for (int d = 0; d < 6; d++) { int v = g.Neighbour(node, d); if (v >= 0 && Motor.Passable(s, v)) return v; }
            return -1;
        }

        internal static MotorStatus Check(GodState s, in EffectCall c, out Plan p)
        {
            p = default;
            var npc = PhysFx.Actor(s, in c);
            if (npc == null) return MotorStatus.Dead;
            if (c.Target.Kind != TargetKind.Node) return MotorStatus.Invalid;
            if (c.Effect.A != Water) return MotorStatus.NoInteraction; // no land vehicle row exists (draught hauling is not built)
            var u = s.Unification;
            var vo = u.Book.Object((ushort)c.Effect.C);
            if (vo == null) return MotorStatus.Invalid;
            var g = s.Territory.Grid;
            Building from = null; int vessel = 0;
            foreach (var b in u.Buildings)
            {
                if (b.Fixtures == 0 || g.Distance(npc.Node, b.Node) > Reach.Touch) continue;
                int lot = VesselIn(s, b, vo.Ware);
                if (lot != 0 && (from == null || b.Id < from.Id)) { from = b; vessel = lot; }
            }
            if (from == null) return MotorStatus.NotEnough; // no such vessel moored within touch
            if (!Buildings.Operational(s, from)) return MotorStatus.Blocked;
            Building to = null;
            foreach (var b in u.Buildings) if (b.Node == c.Target.Id && (to == null || b.Id < to.Id)) to = b;
            if (to == null || to.Id == from.Id) return MotorStatus.Invalid;
            if (!Buildings.Operational(s, to)) return MotorStatus.Blocked;
            if (to.Fixtures == 0 || Fixtures.Count(s, to) + 1 > Fixtures.Slots(s, to)) return MotorStatus.Full;
            if (!WaterRoutes.OnWater(g, from.Node) || !WaterRoutes.OnWater(g, to.Node)) return MotorStatus.BadSite;
            int arrive = LandingNode(s, to.Node);
            if (arrive < 0) return MotorStatus.Blocked;
            int steps = WaterRoutes.Steps(g, from.Node, to.Node);
            if (steps < 0) return MotorStatus.Blocked;
            p = new Plan { Npc = npc, From = from, To = to, Vessel = vessel, Steps = steps, Arrive = arrive };
            return MotorStatus.Accepted;
        }

        /// <summary>The voyage's duration: the row's ticks plus B per water node of the route (the row's ticks when it cannot start).</summary>
        public static int Duration(GodState s, InteractionDef row, in PrimitiveControl c, int ticks)
        {
            var call = new EffectCall { Actor = c.Actor, Control = c, Row = row, Effect = row.Effects[0], Target = c.Target, SourceLot = c.SourceLot };
            if (Check(s, in call, out var p) != MotorStatus.Accepted) return ticks;
            int per = row.Effects[0].B > 0 ? row.Effects[0].B : 0;
            long t = ticks + (long)p.Steps * per;
            return t > int.MaxValue ? int.MaxValue : (int)t;
        }

        public MotorStatus Validate(GodState s, in EffectCall c) => Check(s, in c, out _);

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Check(s, in c, out var p);
            if (st != MotorStatus.Accepted) return st;
            var u = s.Unification;
            var bin = Goods.BinById(s.Population, p.From.Fixtures);
            ItemLot v = default;
            foreach (var l in bin.Lots) if (l.Id == p.Vessel) v = l;
            var r = Goods.Move(s, ev, Holder.Bin(p.From.Fixtures), p.Vessel, v.Count, Holder.Bin(p.To.Fixtures), MoveReason.Transport, p.Npc.Id);
            if (!r.Ok) return PhysFx.Of(r.Status);
            var box = Fixtures.ContainerOf(u, p.Vessel);
            if (box != null)
            {
                box.Building = p.To.Id;
                if (r.IntoLot != 0 && r.IntoLot != p.Vessel) box.Lot = r.IntoLot; // a unique vessel never merges: the id is kept
                var hold = Goods.BinById(s.Population, box.Bin);
                if (hold != null) hold.Node = p.To.Node;
            }
            ev?.Add(new FixtureRemoved { Building = p.From.Id, Actor = p.Npc.Id, Lot = p.Vessel, Ware = v.Ware, Slot = c.Control.Slot, Origin = c.Origin });
            ev?.Add(new FixtureInstalled { Building = p.To.Id, Actor = p.Npc.Id, Lot = r.IntoLot != 0 ? r.IntoLot : p.Vessel, Ware = v.Ware, Slot = c.Control.Slot, Origin = c.Origin });
            var me = u.PersonOf(p.Npc.Id);
            if (me != null && me.Occupying != 0) Occupancy.Leave(s, ev, p.Npc.Id, c.Origin); // a place is not kept across the water
            // D30: passengers are the people occupying the vessel (its Fixture Occupy row, "board"): they cross with it, still aboard
            foreach (var o in u.Occupancy)
            {
                if (o.Fixture != p.Vessel || o.Building != p.From.Id) continue;
                var who = s.Population.Find(o.Npc);
                if (who == null || !who.Alive) continue;
                p.From.Occupants.Remove(o.Npc);
                int oi = 0;
                while (oi < p.To.Occupants.Count && p.To.Occupants[oi] < o.Npc) oi++;
                p.To.Occupants.Insert(oi, o.Npc);
                o.Building = p.To.Id;
                var op = u.PersonOf(o.Npc);
                if (op != null) op.Occupying = p.To.Id;
                who.Node = p.Arrive;
            }
            p.Npc.Node = p.Arrive;
            s.Population.BodyMoved();
            s.Population.IndexDirty = true;
            u.Index.Reset();
            return MotorStatus.Accepted;
        }
    }

    /// <summary>
    /// Capture (41, D30 catalogue B; owner UN3b): a living animal, A its ware (the living display fish). On a <see cref="TargetKind.RawNode"/>
    /// it is captured alive: the node's ware is the row's target (the fish node), the collector gate is CollectRaw's (C the collection
    /// building, within its radius, operational, with room), the actor carries water in a vessel (the animal travels in it; none:
    /// <c>NotEnough</c>) and has carry room for it; B units leave the node's stock (<see cref="World.TakeRaw"/>) and enter the carry as
    /// the living ware (<c>ProduceReason.Collected</c>: the raw stock is booked as taken, the living lot as collected). On a
    /// <see cref="TargetKind.Fixture"/> (B 0, C 0) nothing changes: the row needs an animal of that ware kept in the fixture's container
    /// with water in it (<c>NotEnough</c> otherwise), so a later effect of the row (a watch's Fun) applies only to a kept animal.
    /// </summary>
    public sealed class CaptureHandler : IEffectHandler
    {
        static int UnitsIn(LotBin bin, Ware w)
        {
            int n = 0;
            if (bin != null) foreach (var l in bin.Lots) if (!l.Empty && l.Ware == w) n += l.Count;
            return n;
        }

        static MotorStatus Check(GodState s, in EffectCall c, out Npc npc, out RawNode raw, out Building at, out int units)
        {
            npc = PhysFx.Actor(s, in c); raw = null; at = null; units = c.Effect.B > 0 ? c.Effect.B : 1;
            if (npc == null) return MotorStatus.Dead;
            var live = (Ware)c.Effect.A;
            if (live == Ware.None) return MotorStatus.Invalid;
            var u = s.Unification;
            if (c.Target.Kind == TargetKind.Fixture)
            {
                var b = Fixtures.HolderOf(s, c.Target.Id, out _);
                if (b == null) return MotorStatus.Invalid;
                if (!Buildings.Operational(s, b)) return MotorStatus.Blocked;
                var box = Fixtures.ContainerOf(u, c.Target.Id);
                if (box == null) return MotorStatus.NoInteraction;
                var bin = Goods.BinById(s.Population, box.Bin);
                if (UnitsIn(bin, live) <= 0 || UnitsIn(bin, Ware.Water) <= 0) return MotorStatus.NotEnough;
                return MotorStatus.Accepted;
            }
            if (c.Target.Kind != TargetKind.RawNode) return MotorStatus.Invalid;
            raw = World.RawNodeById(u, c.Target.Id);
            if (raw == null) return MotorStatus.Invalid;
            var o = u.Book.OfWare((Ware)raw.Ware);
            if (c.Row != null && c.Row.TargetCat != 0 && (o == null || o.CatId != c.Row.TargetCat)) return MotorStatus.NoInteraction;
            int reach = c.Row != null ? c.Row.Reach : Reach.Touch;
            if (s.Territory.Grid.Distance(npc.Node, raw.Node) > reach) return MotorStatus.OutOfReach;
            var st = CollectionGate.Find(s, raw, (ushort)c.Effect.C, units, out at);
            if (st != MotorStatus.Accepted) return st;
            if (Vessels.Held(npc) <= 0) return MotorStatus.NotEnough; // carried in water, or not at all
            if (PopulationModule.Room(s, npc, live) < units) return MotorStatus.NoRoom;
            if (raw.Stock < units) return MotorStatus.NotEnough;
            return MotorStatus.Accepted;
        }

        public MotorStatus Validate(GodState s, in EffectCall c) => Check(s, in c, out _, out _, out _, out _);

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Check(s, in c, out var npc, out var raw, out _, out int units);
            if (st != MotorStatus.Accepted || raw == null) return st;
            var live = (Ware)c.Effect.A;
            int taken = World.TakeRaw(s, raw.Id, units);
            if (taken <= 0) return MotorStatus.NotEnough;
            int lot = Goods.Produce(s, ev, Holder.Carry(npc.Id), live, taken, -1, 0, Owner.None, ProduceReason.Collected, npc.Id, raw.Id);
            if (lot == 0) return MotorStatus.NoRoom;
            UnifiedGoods.SetSource(s, lot, OriginSource.RawNode, raw.Id);
            return MotorStatus.Accepted;
        }
    }

    /// <summary>
    /// D30 catalogue B: the day-end rule of living animals kept in water (the living display fish). At each day's end, every lot of a
    /// living ware (<see cref="Ware.LiveFish"/>) that is not in water dies and becomes the same count of its dead ware (raw fish) in the
    /// same holder: <c>ConsumeReason.Died</c> and <c>ProduceReason.Carcass</c>, so the ledger stays exact. In water means: in a carry
    /// that holds water (a vessel's), or in a container bin that holds water (a stocked fish basin). A store, the ground or a dry
    /// container is not water. Holders in fixed order (living people by list order, bins, ground lots); nothing runs while no living
    /// animal exists (the ledger says so), so legacy and default games are untouched.
    /// </summary>
    public static class LiveAnimals
    {
        public static Ware DeadOf(Ware w) => w == Ware.LiveFish ? Ware.Fish : Ware.None;

        static bool Living(Ware w) => DeadOf(w) != Ware.None;

        public static void DayEnd(GodState s, EventBuffer ev)
        {
            var p = s.Population;
            if (p.Ledger.ProducedOf(Ware.LiveFish) - p.Ledger.ConsumedOf(Ware.LiveFish) <= 0) return;
            var dying = new System.Collections.Generic.List<(Holder At, int Lot, Ware W, int Count, int Actor)>();
            foreach (var n in p.Living)
            {
                if (n.Carry == null) continue;
                bool water = Vessels.Held(n) > 0;
                if (water) continue;
                foreach (var l in n.Carry) if (!l.Empty && Living(l.Ware)) dying.Add((Holder.Carry(n.Id), l.Id, l.Ware, l.Count, n.Id));
            }
            foreach (var b in p.Bins)
            {
                bool water = false;
                if (b.Kind == BinKind.Container) foreach (var l in b.Lots) if (!l.Empty && l.Ware == Ware.Water) { water = true; break; }
                if (water) continue;
                foreach (var l in b.Lots) if (!l.Empty && Living(l.Ware)) dying.Add((Holder.Bin(b.Id), l.Id, l.Ware, l.Count, 0));
            }
            foreach (var g in p.Lots) if (!g.Lot.Empty && Living(g.Lot.Ware)) dying.Add((Holder.Ground(g.Node), g.Lot.Id, g.Lot.Ware, g.Lot.Count, 0));
            foreach (var d in dying)
            {
                if (!Goods.Consume(s, ev, d.At, d.Lot, d.Count, ConsumeReason.Died, d.Actor)) continue;
                var dead = DeadOf(d.W);
                int lot = Goods.Produce(s, ev, d.At, dead, d.Count, PhysFx.SpoilDayOf(s, dead), 0, Owner.None, ProduceReason.Carcass, d.Actor, 0);
                if (lot == 0) Goods.Produce(s, ev, Holder.Ground(NodeOf(s, d.At)), dead, d.Count, PhysFx.SpoilDayOf(s, dead), 0, Owner.None, ProduceReason.Carcass, d.Actor, 0); // no room there (a full carry slot set): it falls
            }
        }

        static int NodeOf(GodState s, Holder h)
        {
            var p = s.Population;
            switch (h.Kind)
            {
                case HolderKind.Carry: { var n = p.Find(h.Id); return n != null ? n.Node : 0; }
                case HolderKind.Bin: { var b = Goods.BinById(p, h.Id); return b != null ? b.Node : 0; }
                default: return h.Id;
            }
        }
    }
}
