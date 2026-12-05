using System;
using System.Collections.Generic;
using System.Linq;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using God.Train.Heuristic;

namespace God.Train.Competence
{
    /// <summary>
    /// D30 WP6: where the food-work ticks of C3/S3 go (read-only). A food-work tick is a living, awake person-tick whose goal serves food,
    /// by Phase3's rule: forage side (Relieve hunger, StockFood) or chain side (Crop, Make of a food or for a food). Each such tick is put in
    /// one activity class by what the person's body is doing:
    /// <list type="bullet">
    /// <item>forage, farm (a field), mill/bake (a station whose recipes make or use flour or bread), cook (another station that makes food),
    /// other station, collect (a raw node), water (a water point), build (a site), self (eating, drinking: an interaction on oneself),
    /// fetch (a ground lot, or a building without recipes: a store), other interaction;</item>
    /// <item>walk (no interaction, the person moved: going to fetch inputs, to a station or field, travel) and wait (no interaction,
    /// did not move: the heuristic between decisions, queueing, waiting on a busy station).</item>
    /// </list>
    /// A chain-side episode (one goal held without a break) is abandoned when it ends without the person completing a recipe, planting
    /// or harvesting; its ticks are also counted as "abandoned". Nutrition per class: forage food produced (forage), made food crafted
    /// (by its station's class), harvested units valued at their food equivalent (farm). The food equivalent of a ware without its own
    /// nutrition is the best catalogue nutrition a recipe makes from it, apportioned by input units (wheat to bread: 400 a unit), made
    /// food at the made-food permille. Used also for "invested, not yet eaten": standing crops and unprocessed food stock.
    /// </summary>
    public sealed class FoodWorkBreakdown
    {
        public static readonly string[] Activities = { "forage", "farm", "mill/bake", "cook", "other station", "collect", "water", "build", "self (eat, drink)", "fetch (store, lot)", "other", "walk", "wait" };
        private readonly GodState _s;
        private readonly HashSet<Ware> _foods, _forage;
        private readonly int _madePm;
        private readonly Dictionary<int, (long until, int cls)> _busy = new Dictionary<int, (long, int)>();
        private readonly Dictionary<int, int> _node = new Dictionary<int, int>();
        private readonly Dictionary<int, Episode> _episode = new Dictionary<int, Episode>();

        /// <summary>A chain-side episode in progress and what was seen during it (for the cause of an abandonment).</summary>
        private sealed class Episode
        {
            public string Key; public long Start; public bool Progress;
            public bool InputMissing, Occupied, Taken, RouteSetAside;
            public long RouteMark;
            public readonly HashSet<int> Lots = new HashSet<int>();
        }

        /// <summary>
        /// D30 WP6 (lead): the cause of each abandoned chain-side episode, from what the person met during it (first match):
        /// <list type="bullet">
        /// <item>route set aside: the planner set a recipe route aside (its input could not be come by);</item>
        /// <item>input missing on arrival: a USE or TAKE of the person was refused NotEnough (at its start or completion);</item>
        /// <item>station or plot occupied: a USE or TAKE was refused Occupied or Busy;</item>
        /// <item>product taken by another: a lot the person made or harvested in the episode was moved by someone else;</item>
        /// <item>interrupted by a need, not resumed / then resumed: the goal ended for a need (Relieve, sleep) and the person's next
        /// chain episode is another goal or none (resumed: the same goal again);</item>
        /// <item>goal changed, no cause seen: none of the above.</item>
        /// </list>
        /// The causes add up to <see cref="Abandoned"/> (ticks to <see cref="AbandonedTicks"/>).
        /// </summary>
        public static readonly string[] Causes = { "route set aside", "input missing on arrival", "station or plot occupied", "product taken by another", "interrupted by a need, not resumed", "interrupted by a need, then resumed", "goal changed, no cause seen" };
        public readonly long[] AbandonedBy = new long[Causes.Length], AbandonedTicksBy = new long[Causes.Length];
        // an episode interrupted by a need waits for the person's next chain episode to say whether it was resumed
        private readonly Dictionary<int, (string key, long ticks)> _pendingNeed = new Dictionary<int, (string, long)>();
        private readonly Dictionary<int, int> _lotOwner = new Dictionary<int, int>();
        /// <summary>"goal changed, no cause seen": the goal the person held next (what the chain goal lost to).</summary>
        public readonly SortedDictionary<string, long> GoalChangedTo = new SortedDictionary<string, long>(StringComparer.Ordinal);
        private readonly Dictionary<int, int> _bldClass = new Dictionary<int, int>();
        public readonly Dictionary<Ware, double> FoodEquivalent = new Dictionary<Ware, double>();
        public readonly long[] ForageSide = new long[Activities.Length], ChainSide = new long[Activities.Length];
        public readonly double[] Nutrition = new double[Activities.Length];
        public long AbandonedTicks, Abandoned, Completed;
        /// <summary>Walk and wait food-work ticks by side, class and the goal held ("chain side wait: Crop").</summary>
        public readonly SortedDictionary<string, long> IdleByGoal = new SortedDictionary<string, long>(StringComparer.Ordinal);
        public long FirstPlanted = -1, FirstHarvest = -1, FirstCropFoodEaten = -1;
        private readonly HashSet<Ware> _cropFoods = new HashSet<Ware>();
        /// <summary>D30 WP5: the foods made from a crop (read by the WP5 crop-food share).</summary>
        public bool IsCropFood(Ware w) => _cropFoods.Contains(w);

