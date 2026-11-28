using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using God.Train.Curriculum;
using God.Train.Env;
using God.Train.Honesty;
using God.Train.Learn;
using God.Train.Net;
using God.Train.Teacher;

namespace God.Train
{
    /// <summary>The steps the commands share (demonstrations, behaviour cloning, ES, validation), usable from tests.</summary>
    public static class Pipeline
    {
        /// <summary>Slice 1 V2 (training side only): the start variation of every training/validation world (<see cref="UnifiedConfig.Starts"/>) and the percept-only teacher. Set by the CLI's <c>--starts varied</c> and <c>--teacher percept</c>; defaults reproduce V1.</summary>
        public static int Starts = 0;
        public static bool PerceptTeacher = false;
        /// <summary>Slice 2 (CLI <c>--slice 2</c>): adults know the level-1 collection designs at tick 0 (<see cref="UnifiedConfig.Designs"/>), the network shape is input map 3's, and the teacher builds and collects.</summary>
        public static bool Slice2 = false;
        /// <summary>A need mask replacing the stage's (CLI <c>--mask 0x033</c>; 0 = the stage's own). Recorded with every result.</summary>
        public static int MaskOverride = 0;

        /// <summary>The unified world's network shape under the current options.</summary>
        public static NetShape UnifiedShape => Slice2 ? NetShape.UnifiedV3 : NetShape.Unified;

        /// <summary>The need mask of a stage under the current options.</summary>
        public static int MaskOf(Stage st) => MaskOverride != 0 ? MaskOverride : st.NeedMask;

        /// <summary>The training-only teacher of the real world under the current options.</summary>
        public static SurvivalTeacher Teacher() => new SurvivalTeacher { PerceptOnly = PerceptTeacher, Builds = Slice2 };

        /// <summary>A training-side stub world of a stage (train layout, trainer-visible seeds only).</summary>
        public static StubWorld Stub(Stage st, long seed, StubConfig baseCfg = null)
        {
            var b = baseCfg ?? new StubConfig();
            var cfg = new StubConfig
            {
                Radius = b.Radius, Persons = st.Population, NeedMask = st.NeedMask, TicksPerDay = b.TicksPerDay, Forages = b.Forages, Waters = b.Waters,
                Rocks = b.Rocks, Sight = b.Sight, PainBand = b.PainBand, HungerPerTick = b.HungerPerTick, ThirstPerTick = b.ThirstPerTick, EnergyPerTick = b.EnergyPerTick,
            };
            return new StubWorld(cfg, seed, Layout.Train, null);
        }

        public static long Ticks(Stage st, StubConfig cfg = null) => (long)st.Days * (cfg ?? new StubConfig()).TicksPerDay;

        /// <summary>A training-side real unified world of a stage (train layout, trainer-visible seeds only).</summary>
        public static UnifiedWorld Real(Stage st, long seed) => new UnifiedWorld(new UnifiedConfig { Persons = st.Population, NeedMask = MaskOf(st), Starts = Starts, Designs = Slice2 }, seed, Layout.Train, null);

        /// <summary>The world of a stage: the stub (harness self-test) or the real unified world.</summary>
        public static IWorld World(Stage st, long seed, bool stub) => stub ? (IWorld)Stub(st, seed) : Real(st, seed);

        /// <summary>Episode ticks of a stage in the chosen world (the unified world runs the game's day).</summary>
        public static long Ticks(Stage st, bool stub) => stub ? Ticks(st) : (long)st.Days * God.Sim.SimCalendar.DefaultTicksPerDay;

        /// <summary>Teacher demonstrations on training seeds (labelled <c>Teacher</c>), parallel by seed, merged in seed order.</summary>
        public static List<Sequence> Demos(Stage st, long[] seeds, int workers, long ticks = -1, bool stub = true)
        {
            SeedPolicy.CheckTraining(seeds);
            var per = new List<Sequence>[seeds.Length];
            long n = ticks > 0 ? ticks : Ticks(st, stub);
            Parallel.For(0, seeds.Length, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, workers) }, i =>
            {
                var rec = new List<Sequence>();
                IActor teacher = stub ? new StubTeacher() : (IActor)Teacher();
                Rollout.Run(World(st, seeds[i], stub), teacher, seeds[i], n, evaluation: false, record: rec);
                per[i] = rec;
            });
            var all = new List<Sequence>();
            foreach (var p in per) all.AddRange(p);
            return all;
        }

        /// <summary>Validation episodes of a stage with a network (stochastic, the game's sampling), parallel, in seed order.</summary>
        public static List<EpisodeStats> Validate(Stage st, QNet net, int workers, long[] seeds = null, bool stub = true)
        {
            var vs = seeds ?? st.ValidationSeedList();
            var res = new EpisodeStats[vs.Length];
            Parallel.For(0, vs.Length, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, workers) }, i =>
                res[i] = Rollout.Run(World(st, vs[i], stub), new NetActor(net), vs[i], Ticks(st, stub), evaluation: false));
            return new List<EpisodeStats>(res);
        }

        public static string CriteriaJson(Stage st, List<CriterionResult> cr, double agreement = double.NaN, long meanReturn = 0, bool stub = true)
        {
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder("{\"stage\":\"").Append(st.Id).Append("\",\"criteria\":[");
            bool all = true;
            for (int i = 0; i < cr.Count; i++)
            {
                var c = cr[i]; all &= c.Met;
                sb.Append(i > 0 ? "," : "").Append("{\"kind\":\"").Append(c.Kind).Append("\",\"value\":").Append(c.Value.ToString("0.0000", inv))
                  .Append(",\"op\":\"").Append(c.Op).Append("\",\"threshold\":").Append(c.Threshold.ToString("0.0000", inv)).Append(",\"met\":").Append(c.Met ? "true" : "false").Append('}');
            }
            sb.Append("],\"stageCriteria\":\"").Append(all ? "met" : "criteria not met").Append('"');
            if (!double.IsNaN(agreement)) sb.Append(",\"bcAgreement\":").Append(agreement.ToString("0.0000", inv));
            sb.Append(",\"validationMeanReturn\":").Append(meanReturn);
            sb.Append(stub ? ",\"world\":\"stub\",\"label\":\"HARNESS SELF-TEST, not a result\"}" : ",\"world\":\"unified\",\"label\":\"validation seeds (training-side; not a held-out result)\"}");
            return sb.ToString();
        }

        public static long MeanReturn(List<EpisodeStats> eps) { long s = 0; foreach (var e in eps) s += e.TotalReturn; return eps.Count == 0 ? 0 : s / eps.Count; }
    }
}
