using System;
using System.Collections.Generic;
using System.Linq;
using God.Sim;
using God.Sim.Learning;
using God.Sim.Population;
using God.Sim.Unified;
using NUnit.Framework;
using TargetKind = God.Sim.Unified.TargetKind;
using UBuilding = God.Sim.Unified.Building;

namespace God.Runner.Tests.Support
{
    /// <summary>
    /// UN3b test helpers over <see cref="PrimitiveFixture"/>: a raw node with a layout of nearby nodes, declared materialisation
    /// (the books move with the stock, so Geo-1/Geo-2 hold), buildings through <see cref="Buildings.Create"/>, and scripted primitive
    /// streams (USE, TAKE, turns and steps). Labelled fixture mechanics: nothing here is autonomous behaviour.
    /// </summary>
    internal static class UN3bWorld
    {
        public static TargetRef T(TargetKind k, int id) => new TargetRef(k, id);

        /// <summary>A stub unified world; <paramref name="carry"/> &gt; 0 sets the carry weight (furnishings weigh up to 15; the default carry is 6).</summary>
        public static PrimitiveFixture Make(ulong seed = 31, int perFaction = 3, int carry = 0)
        {
            var f = PrimitiveFixture.Create(seed, perFaction, t => { if (carry > 0) { t.Population.CarryWeight = carry; t.Unification.UN5.CarryStrength = carry; } });
            Rest(f);
            return f;
        }

        /// <summary>Everyone rested and fed (test setup on the bodies, so a long fixture never collapses asleep).</summary>
        public static void Rest(PrimitiveFixture f)
        {
            foreach (var n in f.People())
            {
                if (n.Action.Asleep) Motor.Interrupt(f.S, null, n.Id, InterruptReason.Divine); // woken (fixture setup)
                n.Drives[Drive.Fatigue] = 100000; n.Drives[Drive.Hunger] = 100000;
            }
        }

        /// <summary>Declared goods (reason Placed) that keep (spoil day -1; the fixture's own helpers use day 0, which spoils at the first day's end).</summary>
        public static int Give(PrimitiveFixture f, Npc n, Ware w, int count = 1)
        {
            int lot = Goods.Produce(f.S, null, Holder.Carry(n.Id), w, count, -1, 0, Owner.None, ProduceReason.Placed, 0, 0);
            Assert.Greater(lot, 0, "room in the carry for " + w);
            return lot;
        }

        public static int GiveBin(PrimitiveFixture f, int bin, Ware w, int count = 1)
        {
            int lot = Goods.Produce(f.S, null, Holder.Bin(bin), w, count, -1, 0, Owner.None, ProduceReason.Placed, 0, 0);
            Assert.Greater(lot, 0);
            return lot;
        }

        public static bool Interior(PrimitiveFixture f, int v, int ring = 3)
        {
            var g = f.Grid;
            for (int x = 0; x < g.Count; x++) if (g.Distance(x, v) <= ring && !g.IsLand(x)) return false;
            return g.IsLand(v);
        }

        /// <summary>The first raw node of a ware deep enough inland that every node within 3 is land.</summary>
        public static RawNode Raw(PrimitiveFixture f, Ware w)
        {
            var r = f.U.RawNodes.FirstOrDefault(x => x.Kind == 0 && x.Ware == (short)w && Interior(f, x.Node)); // P2-1: a primary node (Materialise books its hex)
            Assert.IsNotNull(r, "an inland raw node of " + w);
            return r;
        }

        /// <summary>Declared materialisation (as the dice allowance would): stock and the hex books move together.</summary>
        public static void Materialise(PrimitiveFixture f, RawNode r, int n)
        {
            n = Math.Min(n, r.Cap - r.Stock);
            r.Stock += n;
            var sup = World.SupplyOf(f.U, r.Hex);
            sup.MaterialisedEver += n; sup.IssuedEver += n;
        }

        /// <summary>A land node at exactly distance <paramref name="d"/> from <paramref name="from"/>, not among <paramref name="avoid"/> nor on a building.</summary>
        public static int At(PrimitiveFixture f, int from, int d, params int[] avoid)
        {
            var g = f.Grid;
            for (int x = 0; x < g.Count; x++)
                if (g.IsLand(x) && g.Distance(x, from) == d && !avoid.Contains(x) && Motor.Passable(f.S, x)) return x;
            Assert.Fail("no node at " + d + " from " + from); return -1;
        }

        /// <summary>A passable land node at distance 1 from both nodes (not one of them).</summary>
        public static int Between(PrimitiveFixture f, int x, int y, params int[] avoid)
        {
            var g = f.Grid;
            for (int v = 0; v < g.Count; v++)
                if (g.IsLand(v) && v != x && v != y && g.Distance(v, x) == 1 && g.Distance(v, y) == 1 && !avoid.Contains(v) && Motor.Passable(f.S, v)) return v;
            Assert.Fail("no common neighbour of " + x + " and " + y); return -1;
        }

        public static int FarFrom(PrimitiveFixture f, int v)
        {
            var g = f.Grid; int best = -1, bd = -1;
            for (int x = 0; x < g.Count; x++) if (g.IsLand(x) && g.Distance(x, v) > bd) { bd = g.Distance(x, v); best = x; }
            return best;
        }

        /// <summary>Every person but <paramref name="keep"/> far from <paramref name="v"/>.</summary>
        public static void SendAway(PrimitiveFixture f, int v, params Npc[] keep)
        {
            int far = FarFrom(f, v);
            foreach (var n in f.People()) if (!keep.Contains(n)) f.Place(n, far);
        }

