using System.IO;
using God.Recording;
using NUnit.Framework;

namespace God.Sim.Tests
{
    /// <summary>
    /// D28 E5: the live view's recording loader (<see cref="TraceRecording"/>) reads the shipped samples
    /// (Assets/StreamingAssets/LivingIsland, written by <c>god-train trace</c>) and a tiny hand-made trace: counts, ticks, the
    /// interpolated positions and the event counters. Runs in Unity EditMode and under <c>dotnet test DotNet</c>.
    /// </summary>
    public class TraceRecordingTests
    {
        public const string SampleSmall = "sample_small_3x8_2d.json";
        public const string SampleVillage = "sample_village_dev3_1d.json";

        /// <summary>The samples folder, found by walking up from the working and test directories.</summary>
        public static string SamplesDir()
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory })
            {
                var d = new DirectoryInfo(start);
                while (d != null)
                {
                    var f = Path.Combine(d.FullName, "Assets", "StreamingAssets", "LivingIsland");
                    if (Directory.Exists(f)) return f;
                    d = d.Parent;
                }
            }
            return null;
        }

        private static TraceRecording LoadSample(string name)
        {
            var dir = SamplesDir();
            Assert.IsNotNull(dir, "Assets/StreamingAssets/LivingIsland not found");
            return TraceRecording.Load(Path.Combine(dir, name));
        }

        // Two frames, two people (one dies), one building, one site, three events.
        private const string Tiny = "{\"v\":1,\"meta\":{\"seed\":5,\"persons\":2,\"tribes\":2,\"days\":1,\"every\":100,\"tpd\":1200,\"ticks\":100,\"brain\":\"heuristic\",\"hash\":\"ab\",\"layout\":\"train\"," +
            "\"personality\":{\"1\":[100,900,500,500,500,\"dove\"]}}," +
            "\"static\":{\"hexEdge\":60,\"hexes\":[[0,0,1],[103.9,0,7]],\"dirs\":[[0,5],[4.3,2.5],[4.3,-2.5],[0,-5],[-4.3,-2.5],[-4.3,2.5]],\"water\":[[1,5,5,1]],\"forage\":[],\"raw\":[]," +
            "\"sites\":[[3,2005,1,10,0,20,-1,0,1]],\"buildings\":[[7,2001,1,0,10,0,0,0,0,1]],\"hqs\":[],\"roads\":[],\"designNames\":{\"2001\":\"Communal hall\",\"2005\":\"Woodcutter's shelter\"},\"wareNames\":{\"29\":\"Water\"}}," +
            "\"late\":[]," +
            "\"frames\":[{\"t\":0,\"p\":[[1,0,0,0,0,1,29,3,4,0,100,200,300,0,0,0,1000,[29,2]],[2,1,50,0,3,1,0,11,1,2,0,0,0,0,0,0,900,[]]],\"s\":[],\"b\":[[7,1000]]}," +
            "{\"t\":100,\"p\":[[1,0,10,-20,0,1,0,9,11,1,100,0,300,0,0,0,1000,[]],[2,1,50,0,3,0]],\"s\":[[3,4,10]],\"b\":[[7,950,1]]}]," +
            "\"events\":[[60,\"death\",2,0,0,0,\"wound\"],[10,\"place\",1,3,2005,1],[90,\"deposit\",1,7,29,2]]}";

        [Test]
        public void TinyTraceParsesEveryPart()
        {
            var t = TraceRecording.ParseString(Tiny);
            Assert.AreEqual(2, t.FrameCount);
            Assert.AreEqual(1200, t.Meta.TicksPerDay);
            Assert.AreEqual("heuristic", t.Meta.Brain);
            Assert.AreEqual(2, t.Static.Hexes.Length);
            Assert.IsTrue(t.Static.Hexes[1].Sea);
            Assert.AreEqual(4.3f, t.Static.Dirs[1, 0], 1e-4f);
            Assert.AreEqual(1, t.Static.Buildings.Length);
            Assert.AreEqual("Communal hall", t.DesignName(t.Static.Buildings[0].Design));
            Assert.AreEqual(1, t.Static.Buildings[0].Faction);
            Assert.AreEqual("Water", t.WareName(29));
            Assert.AreEqual(900, t.Personality[1][1]);
            Assert.AreEqual("dove", t.Archetype[1]);

            var p = t.Frames[0].People[0];
            Assert.AreEqual(1, p.Id); Assert.IsTrue(p.Alive); Assert.AreEqual(29, p.Held); Assert.AreEqual(200, p.Thirst); Assert.AreEqual(1000, p.Health);
            CollectionAssert.AreEqual(new[] { 29, 2 }, p.Carried);
            Assert.IsNull(t.Frames[0].People[1].Carried);
            // the compact dead row [id, tribe, x, z, face, 0]
            var dead = t.Frames[1].People[1];
            Assert.AreEqual(2, dead.Id); Assert.IsFalse(dead.Alive);
            Assert.AreEqual(1, t.Frames[1].Buildings[0].Occupants.Length);
            Assert.AreEqual(10, t.Frames[1].Sites[0].Need);

            // events are sorted by tick; the counters count up to a tick
            Assert.AreEqual("place", t.Events[0].Kind);
            Assert.AreEqual("wound", t.Events[1].Str(4));
            Assert.AreEqual(0, t.DeathsUpTo(59));
            Assert.AreEqual(1, t.DeathsUpTo(60));
            Assert.AreEqual(0, t.BirthsUpTo(100));
            Assert.AreEqual(2, t.DepositedInto(7, 100)[29]);
            Assert.AreEqual(0, t.DepositedInto(7, 89).Count);
        }

        [Test]
        public void PositionsInterpolateBetweenFrames()
        {
            var t = TraceRecording.ParseString(Tiny);
            Assert.IsTrue(t.TryPositionOf(1, 0.0, out float x0, out float z0));
            Assert.AreEqual(0f, x0, 1e-4f); Assert.AreEqual(0f, z0, 1e-4f);
            Assert.IsTrue(t.TryPositionOf(1, 0.5, out float x1, out float z1));
            Assert.AreEqual(5f, x1, 1e-4f); Assert.AreEqual(-10f, z1, 1e-4f);
            Assert.IsTrue(t.TryPositionOf(1, 1.0, out float x2, out float z2));
            Assert.AreEqual(10f, x2, 1e-4f); Assert.AreEqual(-20f, z2, 1e-4f);
            Assert.AreEqual(50, t.TickAt(0.5));
            Assert.AreEqual(0.25, t.PosOfTick(25), 1e-9);
            Assert.AreEqual(1, t.DayOf(t.TickAt(1.0)));
            // a person dead in the next frame is not blended
            Assert.IsTrue(t.TryPositionOf(2, 0.5, out float xd, out _));
            Assert.AreEqual(50f, xd, 1e-4f);
            Assert.IsFalse(t.TryPositionOf(99, 0.5, out _, out _));
            Assert.AreEqual("drinking", TraceActivity.Describe(t.Frames[1].People[0]));
            Assert.AreEqual(ActivityKind.Sleeping, TraceActivity.Kind(t.Frames[0].People[1]));
            Assert.AreEqual(ActivityKind.Dead, TraceActivity.Kind(t.Frames[1].People[1]));
        }

        [Test]
        public void ScriptWrappedCopyParses()
        {
            var t = TraceRecording.ParseString("window.REPLAY_TRACES=(window.REPLAY_TRACES||[]);window.REPLAY_TRACES.push(" + Tiny + ");");
            Assert.AreEqual(2, t.FrameCount);
        }

        [Test]
        public void SmallSampleCountsMatch()
        {
            var t = LoadSample(SampleSmall);
            Assert.AreEqual(3, t.Meta.Tribes);
            Assert.AreEqual(2, t.Meta.Days);
            Assert.AreEqual(1200, t.Meta.TicksPerDay);
            Assert.AreEqual(0, t.FirstTick);
            Assert.AreEqual(2400, t.LastTick);
            Assert.AreEqual(2400 / 30 + 1, t.FrameCount);
            Assert.AreEqual(61, t.Static.Hexes.Length);
            Assert.AreEqual(24, t.Frames[0].People.Length);
            for (int i = 1; i < t.FrameCount; i++) Assert.GreaterOrEqual(t.Frames[i].People.Length, t.Frames[i - 1].People.Length, "frames keep everyone ever seen");
            Assert.AreEqual(24, t.AliveIn(0));
            // alive at the end = alive at the start + births - deaths (the counters agree with the frames)
            Assert.AreEqual(t.AliveIn(0) + t.TotalBirths - t.TotalDeaths, t.AliveIn(t.FrameCount - 1));
            Assert.Greater(t.Events.Count, 0);
            for (int i = 1; i < t.Events.Count; i++) Assert.LessOrEqual(t.Events[i - 1].Tick, t.Events[i].Tick);
            foreach (var b in t.Static.Buildings) StringAssert.DoesNotStartWith("design ", t.DesignName(b.Design));
            // every recorded position is inside the board (within a hex edge of some hex centre)
            foreach (var p in t.Frames[t.FrameCount / 2].People)
            {
                float best = float.MaxValue;
                foreach (var h in t.Static.Hexes) best = System.Math.Min(best, (h.X - p.X) * (h.X - p.X) + (h.Z - p.Z) * (h.Z - p.Z));
                Assert.Less(best, t.Static.HexEdge * t.Static.HexEdge * 1.01f);
            }
        }

        [Test]
        public void SampleInterpolationStaysBetweenRecordedPositions()
        {
            var t = LoadSample(SampleSmall);
            int f = 10;
            for (int i = 0; i < t.Frames[f].People.Length; i++)
            {
                var a = t.Frames[f].People[i]; int j = t.Frames[f + 1].IndexOf(a.Id, i); var b = t.Frames[f + 1].People[j];
                Assert.IsTrue(t.TryPosition(f, i, f + 0.5, out float x, out float z));
                if (!a.Alive || !b.Alive) continue;
                Assert.AreEqual((a.X + b.X) * 0.5f, x, 1e-3f);
                Assert.AreEqual((a.Z + b.Z) * 0.5f, z, 1e-3f);
            }
        }

        [Test]
        public void VillageSampleHasBuildingsHqsAndRoads()
        {
            var t = LoadSample(SampleVillage);
            Assert.Greater(t.Static.Buildings.Length, 100);
            Assert.Greater(t.Static.Hqs.Length, 0);
            Assert.Greater(t.Static.Roads.Length, 0);
            Assert.Greater(t.Meta.Persons, 200);
            foreach (var st in t.Frames[0].Buildings) Assert.IsNotNull(t.BuildingRow(st.Id), "building " + st.Id + " has a static row");
        }
    }
}
