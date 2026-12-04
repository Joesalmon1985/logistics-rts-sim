using System.Collections.Generic;
using System.Text;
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
    /// D28 E5 stage 3: the unified simulation running live inside Unity. The world is built and stepped only through
    /// <see cref="LiveRun"/> (God.World: <c>RunSetup.Build</c> and <c>GodSim.Step(1)</c>, the code god-train runs; equal day-1 hashes
    /// are tested in <c>LiveRunEquivalenceTests</c>), so the brain is the game's own hand-written heuristic. This class never changes
    /// sim state: it calls the step entry point on a per-frame time budget and READS state into a growing
    /// <see cref="TraceRecording"/> (frames written by the trace exporter's own <see cref="TraceFrames.Write"/>, plus the static rows
    /// and the few events the view draws), which the replay view shows unchanged.
    /// </summary>
    public sealed class LiveSim
    {
        /// <summary>Ticks between recorded frames (the view interpolates between them).</summary>
        public const int Every = 20;
        /// <summary>Frames kept for scrubbing back (at 20 ticks a frame, 3,000 frames are 50 sim days).</summary>
        public const int KeepFrames = 3000;

        public readonly LiveRun Run;
        public readonly TraceRecording Rec = TraceRecording.Empty();
        public double TicksPerSecond { get; private set; }
        public float StepMsLastFrame { get; private set; }
        public int LivingNow { get; private set; }
        /// <summary>Frames dropped from the front since the start (the view shifts its playhead by this).</summary>
        public int Dropped { get; private set; }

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
        private readonly System.Diagnostics.Stopwatch _sw = new System.Diagnostics.Stopwatch();
        private double _rateTicks, _rateSeconds;
        private float _stepStepLen = 1f;

        /// <summary>True when static rows were added since the view last synced (the view calls <see cref="TakeRowsChanged"/>).</summary>
        public bool TakeRowsChanged() { bool c = _rowsChanged; _rowsChanged = false; return c; }

        public LiveSim(string world, long seed, TraceStatic names)
        {
            Run = LiveRun.Start(world, seed);
            var s = Run.State;
            var m = Rec.Meta;
            m.Seed = seed; m.TicksPerDay = Run.TicksPerDay; m.Every = Every; m.Brain = "heuristic (hand-written)"; m.Layout = "live";
            m.Tribes = s.FactionCount;
            foreach (var n in s.Population.Npcs)
                if (Bodies.IsLivingPerson(n) && s.Unification.PersonOf(n.Id) != null) Track(n.Id);
            _ids.Sort();
            m.Persons = _ids.Count;
            BuildStatic(s, names);
            SyncRows();
            Frame();
            Rec.IndexRows();
        }

        private void Track(int id) { if (_known.Add(id)) { _ids.Add(id); _wasAlive[id] = true; } }

        // ------------------------------------------------------------------ stepping

        /// <summary>
        /// Steps the simulation towards <paramref name="wantTicks"/> ticks, stopping when <paramref name="budgetMs"/> of real time is
        /// used (a frame is never blocked for long). Returns the ticks stepped.
        /// </summary>
        public int Pump(double wantTicks, float budgetMs)
        {
            _sw.Restart();
            int done = 0;
            while (done < wantTicks && _sw.Elapsed.TotalMilliseconds < budgetMs)
            {
                Run.Step(OnEvents);
                done++;
                SyncTerritory();
                if (Run.Tick % Every == 0) Frame();
            }
            _sw.Stop();
            StepMsLastFrame = (float)_sw.Elapsed.TotalMilliseconds;
            _rateTicks += done; _rateSeconds += _sw.Elapsed.TotalSeconds;
            if (_rateSeconds > 0.5) { TicksPerSecond = _rateTicks / _rateSeconds; _rateTicks = 0; _rateSeconds = 0; }
            if (_rowsChanged) { Rec.Static.Sites = _sites.ToArray(); Rec.Static.Buildings = _buildings.ToArray(); Rec.Static.Hqs = _hqs.ToArray(); Rec.Static.Roads = _roads.ToArray(); Rec.IndexRows(); }
            if (Rec.FrameCount > KeepFrames + 200) { int k = Rec.FrameCount - KeepFrames; Rec.DropFrames(k); Dropped += k; }
            return done;
        }

        /// <summary>Stepping ticks per second of the sim alone (wall time inside <see cref="Pump"/>), averaged over about half a second.</summary>
        public double StepRate => TicksPerSecond;

        private void OnEvents(IReadOnlyList<SimEvent> list)
        {
            var s = Run.State; var g = s.Territory.Grid;
            foreach (var e in list)
            {
                switch (e)
                {
                    case SitePlaced sp:
                        AddSite(new TraceBuilding { Id = sp.Site, Design = sp.Design, Level = sp.Level, X = (float)g.X(sp.Node), Z = (float)g.Z(sp.Node), Placed = e.Tick, Founder = sp.Founder, Faction = -1 });
                        Rec.AppendEvent(e.Tick, "place", sp.Founder, sp.Site, sp.Design, sp.Level); break;
                    case SiteCompleted sc:
                        if (_siteById.TryGetValue(sc.Site, out var sr)) { sr.Building = sc.Building; sr.Done = e.Tick; }
                        if (sc.Building != 0 && !_buildingById.ContainsKey(sc.Building))
                            AddBuilding(new TraceBuilding { Id = sc.Building, Design = sc.Design, Level = sc.Level, X = (float)g.X(sc.Node), Z = (float)g.Z(sc.Node), Placed = sr != null ? sr.Placed : e.Tick, Done = e.Tick, Founder = sc.Founder, Site = sc.Site, Faction = FactionOf(sc.Building, sc.Founder) });
                        Rec.AppendEvent(e.Tick, "done", sc.Founder, sc.Building, sc.Design, sc.Level); break;
                    case NpcBorn nb:
                        Track(nb.Npc);
                        Rec.Late[nb.Npc] = new[] { (int)nb.Faction, (int)e.Tick, nb.Mother, nb.Generation };
                        Rec.AppendEvent(e.Tick, "born", nb.Npc, nb.Mother, (int)nb.Faction, nb.Node); break;
                    case Struck st:
                        Rec.AppendEvent(e.Tick, "strike", st.Actor, st.Target, st.Damage / 1000, st.Killed ? 1 : 0); break;
                    case Deposited dp:
                        Rec.AppendEvent(e.Tick, "deposit", dp.Actor, dp.Building, (int)dp.Ware, dp.Units); break;
                    case ControlApplied ca when ca.Control == Prim.Take && (ca.TargetKind == God.Sim.Unified.TargetKind.Building || ca.TargetKind == God.Sim.Unified.TargetKind.Npc):
                        Rec.AppendEvent(e.Tick, "take", ca.Actor, ca.TargetKind == God.Sim.Unified.TargetKind.Building ? 1 : 2, ca.TargetId, (int)ca.Ware); break;
                }
            }
        }

        private int FactionOf(int building, int founder)
        {
            var s = Run.State;
            var b = s.Unification.BuildingById(building);
            int fa = b != null ? b.Faction : -1;
            if (fa < 0 && founder > 0) { var fn = s.Population.Find(founder); if (fn != null) fa = (int)fn.Faction; }
            return fa;
        }

        private void AddSite(TraceBuilding r) { if (_siteById.ContainsKey(r.Id)) return; _siteById[r.Id] = r; _sites.Add(r); _rowsChanged = true; }
        private void AddBuilding(TraceBuilding r) { _buildingById[r.Id] = r; _buildings.Add(r); _rowsChanged = true; }

        /// <summary>Buildings and sites present in state that no event introduced (the scenario's start, tick 0), as the exporter's SyncBuildings.</summary>
        private void SyncRows()
        {
            var s = Run.State; var g = s.Territory.Grid;
            foreach (var b in s.Unification.Buildings)
            {
                if (_buildingById.ContainsKey(b.Id) || RoadRules.IsRoad(s, b.Cat)) continue;
                AddBuilding(new TraceBuilding { Id = b.Id, Design = b.Cat, Level = b.Level, X = (float)g.X(b.Node), Z = (float)g.Z(b.Node), Placed = Run.Tick, Done = Run.Tick, Founder = b.Founder, Faction = FactionOf(b.Id, b.Founder) });
            }
            foreach (var x in s.Unification.Sites)
                AddSite(new TraceBuilding { Id = x.Id, Design = x.Design, Level = x.Level, X = (float)g.X(x.Node), Z = (float)g.Z(x.Node), Placed = x.Placed, Founder = x.Founder, Faction = -1 });
            SyncTerritory();
            Rec.Static.Sites = _sites.ToArray(); Rec.Static.Buildings = _buildings.ToArray(); Rec.Static.Hqs = _hqs.ToArray(); Rec.Static.Roads = _roads.ToArray();
        }

        /// <summary>HQs and roads as first seen (both lists are small), as the exporter's SyncTerritory.</summary>
        private void SyncTerritory()
        {
            var s = Run.State; var g = s.Territory.Grid; var tt = s.Territory; long now = Run.Tick;
            foreach (var h in tt.Hqs)
            {
                if (!_hqById.TryGetValue(h.Id, out var r))
                {
                    r = new TraceHq { Id = h.Id, Faction = (int)h.Faction, X = (float)g.X(h.Node), Z = (float)g.Z(h.Node), Radius = s.Tuning.Unification.D20.HqDevRadius * _stepStepLen, CityRadius = s.Tuning.Unification.D20.CityDevRadius * _stepStepLen };
                    _hqById[h.Id] = r; _hqs.Add(r); _rowsChanged = true;
                }
                if (!h.Site && r.DoneTick < 0) { r.DoneTick = now; Rec.AppendEvent(now, "hq", 0, h.Id, (int)h.Faction, 0); }
                if (!h.Site && h.Citadel && r.CityTick < 0) { r.CityTick = now; r.City = true; Rec.AppendEvent(now, "city", 0, h.Id, (int)h.Faction, 0); }
            }
            foreach (var rd in tt.Roads)
            {
                if (_roadIds.Contains(rd.Id) || rd.Nodes == null || rd.Nodes.Length < 2) continue;
                _roadIds.Add(rd.Id);
                int n0 = rd.Nodes[0], n1 = rd.Nodes[rd.Nodes.Length - 1];
                _roads.Add(new TraceRoad { Id = rd.Id, Faction = (int)rd.Faction, X1 = (float)g.X(n0), Z1 = (float)g.Z(n0), X2 = (float)g.X(n1), Z2 = (float)g.Z(n1), Tick = now });
                _rowsChanged = true;
                Rec.AppendEvent(now, "road", 0, rd.Id, (int)rd.Faction, rd.Nodes.Length - 1);
            }
        }

        /// <summary>One frame of the living (and the dead, as short rows), written by the exporter's frame code and parsed for the view.</summary>
        private void Frame()
        {
            var s = Run.State;
            TraceFrames.Write(_fr, s, Run.Tick, _ids, true, _body);
            var f = TraceRecording.ParseFrame(_fr.ToString());
            Rec.Frames.Add(f);
            int alive = 0;
            foreach (var p in f.People)
            {
                if (p.Alive) { alive++; continue; }
                if (_wasAlive.TryGetValue(p.Id, out bool was) && was) { _wasAlive[p.Id] = false; Rec.AppendEvent(f.Tick, "death", p.Id, 0, 0, 0); }
            }
            LivingNow = alive;
            Rec.Meta.Ticks = Run.Tick; Rec.Meta.Days = (int)(Run.Tick / Run.TicksPerDay) + 1;
        }

        // ------------------------------------------------------------------ static (the board; view only)

        private void BuildStatic(GodState s, TraceStatic names)
        {
            var st = Rec.Static; var g = s.Territory.Grid; var topo = g.Topology;
            st.HexEdge = (float)BoardTopology.HexEdgeLength;
            var kinds = s.Unification.HexKinds;
            st.Hexes = new TraceHex[topo.HexCount];
            for (int h = 0; h < topo.HexCount; h++) st.Hexes[h] = new TraceHex { X = R(topo.HexX(h)), Z = R(topo.HexZ(h)), Kind = h < kinds.Length ? (int)kinds[h] : 7 };
            int i0 = g.IMin + 5, j0 = g.JMin + 5;
            st.Dirs = new float[6, 2];
            for (int d = 0; d < 6; d++) { st.Dirs[d, 0] = R(Lattice.X(i0 + NodeGrid.DI[d], j0 + NodeGrid.DJ[d]) - Lattice.X(i0, j0)); st.Dirs[d, 1] = R(Lattice.Z(i0 + NodeGrid.DI[d], j0 + NodeGrid.DJ[d]) - Lattice.Z(i0, j0)); }
            { double dv = Lattice.X(i0 + NodeGrid.DI[0], j0 + NodeGrid.DJ[0]) - Lattice.X(i0, j0), dz = Lattice.Z(i0 + NodeGrid.DI[0], j0 + NodeGrid.DJ[0]) - Lattice.Z(i0, j0); _stepStepLen = (float)System.Math.Sqrt(dv * dv + dz * dz); }
            var water = new List<TracePoint>(); foreach (var w in s.Unification.WaterPoints) water.Add(new TracePoint { Id = w.Id, X = R(g.X(w.Node)), Z = R(g.Z(w.Node)), Value = w.Fresh ? 1 : 0 });
            var forage = new List<TracePoint>(); foreach (var fp in s.Unification.ForagePlaces) forage.Add(new TracePoint { Id = fp.Id, X = R(g.X(fp.Node)), Z = R(g.Z(fp.Node)), Value = (int)fp.Ware });
            var raw = new List<TracePoint>(); foreach (var rn in s.Unification.RawNodes) raw.Add(new TracePoint { Id = rn.Id, X = R(g.X(rn.Node)), Z = R(g.Z(rn.Node)), Value = (int)rn.Ware, Extra = rn.Cap });
            st.Water = water.ToArray(); st.Forage = forage.ToArray(); st.Raw = raw.ToArray();
            if (names != null) { foreach (var kv in names.DesignNames) st.DesignNames[kv.Key] = kv.Value; foreach (var kv in names.WareNames) st.WareNames[kv.Key] = kv.Value; }
            foreach (Ware w in System.Enum.GetValues(typeof(Ware))) if (!st.WareNames.ContainsKey((int)w)) st.WareNames[(int)w] = w.ToString();
        }

        private static float R(double v) => (float)System.Math.Round(v, 1);
    }
}
