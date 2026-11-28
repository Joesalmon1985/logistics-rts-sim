namespace God.Sim.Unified
{
    /// <summary>P5 (UN8a minimal): the last blow a body felt (who, when) and how many blows it dealt. Hashed only when non-zero, so a
    /// world without strikes keeps its hash.</summary>
    public sealed partial class UnifiedNpc
    {
        /// <summary>The person who struck this body last, and when (perceived by this body).</summary>
        public int StruckBy;
        public long StruckTick;
        /// <summary>Blows this body has landed and taken (statistics; hashed with the rest when any is non-zero).</summary>
        public int StrikesDealt, StrikesTaken;

        partial void AddToUN8(ref StateHasher h)
        {
            if (StruckBy == 0 && StruckTick == 0 && StrikesDealt == 0 && StrikesTaken == 0) return;
            h.Add(StruckBy); h.Add(StruckTick); h.Add(StrikesDealt); h.Add(StrikesTaken);
        }
    }
}
