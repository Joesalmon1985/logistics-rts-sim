using System;
using System.Collections.Generic;
using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using NUnit.Framework;
using TargetKind = God.Sim.Unified.TargetKind;

namespace God.Runner.Tests
{
    /// <summary>
    /// D30 WP1 (owner D30, carry-sized TAKE): the legality mask's TAKE bit agrees with the motor. For randomised catalogue wares,
    /// lot sizes, carries and holders (ground here and beside, a container bin, a building's storage, workstation output and
    /// laid-out inputs, an unconscious person's carry, an awake person's carry), the bit is set iff the motor accepts (or would
    /// see resisted) a TAKE of the perceived target for some quantity option; an accepted take moves at least one unit, and the
    /// units of the ware in the world are conserved and the invariants stay clean. <c>UN2.TakeMaskCarry</c> 0 (the tuning default) keeps the
    /// historical whole-lot probe, which disagreed with the motor (counted, not hidden).
    /// </summary>
    [Parallelizable(ParallelScope.None)]
    public class D30TakeMaskTests
    {
        private static TargetRef T(TargetKind k, int id) => new TargetRef(k, id);

        private static long UnitsOf(GodState s, Ware w)
        {
            long n = 0;
            var p = s.Population;
            foreach (var g in p.Lots) if (!g.Lot.Empty && g.Lot.Ware == w) n += g.Lot.Count;
            foreach (var b in p.Bins) foreach (var l in b.Lots) if (!l.Empty && l.Ware == w) n += l.Count;
            foreach (var x in p.Npcs) if (x.Carry != null) foreach (var l in x.Carry) if (!l.Empty && l.Ware == w) n += l.Count;
            return n;
        }

        private static long AllUnits(GodState s)
        {
            long n = 0;
            var p = s.Population;
            foreach (var g in p.Lots) if (!g.Lot.Empty) n += g.Lot.Count;
            foreach (var b in p.Bins) foreach (var l in b.Lots) if (!l.Empty) n += l.Count;
            foreach (var x in p.Npcs) if (x.Carry != null) foreach (var l in x.Carry) if (!l.Empty) n += l.Count;
            return n;
        }

        private static bool Legal(MotorStatus st) => st == MotorStatus.Accepted || st == MotorStatus.Resisted;

        /// <summary>Empties every hand, the ground and every bin; removes the buildings of earlier rounds (test setup).</summary>
        private static void Reset(PrimitiveFixture f, Npc a, Npc b)
        {
            f.Free(a); f.Free(b); f.ClearGround();
            var ev = new EventBuffer();
            foreach (var bin in f.S.Population.Bins)
                for (int i = bin.Lots.Count - 1; i >= 0; i--)
                    if (!bin.Lots[i].Empty) Assert.IsTrue(Goods.Consume(f.S, ev, Holder.Bin(bin.Id), bin.Lots[i].Id, bin.Lots[i].Count, ConsumeReason.Wear, 0));
            f.U.Buildings.Clear();
            f.U.Index.Reset();
        }

        private static int Put(GodState s, Holder h, Ware w, int count) =>
            Goods.Produce(s, null, h, w, count, 0, 0, Owner.None, ProduceReason.Placed, 0, 0);

