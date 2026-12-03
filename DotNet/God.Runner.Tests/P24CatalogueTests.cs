using System.Collections.Generic;
using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Learning;
using God.Sim.Population;
using God.Sim.Unified;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;
using Cat = God.Sim.Unified.Catalogue;
using TargetKind = God.Sim.Unified.TargetKind;
using UBuilding = God.Sim.Unified.Building;

namespace God.Runner.Tests
{
    /// <summary>
    /// P2-4 / QW-B/C catalogue rows (design docs/unification/catalogue/P2_TIERS_DESIGN.md 3.3, 6): tools with catalogue targets, the
    /// iron and gold chain, metal tools, weapons and armour. Per-row mechanics are the generic CatalogueMechanicsTests cases (recipes,
    /// strike and equip rows, every tool multiplier entry); here: the recorded benefit of every tool (labour ticks saved per use against
    /// its acquisition cost, D24-c / D25.19), the combat values, wear of a made tool on a generated tool row, the ore mines, and the
    /// developed-scenario placement of the new buildings (D22.6). Scripted fixture mechanics; no brain is involved.
    /// </summary>
    [Parallelizable(ParallelScope.None)]
    public class P24CatalogueTests
    {
        // ---------------------------------------------------------------- cost model (labour ticks; travel and operating food excluded)

        /// <summary>
        /// The acquisition cost of one unit of a ware in labour ticks: a collected raw costs its empty-hand collect row's ticks, a forage
        /// its forage row's ticks, a made good the cheapest recipe's labour plus its inputs' costs, divided by the units it yields. Travel,
        /// transport, operating food and construction of the stations are excluded (recorded as such).
        /// </summary>
        static int Cost(Ware w, Dictionary<Ware, int> memo, HashSet<Ware> open)
        {
            if (memo.TryGetValue(w, out int c)) return c;
            if (!open.Add(w)) return int.MaxValue / 4;
            int best = int.MaxValue / 4;
            var o = InteractionBook.Default.OfWare(w);
            if (o != null)
                foreach (var r in Cat.Objects.SelectMany(x => x.Interactions))
                    if (r.Source == SourceReq.EmptyHand && r.Effects.Count > 0 && (r.Effects[0].Kind == EffectKind.CollectRaw || r.Effects[0].Kind == EffectKind.Forage) && r.Effects[0].A == (short)w)
                        best = System.Math.Min(best, r.Ticks / System.Math.Max(1, (int)r.Effects[0].B));
            foreach (var r in Cat.Recipes)
            {
                var outQ = r.Outputs.FirstOrDefault(q => q.Ware == w);
                if (outQ.Count <= 0) continue;
                long sum = r.LabourTicks;
                foreach (var q in r.Inputs) sum += (long)q.Count * Cost(q.Ware, memo, open);
                best = (int)System.Math.Min(best, sum / outQ.Count);
            }
            open.Remove(w);
            memo[w] = best;
            return best;
        }

