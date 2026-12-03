using System;
using System.Collections.Generic;
using System.Linq;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using God.Train.Heuristic;

namespace God.Train.Scenario
{
    /// <summary>D27 WP3: the developed-economy report fields (<c>full:1</c>, <c>stock:N</c>).</summary>
    public sealed partial class ScenarioReport
    {
        /// <summary>D27 WP3: the buildings <see cref="ScenarioBuilder.PlaceRemaining"/> placed (faction, design, node, building id).</summary>
        public List<(int faction, ushort cat, int node, int id)> ExtraBuildings = new List<(int, ushort, int, int)>();
        /// <summary>D27 WP3: every active design (placement Settlement and Road aside) a developed faction does not hold, with the reason
        /// (geography or the refusing site rule); nothing is relaxed.</summary>
        public List<(int faction, ushort cat, string reason)> ExtraMissing = new List<(int, ushort, string)>();
        /// <summary>D27 WP3: extras raised to a higher level for their upgrade recipes (faction, design, building id, level), and refusals.</summary>
        public List<(int faction, ushort cat, int id, int level)> Upgrades = new List<(int, ushort, int, int)>();
        public List<(int faction, ushort cat, string reason)> UpgradeMissing = new List<(int, ushort, string)>();
        /// <summary>D27 WP3 (<c>stock:N</c>): the start inputs put in the halls' storage (ProduceReason.Founder, no owner).</summary>
        public List<(int faction, int settlement, int building, Ware ware, int units)> StartInputs = new List<(int, int, int, Ware, int)>();
        /// <summary>D27 WP3: adult founders who know every design their faction holds and every recipe of its stations (-1: not checked).</summary>
        public int KnowAll = -1, KnowChecked;

        /// <summary>The designs the faction holds (distinct, catalogue order).</summary>
        public List<ushort> DesignsHeld(int f) => Settlements.Where(x => x.Faction == f).SelectMany(x => x.Buildings).Select(b => b.cat).Distinct().OrderBy(c => c).ToList();

        /// <summary>One recipe's access for a faction: reachable, or blocked with the missing inputs (or the level it needs).</summary>
        public sealed class RecipeAccess { public ushort Recipe, Station; public bool Reachable; public int Round; public List<string> Missing = new List<string>(); }

        /// <summary>
        /// D27 WP3 chain access (adapted from RowStatus.Reachability, per faction, over what is placed): start from forage, natural water,
        /// the wares its placed collectors and deposit buildings extract and its start inputs; iterate the recipes of its placed stations
        /// (a recipe with MinLevel above the station's placed level stays blocked) to a fixpoint.
        /// </summary>
        public List<RecipeAccess> ChainAccess(GodState s, int f)
        {
            var known = NatureWares();
            var level = new SortedDictionary<ushort, int>();
            foreach (var x in Settlements.Where(q => q.Faction == f))
                foreach (var b in x.Buildings)
                {
                    int lv = Buildings.ById(s.Unification, b.id)?.Level ?? 1;
                    level[b.cat] = level.TryGetValue(b.cat, out int have) ? Math.Max(have, lv) : lv;
                }
            foreach (var cat in level.Keys) foreach (var w in Extracts(cat)) known.Add(w);
            foreach (var si in StartInputs) if (si.faction == f) known.Add(si.ware);
            var res = new List<RecipeAccess>();
            var stations = level.Keys.Select(c => Catalogue.Building(c)).Where(d => d != null && d.Recipes.Count > 0).ToList();
            foreach (var d in stations) foreach (var rc in d.Recipes) res.Add(new RecipeAccess { Recipe = rc.Id, Station = d.CatId });
            var byId = new Dictionary<(ushort, ushort), RecipeDef>();
            foreach (var d in stations) foreach (var rc in d.Recipes) byId[(d.CatId, rc.Id)] = rc;
            for (int round = 1; round < 40; round++)
            {
                bool any = false;
                var k = new HashSet<Ware>(known);
                foreach (var ra in res)
                {
                    if (ra.Reachable) continue;
                    var rc = byId[(ra.Station, ra.Recipe)];
                    if (Math.Max(1, (int)rc.MinLevel) > level[ra.Station]) continue;
                    if (!rc.Inputs.All(q => k.Contains(q.Ware))) continue;
                    ra.Reachable = true; ra.Round = round; any = true;
                    foreach (var q in rc.Outputs) known.Add(q.Ware);
                }
                if (!any) break;
            }
            foreach (var ra in res)
            {
                if (ra.Reachable) continue;
                var rc = byId[(ra.Station, ra.Recipe)];
                if (Math.Max(1, (int)rc.MinLevel) > level[ra.Station]) ra.Missing.Add("level " + rc.MinLevel);
                foreach (var q in rc.Inputs) if (!known.Contains(q.Ware)) ra.Missing.Add(q.Ware.ToString());
            }
            return res;
        }

