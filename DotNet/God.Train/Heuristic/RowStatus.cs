using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using Newtonsoft.Json.Linq;
using TargetKind = God.Sim.Unified.TargetKind;

namespace God.Train.Heuristic
{
    /// <summary>
    /// E1 (D17.1): the row-status table of the Core Design workbook. For every row of docs/unification/catalogue/catalogue.json (138
    /// objects, 65 buildings, 12 needs, 12 controls) it reports definition (in the generated catalogue), reachability (a fixpoint from
    /// forage, water, the founder endowment and labour-only buildings through building levels and recipes), mechanical function (every
    /// effect kind of its rows has a registered handler), usefulness (a need relief, a tool multiplier, a weapon or armour value, or an
    /// input of something useful), planner support (CatalogueMeans can obtain and value it) and autonomous demonstration, which is read
    /// <b>only</b> from heuristic runner counters (god-train heuristic JSON: made and used, collected, foraged, consumed, completed),
    /// never from definitions or fixture tests. Integration = demonstrated on at least <see cref="Broad"/> seeds and feeding another
    /// demonstrated row or an active need. Usage: <c>god-train row-status [--run heuristic.json] [--out docs/unification/catalogue]</c>.
    /// </summary>
    public static class RowStatus
    {
        public const int Broad = 15;
        /// <summary>The runner's default need mask (Hunger, Energy, Warmth, Pain, Thirst, Comfort).</summary>
        public const int RunnerMask = 0xFFF; // E1b (R102): all twelve needs

        public static int Command(Dictionary<string, string> a, TextWriter o, TextWriter e)
        {
            // D30 WP6: the six-column audit is the default; the E1 table stays behind --e1 1 (written to ROW_STATUS_E1.*, never over the audit)
            if (!(a.TryGetValue("e1", out var e1) && e1 != "0")) return God.Train.Competence.CatalogueAudit.Command(a, o, e);
            string root = FindRoot();
            string cat = Path.Combine(root, "docs/unification/catalogue/catalogue.json");
            string outDir = a.TryGetValue("out", out var od) ? od : Path.Combine(root, "docs/unification/catalogue");
            var runs = new List<JObject>();
            string runFile = a.TryGetValue("run", out var rf) ? rf : null;
            int mask = a.TryGetValue("needmask", out var mv) ? Convert.ToInt32(mv, 16) : RunnerMask;
            if (runFile != null) foreach (var r in (JArray)JObject.Parse(File.ReadAllText(runFile))["runs"]) runs.Add((JObject)r);
            var doc = Build(JObject.Parse(File.ReadAllText(cat)), runs, mask, runFile);
            File.WriteAllText(Path.Combine(outDir, "ROW_STATUS.json"), doc.ToString(Newtonsoft.Json.Formatting.Indented) + "\n");
            File.WriteAllText(Path.Combine(outDir, "ROW_STATUS.md"), Markdown(doc));
            o.WriteLine("row-status: " + doc["counts"].ToString(Newtonsoft.Json.Formatting.None));
            return 0;
        }

        internal static string FindRoot()
        {
            string dir = Directory.GetCurrentDirectory();
            while (dir != null) { if (File.Exists(Path.Combine(dir, "docs/unification/God_of_the_Island_Core_Design.xlsx"))) return dir; dir = Path.GetDirectoryName(dir); }
            throw new InvalidOperationException("repository root not found");
        }

        // ------------------------------------------------------------------ the analysis

        internal sealed class Reach
        {
            public readonly Dictionary<int, int> Ware = new Dictionary<int, int>();      // ware -> round
            public readonly Dictionary<int, int> Building = new Dictionary<int, int>();  // catId -> round of L1
            public readonly Dictionary<int, int> TopLevel = new Dictionary<int, int>();  // catId -> highest reachable level
            public readonly Dictionary<int, int> Recipe = new Dictionary<int, int>();    // recipe id -> round
        }

