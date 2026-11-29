using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>S4: one gesture the person heard or saw (its own inbox): who made it (0 = not recognised), from where, the act, both
    /// referents, the full quantity and the correlation id, whether it was addressed to the listener, and when.</summary>
    public struct HeardMsg
    {
        public int Message, Speaker, SpeakerNode;
        public byte Act;
        public bool ToMe;
        public Referent R1, R2;
        public short Quantity;
        public uint Corr;
        public long Tick;
    }

    public partial struct Percept
    {
        /// <summary>S4: the newest gestures in its inbox (up to <see cref="HeardCap"/>, newest first) with their unified referents. Not in the
        /// vector (Obs v1 is unchanged); the same messages the vector's gesture slots summarise.</summary>
        public HeardMsg[] Heard;
        public int HeardCount;
        public const int HeardCap = 6;

        private void EncodeHeard(GodState s, Npc npc)
        {
            if (Heard == null) Heard = new HeardMsg[HeardCap];
            HeardCount = 0;
            var sm = npc.Mind?.Social;
            if (sm == null || sm.Inbox == null || s.Unification == null) return;
            // newest first, by (tick, message id); the inbox is small
            int lastTick = int.MaxValue, last = int.MaxValue;
            for (int k = 0; k < HeardCap; k++)
            {
                int bi = -1;
                for (int i = 0; i < sm.InboxCount && i < sm.Inbox.Length; i++)
                {
                    var m = sm.Inbox[i].Msg;
                    bool older = m.Tick < lastTick || m.Tick == lastTick && m.MessageId < last;
                    if (!older) continue;
                    if (bi < 0 || m.Tick > sm.Inbox[bi].Msg.Tick || m.Tick == sm.Inbox[bi].Msg.Tick && m.MessageId > sm.Inbox[bi].Msg.MessageId) bi = i;
                }
                if (bi < 0) break;
                var e = sm.Inbox[bi];
                lastTick = e.Msg.Tick; last = e.Msg.MessageId;
                var h = new HeardMsg { Message = e.Msg.MessageId, Speaker = e.Msg.Speaker, SpeakerNode = e.Node, Act = (byte)e.Msg.Act, ToMe = e.Addressed, Tick = e.Msg.Tick, Quantity = e.Msg.Quantity };
                if (Motor.ExtOf(s.Unification, e.Msg.MessageId, out var x)) { h.R1 = x.R1; h.R2 = x.R2; h.Quantity = x.Quantity; h.Corr = x.Corr; }
                Heard[HeardCount++] = h;
            }
        }
    }
}
