using System;
using System.Collections.Generic;
using System.Linq;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using TargetKind = God.Sim.Unified.TargetKind;

namespace God.Train.Heuristic
{
    /// <summary>
    /// D19 WP1 evidence counters (runner side; reads events and state only, never changes a hash): goods moved between settlements and
    /// birth tribes, building utilisation, tool productivity and prosperity per household, settlement and maternal lineage.
    /// Every leaf of <see cref="Report"/> is a whole number that sums across runs (a key ending in <c>_max</c> merges by maximum), so a
    /// batch summary is <see cref="MergeTrees"/> followed by <see cref="Derive"/>.
    /// </summary>
    public sealed class EvidenceObserver
    {
        readonly GodState _s;
        readonly Func<int, bool> _mine;
        readonly SettlementObserver _set;
        readonly HeuristicPolicy _heur;
        readonly int _radius, _baseDay;
        readonly int _tpd;

        // ---- (a) goods moved ----
        struct Origin { public int Settle, Node, Tribe; }
        readonly Dictionary<int, Origin> _origin = new Dictionary<int, Origin>();
        readonly Dictionary<int, int> _lastCollectLot = new Dictionary<int, int>();
        readonly Dictionary<int, int> _binBuilding = new Dictionary<int, int>();
        readonly Dictionary<int, int> _nodeSettle = new Dictionary<int, int>();
        readonly SortedDictionary<string, long> _moves = new SortedDictionary<string, long>(StringComparer.Ordinal);

        // ---- (b) buildings ----
        sealed class BRec { public string Design; public long Done, Gone = -1; public long Uses, Deposits, Occupies, Takes, FullDone, FullSubmit; }
        readonly Dictionary<int, BRec> _b = new Dictionary<int, BRec>();

        // ---- (c) tools ----
        readonly Dictionary<int, (Ware ware, long units)> _pendCollect = new Dictionary<int, (Ware, long)>();
        readonly Dictionary<int, long> _pendLabour = new Dictionary<int, long>();
        readonly SortedDictionary<string, long> _tool = new SortedDictionary<string, long>(StringComparer.Ordinal);

        // ---- (d) households ----
        readonly Dictionary<int, long> _made = new Dictionary<int, long>(), _used = new Dictionary<int, long>();
        readonly Dictionary<int, int> _sleepBuilding = new Dictionary<int, int>(); // person -> building slept in at the last night
        Dictionary<int, int> _baseBuilding; Dictionary<int, int> _baseSettle; List<int> _baseAlive; int _baseAt = -1;

        public EvidenceObserver(GodState s, Func<int, bool> mine, SettlementObserver settlements, HeuristicPolicy heur, int days)
        {
            _s = s; _mine = mine; _set = settlements; _heur = heur;
            _radius = s.Tuning.Unification.UN5.SettlementRadius; _tpd = s.Setup.TicksPerDay;
            _baseDay = Math.Max(0, Math.Min(5, days / 2));
        }

        // ---------------- settlements of places ----------------

        int Root(int id) { while (id >= 0 && id < _set.All.Count && _set.All[id].MergedInto >= 0) id = _set.All[id].MergedInto; return id; }
        int SettleOfBuilding(int b) => _set.BuildingSettlement.TryGetValue(b, out int x) ? Root(x) : -1;
        int SettleOfNode(int node)
        {
            if (_nodeSettle.TryGetValue(node, out int c)) return c;
            var g = _s.Territory.Grid; int best = -1, bd = int.MaxValue;
            foreach (var b in _s.Unification.Buildings)
            {
                if (!_set.BuildingSettlement.ContainsKey(b.Id)) continue;
                int d = g.Distance(node, b.Node);
                if (d <= _radius && d < bd) { bd = d; best = SettleOfBuilding(b.Id); }
            }
            return _nodeSettle[node] = best;
        }
        int NodeOf(int npc) { var n = _s.Population.Find(npc); return n == null ? -1 : n.Node; }
        int TribeOf(int npc) { var n = _s.Population.Find(npc); return n == null ? -1 : (int)n.Faction; }
        int BuildingOfBin(int bin)
        {
            if (_binBuilding.TryGetValue(bin, out int b)) return b;
            foreach (var x in _s.Unification.Buildings) if (x.Storage == bin) return _binBuilding[bin] = x.Id;
            return 0;
        }
        static void Add(SortedDictionary<string, long> d, string k, long by = 1) => d[k] = (d.TryGetValue(k, out long v) ? v : 0) + by;

