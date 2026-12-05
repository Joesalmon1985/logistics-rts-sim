using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using God.Train.Heuristic;
using Newtonsoft.Json;

namespace God.Train.Competence
{
    /// <summary>
    /// D30 WP5: the integrated scenarios of D30_COMPETENCE.md ("WP5: integrated scenario list") as named entries:
    /// <c>god-train competence --tier wp5 --scenario NAME [--seeds a,b,c] [--days N] [--policy reference|legacy|both] [--out DIR]</c>.
    /// Each entry has a world (a settlement-tier key or the wilderness), its arms, smoke days (the default; <c>--days</c> extends) and its
    /// "demonstrated" criterion, fixed in the doc before any run. Every seed is judged PASS or FAIL (or NOT EVALUABLE, with the reason)
    /// for each policy. Autonomous evidence only (the heuristic person: scripted reasoning, not learned): never pooled with the mechanical
    /// (ChainScript fixture) evidence. Every measure comes from <see cref="CommunityObserver"/> (read-only).
    /// </summary>
    public static class Wp5Command
    {
        public sealed class Scenario
        {
            public string Name, Title, Criterion, Need;
            public int Smoke;
            /// <summary>Settlement-tier world keys, or "wilderness" (no scenario: --tribes 2 --persons 8).</summary>
            public string[] Worlds;
            /// <summary>Labelled option sets run on each world (one run each); the first is the main arm.</summary>
            public (string label, Dictionary<string, string> opts)[] Variants;
            /// <summary>Whether the forage-only control (arm F) runs beside each variant.</summary>
            public bool Control;
            /// <summary>One seed-world's verdict from its runs (variant label to run; "control" the arm F run of the first variant).</summary>
            public Func<Dictionary<string, Run>, Verdict> Judge;
            /// <summary>When set, the default seeds are the first three from 900001 upward whose world this accepts (null reason = accepted).</summary>
            public Func<long, string> SeedFit;
        }

        /// <summary>Lead ruling (metal geography): a metal world seed fits when faction 0 can place an iron mine (BLD-043), or both a copper
        /// (BLD-060) and a tin mine (BLD-065), and a smelting fuel route exists: a station present in the world that makes a fuel the
        /// smelting works' recipes take, with its inputs' source. From the catalogue the only such fuel is Charcoal (charcoal kiln BLD-014,
        /// from Log); coal (BLD-040) is taken by no smelting recipe (only by the lime kiln's mortar), so a coal mine alone is no route.
        /// Read from the built world, before any tick. Null when it fits, else the reason.</summary>
        public static string MetalSeedFit(long seed)
        {
            var w = CommunityWorld.BuildSettlement("metal", seed, 1, false);
            var have = new HashSet<ushort>(w.Report.DepositBuildings.Where(b => b.faction == 0).Select(b => b.cat));
            var all = new HashSet<ushort>(w.Stations.Select(x => x.design));
            bool iron = have.Contains(CatId.Building(43)), bronze = have.Contains(CatId.Building(60)) && have.Contains(CatId.Building(65));
            var collects = new HashSet<Ware>(all.Select(d => Catalogue.Building(d)).Where(d => d != null && d.Levels.Count > 0).Select(d => d.Levels[0].CollectWare));
            var smeltFuels = new HashSet<Ware>(Catalogue.Recipes.Where(r => r.Station == CatId.Building(21)).SelectMany(r => r.Inputs.Select(q => q.Ware)).Where(x => !Ores.Contains(x) && !Bars.Contains(x)));
            var fuelBy = Catalogue.Recipes.Where(r => all.Contains(r.Station) && r.Outputs.Any(q => smeltFuels.Contains(q.Ware)) && r.Inputs.All(q => collects.Contains(q.Ware))).Select(r => CatId.Code(r.Station)).Distinct().ToList();
            bool fuelMined = smeltFuels.Any(collects.Contains);
            var why = new List<string>();
            if (!iron && !bronze) why.Add("no iron mine, nor copper and tin mines (deposit buildings: " + string.Join(", ", have.Select(CatId.Code).DefaultIfEmpty("none")) + ")");
            if (fuelBy.Count == 0 && !fuelMined) why.Add("no smelting fuel route (" + string.Join(", ", smeltFuels) + ": no station making it from collected inputs)");
            return why.Count == 0 ? null : string.Join("; ", why);
        }

        /// <summary>The first <paramref name="count"/> seeds from <paramref name="from"/> upward that <paramref name="fit"/> accepts (at most
        /// <paramref name="tries"/> looked at), and the skipped ones with their reasons.</summary>
        public static List<long> SearchSeeds(Func<long, string> fit, long from, int count, int tries, List<string> skipped)
        {
            var l = new List<long>();
            for (long s = from; s < from + tries && l.Count < count; s++) { var why = fit(s); if (why == null) l.Add(s); else skipped.Add(s + ": " + why); }
            return l;
        }

