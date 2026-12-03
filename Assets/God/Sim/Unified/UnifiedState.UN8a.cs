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
        /// <summary>S5: the person this body struck last and when (a visible act: others in view see who struck whom); the person who
        /// last took from this body's carry while it could not hold on (asleep, downed), and when (the body finds the loss and who was at it).</summary>
        public int StrikeTarget, GrabbedBy;
        public long StrikeTick, GrabbedTick;
        /// <summary>P2-4 (D25.15): the offensive worn slot (a weapon lot kept in the carry; 0 none). <see cref="Equipped"/> is the
        /// defensive slot. Hashed only when set, so a world where nobody arms keeps its hash.</summary>
        public int Armed;
        /// <summary>D27 batch C: fighting practice (strike, evasion; 0 to <see cref="TrainHandler.Cap"/>) from Train rows. Hashed only when set.</summary>
        public int StrikePractice, EvadePractice;

        partial void AddToUN8(ref StateHasher h)
        {
            if (StruckBy != 0 || StruckTick != 0 || StrikesDealt != 0 || StrikesTaken != 0) { h.Add(StruckBy); h.Add(StruckTick); h.Add(StrikesDealt); h.Add(StrikesTaken); }
            if (StrikeTarget != 0 || GrabbedBy != 0) { h.Add(0x55); h.Add(StrikeTarget); h.Add(StrikeTick); h.Add(GrabbedBy); h.Add(GrabbedTick); }
            if (Armed != 0) { h.Add(0x41524D); h.Add(Armed); }
            if (StrikePractice != 0 || EvadePractice != 0) { h.Add(0x545241); h.Add(StrikePractice); h.Add(EvadePractice); } // D27 batch C
        }
    }
}
