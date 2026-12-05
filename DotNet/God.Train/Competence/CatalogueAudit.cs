using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using God.Train.Heuristic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TargetKind = God.Sim.Unified.TargetKind;
using BuildingDef = God.Sim.Unified.BuildingDef;

namespace God.Train.Competence
{
    /// <summary>
    /// D30 WP6: the six-column catalogue audit (<c>god-train row-status</c>; the E1 table is <c>--e1 1</c>). Every object, building and
    /// recipe row gets six cells, each yes / partial / no with its own evidence, never inferred from another column:
    /// <list type="number">
    /// <item><b>Defined</b>: a catalogue.json row and generated code (<see cref="Catalogue"/>).</item>
    /// <item><b>Mechanically functional</b>: a mechanical fixture run (the competence chains and station families, scripted through the
    /// controls, brain off) actually produced, placed or used it, read from <c>out/competence/competence*.json</c>; the fixture is named.</item>
    /// <item><b>Physically reachable</b>: a fixpoint over a shipped scenario as it is built (the settlement tier's worlds, nobody added,
    /// nothing injected): the buildings standing at tick 0, forage places, raw nodes and fresh water present, the designs and recipes some
    /// person knows, a legal node for each design (Sites.SiteStatus), level materials and recipe inputs reachable in turn. Reached only
    /// through the scenario's starting stock = partial.</item>
    /// <item><b>Supported by the planner</b>: the default heuristic (no options) can form the intention: CatalogueMeans lists the means
    /// (a producer row, a recipe, a design's place and labour rows) and the planner values it; the means is named.</item>
    /// <item><b>Autonomously demonstrated</b>: the individual tier's autonomous runs (one heuristic person, unaided) made or used it, per
    /// seed, K/N.</item>
    /// <item><b>Integrated into a functioning economy</b>: made or used in the main arm of a community or settlement run, K/N worlds.</item>
    /// </list>
    /// Usage: <c>god-train row-status [--in out/competence] [--out docs/unification/catalogue] [--worlds one,two,three] [--seed 900001]</c>.
    /// </summary>
    public static class CatalogueAudit
    {
        public const string Yes = "yes", Partial = "partial", No = "no", NotMeasured = "not measured";

        public sealed class Inputs
        {
            public List<string> Files = new List<string>();
            public List<(string fixture, Evidence ev)> Mech = new List<(string, Evidence)>();
            public SortedDictionary<long, List<(string chain, Evidence ev)>> Auto = new SortedDictionary<long, List<(string, Evidence)>>();
            public List<(string world, Evidence ev)> Integ = new List<(string, Evidence)>();
        }

        /// <summary>docs/unification/catalogue/catalogue.json, found by walking up from the working directory.</summary>
        public static JObject CatalogueJson() => JObject.Parse(File.ReadAllText(Path.Combine(RowStatus.FindRoot(), "docs/unification/catalogue/catalogue.json")));

        public static int Command(Dictionary<string, string> a, TextWriter o, TextWriter e)
        {
            string root = RowStatus.FindRoot();
            string cat = Path.Combine(root, "docs/unification/catalogue/catalogue.json");
            string outDir = a.TryGetValue("out", out var od) ? od : Path.Combine(root, "docs/unification/catalogue");
            string inDir = a.TryGetValue("in", out var id) ? id : Path.Combine(root, "out/competence");
            var worlds = (a.TryGetValue("worlds", out var wv) ? wv : "one,two,three").Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
            long seed = a.TryGetValue("seed", out var sv) ? long.Parse(sv, CultureInfo.InvariantCulture) : 900001;
            var doc = Build(JObject.Parse(File.ReadAllText(cat)), Load(inDir), worlds, seed);
            Directory.CreateDirectory(outDir);
            File.WriteAllText(Path.Combine(outDir, "ROW_STATUS.json"), doc.ToString(Formatting.Indented) + "\n");
            File.WriteAllText(Path.Combine(outDir, "ROW_STATUS.md"), Markdown(doc));
            o.WriteLine("row-status (D30 six-column audit): " + doc["counts"].ToString(Formatting.None));
            return 0;
        }

        // ------------------------------------------------------------------ evidence files

        /// <summary>Reads every <c>competence*.json</c> in <paramref name="dir"/> (sorted by name): individual-tier reports (one or a list of
        /// seeds; chains and station families) and community / settlement reports. Missing directory: nothing measured.</summary>
        public static Inputs Load(string dir)
        {
            var r = new Inputs();
            if (dir == null || !Directory.Exists(dir)) return r;
            foreach (var f in Directory.GetFiles(dir, "competence*.json").OrderBy(x => Path.GetFileName(x), StringComparer.Ordinal))
            {
                var tok = JToken.Parse(File.ReadAllText(f));
                string name = Path.GetFileName(f);
                bool used = false;
                foreach (var rep in tok is JArray arr ? arr.OfType<JObject>() : new[] { (JObject)tok })
                {
                    if (rep["Chains"] is JArray chains)
                    {
                        long sd = rep["Seed"]?.Value<long>() ?? 0;
                        foreach (JObject c in chains)
                        {
                            string ch = c["Chain"]?.ToString();
                            var m = Ev(c["Mechanical"]); if (m != null) { r.Mech.Add((ch + " seed " + sd, m)); used = true; }
                            var au = Ev(c["Autonomous"]);
                            if (au != null)
                            {
                                if (!r.Auto.TryGetValue(sd, out var l)) r.Auto[sd] = l = new List<(string, Evidence)>();
                                l.Add((ch, au)); used = true;
                            }
                        }
                    }
                    else if (rep["Worlds"] is JArray ws)
                    {
                        string tier = rep["Tier"]?.ToString();
                        foreach (JObject w in ws)
                        {
                            var m = Ev(w["Main"]); if (m == null) continue;
                            r.Integ.Add((tier + " " + w["Label"] + " seed " + w["Seed"] + " (" + w["Main"]["Days"] + " d)", m)); used = true;
                        }
                    }
                }
                if (used) r.Files.Add(name);
            }
            return r;
        }

