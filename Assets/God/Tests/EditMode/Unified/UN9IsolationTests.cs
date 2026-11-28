using System;
using System.Linq;
using God.Sim.Divinity;
using God.Sim.Population;
using God.Sim.Population.Households;
using God.Sim.Unified;
using NUnit.Framework;

namespace God.Sim.Tests
{
    /// <summary>
    /// UN9 (UN9 spec 13): legacy isolation of the unified game, in the sim. Both host recipes attach no faction AI (T1, T5 sim half);
    /// a unified tuning refuses a Stage 3 setup and a save of the other mode (T12, R79); bed rights are never granted (audit 1.1);
    /// death leaves goods where they lie with no estate (T3, EP-05); legacy owner fields refuse nothing physical (T4, EP-01); divine
    /// commands, miracles, possession and avatars run in a unified game with no faction AI (T6, mechanical); the compulsion driver
    /// plans primitives only (T6, driver half). OWNER: UN9.
    /// </summary>
    public class UN9IsolationTests
    {
        private static GodSim Unified6(ulong seed, Action<SimTuning> tune = null)
        {
            var t = UnifiedHost.Tuning(DivinityMode.Unlimited);
            tune?.Invoke(t);
            return UnifiedHost.BuildAsPlayer(UnifiedHost.Setup(seed), t).Sim;
        }

        private static Npc Someone(GodState s, int skip = 0) => s.Population.Npcs.Where(Bodies.IsLivingPerson).Skip(skip).First();

        private static void Free(GodState s, Npc n)
        {
            for (int i = 0; i < n.Carry.Length; i++)
                if (!n.Carry[i].Empty) Assert.IsTrue(Goods.Move(s, null, Holder.Carry(n.Id), n.Carry[i].Id, n.Carry[i].Count, Holder.Ground(n.Node), MoveReason.Drop, n.Id).Ok);
        }

        // ---------------------------------------------------------------- T1 / T5: no faction AI from either host recipe

        [Test]
        public void UN9_BothHostRecipes_AttachNoFactionAi_NoLegacySystem()
        {
            var player = UnifiedHost.BuildAsPlayer(UnifiedHost.Setup(1), UnifiedHost.Tuning());
            Assert.IsNull(player.Director, "the player's StartAi path (AiHost -> SimBuilder.AttachAi) attaches nothing");
            Assert.IsNotNull(player.Gods, "the god director is kept");
            CollectionAssert.IsEmpty(LegacyIsolation.LegacySystemsIn(player.Sim));
            var runner = SimBuilder.Create(UnifiedHost.Setup(1), UnifiedHost.Tuning(), true, Policy.PolicyAssignment.Stage3Default());
            Assert.IsNull(runner.Director, "the runner's AttachPolicies seats no faction policy (the seat is none)");
            Assert.IsNotNull(runner.Gods);
            CollectionAssert.IsEmpty(LegacyIsolation.LegacySystemsIn(runner.Sim));
            Assert.IsNull(SimBuilder.AttachAi(runner.Sim), "an explicit AttachAi on a unified game attaches nothing");
            Assert.AreEqual(player.Sim.StateHash(), runner.Sim.StateHash(), "both recipes build the same game");
            player.Sim.Step(600); runner.Sim.Step(600);
            Assert.AreEqual(player.Sim.StateHash(), runner.Sim.StateHash(), "and play it the same");
            var s = player.Sim.State;
            Assert.IsNull(s.Civ); Assert.IsNull(s.Organisations);
            Assert.AreEqual(0, SimBuilder.PopulationOf(player.Sim).Thinks, "the legacy think (candidates, instincts) never ran");
            // the legacy game still gets its faction AI (sanity: the gate is unified-only)
            var legacy = SimBuilder.Create(new GameSetup(1, GameSetup.NoHuman));
            Assert.IsNotNull(legacy.Director);
            CollectionAssert.IsNotEmpty(LegacyIsolation.LegacySystemsIn(legacy.Sim));
        }