        [Test]
        public void ToolBenefit_TicksSavedPerUse_AgainstAcquisitionCost_PaysBackWithinItsUses()
        {
            var memo = new Dictionary<Ware, int>(); var book = InteractionBook.Default;
            var lines = new List<string>();
            int checkedTools = 0;
            foreach (var o in Cat.Objects.Where(x => x.ToolMultiplier.Count > 0))
            {
                int cost = Cost(o.Ware, memo, new HashSet<Ware>());
                var rows = Cat.Objects.SelectMany(x => x.Interactions).Concat(Cat.Buildings.SelectMany(x => x.Interactions)).Where(r => r.Source == SourceReq.Tool && r.SourceArg == o.CatId).ToList();
                int minSave = int.MaxValue, maxSave = 0, uses = 0;
                foreach (var r in rows)
                {
                    bool recipeRow = r.Ticks == 0 && r.Effects.Count > 0 && r.Effects[0].Kind == EffectKind.RecipeWork;
                    var recipes = recipeRow ? Cat.Building(r.TargetCat).Recipes.Select(x => (x.Id, x.LabourTicks)).ToList() : new List<(ushort, int)> { (0, r.Ticks) };
                    foreach (var (rid, b) in recipes)
                    {
                        int with = Resolver.ToolTicks(book, r, o.Ware, 1, r.TargetCat, rid, b);
                        if (with >= b) continue; // not a target of this tool (another recipe of the station)
                        minSave = System.Math.Min(minSave, b - with); maxSave = System.Math.Max(maxSave, b - with); uses++;
                    }
                }
                if (uses == 0) continue; // a strike-only object
                Assert.Greater(minSave, 0, CatId.Code(o.CatId));
                int payback = (cost + minSave - 1) / minSave;
                string life = o.Uses > 0 ? (o.Uses * (long)minSave - cost) + " ticks net over " + o.Uses + " uses (at the smallest saving)" : "no wear (0 uses): unbounded";
                lines.Add(CatId.Code(o.CatId) + " " + o.Ware + ": cost " + cost + " ticks; saves " + minSave + "-" + maxSave + " ticks per use on " + uses + " row/recipe targets; payback " + payback + " uses; " + life);
                if (o.Uses > 0) Assert.Less(payback, o.Uses, CatId.Code(o.CatId) + ": pays back within its uses (positive return, D24-c)");
                checkedTools++;
            }
            foreach (var l in lines) TestContext.WriteLine(l);
            Assert.GreaterOrEqual(checkedTools, 5, "stone tools + P2-4 tools");
        }

        [Test]
        public void CombatValues_WeaponsOffensive_ArmourDefensive_Recorded()
        {
            var book = InteractionBook.Default; int dmg = new SimTuning().Unification.UN8.DamagePerAttack;
            foreach (var o in Cat.Objects)
            {
                bool arm = o.Interactions.Any(r => r.TargetKind == TargetKind.Self && r.Effects.Count > 0 && r.Effects[0].Kind == EffectKind.Equip);
                if (!arm && o.StrikeAttack == 0) continue;
                var slot = EquipHandler.SlotOf(book, o.Ware);
                if (arm && o.Defence > 0) Assert.AreEqual(WornSlot.Defensive, slot, CatId.Code(o.CatId));
                if (arm && o.Defence == 0 && o.StrikeAttack > 0) Assert.AreEqual(WornSlot.Offensive, slot, CatId.Code(o.CatId));
                var strike = o.Interactions.FirstOrDefault(r => r.Effects.Count > 0 && r.Effects[0].Kind == EffectKind.Strike);
                if (strike != null) Assert.AreEqual(o.StrikeAttack, strike.Effects[0].A, CatId.Code(o.CatId) + ": the strike row uses the object's attack");
                int blows = o.StrikeAttack > 0 ? (1000000 + o.StrikeAttack * dmg - 1) / (o.StrikeAttack * dmg) : 0;
                TestContext.WriteLine(CatId.Code(o.CatId) + " " + o.Ware + ": " + (arm ? slot.ToString().ToLowerInvariant() + " slot" : "held only") + ", attack " + o.StrikeAttack
                    + (strike != null ? " reach " + strike.Reach + " (" + strike.Ticks + " ticks)" : "") + (blows > 0 ? ", " + blows + " blows fell an unarmoured body" : "")
                    + (o.Defence > 0 ? ", defence " + o.Defence + " (a bow blow lands " + System.Math.Max(1, Cat.Object(1078).StrikeAttack - o.Defence) + ")" : ""));
            }
            Assert.AreEqual(WornSlot.Offensive, EquipHandler.SlotOf(book, Ware.Bow), "bow (arm row)");
            Assert.AreEqual(WornSlot.Offensive, EquipHandler.SlotOf(book, Ware.Sling), "sling (arm row)");
            Assert.AreEqual(WornSlot.Defensive, EquipHandler.SlotOf(book, Ware.SmallShield), "small shield");
        }
    }
}