        public sealed class Verdict { public string Result; public List<string> Lines = new List<string>(); }

        public sealed class Run
        {
            public string World, Variant; public long Seed; public bool ForageOnly; public int Days;
            public CommunityCommand.Arm Arm;
            [JsonIgnore] public CommunityObserver Obs;
            public SortedDictionary<string, long> Policy = new SortedDictionary<string, long>(StringComparer.Ordinal);
            public SortedDictionary<string, double> FirstDay = new SortedDictionary<string, double>(StringComparer.Ordinal);
            /// <summary>Per day: living persons, cumulative nutrition eaten (made, forage).</summary>
            public List<(int day, int alive, int foundersAlive, long made, long forage)> Daily = new List<(int, int, int, long, long)>();
            public string Error;
            /// <summary>What the world could not have (scenario problems, deposit designs its geography lacks).</summary>
            public List<string> Gaps = new List<string>();
        }

        public sealed class Result
        {
            public string Scenario, Policy, World, Criterion; public long Seed; public int Days;
            public string Verdict; public List<string> Lines; public List<Run> Runs;
        }

        static Dictionary<string, string> O(params string[] kv) { var d = new Dictionary<string, string>(StringComparer.Ordinal); for (int i = 0; i + 1 < kv.Length; i += 2) d[kv[i]] = kv[i + 1]; return d; }
        static long C(Run r, string k) => r?.Arm != null && r.Arm.Counts.TryGetValue(k, out long v) ? v : 0;
        static string F(double d, string f = "0.0") => d.ToString(f, CultureInfo.InvariantCulture);

        /// <summary>The nobody-is-given-recipes arm (investment): <c>--know-every N</c> gives the founders whose id is a multiple of N every
        /// recipe at tick 0 (RunSetup.GrantStart, HRunSpec.KnowsAtStart); N larger than every person id gives none. <c>--know-every 0</c>
        /// (and 1) gives every founder every recipe: it is the default, not "nobody".</summary>
        public const string NoRecipesEvery = "1000000000";