        Origin OriginOf(int lot) => _origin.TryGetValue(lot, out var o) ? o : new Origin { Settle = -1, Node = -1, Tribe = -1 };

        /// <summary>Classifies one end use of <paramref name="units"/> of lot <paramref name="lot"/> at a place, by a person.</summary>
        void Moved(string kind, Ware w, int lot, int units, int destSettle, int destNode, int destTribe)
        {
            if (units <= 0 || !_origin.TryGetValue(lot, out var o)) return;
            Add(_moves, "totals." + kind + ".units", units);
            if (o.Settle < 0 || destSettle < 0) Add(_moves, "totals." + kind + ".unplaced_units", units);
            else if (o.Settle == destSettle) Add(_moves, "totals." + kind + ".same_settlement_units", units);
            else
            {
                Add(_moves, "totals." + kind + ".cross_settlement_units", units);
                long edges = o.Node >= 0 && destNode >= 0 ? (long)_s.Territory.Grid.Distance(o.Node, destNode) * units : 0;
                string k = "settlement." + kind + "." + w + ".";
                Add(_moves, k + "lots"); Add(_moves, k + "units", units); Add(_moves, k + "unit_edges", edges);
            }
            if (o.Tribe < 0 || destTribe < 0) { }
            else if (o.Tribe == destTribe) Add(_moves, "totals." + kind + ".same_tribe_units", units);
            else
            {
                Add(_moves, "totals." + kind + ".cross_tribe_units", units);
                long edges = o.Node >= 0 && destNode >= 0 ? (long)_s.Territory.Grid.Distance(o.Node, destNode) * units : 0;
                string k = "tribe." + kind + "." + w + ".";
                Add(_moves, k + "lots"); Add(_moves, k + "units", units); Add(_moves, k + "unit_edges", edges);
            }
        }

        BRec Rec(int id, ushort cat, long done)
        {
            if (!_b.TryGetValue(id, out var r)) _b[id] = r = new BRec { Design = CatId.Code(cat), Done = done };
            return r;
        }

