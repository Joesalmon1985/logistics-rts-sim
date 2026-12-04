using System.IO;
using System.Collections.Generic;
using God.Recording;
using UnityEngine;

namespace God.Game
{
    /// <summary>
    /// D28 E5, "Watch the living island": plays a recording of the unified simulation (<see cref="TraceRecording"/>) in 3D. The island
    /// is the existing organic look (<see cref="IslandView"/>) dressed from the recording's hexes, the camera is the existing god
    /// camera (<see cref="CameraDirector"/>: wheel zoom, right-drag pan, middle-drag or Q/E turn, WASD), people and buildings come from
    /// <see cref="ReplayPeople"/> and <see cref="ReplayStructures"/>, the controls and inspector from <see cref="ReplayHud"/>.
    /// It never runs or changes a simulation: it only reads the recorded snapshots and events.
    /// </summary>
    public sealed class LivingIslandReplay : MonoBehaviour
    {
        public static LivingIslandReplay Instance { get; private set; }

        /// <summary>Playback speeds, in sim ticks per second of real time at 1x (a 1200-tick day lasts 20 s at 1x).</summary>
        public static readonly int[] Speeds = { 1, 2, 4, 8, 16, 32, 64, 128, MaxSpeed };
        /// <summary>The last speed: as fast as the live sim's per-frame budget allows (a replay jumps).</summary>
        public const int MaxSpeed = 100000;
        /// <summary>Real time per rendered frame the live sim may step for (ms); a frame is never blocked much longer.</summary>
        public const float LiveBudgetMs = 14f;

        /// <summary>D28 E5 stage 3: the live simulation feeding <see cref="Rec"/> (null: a recording is replayed).</summary>
        public LiveSim Live { get; private set; }
        public const float TicksPerSecondAt1x = 60f;

        public TraceRecording Rec { get; private set; }
        public string FilePath { get; private set; }
        public string LoadError { get; private set; }
        public float LoadSeconds { get; private set; }
        /// <summary>Playhead in frames (fractional).</summary>
        public double Pos;
        public bool Playing = true;
        public int SpeedIndex = 2;
        /// <summary>The inspected person (0 none) and building (positive building id, negative site id, 0 none).</summary>
        public int SelectedPerson, SelectedBuilding;

        public IslandView Island { get; private set; }
        public CameraDirector Director { get; private set; }
        public ReplayPeople People { get; private set; }
        public ReplayStructures Structures { get; private set; }
        public ReplayHud Hud { get; private set; }
        public Camera Cam { get; private set; }
        public float FigureScale { get; private set; } = 1f;

        /// <summary>Timing of the view's own per-frame update (ms), for the smoke and the HUD.</summary>
        public float UpdateMs { get; private set; }
        public float FrameMsAvg { get; private set; }

        private readonly Dictionary<int, int> _tribe = new Dictionary<int, int>();
        private Light _sun;
        private bool _grab, _orbit;
        private Vector2 _pressAt, _orbitLast;
        private bool _leftDown;
        private readonly System.Diagnostics.Stopwatch _sw = new System.Diagnostics.Stopwatch();

        public static LivingIslandReplay Create(string path, Transform parent)
        {
            var go = new GameObject("Living island replay");
            if (parent != null) go.transform.SetParent(parent, false);
            var r = go.AddComponent<LivingIslandReplay>();
            Instance = r;
            r.Load(path);
            return r;
        }

        /// <summary>D28 E5 stage 3: the live view: builds the world through <see cref="God.Train.Live.LiveRun"/> and shows it as it runs.</summary>
        public static LivingIslandReplay CreateLive(string world, long seed, Transform parent)
        {
            var go = new GameObject("Living island live");
            if (parent != null) go.transform.SetParent(parent, false);
            var r = go.AddComponent<LivingIslandReplay>();
            Instance = r;
            r.StartLive(world, seed);
            return r;
        }