        internal static Reach Reachability(JObject cat)
        {
            var r = new Reach();
            void W(Ware w, int round) { if (w != Ware.None && !r.Ware.ContainsKey((int)w)) r.Ware[(int)w] = round; }
            // round 0: forage, water, the founder buildings and their endowment
            foreach (var o in Catalogue.Objects)
                foreach (var row in o.Interactions)
                    foreach (var ef in row.Effects)
                    {
                        if (ef.Kind == EffectKind.Forage) W((Ware)ef.A, 0);
                        if (ef.Kind == EffectKind.DrinkWash && row.TargetKind == TargetKind.WaterPoint) W(o.Ware, 0);
                    }
            foreach (JObject b in cat["buildings"])
            {
                var def = b["def"] as JObject;
                if (def == null || def["founder"]?.Value<bool>() != true) continue;
                r.Building[b["catId"].Value<int>()] = 0; r.TopLevel[b["catId"].Value<int>()] = 1;
                foreach (var en in (JArray)def["endowment"] ?? new JArray())
                {
                    string code = en.ToString().Split(' ')[0]; ObjectDef od = null;
                    foreach (var x in Catalogue.Objects) if (CatId.Code(x.CatId) == code) od = x;
                    if (od != null) W(od.Ware, 0);
                }
            }
            for (int round = 1; round < 20; round++)
            {
                bool any = false;
                var known = new HashSet<int>(r.Ware.Where(kv => kv.Value < round).Select(kv => kv.Key));
                foreach (var b in Catalogue.Buildings)
                {
                    if (b.Placement == PlacementRule.Settlement || b.Placement == PlacementRule.Road) continue;
                    bool place = b.Interactions.Any(x => x.TargetKind == TargetKind.Placement && x.Effects.Count > 0 && x.Effects[0].Kind == EffectKind.PlaceSite);
                    bool haveL1 = r.Building.TryGetValue(b.CatId, out int br) && br < round;
                    if (!r.Building.ContainsKey(b.CatId) && place && b.Levels.Count > 0 && b.Levels[0].Materials.All(q => known.Contains((int)q.Ware)))
                    { r.Building[b.CatId] = round; r.TopLevel[b.CatId] = 1; any = true; }
                    if (haveL1)
                    {
                        // what it collects (a collection row naming it), its next levels, its recipes
                        foreach (var o in Catalogue.Objects)
                            foreach (var row in o.Interactions)
                                if (row.Source == SourceReq.EmptyHand && row.Effects.Count > 0 && (row.Effects[0].Kind == EffectKind.CollectRaw || row.Effects[0].Kind == EffectKind.Herd) && row.Effects[0].C == b.CatId && !r.Ware.ContainsKey(row.Effects[0].A))
                                { W((Ware)row.Effects[0].A, round); any = true; }
                        int top = r.TopLevel[b.CatId];
                        if (top < b.Levels.Count && b.Levels[top].Materials.All(q => known.Contains((int)q.Ware)) && b.Interactions.Any(x => x.Effects.Count > 0 && x.Effects[0].Kind == EffectKind.PlaceSite && x.Effects[0].B == top + 1))
                        { r.TopLevel[b.CatId] = top + 1; any = true; }
                        foreach (var rc in b.Recipes)
                            if (!r.Recipe.ContainsKey(rc.Id) && rc.Inputs.All(q => known.Contains((int)q.Ware)))
                            { r.Recipe[rc.Id] = round; foreach (var q in rc.Outputs) W(q.Ware, round); any = true; }
                    }
                }
                if (!any) break;
            }
            return r;
        }

        private static string ChannelList(IEnumerable<int> chans) => string.Join(", ", chans.Distinct().OrderBy(c => c).Select(c => ((NeedChannel)c).ToString()));

