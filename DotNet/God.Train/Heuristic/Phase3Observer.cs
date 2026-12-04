using System;
using System.Collections.Generic;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;

namespace God.Train.Heuristic
{
    /// <summary>
    /// D28 WP4 slice 0 (runner side only; reads events and state, never writes): the Phase 3 measurement fields.
    /// Food work: each living, awake person-tick whose current goal serves food (Relieve hunger, StockFood, Crop, or a Make / Obtain whose
    /// root frame or goal ware is a food) counts, split forage-side (Relieve hunger, StockFood) and chain-side (Make of a food, Crop).
    /// Nutrition: units of food produced (Foraged, HandGathered, Collected = forage; Crafted = made) times the catalogue nutrition, made food
    /// scaled by <c>MadeFoodNutritionPermille</c>; eaten likewise; spoiled units by ware. Water: drawn, drunk, poured, used in recipes, drunk
    /// and washed at points. Tools: completed uses with a carried tool by effect and tool, and units worn out. Crops: planted and harvested
    /// by recipe, rotted units, and the brain's refused crop uses (diagnostics).
    /// </summary>
    public sealed class Phase3Observer
    {
        private readonly GodState _s;
        private readonly HashSet<Ware> _foods, _forage;
        private readonly int _madePm;
        public readonly SortedDictionary<string, long> C = new SortedDictionary<string, long>(StringComparer.Ordinal);

        public Phase3Observer(GodState s)
        {
            _s = s;
            var m = new CatalogueMeans();
            _foods = new HashSet<Ware>(m.Foods); _forage = new HashSet<Ware>(m.ForageFoods);
            _madePm = s.Tuning.Unification.D18.MadeFoodNutritionPermille;
        }

        private void Inc(string k, long by = 1) => C[k] = (C.TryGetValue(k, out long v) ? v : 0) + by;

        private long Nutrition(Ware w, int units)
        {
            var o = Catalogue.OfWare(w);
            long n = o == null ? 0 : (long)o.Nutrition * units;
            return _forage.Contains(w) ? n : n * _madePm / 1000;
        }

        /// <summary>0 not food work, 1 forage-side, 2 chain-side.</summary>
        private int FoodWork(HeuristicMind m)
        {
            switch (m.Goal)
            {
                case HGoal.Relieve: return m.GoalArg == (int)NeedChannel.Hunger ? 1 : 0;
                case HGoal.StockFood: return 1;
                case HGoal.Crop: return 2;
                case HGoal.Make:
                    if (_foods.Contains((Ware)m.GoalArg)) return 2;
                    if (m.Stack.Count > 0 && _foods.Contains(m.Stack[0].Ware)) return 2;
                    return 0;
                default: return 0;
            }
        }

        /// <summary>After each <c>Step(1)</c>.</summary>
        public void Tick(HeuristicPolicy heur)
        {
            if (heur == null) return;
            foreach (var n in _s.Population.Npcs)
            {
                if (!Bodies.IsLivingPerson(n) || n.Action.Asleep) continue;
                var m = heur.MindOf(n.Id); if (m == null) continue;
                Inc("awake_ticks");
                int fw = FoodWork(m);
                if (fw == 1) Inc("food_work_forage_ticks"); else if (fw == 2) Inc("food_work_chain_ticks");
                if (m.Goal == HGoal.Relieve && m.GoalArg == (int)NeedChannel.Thirst) Inc("water_work_ticks");
            }
        }

