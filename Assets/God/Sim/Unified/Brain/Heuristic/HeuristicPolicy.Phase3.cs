using System.Collections.Generic;

namespace God.Sim.Unified
{
    /// <summary>
    /// D28 WP4 (Phase 3 productive intelligence, design <c>docs/unification/experiments/D28_PHASE3_DESIGN.md</c>): the Phase 3 switches as one
    /// bit mask (the runner's <c>--p3 hex</c>) and the foraging-only food arm (<c>--food-mode forage</c>, lead ruling D: food from foraging
    /// only, everything else unchanged). Each planning ability added in D28 sits behind its own switch so pins and A/B arms stay possible.
    /// </summary>
    public sealed partial class HeuristicPolicy
    {
        /// <summary>D28 bits of the <c>--p3</c> mask, in this order (bit 0 first).</summary>
        public static readonly ReadOnlyArray<string> P3Names = new ReadOnlyArray<string>("CropRoute", "SeedFetch", "NestedMakes", "BetterTools", "CropDemand", "GrowFrame", "CropChains", "FoodAhead",
            "WaterCarry", "StoreVisible", "ToolSelect", "RipeCleared", "PlotOccupied", "TendWorth", "FieldReach");

        /// <summary>The switches as a mask (bit i = <see cref="P3Names"/>[i]).</summary>
        public int P3Mask
        {
            get
            {
                bool[] v = { CropRoute, SeedFetch, NestedMakes, BetterTools, CropDemand, GrowFrame, CropChains, FoodAhead, WaterCarry, StoreVisible, ToolSelect, RipeCleared, PlotOccupied, TendWorth, FieldReach };
                int m = 0;
                for (int i = 0; i < v.Length; i++) if (v[i]) m |= 1 << i;
                return m;
            }
            set
            {
                CropRoute = (value & 1) != 0; SeedFetch = (value & 2) != 0; NestedMakes = (value & 4) != 0; BetterTools = (value & 8) != 0;
                CropDemand = (value & 16) != 0; GrowFrame = (value & 32) != 0; CropChains = (value & 64) != 0; FoodAhead = (value & 128) != 0;
                WaterCarry = (value & 256) != 0; StoreVisible = (value & 512) != 0; ToolSelect = (value & 1024) != 0; RipeCleared = (value & 2048) != 0;
                PlotOccupied = (value & 4096) != 0; TendWorth = (value & 8192) != 0; FieldReach = (value & 16384) != 0;
            }
        }

        /// <summary>D28 slice 1: plant when a valued recipe the person knows needs the crop's output (not only when hungry).</summary>
        public bool CropDemand;
        /// <summary>D28 slice 1: planting is a goal-stack frame that lays out each crop input (one at a time, fetched as any input), then plants.</summary>
        public bool GrowFrame;
        /// <summary>D28 slice 2: a crop's output is a ware the person can come by (a field it knows and the seed), harvested when obtained.</summary>
        public bool CropChains;
        /// <summary>D28 slice 3: food that keeps is worth making up to the person's own one-day consumption.</summary>
        public bool FoodAhead;
        /// <summary>D28 batch 2, slice 6: a water vessel is a durable means of water (filled, not used up), planned at the water's own depth.</summary>
        public bool WaterCarry;
        /// <summary>D28 batch 2, slice 4: deposit where the ware stays in sight (the store's last sighting shows it or room among its 3 shown
        /// wares); and its own harvest's outputs are remembered lying in the field's output bin.</summary>
        public bool StoreVisible;
        /// <summary>D28 batch 2, slice 5: the carried tool that shortens a row most, at every row (collection, site labour, recipe work, plant, harvest).</summary>
        public bool ToolSelect;
        /// <summary>D28 batch 2 (R132 fix): its own harvest taken ends its ripe belief there (no retry of a stale "ripe").</summary>
        public bool RipeCleared;
        /// <summary>D28 batch 2 (R133 fix): a plant refused Full remembers the field occupied for a growing time (until its own harvest there).</summary>
        public bool PlotOccupied;
        /// <summary>D28 batch 2: walk back to tend its own growing crop when a tend is due and the yield it adds is worth the walk.</summary>
        public bool TendWorth;
        /// <summary>D28 batch 2: a remembered field grows its output for chain planning up to <see cref="FieldReachRange"/> nodes away (not only <c>CropRange</c>).</summary>
        public bool FieldReach;
        public int FieldReachRange = 36;