        [Test]
        public void UN9_TitleEventCodes_NameTheTitleEvents()
        {
            var names = LegacyIsolation.TitleEventCodes.Select(c => EventCatalog.All.Single(e => e.Code == c).Type.Name).OrderBy(x => x, StringComparer.Ordinal);
            CollectionAssert.AreEqual(new[] { "EstateTransfer", "HutRightGranted", "OwnershipChanged", "TheftCommitted", "UseRightGranted" }, names);
        }

        // ---------------------------------------------------------------- T12 / R79: setups and saves of the other mode are refused

        [Test]
        public void UN9_Unified_RefusesStage3Setups_AndSavesOfTheOtherMode()
        {
            var t = UnifiedHost.Tuning();
            var human = UnifiedHost.Setup(1); human.Human = 0; human.Control = PlayerControl.Stage3Faction; human.HumanGod = 0;
            StringAssert.Contains("human faction", Assert.Throws<ArgumentException>(() => SimBuilder.Create(human, t)).Message);
            var vp = UnifiedHost.Setup(1); vp.Victory = VictorySpec.Stage3Default();
            StringAssert.Contains("sandbox", Assert.Throws<ArgumentException>(() => SimBuilder.Create(vp, t)).Message);
            Assert.IsNull(UnifiedHost.Refusal(UnifiedHost.Setup(1)));
            Assert.DoesNotThrow(() => UnifiedHost.CheckSetup(vp, new SimTuning()), "a legacy tuning takes any Stage 3 setup");

            var unified = Unified6(2);
            unified.Step(300);
            var save = SaveFile.FromJson(SaveFile.From(unified).ToJson());
            StringAssert.Contains("unified", Assert.Throws<SaveException>(() => SimBuilder.FromSave(save, false, null, expectUnified: false)).Message);
            var again = SimBuilder.FromSave(save, true, null, expectUnified: true);
            Assert.IsNull(again.Director, "a loaded unified game gets no faction AI either");
            Assert.AreEqual(unified.StateHash(), again.Sim.StateHash());
            var legacySave = SaveFile.FromJson(SaveFile.From(SimBuilder.Create(new GameSetup(3, GameSetup.NoHuman), null, false).Sim).ToJson());
            StringAssert.Contains("cannot be loaded as a unified game", Assert.Throws<SaveException>(() => SimBuilder.FromSave(legacySave, false, null, expectUnified: true)).Message);
        }

        [Test]
        public void UN9_SaveLoadParity_Unified()
        {
            var a = Unified6(4);
            a.Step(1500);
            var b = SimBuilder.FromSave(SaveFile.FromJson(SaveFile.From(a).ToJson()), true, null, expectUnified: true).Sim;
            Assert.AreEqual(a.StateHash(), b.StateHash());
            a.Step(1500); b.Step(1500);
            Assert.AreEqual(a.StateHash(), b.StateHash(), "U-P6 (stub): load and continue equals the uninterrupted run (compulsion and possessed streams wait for UN2's motor)");
        }

        // ---------------------------------------------------------------- audit 1.1: no bed rights

        [Test]
        public void UN9_NoHutRights_InUnifiedGame_LegacyUnchanged()
        {
            Action<SimTuning> huts = t => { Assert.IsTrue(t.TrySet("Households.Founders.StartHuts", 1, out var e), e); };
            var u = UN0FoundationTests.Game(5, true, tune: huts, npcs: 8);
            var l = UN0FoundationTests.Game(5, false, tune: huts, npcs: 8);
            Assert.Greater(l.State.Population.Huts.Count, 0, "the fixture deals founder huts");
            Assert.Greater(l.State.Population.Huts.Sum(h => h.Rights.Count(r => r != 0)), 0, "legacy: founders hold bed rights");
            Assert.Greater(u.State.Population.Huts.Count, 0);
            u.Step(2400);
            foreach (var h in u.State.Population.Huts)
            {
                Assert.IsTrue(h.Rights.All(r => r == 0), "unified: no bed right in hut " + h.Id);
                Assert.IsTrue(h.Lodgers == null || h.Lodgers.Count == 0);
            }
            Assert.IsTrue(u.State.Population.Npcs.All(n => n.HomeHut == 0), "no home by right");
            var hut = PopulationModule.AddHut(u.State, Faction.F0, u.State.Population.Huts[0].Node, true, Someone(u.State).Id);
            Assert.IsTrue(hut.Rights.All(r => r == 0), "AddHut records no right holder in a unified game");
        }

