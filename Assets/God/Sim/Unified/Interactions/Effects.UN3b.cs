using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// UN3b (contracts 23.7, spec 5): the handlers of the effect kinds 3-11, 19 and 20, registered in this fixed order. Every handler is
    /// stateless; <c>Validate</c> runs when the USE starts and <c>Apply</c> (which re-checks) when it completes. Each refuses only for a
    /// physical reason (reach, inputs, capacity, weight, occupancy, a ruined building, a missing target); none reads an owner, a
    /// group, a household, a claim or a permission (EP-01). Argument meanings are the catalogue conventions (R88).
    /// </summary>
    public static partial class EffectRegistry
    {
        static partial void RegisterUN3b(EffectRegistrar r)
        {
            r.Register(EffectKind.Eat, new EatHandler());
            r.Register(EffectKind.NeedRelief, new NeedReliefHandler());
            r.Register(EffectKind.CollectRaw, new CollectRawHandler());
            r.Register(EffectKind.Herd, new CollectRawHandler(lead: true));
            r.Register(EffectKind.Deposit, new DepositHandler());
            r.Register(EffectKind.Install, new InstallHandler());
            r.Register(EffectKind.Occupy, new OccupyHandler());
            r.Register(EffectKind.WorkInput, new WorkInputHandler());
            r.Register(EffectKind.RecipeWork, new RecipeWorkHandler());
            r.Register(EffectKind.Fuel, new FuelHandler());
            r.Register(EffectKind.Relieve, new RelieveHandler());
            r.Register(EffectKind.Play, new PlayHandler());
            r.Register(EffectKind.Plant, new PlantHandler());     // P2-3: crops over days (EffectHandlers.P23.cs)
            r.Register(EffectKind.Tend, new TendHandler());
            r.Register(EffectKind.Harvest, new HarvestHandler());
            r.Register(EffectKind.Inscribe, new InscribeHandler());     // D30 WP2: records on tokens (EffectHandlers.D30b.cs)
            r.Register(EffectKind.ReadRecord, new ReadRecordHandler());
            r.Register(EffectKind.Sound, new SoundHandler());           // D30 WP2: the rattle alarm
            r.Register(EffectKind.Transport, new TransportHandler()); // D30 catalogue B (EffectHandlers.D30CatB.cs)
            r.Register(EffectKind.Capture, new CaptureHandler()); // D30 catalogue B (EffectHandlers.D30CatB.cs)
        }
    }

    /// <summary>Shared physical helpers of the UN3b handlers (pure functions).</summary>
    internal static class PhysFx
    {
        public static Npc Actor(GodState s, in EffectCall c) { var n = s.Population.Find(c.Actor); return n != null && n.Alive ? n : null; }

        public static bool Carried(Npc npc, int lot, out ItemLot l)
        {
            l = default;
            if (lot == 0 || npc.Carry == null) return false;
            foreach (var x in npc.Carry) if (!x.Empty && x.Id == lot) { l = x; return true; }
            return false;
        }

        /// <summary>The units a USE moves: the whole source lot (the motor keeps no USE quantity between start and completion; split with DROP or TAKE first).</summary>
        public static int Units(in EffectCall c, in ItemLot l) => l.Count;

        public static bool RowHas(InteractionDef row, EffectKind k)
        {
            if (row == null) return false;
            foreach (var e in row.Effects) if (e.Kind == k) return true;
            return false;
        }

        public static MotorStatus Of(MoveStatus m)
        {
            switch (m)
            {
                case MoveStatus.Ok: return MotorStatus.Accepted;
                case MoveStatus.NotEnough: return MotorStatus.NotEnough;
                case MoveStatus.NoRoom: return MotorStatus.NoRoom;
                case MoveStatus.OutOfReach: return MotorStatus.OutOfReach;
                default: return MotorStatus.Invalid;
            }
        }

        /// <summary>
        /// The spoil day of goods UN3b produces: a perishable legacy food (fish) spoils after the ecology's days; everything else keeps
        /// (-1). Cooked fish keeps too: <c>ObjectDef</c> has no spoil field (recorded in the DEV_LOG).
        /// </summary>
        public static int SpoilDayOf(GodState s, Ware w)
        {
            int k = KeepDays(s, w, false);
            return k >= 0 ? (int)SimCalendar.Of(s).Day(s.Tick) + k : -1;
        }

        /// <summary>D19 WP3: the single source of truth for how many days a ware keeps once produced (-1: it keeps): a foraged unit by
        /// UN1's per-forage-food days, a collected or made legacy food (fish) by the ecology's days, everything else keeps.</summary>
        public static int KeepDays(GodState s, Ware w, bool foraged)
        {
            if (foraged) { int idx = HexTypes.ForageIndex(w); return idx >= 0 ? s.Tuning.Unification.UN1.ForageSpoilDays[idx] : 3; }
            if (s.Tuning.Unification.D18.FoodAccounting != 0) { var o = s.Unification?.Book?.OfWare(w); if (o != null && o.KeepDays > 0) return o.KeepDays; } // D30 WP1: the catalogue's keeping time of a made food
            return Wares.IsFood(w) ? PopulationModule.SpoilDays(s.Tuning.Ecology, w) : -1;
        }

        public static bool ValidChannel(short a) => a >= 0 && a < NeedChannels.Count;

        /// <summary>The catalogue id a relief came from: the row's target, else the source lot's object.</summary>
        public static int SourceCat(GodState s, in EffectCall c, Npc npc)
        {
            if (c.Row != null && c.Row.TargetCat != 0) return c.Row.TargetCat;
            if (c.SourceLot != 0 && Carried(npc, c.SourceLot, out var l)) return s.Unification.Book.OfWare(l.Ware)?.CatId ?? 0;
            return 0;
        }

        public static void Relieved(GodState s, EventBuffer ev, Npc npc, NeedChannel ch, int amount, int source, ControlOrigin origin)
        {
            if (amount != 0 && Needs.Apply(s, npc, ch, -amount))
                ev?.Add(new NeedRelieved { Actor = npc.Id, Channel = ch, Amount = amount, Source = source, Origin = origin });
        }
    }

    /// <summary>Eat (3): <c>USE</c> a carried food on self consumes one unit (<c>Eaten</c>) and lowers the channel (A, Hunger) by the object's <c>Nutrition</c>.</summary>
    public sealed class EatHandler : IEffectHandler
    {
        public MotorStatus Validate(GodState s, in EffectCall c)
        {
            var npc = PhysFx.Actor(s, in c);
            if (npc == null) return MotorStatus.Dead;
            if (!PhysFx.Carried(npc, c.SourceLot, out var l)) return MotorStatus.Invalid;
            if (!PhysFx.ValidChannel(c.Effect.A)) return MotorStatus.Invalid;
            var o = s.Unification.Book.OfWare(l.Ware);
            if (o == null || o.Nutrition <= 0) return MotorStatus.NoInteraction; // raw fish and raw meat have nutrition 0 (G2)
            // S3: USE of a food on another person (the feed row) feeds that person: a living body other than the actor
            if (c.Target.Kind == TargetKind.Npc) { var t = s.Population.Find(c.Target.Id); if (t == null || !t.Alive || t.Id == npc.Id || !Bodies.IsPerson(t)) return MotorStatus.Invalid; }
            return MotorStatus.Accepted;
        }

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Validate(s, in c);
            if (st != MotorStatus.Accepted) return st;
            var npc = PhysFx.Actor(s, in c);
            PhysFx.Carried(npc, c.SourceLot, out var l);
            var o = s.Unification.Book.OfWare(l.Ware);
            var eater = c.Target.Kind == TargetKind.Npc ? s.Population.Find(c.Target.Id) : npc;
            if (!Goods.Consume(s, ev, Holder.Carry(npc.Id), l.Id, 1, ConsumeReason.Eaten, eater.Id)) return MotorStatus.NotEnough;
            var u = s.Unification.PersonOf(npc.Id);
            WornGear.Released(u, npc, l.Id); // P2-4: either worn slot
            int nutrition = o.Nutrition;
            int madePm = s.Tuning.Unification.D18.MadeFoodNutritionPermille; // D18 / D15.4: processed food (not a forage food) feeds more (1000 = today)
            if (madePm != 1000 && HexTypes.ForageIndex(l.Ware) < 0) nutrition = (int)System.Math.Min(1000, (long)nutrition * madePm / 1000);
            PhysFx.Relieved(s, ev, eater, (NeedChannel)c.Effect.A, nutrition, o.CatId, c.Origin);
            if (eater != npc) UnifiedLife.Fed(s, ev, npc, eater, l.Ware); // S3: an infant fed is held by its feeder
            return MotorStatus.Accepted;
        }
    }

    /// <summary>NeedRelief (4): A channel, B relief points, once at completion; in a row with Occupy it applies every row Ticks of occupancy instead (the occupancy tick).</summary>
    public sealed class NeedReliefHandler : IEffectHandler
    {
        public MotorStatus Validate(GodState s, in EffectCall c)
        {
            var npc = PhysFx.Actor(s, in c);
            if (npc == null) return MotorStatus.Dead;
            if (!PhysFx.ValidChannel(c.Effect.A)) return MotorStatus.Invalid;
            // D26: resting on oneself with nothing in hand (the bare rest row) needs soft ground to lie on
            if (c.Target.Kind == TargetKind.Self && c.SourceLot == 0 && !PhysFx.RowHas(c.Row, EffectKind.Occupy) && !PrimitiveRows.SoftGround(s, npc.Node)) return MotorStatus.BadSite;
            return MotorStatus.Accepted;
        }

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Validate(s, in c);
            if (st != MotorStatus.Accepted) return st;
            if (PhysFx.RowHas(c.Row, EffectKind.Occupy)) return MotorStatus.Accepted; // periodic: Occupancy.Tick applies it
            var npc = PhysFx.Actor(s, in c);
            PhysFx.Relieved(s, ev, npc, (NeedChannel)c.Effect.A, c.Effect.B, PhysFx.SourceCat(s, in c, npc), c.Origin);
            return MotorStatus.Accepted;
        }
    }

    /// <summary>
    /// CollectRaw (5), the physical extraction gate (§D9.1 b 7): A ware, B units (0 = 1), C the collection design. Accepted only when a
    /// completed, operational compatible building lies within its radius of the node (else <c>Blocked</c>), its store has room
    /// counting reservations (<c>Full</c>), the collector can carry the units (<c>NoRoom</c>) and the node has stock (<c>NotEnough</c>).
    /// At completion: <c>World.TakeRaw</c>, <c>Produce(Collected)</c> into the carry, a reservation for <c>ReserveTicks</c>.
    /// </summary>
    public sealed class CollectRawHandler : IEffectHandler
    {
        /// <summary>P1 / R90.1 (Herd 21): the animal follows on a lead in the person's hand: the hands must be empty and one animal is
        /// led at a time; its weight is unchanged but does not count against the carry strength (it walks). Otherwise as CollectRaw.</summary>
        public readonly bool Lead;

        public CollectRawHandler(bool lead = false) { Lead = lead; }

        static int UnitsOf(in EffectCall c) => c.Effect.B > 0 ? c.Effect.B : 1;

        /// <summary>D27 WP2 (batch A): <paramref name="units"/> is the yield of this collection: the collector's level
        /// <see cref="BuildingLevelDef.CollectUnits"/> when set (a deep mine), else the row's B. So the gate (which finds the collector)
        /// comes before the carry room and stock checks, which read the units. A level yield larger than the row's takes the last units
        /// of a node when fewer are left.</summary>
        private MotorStatus Check(GodState s, in EffectCall c, out Npc npc, out RawNode raw, out Building at, out int units)
        {
            npc = PhysFx.Actor(s, in c); raw = null; at = null; units = UnitsOf(in c);
            if (npc == null) return MotorStatus.Dead;
            if (c.Target.Kind != TargetKind.RawNode) return MotorStatus.Invalid;
            raw = World.RawNodeById(s.Unification, c.Target.Id);
            if (raw == null) return MotorStatus.Invalid;
            if (c.Effect.A != 0 && c.Effect.A != raw.Ware) return MotorStatus.NoInteraction;
            int reach = c.Row != null ? c.Row.Reach : Reach.Touch;
            if (s.Territory.Grid.Distance(npc.Node, raw.Node) > reach) return MotorStatus.OutOfReach;
            int rowUnits = units;
            var st = CollectionGate.FindForRow(s, raw, (ushort)c.Effect.C, rowUnits, out at, out units);
            if (st != MotorStatus.Accepted) return st;
            if (units > rowUnits && raw.Stock > 0 && raw.Stock < units) units = System.Math.Max(rowUnits, raw.Stock); // a deep level takes the last units
            if (Lead) { foreach (var l in npc.Carry) if (!l.Empty) return MotorStatus.NoRoom; if (units != 1) return MotorStatus.Invalid; }
            else if (PopulationModule.Room(s, npc, (Ware)raw.Ware) < units) return MotorStatus.NoRoom;
            if (raw.Stock < units) return MotorStatus.NotEnough;
            // P2-1 (D25.14, OQ-1 default): a deposit with operating food needs the units paid for, or a food lot in the collector's store
            var dep = World.DepositOf(s, raw);
            if (dep != null && dep.FoodPerUnits > 0 && raw.Fed < units && FoodLot(s, at) == 0) return MotorStatus.NotEnough;
            return MotorStatus.Accepted;
        }

        /// <summary>P2-1: the lowest-id food lot (catalogue nutrition &gt; 0) in a collection building's store, or 0.</summary>
        public static int FoodLot(GodState s, Building at)
        {
            if (at == null || at.Storage == 0) return 0;
            var bin = Goods.BinById(s.Population, at.Storage);
            if (bin == null) return 0;
            var book = s.Unification.Book;
            int best = 0;
            foreach (var l in bin.Lots)
            {
                if (l.Empty || (best != 0 && l.Id >= best)) continue;
                var o = book.OfWare(l.Ware);
                if (o != null && o.Nutrition > 0) best = l.Id;
            }
            return best;
        }

        /// <summary>
        /// P2-1 (D25.14, OQ-1 default "operating food feeds the collecting worker"): while the units taken exceed the paid units, one food
        /// unit from the collector's store is eaten (<c>ConsumeReason.Eaten</c>, the collecting person as eater) and relieves that person's
        /// Hunger by its nutrition; each unit pays for <c>FoodPerUnits</c> extracted units. Physically accounted, no double charge.
        /// </summary>
        static void PayFood(GodState s, EventBuffer ev, in EffectCall c, Npc npc, RawNode raw, Building at, DepositDef dep, int taken)
        {
            while (raw.Fed < taken)
            {
                int lot = FoodLot(s, at);
                if (lot == 0) break; // Check made sure of one; the tool's extra units are not taken without food (below)
                var bin = Goods.BinById(s.Population, at.Storage);
                Ware w = Ware.None;
                foreach (var l in bin.Lots) if (!l.Empty && l.Id == lot) { w = l.Ware; break; }
                var o = s.Unification.Book.OfWare(w);
                // eaten at the extraction site: the collector stands within the building's collection radius (the gate), not always in touch
                // of its store, so the store's reach check is the gate's (actor 0); the ledger books Eaten, the relief goes to the collector
                if (!Goods.Consume(s, ev, Holder.Bin(at.Storage), lot, 1, ConsumeReason.Eaten, 0, at.Id)) break;
                raw.Fed += dep.FoodPerUnits;
                PhysFx.Relieved(s, ev, npc, NeedChannel.Hunger, o.Nutrition, o.CatId, c.Origin);
            }
            raw.Fed = raw.Fed > taken ? raw.Fed - taken : 0;
        }

        public MotorStatus Validate(GodState s, in EffectCall c) => Check(s, in c, out _, out _, out _, out _);

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Check(s, in c, out var npc, out var raw, out var at, out int units);
            if (st != MotorStatus.Accepted) return st;
            var w = (Ware)raw.Ware;
            int taken = World.TakeRaw(s, raw.Id, units);
            if (taken <= 0) return MotorStatus.NotEnough;
            // D18 / D15.4: a collection made with a tool (a Tool row, its lot in hand) yields more, as far as the node and the carry allow (0 = today)
            int yieldPm = s.Tuning.Unification.D18.ToolYieldPermille;
            var dep = World.DepositOf(s, raw);
            bool fed = dep != null && dep.FoodPerUnits > 0;
            if (yieldPm > 0 && !Lead && !fed && c.SourceLot != 0 && c.Row != null && c.Row.Source == SourceReq.Tool) // P2-1: no unfed extra from a deposit
            {
                int extra = System.Math.Min(units * yieldPm / 1000, PopulationModule.Room(s, npc, w) - taken);
                if (extra > 0 && CollectionGate.Find(s, raw, (ushort)c.Effect.C, taken + extra, out var at2) == MotorStatus.Accepted && at2 == at) taken += World.TakeRaw(s, raw.Id, extra); // the shelter has room for all of it
            }
            if (fed) PayFood(s, ev, in c, npc, raw, at, dep, taken);
            int lot = Goods.Produce(s, ev, Holder.Carry(npc.Id), w, taken, PhysFx.SpoilDayOf(s, w), 0, Owner.None, ProduceReason.Collected, npc.Id, raw.Id);
            UnifiedGoods.SetSource(s, lot, OriginSource.RawNode, raw.Id);
            long res = Reservations.Open(s, ev, at.Id, npc.Id, taken);
            ev?.Add(new RawCollected { Actor = npc.Id, Node = raw.Id, Ware = w, Units = taken, Building = at.Id, Reservation = res, Origin = c.Origin });
            return MotorStatus.Accepted;
        }
    }

    /// <summary>
    /// Deposit (6): A ware (0 any), B a container capacity (0 = the building's storage). A carried lot moves (<c>Deposit</c>) into the
    /// building's Storage, or into an installed container (a Fixture target). The actor's own reservations there are used first; the
    /// room is physical, counting every other open reservation (<c>Full</c>). No owner of the store exists to ask.
    /// </summary>
    public sealed class DepositHandler : IEffectHandler
    {
        private static MotorStatus Check(GodState s, in EffectCall c, out Npc npc, out ItemLot l, out Building b, out int bin, out int units)
        {
            npc = PhysFx.Actor(s, in c); l = default; b = null; bin = 0; units = 0;
            if (npc == null) return MotorStatus.Dead;
            if (!PhysFx.Carried(npc, c.SourceLot, out l)) return MotorStatus.Invalid;
            if (c.Effect.A != 0 && (short)l.Ware != c.Effect.A) return MotorStatus.NoInteraction;
            // P2-2: water goes only into a container whose row names it (a wash basin), never into a store or a container of goods
            bool water = l.Ware == Ware.Water;
            if (water && (c.Target.Kind != TargetKind.Fixture || c.Effect.A != (short)Ware.Water)) return MotorStatus.NoInteraction;
            units = PhysFx.Units(in c, in l);
            if (units > l.Count) return MotorStatus.NotEnough;
            var u = s.Unification;
            if (c.Target.Kind == TargetKind.Building)
            {
                b = Buildings.ById(u, c.Target.Id);
                if (b == null) return MotorStatus.Invalid;
                if (b.Storage == 0) return MotorStatus.NoInteraction;
                if (!Buildings.Operational(s, b)) return MotorStatus.Blocked;
                int mine = System.Math.Min(Reservations.HeldBy(u, b.Id, npc.Id), units);
                int cap = c.Effect.B > 0 ? c.Effect.B : Buildings.Capacity(s, b);
                if (Buildings.Stored(s, b) + Reservations.Held(u, b.Id) - mine + units > cap) return MotorStatus.Full;
                bin = b.Storage;
                return MotorStatus.Accepted;
            }
            if (c.Target.Kind == TargetKind.Fixture)
            {
                b = Fixtures.HolderOf(s, c.Target.Id, out _);
                if (b == null) return MotorStatus.Invalid;
                if (!Buildings.Operational(s, b)) return MotorStatus.Blocked;
                var box = Fixtures.ContainerOf(u, c.Target.Id);
                if (box == null) return MotorStatus.NoInteraction;
                int cap = c.Effect.B > 0 ? c.Effect.B : box.Cap;
                if (water) { int room = cap - Buildings.Units(s, box.Bin); if (room <= 0) return MotorStatus.Full; if (units > room) units = room; } // P2-2: poured in up to the brim; the rest stays in the vessel
                if (Buildings.Units(s, box.Bin) + units > cap) return MotorStatus.Full;
                bin = box.Bin;
                return MotorStatus.Accepted;
            }
            return MotorStatus.Invalid;
        }

        public MotorStatus Validate(GodState s, in EffectCall c) => Check(s, in c, out _, out _, out _, out _, out _);

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Check(s, in c, out var npc, out var l, out var b, out int bin, out int units);
            if (st != MotorStatus.Accepted) return st;
            var r = Goods.Move(s, ev, Holder.Carry(npc.Id), l.Id, units, Holder.Bin(bin), MoveReason.Deposit, npc.Id);
            if (!r.Ok) return PhysFx.Of(r.Status);
            if (bin == b.Storage) Reservations.Consume(s, b.Id, npc.Id, units);
            var u = s.Unification.PersonOf(npc.Id);
            WornGear.Released(u, npc, l.Id); // P2-4: either worn slot
            ev?.Add(new Deposited { Actor = npc.Id, Building = b.Id, Lot = r.IntoLot, Ware = l.Ware, Units = units, Origin = c.Origin });
            return MotorStatus.Accepted;
        }
    }

    /// <summary>
    /// Install (7): A 0 installs a carried furnishing into a building's Fixtures bin up to the level's <c>FixtureSlots</c> (<c>Full</c>);
    /// A 1 (a Fixture target, empty hand) uninstalls it into the actor's carry (not while someone lies on it, <c>Occupied</c>, nor
    /// while its container holds goods, <c>Blocked</c>). Anyone may install or remove.
    /// </summary>
    public sealed class InstallHandler : IEffectHandler
    {
        private static MotorStatus Check(GodState s, in EffectCall c, out Npc npc, out Building b, out int lot)
        {
            npc = PhysFx.Actor(s, in c); b = null; lot = 0;
            if (npc == null) return MotorStatus.Dead;
            var u = s.Unification;
            if (c.Effect.A == 0)
            {
                if (c.Target.Kind != TargetKind.Building) return MotorStatus.Invalid;
                b = Buildings.ById(u, c.Target.Id);
                if (b == null) return MotorStatus.Invalid;
                if (!PhysFx.Carried(npc, c.SourceLot, out var l)) return MotorStatus.Invalid;
                if (!Fixtures.IsFurnishing(u.Book, l.Ware) || b.Fixtures == 0) return MotorStatus.NoInteraction;
                if (!Buildings.Operational(s, b)) return MotorStatus.Blocked;
                if (Fixtures.Count(s, b) + l.Count > Fixtures.Slots(s, b)) return MotorStatus.Full;
                lot = l.Id;
                return MotorStatus.Accepted;
            }
            if (c.Target.Kind != TargetKind.Fixture) return MotorStatus.Invalid;
            b = Fixtures.HolderOf(s, c.Target.Id, out var f);
            if (b == null) return MotorStatus.Invalid;
            foreach (var o in u.Occupancy) if (o.Building == b.Id && o.Fixture == f.Id) return MotorStatus.Occupied;
            var box = Fixtures.ContainerOf(u, f.Id);
            if (box != null && Buildings.Units(s, box.Bin) > 0) return MotorStatus.Blocked;
            if (UnifiedGoods.Hauled(s, f.Ware) ? !UnifiedGoods.HaulFits(npc, f.Count) : PopulationModule.Room(s, npc, f.Ware) < f.Count) return MotorStatus.NoRoom; // D30: a furnishing heavier than the strength is dragged away (empty hands), as TAKE moves it
            lot = f.Id;
            return MotorStatus.Accepted;
        }

        public MotorStatus Validate(GodState s, in EffectCall c) => Check(s, in c, out _, out _, out _);

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Check(s, in c, out var npc, out var b, out int lot);
            if (st != MotorStatus.Accepted) return st;
            return c.Effect.A == 0
                ? Fixtures.Install(s, ev, npc, b, lot, c.Control.Slot, c.Origin)
                : Fixtures.Uninstall(s, ev, npc, b, lot, c.Control.Slot, c.Origin);
        }
    }

    /// <summary>Occupy (8): A places offered (0 = the level's SleepSpots, or 1 for a fixture). One body per spot, first come first served (<c>Occupied</c>); a ruined building is <c>Blocked</c>.</summary>
    public sealed class OccupyHandler : IEffectHandler
    {
        private static MotorStatus Check(GodState s, in EffectCall c, out Npc npc, out Building b, out int fixture, out int spot)
        {
            npc = PhysFx.Actor(s, in c); b = null; fixture = 0; spot = -1;
            if (npc == null) return MotorStatus.Dead;
            var u = s.Unification;
            if (c.Target.Kind == TargetKind.Building) b = Buildings.ById(u, c.Target.Id);
            else if (c.Target.Kind == TargetKind.Fixture) { b = Fixtures.HolderOf(s, c.Target.Id, out _); fixture = c.Target.Id; }
            else return MotorStatus.Invalid;
            if (b == null) return MotorStatus.Invalid;
            if (!Buildings.Operational(s, b)) return MotorStatus.Blocked;
            var mine = Occupancy.Of(u, npc.Id);
            if (mine != null && mine.Building == b.Id && mine.Fixture == fixture) { spot = mine.Spot; return MotorStatus.Accepted; }
            int places = Occupancy.PlacesOf(s, b, fixture, c.Effect.A);
            Occupancy.Taken(u, b.Id, fixture, out spot, places);
            return spot < 0 ? MotorStatus.Occupied : MotorStatus.Accepted;
        }

        public MotorStatus Validate(GodState s, in EffectCall c) => Check(s, in c, out _, out _, out _, out _);

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Check(s, in c, out var npc, out var b, out int fixture, out int spot);
            if (st != MotorStatus.Accepted) return st;
            var mine = Occupancy.Of(s.Unification, npc.Id);
            if (mine != null && mine.Building == b.Id && mine.Fixture == fixture) return MotorStatus.Accepted;
            Occupancy.Enter(s, ev, npc, b, fixture, spot, c.Row, c.Origin);
            return MotorStatus.Accepted;
        }
    }

    /// <summary>WorkInput (9): A ware (0 any); moves a carried lot into the workstation's WorkInput bin (<c>WorkInput</c>), up to <c>WorkInCap</c> units (<c>Full</c>).</summary>
    public sealed class WorkInputHandler : IEffectHandler
    {
        private static MotorStatus Check(GodState s, in EffectCall c, out Npc npc, out ItemLot l, out Building b)
        {
            npc = PhysFx.Actor(s, in c); l = default; b = null;
            if (npc == null) return MotorStatus.Dead;
            if (c.Target.Kind != TargetKind.Building) return MotorStatus.Invalid;
            b = Buildings.ById(s.Unification, c.Target.Id);
            if (b == null) return MotorStatus.Invalid;
            if (!PhysFx.Carried(npc, c.SourceLot, out l)) return MotorStatus.Invalid;
            if (b.WorkIn == 0 || c.Effect.A != 0 && (short)l.Ware != c.Effect.A) return MotorStatus.NoInteraction;
            if (!Buildings.Operational(s, b)) return MotorStatus.Blocked;
            int units = PhysFx.Units(in c, in l);
            if (units > l.Count) return MotorStatus.NotEnough;
            if (Buildings.Units(s, b.WorkIn) + units > s.Tuning.Unification.UN3.WorkInCap) return MotorStatus.Full;
            return MotorStatus.Accepted;
        }

        public MotorStatus Validate(GodState s, in EffectCall c) => Check(s, in c, out _, out _, out _);

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Check(s, in c, out var npc, out var l, out var b);
            if (st != MotorStatus.Accepted) return st;
            var r = Goods.Move(s, ev, Holder.Carry(npc.Id), l.Id, PhysFx.Units(in c, in l), Holder.Bin(b.WorkIn), MoveReason.WorkInput, npc.Id);
            if (!r.Ok) return PhysFx.Of(r.Status);
            var u = s.Unification.PersonOf(npc.Id);
            WornGear.Released(u, npc, l.Id); // P2-4: either worn slot
            return MotorStatus.Accepted;
        }
    }

    /// <summary>RecipeWork (10): A recipe id (0 = by the control's design id). <c>NoInteraction</c> (no such recipe here), <c>Busy</c> (another worker), <c>Blocked</c>, <c>NotEnough</c>, <c>Full</c>.</summary>
    public sealed class RecipeWorkHandler : IEffectHandler
    {
        private static MotorStatus Check(GodState s, in EffectCall c, bool busy, out Building b, out RecipeDef r)
        {
            b = null; r = null;
            if (PhysFx.Actor(s, in c) == null) return MotorStatus.Dead;
            if (c.Target.Kind != TargetKind.Building) return MotorStatus.Invalid;
            b = Buildings.ById(s.Unification, c.Target.Id);
            if (b == null) return MotorStatus.Invalid;
            r = Workstations.RecipeOf(s, b, c.Effect.A, c.Control.Design);
            if (r == null || r.Crop) return MotorStatus.NoInteraction; // P2-3: a crop is planted (Plant), not worked
            if (busy && Workstations.BusyFor(s, b.Id, c.Actor)) return MotorStatus.Busy;
            return Workstations.CanRun(s, b, r);
        }

        public MotorStatus Validate(GodState s, in EffectCall c) => Check(s, in c, true, out _, out _);

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var u = s.Unification;
            if (c.Target.Kind == TargetKind.Building) Workstations.Ended(u, c.Target.Id, c.Actor);
            var st = Check(s, in c, false, out var b, out var r);
            if (st != MotorStatus.Accepted) return st;
            int outs = Workstations.Run(s, ev, b, r, c.Actor);
            ev?.Add(new RecipeCompleted { Building = b.Id, Actor = c.Actor, Recipe = r.Id, Outputs = outs, Origin = c.Origin });
            return MotorStatus.Accepted;
        }
    }

    /// <summary>Fuel (11): A ticks one wood burns, B radius, C relief per period. A carried wood unit is consumed (<c>ProcessInput</c>) and its burning time added (<c>Full</c> beyond <c>MaxFuelTicks</c>).</summary>
    public sealed class FuelHandler : IEffectHandler
    {
        private static int TicksOf(GodState s, in EffectCall c, HearthState h) => c.Effect.A > 0 ? c.Effect.A : h.TicksPerWood;

        private static MotorStatus Check(GodState s, in EffectCall c, out Npc npc, out HearthState h, out Building b)
        {
            npc = PhysFx.Actor(s, in c); h = null; b = null;
            if (npc == null) return MotorStatus.Dead;
            if (c.Target.Kind != TargetKind.Building) return MotorStatus.Invalid;
            b = Buildings.ById(s.Unification, c.Target.Id);
            if (b == null) return MotorStatus.Invalid;
            h = Workstations.HearthOf(s.Unification, b.Id);
            if (h == null) return MotorStatus.NoInteraction;
            if (!PhysFx.Carried(npc, c.SourceLot, out _)) return MotorStatus.Invalid;
            if (!Buildings.Operational(s, b)) return MotorStatus.Blocked;
            if (h.FuelTicks + TicksOf(s, in c, h) > s.Tuning.Unification.UN3.MaxFuelTicks) return MotorStatus.Full;
            return MotorStatus.Accepted;
        }

        public MotorStatus Validate(GodState s, in EffectCall c) => Check(s, in c, out _, out _, out _);

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Check(s, in c, out var npc, out var h, out var b);
            if (st != MotorStatus.Accepted) return st;
            if (!Goods.Consume(s, ev, Holder.Carry(npc.Id), c.SourceLot, 1, ConsumeReason.ProcessInput, npc.Id, b.Id)) return MotorStatus.NotEnough;
            h.FuelTicks += TicksOf(s, in c, h);
            if (c.Effect.B > 0) h.Radius = c.Effect.B;
            if (c.Effect.C > 0) h.Relief = c.Effect.C;
            return MotorStatus.Accepted;
        }
    }

    /// <summary>
    /// Relieve (19): A channel (Bladder), B relief, C waste a latrine holds. At an installed latrine with room, one Waste unit goes into
    /// its container (<c>Excreted</c>); a full latrine, or any outdoor target, leaves the Waste on the ground at the actor's node and
    /// raises Hygiene and Room pressure of the persons within <c>OutdoorRadius</c> (G8). Waste is an ordinary lot: the ledger books it.
    /// </summary>
    public sealed class RelieveHandler : IEffectHandler
    {
        public MotorStatus Validate(GodState s, in EffectCall c)
        {
            if (PhysFx.Actor(s, in c) == null) return MotorStatus.Dead;
            if (!PhysFx.ValidChannel(c.Effect.A)) return MotorStatus.Invalid;
            if (c.Target.Kind == TargetKind.Fixture)
            {
                var b = Fixtures.HolderOf(s, c.Target.Id, out _);
                if (b == null) return MotorStatus.Invalid;
                if (!Buildings.Operational(s, b)) return MotorStatus.Blocked;
            }
            return MotorStatus.Accepted;
        }

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Validate(s, in c);
            if (st != MotorStatus.Accepted) return st;
            var npc = PhysFx.Actor(s, in c);
            var u = s.Unification;
            var t = s.Tuning.Unification.UN3;
            PhysFx.Relieved(s, ev, npc, (NeedChannel)c.Effect.A, c.Effect.B, PhysFx.SourceCat(s, in c, npc), c.Origin);
            var box = c.Target.Kind == TargetKind.Fixture ? Fixtures.ContainerOf(u, c.Target.Id) : null;
            int cap = box == null ? 0 : c.Effect.C > 0 ? System.Math.Min(c.Effect.C, box.Cap) : box.Cap;
            if (box != null && Buildings.Units(s, box.Bin) < cap)
            {
                int lot = Goods.Produce(s, ev, Holder.Bin(box.Bin), Ware.Waste, 1, -1, 0, Owner.None, ProduceReason.Excreted, npc.Id, box.Building);
                if (lot != 0)
                {
                    UnifiedGoods.SetSource(s, lot, OriginSource.Npc, npc.Id);
                    ev?.Add(new WasteProduced { Building = box.Building, Actor = npc.Id, Units = 1 });
                    return MotorStatus.Accepted;
                }
            }
            // outdoors (or a full latrine): the waste lies where the body is; the persons near it feel it
            int g = Goods.Produce(s, ev, Holder.Ground(npc.Node), Ware.Waste, 1, t.OutdoorWasteDays > 0 ? (int)SimCalendar.Of(s).Day(s.Tick) + t.OutdoorWasteDays : -1, 0, Owner.None, ProduceReason.Excreted, npc.Id, 0); // E1b: it decomposes
            if (g != 0) { UnifiedGoods.SetSource(s, g, OriginSource.Npc, npc.Id); ev?.Add(new WasteProduced { Building = 0, Actor = npc.Id, Units = 1 }); }
            var hits = u.Scratch;
            u.Index.MarkDirty();
            int n = u.Index.Nearest(s, npc.Node, t.OutdoorRadius, SpatialKind.Npc, hits);
            for (int i = 0; i < n; i++)
            {
                var other = s.Population.Find(hits[i].Id);
                if (other == null || !other.Alive) continue;
                Needs.Apply(s, other, NeedChannel.Hygiene, t.OutdoorHygiene);
                Needs.Apply(s, other, NeedChannel.Room, t.OutdoorRoom);
            }
            return MotorStatus.Accepted;
        }
    }

    /// <summary>
    /// Play (20): A Fun relief with a toy. Social is relieved only when another person's Play happened within <c>PlayNodes</c> in the
    /// last <c>PlayWindowTicks</c>: shared play needs a second person's own actions, never a consent flag.
    /// </summary>
    public sealed class PlayHandler : IEffectHandler
    {
        public MotorStatus Validate(GodState s, in EffectCall c)
        {
            var npc = PhysFx.Actor(s, in c);
            if (npc == null) return MotorStatus.Dead;
            if (c.SourceLot != 0 && !PhysFx.Carried(npc, c.SourceLot, out _)) return MotorStatus.Invalid;
            return MotorStatus.Accepted;
        }

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Validate(s, in c);
            if (st != MotorStatus.Accepted) return st;
            var npc = PhysFx.Actor(s, in c);
            var u = s.Unification;
            var t = s.Tuning.Unification.UN3;
            int src = PhysFx.SourceCat(s, in c, npc);
            PhysFx.Relieved(s, ev, npc, NeedChannel.Fun, c.Effect.A, src, c.Origin);
            bool shared = false;
            int mutual = s.Tuning.Unification.D26.PlayMutualSocial;
            for (int i = 0; i < u.Plays.Count; i++)
            {
                var p = u.Plays[i];
                if (!(p.Npc != npc.Id && p.Tick >= s.Tick - t.PlayWindowTicks && s.Territory.Grid.Distance(p.Node, npc.Node) <= t.PlayNodes)) continue;
                shared = true;
                if (mutual <= 0) break;
                // D26: the earlier player shares the play too (each earlier partner in the window once per later play)
                bool seen = false;
                for (int j = 0; j < i && !seen; j++) seen = u.Plays[j].Npc == p.Npc && u.Plays[j].Tick >= s.Tick - t.PlayWindowTicks && s.Territory.Grid.Distance(u.Plays[j].Node, npc.Node) <= t.PlayNodes;
                if (seen) continue;
                var other = s.Population.Find(p.Npc);
                if (other != null && other.Alive) PhysFx.Relieved(s, ev, other, NeedChannel.Social, mutual, src, c.Origin);
            }
            if (shared) PhysFx.Relieved(s, ev, npc, NeedChannel.Social, t.PlaySocialRelief, src, c.Origin);
            u.Plays.Add(new PlayRec { Npc = npc.Id, Node = npc.Node, Tick = s.Tick });
            return MotorStatus.Accepted;
        }
    }
}