        public FoodWorkBreakdown(GodState s)
        {
            _s = s;
            var m = new CatalogueMeans();
            _foods = new HashSet<Ware>(m.Foods); _forage = new HashSet<Ware>(m.ForageFoods);
            _madePm = s.Tuning.Unification.D18.MadeFoodNutritionPermille;
            foreach (var o in Catalogue.Objects) if (o.Nutrition > 0) FoodEquivalent[o.Ware] = _forage.Contains(o.Ware) ? o.Nutrition : (double)o.Nutrition * _madePm / 1000;
            for (int it = 0; it < 4; it++)
                foreach (var r in Catalogue.Recipes)
                {
                    double outN = r.Outputs.Sum(q => q.Count * (FoodEquivalent.TryGetValue(q.Ware, out double v) ? v : 0));
                    int inUnits = r.Inputs.Sum(q => q.Count);
                    if (outN <= 0 || inUnits <= 0) continue;
                    foreach (var q in r.Inputs)
                    {
                        double per = outN / inUnits;
                        if (Catalogue.OfWare(q.Ware)?.Nutrition > 0) continue;
                        if (!FoodEquivalent.TryGetValue(q.Ware, out double old) || per > old) FoodEquivalent[q.Ware] = per;
                    }
                }
            // the foods a crop leads to (its outputs and up to two recipe steps on)
            var level = new HashSet<Ware>(Catalogue.Recipes.Where(r => r.Crop).SelectMany(r => r.Outputs).Select(q => q.Ware));
            var all = new HashSet<Ware>(level);
            for (int k = 0; k < 2; k++) { level = new HashSet<Ware>(Catalogue.Recipes.Where(r => !r.Crop && r.Inputs.Any(q => level.Contains(q.Ware))).SelectMany(r => r.Outputs).Select(q => q.Ware)); all.UnionWith(level); }
            foreach (var w in all) if (_foods.Contains(w)) _cropFoods.Add(w);
        }

        public double Value(Ware w) => FoodEquivalent.TryGetValue(w, out double v) ? v : 0;

        int BuildingClass(int id)
        {
            if (_bldClass.TryGetValue(id, out int c)) return c;
            var b = Buildings.ById(_s.Unification, id);
            var def = b == null ? null : Catalogue.Building(b.Cat);
            c = 9;
            if (def != null)
            {
                var rs = Catalogue.Recipes.Where(r => r.Station == def.CatId).ToList();
                if ((def.Capabilities & Capabilities.Field) != 0 || rs.Any(r => r.Crop)) c = 1;
                else if (rs.Any(r => r.Inputs.Concat(r.Outputs).Any(q => q.Ware == Ware.Flour || q.Ware == Ware.Bread))) c = 2;
                else if (rs.Any(r => r.Outputs.Any(q => _foods.Contains(q.Ware)))) c = 3;
                else if (rs.Count > 0) c = 4;
            }
            return _bldClass[id] = c;
        }

        /// <summary>0 not food work, 1 forage side, 2 chain side (Phase3Observer's rule).</summary>
        int Side(HeuristicMind m)
        {
            switch (m.Goal)
            {
                case HGoal.Relieve: return m.GoalArg == (int)NeedChannel.Hunger ? 1 : 0;
                case HGoal.StockFood: return 1;
                case HGoal.Crop: return 2;
                case HGoal.Make: return _foods.Contains((Ware)m.GoalArg) || m.Stack.Count > 0 && _foods.Contains(m.Stack[0].Ware) ? 2 : 0;
                default: return 0;
            }
        }