        public static readonly Scenario[] All =
        {
            new Scenario { Name = "developed", Title = "1a developed worlds (one, two, three)", Smoke = 3, Worlds = new[] { "one", "two", "three" }, Control = true,
                Variants = new[] { ("main", O()) }, Need = "3/3 seeds per world",
                Criterion = "every person alive but for old age, childbirth and wounds, and need satisfaction within 1 point of the forage-only control",
                Judge = r => {
                    var m = r["main"]; var c = r["control"]; var v = new Verdict();
                    var bad = m.Arm.Counts.Where(kv => kv.Key.StartsWith("deaths ", StringComparison.Ordinal) && kv.Key != "deaths OldAge" && kv.Key != "deaths Childbirth" && kv.Key != "deaths Wound").ToList();
                    double gap = m.Arm.NeedSatisfaction - c.Arm.NeedSatisfaction;
                    v.Lines.Add($"alive {m.Arm.AliveEnd}/{m.Arm.PeopleStart}; other deaths: {(bad.Count == 0 ? "none" : string.Join(", ", bad.Select(kv => kv.Key.Substring(7) + " " + kv.Value)))}; needs main {F(m.Arm.NeedSatisfaction, "0.00")} control {F(c.Arm.NeedSatisfaction, "0.00")} (gap {F(gap, "0.00")})");
                    v.Result = bad.Count == 0 && gap >= -1.0 ? "PASS" : "FAIL"; return v; } },
            new Scenario { Name = "wilderness", Title = "1b wilderness (no scenario, 2 tribes of 8)", Smoke = 3, Worlds = new[] { "wilderness" }, Control = true,
                Variants = new[] { ("main", O()) }, Need = "K/N reported",
                Criterion = "a shelter and a station built, and one recipe-made food eaten, by day 12",
                Judge = r => {
                    var m = r["main"]; var v = new Verdict();
                    string Fd(string k) => m.FirstDay.TryGetValue(k, out double d) ? F(d, "0.00") : "never";
                    v.Lines.Add($"first shelter day {Fd("shelter completed")}, first station day {Fd("station completed")}, first recipe day {Fd("recipe completed")}, first recipe-made food eaten day {Fd("recipe-made food eaten")}; made share {F(m.Arm.MadeShare)}%");
                    bool ok = new[] { "shelter completed", "station completed", "recipe-made food eaten" }.All(k => m.FirstDay.TryGetValue(k, out double d) && d <= 12);
                    v.Result = ok ? "PASS" : m.Days < 12 ? "NOT EVALUABLE (needs 12 days; not yet by day " + m.Days + ")" : "FAIL"; return v; } },
            new Scenario { Name = "agri", Title = "2 agricultural economy (world agri: one plus farms:2)", Smoke = 3, Worlds = new[] { "agri" }, Control = true,
                Variants = new[] { ("main", O()) }, Need = "2 of 3 seeds",
                Criterion = "C3 (nutrition eaten per food-work tick above the forage-only control) with crop food at least 25% of the diet",
                Judge = r => {
                    var m = r["main"]; var c = r["control"]; var v = new Verdict();
                    long all = C(m, "eat nutrition all"), crop = C(m, "eat nutrition crop food");
                    double share = all > 0 ? 100.0 * crop / all : 0;
                    v.Lines.Add($"nut/fwt main {F(m.Arm.NutritionPerFoodWorkTick, "0.000")} control {F(c.Arm.NutritionPerFoodWorkTick, "0.000")}; crop food {F(share)}% of eaten nutrition ({crop}/{all}); planted {C(m, "farm planted")}, harvests {C(m, "farm harvests")}; abandoned chain episodes {m.Arm.ChainEpisodesAbandoned}");
                    v.Result = m.Arm.NutritionPerFoodWorkTick > c.Arm.NutritionPerFoodWorkTick && share >= 25 ? "PASS" : "FAIL"; return v; } },
            new Scenario { Name = "metal", Title = "3 mining to metal tool (world metal: deposits:1, metal:1; seeds: forward search)", Smoke = 4, SeedFit = MetalSeedFit, Worlds = new[] { "metal" }, Control = false,
                Variants = new[] { ("main", O()) }, Need = "2 of 3 seeds",
                Criterion = "one metal tool made from ore collected in the run and used in at least 10 interactions (provenance approximated: ore collected, a bar made and the tool made in the same run; lots are not traced from ore to tool)",
                Judge = r => {
                    var m = r["main"]; var v = new Verdict();
                    long ore = Ores.Sum(w => C(m, "collected " + w)), bars = Bars.Sum(w => C(m, "made " + w));
                    var tools = MetalTools.Select(w => (w, made: C(m, "made " + w), uses: C(m, "tool uses " + w))).ToList();
                    v.Lines.Add($"ore collected {ore} ({string.Join(", ", Ores)}); bars made {bars} ({string.Join(", ", Bars)}); metal tools made/used: {string.Join(", ", tools.Where(x => x.made > 0 || x.uses > 0).Select(x => x.w + " " + x.made + "/" + x.uses).DefaultIfEmpty("none"))}");
                    v.Result = ore > 0 && bars > 0 && tools.Any(x => x.made > 0 && x.uses >= 10) ? "PASS" : "FAIL"; return v; } },
            new Scenario { Name = "construction", Title = "4 construction, roads and upgrades (world one)", Smoke = 4, Worlds = new[] { "one" }, Control = false,
                Variants = new[] { ("main", O()) }, Need = "2 of 3 seeds",
                Criterion = "a new site, an upgrade and a road segment each completed",
                Judge = r => {
                    var m = r["main"]; var v = new Verdict();
                    long roads = C(m, "build roads completed") + C(m, "build roads built (territory)");
                    v.Lines.Add($"new sites {C(m, "build new sites completed")}, upgrades {C(m, "build upgrades completed")}, roads {roads}; placed {C(m, "build sites placed")} sites, {C(m, "build upgrades placed")} upgrades; material units {C(m, "invest material units")}, labour ticks {C(m, "invest labour ticks")}");
                    v.Result = C(m, "build new sites completed") > 0 && C(m, "build upgrades completed") > 0 && roads > 0 ? "PASS" : "FAIL"; return v; } },
            new Scenario { Name = "exchange", Title = "5 exchange and interdependence (worlds two, three; with and without --trade-value 1 --surplus-offers 1)", Smoke = 4, Worlds = new[] { "two", "three" }, Control = false,
                Variants = new[] { ("plain", O()), ("trade", O("trade-value", "1", "surplus-offers", "1")) }, Need = "2 of 3 seeds, each variant",
                Criterion = "at least 10% of eaten made food was made by someone of another household, and flows between factions in both directions",
                Judge = r => {
                    var v = new Verdict(); var res = new List<string>();
                    foreach (var kv in r.Where(x => x.Key != "control"))
                    {
                        var m = kv.Value; long known = C(m, "eat made units maker known"), other = C(m, "eat made units made by another household");
                        double share = known > 0 ? 100.0 * other / known : 0;
                        var dirs = m.Arm.Counts.Where(x => x.Key.StartsWith("flow units faction ", StringComparison.Ordinal) && x.Value > 0).Select(x => x.Key.Substring(19)).ToList();
                        bool both = dirs.Any(d => { var p = d.Split(new[] { " -> " }, StringSplitOptions.None); return dirs.Contains(p[1] + " -> " + p[0]); });
                        bool ok = share >= 10 && both;
                        v.Lines.Add($"{kv.Key}: made food eaten by another household {F(share)}% ({other}/{known} units, maker known); flows between factions {(dirs.Count == 0 ? "none" : string.Join(", ", dirs.Select(d => d + " " + m.Arm.Counts["flow units faction " + d])))}; shared units {(m.Arm.Sharing.TryGetValue("units all", out long u) ? u : 0)} -> {(ok ? "PASS" : "FAIL")}");
                        res.Add(kv.Key + " " + (ok ? "PASS" : "FAIL"));
                    }
                    v.Result = string.Join(", ", res); return v; } },
            new Scenario { Name = "investment", Title = "6 investment and technological advantage (world one; recipes given against nobody given recipes)", Smoke = 4, Worlds = new[] { "one" }, Control = false,
                Variants = new[] { ("recipes", O()), ("no-recipes", O("know-every", NoRecipesEvery)) }, Need = "per seed",
                Criterion = "labour per unit of output falls by at least 10% between the first and the last 20 days for a recipe with a tool, and the arm with the recipes (and so the tools) outlives or out-eats the arm without them. Arm without: --know-every " + NoRecipesEvery + " (nobody given recipes; --know-every 0 gives everybody all recipes)",
                Judge = r => {
                    var a = r["recipes"]; var b = r["no-recipes"]; var v = new Verdict();
                    bool outl = a.Arm.AliveEnd > b.Arm.AliveEnd || a.Arm.NutritionPerPersonDay > b.Arm.NutritionPerPersonDay;
                    v.Lines.Add($"recipes arm: alive {a.Arm.AliveEnd}/{a.Arm.PeopleStart}, nut/pd {F(a.Arm.NutritionPerPersonDay)}, recipes {C(a, "craft recipes")}, tools made {C(a, "invest tools made")}, tool uses {C(a, "tool uses")}; no-recipes arm: alive {b.Arm.AliveEnd}/{b.Arm.PeopleStart}, nut/pd {F(b.Arm.NutritionPerPersonDay)}, recipes {C(b, "craft recipes")}, tools made {C(b, "invest tools made")}");
                    if (a.Days < 40) { v.Lines.Add($"labour per unit, first against last 20 days: not evaluable at {a.Days} days (needs 40)"); v.Result = "NOT EVALUABLE (needs 40 days)"; return v; }
                    var falls = new List<string>(); bool fell = false;
                    foreach (var kv in a.Obs.RecipeRuns)
                    {
                        if (!kv.Value.Any(x => x.tool)) continue;
                        var first = kv.Value.Where(x => x.day < 20).ToList(); var last = kv.Value.Where(x => x.day >= a.Days - 20).ToList();
                        if (first.Sum(x => x.units) == 0 || last.Sum(x => x.units) == 0) continue;
                        double lf = (double)first.Sum(x => x.labour) / first.Sum(x => x.units), ll = (double)last.Sum(x => x.labour) / last.Sum(x => x.units);
                        falls.Add("recipe " + kv.Key + " " + F(lf, "0.0") + " -> " + F(ll, "0.0"));
                        if (ll <= 0.9 * lf) fell = true;
                    }
                    v.Lines.Add("labour per unit (ticks), recipes run with a tool: " + (falls.Count == 0 ? "none in both windows" : string.Join(", ", falls)));
                    v.Result = fell && outl ? "PASS" : "FAIL"; return v; } },
            new Scenario { Name = "acquisition", Title = "7 cooperative and aggressive acquisition (world two; --social 0 and --social 1)", Smoke = 4, Worlds = new[] { "two" }, Control = false,
                Variants = new[] { ("social0", O("social", "0")), ("social1", O("social", "1")) }, Need = "two separate lines, never pooled",
                Criterion = "cooperative: units handed over at least equal to the units taken by force (and some handed over); aggressive: a forced take followed by the victim's strike on the taker within a day (refusal and retreat are policy counters, not linked to a take: printed, not judged)",
                Judge = r => {
                    var v = new Verdict(); var res = new List<string>();
                    foreach (var kv in r.Where(x => x.Key != "control"))
                    {
                        var m = kv.Value; long given = C(m, "acq handed over units"), taken = C(m, "acq taken by force units"), answered = C(m, "acq forced takes answered by the victim's strike");
                        bool coop = given > 0 && given >= taken, aggr = answered > 0;
                        v.Lines.Add($"{kv.Key}: handed over {given} units, taken by force {taken} units ({C(m, "acq forced takes")} takes, {answered} answered by a strike); made {C(m, "acq made units")}, collected {C(m, "acq collected units")}, foraged {C(m, "acq foraged units")}, from stores {C(m, "acq withdrawn from store units")}; policy counters: {string.Join(", ", m.Policy.Select(p => p.Key + " " + p.Value))}");
                        res.Add(kv.Key + " cooperative " + (coop ? "PASS" : "FAIL") + "; " + kv.Key + " aggressive " + (aggr ? "PASS" : "FAIL"));
                    }
                    v.Result = string.Join("; ", res); return v; } },
            new Scenario { Name = "consequences", Title = "8 material consequences (worlds one, two, three)", Smoke = 4, Worlds = new[] { "one", "two", "three" }, Control = false,
                Variants = new[] { ("main", O()) }, Need = "2 of 3 seeds",
                Criterion = "worn-out tools are replaced (replaced / worn out at least 0.5), and spoiled food is below 20% of made food; buildings: no wear rule, owner question M1",
                Judge = r => {
                    var m = r["main"]; var v = new Verdict();
                    long worn = C(m, "maint worn out"), repl = C(m, "maint replaced"), spoiled = C(m, "waste spoiled food units");
                    long made = m.Arm.Counts.Where(kv => kv.Key.StartsWith("made ", StringComparison.Ordinal) && Enum.TryParse<Ware>(kv.Key.Substring(5), out var w) && Foods.Contains(w)).Sum(kv => kv.Value);
                    v.Lines.Add($"tools worn out {worn}, replaced {repl}; spoiled food {spoiled} of {made} made food units; crops rotted {C(m, "waste crop rotted units")} units; deaths: {string.Join(", ", m.Arm.Counts.Where(kv => kv.Key.StartsWith("deaths ", StringComparison.Ordinal)).Select(kv => kv.Key.Substring(7) + " " + kv.Value).DefaultIfEmpty("none"))}; food stock {m.Arm.FoodStockStart} -> {m.Arm.FoodStockEnd}, alive {m.Arm.AliveEnd}/{m.Arm.PeopleStart}");
                    if (worn == 0) { v.Result = "FAIL (no tool wore out: replacement not shown)"; return v; }
                    v.Result = repl * 2 >= worn && spoiled * 5 < made ? "PASS" : "FAIL"; return v; } },
            new Scenario { Name = "generations", Title = "9 continued production after the founders die (world one = dev:1,full:1,stock:6,founders:10)", Smoke = 4, Worlds = new[] { "one" }, Control = false,
                Variants = new[] { ("main", O()) }, Need = "seed 900001 first; two more if it passes",
                Criterion = "after the last founder dies: the born complete at least half of the recipe kinds the founders completed in their last 100 days; made food above 10% of the diet in every 10-day window of the 200 days after; the population never below half its peak",
                Judge = r => {
                    var m = r["main"]; var v = new Verdict();
                    var g = m.Arm.Groups ?? new SortedDictionary<string, long>();
                    v.Lines.Add($"founders alive {g.GetValueOrDefault("founders alive")}/{g.GetValueOrDefault("founders")}, born {g.GetValueOrDefault("born")} (alive {g.GetValueOrDefault("born alive")}); recipes by founders {C(m, "founders recipes completed")}, by born {C(m, "born recipes completed")}; made units by founders {C(m, "founders made units")}, by born {C(m, "born made units")}; labour ticks founders {g.GetValueOrDefault("founders labour ticks")}, born {g.GetValueOrDefault("born labour ticks")}");
                    var lastFounder = m.Daily.FirstOrDefault(d => d.foundersAlive == 0);
                    if (lastFounder.day == 0) { v.Result = $"NOT EVALUABLE ({g.GetValueOrDefault("founders alive")} founders alive at day {m.Days})"; return v; }
                    int L = lastFounder.day;
                    var fk = new HashSet<int>(); if (m.Obs.RecipeKindsByDay.TryGetValue("founders", out var fd)) foreach (var kv in fd) if (kv.Key >= L - 100 && kv.Key <= L) fk.UnionWith(kv.Value);
                    var bk = new HashSet<int>(); if (m.Obs.RecipeKindsByDay.TryGetValue("born", out var bd)) foreach (var kv in bd) if (kv.Key > L) bk.UnionWith(kv.Value);
                    bool kinds = bk.Count * 2 >= fk.Count;
                    bool madeOk = true; string madeNote;
                    if (m.Days < L + 200) { madeOk = false; madeNote = "not evaluable (needs day " + (L + 200) + ")"; }
                    else
                    {
                        var shares = new List<string>();
                        for (int w0 = L; w0 < L + 200; w0 += 10)
                        {
                            var a0 = m.Daily.LastOrDefault(d => d.day <= w0); var a1 = m.Daily.LastOrDefault(d => d.day <= w0 + 10);
                            long dm = a1.made - a0.made, df = a1.forage - a0.forage; double sh = dm + df > 0 ? 100.0 * dm / (dm + df) : 0;
                            shares.Add(F(sh, "0")); if (sh <= 10) madeOk = false;
                        }
                        madeNote = "made share by 10-day window: " + string.Join(" ", shares);
                    }
                    int peak = 0, peakDay = 0, minAfter = int.MaxValue; foreach (var d in m.Daily) { if (d.alive > peak) { peak = d.alive; peakDay = d.day; } }
                    foreach (var d in m.Daily) if (d.day >= peakDay) minAfter = Math.Min(minAfter, d.alive);
                    bool pop = minAfter * 2 >= peak;
                    v.Lines.Add($"last founder died day {L}; recipe kinds: founders' last 100 days {fk.Count}, born after {bk.Count}; {madeNote}; population peak {peak} (day {peakDay}), lowest after {minAfter}");
                    v.Result = kinds && madeOk && pop ? "PASS" : m.Days < L + 200 ? "NOT EVALUABLE (" + madeNote + ")" : "FAIL"; return v; } },
        };