        /// <summary>Forage and natural water (round 0 of RowStatus.Reachability): open to anyone, no building needed.</summary>
        public static HashSet<Ware> NatureWares()
        {
            var known = new HashSet<Ware>();
            foreach (var o in Catalogue.Objects)
                foreach (var row in o.Interactions)
                    foreach (var ef in row.Effects)
                    {
                        if (ef.Kind == EffectKind.Forage) known.Add((Ware)ef.A);
                        if (ef.Kind == EffectKind.DrinkWash && row.TargetKind == God.Sim.Unified.TargetKind.WaterPoint) known.Add(o.Ware);
                    }
            known.Remove(Ware.None);
            return known;
        }

        /// <summary>The wares a placed design extracts: its level-1 collect ware, its deposit ware, and the collection rows naming it.</summary>
        public static List<Ware> Extracts(ushort cat)
        {
            var l = new List<Ware>();
            var d = Catalogue.Building(cat);
            if (d == null) return l;
            if (d.Levels.Count > 0 && d.Levels[0].CollectWare != Ware.None) l.Add(d.Levels[0].CollectWare);
            if (d.Deposit != null) l.Add(d.Deposit.Ware);
            foreach (var o in Catalogue.Objects)
                foreach (var row in o.Interactions)
                    if (row.Effects.Count > 0 && (row.Effects[0].Kind == EffectKind.CollectRaw || row.Effects[0].Kind == EffectKind.Herd) && row.Effects[0].C == cat && row.Effects[0].A > 0)
                        l.Add((Ware)row.Effects[0].A);
            return l.Distinct().ToList();
        }

        private void AddD27(GodState s, Dictionary<string, object> d)
        {
            var placed = new List<Dictionary<string, object>>(); var chains = new List<Dictionary<string, object>>();
            for (int f = 0; f < Spec.Dev; f++)
            {
                placed.Add(new Dictionary<string, object> { ["faction"] = f, ["designs"] = DesignsHeld(f).Select(CatId.Code).ToList(), ["extras"] = ExtraBuildings.Count(e => e.faction == f) });
                var ca = ChainAccess(s, f);
                chains.Add(new Dictionary<string, object>
                {
                    ["faction"] = f, ["recipes"] = ca.Count, ["reachable"] = ca.Count(r => r.Reachable),
                    ["blocked"] = ca.Where(r => !r.Reachable).Select(r => new Dictionary<string, object> { ["recipe"] = (int)r.Recipe, ["station"] = CatId.Code(r.Station), ["missing"] = r.Missing }).ToList(),
                });
            }
            d["designs_placed"] = placed;
            d["designs_missing"] = ExtraMissing.Select(m => new Dictionary<string, object> { ["faction"] = m.faction, ["design"] = CatId.Code(m.cat), ["reason"] = m.reason }).ToList();
            d["upgrades"] = Upgrades.Select(x => new Dictionary<string, object> { ["faction"] = x.faction, ["design"] = CatId.Code(x.cat), ["building"] = x.id, ["level"] = x.level }).ToList();
            d["upgrades_missing"] = UpgradeMissing.Select(m => new Dictionary<string, object> { ["faction"] = m.faction, ["design"] = CatId.Code(m.cat), ["reason"] = m.reason }).ToList();
            d["start_inputs"] = StartInputs.Select(x => new Dictionary<string, object> { ["faction"] = x.faction, ["settlement"] = x.settlement, ["building"] = x.building, ["ware"] = x.ware.ToString(), ["units"] = x.units }).ToList();
            var tot = new SortedDictionary<string, int>(StringComparer.Ordinal); foreach (var x in StartInputs) tot[x.ware.ToString()] = (tot.TryGetValue(x.ware.ToString(), out int v) ? v : 0) + x.units;
            d["start_inputs_total"] = tot;
            d["chain_access"] = chains;
            d["knowledge_all"] = KnowAll; d["knowledge_checked"] = KnowChecked;
            var ss = (List<Dictionary<string, object>>)d["settlements"];
            for (int i = 0; i < ss.Count; i++) ss[i]["extras"] = Settlements[i].Extras;
        }
    }