        static Evidence Ev(JToken run)
        {
            if (!(run is JObject o) || o["Ran"]?.Value<bool>() != true || !(o["Evidence"] is JObject ev)) return null;
            return ev.ToObject<Evidence>();
        }

        // ------------------------------------------------------------------ the shipped worlds

        /// <summary>What a shipped scenario lets exist, from its tick-0 state without anything added: the reached wares (and how), building
        /// levels and recipes; <see cref="Stock"/> = the same fixpoint also seeded with the scenario's starting stock.</summary>
        public sealed class Reach
        {
            public string World;
            public readonly Dictionary<Ware, string> Ware = new Dictionary<Ware, string>();
            public readonly Dictionary<ushort, int> Level = new Dictionary<ushort, int>();
            public readonly Dictionary<ushort, string> BuildingHow = new Dictionary<ushort, string>();
            public readonly Dictionary<int, string> Recipe = new Dictionary<int, string>();
            public readonly Dictionary<ushort, string> BuildingBlock = new Dictionary<ushort, string>();
            public Reach Stock;
        }

        public sealed class World
        {
            public string Key, Scenario;
            public HashSet<Ware> Forage = new HashSet<Ware>(), Raw = new HashSet<Ware>(), StockWares = new HashSet<Ware>();
            public bool FreshWater;
            public Dictionary<ushort, int> Standing = new Dictionary<ushort, int>();
            public HashSet<ushort> KnownDesigns = new HashSet<ushort>();
            public HashSet<int> KnownRecipes = new HashSet<int>();
            public HashSet<ushort> LegalNode = new HashSet<ushort>();
            public int P3Mask; public bool LevelPlans, Reference;
        }

        public static World Survey(string key, long seed)
        {
            var w = CommunityWorld.BuildSettlement(key, seed, 1, false);
            var s = w.Sim.State; var u = s.Unification;
            var x = new World { Key = key, Scenario = w.Scenario };
            foreach (var f in u.ForagePlaces) x.Forage.Add((Ware)f.Ware);
            foreach (var n in u.RawNodes) x.Raw.Add((Ware)n.Ware);
            x.FreshWater = u.WaterPoints.Any(p => p.Fresh);
            foreach (var b in u.Buildings) x.Standing[b.Cat] = Math.Max(x.Standing.TryGetValue(b.Cat, out int l) ? l : 0, b.Level);
            foreach (var b in s.Population.Bins) foreach (var l in b.Lots) if (l.Count > 0) x.StockWares.Add(l.Ware);
            var factions = new SortedSet<int>();
            foreach (int id in w.People)
            {
                var p = s.Population.Find(id); if (p == null) continue;
                factions.Add((int)p.Faction);
                var br = u.PersonOf(id)?.Brain; if (br == null) continue;
                foreach (var d in Catalogue.Buildings) if (Knowledge.KnowsDesign(br, d.CatId)) x.KnownDesigns.Add(d.CatId);
                foreach (var r in Catalogue.Recipes) { int i = UnifiedLife.RecipeIndex(r); if (i >= 0 && Knowledge.Knows(br, KnowledgeKind.Recipe, i)) x.KnownRecipes.Add(r.Id); }
            }
            int nodes = s.Territory.Grid.Count;
            foreach (var d in Catalogue.Buildings)
            {
                if (x.Standing.ContainsKey(d.CatId)) { x.LegalNode.Add(d.CatId); continue; }
                bool ok = false;
                foreach (int f in factions) { for (int n = 0; n < nodes && !ok; n++) ok = Sites.SiteStatus(s, d.CatId, n, f) == MotorStatus.Accepted; if (ok) break; }
                if (ok) x.LegalNode.Add(d.CatId);
            }
            var heur = u.BrainRuntime.Policy as HeuristicPolicy;
            if (heur != null) { x.P3Mask = heur.P3Mask; x.LevelPlans = heur.LevelPlans; x.Reference = heur.Reference; }
            return x;
        }