        private void StartLive(string world, long seed)
        {
            FilePath = "live:" + world;
            var t0 = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                TraceStatic names = null;
                try { if (File.Exists(LivingIslandLaunch.DefaultSample)) names = TraceRecording.Load(LivingIslandLaunch.DefaultSample).Static; } catch (System.Exception) { } // catalogue names only
                Live = new LiveSim(world, seed, names);
                Rec = Live.Rec;
            }
            catch (System.Exception e) { LoadError = e.GetType().Name + ": " + e.Message; Debug.LogError("LIVEVIEW LIVE could not start " + world + ": " + e); }
            LoadSeconds = (float)t0.Elapsed.TotalSeconds;
            SetUpCamera();
            if (Rec != null)
            {
                Debug.Log("LIVEVIEW LIVE started " + world + " seed " + seed + " in " + LoadSeconds.ToString("0.00") + " s: " + Rec.Meta.Persons + " persons, " + Rec.Static.Buildings.Length + " buildings, tick " + Live.Run.Tick + ", hash " + Live.Run.StateHash().ToString("x16"));
                foreach (var p in Rec.Frames[0].People) _tribe[p.Id] = p.Tribe;
                BuildWorld();
                SpeedIndex = 3; // 8x: 480 ticks a second, a sim day in 2.5 minutes
            }
            Hud = gameObject.AddComponent<ReplayHud>();
            Hud.Replay = this;
            if (LivingIslandLaunch.Arg("-livesmoke") != null) gameObject.AddComponent<LiveSmoke>().Replay = this;
        }

        /// <summary>Steps the live sim for this frame (when playing) and keeps the playhead one recorded frame behind the sim.</summary>
        private void PumpLive(float dt)
        {
            int before = Rec.FrameCount, dropped = Live.Dropped;
            if (Playing)
            {
                double want = Speed >= MaxSpeed ? double.MaxValue : dt * TicksPerSecondAt1x * Speed;
                _owed = System.Math.Min(_owed + want, Speed >= MaxSpeed ? double.MaxValue : TicksPerSecondAt1x * Speed); // never more than a second behind
                int done = Live.Pump(_owed, LiveBudgetMs);
                _owed = Speed >= MaxSpeed ? 0 : System.Math.Max(0, _owed - done);
            }
            if (Live.Dropped != dropped) Pos = System.Math.Max(0, Pos - (Live.Dropped - dropped));
            if (Live.TakeRowsChanged()) Structures.Sync();
            foreach (var p in Rec.Frames[Rec.FrameCount - 1].People) if (!_tribe.ContainsKey(p.Id)) _tribe[p.Id] = p.Tribe;
            if (Playing) Pos = System.Math.Max(0, Rec.PosOfTick(Live.Run.Tick - LiveSim.Every));
        }
        private double _owed;

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void Load(string path)
        {
            FilePath = path;
            var t0 = System.Diagnostics.Stopwatch.StartNew();
            try { Rec = TraceRecording.Load(path); }
            catch (System.Exception e) { LoadError = e.GetType().Name + ": " + e.Message; Debug.LogError("LIVEVIEW could not load " + path + ": " + LoadError); }
            LoadSeconds = (float)t0.Elapsed.TotalSeconds;
            SetUpCamera();
            if (Rec != null)
            {
                Debug.Log("LIVEVIEW loaded " + path + " in " + LoadSeconds.ToString("0.00") + " s: " + Rec.FrameCount + " frames, " + Rec.Meta.Persons + " persons, " + Rec.Events.Count + " events, "
                    + Rec.Static.Buildings.Length + " buildings, days " + Rec.Meta.Days + ", hash " + Rec.Meta.Hash);
                foreach (var p in Rec.Frames[0].People) _tribe[p.Id] = p.Tribe;
                foreach (var kv in Rec.Late) _tribe[kv.Key] = kv.Value[0];
                foreach (var f in Rec.Frames) foreach (var p in f.People) if (!_tribe.ContainsKey(p.Id)) _tribe[p.Id] = p.Tribe;
                BuildWorld();
            }
            Hud = gameObject.AddComponent<ReplayHud>();
            Hud.Replay = this;
            if (LivingIslandLaunch.Arg("-replaysmoke") != null) gameObject.AddComponent<ReplaySmoke>().Replay = this;
        }

        public int TribeOf(int person) => _tribe.TryGetValue(person, out int t) ? t : -1;