        public void OnEvent(SimEvent e)
        {
            switch (e)
            {
                case Produced p when p.Count > 0:
                    if (_foods.Contains(p.Ware) && (p.Reason == ProduceReason.Foraged || p.Reason == ProduceReason.HandGathered || p.Reason == ProduceReason.Collected || p.Reason == ProduceReason.Crafted))
                    {
                        bool made = p.Reason == ProduceReason.Crafted && !_forage.Contains(p.Ware);
                        Inc(made ? "nutrition_produced_made" : "nutrition_produced_forage", Nutrition(p.Ware, p.Count));
                        Inc((made ? "units_produced_made " : "units_produced_forage ") + p.Ware, p.Count);
                    }
                    if (p.Ware == Ware.Water && p.Reason == ProduceReason.Drawn) Inc("water_drawn_units", p.Count);
                    break;
                case Consumed c when c.Count > 0:
                    if (_foods.Contains(c.Ware))
                    {
                        bool made = !_forage.Contains(c.Ware);
                        if (c.Reason == ConsumeReason.Eaten) { Inc(made ? "nutrition_eaten_made" : "nutrition_eaten_forage", Nutrition(c.Ware, c.Count)); Inc("units_eaten " + c.Ware, c.Count); }
                        else if (c.Reason == ConsumeReason.Spoiled) { Inc("nutrition_spoiled", Nutrition(c.Ware, c.Count)); Inc("units_spoiled " + c.Ware, c.Count); }
                    }
                    if (c.Ware == Ware.Water && (c.Reason == ConsumeReason.Drunk || c.Reason == ConsumeReason.Poured || c.Reason == ConsumeReason.ProcessInput || c.Reason == ConsumeReason.Spoiled))
                        Inc("water_units_" + c.Reason, c.Count);
                    if (c.Reason == ConsumeReason.Wear) Inc("tool_worn_out " + c.Ware, c.Count);
                    break;
                case WaterUsed wu:
                    Inc(wu.Slot == 0 ? "water_point_drinks" : "water_point_washes");
                    break;
                case InteractionCompleted ic:
                    if (ic.Tool != Ware.None) Inc("tool_use " + ic.Effect + " " + ic.Tool);
                    if (ic.Status == MotorStatus.Accepted && ic.TargetKind == God.Sim.Unified.TargetKind.Building) // D28 batch 3: coverage of building types used
                    {
                        var b = Buildings.ById(_s.Unification, ic.Target);
                        if (b != null) Inc("bld_use " + CatId.Code(b.Cat) + " " + ic.Effect);
                    }
                    break;
                case CropPlanted cp:
                    Inc("crop_planted " + cp.Recipe);
                    break;
                case CropHarvested ch:
                    Inc("crop_harvested " + ch.Recipe); Inc("crop_harvest_units " + ch.Recipe, ch.Outputs);
                    break;
                case CropRotted cr:
                    Inc("crop_rotted_units", cr.Units);
                    break;
            }
        }

        /// <summary>The summary: counters, derived nutrition per food-work tick, and the brain's refused crop uses.</summary>
        public Dictionary<string, object> Summary(HeuristicPolicy heur)
        {
            var d = new Dictionary<string, object>();
            foreach (var kv in C) d[kv.Key] = kv.Value;
            long G(string k) => C.TryGetValue(k, out long v) ? v : 0;
            long ft = G("food_work_forage_ticks"), ct = G("food_work_chain_ticks");
            long np = G("nutrition_produced_forage"), nm = G("nutrition_produced_made");
            d["nutrition_per_food_work_tick_permille"] = ft + ct > 0 ? (np + nm) * 1000 / (ft + ct) : 0;
            d["forage_nutrition_per_forage_tick_permille"] = ft > 0 ? np * 1000 / ft : 0;
            d["made_nutrition_per_chain_tick_permille"] = ct > 0 ? nm * 1000 / ct : 0;
            if (heur != null) foreach (var kv in heur.CropRefused) d["crop_refused " + kv.Key] = kv.Value;
            if (heur != null) // D28 batch 3 switch counters
            {
                d["told_station_walks"] = heur.ToldStationWalks; d["field_bin_takes"] = heur.FieldBinTakes;
                d["level_makes"] = heur.LevelMakes; d["level_refusals"] = heur.LevelRefusals;
            }
            return d;
        }
    }
}