        public void Tick(HeuristicPolicy heur)
        {
            if (heur == null) return;
            foreach (var n in _s.Population.Npcs)
            {
                if (!Bodies.IsLivingPerson(n)) continue;
                bool moved = _node.TryGetValue(n.Id, out int last) && last != n.Node;
                _node[n.Id] = n.Node;
                if (n.Action.Asleep) { Close(n.Id, true, null); continue; }
                var m = heur.MindOf(n.Id); if (m == null) continue;
                int side = Side(m);
                if (side != 2) Close(n.Id, m.Goal == HGoal.Relieve, m);
                if (side == 0) continue;
                int cls = _busy.TryGetValue(n.Id, out var bz) && _s.Tick <= bz.until ? bz.cls : moved ? 11 : 12;
                (side == 1 ? ForageSide : ChainSide)[cls]++;
                if (cls >= 11) // idle food-work ticks (walk, wait) by the goal held: which intention the time goes to
                {
                    string g = m.Goal == HGoal.Make ? "Make " + (Ware)m.GoalArg : m.Goal == HGoal.Relieve ? "Relieve Hunger" : m.Goal.ToString();
                    string k = (side == 1 ? "forage side " : "chain side ") + Activities[cls] + ": " + g;
                    IdleByGoal.TryGetValue(k, out long v); IdleByGoal[k] = v + 1;
                }
                if (side == 2)
                {
                    string key = m.Goal + ":" + m.GoalArg;
                    if (_episode.TryGetValue(n.Id, out var ep) && ep.Key != key) Close(n.Id, false, m);
                    if (!_episode.ContainsKey(n.Id))
                    {
                        if (_pendingNeed.TryGetValue(n.Id, out var pn)) { _pendingNeed.Remove(n.Id); Count(pn.key == key ? 5 : 4, pn.ticks); }
                        _episode[n.Id] = new Episode { Key = key, Start = _s.Tick, RouteMark = RouteMark(m) };
                    }
                    else if (RouteMark(m) > _episode[n.Id].RouteMark) _episode[n.Id].RouteSetAside = true;
                }
            }
        }

        /// <summary>The latest "set aside until" among the person's recipe routes (keys above every ware id): it rises when a route is set aside.</summary>
        static long RouteMark(HeuristicMind m)
        {
            long x = 0;
            foreach (var kv in m.MakeGaveUp) if (kv.Key >= 1 << 24 && kv.Value > x) x = kv.Value;
            return x;
        }

        void Count(int cause, long ticks) { AbandonedBy[cause]++; AbandonedTicksBy[cause] += ticks; }

        static string GoalName(HeuristicMind m) => m == null ? "asleep" : m.Goal == HGoal.Make ? "Make " + (Ware)m.GoalArg : m.Goal == HGoal.Relieve ? "Relieve " + (NeedChannel)m.GoalArg : m.Goal.ToString();

        void Close(int id, bool forNeed, HeuristicMind next)
        {
            if (!_episode.TryGetValue(id, out var ep)) return;
            _episode.Remove(id);
            if (ep.Progress) { Completed++; return; }
            long ticks = _s.Tick - ep.Start;
            Abandoned++; AbandonedTicks += ticks;
            int cause = ep.RouteSetAside ? 0 : ep.InputMissing ? 1 : ep.Occupied ? 2 : ep.Taken ? 3 : forNeed ? -1 : 6;
            if (cause >= 0)
            {
                Count(cause, ticks);
                if (cause == 6) { string g = GoalName(next); GoalChangedTo.TryGetValue(g, out long v); GoalChangedTo[g] = v + 1; }
                return;
            }
            if (_pendingNeed.TryGetValue(id, out var old)) Count(4, old.ticks); // an earlier interruption never followed by a chain episode
            _pendingNeed[id] = (ep.Key, ticks);
        }

        /// <summary>The causes read now (an interruption not yet followed by another chain episode counts as not resumed). Read-only.</summary>
        public long[] CausesNow(out long[] ticks)
        {
            var n = (long[])AbandonedBy.Clone(); ticks = (long[])AbandonedTicksBy.Clone();
            foreach (var kv in _pendingNeed) { n[4]++; ticks[4] += kv.Value.ticks; }
            return n;
        }

        void Progress(int id) { if (_episode.TryGetValue(id, out var ep)) ep.Progress = true; }

