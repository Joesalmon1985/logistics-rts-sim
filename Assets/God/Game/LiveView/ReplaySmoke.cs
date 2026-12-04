using UnityEngine;

namespace God.Game
{
    /// <summary>
    /// D28 E5 headless check of the live view (<c>-replay PATH -replaysmoke [frames]</c>, with <c>-batchmode -nographics</c>): plays the
    /// whole recording in the given number of rendered frames (default 600), refreshing the view every frame, logs
    /// <c>LIVEVIEW SMOKE</c> lines (tick, day, alive, drawn people, buildings, sites, the view's update time) and quits with exit code
    /// 0 when the recording loaded and no error or exception was logged, else 1.
    /// </summary>
    public sealed class ReplaySmoke : MonoBehaviour
    {
        public LivingIslandReplay Replay;
        private int _frames = 600, _done, _errors;
        private double _sumMs; private float _maxMs;
        private float _t0;

        private void Start()
        {
            string a = LivingIslandLaunch.Arg("-replaysmoke");
            if (!string.IsNullOrEmpty(a) && int.TryParse(a, out int n) && n > 1) _frames = n;
            Application.logMessageReceived += OnLog;
            _t0 = Time.realtimeSinceStartup;
        }

        private bool _started;

        private void OnDestroy() { Application.logMessageReceived -= OnLog; }

        private void OnLog(string msg, string stack, LogType t)
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) _errors++;
        }

        private void LateUpdate()
        {
            if (Replay == null) return;
            if (Replay.Rec == null)
            {
                if (Replay.LoadError != null || !Replay.Loading) { Debug.LogError("LIVEVIEW SMOKE FAIL: no recording (" + Replay.LoadError + ")"); Finish(); }
                return; // loading on a worker thread
            }
            var rec = Replay.Rec;
            if (!_started) { _started = true; Replay.Playing = false; Debug.Log("LIVEVIEW SMOKE start: " + Replay.FilePath + ", " + _frames + " frames over " + rec.FrameCount + " recorded frames, loaded in " + Replay.LoadSeconds.ToString("0.00") + " s"); }
            Replay.Seek((rec.FrameCount - 1) * (double)_done / (_frames - 1));
            Replay.Refresh();
            _sumMs += Replay.UpdateMs; _maxMs = Mathf.Max(_maxMs, Replay.UpdateMs);
            if (_done % 100 == 0 || _done == _frames - 1)
            {
                long tick = Replay.Tick;
                Debug.Log("LIVEVIEW SMOKE frame " + _done + "/" + _frames + " tick " + tick + " day " + rec.DayOf(tick) + " alive " + rec.AliveIn(Replay.Frame) + " drawn " + Replay.People.Drawn
                    + " buildings " + Replay.Structures.BuildingsShown + " sites " + Replay.Structures.SitesShown + " births " + rec.BirthsUpTo(tick) + " deaths " + rec.DeathsUpTo(tick)
                    + " updateMs " + Replay.UpdateMs.ToString("0.00"));
            }
            _done++;
            if (_done >= _frames) Finish();
        }

        private void Finish()
        {
            bool ok = Replay != null && Replay.Rec != null && _errors == 0;
            Debug.Log("LIVEVIEW SMOKE " + (ok ? "OK" : "FAIL") + ": frames " + _done + ", errors " + _errors + ", view update avg " + (_done > 0 ? _sumMs / _done : 0).ToString("0.00")
                + " ms max " + _maxMs.ToString("0.00") + " ms, load " + (Replay != null ? Replay.LoadSeconds : 0).ToString("0.00") + " s, wall " + (Time.realtimeSinceStartup - _t0).ToString("0.0") + " s");
            enabled = false;
            Application.Quit(ok ? 0 : 1);
        }
    }
}
