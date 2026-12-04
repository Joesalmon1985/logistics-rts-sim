using System.Collections.Generic;
using System.Text;
using System.Threading;
using God.Recording;
using God.Sim;
using God.Sim.Population;
using God.Sim.Population.Households;
using God.Sim.Unified;
using God.Train.Env;
using God.Train.Trace;
using God.Train.Live;

namespace God.Game
{
    /// <summary>
    /// D28 E5 stage 3/4: the unified simulation running live inside Unity. The world is built and stepped only through
    /// <see cref="LiveRun"/> (God.World: <c>RunSetup.Build</c> and <c>GodSim.Step(1)</c>, the code god-train runs; equal day-1 hashes
    /// are tested in <c>LiveRunEquivalenceTests</c>), so the brain is the game's own hand-written heuristic.
    /// <para>Threading (stage 4): one dedicated worker thread owns the sim. It builds the world, steps it up to the tick the main
    /// thread allows (<see cref="SetTarget"/>) and, every <see cref="Every"/> ticks, writes a snapshot: the frame (the trace
    /// exporter's own <see cref="TraceFrames.Write"/>, parsed), the events the view draws, and copies of the static rows when they
    /// changed. The main thread never touches sim state while a step runs: it only consumes finished snapshots (<see cref="Drain"/>)
    /// into <see cref="Rec"/>, which the replay view, HUD and inspector read as before. The sim is never written by this class except
    /// through that one step call; the sim stays single-threaded and deterministic.</para>
    /// </summary>
    public sealed class LiveSim : System.IDisposable
    {
        /// <summary>Ticks between snapshots (the view interpolates between them).</summary>
        public const int Every = 20;
        /// <summary>Frames kept for scrubbing back (at 20 ticks a frame, 3,000 frames are 50 sim days).</summary>
        public const int KeepFrames = 3000;
        /// <summary>The worker waits when this many snapshots are not yet consumed (a bounded queue).</summary>
        public const int MaxQueued = 120;

        public readonly string World;
        public readonly long Seed;
        /// <summary>Filled on the main thread from snapshots only.</summary>
        public readonly TraceRecording Rec = TraceRecording.Empty();
        public bool Ready { get; private set; }
        public string Error => _error;
        public int LivingNow { get; private set; }
        public int Dropped { get; private set; }
        public float StartSeconds { get; private set; }
        /// <summary>The sim's tick as the worker last published it (read without touching the sim).</summary>
        public long SimTick => Interlocked.Read(ref _simTick);
        public long Target => Interlocked.Read(ref _target);
        /// <summary>Ticks per second the worker stepped (wall time, averaged over about half a second, 0 when idle).</summary>
        public double TicksPerSecond => Volatile.Read(ref _tps);
        public bool Idle => SimTick >= Target && Volatile.Read(ref _busy) == 0;
        /// <summary>Births and deaths the main thread saw in the last <see cref="Drain"/> (for a toast).</summary>
        public readonly List<string> News = new List<string>();

        // ---- worker-owned (never read by the main thread) ----
        private LiveRun _run;
        private readonly List<int> _ids = new List<int>();
        private readonly HashSet<int> _known = new HashSet<int>();
        private readonly Dictionary<int, bool> _wasAlive = new Dictionary<int, bool>();
        private readonly StringBuilder _fr = new StringBuilder(1 << 16);
        private readonly BodyReading _body = new BodyReading();
        private readonly List<TraceBuilding> _sites = new List<TraceBuilding>(), _buildings = new List<TraceBuilding>();
        private readonly Dictionary<int, TraceBuilding> _siteById = new Dictionary<int, TraceBuilding>(), _buildingById = new Dictionary<int, TraceBuilding>();
        private readonly List<TraceHq> _hqs = new List<TraceHq>(); private readonly Dictionary<int, TraceHq> _hqById = new Dictionary<int, TraceHq>();
        private readonly List<TraceRoad> _roads = new List<TraceRoad>(); private readonly HashSet<int> _roadIds = new HashSet<int>();
        private bool _rowsChanged;
        private float _stepLen = 1f;
        private List<TraceEvent> _pendingEvents = new List<TraceEvent>();
        private List<KeyValuePair<int, int[]>> _pendingLate = new List<KeyValuePair<int, int[]>>();
        private readonly TraceStatic _names;

