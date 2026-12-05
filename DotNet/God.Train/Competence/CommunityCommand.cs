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
    /// D30 WP3: <c>god-train competence --tier community [--sizes 3,6,9,15] | --tier settlement [--worlds one,two,three]</c>, with
    /// <c>--seeds a,b,c</c>, <c>--days N</c>, <c>--grow 1</c> (community: run until the younger children come of age), <c>--out DIR</c> and any
    /// heuristic option. Every world runs twice on the same seed: MAIN (the heuristic as configured) and CONTROL (the same world with
    /// <c>--food-mode forage</c>, arm F: no Make intention for a recipe-made food, no crop intention). The PASS criteria
    /// (<see cref="CommunityCriteria"/>, <see cref="SettlementCriteria"/>) were fixed before any result was seen.
    /// </summary>
    public static class CommunityCommand
    {
        /// <summary>D30 WP6 (lead correction): the standard horizon covers two crop-to-food cycles. The measured cycle: one person needs
        /// 5.32 days from planting to eating bread (individual tier, agriculture, seed 900001; wheat grows 3 days); two cycles are 10.6 days,
        /// so 12 days. The first <see cref="ShortDays"/> days are reported alongside as the investment phase (never judged).</summary>
        public const int CommunityDays = 12, GrowDays = 7, SettlementDays = 12, ShortDays = 4;
        public static readonly int[] DefaultSizes = { 3, 6, 9, 15 };

        public static readonly string[] CommunityCriteria =
        {
            "C1 nobody in the main arm dies of a cause other than old age",
            "C2 made food is at least 10% of the nutrition eaten (main)",
            "C3 nutrition eaten per food-work tick is higher in the main arm than in the forage-only control",
            "C4 need satisfaction in the main arm is not more than 1.0 point below the control's",
            "C5 at least one harvest (main)",
            "C6 every child alive at the start is alive at the end (main)",
        };
        public static readonly string[] SettlementCriteria =
        {
            "S1 at least 90% of the starting population is alive at the end (main)",
            "S2 made food is at least 25% of the nutrition eaten (main)",
            "S3 nutrition eaten per food-work tick is higher in the main arm than in the forage-only control",
            "S4 at least one construction site is completed (main)",
            "S5 the food in stores, on the ground and carried at the end is at least the food at the start (main)",
        };

        public sealed class Arm
        {
            public string Arm_, Error;
            public bool Ran;
            public int PeopleStart, AliveEnd, ChildrenStart, ChildrenAliveEnd, Births;
            public double Days;
            [JsonIgnore] public double Seconds;
            public double NeedSatisfaction, UnmetShare;
            public SortedDictionary<string, double> NeedByChannel = new SortedDictionary<string, double>(StringComparer.Ordinal);
            public long NutritionEatenForage, NutritionEatenMade, FoodWorkTicks, FoodStockStart, FoodStockEnd;
            public double NutritionPerPersonDay, MadeShare, NutritionPerFoodWorkTick;
            public SortedDictionary<string, long> Counts = new SortedDictionary<string, long>(StringComparer.Ordinal);
            public SortedDictionary<string, long> Sharing = new SortedDictionary<string, long>(StringComparer.Ordinal);
            public List<string> SharingPairs = new List<string>();
            public List<string> Specialisation = new List<string>();
            public double MeanConcentration; public int DistinctMainClasses, Workers;
            public SortedDictionary<string, long> LabourByClass = new SortedDictionary<string, long>(StringComparer.Ordinal);
            public SortedDictionary<string, long> Flows = new SortedDictionary<string, long>(StringComparer.Ordinal);
            public List<string> Grown = new List<string>();
            public ulong StateHash;
            /// <summary>D30 WP6: food-work ticks by activity class, forage side and chain side; nutrition obtained per class; abandoned
            /// chain episodes; the crop-to-food cycle seen; invested, not yet eaten (food equivalent; never part of C3/S3).</summary>
            public SortedDictionary<string, long> FoodWorkForageSide = new SortedDictionary<string, long>(StringComparer.Ordinal), FoodWorkChainSide = new SortedDictionary<string, long>(StringComparer.Ordinal);
            public SortedDictionary<string, long> NutritionByClass = new SortedDictionary<string, long>(StringComparer.Ordinal);
            public long ChainEpisodesAbandoned, ChainEpisodesCompleted, AbandonedTicks;
            /// <summary>D30 WP6 (lead): abandoned chain episodes by cause (<see cref="FoodWorkBreakdown.Causes"/>): episodes and ticks.</summary>
            public SortedDictionary<string, long> GoalChangedTo = new SortedDictionary<string, long>(StringComparer.Ordinal);
            public SortedDictionary<string, long> AbandonedByCause = new SortedDictionary<string, long>(StringComparer.Ordinal), AbandonedTicksByCause = new SortedDictionary<string, long>(StringComparer.Ordinal);
            public SortedDictionary<string, long> IdleByGoal = new SortedDictionary<string, long>(StringComparer.Ordinal);
            public double FirstPlantedDay = -1, FirstHarvestDay = -1, FirstCropFoodEatenDay = -1;
            public long InvestedCropsStart, InvestedStockStart, InvestedCropsEnd, InvestedStockEnd;
            public Evidence Evidence;
            /// <summary>The same run at day <see cref="ShortDays"/> (the investment phase), reported, never judged.</summary>
            public Arm Short;
            /// <summary>D30 WP5 (founder split; null without it): founders and later-born, alive, labour ticks, recipe kinds, person-days.</summary>
            [JsonProperty(NullValueHandling = NullValueHandling.Ignore)] public SortedDictionary<string, long> Groups;
        }

        public sealed class WorldResult
        {
            public string Tier, Label, Scenario; public long Seed; public int Days;
            public List<string> Families = new List<string>(), Stations = new List<string>(), Stocked = new List<string>(), Missing = new List<string>();
            public Arm Main, Control;
            public List<string> Failed = new List<string>(), ShortFailed = new List<string>();
            public bool Pass;
        }

        public sealed class Report
        {
            public string Tier, Build, Options; public List<long> Seeds = new List<long>(); public int Days; public bool Grow;
            public string[] Criteria;
            public List<WorldResult> Worlds = new List<WorldResult>();
            public double Seconds;
            public bool AllPass => Worlds.Count > 0 && Worlds.All(w => w.Pass);
        }

        public static int Command(string tier, Dictionary<string, string> a, TextWriter o, TextWriter e)
        {
            var ci = CultureInfo.InvariantCulture;
            string Opt(string k, string def) => a.TryGetValue(k, out var v) ? v : def;
            var seeds = Opt("seeds", Opt("seed", "900001")).Split(',').Select(x => long.Parse(x.Trim(), ci)).ToList();
            bool grow = Opt("grow", "0") != "0";
            int days = int.Parse(Opt("days", "0"), ci);
            var pass = new Dictionary<string, string>(a, StringComparer.Ordinal);
            foreach (var k in new[] { "tier", "seed", "seeds", "days", "out", "build", "sizes", "worlds", "grow", "chain", "mode", "full" }) pass.Remove(k);
            var sw = Stopwatch.StartNew();
            Report rep;
            if (tier == "community") rep = RunCommunity(Opt("sizes", "3,6,9,15").Split(',').Select(x => int.Parse(x.Trim(), ci)).ToList(), seeds, days, grow, pass);
            else rep = RunSettlement(Opt("worlds", "one,two,three").Split(',').Select(x => x.Trim()).ToList(), seeds, days, pass);
            rep.Build = Opt("build", "unlabelled"); rep.Seconds = sw.Elapsed.TotalSeconds;
            o.Write(Text(rep));
            string outDir = Opt("out", null);
            if (outDir != null)
            {
                Directory.CreateDirectory(outDir);
                File.WriteAllText(Path.Combine(outDir, "competence_" + tier + ".json"), JsonConvert.SerializeObject(rep, Formatting.Indented));
                File.WriteAllText(Path.Combine(outDir, "competence_" + tier + ".txt"), Text(rep));
            }
            return rep.AllPass ? 0 : 1;
        }

        static Dictionary<string, string> Opts(Dictionary<string, string> pass) => pass ?? new Dictionary<string, string>();

        public static Report RunCommunity(List<int> sizes, List<long> seeds, int days, bool grow, Dictionary<string, string> pass)
        {
            int d = days > 0 ? days : Math.Max(CommunityDays, grow ? GrowDays : 0);
            var rep = new Report { Tier = "community", Seeds = seeds, Days = d, Grow = grow, Criteria = CommunityCriteria, Options = OptText(pass) };
            foreach (int n in sizes)
                foreach (long seed in seeds)
                {
                    var wr = new WorldResult { Tier = "community", Label = n + " people", Seed = seed, Days = d };
                    wr.Main = Safe("main", () => RunArm(CommunityWorld.Build(n, seed, d, false, Opts(pass)), d, wr));
                    wr.Control = Safe("control", () => RunArm(CommunityWorld.Build(n, seed, d, true, Opts(pass)), d, null));
                    Judge(wr, CommunityCriteria);
                    rep.Worlds.Add(wr);
                }
            return rep;
        }

        public static Report RunSettlement(List<string> worlds, List<long> seeds, int days, Dictionary<string, string> pass)
        {
            int d = days > 0 ? days : SettlementDays;
            var rep = new Report { Tier = "settlement", Seeds = seeds, Days = d, Criteria = SettlementCriteria, Options = OptText(pass) };
            foreach (var key in worlds)
                foreach (long seed in seeds)
                {
                    var wr = new WorldResult { Tier = "settlement", Label = key, Seed = seed, Days = d };
                    wr.Main = Safe("main", () => RunArm(CommunityWorld.BuildSettlement(key, seed, d, false, Opts(pass)), d, wr));
                    wr.Control = Safe("control", () => RunArm(CommunityWorld.BuildSettlement(key, seed, d, true, Opts(pass)), d, null));
                    Judge(wr, SettlementCriteria);
                    rep.Worlds.Add(wr);
                }
            return rep;
        }

        static string OptText(Dictionary<string, string> pass) => pass == null ? "" : string.Join(" ", pass.OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => "--" + kv.Key + " " + kv.Value));

        static Arm Safe(string arm, Func<Arm> f)
        {
            try { return f(); }
            catch (Exception x) { return new Arm { Arm_ = arm, Ran = false, Error = x.GetType().Name + ": " + x.Message }; }
        }

        /// <summary>One arm: the world for <paramref name="days"/> days with the observer. <paramref name="describe"/> (the main arm) receives the world's description.</summary>
        public static Arm RunArm(CommunityWorld w, int days, WorldResult describe, bool observe = true)
        {
            var sw = Stopwatch.StartNew();
            var sim = w.Sim; var s = sim.State;
            var g = s.Territory.Grid;
            if (describe != null)
            {
                describe.Scenario = w.Scenario;
                describe.Families = w.Families.Select(f => "mother " + f.mother + ", father " + f.father + ", children " + string.Join(" ", f.children)).ToList();
                describe.Stations = w.Tier == "community" ? w.Stations.Select(x => CatId.Code(x.design) + " d" + x.dist + (x.added ? " (added)" : "")).ToList() : new List<string> { w.Stations.Count + " buildings in " + w.Report.Settlements.Count + " settlements" };
                describe.Stocked = w.Stocked.Select(x => x.ware + " " + x.count).ToList();
                describe.Missing = new List<string>(w.Missing);
            }
            var heur = s.Unification.BrainRuntime.Policy as HeuristicPolicy;
            var obs = observe ? new CommunityObserver(s, w) : null;
            var events = new List<SimEvent>();
            long tpd = s.Setup.TicksPerDay, end = (long)days * tpd, shortEnd = days > ShortDays ? (long)ShortDays * tpd : -1;
            Arm shortArm = null;
            for (long t = 0; t < end; t++)
            {
                sim.Step(1);
                if (!observe) continue;
                obs.Tick(heur);
                events.Clear(); sim.DrainInto(events);
                foreach (var ev in events) obs.OnEvent(ev);
                if (t + 1 == shortEnd) shortArm = MakeArm(w, obs, ShortDays);
            }
            var r = observe ? MakeArm(w, obs, days) : new Arm { Arm_ = w.ForageOnly ? "control" : "main", Ran = true, Days = days };
            r.StateHash = sim.StateHash();
            if (!observe) { r.PeopleStart = w.People.Count; r.AliveEnd = w.People.Count(id => s.Population.Find(id)?.Alive == true); }
            r.Short = shortArm;
            r.Seconds = Math.Round(sw.Elapsed.TotalSeconds, 1);
            return r;
        }

        /// <summary>The measures so far (read from the observer; the observer keeps running).</summary>
        static Arm MakeArm(CommunityWorld w, CommunityObserver obs, int days) => MakeArm(w.Sim, w.People, w.Children, w.ForageOnly, obs, days);

        /// <summary>D30 WP5: the measures of any run so far (the community, settlement and WP5 tiers, <c>god-train heuristic --community-obs 1</c>,
        /// <c>research --community-obs 1</c>): <paramref name="people"/> are the starting people (the founders), <paramref name="born"/> the
        /// people born since (the founder split; null without it).</summary>
        public static Arm MakeArm(GodSim sim, IList<int> people, IList<int> children, bool forageOnly, CommunityObserver obs, double days, IList<int> born = null)
        {
            var s = sim.State;
            var r = new Arm { Arm_ = forageOnly ? "control" : "main", Ran = true, Days = days, StateHash = sim.StateHash() };
            r.PeopleStart = people.Count; r.ChildrenStart = children.Count;
            r.AliveEnd = people.Count(id => s.Population.Find(id)?.Alive == true);
            r.ChildrenAliveEnd = children.Count(id => s.Population.Find(id)?.Alive == true);
            if (obs.Split)
            {
                var g = new SortedDictionary<string, long>(StringComparer.Ordinal);
                g["founders"] = people.Count; g["founders alive"] = r.AliveEnd;
                g["born"] = born?.Count ?? 0; g["born alive"] = born?.Count(id => s.Population.Find(id)?.Alive == true) ?? 0;
                foreach (var kv in obs.Labour) { string k = obs.Group(kv.Key) + " labour ticks"; g[k] = (g.TryGetValue(k, out long v) ? v : 0) + kv.Value.Sum(); }
                foreach (var kv in obs.RecipeKindsByDay) g[kv.Key + " recipe kinds"] = kv.Value.Values.SelectMany(x => x).Distinct().Count();
                g["person-days sampled"] = obs.NeedSamples * 60 / Math.Max(1, s.Setup.TicksPerDay);
                r.Groups = g;
            }
            long G(string k) => obs.P3.C.TryGetValue(k, out long v) ? v : 0;
            r.NeedSatisfaction = obs.NeedChannelSamples > 0 ? Math.Round(100.0 * obs.NeedSum / obs.NeedChannelSamples / 1000, 2) : 0;
            r.UnmetShare = obs.NeedSamples > 0 ? Math.Round(100.0 * obs.UnmetSamples / obs.NeedSamples, 2) : 0;
            for (int c = 0; c < NeedChannels.Count; c++) if (obs.ChannelN[c] > 0) r.NeedByChannel[((NeedChannel)c).ToString()] = Math.Round(100.0 * obs.ChannelSum[c] / obs.ChannelN[c] / 1000, 1);
            r.NutritionEatenForage = G("nutrition_eaten_forage"); r.NutritionEatenMade = G("nutrition_eaten_made");
            r.FoodWorkTicks = G("food_work_forage_ticks") + G("food_work_chain_ticks");
            long eaten = r.NutritionEatenForage + r.NutritionEatenMade;
            double personDays = (r.PeopleStart + r.AliveEnd) / 2.0 * days;
            r.NutritionPerPersonDay = personDays > 0 ? Math.Round(eaten / personDays, 1) : 0;
            if (obs.Split && obs.NeedSamples > 0) personDays = obs.NeedSamples * 60.0 / s.Setup.TicksPerDay; // with births: every living person, sampled
            if (obs.Split) r.NutritionPerPersonDay = personDays > 0 ? Math.Round(eaten / personDays, 1) : 0;
            r.MadeShare = eaten > 0 ? Math.Round(100.0 * r.NutritionEatenMade / eaten, 1) : 0;
            r.NutritionPerFoodWorkTick = r.FoodWorkTicks > 0 ? Math.Round((double)eaten / r.FoodWorkTicks, 3) : 0;
            r.FoodStockStart = obs.FoodStockStart; r.FoodStockEnd = obs.FoodStock();
            foreach (var kv in obs.C) r.Counts[kv.Key] = kv.Value;
            r.Counts["waste nutrition spoiled"] = G("nutrition_spoiled");
            r.Counts["waste units left on the ground (end minus start)"] = obs.GroundUnits() - obs.GroundUnitsStart;
            r.Births = (int)(obs.C.TryGetValue("births", out long b) ? b : 0);
            foreach (var kv in obs.Social.Summary()) r.Sharing[kv.Key] = kv.Value;
            r.SharingPairs = obs.Social.Pairs.OrderByDescending(p => p.Units).ThenBy(p => p.Giver).ThenBy(p => p.Receiver).Take(12)
                .Select(p => p.Giver + "->" + p.Receiver + " " + p.Units + " " + p.Ware + " via " + p.Via + (p.Kin ? " (kin)" : "")).ToList();
            var spec = obs.Specialisation();
            r.Specialisation = spec.Select(x => x.person + ": " + x.main + " " + (100 * x.mainShare).ToString("0", CultureInfo.InvariantCulture) + "% of " + x.ticks + " ticks, HHI " + x.hhi.ToString("0.00", CultureInfo.InvariantCulture)).ToList();
            r.Workers = spec.Count;
            r.MeanConcentration = spec.Count > 0 ? Math.Round(spec.Average(x => x.hhi), 3) : 0;
            r.DistinctMainClasses = spec.Select(x => x.main).Distinct().Count();
            for (int c = 0; c < CommunityObserver.Classes.Length; c++) r.LabourByClass[CommunityObserver.Classes[c]] = obs.Labour.Values.Sum(a => a[c]);
            foreach (var kv in obs.Flows) r.Flows[kv.Key] = kv.Value;
            r.Grown = new List<string>(obs.Grown);
            var f = obs.Food; double tpd = s.Setup.TicksPerDay;
            for (int c = 0; c < FoodWorkBreakdown.Activities.Length; c++)
            {
                string k = FoodWorkBreakdown.Activities[c];
                if (f.ForageSide[c] > 0) r.FoodWorkForageSide[k] = f.ForageSide[c];
                if (f.ChainSide[c] > 0) r.FoodWorkChainSide[k] = f.ChainSide[c];
                if (f.Nutrition[c] > 0) r.NutritionByClass[k] = (long)Math.Round(f.Nutrition[c]);
            }
            foreach (var kv in f.IdleByGoal) r.IdleByGoal[kv.Key] = kv.Value;
            r.ChainEpisodesAbandoned = f.Abandoned; r.ChainEpisodesCompleted = f.Completed; r.AbandonedTicks = f.AbandonedTicks;
            var byCause = f.CausesNow(out var byCauseTicks);
            r.GoalChangedTo = new SortedDictionary<string, long>(f.GoalChangedTo, StringComparer.Ordinal);
            for (int i = 0; i < FoodWorkBreakdown.Causes.Length; i++) { r.AbandonedByCause[FoodWorkBreakdown.Causes[i]] = byCause[i]; r.AbandonedTicksByCause[FoodWorkBreakdown.Causes[i]] = byCauseTicks[i]; }
            r.FirstPlantedDay = f.FirstPlanted < 0 ? -1 : Math.Round(f.FirstPlanted / tpd, 2);
            r.FirstHarvestDay = f.FirstHarvest < 0 ? -1 : Math.Round(f.FirstHarvest / tpd, 2);
            r.FirstCropFoodEatenDay = f.FirstCropFoodEaten < 0 ? -1 : Math.Round(f.FirstCropFoodEaten / tpd, 2);
            var inv = f.Invested();
            r.InvestedCropsStart = (long)obs.InvestedStart.crops; r.InvestedStockStart = (long)obs.InvestedStart.stock;
            r.InvestedCropsEnd = (long)inv.crops; r.InvestedStockEnd = (long)inv.stock;
            r.Evidence = Copy(obs.Ev);
            return r;
        }

        static Evidence Copy(Evidence e) => new Evidence
        {
            Recipes = new SortedSet<int>(e.Recipes), Planted = new SortedSet<int>(e.Planted), Made = new SortedSet<string>(e.Made, StringComparer.Ordinal), Used = new SortedSet<string>(e.Used, StringComparer.Ordinal),
            Stored = new SortedSet<string>(e.Stored, StringComparer.Ordinal), Buildings = new SortedSet<string>(e.Buildings, StringComparer.Ordinal), Placed = new SortedSet<string>(e.Placed, StringComparer.Ordinal), Completed = new SortedSet<string>(e.Completed, StringComparer.Ordinal),
        };

        static long Cnt(Arm a, string k) => a != null && a.Counts.TryGetValue(k, out long v) ? v : 0;

        static void Judge(WorldResult w, string[] criteria)
        {
            var m = w.Main; var c = w.Control;
            if (m == null || !m.Ran || c == null || !c.Ran) { w.Failed.Add("error: " + (m?.Error ?? c?.Error)); w.Pass = false; return; }
            w.Failed.AddRange(Fails(w.Tier, m, c));
            // the investment phase (the first ShortDays days of the same runs): the same criteria, reported for information, never judged
            if (m.Short != null && c.Short != null) w.ShortFailed.AddRange(Fails(w.Tier, m.Short, c.Short));
            w.Pass = w.Failed.Count == 0;
        }

        static List<string> Fails(string tier, Arm m, Arm c)
        {
            var f = new List<string>();
            if (tier == "community")
            {
                if (m.Counts.Keys.Any(k => k.StartsWith("deaths ", StringComparison.Ordinal) && k != "deaths OldAge")) f.Add("C1");
                if (m.MadeShare < 10) f.Add("C2");
                if (!(m.NutritionPerFoodWorkTick > c.NutritionPerFoodWorkTick)) f.Add("C3");
                if (m.NeedSatisfaction < c.NeedSatisfaction - 1.0) f.Add("C4");
                if (Cnt(m, "farm harvests") < 1) f.Add("C5");
                if (m.ChildrenAliveEnd < m.ChildrenStart) f.Add("C6");
            }
            else
            {
                if (m.AliveEnd * 10 < m.PeopleStart * 9) f.Add("S1");
                if (m.MadeShare < 25) f.Add("S2");
                if (!(m.NutritionPerFoodWorkTick > c.NutritionPerFoodWorkTick)) f.Add("S3");
                if (Cnt(m, "build sites completed") < 1) f.Add("S4");
                if (m.FoodStockEnd < m.FoodStockStart) f.Add("S5");
            }
            return f;
        }

        // ---------------------------------------------------------------- output

        public static string Text(Report rep)
        {
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            int np = rep.Worlds.Count(w => w.Pass);
            sb.AppendLine($"COMPETENCE, {rep.Tier} tier: {np}/{rep.Worlds.Count} PASS   (seeds {string.Join(",", rep.Seeds)}, {rep.Days} days{(rep.Grow ? ", grow" : "")}, build {rep.Build}, {rep.Seconds.ToString("0", ci)} s{(rep.Options.Length > 0 ? ", " + rep.Options : "")})");
            sb.AppendLine("MAIN = the heuristic as configured. CONTROL = the same world and seed, arm F (--food-mode forage: no Make of a recipe-made food, no crops; all else unchanged).");
            sb.AppendLine("PASS (fixed before the results): " + string.Join("; ", rep.Criteria));
            sb.AppendLine("Labour = completed interaction ticks (walking excluded). Food-work ticks = the Phase3 goal ticks (walking included).");
            sb.AppendLine();
            sb.AppendLine(string.Format(ci, "{0,-11}{1,-8}{2,-8}{3,7}{4,7}{5,7}{6,8}{7,7}{8,8}{9,6}{10,7}{11,8}{12,9}{13,9}{14,7}{15,6}  {16}",
                "world", "seed", "arm", "alive", "needs", "unmet", "nut/pd", "made%", "nut/fwt", "harv", "recipe", "unit-st", "shared", "kin", "HHI", "build", "result"));
            foreach (var w in rep.Worlds)
                foreach (var a in new[] { w.Main?.Short, w.Control?.Short, w.Main, w.Control })
                {
                    if (a == null) continue;
                    if (!a.Ran) { sb.AppendLine(string.Format(ci, "{0,-11}{1,-8}{2,-8}ERROR {3}", w.Label, w.Seed, a.Arm_, a.Error)); continue; }
                    bool sh = a == w.Main?.Short || a == w.Control?.Short;
                    string res = a == w.Main ? (w.Pass ? "PASS" : "FAIL " + string.Join(",", w.Failed))
                        : a == w.Main?.Short ? "investment phase, day " + a.Days + " (not judged; would fail: " + (w.ShortFailed.Count == 0 ? "none" : string.Join(",", w.ShortFailed)) + ")" : sh ? "investment phase" : "";
                    sb.AppendLine(string.Format(ci, "{0,-11}{1,-8}{2,-8}{3,7}{4,7:0.0}{5,7:0.0}{6,8:0.0}{7,7:0.0}{8,8:0.000}{9,6}{10,7}{11,8}{12,9}{13,9}{14,7:0.00}{15,6}  {16}",
                        w.Label, w.Seed, (sh ? "d" + a.Days + " " : "") + a.Arm_, a.AliveEnd + "/" + a.PeopleStart, a.NeedSatisfaction, a.UnmetShare, a.NutritionPerPersonDay, a.MadeShare, a.NutritionPerFoodWorkTick,
                        Cnt(a, "farm harvests"), Cnt(a, "craft recipes"), Cnt(a, "transport unit-steps"), a.Sharing.TryGetValue("units all", out long u) ? u : 0, a.Sharing.TryGetValue("units kin", out long k) ? k : 0,
                        a.MeanConcentration, Cnt(a, "build sites completed"), res));
                }
            sb.AppendLine();
            sb.AppendLine("needs = mean need satisfaction %; unmet = % of samples with a need at 800+; nut/pd = nutrition eaten per person-day; made% = made share of it;");
            sb.AppendLine("nut/fwt = nutrition eaten per food-work tick; harv = harvests; recipe = recipes completed; unit-st = transport unit-steps; shared/kin = units passed between people (all/kin); HHI = mean labour concentration.");
            sb.AppendLine($"Rows \"d{ShortDays} main/control\" are the same runs read at day {ShortDays}: the investment phase, reported alongside, never judged.");
            sb.AppendLine();
            foreach (var w in rep.Worlds)
            {
                var m = w.Main; if (m == null || !m.Ran) continue;
                sb.AppendLine($"{w.Label} seed {w.Seed} ({w.Scenario}){(w.Missing.Count > 0 ? "  world gaps: " + string.Join("; ", w.Missing) : "")}");
                if (w.Families.Count > 0) sb.AppendLine("  families: " + string.Join(" | ", w.Families));
                sb.AppendLine("  labour by class (main | control): " + string.Join(", ", m.LabourByClass.Select(kv => kv.Key + " " + kv.Value + " | " + (w.Control?.LabourByClass.TryGetValue(kv.Key, out long cv) == true ? cv : 0))));
                sb.AppendLine($"  specialisation (main): {m.Workers} workers, {m.DistinctMainClasses} distinct main classes, mean HHI {m.MeanConcentration.ToString("0.00", ci)}");
                sb.AppendLine("  construction (main): " + Pick(m, "build ") + "; investment: " + Pick(m, "invest ") + "");
                sb.AppendLine($"  maintenance (main): tool replacement: {Cnt(m, "maint worn out")} worn out, {Cnt(m, "maint replaced")} replaced, {Cnt(m, "maint replacement labour ticks")} labour ticks; buildings: no wear rule, owner question M1");
                sb.AppendLine("  waste (main): " + Pick(m, "waste ") + "; surplus food (nutrition) start " + m.FoodStockStart + " end " + m.FoodStockEnd + "; eaten forage " + m.NutritionEatenForage + " made " + m.NutritionEatenMade);
                sb.AppendLine("  sharing (main): " + string.Join(", ", m.Sharing.Where(kv => kv.Value != 0).Select(kv => kv.Key + " " + kv.Value)));
                if (m.SharingPairs.Count > 0) sb.AppendLine("    top: " + string.Join("; ", m.SharingPairs.Take(6)));
                if (m.ChildrenStart > 0 || m.Births > 0) sb.AppendLine($"  children (main): {m.ChildrenAliveEnd}/{m.ChildrenStart} alive, births {m.Births}, carried samples {Cnt(m, "child carried samples")}/{Cnt(m, "child samples")}" + (m.Grown.Count > 0 ? "; " + string.Join("; ", m.Grown) : ""));
                if (m.Flows.Count > 0) sb.AppendLine("  flows between settlements (units): " + string.Join(", ", m.Flows.OrderByDescending(kv => kv.Value).Take(6).Select(kv => kv.Key + " " + kv.Value)));
                foreach (var a in new[] { m, w.Control })
                {
                    if (a == null || !a.Ran) continue;
                    sb.AppendLine($"  food-work ticks ({a.Arm_}), forage side: " + Join(a.FoodWorkForageSide) + "; chain side: " + Join(a.FoodWorkChainSide));
                    sb.AppendLine($"    chain episodes completed {a.ChainEpisodesCompleted}, abandoned {a.ChainEpisodesAbandoned} ({a.AbandonedTicks} ticks); nutrition obtained by class: " + Join(a.NutritionByClass));
                    if (a.ChainEpisodesAbandoned > 0) sb.AppendLine("    abandoned by cause (episodes, ticks): " + string.Join(", ", FoodWorkBreakdown.Causes.Where(c => a.AbandonedByCause.TryGetValue(c, out long v) && v > 0).Select(c => c + " " + a.AbandonedByCause[c] + " (" + a.AbandonedTicksByCause[c] + ")"))
                        + (a.GoalChangedTo.Count > 0 ? "; goal changed to (top 5): " + string.Join(", ", a.GoalChangedTo.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal).Take(5).Select(kv => kv.Key + " " + kv.Value)) : ""));
                    var idle = a.IdleByGoal.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal).Take(5).ToList();
                    if (idle.Count > 0) sb.AppendLine("    idle food-work ticks by goal held (top 5): " + string.Join(", ", idle.Select(kv => kv.Key + " " + kv.Value)));
                    sb.AppendLine($"    crop-to-food cycle: first planted day {D(a.FirstPlantedDay)}, first harvest day {D(a.FirstHarvestDay)}, first crop food eaten day {D(a.FirstCropFoodEatenDay)}");
                    sb.AppendLine($"    invested, not yet eaten (food equivalent, never in C3/S3): standing crops {a.InvestedCropsStart} -> {a.InvestedCropsEnd}, unprocessed food stock {a.InvestedStockStart} -> {a.InvestedStockEnd}");
                }
                var deaths = m.Counts.Where(kv => kv.Key.StartsWith("deaths ", StringComparison.Ordinal)).ToList();
                if (deaths.Count > 0) sb.AppendLine("  deaths (main): " + string.Join(", ", deaths.Select(kv => kv.Key.Substring(7) + " " + kv.Value)));
            }
            if (rep.Seeds.Count > 1)
            {
                sb.AppendLine();
                sb.AppendLine("PASS by world over seeds: " + string.Join(", ", rep.Worlds.GroupBy(w => w.Label).Select(gq => gq.Key + " " + gq.Count(x => x.Pass) + "/" + gq.Count())));
            }
            return sb.ToString();
        }

        static string Join(SortedDictionary<string, long> d) => d.Count == 0 ? "none" : string.Join(", ", d.Select(kv => kv.Key + " " + kv.Value));
        static string D(double d) => d < 0 ? "never" : d.ToString("0.00", CultureInfo.InvariantCulture);

        static string Pick(Arm a, string prefix) => string.Join(", ", a.Counts.Where(kv => kv.Key.StartsWith(prefix, StringComparison.Ordinal)).Select(kv => kv.Key.Substring(prefix.Length) + " " + kv.Value).DefaultIfEmpty("none"));
    }
}
