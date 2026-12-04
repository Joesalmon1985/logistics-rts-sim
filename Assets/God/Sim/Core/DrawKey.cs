namespace God.Sim
{
    /// <summary>
    /// D28 WP2 batch 2 (long-run audit finding 9): the fork key of a per-tick, per-person draw. For ids 0..4095 it is
    /// <c>tick * 4096 + id</c>, the old key <c>tick * 4096 + (id &amp; 4095)</c>, bit for bit, so every run of fewer than 4,096 persons
    /// draws exactly as before. Larger ids no longer alias a smaller one (id 4096 drew with id 0): they get
    /// <c>2^62 | tick &lt;&lt; 24 | id</c>, which no small-id key can equal while <c>tick &lt; 2^38</c> and <c>id &lt; 2^24</c>.
    /// </summary>
    public static class DrawKey
    {
        public static long TickId(long tick, int id) => id < 4096 ? tick * 4096 + (id & 4095) : (1L << 62) | (tick << 24) | (long)id;
    }
}