        /// <summary>D28 arm F (lead ruling D): no Make intention for a food that some recipe makes and no crop intention; foraging, drinking,
        /// building, collecting and making anything else are unchanged. Off (false) in every default run.</summary>
        public bool ForageOnlyFood;

        /// <summary>A food a recipe makes (not a forage food): the food the foraging arm never makes.</summary>
        private bool MadeFood(Ware w) => Means.Foods.Contains(w) && !Means.ForageFoods.Contains(w);

        /// <summary>D28 diagnostics (not state, not hashed): refusals of the person's own crop uses, by "effect:status".</summary>
        public readonly SortedDictionary<string, long> CropRefused = new SortedDictionary<string, long>(System.StringComparer.Ordinal);

        private void NoteCropRefused(EffectKind eff, MotorStatus st)
        {
            string k = eff + ":" + st;
            CropRefused[k] = CropRefused.TryGetValue(k, out long n) ? n + 1 : 1;
        }

        /// <summary>D28 batch 2 diagnostics (not state, not hashed; <see cref="Ware.None"/> = off): the ware whose Make candidacy
        /// <see cref="MakeProbe"/> explains, by the first gate that drops it (and, when infeasible, each producer's missing part).</summary>
        public Ware ProbeWare;
        public readonly SortedDictionary<string, long> MakeProbe = new SortedDictionary<string, long>(System.StringComparer.Ordinal);

        private void NoteProbe(string k, long by = 1) => MakeProbe[k] = MakeProbe.TryGetValue(k, out long n) ? n + by : by;

        /// <summary>Why no producer of <paramref name="w"/> is feasible: per producer, the first missing part (recipe, station, input).</summary>
        private void ProbeInfeasible(Ware w)
        {
            foreach (var pr in Means.Producers(w))
            {
                if (pr.Effect != EffectKind.RecipeWork) continue;
                string id = "r" + pr.Recipe.Id + " ";
                if (!KnowsRecipe(pr.Recipe)) { NoteProbe(id + "unknown recipe"); continue; }
                if (!StationReachable(pr.Cat)) { NoteProbe(id + "station " + pr.Cat + " not reachable"); continue; }
                int miss = 0;
                foreach (var q in pr.Recipe.Inputs)
                {
                    if (WareKnown(q.Ware, 0)) continue;
                    miss++;
                    NoteProbe(id + "input " + q.Ware + " unknown");
                    foreach (var fp in Means.Producers(q.Ware))
                        if (fp.Effect == EffectKind.Fill)
                        {
                            NoteProbe(id + "  " + q.Ware + (Known(fp.Kind, fp.Cat) < 0 ? ": no point remembered" : ": point remembered, no vessel known"));
                            NoteProbe(id + "    vessel " + fp.Vessel + " known at depth 0/1: " + WareKnown(fp.Vessel, 0) + "/" + WareKnown(fp.Vessel, 1));
                            foreach (var vp in Means.Producers(fp.Vessel))
                                if (vp.Effect == EffectKind.RecipeWork)
                                {
                                    string vs = KnowsRecipe(vp.Recipe) ? StationReachable(vp.Cat) ? "station ok" : "station " + vp.Cat + " not reachable" : "recipe unknown";
                                    foreach (var vq in vp.Recipe.Inputs) vs += " " + vq.Ware + (WareKnown(vq.Ware, 1) ? "+" : WareKnown(vq.Ware, 0) ? "~" : "-");
                                    NoteProbe(id + "    vessel r" + vp.Recipe.Id + " " + vs);
                                }
                        }
                    if (CropFieldFor(q.Ware, (i, d) => true, out _, 200) >= 0)
                        NoteProbe(id + "  " + q.Ware + (CropFieldFor(q.Ware, (i, d) => true, out _) >= 0 ? ": field in range, seed unknown" : ": a field remembered beyond CropRange"));
                }
                NoteProbe(id + "missing inputs " + miss);
            }
        }
    }
}