        public void OnEvent(SimEvent e, long tick)
        {
            switch (e)
            {
                case Produced pr when pr.Lot != 0:
                {
                    int actor = pr.Npc;
                    int node = actor > 0 ? NodeOf(actor) : -1;
                    var o = new Origin { Settle = node >= 0 ? SettleOfNode(node) : -1, Node = node, Tribe = actor > 0 ? TribeOf(actor) : -1 };
                    _origin[pr.Lot] = o; if (pr.IntoLot != 0 && !_origin.ContainsKey(pr.IntoLot)) _origin[pr.IntoLot] = o;
                    if (pr.Reason == ProduceReason.Collected) _lastCollectLot[actor] = pr.Lot;
                    if (pr.Reason == ProduceReason.Crafted && _mine(actor)) _made[actor] = (_made.TryGetValue(actor, out long q) ? q : 0) + pr.Count;
                    break;
                }
                case RawCollected rc:
                    if (_lastCollectLot.TryGetValue(rc.Actor, out int cl) && _origin.TryGetValue(cl, out var oc))
                    {   // the collection shelter the units are reserved at is where they were collected
                        int sb = SettleOfBuilding(rc.Building); if (sb >= 0) { oc.Settle = sb; _origin[cl] = oc; }
                        _lastCollectLot.Remove(rc.Actor);
                    }
                    if (_mine(rc.Actor)) _pendCollect[rc.Actor] = (rc.Ware, rc.Units);
                    break;
                case LabourContributed lc when _mine(lc.Actor):
                    _pendLabour[lc.Actor] = (_pendLabour.TryGetValue(lc.Actor, out long pl) ? pl : 0) + lc.Ticks;
                    break;
                case ItemMoved im:
                {
                    if (im.Lot != 0 && !_origin.ContainsKey(im.Lot) && im.ParentLot != 0 && _origin.TryGetValue(im.ParentLot, out var po)) _origin[im.Lot] = po;
                    if (im.IntoLot != 0 && im.IntoLot != im.Lot && _origin.TryGetValue(im.Lot, out var mo) && !_origin.ContainsKey(im.IntoLot)) _origin[im.IntoLot] = mo;
                    if (!_mine(im.Actor)) break;
                    if (im.Reason == MoveReason.Deposit && im.ToKind == HolderKind.Bin)
                    {
                        int b = BuildingOfBin(im.ToId);
                        Moved("deposit", im.Ware, im.Lot, im.Count, b != 0 ? SettleOfBuilding(b) : -1, b != 0 ? (_s.Unification.BuildingById(b)?.Node ?? -1) : -1, TribeOf(im.Actor));
                    }
                    else if (im.Reason == MoveReason.HandOver && im.ToKind == HolderKind.Carry)
                        Moved("handover", im.Ware, im.Lot, im.Count, SettleOfNode(NodeOf(im.ToId)), NodeOf(im.ToId), TribeOf(im.ToId));
                    else if (im.ToKind == HolderKind.Carry && (im.FromKind == HolderKind.Bin || im.FromKind == HolderKind.Carry) && im.Reason != MoveReason.HandOver)
                        Moved("acquired", im.Ware, im.Lot, im.Count, SettleOfNode(NodeOf(im.Actor)), NodeOf(im.Actor), TribeOf(im.Actor));
                    break;
                }
                case Consumed cn when cn.Npc > 0 && _mine(cn.Npc) && (cn.Reason == ConsumeReason.Eaten || cn.Reason == ConsumeReason.Built || cn.Reason == ConsumeReason.Wear):
                    _used[cn.Npc] = (_used.TryGetValue(cn.Npc, out long qu) ? qu : 0) + cn.Count;
                    if (cn.Lot != 0) Moved("use", cn.Ware, cn.Lot, cn.Count, SettleOfNode(NodeOf(cn.Npc)), NodeOf(cn.Npc), TribeOf(cn.Npc));
                    break;
                case InteractionCompleted ic when _mine(ic.Actor):
                {
                    string tool = ic.Tool != Ware.None ? ic.Tool.ToString() : "none";
                    if (ic.Status == MotorStatus.Accepted && ic.Effect == EffectKind.CollectRaw && _pendCollect.TryGetValue(ic.Actor, out var pc))
                    {
                        string k = "collect." + pc.ware + "." + tool + ".";
                        Add(_tool, k + "actions"); Add(_tool, k + "units", pc.units);
                    }
                    else if (ic.Status == MotorStatus.Accepted && ic.Effect == EffectKind.Labour && _pendLabour.TryGetValue(ic.Actor, out long lu))
                    {
                        string k = "labour.site." + tool + ".";
                        Add(_tool, k + "actions"); Add(_tool, k + "units", lu);
                    }
                    _pendCollect.Remove(ic.Actor); _pendLabour.Remove(ic.Actor);
                    if (ic.Status == MotorStatus.Accepted && ic.ToolLot != 0)
                        Moved("tool_use", ic.Tool, ic.ToolLot, 1, SettleOfNode(NodeOf(ic.Actor)), NodeOf(ic.Actor), TribeOf(ic.Actor));
                    if (ic.TargetKind == TargetKind.Building && _b.TryGetValue(ic.Target, out var br))
                    {
                        if (ic.Status == MotorStatus.Accepted) br.Uses++; else if (ic.Status == MotorStatus.Full) br.FullDone++;
                    }
                    break;
                }
                case Deposited dp when _mine(dp.Actor) && _b.TryGetValue(dp.Building, out var bd): bd.Deposits++; break;
                case OccupancyChanged ocu when ocu.Entered && _mine(ocu.Actor) && _b.TryGetValue(ocu.Building, out var bo): bo.Occupies++; break;
                case ControlApplied ca when ca.Control == Prim.Take && ca.TargetKind == TargetKind.Building && _mine(ca.Actor) && _b.TryGetValue(ca.TargetId, out var bt): bt.Takes++; break;
                case ControlFailed cf when cf.Control == Prim.Use && cf.Status == MotorStatus.Full && _mine(cf.Actor):
                {   // the refused submission's target is the brain's previous submission (heuristic brain only)
                    var mind = _heur?.MindOf(cf.Actor);
                    if (mind != null && mind.LastControl == Prim.Use && mind.LastTargetKind == TargetKind.Building && _b.TryGetValue(mind.LastTargetId, out var bf)) bf.FullSubmit++;
                    else Add(_tool, "unattributed_use_full_refusals");
                    break;
                }
                case SiteCompleted sc: if (sc.Building != 0) Rec(sc.Building, sc.Design, tick); break; // D23: a road completes no building
            }
        }