        // ---- shared ----
        private sealed class Snapshot
        {
            public TraceFrame Frame; public List<TraceEvent> Events; public List<KeyValuePair<int, int[]>> Late;
            public TraceStatic Board; public TraceMeta Meta;
            public TraceBuilding[] Sites, Buildings; public TraceHq[] Hqs; public TraceRoad[] Roads;
        }
        private readonly Queue<Snapshot> _queue = new Queue<Snapshot>();
        private readonly object _qLock = new object(), _simLock = new object();
        private readonly AutoResetEvent _wake = new AutoResetEvent(false);
        private readonly Thread _thread;
        private volatile bool _stop;
        private long _simTick, _target;
        private double _tps;
        private int _busy;
        private string _error;
        private bool _rowsFromQueue;
        /// <summary>Optional phase probe (<c>-liveprobe</c>): set on the sim thread before the first step; read after the thread is idle.</summary>
        public LiveProbe Probe;
        /// <summary>Sim-thread wall time split (ms): Run.Step (sim step + event drain + the view's event reading), territory sync, snapshot (frame write + parse).</summary>
        public double StepMs, SyncMs, SnapshotMs;
        private readonly System.Diagnostics.Stopwatch _split = new System.Diagnostics.Stopwatch();

        public LiveSim(string world, long seed, TraceStatic names, LiveProbe probe = null)
        {
            World = string.IsNullOrEmpty(world) ? "developed3" : world; Seed = seed; _names = names; Probe = probe;
            _thread = new Thread(Loop) { IsBackground = true, Name = "Live sim (" + World + ")" };
            _thread.Start();
        }

        // ------------------------------------------------------------------ main thread

        /// <summary>Lets the worker step up to <paramref name="tick"/> (it never goes back).</summary>
        public void SetTarget(long tick) { Interlocked.Exchange(ref _target, tick); _wake.Set(); }

        /// <summary>Consumes finished snapshots into <see cref="Rec"/>; returns the frames added. Main thread only.</summary>
        public int Drain()
        {
            News.Clear();
            int added = 0;
            while (true)
            {
                Snapshot sn;
                lock (_qLock) { if (_queue.Count == 0) break; sn = _queue.Dequeue(); }
                _wake.Set();
                if (sn.Board != null) { Rec.Static = sn.Board; Rec.Meta = sn.Meta; }
                if (sn.Sites != null) { Rec.Static.Sites = sn.Sites; Rec.Static.Buildings = sn.Buildings; Rec.Static.Hqs = sn.Hqs; Rec.Static.Roads = sn.Roads; Rec.IndexRows(); _rowsFromQueue = true; }
                foreach (var kv in sn.Late) Rec.Late[kv.Key] = kv.Value;
                foreach (var e in sn.Events)
                {
                    Rec.AppendEvent(e.Tick, e.Kind, e.N);
                    if (e.Kind == "born") News.Add("day " + Rec.DayOf(e.Tick) + ": #" + e.Num(0) + " was born to #" + e.Num(1));
                    else if (e.Kind == "death") News.Add("day " + Rec.DayOf(e.Tick) + ": #" + e.Num(0) + " died");
                }
                Rec.Frames.Add(sn.Frame); added++;
                int alive = 0; foreach (var p in sn.Frame.People) if (p.Alive) alive++;
                LivingNow = alive;
                Rec.Meta.Ticks = sn.Frame.Tick; Rec.Meta.Days = (int)(sn.Frame.Tick / Rec.Meta.TicksPerDay) + 1;
                if (!Ready) Ready = true;
            }
            if (Rec.FrameCount > KeepFrames + 200) { int k = Rec.FrameCount - KeepFrames; Rec.DropFrames(k); Dropped += k; }
            return added;
        }

        /// <summary>True when static rows were replaced since the view last synced.</summary>
        public bool TakeRowsChanged() { bool c = _rowsFromQueue; _rowsFromQueue = false; return c; }

        /// <summary>The sim's state hash, read under the step lock (never during a step). Null before the world exists.</summary>
        public ulong? StateHash() { lock (_simLock) return _run != null ? _run.StateHash() : (ulong?)null; }

        /// <summary>The probe's report (null without a probe), read under the step lock.</summary>
        public string ProbeReport() { lock (_simLock) return Probe != null && _run != null ? Probe.Report(_run.Sim) : null; }

        public void Dispose()
        {
            _stop = true; _wake.Set();
            if (_thread != null && _thread.IsAlive) _thread.Join(2000);
        }

        // ------------------------------------------------------------------ worker

