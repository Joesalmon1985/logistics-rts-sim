using God.Sim.Learning;

namespace God.Train.Env
{
    /// <summary>
    /// The training return (thresholds file section 6): per tick and active channel the drive-change term
    /// <c>Learner.DriveReward(1000, 250, prev, now)</c> plus the level term <c>-(pressure - 250)+ / 4</c>, plus the health change;
    /// on the tick of death, once, the level term at full pressure on every active channel for every remaining tick (dying is
    /// never better than living in need). Integer, milli units. Reads the body only.
    /// </summary>
    public static class Returns
    {
        public const int Comfort = 250, Weight = 1000, LevelDiv = 4;

        public static long Tick(BodyReading prev, BodyReading now, int needMask, long ticksRemaining)
        {
            if (!prev.Alive) return 0;
            if (!now.Alive) return DeathTerm(needMask, ticksRemaining);
            long r = now.Health - prev.Health;
            for (int c = 0; c < 12; c++)
            {
                if ((needMask & (1 << c)) == 0) continue;
                r += Learner.DriveReward(Weight, Comfort, prev.Needs[c], now.Needs[c]);
                int over = now.Needs[c] - Comfort;
                if (over > 0) r -= over / LevelDiv;
            }
            return r;
        }

        public static long DeathTerm(int needMask, long ticksRemaining)
        {
            long perTick = 0;
            for (int c = 0; c < 12; c++) if ((needMask & (1 << c)) != 0) perTick += (1000 - Comfort) / LevelDiv;
            return -perTick * (ticksRemaining + 1);
        }
    }
}
