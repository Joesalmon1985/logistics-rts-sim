using System.Collections.Generic;

namespace God.Sim.Unified
{
    /// <summary>Whose record a strike memory is: the person struck, a person who saw it, or the person who struck.</summary>
    public enum StrikeRole : byte { None = 0, Victim = 1, Witness = 2, Actor = 3 }

    /// <summary>
    /// UN8a (contracts 23.10, amendment 5): one person's record of one strike. Victim, witness and actor records are separate rows,
    /// written from what that person perceived: <see cref="Actor"/> is 0 when the holder did not perceive who struck (an unseen
    /// strike never names its actor). A memory, never a judgement: no guilt, no reputation, no score.
    /// </summary>
    public struct StrikeMemory
    {
        public int Holder;
        public StrikeRole Role;
        public int Actor, Victim;
        public long Tick;
        public StrikeOutcome Outcome;
        public int Damage;
        /// <summary>Write order (ties within a tick), from <see cref="ConflictState.NextSeq"/>.</summary>
        public long Seq;

        public void AddTo(ref StateHasher h)
        {
            h.Add(Holder); h.Add((int)Role | ((int)Outcome << 8)); h.Add(Actor); h.Add(Victim); h.Add(Tick); h.Add(Damage); h.Add(Seq);
        }
    }

    /// <summary>
    /// UN8a: a blow whose swing completed this tick (the USE applied), resolved by the conflict tick after every body moved
    /// (<see cref="Strikes.Resolve"/>), so simultaneous blows are order independent. Empty between ticks; saved and hashed anyway.
    /// </summary>
    public struct PendingBlow
    {
        public int Actor, Target;
        public short Ware, Attack;
        public byte Reach;
        public ControlOrigin Origin;

        public void AddTo(ref StateHasher h) { h.Add(Actor); h.Add(Target); h.Add(Ware | (Attack << 16)); h.Add(Reach); }
    }

    /// <summary>
    /// UN8a (contracts 23.8 "Conflict"): the conflict slice's state: blows awaiting resolution this tick and the bounded strike
    /// memories (sorted by holder, then write order; at most <c>UN8.MemoryPerPerson</c> per holder, each kept <c>UN8.MemoryTicks</c>).
    /// Fear itself is the existing drive (<c>Drive.Fear</c>); equipped lots are UN0's <c>UnifiedNpc.Equipped</c>.
    /// </summary>
    public sealed class ConflictState
    {
        public List<PendingBlow> Pending = new List<PendingBlow>();
        public List<StrikeMemory> Memories = new List<StrikeMemory>();
        public long NextSeq = 1;

        public bool IsEmpty => Pending.Count == 0 && Memories.Count == 0 && NextSeq == 1;

        public void AddTo(ref StateHasher h)
        {
            h.Add(NextSeq);
            h.Add(Pending.Count); foreach (var x in Pending) x.AddTo(ref h);
            h.Add(Memories.Count); foreach (var x in Memories) x.AddTo(ref h);
        }

        /// <summary>The first memory index of <paramref name="holder"/> and how many there are.</summary>
        public int RangeOf(int holder, out int count)
        {
            int lo = 0, hi = Memories.Count;
            while (lo < hi) { int mid = (lo + hi) >> 1; if (Memories[mid].Holder < holder) lo = mid + 1; else hi = mid; }
            int end = lo;
            while (end < Memories.Count && Memories[end].Holder == holder) end++;
            count = end - lo;
            return lo;
        }
    }

    /// <summary>UN8a's part of the unified state (hashed in <see cref="AddToUN8"/> only once the slice has been used).</summary>
    public sealed partial class UnifiedState
    {
        public ConflictState Conflict = new ConflictState();

        // run-time scratch (never saved, never hashed)
        private Rng _strikeRng;
        private SpatialHit[] _witnessHits;

        internal Rng StrikeRng => _strikeRng ?? (_strikeRng = new Rng());

        internal SpatialHit[] WitnessHits(int n)
        {
            if (n < 1) n = 1;
            if (_witnessHits == null || _witnessHits.Length < n) _witnessHits = new SpatialHit[n];
            return _witnessHits;
        }

        partial void AddToUN8(ref StateHasher h)
        {
            if (Conflict == null || Conflict.IsEmpty) return; // a world that never saw a strike hashes as before UN8a
            Conflict.AddTo(ref h);
        }
    }
}
