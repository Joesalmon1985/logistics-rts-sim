using System.Collections.Generic;
using System.Linq;
using God.Sim;
using God.Sim.Unified;
using God.Train;
using God.Train.Env;
using God.Train.Honesty;
using God.Train.Net;
using God.Train.Teacher;
using NUnit.Framework;

namespace God.Runner.Tests
{
    using Checkpoint = God.Train.Learn.Checkpoint;

    /// <summary>
    /// Slice 2: the designs-known start of the training/evaluation world, input map 3 (percept only), the construction teacher
    /// (training only) and the T3/T4 facts. Mechanics only: no training result is claimed here.
    /// </summary>
    [TestFixture]
    public class S2WorldTests
    {
        [Test]
        public void S2_DesignsKnown_AdultsOnly_SixL1Shelters()
        {
            var w = new UnifiedWorld(new UnifiedConfig { Persons = 12, Designs = true }, 7, Layout.Train, null);
            var l1 = God.Sim.Unified.Catalogue.Buildings.Where(UnifiedWorld.IsL1CollectionShelter).Select(d => d.CatId).ToArray();
            Assert.That(l1, Is.EqualTo(new ushort[] { 2002, 2005, 2006, 2019, 2032, 2040, 2041, 2042, 2043, 2051, 2052, 2053, 2060, 2064, 2065 })); // D27 WP2 batch B: + cattle farm; D27 WP2 batch A: + copper and tin mines; P2-3: + the seed plot (wild field seed); P2-1: + reed yard (wetland collector), coal mine, granite mine; QW-B: + gold mine, iron mine (the test name keeps the original six)
            foreach (int id in w.People)
            {
                var b = w.BrainOf(id);
                bool adult = w.AdultAtStart(id);
                foreach (var d in l1) Assert.That(Knowledge.KnowsDesign(b, d), Is.EqualTo(adult), "adults know the L1 designs, children none");
                Assert.That(Knowledge.KnowsDesign(b, 2001), Is.False, "no hall, hearth or other design");
            }
            Assert.That(w.Facts.CanBuild && w.Facts.CanCollect, "T3/T4 evaluable on this world");
            var off = new UnifiedWorld(new UnifiedConfig { Persons = 2 }, 7, Layout.Train, null);
            Assert.That(off.People.All(p => !Knowledge.KnowsDesign(off.BrainOf(p), 2005)), "slice 1 worlds know no design");
            Assert.That(off.Facts.CanBuild, Is.False);
        }

        [Test]
        public void S2_InputMap3_PerceptOnly_WithinBudget()
        {
            Assert.That(NetShape.UnifiedV3.In, Is.EqualTo(300));
            Assert.That(NetShape.UnifiedV3.MacPerDecision, Is.LessThanOrEqualTo(NetShape.MacBudget));
            Assert.That(BrainInput.InputsOf(BrainInput.MapV3), Is.EqualTo(300));
            var obs = new short[ObsSchema.Length];
            int ent = ObsSchema.OffsetOf("entities"), cells = ObsSchema.OffsetOf("cells"), des = ObsSchema.OffsetOf("know_designs");
            // a woodcutter's shelter to the right at 3; a log raw node (OBJ-024) ahead at 1, in reach; the cell ahead is forest, free; the body knows 2005
            obs[ent] = 2005; obs[ent + 1] = 2; obs[ent + 2] = 3; obs[ent + 3] = 3;
            int o = ent + ObsSchema.EntityFields;
            obs[o] = 1024; obs[o + 1] = 0; obs[o + 2] = 1; obs[o + 3] = 5 | 512;
            obs[cells] = 1000; obs[cells + 1] = 1 + 1; // Terrain.Forest + 1
            obs[des] = (short)(1 << 5);
            var x = new int[300];
            BrainInput.Fill(BrainInput.MapV3, obs, x, 300, 2000);
            int at = ObsSchema.Length + BrainInput.Derived;
            int Get(int k) => x[BrainInput.V3Slot(k, at)];
            Assert.That(new[] { Get(0), Get(1), Get(2), Get(3) }, Is.EqualTo(new[] { 1000, 667, 300, 0 }), "nearest collection shelter: present, right, distance 3, not in reach");
            Assert.That(Get(4), Is.EqualTo(0), "no site");
            Assert.That(new[] { Get(7), Get(8), Get(9), Get(10) }, Is.EqualTo(new[] { 1000, 0, 100, 1000 }), "nearest raw node: ahead, distance 1, in reach");
            Assert.That(Get(13), Is.EqualTo(1000), "the raw node's ware is collected by the perceived shelter's design");
            Assert.That(Get(12), Is.EqualTo(0), "a raw node on the cell ahead makes the cell unplaceable");
            var y = new int[300];
            BrainInput.Fill(BrainInput.MapV3, (short[])obs.Clone(), y, 300, 2000);
            Assert.That(y, Is.EqualTo(x), "a pure function of the observation");
            // map 3's first 298 inputs equal map 2's except the 12 reused (empty) positions
            var z = new int[298];
            BrainInput.Fill(BrainInput.MapV2, obs, z, 298, 2000);
            var reused = Enumerable.Range(0, 12).Select(k => BrainInput.V3Slot(k, at)).ToHashSet();
            for (int i = 0; i < 298; i++) if (!reused.Contains(i)) Assert.That(x[i], Is.EqualTo(z[i]), "input " + i);
        }