        // ---------------------------------------------------------------- T3 (EP-05): death conserves goods

        [Test]
        public void UN9_Death_Conserves_Goods()
        {
            var sim = Unified6(6);
            var s = sim.State;
            var dead = Someone(s); var other = Someone(s, 1);
            var probe = new EventProbe(sim);
            var carried = dead.Carry.Where(c => !c.Empty).Select(c => (c.Ware, c.Count)).ToList();
            Assert.IsNotEmpty(carried, "a founder carries its pack");
            int node = dead.Node;
            int groundBefore = s.Population.Lots.Where(g => g.Node == node).Sum(g => g.Lot.Count);
            int binsBefore = s.Population.Bins.Count;
            PopulationModule.Kill(s, new EventBuffer(), dead, DeathCause.Violence);
            Assert.IsFalse(dead.Alive);
            Assert.IsTrue(dead.Carry.All(c => c.Empty), "a dead person holds nothing");
            Assert.AreEqual(groundBefore + carried.Sum(c => c.Count), s.Population.Lots.Where(g => g.Node == node).Sum(g => g.Lot.Count), "the carry lies where the body fell");
            Assert.AreEqual(binsBefore, s.Population.Bins.Count, "no estate bin");
            Assert.IsFalse(s.Population.Bins.Any(b => b.Kind == BinKind.Estate));
            Assert.IsTrue(s.Population.Lots.Where(g => g.Node == node).All(g => g.Lot.Owner.Kind == OwnerKind.None), "no heir, no title");
            CollectionAssert.IsEmpty(SimInvariants.Check(s), "U-C1..U-C6 hold");
            // anyone physically able takes it (the TAKE primitive goes through the same Goods move; UN2's motor adds the control)
            Free(s, other);
            other.Node = node;
            var lot = s.Population.Lots.First(g => g.Node == node).Lot;
            var r = Goods.Move(s, null, Holder.Ground(node), lot.Id, 1, Holder.Carry(other.Id), MoveReason.PickUp, other.Id);
            Assert.IsTrue(r.Ok, r.Status.ToString());
            probe.Step(1200);
            Assert.IsEmpty(probe.Events.Where(LegacyIsolation.IsTitleEvent).ToList(), "no estate, transfer or title event");
            CollectionAssert.IsEmpty(SimInvariants.Check(s));
        }

        // ---------------------------------------------------------------- T4 (EP-01): legacy fields refuse nothing

