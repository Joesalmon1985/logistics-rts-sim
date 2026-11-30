using System;
using System.Collections.Generic;
using System.Linq;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;

namespace God.Train.Heuristic
{
    /// <summary>
    /// D18.2 runner-side food observer (reads events and state, never changes the sim): how far people go for forage (from the building
    /// they last slept in, else their tribe's hall), food eaten straight from foraging vs from a store (a lot that passed through a bin),
    /// split by lean and ordinary days, bare-place refusals, and per day the finite forage stock left, bare places and food lying in stores.
    /// </summary>
    public sealed class FoodObserver
    {
        readonly GodState _s;
        readonly Func<int, bool> _counted;
        readonly HashSet<Ware> _foods, _made;
        readonly HashSet<int> _stored = new HashSet<int>();
        public readonly SortedDictionary<string, long> C = new SortedDictionary<string, long>(StringComparer.Ordinal);
        public readonly List<Dictionary<string, long>> Daily = new List<Dictionary<string, long>>();

        public FoodObserver(GodState s, Func<int, bool> counted)
        {
            _s = s; _counted = counted;
            var m = new CatalogueMeans();
            _foods = new HashSet<Ware>(m.Foods); _made = new HashSet<Ware>(m.Made);
        }

        void Inc(string k, long v = 1) => C[k] = (C.TryGetValue(k, out long q) ? q : 0) + v;

        bool Lean(long tick) => UnifiedHooks.IsLean(SimCalendar.Of(_s), _s.Tuning.Unification.D18, tick);

        int Home(int npc)
        {
            var u = _s.Unification; var pu = u.PersonOf(npc);
            if (pu != null && pu.NightBuilding != 0) { var b = u.BuildingById(pu.NightBuilding); if (b != null) return b.Node; }
            var n = _s.Population.Find(npc);
            if (n != null) foreach (var hq in _s.Territory.Hqs) if (hq.Faction == n.Faction) return hq.Node;
            return -1;
        }

        public void OnEvent(SimEvent e, long tick)
        {
            switch (e)
            {
                case ForageCollected fc when _counted(fc.Actor):
                {
                    int h = Home(fc.Actor);
                    if (h >= 0) { Inc("forage_home_distance_sum", _s.Territory.Grid.Distance(h, fc.Node)); Inc("forage_home_distance_n"); }
                    Inc(Lean(tick) ? "forages_lean" : "forages_ordinary");
                    break;
                }
                case InteractionCompleted ic when ic.TargetKind == God.Sim.Unified.TargetKind.ForagePlace && ic.Status == MotorStatus.NotEnough && _counted(ic.Actor):
                    Inc("forage_refused_bare"); break;
                case ItemMoved im when _foods.Contains(im.Ware):
                {
                    int to = im.IntoLot != 0 ? im.IntoLot : im.Lot;
                    if (im.ToKind == HolderKind.Bin) _stored.Add(to);
                    else if (im.FromKind == HolderKind.Bin || _stored.Contains(im.Lot)) _stored.Add(to);
                    break;
                }
                case Consumed cs when cs.Reason == ConsumeReason.Eaten && _foods.Contains(cs.Ware) && cs.Count > 0:
                {
                    if (!_counted(cs.Npc)) break;
                    string season = Lean(tick) ? "lean" : "ordinary";
                    string src = _stored.Contains(cs.Lot) ? "stored" : "fresh";
                    Inc("eaten_" + src + "_" + season, cs.Count);
                    Inc("eaten_" + (_made.Contains(cs.Ware) ? "made" : "raw") + "_" + season, cs.Count);
                    break;
                }
                case Consumed sp when sp.Reason == ConsumeReason.Spoiled && _foods.Contains(sp.Ware) && sp.Count > 0:
                    Inc("spoiled_food_" + (_made.Contains(sp.Ware) ? "made" : "raw"), sp.Count); break;
            }
        }

        /// <summary>At each day end: forage stock left (finite places), bare places, and food units lying in bins (made / raw).</summary>
        public void DayEnd(int day)
        {
            long stock = 0, cap = 0, bare = 0;
            foreach (var p in _s.Unification.ForagePlaces) if (p.Cap > 0) { stock += p.Stock; cap += p.Cap; if (p.Stock <= 0) bare++; }
            long binMade = 0, binRaw = 0;
            foreach (var b in _s.Population.Bins) foreach (var l in b.Lots) if (!l.Empty && _foods.Contains(l.Ware)) { if (_made.Contains(l.Ware)) binMade += l.Count; else binRaw += l.Count; }
            Daily.Add(new Dictionary<string, long> { ["day"] = day, ["lean"] = Lean((long)(day - 1) * _s.Setup.TicksPerDay) ? 1 : 0, ["forage_stock"] = stock, ["forage_cap"] = cap, ["bare_places"] = bare, ["food_in_stores_made"] = binMade, ["food_in_stores_raw"] = binRaw });
            Inc("store_food_daysum", binMade + binRaw);
        }
    }
}
