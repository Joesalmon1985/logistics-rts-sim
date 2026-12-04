using UnityEngine;

namespace God.Game
{
    /// <summary>
    /// D28 E5 headless check of the live mode (<c>-live [world] [-seed N] -livesmoke [ticks]</c>, with <c>-batchmode -nographics</c>):
    /// lets the sim thread run the given number of ticks (default 1,200, one sim day) as fast as it can while the view consumes its
    /// snapshots and redraws every frame, logs <c>LIVEVIEW LIVESMOKE</c> lines (tick, living, ticks per second, frames per second)
    /// and at the end the state hash (read when the sim thread is idle), then quits with exit code 0 when the world started,
    /// reached the tick and no error or exception was logged.
    /// </summary>
    public sealed class LiveSmoke : MonoBehaviour
    {
        public LivingIslandReplay Replay;
        private long _ticks = 1200;
        private int _errors, _frames, _viewFrames;
        private float _t0, _s0 = -1f;
        private bool _done;

        private void Start()
        {
            string a = LivingIslandLaunch.Arg("-livesmoke");
            if (!string.IsNullOrEmpty(a) && long.TryParse(a, out long n) && n > 0) _ticks = n;
            Application.logMessageReceived += OnLog;
            _t0 = Time.realtimeSinceStartup;
        }

        private void OnDestroy() { Application.logMessageReceived -= OnLog; }

        private void OnLog(string msg, string stack, LogType t) { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) _errors++; }

        private void Update()
        {
            if (_done || Replay == null) return;
            var live = Replay.Live;
            if (live == null || Replay.LoadError != null) { Debug.LogError("LIVEVIEW LIVESMOKE FAIL: no live sim (" + (Replay.LoadError ?? "none") + ")"); Finish(); return; }
            if (Replay.Rec == null) { if (Time.realtimeSinceStartup - _t0 > 120f) { Debug.LogError("LIVEVIEW LIVESMOKE FAIL: the world did not start"); Finish(); } return; }
            if (_s0 < 0) { _s0 = Time.realtimeSinceStartup; Replay.Playing = false; Debug.Log("LIVEVIEW LIVESMOKE start: " + live.World + " seed " + live.Seed + ", " + Replay.Rec.Meta.Persons + " persons, " + _ticks + " ticks"); }
            live.SetTarget(_ticks); // the view's own pump (paused) never lowers it below what has run
            _viewFrames++;
        }

        private void LateUpdate()
        {
            if (_done || Replay == null || Replay.Live == null || Replay.Rec == null || _s0 < 0) return;
            var live = Replay.Live;
            live.SetTarget(_ticks);
            live.Drain();
            if (live.TakeRowsChanged()) Replay.Structures.Sync();
            Replay.Seek(Replay.Rec.FrameCount - 1);
            Replay.Refresh();
            if (_frames++ % 60 == 0)
                Debug.Log("LIVEVIEW LIVESMOKE tick " + live.SimTick + " day " + Replay.Rec.DayOf(live.SimTick) + " living " + live.LivingNow + " drawn " + Replay.People.Drawn + " buildings " + Replay.Structures.BuildingsShown
                    + " ticks/s " + live.TicksPerSecond.ToString("0") + " fps " + (_frames / Mathf.Max(0.001f, Time.realtimeSinceStartup - _s0)).ToString("0"));
            if (live.SimTick >= _ticks && live.Idle && Replay.Rec.LastTick >= _ticks) Finish();
        }

        private void Finish()
        {
            _done = true;
            var live = Replay != null ? Replay.Live : null;
            ulong? h = live != null ? live.StateHash() : null;
            float secs = _s0 >= 0 ? Time.realtimeSinceStartup - _s0 : 0f;
            bool ok = live != null && live.SimTick >= _ticks && _errors == 0 && h.HasValue;
            Debug.Log("LIVEVIEW LIVESMOKE " + (ok ? "OK" : "FAIL") + ": world " + (live != null ? live.World : "-") + ", tick " + (live != null ? live.SimTick : 0) + ", state hash " + (h.HasValue ? h.Value.ToString("x16") : "-")
                + ", errors " + _errors + ", start " + (Replay != null ? Replay.LoadSeconds : 0).ToString("0.00") + " s, run " + secs.ToString("0.0") + " s (" + (live != null && secs > 0 ? (live.SimTick / secs).ToString("0") : "0")
                + " ticks/s on the sim thread, view " + (secs > 0 ? (_frames / secs).ToString("0") : "0") + " frames/s), wall " + (Time.realtimeSinceStartup - _t0).ToString("0.0") + " s");
            if (live != null)
            {
                Debug.Log("LIVEVIEW LIVESMOKE split (sim thread, ms): step " + live.StepMs.ToString("0") + ", territory sync " + live.SyncMs.ToString("0") + ", snapshots " + live.SnapshotMs.ToString("0")
                    + "; runtime " + System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription + ", GC incremental " + UnityEngine.Scripting.GarbageCollector.isIncremental + ", processors " + System.Environment.ProcessorCount);
                string pr = live.ProbeReport();
                if (pr != null) Debug.Log("LIVEVIEW LIVESMOKE probe: " + pr);
            }
            enabled = false;
            Application.Quit(ok ? 0 : 1);
        }
    }
}
