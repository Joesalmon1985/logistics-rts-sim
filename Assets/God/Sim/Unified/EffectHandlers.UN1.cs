using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// UN1 (contracts 23.7, spec 5.4): the handlers of <see cref="EffectKind.Forage"/> and <see cref="EffectKind.DrinkWash"/>. Both are
    /// stateless; both fail only for physical reasons (reach, room, the target's kind). The time a collection takes is the matched row's
    /// <c>Ticks</c> (the executor, UN2, counts it; a fixture counts it the same way); the place's own <c>Ticks</c> are what the generator
    /// wrote into the row. Forage never changes a place and needs no building, tool or dice.
    /// </summary>
    public static partial class EffectRegistry
    {
        static partial void RegisterUN1(EffectRegistrar r)
        {
            r.Register(EffectKind.Forage, new ForageHandler());
            r.Register(EffectKind.DrinkWash, new DrinkWashHandler());
            r.Register(EffectKind.Fill, new FillHandler()); // P2-2: water drawn into a carried vessel
        }
    }

    /// <summary>Forage: <c>USE</c> empty hand on a <see cref="ForagePlace"/> produces one lot (reason Foraged) into the actor's carry.</summary>
    public sealed class ForageHandler : IEffectHandler
    {
        static int ReachOf(in EffectCall c) => c.Row != null ? c.Row.Reach : Reach.Touch;

        public MotorStatus Validate(GodState s, in EffectCall c)
        {
            var npc = s.Population.Find(c.Actor);
            if (npc == null || !npc.Alive) return MotorStatus.Dead;
            if (c.Target.Kind != TargetKind.ForagePlace) return MotorStatus.Invalid;
            var place = World.ForagePlaceById(s.Unification, c.Target.Id);
            if (place == null) return MotorStatus.Invalid;
            if (c.SourceLot != 0 && (c.Row == null || c.Row.Source != SourceReq.Tool)) return MotorStatus.NoInteraction; // forage is done with an empty hand; D30: or with the tool a Tool row names (kept, it only shortens the time)
            if (s.Territory.Grid.Distance(npc.Node, place.Node) > ReachOf(in c)) return MotorStatus.OutOfReach;
            if (PopulationModule.Room(s, npc, (Ware)place.Ware) <= 0) return MotorStatus.NoRoom;
            if (place.Cap > 0 && place.Stock <= 0) return MotorStatus.NotEnough; // D18.2: a finite place picked bare
            return MotorStatus.Accepted;
        }

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Validate(s, in c);
            if (st != MotorStatus.Accepted) return st;
            var npc = s.Population.Find(c.Actor);
            var u = s.Unification;
            var place = World.ForagePlaceById(u, c.Target.Id);
            var ware = (Ware)place.Ware;
            int idx = HexTypes.ForageIndex(ware);
            int day = (int)SimCalendar.Of(s).Day(s.Tick);
            int days = PhysFx.KeepDays(s, ware, true);
            int lot = Goods.Produce(s, ev, Holder.Carry(npc.Id), ware, 1, day + days, 0, Owner.None, ProduceReason.Foraged, npc.Id, place.Id);
            if (lot == 0) return MotorStatus.NoRoom; // never dropped silently
            UnifiedGoods.SetSource(s, lot, OriginSource.ForagePlace, place.Id);
            if (place.Cap > 0) place.Stock--; // D18.2: one unit less until it regrows
            if (idx >= 0) u.ForagedEver[idx]++;
            ev?.Add(new ForageCollected { Actor = npc.Id, Place = place.Id, Node = place.Node, Ware = ware, Ticks = c.Row != null ? c.Row.Ticks : place.Ticks, Origin = (byte)c.Origin });
            return MotorStatus.Accepted;
        }
    }

    /// <summary>
    /// DrinkWash: <c>Effect.A</c> 0 = drink (lowers Thirst), 1 = wash (lowers Hygiene). At a <see cref="WaterPoint"/> with an empty hand:
    /// drink needs a fresh point, wash takes any; no lot is created and no container is needed (G3). P2-2 (water is finite and
    /// physical): on <c>Self</c> with carried water as the source, one unit of it is used up (<see cref="ConsumeReason.Drunk"/> or
    /// <see cref="ConsumeReason.Washed"/>); on an installed water container (a <c>Fixture</c>, empty hand) one unit of the water it holds
    /// is used up (<c>NotEnough</c> when empty). The relief is the same as at a point: a vessel saves the walk, not a better drink.
    /// <para>D27 WP2 (batch B): A 2 = the fixture itself uses up one unit of its water (a fountain splashes it, a potted plant takes it
    /// up): installed water containers only, <see cref="ConsumeReason.Poured"/>, no relief to the actor (the row's other effects give it).</para>
    /// </summary>
    public sealed class DrinkWashHandler : IEffectHandler
    {
        public const int Drink = 0, Wash = 1, Use = 2;

        static int ReachOf(in EffectCall c) => c.Row != null ? c.Row.Reach : Reach.Touch;

        /// <summary>P2-2: the water lot a Fixture target's container holds (0 none) and its container bin.</summary>
        private static int ContainerWater(GodState s, int fixture, out int bin)
        {
            bin = 0;
            var box = Fixtures.ContainerOf(s.Unification, fixture);
            if (box == null) return 0;
            bin = box.Bin;
            var b = Goods.BinById(s.Population, box.Bin);
            if (b == null) return 0;
            foreach (var l in b.Lots) if (!l.Empty && l.Ware == Ware.Water) return l.Id;
            return 0;
        }

        public MotorStatus Validate(GodState s, in EffectCall c)
        {
            var npc = s.Population.Find(c.Actor);
            if (npc == null || !npc.Alive) return MotorStatus.Dead;
            if (c.Effect.A != Drink && c.Effect.A != Wash && c.Effect.A != Use) return MotorStatus.Invalid;
            if (c.Effect.A == Use && c.Target.Kind != TargetKind.Fixture) return MotorStatus.NoInteraction; // D27: a fixture's own use of its water
            switch (c.Target.Kind)
            {
                case TargetKind.WaterPoint:
                {
                    var w = World.WaterPointById(s.Unification, c.Target.Id);
                    if (w == null) return MotorStatus.Invalid;
                    if (c.SourceLot != 0) return MotorStatus.NoInteraction;
                    if (c.Effect.A == Drink && !w.Fresh) return MotorStatus.NoInteraction; // salt water: wash only
                    if (s.Territory.Grid.Distance(npc.Node, w.Node) > ReachOf(in c)) return MotorStatus.OutOfReach;
                    return MotorStatus.Accepted;
                }
                case TargetKind.Self: // P2-2: carried water
                    if (!PhysFx.Carried(npc, c.SourceLot, out var l) || l.Ware != Ware.Water) return MotorStatus.NoInteraction;
                    return MotorStatus.Accepted;
                case TargetKind.Fixture: // P2-2: an installed water container (a wash basin)
                {
                    if (c.SourceLot != 0) return MotorStatus.NoInteraction;
                    var b = Fixtures.HolderOf(s, c.Target.Id, out _);
                    if (b == null) return MotorStatus.Invalid;
                    if (!Buildings.Operational(s, b)) return MotorStatus.Blocked;
                    if (Fixtures.ContainerOf(s.Unification, c.Target.Id) == null) return MotorStatus.NoInteraction;
                    return ContainerWater(s, c.Target.Id, out _) != 0 ? MotorStatus.Accepted : MotorStatus.NotEnough;
                }
                default: return MotorStatus.Invalid;
            }
        }

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Validate(s, in c);
            if (st != MotorStatus.Accepted) return st;
            var npc = s.Population.Find(c.Actor);
            var t = s.Tuning.Unification.UN1;
            int point = 0; bool fresh = true;
            if (c.Target.Kind == TargetKind.WaterPoint)
            {
                var w = World.WaterPointById(s.Unification, c.Target.Id);
                point = w.Id; fresh = w.Fresh;
            }
            else
            {
                // P2-2: one unit of physical water is used up
                var why = c.Effect.A == Drink ? ConsumeReason.Drunk : c.Effect.A == Use ? ConsumeReason.Poured : ConsumeReason.Washed;
                bool used;
                if (c.Target.Kind == TargetKind.Self) used = Goods.Consume(s, ev, Holder.Carry(npc.Id), c.SourceLot, 1, why, npc.Id);
                else { int lot = ContainerWater(s, c.Target.Id, out int bin); used = lot != 0 && Goods.Consume(s, ev, Holder.Bin(bin), lot, 1, why, npc.Id); }
                if (!used) return MotorStatus.NotEnough;
                if (c.Effect.A == Use) return MotorStatus.Accepted; // D27: used up by the fixture; no drink, no wash, no water event
            }
            if (c.Effect.A == Drink) Needs.Apply(s, npc, NeedChannel.Thirst, -t.DrinkRelief);
            else Needs.Apply(s, npc, NeedChannel.Hygiene, -t.WashRelief);
            ev?.Add(new WaterUsed { Actor = npc.Id, Point = point, Fresh = fresh, Slot = (byte)c.Effect.A, Origin = (byte)c.Origin });
            return MotorStatus.Accepted;
        }
    }
}
