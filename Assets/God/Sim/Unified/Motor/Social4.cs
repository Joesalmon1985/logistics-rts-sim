using God.Sim.Comms;
using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// S4 (D9.5, D9.11, R97 point 7): the two physical consequences a GESTURE may have, both unified only and both opt-in by what the
    /// control names (the Act v1 heads of the neural brains never name them, so their worlds are unchanged):
    /// <list type="bullet">
    /// <item>TEACH with a design or recipe as its first referent, addressed to a person within <c>UN5.TellRange</c>: the speaker must
    /// know it (else NotKnown); the awake addressee learns it with <c>UN5.TellChance</c> x its attention (curiosity). Knowledge
    /// source <see cref="KnowledgeSource.Told"/>. Nothing else is copied (no memory, no place: places are told as plain referents and
    /// the listener's own brain decides what to believe).</item>
    /// <item>OFFER, ACCEPT or PROMISE with a correlation id and a lot the speaker carries as its first referent: the lot is held out
    /// (<see cref="HoldOut"/>) to the addressee for <c>UN5.HoldOutTicks</c>. The addressee's TAKE of the speaker then moves it
    /// (<c>MoveReason.HandOver</c>). Nobody is made to give anything back: reciprocity is the brains' business. D30 WP3: the lot may
    /// also be one the speaker displays at a stall it stands at (<see cref="Stalls"/>); the addressee TAKEs it from the stall.</item>
    /// </list>
    /// </summary>
    public static class Social4
    {
        public static bool Valid(GodState s, Npc npc, UnifiedNpc u, in PrimitiveControl c)
        {
            if (c.Gesture != (byte)GestureAct.Teach) return true;
            if (c.R1.Kind == ReferentKind.Design) return Knowledge.KnowsDesign(u.Brain, (ushort)c.R1.Id);
            if (c.R1.Kind == ReferentKind.Recipe) return Knowledge.Knows(u.Brain, KnowledgeKind.Recipe, c.R1.Id);
            return true;
        }

        public static void Gestured(GodState s, EventBuffer ev, Npc npc, UnifiedNpc u, in PrimitiveControl c, ControlOrigin origin)
        {
            var t = s.Tuning.Unification.UN5;
            var w = s.Unification;
            if (w.MessageExt.Count > t.MessageExtCap && t.MessageExtCap > 0) w.MessageExt.RemoveRange(0, w.MessageExt.Count - t.MessageExtCap * 3 / 4);
            if (c.Gesture == (byte)GestureAct.Teach && (c.R1.Kind == ReferentKind.Design || c.R1.Kind == ReferentKind.Recipe) && c.Target.Kind == TargetKind.Npc)
            {
                var l = s.Population.Find(c.Target.Id);
                var ul = w.PersonOf(c.Target.Id);
                if (l == null || ul == null || !l.Alive || l.Action.Asleep || s.Territory.Grid.Distance(l.Node, npc.Node) > t.TellRange) return;
                var what = c.R1.Kind == ReferentKind.Design ? KnowledgeKind.Design : KnowledgeKind.Recipe;
                int index = what == KnowledgeKind.Design ? CatId.Row((ushort)c.R1.Id) : c.R1.Id;
                if (Knowledge.Knows(ul.Brain, what, index)) return;
                long chance = (long)t.TellChance * l.Curiosity / 1000;
                if (chance > 1000) chance = 1000;
                var draw = s.Rng.Fork("s4.told", l.Id, DrawKey.TickId(s.Tick, npc.Id)); // D28 (audit 9): equal to tick * 4096 + (id & 4095) for ids < 4096
                if (draw.NextInt(1000) < chance) Brain.Learn(s, ev, l.Id, what, index, KnowledgeSource.Told, npc.Id, origin);
                return;
            }
            if (c.Corr == 0 || t.HoldOutTicks <= 0 || c.R1.Kind != ReferentKind.Lot) return;
            if (c.Gesture != (byte)GestureAct.Offer && c.Gesture != (byte)GestureAct.Accept && c.Gesture != (byte)GestureAct.Promise && c.Gesture != (byte)GestureAct.Surrender) return; // S5: a yield holds the lot out too
            if (!Stalls.Holds(s, npc, c.R1.Id)) return; // D30 WP3: in hand, or displayed at a stall the speaker stands at
            var list = w.HoldOuts;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var x = list[i];
                if (x.Expires < s.Tick || x.Lot == c.R1.Id) { list.RemoveAt(i); continue; }
                var holder = s.Population.Find(x.Npc);
                if (holder == null || !holder.Alive || !Stalls.Holds(s, holder, x.Lot)) list.RemoveAt(i);
            }
            list.Add(new HoldOut { Npc = npc.Id, Lot = c.R1.Id, To = c.Target.Kind == TargetKind.Npc ? c.Target.Id : 0, Corr = c.Corr, Expires = s.Tick + t.HoldOutTicks });
        }
    }
}
