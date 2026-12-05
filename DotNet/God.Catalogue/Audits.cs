using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace God.Catalogue
{
    /// <summary>One step of the computed production order (round 0 = the endowment and the environment).</summary>
    public sealed class Step { public int Round; public string Text; }

    /// <summary>The audits of <c>validate</c> (spec 5.6). Each returns its errors; an empty list is a pass.</summary>
    public static class Audits
    {
        public static readonly Regex Banned = new Regex(@"\b(owner\w*|permission\w*|rights?|recruit\w*|employ\w*|consent\w*|member\w*|membership)\b", RegexOptions.IgnoreCase);

        // ---------- counts, ids, aliases ----------
        public static List<string> Counts(CatalogueDoc d)
        {
            var e = new List<string>();
            if (d.Controls.Count != 12) e.Add("controls " + d.Controls.Count + " != 12");
            if (d.Needs.Count != 12) e.Add("needs " + d.Needs.Count + " != 12");
            // D30 WP1: the workbook rows stay exactly 138 objects and 65 buildings (in sheet order, the stage counts below); supplement
            // rows (workbook row 0, a reason naming the supplement) may follow them, never sit between them
            var wbObjects = d.Objects.Where(o => !Supplement(o)).ToList(); var wbBuildings = d.Buildings.Where(b => !Supplement(b)).ToList();
            if (wbObjects.Count != 138) e.Add("workbook objects " + wbObjects.Count + " != 138");
            if (wbBuildings.Count != 65) e.Add("workbook buildings " + wbBuildings.Count + " != 65");
            for (int i = 0; i < d.Objects.Count; i++) if (Supplement(d.Objects[i]) != (i >= 138)) e.Add(d.Objects[i].Id + ": supplement rows (workbook row 0) follow the 138 workbook objects");
            for (int i = 0; i < d.Buildings.Count; i++) if (Supplement(d.Buildings[i]) != (i >= 65)) e.Add(d.Buildings[i].Id + ": supplement rows (workbook row 0) follow the 65 workbook buildings");
            foreach (var r in d.Objects.Cast<RowBase>().Concat(d.Buildings).Where(Supplement))
                if (r.Reason == null || !r.Reason.Contains("supplement")) e.Add(r.Id + ": a supplement row (workbook row 0) must say 'supplement' in its reason");
            Expect(e, "objects UA-initial", wbObjects.Count(o => o.Stage == "UA-initial"), 29);
            Expect(e, "objects UB", wbObjects.Count(o => o.Stage == "UB"), 54);
            Expect(e, "objects Later", wbObjects.Count(o => o.Stage == "Later"), 55);
            Expect(e, "buildings UA-initial", wbBuildings.Count(o => o.Stage == "UA-initial"), 11);
            Expect(e, "buildings UB", wbBuildings.Count(o => o.Stage == "UB"), 13);
            Expect(e, "buildings Later", wbBuildings.Count(o => o.Stage == "Later"), 41);
            foreach (var r in AllRows(d))
            {
                bool rowOk = r.WorkbookRow > 0 || ((r is ObjectRow || r is BuildingRow) && r.WorkbookRow == 0);
                if (string.IsNullOrEmpty(r.Id) || !rowOk || string.IsNullOrEmpty(r.Stage) || string.IsNullOrEmpty(r.Status) || string.IsNullOrEmpty(r.Reason)) e.Add(r.Id + ": missing id, row, stage, status or reason");
                if ((r is ObjectRow || r is BuildingRow) && r.CatId == 0) e.Add(r.Id + ": no catId");
                if (r.WorkbookSha256 != d.WorkbookSha256) e.Add(r.Id + ": workbook sha differs");
                var okStatus = new[] { "implemented", "staged", "deferred", "rejected" };
                if (!okStatus.Contains(r.Status)) e.Add(r.Id + ": status " + r.Status);
                var okStage = new[] { "UA-initial", "UB", "Later", "Superseded" };
                if (!okStage.Contains(r.Stage)) e.Add(r.Id + ": stage " + r.Stage);
            }
            // D30 WP6: every retired row names the one row that survives it, and only a retired row may
            foreach (var r in d.Objects.Cast<RowBase>().Concat(d.Buildings))
            {
                if (r.Status == "rejected" && string.IsNullOrEmpty(r.AliasOf)) e.Add(r.Id + " " + r.Name + ": a rejected row names the row that survives it (aliasOf)");
                if (r.AliasOf == null) continue;
                if (r.Status != "rejected") e.Add(r.Id + " " + r.Name + ": an alias (aliasOf " + r.AliasOf + ") is rejected, never a row of its own");
                var t = Canonical(d, r.AliasOf);
                if (t == null) e.Add(r.Id + ": aliasOf " + r.AliasOf + " is no row");
                else if (t.GetType() != r.GetType()) e.Add(r.Id + ": aliasOf " + r.AliasOf + " is another kind of row");
                else if (t.AliasOf != null || t.Status == "rejected") e.Add(r.Id + ": aliasOf " + r.AliasOf + ", itself retired (name the surviving row)");
            }
            return e;
        }

        /// <summary>D30 WP6: the object or building row with this id (null when none).</summary>
        public static RowBase Canonical(CatalogueDoc d, string id) => d.Objects.Cast<RowBase>().Concat(d.Buildings).FirstOrDefault(x => x.Id == id);

        /// <summary>D30 WP6: the rows that count on their own: every object and building row that is not an alias.</summary>
        public static IEnumerable<RowBase> Distinct(CatalogueDoc d) => d.Objects.Cast<RowBase>().Concat(d.Buildings).Where(r => r.AliasOf == null);

        static void Expect(List<string> e, string what, int got, int want) { if (got != want) e.Add(what + " " + got + " != " + want); }

        /// <summary>D30 WP1: a supplement row: an object or building the workbook does not have (workbook row 0), added after the
        /// workbook rows with its own manifest line (section 3.4), e.g. OBJ-139 Arrow (bow ammunition, owner D30 WP1).</summary>
        public static bool Supplement(RowBase r) => (r is ObjectRow || r is BuildingRow) && r.WorkbookRow == 0;

        /// <summary>D27 batch C: the building has an Occupy row (cover and vantage act on occupants only).</summary>
        static bool OccupyRow(BuildingRow b) => b.Def.Interactions.Any(r => r.Effects.Any(f => f.Kind == "Occupy"));

        public static IEnumerable<RowBase> AllRows(CatalogueDoc d) => d.Controls.Cast<RowBase>().Concat(d.Needs).Concat(d.Objects).Concat(d.Buildings);

        public static List<string> Ids(CatalogueDoc d)
        {
            var e = new List<string>();
            for (int i = 0; i < d.Objects.Count; i++)
                if (d.Objects[i].Id != "OBJ-" + (i + 1).ToString("D3") || d.Objects[i].CatId != 1001 + i) e.Add("object position " + (i + 1) + " is " + d.Objects[i].Id + "/" + d.Objects[i].CatId);
            for (int i = 0; i < d.Buildings.Count; i++)
                if (d.Buildings[i].Id != "BLD-" + (i + 1).ToString("D3") || d.Buildings[i].CatId != 2001 + i) e.Add("building position " + (i + 1) + " is " + d.Buildings[i].Id + "/" + d.Buildings[i].CatId);
            // objects and buildings are separate namespaces (OBJ-064 Pottery and BLD-056 Pottery); inside one, a name or alias resolves to exactly one id
            foreach (var rows in new[] { d.Objects.Cast<RowBase>().ToList(), d.Buildings.Cast<RowBase>().ToList() })
            {
                var seen = new Dictionary<string, string>();
                foreach (var r in rows)
                    foreach (var n in new[] { r.Name }.Concat(r.Aliases))
                    {
                        string k = n.ToLowerInvariant();
                        if (seen.TryGetValue(k, out var other) && other != r.Id) e.Add("name or alias '" + n + "' of " + r.Id + " also resolves to " + other);
                        seen[k] = r.Id;
                    }
            }
            return e;
        }

        // ---------- effects, targets, slots ----------
        static IEnumerable<(string Owner, InteractionData Row)> AllInteractions(CatalogueDoc d)
        {
            foreach (var o in d.Objects) if (o.Def != null) foreach (var i in o.Def.Interactions) yield return (o.Id, i);
            foreach (var b in d.Buildings) if (b.Def != null) foreach (var i in b.Def.Interactions) yield return (b.Id, i);
        }

        public static List<string> Effects(CatalogueDoc d, WareTable wares)
        {
            var e = new List<string>();
            foreach (var (owner, i) in AllInteractions(d))
            {
                string at = owner + " " + i.Name;
                if (Array.IndexOf(Spec.TargetKinds, i.Target) <= 0) e.Add(at + ": target kind " + i.Target);
                if (Array.IndexOf(Spec.SourceReqs, i.Source) < 0) e.Add(at + ": source requirement " + i.Source);
                if (i.Slot < 0 || i.Slot > 3) e.Add(at + ": slot " + i.Slot);
                if (i.Reach < 0 || i.Reach > 255) e.Add(at + ": reach " + i.Reach);
                if (i.Ticks < 0) e.Add(at + ": ticks " + i.Ticks);
                if (i.Effects.Count == 0) e.Add(at + ": no effect");
                bool recipe = i.Effects.Any(x => x.Kind == "RecipeWork" || x.Kind == "Plant"); // P2-3: planting runs the crop recipe's labour
                if (i.Ticks == 0 && !recipe) e.Add(at + ": zero ticks outside RecipeWork or Plant");
                if (i.TargetCat != null && Spec.CatOf(d, i.TargetCat) == 0) e.Add(at + ": target cat " + i.TargetCat);
                if (i.Source == "Ware")
                {
                    string w = Generator.Str(i.SourceArg);
                    if (w == null || !wares.Has(w)) e.Add(at + ": source ware " + w);
                }
                else if (i.Source == "Tool" || i.Source == "Class")
                {
                    string c = Generator.Str(i.SourceArg);
                    var row = d.Objects.FirstOrDefault(o => o.Id == c);
                    if (row == null || row.Def == null) e.Add(at + ": source tool " + c + " has no definition");
                    else if (i.Source == "Tool" && row.Def.ToolMultipliers.Count == 0 && row.Def.StrikeAttack == 0 && !IsVessel(row.Def)) e.Add(at + ": " + c + " is not a tool"); // P2-2: or a vessel (its own Fill row)
                }
                else if (i.SourceArg != null && i.Source != "Any") e.Add(at + ": a source argument without a ware or tool source");
                foreach (var f in i.Effects)
                {
                    int k = Spec.KindId(f.Kind);
                    if (k < 1 || k >= Spec.EffectKinds.Length) { e.Add(at + ": effect kind " + f.Kind + " outside 1-" + (Spec.EffectKinds.Length - 1)); continue; }
                    if (f.Kind == "Fill" && (i.Target != "WaterPoint" || i.Source != "Tool" || Generator.Str(i.SourceArg) != owner)) e.Add(at + ": a Fill row targets a water point with its own object as the Source Tool (the vessel)"); // P2-2
                    if (f.Kind == "Shoot" && (i.Target != "Npc" || i.Source != "Ware" || i.Reach < 2 || !d.Objects.Any(o => o.Id == owner && o.Def != null && o.Def.StrikeAttack > 0 && Generator.Str(i.SourceArg) == o.Def.Ware)))
                        e.Add(at + ": a Shoot row targets a person at reach 2 or more, with its own object (a launcher with a strike attack) as the Source Ware"); // D30 WP1
                    var spec = Spec.ArgTypes(f.Kind);
                    var args = new[] { f.A, f.B, f.C };
                    for (int a = 0; a < 3; a++)
                        if (!Spec.Resolve(args[a], spec[a], d, wares, out _, out string err)) e.Add(at + ": " + f.Kind + " arg " + "ABC"[a] + ": " + err);
                }
            }
            // slots distinct per (target, source): rows that could match the same USE must differ in slot
            foreach (var group in AllInteractions(d).GroupBy(x => x.Row.Target + "/" + x.Row.TargetCat))
            {
                var rows = group.ToList();
                for (int a = 0; a < rows.Count; a++)
                    for (int b = a + 1; b < rows.Count; b++)
                    {
                        var x = rows[a].Row; var y = rows[b].Row;
                        if (x.Slot != y.Slot) continue;
                        bool same = x.Source == y.Source && Generator.Str(x.SourceArg) == Generator.Str(y.SourceArg);
                        bool anyOverlap = (x.Source == "Any" && y.Source != "EmptyHand") || (y.Source == "Any" && x.Source != "EmptyHand");
                        if (same || anyOverlap) e.Add(rows[a].Owner + " " + x.Name + " and " + rows[b].Owner + " " + y.Name + ": same slot " + x.Slot + " on target " + group.Key + " with overlapping sources");
                    }
            }
            // definition data
            foreach (var o in d.Objects.Where(o => o.Def != null))
            {
                var df = o.Def;
                if (!wares.Has(df.Ware)) e.Add(o.Id + ": ware " + df.Ware);
                if (df.Weight <= 0 || df.Weight > 255) e.Add(o.Id + ": weight " + df.Weight);
                if (df.Nutrition < 0 || df.Nutrition > 1000) e.Add(o.Id + ": nutrition");
                if (df.StrikeAttack < 0 || df.Defence < 0) e.Add(o.Id + ": strike or defence");
                foreach (var t in df.ToolMultipliers)
                {
                    if (Spec.KindId(t.Effect) < 1) e.Add(o.Id + ": tool effect " + t.Effect);
                    if (t.Permille <= 0 || t.Permille > 1000) e.Add(o.Id + ": tool multiplier " + t.Permille);
                }
                if (df.Interactions.Count == 0 && df.Role != "input" && !df.ToolMultipliers.Any(t => t.Targets != null)) e.Add(o.Id + ": no interaction and not an input-only object"); // P2-4: a targeted tool's rows are generated on its targets
            }
            foreach (var b in d.Buildings.Where(b => b.Def != null))
            {
                var df = b.Def;
                if (Array.IndexOf(Spec.PlacementRules, df.Placement) < 0) e.Add(b.Id + ": placement " + df.Placement);
                if (df.PlacementArg != null && !wares.Terrains.ContainsKey(df.PlacementArg)) e.Add(b.Id + ": terrain " + df.PlacementArg);
                foreach (var c in df.Capabilities) if (Array.IndexOf(Spec.Capabilities, c) < 0) e.Add(b.Id + ": capability " + c);
                if (df.Levels.Count == 0) e.Add(b.Id + ": no level");
                for (int i = 0; i < df.Levels.Count; i++)
                {
                    var l = df.Levels[i];
                    if (l.Level != i + 1) e.Add(b.Id + ": level numbering");
                    if (l.Storage < 0 || l.SleepSpots < 0 || l.SleepSpots > 255 || l.FixtureSlots < 0 || l.FixtureSlots > 255 || l.CollectRadius < 0 || l.CollectRadius > 255 || l.Labour < 0) e.Add(b.Id + ": level " + l.Level + " out of range");
                    foreach (var m in l.Materials) if (!wares.Has(m.Ware) || m.Count <= 0 || m.Count > short.MaxValue) e.Add(b.Id + ": material " + m.Ware);
                    if (l.CollectWare != null && !wares.Has(l.CollectWare)) e.Add(b.Id + ": collect ware " + l.CollectWare);
                    if (l.CollectUnits.HasValue && (l.CollectUnits.Value < 1 || l.CollectUnits.Value > 255 || l.CollectWare == null || !df.Capabilities.Contains("Collect")))
                        e.Add(b.Id + ": level " + l.Level + " collectUnits " + l.CollectUnits + " (1-255, a collecting level only)"); // D27 WP2
                    if ((l.Defence.HasValue || l.Vantage.HasValue) && ((l.Defence ?? 1) < 1 || (l.Defence ?? 1) > 255 || (l.Vantage ?? 1) < 1 || (l.Vantage ?? 1) > 255 || !OccupyRow(b)))
                        e.Add(b.Id + ": level " + l.Level + " defence/vantage (1-255, a level someone can occupy)"); // D27 batch C: cover and vantage act on occupants
                }
                if (df.Deposit != null) e.AddRange(Deposit(d, b, wares)); // P2-1
                foreach (var r in df.Recipes)
                {
                    if (r.Id <= 0 || r.Id > ushort.MaxValue) e.Add(b.Id + ": recipe id " + r.Id);
                    foreach (var q in r.Inputs.Concat(r.Outputs)) if (!wares.Has(q.Ware) || q.Count <= 0) e.Add(b.Id + ": recipe " + r.Name + " ware " + q.Ware);
                    if (r.LabourTicks <= 0) e.Add(b.Id + ": recipe " + r.Name + " labour");
                    if (r.Outputs.Count == 0) e.Add(b.Id + ": recipe " + r.Name + " has no output");
                    if (r.GrowTicks.HasValue && (r.GrowTicks.Value < 1 || !df.Capabilities.Contains("Field"))) e.Add(b.Id + ": recipe " + r.Name + ": growTicks " + r.GrowTicks + " (a crop: 1 or more, at a Field building)"); // P2-3
                    if (r.MinLevel.HasValue && (r.MinLevel.Value < 1 || r.MinLevel.Value > df.Levels.Count)) e.Add(b.Id + ": recipe " + r.Name + ": minLevel " + r.MinLevel + " outside 1-" + df.Levels.Count); // P2-3c
                }
                e.AddRange(Field(b)); // P2-3
            }
            var recipeIds = d.Buildings.Where(b => b.Def != null).SelectMany(b => b.Def.Recipes.Select(r => r.Id)).ToList();
            foreach (var g in recipeIds.GroupBy(x => x).Where(g => g.Count() > 1)) e.Add("recipe id " + g.Key + " is used twice");
            return e;
        }

        // ---------- P2-3: crops at a Field building ----------
        /// <summary>
        /// A Field building: level 1 offers plots (1-255; plots only on a Field building), at least one crop recipe (growTicks) and only
        /// crops, an input row (WorkInput), a Plant row (Ticks 0 runs the crop's labour) and a Harvest row on itself, both empty hand;
        /// a Tend row and the Harvest row agree on A (the tends a full yield takes); no RecipeWork row.
        /// </summary>
        public static List<string> Field(BuildingRow b)
        {
            var e = new List<string>();
            var df = b.Def; string at = b.Id + " field";
            bool field = df.Capabilities.Contains("Field");
            foreach (var l in df.Levels)
                if (l.Plots.HasValue && (!field || l.Plots.Value < 0 || l.Plots.Value > 255)) e.Add(at + ": level " + l.Level + " plots " + l.Plots + " (0-255, Field buildings only)");
            if (!field) return e;
            if (df.Levels.Count == 0 || (df.Levels[0].Plots ?? 0) < 1) e.Add(at + ": level 1 offers no plot");
            if (!df.Recipes.Any(r => r.GrowTicks.HasValue)) e.Add(at + ": no crop recipe (growTicks)");
            foreach (var r in df.Recipes.Where(r => !r.GrowTicks.HasValue)) e.Add(at + ": recipe " + r.Name + " is no crop (a field only grows)");
            InteractionData Row(string kind) => df.Interactions.FirstOrDefault(i => i.Target == "Building" && i.TargetCat == b.Id && i.Source == "EmptyHand" && i.Effects.Count > 0 && i.Effects[0].Kind == kind);
            if (!df.Interactions.Any(i => i.Target == "Building" && i.TargetCat == b.Id && i.Effects.Any(x => x.Kind == "WorkInput"))) e.Add(at + ": no input row (WorkInput) for the seed");
            if (Row("Plant") == null) e.Add(at + ": no empty-hand Plant row on itself");
            var harvest = Row("Harvest");
            if (harvest == null) e.Add(at + ": no empty-hand Harvest row on itself");
            var tend = Row("Tend");
            if (tend != null && harvest != null && ArgInt(tend.Effects[0].A) != ArgInt(harvest.Effects[0].A)) e.Add(at + ": Tend A and Harvest A differ (the tends a full yield takes)");
            if (df.Interactions.Any(i => i.Effects.Any(x => x.Kind == "RecipeWork"))) e.Add(at + ": a RecipeWork row (crops are planted, not worked)");
            return e;
        }

        // ---------- P2-1: secondary deposits (D25.14) ----------
        /// <summary>
        /// A deposit block: a known ware, kind Regenerating or Finite, a known terrain equal to the building's Terrain placement, the
        /// Collect capability with level 1 collecting the deposit's ware, 1-8 nodes per hex, hexPermille 1-1000, cap 1-32767, start 0..cap
        /// (a finite deposit: start = cap or 0, no regrowth), foodPerUnits 0-1000; and an active CollectRaw row naming this building.
        /// </summary>
        public static List<string> Deposit(CatalogueDoc d, BuildingRow b, WareTable wares)
        {
            var e = new List<string>();
            var x = b.Def.Deposit; string at = b.Id + " deposit";
            if (x.Ware == null || !wares.Has(x.Ware)) e.Add(at + ": ware " + x.Ware);
            if (x.Kind != "Regenerating" && x.Kind != "Finite") e.Add(at + ": kind " + x.Kind + " (Regenerating or Finite)");
            if (x.Terrain == null || !wares.Terrains.ContainsKey(x.Terrain)) e.Add(at + ": terrain " + x.Terrain);
            if (b.Def.Placement != "Terrain" || b.Def.PlacementArg != x.Terrain) e.Add(at + ": the building must be placed by Terrain " + x.Terrain);
            if (!b.Def.Capabilities.Contains("Collect") || b.Def.Levels.Count == 0 || b.Def.Levels[0].CollectWare != x.Ware) e.Add(at + ": level 1 must collect " + x.Ware + " (Collect capability)");
            if (x.NodesPerHex < 1 || x.NodesPerHex > 8) e.Add(at + ": nodesPerHex " + x.NodesPerHex);
            if (x.HexPermille < 1 || x.HexPermille > 1000) e.Add(at + ": hexPermille " + x.HexPermille);
            if (x.Cap < 1 || x.Cap > short.MaxValue) e.Add(at + ": cap " + x.Cap);
            if (x.Start < 0 || x.Start > x.Cap) e.Add(at + ": start " + x.Start);
            if (x.Kind == "Finite" && (x.RegenPerDay != 0 || (x.Start != 0 && x.Start != x.Cap))) e.Add(at + ": a finite deposit starts at its cap and never regrows");
            if (x.Kind == "Regenerating" && (x.RegenPerDay < 1 || x.RegenPerDay > short.MaxValue)) e.Add(at + ": regenPerDay " + x.RegenPerDay);
            if (x.FoodPerUnits < 0 || x.FoodPerUnits > 1000) e.Add(at + ": foodPerUnits " + x.FoodPerUnits);
            bool row = Rows.ActiveObjects(d).Any(o => o.Def.Ware == x.Ware && o.Def.Interactions.Any(i => i.Target == "RawNode" && i.Effects.Any(f => (f.Kind == "CollectRaw" || f.Kind == "Herd") && Generator.Str(f.C) == b.Id))); // D27 batch B: a herd deposit (wild cattle)
            if (b.Status == "implemented" && !row) e.Add(at + ": no active CollectRaw row on " + x.Ware + " names " + b.Id);
            return e;
        }

        // ---------- P2-0: ware ids (P20_WIDEN_DESIGN_V2 section 6) ----------
        /// <summary>
        /// Every active object's ware is a ware of Wares.cs whose id lies below <c>Wares.PersonalCount</c>, in an era block (72-991) or a
        /// legacy twin (0-32); none lies in 33-71 (F1 spare and industry, reserved) or in the reserved block (992-1023); no two active
        /// objects share a ware (the generated tables take the first silently). Every Wares.cs value lies below PersonalCount.
        /// </summary>
        public static List<string> WareIds(CatalogueDoc d, WareTable wares)
        {
            var e = new List<string>();
            int count = wares.PersonalCount, first = wares.UnifiedFirst, last = wares.UnifiedLast;
            int resFirst = wares.Const("ReservedFirst"), resLast = wares.Const("ReservedLast"), legacyLast = wares.Id("Herbs"); // the last legacy ware (32, F1.17)
            foreach (var kv in wares.Ids.OrderBy(k => k.Value))
                if (kv.Value < 0 || kv.Value >= count) e.Add("Wares." + kv.Key + " = " + kv.Value + " is outside 0-" + (count - 1));
            var owner = new Dictionary<string, string>();
            foreach (var o in Rows.ActiveObjects(d))
            {
                if (!wares.Has(o.Def.Ware)) continue; // Effects reports an unknown ware
                int id = wares.Id(o.Def.Ware);
                if (owner.TryGetValue(o.Def.Ware, out var other)) e.Add(o.Id + ": ware " + o.Def.Ware + " is also the ware of " + other);
                else owner[o.Def.Ware] = o.Id;
                if (id >= resFirst && id <= resLast) e.Add(o.Id + ": ware " + o.Def.Ware + " (" + id + ") lies in the reserved block " + resFirst + "-" + resLast);
                else if (id > legacyLast && id < first) e.Add(o.Id + ": ware " + o.Def.Ware + " (" + id + ") lies in the reserved 33-" + (first - 1) + " window");
                else if (id > last) e.Add(o.Id + ": ware " + o.Def.Ware + " (" + id + ") lies outside the era blocks " + first + "-" + last);
            }
            return e;
        }

        // ---------- the UA closure ----------
        static Dictionary<string, RowBase> WareOwners(CatalogueDoc d)
        {
            var m = new Dictionary<string, RowBase>();
            foreach (var o in d.Objects.Where(o => o.Def != null)) if (!m.ContainsKey(o.Def.Ware)) m[o.Def.Ware] = o;
            return m;
        }

        // E1 (D17.1): an activated (implemented) row of a later stage closes the content like a UA row
        static bool IsUaOrEndowment(RowBase r) => r.Stage == "UA-initial" || r.Status == "implemented" || (r is ObjectRow o && o.Def != null && o.Def.EndowmentOnly);

        public static List<string> Closure(CatalogueDoc d)
        {
            var e = new List<string>();
            var owners = WareOwners(d);
            void Check(string where, string ware)
            {
                if (!owners.TryGetValue(ware, out var row)) e.Add(where + ": input " + ware + " is no catalogue object");
                else if (!IsUaOrEndowment(row)) e.Add(where + ": input " + ware + " belongs to " + row.Id + " (" + row.Stage + ")");
            }
            foreach (var b in Rows.ActiveBuildings(d))
            {
                foreach (var l in b.Def.Levels) foreach (var m in l.Materials) Check(b.Id + " L" + l.Level, m.Ware);
                foreach (var r in b.Def.Recipes)
                {
                    foreach (var q in r.Inputs) Check(b.Id + " recipe " + r.Name, q.Ware);
                    foreach (var q in r.Outputs) Check(b.Id + " recipe " + r.Name + " output", q.Ware);
                }
            }
            return e;
        }

        /// <summary>
        /// D25.16 (2 Dec; replaces the E1b audit that every station's recipes take distinct inputs): several recipes of one station may
        /// share an input set, and a work USE selects one by its recipe id (the control's design; <c>Workstations.RecipeOf</c> takes
        /// the recipe whose id equals the design first). So every active recipe must be selectable by its id: a nonzero id that fits
        /// the design control (1-65535) and is unique among the active recipes (unique at its station, so the design names exactly
        /// one), at a station whose RecipeWork rows can carry the design (a row with A 0, or a row whose A names that recipe). A bench
        /// that names no recipe still makes the first exact match in catalogue order, or nothing (S2 <c>ByInputs</c>).
        /// </summary>
        /// <summary>
        /// D30 WP1 (explicit food accounting): every recipe output of a food (an object with nutrition) states its servings, and a
        /// recipe with a food among its inputs never outputs more nutrition than those inputs contain:
        /// <c>sum(servings x output nutrition) &lt;= sum(input count x input nutrition)</c>.
        /// </summary>
        public static List<string> FoodServings(CatalogueDoc d)
        {
            var e = new List<string>();
            var nut = new Dictionary<string, int>();
            foreach (var o in Rows.ActiveObjects(d)) if (!string.IsNullOrEmpty(o.Def.Ware) && o.Def.Nutrition > 0) nut[o.Def.Ware] = o.Def.Nutrition;
            int N(string w) => w != null && nut.TryGetValue(w, out int v) ? v : 0;
            foreach (var b in Rows.ActiveBuildings(d))
                foreach (var r in b.Def.Recipes)
                {
                    string at = b.Id + ": recipe " + r.Name + " (" + r.Id + ")";
                    long outNut = 0; bool foodOut = false;
                    foreach (var q in r.Outputs)
                    {
                        if (N(q.Ware) <= 0) continue;
                        foodOut = true;
                        if (!q.Servings.HasValue || q.Servings.Value <= 0) { e.Add(at + ": food output " + q.Ware + " states no servings"); continue; }
                        outNut += (long)q.Servings.Value * N(q.Ware);
                    }
                    long inNut = r.Inputs.Sum(i => (long)i.Count * N(i.Ware));
                    if (foodOut && inNut > 0 && outNut > inNut) e.Add(at + ": outputs " + outNut + " nutrition from food inputs of " + inNut + " (servings x nutrition must not exceed the inputs')");
                }
            return e;
        }

        public static List<string> RecipesSelectableById(CatalogueDoc d)
        {
            var e = new List<string>();
            var all = new Dictionary<int, string>();
            foreach (var b in Rows.ActiveBuildings(d))
            {
                var bench = b.Def.Interactions.Where(i => i.Effects.Count > 0 && i.Effects[0].Kind == "RecipeWork").ToList();
                var plant = b.Def.Interactions.Where(i => i.Effects.Count > 0 && i.Effects[0].Kind == "Plant").ToList(); // P2-3: a crop is selected by its Plant row
                foreach (var r in b.Def.Recipes)
                {
                    var work = r.GrowTicks.HasValue ? plant : bench;
                    string at = b.Id + ": recipe " + r.Name + " (" + r.Id + ")";
                    if (r.Id <= 0 || r.Id > ushort.MaxValue) { e.Add(at + ": its id does not fit the design control (1-65535)"); continue; }
                    if (all.TryGetValue(r.Id, out var first)) { e.Add(at + ": the same recipe id as " + first + ": a design cannot select it"); continue; }
                    all[r.Id] = b.Id + " " + r.Name;
                    if (!work.Any(i => ArgInt(i.Effects[0].A) == 0 || ArgInt(i.Effects[0].A) == r.Id))
                        e.Add(at + ": no " + (r.GrowTicks.HasValue ? "Plant" : "RecipeWork") + " row of the station can name it (every row's A names another recipe)");
                }
            }
            return e;
        }

        static int ArgInt(object a) => Spec.Resolve(a, ArgType.Int, null, null, out int v, out _) ? v : -1;

        static readonly HashSet<string> SourceKinds = new HashSet<string> { "CollectRaw", "Herd", "Forage", "DrinkWash" };
        static readonly HashSet<string> UseKinds = new HashSet<string> { "Eat", "Treat", "Equip", "Play", "NeedRelief", "Occupy", "Relieve", "Strike", "Deposit", "DrinkWash", "Fill", "Shoot", "Inscribe", "ReadRecord", "Sound" }; // P2-2: a vessel's use is to hold water; D30: a launcher shoots, a token records, an alarm sounds

        /// <summary>P2-2: an object with a Fill row of its own (Source Tool = itself) is a vessel: it may be a Tool source without a multiplier.</summary>
        static bool IsVessel(ObjectDefData d) => d.Interactions.Any(i => i.Source == "Tool" && i.Effects.Any(x => x.Kind == "Fill"));

        /// <summary>
        /// Phase 2 (D21.2): every active object has a physical source (an active station's recipe output, a collect, herd, forage or
        /// water row, a by-product, or the founders' endowment) and a sink or use (an active recipe input, a building material, a
        /// building row that takes it, a use row of its own: eat, treat, wear, play, relief, occupy, relieve, strike, deposit, drink;
        /// or a tool multiplier).
        /// </summary>
        public static List<string> SourceSink(CatalogueDoc d)
        {
            var e = new List<string>();
            var objs = Rows.ActiveObjects(d).ToList();
            var bld = Rows.ActiveBuildings(d).ToList();
            var outs = new HashSet<string>(bld.SelectMany(b => b.Def.Recipes).SelectMany(r => r.Outputs).Select(q => q.Ware));
            var ins = new HashSet<string>(bld.SelectMany(b => b.Def.Recipes).SelectMany(r => r.Inputs).Select(q => q.Ware));
            ins.UnionWith(bld.SelectMany(b => b.Def.Levels).SelectMany(l => l.Materials).Select(q => q.Ware));
            ins.UnionWith(bld.SelectMany(b => b.Def.Interactions).Where(i => i.Source == "Ware" && i.SourceArg != null).Select(i => i.SourceArg.ToString()));
            // a ware another object's row takes (waste into a latrine) is used there
            ins.UnionWith(objs.SelectMany(o => o.Def.Interactions).Where(i => i.Source == "Ware" && i.SourceArg != null).Select(i => i.SourceArg.ToString()));
            // D30 WP1: the ammunition a Shoot effect spends is used there
            ins.UnionWith(objs.SelectMany(o => o.Def.Interactions).SelectMany(i => i.Effects).Where(f => f.Kind == "Shoot" && f.A != null).Select(f => Generator.Str(f.A)));
            var endow = new HashSet<string>(bld.SelectMany(b => b.Def.Endowment ?? new List<string>()));
            foreach (var o in objs)
            {
                var od = o.Def;
                bool src = outs.Contains(od.Ware) || od.ByproductOf != null || od.EndowmentOnly || endow.Contains(od.Ware) || endow.Contains(o.Id)
                           || od.Interactions.Any(i => i.Effects.Count > 0 && SourceKinds.Contains(i.Effects[0].Kind))
                           || od.Interactions.Any(i => i.Target == "RawNode" && i.Effects.Any(x => x.Kind == "Capture")); // D30: captured alive from a raw node
                bool use = ins.Contains(od.Ware) || od.ToolMultipliers.Count > 0
                           || od.Interactions.Any(i => i.Effects.Any(x => UseKinds.Contains(x.Kind)));
                if (!src) e.Add(o.Id + " " + o.Name + ": active but nothing makes, collects or yields it");
                if (!use) e.Add(o.Id + " " + o.Name + ": active but nothing uses or consumes it");
            }
            return e;
        }

        // ---------- cycles and bootstrap ----------
        static readonly HashSet<string> RootRoles = new HashSet<string> { "raw", "forage", "water", "remedy", "endowment" };

        /// <summary>The set of wares producible from the roots (raws, forage, water, herbs, the endowment) through recipes and by-products.</summary>
        static HashSet<string> Producible(CatalogueDoc d)
        {
            var have = new HashSet<string>(d.Objects.Where(o => o.Def != null && o.Def.Role != null && RootRoles.Contains(o.Def.Role)).Select(o => o.Def.Ware));
            var recipes = Rows.ActiveBuildings(d).SelectMany(b => b.Def.Recipes).ToList();
            bool grew = true;
            while (grew)
            {
                grew = false;
                foreach (var r in recipes)
                    if (r.Inputs.All(q => have.Contains(q.Ware))) foreach (var q in r.Outputs) grew |= have.Add(q.Ware);
                foreach (var o in d.Objects.Where(o => o.Def != null && o.Def.ByproductOf != null))
                {
                    var parent = d.Objects.First(p => p.Id == o.Def.ByproductOf);
                    if (have.Contains(parent.Def.Ware)) grew |= have.Add(o.Def.Ware);
                }
            }
            return have;
        }

        public static List<string> Cycles(CatalogueDoc d, out List<string> cyclesFound)
        {
            var e = new List<string>();
            cyclesFound = new List<string>();
            var recipes = Rows.ActiveBuildings(d).SelectMany(b => b.Def.Recipes.Select(r => (Station: b.Id, Recipe: r))).ToList();
            var edges = new Dictionary<string, HashSet<string>>();
            foreach (var (_, r) in recipes)
                foreach (var i in r.Inputs)
                    foreach (var o in r.Outputs)
                    {
                        // E1: a ware the recipe hands back (the sheep that is shorn) is a catalyst, not a cycle
                        if (r.Outputs.Any(x => x.Ware == i.Ware)) continue;
                        if (!edges.TryGetValue(i.Ware, out var s)) edges[i.Ware] = s = new HashSet<string>();
                        s.Add(o.Ware);
                    }
            // Tarjan strongly connected components over wares
            var nodes = edges.Keys.Concat(edges.Values.SelectMany(x => x)).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList();
            var index = new Dictionary<string, int>(); var low = new Dictionary<string, int>(); var onStack = new HashSet<string>(); var stack = new Stack<string>(); int idx = 0;
            var sccs = new List<List<string>>();
            void Strong(string v)
            {
                index[v] = low[v] = idx++; stack.Push(v); onStack.Add(v);
                if (edges.TryGetValue(v, out var next))
                    foreach (var w in next.OrderBy(x => x, StringComparer.Ordinal))
                    {
                        if (!index.ContainsKey(w)) { Strong(w); low[v] = Math.Min(low[v], low[w]); }
                        else if (onStack.Contains(w)) low[v] = Math.Min(low[v], index[w]);
                    }
                if (low[v] == index[v])
                {
                    var c = new List<string>(); string w;
                    do { w = stack.Pop(); onStack.Remove(w); c.Add(w); } while (w != v);
                    sccs.Add(c);
                }
            }
            foreach (var v in nodes) if (!index.ContainsKey(v)) Strong(v);
            var producible = Producible(d);
            foreach (var c in sccs)
            {
                bool cyclic = c.Count > 1 || (edges.TryGetValue(c[0], out var self) && self.Contains(c[0]));
                if (!cyclic) continue;
                c.Sort(StringComparer.Ordinal);
                cyclesFound.Add(string.Join(" -> ", c));
                foreach (var w in c) if (!producible.Contains(w)) e.Add("recipe cycle {" + string.Join(", ", c) + "} has no bootstrap path: " + w + " is not producible from the roots");
            }
            // P2-1 (D25.14): a mine is either active with a deposit block (finite deposits now have placement data and a bootstrap path:
            // a mountain collection building), or still deferred and says why
            foreach (var b in d.Buildings.Where(b => b.Name.EndsWith("Mine", StringComparison.Ordinal)))
            {
                if (b.Stage != "Later") e.Add(b.Id + " " + b.Name + ": a mine is a Later row");
                else if (b.Status == "implemented") { if (b.Def?.Deposit == null) e.Add(b.Id + " " + b.Name + ": an active mine needs a deposit block"); }
                else if (b.Status == "rejected") { if (!b.Reason.Contains("level")) e.Add(b.Id + " " + b.Name + ": a rejected mine must name the mine level it is (D27 WP2)"); }
                else if (!b.Reason.Contains("no bootstrap path") && !b.Reason.Contains("staged until")) e.Add(b.Id + " " + b.Name + ": a deferred mine must say 'no bootstrap path' or 'staged until'");
            }
            var depositWares = new HashSet<string>(Rows.ActiveBuildings(d).Where(b => b.Def.Deposit != null).Select(b => b.Def.Deposit.Ware));
            foreach (var o in d.Objects.Where(o => o.Stage != "UA-initial" && o.Workbook["source"].Contains("deposit")))
            {
                if (o.Stage != "Later") e.Add(o.Id + " " + o.Name + ": a deposit good is a Later row");
                else if (o.Status == "implemented") { if (!depositWares.Contains(o.Def.Ware)) e.Add(o.Id + " " + o.Name + ": an active deposit good needs an active mine with its deposit"); }
                else if (!o.Reason.Contains("no bootstrap path") && !o.Reason.Contains("staged until")) e.Add(o.Id + " " + o.Name + ": a deferred deposit good must say 'no bootstrap path' or 'staged until'");
            }
            return e;
        }

        // ---------- reachability ----------
        public static List<string> Reachability(CatalogueDoc d, out List<Step> order)
        {
            var e = new List<string>();
            order = new List<Step>();
            var have = new HashSet<string>();
            var built = new Dictionary<string, int>();   // building id to highest level built
            var objByWare = WareOwners(d);
            int round = 0;
            // round 0: the founder endowment and the environment (forage, water, herbs)
            foreach (var b in Rows.ActiveBuildings(d).Where(b => b.Def.Founder)) { built[b.Id] = 1; order.Add(new Step { Round = 0, Text = "endowment: " + b.Id + " " + b.Name + " (founder building)" }); }
            foreach (var o in Rows.ActiveObjects(d).Where(o => o.Def.Role == "endowment")) { have.Add(o.Def.Ware); order.Add(new Step { Round = 0, Text = "endowment: " + o.Id + " " + o.Name }); }
            foreach (var o in Rows.ActiveObjects(d).Where(o => o.Def.Role == "forage" || o.Def.Role == "water" || o.Def.Role == "remedy"))
            { have.Add(o.Def.Ware); order.Add(new Step { Round = 0, Text = "environment: " + o.Id + " " + o.Name + (o.Def.Role == "water" ? " (fresh-water point)" : " (forage place)") }); }
            var buildings = Rows.ActiveBuildings(d).Where(b => !b.Def.Founder).ToList();
            for (round = 1; round < 40; round++)
            {
                var add = new List<Action>(); var texts = new List<string>();
                foreach (var b in buildings)
                {
                    int have0 = built.TryGetValue(b.Id, out var lv) ? lv : 0;
                    foreach (var l in b.Def.Levels.Where(l => l.Level == have0 + 1))
                        if (l.Materials.All(m => have.Contains(m.Ware)))
                        {
                            var bid = b.Id; int level = l.Level; var cw = l.CollectWare;
                            texts.Add("build " + b.Id + " " + b.Name + " level " + l.Level + (l.Materials.Count == 0 ? " (labour only)" : " (" + string.Join(" + ", l.Materials.Select(m => m.Count + " " + m.Ware)) + ")"));
                            add.Add(() => built[bid] = level);
                            if (cw != null && !have.Contains(cw) && level == 1) { texts.Add("collect " + cw + " at " + b.Id + " (" + objByWare[cw].Id + " " + objByWare[cw].Name + ")"); add.Add(() => have.Add(cw)); }
                        }
                }
                foreach (var b in buildings.Concat(Rows.ActiveBuildings(d).Where(x => x.Def.Founder)))
                {
                    if (!built.ContainsKey(b.Id)) continue;
                    foreach (var r in b.Def.Recipes)
                        if (r.Inputs.All(q => have.Contains(q.Ware)) && r.Outputs.Any(q => !have.Contains(q.Ware)))
                        {
                            var outs = r.Outputs.Select(q => q.Ware).ToList();
                            texts.Add("craft " + r.Name + " at " + b.Id + " (" + string.Join(" + ", r.Inputs.Select(q => q.Count + " " + q.Ware)) + ")");
                            add.Add(() => { foreach (var w in outs) have.Add(w); });
                        }
                }
                foreach (var o in Rows.ActiveObjects(d).Where(o => o.Def.ByproductOf != null && !have.Contains(o.Def.Ware)))
                {
                    var parent = d.Objects.First(p => p.Id == o.Def.ByproductOf);
                    if (have.Contains(parent.Def.Ware)) { var w = o.Def.Ware; texts.Add("by-product " + o.Id + " " + o.Name + " (of " + parent.Id + " " + parent.Name + ")"); add.Add(() => have.Add(w)); }
                }
                // D30 catalogue B: a living animal captured alive (a Capture row on a RawNode) from a raw node of a had ware, at a built collector, with water
                // in a carried vessel
                bool vessel = have.Contains("Water") && Rows.ActiveObjects(d).Any(v => IsVessel(v.Def) && have.Contains(v.Def.Ware));
                foreach (var o in Rows.ActiveObjects(d).Where(o => !have.Contains(o.Def.Ware)))
                    foreach (var i in o.Def.Interactions.Where(i => i.Target == "RawNode"))
                        foreach (var x in i.Effects.Where(x => x.Kind == "Capture"))
                        {
                            var raw = d.Objects.FirstOrDefault(r => r.Id == i.TargetCat);
                            string at = Generator.Str(x.C);
                            if (!vessel || raw?.Def == null || !have.Contains(raw.Def.Ware) || at == null || !built.ContainsKey(at)) continue;
                            var w = o.Def.Ware; texts.Add("capture " + o.Id + " " + o.Name + " alive at " + at + " (from " + raw.Id + ", water in a vessel)"); add.Add(() => have.Add(w));
                        }
                if (add.Count == 0) break;
                foreach (var t in texts.Distinct()) order.Add(new Step { Round = round, Text = t });
                foreach (var a in add) a();
            }
            foreach (var o in Rows.ActiveObjects(d)) if (!have.Contains(o.Def.Ware)) e.Add(o.Id + " " + o.Name + " is not reachable from labour-only L1 shelters, forage, dice raws and the endowment");
            foreach (var b in buildings)
            {
                int top = b.Def.Levels.Count;
                if (!built.TryGetValue(b.Id, out var lv) || lv < top) e.Add(b.Id + " " + b.Name + " level " + (lv + 1) + " is not reachable");
            }
            return e;
        }

        // ---------- no ownership wording and fix codes ----------
        public static List<string> Wording(CatalogueDoc d)
        {
            var e = new List<string>();
            foreach (var r in d.Objects.Cast<RowBase>().Concat(d.Buildings))
            {
                bool active = r is ObjectRow o ? Rows.IsActive(o, o.Def) : Rows.IsActive(r, ((BuildingRow)r).Def);
                if (!active) continue;
                // the workbook's own cell text is kept for traceability only; everything else is active text and field names
                string json = JsonSerializer.Serialize(r is ObjectRow oo ? (object)new { oo.Id, oo.Name, oo.Aliases, oo.Stage, oo.Fix, oo.FixApplied, oo.Corrections, oo.Status, oo.Reason, oo.Def }
                                                                         : new { r.Id, r.Name, r.Aliases, r.Stage, r.Fix, r.FixApplied, r.Corrections, r.Status, r.Reason, ((BuildingRow)r).Def }, Store.Options);
                foreach (Match m in Banned.Matches(json)) e.Add(r.Id + ": active row contains '" + m.Value + "'");
                foreach (var f in r.Fix) if (!r.FixApplied.Contains(f)) e.Add(r.Id + ": fix code " + f + " is not marked applied");
                if (r.Fix.Count != r.Corrections.Count) e.Add(r.Id + ": " + r.Fix.Count + " fix codes but " + r.Corrections.Count + " corrections recorded");
            }
            // a UA row must never have an unresolved fix
            foreach (var r in d.Objects.Cast<RowBase>().Concat(d.Buildings).Where(r => r.Stage == "UA-initial"))
                if (r.Status != "implemented") e.Add(r.Id + ": UA-initial but " + r.Status);
            return e;
        }

        // ---------- needs ----------
        public static Dictionary<int, List<string>> NeedCoverage(CatalogueDoc d, WareTable wares)
        {
            var cov = new Dictionary<int, List<string>>();
            for (int i = 0; i < 12; i++) cov[i] = new List<string>();
            void Scan(string id, IEnumerable<InteractionData> rows)
            {
                foreach (var r in rows) foreach (var f in r.Effects) foreach (var ch in Spec.ReliefChannels(f, d, wares)) if (!cov[ch].Contains(id)) cov[ch].Add(id);
            }
            foreach (var o in Rows.ActiveObjects(d)) Scan(o.Id, o.Def.Interactions);
            foreach (var b in Rows.ActiveBuildings(d)) Scan(b.Id, b.Def.Interactions);
            return cov;
        }

        public static List<string> Needs(CatalogueDoc d, WareTable wares)
        {
            var e = new List<string>();
            var cov = NeedCoverage(d, wares);
            foreach (var n in d.Needs)
                if (cov[n.Channel].Count == 0 && string.IsNullOrEmpty(n.ReliefSource)) e.Add("need " + n.Name + ": no UA relief row and no named non-catalogue source");
            return e;
        }

        // ---------- the join with the manifest ----------
        public static List<string> ManifestJoin(CatalogueDoc d, string manifestPath)
        {
            var e = new List<string>();
            var om = Manifest.Parse(manifestPath, "OBJ"); var bm = Manifest.Parse(manifestPath, "BLD");
            if (om.Count != d.Objects.Count) e.Add("manifest has " + om.Count + " objects, catalogue " + d.Objects.Count);
            if (bm.Count != d.Buildings.Count) e.Add("manifest has " + bm.Count + " buildings, catalogue " + d.Buildings.Count);
            void Join(List<ManifestRow> m, IList<RowBase> rows)
            {
                for (int i = 0; i < Math.Min(m.Count, rows.Count); i++)
                {
                    var a = m[i]; var r = rows[i];
                    if (a.Id != r.Id) e.Add(a.Id + ": id " + r.Id);
                    if (a.Name != r.Name) e.Add(a.Id + ": name '" + a.Name + "' vs '" + r.Name + "'");
                    if (a.WorkbookRow != r.WorkbookRow) e.Add(a.Id + ": workbook row " + a.WorkbookRow + " vs " + r.WorkbookRow);
                    if (a.Stage != r.Stage) e.Add(a.Id + ": stage " + a.Stage + " vs " + r.Stage);
                    if (a.Fix != string.Concat(r.Fix)) e.Add(a.Id + ": fix '" + a.Fix + "' vs '" + string.Concat(r.Fix) + "'");
                }
            }
            Join(om, d.Objects.Cast<RowBase>().ToList());
            Join(bm, d.Buildings.Cast<RowBase>().ToList());
            return e;
        }

        /// <summary>UB and Later objects whose workbook inputs name reed, seeds or deposits: the unresolved bootstrap dependencies.</summary>
        public static List<string> UnresolvedDependencies(CatalogueDoc d)
        {
            var l = new List<string>();
            foreach (var r in d.Objects.Cast<RowBase>().Concat(d.Buildings).Where(r => r.Stage != "UA-initial"))
            {
                string src = r is ObjectRow ? r.Workbook["source"] : r.Workbook["cost"];
                var miss = Importer.MissingInputs(src);
                var keys = miss.Where(m => m == "reed" || m == "wheat seed" || m == "seed plants" || m.EndsWith("deposit")).ToList();
                if (r is ObjectRow && r.Workbook["source"].Contains("deposit")) keys.Add("finite deposit");
                if (r.Name.EndsWith("Mine", StringComparison.Ordinal)) keys.Add("finite deposit");
                if (keys.Count > 0) l.Add(r.Id + " " + r.Name + " (" + r.Stage + "): " + string.Join(", ", keys.Distinct()));
            }
            return l;
        }
    }
}