        [Test]
        public void UN9_Legacy_Fields_Neutral()
        {
            var sim = Unified6(7);
            var s = sim.State;
            var taker = Someone(s);
            Free(s, taker);
            int bin = Goods.NewBin(s, BinKind.HouseholdStore, Owner.Household(99), taker.Node, 0);
            Goods.Produce(s, null, Holder.Bin(bin), Ware.Roots, 3, -1, 0, Owner.None, ProduceReason.Placed, 0, 0);
            // a fixture writes the legacy fields directly: another household's store, a lot "owned" by someone else
            var b = Goods.BinById(s.Population, bin);
            b.Owner = Owner.Household(99);
            var l = b.Lots[0]; l.Owner = Owner.Npc(Someone(s, 1).Id); b.Lots[0] = l;
            var r = Goods.Move(s, null, Holder.Bin(bin), l.Id, 2, Holder.Carry(taker.Id), MoveReason.Withdraw, taker.Id);
            Assert.IsTrue(r.Ok, "an accessible store is taken from by any physically able person: " + r.Status);
            Assert.AreEqual(OwnerKind.None, taker.Carry.First(c => !c.Empty).Owner.Kind, "no title follows the goods");
            // physics still refuses: reach, capacity
            var far = Someone(s, 2);
            Free(s, far);
            far.Node = s.Population.Npcs.Where(Bodies.IsLivingPerson).Select(n => n.Node).First(n => s.Territory.Grid.Distance(n, b.Node) > 3);
            Assert.AreEqual(MoveStatus.OutOfReach, Goods.Move(s, null, Holder.Bin(bin), l.Id, 1, Holder.Carry(far.Id), MoveReason.Withdraw, far.Id).Status);
            Goods.Produce(s, null, Holder.Bin(bin), Ware.Log, 20, -1, 0, Owner.None, ProduceReason.Placed, 0, 0);
            int logs = Goods.BinById(s.Population, bin).Lots.First(x => x.Ware == Ware.Log).Id;
            Assert.AreEqual(MoveStatus.NoRoom, Goods.Move(s, null, Holder.Bin(bin), logs, 20, Holder.Carry(taker.Id), MoveReason.Withdraw, taker.Id).Status, "carry weight");
        }

        // ---------------------------------------------------------------- T6 (mechanical): divinity in a unified game

        [Test]
        public void UN9_Divinity_Runs_InUnifiedGame_WithoutFactionAi()
        {
            var sim = Unified6(8);
            var s = sim.State;
            var n = Someone(s);
            Free(s, n);
            var probe = new DivineProbe(sim);
            Assert.IsTrue(sim.Submit(new CastMiracle { God = 1, Kind = MiracleKind.CreateResource, Target = new DivineTarget(DivineTargetKind.Npc, n.Id), Magnitude = Miracles.PackCreate(Ware.Roots, 2) }).Ok);
            var sug = sim.Submit(new IssueSuggestion { God = 1, Act = DivineAct.MoveTo, Target = new DivineTarget(DivineTargetKind.Npc, n.Id, n.Node), Scope = DivineScope.Individual });
            Assert.IsTrue(sug.Ok, sug.ToString());
            var cmd = sim.Submit(new IssueCommand { God = 1, Act = DivineAct.Sleep, Target = new DivineTarget(DivineTargetKind.Npc, Someone(s, 1).Id), Scope = DivineScope.Individual });
            Assert.IsTrue(cmd.Ok, cmd.ToString());
            // avatars: ManifestAvatar has no handler in this code base (D5 not landed), so the avatar half of T6 waits for D5
            probe.Step(5);
            Assert.AreEqual(2, PopulationModule.CountOf(n, Ware.Roots), "the miracle made the goods");
            Assert.AreEqual(OwnerKind.None, n.Carry.First(c => !c.Empty).Owner.Kind, "goods without title");
            Assert.IsEmpty(probe.Of<OwnershipChanged>());
            var p = Someone(s, 2);
            var pos = sim.Submit(new BeginPossession { God = 1, Npc = p.Id });
            Assert.IsTrue(pos.Ok, "possession: " + pos);
            probe.Step(2);
            Assert.AreEqual(ControlKind.Possessed, Control.EntryOf(s, p.Id).Kind);
            var prim = new PrimitiveControl { Control = Prim.Wait, Actor = p.Id };
            var r = sim.Submit(new DivineControlInput { God = 1, Body = p.Id, Kind = ControlInputKind.Primitive, Primitive = prim });
            Assert.IsFalse(r.Ok, "a primitive possession input reaches the unified motor seam (Disabled until UN2's motor)");
            var legacyInput = sim.Submit(new DivineControlInput { God = 1, Body = p.Id, Kind = ControlInputKind.MoveTo, Node = p.Node });
            Assert.IsFalse(legacyInput.Ok, "the legacy movement inputs are refused in a unified game (UN0 seam)");
            CollectionAssert.IsEmpty(LegacyIsolation.LegacySystemsIn(sim));
            CollectionAssert.IsEmpty(SimInvariants.Check(s));
        }

