using System;
using System.Globalization;

namespace God.Train.Scenario
{
    /// <summary>
    /// D19 WP2 (D19.1, D19.14, R107): a starting scenario. <c>dev:N[,prim:M]</c> = N developed factions (5 settlements of 15 adult
    /// founders each, buildings complete at tick 0) followed by M primitive factions (today's wilderness founders, <c>--persons</c>
    /// each). Factions 0..N-1 are developed, N..N+M-1 primitive; N + M is at most 6. Null (no option) = today's wilderness world.
    /// </summary>
    public sealed class ScenarioSpec
    {
        public const int SettlementsPerFaction = 5, FoundersPerSettlement = 15, BuildingsPerSettlement = 15;
        public int Dev, Prim;
        public int Total => Dev + Prim;
        public int FoundersPerDevFaction => SettlementsPerFaction * FoundersPerSettlement;

        public override string ToString() => "dev:" + Dev + (Prim > 0 ? ",prim:" + Prim : "");

        /// <summary>Parses <c>dev:N[,prim:M]</c> (either order); null or empty text = no scenario (null).</summary>
        public static ScenarioSpec Parse(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            var sc = new ScenarioSpec();
            foreach (var part in text.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = part.Split(':');
                if (kv.Length != 2 || !int.TryParse(kv[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) || v < 0) throw new ArgumentException("--scenario: dev:N[,prim:M]");
                switch (kv[0].Trim().ToLowerInvariant())
                {
                    case "dev": sc.Dev = v; break;
                    case "prim": sc.Prim = v; break;
                    default: throw new ArgumentException("--scenario: dev:N[,prim:M]");
                }
            }
            if (sc.Total < 1 || sc.Total > 6) throw new ArgumentException("--scenario: 1 to 6 factions in all");
            if (sc.Dev < 1 && sc.Prim > 0) return sc; // prim only: wilderness founders through the scenario path (allowed, reported)
            return sc;
        }
    }
}