        static readonly HashSet<Ware> Foods = new HashSet<Ware>(new CatalogueMeans().Foods);
        /// <summary>Metallurgy, from the catalogue: bars are the outputs of the smelting works (BLD-021); ores the raw inputs of its recipes
        /// (made by no recipe); metal tools the tools (a Tool-source interaction's ware) made at a metal-working station.</summary>
        static readonly List<Ware> Bars, Ores, MetalTools;
        static Wp5Command()
        {
            var smelt = CatId.Building(21);
            var made = new HashSet<Ware>(Catalogue.Recipes.SelectMany(r => r.Outputs.Select(q => q.Ware)));
            Bars = Catalogue.Recipes.Where(r => r.Station == smelt).SelectMany(r => r.Outputs.Select(q => q.Ware)).Distinct().OrderBy(w => w).ToList();
            Ores = Catalogue.Recipes.Where(r => r.Station == smelt).SelectMany(r => r.Inputs.Select(q => q.Ware)).Where(w => !made.Contains(w)).Distinct().OrderBy(w => w).ToList();
            var tools = CommunityObserver.ToolWares();
            var metal = new HashSet<ushort>(God.Train.Scenario.ScenarioBuilder.MetalDesigns);
            MetalTools = Catalogue.Recipes.Where(r => metal.Contains(r.Station)).SelectMany(r => r.Outputs.Select(q => q.Ware)).Where(tools.Contains).Distinct().OrderBy(w => w).ToList();
        }

