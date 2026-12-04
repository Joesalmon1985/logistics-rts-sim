namespace God.Sim.Unified
{
    /// <summary>
    /// D28 WP4 batch 2 (design <c>docs/unification/experiments/D28_PHASE3_DESIGN.md</c> sections 3-5 and the R132/R133 fixes). Each part
    /// sits behind its own switch (<see cref="P3Names"/> bits 8-14); generic over the catalogue rows and the person's own memory; no
    /// physical rule and no percept changes (<c>Percept.StoreShows</c> stays 3).
    /// </summary>
    public sealed partial class HeuristicPolicy
    {
        // ---------------------------------------------------------------- slice 5: ToolSelect

        /// <summary>Slice 5: the carried tool row that shortens this row most (least permille for this target and recipe; ties: catalogue
        /// order); null when no carried tool shortens it. <paramref name="recipe"/> 0: any.</summary>
        private ToolRow BestCarriedTool(TargetKind kind, ushort cat, EffectKind effect, ushort recipe, out int permille)
        {
            ToolRow best = null; permille = 1000;
            foreach (var t in Means.ToolRows)
            {
                if (t.Kind != kind || t.Cat != cat || t.Effect != effect || Carried(t.Tool) <= 0) continue;
                int pm = Resolver.ToolPermille(InteractionBook.Default, t.Row, t.Tool, 1, cat, recipe); // the multiplier for this target and recipe
                if (pm < permille) { permille = pm; best = t; }
            }
            return best;
        }

        /// <summary>Slice 5: a use of the row at the remembered building, with the best carried tool when one shortens it (the tool row,
        /// the tool as source); else the empty-hand row. <paramref name="baseTicks"/>: the row's or the recipe's ticks.</summary>
        private HPlanStep ToolUse(int mem, InteractionDef row, ushort cat, ushort recipe, int walk, int baseTicks, int depth, string why)
        {
            if (ToolSelect && row != null && row.Effects.Count > 0)
            {
                var tr = BestCarriedTool(TargetKind.Building, cat, row.Effects[0].Kind, recipe, out int pm);
                if (tr != null) return UseOf(mem, tr.Row, tr.Tool, walk + baseTicks * pm / 1000, depth, why + " with " + tr.Tool);
            }
            return UseOf(mem, row, Ware.None, walk + baseTicks, depth, why);
        }

        // ---------------------------------------------------------------- slice 4: StoreVisible

        /// <summary>Slice 4: walking nodes a store that would hide the ware costs more (its fresh sighting shows 3 other wares).</summary>
        public int StoreHideNodes = 6;

        /// <summary>Slice 4: the deposit cost term for store <paramref name="x"/>: 0 when the ware stays in sight there (shown already, or
        /// fewer than 3 wares shown, or no fresh sighting), else <see cref="StoreHideNodes"/> x 7 (it would lie unseen behind 3 others).</summary>
        private int HidePenalty(in HMemory x, Ware w, long tick)
        {
            if (!StoreVisible || x.ShowSeen <= 0 || tick - x.ShowSeen > StoreBeliefTicks) return 0;
            if (SeenSlot(in x, w, tick) > 0) return -7; // already there: one more joins it in sight
            return x.Show0 != Ware.None && x.Show1 != Ware.None && x.Show2 != Ware.None ? StoreHideNodes * 7 : 0;
        }

        /// <summary>Slice 4: its own harvest taken: the crop's outputs lie in the field's output bin, first in a take's order (what it knows
        /// from its own act; the sighting is dated now, as one seen from within reach).</summary>
        private void HarvestSeen(int mem, RecipeDef crop, long tick)
        {
            if (!StoreVisible || mem < 0 || crop == null) return;
            var x = _m.Memory[mem];
            var a = new Ware[3]; int n = 0;
            foreach (var o in crop.Outputs) if (n < 3 && System.Array.IndexOf(a, o.Ware) < 0) a[n++] = o.Ware;
            // what it saw there before keeps the slots left (the output bin comes first in a take's order)
            Ware[] old = { x.Show0, x.Show1, x.Show2 };
            foreach (var w in old) if (n < 3 && w != Ware.None && System.Array.IndexOf(a, w) < 0) a[n++] = w;
            x.Show0 = a[0]; x.Show1 = a[1]; x.Show2 = a[2]; x.ShowSeen = tick; x.Empty = false;
            _m.Memory[mem] = x;
        }

        // ---------------------------------------------------------------- slice 6: WaterCarry

        /// <summary>Slice 6: the depth at which a vessel for water is planned: a vessel is filled, not used up, so with
        /// <see cref="WaterCarry"/> it is a means at the water's own depth (off: one level deeper, as before).</summary>
        private int VesselDepth(int depth) => WaterCarry || BreadPlan ? depth : depth + 1;

        // ---------------------------------------------------------------- R132/R133 fixes

        /// <summary>TendWorth: an own crop growing where a tend is due is worth the walk when the yield one tend adds (output units per
        /// tend x what a unit is worth to it) is at least the walk there and back plus the tend (as value, <see cref="LabourPerValue"/>).
        /// A unit is worth its growing cost, or its share of the value now of a made ware whose known recipe takes it (the most).</summary>
        private bool TendWorthIt(int mem, DesignMeans d)
        {
            if (d.TendRow == null || d.Crop == null) return false;
            int need = d.TendRow.Effects.Count > 0 ? d.TendRow.Effects[0].A : 0;
            if (need <= 0) return false;
            long gain = 0;
            foreach (var o in d.Crop.Outputs)
            {
                if (IsCropInput(d.Crop, o.Ware)) continue;
                int per = o.Count / (1 + need); // units one tend adds (the yield n = count x (1 + tends) / (1 + need))
                int c = CropCost(o.Ware);
                var users = CropUsers(o.Ware);
                if (users != null)
                    foreach (var pr in users)
                    {
                        if (!KnowsRecipe(pr.Recipe)) continue;
                        int takes = 0;
                        foreach (var q in pr.Recipe.Inputs) if (q.Ware == o.Ware) takes += q.Count;
                        int gv = GoodValue(pr.Ware);
                        if (takes > 0 && gv / takes > c) c = gv / takes;
                    }
                gain += (long)per * (c > 0 ? c : 1);
            }
            int lpv = LabourPerValue > 0 ? LabourPerValue : 1;
            long cost = ((long)_g.Distance(_p.Node, _m.Memory[mem].Node) * 2 * 7 + d.TendRow.Ticks) / lpv;
            return gain >= cost;
        }
    }
}