        /// <summary>Direct benefits of an object: need channels it relieves, tool multipliers, a weapon or armour value.</summary>
        private static List<string> Benefits(ObjectDef o, List<int> channels)
        {
            var l = new List<string>();
            if (o.Nutrition > 0) { channels.Add((int)NeedChannel.Hunger); l.Add("food " + o.Nutrition); }
            foreach (var row in o.Interactions)
                foreach (var ef in row.Effects)
                {
                    switch (ef.Kind)
                    {
                        case EffectKind.NeedRelief: if (ef.A >= 0 && ef.A < NeedChannels.Count) channels.Add(ef.A); break;
                        case EffectKind.DrinkWash: if (ef.A < 2) channels.Add(ef.A == 0 ? (int)NeedChannel.Thirst : (int)NeedChannel.Hygiene); break; // D27: A 2, the fixture uses its own water
                        case EffectKind.Play: channels.Add((int)NeedChannel.Fun); break;
                        case EffectKind.Treat: channels.Add(ef.A >= 0 && ef.A < NeedChannels.Count ? ef.A : (int)NeedChannel.Pain); if (ef.C > 0 && !l.Contains("heals injury")) l.Add("heals injury"); break;
                        case EffectKind.Relieve: channels.Add(ef.A >= 0 && ef.A < NeedChannels.Count ? ef.A : (int)NeedChannel.Bladder); break;
                        case EffectKind.Equip: if (ef.A >= 0 && ef.A < NeedChannels.Count && ef.B > 0) { channels.Add(ef.A); l.Add("worn: " + (NeedChannel)ef.A + " rise -" + ef.B + " permille"); } break;
                        case EffectKind.Fill: if (row.Source == SourceReq.Tool && row.SourceArg == o.CatId && !l.Contains("vessel: holds " + ef.B + " water")) l.Add("vessel: holds " + ef.B + " water"); break; // P2-2
                        case EffectKind.Train: { string t = "trains " + (ef.A == 0 ? "strike" : "evasion"); if (!l.Contains(t)) l.Add(t); } break; // D27 batch C
                        case EffectKind.Deposit: if (row.TargetKind == TargetKind.Fixture && ef.A == (short)Ware.Water && !l.Contains("water container " + ef.B)) l.Add("water container " + ef.B); break; // P2-2: a basin
                    }
                }
            foreach (var m in o.ToolMultiplier)
                if (m.Permille < 1000)
                {
                    string t = "tool " + m.Effect + " x" + m.Permille / 1000.0; // P2-4: one line per effect, its targets listed
                    var targets = o.ToolMultiplier.Where(x => x.Effect == m.Effect && x.Permille == m.Permille && x.Target != 0).Select(x => x.Target.ToString()).ToList();
                    if (targets.Count > 0) t += " on " + string.Join("/", targets);
                    if (!l.Contains(t)) l.Add(t);
                }
            if (o.Uses > 0) l.Add("wears out after " + o.Uses + " uses");
            if (o.StrikeAttack > Catalogue.EmptyHandStrikeAttack) l.Add("weapon attack " + o.StrikeAttack);
            if (o.Defence > 0) l.Add("defence " + o.Defence);
            if (channels.Count > 0) l.Insert(0, "relieves " + ChannelList(channels));
            return l;
        }

        internal static bool IsObtainable(CatalogueMeans means, Ware w) => means.Producers(w).Count > 0 || means.ByNeed[(int)NeedChannel.Thirst].Any(n => n.Kind == TargetKind.WaterPoint && Catalogue.Object(n.Cat)?.Ware == w);

        /// <summary>Planner valuation: what gives a ware a value in the heuristic (GoodValue, needs, stack inputs and materials), by its means.</summary>
        internal static Dictionary<int, string> Valued(CatalogueMeans means)
        {
            // planner valuation: what CatalogueMeans can obtain and what gives it a value (GoodValue, needs, stack inputs and materials)
            var valued = new Dictionary<int, string>();
            foreach (var w in means.Foods) valued[(int)w] = "food (GoodValue, Relieve Hunger)";
            foreach (var kv in means.Furnishing) valued[kv.Key] = "furnishing (GoodValue by need pressure, Install frame)";
            foreach (var t in means.ToolRows) valued[(int)t.Tool] = "tool (GoodValue by own toolable uses)";
            foreach (var w in means.SelfUse.Keys) if (!valued.ContainsKey(w)) valued[w] = "self-use good (GoodValue by need pressure, Relieve)";
            foreach (var w in means.Worn.Keys) if (!valued.ContainsKey(w)) valued[w] = "worn good (GoodValue by need pressure, Equip)";
            for (int c = 0; c < NeedChannels.Count; c++) foreach (var nm in means.ByNeed[c]) if (nm.Source != Ware.None && !valued.ContainsKey((int)nm.Source)) valued[(int)nm.Source] = "need means (" + (NeedChannel)c + ")";
            for (int c = 0; c < NeedChannels.Count; c++) foreach (var nm in means.ByNeed[c]) { var no = nm.Kind == TargetKind.WaterPoint ? Catalogue.Object(nm.Cat) : null; if (no != null && !valued.ContainsKey((int)no.Ware)) valued[(int)no.Ware] = "need means (" + (NeedChannel)c + ", a water point)"; }
            foreach (var w in means.RawWares) if (!valued.ContainsKey((int)w)) valued[(int)w] = "raw ware (Collect intention, material value)";
            for (int it = 0; it < 6; it++)
            {
                foreach (var bd in Catalogue.Buildings)
                {
                    var d = means.Design(bd.CatId);
                    if (d == null || d.PlaceRow == null) continue;
                    foreach (var lv in bd.Levels) foreach (var q in lv.Materials) if (!valued.ContainsKey((int)q.Ware)) valued[(int)q.Ware] = "material (Build/Upgrade frame obtains it)";
                    foreach (var rc in bd.Recipes) if (rc.Outputs.Any(q => valued.ContainsKey((int)q.Ware))) foreach (var q in rc.Inputs) if (!valued.ContainsKey((int)q.Ware)) valued[(int)q.Ware] = "recipe input (Make frame obtains it)";
                }
            }
            return valued;
        }