        public static UBuilding Build(PrimitiveFixture f, ushort cat, int node, byte level = 1)
        {
            var b = Buildings.Create(f.S, null, cat, level, node, 0, 0, null, f.S.Tick);
            f.U.Index.Reset();
            return b;
        }

        /// <summary>USE: submits; when accepted, runs until the body is idle (checking the invariants every tick when asked); returns the final status.</summary>
        public static MotorStatus Use(PrimitiveFixture f, Npc a, TargetRef t, int src = 0, byte slot = 0, ushort design = 0, bool check = false)
        {
            var c = f.C(Prim.Use, a, t, src, slot); c.Design = design;
            var st = f.Submit(c);
            if (st != MotorStatus.Accepted) return st;
            Run(f, a, check);
            return f.Rec(a).LastResult;
        }

        public static MotorStatus Take(PrimitiveFixture f, Npc a, TargetRef t, bool check = false, short quantity = 0)
        {
            var c = f.C(Prim.Take, a, t); c.Quantity = quantity;
            var st = f.Submit(c);
            if (st == MotorStatus.Accepted) Run(f, a, check);
            return st;
        }

        public static MotorStatus Drop(PrimitiveFixture f, Npc a, int lot)
        {
            var st = f.Submit(f.C(Prim.Drop, a, default, lot));
            if (st == MotorStatus.Accepted) Run(f, a, false);
            return st;
        }

        public static void Run(PrimitiveFixture f, Npc a, bool check)
        {
            int k = 0;
            while (Motor.Busy(f.S, a.Id) && k++ < 5000)
            {
                f.Step();
                if (check) Assert.IsEmpty(SimInvariants.Check(f.S), "invariants at tick " + f.S.Tick);
            }
        }

        /// <summary>Walks with turns and forward steps along a shortest passable path (breadth-first, ties by direction) until within <paramref name="within"/> of <paramref name="goal"/>; returns the steps taken.</summary>
        public static int Walk(PrimitiveFixture f, Npc a, int goal, int within = 1, bool check = false)
        {
            var g = f.Grid;
            if (g.Distance(a.Node, goal) <= within) return 0;
            var prev = new Dictionary<int, int> { [a.Node] = -1 };
            var q = new Queue<int>(); q.Enqueue(a.Node);
            int end = -1;
            while (q.Count > 0 && end < 0)
            {
                int v = q.Dequeue();
                for (int dir = 0; dir < 6; dir++)
                {
                    int n = g.Neighbour(v, dir);
                    if (n < 0 || prev.ContainsKey(n) || !Motor.Passable(f.S, n)) continue;
                    prev[n] = v;
                    if (g.Distance(n, goal) <= within) { end = n; break; }
                    q.Enqueue(n);
                }
            }
            Assert.GreaterOrEqual(end, 0, "a passable path to " + goal);
            var path = new List<int>();
            for (int v = end; v != a.Node; v = prev[v]) path.Add(v);
            path.Reverse();
            foreach (int next in path)
            {
                int dir = -1;
                for (int d = 0; d < 6; d++) if (g.Neighbour(a.Node, d) == next) dir = d;
                while (f.Rec(a).Facing != dir) { Assert.AreEqual(MotorStatus.Accepted, f.Submit(f.C(Prim.TurnRight, a))); Run(f, a, check); }
                Assert.AreEqual(MotorStatus.Accepted, f.Submit(f.C(Prim.StepForward, a)));
                Run(f, a, check);
                Assert.AreEqual(next, a.Node, "stepped");
            }
            return path.Count;
        }

        public static int CarryLot(Npc a, Ware w) { foreach (var l in a.Carry) if (!l.Empty && l.Ware == w) return l.Id; return 0; }
        public static int CarryCount(Npc a, Ware w) { int n = 0; foreach (var l in a.Carry) if (!l.Empty && l.Ware == w) n += l.Count; return n; }

        public static int BinCount(PrimitiveFixture f, int bin, Ware w = Ware.None)
        {
            var b = Goods.BinById(f.S.Population, bin);
            if (b == null) return 0;
            int n = 0;
            foreach (var l in b.Lots) if (!l.Empty && (w == Ware.None || l.Ware == w)) n += l.Count;
            return n;
        }

        public static List<string> Bad(PrimitiveFixture f) => SimInvariants.Check(f.S);

        /// <summary>A collection layout: raw node r (stocked), shelter node, collector node (adjacent to both), a second collector node (adjacent to the raw node).</summary>
        public struct Layout { public RawNode Raw; public int Shelter, A, B; }

        public static Layout Lay(PrimitiveFixture f, Ware w, int stock = 6)
        {
            var r = Raw(f, w);
            Materialise(f, r, stock);
            var g = f.Grid;
            for (int sh = 0; sh < g.Count; sh++)
            {
                if (!g.IsLand(sh) || g.Distance(sh, r.Node) != 2 || !Motor.Passable(f.S, sh) || f.U.RawNodes.Any(x => x.Node == sh)) continue;
                var common = new List<int>();
                for (int v = 0; v < g.Count; v++)
                    if (g.IsLand(v) && g.Distance(v, r.Node) == 1 && g.Distance(v, sh) == 1 && Motor.Passable(f.S, v)) common.Add(v);
                if (common.Count >= 2) return new Layout { Raw = r, Shelter = sh, A = common[0], B = common[1] };
            }
            Assert.Fail("no layout"); return default;
        }

        public static int ShelterOf(Ware w)
        {
            switch (w)
            {
                case Ware.Log: return 2005;
                case Ware.Stone: return 2006;
                case Ware.Fish: return 2002;
                case Ware.Clay: return 2051;
                case Ware.Sheep: return 2052;
                case Ware.Hay: return 2053;
                default: return 0;
            }
        }
    }
}
