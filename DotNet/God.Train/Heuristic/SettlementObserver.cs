using System;
using System.Collections.Generic;
using System.Linq;
using God.Sim;
using God.Sim.Unified;

namespace God.Train.Heuristic
{
    /// <summary>
    /// S6 observer (H15, P6; runner side, truth reads for measurement only). Once a night it groups the completed, operational
    /// buildings into clusters (single linkage within the settlement radius). A cluster that holds or touches a start hall (a tribe's
    /// HQ node within the radius) is a home settlement. Any other cluster that is not linked to an earlier settlement becomes a
    /// <b>new settlement</b> the first night it has at least 2 buildings and at least 3 persons asleep in them. A settlement keeps its
    /// identity through its buildings (when clusters merge, the oldest id wins). Survival: occupied by 3+ persons on the last night.
    /// Nothing here feeds back into the sim or the brains.
    /// </summary>
    public sealed class SettlementObserver
    {
        public sealed class Settle
        {
            public int Id, FoundedDay = -1, LastOccupiedDay = -1, MaxOccupants, LastOccupants, MaxBuildings, LastBuildings, Home = -1, MergedInto = -1;
            public SortedDictionary<int, int> TribesAtFounding = new SortedDictionary<int, int>();
            public int MovedAtFounding; // founding-night sleepers who slept in another settlement within the previous 5 nights
            /// <summary>0 home (a start hall's, or a cluster formed before <see cref="HomeDays"/>); 1 founded (later, by at least one
            /// person who slept in another settlement within the previous 5 nights); 2 another later cluster (no such mover).</summary>
            public int Kind;
        }

        public readonly List<Settle> All = new List<Settle>();
        private readonly Dictionary<int, int> _of = new Dictionary<int, int>(); // building id -> settlement id
        /// <summary>Building id -> the settlement id it was last assigned to (read only; for the trace exporter).</summary>
        public IReadOnlyDictionary<int, int> BuildingSettlement => _of;
        private readonly Dictionary<int, (int settle, int day)> _sleptIn = new Dictionary<int, (int, int)>(); // person -> last settlement slept in
        private readonly List<(int node, int faction)> _halls = new List<(int, int)>();
        private int _r;
        /// <summary>S6 refinement: the first places of each tribe (collection shelters at the raw clusters near its start) all stand in
        /// the first days; clusters formed before this day are its home settlements, not foundings.</summary>
        public int HomeDays = 10;

        public void Init(GodState s) => Init(s, null);

        /// <summary>D19 WP2: <paramref name="devHalls"/> (a developed scenario's halls, node and faction) are home settlements from day 0
        /// and replace the game HQ of their factions; null = the game HQs only (unchanged).</summary>
        public void Init(GodState s, List<(int node, int faction)> devHalls)
        {
            _r = s.Tuning.Unification.UN5.SettlementRadius;
            var devF = new HashSet<int>(); if (devHalls != null) foreach (var d in devHalls) devF.Add(d.faction);
            foreach (var h in s.Territory.Hqs) if (!h.Site && !devF.Contains((int)h.Faction)) _halls.Add((h.Node, (int)h.Faction));
            if (devHalls != null) _halls.AddRange(devHalls);
            for (int i = 0; i < _halls.Count; i++) All.Add(new Settle { Id = i, Home = _halls[i].faction, FoundedDay = 0 });
        }

        private int Root(int id) { while (All[id].MergedInto >= 0) id = All[id].MergedInto; return id; }