        public static Scenario Get(string name) => All.FirstOrDefault(x => x.Name == name);

        public static int Command(Dictionary<string, string> a, TextWriter o, TextWriter e)
        {
            var ci = CultureInfo.InvariantCulture;
            string Opt(string k, string def) => a.TryGetValue(k, out var v) ? v : def;
            if (!a.TryGetValue("scenario", out var name) || name == "list")
            {
                o.WriteLine("WP5 scenarios (god-train competence --tier wp5 --scenario NAME; smoke days by default, --days N to extend):");
                foreach (var x in All) o.WriteLine($"  {x.Name,-13} {x.Title}; smoke {x.Smoke} days; demonstrated ({x.Need}): {x.Criterion}");
                var rows = CommunityObserver.ToolWares(true);
                o.WriteLine($"tool wares (\"invest tools made\"): before the fix {string.Join(", ", rows.Select(w => Enum.IsDefined(typeof(Ware), w) ? w.ToString() : "(no ware " + (int)w + ")"))}; now {string.Join(", ", CommunityObserver.ToolWares())}");
                o.WriteLine($"metal, from the catalogue: ores {string.Join(", ", Ores)}; bars {string.Join(", ", Bars)}; metal tools {string.Join(", ", MetalTools)}");
                return name == "list" ? Cli.Ok : Cli.Usage;
            }
            var sc = Get(name);
            if (sc == null) { e.WriteLine("wp5: unknown scenario " + name + " (" + string.Join(", ", All.Select(x => x.Name)) + ")"); return Cli.Usage; }
            var seeds = Opt("seeds", Opt("seed", "900001,900002,900003")).Split(',').Select(x => long.Parse(x.Trim(), ci)).ToList();
            var seedNote = new List<string>();
            if (sc.SeedFit != null && !a.ContainsKey("seeds") && !a.ContainsKey("seed"))
            {
                var skipped = new List<string>();
                seeds = SearchSeeds(sc.SeedFit, 900001, 3, 60, skipped);
                seedNote.Add("seeds by forward search from 900001 (lead ruling): chosen " + string.Join(",", seeds) + (seeds.Count < 3 ? " (only " + seeds.Count + " in 60 tries)" : ""));
                foreach (var sk in skipped) seedNote.Add("  skipped " + sk);
            }
            if (a.ContainsKey("seed-search")) { foreach (var l in seedNote) o.WriteLine(l); return Cli.Ok; } // the search only, no run
            int days = int.Parse(Opt("days", "0"), ci); if (days <= 0) days = sc.Smoke;
            string pol = Opt("policy", "both");
            var policies = pol == "both" ? new[] { "reference", "legacy" } : new[] { pol };
            var pass = new Dictionary<string, string>(a, StringComparer.Ordinal);
            foreach (var k in new[] { "tier", "scenario", "seed", "seeds", "days", "out", "build", "policy" }) pass.Remove(k);
            var sw = Stopwatch.StartNew();
            var results = new List<Result>();
            foreach (var p in policies)
                foreach (var world in sc.Worlds)
                    foreach (long seed in seeds)
                        results.Add(RunSeed(sc, p, world, seed, days, pass));
            string text = Text(sc, results, days, seeds, Opt("build", "unlabelled"), sw.Elapsed.TotalSeconds, pass);
            if (seedNote.Count > 0) text = string.Join(Environment.NewLine, seedNote) + Environment.NewLine + text;
            o.Write(text);
            string outDir = Opt("out", null);
            if (outDir != null)
            {
                Directory.CreateDirectory(outDir);
                File.WriteAllText(Path.Combine(outDir, "wp5_" + sc.Name + ".json"), JsonConvert.SerializeObject(results, Formatting.Indented));
                File.WriteAllText(Path.Combine(outDir, "wp5_" + sc.Name + ".txt"), text);
            }
            return Cli.Ok;
        }

