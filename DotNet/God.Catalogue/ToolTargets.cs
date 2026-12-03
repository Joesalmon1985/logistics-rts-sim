using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace God.Catalogue
{
    /// <summary>
    /// P2-4 (P2_TIERS_DESIGN 3.1): tool multipliers with catalogue targets. A multiplier's optional <c>targets</c> list names where it
    /// applies: "BLD-nnn" (a building: its rows), "OBJ-nnn" (a raw or forage object: the rows that target it), a recipe id written as
    /// digits ("1029": the station's work rows, and the multiplier applies only while that recipe is selected) or "*" (every row with
    /// that effect; the multiplier's target is 0). The generator emits one <c>ToolMul</c> per target and, for every such source row
    /// (empty hand, containing the effect) where no row of that tool exists yet, a clone of the row with <c>Source Tool</c> = the tool,
    /// appended to the end of the declaring definition's rows (so a slot-0 USE and every existing row keep their order).
    /// The expansion works on a copy: catalogue.json and the catalogue hash are unchanged by it.
    /// </summary>
    public static class ToolTargets
    {
        public const string Any = "*";

        /// <summary>The id a target string names (building or object CatId, recipe id; 0 for "*"), or -1 when it names nothing active.</summary>
        public static int Resolve(CatalogueDoc d, string t)
        {
            if (t == Any) return 0;
            if (t != null && t.Length > 0 && t.All(char.IsDigit))
            {
                int id = int.Parse(t, CultureInfo.InvariantCulture);
                return Rows.ActiveBuildings(d).Any(b => b.Def.Recipes.Any(r => r.Id == id)) ? id : -1;
            }
            var o = Rows.ActiveObjects(d).FirstOrDefault(x => x.Id == t);
            if (o != null) return o.CatId;
            var b2 = Rows.ActiveBuildings(d).FirstOrDefault(x => x.Id == t);
            return b2 != null ? b2.CatId : -1;
        }

        /// <summary>The (declaring definition's rows, row) pairs a target's multiplier clones: empty-hand rows containing the effect.</summary>
        static IEnumerable<(List<InteractionData> Owner, InteractionData Row)> SourceRows(CatalogueDoc d, string t, string effect)
        {
            bool Has(InteractionData i) => i.Source == "EmptyHand" && i.Effects.Any(e => e.Kind == effect);
            var objs = Rows.ActiveObjects(d).ToList();
            var blds = Rows.ActiveBuildings(d).ToList();
            if (t == Any)
            {
                foreach (var o in objs) foreach (var i in o.Def.Interactions.ToList()) if (Has(i)) yield return (o.Def.Interactions, i);
                foreach (var b in blds) foreach (var i in b.Def.Interactions.ToList()) if (Has(i)) yield return (b.Def.Interactions, i);
                yield break;
            }
            if (t.All(char.IsDigit))
            {
                int id = int.Parse(t, CultureInfo.InvariantCulture);
                foreach (var b in blds.Where(b => b.Def.Recipes.Any(r => r.Id == id)))
                    foreach (var i in b.Def.Interactions.ToList()) if (Has(i) && i.TargetCat == b.Id) yield return (b.Def.Interactions, i);
                yield break;
            }
            foreach (var o in objs) foreach (var i in o.Def.Interactions.ToList()) if (Has(i) && i.TargetCat == t) yield return (o.Def.Interactions, i);
            foreach (var b in blds) foreach (var i in b.Def.Interactions.ToList()) if (Has(i) && i.TargetCat == t) yield return (b.Def.Interactions, i);
        }

        static bool ToolRowExists(CatalogueDoc d, InteractionData src, string tool) =>
            Rows.ActiveObjects(d).SelectMany(o => o.Def.Interactions).Concat(Rows.ActiveBuildings(d).SelectMany(b => b.Def.Interactions))
                .Any(i => i.Source == "Tool" && Generator.Str(i.SourceArg) == tool && i.Target == src.Target && i.TargetCat == src.TargetCat && i.Slot == src.Slot);

        /// <summary>A copy of the document with the tool rows of every targeted multiplier appended (tools in CatId order, targets in list order).</summary>
        public static CatalogueDoc Expand(CatalogueDoc doc)
        {
            var d = Store.Clone(doc);
            foreach (var tool in Rows.ActiveObjects(d).ToList())
                foreach (var m in tool.Def.ToolMultipliers.Where(x => x.Targets != null))
                    foreach (var t in m.Targets)
                        foreach (var (owner, row) in SourceRows(d, t, m.Effect).ToList())
                        {
                            if (ToolRowExists(d, row, tool.Id)) continue;
                            owner.Add(new InteractionData
                            {
                                Name = row.Name + "-tool-" + tool.Id, Target = row.Target, TargetCat = row.TargetCat, Slot = row.Slot,
                                Source = "Tool", SourceArg = tool.Id, Reach = row.Reach, Ticks = row.Ticks,
                                Effects = row.Effects.Select(e => new EffectData { Kind = e.Kind, A = e.A, B = e.B, C = e.C }).ToList(),
                            });
                        }
            return d;
        }

        /// <summary>The audit: every target resolves to an active row or recipe, and every targeted multiplier has at least one tool row after the expansion.</summary>
        public static List<string> Audit(CatalogueDoc doc)
        {
            var e = new List<string>();
            var x = Expand(doc);
            var rows = Rows.ActiveObjects(x).SelectMany(o => o.Def.Interactions).Concat(Rows.ActiveBuildings(x).SelectMany(b => b.Def.Interactions)).ToList();
            foreach (var tool in Rows.ActiveObjects(doc))
            {
                var df = tool.Def;
                if (df.Uses.HasValue && (df.Uses.Value < 0 || df.Uses.Value > short.MaxValue)) e.Add(tool.Id + ": uses " + df.Uses.Value + " outside 0-32767");
                foreach (var m in df.ToolMultipliers)
                {
                    if (m.Targets == null) continue;
                    if (m.Targets.Count == 0) e.Add(tool.Id + ": " + m.Effect + " multiplier with an empty target list");
                    foreach (var t in m.Targets)
                        if (Resolve(doc, t) < 0) e.Add(tool.Id + ": " + m.Effect + " target " + t + " is no active building, object or recipe");
                    if (!rows.Any(i => i.Source == "Tool" && Generator.Str(i.SourceArg) == tool.Id && i.Effects.Any(k => k.Kind == m.Effect)))
                        e.Add(tool.Id + ": its " + m.Effect + " multiplier has no row to apply to");
                }
            }
            return e;
        }

        /// <summary>The generated <c>ToolMul</c> entries of one multiplier: one per target (0 for none or "*").</summary>
        public static IEnumerable<int> TargetIds(CatalogueDoc d, ToolMulData m)
        {
            if (m.Targets == null || m.Targets.Count == 0 || m.Targets.Contains(Any)) { yield return 0; yield break; }
            foreach (var t in m.Targets)
            {
                int id = Resolve(d, t);
                if (id < 0) throw new InvalidOperationException("tool target " + t + " names nothing active");
                yield return id;
            }
        }
    }
}
