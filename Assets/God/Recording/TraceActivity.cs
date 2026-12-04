namespace God.Recording
{
    /// <summary>What a recorded person is doing, as a few broad kinds the live view can show with one small marker.</summary>
    public enum ActivityKind { Idle, Walking, Working, Building, Drinking, Foraging, Eating, Sleeping, Carrying, Talking, Fighting, Dead }

    /// <summary>
    /// D28 E5: reads a trace person row (act = the motor primitive, tkind = the target kind, both as the trace exports them; the same
    /// table the web viewer uses) into a short description and an <see cref="ActivityKind"/>. View helper, pure.
    /// </summary>
    public static class TraceActivity
    {
        // Prim order: none, turn left, turn right, step forward, step back, step left, step right, take, drop, use, gesture, sleep, wait
        public static readonly string[] Prim = { "none", "turn left", "turn right", "step forward", "step back", "step left", "step right", "take", "drop", "use", "gesture", "sleep", "wait" };
        public static readonly string[] TargetKind = { "", "self", "person", "lot", "node", "facing", "building", "site", "fixture", "forage place", "raw node", "water point", "placement" };

        public static string Describe(in TracePerson p)
        {
            int a = p.Act, k = p.TargetKind;
            if (!p.Alive) return "dead";
            if (a == 0) return "idle";
            if (a == 9)
            {
                if (k == 11) return "drinking"; if (k == 9) return "foraging"; if (k == 10) return "collecting raw material"; if (k == 7) return "building (labour)";
                if (k == 12) return "placing a site"; if (k == 6) return "working at a building"; if (k == 1) return "eating"; if (k == 2) return "working with a person";
                return "using " + (k >= 0 && k < TargetKind.Length ? TargetKind[k] : "?");
            }
            if (a == 11) return "sleeping"; if (a == 12) return "waiting";
            if (a >= 3 && a <= 6) return "walking"; if (a == 7) return k == 2 ? "taking from a person" : "taking"; if (a == 8) return "dropping"; if (a == 10) return "gesturing";
            return a >= 0 && a < Prim.Length ? Prim[a] : "act " + a;
        }

        /// <summary>The broad kind. <paramref name="fighting"/>: the person struck or was struck in the last moments (from strike events).</summary>
        public static ActivityKind Kind(in TracePerson p, bool fighting = false)
        {
            if (!p.Alive) return ActivityKind.Dead;
            if (fighting) return ActivityKind.Fighting;
            int a = p.Act, k = p.TargetKind;
            if (a == 11) return ActivityKind.Sleeping;
            if (a == 9)
            {
                if (k == 11) return ActivityKind.Drinking;
                if (k == 9) return ActivityKind.Foraging;
                if (k == 1) return ActivityKind.Eating;
                if (k == 7 || k == 12) return ActivityKind.Building;
                return ActivityKind.Working;
            }
            if (a == 10) return ActivityKind.Talking;
            if (a == 7 && k == 2) return ActivityKind.Fighting;
            if (a >= 3 && a <= 6) return p.Carried != null && p.Carried.Length > 0 ? ActivityKind.Carrying : ActivityKind.Walking;
            if (a == 7 || a == 8) return ActivityKind.Working;
            return p.Carried != null && p.Carried.Length > 0 ? ActivityKind.Carrying : ActivityKind.Idle;
        }

        /// <summary>Units carried in all.</summary>
        public static int CarriedUnits(in TracePerson p)
        {
            if (p.Carried == null) return 0;
            int n = 0; for (int i = 1; i < p.Carried.Length; i += 2) n += p.Carried[i];
            return n;
        }

        public static readonly string[] TribeNames = { "Amber", "Azure", "Crimson", "Jade", "Violet", "Ivory" };
        public static string TribeName(int t) => t >= 0 ? TribeNames[t % TribeNames.Length] : "none";
    }
}
