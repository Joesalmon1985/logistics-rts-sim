using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using God.Recording;
using God.Runner.Tests.Support;
using God.Runner.Warehouse;
using God.Sim;
using God.Sim.Learning;
using God.Sim.Population;
using God.Sim.Unified;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;
using TargetKind = God.Sim.Unified.TargetKind;
using UBuilding = God.Sim.Unified.Building;

namespace God.Runner.Tests
{
    /// <summary>
    /// A busy scripted scene of every UN3b mechanism at once (collection with an open reservation, a deposit, hearth fuel, a bed
    /// installed and slept in, workstation input and a long recipe). Fixture mechanics only.
    /// </summary>
    internal static class UN3bScenes
    {
        public sealed class Ids { public int Hall, Carpenter, Shelter, Raw, Bed, Bedding, LogsD, LogB; }

        public static PrimitiveFixture Busy(out List<Npc> people, out List<ScriptedControl> stream) => Busy(out people, out stream, out _);

        public static PrimitiveFixture Busy(out List<Npc> people, out List<ScriptedControl> stream, out Ids ids, ulong seed = 41)
        {
            var f = Make(seed, 2, carry: 30);
            people = f.People();
            var a = people[0]; var b = people[1]; var c = people[2]; var d = people[3];
            var l = Lay(f, Ware.Log, 8);
            var sh = Build(f, 2005, l.Shelter);
            int hn = At(f, l.Raw.Node, 4, l.A, l.B);
            var hall = Build(f, 2001, hn);
            int cn = At(f, hn, 3, l.Raw.Node, l.A, l.B, l.Shelter);
            if (f.Grid.Distance(cn, l.Raw.Node) < 3) cn = At(f, l.Raw.Node, 5, hn);
            var carp = Build(f, 2055, cn);
            f.Place(a, l.A);
            int nb = At(f, hn, 1);
            f.Place(b, nb); f.Place(c, At(f, hn, 1, nb)); f.Place(d, At(f, cn, 1));
            ids = new Ids { Hall = hall.Id, Carpenter = carp.Id, Shelter = sh.Id, Raw = l.Raw.Id };
            ids.LogB = Give(f, b, Ware.Log, 1);
            ids.Bed = Give(f, c, Ware.Bed, 1);          // declared endowment
            ids.LogsD = Give(f, d, Ware.Log, 3);        // declared endowment
            ids.Bedding = Give(f, d, Ware.Bedding, 1);  // declared endowment
            c.Drives[Drive.Fatigue] = 700000; // the sleeper is tired (stays asleep through the save point)
            int collected = f.S.Population.NextLotId; // the first collection makes the next lot (nothing else produces one before it)
            f.U.Index.Reset();
            PrimitiveControl U(Npc n, TargetRef t, int src = 0, byte slot = 0, ushort design = 0) => new PrimitiveControl { Control = Prim.Use, Actor = n.Id, Target = t, SourceLot = src, Slot = slot, Design = design };
            stream = new List<ScriptedControl>
            {
                new ScriptedControl(0, U(a, T(TargetKind.RawNode, l.Raw.Id))),
                new ScriptedControl(0, U(b, T(TargetKind.Building, hall.Id), ids.LogB, 3)),
                new ScriptedControl(0, U(c, T(TargetKind.Building, hall.Id), ids.Bed, 2)),
                new ScriptedControl(0, U(d, T(TargetKind.Building, carp.Id), ids.LogsD, 1)),
                new ScriptedControl(15, U(d, T(TargetKind.Building, carp.Id), ids.Bedding, 1)),
                new ScriptedControl(15, U(c, T(TargetKind.Fixture, ids.Bed), 0, 1)),
                new ScriptedControl(30, U(d, T(TargetKind.Building, carp.Id), 0, 3, 1092)),
                new ScriptedControl(70, U(a, T(TargetKind.Building, sh.Id), collected, 1)),
                new ScriptedControl(90, U(a, T(TargetKind.RawNode, l.Raw.Id))),
                new ScriptedControl(125, new PrimitiveControl { Control = Prim.Sleep, Actor = c.Id }),
            };
            return f;
        }

        public static void Play(PrimitiveFixture f, List<ScriptedControl> stream, ControlOrigin origin, long until) => f.Play(stream, origin, until);
    }

    /// <summary>
    /// UN3b-b (spec 13, T7-T14, T17, T18): occupancy, furnishings, recipes, hearth, latrine, well, need relief, the ECON-1 mechanical
    /// chain, save/load, events, origin neutrality and scale. Primitive streams through <see cref="Motor.Submit"/> (origin Fixture,
    /// labelled scripted mechanics, never autonomous behaviour).
    /// </summary>
    [Parallelizable(ParallelScope.None)]
    public class UN3bFurnishingTests
    {
        static TargetRef B(UBuilding b) => T(TargetKind.Building, b.Id);
        static TargetRef Fix(int lot) => T(TargetKind.Fixture, lot);
        static void SetNeed(PrimitiveFixture f, Npc n, NeedChannel ch, int v) => f.Rec(n).Needs[(int)ch - NeedChannels.FirstExtension] = (short)v;
        static int Need(PrimitiveFixture f, Npc n, NeedChannel ch) => f.Rec(n).NeedOf(ch);

        /// <summary>A hall at an inland node with <paramref name="perFaction"/> x 2 persons on its neighbours.</summary>
        static PrimitiveFixture HallWorld(out UBuilding hall, int perFaction = 2, int carry = 30, ulong seed = 51)
        {
            var f = Make(seed, perFaction, carry);
            int v = -1;
            for (int x = 0; x < f.Grid.Count && v < 0; x++) if (Interior(f, x, 3) && Motor.Passable(f.S, x)) v = x;
            hall = Build(f, 2001, v);
            var ps = f.People();
            for (int i = 0; i < ps.Count; i++) f.Place(ps[i], f.Grid.Neighbour(v, i % 6));
            return f;
        }

        // ---------------------------------------------------------------- T7