        private static JObject Build(JObject cat, List<JObject> runs, int mask, string runFile)
        {
            var reach = Reachability(cat);
            var means = new CatalogueMeans();
            int seeds = runs.Count;
            // ---- per-seed autonomous counters ----
            long Get(JObject run, string dict, string key) => run[dict] is JObject d && d[key] != null ? d[key].Value<long>() : 0;
            int SeedsWhere(Func<JObject, bool> f) => runs.Count(f);
            bool Consumed(JObject run, Ware w) { if (!(run["ConsumedBy"] is JObject d)) return false; foreach (var p in d.Properties()) if (p.Name.StartsWith(w + " ") && !p.Name.EndsWith(" Spoiled") && p.Value.Value<long>() > 0) return true; return false; }

            // usefulness fixpoint over objects and buildings
            var useful = new Dictionary<int, string>(); // ware -> reason
            var activeUseful = new HashSet<int>();
            foreach (var o in Catalogue.Objects)
            {
                var ch = new List<int>(); var b = Benefits(o, ch);
                if (b.Count > 0) { useful[(int)o.Ware] = string.Join("; ", b); if (ch.Any(c => (mask & (1 << c)) != 0) || o.ToolMultiplier.Any(m => m.Permille < 1000) || o.StrikeAttack > 1 || o.Defence > 0 || o.Interactions.Any(x => x.Effects.Any(e => e.Kind == EffectKind.Train)) || Vessels.CapOf(InteractionBook.Default, o.Ware) > 0) activeUseful.Add((int)o.Ware); } // P2-2: a vessel carries water
            }
            var usefulBuilding = new Dictionary<int, string>();
            for (int it = 0; it < 6; it++)
            {
                foreach (var bd in Catalogue.Buildings)
                {
                    var why = new List<string>(); bool active = false;
                    var ch = new List<int>();
                    foreach (var row in bd.Interactions) if (row.Effects.Count > 0 && row.Effects[0].Kind == EffectKind.Occupy) foreach (var ef in row.Effects) if (ef.Kind == EffectKind.NeedRelief && ef.A >= 0 && ef.A < NeedChannels.Count) ch.Add(ef.A);
                    if (ch.Count > 0) { why.Add("occupy relieves " + ChannelList(ch)); if (ch.Any(c => (mask & (1 << c)) != 0)) active = true; }
                    if (bd.Levels.Count > 0 && bd.Levels[0].Storage > 0) { why.Add("storage " + bd.Levels[0].Storage); active = true; }
                    if (bd.Levels.Count > 0 && bd.Levels[0].SleepSpots > 0) why.Add(bd.Levels[0].SleepSpots + " sleeping places");
                    if (bd.Levels.Count > 0 && bd.Levels[0].CollectWare != Ware.None) { why.Add("collects " + bd.Levels[0].CollectWare); active = true; }
                    if (bd.Interactions.Any(x => x.Effects.Count > 0 && x.Effects[0].Kind == EffectKind.Fuel)) { why.Add("fuel warmth"); active = true; }
                    if ((bd.Capabilities & Capabilities.Water) != 0) { why.Add("fresh water point (Thirst)"); active = true; }
                    if (bd.Levels.Count > 0 && bd.Levels[0].Defence > 0) { why.Add("cover " + bd.Levels[0].Defence); active = true; } // D27 batch C
                    if (bd.Levels.Count > 0 && bd.Levels[0].Vantage > 0) { why.Add("vantage " + bd.Levels[0].Vantage); active = true; }
                    foreach (int a in bd.Interactions.SelectMany(x => x.Effects).Where(e => e.Kind == EffectKind.Train).Select(e => (int)e.A).Distinct().OrderBy(a => a))
                    { why.Add("trains " + (a == 0 ? "strike" : "evasion")); active = true; }
                    if ((bd.Capabilities & Capabilities.Field) != 0 && bd.Levels.Count > 0) why.Add("grows crops on " + bd.Levels[0].Plots + " plots over days"); // P2-3
                    var outs = bd.Recipes.SelectMany(rc => rc.Outputs).Where(q => useful.ContainsKey((int)q.Ware)).Select(q => q.Ware.ToString()).Distinct().ToList();
                    if (outs.Count > 0) { why.Add("makes " + string.Join(", ", outs)); if (bd.Recipes.SelectMany(rc => rc.Outputs).Any(q => activeUseful.Contains((int)q.Ware))) active = true; }
                    if (why.Count > 0) { usefulBuilding[bd.CatId] = string.Join("; ", why); }
                    if (active) foreach (var lv in bd.Levels) foreach (var q in lv.Materials) if (!useful.ContainsKey((int)q.Ware)) useful[(int)q.Ware] = "material of " + CatId.Code(bd.CatId);
                    if (active) foreach (var lv in bd.Levels) foreach (var q in lv.Materials) activeUseful.Add((int)q.Ware);
                    // P2-1 / QW-A: the ware a fuel row burns (log, coal) is useful as that building's fuel
                    foreach (var row in bd.Interactions)
                        if (row.Effects.Count > 0 && row.Effects[0].Kind == EffectKind.Fuel && row.Source == SourceReq.Ware && row.SourceArg > 0)
                        { if (!useful.ContainsKey(row.SourceArg)) useful[row.SourceArg] = "fuel of " + CatId.Code(bd.CatId); activeUseful.Add(row.SourceArg); }
                }
                foreach (var bd in Catalogue.Buildings)
                    foreach (var rc in bd.Recipes)
                    {
                        var u = rc.Outputs.FirstOrDefault(q => useful.ContainsKey((int)q.Ware));
                        if (u.Ware == Ware.None) continue;
                        bool act = rc.Outputs.Any(q => activeUseful.Contains((int)q.Ware));
                        foreach (var q in rc.Inputs) { if (!useful.ContainsKey((int)q.Ware)) useful[(int)q.Ware] = "input of " + u.Ware; if (act) activeUseful.Add((int)q.Ware); }
                    }
            }
            var valued = Valued(means);
            bool Obtainable(Ware w) => IsObtainable(means, w);

            var objects = new JArray(); var buildings = new JArray(); var needs = new JArray(); var controls = new JArray();
            var counts = new JObject();
            void Count(string kind, string col, bool v) { var k = kind + "." + col; counts[k] = (counts[k]?.Value<int>() ?? 0) + (v ? 1 : 0); }

            var autoBroadWares = new HashSet<int>();
            var autoSeedsOf = new Dictionary<int, int>();
            // first pass: autonomous seeds per defined object
            foreach (var o in Catalogue.Objects)
            {
                var w = o.Ware; string wn = w.ToString(); int s;
                if (means.RawWares.Contains(w)) s = SeedsWhere(r => Get(r, "Collected", wn) > 0 && (Get(r, "Deposited", wn) > 0 || Consumed(r, w)));
                else if (means.Made.Contains(w)) s = SeedsWhere(r => Get(r, "Made", wn) > 0 && Get(r, "Used", wn) > 0);
                else if (means.Producers(w).Any(p => p.Effect == EffectKind.Forage)) s = SeedsWhere(r => Get(r, "Foraged", wn) > 0 && Consumed(r, w));
                else if (w == Ware.Water) s = SeedsWhere(r => r["Drinks"]?.Value<long>() > 0);
                else if (reach.Ware.TryGetValue((int)w, out int r00) && r00 == 0 && means.Furnishing.ContainsKey((int)w)) s = SeedsWhere(r => Get(r, "UsedHow", wn + " occupied") > 0); // an endowment furnishing: occupied
                else s = SeedsWhere(r => Consumed(r, w));
                autoSeedsOf[(int)w] = s;
                if (seeds > 0 && s >= Broad) autoBroadWares.Add((int)w);
            }
            foreach (JObject row in cat["objects"])
            {
                ushort id = (ushort)row["catId"].Value<int>();
                var o = Catalogue.Object(id);
                var j = new JObject { ["id"] = row["id"], ["name"] = row["name"], ["stage"] = row["stage"], ["catalogue_status"] = row["status"] };
                bool defined = o != null;
                j["definition"] = defined ? "yes (" + o.Ware + ")" : "no: " + row["reason"];
                bool reachable = defined && reach.Ware.ContainsKey((int)o.Ware);
                j["reachability"] = !defined ? "n/a" : reachable ? "round " + reach.Ware[(int)o.Ware] : "unreachable";
                bool mech = false; string mechWhy = "n/a";
                if (defined)
                {
                    var kinds = o.Interactions.SelectMany(x => x.Effects).Select(x => x.Kind).Distinct().ToList();
                    var missing = kinds.Where(k => !EffectRegistry.Table.IsRegistered(k)).ToList();
                    bool input = Catalogue.Buildings.Any(b => b.Recipes.Any(rc => rc.Inputs.Any(q => q.Ware == o.Ware)) || b.Levels.Any(l => l.Materials.Any(q => q.Ware == o.Ware)));
                    // P2-4: a tool's rows may be the generated Source Tool rows on the stations and objects its multiplier targets
                    var toolKinds = o.ToolMultiplier.Count == 0 ? new List<EffectKind>() : Catalogue.Objects.SelectMany(x => x.Interactions).Concat(Catalogue.Buildings.SelectMany(x => x.Interactions))
                        .Where(x => x.Source == SourceReq.Tool && x.SourceArg == id).SelectMany(x => x.Effects).Select(x => x.Kind).Distinct().Where(k => !kinds.Contains(k)).ToList();
                    if (missing.Count > 0) mechWhy = "missing handler: " + string.Join(", ", missing);
                    else if (kinds.Count > 0 || toolKinds.Count > 0) { mech = true; mechWhy = (kinds.Count > 0 ? "rows: " + string.Join(", ", kinds) : "") + (kinds.Count > 0 && toolKinds.Count > 0 ? "; " : "") + (toolKinds.Count > 0 ? "tool rows: " + string.Join(", ", toolKinds) : ""); }
                    else if (input) { mech = true; mechWhy = "input or material only"; }
                    else mechWhy = "no interaction and no consumer";
                }
                j["mechanical"] = mechWhy;
                bool use = defined && useful.ContainsKey((int)o.Ware);
                bool act = defined && activeUseful.Contains((int)o.Ware);
                j["usefulness"] = !defined ? "n/a" : !use ? "none" : useful[(int)o.Ware] + (act ? "" : " (only needs masked in runs)");
                bool plan = defined && valued.ContainsKey((int)o.Ware) && (Obtainable(o.Ware) || reach.Ware.TryGetValue((int)o.Ware, out int r0) && r0 == 0);
                j["planner"] = !defined ? "n/a" : plan ? valued[(int)o.Ware] : !Obtainable(o.Ware) ? "no producer row the planner reads" : "not valued by the planner";
                int sd = defined && autoSeedsOf.TryGetValue((int)o.Ware, out int sv) ? sv : 0;
                j["autonomous_seeds"] = seeds == 0 ? null : (JToken)sd;
                j["autonomous"] = seeds == 0 ? "not measured" : !defined ? "no" : sd >= Broad ? "yes " + sd + "/" + seeds : sd > 0 ? "partial " + sd + "/" + seeds : "no 0/" + seeds;
                bool feeds = defined && (act && (o.Nutrition > 0 || o.ToolMultiplier.Count > 0 || means.Furnishing.ContainsKey((int)o.Ware) || means.SelfUse.ContainsKey((int)o.Ware) || means.Worn.ContainsKey((int)o.Ware) || o.Ware == Ware.Water)
                    || Catalogue.Buildings.Any(b => b.Recipes.Any(rc => rc.Inputs.Any(q => q.Ware == o.Ware) && rc.Outputs.Any(q => autoBroadWares.Contains((int)q.Ware))) || b.Levels.Any(l => l.Materials.Any(q => q.Ware == o.Ware))));
                bool integ = defined && seeds > 0 && sd >= Broad && feeds;
                j["integration"] = seeds == 0 ? "not measured" : integ ? "yes" : "no";
                Count("objects", "definition", defined); Count("objects", "reachable", reachable); Count("objects", "mechanical", mech); Count("objects", "useful", use); Count("objects", "useful_active_needs", act);
                Count("objects", "planner", plan); Count("objects", "autonomous_any", sd > 0); Count("objects", "autonomous_broad", sd >= Broad && seeds > 0); Count("objects", "integration", integ);
                objects.Add(j);
            }
            foreach (JObject row in cat["buildings"])
            {
                ushort id = (ushort)row["catId"].Value<int>();
                var b = Catalogue.Building(id);
                var j = new JObject { ["id"] = row["id"], ["name"] = row["name"], ["stage"] = row["stage"], ["catalogue_status"] = row["status"] };
                bool defined = b != null;
                j["definition"] = defined ? "yes (" + b.Levels.Count + " levels, " + b.Recipes.Count + " recipes)" : "no: " + row["reason"];
                bool reachable = defined && reach.Building.ContainsKey(id);
                j["reachability"] = !defined ? "n/a" : reachable ? "L1 round " + reach.Building[id] + ", up to L" + reach.TopLevel[id] + " of " + b.Levels.Count : "unreachable (" + string.Join(", ", b.Levels.Count > 0 ? b.Levels[0].Materials.Where(q => !reach.Ware.ContainsKey((int)q.Ware)).Select(q => q.Ware.ToString()) : new string[0]) + ")";
                bool mech = false; string mw = "n/a";
                if (defined)
                {
                    var missing = b.Interactions.SelectMany(x => x.Effects).Select(x => x.Kind).Distinct().Where(k => !EffectRegistry.Table.IsRegistered(k)).ToList();
                    bool founder = reach.Building.TryGetValue(id, out int br) && br == 0;
                    bool place = b.Interactions.Any(x => x.TargetKind == TargetKind.Placement && x.Effects.Count > 0 && x.Effects[0].Kind == EffectKind.PlaceSite);
                    mech = missing.Count == 0 && (place || founder);
                    mw = missing.Count > 0 ? "missing handler: " + string.Join(", ", missing) : place ? "placed, built and used by rows (" + b.Interactions.Count + ")" : founder ? "founder building (" + b.Interactions.Count + " rows)" : "no placement row";
                }
                j["mechanical"] = mw;
                bool use = defined && usefulBuilding.ContainsKey(id);
                j["usefulness"] = !defined ? "n/a" : use ? usefulBuilding[id] : "none";
                var dm = means.Design(id);
                bool plan = defined && dm != null && (dm.PlaceRow != null && dm.LabourRow != null || reach.Building.TryGetValue(id, out int b0) && b0 == 0);
                j["planner"] = !defined ? "n/a" : plan && reach.Building.TryGetValue(id, out int fz) && fz == 0 ? "founder building (occupied, stores, its recipes planned)" : plan ? (dm.Collects != Ware.None ? "Build (collection investment)" : (b.Capabilities & Capabilities.Field) != 0 ? "Build only: Plant, Tend and Harvest are not planned (P2-3 gap)" : b.Recipes.Count > 0 ? "Make frame builds the station" : dm.Occupy.Count > 0 ? "House/Build (occupancy)" : "Build") : "no place or labour row";
                string code = row["id"].ToString();
                int sd = seeds == 0 ? 0 : reach.Building.TryGetValue(id, out int f0) && f0 == 0 ? seeds : SeedsWhere(r => r["CompletedByDesign"] is JObject d && d[code] != null && d[code].Value<long>() > 0);
                j["autonomous_seeds"] = seeds == 0 ? null : (JToken)sd;
                j["autonomous"] = seeds == 0 ? "not measured" : !defined ? "no" : sd >= Broad ? "yes " + sd + "/" + seeds + " (completed)" : sd > 0 ? "partial " + sd + "/" + seeds : "no 0/" + seeds;
                int ups = seeds == 0 || !defined ? 0 : SeedsWhere(r => r["Upgrades"] is JObject d && d.Properties().Any(p => p.Name.StartsWith(code + " ")));
                if (defined && b.Levels.Count > 1) j["upgrade_seeds"] = seeds == 0 ? null : (JToken)ups;
                bool integ = defined && seeds > 0 && sd >= Broad && use;
                j["integration"] = seeds == 0 ? "not measured" : integ ? "yes" : "no";
                Count("buildings", "definition", defined); Count("buildings", "reachable", reachable); Count("buildings", "mechanical", mech); Count("buildings", "useful", use);
                Count("buildings", "planner", plan); Count("buildings", "autonomous_any", sd > 0); Count("buildings", "autonomous_broad", sd >= Broad && seeds > 0); Count("buildings", "integration", integ);
                buildings.Add(j);
            }
            foreach (JObject row in cat["needs"])
            {
                int ch = row["channel"].Value<int>();
                var chName = ((NeedChannel)ch).ToString();
                int rows = means.ByNeed[ch].Count(n => n.Kind != TargetKind.None);
                bool active = (mask & (1 << ch)) != 0;
                int sd = SeedsWhere(r => Get(r, "Relieved", chName) > 0 || ch == (int)NeedChannel.Energy && r["Sleeps"]?.Value<long>() > 0 || ch == (int)NeedChannel.Thirst && r["Drinks"]?.Value<long>() > 0);
                var j = new JObject { ["id"] = row["id"], ["name"] = row["name"], ["channel"] = chName, ["definition"] = "channel " + ch, ["active_in_runs"] = active,
                    ["means_rows_planner"] = rows + (ch == (int)NeedChannel.Energy ? " + SLEEP" : ""), ["autonomous_seeds"] = seeds == 0 ? null : (JToken)sd,
                    ["autonomous"] = seeds == 0 ? "not measured" : !active ? "masked in runs (need mask 0x" + mask.ToString("x3") + ")" : sd >= Broad ? "yes " + sd + "/" + seeds : "partial " + sd + "/" + seeds };
                Count("needs", "definition", true); Count("needs", "active_in_runs", active); Count("needs", "planner", rows > 0 || ch == (int)NeedChannel.Energy); Count("needs", "autonomous_broad", seeds > 0 && active && sd >= Broad);
                needs.Add(j);
            }
            foreach (JObject row in cat["controls"])
            {
                var prim = (Prim)row["prim"].Value<int>();
                int sd = SeedsWhere(r => Get(r, "Applied", prim.ToString()) > 0);
                var j = new JObject { ["id"] = row["id"], ["name"] = row["name"], ["prim"] = prim.ToString(), ["definition"] = "Prim " + (int)prim, ["autonomous_seeds"] = seeds == 0 ? null : (JToken)sd,
                    ["autonomous"] = seeds == 0 ? "not measured" : sd >= Broad ? "yes " + sd + "/" + seeds : "partial " + sd + "/" + seeds };
                Count("controls", "definition", true); Count("controls", "autonomous_broad", seeds > 0 && sd >= Broad);
                controls.Add(j);
            }
            return new JObject
            {
                ["label"] = "E1 row status (D17.1). Generated by `god-train row-status`; do not edit by hand. Autonomous columns come only from heuristic runner counters (made and used, collected and stored, foraged and eaten, completed) on the run named below; definitions and fixture tests never count.",
                ["catalogue_hash"] = Catalogue.CatalogueHash,
                ["run"] = runFile != null ? Path.GetFileName(runFile) : null,
                ["seeds"] = seeds,
                ["broad_bar"] = Broad,
                ["need_mask"] = "0x" + mask.ToString("x3"),
                ["counts"] = counts,
                ["objects"] = objects, ["buildings"] = buildings, ["needs"] = needs, ["controls"] = controls,
            };
        }

