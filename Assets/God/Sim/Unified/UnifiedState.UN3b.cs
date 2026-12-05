using System.Collections.Generic;

namespace God.Sim.Unified
{
    /// <summary>A hearth's burning state (OWNER UN3b): fuel left in ticks, the warming radius and relief (from its Fuel row).</summary>
    public sealed class HearthState
    {
        public int Building;
        public int FuelTicks;
        public int TicksPerWood, Radius, Relief;

        public bool Lit => FuelTicks > 0;
        public void AddTo(ref StateHasher h) { h.Add(Building); h.Add(FuelTicks); h.Add(TicksPerWood); h.Add(Radius); h.Add(Relief); }
    }

    /// <summary>
    /// One body on one sleeping or seating place (OWNER UN3b): the building, the installed fixture lot (0 = one of the building's
    /// basic spots), the spot index within that place, and the data-defined relief applied every <see cref="Period"/> ticks
    /// (channel and amount pairs of the Occupy row's NeedRelief effects). Physical occupancy only: first come first served, no right.
    /// </summary>
    public sealed class OccupancyRec
    {
        public int Npc, Building, Fixture;
        public byte Spot;
        public int Period;
        public long Since, Next;
        public short[] Relief = new short[0];

        public void AddTo(ref StateHasher h)
        {
            h.Add(Npc); h.Add(Building); h.Add(Fixture); h.Add(Spot); h.Add(Period); h.Add(Since); h.Add(Next);
            h.Add(Relief.Length); foreach (var r in Relief) h.Add(r);
        }
    }

    /// <summary>The container bin inside an installed fixture (a chest, a latrine), OWNER UN3b: capacity in units.</summary>
    public sealed class ContainerRec
    {
        public int Lot, Building, Bin, Cap;

        public void AddTo(ref StateHasher h) { h.Add(Lot); h.Add(Building); h.Add(Bin); h.Add(Cap); }
    }

    /// <summary>A recent Play (for shared play's Social relief): who, where, when.</summary>
    public struct PlayRec
    {
        public int Npc, Node;
        public long Tick;

        public void AddTo(ref StateHasher h) { h.Add(Npc); h.Add(Node); h.Add(Tick); }
    }

    /// <summary>A recipe being worked at a workstation (the worker's USE in progress), so a second worker is <c>Busy</c>.</summary>
    public struct WorkRun
    {
        public int Building, Npc;

        public void AddTo(ref StateHasher h) { h.Add(Building); h.Add(Npc); }
    }

    /// <summary>
    /// UN3b's saved state (contracts 23.8, 23.14), hashed in the <c>AddToUN3</c> slot. Sorted lists, public fields, no dictionaries.
    /// <see cref="ReservationIds"/> runs parallel to UN0's <see cref="Reservations"/> (one serial per reservation, for the events).
    /// </summary>
    public sealed partial class UnifiedState
    {
        public long NextReservationId = 1;
        public List<long> ReservationIds = new List<long>();
        /// <summary>By building id.</summary>
        public List<HearthState> Hearths = new List<HearthState>();
        /// <summary>By npc id.</summary>
        public List<OccupancyRec> Occupancy = new List<OccupancyRec>();
        /// <summary>By fixture lot id.</summary>
        public List<ContainerRec> Containers = new List<ContainerRec>();
        /// <summary>Ascending tick (pruned after <c>PlayWindowTicks</c>).</summary>
        public List<PlayRec> Plays = new List<PlayRec>();
        /// <summary>By (building, npc).</summary>
        public List<WorkRun> WorkRuns = new List<WorkRun>();

        partial void AddToUN3(ref StateHasher h)
        {
            h.Add(NextReservationId);
            h.Add(ReservationIds.Count); foreach (long x in ReservationIds) h.Add(x);
            h.Add(Hearths.Count); foreach (var x in Hearths) x.AddTo(ref h);
            h.Add(Occupancy.Count); foreach (var x in Occupancy) x.AddTo(ref h);
            h.Add(Containers.Count); foreach (var x in Containers) x.AddTo(ref h);
            h.Add(Plays.Count); foreach (var x in Plays) x.AddTo(ref h);
            h.Add(WorkRuns.Count); foreach (var x in WorkRuns) x.AddTo(ref h);
            AddCropsTo(ref h); // P2-3: only when a crop grows (UnifiedState.P23.cs)
            AddInscriptionsTo(ref h); // D30 WP2: only when a token carries a record (UnifiedState.D30.cs)
        }
    }
}
