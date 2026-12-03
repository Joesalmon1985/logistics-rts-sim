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
        readonly Dictionary<(int, int), int> _rawFrom = new Dictionary<(int, int), int>(); // (actor, ware) -> node of its last raw collection
        public readonly SortedDictionary<string, long> C = new SortedDictionary<string, long>(StringComparer.Ordinal);
        public readonly List<Dictionary<string, long>> Daily = new List<Dictionary<string, long>>();

        public FoodObserver(GodState s, Func<int, bool> counted)
        {
            _s = s; _counted = counted;
            var m = new CatalogueMeans();
            _foods = new HashSet<Ware>(m.Foods); _made = new HashSet<Ware>(m.Made);
        }

        void Inc(string k, long v = 1) => C[k] = (C.TryGetValue(k, out long q) ? q : 0) + v;

        int NearestHall(int node)
        {
            int best = -1, bd = int.MaxValue;
            foreach (var hq in _s.Territory.Hqs) { if (hq.Site) continue; int d = _s.Territory.Grid.Distance(node, hq.Node); if (d < bd) { bd = d; best = hq.Id; } } // D20: completed HQs only
            return best;
        }

        bool Lean(long tick) => UnifiedHooks.IsLean(SimCalendar.Of(_s), _s.Tuning.Unification.D18, tick);

        int Home(int npc)
        {
            var u = _s.Unification; var pu = u.PersonOf(npc);
            if (pu != null && pu.NightBuilding != 0) { var b = u.BuildingById(pu.NightBuilding); if (b != null) return b.Node; }
            var n = _s.Population.Find(npc);
            if (n != null)
            {
                // D20: the nearest completed HQ of its faction (one per faction before D20)
                int best = -1, bd = int.MaxValue;
                foreach (var hq in _s.Territory.Hqs) if (hq.Faction == n.Faction && !hq.Site) { int d = _s.Territory.Grid.Distance(n.Node, hq.Node); if (d < bd) { bd = d; best = hq.Node; } }
                if (best >= 0) return best;
            }
            return -1;
        }

        public void OnEvent(SimEvent e, long tick)
        {
            if (e is ItemMoved ho && ho.Reason == MoveReason.HandOver && ho.FromKind == HolderKind.Carry && ho.ToKind == HolderKind.Carry && _counted(ho.ToId))
            {
                var a = _s.Population.Find(ho.FromId); var b = _s.Population.Find(ho.ToId);
                if (a != null && b != null) Inc(a.Faction == b.Faction ? "hand_overs_within_birth_tribe" : "hand_overs_between_birth_tribes");
                if (_foods.Contains(ho.Ware)) Inc("hand_overs_of_food");
            }
            switch (e)
            {
                case ForageCollected fc when _counted(fc.Actor):
                {
                    int h = Home(fc.Actor);
                    if (h >= 0) { Inc("forage_home_distance_sum", _s.Territory.Grid.Distance(h, fc.Node)); Inc("forage_home_distance_n"); }
                    Inc(Lean(tick) ? "forages_lean" : "forages_ordinary");
                    break;
                }
                case RawCollected rc when _counted(rc.Actor):
                    _rawFrom[(rc.Actor, (int)rc.Ware)] = World.RawNodeById(_s.Unification, rc.Node)?.Node ?? -1; break;
                case Deposited dp when _counted(dp.Actor) && _rawFrom.TryGetValue((dp.Actor, (int)dp.Ware), out int from) && from >= 0:
                {
                    // a raw carried from one start hall's area (nearest hall) into a store in another's: an inter-settlement carry
                    var b = _s.Unification.BuildingById(dp.Building);
                    _rawFrom.Remove((dp.Actor, (int)dp.Ware));
                    if (b == null) break;
                    Inc(NearestHall(from) == NearestHall(b.Node) ? "raw_units_carried_within_hall_area" : "raw_units_carried_between_hall_areas", dp.Units);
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

        /// <summary>D18 geography (world generation, read at the start): for each start hall, the raw wares with a raw node and the forage
        /// foods with a place within <paramref name="radius"/> lattice edges. A hall with all six raw wares near is self-sufficient in raws.</summary>
        public static List<Dictionary<string, object>> Geography(GodState s, int radius)
        {
            var g = s.Territory.Grid; var u = s.Unification; var rows = new List<Dictionary<string, object>>();
            foreach (var hq in s.Territory.Hqs)
            {
                var raw = new SortedSet<string>(StringComparer.Ordinal); var forage = new SortedSet<string>(StringComparer.Ordinal);
                foreach (var r in u.RawNodes) if (r.Kind == 0 && g.Distance(hq.Node, r.Node) <= radius) raw.Add(((Ware)r.Ware).ToString());
                foreach (var p in u.ForagePlaces) if (g.Distance(hq.Node, p.Node) <= radius) forage.Add(((Ware)p.Ware).ToString());
                rows.Add(new Dictionary<string, object> { ["tribe"] = (int)hq.Faction, ["radius"] = radius, ["raw_wares"] = raw.ToList(), ["raw_count"] = raw.Count, ["forage_foods"] = forage.ToList() });
            }
            return rows;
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