        // ------------------------------------------------------------------ Markdown

        private static string Cell(JToken t) => (t == null || t.Type == JTokenType.Null ? "" : t.ToString()).Replace("|", "/").Replace("\n", " ");

        private static string Markdown(JObject d)
        {
            var sb = new StringBuilder();
            sb.Append("# E1 row status (D17.1)\n\n");
            sb.Append("Generated by `god-train row-status --run <heuristic.json>` from `catalogue.json`, the generated catalogue and the run's counters. Do not edit by hand.\n\n");
            sb.Append("- Catalogue hash `" + d["catalogue_hash"] + "`; run `" + Cell(d["run"]) + "` (" + d["seeds"] + " seeds); broad bar " + d["broad_bar"] + " seeds; runner need mask " + d["need_mask"] + ".\n");
            sb.Append("- **Definition**: the row has a generated definition. **Reachability**: a fixpoint from forage, water, the founder hall and its endowment through building levels and recipes (round = dependency order). ");
            sb.Append("**Mechanical**: every effect kind of its rows has a registered handler (or it is an input or material). **Usefulness**: a need relief, tool, weapon or armour value, or an input of something useful (\"masked\" = only needs the runs leave off). ");
            sb.Append("**Planner**: CatalogueMeans can obtain it and something values it. **Autonomous**: heuristic NPCs made and used it (made goods), collected and stored it (raw), foraged and consumed it (forage), or completed it (buildings) in the run, per seed; never from fixture tests. ");
            sb.Append("**Integration**: autonomous on the broad bar and feeding an active need, a tool use, or another demonstrated row.\n\n");
            sb.Append("## Counts\n\n| Column | Count |\n|---|---|\n");
            foreach (var p in ((JObject)d["counts"]).Properties()) sb.Append("| " + p.Name + " | " + p.Value + " |\n");
            void Table(string title, JArray rows, string[] cols)
            {
                sb.Append("\n## " + title + "\n\n| " + string.Join(" | ", cols) + " |\n|" + string.Concat(cols.Select(_ => "---|")) + "\n");
                foreach (JObject r in rows) sb.Append("| " + string.Join(" | ", cols.Select(c => Cell(r[c]))) + " |\n");
            }
            Table("Objects", (JArray)d["objects"], new[] { "id", "name", "stage", "definition", "reachability", "mechanical", "usefulness", "planner", "autonomous", "integration" });
            Table("Buildings", (JArray)d["buildings"], new[] { "id", "name", "stage", "definition", "reachability", "mechanical", "usefulness", "planner", "autonomous", "upgrade_seeds", "integration" });
            Table("Needs", (JArray)d["needs"], new[] { "id", "name", "channel", "active_in_runs", "means_rows_planner", "autonomous" });
            Table("Controls", (JArray)d["controls"], new[] { "id", "name", "prim", "autonomous" });
            return sb.ToString();
        }
    }
}