        public static Reach Reachability(World x, CatalogueMeans means, bool withStock)
        {
            var r = new Reach { World = x.Key };
            foreach (var kv in x.Standing) { r.Level[kv.Key] = kv.Value; r.BuildingHow[kv.Key] = "stands at L" + kv.Value + " in world " + x.Key; }
            if (x.FreshWater) r.Ware[Ware.Water] = "fresh water point";
            if (withStock) foreach (var w in x.StockWares) if (!r.Ware.ContainsKey(w)) r.Ware[w] = "the scenario's starting stock";
            Ware OfCat(int cat) => Catalogue.Object((ushort)cat)?.Ware ?? Ware.None;
            bool Has(Ware w) => w == Ware.None || r.Ware.ContainsKey(w);
            bool Bld(int cat, int level = 1) => cat == 0 || r.Level.TryGetValue((ushort)cat, out int l) && l >= level;
            for (int round = 0; round < 40; round++)
            {
                bool any = false;
                foreach (var rc in Catalogue.Recipes)
                {
                    if (r.Recipe.ContainsKey(rc.Id)) continue;
                    if (!x.KnownRecipes.Contains(rc.Id) || !Bld(rc.Station, Math.Max(1, (int)rc.MinLevel)) || !rc.Inputs.All(q => Has(q.Ware))) continue;
                    r.Recipe[rc.Id] = CatId.Code(rc.Station) + (rc.MinLevel > 1 ? " L" + rc.MinLevel : "") + ", inputs reachable, known";
                    foreach (var q in rc.Outputs) if (!r.Ware.ContainsKey(q.Ware)) r.Ware[q.Ware] = (rc.Crop ? "crop " : "recipe ") + rc.Id + " at " + CatId.Code(rc.Station);
                    any = true;
                }
                foreach (var o in Catalogue.Objects)
                {
                    if (r.Ware.ContainsKey(o.Ware)) continue;
                    foreach (var p in means.Producers(o.Ware))
                    {
                        if (p.Recipe != null) continue; // recipes above
                        string how = null;
                        bool src = p.Row == null || p.Row.Source != SourceReq.Tool && p.Row.Source != SourceReq.Ware || p.Row.Source == SourceReq.Tool && Has(OfCat(p.Row.SourceArg)) || p.Row.Source == SourceReq.Ware && Has((Ware)p.Row.SourceArg);
                        if (!src || !Bld(p.NeedsBuilding) || p.Vessel != Ware.None && !Has(p.Vessel)) continue;
                        switch (p.Kind)
                        {
                            case TargetKind.ForagePlace: if (x.Forage.Contains(o.Ware)) how = "forage place"; break;
                            case TargetKind.RawNode: if (x.Raw.Contains(o.Ware) || x.Raw.Contains(OfCat(p.Cat))) how = "raw node" + (p.NeedsBuilding != 0 ? " by " + CatId.Code(p.NeedsBuilding) : ""); break;
                            case TargetKind.WaterPoint: if (x.FreshWater) how = "water point"; break;
                            case TargetKind.Building: case TargetKind.Site: if (Bld(p.Cat)) how = p.Effect + " at " + CatId.Code(p.Cat); break;
                            case TargetKind.Self: case TargetKind.None: case TargetKind.Node: case TargetKind.Facing: how = p.Effect + " (no target)"; break;
                            default: { var cw = OfCat(p.Cat); if (cw == Ware.None || Has(cw)) how = p.Effect + " on " + (cw == Ware.None ? p.Kind.ToString() : cw.ToString()); break; }
                        }
                        if (how != null) { r.Ware[o.Ware] = how; any = true; break; }
                    }
                }
                foreach (var d in Catalogue.Buildings)
                {
                    if (d.Levels.Count == 0) continue;
                    var dm = means.Design(d.CatId);
                    if (!r.Level.ContainsKey(d.CatId))
                    {
                        if (x.KnownDesigns.Contains(d.CatId) && dm?.PlaceRow != null && x.LegalNode.Contains(d.CatId) && d.Levels[0].Materials.All(q => Has(q.Ware)))
                        { r.Level[d.CatId] = 1; r.BuildingHow[d.CatId] = "known design, legal node, materials reachable (world " + x.Key + ")"; any = true; }
                    }
                    else
                    {
                        int top = r.Level[d.CatId];
                        if (top < d.Levels.Count && dm != null && top + 1 < dm.UpgradeRow.Length && dm.UpgradeRow[top + 1] != null && d.Levels[top].Materials.All(q => Has(q.Ware)))
                        { r.Level[d.CatId] = top + 1; any = true; }
                    }
                }
                if (!any) break;
            }
            foreach (var d in Catalogue.Buildings)
            {
                if (r.Level.ContainsKey(d.CatId)) continue;
                var why = new List<string>();
                if (d.Levels.Count == 0) why.Add("no levels");
                if (!x.KnownDesigns.Contains(d.CatId)) why.Add("no person knows the design");
                if (means.Design(d.CatId)?.PlaceRow == null) why.Add("no place row");
                if (!x.LegalNode.Contains(d.CatId)) why.Add("no legal node (" + d.Placement + ")");
                if (d.Levels.Count > 0) { var m = d.Levels[0].Materials.Where(q => !Has(q.Ware)).Select(q => q.Ware.ToString()).ToList(); if (m.Count > 0) why.Add("materials unreachable: " + string.Join(", ", m)); }
                r.BuildingBlock[d.CatId] = string.Join("; ", why);
            }
            return r;
        }

        // ------------------------------------------------------------------ the table

        sealed class Cell { public string V, E; public Cell(string v, string e) { V = v; E = e; } public JObject J() => new JObject { ["value"] = V, ["evidence"] = E }; }

