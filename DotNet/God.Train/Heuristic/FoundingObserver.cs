using System.Collections.Generic;
using System.Linq;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;

namespace God.Train.Heuristic
{
    /// <summary>
    /// D25 WP2.2 observer (runner side only, no sim change; HqMode 1 runs): per faction, road and HQ sites placed / completed / expired
    /// (expired = placed, not completed, not open at the end), the day of the first completed road and of the second HQ, placement
    /// refusals of Road and Settlement by reason, city upgrades; the endowment (Founder-produced Log/Clay/Sheep/Hay) against those wares
    /// left in start hall bins at the end; the daily maximum of the crowding belief over all minds; persons alive at day 10 and at the end.
    /// Material-origin tracing is not done.
    /// </summary>
    public sealed class FoundingObserver
    {
        private readonly Dictionary<int, int> _siteFac = new Dictionary<int, int>();
        private readonly Dictionary<int, ushort> _siteDesign = new Dictionary<int, ushort>();
        private readonly HashSet<int> _completed = new HashSet<int>();
        private readonly SortedDictionary<string, long> _c = new SortedDictionary<string, long>(System.StringComparer.Ordinal);
        private readonly Dictionary<int, int> _firstRoadDay = new Dictionary<int, int>(), _secondHqDay = new Dictionary<int, int>();
        private readonly int[] _crowdBuckets = new int[4]; // daily max crowd: <150, 150-299, 300-449, >=450
        private int _crowdMax, _alive10 = -1, _tpd;
        private long _crowdToday;

        public FoundingObserver(GodState s) { _tpd = s.Setup.TicksPerDay; }

        private void Inc(string k, long n = 1) => _c[k] = (_c.TryGetValue(k, out long v) ? v : 0) + n;

        private static string Kind(ushort design, byte level) => design == RoadRules.RoadDesign ? "road" : design == HqRules.HallDesign ? (level >= 2 ? "city" : "hq") : null;

        public void OnEvent(SimEvent e, GodState s)
        {
            int day = (int)(s.Tick / _tpd);
            switch (e)
            {
                case SitePlaced p:
                {
                    var k = Kind(p.Design, p.Level); if (k == null) break;
                    var x = s.Unification.Sites.FirstOrDefault(q => q.Id == p.Site);
                    int f = x != null ? x.Faction : -1;
                    _siteFac[p.Site] = f; _siteDesign[p.Site] = p.Design;
                    Inc("f" + f + "_" + k + "_sites_placed");
                    break;
                }
                case SiteCompleted c:
                {
                    var k = Kind(c.Design, c.Level); if (k == null) break;
                    int f = _siteFac.TryGetValue(c.Site, out int ff) ? ff : -1;
                    _completed.Add(c.Site);
                    Inc("f" + f + "_" + k + "_sites_completed");
                    if (k == "road" && !_firstRoadDay.ContainsKey(f)) _firstRoadDay[f] = day;
                    if (k == "hq" && !_secondHqDay.ContainsKey(f)) _secondHqDay[f] = day;
                    break;
                }
                case SitePlaceFailed r:
                {
                    if (r.Design != RoadRules.RoadDesign && r.Design != HqRules.HallDesign) break;
                    Inc("place_failed_" + (r.Design == RoadRules.RoadDesign ? "road" : "settlement") + "_" + r.Reason);
                    break;
                }
            }
        }

        /// <summary>Each tick: the crowding maximum of the day (minds are read, not changed); at day ends the bucket and day 10's alive count.</summary>
        public void Tick(GodState s, HeuristicPolicy heur, IEnumerable<int> minds)
        {
            if (heur != null) foreach (int id in minds) { var m = heur.MindOf(id); if (m != null && m.Crowd > _crowdToday) _crowdToday = m.Crowd; }
            if (s.Tick % _tpd != 0) return;
            int c = (int)_crowdToday; _crowdToday = 0;
            if (c > _crowdMax) _crowdMax = c;
            _crowdBuckets[c < 150 ? 0 : c < 300 ? 1 : c < 450 ? 2 : 3]++;
            if (s.Tick / _tpd == 10) _alive10 = Alive(s);
        }

        private static int Alive(GodState s) => s.Population.Npcs.Count(n => Bodies.IsLivingPerson(n));

        public void Into(GodState s, Dictionary<string, long> family)
        {
            foreach (var kv in _siteDesign)
            {
                if (_completed.Contains(kv.Key) || s.Unification.Sites.Any(x => x.Id == kv.Key)) continue;
                int f = _siteFac[kv.Key];
                Inc("f" + f + "_" + (kv.Value == RoadRules.RoadDesign ? "road" : "hq") + "_sites_expired"); // (city upgrades do not expire: counted as hq only if L1)
            }
            foreach (var kv in _c) family["d25_" + kv.Key] = kv.Value;
            foreach (var kv in _firstRoadDay) family["d25_f" + kv.Key + "_first_road_day"] = kv.Value;
            foreach (var kv in _secondHqDay) family["d25_f" + kv.Key + "_second_hq_day"] = kv.Value;
            family["d25_crowd_daymax_lt150_days"] = _crowdBuckets[0]; family["d25_crowd_daymax_150_299_days"] = _crowdBuckets[1];
            family["d25_crowd_daymax_300_449_days"] = _crowdBuckets[2]; family["d25_crowd_daymax_ge450_days"] = _crowdBuckets[3];
            family["d25_crowd_max"] = _crowdMax;
            family["d25_alive_day10"] = _alive10; family["d25_alive_end"] = Alive(s);
            var L = s.Population.Ledger; long endowed = 0, left = 0, built = 0;
            foreach (var w in HqRules.EndowWares)
            {
                endowed += L.ProducedBy(ProduceReason.Founder, w);
                built += L.Consumed[(int)ConsumeReason.Built * Wares.PersonalCount + (int)w];
                foreach (var b in s.Unification.Buildings) if (b.Hq != 0 && b.Founder == 0) left += Sites.Held(s, b.Storage, w);
            }
            family["d25_endowed_units"] = endowed; family["d25_endow_wares_in_start_hall_bins_end"] = left; family["d25_endow_wares_consumed_built"] = built;
        }
    }
}
