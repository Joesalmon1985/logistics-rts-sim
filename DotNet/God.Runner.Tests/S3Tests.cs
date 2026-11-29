using System.Collections.Generic;
using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Learning;
using God.Sim.Population;
using God.Sim.Unified;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;
using TargetKind = God.Sim.Unified.TargetKind;

namespace God.Runner.Tests
{
    /// <summary>S3 (D15.3, D16.8, R94, R96): infants, feeding, the led animal's step, stages that follow the longer life, and the save/load of heuristic minds.</summary>
    [Parallelizable(ParallelScope.None)]
    public class S3Tests
    {
        /// <summary>Makes the person an infant (born now) for the fixture.</summary>
        static void Newborn(PrimitiveFixture f, Npc n)
        {
            n.Stage = LifeStage.Child;
            n.BornTick = f.S.Tick; n.BioAgeOffset = 0;
        }

        [Test]
        public void Infant_IsHelpless_WaitsSleepsOrCries_Only()
        {
            var f = Make(61, 2);
            var b = f.Person(1);
            Assert.IsNotNull(b.Life, "households give the person a life");
            Newborn(f, b);
            Assert.IsTrue(UnifiedLife.Helpless(f.S, b));
            Assert.AreEqual(MotorStatus.Blocked, f.Submit(f.C(Prim.StepForward, b, default)));
            Assert.AreEqual(MotorStatus.Blocked, f.Submit(f.C(Prim.TurnLeft, b, default)));
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(f.C(Prim.Wait, b, default)));
        }

        [Test]
        public void Feed_FoodUsedOnAnInfant_FeedsIt_AndTheFeederHoldsIt()
        {
            var f = Make(61, 2);
            var a = f.Person(0); var b = f.Person(1);
            int v = a.Node;
            int w = At(f, v, 1);
            f.Place(b, w);
            Newborn(f, b);
            b.Drives[Drive.Hunger] = 600000;
            int lot = Give(f, a, Ware.Roots, 1);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Npc, b.Id), lot));
            Assert.Less(b.DriveOf(Drive.Hunger), 600, "the infant ate");
            Assert.AreEqual(a.Id, f.S.Unification.PersonOf(b.Id).CarriedBy, "the feeder holds it");
            f.Place(a, At(f, v, 3, w));
            f.Step(2);
            Assert.AreEqual(a.Node, b.Node, "a held infant moves with its holder");
        }

        [Test]
        public void R96_LedAnimal_StepTakesLonger()
        {
            var f = Make(61, 2);
            var a = f.Person(0);
            int normal = StepTicks(f, a);
            Give(f, a, Ware.Sheep, 1);
            Assert.IsTrue(UnifiedGoods.Led(Ware.Sheep));
            Assert.AreEqual(normal * f.S.Tuning.Unification.UN5.DragStepPermille / 1000, StepTicks(f, a));
        }

        static int StepTicks(PrimitiveFixture f, Npc a)
        {
            for (int turn = 0; turn < 6; turn++)
            {
                int from = a.Node;
                if (f.Submit(f.C(Prim.StepForward, a, default)) == MotorStatus.Accepted)
                {
                    int n = 0;
                    while (a.Node == from && n < 200) { f.Step(); n++; }
                    return n;
                }
                f.Submit(f.C(Prim.TurnRight, a, default)); Run(f, a, false);
            }
            Assert.Fail("no step possible"); return -1;
        }

        [Test]
        public void R94_ElderStageAndFertileEnd_FollowTheLongerLife()
        {
            var t = new SimTuning(); t.Unification.Enabled = 1;
            var sim = GodSim.Create(new GameSetup(11, GameSetup.NoHuman, 2) { Population = true, StartNpcsPerFaction = 3 }, t);
            var s = sim.State;
            Assert.AreEqual(LifeStage.Adult, UnifiedLife.StageOf(s, 3000), "legacy elder age is still adult");
            Assert.AreEqual(LifeStage.Elder, UnifiedLife.StageOf(s, 6000));
            Assert.AreEqual(LifeStage.Elder, SimCalendar.StageOf(3000), "legacy unchanged");
            Assert.Greater(UnifiedLife.FertileEnd(s, s.Tuning.Households.Life, 500), God.Sim.Population.Households.Reproduction.FertileEnd(s.Tuning.Households.Life, 500));
        }

        // ---------------------------------------------------------------- D16.8: save, load, continue

        static GodSim HeuristicWorld(ulong seed)
        {
            var t = new SimTuning();
            t.Unification.Enabled = 1; t.Unification.Needs.ActiveMask = 0x437; t.Unification.Brain.Kind = BrainKind.Heuristic;
            var sim = GodSim.Create(new GameSetup(seed, GameSetup.NoHuman, 2) { Population = true, StartNpcsPerFaction = 12, Victory = VictorySpec.SandboxOnly() }, t);
            var s = sim.State;
            foreach (var n in s.Population.Npcs)
            {
                if (!Bodies.IsLivingPerson(n) || n.Stage != LifeStage.Adult) continue;
                var b = s.Unification.PersonOf(n.Id)?.Brain;
                if (b == null) continue;
                foreach (var d in God.Sim.Unified.Catalogue.Buildings)
                    if (d.Levels.Count > 0 && (d.Levels[0].CollectWare != Ware.None || God.Train.Env.UnifiedWorld.HasPlaceRow(d))) Knowledge.Learn(b, KnowledgeKind.Design, CatId.Row(d.CatId));
                UnifiedLife.KnowAllRecipes(b);
            }
            return sim;
        }

        [Test]
        public void D16_8_HeuristicMinds_SaveLoad_ContinuationHashesEqual()
        {
            var a = HeuristicWorld(900101);
            a.Step(1800);
            Assert.Greater(a.State.Unification.HMinds.Count, 0, "the heuristic minds are game state");
            var json = SaveFile.From(a).ToJson();
            var b = SimBuilder.FromSave(SaveFile.FromJson(json)).Sim;
            Assert.AreEqual(a.State.Unification.HMinds.Count, b.State.Unification.HMinds.Count);
            Assert.AreEqual(a.StateHash(), b.StateHash(), "loaded state (minds included) hashes as saved");
            var m0 = a.State.Unification.HMinds[0]; var m1 = b.State.Unification.HMinds[0];
            Assert.AreEqual(m0.Memory.Count, m1.Memory.Count); Assert.AreEqual(m0.P.Nurturing, m1.P.Nurturing); Assert.AreEqual(m0.Goal, m1.Goal);
            var hashesA = new List<ulong>(); var hashesB = new List<ulong>();
            for (int k = 0; k < 6; k++) { a.Step(300); b.Step(300); hashesA.Add(a.StateHash()); hashesB.Add(b.StateHash()); }
            Assert.AreEqual(hashesA, hashesB, "the continuation after load equals the uninterrupted run");
        }

        [Test]
        public void D16_8_MindHash_ChangesWithTheMind()
        {
            var a = HeuristicWorld(900102);
            a.Step(600);
            ulong h0 = a.StateHash();
            a.State.Unification.HMinds[0].P.Nurturing ^= 1;
            Assert.AreNotEqual(h0, a.StateHash(), "a mind is hashed with the world");
        }
    }
}