        [Test]
        public void D30_TakeMask_AgreesWithMotor_Randomised()
        {
            var f = UN2MotorTests.Two(30, out var a, out var b);
            var g = f.Grid; int v = a.Node; int beside = g.Neighbour(v, 0); // b stands there
            int side2 = g.Neighbour(v, 2);
            var h0 = b.Health;
            var wares = God.Sim.Unified.Catalogue.Objects.Select(o => o.Ware).Where(w => w != Ware.None && PopulationModule.Weight(w) >= 1).Distinct().OrderBy(w => (int)w).ToArray();
            Assert.Greater(wares.Length, 20, "catalogue wares");
            var rng = new Random(3001);
            var buckets = Percept.QuantityBuckets;
            int rounds = 0, legalRounds = 0, partialOnly = 0, legacyDisagree = 0, moved = 0, resisted = 0, targetsSeen = 0, cleanChecked = 0;
            var kindsSeen = new HashSet<int>();
            for (int it = 0; it < 400; it++)
            {
                Reset(f, a, b);
                b.Health = h0;
                // the taker's hands: sometimes something already carried (less strength free, fewer slots)
                if (rng.Next(3) == 0) Put(f.S, Holder.Carry(a.Id), wares[rng.Next(wares.Length)], 1 + rng.Next(6));
                if (rng.Next(4) == 0) Put(f.S, Holder.Carry(a.Id), wares[rng.Next(wares.Length)], 1 + rng.Next(3));
                var w = wares[rng.Next(wares.Length)];
                int count = 1 + rng.Next(24);
                int kind = rng.Next(8);
                TargetRef target; int lot;
                switch (kind)
                {
                    case 0: lot = Put(f.S, Holder.Ground(v), w, count); target = T(TargetKind.Lot, lot); break;
                    case 1: lot = Put(f.S, Holder.Ground(side2), w, count); target = T(TargetKind.Lot, lot); break;
                    case 2: { int bin = f.NewBin(BinKind.Container, side2); lot = Put(f.S, Holder.Bin(bin), w, count); target = T(TargetKind.Lot, lot); break; }
                    case 3: { var bl = f.NewBuilding(CatId.Building(2), side2, storage: true); int cap = Buildings.Capacity(f.S, bl); count = Math.Min(count, cap); lot = Put(f.S, Holder.Bin(bl.Storage), w, count); if (rng.Next(2) == 0 && cap > count) Put(f.S, Holder.Bin(bl.Storage), wares[rng.Next(wares.Length)], 1 + rng.Next(cap - count)); /* within the store's capacity (U-5) */ target = T(TargetKind.Building, bl.Id); break; }
                    case 4: { var bl = f.NewBuilding(CatId.Building(2), side2, workOut: true); lot = Put(f.S, Holder.Bin(bl.WorkOut), w, count); target = T(TargetKind.Building, bl.Id); break; }
                    case 5: { var bl = f.NewBuilding(CatId.Building(2), side2); bl.WorkIn = f.NewBin(BinKind.Container, side2); lot = Put(f.S, Holder.Bin(bl.WorkIn), w, count); target = T(TargetKind.Building, bl.Id); break; }
                    case 6: lot = Put(f.S, Holder.Carry(b.Id), w, count); b.Health = 40_000; Assert.IsTrue(Motor.Incapacitated(f.S, b)); target = rng.Next(2) == 0 ? T(TargetKind.Npc, b.Id) : T(TargetKind.Lot, lot); break; // unconscious: Grab
                    default: lot = Put(f.S, Holder.Carry(b.Id), w, count); target = T(TargetKind.Npc, b.Id); break; // awake: Resisted
                }
                if (lot <= 0) continue; // the holder had no room for this lot (a carry): not a round
                f.U.Index.Reset();
                rounds++; kindsSeen.Add(kind);
                var p = new Percept(); var m = new ActMask();
                f.S.Tuning.Unification.UN2.TakeMaskCarry = 1;
                Percept.Encode(f.S, a.Id, ref p);
                // the motor's truth over every perceived target (a person, lot or building; the mask's domain) and every quantity
                // option (the brain's Quantity head); the round's own target separately, for the execution below
                bool any = false, wholeLegal = false, targetSeen = false; short best = -1;
                for (int e = 0; e < p.EntityCount; e++)
                {
                    var k = p.EntityKind[e];
                    if (k != SpatialKind.Npc && k != SpatialKind.Lot && k != SpatialKind.Building) continue;
                    var te = Percept.TargetOf(in p, e);
                    bool mine = te.Kind == target.Kind && te.Id == target.Id;
                    targetSeen |= mine;
                    for (int q = 0; q < buckets.Count; q++)
                    {
                        var c = new PrimitiveControl { Control = Prim.Take, Actor = a.Id, Target = te, Quantity = buckets[q] };
                        if (!Legal(Motor.Check(f.S, in c))) continue;
                        any = true;
                        if (q == 0) wholeLegal = true;
                        if (mine && (best < 0 || buckets[q] > best)) best = buckets[q];
                    }
                }
                if (targetSeen) targetsSeen++;
                Motor.Legal(f.S, a.Id, in p, ref m);
                bool mask = ActMask.Allows(m.Control, (int)Prim.Take);
                Assert.AreEqual(any, mask, $"round {it}: {w} x{count} holder kind {kind}: mask must equal the motor (some quantity moves a unit)");
                f.S.Tuning.Unification.UN2.TakeMaskCarry = 0;
                Motor.Legal(f.S, a.Id, in p, ref m);
                bool legacy = ActMask.Allows(m.Control, (int)Prim.Take);
                f.S.Tuning.Unification.UN2.TakeMaskCarry = 1;
                Assert.AreEqual(wholeLegal, legacy, $"round {it}: the legacy mask is the whole-lot probe");
                if (legacy != any) legacyDisagree++;
                if (any && !wholeLegal) partialOnly++;
                if (!any) continue;
                legalRounds++;
                if (best < 0) continue; // legal through another perceived target only (or ours is not perceived): nothing of ours to execute
                // execute the largest accepted quantity: at least one unit moves, units conserved, invariants clean
                long before = UnitsOf(f.S, w);
                int carriedBefore = a.Carry.Where(l => !l.Empty).Sum(l => l.Count); long allBefore = AllUnits(f.S); bool cleanBefore = f.Invariants().Count == 0; // a fixture lot above a bin's cap is set-up state, not the take's
                var st = f.Submit(new PrimitiveControl { Control = Prim.Take, Actor = a.Id, Target = target, Quantity = best });
                Assert.IsTrue(Legal(st), $"round {it}: the accepted probe executes ({st})");
                Assert.AreEqual(before, UnitsOf(f.S, w), $"round {it}: units of {w} conserved"); Assert.AreEqual(allBefore, AllUnits(f.S), $"round {it}: all units conserved");
                if (st == MotorStatus.Accepted)
                {
                    int got = a.Carry.Where(l => !l.Empty).Sum(l => l.Count) - carriedBefore; // a building target takes the first lot that fits (any ware)
                    Assert.GreaterOrEqual(got, 1, $"round {it}: an accepted take moves at least one unit of {w}");
                    moved++;
                }
                else resisted++;
                if (cleanBefore) { CollectionAssert.IsEmpty(f.Invariants(), $"round {it}: invariants"); cleanChecked++; }
                f.UntilIdle(a);
            }
            b.Health = h0;
            Assert.Greater(rounds, 300); Assert.AreEqual(8, kindsSeen.Count, "every holder kind exercised");
            Assert.Greater(partialOnly, 10, "lots heavier than a carry but partly takeable occur");
            Assert.Greater(legacyDisagree, 10, "the historical whole-lot mask disagreed with the motor on those");
            Assert.Greater(moved, 50); Assert.Greater(cleanChecked, 50, "invariants checked clean after the take"); Assert.Greater(resisted, 5);
            TestContext.WriteLine($"D30 TAKE mask: {rounds} rounds, {legalRounds} legal ({moved} moved, {resisted} resisted), {partialOnly} partial-only, own target perceived {targetsSeen}, legacy disagreements {legacyDisagree}, invariants clean after {cleanChecked}");
        }