        /// <summary>One seed-world under one policy: every variant (and the control, where the scenario has one), then the verdict.</summary>
        public static Result RunSeed(Scenario sc, string policy, string world, long seed, int days, Dictionary<string, string> pass)
        {
            var runs = new Dictionary<string, Run>(StringComparer.Ordinal);
            foreach (var (label, opts) in sc.Variants)
            {
                var args = new Dictionary<string, string>(pass ?? new Dictionary<string, string>(), StringComparer.Ordinal);
                foreach (var kv in opts) args[kv.Key] = kv.Value;
                args["policy"] = policy;
                runs[label] = Safe(() => RunWorld(world, seed, days, false, args, label));
                if (sc.Control && label == sc.Variants[0].label) runs["control"] = Safe(() => RunWorld(world, seed, days, true, args, "control"));
            }
            var r = new Result { Scenario = sc.Name, Policy = policy, World = world, Seed = seed, Days = days, Criterion = sc.Criterion, Runs = runs.Values.ToList() };
            var err = runs.Values.FirstOrDefault(x => x.Error != null);
            if (err != null) { r.Verdict = "ERROR"; r.Lines = new List<string> { err.Variant + ": " + err.Error }; return r; }
            var v = sc.Judge(runs);
            r.Verdict = v.Result; r.Lines = v.Lines;
            return r;
        }