        [Test]
        public void Occupy_FirstComeFirstServed()
        {
            var f = HallWorld(out var hall, 7);
            var ps = f.People();
            Assert.AreEqual(14, ps.Count);
            Assert.AreEqual(12, Occupancy.TotalSpots(f.S, hall), "12 basic spots, no fixtures yet");
            for (int i = 0; i < 13; i++) Assert.AreEqual(MotorStatus.Accepted, f.Submit(f.C(Prim.Use, ps[i], B(hall), 0, 1)), "validated while spots are free");
            Run(f, ps[12], false);
            Assert.AreEqual(12, hall.Occupants.Count, "the 12-person hall fits 12");
            Assert.AreEqual(MotorStatus.Occupied, f.Rec(ps[12]).LastResult, "the 13th completes last (ascending order) and finds no spot");
            Assert.AreEqual(MotorStatus.Occupied, f.Submit(f.C(Prim.Use, ps[12], B(hall), 0, 1)), "the 13th is refused while full");
            Assert.IsEmpty(Bad(f));
            // a mat installed by anyone adds a place: the 13th lies on it
            int mat = Give(f, ps[13], Ware.SleepingMat, 1);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, ps[13], B(hall), mat, 2));
            Assert.AreEqual(13, Occupancy.TotalSpots(f.S, hall));
            Assert.AreEqual(MotorStatus.Accepted, Use(f, ps[12], Fix(mat), 0, 1));
            Assert.AreEqual(13, hall.Occupants.Count);
            // leaving: a step frees the spot; a dead occupant is removed by the physical rule
            var first = ps[0];
            int away = -1; for (int dir = 0; dir < 6; dir++) { int n = f.Grid.Neighbour(first.Node, dir); if (n >= 0 && Motor.Passable(f.S, n) && f.Grid.Distance(n, hall.Node) == 2) { away = dir; break; } }
            Assert.GreaterOrEqual(away, 0);
            while (f.Rec(first).Facing != away) { f.Submit(f.C(Prim.TurnRight, first)); Run(f, first, false); }
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(f.C(Prim.StepForward, first)));
            f.Step();
            Assert.IsFalse(hall.Occupants.Contains(first.Id), "the occupant leaves on its next step");
            Assert.AreEqual(0, f.Rec(first).Occupying);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, ps[13], B(hall), 0, 1), "the freed spot is taken by the next comer");
            var dead = ps[1];
            PopulationModule.Kill(f.S, new EventBuffer(), dead, DeathCause.Violence); f.Step();
            Assert.IsFalse(dead.Alive);
            Assert.IsFalse(hall.Occupants.Contains(dead.Id), "a dead occupant is removed");
            Assert.AreEqual(12, Occupancy.Taken(f.U, hall.Id, 0, out int freeSpot, 12) + 1, "one basic spot free");
            Assert.GreaterOrEqual(freeSpot, 0);
            // a shelter has its data-defined place count (R90.5: 4 for L1 shelters); its founder field is provenance only
            var sh = Build(f, 2005, At(f, hall.Node, 3));
            int spots = Occupancy.TotalSpots(f.S, sh);
            Assert.Less(spots, 10, "the shelter is smaller than the remaining people");
            sh.Founder = ps[2 + spots + 1].Id;
            foreach (var n in ps.Skip(2).Take(spots + 1)) f.Place(n, At(f, sh.Node, 1));
            var r = ps.Skip(2).Take(spots + 1).Select(n => f.Submit(f.C(Prim.Use, n, B(sh), 0, 1))).ToList();
            Run(f, ps[2 + spots], false);
            Assert.AreEqual(spots, sh.Occupants.Count);
            Assert.AreEqual(MotorStatus.Occupied, f.Rec(ps[2 + spots]).LastResult, "no builder privilege: the founder's mark changes nothing");
            Assert.IsEmpty(Bad(f));
            TestContext.WriteLine($"T7: 13 asked, 12 basic spots taken (ascending actor order), 13th Occupied; a mat added a 13th place; a step and a death freed spots; shelter {spots} of {spots + 1}");
        }

        // ---------------------------------------------------------------- T8

        [Test]
        public void Install_Uninstall()
        {
            var f = HallWorld(out var hall);
            var a = f.Person(0); var b = f.Person(1);
            var sh = Build(f, 2005, At(f, hall.Node, 2, a.Node, b.Node), 2);
            Walk(f, a, sh.Node); Walk(f, b, sh.Node);
            Assert.AreEqual(2, Fixtures.Slots(f.S, sh), "level 2 shelter: 2 fixture slots (0/2/4)");
            int stool = Give(f, a, Ware.Stool, 1), bed = Give(f, b, Ware.Bed, 1);
            Assert.IsTrue(UnifiedGoods.OriginOf(f.S, bed, out var before));
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, B(sh), stool, 2));
            Assert.AreEqual(MotorStatus.Accepted, Use(f, b, B(sh), bed, 2), "any person installs");
            int mat = Give(f, a, Ware.SleepingMat, 1);
            Assert.AreEqual(MotorStatus.Full, f.Submit(f.C(Prim.Use, a, B(sh), mat, 2)), "slots full");
            int log = Give(f, b, Ware.Stone, 1);
            Assert.AreEqual(MotorStatus.NoInteraction, f.Submit(f.C(Prim.Use, b, B(sh), log, 2)), "a stone is no furnishing");
            Assert.AreEqual(2, f.Of<FixtureInstalled>().Count());
            // uninstall by a (who did not install the bed): the same lot comes back
            Drop(f, a, mat);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, Fix(bed), 0, 2));
            Assert.AreEqual(bed, CarryLot(a, Ware.Bed), "the same lot identity");
            Assert.IsTrue(UnifiedGoods.OriginOf(f.S, bed, out var after));
            Assert.AreEqual(before.Producer, after.Producer); Assert.AreEqual(before.Reason, after.Reason); Assert.AreEqual(before.Tick, after.Tick);
            Assert.AreEqual(1, f.Of<FixtureRemoved>().Count());
            // unique wares never merge: two stools in the hall stay two lots
            Drop(f, a, bed);
            Walk(f, a, hall.Node); Walk(f, b, hall.Node);
            int s2 = Give(f, b, Ware.Stool, 1);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, b, B(hall), s2, 2));
            int s3 = Give(f, a, Ware.Stool, 1);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, B(hall), s3, 2));
            Assert.AreEqual(2, Goods.BinById(f.S.Population, hall.Fixtures).Lots.Count(x => x.Ware == Ware.Stool), "two stool lots, never merged");
            Assert.IsEmpty(Bad(f));
            TestContext.WriteLine("T8: stool and bed installed by two persons into 2 slots, mat Full, stone NoInteraction; the bed uninstalled by the other person kept its id and origin; two stools in the hall stayed two lots");
        }

        // ---------------------------------------------------------------- T9

        static PrimitiveFixture Carpenter(out UBuilding carp, out Npc a, out Npc b, int carry = 30)
        {
            var f = Make(61, 2, carry);
            int v = -1;
            for (int x = 0; x < f.Grid.Count && v < 0; x++) if (Interior(f, x, 3) && Motor.Passable(f.S, x)) v = x;
            carp = Build(f, 2055, v);
            a = f.Person(0); b = f.Person(1);
            SendAway(f, v, a, b);
            f.Place(a, f.Grid.Neighbour(v, 0)); f.Place(b, f.Grid.Neighbour(v, 3));
            return f;
        }

        [Test]
        public void Recipe_Run()
        {
            var f = Carpenter(out var carp, out var a, out var b);
            int logs = Give(f, a, Ware.Log, 2);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, B(carp), logs, 1));
            Assert.AreEqual(2, BinCount(f, carp.WorkIn, Ware.Log));
            long t0 = f.S.Tick;
            var c = f.C(Prim.Use, a, B(carp), 0, 3); c.Design = 1097;
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(c));
            Assert.AreEqual(90, f.Rec(a).ActionTotal, "the stool's LabourTicks (row Ticks 0)");
            var c2 = f.C(Prim.Use, b, B(carp), 0, 3); c2.Design = 1097;
            Assert.AreEqual(MotorStatus.Busy, f.Submit(c2), "a second worker while the first works");
            for (int k = 0; k < 89; k++) { f.Step(); Assert.AreEqual(0, BinCount(f, carp.WorkOut), "no output before completion (tick " + f.S.Tick + ")"); }
            Run(f, a, true);
            Assert.AreEqual(90, f.S.Tick - t0, 1);
            Assert.AreEqual(1, BinCount(f, carp.WorkOut, Ware.Stool), "outputs equal the row");
            Assert.AreEqual(0, BinCount(f, carp.WorkIn), "inputs consumed exactly");
            Assert.AreEqual(2, f.S.Population.Ledger.ConsumedBy(ConsumeReason.ProcessInput, Ware.Log));
            Assert.AreEqual(1, f.S.Population.Ledger.ProducedBy(ProduceReason.Crafted, Ware.Stool));
            var rc = f.Of<RecipeCompleted>().Single(); Assert.AreEqual(1097, rc.Recipe); Assert.AreEqual(1, rc.Outputs);
            Assert.AreEqual(MotorStatus.Accepted, Take(f, b, B(carp)), "the output is taken by TAKE (by anyone)");
            Assert.AreEqual(1, CarryCount(b, Ware.Stool));
            // alternative lines are separate recipes on the same slot (by design id): a toy from one log (the workbook's input, restored
            // in P2-1 per D25.16; it shares the input with the planks recipe 1063, so the design id selects it)
            int log = Give(f, a, Ware.Log, 1);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, B(carp), log, 1));
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, B(carp), 0, 3, 1132));
            Assert.AreEqual(1, BinCount(f, carp.WorkOut, Ware.Toy));
            Assert.IsEmpty(Bad(f));
            TestContext.WriteLine($"T9 Recipe_Run: stool 90 ticks, no output before, inputs 2 logs consumed (ProcessInput), 1 stool (Crafted), second worker Busy; toy line on the same slot by design id");
        }

        [Test]
        public void Recipe_RefusedWithout()
        {
            var f = Carpenter(out var carp, out var a, out var b);
            var c = f.C(Prim.Use, a, B(carp), 0, 3); c.Design = 1097;
            Assert.AreEqual(MotorStatus.NotEnough, f.Submit(c), "inputs absent");
            int log = Give(f, a, Ware.Log, 1);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, B(carp), log, 1));
            Assert.AreEqual(MotorStatus.NotEnough, f.Submit(c), "one log of two");
            c.Design = 4242;
            Assert.AreEqual(MotorStatus.NoInteraction, f.Submit(c), "no such recipe at this station");
            c.Design = 1063; // planks: one log (E1b: the toy now takes a plank)
            Buildings.SetCondition(f.S, carp, 0);
            Assert.AreEqual(MotorStatus.Blocked, f.Submit(c), "a ruined workstation");
            Buildings.SetCondition(f.S, carp, 1000);
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(c), "repaired");
            // an interruption cancels the unfinished recipe: nothing consumed, nothing produced
            f.Step(10);
            Motor.Interrupt(f.S, null, a.Id, InterruptReason.Divine);
            f.Step(80);
            Assert.AreEqual(1, BinCount(f, carp.WorkIn, Ware.Log)); Assert.AreEqual(0, BinCount(f, carp.WorkOut));
            Assert.AreEqual(0, f.Of<RecipeCompleted>().Count());
            Assert.IsEmpty(Bad(f));
            TestContext.WriteLine("T9 Recipe_RefusedWithout: NotEnough (none, half), NoInteraction (unknown line), Blocked (ruined); an interrupted recipe consumed and produced nothing");
        }

        // ---------------------------------------------------------------- T10

        [Test]
        public void Hearth_FuelAndWarmth()
        {
            var f = Make(71, 2, 30);
            int v = -1;
            for (int x = 0; x < f.Grid.Count && v < 0; x++) if (Interior(f, x, 3) && Motor.Passable(f.S, x)) v = x;
            var hearth = Build(f, 2054, v);
            var a = f.Person(0); var near = f.Person(1); var far = f.Person(2);
            SendAway(f, v, a, near, far);
            f.Place(a, f.Grid.Neighbour(v, 0)); f.Place(near, At(f, v, 2)); f.Place(far, At(f, v, 4));
            int logs = Give(f, a, Ware.Log, 2);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, B(hearth), logs, 2), "wood on the hearth");
            var h = Workstations.HearthOf(f.U, hearth.Id);
            Assert.IsTrue(h.Lit); Assert.AreEqual(1200 - 0, h.FuelTicks, 1);
            Assert.AreEqual(1, CarryCount(a, Ware.Log)); Assert.AreEqual(1, f.S.Population.Ledger.ConsumedBy(ConsumeReason.ProcessInput, Ware.Log));
            int warmNear = f.Of<NeedRelieved>().Count(e => e.Channel == NeedChannel.Warmth && e.Actor == near.Id);
            f.Step(400);
            int gotNear = f.Of<NeedRelieved>().Count(e => e.Channel == NeedChannel.Warmth && e.Actor == near.Id) - warmNear;
            int gotFar = f.Of<NeedRelieved>().Count(e => e.Channel == NeedChannel.Warmth && e.Actor == far.Id);
            Assert.GreaterOrEqual(gotNear, 3, "a person within 2 nodes is warmed while lit"); Assert.AreEqual(0, gotFar, "4 nodes away: no warmth");
            int k = 0; while (h.Lit && k++ < 2000) f.Step();
            long burnt = f.S.Tick;
            int before = f.Of<NeedRelieved>().Count(e => e.Channel == NeedChannel.Warmth);
            f.Step(300);
            Assert.AreEqual(before, f.Of<NeedRelieved>().Count(e => e.Channel == NeedChannel.Warmth), "no warmth once the wood has burnt (1 wood per 1,200 ticks)");
            // cooking: fish and wood, slot cook (60 ticks); raw fish has no Eat row
            Rest(f);
            int fish = Give(f, a, Ware.Fish, 1);
            Assert.AreEqual(MotorStatus.NoInteraction, f.Submit(f.C(Prim.Use, a, T(TargetKind.Self, 0), fish)), "raw fish cannot be eaten");
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, B(hearth), fish, 1));
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, B(hearth), CarryLot(a, Ware.Log), 1));
            var c = f.C(Prim.Use, a, B(hearth), 0, 3); c.Design = 1054;
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(c)); Assert.AreEqual(60, f.Rec(a).ActionTotal);
            Run(f, a, false);
            Assert.AreEqual(1, BinCount(f, hearth.WorkOut, Ware.CookedFish));
            Assert.AreEqual(MotorStatus.Accepted, Take(f, a, B(hearth)));
            int hunger = a.Drives[Drive.Hunger] = 600000;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Self, 0), CarryLot(a, Ware.CookedFish)));
            Assert.AreEqual(hunger - 400000, a.Drives[Drive.Hunger], 20000, "cooked fish nutrition 400");
            Assert.IsEmpty(Bad(f));
            TestContext.WriteLine($"T10: one wood lit the hearth for 1200 ticks (out at tick {burnt}); near (2 nodes) warmed {gotNear} times in 400 ticks, far (4) 0; cooked fish 60 ticks from fish + wood; raw fish NoInteraction; cooked fish -400 hunger");
        }

        // ---------------------------------------------------------------- T11

        [Test]
        public void Latrine_And_Waste()
        {
            var f = HallWorld(out var hall, 2);
            var a = f.Person(0); var b = f.Person(1);
            int lat = Give(f, a, Ware.Latrine, 1);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, B(hall), lat, 2));
            var box = Fixtures.ContainerOf(f.U, lat);
            Assert.IsNotNull(box); Assert.AreEqual(20, box.Cap);
            for (int i = 0; i < 20; i++)
            {
                SetNeed(f, b, NeedChannel.Bladder, 900);
                Assert.AreEqual(MotorStatus.Accepted, Use(f, b, Fix(lat), 0, 3));
                Assert.AreEqual(0, Need(f, b, NeedChannel.Bladder), "relieve lowers Bladder");
            }
            Assert.AreEqual(20, BinCount(f, box.Bin, Ware.Waste));
            Assert.AreEqual(0, f.S.Population.Lots.Count(x => x.Lot.Ware == Ware.Waste));
            // full: the latrine acts as an outdoor node
            SetNeed(f, a, NeedChannel.Hygiene, 0); SetNeed(f, a, NeedChannel.Room, 0);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, b, Fix(lat), 0, 3));
            Assert.AreEqual(20, BinCount(f, box.Bin, Ware.Waste));
            Assert.AreEqual(1, f.S.Population.Lots.Where(x => x.Lot.Ware == Ware.Waste).Sum(x => x.Lot.Count), "the waste lies on the ground");
            Assert.Greater(Need(f, a, NeedChannel.Hygiene), 0, "a person nearby feels it (Hygiene)"); Assert.Greater(Need(f, a, NeedChannel.Room), 0, "and Room");
            // a plain outdoor relief (a test row on a node: the UA catalogue has none, recorded)
            // D30 catalogue B: Node slots 1 and 2 are the ferry's and the ship's sail rows, so this test row takes the free slot 3
            var row = new InteractionDef(TargetKind.Node, 0, 3, SourceReq.EmptyHand, 0, 1, 30, new EffectDef(EffectKind.Relieve, (short)NeedChannel.Bladder, 1000, 0));
            f.UseTables(new InteractionBook(God.Sim.Unified.Catalogue.Objects, God.Sim.Unified.Catalogue.Buildings, row), EffectRegistry.Table);
            SetNeed(f, b, NeedChannel.Bladder, 700);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, b, T(TargetKind.Node, b.Node), 0, 3));
            Assert.AreEqual(0, Need(f, b, NeedChannel.Bladder));
            var l = f.S.Population.Ledger;
            Assert.AreEqual(22, l.ProducedBy(ProduceReason.Excreted, Ware.Waste), "every unit booked");
            Assert.AreEqual(22, BinCount(f, box.Bin, Ware.Waste) + f.S.Population.Lots.Where(x => x.Lot.Ware == Ware.Waste).Sum(x => x.Lot.Count), "conserved: container + ground");
            Assert.AreEqual(22, f.Of<WasteProduced>().Count());
            Assert.IsEmpty(Bad(f));
            TestContext.WriteLine("T11: 20 reliefs filled the latrine (Excreted 20, Bladder 0 each time); the 21st left waste on the ground and raised Hygiene and Room nearby; an outdoor node did the same; ledger Excreted 22 = container 20 + ground 2");
        }

        // ---------------------------------------------------------------- T12

        [Test]
        public void Well_CreatesFreshWater()
        {
            var f = Make(81);
            int v = -1;
            for (int x = 0; x < f.Grid.Count && v < 0; x++) if (Interior(f, x, 3) && Motor.Passable(f.S, x) && World.WaterAt(f.U, x) == null) v = x;
            int before = f.U.WaterPoints.Count;
            var well = Build(f, 2010, v);
            var wp = f.U.WaterPoints.Single(w => w.Building == well.Id);
            Assert.IsTrue(wp.Fresh); Assert.AreEqual(v, wp.Node); Assert.AreEqual(before + 1, f.U.WaterPoints.Count);
            var a = f.Person(0);
            f.Place(a, f.Grid.Neighbour(v, 0));
            SetNeed(f, a, NeedChannel.Thirst, 800);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.WaterPoint, wp.Id), 0, 1), "DrinkWash at the well");
            Assert.AreEqual(400, Need(f, a, NeedChannel.Thirst), 20, "800 - 400 (plus the rise over the 20 ticks)");
            Buildings.SetCondition(f.S, well, 0);
            Assert.IsFalse(f.U.WaterPoints.Any(w => w.Building == well.Id), "a ruined well gives no water");
            Buildings.SetCondition(f.S, well, 1000);
            Assert.IsTrue(f.U.WaterPoints.Any(w => w.Building == well.Id), "a repaired well again");
            Assert.IsTrue(Buildings.Remove(f.S, null, well));
            Assert.IsFalse(f.U.WaterPoints.Any(w => w.Building == well.Id), "a removed well's water point is gone");
            Assert.AreEqual(before, f.U.WaterPoints.Count);
            Assert.IsEmpty(Bad(f));
            TestContext.WriteLine("T12: a Well made a fresh water point bound to it; drinking there relieved Thirst 400; ruined/removed: gone, repaired: back");
        }

        // ---------------------------------------------------------------- T13

        [Test]
        public void Need1_EveryActiveChannelHasRelief()
        {
            var f = HallWorld(out var hall, 2);
            var a = f.Person(0); var b = f.Person(1);
            var falls = new SortedDictionary<string, int>();
            int Drop(NeedChannel ch, Func<int> read, Action act) { int x = read(); act(); int y = read(); falls[ch + " (" + (falls.Count) + ")"] = x - y; return x - y; }
            int Ext(Npc n, NeedChannel ch) => Need(f, n, ch);
            // Hunger: forage then eat (a mushroom), and cooked fish
            var place = f.U.ForagePlaces.First(p => p.Ware == (short)Ware.Mushroom);
            f.Place(a, At(f, place.Node, 1));
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.ForagePlace, place.Id), 0, 1));
            a.Drives[Drive.Hunger] = 600000;
            Assert.Greater(Drop(NeedChannel.Hunger, () => a.Drives[Drive.Hunger] / 1000, () => Use(f, a, T(TargetKind.Self, 0), CarryLot(a, Ware.Mushroom))), 80, "forage and eat");
            int cf = Give(f, a, Ware.CookedFish, 1);
            Assert.Greater(Drop(NeedChannel.Hunger, () => a.Drives[Drive.Hunger] / 1000, () => Use(f, a, T(TargetKind.Self, 0), cf)), 300, "cooked fish");
            // Thirst and Hygiene: water
            var water = f.U.WaterPoints.First(w => w.Fresh);
            f.Place(a, At(f, water.Node, 1));
            SetNeed(f, a, NeedChannel.Thirst, 900); SetNeed(f, a, NeedChannel.Hygiene, 900);
            Assert.Greater(Drop(NeedChannel.Thirst, () => Ext(a, NeedChannel.Thirst), () => Use(f, a, T(TargetKind.WaterPoint, water.Id), 0, 1)), 300);
            Assert.Greater(Drop(NeedChannel.Hygiene, () => Ext(a, NeedChannel.Hygiene), () => Use(f, a, T(TargetKind.WaterPoint, water.Id), 0, 2)), 300);
            // back at the hall: furnishings
            f.Place(a, f.Grid.Neighbour(hall.Node, 0)); f.Place(b, f.Grid.Neighbour(hall.Node, 1));
            int bed = Give(f, a, Ware.Bed, 1); Use(f, a, B(hall), bed, 2);
            int stool = Give(f, a, Ware.Stool, 1); Use(f, a, B(hall), stool, 2);
            int bench = Give(f, a, Ware.Bench, 1); Use(f, a, B(hall), bench, 2);
            int lat = Give(f, a, Ware.Latrine, 1); Use(f, a, B(hall), lat, 2);
            int orn = Give(f, a, Ware.CarvedOrnament, 1); Use(f, a, B(hall), orn, 2);
            int chest = Give(f, a, Ware.StorageChest, 1); Use(f, a, B(hall), chest, 2);
            Assert.AreEqual(6, Fixtures.Count(f.S, hall));
            // Energy and Comfort: the bed (periodic, every 100 ticks)
            a.Drives[Drive.Fatigue] = 700000; SetNeed(f, a, NeedChannel.Comfort, 800);
            Use(f, a, Fix(bed), 0, 1);
            Assert.Greater(Drop(NeedChannel.Energy, () => a.Drives[Drive.Fatigue] / 1000, () => f.Step(100)), 150, "bed energy");
            Assert.Greater(Drop(NeedChannel.Comfort, () => Ext(a, NeedChannel.Comfort), () => f.Step(100)), 100, "bed comfort");
            // Comfort: stool and bench
            SetNeed(f, b, NeedChannel.Comfort, 800);
            Use(f, b, Fix(stool), 0, 1);
            Assert.Greater(Drop(NeedChannel.Comfort, () => Ext(b, NeedChannel.Comfort), () => f.Step(100)), 50, "stool comfort");
            Use(f, b, Fix(bench), 0, 1);
            Assert.Greater(Drop(NeedChannel.Comfort, () => Ext(b, NeedChannel.Comfort), () => f.Step(100)), 50, "bench comfort");
            // Warmth: the hall's hearth
            int log = Give(f, b, Ware.Log, 1); Assert.AreEqual(MotorStatus.Accepted, Use(f, b, B(hall), log, 3), "fuel the hall's hearth");
            // against a control person far from any hearth over the same ticks (the legacy night chill rises 1600 per day)
            var ctl = f.Person(2); f.Place(ctl, FarFrom(f, hall.Node));
            b.Drives[Drive.Cold] = ctl.Drives[Drive.Cold] = 600000;
            Assert.Greater(Drop(NeedChannel.Warmth, () => (b.Drives[Drive.Cold] - ctl.Drives[Drive.Cold]) / 1000, () => f.Step(200)), 150, "hearth warmth (against the control)");
            // Bladder: latrine
            SetNeed(f, b, NeedChannel.Bladder, 900);
            Assert.Greater(Drop(NeedChannel.Bladder, () => Ext(b, NeedChannel.Bladder), () => Use(f, b, Fix(lat), 0, 3)), 800);
            // Room: ornament (look at it, or hold it), chest (deposit), waste (cleared into the latrine)
            SetNeed(f, b, NeedChannel.Room, 900);
            Assert.Greater(Drop(NeedChannel.Room, () => Ext(b, NeedChannel.Room), () => Use(f, b, Fix(orn), 0, 1)), 100, "ornament");
            int st = Give(f, b, Ware.Stone, 1);
            Assert.Greater(Drop(NeedChannel.Room, () => Ext(b, NeedChannel.Room), () => Use(f, b, Fix(chest), st, 1)), 50, "chest");
            int waste = Give(f, b, Ware.Waste, 1);
            Assert.Greater(Drop(NeedChannel.Room, () => Ext(b, NeedChannel.Room), () => Use(f, b, Fix(lat), waste, 1)), 100, "waste into the latrine");
            // Fun: a toy; Social: shared play (a second person's own Play nearby)
            Rest(f);
            int t1 = Give(f, a, Ware.Toy, 1), t2 = Give(f, b, Ware.Toy, 1);
            SetNeed(f, a, NeedChannel.Fun, 900); SetNeed(f, b, NeedChannel.Social, 900);
            Occupancy.Leave(f.S, null, a.Id, ControlOrigin.Fixture);
            Assert.Greater(Drop(NeedChannel.Fun, () => Ext(a, NeedChannel.Fun), () => Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Self, 0), t1))), 200, "toy");
            Assert.Greater(Drop(NeedChannel.Social, () => Ext(b, NeedChannel.Social), () => Assert.AreEqual(MotorStatus.Accepted, Use(f, b, T(TargetKind.Self, 0), t2))), 100, "shared play");
            Assert.IsEmpty(Bad(f));
            var others = "Pain: Treat (UN8a); Social also: gestures (UN2/UN7); Safety: movement away from danger (UN2/UN8a)";
            TestContext.WriteLine("T13 falls (pressure points): " + string.Join(", ", falls.Select(kv => kv.Key + " " + kv.Value)) + ". Non-UN3b sources: " + others);
        }

        // ---------------------------------------------------------------- T14

        [Test]
        public void Econ1_Mechanical_Chain()
        {
            var f = Make(91, 2, 30);
            var a = f.Person(0); var g0 = f.Person(1);
            var l = Lay(f, Ware.Log, 6);
            var sh = Build(f, 2005, l.Shelter);
            int hn = At(f, l.Raw.Node, 4, l.A, l.B);
            var hall = Build(f, 2001, hn);
            int cn = At(f, hn, 3, l.Raw.Node, l.A, l.B, l.Shelter);
            var carp = Build(f, 2055, cn);
            SendAway(f, l.Raw.Node, a);
            f.Place(a, l.A);
            int bedding = Give(f, a, Ware.Bedding, 1); // the declared founder endowment (the only goods not made in the chain)
            var log = new List<string>();
            var ledger0 = f.S.Population.Ledger.ProducedBy(ProduceReason.Collected, Ware.Log);
            // collect three logs, one reservation each
            for (int i = 0; i < 3; i++) { Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.RawNode, l.Raw.Id), check: true), "collect " + i); }
            Assert.AreEqual(3, f.U.Reservations.Count); Assert.AreEqual(3, CarryCount(a, Ware.Log));
            log.Add($"collected 3 logs (reservations {string.Join(",", f.Of<ReservationOpened>().Select(r => r.Reservation + "@" + r.Tick + "->" + r.Expires))})");
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, sh.Id), CarryLot(a, Ware.Log), 1, check: true));
            Assert.AreEqual(0, f.U.Reservations.Count, "the deposit used all three holds");
            Assert.AreEqual(MotorStatus.Accepted, Take(f, a, T(TargetKind.Building, sh.Id), check: true), "take the wood back out");
            log.Add($"deposited 3 at tick {f.Of<Deposited>().Last().Tick}, took them out");
            Rest(f);
            Walk(f, a, carp.Node, 1, check: true);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, carp.Id), CarryLot(a, Ware.Log), 1, check: true));
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, carp.Id), bedding, 1, check: true));
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, carp.Id), 0, 3, 1092, check: true), "the bed recipe");
            Assert.AreEqual(MotorStatus.Accepted, Take(f, a, T(TargetKind.Building, carp.Id), check: true));
            int bed = CarryLot(a, Ware.Bed);
            Assert.Greater(bed, 0);
            log.Add($"bed made at tick {f.Of<RecipeCompleted>().Last().Tick} (180 ticks), taken");
            Rest(f);
            Walk(f, a, hall.Node, 1, check: true);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, hall.Id), bed, 2, check: true), "install in the hall");
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Fixture, bed), 0, 1, check: true), "occupy the bed");
            // the control sleeper on the ground, same starting fatigue and comfort
            f.Place(g0, FarFrom(f, hall.Node));
            a.Drives[Drive.Fatigue] = g0.Drives[Drive.Fatigue] = 900000;
            SetNeed(f, a, NeedChannel.Comfort, 800); SetNeed(f, g0, NeedChannel.Comfort, 800);
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(f.C(Prim.Sleep, a))); Assert.AreEqual(MotorStatus.Accepted, f.Submit(f.C(Prim.Sleep, g0)));
            int fa0 = a.Drives[Drive.Fatigue], fg0 = g0.Drives[Drive.Fatigue];
            for (int k = 0; k < 300; k++) { f.Step(); Assert.IsEmpty(Bad(f), "tick " + f.S.Tick); }
            int energyBed = (fa0 - a.Drives[Drive.Fatigue]) / 1000, energyGround = (fg0 - g0.Drives[Drive.Fatigue]) / 1000;
            int comfortBed = 800 - Need(f, a, NeedChannel.Comfort), comfortGround = 800 - Need(f, g0, NeedChannel.Comfort);
            Assert.Greater(energyBed, energyGround, "the bed sleeper recovers more energy");
            Assert.Greater(comfortBed, comfortGround, "and more comfort");
            int dataEnergy = f.Of<NeedRelieved>().Where(e => e.Actor == a.Id && e.Channel == NeedChannel.Energy && e.Tick > f.S.Tick - 300).Sum(e => e.Amount);
            int dataComfort = f.Of<NeedRelieved>().Where(e => e.Actor == a.Id && e.Channel == NeedChannel.Comfort && e.Tick > f.S.Tick - 300).Sum(e => e.Amount);
            Assert.AreEqual(900, dataEnergy, "the data amount: the bed's Energy 300 every 100 ticks");
            Assert.AreEqual(450, dataComfort, "and Comfort 150 every 100 ticks");
            // only the endowment was injected: Placed goods are the bedding (and the fixture's founder packs it cleared)
            Assert.AreEqual(3, f.S.Population.Ledger.ProducedBy(ProduceReason.Collected, Ware.Log) - ledger0);
            Assert.AreEqual(1, f.S.Population.Ledger.ProducedBy(ProduceReason.Crafted, Ware.Bed));
            Assert.AreEqual(1, f.S.Population.Ledger.ConsumedBy(ConsumeReason.ProcessInput, Ware.Bedding));
            var stream = string.Join(" ", f.Events.OfType<DomainEvent>().Where(e => e is InteractionStarted || e is RawCollected || e is Deposited || e is ReservationOpened || e is RecipeCompleted || e is FixtureInstalled || e is OccupancyChanged).Select(e => e.GetType().Name + "@" + e.Tick));
            TestContext.WriteLine("T14 (labelled scripted fixture, mechanical only): " + string.Join("; ", log));
            TestContext.WriteLine($"T14 sleeper over 300 ticks: bed energy -{energyBed}, ground -{energyGround}; bed comfort -{comfortBed}, ground -{comfortGround} (bed relief events: Energy {dataEnergy}, Comfort {dataComfort})");
            TestContext.WriteLine("T14 events: " + stream);
            TestContext.WriteLine($"T14 relief events: {f.Of<NeedRelieved>().Count(e => e.Actor == a.Id)}; ledger Collected +3, Crafted bed 1, ProcessInput logs {f.S.Population.Ledger.ConsumedBy(ConsumeReason.ProcessInput, Ware.Log)} bedding 1");
        }

        // ---------------------------------------------------------------- T17

        [Test]
        public void UN3b_SaveLoadParity()
        {
            PrimitiveFixture Build0(out List<ScriptedControl> st) { var f = UN3bScenes.Busy(out _, out st); return f; }
            var straight = Build0(out var s1);
            var hs = new Dictionary<long, ulong>();
            UN3bScenes.Play(straight, s1, ControlOrigin.Fixture, 400);
            var a = Build0(out var s2);
            UN3bScenes.Play(a, s2, ControlOrigin.Fixture, 170);
            var u = a.U;
            Assert.AreEqual(1, u.Reservations.Count, "an open reservation");
            Assert.IsTrue(u.People.Any(p => p.ActionKind == Prim.Use && p.ActionTotal == 180 && p.ActionTicksLeft > 0), "a half-run recipe");
            Assert.AreEqual(1, u.Occupancy.Count); Assert.IsTrue(a.Npc(u.Occupancy[0].Npc).Action.Asleep, "an installed bed with a sleeper");
            Assert.IsTrue(u.Hearths.Single().Lit, "a lit hearth");
            Assert.AreEqual(1, CarryCount(a.People()[0], Ware.Log), "a collected unit held");
            var b = a.Load(a.Save());
            Assert.AreEqual(a.Hash(), b.Hash(), "a load restores the hash");
            var straightAt = new Dictionary<long, ulong>();
            var c = Build0(out var s3);
            UN3bScenes.Play(c, s3, ControlOrigin.Fixture, 170);
            for (long t = 170; t < 400; t++) { c.Step(); b.Step(); if (t % 10 == 0) Assert.AreEqual(c.Hash(), b.Hash(), "tick " + c.S.Tick); }
            Assert.AreEqual(straight.Hash(), b.Hash(), "final equals the uninterrupted run");
            Assert.AreEqual(straight.Of<RecipeCompleted>().Count(), 1);
            TestContext.WriteLine($"T17 save/load at 170 (reservation open, recipe 140/180, bed sleeper, lit hearth, collected unit held): equal at every 10th tick to 400, final {straight.Hash():x16}");
        }

        [Test]
        public void Unified_OriginNeutral_UN3b()
        {
            var fs = new List<PrimitiveFixture>();
            foreach (var o in new[] { ControlOrigin.Policy, ControlOrigin.Possessed, ControlOrigin.Fixture })
            {
                var f = UN3bScenes.Busy(out _, out var st);
                UN3bScenes.Play(f, st, o, 300);
                fs.Add(f);
            }
            for (int k = 1; k < 3; k++)
            {
                Assert.AreEqual(fs[0].Part("unification"), fs[k].Part("unification"));
                Assert.AreEqual(fs[0].Part("population"), fs[k].Part("population"));
                Assert.AreEqual(fs[0].Hash(), fs[k].Hash());
                CollectionAssert.AreEqual(fs[0].Results, fs[k].Results);
            }
            Assert.AreEqual(ControlOrigin.Possessed, fs[1].Of<RawCollected>().First().Origin, "the origin is recorded on the events");
            TestContext.WriteLine($"U-P4 (UN3b): Policy, Possessed, Fixture streams give hash {fs[0].Hash():x16}; statuses {string.Join(",", fs[0].Results)}");
        }

        static SimEvent[] AllEvents() => new SimEvent[]
        {
            new FixtureInstalled { Building = 3, Actor = 7, Lot = 99, Ware = Ware.Bed, Slot = 2, Origin = ControlOrigin.Fixture },
            new FixtureRemoved { Building = 3, Actor = 7, Lot = 99, Ware = Ware.Bed, Slot = 2, Origin = ControlOrigin.Policy },
            new InteractionStarted { Actor = 7, Control = Prim.Use, TargetKind = TargetKind.Building, Target = 3, Slot = 1, Ticks = 10, Origin = ControlOrigin.Possessed },
            new InteractionCompleted { Actor = 7, Control = Prim.Use, TargetKind = TargetKind.RawNode, Target = 4, Slot = 1, Effects = 1, Status = MotorStatus.Full, Origin = ControlOrigin.Avatar },
            new RawCollected { Actor = 7, Node = 4, Ware = Ware.Log, Units = 1, Building = 3, Reservation = 12, Origin = ControlOrigin.Fixture },
            new Deposited { Actor = 7, Building = 3, Lot = 55, Ware = Ware.Log, Units = 2, Origin = ControlOrigin.Policy },
            new ReservationOpened { Reservation = 12, Building = 3, Actor = 7, Units = 1, Expires = 900 },
            new ReservationExpired { Reservation = 12, Building = 3, Actor = 7, Units = 1 },
            new RecipeCompleted { Building = 5, Actor = 7, Recipe = 1097, Outputs = 1, Origin = ControlOrigin.Teacher },
            new OccupancyChanged { Building = 3, Actor = 7, Fixture = 99, Spot = 0, Entered = true, Origin = ControlOrigin.Compelled },
            new NeedRelieved { Actor = 7, Channel = NeedChannel.Comfort, Amount = 150, Source = 1092, Origin = ControlOrigin.Fixture },
            new WasteProduced { Building = 3, Actor = 7, Units = 1 },
        };

        [Test]
        public void UN3b_EventsRoundTrip()
        {
            var codes = new HashSet<int>();
            var writer = new EventJson("run");
            foreach (var e in AllEvents())
            {
                e.Tick = 321; e.Seq = 2;
                var info = EventCatalog.Of(e.GetType());
                Assert.IsTrue(info.Code == 1250 || info.Code == 1251 || info.Code >= 1260 && info.Code <= 1269, info.Name);
                Assert.IsTrue(codes.Add(info.Code));
                var o = JObject.Parse(writer.Line(e));
                Assert.AreEqual((int)info.Code, (int)o["c"]); Assert.AreEqual(info.Name, (string)o["e"]);
                var payload = (JObject)o["p"];
                var fields = e.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance).Where(x => x.Name != "Tick" && x.Name != "Seq").ToList();
                foreach (var x in fields)
                {
                    Assert.IsNotNull(payload[x.Name], info.Name + "." + x.Name);
                    Assert.IsFalse(x.Name.Contains("Owner") || x.Name.Contains("Permit") || x.Name.Contains("Right"), "no owner or permission field: " + info.Name + "." + x.Name);
                }
                var back = (SimEvent)payload.ToObject(e.GetType(), JsonSerializer.Create(SaveFile.Settings));
                foreach (var x in fields) Assert.AreEqual(x.GetValue(e), x.GetValue(back), info.Name + "." + x.Name);
            }
            Assert.AreEqual(12, codes.Count);
            Assert.IsTrue(EventCatalog.Of(typeof(InteractionStarted)).HighVolume); Assert.IsTrue(EventCatalog.Of(typeof(InteractionCompleted)).HighVolume);
            var reg = EventMapRegistry.CreateDefault();
            foreach (var e in AllEvents()) Assert.IsNotNull(reg.Resolve(e.GetType()), e.GetType().Name + " resolves (generic until UN11a)");
            // the busy scene's events are all catalogued
            var f = UN3bScenes.Busy(out _, out var st); UN3bScenes.Play(f, st, ControlOrigin.Fixture, 250);
            foreach (var x in f.Events.OfType<DomainEvent>()) Assert.IsTrue(EventCatalog.TryOf(x.GetType(), out _), x.GetType().Name);
            TestContext.WriteLine("UN3b_EventsRoundTrip: 12 events (1250, 1251, 1260-1269) serialise, decode and carry no owner or permission field");
        }

        // ---------------------------------------------------------------- T18

        [Test]
        public void Buildings_Scale_ActiveOnly()
        {
            var f = PrimitiveFixture.Create(18, 600);
            var s = f.S; var u = f.U;
            var people = f.People();
            Assert.AreEqual(1200, people.Count);
            var land = Enumerable.Range(0, f.Grid.Count).Where(v => f.Grid.IsLand(v)).ToList();
            var rnd = new Random(18);
            foreach (var n in people) n.Node = land[rnd.Next(land.Count)];
            s.Population.IndexDirty = true; u.Index.Reset();
            double Measure(int ticks)
            {
                var sw = new Stopwatch();
                MethodInfo tick = typeof(UnifiedHooks).GetMethod("TickInteractions", BindingFlags.NonPublic | BindingFlags.Static);
                var args = new object[] { s, null };
                tick.Invoke(null, args); // warm up
                long bytes0 = GC.GetAllocatedBytesForCurrentThread();
                sw.Start();
                for (int i = 0; i < ticks; i++) tick.Invoke(null, args);
                sw.Stop();
                long bytes = GC.GetAllocatedBytesForCurrentThread() - bytes0;
                TestContext.WriteLine($"  {ticks} ticks: {sw.Elapsed.TotalMilliseconds / ticks:F4} ms/tick, {bytes} bytes (reflection boxing included)");
                return sw.Elapsed.TotalMilliseconds / ticks;
            }
            double empty = Measure(500);
            // 200 idle buildings (shelters, halls, carpenters)
            var cats = new ushort[] { 2005, 2006, 2051, 2052, 2053, 2001, 2055, 2054, 2010, 2002 };
            var bs = new List<UBuilding>();
            for (int i = 0; i < 200; i++) bs.Add(Buildings.Create(s, null, cats[i % cats.Length], 1, land[rnd.Next(land.Count)], 0, 0, null, s.Tick));
            u.Index.Reset();
            double idle = Measure(500);
            // a few active: 20 reservations, 20 occupants, 10 lit hearths
            for (int i = 0; i < 20; i++) { var b = bs.First(x => x.Cat == 2005 && Buildings.Room(s, x) > 0); Reservations.Open(s, null, b.Id, people[i].Id, 1); }
            for (int i = 0; i < 20; i++) { var b = bs[(i * 10 + 5) % 200]; people[100 + i].Node = f.Grid.Neighbour(b.Node, 0) >= 0 ? f.Grid.Neighbour(b.Node, 0) : b.Node; Occupancy.Enter(s, null, people[100 + i], b, 0, b.Occupants.Count, null, ControlOrigin.Fixture); }
            foreach (var h in u.Hearths.Take(10)) h.FuelTicks = 6000;
            s.Population.IndexDirty = true; u.Index.Reset();
            double active = Measure(500);
            TestContext.WriteLine($"T18: TickInteractions at 1200 persons: no buildings {empty:F4} ms, 200 idle {idle:F4} ms, 200 with 20 reservations + 20 occupants + 10 lit hearths {active:F4} ms per tick");
            Assert.Less(active, 0.3, "budget 0.3 ms per tick");
            Assert.Less(idle, empty + 0.05, "idle buildings are not scanned");
        }
    }
}
