namespace God.Sim.Unified
{
    /// <summary>
    /// D25.8 production accounting (only with <c>D20.HqMode = 1</c>; with HqMode 0 every factor is 1 and the UN1 roll is unchanged).
    /// <list type="bullet">
    /// <item>Weight of a hex: the sum over completed HQs (<c>!Hq.Site</c>) on one of its three corners of 1 (settlement) or 2
    /// (city, <c>Hq.Citadel</c>). HQ sites count 0. The sum is commutative, so the HQ list order does not matter.</item>
    /// <item>Factor <c>k = max(1, weight)</c>: an unclaimed hex is neutral (k 1, today's grant), a settlement keeps it (k 1, founding never
    /// lowers production), two settlements or a city double it, a city plus a settlement triple it.</item>
    /// <item>Grant per matching roll = <c>AllowancePerRoll × k</c> (sheep <c>SheepAllowancePerRoll × k</c>); the Pending cap
    /// <c>AllowanceCap × k</c> and the units per materialisation <c>MaterialiseUnits × k</c> scale with the same k, so neither nullifies
    /// a city's ×2. The raw node capacity (<c>RawNodeCap</c>) is physical stock room and does not scale.</item>
    /// <item>Extractors play no part: they raise throughput (collection), never stock. Stock only rises by materialisation and only falls by
    /// <see cref="World.TakeRaw"/>; an empty node gives nothing.</item>
    /// </list>
    /// No state: the weights are derived from the territory HQs on each roll and materialisation (nothing new is hashed).
    /// </summary>
    public static class AllowanceRules
    {
        /// <summary>The weight one completed HQ gives each of its corner's hexes: settlement 1, city 2; a site 0.</summary>
        public static int HqWeight(Hq h) => h == null || h.Site ? 0 : h.Citadel ? 2 : 1;

        /// <summary>Per hex id, the summed weight of the completed HQs on its corners (one pass over the HQs).</summary>
        public static int[] Weights(GodState s)
        {
            var topo = s.Board.Topology;
            var w = new int[topo.HexCount];
            foreach (var h in s.Territory.Hqs)
            {
                int hw = HqWeight(h);
                if (hw == 0 || h.Corner < 0 || h.Corner >= topo.CornerCount) continue;
                foreach (int hex in topo.VertexHexes(h.Corner)) if (hex >= 0 && hex < w.Length) w[hex] += hw;
            }
            return w;
        }

        /// <summary>The summed weight of one hex.</summary>
        public static int Weight(GodState s, int hex)
        {
            var w = Weights(s);
            return hex >= 0 && hex < w.Length ? w[hex] : 0;
        }

        /// <summary>The production factor of a weight: max(1, weight) (neutral unclaimed baseline).</summary>
        public static int Factor(int weight) => weight > 1 ? weight : 1;

        /// <summary>The factor table of this tick, or null when the rule is off (HqMode 0: every factor 1).</summary>
        public static int[] FactorsOrNull(GodState s) => HqRules.On(s) ? Weights(s) : null;

        /// <summary>The factor of a hex from <see cref="FactorsOrNull"/>'s table (1 for a null table).</summary>
        public static int FactorOf(int[] weights, int hex) => weights == null || hex < 0 || hex >= weights.Length ? 1 : Factor(weights[hex]);
    }
}
