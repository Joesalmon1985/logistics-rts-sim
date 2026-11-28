namespace God.Sim.Unified
{
    /// <summary>UN4's rows of the event catalogue (contracts 23.12, block 1240-1249). OWNER: UN4. No owner or permission field; founder and contributors are provenance.</summary>
    public static partial class UnifiedEvents
    {
        // A property (not a field), so the concatenation never depends on the initialisation order of partial files.
        private static ReadOnlyArray<EventInfo> UN4 => new ReadOnlyArray<EventInfo>(
            new EventInfo(typeof(SitePlaced), 1240, 1, TelemetryDomain.Construction, EventCatalog.Generic, false, "intended table fact_site"),
            new EventInfo(typeof(SitePlaceFailed), 1241, 1, TelemetryDomain.Construction, EventCatalog.Generic, false, "intended table fact_site"),
            new EventInfo(typeof(MaterialContributed), 1242, 1, TelemetryDomain.Construction, EventCatalog.Generic, true, "intended table fact_site_contribution"),
            new EventInfo(typeof(LabourContributed), 1243, 1, TelemetryDomain.Construction, EventCatalog.Generic, true, "intended table fact_site_contribution"),
            new EventInfo(typeof(SiteCompleted), 1244, 1, TelemetryDomain.Construction, EventCatalog.Generic, false, "intended table fact_building_completed"));
    }

    /// <summary>1240: a known design was placed as an unfinished site by USE (no goods appear).</summary>
    public sealed class SitePlaced : DomainEvent
    {
        public int Site, Node, Founder;
        public ushort Design;
        public byte Level, Facing;
        public ControlOrigin Origin;
    }

    /// <summary>1241: a placement reached completion but its rule no longer held (the reason is observable feedback).</summary>
    public sealed class SitePlaceFailed : DomainEvent
    {
        public int Actor, Node;
        public ushort Design;
        public MotorStatus Reason;
        public ControlOrigin Origin;
    }

    /// <summary>1242 (HV): carried material moved into a site bin (<c>MoveReason.Contribute</c>).</summary>
    public sealed class MaterialContributed : DomainEvent
    {
        public int Site, Actor, Lot, Units, Remaining;
        public Ware Ware;
        public ControlOrigin Origin;
    }

    /// <summary>1243 (HV): one labour unit completed on a site.</summary>
    public sealed class LabourContributed : DomainEvent
    {
        public int Site, Actor, Ticks, LabourDone, LabourNeed;
        public ControlOrigin Origin;
    }

    /// <summary>1244 (spec name BuildingCompleted; renamed: God.Sim.BuildingCompleted is a legacy event): a site's labour and materials were complete and it became a building (materials consumed <c>Built</c> now).</summary>
    public sealed class SiteCompleted : DomainEvent
    {
        public int Building, Site, Node, Founder, Contributors;
        public ushort Design;
        public byte Level;
        public ControlOrigin Origin;
    }
}
