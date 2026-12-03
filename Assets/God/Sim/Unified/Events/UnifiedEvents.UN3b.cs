namespace God.Sim.Unified
{
    /// <summary>
    /// UN3b's rows of the event catalogue (contracts 23.12, block 1250-1251 and 1260-1279; 1270-1272 P2-3 crops, 1273-1279 spare). OWNER: UN3b. No event
    /// carries an owner or permission field; every action event carries its <see cref="ControlOrigin"/>. Table "generic" until UN11a
    /// lands the intended tables in migration 0044 (columns in the DEV_LOG UN3b record).
    /// </summary>
    public static partial class UnifiedEvents
    {
        // A property (not a field), so the concatenation never depends on the initialisation order of partial files.
        private static ReadOnlyArray<EventInfo> UN3b => new ReadOnlyArray<EventInfo>(
            new EventInfo(typeof(FixtureInstalled), 1250, 1, TelemetryDomain.Construction, EventCatalog.Generic, false, "intended table fact_fixture"),
            new EventInfo(typeof(FixtureRemoved), 1251, 1, TelemetryDomain.Construction, EventCatalog.Generic, false, "intended table fact_fixture"),
            new EventInfo(typeof(InteractionStarted), 1260, 1, TelemetryDomain.Interaction, EventCatalog.Generic, true, "intended table fact_interaction"),
            new EventInfo(typeof(InteractionCompleted), 1261, 1, TelemetryDomain.Interaction, EventCatalog.Generic, true, "intended table fact_interaction"),
            new EventInfo(typeof(RawCollected), 1262, 1, TelemetryDomain.Interaction, EventCatalog.Generic, false, "intended table fact_raw_collected"),
            new EventInfo(typeof(Deposited), 1263, 1, TelemetryDomain.Interaction, EventCatalog.Generic, false, "intended table fact_deposit"),
            new EventInfo(typeof(ReservationOpened), 1264, 1, TelemetryDomain.Interaction, EventCatalog.Generic, false, "intended table fact_reservation"),
            new EventInfo(typeof(ReservationExpired), 1265, 1, TelemetryDomain.Interaction, EventCatalog.Generic, false, "intended table fact_reservation"),
            new EventInfo(typeof(RecipeCompleted), 1266, 1, TelemetryDomain.Interaction, EventCatalog.Generic, false, "intended table fact_recipe"),
            new EventInfo(typeof(OccupancyChanged), 1267, 1, TelemetryDomain.Interaction, EventCatalog.Generic, false, "intended table fact_occupancy"),
            new EventInfo(typeof(NeedRelieved), 1268, 1, TelemetryDomain.Interaction, EventCatalog.Generic, true, "Full recording; intended table fact_need_relief"),
            new EventInfo(typeof(WasteProduced), 1269, 1, TelemetryDomain.Interaction, EventCatalog.Generic, false, "intended table fact_need_relief (waste rows)"),
            new EventInfo(typeof(CropPlanted), 1270, 1, TelemetryDomain.Interaction, EventCatalog.Generic, false, "P2-3; intended table fact_crop"),
            new EventInfo(typeof(CropHarvested), 1271, 1, TelemetryDomain.Interaction, EventCatalog.Generic, false, "P2-3; intended table fact_crop"),
            new EventInfo(typeof(CropRotted), 1272, 1, TelemetryDomain.Interaction, EventCatalog.Generic, false, "P2-3; intended table fact_crop (waste, D24)"));
    }

    /// <summary>1250: a furnishing lot moved into a building's Fixtures bin (<c>MoveReason.Install</c>). Anyone may install.</summary>
    public sealed class FixtureInstalled : DomainEvent
    {
        public int Building, Actor, Lot;
        public Ware Ware;
        public byte Slot;
        public ControlOrigin Origin;
    }

    /// <summary>1251: an installed lot moved back into a carry (<c>MoveReason.Uninstall</c>), or fell out (Actor 0) when it left by another path.</summary>
    public sealed class FixtureRemoved : DomainEvent
    {
        public int Building, Actor, Lot;
        public Ware Ware;
        public byte Slot;
        public ControlOrigin Origin;
    }

    /// <summary>1260 (HV): the resolver started a USE (an interaction row) that runs <see cref="Ticks"/>.</summary>
    public sealed class InteractionStarted : DomainEvent
    {
        public int Actor;
        public Prim Control;
        public TargetKind TargetKind;
        public int Target;
        public byte Slot;
        public int Ticks;
        public ControlOrigin Origin;
    }

    /// <summary>1261 (HV): a USE ran its ticks and its effects applied (<see cref="Effects"/> of them; <see cref="Status"/> the first refusal, if any).</summary>
    public sealed class InteractionCompleted : DomainEvent
    {
        public int Actor;
        public Prim Control;
        public TargetKind TargetKind;
        public int Target;
        public byte Slot;
        public byte Effects;
        public MotorStatus Status;
        public ControlOrigin Origin;
        /// <summary>S2: the first effect kind of the row, and the carried tool used as its source (a <c>Tool</c> row), else None.</summary>
        public EffectKind Effect;
        public Ware Tool;
        public int ToolLot;
    }

    /// <summary>1262: one collection: <see cref="Units"/> taken from raw node <see cref="Node"/> into the collector's carry (<c>Collected</c>), a reservation opened at <see cref="Building"/>.</summary>
    public sealed class RawCollected : DomainEvent
    {
        public int Actor, Node;
        public Ware Ware;
        public int Units, Building;
        public long Reservation;
        public ControlOrigin Origin;
    }

    /// <summary>1263: a carried lot moved into a building's store or an installed container (<c>MoveReason.Deposit</c>).</summary>
    public sealed class Deposited : DomainEvent
    {
        public int Actor, Building, Lot;
        public Ware Ware;
        public int Units;
        public ControlOrigin Origin;
    }

    /// <summary>1264: a capacity hold of <see cref="Units"/> at a building's store, until <see cref="Expires"/>. Never title, never exclusivity.</summary>
    public sealed class ReservationOpened : DomainEvent
    {
        public long Reservation;
        public int Building, Actor, Units;
        public long Expires;
    }

    /// <summary>1265: a reservation lapsed (expiry, destination removed); the goods stay exactly where they physically are. <see cref="Units"/> still held when it lapsed.</summary>
    public sealed class ReservationExpired : DomainEvent
    {
        public long Reservation;
        public int Building, Actor, Units;
    }

    /// <summary>1266: a recipe ran at a workstation: inputs consumed (<c>ProcessInput</c>), <see cref="Outputs"/> units produced (<c>Crafted</c>).</summary>
    public sealed class RecipeCompleted : DomainEvent
    {
        public int Building, Actor;
        public ushort Recipe;
        public int Outputs;
        public ControlOrigin Origin;
    }

    /// <summary>1267: a body took (<see cref="Entered"/>) or left a sleeping or seating spot (the building's, or the installed <see cref="Fixture"/>'s).</summary>
    public sealed class OccupancyChanged : DomainEvent
    {
        public int Building, Actor, Fixture;
        public byte Spot;
        public bool Entered;
        public ControlOrigin Origin;
    }

    /// <summary>1268 (Full): a need channel fell by <see cref="Amount"/> pressure points; <see cref="Source"/> the catalogue id (or building id for a hearth) that relieved it.</summary>
    public sealed class NeedRelieved : DomainEvent
    {
        public int Actor;
        public NeedChannel Channel;
        public int Amount;
        public int Source;
        public ControlOrigin Origin;
    }

    /// <summary>1269: waste units produced (<c>Excreted</c>): into a latrine's container (<see cref="Building"/>), or on the ground outdoors (Building 0).</summary>
    public sealed class WasteProduced : DomainEvent
    {
        public int Building, Actor, Units;
    }

    /// <summary>1270 (P2-3): a crop of <see cref="Recipe"/> was planted on <see cref="Plot"/> of a Field building (its inputs spent, <c>ProcessInput</c>); ripe at <see cref="Ripe"/>.</summary>
    public sealed class CropPlanted : DomainEvent
    {
        public int Building, Actor;
        public byte Plot;
        public ushort Recipe;
        public long Ripe;
        public ControlOrigin Origin;
    }

    /// <summary>1271 (P2-3): a ripe crop was harvested: <see cref="Outputs"/> units produced (<c>Crafted</c>) after <see cref="Tends"/> days of tending.</summary>
    public sealed class CropHarvested : DomainEvent
    {
        public int Building, Actor;
        public byte Plot;
        public ushort Recipe;
        public byte Tends;
        public int Outputs;
        public ControlOrigin Origin;
    }

    /// <summary>1272 (P2-3): a crop was lost unharvested (left ripe past <c>P23.CropRotTicks</c>, or its field was removed): <see cref="Units"/> it would have yielded at most.</summary>
    public sealed class CropRotted : DomainEvent
    {
        public int Building;
        public byte Plot;
        public ushort Recipe;
        public int Units;
    }
}