        /// <summary>Once a night, after <see cref="SettlementObserver.Night"/>: refresh the place caches, register unseen buildings, note who sleeps where.</summary>
        public void Night(int day, long tick, IEnumerable<int> ids)
        {
            _nodeSettle.Clear();
            var present = new HashSet<int>();
            foreach (var b in _s.Unification.Buildings) { present.Add(b.Id); Rec(b.Id, b.Cat, b.Completed); }
            foreach (var kv in _b) if (kv.Value.Gone < 0 && !present.Contains(kv.Key)) kv.Value.Gone = tick;
            foreach (int id in ids)
            {
                var n = _s.Population.Find(id); if (n == null || !n.Alive) continue;
                _sleepBuilding[id] = _s.Unification.PersonOf(id)?.Occupying ?? 0;
            }
            if (day == _baseDay && _baseAt < 0)
            {
                _baseAt = day; _baseAlive = new List<int>(); _baseBuilding = new Dictionary<int, int>(); _baseSettle = new Dictionary<int, int>();
                foreach (int id in ids)
                {
                    var n = _s.Population.Find(id); if (n == null || !n.Alive) continue;
                    _baseAlive.Add(id); int b = _sleepBuilding.TryGetValue(id, out int x) ? x : 0;
                    _baseBuilding[id] = b; _baseSettle[id] = b != 0 ? SettleOfBuilding(b) : -1;
                }
            }
        }

        // ---------------- report ----------------

        static Dictionary<string, object> Tree(SortedDictionary<string, long> flat)
        {
            var root = new Dictionary<string, object>();
            foreach (var kv in flat) PutDeep(root, kv.Key.Split('.'), kv.Value);
            return root;
        }
        static void PutDeep(Dictionary<string, object> d, string[] parts, long v)
        {
            for (int i = 0; i < parts.Length - 1; i++)
            {
                if (!d.TryGetValue(parts[i], out var o)) d[parts[i]] = o = new Dictionary<string, object>();
                d = (Dictionary<string, object>)o;
            }
            d[parts[parts.Length - 1]] = v;
        }

        static string Bucket(long v) => v <= 0 ? "b0" : v < 5 ? "b1_4" : v < 10 ? "b5_9" : v < 20 ? "b10_19" : v < 50 ? "b20_49" : "b50_up";

        int Held(int id) { var n = _s.Population.Find(id); long u = 0; if (n?.Carry != null) foreach (var l in n.Carry) if (l.Id != 0 && l.Count > 0) u += l.Count; return (int)u; }

        /// <summary>Adds the group statistics of one kind ("household", "settlement", "lineage") to <paramref name="flat"/>.</summary>
        void Groups(SortedDictionary<string, long> flat, string kind, SortedDictionary<string, List<int>> groups, Func<string, long> stored, Func<int, int> motherOf, Func<string, int, bool> bornInto)
        {
            foreach (var kv in groups)
            {
                var m = kv.Value; var alive = m.Where(i => _s.Population.Find(i)?.Alive == true).ToList();
                long held = alive.Sum(i => Held(i)), st = stored(kv.Key), made = m.Sum(i => _made.TryGetValue(i, out long a) ? a : 0), used = m.Sum(i => _used.TryGetValue(i, out long b) ? b : 0);
                long children = alive.Count(i => _s.Population.Find(i).Stage == LifeStage.Child);
                long born = 0; foreach (var p in _s.Population.Npcs) if (p.Alive && !_baseAliveSet.Contains(p.Id) && bornInto(kv.Key, p.Id)) born++;
                string k = "prosperity." + kind + ".";
                Add(flat, k + "groups"); Add(flat, k + "members_at_baseline", m.Count); Add(flat, k + "members_alive_end", alive.Count); Add(flat, k + "children_alive_end", children);
                Add(flat, k + "born_alive_end", born); Add(flat, k + "goods_held", held); Add(flat, k + "goods_stored", st); Add(flat, k + "goods_made", made); Add(flat, k + "goods_used", used);
                Add(flat, k + "groups_all_survived", alive.Count == m.Count ? 1 : 0); Add(flat, k + "groups_extinct", alive.Count == 0 ? 1 : 0);
                Add(flat, k + "size_hist." + (m.Count >= 6 ? "6_up" : m.Count.ToString()));
                Add(flat, k + "goods_hist." + Bucket(held + st));
                string mx = k + "goods_per_group_max"; flat[mx] = Math.Max(flat.TryGetValue(mx, out long cur) ? cur : 0, held + st);
            }
        }
        HashSet<int> _baseAliveSet = new HashSet<int>();

