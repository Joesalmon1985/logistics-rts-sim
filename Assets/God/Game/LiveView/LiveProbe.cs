using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using God.Sim;

namespace God.Game
{
    /// <summary>
    /// D28 E5 stage 4: where the sim thread's time goes in the Unity player (<c>-liveprobe</c> with <c>-livesmoke</c>). A host hook
    /// of the sim (<see cref="ISimProbe"/>: "never state; hashes are equal with and without it"), timed with the high-resolution
    /// clock on the sim thread; exclusive time per phase, like <c>god-train bench --mode probe</c>.
    /// </summary>
    public sealed class LiveProbe : ISimProbe
    {
        private readonly long[] _self = new long[SimPhase.SystemBase + 64];
        private readonly int[] _stack = new int[64];
        private int _depth; private long _last, _outside; private bool _started;

        public void Enter(int phase)
        {
            long now = Stopwatch.GetTimestamp();
            if (_depth > 0) _self[_stack[_depth - 1]] += now - _last; else if (_started) _outside += now - _last;
            _started = true; _stack[_depth++] = phase; _last = now;
        }

        public void Exit(int phase)
        {
            long now = Stopwatch.GetTimestamp();
            _self[_stack[--_depth]] += now - _last; _last = now;
        }

        /// <summary>The phases by exclusive time, largest first: "name ms (share%)".</summary>
        public string Report(GodSim sim, int top = 12)
        {
            double f = 1000.0 / Stopwatch.Frequency;
            long sum = _outside; foreach (var x in _self) sum += x;
            var rows = new List<(string name, long t)>();
            for (int i = 0; i < _self.Length; i++)
            {
                if (_self[i] == 0) continue;
                string n = i < SimPhase.Count ? SimPhase.Names[i] : i >= SimPhase.SystemBase && i - SimPhase.SystemBase < sim.Systems.Count ? "system " + sim.Systems[i - SimPhase.SystemBase].GetType().Name : "phase " + i;
                rows.Add((n, _self[i]));
            }
            rows.Add(("outside phases (step loop, drain, view snapshot)", _outside));
            return string.Join("; ", rows.OrderByDescending(r => r.t).Take(top).Select(r => r.name + " " + (r.t * f).ToString("0") + " ms (" + (100.0 * r.t / System.Math.Max(1, sum)).ToString("0.0") + "%)"));
        }
    }
}
