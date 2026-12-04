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
        /// <summary>D27 WP3: <c>full:1</c> = deposits, metal, pottery and farm, plus <see cref="ScenarioBuilder.PlaceRemaining"/> (one completed
        /// building of every other active design per developed faction, where the site rules allow; refusals reported). 0 = none.</summary>
        public int Full;
        /// <summary>D27 WP3: <c>stock:N</c> = N units of each raw input of the faction's placed stations that the settlement's extractors do
        /// not collect, in each developed settlement hall's storage (capped at the bin's room; ProduceReason.Founder, no owner). 0 = none.</summary>
        public int Stock;
        /// <summary>D28 WP1 (bench populations): <c>founders:N</c> = N adult founders per developed settlement instead of
        /// <see cref="FoundersPerSettlement"/> (0 = the default 15; absent = today's scenario, byte-identical). For scale measurements:
        /// the settlements' buildings are not scaled with it.</summary>
        public int Founders;
        /// <summary>D28 batch 3 (R140): <c>farms:N</c> = N more completed farms per developed faction, spread over its settlements (the one with
        /// the fewest farms first) by the same placement rule, after every other building (absent or 0 = today's scenario, byte-identical).
        /// A scenario option to isolate the food chain (land), not a physical rule.</summary>
        public int Farms;
        public int FoundersEach => Founders > 0 ? Founders : FoundersPerSettlement;
        public bool DepositsOn => Deposits != 0 || Full != 0;
        public bool MetalOn => Metal != 0 || Full != 0;
        public bool PotteryOn => Pottery != 0 || Full != 0;
        public bool FarmOn => Farm != 0 || Full != 0;
        /// <summary>D27 WP3: the developed-economy presets (no colon): <c>developed</c> = dev:6,full:1; <c>developed3</c>, <c>developed2</c>.</summary>
        public static string Preset(string name)
        {
            switch (name.Trim().ToLowerInvariant())
            {
                case "developed": return "dev:6,full:1";
                case "developed3": return "dev:3,full:1";
                case "developed2": return "dev:2,full:1";
                default: return null;
            }
        }
        public int Total => Dev + Prim;
        public int FoundersPerDevFaction => SettlementsPerFaction * FoundersEach;

        public override string ToString() => "dev:" + Dev + (Prim > 0 ? ",prim:" + Prim : "") + (Deposits != 0 ? ",deposits:" + Deposits : "") + (Metal != 0 ? ",metal:" + Metal : "") + (Pottery != 0 ? ",pottery:" + Pottery : "") + (Farm != 0 ? ",farm:" + Farm : "") + (Full != 0 ? ",full:" + Full : "") + (Stock != 0 ? ",stock:" + Stock : "") + (Founders != 0 ? ",founders:" + Founders : "") + (Farms != 0 ? ",farms:" + Farms : "");

        /// <summary>Parses <c>dev:N[,prim:M]</c> and the options (any order; a preset name expands in place); null or empty text = no scenario (null).</summary>
        public static ScenarioSpec Parse(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            var sc = new ScenarioSpec();
            foreach (var raw in text.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            foreach (var part in (raw.Contains(":") ? raw : Preset(raw) ?? raw).Split(','))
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
                    case "full": sc.Full = v; break;
                    case "stock": sc.Stock = v; break;
                    case "founders": sc.Founders = v; break;
                    case "farms": sc.Farms = v; break;
                    default: throw new ArgumentException("--scenario: dev:N[,prim:M][,deposits:1,metal:1,pottery:1,farm:1,full:1,stock:N,founders:N,farms:N] or developed|developed3|developed2");
                }
            }
            if (sc.Total < 1 || sc.Total > 6) throw new ArgumentException("--scenario: 1 to 6 factions in all");
            if (sc.Dev < 1 && sc.Prim > 0) return sc; // prim only: wilderness founders through the scenario path (allowed, reported)
            return sc;
        }
    }
}