        /// <summary>The counters of this run; <paramref name="motherOf"/> and <paramref name="lineOf"/> read the run's life records.</summary>
        public Dictionary<string, object> Report(long endTick, Func<int, int> motherOf, Func<int, int> lineOf)
        {
            var root = new Dictionary<string, object>();
            root["goods_moved"] = Tree(_moves);
            // buildings by design
            var bf = new SortedDictionary<string, long>(StringComparer.Ordinal);
            foreach (var r in _b.Values)
            {
                long end = r.Gone >= 0 ? r.Gone : endTick; long days = Math.Max(0, end - r.Done) / _tpd;
                string k = r.Design + ".";
                Add(bf, k + "buildings"); Add(bf, k + "building_days", days); Add(bf, k + "uses", r.Uses); Add(bf, k + "deposits", r.Deposits); Add(bf, k + "occupancies", r.Occupies); Add(bf, k + "takes", r.Takes);
                Add(bf, k + "use_full_refused_at_completion", r.FullDone); Add(bf, k + "use_full_refused_at_submission", r.FullSubmit);
                bool idle = r.Uses + r.Deposits + r.Occupies + r.Takes == 0;
                Add(bf, k + "never_used", idle ? 1 : 0); Add(bf, k + "never_used_building_days", idle ? days : 0);
            }
            if (_tool.TryGetValue("unattributed_use_full_refusals", out long ua)) Add(bf, "unattributed_use_full_refusals", ua);
            root["buildings"] = Tree(bf);
            var tf = new SortedDictionary<string, long>(_tool.Where(kv => kv.Key != "unattributed_use_full_refusals").ToDictionary(kv => kv.Key, kv => kv.Value), StringComparer.Ordinal);
            root["tool_productivity"] = Tree(tf);
            // prosperity
            var pf = new SortedDictionary<string, long>(StringComparer.Ordinal);
            if (_baseAlive != null)
            {
                _baseAliveSet = new HashSet<int>(_baseAlive);
                // households: baseline sleepers of one building; a child joins its mother's building; no building = a household of one
                var hh = new SortedDictionary<string, List<int>>(StringComparer.Ordinal);
                foreach (int id in _baseAlive)
                {
                    var n = _s.Population.Find(id); int b = _baseBuilding[id];
                    if (n.Stage == LifeStage.Child) { int mo = motherOf(id); if (mo > 0 && _baseBuilding.TryGetValue(mo, out int mb)) b = mb; }
                    string key = b != 0 ? "b" + b : "o" + id;
                    if (!hh.TryGetValue(key, out var l)) hh[key] = l = new List<int>(); l.Add(id);
                }
                var hmem = hh.ToDictionary(kv => kv.Key, kv => new HashSet<int>(kv.Value));
                Groups(pf, "household", hh, key => key[0] == 'b' ? StoredIn(int.Parse(key.Substring(1))) : 0, motherOf, (key, child) => { int mo = motherOf(child); return mo > 0 && hmem[key].Contains(mo); });
                var ss = new SortedDictionary<string, List<int>>(StringComparer.Ordinal);
                foreach (int id in _baseAlive) { string key = "s" + _baseSettle[id]; if (!ss.TryGetValue(key, out var l)) ss[key] = l = new List<int>(); l.Add(id); }
                var smem = ss.ToDictionary(kv => kv.Key, kv => new HashSet<int>(kv.Value));
                Groups(pf, "settlement", ss, key => { int sid = int.Parse(key.Substring(1)); return sid < 0 ? 0 : _s.Unification.Buildings.Where(b => SettleOfBuilding(b.Id) == sid).Sum(b => (long)Buildings.Stored(_s, b)); }, motherOf, (key, child) => { int mo = motherOf(child); return mo > 0 && smem[key].Contains(mo); });
                var ll = new SortedDictionary<string, List<int>>(StringComparer.Ordinal);
                foreach (int id in _baseAlive) { string key = "l" + lineOf(id); if (!ll.TryGetValue(key, out var l)) ll[key] = l = new List<int>(); l.Add(id); }
                Groups(pf, "lineage", ll, key => 0, motherOf, (key, child) => "l" + lineOf(child) == key);
            }
            var pt = Tree(pf); root["prosperity"] = pt.TryGetValue("prosperity", out var pv) ? pv : new Dictionary<string, object>();
            return root;
        }