        public void OnEvent(SimEvent e)
        {
            // a lot the person made in a chain episode (crafted, harvest included): another person moving it is "product taken by another"
            if (e is Produced pl && pl.Npc != 0 && pl.Reason == ProduceReason.Crafted && _episode.TryGetValue(pl.Npc, out var pep))
                foreach (int lot in new[] { pl.Lot, pl.IntoLot }) if (lot != 0) { pep.Lots.Add(lot); _lotOwner[lot] = pl.Npc; }
            switch (e)
            {
                case InteractionStarted st:
                    {
                        int cls;
                        switch (st.TargetKind)
                        {
                            case God.Sim.Unified.TargetKind.ForagePlace: cls = 0; break;
                            case God.Sim.Unified.TargetKind.Building: cls = BuildingClass(st.Target); break;
                            case God.Sim.Unified.TargetKind.RawNode: cls = 5; break;
                            case God.Sim.Unified.TargetKind.WaterPoint: cls = 6; break;
                            case God.Sim.Unified.TargetKind.Site: case God.Sim.Unified.TargetKind.Placement: cls = 7; break;
                            case God.Sim.Unified.TargetKind.Self: cls = 8; break;
                            case God.Sim.Unified.TargetKind.Lot: cls = 9; break;
                            default: cls = 10; break;
                        }
                        _busy[st.Actor] = (_s.Tick + st.Ticks, cls);
                        break;
                    }
                case RecipeCompleted rc: Progress(rc.Actor); break;
                case ControlFailed cf when (cf.Control == Prim.Use || cf.Control == Prim.Take) && _episode.TryGetValue(cf.Actor, out var cep):
                    // a refused USE or TAKE (at its start, or at its completion): NotEnough = an input was missing; Occupied or Busy = the
                    // station or plot was taken
                    if (cf.Status == MotorStatus.NotEnough) cep.InputMissing = true;
                    else if (cf.Status == MotorStatus.Occupied || cf.Status == MotorStatus.Busy) cep.Occupied = true;
                    break;
                case ItemMoved im when im.Actor != 0 && _lotOwner.TryGetValue(im.Lot, out int maker) && maker != im.Actor:
                    if (_episode.TryGetValue(maker, out var tep) && tep.Lots.Contains(im.Lot)) tep.Taken = true;
                    break;
                case CropPlanted cp: Progress(cp.Actor); if (FirstPlanted < 0) FirstPlanted = _s.Tick; break;
                case CropHarvested ch:
                    Progress(ch.Actor); if (FirstHarvest < 0) FirstHarvest = _s.Tick;
                    foreach (var r in Catalogue.Recipes) if (r.Id == ch.Recipe) Nutrition[1] += r.Outputs.Sum(q => q.Count * Value(q.Ware)) * ch.Outputs / Math.Max(1, r.Outputs.Sum(q => q.Count));
                    break;
                case Produced p when p.Count > 0 && _foods.Contains(p.Ware):
                    if (p.Reason == ProduceReason.Foraged || p.Reason == ProduceReason.HandGathered || p.Reason == ProduceReason.Collected) Nutrition[_forage.Contains(p.Ware) ? 0 : 5] += Value(p.Ware) * p.Count;
                    else if (p.Reason == ProduceReason.Crafted)
                    {
                        int cls = p.Source != 0 && Buildings.ById(_s.Unification, p.Source) != null ? BuildingClass(p.Source) : 3;
                        if (cls != 1) Nutrition[cls] += Value(p.Ware) * p.Count; // a harvest is counted from CropHarvested
                    }
                    break;
                case Consumed c when c.Reason == ConsumeReason.Eaten && c.Count > 0 && _cropFoods.Contains(c.Ware) && FirstCropFoodEaten < 0 && FirstHarvest >= 0: FirstCropFoodEaten = _s.Tick; break;
            }
        }

        /// <summary>Standing crops (their outputs at food equivalent) and food-chain goods without their own nutrition (wheat, flour, raw fish
        /// ...) in stores, on the ground and carried, at food equivalent: invested, not yet eaten. Never part of C3/S3.</summary>
        public (double crops, double stock) Invested()
        {
            double crops = 0, stock = 0;
            foreach (var c in _s.Unification.Crops) foreach (var r in Catalogue.Recipes) if (r.Id == c.Recipe) crops += r.Outputs.Sum(q => q.Count * Value(q.Ware));
            double V(ItemLot l) => l.Count > 0 && !(Catalogue.OfWare(l.Ware)?.Nutrition > 0) ? l.Count * Value(l.Ware) : 0;
            foreach (var b in _s.Population.Bins) foreach (var l in b.Lots) stock += V(l);
            foreach (var g in _s.Population.Lots) stock += V(g.Lot);
            foreach (var p in _s.Population.Npcs) if (p.Alive && p.Carry != null) foreach (var l in p.Carry) stock += V(l);
            return (Math.Round(crops), Math.Round(stock));
        }
    }
}