        public void Night(GodState s, int day)
        {
            var g = s.Territory.Grid;
            var bs = s.Unification.Buildings.Where(b => Buildings.Operational(s, b)).OrderBy(b => b.Id).ToList();
            int n = bs.Count;
            var parent = new int[n]; for (int i = 0; i < n; i++) parent[i] = i;
            int Find(int a) { while (parent[a] != a) a = parent[a] = parent[parent[a]]; return a; }
            for (int i = 0; i < n; i++) for (int j = i + 1; j < n; j++) if (g.Distance(bs[i].Node, bs[j].Node) <= _r) { int a = Find(i), b = Find(j); if (a != b) parent[Math.Max(a, b)] = Math.Min(a, b); }
            var comps = new SortedDictionary<int, List<int>>();
            for (int i = 0; i < n; i++) { int r = Find(i); if (!comps.TryGetValue(r, out var l)) comps[r] = l = new List<int>(); l.Add(i); }
            foreach (var st in All) { st.LastOccupants = 0; st.LastBuildings = 0; }
            foreach (var c in comps.Values)
            {
                int sid = -1;
                foreach (int i in c) if (_of.TryGetValue(bs[i].Id, out int x)) { x = Root(x); if (sid < 0 || x < sid) sid = x; }
                for (int h = 0; h < _halls.Count; h++)
                    foreach (int i in c) if (g.Distance(bs[i].Node, _halls[h].node) <= _r) { int x = Root(h); if (sid < 0 || x < sid) sid = x; break; }
                var occ = new List<int>(); foreach (int i in c) foreach (int o in bs[i].Occupants) occ.Add(o);
                if (sid >= 0)
                {
                    // merge any other settlement ids met in this cluster into the oldest
                    foreach (int i in c) if (_of.TryGetValue(bs[i].Id, out int x)) { x = Root(x); if (x != sid) All[x].MergedInto = sid; }
                    for (int h = 0; h < _halls.Count; h++) foreach (int i in c) if (g.Distance(bs[i].Node, _halls[h].node) <= _r) { int x = Root(h); if (x != sid) All[x].MergedInto = sid; break; }
                }
                else if (c.Count >= 2 && occ.Count >= 3)
                {
                    sid = All.Count;
                    var st = new Settle { Id = sid, FoundedDay = day };
                    foreach (int o in occ)
                    {
                        var p = s.Population.Find(o); if (p == null) continue;
                        int f = (int)p.Faction; st.TribesAtFounding[f] = (st.TribesAtFounding.TryGetValue(f, out int k) ? k : 0) + 1;
                        if (_sleptIn.TryGetValue(o, out var prev) && day - prev.day <= 5) st.MovedAtFounding++;
                    }
                    if (day < HomeDays) { st.Kind = 0; st.Home = st.TribesAtFounding.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key).First().Key; }
                    else st.Kind = st.MovedAtFounding > 0 ? 1 : 2;
                    All.Add(st);
                }
                if (sid < 0) continue;
                foreach (int i in c) _of[bs[i].Id] = sid;
                var S = All[sid];
                S.LastOccupants += occ.Count; S.LastBuildings += c.Count;
                foreach (int o in occ) _sleptIn[o] = (sid, day);
            }
            foreach (var st in All)
            {
                if (st.MergedInto >= 0) continue;
                if (st.LastOccupants > st.MaxOccupants) st.MaxOccupants = st.LastOccupants;
                if (st.LastBuildings > st.MaxBuildings) st.MaxBuildings = st.LastBuildings;
                if (st.LastOccupants >= 3) st.LastOccupiedDay = day;
            }
        }

        /// <summary>New settlements (not homes), their survival on the final night, and per founding tribe counts.</summary>
        public Dictionary<string, object> Report(int lastDay)
        {
            var fresh = All.Where(x => x.Kind == 1).ToList();
            bool Alive(Settle x) { int r = Root(x.Id); return All[r].Home < 0 && All[r].LastOccupiedDay == lastDay; }
            var byTribe = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (var x in fresh) { int f = x.TribesAtFounding.Count == 0 ? -1 : x.TribesAtFounding.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key).First().Key; string k = "tribe" + f; byTribe[k] = (byTribe.TryGetValue(k, out int v) ? v : 0) + 1; }
            return new Dictionary<string, object>
            {
                ["founded"] = fresh.Count,
                ["occupied_last_night"] = fresh.Count(Alive),
                ["merged_into_other"] = fresh.Count(x => x.MergedInto >= 0), ["merged_into_home"] = fresh.Count(x => x.MergedInto >= 0 && All[Root(x.Id)].Home >= 0),
                ["distinct_occupied_last_night"] = Surviving(lastDay),
                ["founded_by_majority_tribe"] = byTribe,
                ["home_settlements"] = All.Count(x => x.Kind == 0 && x.LastOccupiedDay >= 0 || x.Kind == 0 && x.MaxOccupants > 0),
                ["home_settlements_occupied_last_night"] = All.Where(x => x.Home >= 0 && x.MergedInto < 0).Count(x => x.LastOccupiedDay == lastDay),
                ["other_later_clusters"] = All.Count(x => x.Kind == 2), ["other_later_clusters_occupied_last_night"] = All.Where(x => x.Kind == 2).Select(x => Root(x.Id)).Distinct().Count(r => All[r].Home < 0 && All[r].LastOccupiedDay == lastDay),
                ["list"] = fresh.Select(x => new Dictionary<string, object> { ["id"] = x.Id, ["founded_day"] = x.FoundedDay, ["last_occupied_day"] = All[Root(x.Id)].LastOccupiedDay, ["merged_into"] = x.MergedInto,
                    ["max_occupants"] = x.MaxOccupants, ["max_buildings"] = x.MaxBuildings, ["last_occupants"] = All[Root(x.Id)].LastOccupants, ["moved_at_founding"] = x.MovedAtFounding, ["tribes_at_founding"] = x.TribesAtFounding }).ToList(),
            };
        }

        public int FoundedCount => All.Count(x => x.Kind == 1);
        /// <summary>Distinct new settlements (after merges among new ones) occupied by 3+ on the last night; one swallowed by a home settlement does not count.</summary>
        public int Surviving(int lastDay) => All.Where(x => x.Kind == 1).Select(x => Root(x.Id)).Distinct().Count(r => All[r].Home < 0 && All[r].LastOccupiedDay == lastDay);
    }
}