        private void Loop()
        {
            try
            {
                var t0 = System.Diagnostics.Stopwatch.StartNew();
                lock (_simLock)
                {
                    _run = LiveRun.Start(World, Seed);
                    var s = _run.State;
                    foreach (var n in s.Population.Npcs)
                        if (Bodies.IsLivingPerson(n) && s.Unification.PersonOf(n.Id) != null) Track(n.Id);
                    _ids.Sort();
                    var meta = new TraceMeta { Seed = Seed, TicksPerDay = _run.TicksPerDay, Every = Every, Brain = "heuristic (hand-written)", Layout = "live", Tribes = s.FactionCount, Persons = _ids.Count };
                    var board = BuildStatic(s);
                    SyncRows();
                    StartSeconds = (float)t0.Elapsed.TotalSeconds;
                    Publish(board, meta);
                    if (Probe != null) s.Probe = Probe; // a host hook, never state (hashes are equal with and without it)
                    Interlocked.Exchange(ref _simTick, _run.Tick);
                }
                var sw = new System.Diagnostics.Stopwatch(); long rateTicks = 0;
                var rate = System.Diagnostics.Stopwatch.StartNew();
                while (!_stop)
                {
                    bool full; lock (_qLock) full = _queue.Count >= MaxQueued;
                    if (full || _run.Tick >= Interlocked.Read(ref _target))
                    {
                        Volatile.Write(ref _busy, 0);
                        if (rate.Elapsed.TotalSeconds > 0.7) { Volatile.Write(ref _tps, 0); rate.Restart(); rateTicks = 0; }
                        _wake.WaitOne(20);
                        continue;
                    }
                    Volatile.Write(ref _busy, 1);
                    lock (_simLock)
                    {
                        _split.Restart(); _run.Step(OnEvents); StepMs += _split.Elapsed.TotalMilliseconds;
                        _split.Restart(); SyncTerritory(); SyncMs += _split.Elapsed.TotalMilliseconds;
                        if (_run.Tick % Every == 0) { _split.Restart(); Publish(null, null); SnapshotMs += _split.Elapsed.TotalMilliseconds; }
                        Interlocked.Exchange(ref _simTick, _run.Tick);
                    }
                    rateTicks++;
                    if (rate.Elapsed.TotalSeconds > 0.5) { Volatile.Write(ref _tps, rateTicks / rate.Elapsed.TotalSeconds); rate.Restart(); rateTicks = 0; }
                }
            }
            catch (System.Exception e) { _error = e.GetType().Name + ": " + e.Message; UnityEngine.Debug.LogError("LIVEVIEW LIVE worker failed: " + e); }
            finally { Volatile.Write(ref _busy, 0); }
        }

        private void Track(int id) { if (_known.Add(id)) { _ids.Add(id); _wasAlive[id] = true; } }

        private void Ev(long tick, string kind, params long[] n) => _pendingEvents.Add(new TraceEvent { Tick = tick, Kind = kind, N = n });

        private void OnEvents(IReadOnlyList<SimEvent> list)
        {
            var s = _run.State; var g = s.Territory.Grid;
            foreach (var e in list)
            {
                switch (e)
                {
                    case SitePlaced sp:
                        AddSite(new TraceBuilding { Id = sp.Site, Design = sp.Design, Level = sp.Level, X = (float)g.X(sp.Node), Z = (float)g.Z(sp.Node), Placed = e.Tick, Founder = sp.Founder, Faction = -1 });
                        Ev(e.Tick, "place", sp.Founder, sp.Site, sp.Design, sp.Level); break;
                    case SiteCompleted sc:
                        if (_siteById.TryGetValue(sc.Site, out var sr)) { sr.Building = sc.Building; sr.Done = e.Tick; _rowsChanged = true; }
                        if (sc.Building != 0 && !_buildingById.ContainsKey(sc.Building))
                            AddBuilding(new TraceBuilding { Id = sc.Building, Design = sc.Design, Level = sc.Level, X = (float)g.X(sc.Node), Z = (float)g.Z(sc.Node), Placed = sr != null ? sr.Placed : e.Tick, Done = e.Tick, Founder = sc.Founder, Site = sc.Site, Faction = FactionOf(sc.Building, sc.Founder) });
                        Ev(e.Tick, "done", sc.Founder, sc.Building, sc.Design, sc.Level); break;
                    case NpcBorn nb:
                        Track(nb.Npc);
                        _pendingLate.Add(new KeyValuePair<int, int[]>(nb.Npc, new[] { (int)nb.Faction, (int)e.Tick, nb.Mother, nb.Generation }));
                        Ev(e.Tick, "born", nb.Npc, nb.Mother, (int)nb.Faction, nb.Node); break;
                    case Struck st:
                        Ev(e.Tick, "strike", st.Actor, st.Target, st.Damage / 1000, st.Killed ? 1 : 0); break;
                    case Deposited dp:
                        Ev(e.Tick, "deposit", dp.Actor, dp.Building, (int)dp.Ware, dp.Units); break;
                    case ControlApplied ca when ca.Control == Prim.Take && (ca.TargetKind == God.Sim.Unified.TargetKind.Building || ca.TargetKind == God.Sim.Unified.TargetKind.Npc):
                        Ev(e.Tick, "take", ca.Actor, ca.TargetKind == God.Sim.Unified.TargetKind.Building ? 1 : 2, ca.TargetId, (int)ca.Ware); break;
                }
            }
        }

