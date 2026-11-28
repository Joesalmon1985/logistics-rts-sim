using System;

namespace God.Sim.Unified
{
    /// <summary>
    /// D14.2: a mixed population behind the one decision site. Each person is driven by the policy <see cref="Choose"/> names for
    /// it (a deterministic function of the person id, fixed for the game); the world does not know which brain decided. The
    /// per-decision context (body, state, biases, temperature, sampling) is forwarded to the chosen brain.
    /// </summary>
    public sealed class MixedPolicy : BrainPolicy
    {
        public readonly BrainPolicy[] Brains;
        public readonly Func<int, int> Choose;
        public readonly long[] DecisionsBy;

        public MixedPolicy(Func<int, int> choose, params BrainPolicy[] brains) { Choose = choose; Brains = brains; DecisionsBy = new long[brains.Length]; }

        public override int Kind => -1;
        public override string Label => "MIXED";

        public override PrimitiveControl Decide(in Percept p, short[] obs, ref BrainState b, in ActMask m, ref Rng rng)
        {
            int i = Choose(p.Actor);
            if (i < 0 || i >= Brains.Length) i = 0;
            var x = Brains[i];
            x.Body = Body; x.State = State; x.Bias = Bias; x.Temperature = Temperature; x.Sample = Sample;
            var c = x.Decide(in p, obs, ref b, in m, ref rng);
            LastChoice = x.LastChoice; LastMacs = x.LastMacs; DecisionsBy[i]++;
            return c;
        }
    }
}