        [Test]
        public void S2_Teacher_BuildsAndCollects_Labelled()
        {
            var w = new UnifiedWorld(new UnifiedConfig { Persons = 12, Designs = true, Starts = 1 }, 40001, Layout.Train, null);
            var rec = new List<Sequence>();
            var ep = Rollout.Run(w, new SurvivalTeacher { PerceptOnly = true, Builds = true }, 40001, 8 * w.TicksPerDay, evaluation: false, record: rec);
            Assert.That(w.SitesCompleted, Is.GreaterThan(0)); Assert.That(w.RawDeposited, Is.GreaterThan(0));
            Assert.That(w.Facts.FirstShelterTick, Is.InRange(0, 5 * w.TicksPerDay)); Assert.That(w.Facts.FirstRawDepositTick, Is.GreaterThanOrEqualTo(0));
            Assert.That(rec.All(s => s.Origin == ControlOrigin.Teacher));
            Assert.That(ep.AdultsAliveAt(ep.Ticks), Is.GreaterThanOrEqualTo(11));
            Assert.That(() => Rollout.Run(new UnifiedWorld(new UnifiedConfig { Persons = 1, Designs = true }, 3, Layout.Train, null), new SurvivalTeacher { PerceptOnly = true, Builds = true }, 3, 10, evaluation: true),
                Throws.TypeOf<EvaluationInvalidException>(), "the teacher never acts in an evaluation");
        }

        /// <summary>
        /// Slice 2 V4 (D13): the needs a level-1 collection shelter physically relieves, measured in the real world under the V4 mask
        /// 0x437 (Hunger, Energy, Warmth, Pain, Thirst, Comfort). Two one-person worlds of the same seed; in one a completed
        /// woodcutter's shelter stands next to the person. A scripted fixture body (never a policy) takes the place with an empty-hand
        /// USE (the catalogue's occupy row), then waits or sleeps; the other body does the same with no shelter. Nothing here is
        /// learned behaviour; it shows the relief path and that the needs rise without it.
        /// </summary>
        [Test]
        public void S2V4_ShelterOccupancy_RelievesEnergyWarmthComfort()
        {
            const int mask = 0x437;
            var with = new UnifiedWorld(new UnifiedConfig { Persons = 1, Designs = true, NeedMask = mask }, 7, Layout.Train, null);
            var without = new UnifiedWorld(new UnifiedConfig { Persons = 1, Designs = true, NeedMask = mask }, 7, Layout.Train, null);
            // D26 (R123): soft-ground sleep comfort and natural cover relieve a body in the open too; this test measures the shelter
            // alone, so both arms run with the primitive reliefs off (D26PrimitiveReliefTests covers them)
            with.State.Tuning.Unification.D26 = God.Sim.Unified.D26Tuning.Off(); without.State.Tuning.Unification.D26 = God.Sim.Unified.D26Tuning.Off();
            var s = with.State; var g = s.Territory.Grid;
            var npc = s.Population.Find(with.People[0]);
            int at = -1;
            for (int d = 0; d < 6 && at < 0; d++) { int n = g.Neighbour(npc.Node, d); if (n >= 0) at = n; }
            Assert.That(at, Is.GreaterThanOrEqualTo(0));
            Buildings.Create(s, null, 2005, 1, at, 0, 0, null, s.Tick);
            s.Unification.Index.Reset();
            Assert.That(Resolver.Match(s.Unification.Book, God.Sim.Unified.TargetKind.Building, 2005, 0, 0, Ware.None, out _), Is.GreaterThanOrEqualTo(0));
            long ticks = with.TicksPerDay; // one day, ending with its night
            var a = Rollout.Run(with, new ShelterSitter(), 7, ticks, evaluation: false);
            var b = Rollout.Run(without, new ShelterSitter(), 7, ticks, evaluation: false);
            var ra = new BodyReading(); var rb = new BodyReading();
            with.ReadBody(with.People[0], ra); without.ReadBody(without.People[0], rb);
            int E = (int)NeedChannel.Energy, W = (int)NeedChannel.Warmth, C = (int)NeedChannel.Comfort;
            TestContext.WriteLine($"day 1 end, with shelter: energy {ra.Needs[E]} warmth {ra.Needs[W]} comfort {ra.Needs[C]} return {a.TotalReturn}; without: energy {rb.Needs[E]} warmth {rb.Needs[W]} comfort {rb.Needs[C]} return {b.TotalReturn}");
            Assert.That(with.State.Unification.Occupancy.Count, Is.EqualTo(1), "the body occupies the shelter's place");
            Assert.That(rb.Needs[C], Is.GreaterThan(100), "comfort rises without a shelter");
            Assert.That(rb.Needs[W], Is.GreaterThan(100), "the night chills a body in the open");
            Assert.That(ra.Needs[C], Is.LessThan(rb.Needs[C]), "the shelter relieves comfort");
            Assert.That(ra.Needs[W], Is.LessThan(rb.Needs[W]), "the shelter relieves warmth");
            Assert.That(ra.Needs[E], Is.LessThanOrEqualTo(rb.Needs[E]), "the shelter relieves energy");
            Assert.That(a.TotalReturn, Is.GreaterThan(b.TotalReturn), "the body's need-only return is better with the shelter");
        }

