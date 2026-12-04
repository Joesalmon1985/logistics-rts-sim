using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace God.Recording
{
    /// <summary>
    /// D28 E5: a replay trace of the unified simulation as written by <c>god-train trace</c> and <c>god-train research-replay</c>
    /// (DotNet/God.Train/Trace/TraceExporter.cs; the format the web viewer tools/replay-viewer plays), read into typed arrays for the
    /// Unity live view. Read-only data: nothing here touches a sim. The file is streamed (one frame at a time), so large
    /// recordings do not need a whole JSON tree in memory. Pure C# (no UnityEngine), so <c>dotnet test DotNet</c> runs its tests.
    /// </summary>
    public sealed class TraceRecording
    {
        public TraceMeta Meta = new TraceMeta();
        public TraceStatic Static = new TraceStatic();
        public readonly List<TraceFrame> Frames = new List<TraceFrame>();
        /// <summary>Events sorted by tick (stable).</summary>
        public List<TraceEvent> Events = new List<TraceEvent>();
        /// <summary>Persons born during the run: id -> [tribe, born tick, mother, generation].</summary>
        public readonly Dictionary<int, int[]> Late = new Dictionary<int, int[]>();
        /// <summary>Personality as first seen: id -> [aggression, riskAversion, reciprocity, forgiveness, trust]; archetype in <see cref="Archetype"/>.</summary>
        public readonly Dictionary<int, int[]> Personality = new Dictionary<int, int[]>();
        public readonly Dictionary<int, string> Archetype = new Dictionary<int, string>();

        private readonly List<long> _evTicks = new List<long>();
        private readonly List<int> _bornCum = new List<int> { 0 }, _deathCum = new List<int> { 0 };
        private Dictionary<int, TraceBuilding> _buildingRow, _siteRow;

        // ------------------------------------------------------------------ loading

        public static TraceRecording Load(string path)
        {
            using (var sr = new StreamReader(path, System.Text.Encoding.UTF8, true, 1 << 16)) return Parse(sr);
        }

        public static TraceRecording ParseString(string json) { using (var sr = new StringReader(json)) return Parse(sr); }

        /// <summary>Parses a trace. A <c>.json.js</c> copy (a script prefix before the object) is accepted too.</summary>
        public static TraceRecording Parse(TextReader reader)
        {
            // skip anything before the first '{' (the .json.js wrapper)
            while (reader.Peek() >= 0 && reader.Peek() != '{') reader.Read();
            var t = new TraceRecording();
            using (var jr = new JsonTextReader(reader) { CloseInput = false, DateParseHandling = DateParseHandling.None, FloatParseHandling = FloatParseHandling.Double })
            {
                if (!jr.Read() || jr.TokenType != JsonToken.StartObject) throw new FormatException("Not a replay trace (no JSON object).");
                while (jr.Read() && jr.TokenType == JsonToken.PropertyName)
                {
                    string name = (string)jr.Value;
                    if (!jr.Read()) break;
                    switch (name)
                    {
                        case "meta": t.ReadMeta(JObject.Load(jr)); break;
                        case "static": t.ReadStatic(JObject.Load(jr)); break;
                        case "late":
                            foreach (var r in JArray.Load(jr)) { var a = (JArray)r; t.Late[(int)a[0]] = new[] { I(a, 1), I(a, 2), I(a, 3), I(a, 4) }; }
                            break;
                        case "frames":
                            if (jr.TokenType != JsonToken.StartArray) throw new FormatException("frames is not an array");
                            while (jr.Read() && jr.TokenType != JsonToken.EndArray) t.Frames.Add(ReadFrame(JObject.Load(jr)));
                            break;
                        case "events":
                            if (jr.TokenType != JsonToken.StartArray) throw new FormatException("events is not an array");
                            while (jr.Read() && jr.TokenType != JsonToken.EndArray) t.Events.Add(ReadEvent(JArray.Load(jr)));
                            break;
                        default: jr.Skip(); break;
                    }
                }
            }
            if (t.Frames.Count == 0) throw new FormatException("Not a replay trace (no frames).");
            t.Index();
            return t;
        }

        private static int I(JArray a, int i) => i < a.Count && (a[i].Type == JTokenType.Integer || a[i].Type == JTokenType.Float) ? (int)(double)a[i] : 0;
        private static long L(JArray a, int i) => i < a.Count && (a[i].Type == JTokenType.Integer || a[i].Type == JTokenType.Float) ? (long)(double)a[i] : 0;
        private static float F(JArray a, int i) => i < a.Count && (a[i].Type == JTokenType.Integer || a[i].Type == JTokenType.Float) ? (float)(double)a[i] : 0f;

        private void ReadMeta(JObject m)
        {
            Meta.Seed = (long?)m["seed"] ?? 0;
            Meta.Persons = (int?)m["persons"] ?? 0;
            Meta.Tribes = (int?)m["tribes"] ?? 1;
            Meta.Days = (int?)m["days"] ?? 0;
            Meta.Every = (int?)m["every"] ?? 1;
            Meta.TicksPerDay = Math.Max(1, (int?)m["tpd"] ?? 1200);
            Meta.Ticks = (long?)m["ticks"] ?? 0;
            Meta.StartTick = (long?)m["start_tick"] ?? 0;
            Meta.Brain = (string)m["brain"] ?? "";
            Meta.Hash = (string)m["hash"] ?? "";
            Meta.Layout = (string)m["layout"] ?? "";
            if (m["personality"] is JObject ps)
                foreach (var kv in ps)
                    if (int.TryParse(kv.Key, out int id) && kv.Value is JArray a)
                    {
                        Personality[id] = new[] { I(a, 0), I(a, 1), I(a, 2), I(a, 3), I(a, 4) };
                        if (a.Count > 5 && a[5].Type == JTokenType.String && ((string)a[5]).Length > 0) Archetype[id] = (string)a[5];
                    }
        }

        private void ReadStatic(JObject s)
        {
            var st = Static;
            st.HexEdge = (float?)s["hexEdge"] ?? 60f;
            if (s["hexes"] is JArray hx) st.Hexes = hx.Select(r => { var a = (JArray)r; return new TraceHex { X = F(a, 0), Z = F(a, 1), Kind = I(a, 2) }; }).ToArray();
            if (s["dirs"] is JArray dv) { st.Dirs = new float[6, 2]; for (int d = 0; d < 6 && d < dv.Count; d++) { st.Dirs[d, 0] = F((JArray)dv[d], 0); st.Dirs[d, 1] = F((JArray)dv[d], 1); } }
            if (s["water"] is JArray wa) st.Water = wa.Select(r => { var a = (JArray)r; return new TracePoint { Id = I(a, 0), X = F(a, 1), Z = F(a, 2), Value = I(a, 3) }; }).ToArray();
            if (s["forage"] is JArray fo) st.Forage = fo.Select(r => { var a = (JArray)r; return new TracePoint { Id = I(a, 0), X = F(a, 1), Z = F(a, 2), Value = I(a, 3) }; }).ToArray();
            if (s["raw"] is JArray rw) st.Raw = rw.Select(r => { var a = (JArray)r; return new TracePoint { Id = I(a, 0), X = F(a, 1), Z = F(a, 2), Value = I(a, 3), Extra = I(a, 4) }; }).ToArray();
            // sites [id, design, level, x, z, placed, done, building, founder]
            if (s["sites"] is JArray si) st.Sites = si.Select(r => { var a = (JArray)r; return new TraceBuilding { Id = I(a, 0), Design = I(a, 1), Level = I(a, 2), X = F(a, 3), Z = F(a, 4), Placed = L(a, 5), Done = L(a, 6), Building = I(a, 7), Founder = I(a, 8), Faction = -1 }; }).ToArray();
            // buildings [id, design, level, x, z, placed, done, site, founder, faction]
            if (s["buildings"] is JArray bu) st.Buildings = bu.Select(r => { var a = (JArray)r; return new TraceBuilding { Id = I(a, 0), Design = I(a, 1), Level = I(a, 2), X = F(a, 3), Z = F(a, 4), Placed = L(a, 5), Done = L(a, 6), Site = I(a, 7), Founder = I(a, 8), Faction = a.Count > 9 ? I(a, 9) : -1 }; }).ToArray();
            // hqs [id, faction, x, z, city, radius, done tick, city tick, city radius]
            if (s["hqs"] is JArray hq) st.Hqs = hq.Select(r => { var a = (JArray)r; return new TraceHq { Id = I(a, 0), Faction = I(a, 1), X = F(a, 2), Z = F(a, 3), City = I(a, 4) != 0, Radius = F(a, 5), DoneTick = L(a, 6), CityTick = L(a, 7), CityRadius = F(a, 8) }; }).ToArray();
            // roads [id, faction, x1, z1, x2, z2, tick]
            if (s["roads"] is JArray ro) st.Roads = ro.Select(r => { var a = (JArray)r; return new TraceRoad { Id = I(a, 0), Faction = I(a, 1), X1 = F(a, 2), Z1 = F(a, 3), X2 = F(a, 4), Z2 = F(a, 5), Tick = L(a, 6) }; }).ToArray();
            if (s["designNames"] is JObject dn) foreach (var kv in dn) if (int.TryParse(kv.Key, out int id)) st.DesignNames[id] = (string)kv.Value;
            var wn = (s["wareNames"] as JObject) ?? (s["wares"] as JObject);
            if (wn != null) foreach (var kv in wn) if (int.TryParse(kv.Key, out int id)) st.WareNames[id] = (string)kv.Value;
        }

        private static TraceFrame ReadFrame(JObject f)
        {
            var fr = new TraceFrame { Tick = (long?)f["t"] ?? 0 };
            if (f["p"] is JArray ps)
            {
                fr.People = new TracePerson[ps.Count];
                for (int i = 0; i < ps.Count; i++)
                {
                    var a = (JArray)ps[i];
                    var p = new TracePerson { Id = I(a, 0), Tribe = I(a, 1), X = F(a, 2), Z = F(a, 3), Face = I(a, 4), Alive = I(a, 5) != 0 };
                    if (a.Count > 6)
                    {
                        p.Held = I(a, 6); p.Act = I(a, 7); p.TargetKind = I(a, 8); p.TargetId = I(a, 9);
                        p.Hunger = I(a, 10); p.Thirst = I(a, 11); p.Energy = I(a, 12); p.Warmth = I(a, 13); p.Comfort = I(a, 14); p.Pain = I(a, 15); p.Health = I(a, 16);
                        if (a.Count > 17 && a[17] is JArray c && c.Count > 0) { p.Carried = new int[c.Count]; for (int k = 0; k < c.Count; k++) p.Carried[k] = I(c, k); }
                    }
                    fr.People[i] = p;
                }
            }
            if (f["s"] is JArray ss) fr.Sites = ss.Select(r => { var a = (JArray)r; return new TraceSiteState { Id = I(a, 0), Done = I(a, 1), Need = I(a, 2) }; }).ToArray();
            if (f["b"] is JArray bs)
                fr.Buildings = bs.Select(r =>
                {
                    var a = (JArray)r; var occ = new int[Math.Max(0, a.Count - 2)];
                    for (int k = 2; k < a.Count; k++) occ[k - 2] = I(a, k);
                    return new TraceBuildingState { Id = I(a, 0), Condition = I(a, 1), Occupants = occ };
                }).ToArray();
            return fr;
        }

        private static TraceEvent ReadEvent(JArray a)
        {
            var e = new TraceEvent { Tick = L(a, 0), Kind = a.Count > 1 ? string.Intern((string)a[1] ?? "") : "" };
            int n = Math.Max(0, a.Count - 2);
            e.N = new long[n];
            for (int k = 0; k < n; k++)
            {
                var v = a[k + 2];
                if (v.Type == JTokenType.String) { if (e.S == null) e.S = new string[n]; e.S[k] = (string)v; }
                else e.N[k] = L(a, k + 2);
            }
            return e;
        }

        private void Index()
        {
            Events = Events.OrderBy(e => e.Tick).ToList(); // stable
            _evTicks.Clear(); _bornCum.Clear(); _deathCum.Clear(); _bornCum.Add(0); _deathCum.Add(0);
            foreach (var e in Events) IndexEvent(e);
            IndexRows();
        }

        private void IndexEvent(TraceEvent e)
        {
            _evTicks.Add(e.Tick);
            _bornCum.Add(_bornCum[_bornCum.Count - 1] + (e.Kind == "born" ? 1 : 0));
            _deathCum.Add(_deathCum[_deathCum.Count - 1] + (e.Kind == "death" ? 1 : 0));
        }

        /// <summary>Rebuilds the building and site lookups after <see cref="Static"/> rows changed (the live view adds rows as the sim builds).</summary>
        public void IndexRows()
        {
            _buildingRow = new Dictionary<int, TraceBuilding>();
            foreach (var b in Static.Buildings) _buildingRow[b.Id] = b;
            _siteRow = new Dictionary<int, TraceBuilding>();
            foreach (var s in Static.Sites) _siteRow[s.Id] = s;
        }

        // ------------------------------------------------------------------ growing (the live view)

        /// <summary>An empty recording the live view fills as the simulation runs (frames and events are appended in tick order).</summary>
        public static TraceRecording Empty() { var t = new TraceRecording(); t.IndexRows(); return t; }

        /// <summary>Parses one frame object as the trace writes it (<c>{"t":..,"p":[..],"s":[..],"b":[..]}</c>).</summary>
        public static TraceFrame ParseFrame(string json) => ReadFrame(JObject.Parse(json));

        /// <summary>Appends an event (its tick must not be before the last event's).</summary>
        public void AppendEvent(long tick, string kind, params long[] n)
        {
            var e = new TraceEvent { Tick = tick, Kind = kind, N = n ?? new long[0] };
            Events.Add(e); IndexEvent(e);
        }

        /// <summary>Drops the oldest <paramref name="k"/> frames (the live view keeps a bounded history); events stay.</summary>
        public void DropFrames(int k) { if (k > 0) Frames.RemoveRange(0, Math.Min(k, Frames.Count - 1)); }

        // ------------------------------------------------------------------ queries

        public int FrameCount => Frames.Count;
        public long FirstTick => Frames[0].Tick;
        public long LastTick => Frames[Frames.Count - 1].Tick;

        /// <summary>The frame index at or before a playhead (0 .. FrameCount-1, fractional).</summary>
        public int FrameAt(double pos) => Math.Max(0, Math.Min(Frames.Count - 1, (int)Math.Floor(pos)));

        /// <summary>The tick at a fractional playhead (interpolated between the two frames round it).</summary>
        public long TickAt(double pos)
        {
            int i = FrameAt(pos), j = Math.Min(Frames.Count - 1, i + 1);
            double a = Math.Max(0, Math.Min(1, pos - i));
            return (long)Math.Round(Frames[i].Tick + (Frames[j].Tick - Frames[i].Tick) * a);
        }

        /// <summary>The playhead of a tick (inverse of <see cref="TickAt"/>, clamped).</summary>
        public double PosOfTick(long tick)
        {
            if (tick <= Frames[0].Tick) return 0;
            for (int i = 0; i + 1 < Frames.Count; i++)
                if (tick < Frames[i + 1].Tick) return i + (double)(tick - Frames[i].Tick) / Math.Max(1, Frames[i + 1].Tick - Frames[i].Tick);
            return Frames.Count - 1;
        }

        /// <summary>Number of events with tick &lt;= <paramref name="tick"/>.</summary>
        public int EventsUpTo(long tick)
        {
            int lo = 0, hi = _evTicks.Count;
            while (lo < hi) { int m = (lo + hi) >> 1; if (_evTicks[m] <= tick) lo = m + 1; else hi = m; }
            return lo;
        }

        public int BirthsUpTo(long tick) => _bornCum[EventsUpTo(tick)];
        public int DeathsUpTo(long tick) => _deathCum[EventsUpTo(tick)];
        public int TotalBirths => _bornCum[_bornCum.Count - 1];
        public int TotalDeaths => _deathCum[_deathCum.Count - 1];

        /// <summary>Living persons in a frame.</summary>
        public int AliveIn(int frame) { int n = 0; foreach (var p in Frames[frame].People) if (p.Alive) n++; return n; }

        /// <summary>Day (1-based) and hour of day (0..24) of a tick.</summary>
        public int DayOf(long tick) => (int)(tick / Meta.TicksPerDay) + 1;
        public double HourOf(long tick) => (tick % Meta.TicksPerDay) * 24.0 / Meta.TicksPerDay;

        public TraceBuilding BuildingRow(int id) => _buildingRow != null && _buildingRow.TryGetValue(id, out var b) ? b : null;
        public TraceBuilding SiteRow(int id) => _siteRow != null && _siteRow.TryGetValue(id, out var b) ? b : null;

        /// <summary>The design (building type) name, from the trace's own catalogue names.</summary>
        public string DesignName(int design) => Static.DesignNames.TryGetValue(design, out var n) && !string.IsNullOrEmpty(n) ? n : "design " + design;
        public string WareName(int ware) => Static.WareNames.TryGetValue(ware, out var n) && !string.IsNullOrEmpty(n) ? n : "ware " + ware;

        /// <summary>
        /// A person's drawn position at a fractional playhead: the two recorded frames round it, linearly blended while the person is
        /// alive in both and did not jump (more than 60 m, a teleport or an id reuse); otherwise the earlier frame's position. False when
        /// the person is not in the frame.
        /// </summary>
        public bool TryPosition(int frame, int index, double pos, out float x, out float z)
        {
            x = z = 0f;
            var f = Frames[frame];
            if (index < 0 || index >= f.People.Length) return false;
            var p = f.People[index];
            x = p.X; z = p.Z;
            if (frame + 1 >= Frames.Count) return true;
            var g = Frames[frame + 1];
            int j = g.IndexOf(p.Id, index);
            if (j < 0) return true;
            var q = g.People[j];
            if (!p.Alive || !q.Alive || Math.Abs(q.X - p.X) + Math.Abs(q.Z - p.Z) >= 60f) return true;
            float a = (float)Math.Max(0, Math.Min(1, pos - frame));
            x = p.X + (q.X - p.X) * a; z = p.Z + (q.Z - p.Z) * a;
            return true;
        }

        /// <summary>The same by person id.</summary>
        public bool TryPositionOf(int personId, double pos, out float x, out float z)
        {
            int fi = FrameAt(pos);
            return TryPosition(fi, Frames[fi].IndexOf(personId, 0), pos, out x, out z);
        }

        /// <summary>Goods deposited into a building minus goods taken from it, by ware, up to a tick (the trace has no store contents; this is what the events show).</summary>
        public SortedDictionary<int, int> DepositedInto(int buildingId, long tick)
        {
            var d = new SortedDictionary<int, int>();
            int n = EventsUpTo(tick);
            for (int i = 0; i < n; i++)
            {
                var e = Events[i];
                if (e.Kind == "deposit" && e.Num(1) == buildingId) { int w = (int)e.Num(2); d.TryGetValue(w, out int c); d[w] = c + (int)e.Num(3); }
                else if (e.Kind == "take" && e.Num(1) == 1 && e.Num(2) == buildingId) { int w = (int)e.Num(3); d.TryGetValue(w, out int c); d[w] = c - 1; }
            }
            return d;
        }
    }

    public sealed class TraceMeta
    {
        public long Seed, Ticks, StartTick;
        public int Persons, Tribes, Days, Every, TicksPerDay = 1200;
        public string Brain = "", Hash = "", Layout = "";
    }

    public sealed class TraceStatic
    {
        public float HexEdge = 60f;
        public TraceHex[] Hexes = new TraceHex[0];
        public float[,] Dirs = new float[6, 2];
        public TracePoint[] Water = new TracePoint[0], Forage = new TracePoint[0], Raw = new TracePoint[0];
        public TraceBuilding[] Sites = new TraceBuilding[0], Buildings = new TraceBuilding[0];
        public TraceHq[] Hqs = new TraceHq[0];
        public TraceRoad[] Roads = new TraceRoad[0];
        public readonly Dictionary<int, string> DesignNames = new Dictionary<int, string>();
        public readonly Dictionary<int, string> WareNames = new Dictionary<int, string>();
    }

    /// <summary>A hex of the board: centre and kind (index into hexTypes: 1 forest, 2 mountain, 3 wetland, 4 pastures, 5 fields, 6 desert, 7 sea).</summary>
    public struct TraceHex { public float X, Z; public int Kind; public bool Sea => Kind == 7 || Kind == 0; }

    /// <summary>A static point: water (Value = fresh), forage (Value = ware), raw node (Value = ware, Extra = cap).</summary>
    public struct TracePoint { public int Id, Value, Extra; public float X, Z; }

    /// <summary>A building or site row of the static table.</summary>
    public sealed class TraceBuilding
    {
        public int Id, Design, Level, Site, Building, Founder, Faction = -1;
        public float X, Z;
        public long Placed, Done = -1;
    }

    public sealed class TraceHq { public int Id, Faction; public float X, Z, Radius, CityRadius; public bool City; public long DoneTick = -1, CityTick = -1; }
    public sealed class TraceRoad { public int Id, Faction; public float X1, Z1, X2, Z2; public long Tick; }

    public struct TracePerson
    {
        public int Id, Tribe, Face, Held, Act, TargetKind, TargetId;
        public float X, Z;
        public bool Alive;
        public int Hunger, Thirst, Energy, Warmth, Comfort, Pain, Health;
        /// <summary>Pairs ware, count; null when carrying nothing.</summary>
        public int[] Carried;
    }

    public struct TraceSiteState { public int Id, Done, Need; }
    public sealed class TraceBuildingState { public int Id, Condition; public int[] Occupants; }

    public sealed class TraceFrame
    {
        public long Tick;
        public TracePerson[] People = new TracePerson[0];
        public TraceSiteState[] Sites = new TraceSiteState[0];
        public TraceBuildingState[] Buildings = new TraceBuildingState[0];
        private Dictionary<int, int> _ix;

        /// <summary>Index of a person id in this frame (-1 when absent); <paramref name="hint"/> is tried first (frames keep the people in one order).</summary>
        public int IndexOf(int id, int hint)
        {
            if (hint >= 0 && hint < People.Length && People[hint].Id == id) return hint;
            if (_ix == null) { _ix = new Dictionary<int, int>(People.Length); for (int i = 0; i < People.Length; i++) _ix[People[i].Id] = i; }
            return _ix.TryGetValue(id, out int k) ? k : -1;
        }
    }

    /// <summary>An event [tick, kind, ...]: <see cref="N"/> holds the values after the kind (strings as 0), <see cref="S"/> the strings (null when none).</summary>
    public sealed class TraceEvent
    {
        public long Tick;
        public string Kind;
        public long[] N;
        public string[] S;
        public long Num(int i) => i < N.Length ? N[i] : 0;
        public string Str(int i) => S != null && i < S.Length ? S[i] : null;
        public int Actor => (int)Num(0);
    }
}
