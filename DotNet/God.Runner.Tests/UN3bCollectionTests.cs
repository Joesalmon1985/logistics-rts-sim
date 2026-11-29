using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;
using TargetKind = God.Sim.Unified.TargetKind;
using UBuilding = God.Sim.Unified.Building;

namespace God.Runner.Tests
{
    /// <summary>
    /// UN3b-a (spec 13, T1-T6, T15, T16): the Buildings API, the physical collection gate, deposit, reservations with expiry, the
    /// shared stores, the building invariants and the absence of title. Every behaviour is driven by primitive controls through
    /// <see cref="Motor.Submit"/> on the generated catalogue's rows (origin Fixture: labelled scripted mechanics, never autonomous).
    /// </summary>
    [Parallelizable(ParallelScope.None)]
    public class UN3bCollectionTests
    {
        static TargetRef RawT(RawNode r) => T(TargetKind.RawNode, r.Id);
        static TargetRef B(UBuilding b) => T(TargetKind.Building, b.Id);

        /// <summary>A world, a stocked log node, an adjacent collector (others far away) and optionally a woodcutter's shelter at distance 2.</summary>
        static PrimitiveFixture Setup(out Npc a, out Npc b, out Layout l, ushort shelter = 2005, bool withShelter = true, ulong seed = 31, int carry = 0)
        {
            var f = Make(seed, 3, carry);
            l = Lay(f, Ware.Log);
            a = f.Person(0); b = f.Person(1);
            SendAway(f, l.Raw.Node, a, b);
            f.Place(a, l.A); f.Place(b, l.B);
            if (withShelter) Build(f, shelter, l.Shelter);
            return f;
        }

        static UBuilding Shelter(PrimitiveFixture f) => f.U.Buildings.Last();

        // ---------------------------------------------------------------- T1

        [Test]
        public void Collect_RefusedWithout()
        {
            var report = new List<string>();
            void Refused(string why, PrimitiveFixture f, Npc a, RawNode r, MotorStatus want)
            {
                ulong h = f.HashIgnoringLastResult();
                int stock = r.Stock;
                var st = f.Submit(f.C(Prim.Use, a, RawT(r)));
                Assert.AreEqual(want, st, why);
                Assert.AreEqual(h, f.HashIgnoringLastResult(), why + ": a refusal changes nothing");
                Assert.AreEqual(stock, r.Stock, why);
                Assert.AreEqual(0, f.U.Reservations.Count, why);
                Assert.IsEmpty(Bad(f), why);
                report.Add(why + " -> " + st);
            }
            // no building at all
            var f1 = Setup(out var a1, out _, out var l1, withShelter: false);
            Refused("no building in radius", f1, a1, l1.Raw, MotorStatus.Blocked);
            // a shelter of the wrong collect ware (stone)
            var f2 = Setup(out var a2, out _, out var l2, shelter: 2006);
            Refused("wrong collect ware", f2, a2, l2.Raw, MotorStatus.Blocked);
            // a ruined woodcutter's shelter
            var f3 = Setup(out var a3, out _, out var l3);
            Buildings.SetCondition(f3.S, Shelter(f3), 0);
            Refused("ruined shelter (Condition 0)", f3, a3, l3.Raw, MotorStatus.Blocked);
            // out of the 2-ring radius
            var f4 = Setup(out var a4, out _, out var l4, withShelter: false);
            Build(f4, 2005, At(f4, l4.Raw.Node, 3, l4.A, l4.B));
            Refused("shelter 3 rings away", f4, a4, l4.Raw, MotorStatus.Blocked);
            // a full store, then a store full only counting a reservation
            var f5 = Setup(out var a5, out var b5, out var l5);
            var s5 = Shelter(f5);
            GiveBin(f5, s5.Storage, Ware.Log, 10);
            Refused("store full (10/10)", f5, a5, l5.Raw, MotorStatus.Full);
            var f6 = Setup(out var a6, out var b6, out var l6);
            var s6 = Shelter(f6);
            GiveBin(f6, s6.Storage, Ware.Log, 9);
            Assert.AreEqual(MotorStatus.Accepted, Use(f6, b6, RawT(l6.Raw)), "the other collector takes the last room");
            Assert.AreEqual(1, f6.U.Reservations.Count);
            ulong h6 = f6.HashIgnoringLastResult();
            Assert.AreEqual(MotorStatus.Full, f6.Submit(f6.C(Prim.Use, a6, RawT(l6.Raw))), "9 stored + 1 reserved = 10");
            Assert.AreEqual(h6, f6.HashIgnoringLastResult());
            report.Add("store full counting a reservation (9 + 1) -> Full");
            // a full carry (S2b: three stones weigh 12 of 12; a log does not fit)
            var f7 = Setup(out var a7, out _, out var l7);
            Give(f7, a7, Ware.Stone, 3);
            Refused("carry full (stones 12 of 12)", f7, a7, l7.Raw, MotorStatus.NoRoom);
            // no stock
            var f8 = Setup(out var a8, out _, out var l8);
            int left = l8.Raw.Stock;
            l8.Raw.Stock = 0; var sup = World.SupplyOf(f8.U, l8.Raw.Hex); sup.CollectedEver += left; // as if collected earlier (books kept)
            Refused("node without stock", f8, a8, l8.Raw, MotorStatus.NotEnough);
            // a raw node is not a lot: a hand TAKE of it is impossible
            var f9 = Setup(out var a9, out _, out var l9);
            Assert.AreEqual(MotorStatus.Invalid, f9.Submit(f9.C(Prim.Take, a9, RawT(l9.Raw))), "TAKE of a raw node");
            Assert.AreEqual(MotorStatus.Invalid, f9.Submit(f9.C(Prim.Take, a9, T(TargetKind.Lot, l9.Raw.Id))), "a raw node id is no lot");
            report.Add("hand TAKE of a raw node -> Invalid");
            TestContext.WriteLine("T1: " + string.Join("; ", report));
        }