        /// <summary>Test fixture body (origin Fixture, never a policy): USE the perceived building in reach until occupying, then wait (sleep when tired).</summary>
        private sealed class ShelterSitter : IActor
        {
            private static readonly int OEnt = ObsSchema.OffsetOf("entities"), OOcc = ObsSchema.OffsetOf("occupying"), ONeeds = ObsSchema.OffsetOf("needs");
            public ControlOrigin Origin => ControlOrigin.Fixture;
            public void Begin(IWorld w, long seed) { }
            public ActionChoice Act(IWorld w, int personIndex, int person, short[] obs, in ActMask m)
            {
                if (obs[OOcc] == 0)
                    for (int e = 0; e < ObsSchema.Entities; e++)
                    {
                        int o = OEnt + e * ObsSchema.EntityFields;
                        if (obs[o] == 0) break;
                        if ((obs[o + 3] & 15) == 3 && obs[o + 2] <= 1) { var u = ActionChoice.Of(Prim.Use); u.Target = e; u.Source = Heads.SourceEmpty; u.Slot = 0; u.Design = Heads.DesignNone; return u; }
                    }
                if (obs[ONeeds + (int)NeedChannel.Energy] >= 700 && ActMask.Allows(m.Control, (int)Prim.Sleep)) return ActionChoice.Of(Prim.Sleep);
                return ActionChoice.Of(Prim.Wait);
            }
        }

        [Test]
        public void S2_FounderPolicyV3_LoadsThroughHeaderCheck_Interim()
        {
            var a = ArtifactLoader.LoadVerified(3);
            Assert.That(a.Status, Is.EqualTo(ArtifactLoader.StatusInterim), "frozen INTERIM before the held-out run; never TRAINED");
            Assert.That(a.WeightsSha256, Is.EqualTo("b98d3dbb3d70a9ca25f20e894e57683b0914fa9daa3825b81d90cc0b85f9e672"));
            Assert.That(a.InputMap, Is.EqualTo(BrainInput.MapV3));
            Assert.That(a.NetShape, Is.EqualTo("300,24,32,64,166"));
            Assert.That(a.ThresholdsHash, Does.StartWith("b4a5136240c7db9e"));
            Assert.That(ArtifactLoader.LoadVerified(2).Status, Is.EqualTo(ArtifactLoader.StatusInterim), "V2 unchanged");
            var w = new UnifiedWorld(new UnifiedConfig { Persons = 1, BrainKind = BrainKind.Trained, Artifact = 3, Designs = true }, 21, Layout.Train, null);
            var ep = Rollout.Run(w, new GameBrainActor(), 21, 600, evaluation: true);
            Assert.That(ep.Decisions, Is.GreaterThan(0));
            Assert.That(w.Runtime.Injected, Is.False, "the game's own brain decides");
        }
    }
}