        public static JObject Build(JObject cat, Inputs inp, List<string> worldKeys, long seed)
        {
            var means = new CatalogueMeans();
            var valued = RowStatus.Valued(means);
            var worlds = worldKeys.Select(k => Survey(k, seed)).ToList();
            var reach = worlds.Select(w => { var r = Reachability(w, means, false); r.Stock = Reachability(w, means, true); return r; }).ToList();
            var policy = worlds.Count > 0 ? worlds[0] : null;
            int nAuto = inp.Auto.Count, nInteg = inp.Integ.Count;
            var counts = new JObject();
            void Count(string kind, string col, string v) { var k = kind + "." + col + "." + v; counts[k] = (counts[k]?.Value<int>() ?? 0) + 1; }
            string[] Cols = { "defined", "mechanical", "reachable", "planner", "autonomous", "integrated" };

            // evidence helpers: a key is "W:<ware>", "B:<BLD-xxx>" (worked at or completed), "L:<BLD-xxx L2>" (upgrade completed), "R:<id>"
            bool Hit(Evidence e, string key, out string how)
            {
                how = null;
                string k = key.Substring(2);
                switch (key[0])
                {
                    case 'W':
                        bool m = e.Made.Contains(k), u = e.Used.Contains(k);
                        if (m || u) { how = m && u ? "made and used" : m ? "made" : "used"; return true; }
                        if (e.Stored.Contains(k)) { how = "stored only"; return false; }
                        return false;
                    case 'B':
                        bool wk = e.Buildings.Contains(k), cp = e.Completed.Contains(k);
                        if (wk || cp) { how = wk && cp ? "built and worked at" : cp ? "built" : "worked at"; return true; }
                        if (e.Placed.Contains(k)) { how = "placed, not completed"; return false; }
                        return false;
                    case 'L':
                        if (e.Completed.Contains(k)) { how = "upgrade completed"; return true; }
                        if (e.Placed.Contains(k)) { how = "upgrade placed, not completed"; return false; }
                        return false;
                    case 'R':
                        int id = int.Parse(k, CultureInfo.InvariantCulture);
                        if (e.Recipes.Contains(id)) { how = "completed"; return true; }
                        if (e.Planted.Contains(id)) { how = "planted, not harvested"; return false; }
                        return false;
                }
                return false;
            }
            Cell Mech(string key)
            {
                if (inp.Mech.Count == 0) return new Cell(NotMeasured, "no mechanical fixture results in out/competence");
                var hits = new List<string>(); string near = null;
                foreach (var (fx, ev) in inp.Mech) { if (Hit(ev, key, out var how)) hits.Add(fx + " (" + how + ")"); else if (how != null && near == null) near = fx + " (" + how + ")"; }
                if (hits.Count > 0) return new Cell(Yes, "fixture " + string.Join("; ", hits.Take(2)) + (hits.Count > 2 ? "; +" + (hits.Count - 2) + " more" : ""));
                if (near != null) return new Cell(Partial, "fixture " + near);
                return new Cell(No, "no fixture produced, placed or used it");
            }
            Cell Auto(string key)
            {
                if (nAuto == 0) return new Cell(NotMeasured, "no autonomous individual-tier results in out/competence");
                int k = 0; string first = null, near = null;
                foreach (var kv in inp.Auto)
                {
                    bool hit = false;
                    foreach (var (ch, ev) in kv.Value) { if (Hit(ev, key, out var how)) { hit = true; if (first == null) first = "chain " + ch + " seed " + kv.Key + " (" + how + ")"; break; } if (how != null && near == null) near = "chain " + ch + " seed " + kv.Key + " (" + how + ")"; }
                    if (hit) k++;
                }
                string kn = k + "/" + nAuto + " seeds";
                return k == nAuto ? new Cell(Yes, kn + "; e.g. " + first) : k > 0 ? new Cell(Partial, kn + "; e.g. " + first) : new Cell(No, kn + (near != null ? "; nearest: " + near : ""));
            }
            Cell Integ(string key)
            {
                if (nInteg == 0) return new Cell(NotMeasured, "no community or settlement results in out/competence");
                var hits = new List<string>(); string near = null;
                foreach (var (w, ev) in inp.Integ) { if (Hit(ev, key, out var how)) hits.Add(w + " (" + how + ")"); else if (how != null && near == null) near = w + " (" + how + ")"; }
                string kn = hits.Count + "/" + nInteg + " worlds";
                return hits.Count == nInteg ? new Cell(Yes, kn + "; e.g. " + hits[0]) : hits.Count > 0 ? new Cell(Partial, kn + "; e.g. " + hits[0]) : new Cell(No, kn + (near != null ? "; nearest: " + near : ""));
            }
            Cell ReachWare(Ware w)
            {
                if (reach.Count == 0) return new Cell(NotMeasured, "no shipped world surveyed");
                foreach (var r in reach) if (r.Ware.TryGetValue(w, out var how)) return new Cell(Yes, "world " + r.World + ": " + how);
                foreach (var r in reach) if (r.Stock.Ware.TryGetValue(w, out var how)) return new Cell(Partial, "world " + r.World + ": only from the scenario's starting stock (" + how + ")");
                var ps = means.Producers(w);
                return new Cell(No, ps.Count == 0 ? "no producer row" : "no producer satisfiable in " + string.Join(", ", reach.Select(r => r.World)) + " (" + string.Join("; ", ps.Take(3).Select(p => p.Recipe != null ? "recipe " + p.Recipe.Id + " at " + CatId.Code(p.Recipe.Station) : p.Effect + " " + p.Kind)) + ")");
            }
            Cell ReachBuilding(ushort id, int level)
            {
                if (reach.Count == 0) return new Cell(NotMeasured, "no shipped world surveyed");
                foreach (var r in reach) if (r.Level.TryGetValue(id, out int l) && l >= level) return new Cell(Yes, "world " + r.World + ": " + r.BuildingHow[id] + (level > 1 ? "; L" + level + " reachable" : "") + (l > 1 && level == 1 ? "; up to L" + l : ""));
                foreach (var r in reach) if (r.Stock.Level.TryGetValue(id, out int l) && l >= level) return new Cell(Partial, "world " + r.World + ": only from the scenario's starting stock");
                foreach (var r in reach) if (r.Level.TryGetValue(id, out int l)) return new Cell(No, "L" + l + " at most (world " + r.World + "): level " + level + " materials or upgrade row");
                return new Cell(No, string.Join(" | ", reach.Select(r => r.World + ": " + (r.BuildingBlock.TryGetValue(id, out var b) ? b : "?"))));
            }
            Cell ReachRecipe(RecipeDef rc)
            {
                if (reach.Count == 0) return new Cell(NotMeasured, "no shipped world surveyed");
                foreach (var r in reach) if (r.Recipe.TryGetValue(rc.Id, out var how)) return new Cell(Yes, "world " + r.World + ": " + how);
                foreach (var r in reach) if (r.Stock.Recipe.ContainsKey(rc.Id)) return new Cell(Partial, "world " + r.World + ": only from the scenario's starting stock");
                var r0 = reach[0]; var why = new List<string>();
                if (!worlds.Any(w => w.KnownRecipes.Contains(rc.Id))) why.Add("no person knows it");
                if (!reach.Any(r => r.Level.TryGetValue(rc.Station, out int l) && l >= Math.Max(1, (int)rc.MinLevel))) why.Add("station " + CatId.Code(rc.Station) + (rc.MinLevel > 1 ? " L" + rc.MinLevel : "") + " unreachable");
                var miss = rc.Inputs.Where(q => !reach.Any(r => r.Ware.ContainsKey(q.Ware))).Select(q => q.Ware.ToString()).ToList();
                if (miss.Count > 0) why.Add("inputs unreachable: " + string.Join(", ", miss));
                return new Cell(No, string.Join("; ", why));
            }
            Cell PlanWare(ObjectDef o)
            {
                bool obt = RowStatus.IsObtainable(means, o.Ware);
                bool val = valued.TryGetValue((int)o.Ware, out var vw);
                // D30 WP2 reference policy: a vessel is worth what it holds when filled at a known point (PurposeValue)
                if (!val && policy != null && policy.Reference && means.FillsOf(o.Ware).Count > 0) { val = true; vw = "vessel: worth what it holds when filled (reference policy, PurposeValue)"; }
                var ps = means.Producers(o.Ware);
                string by = ps.Count == 0 ? "" : "; obtained by " + string.Join(", ", ps.Select(p => p.Recipe != null ? (p.Recipe.Crop ? "Crop " : "Make ") + p.Recipe.Id : p.Effect.ToString()).Distinct().Take(4));
                // a crop's output: the design's plant and harvest rows (the Crop intention), not a producer row
                var crops = Catalogue.Buildings.Select(b => means.Design(b.CatId)).Where(dm => dm != null && dm.PlantRow != null && dm.HarvestRow != null && dm.Crop != null && dm.Crop.Outputs.Any(q => q.Ware == o.Ware)).ToList();
                if (!obt && crops.Count > 0) { obt = true; by += "; obtained by the Crop intention at " + string.Join(", ", crops.Select(dm => CatId.Code(dm.Design) + " (crop " + dm.Crop.Id + ")")); }
                var lv = means.LevelProducers(o.Ware);
                string arms = o.StrikeAttack > Catalogue.EmptyHandStrikeAttack ? " (a weapon is valued only by the social WP4 option, ArmsValue, off by default)" : o.Defence > 0 && !means.Worn.ContainsKey((int)o.Ware) ? " (its defence is not a value the planner reads)" : "";
                if (val && obt) return new Cell(Yes, vw + by);
                if (val && lv.Count > 0) return new Cell(policy != null && policy.LevelPlans ? Yes : Partial, vw + "; made only at a higher station level (recipe " + string.Join(", ", lv.Select(p => p.Recipe?.Id ?? 0)) + "): planned only with LevelPlans, " + (policy != null && policy.LevelPlans ? "on" : "off") + " by default");
                if (val) return new Cell(Partial, vw + "; no producer row the planner reads (held or endowed only)");
                if (obt) return new Cell(Partial, "obtainable" + by + ", but nothing in the planner values it" + arms);
                if (lv.Count > 0) return new Cell(No, "made only at a higher station level (recipe " + string.Join(", ", lv.Select(p => p.Recipe?.Id ?? 0)) + "; LevelPlans " + (policy != null && policy.LevelPlans ? "on" : "off") + " by default) and nothing in the planner values it" + arms);
                return new Cell(No, "no producer row the planner reads and no value" + arms);
            }
            Cell PlanBuilding(BuildingDef b)
            {
                var dm = means.Design(b.CatId);
                if (dm == null) return new Cell(No, "no design means in CatalogueMeans");
                var roles = new List<string>();
                if (dm.Collects != Ware.None) roles.Add("collection investment (" + dm.Collects + ")");
                if (dm.PlantRow != null) roles.Add("Crop intention (plant " + (dm.Crop?.Id.ToString() ?? "?") + ", tend, harvest)");
                if (b.Recipes.Count > 0) roles.Add("Make frame at its recipes (builds the station)");
                if (dm.Occupy.Count > 0) roles.Add("occupancy (" + string.Join(", ", dm.Occupy.Select(n => n.Channel).Distinct()) + ")");
                if (dm.Storage > 0) roles.Add("storage " + dm.Storage);
                if (dm.UpgradeRow.Any(x => x != null)) roles.Add("Upgrade frame");
                if (dm.PlaceRow != null && dm.LabourRow != null) return new Cell(Yes, "Build (place and labour rows)" + (roles.Count > 0 ? "; " + string.Join("; ", roles) : ""));
                if (roles.Count > 0) return new Cell(Partial, "used where it stands, never built by the planner (no place or labour row); " + string.Join("; ", roles));
                return new Cell(No, "no place or labour row and no use the planner reads");
            }
            Cell PlanLevel(BuildingDef b, int level)
            {
                var dm = means.Design(b.CatId);
                if (dm != null && level < dm.UpgradeRow.Length && dm.UpgradeRow[level] != null) return new Cell(Yes, "Upgrade frame: " + CatId.Code(b.CatId) + " upgrade row to L" + level);
                return new Cell(No, "no upgrade row to L" + level + " the planner reads");
            }
            Cell PlanRecipe(RecipeDef rc)
            {
                var dm = means.Design(rc.Station);
                if (rc.Crop)
                    return dm?.PlantRow != null && dm.HarvestRow != null ? new Cell(Yes, "Crop intention: " + CatId.Code(rc.Station) + " plant and harvest rows" + (dm.Crop != null && dm.Crop.Id != rc.Id ? " (the design's planned crop is " + dm.Crop.Id + ")" : ""))
                        : new Cell(No, "no plant or harvest row the planner reads at " + CatId.Code(rc.Station));
                var outs = rc.Outputs.Select(q => q.Ware).ToList();
                bool listed = outs.Any(w => means.Producers(w).Any(p => p.Recipe != null && p.Recipe.Id == rc.Id));
                bool level = outs.Any(w => means.LevelProducers(w).Any(p => p.Recipe != null && p.Recipe.Id == rc.Id));
                var v = outs.Where(w => valued.ContainsKey((int)w)).Select(w => w + ": " + valued[(int)w])
                    .Concat(outs.Where(w => !valued.ContainsKey((int)w) && policy != null && policy.Reference && means.FillsOf(w).Count > 0).Select(w => w + ": vessel, worth what it holds when filled (reference policy, PurposeValue)")).ToList();
                if (listed && v.Count > 0) return new Cell(Yes, "Make frame: recipe " + rc.Id + " listed as a producer; " + string.Join("; ", v));
                if (level && v.Count > 0) return policy != null && policy.LevelPlans ? new Cell(Yes, "Make frame (LevelPlans): " + string.Join("; ", v))
                    : new Cell(Partial, "a level " + rc.MinLevel + " recipe: planned only with LevelPlans (off by default); " + string.Join("; ", v));
                if (listed || level) return new Cell(Partial, "listed as a producer, but no output is valued by the planner");
                return new Cell(No, "not listed as a producer in CatalogueMeans");
            }

            // labels: aliases, retired rows, alternatives
            string RetiredLabel(JObject row, out string parent, out int level)
            {
                parent = null; level = 0;
                string reason = row["reason"]?.ToString() ?? "";
                var m = Regex.Match(reason, @"level (\d+) of (BLD-\d+)");
                if (row["status"]?.ToString() == "rejected" && m.Success) { level = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture); parent = m.Groups[2].Value; return "alias row: level " + level + " of " + parent + " (retired as a separate design)"; }
                m = Regex.Match(reason, @"alias of ((?:OBJ|BLD)-\d+)");
                if (row["status"]?.ToString() == "rejected" && m.Success) { parent = m.Groups[1].Value; return "alias row of " + parent + " (retired)"; }
                m = Regex.Match(reason, @"duplicate of ((?:OBJ|BLD)-\d+)");
                if (row["status"]?.ToString() == "rejected" && m.Success) { parent = m.Groups[1].Value; return "genuine duplicate of " + parent + " (retired)"; }
                return null;
            }

