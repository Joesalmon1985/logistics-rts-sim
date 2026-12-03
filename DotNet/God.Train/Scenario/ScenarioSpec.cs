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
        /// <summary>P2-1 (D22.6): <c>deposits:1</c> also places, per developed faction, one completed building of every deposit design
        /// (reed yard, mines) inside the faction's HQ area within reach of its deposit (<see cref="ScenarioBuilder.PlaceDeposits"/>). 0 = none.</summary>
        public int Deposits;
        /// <summary>P2-4/QW-B/C (D22.6): <c>metal:1</c> also places, per developed faction, one completed building of every metal-working
        /// design (<see cref="ScenarioBuilder.MetalDesigns"/>) inside one of its settlements (<see cref="ScenarioBuilder.PlaceMetal"/>). 0 = none.</summary>
        public int Metal;
        /// <summary>P2-2 (D22.6): <c>pottery:1</c> also places, per developed faction, one completed pottery
        /// (<see cref="ScenarioBuilder.PotteryDesigns"/>) inside one of its settlements (<see cref="ScenarioBuilder.PlacePottery"/>). 0 = none.</summary>
        public int Pottery;
        /// <summary>P2-3 (D22.6): <c>farm:1</c> also places, per developed faction, one completed farm (<see cref="ScenarioBuilder.FarmDesigns"/>)
        /// inside one of its settlements on a fields hex (<see cref="ScenarioBuilder.PlaceFarm"/>). 0 = none.</summary>
        public int Farm;
        public int Total => Dev + Prim;
        public int FoundersPerDevFaction => SettlementsPerFaction * FoundersPerSettlement;

        public override string ToString() => "dev:" + Dev + (Prim > 0 ? ",prim:" + Prim : "") + (Deposits != 0 ? ",deposits:" + Deposits : "") + (Metal != 0 ? ",metal:" + Metal : "") + (Pottery != 0 ? ",pottery:" + Pottery : "") + (Farm != 0 ? ",farm:" + Farm : "");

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
                    case "deposits": sc.Deposits = v; break;
                    case "metal": sc.Metal = v; break;
                    case "pottery": sc.Pottery = v; break;
                    case "farm": sc.Farm = v; break;
                    default: throw new ArgumentException("--scenario: dev:N[,prim:M]");
                }
            }
            if (sc.Total < 1 || sc.Total > 6) throw new ArgumentException("--scenario: 1 to 6 factions in all");
            if (sc.Dev < 1 && sc.Prim > 0) return sc; // prim only: wilderness founders through the scenario path (allowed, reported)
            return sc;
        }
    }
}
