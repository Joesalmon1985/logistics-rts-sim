// Moved from DotNet/God.Train/Env/Returns.cs (BodyReading) and Env/UnifiedWorld.cs (ReadBody) (D28 E5 stage 3).
using System;
using God.Sim;
using God.Sim.Learning;
using God.Sim.Unified;

namespace God.Train.Env
{
    /// <summary>
    /// What a body experiences, and nothing else: the twelve need pressures (permille, in the order Hunger, Energy, Warmth, Safety,
    /// Pain, Thirst, Hygiene, Bladder, Social, Fun, Comfort, Room), health (permille) and whether it is alive. The return function
    /// reads only this (D9.1 d, test <c>Returns_NoGoodsNoTitle</c>).
    /// </summary>
    public sealed class BodyReading
    {
        public readonly short[] Needs = new short[12];
        public int Health;
        public bool Alive;

        public void CopyFrom(BodyReading o) { System.Array.Copy(o.Needs, Needs, 12); Health = o.Health; Alive = o.Alive; }
    }

    /// <summary>The body reading of a real person (UN1 needs), shared by the trainer, the trace exporter and the Unity live view.</summary>
    public static class BodyReader
    {
        /// <summary>
        /// The body reading of a real person (UN1 needs): the five drives (Hunger, Energy = Fatigue, Warmth = Cold, Safety = Fear, Pain;
        /// R86 mapping) as permille, the seven extension pressures, health permille, alive. Inactive channels read 0.
        /// </summary>
        public static void Read(GodState s, int npc, BodyReading into)
        {
            var n = s.Population.Find(npc);
            Array.Clear(into.Needs, 0, into.Needs.Length);
            if (n == null) { into.Alive = false; into.Health = 0; return; }
            into.Alive = n.Alive; into.Health = n.HealthPermille;
            for (int c = 0; c < NeedChannels.FirstExtension; c++) if (Unified.NeedActive(s, (NeedChannel)c)) into.Needs[c] = (short)Math.Min(1000, n.DriveOf(Drives[c]));
            for (int c = NeedChannels.FirstExtension; c < NeedChannels.Count; c++) if (Unified.NeedActive(s, (NeedChannel)c)) into.Needs[c] = (short)Needs.Pressure(s, npc, (NeedChannel)c);
        }

        private static readonly int[] Drives = { Drive.Hunger, Drive.Fatigue, Drive.Cold, Drive.Fear, Drive.Pain };
    }
}
