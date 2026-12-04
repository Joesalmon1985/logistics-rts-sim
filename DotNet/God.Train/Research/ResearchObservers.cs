using System;
using System.Collections.Generic;
using God.Sim;
using God.Sim.Unified;
using God.Train.Heuristic;

namespace God.Train.Research
{
    /// <summary>
    /// D28 WP5: the heuristic run's measurement observers attached to the research runner (observer only: they read events and state).
    /// <c>--phase3-obs 1</c> attaches <see cref="Phase3Observer"/> (food by source, nutrition per food-work tick, water, tool uses, crops,
    /// spoilage); <c>--time-budget 1</c> attaches <see cref="TimeBudgetObserver"/> (living person-ticks by activity class) and the Phase 3
    /// observer too, as <c>god-train heuristic</c> does. Both are heuristic options, so they are part of the run spec and run.json.
    /// Their cumulative counters go to stats_long.csv on every statistics row (<c>obs.*</c>, cumulative from day 0) and are saved
    /// whole in the runner state, so a resumed run writes the same bytes. The time-budget observer's per-person table is cleared every
    /// day (bounded); its person-day and violation counts are not reported (they depend on the observer's private day table).
    /// </summary>
    public sealed class ResearchObservers
    {
        public readonly Phase3Observer P3;
        public readonly TimeBudgetObserver Tb;
        private readonly GodSim _sim;

        public bool Any => P3 != null || Tb != null;

        public ResearchObservers(GodSim sim, HRunSpec spec)
        {
            _sim = sim;
            if (spec.Phase3Obs) P3 = new Phase3Observer(sim.State);
            if (spec.TimeBudget) Tb = new TimeBudgetObserver(sim.State);
        }

        private HeuristicPolicy Heur => _sim.State.Unification?.BrainRuntime?.Policy as HeuristicPolicy;

        /// <summary>After each <c>Step(1)</c>, before the tick's events.</summary>
        public void Tick()
        {
            var h = Heur;
            Tb?.Tick(h); P3?.Tick(h);
            if (Tb != null && _sim.State.Tick % _sim.State.Setup.TicksPerDay == 0) Tb.ByPerson.Clear();
        }

        public void OnEvent(SimEvent e) => P3?.OnEvent(e);

        /// <summary>The cumulative counters, keyed for stats_long (no spaces).</summary>
        public SortedDictionary<string, long> Values()
        {
            var d = new SortedDictionary<string, long>(StringComparer.Ordinal);
            if (P3 != null) foreach (var kv in P3.C) d["p3." + kv.Key.Replace(' ', '.')] = kv.Value;
            if (Tb != null)
            {
                for (int i = 0; i < TimeBudgetObserver.Count; i++) d["tb." + TimeBudgetObserver.Names[i]] = Tb.Ticks[i];
                d["tb.living_ticks"] = Tb.LivingTicks; d["tb.bare_play_ticks"] = Tb.BarePlayTicks; d["tb.bare_rest_ticks"] = Tb.BareRestTicks;
                foreach (var kv in Tb.TravelByGoal) d["tb.travel_goal." + kv.Key] = kv.Value;
                for (int ch = 0; ch < NeedChannels.Count; ch++) d["tb.need_sum." + (NeedChannel)ch] = Tb.NeedSum[ch];
            }
            return d;
        }

        /// <summary>The state to save (exact keys, for <see cref="Load"/>).</summary>
        public SortedDictionary<string, long> Save()
        {
            var d = new SortedDictionary<string, long>(StringComparer.Ordinal);
            if (P3 != null) foreach (var kv in P3.C) d["p3\u0001" + kv.Key] = kv.Value;
            if (Tb != null)
            {
                for (int i = 0; i < TimeBudgetObserver.Count; i++) d["tb\u0001t" + i] = Tb.Ticks[i];
                d["tb\u0001living"] = Tb.LivingTicks; d["tb\u0001play"] = Tb.BarePlayTicks; d["tb\u0001rest"] = Tb.BareRestTicks;
                foreach (var kv in Tb.TravelByGoal) d["tb\u0001g" + kv.Key] = kv.Value;
                for (int ch = 0; ch < NeedChannels.Count; ch++) d["tb\u0001n" + ch] = Tb.NeedSum[ch];
            }
            return d;
        }

        public void Load(SortedDictionary<string, long> d)
        {
            if (d == null) return;
            foreach (var kv in d)
            {
                if (P3 != null && kv.Key.StartsWith("p3\u0001", StringComparison.Ordinal)) P3.C[kv.Key.Substring(3)] = kv.Value;
                if (Tb == null || !kv.Key.StartsWith("tb\u0001", StringComparison.Ordinal)) continue;
                string k = kv.Key.Substring(3);
                if (k == "living") Tb.LivingTicks = kv.Value;
                else if (k == "play") Tb.BarePlayTicks = kv.Value;
                else if (k == "rest") Tb.BareRestTicks = kv.Value;
                else if (k[0] == 't') Tb.Ticks[int.Parse(k.Substring(1), System.Globalization.CultureInfo.InvariantCulture)] = kv.Value;
                else if (k[0] == 'n') Tb.NeedSum[int.Parse(k.Substring(1), System.Globalization.CultureInfo.InvariantCulture)] = kv.Value;
                else if (k[0] == 'g') Tb.TravelByGoal[k.Substring(1)] = kv.Value;
            }
        }
    }
}
