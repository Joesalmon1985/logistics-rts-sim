namespace God.Sim.Unified
{
    /// <summary>
    /// S4 (D16.2 stage 4, H12): practice, a generic skill from experience (physics of the body, not a profession). Each completed USE of
    /// a practised activity (its first effect kind on its target's catalogue class: collecting clay at a clay pit, recipe work at a
    /// hearth, labour on a site, foraging) raises the body's practice of exactly that activity, and a practised body does it faster.
    /// Nothing assigns an activity to anyone: whoever repeats something gets better at it, so comparative advantage can arise.
    /// </summary>
    public sealed partial class UnifiedNpc
    {
        /// <summary>Practised activities (key = effect kind x 65536 + target class) and their level (0-1000); null until the first practice.</summary>
        public int[] PracticeKey, PracticeLevel;

        partial void AddToS4(ref StateHasher h)
        {
            if (PracticeKey == null) return;
            for (int i = 0; i < PracticeKey.Length; i++) { h.Add(PracticeKey[i]); h.Add(PracticeLevel[i]); }
        }
    }

    public static class Practice
    {
        /// <summary>The activities practice applies to (generic effect kinds of work).</summary>
        public static bool Practised(EffectKind k) =>
            k == EffectKind.CollectRaw || k == EffectKind.Forage || k == EffectKind.RecipeWork || k == EffectKind.Labour || k == EffectKind.WorkInput;

        public static int KeyOf(EffectKind k, int cat) => (int)k * 65536 + (cat & 0xFFFF);

        /// <summary>The body's practice (0-1000) of an activity.</summary>
        public static int Level(UnifiedNpc u, int key)
        {
            if (u?.PracticeKey == null) return 0;
            for (int i = 0; i < u.PracticeKey.Length; i++) if (u.PracticeKey[i] == key) return u.PracticeLevel[i];
            return 0;
        }

        /// <summary>A practised row's duration: ticks x (1000 - speedup x level / 1000) / 1000, at least 1.</summary>
        public static int Duration(GodState s, UnifiedNpc u, InteractionDef row, int cat, int ticks)
        {
            var t = s.Tuning.Unification.UN5;
            if (t.PracticeGain <= 0 || row.Effects.Count == 0 || !Practised(row.Effects[0].Kind)) return ticks;
            int lv = Level(u, KeyOf(row.Effects[0].Kind, cat));
            if (lv <= 0) return ticks;
            long v = (long)ticks * (1000 - (long)t.PracticeSpeedup * lv / 1000) / 1000;
            return v < 1 ? 1 : (int)v;
        }

        /// <summary>A completed, accepted USE of a practised row: its activity's practice rises (a new activity replaces the least practised).</summary>
        public static void Gain(GodState s, UnifiedNpc u, InteractionDef row, int cat, MotorStatus result)
        {
            var t = s.Tuning.Unification.UN5;
            if (t.PracticeGain <= 0 || result != MotorStatus.Accepted || u == null || row.Effects.Count == 0 || !Practised(row.Effects[0].Kind)) return;
            int key = KeyOf(row.Effects[0].Kind, cat), n = t.PracticeSlots < 1 ? 1 : t.PracticeSlots;
            if (u.PracticeKey == null) { u.PracticeKey = new int[n]; u.PracticeLevel = new int[n]; }
            int at = -1, low = 0;
            for (int i = 0; i < u.PracticeKey.Length; i++)
            {
                if (u.PracticeKey[i] == key) { at = i; break; }
                if (u.PracticeLevel[i] < u.PracticeLevel[low]) low = i;
            }
            if (at < 0) { at = low; u.PracticeKey[at] = key; u.PracticeLevel[at] = 0; }
            int v = u.PracticeLevel[at] + t.PracticeGain;
            u.PracticeLevel[at] = v > 1000 ? 1000 : v;
        }
    }
}