    public static partial class ScenarioBuilder
    {
        /// <summary>
        /// D27 WP3 (<c>full:1</c>), after the dwellings and the overflow: per active catalogue design (catalogue order) and developed
        /// faction that does not hold it, one completed level-1 building through <c>PlaceInside(..., overflow: true)</c> in the faction's
        /// settlement with the fewest buildings that the site rule accepts (ties: the lowest index): every site rule applies. Placement
        /// Settlement and Road are skipped; deposit designs (<see cref="PlaceDeposits"/>) and level-1 collectors (the extractor step) are
        /// placed by geography there, and when the faction does not hold one it is reported here with that reason, as is every refusal.
        /// </summary>
        public static void PlaceRemaining(GodState s, ScenarioReport rep)
        {
            foreach (var def in Catalogue.Buildings)
            {
                if (def.Levels.Count == 0 || def.Placement == PlacementRule.Settlement || def.Placement == PlacementRule.Road) continue;
                for (int f = 0; f < rep.Spec.Dev; f++)
                {
                    var mine = rep.Settlements.Where(q => q.Faction == f && q.HallId != 0).ToList();
                    if (mine.Count == 0) continue;
                    if (mine.Any(x => x.Buildings.Any(b => b.cat == def.CatId))) continue;
                    if (def.Deposit != null) { rep.ExtraMissing.Add((f, def.CatId, "deposit design: no " + def.Deposit.Ware + " deposit node within reach of a legal node in the faction's area")); continue; }
                    if (def.Levels[0].CollectWare != Ware.None) { rep.ExtraMissing.Add((f, def.CatId, "collector of " + def.Levels[0].CollectWare + ": no adjoining productive hex of it (or no legal site) at any settlement")); continue; }
                    bool done = false;
                    foreach (var x in mine.OrderBy(q => q.Buildings.Count).ThenBy(q => q.Index).ToList())
                    {
                        int before = x.Buildings.Count;
                        if (!PlaceInside(s, rep, x, def.CatId, overflow: true)) continue;
                        var b = x.Buildings[before];
                        rep.ExtraBuildings.Add((f, def.CatId, b.node, b.id));
                        x.Extras++; done = true;
                        Upgrade(s, rep, f, def, b.id);
                        break;
                    }
                    if (!done) rep.ExtraMissing.Add((f, def.CatId, Refusal(s, rep, f, def)));
                }
            }
        }

        /// <summary>D27 WP3: a placed extra whose recipes need a higher level (RecipeDef.MinLevel, e.g. the brewery's and tavern's upgrade
        /// recipes) is raised level by level through the sim's upgrade rule (<see cref="Sites.UpgradeLegal"/>, then
        /// <see cref="Buildings.SetLevel"/>, as the city is); a refusal stops it and is reported in <see cref="ScenarioReport.UpgradeMissing"/>.</summary>
        static void Upgrade(GodState s, ScenarioReport rep, int f, God.Sim.Unified.BuildingDef def, int id)
        {
            int want = Math.Min(def.Levels.Count, def.Recipes.Select(r => (int)r.MinLevel).DefaultIfEmpty(1).Max());
            var b = Buildings.ById(s.Unification, id);
            for (int lv = 2; lv <= want; lv++)
            {
                var st = Sites.UpgradeLegal(s, def.CatId, lv, id);
                if (st != MotorStatus.Accepted) { rep.UpgradeMissing.Add((f, def.CatId, "level " + lv + ": " + st)); return; }
                Buildings.SetLevel(s, b, (byte)lv);
                rep.Upgrades.Add((f, def.CatId, id, lv));
            }
            s.Unification.Index.Reset();
        }

        /// <summary>D27 WP3: why no node of the faction's settlements took the design: the site rule's refusals over the nodes
        /// <c>PlaceInside</c> considers (most frequent first).</summary>
        static string Refusal(GodState s, ScenarioReport rep, int f, God.Sim.Unified.BuildingDef def)
        {
            var g = s.Territory.Grid; bool hqm = HqRules.On(s);
            var tally = new SortedDictionary<MotorStatus, int>(); var seen = new HashSet<int>();
            foreach (var x in rep.Settlements.Where(q => q.Faction == f && q.HallId != 0))
            {
                int r = hqm ? x.Radius(s) : s.Tuning.Unification.UN5.SettlementRadius;
                int reach = hqm ? Math.Max(r, RoadGeometry.Steps + s.Tuning.Unification.D20.RoadCorridor) : r;
                foreach (int n in CornerSearch.Within(g, x.Hall, reach))
                {
                    if (!seen.Add(n)) continue;
                    if (hqm && (!HqRules.InArea(s, f, n) || g.Distance(n, x.Hall) <= 1 || Nearest(s, rep, f, n) != x)) continue;
                    var st = Sites.SiteStatus(s, def.CatId, n, hqm ? f : -1);
                    tally[st] = (tally.TryGetValue(st, out int c) ? c : 0) + 1;
                }
            }
            string rule = def.Placement + (def.Placement == PlacementRule.Terrain ? "(" + (Terrain)def.PlacementArg + ")" : "");
            if (tally.Count == 0) return rule + ": no candidate node in the faction's area";
            return rule + ": refused at " + tally.Values.Sum() + " nodes (" + string.Join(", ", tally.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key).Select(kv => kv.Key + " " + kv.Value)) + ")";
        }