        [Test]
        public void D30_TakeMask_MergedFieldLotHeavierThanACarry()
        {
            // the measured case: a merged wheat lot heavier than one carry in a building's bin: masked before D30, legal now; a
            // carry-sized part is taken, the rest stays, nothing is created or lost
            var f = UN2MotorTests.Two(31, out var a, out var b);
            var bl = f.NewBuilding(CatId.Building(2), f.Grid.Neighbour(a.Node, 2), storage: true);
            int strength = Unified.CarryStrength(f.S), wt = PopulationModule.Weight(Ware.Wheat);
            int count = strength / wt + 6;
            f.InBin(bl.Storage, Ware.Wheat, count);
            var p = new Percept(); var m = new ActMask();
            f.S.Tuning.Unification.UN2.TakeMaskCarry = 0;
            Percept.Encode(f.S, a.Id, ref p); Motor.Legal(f.S, a.Id, in p, ref m);
            Assert.IsFalse(ActMask.Allows(m.Control, (int)Prim.Take), "historical whole-lot mask: masked");
            f.S.Tuning.Unification.UN2.TakeMaskCarry = 1;
            Motor.Legal(f.S, a.Id, in p, ref m);
            Assert.IsTrue(ActMask.Allows(m.Control, (int)Prim.Take), "D30: a carry-sized part is a legal take");
            long before = UnitsOf(f.S, Ware.Wheat);
            Assert.AreEqual(MotorStatus.NoRoom, Motor.Check(f.S, new PrimitiveControl { Control = Prim.Take, Actor = a.Id, Target = T(TargetKind.Building, bl.Id) }), "the motor itself is unchanged: the whole lot does not fit");
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(new PrimitiveControl { Control = Prim.Take, Actor = a.Id, Target = T(TargetKind.Building, bl.Id), Quantity = (short)(strength / wt) }));
            Assert.AreEqual(strength / wt, PopulationModule.CountOf(a, Ware.Wheat));
            Assert.AreEqual(before, UnitsOf(f.S, Ware.Wheat), "conserved");
            CollectionAssert.IsEmpty(f.Invariants());
        }

        [Test]
        public void D30_TakeMask_RunnerOption()
        {
            var o = God.Train.Heuristic.RunSetup.D18Options(new Dictionary<string, string> { ["take-mask"] = "whole" });
            Assert.AreEqual(1, o.TakeMask); Assert.IsFalse(o.D18Default);
            var t = new SimTuning(); God.Train.Heuristic.RunSetup.ApplyTuning(o, t);
            Assert.AreEqual(0, t.Unification.UN2.TakeMaskCarry, "whole: the tuning default (historical record)");
            var d = God.Train.Heuristic.RunSetup.D18Options(new Dictionary<string, string>());
            Assert.AreEqual(0, d.TakeMask); Assert.IsTrue(d.D18Default);
            var t0 = new SimTuning(); God.Train.Heuristic.RunSetup.ApplyTuning(d, t0);
            Assert.AreEqual(1, t0.Unification.UN2.TakeMaskCarry, "carry-sized is the runner default"); Assert.AreEqual(0, new SimTuning().Unification.UN2.TakeMaskCarry, "the tuning default keeps the historical rule");
            Assert.Throws<ArgumentException>(() => God.Train.Heuristic.RunSetup.D18Options(new Dictionary<string, string> { ["take-mask"] = "half" }));
        }
    }
}