        long StoredIn(int building) { var b = _s.Unification.BuildingById(building); return b == null ? 0 : Buildings.Stored(_s, b); }

        // ---------------- merge across runs, derived ratios ----------------

        /// <summary>Sums the leaves of several reports (keys ending <c>_max</c>: the maximum).</summary>
        public static Dictionary<string, object> MergeTrees(IEnumerable<Dictionary<string, object>> trees)
        {
            var res = new SortedDictionary<string, object>(StringComparer.Ordinal);
            foreach (var t in trees) if (t != null) MergeInto(res, t);
            return ToPlain(res);
        }
        static Dictionary<string, object> ToPlain(SortedDictionary<string, object> d)
        {
            var r = new Dictionary<string, object>();
            foreach (var kv in d) r[kv.Key] = kv.Value is SortedDictionary<string, object> sd ? ToPlain(sd) : kv.Value;
            return r;
        }
        static void MergeInto(SortedDictionary<string, object> into, Dictionary<string, object> from)
        {
            foreach (var kv in from)
            {
                if (kv.Value is Dictionary<string, object> sub)
                {
                    if (!into.TryGetValue(kv.Key, out var o)) into[kv.Key] = o = new SortedDictionary<string, object>(StringComparer.Ordinal);
                    MergeInto((SortedDictionary<string, object>)o, sub);
                }
                else
                {
                    long v = Convert.ToInt64(kv.Value), cur = into.TryGetValue(kv.Key, out var c) ? (long)c : 0;
                    into[kv.Key] = kv.Key.EndsWith("_max", StringComparison.Ordinal) ? Math.Max(cur, v) : cur + v;
                }
            }
        }

        static double Ratio(long a, long b, int dec = 3) => b > 0 ? Math.Round((double)a / b, dec) : 0;
        static long L(Dictionary<string, object> d, string k) => d.TryGetValue(k, out var o) && !(o is Dictionary<string, object>) ? Convert.ToInt64(o) : 0;

        /// <summary>Adds the ratios that make the merged sums readable (in place); call on the merged tree only.</summary>
        public static void Derive(Dictionary<string, object> t)
        {
            if (t.TryGetValue("buildings", out var bo))
                foreach (var kv in ((Dictionary<string, object>)bo).ToList())
                    if (kv.Value is Dictionary<string, object> d)
                    {
                        d["uses_per_building_day"] = Ratio(L(d, "uses"), L(d, "building_days"));
                        d["never_used_share"] = Ratio(L(d, "never_used"), L(d, "buildings"));
                    }
            if (t.TryGetValue("tool_productivity", out var to))
                foreach (var grp in ((Dictionary<string, object>)to).Values.OfType<Dictionary<string, object>>())
                    foreach (var ware in grp.Values.OfType<Dictionary<string, object>>())
                    {
                        // collect.<ware>.<tool>.{actions,units}; labour.site.<tool>.{...}
                        foreach (var leaf in ware.Values.OfType<Dictionary<string, object>>()) if (leaf.ContainsKey("actions")) leaf["units_per_action"] = Ratio(L(leaf, "units"), L(leaf, "actions"));
                        if (ware.ContainsKey("actions")) ware["units_per_action"] = Ratio(L(ware, "units"), L(ware, "actions"));
                    }
            if (t.TryGetValue("prosperity", out var po))
                foreach (var d in ((Dictionary<string, object>)po).Values.OfType<Dictionary<string, object>>())
                {
                    long g = L(d, "groups"), m = L(d, "members_at_baseline");
                    d["mean_members"] = Ratio(m, g, 2); d["survival_share"] = Ratio(L(d, "members_alive_end"), m);
                    d["mean_goods_held"] = Ratio(L(d, "goods_held"), g, 2); d["mean_goods_stored"] = Ratio(L(d, "goods_stored"), g, 2);
                    d["mean_goods_made"] = Ratio(L(d, "goods_made"), g, 2); d["mean_goods_used"] = Ratio(L(d, "goods_used"), g, 2);
                    d["mean_children_alive_end"] = Ratio(L(d, "children_alive_end"), g, 2); d["mean_born_alive_end"] = Ratio(L(d, "born_alive_end"), g, 2);
                }
        }
    }
}
