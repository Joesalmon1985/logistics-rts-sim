using UnityEngine;

namespace God.Game
{
    /// <summary>
    /// D28 E5 stage 3 headless check of the live mode (<c>-live [world] [-seed N] -livesmoke [ticks]</c>, with <c>-batchmode
    /// -nographics</c>): steps the live sim the given number of ticks (default 1,200, one sim day) through the same pump the view
    /// uses, refreshing the view each frame, logs <c>LIVEVIEW LIVESMOKE</c> lines (tick, living, ticks per second) and at the end the
    /// state hash, then quits with exit code 0 when the world started, reached the tick and no error or exception was logged.
    /// </summary>
    public sealed class LiveSmoke : MonoBehaviour
    {
        public LivingIslandReplay Replay;
        private long _ticks = 1200;
        private int _errors, _frames;
        private float _t0;
        private double _stepSeconds;

        private void Start()
        {
            string a = LivingIslandLaunch.Arg("-livesmoke");
            if (!string.IsNullOrEmpty(a) && long.TryParse(a, out long n) && n > 0) _ticks = n;
            Application.logMessageReceived += OnLog;
            _t0 = Time.realtimeSinceStartup;
            if (Replay == null || Replay.Live == null) { Debug.LogError("LIVEVIEW LIVESMOKE FAIL: no live sim (" + (Replay != null ? Replay.LoadError : "no view") + ")"); Finish(); return; }
            Replay.Playing = false; // this component drives the pump
            Debug.Log("LIVEVIEW LIVESMOKE start: " + Replay.Live.Run.World + " seed " + Replay.Rec.Meta.Seed + ", " + Replay.Rec.Meta.Persons + " persons, " + _ticks + " ticks");
        }

        private void OnDestroy() { Application.logMessageReceived -= OnLog; }

        private void OnLog(string msg, string stack, LogType t) { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) _errors++; }

        private void LateUpdate()
        {
            if (Replay == null || Replay.Live == null) return;
            var live = Replay.Live;
            long left = _ticks - live.Run.Tick;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            if (left > 0) live.Pump(left, 250f);
            _stepSeconds += sw.Elapsed.TotalSeconds;
            if (live.TakeRowsChanged()) Replay.Structures.Sync();
            Replay.Seek(Replay.Rec.FrameCount - 1);
            Replay.Refresh();
            if (_frames++ % 20 == 0 || live.Run.Tick >= _ticks)
                Debug.Log("LIVEVIEW LIVESMOKE tick " + live.Run.Tick + " day " + Replay.Rec.DayOf(live.Run.Tick) + " living " + live.LivingNow + " drawn " + Replay.People.Drawn + " buildings " + Replay.Structures.BuildingsShown
                    + " sites " + Replay.Structures.SitesShown + " ticks/s " + live.TicksPerSecond.ToString("0") + " frames kept " + Replay.Rec.FrameCount);
            if (live.Run.Tick >= _ticks) Finish();
        }

        private void Finish()
        {
            var live = Replay != null ? Replay.Live : null;
            bool ok = live != null && live.Run.Tick >= _ticks && _errors == 0;
            string hash = live != null ? live.Run.StateHash().ToString("x16") : "-";
            Debug.Log("LIVEVIEW LIVESMOKE " + (ok ? "OK" : "FAIL") + ": world " + (live != null ? live.Run.World : "-") + ", tick " + (live != null ? live.Run.Tick : 0) + ", state hash " + hash
                + ", errors " + _errors + ", start " + (Replay != null ? Replay.LoadSeconds : 0).ToString("0.00") + " s, stepping " + _stepSeconds.ToString("0.0") + " s (" + (live != null && _stepSeconds > 0 ? (live.Run.Tick / _stepSeconds).ToString("0") : "0")
                + " ticks/s incl. frame building), wall " + (Time.realtimeSinceStartup - _t0).ToString("0.0") + " s");
            enabled = false;
            Application.Quit(ok ? 0 : 1);
        }
    }
}
