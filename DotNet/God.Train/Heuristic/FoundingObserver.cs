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
    /// D25 A0b: with the environment variable GOD_HQTRACE set to a folder, a per-HQ-site daily trace is written there (<see cref="Trace"/>;
    /// one file per seed; off by default, read-only).
    /// </summary>
    public sealed class FoundingObserver
    {
        private readonly Dictionary<int, int> _siteFac = new Dictionary<int, int>();
        private readonly Dictionary<int, ushort> _siteDesign = new Dictionary<int, ushort>();
        private readonly Dictionary<int, string> _siteKind = new Dictionary<int, string>(); // D26.1: road, hq or city
        private readonly HashSet<int> _completed = new HashSet<int>();
        private readonly SortedDictionary<string, long> _c = new SortedDictionary<string, long>(System.StringComparer.Ordinal);
        private readonly Dictionary<int, int> _firstRoadDay = new Dictionary<int, int>(), _secondHqDay = new Dictionary<int, int>();
        private readonly int[] _crowdBuckets = new int[4]; // daily max crowd: <150, 150-299, 300-449, >=450
        private int _crowdMax, _alive10 = -1, _tpd;
        private long _crowdToday;

        public FoundingObserver(GodState s, long seed = 0)
        {
            _tpd = s.Setup.TicksPerDay;
            var dir = System.Environment.GetEnvironmentVariable("GOD_HQTRACE"); // D25 A0b: per-HQ-site daily trace (runner side, read-only; off unless set)
            if (!string.IsNullOrEmpty(dir)) { System.IO.Directory.CreateDirectory(dir); _trace = new System.IO.StreamWriter(System.IO.Path.Combine(dir, "hqtrace_" + seed + ".txt")); }
        }

        private readonly System.IO.StreamWriter _trace;
        private readonly Dictionary<string, int> _act = new Dictionary<string, int>();

        /// <summary>D25 A0b trace, once a day: per open level-1 HQ site, units held per ware against the cost, labour, distinct contributors,
        /// persons of its faction with Found as goal / with the site as frontier, and where the missing wares lie (own faction's hall bins,
        /// other bins of the faction, ground lots (with nearest distance), other factions' bins, carried). Per faction: alive, Found goals,
        /// hall frontiers (distinct vertices), road sites (worked / unworked), completed roads. Reads state and minds only.</summary>
        private void Trace(GodState s, HeuristicPolicy heur, IEnumerable<int> minds)
        {
            int day = (int)(s.Tick / _tpd); var u = s.Unification; var g = s.Territory.Grid; var book = u.Book;
            var facOfBin = new Dictionary<int, (int fac, bool hall)>();
            foreach (var b in u.Buildings) { if (b.Storage != 0) facOfBin[b.Storage] = (b.Faction, b.Cat == HqRules.HallDesign); if (b.WorkOut != 0 && !facOfBin.ContainsKey(b.WorkOut)) facOfBin[b.WorkOut] = (b.Faction, false); }
            var siteBins = new HashSet<int>(); foreach (var x in u.Sites) siteBins.Add(x.Bin);
            var persons = new List<(int id, int fac, HeuristicMind m, Npc n)>();
            foreach (int id in minds) { var n = s.Population.Find(id); if (n == null || !Bodies.IsLivingPerson(n)) continue; persons.Add((id, (int)n.Faction, heur?.MindOf(id), n)); }
            var facs = new SortedSet<int>(persons.Select(q => q.fac));
            foreach (int f in facs)
            {
                var ps = persons.Where(q => q.fac == f).ToList();
                int found = ps.Count(q => q.m != null && q.m.Goal == HGoal.Found);
                var fronts = ps.Where(q => q.m != null && q.m.Frontier >= 0 && q.m.FoundDesign == HqRules.HallDesign).Select(q => q.m.Frontier).Distinct().OrderBy(v => v).ToList();
                int rs = 0, rw = 0; foreach (var x in u.Sites) if (x.Faction == f && x.Hq == 0 && RoadRules.IsRoad(s, x.Design)) { rs++; if (x.LabourDone > 0 || x.Contributors.Count > 0) rw++; }
                int roads = s.Territory.Roads.Count(r => (int)r.Faction == f);
                int hqs = u.Sites.Count(x => x.Faction == f && x.Hq != 0);
                int believers = ps.Count(q => q.m != null && q.m.RoadBelief.Count > 0);
                int ups = 0, upHay = 0; foreach (var x in u.Sites) { if (x.UpgradeOf == 0) continue; var ub = u.BuildingById(x.UpgradeOf); if (ub == null || ub.Faction != f) continue; ups++; upHay += Sites.Held(s, x.Bin, Ware.Hay); }
                int upgUnits = ps.Count(q => q.m != null && q.m.Goal == HGoal.Upgrade);
                var nat = new SortedSet<string>(); var startHq = s.Territory.Hqs.FirstOrDefault(h => (int)h.Faction == f && !h.Site && HqRules.HallOf(s, h.Id)?.Founder == 0);
                if (startHq != null && u.HexKinds != null) foreach (int h in s.Board.Topology.VertexHexes(startHq.Corner)) if (h >= 0 && h < u.HexKinds.Length) nat.Add(HexTypes.RawOf(u.HexKinds[h]).ToString());
                var col = new System.Text.StringBuilder();
                foreach (var w in HqRules.EndowWares)
                {
                    int k = 0; foreach (var b in u.Buildings) { if (b.Faction != f) continue; var bd = book.Building(b.Cat); if (bd != null && b.Level >= 1 && b.Level <= bd.Levels.Count && bd.Levels[b.Level - 1].CollectWare == w) k++; }
                    col.Append(" " + w + ":" + k);
                }
                _trace.WriteLine($"d{day} FAC f{f} alive {ps.Count} goalFound {found} goalUpgrade {upgUnits} hallFrontiers {fronts.Count} [{string.Join(",", fronts)}] roadSites {rs} worked {rw} roads {roads} roadBelievers {believers} hqSites {hqs} upgradeSites {ups} hayInUpgradeSites {upHay} native [{string.Join(",", nat)}] collectors{col}");
            }
            foreach (var x in u.Sites)
            {
                if (x.Hq == 0 || x.UpgradeOf != 0) continue;
                var def = book.Building(x.Design); if (def == null || x.Level < 1) continue;
                var sb = new System.Text.StringBuilder();
                sb.Append($"d{day} SITE {x.Id} f{x.Faction} node {x.Node} age {(s.Tick - x.Placed) / _tpd}d idle {(s.Tick - x.LastWork) * 10 / _tpd / 10.0:0.0}d prog {HqRules.Progress(s, x)} lab {x.LabourDone}/{x.LabourNeed} contrib {x.Contributors.Select(c => c.Npc).Distinct().Count()}");
                var ps = persons.Where(q => q.fac == x.Faction).ToList();
                int fr = ps.Count(q => q.m != null && q.m.Frontier >= 0 && g.Distance(q.m.Frontier, x.Node) <= 1);
                int fg = ps.Count(q => q.m != null && q.m.Goal == HGoal.Found && q.m.Frontier >= 0 && g.Distance(q.m.Frontier, x.Node) <= 1);
                int near = ps.Count(q => g.Distance(q.n.Node, x.Node) <= 6);
                int knows = ps.Count(q => q.m != null && q.m.Memory.Any(mm => mm.Kind == God.Sim.Unified.TargetKind.Site && mm.Id == x.Id));
                sb.Append($" | fac alive {ps.Count} frontierHere {fr} goalFoundHere {fg} goalFoundAny {ps.Count(q => q.m != null && q.m.Goal == HGoal.Found)} within6 {near} remember {knows}");
                var goals = ps.Where(q => q.m != null && q.m.Frontier >= 0 && g.Distance(q.m.Frontier, x.Node) <= 1).GroupBy(q => q.m.Goal).OrderBy(k => k.Key).Select(k => k.Key + ":" + k.Count());
                sb.Append(" goals[" + string.Join(",", goals) + "]");
                foreach (var mt in def.Levels[x.Level - 1].Materials)
                {
                    int held = Sites.Held(s, x.Bin, mt.Ware);
                    sb.Append($" | {mt.Ware} {held}/{mt.Count}");
                    if (held >= mt.Count) continue;
                    int ownHall = 0, ownOther = 0, other = 0, none = 0, ground = 0, gd = int.MaxValue, carried = 0, carriedOwn = 0;
                    foreach (var bin in s.Population.Bins)
                    {
                        if (siteBins.Contains(bin.Id)) continue;
                        int k = 0; foreach (var l in bin.Lots) if (!l.Empty && l.Ware == mt.Ware) k += l.Count;
                        if (k == 0) continue;
                        if (!facOfBin.TryGetValue(bin.Id, out var fb)) none += k;
                        else if (fb.fac == x.Faction) { if (fb.hall) ownHall += k; else ownOther += k; }
                        else other += k;
                    }
                    foreach (var gl in s.Population.Lots) if (!gl.Lot.Empty && gl.Lot.Ware == mt.Ware) { ground += gl.Lot.Count; int dd = g.Distance(gl.Node, x.Node); if (dd < gd) gd = dd; }
                    foreach (var q in persons) if (q.n.Carry != null) foreach (var l in q.n.Carry) if (!l.Empty && l.Ware == mt.Ware) { carried += l.Count; if (q.fac == x.Faction) carriedOwn += l.Count; }
                    sb.Append($" [ownHallBin {ownHall} ownOtherBin {ownOther} otherFacBin {other} unaffBin {none} ground {ground}{(ground > 0 ? "@" + gd : "")} carried {carried}(own {carriedOwn})]");
                }
                _trace.WriteLine(sb.ToString());
            }
            _trace.Flush();
        }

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
                    _siteFac[p.Site] = f; _siteDesign[p.Site] = p.Design; _siteKind[p.Site] = k;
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
            if (_trace != null && heur != null && s.Tick % 10 == 0) // D25 A0b trace: what persons with Found as goal are doing (sampled every 10 ticks)
                foreach (int id in minds)
                {
                    var m = heur.MindOf(id); if (m == null || m.Goal != HGoal.Found) continue;
                    var n = s.Population.Find(id); if (n == null) continue;
                    string top = m.Stack.Count > 0 ? m.Stack[m.Stack.Count - 1].Kind + ":" + (m.Stack[m.Stack.Count - 1].Kind == HFrameKind.Obtain ? m.Stack[m.Stack.Count - 1].Ware.ToString() : CatId.Code(m.Stack[m.Stack.Count - 1].Design)) : "-";
                    string why = m.Step.Why ?? ""; int cut = why.IndexOfAny("0123456789".ToCharArray()); if (cut > 0) why = why.Substring(0, cut).TrimEnd();
                    if (why.StartsWith("contribute ") || why.StartsWith("take ") || why.StartsWith("pick up ") || why.StartsWith("collect ")) { } else if (why.Length > 28) why = why.Substring(0, 28);
                    string k = (int)n.Faction + "|" + top + "|" + why;
                    _act[k] = (_act.TryGetValue(k, out int v) ? v : 0) + 1;
                }
            if (s.Tick % _tpd != 0) return;
            if (_trace != null) { Trace(s, heur, minds); foreach (var kv in _act.OrderBy(q => q.Key, System.StringComparer.Ordinal)) _trace.WriteLine("d" + (s.Tick / _tpd) + " ACT f" + kv.Key + " " + kv.Value); _act.Clear(); _trace.Flush(); }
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
                Inc("f" + f + "_" + _siteKind[kv.Key] + "_sites_expired"); // D26.1: city upgrade sites expire too (counted as city)
            }
            _trace?.Dispose();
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