        // ---------------------------------------------------------------- T2

        [Test]
        public void Collect_CarryDeposit()
        {
            var f = Make(32);
            var l = Lay(f, Ware.Log);
            var a = f.Person(0);
            SendAway(f, l.Raw.Node, a);
            // the collector on the far side of the node: 3 rings from the shelter
            var g = f.Grid;
            int start = -1;
            for (int v = 0; v < g.Count; v++) if (g.IsLand(v) && g.Distance(v, l.Raw.Node) == 1 && g.Distance(v, l.Shelter) == 3) { start = v; break; }
            Assert.GreaterOrEqual(start, 0);
            f.Place(a, start);
            var sh = Build(f, 2005, l.Shelter);
            int stock = l.Raw.Stock;
            long t0 = f.S.Tick;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, RawT(l.Raw), check: true));
            long collectTicks = f.S.Tick - t0;
            int lot = CarryLot(a, Ware.Log);
            Assert.Greater(lot, 0, "the unit is in the collector's carry");
            Assert.IsTrue(UnifiedGoods.OriginOf(f.S, lot, out var o));
            Assert.AreEqual((byte)ProduceReason.Collected, o.Reason); Assert.AreEqual(OriginSource.RawNode, o.SourceKind); Assert.AreEqual(l.Raw.Id, o.SourceId);
            Assert.AreEqual(stock - 1, l.Raw.Stock, "World.TakeRaw took one");
            Assert.AreEqual(1, f.U.Reservations.Count);
            var res = f.U.Reservations[0];
            Assert.AreEqual(sh.Id, res.Building); Assert.AreEqual(a.Id, res.Npc); Assert.AreEqual(1, res.Units);
            Assert.AreEqual(f.S.Tick - 1 + f.S.Tuning.Unification.UN3.ReserveTicks, res.Expires, 1, "expires ReserveTicks after the collection");
            var rc = f.Of<RawCollected>().Single(); var ro = f.Of<ReservationOpened>().Single();
            Assert.AreEqual(ro.Reservation, rc.Reservation); Assert.AreEqual(ControlOrigin.Fixture, rc.Origin);
            // walk to the shelter (2 steps) and deposit: time proportional to the distance
            long t1 = f.S.Tick;
            int steps = Walk(f, a, l.Shelter, 1, check: true);
            long walkTicks = f.S.Tick - t1;
            Assert.AreEqual(2, steps, "3 rings away, deposit reach 1");
            Assert.GreaterOrEqual(walkTicks, steps * f.S.Tuning.Unification.UN2.StepTicks);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, B(sh), CarryLot(a, Ware.Log), 1, check: true));
            Assert.AreEqual(0, CarryCount(a, Ware.Log)); Assert.AreEqual(1, BinCount(f, sh.Storage, Ware.Log));
            Assert.AreEqual(0, f.U.Reservations.Count, "the deposit closed the reservation");
            Assert.AreEqual(1, f.Of<Deposited>().Count());
            Assert.AreEqual(1, f.S.Population.Ledger.ProducedBy(ProduceReason.Collected, Ware.Log));
            Assert.IsEmpty(Bad(f), "ledger, Geo-2, U-C6");
            var started = f.Of<InteractionStarted>().ToList();
            Assert.AreEqual(2, started.Count); Assert.AreEqual(60, started[0].Ticks); Assert.AreEqual(10, started[1].Ticks);
            Assert.AreEqual(2, f.Of<InteractionCompleted>().Count());
            TestContext.WriteLine($"T2: collect {collectTicks} ticks (row 60), reservation {res.Units} unit to tick {res.Expires}; walk {steps} steps in {walkTicks} ticks; deposit 10 ticks; stored 1, reservations 0; Collected ledger 1");
        }

        // ---------------------------------------------------------------- T3

        [Test]
        public void Collect_StorageCap()
        {
            var f = Setup(out var a, out var b, out var l);
            var sh = Shelter(f);
            GiveBin(f, sh.Storage, Ware.Log, 9);
            int max = 0;
            void Check() { int x = Buildings.Stored(f.S, sh) + Reservations.Held(f.U, sh.Id); Assert.LessOrEqual(x, 10); max = Math.Max(max, x); Assert.IsEmpty(Bad(f)); }
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, RawT(l.Raw), check: true)); Check();
            Assert.AreEqual(MotorStatus.Full, f.Submit(f.C(Prim.Use, b, RawT(l.Raw))), "the second collector while the first reservation is open");
            // expiry: the hold lapses; the unit stays in a's carry; b now succeeds
            int lot = CarryLot(a, Ware.Log);
            int k = 0;
            while (f.U.Reservations.Count > 0 && k++ < 700) { f.Step(); Check(); }
            Assert.AreEqual(1, f.Of<ReservationExpired>().Count()); Assert.AreEqual(lot, CarryLot(a, Ware.Log), "the unit is still carried");
            Rest(f);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, b, RawT(l.Raw), check: true), "after expiry a collector succeeds"); Check();
            // b deposits: the store is full (10) and a's unit can no longer go there
            Assert.AreEqual(MotorStatus.Accepted, Use(f, b, B(sh), CarryLot(b, Ware.Log), 1)); Check();
            Assert.AreEqual(10, Buildings.Stored(f.S, sh));
            Assert.AreEqual(MotorStatus.Full, f.Submit(f.C(Prim.Use, a, B(sh), CarryLot(a, Ware.Log), 1)), "a full store refuses a deposit");
            Assert.AreEqual(MotorStatus.Full, f.Submit(f.C(Prim.Use, b, RawT(l.Raw))));
            // after a withdrawal (anyone may take), a collector succeeds again
            var c = f.Person(2); f.Place(c, l.A);
            Assert.AreEqual(MotorStatus.Accepted, Take(f, c, B(sh), quantity: 1), "a third person withdraws one");
            Assert.AreEqual(MotorStatus.Accepted, Use(f, b, RawT(l.Raw), check: true)); Check();
            TestContext.WriteLine($"T3: cap 10; first collector held the last unit (Full for the second); expiry at tick {f.Of<ReservationExpired>().First().Tick}; stored+reserved max {max} <= 10 at every checked tick");
        }

        // ---------------------------------------------------------------- T4

        [Test]
        public void Reservation_Expiry_RetainsGoods()
        {
            var f = Setup(out var a, out var b, out var l);
            var sh = Shelter(f);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, RawT(l.Raw)));
            int lot = CarryLot(a, Ware.Log);
            // interrupted and never deposits
            for (int i = 0; i < 600 && f.U.Reservations.Count > 0; i++) f.Step();
            var ex = f.Of<ReservationExpired>().Single();
            Assert.AreEqual(sh.Id, ex.Building); Assert.AreEqual(a.Id, ex.Actor); Assert.AreEqual(1, ex.Units);
            Assert.AreEqual(lot, CarryLot(a, Ware.Log), "the unit is still in the carry: nothing deleted or teleported");
            Assert.IsEmpty(Bad(f));
            // a drop is possible: the goods lie on the ground
            Rest(f);
            Assert.AreEqual(MotorStatus.Accepted, Drop(f, a, lot));
            Assert.IsTrue(f.S.Population.Lots.Any(x => x.Lot.Ware == Ware.Log && x.Node == a.Node));
            // another accessible store: a second shelter takes it with no reservation at all
            Assert.AreEqual(MotorStatus.Accepted, Take(f, a, T(TargetKind.Lot, f.S.Population.Lots.First(x => x.Lot.Ware == Ware.Log).Lot.Id)));
            var other = Build(f, 2005, At(f, a.Node, 1, l.Raw.Node, l.Shelter, l.B));
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, B(other), CarryLot(a, Ware.Log), 1), "deposit elsewhere");
            Assert.AreEqual(1, Buildings.Stored(f.S, other));
            // a destroyed destination: the reservation lapses at once; the unit stays in the carry
            Assert.AreEqual(MotorStatus.Accepted, Use(f, b, RawT(l.Raw)));
            int lb = CarryLot(b, Ware.Log);
            Assert.IsTrue(Buildings.Remove(f.S, null, sh), "the empty shelter is removed (UN4's destruction)");
            Assert.AreEqual(0, f.U.Reservations.Count); Assert.AreEqual(lb, CarryLot(b, Ware.Log));
            Assert.IsFalse(Buildings.Remove(f.S, null, other), "a store holding goods is never removed (goods are not deleted)");
            // a full destination: the deposit is refused and the goods stay carried
            GiveBin(f, other.Storage, Ware.Log, 9);
            Assert.AreEqual(MotorStatus.Full, FullOrFar(f, b, other, lb), "a full destination refuses");
            Assert.AreEqual(lb, CarryLot(b, Ware.Log));
            Assert.AreEqual(2, f.S.Population.Ledger.ProducedBy(ProduceReason.Collected, Ware.Log));
            Assert.IsEmpty(Bad(f));
            TestContext.WriteLine("T4: expiry kept the unit in the carry; drop, re-take and deposit elsewhere worked; removal of the destination lapsed the hold; a full store refused; ledger Collected 2, invariants clean");
        }

        /// <summary>The deposit of <paramref name="lot"/> at a full building, walking there first when it is out of reach.</summary>
        static MotorStatus FullOrFar(PrimitiveFixture f, Npc b, UBuilding to, int lot)
        {
            Walk(f, b, to.Node, 1);
            return f.Submit(f.C(Prim.Use, b, B(to), lot, 1));
        }

        // ---------------------------------------------------------------- T5

        [Test]
        public void EP01_TakeFromAnyContainer()
        {
            var f = Setup(out var a, out var b, out var l);
            var sh = Shelter(f);
            var hall = Build(f, 2001, At(f, l.A, 2, l.Raw.Node, l.Shelter, l.B));
            var report = new List<string>();
            // legacy owner and use-right fields set by the fixture to a household, an org and an estate: nothing reads them
            int s1 = GiveBin(f, sh.Storage, Ware.Log, 1), s2 = GiveBin(f, sh.Storage, Ware.Stone, 1);
            var bin = Goods.BinById(f.S.Population, sh.Storage);
            bin.Owner = Owner.Household(5);
            for (int i = 0; i < bin.Lots.Count; i++) { var x = bin.Lots[i]; x.Owner = i == 0 ? new Owner(OwnerKind.Org, 7) : Owner.Estate(a.Id); bin.Lots[i] = x; }
            Assert.AreEqual(MotorStatus.Accepted, Take(f, b, T(TargetKind.Lot, s1)), "a store whose legacy fields name a household and an org");
            report.Add("household/org-marked store -> Accepted");
            // a store deposited by another actor
            Assert.AreEqual(MotorStatus.Accepted, Take(f, a, T(TargetKind.Lot, s2)), "estate-marked lot");
            Assert.AreEqual(MotorStatus.Accepted, Drop(f, b, CarryLot(b, Ware.Log)), "b sets the log down (a log weighs 4 of 6)");
            bin.Owner = Owner.None;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, B(sh), CarryLot(a, Ware.Stone), 1), "a deposits");
            Assert.AreEqual(MotorStatus.Accepted, Take(f, b, B(sh), quantity: 1), "b takes what a deposited");
            report.Add("deposited by another -> Accepted");
            // the communal hall's store: deposited by a, taken by b
            Walk(f, a, hall.Node); Walk(f, b, hall.Node);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, b, B(hall), CarryLot(b, Ware.Stone), 1));
            Assert.AreEqual(MotorStatus.Accepted, Take(f, a, B(hall)), "anyone takes from the hall");
            report.Add("hall store -> Accepted");
            // only physical limits: reach, carry room, a ruined building
            int far = FarFrom(f, hall.Node);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, B(hall), CarryLot(a, Ware.Stone), 1));
            var c = f.Person(2); f.Place(c, far);
            Assert.AreEqual(MotorStatus.OutOfReach, f.Submit(f.C(Prim.Take, c, B(hall))), "out of reach");
            f.Place(c, a.Node); Give(f, c, Ware.Stone, 3); // S2b: three stones (12 of 12): another stone does not fit
            var stoneLot = Goods.BinById(f.S.Population, hall.Storage).Lots[0].Id;
            var st = f.Submit(f.C(Prim.Take, c, T(TargetKind.Lot, stoneLot)));
            Assert.AreEqual(MotorStatus.NoRoom, st, "no carry room");
            Buildings.SetCondition(f.S, hall, 0);
            Assert.AreEqual(MotorStatus.Blocked, f.Submit(f.C(Prim.Take, b, B(hall))), "a ruined building's store is Blocked");
            Assert.AreEqual(MotorStatus.Blocked, f.Submit(f.C(Prim.Take, b, T(TargetKind.Lot, stoneLot))));
            report.Add("OutOfReach, NoRoom, Blocked (ruined) only");
            // reset the legacy fields the fixture set and check: everything still has no owner
            for (int i = 0; i < bin.Lots.Count; i++) { var x = bin.Lots[i]; x.Owner = Owner.None; bin.Lots[i] = x; }
            foreach (var n in f.People()) for (int i = 0; i < n.Carry.Length; i++) { var x = n.Carry[i]; x.Owner = Owner.None; n.Carry[i] = x; }
            Assert.IsEmpty(Bad(f));
            // U-P3 static over UN3b's files
            var bad = new List<string>();
            string root = UN0RunTests.SimRoot();
            foreach (var p in Directory.GetFiles(Path.Combine(root, "Unified", "Buildings"), "*.cs").Concat(new[] { Path.Combine(root, "Unified", "Interactions", "Effects.UN3b.cs"), Path.Combine(root, "Unified", "UnifiedHooks.UN3b.cs"), Path.Combine(root, "Unified", "UnifiedState.UN3b.cs") }))
                bad.AddRange(UN0RunTests.ScanUnified(Path.GetFileName(p), File.ReadAllText(p)));
            Assert.IsEmpty(bad, "no owner, permission or right token in UN3b's code");
            TestContext.WriteLine("T5: " + string.Join("; ", report) + "; U-P3 static clean over Unified/Buildings and the UN3b partials");
        }

        // ---------------------------------------------------------------- T6

        [Test]
        public void EP02_SharedHallAndConcealedCache()
        {
            var f = Setup(out var a, out var b, out var l);
            var sh = Shelter(f);
            var hall = Build(f, 2001, At(f, l.A, 2, l.Raw.Node, l.Shelter, l.B));
            // the hall and the shelter are used by any person
            int la = Give(f, a, Ware.Stone, 1), lb = Give(f, b, Ware.Stone, 1);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, B(sh), la, 1)); Assert.AreEqual(MotorStatus.Accepted, Use(f, b, B(sh), lb, 1));
            Assert.AreEqual(2, Buildings.Stored(f.S, sh));
            // a cache: a hides a log in the shelter; c far away does not perceive the lot; nobody may veto anything
            var c = f.Person(2);
            int far = FarFrom(f, sh.Node);
            f.Place(c, far);
            int hidden = Give(f, a, Ware.Log, 1);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, B(sh), hidden, 1));
            int hiddenLot = Goods.BinById(f.S.Population, sh.Storage).Lots.First(x => x.Ware == Ware.Log).Id;
            var p = new Percept(); Percept.Encode(f.S, c.Id, ref p);
            for (int e = 0; e < p.EntityCount; e++) Assert.AreNotEqual(sh.Id, p.EntityKind[e] == SpatialKind.Building ? p.EntityId[e] : -1, "the shelter is out of c's sight");
            // a lot dropped away from sight is not perceived either; c sees it only once near
            int dropNode = l.B;
            Assert.AreEqual(MotorStatus.Accepted, Take(f, b, T(TargetKind.Lot, Goods.BinById(f.S.Population, sh.Storage).Lots.First(x => x.Ware == Ware.Stone).Id), quantity: 1));
            int dropped = CarryLot(b, Ware.Stone);
            Assert.AreEqual(MotorStatus.Accepted, Drop(f, b, dropped));
            int groundLot = f.S.Population.Lots.First(x => x.Node == b.Node).Lot.Id;
            Percept.Encode(f.S, c.Id, ref p);
            Assert.IsFalse(Enumerable.Range(0, p.EntityCount).Any(e => p.EntityKind[e] == SpatialKind.Lot && p.EntityId[e] == groundLot), "not perceived from afar");
            f.Place(c, At(f, b.Node, 1, l.Raw.Node, l.Shelter));
            Percept.Encode(f.S, c.Id, ref p);
            Assert.IsTrue(Enumerable.Range(0, p.EntityCount).Any(e => p.EntityKind[e] == SpatialKind.Lot && p.EntityId[e] == groundLot), "perceived once near");
            // no owner-based veto: c, a stranger to a's cache, takes the hidden log
            Walk(f, c, sh.Node);
            Assert.AreEqual(MotorStatus.Accepted, Take(f, c, T(TargetKind.Lot, hiddenLot)), "no owner-based extraction veto");
            // a full or expired destination retains the real goods: collect, let the hold lapse, then the store fills
            Walk(f, a, l.Raw.Node);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, RawT(l.Raw)));
            int unit = CarryLot(a, Ware.Log);
            for (int i = 0; i < 700 && f.U.Reservations.Count > 0; i++) f.Step();
            GiveBin(f, sh.Storage, Ware.Log, 10 - Buildings.Stored(f.S, sh));
            Rest(f);
            Walk(f, a, sh.Node);
            Assert.AreEqual(MotorStatus.Full, f.Submit(f.C(Prim.Use, a, B(sh), unit, 1)));
            Assert.AreEqual(unit, CarryLot(a, Ware.Log), "the real goods stay with the collector");
            // the hall: any person deposits and takes
            Walk(f, a, hall.Node); Walk(f, b, hall.Node);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, B(hall), unit, 1));
            Assert.AreEqual(MotorStatus.Accepted, Take(f, b, B(hall), quantity: 1));
            Assert.IsEmpty(Bad(f));
            TestContext.WriteLine("T6: two persons used the shelter and the hall; the cache was not perceived from afar (Percept), a dropped lot only once near; a stranger took the cached log; a full store after expiry left the unit carried");
        }

        // ---------------------------------------------------------------- T15

        [Test]
        public void Building_Invariants_UC6()
        {
            var f = Setup(out var a, out var b, out var l);
            var sh = Shelter(f);
            var hall = Build(f, 2001, At(f, l.A, 2, l.Raw.Node, l.Shelter, l.B));
            Assert.IsEmpty(Bad(f));
            // over-fill a store (11 in 10)
            int lot = GiveBin(f, sh.Storage, Ware.Log, 11);
            Assert.IsTrue(Bad(f).Any(x => x.StartsWith("Unif-5")), "over-filled store");
            Goods.Consume(f.S, null, Holder.Bin(sh.Storage), lot, 11, ConsumeReason.Wear, 0);
            Assert.IsEmpty(Bad(f));
            // over-book: 10 stored and a reservation
            int lot2 = GiveBin(f, sh.Storage, Ware.Log, 10);
            Reservations.Open(f.S, null, sh.Id, a.Id, 1);
            Assert.IsTrue(Bad(f).Any(x => x.StartsWith("Unif-5")), "over-booked store");
            Reservations.Consume(f.S, sh.Id, a.Id, 1);
            Assert.IsEmpty(Bad(f));
            // an expired reservation left open
            Goods.Consume(f.S, null, Holder.Bin(sh.Storage), lot2, 10, ConsumeReason.Wear, 0);
            Reservations.Open(f.S, null, sh.Id, a.Id, 1);
            var r = f.U.Reservations[0]; r.Expires = f.S.Tick - 1; f.U.Reservations[0] = r;
            Assert.IsTrue(Bad(f).Any(x => x.StartsWith("U-C6")), "an expired reservation left open");
            f.Step();
            Assert.AreEqual(0, f.U.Reservations.Count, "the interaction tick expires it");
            Assert.IsEmpty(Bad(f));
            // more sleepers than spots (the shelter's place count is data-defined: 2 in legacy rows, 4 for L1 shelters under R90.5)
            int spots = Occupancy.TotalSpots(f.S, sh);
            Assert.Greater(f.People().Count(), spots, "enough people to over-fill the shelter");
            foreach (var n in f.People().Take(spots + 1))
            {
                var rec = new OccupancyRec { Npc = n.Id, Building = sh.Id, Spot = (byte)sh.Occupants.Count, Period = 100, Next = f.S.Tick + 100 };
                f.U.Occupancy.Add(rec); sh.Occupants.Add(n.Id); f.Rec(n).Occupying = sh.Id;
            }
            f.U.Occupancy.Sort((x, y) => x.Npc.CompareTo(y.Npc)); sh.Occupants.Sort();
            Assert.IsTrue(Bad(f).Any(x => x.StartsWith("Unif-6")), "more sleepers than spots");
            foreach (var n in f.People().Take(spots + 1)) Occupancy.Leave(f.S, null, n.Id, ControlOrigin.Fixture);
            Assert.IsEmpty(Bad(f));
            // a fixture beyond the slots (S2b / R95 c: the level-1 shelter has one)
            GiveBin(f, sh.Fixtures, Ware.Stool, 1);
            GiveBin(f, sh.Fixtures, Ware.Stool, 1);
            Assert.IsTrue(Bad(f).Any(x => x.StartsWith("Building_NoOverCapacity")), "a fixture in a level with no slots");
            TestContext.WriteLine("T15: over-fill, over-book, expired-open, three sleepers on two spots and a fixture beyond its slots were each caught (Unif-5, U-C6, Unif-6, Building_NoOverCapacity)");
        }

        // ---------------------------------------------------------------- T16

        [Test]
        public void UN3b_NoTitle()
        {
            var f = UN3bScenes.Busy(out var people, out var stream);
            UN3bScenes.Play(f, stream, ControlOrigin.Fixture, 400);
            // legacy owner fields pre-set at every goods entry: an owned produce, an owned bin, an OwnerRule move (unified Goods ignores them all)
            int owned = Goods.Produce(f.S, null, Holder.Carry(people[0].Id), Ware.Stone, 1, 0, 0, Owner.Household(5), ProduceReason.Placed, 0, 0);
            int ownedBin = Goods.NewBin(f.S, BinKind.HouseholdStore, Owner.Household(5), people[0].Node, 0);
            Goods.Move(f.S, null, Holder.Carry(people[0].Id), owned, 1, Holder.Bin(ownedBin), MoveReason.Deposit, people[0].Id, OwnerRule.Set, Owner.Npc(people[1].Id));
            Assert.IsTrue(Goods.BinById(f.S.Population, ownedBin).Owner.IsNone);
            int days = 10;
            long until = (long)days * SimCalendar.Of(f.S).TicksPerDay;
            while (f.S.Tick < until) { f.Step(); if (f.S.Tick % 600 == 0) Assert.IsEmpty(Bad(f), "tick " + f.S.Tick); }
            foreach (var n in f.S.Population.Npcs) foreach (var x in n.Carry) if (!x.Empty) Assert.IsTrue(x.Owner.IsNone);
            foreach (var x in f.S.Population.Lots) Assert.IsTrue(x.Lot.Owner.IsNone);
            foreach (var x in f.S.Population.Bins) { Assert.IsTrue(x.Owner.IsNone); foreach (var y in x.Lots) Assert.IsTrue(y.Owner.IsNone); }
            Assert.AreEqual(0, f.Events.Count(e => e is OwnershipChanged), "no OwnershipChanged");
            Assert.AreEqual(0, f.Events.Count(e => e.GetType().Name == "TheftCommitted" || e.GetType().Name.Contains("UseRight")), "no theft or use-right event");
            var kinds = f.Events.OfType<InteractionCompleted>().Select(e => e.Target).Distinct().Count();
            Assert.Greater(f.Of<RawCollected>().Count() + f.Of<RecipeCompleted>().Count() + f.Of<FixtureInstalled>().Count(), 0);
            TestContext.WriteLine($"T16: {days} days ({f.S.Tick} ticks) after collect, deposit, fuel, input, recipe, install and occupy, with legacy owners passed to Produce, NewBin and an OwnerRule move: every Owner None, OwnershipChanged 0, theft/use-right 0; interactions completed {f.Of<InteractionCompleted>().Count()}");
        }
    }
}