            var objects = new JArray(); var buildings = new JArray(); var recipes = new JArray();
            var outstanding = Cols.ToDictionary(c => c, c => new List<string>());
            JObject Row(string kind, string id, string name, string label, string status, Cell[] cells)
            {
                var j = new JObject { ["id"] = id, ["name"] = name, ["label"] = label, ["catalogue_status"] = status };
                for (int i = 0; i < Cols.Length; i++)
                {
                    j[Cols[i]] = cells[i].J();
                    Count(kind, Cols[i], cells[i].V);
                    if (cells[i].V != Yes && (cells[i].V != "n/a" || i == 0)) outstanding[Cols[i]].Add(id + " " + name + ": " + cells[i].V + ": " + cells[i].E);
                }
                return j;
            }
            Cell[] NA(string why) => Cols.Skip(1).Select(_ => new Cell("n/a", why)).ToArray();

            foreach (JObject row in cat["objects"])
            {
                string id = row["id"].ToString(), name = row["name"].ToString(), status = row["status"]?.ToString();
                var o = Catalogue.Object((ushort)row["catId"].Value<int>());
                string label = RetiredLabel(row, out var parent, out _);
                if (row["aliases"] is JArray al && al.Count > 0) label = (label != null ? label + "; " : "") + "alternative names of one row: " + string.Join(", ", al.Select(x => x.ToString()));
                Cell def = o != null ? new Cell(Yes, "catalogue row (" + status + ") and generated object " + o.Ware) : new Cell(No, status + ": " + row["reason"]);
                Cell[] rest;
                if (o == null) rest = NA(parent != null ? "retired: see " + parent : "not defined");
                else { string k = "W:" + o.Ware; rest = new[] { Mech(k), ReachWare(o.Ware), PlanWare(o), Auto(k), Integ(k) }; }
                if (o == null && parent != null) def = new Cell("n/a", "retired: " + label);
                objects.Add(Row("objects", id, name, label, status, new[] { def }.Concat(rest).ToArray()));
            }
            var byCode = new Dictionary<string, BuildingDef>();
            foreach (var b in Catalogue.Buildings) byCode[CatId.Code(b.CatId)] = b;
            foreach (JObject row in cat["buildings"])
            {
                string id = row["id"].ToString(), name = row["name"].ToString(), status = row["status"]?.ToString();
                var b = Catalogue.Building((ushort)row["catId"].Value<int>());
                string label = RetiredLabel(row, out var parent, out int level);
                Cell def; Cell[] rest;
                if (b != null)
                {
                    def = new Cell(Yes, "catalogue row (" + status + ") and generated design, " + b.Levels.Count + " levels, " + b.Recipes.Count + " recipes");
                    string k = "B:" + id;
                    rest = new[] { Mech(k), ReachBuilding(b.CatId, 1), PlanBuilding(b), Auto(k), Integ(k) };
                }
                else if (parent != null && level > 1 && byCode.TryGetValue(parent, out var pb) && pb.Levels.Count >= level)
                {
                    def = new Cell(Yes, "as level " + level + " of " + parent + " (generated)");
                    string k = "L:" + parent + " L" + level;
                    rest = new[] { Mech(k), ReachBuilding(pb.CatId, level), PlanLevel(pb, level), Auto(k), Integ(k) };
                }
                else if (parent != null) { def = new Cell("n/a", "retired: " + label); rest = NA("retired: see " + parent); }
                else { def = new Cell(No, status + ": " + row["reason"]); rest = NA("not defined"); }
                buildings.Add(Row("buildings", id, name, label, status, new[] { def }.Concat(rest).ToArray()));
            }
            // recipes: the catalogue rows (inside each building's def) and any generated recipe without one
            var catRecipes = new List<(string station, JObject r)>();
            foreach (JObject b in cat["buildings"]) if (b["def"] is JObject d && d["recipes"] is JArray rs) foreach (JObject r in rs) catRecipes.Add((b["id"].ToString(), r));
            var seen = new HashSet<int>();
            var gen = Catalogue.Recipes.ToDictionary(r => (int)r.Id, r => r);
            string Outs(RecipeDef r) => string.Join("+", r.Outputs.Select(q => q.Count + " " + q.Ware));
            foreach (var (station, r) in catRecipes.Concat(Catalogue.Recipes.Where(x => !catRecipes.Any(c => c.r["id"].Value<int>() == x.Id)).Select(x => (CatId.Code(x.Station), (JObject)null))))
            {
                int rid = r != null ? r["id"].Value<int>() : 0;
                RecipeDef rc = null;
                if (r == null) { rc = Catalogue.Recipes.First(x => CatId.Code(x.Station) == station && !seen.Contains(x.Id) && !catRecipes.Any(c => c.r["id"].Value<int>() == x.Id)); rid = rc.Id; }
                else gen.TryGetValue(rid, out rc);
                if (!seen.Add(rid)) continue;
                string name = r?["name"]?.ToString() ?? (rc != null ? Outs(rc) : "?");
                string label = null;
                if (rc != null)
                {
                    string OutSet(RecipeDef x) => string.Join("+", x.Outputs.Select(q => q.Ware.ToString()).OrderBy(n => n, StringComparer.Ordinal));
                    var alt = Catalogue.Recipes.Where(x => x.Id != rc.Id && x.Station == rc.Station && OutSet(x) == OutSet(rc)).Select(x => x.Id).ToList();
                    if (alt.Count > 0) label = "alternative recipe for the same output at the same station as " + string.Join(", ", alt) + " (inputs " + string.Join("+", rc.Inputs.Select(q => q.Count + " " + q.Ware)) + ")";
                    var elsewhere = Catalogue.Recipes.Where(x => x.Station != rc.Station && x.Outputs.Select(q => q.Ware).Intersect(rc.Outputs.Select(q => q.Ware)).Any()).Select(x => x.Id + " at " + CatId.Code(x.Station)).ToList();
                    if (elsewhere.Count > 0) label = (label != null ? label + "; " : "") + "same output at another station: " + string.Join(", ", elsewhere.Take(4));
                }
                Cell def = rc != null ? new Cell(Yes, (r != null ? "catalogue row" : "generated only (no catalogue.json recipe row)") + " at " + station + (rc.MinLevel > 1 ? " L" + rc.MinLevel : "") + (rc.Crop ? ", crop" : "") + ": " + string.Join("+", rc.Inputs.Select(q => q.Count + " " + q.Ware)) + " -> " + Outs(rc))
                    : new Cell(No, "catalogue row at " + station + " without generated code (station not defined)");
                if (r == null && rc != null) def = new Cell(Partial, def.E);
                Cell[] rest = rc == null ? NA("not defined") : new[] { Mech("R:" + rid), ReachRecipe(rc), PlanRecipe(rc), Auto("R:" + rid), Integ("R:" + rid) };
                recipes.Add(Row("recipes", rid.ToString(CultureInfo.InvariantCulture), name, label, r != null ? "catalogue" : "generated", new[] { def }.Concat(rest).ToArray()));
            }