        private int FactionOf(int building, int founder)
        {
            var s = _run.State;
            var b = s.Unification.BuildingById(building);
            int fa = b != null ? b.Faction : -1;
            if (fa < 0 && founder > 0) { var fn = s.Population.Find(founder); if (fn != null) fa = (int)fn.Faction; }
            return fa;
        }

        private void AddSite(TraceBuilding r) { if (_siteById.ContainsKey(r.Id)) return; _siteById[r.Id] = r; _sites.Add(r); _rowsChanged = true; }
        private void AddBuilding(TraceBuilding r) { _buildingById[r.Id] = r; _buildings.Add(r); _rowsChanged = true; }

        /// <summary>Buildings and sites present in state that no event introduced (the scenario's start), as the exporter's SyncBuildings.</summary>
        private void SyncRows()
        {
            var s = _run.State; var g = s.Territory.Grid;
            foreach (var b in s.Unification.Buildings)
            {
                if (_buildingById.ContainsKey(b.Id) || RoadRules.IsRoad(s, b.Cat)) continue;
                AddBuilding(new TraceBuilding { Id = b.Id, Design = b.Cat, Level = b.Level, X = (float)g.X(b.Node), Z = (float)g.Z(b.Node), Placed = _run.Tick, Done = _run.Tick, Founder = b.Founder, Faction = FactionOf(b.Id, b.Founder) });
            }
            foreach (var x in s.Unification.Sites)
                AddSite(new TraceBuilding { Id = x.Id, Design = x.Design, Level = x.Level, X = (float)g.X(x.Node), Z = (float)g.Z(x.Node), Placed = x.Placed, Founder = x.Founder, Faction = -1 });
            SyncTerritory();
        }

        /// <summary>HQs and roads as first seen, as the exporter's SyncTerritory.</summary>
        private void SyncTerritory()
        {
            var s = _run.State; var g = s.Territory.Grid; var tt = s.Territory; long now = _run.Tick;
            foreach (var h in tt.Hqs)
            {
                if (!_hqById.TryGetValue(h.Id, out var r))
                {
                    r = new TraceHq { Id = h.Id, Faction = (int)h.Faction, X = (float)g.X(h.Node), Z = (float)g.Z(h.Node), Radius = s.Tuning.Unification.D20.HqDevRadius * _stepLen, CityRadius = s.Tuning.Unification.D20.CityDevRadius * _stepLen };
                    _hqById[h.Id] = r; _hqs.Add(r); _rowsChanged = true;
                }
                if (!h.Site && r.DoneTick < 0) { r.DoneTick = now; _rowsChanged = true; Ev(now, "hq", 0, h.Id, (int)h.Faction, 0); }
                if (!h.Site && h.Citadel && r.CityTick < 0) { r.CityTick = now; r.City = true; _rowsChanged = true; Ev(now, "city", 0, h.Id, (int)h.Faction, 0); }
            }
            foreach (var rd in tt.Roads)
            {
                if (_roadIds.Contains(rd.Id) || rd.Nodes == null || rd.Nodes.Length < 2) continue;
                _roadIds.Add(rd.Id);
                int n0 = rd.Nodes[0], n1 = rd.Nodes[rd.Nodes.Length - 1];
                _roads.Add(new TraceRoad { Id = rd.Id, Faction = (int)rd.Faction, X1 = (float)g.X(n0), Z1 = (float)g.Z(n0), X2 = (float)g.X(n1), Z2 = (float)g.Z(n1), Tick = now });
                _rowsChanged = true;
                Ev(now, "road", 0, rd.Id, (int)rd.Faction, rd.Nodes.Length - 1);
            }
        }

