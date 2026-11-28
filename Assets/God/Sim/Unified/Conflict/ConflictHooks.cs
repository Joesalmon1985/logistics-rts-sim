using System.Collections.Generic;
using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// UN8a's slots of the unified dispatch (contracts 23.3, 23.11): the conflict tick (after the motor: this tick's blows resolve once
    /// every body has moved; treatments whose patient left are interrupted; old strike memories expire), the death slot and the
    /// package invariants. OWNER: UN8a.
    /// </summary>
    public static partial class UnifiedHooks
    {
        /// <summary>Strike memories are swept for expiry every this many ticks (they are also trimmed whenever a holder gets a new one).</summary>
        public const int ConflictSweepTicks = 100;

        static partial void TickConflict(GodState s, EventBuffer ev)
        {
            if (!Unified.ConflictOn(s) || s.Population == null) return;
            Strikes.Resolve(s, ev);
            Care.WatchTreatments(s, ev);
            if (s.Tick % ConflictSweepTicks == 0 && s.Unification.Conflict.Memories.Count > 0) Strikes.Expire(s);
        }

        static partial void OnDeathUN8(GodState s, EventBuffer ev, Npc npc) => Strikes.OnDeath(s, npc);

        /// <summary>U-C (UN8a): memories sorted by (holder, write order), at most the bound per holder, none in the future.</summary>
        static partial void CheckUN8(GodState s, List<string> bad)
        {
            var c = s.Unification?.Conflict;
            if (c == null) { bad.Add("UN8a: no conflict state"); return; }
            int per = s.Tuning.Unification.UN8.MemoryPerPerson, run = 0;
            for (int i = 0; i < c.Memories.Count; i++)
            {
                var m = c.Memories[i];
                if (m.Tick > s.Tick) bad.Add("UN8a: memory in the future " + m.Holder);
                if (m.Seq >= c.NextSeq) bad.Add("UN8a: memory seq beyond the counter " + m.Holder);
                if (i > 0)
                {
                    var p = c.Memories[i - 1];
                    if (p.Holder > m.Holder || p.Holder == m.Holder && p.Seq >= m.Seq) bad.Add("UN8a: memories out of order at " + i);
                    run = p.Holder == m.Holder ? run + 1 : 1;
                }
                else run = 1;
                if (run > per) bad.Add("UN8a: more than " + per + " memories for " + m.Holder);
            }
        }
    }
}