            var outJ = new JObject();
            foreach (var c in Cols) outJ[c] = new JArray(outstanding[c]);
            return new JObject
            {
                ["label"] = "D30 WP6 six-column catalogue audit. Generated by `god-train row-status`; do not edit by hand. Each column has its own evidence source; no column is inferred from another.",
                ["catalogue_hash"] = Catalogue.CatalogueHash,
                ["evidence_files"] = new JArray(inp.Files),
                ["mechanical_fixtures"] = inp.Mech.Count,
                ["autonomous_seeds"] = new JArray(inp.Auto.Keys),
                ["integration_worlds"] = new JArray(inp.Integ.Select(x => x.world)),
                ["shipped_worlds"] = new JArray(worlds.Select(w => w.Key + " (" + w.Scenario + ", seed " + seed + "): " + w.Standing.Count + " designs standing, " + w.KnownDesigns.Count + " designs known, " + w.KnownRecipes.Count + " recipes known, "
                    + w.Forage.Count + " forage wares, " + w.Raw.Count + " raw-node wares, fresh water " + (w.FreshWater ? "yes" : "no") + ", " + w.LegalNode.Count + " designs with a legal node")),
                ["default_policy"] = policy == null ? null : "P3 mask 0x" + policy.P3Mask.ToString("x", CultureInfo.InvariantCulture) + ", LevelPlans " + (policy.LevelPlans ? "on" : "off") + ", reference " + (policy.Reference ? "on" : "off"),
                ["counts"] = counts,
                ["objects"] = objects, ["buildings"] = buildings, ["recipes"] = recipes,
                ["outstanding"] = outJ,
            };
        }