        /// <summary>Raw wares for <c>stock:N</c>: recipe inputs that a catalogue building extracts (collector, deposit, herd row) or that no
        /// recipe makes, minus forage and natural water (<see cref="ScenarioReport.NatureWares"/>: open to anyone, not stocked).</summary>
        public static HashSet<Ware> RawWares()
        {
            var made = new HashSet<Ware>(Catalogue.Recipes.SelectMany(r => r.Outputs).Select(q => q.Ware));
            var extracted = new HashSet<Ware>(Catalogue.Buildings.SelectMany(d => ScenarioReport.Extracts(d.CatId)));
            var raw = new HashSet<Ware>();
            foreach (var r in Catalogue.Recipes) foreach (var q in r.Inputs) if (!made.Contains(q.Ware) || extracted.Contains(q.Ware)) raw.Add(q.Ware);
            raw.ExceptWith(ScenarioReport.NatureWares());
            raw.Remove(Ware.None);
            return raw;
        }

        /// <summary>
        /// D27 WP3 (<c>stock:N</c>): into each developed settlement hall's storage, N units (capped at the bin's room) of each raw input
        /// (<see cref="RawWares"/>, ware order) of the faction's placed stations that the settlement's own buildings do not extract,
        /// through <c>Goods.Produce(..., Owner.None, ProduceReason.Founder)</c> as <see cref="HqRules.EndowMissing"/> does (the goods ledger
        /// counts it). No jobs, no owner, no faction inventory.
        /// </summary>
        public static void PlaceStock(GodState s, ScenarioReport rep)
        {
            var raw = RawWares();
            for (int f = 0; f < rep.Spec.Dev; f++)
            {
                var mine = rep.Settlements.Where(q => q.Faction == f && q.HallId != 0).ToList();
                var ins = new SortedSet<Ware>();
                foreach (var cat in mine.SelectMany(x => x.Buildings).Select(b => b.cat).Distinct())
                {
                    var d = Catalogue.Building(cat);
                    if (d == null) continue;
                    foreach (var rc in d.Recipes) foreach (var q in rc.Inputs) if (raw.Contains(q.Ware)) ins.Add(q.Ware);
                }
                foreach (var x in mine)
                {
                    var hall = Buildings.ById(s.Unification, x.HallId);
                    if (hall == null || hall.Storage == 0) continue;
                    var own = new HashSet<Ware>(x.Buildings.SelectMany(b => ScenarioReport.Extracts(b.cat)));
                    foreach (var w in ins)
                    {
                        if (own.Contains(w)) continue;
                        int n = Math.Min(rep.Spec.Stock, Buildings.Room(s, hall));
                        if (n <= 0) continue;
                        Goods.Produce(s, null, Holder.Bin(hall.Storage), w, n, -1, 0, Owner.None, ProduceReason.Founder, 0, 0);
                        rep.StartInputs.Add((f, x.Index, x.HallId, w, n));
                    }
                }
            }
        }

        /// <summary>
        /// D27 WP3 knowledge check: (optionally applying <see cref="HeuristicRun.GrantStart"/> to each founder first) the adult founders who
        /// know every design their faction holds and every recipe of its stations. Read-only when <paramref name="grant"/> is false.
        /// </summary>
        public static void KnowledgeCheck(GodState s, ScenarioReport rep, HRunSpec spec, bool grant)
        {
            if (rep == null) return;
            int all = 0, n = 0;
            for (int f = 0; f < rep.Spec.Dev; f++)
            {
                var designs = rep.DesignsHeld(f);
                var recipes = new List<int>();
                for (int i = 0; i < Catalogue.Recipes.Count; i++) if (designs.Contains(Catalogue.Recipes[i].Station)) recipes.Add(i);
                foreach (var x in rep.Settlements.Where(q => q.Faction == f))
                    foreach (int id in x.Founders)
                    {
                        if (grant) HeuristicRun.GrantStart(spec, s, id);
                        var p = s.Population.Find(id); var pu = s.Unification.PersonOf(id);
                        if (p == null || pu == null || p.Stage != LifeStage.Adult) continue;
                        n++;
                        if (designs.All(c => Knowledge.KnowsDesign(pu.Brain, c)) && recipes.All(i => Knowledge.Knows(pu.Brain, KnowledgeKind.Recipe, i))) all++;
                    }
            }
            rep.KnowAll = all; rep.KnowChecked = n;
        }
    }
}