        static Run Safe(Func<Run> f) { try { return f(); } catch (Exception x) { return new Run { Error = x.GetType().Name + ": " + x.Message }; } }

        /// <summary>Builds one world (a settlement-tier key, or the wilderness: no scenario, --tribes 2 --persons 8) and runs it with the
        /// community observer, founders split from the later-born.</summary>
        public static Run RunWorld(string world, long seed, int days, bool forageOnly, Dictionary<string, string> args, string variant)
        {
            GodSim sim; List<int> people; List<(int, int, int)> settle; var gaps = new List<string>();
            if (world == "wilderness")
            {
                var a = new Dictionary<string, string>(args, StringComparer.Ordinal) { ["tribes"] = "2", ["persons"] = "8" };
                a.Remove("scenario"); a.Remove("days"); a.Remove("food-mode");
                if (forageOnly) a["food-mode"] = "forage";
                var spec = RunSetup.FromArgs(a, seed, "heuristic", days, 2);
                sim = RunSetup.Build(spec);
                people = sim.State.Population.Npcs.Where(Bodies.IsLivingPerson).Select(n => n.Id).OrderBy(i => i).ToList();
                settle = CommunityObserver.HallsOf(sim.State);
            }
            else
            {
                var w = CommunityWorld.BuildSettlement(world, seed, days, forageOnly, args);
                sim = w.Sim; people = w.People;
                settle = w.Report.Settlements.Where(x => x.HallId != 0).Select(x => (x.Hall, x.Faction, x.Index)).ToList();
                gaps.AddRange(w.Missing); if (w.Scenario.Contains("deposits:")) gaps.AddRange(w.Report.DepositMissing.Select(d => "deposit design not placeable (geography): " + d));
            }
            var run = Observe(sim, people, forageOnly, settle, days);
            run.World = world; run.Variant = variant; run.Seed = seed; run.Gaps = gaps;
            return run;
        }

