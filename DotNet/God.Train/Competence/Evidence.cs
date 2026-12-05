using System;
using System.Collections.Generic;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;

namespace God.Train.Competence
{
    /// <summary>
    /// D30 WP6: what a run actually did with catalogue rows, from events only (read-only), for the row audit. Only the actors
    /// <see cref="Who"/> accepts count: one person in the individual tier, anyone in the community and settlement tiers.
    /// <list type="bullet">
    /// <item>Recipes: completed recipe ids (workstation recipes, and crop recipes when harvested). Planted: crop recipes planted.</item>
    /// <item>Made: wares produced by an actor (crafted, harvested, collected, foraged, gathered, water drawn).</item>
    /// <item>Used: wares eaten, drunk, consumed as a recipe input, equipped, the source of an accepted USE, or a tool of a completed
    /// interaction, consumed by treatment, washing or wear, installed as a fixture or used as an installed fixture. Stored: wares deposited into a building's store.</item>
    /// <item>Buildings: designs an actor completed an accepted interaction at. Placed and Completed: designs of sites placed and completed
    /// (level 1) and of upgrades placed and completed (level 2 and up, as "BLD-xxx L2").</item>
    /// </list>
    /// </summary>
    public sealed class Evidence
    {
        public SortedSet<int> Recipes = new SortedSet<int>(), Planted = new SortedSet<int>();
        public SortedSet<string> Made = new SortedSet<string>(StringComparer.Ordinal), Used = new SortedSet<string>(StringComparer.Ordinal), Stored = new SortedSet<string>(StringComparer.Ordinal);
        public SortedSet<string> Buildings = new SortedSet<string>(StringComparer.Ordinal), Placed = new SortedSet<string>(StringComparer.Ordinal), Completed = new SortedSet<string>(StringComparer.Ordinal);
        [Newtonsoft.Json.JsonIgnore] public Func<int, bool> Who = _ => true;
        private readonly Dictionary<int, string> _sites = new Dictionary<int, string>();
        private readonly Dictionary<int, Ware> _fixtures = new Dictionary<int, Ware>();

        public void OnEvent(GodState s, SimEvent e)
        {
            switch (e)
            {
                case RecipeCompleted rc when Who(rc.Actor): Recipes.Add(rc.Recipe); break;
                case CropPlanted cp when Who(cp.Actor): Planted.Add(cp.Recipe); break;
                case CropHarvested ch when Who(ch.Actor):
                    Recipes.Add(ch.Recipe);
                    foreach (var r in Catalogue.Recipes) if (r.Id == ch.Recipe) foreach (var q in r.Outputs) Made.Add(q.Ware.ToString());
                    break;
                case Produced p when p.Count > 0 && p.Npc != 0 && Who(p.Npc) && (p.Reason == ProduceReason.Crafted || p.Reason == ProduceReason.Collected || p.Reason == ProduceReason.Foraged
                    || p.Reason == ProduceReason.HandGathered || p.Reason == ProduceReason.Drawn):
                    Made.Add(p.Ware.ToString()); break;
                case Consumed c when c.Count > 0 && c.Npc != 0 && Who(c.Npc) && (c.Reason == ConsumeReason.Eaten || c.Reason == ConsumeReason.Drunk || c.Reason == ConsumeReason.ProcessInput || c.Reason == ConsumeReason.Built
                    || c.Reason == ConsumeReason.Treatment || c.Reason == ConsumeReason.Washed || c.Reason == ConsumeReason.Wear):
                    Used.Add(c.Ware.ToString()); break;
                case Equipped eq when Who(eq.Actor): Used.Add(((Ware)eq.Ware).ToString()); break;
                case ControlApplied ca when ca.Control == Prim.Use && ca.Status == MotorStatus.Accepted && Who(ca.Actor) && ca.Ware != 0: Used.Add(((Ware)ca.Ware).ToString()); break;
                case InteractionCompleted ic when ic.Status == MotorStatus.Accepted && Who(ic.Actor):
                    if (ic.Tool != Ware.None) Used.Add(ic.Tool.ToString());
                    if (ic.TargetKind == God.Sim.Unified.TargetKind.Fixture && _fixtures.TryGetValue(ic.Target, out var fw)) Used.Add(fw.ToString());
                    if (ic.TargetKind == God.Sim.Unified.TargetKind.WaterPoint) // a building's water point (a well) is that building's use
                        foreach (var wp in s.Unification.WaterPoints)
                            if (wp.Id == ic.Target && wp.Building != 0) { var wb = God.Sim.Unified.Buildings.ById(s.Unification, wp.Building); if (wb != null) Buildings.Add(CatId.Code(wb.Cat)); }
                    if (ic.TargetKind == God.Sim.Unified.TargetKind.Building) { var b = God.Sim.Unified.Buildings.ById(s.Unification, ic.Target); if (b != null) Buildings.Add(CatId.Code(b.Cat)); }
                    break;
                case FixtureInstalled fi:
                    _fixtures[fi.Lot] = fi.Ware;
                    if (Who(fi.Actor)) Used.Add(fi.Ware.ToString());
                    break;
                case Deposited dp when Who(dp.Actor): Stored.Add(dp.Ware.ToString()); break;
                case SitePlaced sp when Who(sp.Founder):
                    {
                        string k = CatId.Code(sp.Design) + (sp.Level > 1 ? " L" + sp.Level : "");
                        Placed.Add(k); _sites[sp.Site] = k; break;
                    }
                case SiteCompleted sc:
                    if (_sites.TryGetValue(sc.Site, out var key)) Completed.Add(key);
                    else if (Who(sc.Founder)) { var b = God.Sim.Unified.Buildings.ById(s.Unification, sc.Building); if (b != null) Completed.Add(CatId.Code(b.Cat) + (b.Level > 1 ? " L" + b.Level : "")); }
                    break;
            }
        }
    }
}
