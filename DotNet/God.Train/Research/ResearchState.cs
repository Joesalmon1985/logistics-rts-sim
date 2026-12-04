using System;
using System.Collections.Generic;
using God.Sim;
using Newtonsoft.Json;

namespace God.Train.Research
{
    /// <summary>
    /// D28 WP3 W3-4: everything the research runner keeps between ticks, saved whole into a checkpoint's "research.runner" extra, so
    /// that a resumed run writes the same bytes as the uninterrupted run. Bounded: nothing here grows with the dead or with time
    /// (the living's knowledge tallies, one statistics window, the event ring and samples, the founder list).
    /// </summary>
    public sealed class RunnerState
    {
        public const string Key = "research.runner";
        public int Version = 2; // 2: Beh, DayBirths/DayDeaths, ExtinctDay, Window.Made
        /// <summary>Length in bytes of each output file at the checkpoint (a resume truncates to these).</summary>
        public SortedDictionary<string, long> Offsets = new SortedDictionary<string, long>(StringComparer.Ordinal);
        public StatsWindow Window = new StatsWindow();
        /// <summary>Knowledge acquired by each living person, by source: own, observed, taught, start, told, taught by kin, told by kin.</summary>
        public SortedDictionary<int, int[]> Know = new SortedDictionary<int, int[]>();
        public EventLogState Events = new EventLogState();
        /// <summary>The run's founders (persons alive at tick 0 after setup), ascending.</summary>
        public List<int> Founders = new List<int>();
        public bool Finished;
        /// <summary>Observed behaviour of each living person, from events (see <see cref="ResearchRunner.BehNames"/>); removed at death.</summary>
        public SortedDictionary<int, long[]> Beh = new SortedDictionary<int, long[]>();
        /// <summary>Births and deaths of persons since the last day end (population_daily.csv).</summary>
        public long DayBirths, DayDeaths;
        /// <summary>The first day end with no living person (-1 while any is alive).</summary>
        public int ExtinctDay = -1;
        /// <summary>The heuristic observers' cumulative counters (<see cref="ResearchObservers.Save"/>), or null.</summary>
        public SortedDictionary<string, long> Obs;

        public string ToJson() => JsonConvert.SerializeObject(this, Formatting.None);
        public static RunnerState FromJson(string s) => JsonConvert.DeserializeObject<RunnerState>(s);
    }

    /// <summary>Event tallies since the last statistics row.</summary>
    public sealed class StatsWindow
    {
        public int FromDay;
        public long Births, Conceptions, Matured, Deaths;
        public long[] DeathsByCause = new long[9];
        /// <summary>Persons born in the window (bounded by the births of one window).</summary>
        public List<int> Newborn = new List<int>();
        public int AliveMin = int.MaxValue, AliveMax;
        public SortedDictionary<string, long> KnowBySource = new SortedDictionary<string, long>(StringComparer.Ordinal);
        /// <summary>Units crafted in the window, by ware (Produced with reason Crafted).</summary>
        public SortedDictionary<string, long> Made = new SortedDictionary<string, long>(StringComparer.Ordinal);
    }

    /// <summary>The bounded event record: per-day counts by kind, the last N events, the first K of each kind.</summary>
    public sealed class EventLogState
    {
        public SortedDictionary<string, long> Today = new SortedDictionary<string, long>(StringComparer.Ordinal);
        public SortedDictionary<string, long> Total = new SortedDictionary<string, long>(StringComparer.Ordinal);
        /// <summary>The ring, oldest first, as text (filled from <see cref="ResearchRunner"/>'s live ring at a checkpoint).</summary>
        public List<string> Ring = new List<string>();
        public SortedDictionary<string, List<string>> Samples = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
    }
}