        /// <summary>A snapshot of the living (and the dead, as short rows), written by the exporter's frame code, parsed on this thread.</summary>
        private void Publish(TraceStatic board, TraceMeta meta)
        {
            TraceFrames.Write(_fr, _run.State, _run.Tick, _ids, true, _body);
            var f = TraceRecording.ParseFrame(_fr.ToString());
            foreach (var p in f.People)
                if (!p.Alive && _wasAlive.TryGetValue(p.Id, out bool was) && was) { _wasAlive[p.Id] = false; Ev(f.Tick, "death", p.Id, 0, 0, 0); }
            var sn = new Snapshot { Frame = f, Events = _pendingEvents, Late = _pendingLate, Board = board, Meta = meta };
            _pendingEvents = new List<TraceEvent>(); _pendingLate = new List<KeyValuePair<int, int[]>>();
            if (_rowsChanged || board != null)
            {
                _rowsChanged = false;
                sn.Sites = _sites.ConvertAll(Clone).ToArray(); sn.Buildings = _buildings.ConvertAll(Clone).ToArray();
                sn.Hqs = _hqs.ConvertAll(h => new TraceHq { Id = h.Id, Faction = h.Faction, X = h.X, Z = h.Z, Radius = h.Radius, CityRadius = h.CityRadius, City = h.City, DoneTick = h.DoneTick, CityTick = h.CityTick }).ToArray();
                sn.Roads = _roads.ToArray();
            }
            lock (_qLock) _queue.Enqueue(sn);
        }

        private static TraceBuilding Clone(TraceBuilding b) => new TraceBuilding { Id = b.Id, Design = b.Design, Level = b.Level, Site = b.Site, Building = b.Building, Founder = b.Founder, Faction = b.Faction, X = b.X, Z = b.Z, Placed = b.Placed, Done = b.Done };

        // ------------------------------------------------------------------ static (the board; read once on the worker)

        private TraceStatic BuildStatic(GodState s)
        {
            var st = new TraceStatic(); var g = s.Territory.Grid; var topo = g.Topology;
            st.HexEdge = (float)BoardTopology.HexEdgeLength;
            var kinds = s.Unification.HexKinds;
            st.Hexes = new TraceHex[topo.HexCount];
            for (int h = 0; h < topo.HexCount; h++) st.Hexes[h] = new TraceHex { X = R(topo.HexX(h)), Z = R(topo.HexZ(h)), Kind = h < kinds.Length ? (int)kinds[h] : 7 };
            int i0 = g.IMin + 5, j0 = g.JMin + 5;
            st.Dirs = new float[6, 2];
            for (int d = 0; d < 6; d++) { st.Dirs[d, 0] = R(Lattice.X(i0 + NodeGrid.DI[d], j0 + NodeGrid.DJ[d]) - Lattice.X(i0, j0)); st.Dirs[d, 1] = R(Lattice.Z(i0 + NodeGrid.DI[d], j0 + NodeGrid.DJ[d]) - Lattice.Z(i0, j0)); }
            { double dv = Lattice.X(i0 + NodeGrid.DI[0], j0 + NodeGrid.DJ[0]) - Lattice.X(i0, j0), dz = Lattice.Z(i0 + NodeGrid.DI[0], j0 + NodeGrid.DJ[0]) - Lattice.Z(i0, j0); _stepLen = (float)System.Math.Sqrt(dv * dv + dz * dz); }
            var water = new List<TracePoint>(); foreach (var w in s.Unification.WaterPoints) water.Add(new TracePoint { Id = w.Id, X = R(g.X(w.Node)), Z = R(g.Z(w.Node)), Value = w.Fresh ? 1 : 0 });
            var forage = new List<TracePoint>(); foreach (var fp in s.Unification.ForagePlaces) forage.Add(new TracePoint { Id = fp.Id, X = R(g.X(fp.Node)), Z = R(g.Z(fp.Node)), Value = (int)fp.Ware });
            var raw = new List<TracePoint>(); foreach (var rn in s.Unification.RawNodes) raw.Add(new TracePoint { Id = rn.Id, X = R(g.X(rn.Node)), Z = R(g.Z(rn.Node)), Value = (int)rn.Ware, Extra = rn.Cap });
            st.Water = water.ToArray(); st.Forage = forage.ToArray(); st.Raw = raw.ToArray();
            if (_names != null) { foreach (var kv in _names.DesignNames) st.DesignNames[kv.Key] = kv.Value; foreach (var kv in _names.WareNames) st.WareNames[kv.Key] = kv.Value; }
            foreach (Ware w in System.Enum.GetValues(typeof(Ware))) if (!st.WareNames.ContainsKey((int)w)) st.WareNames[(int)w] = w.ToString();
            return st;
        }

        private static float R(double v) => (float)System.Math.Round(v, 1);
    }
}
