using System.Collections.Generic;

namespace God.Sim.Unified
{
    /// <summary>
    /// P2-3 (design docs/unification/catalogue/P2_TIERS_DESIGN.md 5.1): one crop growing on a plot of a Field building (OWNER UN3b).
    /// Planted at <see cref="Planted"/> from <see cref="Recipe"/> (a recipe with GrowTicks), ripe from <see cref="Ripe"/> on (pure
    /// elapsed time: nobody works while it grows); <see cref="Tends"/> the days it was tended (the last at <see cref="LastTend"/>).
    /// A crop is a plant in the ground, not a lot: its seed was consumed at planting, its harvest is produced at harvest.
    /// </summary>
    public sealed class CropRec
    {
        public int Building;
        public byte Plot;
        public ushort Recipe;
        public long Planted, Ripe, LastTend;
        public byte Tends;

        public void AddTo(ref StateHasher h) { h.Add(Building); h.Add(Plot); h.Add(Recipe); h.Add(Planted); h.Add(Ripe); h.Add(LastTend); h.Add(Tends); }
    }

    /// <summary>P2-3: the crops (saved; public list sorted by (Building, Plot)), hashed at the end of UN3b's slot only when any exists.</summary>
    public sealed partial class UnifiedState
    {
        /// <summary>By (building, plot).</summary>
        public List<CropRec> Crops = new List<CropRec>();

        /// <summary>Appends the crops to UN3b's hash slot; nothing while there is none (so every world without a crop hashes as before).</summary>
        private void AddCropsTo(ref StateHasher h)
        {
            if (Crops.Count == 0) return;
            h.Add(0x43524F50); // "CROP"
            h.Add(Crops.Count); foreach (var x in Crops) x.AddTo(ref h);
        }
    }
}