        /// <summary>Runs <paramref name="sim"/> <paramref name="days"/> days with the community observer (read-only): the arm, the "first"
        /// days, the heuristic's social counters at the end, and one row per day.</summary>
        public static Run Observe(GodSim sim, List<int> people, bool forageOnly, List<(int, int, int)> settle, int days)
        {
            var s = sim.State; var heur = s.Unification.BrainRuntime.Policy as HeuristicPolicy;
            var obs = new CommunityObserver(s, settle, null, people);
            var events = new List<SimEvent>();
            long tpd = s.Setup.TicksPerDay, end = (long)days * tpd;
            var run = new Run { ForageOnly = forageOnly, Days = days, Obs = obs };
            var fset = new HashSet<int>(people);
            for (long t = 0; t < end; t++)
            {
                sim.Step(1);
                obs.Tick(heur);
                events.Clear(); sim.DrainInto(events);
                foreach (var ev in events) obs.OnEvent(ev);
                if (s.Tick % tpd == 0)
                {
                    int alive = 0, fa = 0;
                    foreach (var n in s.Population.Npcs) if (Bodies.IsLivingPerson(n)) { alive++; if (fset.Contains(n.Id)) fa++; }
                    run.Daily.Add(((int)(s.Tick / tpd), alive, fa, obs.P3.C.TryGetValue("nutrition_eaten_made", out long mm) ? mm : 0, obs.P3.C.TryGetValue("nutrition_eaten_forage", out long ff) ? ff : 0));
                }
            }
            var born = s.Population.Npcs.Where(n => n.Life != null && n.Life.Generation > 0 && !fset.Contains(n.Id) && s.Unification.PersonOf(n.Id) != null).Select(n => n.Id).OrderBy(i => i).ToList();
            run.Arm = CommunityCommand.MakeArm(sim, people, new List<int>(), forageOnly, obs, days, born);
            foreach (var kv in obs.First) run.FirstDay[kv.Key] = Math.Round((double)kv.Value / tpd, 2);
            if (heur != null)
            {
                void P(string k, long v) => run.Policy[k] = v;
                P("threats", heur.Threats); P("yields", heur.Yields); P("refusals", heur.Refusals5); P("retreats", heur.RetreatEpisodes); P("retaliations", heur.RetaliationsChosen);
                P("takes tried", heur.TakesTried); P("offers", heur.OffersMade); P("exchanges", heur.ExchangesDone); P("shares to kin", heur.SharesToKin); P("shares to others", heur.SharesToOther);
            }
            return run;
        }

        public static string Text(Scenario sc, List<Result> results, int days, List<long> seeds, string build, double seconds, Dictionary<string, string> pass)
        {
            var sb = new StringBuilder();
            string opts = pass == null || pass.Count == 0 ? "" : ", " + string.Join(" ", pass.OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => "--" + kv.Key + " " + kv.Value));
            sb.AppendLine($"WP5 {sc.Name}: {sc.Title}   ({days} days{(days == sc.Smoke ? " = smoke" : "")}, seeds {string.Join(",", seeds)}, build {build}, {seconds.ToString("0", CultureInfo.InvariantCulture)} s{opts})");
            sb.AppendLine("AUTONOMOUS evidence (the heuristic person: scripted reasoning, not learned). Never pooled with the mechanical (ChainScript fixture) evidence.");
            sb.AppendLine($"DEMONSTRATED (fixed before any run; {sc.Need}): {sc.Criterion}");
            sb.AppendLine("Arms: " + string.Join(", ", sc.Variants.Select(v => v.label + (v.opts.Count == 0 ? "" : " (" + string.Join(" ", v.opts.Select(kv => "--" + kv.Key + " " + kv.Value)) + ")"))) + (sc.Control ? ", control (arm F: --food-mode forage)" : ""));
            foreach (var pg in results.GroupBy(r => r.Policy))
            {
                sb.AppendLine();
                sb.AppendLine("policy " + (pg.Key == "reference" ? "reference (default)" : pg.Key) + ":");
                foreach (var r in pg)
                {
                    sb.AppendLine($"  {r.World} seed {r.Seed}: {r.Verdict}");
                    foreach (var l in r.Lines) sb.AppendLine("    " + l);
                    var gaps = r.Runs.Where(x => x.Gaps != null).SelectMany(x => x.Gaps).Distinct().ToList();
                    if (gaps.Count > 0) sb.AppendLine("    world gaps: " + string.Join("; ", gaps));
                }
                foreach (var wg in pg.GroupBy(r => r.World))
                {
                    if (sc.Variants.Length == 1) { sb.AppendLine($"  {wg.Key}: PASS {wg.Count(r => r.Verdict == "PASS")}/{wg.Count()} seeds"); continue; }
                    // several variants (and lines): count each "<label> [line] PASS|FAIL" part over the seeds
                    var parts = new SortedDictionary<string, int[]>(StringComparer.Ordinal);
                    foreach (var r in wg)
                        if (r.Verdict.StartsWith("NOT EVALUABLE", StringComparison.Ordinal) || r.Verdict == "ERROR") { if (!parts.TryGetValue(r.Verdict, out var ne)) parts[r.Verdict] = ne = new int[2]; ne[1]++; }
                        else foreach (var part in r.Verdict.Split(new[] { "; ", ", " }, StringSplitOptions.RemoveEmptyEntries))
                        {
                            int sp = part.LastIndexOf(' '); if (sp < 0) continue;
                            string key = part.Substring(0, sp); string res = part.Substring(sp + 1);
                            if (!parts.TryGetValue(key, out var c)) parts[key] = c = new int[2];
                            c[1]++; if (res == "PASS") c[0]++;
                        }
                    sb.AppendLine($"  {wg.Key}: " + string.Join(", ", parts.Select(kv => kv.Key.StartsWith("NOT EVALUABLE", StringComparison.Ordinal) || kv.Key == "ERROR" ? kv.Key + " " + kv.Value[1] + "/" + wg.Count() : kv.Key + " PASS " + kv.Value[0] + "/" + kv.Value[1])));
                }
            }
            return sb.ToString();
        }
    }
}