        // ---------------------------------------------------------------- T6 (driver half): CompulsionDriver plans primitives

        [Test]
        public void UN9_CompulsionDriver_PlansPrimitives_Locally()
        {
            var sim = Unified6(9, t => t.Unification.UN9.Driver = 0); // the motor is UN2's: this test plans, it does not submit
            var s = sim.State; var g = s.Territory.Grid;
            var n = Someone(s);
            var u = s.Unification.PersonOf(n.Id);
            int goal = s.Population.Npcs.Where(Bodies.IsLivingPerson).Select(x => x.Node).First(x => g.Distance(x, n.Node) >= 4);
            int before = g.Distance(n.Node, goal);
            var target = new DivineTarget(DivineTargetKind.Npc, n.Id, goal);
            // turn until facing a gaining neighbour, then step forward onto it
            int turns = 0;
            PrimitiveControl c;
            while ((c = CompulsionDriver.Plan(s, n, DivineAct.MoveTo, target)).Control != Prim.StepForward)
            {
                Assert.IsTrue(c.Control == Prim.TurnLeft || c.Control == Prim.TurnRight, c.Control.ToString());
                u.Facing = (byte)((u.Facing + (c.Control == Prim.TurnRight ? 1 : 5)) % 6);
                Assert.Less(++turns, 4, "at most three turns");
            }
            Assert.AreEqual(God.Sim.Unified.TargetKind.Node, c.Target.Kind);
            Assert.AreEqual(g.Neighbour(n.Node, u.Facing), c.Target.Id, "forward is the facing neighbour");
            Assert.Less(g.Distance(c.Target.Id, goal), before, "the step gains");
            Assert.AreEqual(n.Id, c.Actor);
            // a refused step is not tried again from the same place
            u.LastResult = MotorStatus.Blocked;
            Assert.AreNotEqual(Prim.StepForward, CompulsionDriver.Plan(s, n, DivineAct.MoveTo, target).Control);
            u.LastResult = MotorStatus.Accepted;
            // arrived: wait; retreat: a step that loses ground; sleep; drop; anything else waits (no scripted economic act)
            Assert.AreEqual(Prim.Wait, CompulsionDriver.Plan(s, n, DivineAct.MoveTo, new DivineTarget(DivineTargetKind.Npc, n.Id, n.Node)).Control);
            var away = CompulsionDriver.Plan(s, n, DivineAct.Retreat, target);
            Assert.IsTrue(away.Control == Prim.StepForward ? g.Distance(away.Target.Id, goal) > before : away.Control == Prim.TurnLeft || away.Control == Prim.TurnRight || away.Control == Prim.Wait);
            Assert.AreEqual(Prim.Sleep, CompulsionDriver.Plan(s, n, DivineAct.Sleep, target).Control);
            var drop = CompulsionDriver.Plan(s, n, DivineAct.Drop, target);
            Assert.AreEqual(Prim.Drop, drop.Control);
            Assert.AreEqual(n.Carry.First(x => !x.Empty).Id, drop.SourceLot);
            foreach (var act in new[] { DivineAct.Gather, DivineAct.Take, DivineAct.Give, DivineAct.Work, DivineAct.Construct, DivineAct.Trade, DivineAct.Attack })
                Assert.AreEqual(Prim.Wait, CompulsionDriver.Plan(s, n, act, target).Control, act.ToString());
            // a compulsion is accepted in a unified game and the driver owns that body's decision (UN6 skips it)
            Assert.IsTrue(sim.Submit(new IssueCompulsion { God = 1, Act = DivineAct.MoveTo, Target = target, ExpireTicks = 600 }).Ok);
            sim.Step(1);
            Assert.IsTrue(CompulsionDriver.Drives(s, n));
            Assert.IsFalse(CompulsionDriver.Drives(s, Someone(s, 1)));
            sim.Step(20); // Driver = 0: the compelled body stands; no legacy act runs for it
            Assert.AreEqual(0, SimBuilder.PopulationOf(sim).Thinks);
        }
    }
}
