namespace God.Sim.Unified
{
    /// <summary>S4 (D16.2 stage 4): communication, hand-over and practice in a unified world. Lead defaults (owner questions); legacy unchanged.</summary>
    public sealed partial class UN5Tuning
    {
        /// <summary>TEACH of a design or recipe the speaker knows, addressed to a person within <see cref="TellRange"/>: the addressee, awake, learns
        /// it with this chance (permille) times its attention (curiosity, 500-1500, per mille). Telling is not demonstrating: no imitation bias.</summary>
        public int TellChance = 350;
        /// <summary>The furthest a taught or told addressee may stand (lattice steps).</summary>
        public int TellRange = 2;
        /// <summary>An OFFER, ACCEPT or PROMISE gesture with a correlation id whose first referent is a lot the speaker carries holds that lot out to
        /// the addressee (anyone when not addressed) for this many ticks: the addressee's TAKE of the speaker completes the hand-over (D9.5). 0 = off.</summary>
        public int HoldOutTicks = 90;
        /// <summary>Practice (a generic skill from experience): each completed USE of a practised activity (collection, foraging, recipe work, labour)
        /// raises the body's practice of that activity (effect kind and target class) by <see cref="PracticeGain"/> up to 1000, and its later uses of
        /// it take up to <see cref="PracticeSpeedup"/> permille fewer ticks. A body keeps <see cref="PracticeSlots"/> activities; the least practised
        /// is forgotten first. 0 gain = off.</summary>
        public int PracticeGain = 8, PracticeSpeedup = 400, PracticeSlots = 6;
        /// <summary>The unified message side records kept (oldest dropped first past this; the inbox only holds the newest few).</summary>
        public int MessageExtCap = 4096;
    }
}