        // ------------------------------------------------------------------ Markdown

        static string C(JToken t) => (t == null || t.Type == JTokenType.Null ? "" : t.ToString()).Replace("|", "/").Replace("\n", " ");
        static string Cv(JToken cell) => cell is JObject o ? (o["value"] + ": " + C(o["evidence"])) : C(cell);

        public static string Markdown(JObject d)
        {
            var sb = new StringBuilder();
            string[] cols = { "defined", "mechanical", "reachable", "planner", "autonomous", "integrated" };
            sb.Append("# Catalogue row status: the six-column audit (D30 WP6)\n\n");
            sb.Append("Generated by `god-train row-status` from `catalogue.json`, the generated catalogue, the shipped scenarios and `out/competence/competence*.json`. Do not edit by hand. The E1 table (D17.1) is `god-train row-status --e1 1` (written to ROW_STATUS_E1.*).\n\n");
            sb.Append("- Catalogue hash `" + d["catalogue_hash"] + "`.\n");
            sb.Append("- Evidence files: " + string.Join(", ", ((JArray)d["evidence_files"]).Select(x => "`" + x + "`")) + (((JArray)d["evidence_files"]).Count == 0 ? "none (the run columns read \"not measured\")" : "") + ".\n");
            sb.Append("- Mechanical fixture runs: " + d["mechanical_fixtures"] + "; autonomous seeds: " + string.Join(", ", (JArray)d["autonomous_seeds"]) + "; integration worlds (main arms): " + ((JArray)d["integration_worlds"]).Count + ".\n");
            foreach (var w in (JArray)d["shipped_worlds"]) sb.Append("- Shipped world " + w + ".\n");
            sb.Append("- Default heuristic policy: " + C(d["default_policy"]) + ".\n\n");
            sb.Append("Each cell is yes / partial / no (or not measured, n/a) with its own evidence; no column is inferred from another.\n\n");
            sb.Append("- **Defined**: a catalogue.json row and generated code. A retired alias or duplicate row is n/a (its parent carries it); a retired level row is checked as that level of its parent.\n");
            sb.Append("- **Mechanical**: a mechanical fixture run (the competence chains and the station families: a scripted person through the twelve controls, brain off, stations and inputs set up) produced, placed or used it; the fixture is named. Partial: only stored, placed or planted.\n");
            sb.Append("- **Reachable**: a fixpoint over a shipped scenario as built (the settlement tier's worlds; nothing injected): the buildings standing at tick 0, its forage places, raw nodes and fresh water, the designs and recipes its people know, a legal node per design, level materials and recipe inputs reachable in turn. Partial: only through the scenario's starting stock.\n");
            sb.Append("- **Planner**: the default heuristic policy (no options) can form the intention: CatalogueMeans lists the means and the planner values it; the means is named. Structural, from the policy's own tables; whether it does is the next two columns.\n");
            sb.Append("- **Autonomous**: made or used (objects), worked at or completed (buildings), completed (recipes) by the one heuristic person of an individual-tier autonomous run (stations and the chain's raw inputs placed by the fixture; the person acts alone). K/N seeds; yes = every seed.\n");
            sb.Append("- **Integrated**: the same, by anyone, in the main arm of a community or settlement run (the heuristic as configured, nothing scripted). K/N worlds; yes = every world.\n\n");
            sb.Append("Labels: alternative names of one row (aliases), retired alias, level and duplicate rows (from the catalogue's own reasons), and alternative recipes (the same output at the same station). Catalogue agents A and B are resolving these on d30-cata / d30-catb; their results are not merged into this table.\n\n");
            sb.Append("## Counts\n\n| Kind | " + string.Join(" | ", cols) + " |\n|---|" + string.Concat(cols.Select(_ => "---|")) + "\n");
            var counts = (JObject)d["counts"];
            foreach (var kind in new[] { "objects", "buildings", "recipes" })
            {
                sb.Append("| " + kind + " | ");
                sb.Append(string.Join(" | ", cols.Select(c => string.Join(", ", new[] { Yes, Partial, No, NotMeasured, "n/a" }.Where(v => counts[kind + "." + c + "." + v] != null).Select(v => v + " " + counts[kind + "." + c + "." + v])))));
                sb.Append(" |\n");
            }
            void Table(string title, JArray rows)
            {
                sb.Append("\n## " + title + "\n\n| id | name | label | " + string.Join(" | ", cols) + " |\n|---|---|---|" + string.Concat(cols.Select(_ => "---|")) + "\n");
                foreach (JObject r in rows) sb.Append("| " + C(r["id"]) + " | " + C(r["name"]) + " | " + C(r["label"]) + " | " + string.Join(" | ", cols.Select(c => Cv(r[c]))) + " |\n");
            }
            Table("Objects", (JArray)d["objects"]);
            Table("Buildings", (JArray)d["buildings"]);
            Table("Recipes", (JArray)d["recipes"]);
            sb.Append("\n## Outstanding rows per column\n\nEvery row whose cell is not yes, with its precise blocker (the cell's evidence). Rows not defined (n/a in the later columns) are listed under defined only.\n");
            foreach (var c in cols)
            {
                var l = (JArray)d["outstanding"][c];
                sb.Append("\n### " + c + " (" + l.Count + ")\n\n");
                foreach (var x in l) sb.Append("- " + C(x) + "\n");
            }
            return sb.ToString();
        }
    }
}
