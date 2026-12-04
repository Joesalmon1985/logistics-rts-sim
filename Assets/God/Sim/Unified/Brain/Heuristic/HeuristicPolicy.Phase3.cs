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
        public static readonly ReadOnlyArray<string> P3Names = new ReadOnlyArray<string>("CropRoute", "SeedFetch", "NestedMakes", "BetterTools", "CropDemand", "GrowFrame", "CropChains", "FoodAhead");

        /// <summary>The switches as a mask (bit i = <see cref="P3Names"/>[i]).</summary>
        public int P3Mask
        {
            get
            {
                bool[] v = { CropRoute, SeedFetch, NestedMakes, BetterTools, CropDemand, GrowFrame, CropChains, FoodAhead };
                int m = 0;
                for (int i = 0; i < v.Length; i++) if (v[i]) m |= 1 << i;
                return m;
            }
            set
            {
                CropRoute = (value & 1) != 0; SeedFetch = (value & 2) != 0; NestedMakes = (value & 4) != 0; BetterTools = (value & 8) != 0;
                CropDemand = (value & 16) != 0; GrowFrame = (value & 32) != 0; CropChains = (value & 64) != 0; FoodAhead = (value & 128) != 0;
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
    }
}