        private void SetUpCamera()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            Cam = Camera.main;
            if (Cam == null)
            {
                var go = new GameObject("God Camera") { tag = "MainCamera" };
                Cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = new Color(0.62f, 0.78f, 0.90f);
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) { _sun = l; break; }
            if (_sun == null)
            {
                var sg = new GameObject("Sun");
                _sun = sg.AddComponent<Light>();
                _sun.type = LightType.Directional; _sun.color = new Color(1f, 0.96f, 0.88f); _sun.shadows = LightShadows.Soft;
                sg.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            }
            Director = CameraDirector.Attach(Cam);
        }

        private void BuildWorld()
        {
            var board = ReplayBoard.FromRecording(Rec) ?? ReplayBoard.Covering(Rec);
            BoardSpace.Topo = board.Topology;
            Island = IslandView.Create(board, (ulong)Rec.Meta.Seed, null, transform);
            Director.Rig.HeightAt = (x, z) => Island.HeightAt(new Vector3(x, 0f, z));
            ReplayBoard.Bounds(Rec, out var centre, out float radius);
            Director.Rig.Reframe(radius, centre);
            Director.Driving = true;
            Director.Home(true);
            Structures = new ReplayStructures(Rec, transform, TribeOf);
            People = new ReplayPeople(Rec, transform);
            Director.Follower = id => new Follow(this, id);
            Pos = 0;
            Refresh();
        }

        private sealed class Follow : IFollowTarget
        {
            private readonly LivingIslandReplay _r; public int Id { get; }
            public Follow(LivingIslandReplay r, int id) { _r = r; Id = id; }
            public bool TryGetPosition(out Vector3 world) { world = default; return _r.People != null && _r.People.TryPosition(Id, out world); }
        }

        // ------------------------------------------------------------------ playback

        public int Speed => Speeds[Mathf.Clamp(SpeedIndex, 0, Speeds.Length - 1)];
        public long Tick => Rec == null ? 0 : Rec.TickAt(Pos);
        public int Frame => Rec == null ? 0 : Rec.FrameAt(Pos);
        public bool AtEnd => Rec != null && Pos >= Rec.FrameCount - 1;

        public void TogglePlay() { if (Rec == null) return; if (Live == null && !Playing && AtEnd) Pos = 0; Playing = !Playing; }
        public void Seek(double pos) { if (Rec == null) return; if (Live != null) Playing = false; /* live: scrubbing pauses the sim */ Pos = Mathf.Clamp((float)pos, 0f, Rec.FrameCount - 1); }
        public void Faster() => SpeedIndex = Mathf.Min(Speeds.Length - 1, SpeedIndex + 1);
        public void Slower() => SpeedIndex = Mathf.Max(0, SpeedIndex - 1);

        /// <summary>Moves the playhead on by dt seconds of real time at the current speed (frames are spaced by their own ticks).</summary>
        public void Advance(float dt)
        {
            if (Rec == null || Rec.FrameCount < 2) return;
            double ticks = dt * TicksPerSecondAt1x * Speed;
            while (ticks > 0 && Pos < Rec.FrameCount - 1)
            {
                int i = Rec.FrameAt(Pos);
                long span = System.Math.Max(1, Rec.Frames[i + 1].Tick - Rec.Frames[i].Tick);
                double left = (i + 1 - Pos) * span;
                if (ticks < left) { Pos += ticks / span; ticks = 0; }
                else { Pos = i + 1; ticks -= left; }
            }
            if (Pos >= Rec.FrameCount - 1) { Pos = Rec.FrameCount - 1; Playing = false; }
        }

        /// <summary>Redraws everything for the playhead (also called by the smoke and the screenshots).</summary>
        public void Refresh()
        {
            if (Rec == null) return;
            _sw.Restart();
            float dist = Director != null ? Director.Distance : 200f;
            FigureScale = Mathf.Clamp(dist / 110f, 1f, 6f);
            Structures.SetDetail(dist);
            Structures.Update(Pos);
            People.Update(Pos, FigureScale, SelectedPerson);
            DayLight();
            _sw.Stop();
            UpdateMs = (float)_sw.Elapsed.TotalMilliseconds;
        }

        private void DayLight()
        {
            if (_sun == null) return;
            double h = Rec.HourOf(Tick);
            // full light 7-19 h, dusk and dawn over two hours, a moonlit night (never black: the view must stay readable)
            float day = Mathf.Clamp01(Mathf.Min((float)(h - 5.0) / 2f, (float)(21.0 - h) / 2f));
            _sun.intensity = Mathf.Lerp(0.25f, 1.1f, day);
            _sun.color = Color.Lerp(new Color(0.62f, 0.70f, 1f), new Color(1f, 0.96f, 0.88f), day);
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.28f, 0.32f, 0.48f), new Color(0.62f, 0.70f, 0.82f), day);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.22f, 0.24f, 0.32f), new Color(0.52f, 0.54f, 0.52f), day);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.14f, 0.14f, 0.18f), new Color(0.34f, 0.32f, 0.28f), day);
            if (Cam != null) Cam.backgroundColor = Color.Lerp(new Color(0.20f, 0.26f, 0.38f), new Color(0.62f, 0.78f, 0.90f), day);
        }

        // ------------------------------------------------------------------ per frame

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            FrameMsAvg = Mathf.Lerp(FrameMsAvg <= 0f ? dt * 1000f : FrameMsAvg, dt * 1000f, 0.05f);
            if (Rec == null) return;
            if (!Application.isBatchMode) HandleInput(dt);
            if (Live != null) PumpLive(dt);
            else if (Playing) Advance(dt);
            Refresh();
        }

        private void HandleInput(float dt)
        {
            var mouse = (Vector2)Input.mousePosition;
            bool overUi = Hud != null && Hud.IsOver(mouse);
            bool typing = Hud != null && Hud.Typing;
            if (!overUi)
            {
                float wheel = Input.mouseScrollDelta.y;
                if (Mathf.Abs(wheel) > 0.01f) Director.Zoom(wheel, mouse);
                if (Input.GetMouseButtonDown(1)) _grab = Director.BeginGrab(mouse);
                if (Input.GetMouseButtonDown(2)) { _orbit = true; _orbitLast = mouse; }
                if (Input.GetMouseButtonDown(0)) { _leftDown = true; _pressAt = mouse; }
            }
            if (_grab) { if (Input.GetMouseButton(1)) Director.GrabTo(mouse); else { Director.EndGrab(); _grab = false; } }
            if (_orbit)
            {
                if (Input.GetMouseButton(2)) { var d = mouse - _orbitLast; Director.Orbit(d.x * 0.3f, -d.y * 0.2f); _orbitLast = mouse; }
                else _orbit = false;
            }
            if (_leftDown && Input.GetMouseButtonUp(0))
            {
                _leftDown = false;
                if ((mouse - _pressAt).magnitude < 6f && !overUi) Click(mouse);
            }
            if (typing) return;
            float x = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            float z = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
            Director.Pan(new Vector2(x, z), dt);
            if (Input.GetKey(KeyCode.Q)) Director.Orbit(-90f * dt, 0f);
            if (Input.GetKey(KeyCode.E)) Director.Orbit(90f * dt, 0f);
            if (Input.GetKey(KeyCode.R)) Director.Orbit(0f, 40f * dt);
            if (Input.GetKey(KeyCode.F)) Director.Orbit(0f, -40f * dt);
            if (Input.GetKeyDown(KeyCode.Space)) TogglePlay();
            if (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus)) Faster();
            if (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus)) Slower();
            if (Input.GetKeyDown(KeyCode.Period)) Seek(System.Math.Floor(Pos) + 1);
            if (Input.GetKeyDown(KeyCode.Comma)) Seek(System.Math.Ceiling(Pos) - 1);
            if (Input.GetKeyDown(KeyCode.H) || Input.GetKeyDown(KeyCode.Home)) Director.Home();
            if (Input.GetKeyDown(KeyCode.G) && SelectedPerson != 0) FollowSelected();
            if (Input.GetKeyDown(KeyCode.Escape)) { SelectedPerson = 0; SelectedBuilding = 0; Director.Unfollow(); }
        }

        /// <summary>Selects the person (else the building or site) under a screen point.</summary>
        public void Click(Vector2 screen)
        {
            int p = People.Pick(Cam, screen, 16f + 4f * FigureScale, FigureScale);
            if (p != 0) { SelectedPerson = p; SelectedBuilding = 0; return; }
            int b = Structures.Pick(Cam, screen, 26f);
            SelectedBuilding = b; SelectedPerson = 0;
            if (b == 0) Director.Unfollow();
        }

        public void SelectPerson(int id) { SelectedPerson = id; SelectedBuilding = 0; }

        public void FollowSelected()
        {
            if (SelectedPerson == 0) return;
            Director.FocusOnPerson(SelectedPerson);
            Director.Follow(SelectedPerson);
        }
    }
}
