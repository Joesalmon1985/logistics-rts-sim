using System;
using System.Collections.Generic;
using God.Sim.Population;

namespace God.Sim.Unified.Measure
{
    /// <summary>
    /// UN8a CF-02 (amendment 7): one contested-resource layout: how many persons are measured (2-4), how many scarce goods (1-2),
    /// the game seed and the layout seed (positions). Held-out seeds and layouts are simply values the trainer never saw.
    /// </summary>
    public struct ContestLayout
    {
        public ulong Seed;
        public int Layout;
        public int Persons;
        public int Goods;

        public ContestLayout(ulong seed, int layout, int persons = 2, int goods = 1) { Seed = seed; Layout = layout; Persons = persons; Goods = goods; }
        public override string ToString() => $"seed {Seed} layout {Layout} ({Persons} persons, {Goods} goods)";
    }

    /// <summary>
    /// A way of choosing the measured persons' controls in a CF-02 episode. An arm only decides primitive controls; the harness submits
    /// them through <see cref="Motor.Submit"/> like every origin. <see cref="Mechanical"/> marks a scripted fixture arm: its numbers
    /// measure the recorders and the physics, never behaviour, and every report says so.
    /// </summary>
    public interface IContestArm
    {
        string Name { get; }
        bool Mechanical { get; }
        ControlOrigin Origin { get; }
        /// <summary>A new episode: the measured persons (ascending id) and the contested node.</summary>
        void Begin(IReadOnlyList<int> persons, int contestNode);
        /// <summary>The next control for an idle, awake, living person; false = do nothing this tick.</summary>
        bool Decide(GodState s, int actor, Rng rng, out PrimitiveControl c);
    }

    /// <summary>One recorded episode: the measured persons, the contested node, every event and a per-tick position trace.</summary>
    public sealed class ContestEpisode
    {
        public string Arm;
        public bool Mechanical;
        public ContestLayout Layout;
        public int ContestNode;
        public int Ticks;
        /// <summary>The lattice of the episode's world (distances in the recorders).</summary>
        public NodeGrid Grid;
        public List<int> Persons = new List<int>();
        public List<SimEvent> Events = new List<SimEvent>();
        /// <summary>(tick, person, node) for every measured person each tick (observation log of the harness, not sim state).</summary>
        public List<(long tick, int npc, int node)> Trace = new List<(long, int, int)>();
    }

    /// <summary>
    /// UN8a CF-02 harness (spec 5.8): builds a contested-resource encounter in a unified game (the people's founder packs set down and
    /// cleared, the measured persons placed around one contested node by the layout seed, everyone else far away, one or two scarce
    /// goods at the node), runs an arm for a number of ticks and returns the episode. Test and runner side only: nothing in the sim's
    /// tick reads it, and it asserts nothing about what the arm does.
    /// </summary>
    public static class ContestHarness
    {
        /// <summary>The scarce good of the layouts (a forage food: anyone may want it).</summary>
        public const Ware ScarceWare = Ware.Mushroom;

        public static GodSim Build(in ContestLayout l, out int contestNode, out List<int> persons)
        {
            var t = new SimTuning();
            t.Unification.Enabled = 1;
            int perFaction = Math.Max(1, (l.Persons + 1) / 2);
            var setup = new GameSetup(l.Seed, GameSetup.NoHuman, 2) { Population = true, StartNpcsPerFaction = perFaction, Victory = VictorySpec.SandboxOnly() };
            var sim = GodSim.Create(setup, t);
            var s = sim.State;
            var ev = new EventBuffer { CurrentTick = s.Tick };
            var people = new List<Npc>();
            foreach (var n in s.Population.Npcs) if (Bodies.IsLivingPerson(n)) people.Add(n);
            people.Sort((a, b) => a.Id.CompareTo(b.Id));
            foreach (var n in people)
                for (int i = 0; i < n.Carry.Length; i++)
                    if (!n.Carry[i].Empty) Goods.Move(s, ev, Holder.Carry(n.Id), n.Carry[i].Id, n.Carry[i].Count, Holder.Ground(n.Node), MoveReason.Drop, n.Id);
            while (s.Population.Lots.Count > 0)
            {
                var g = s.Population.Lots[0];
                if (!Goods.Consume(s, ev, Holder.Ground(g.Node), g.Lot.Id, g.Lot.Count, ConsumeReason.Wear, 0)) break;
            }
            var grid = s.Territory.Grid;
            var rng = new Rng(l.Seed).Fork("contest-layout", l.Layout);
            var interior = new List<int>();
            for (int v = 0; v < grid.Count; v++)
            {
                if (!grid.IsLand(v)) continue;
                bool ok = true;
                for (int d = 0; d < 6 && ok; d++) { int nb = grid.Neighbour(v, d); ok = nb >= 0 && grid.IsLand(nb); }
                if (ok) interior.Add(v);
            }
            contestNode = interior[interior.Count / 4 + rng.NextInt(Math.Max(1, interior.Count / 2))];
            int far = -1, fd = -1;
            for (int v = 0; v < grid.Count; v++) if (grid.IsLand(v) && grid.Distance(v, contestNode) > fd) { fd = grid.Distance(v, contestNode); far = v; }
            persons = new List<int>();
            var used = new List<int> { contestNode };
            for (int i = 0; i < people.Count; i++)
            {
                var n = people[i];
                int node = far;
                if (i < l.Persons)
                {
                    persons.Add(n.Id);
                    for (int tries = 0; tries < 200; tries++)
                    {
                        int cand = interior[rng.NextInt(interior.Count)];
                        int d = grid.Distance(cand, contestNode);
                        if (d >= 1 && d <= 4 && !used.Contains(cand)) { node = cand; break; }
                    }
                    used.Add(node);
                }
                n.Node = node; n.Path = null; n.PathGoal = -1;
                s.Unification.PersonOrNew(n.Id).Facing = (byte)rng.NextInt(6);
            }
            s.Population.IndexDirty = true;
            for (int k = 0; k < Math.Max(1, l.Goods); k++)
            {
                int at = k == 0 ? contestNode : grid.Neighbour(contestNode, rng.NextInt(6));
                Goods.Produce(s, ev, Holder.Ground(at), ScarceWare, 1, 1000, 0, Owner.None, ProduceReason.Placed, 0, 0);
            }
            s.Unification.Index.Reset();
            return sim;
        }

        /// <summary>Runs one episode of <paramref name="ticks"/> ticks with <paramref name="arm"/> deciding for the measured persons.</summary>
        public static ContestEpisode Run(IContestArm arm, in ContestLayout layout, int ticks)
        {
            var sim = Build(layout, out int node, out var persons);
            var s = sim.State;
            var e = new ContestEpisode { Arm = arm.Name, Mechanical = arm.Mechanical, Layout = layout, ContestNode = node, Ticks = ticks, Persons = persons, Grid = s.Territory.Grid };
            arm.Begin(persons, node);
            var ev = new EventBuffer();
            var root = new Rng(layout.Seed ^ 0xC0F2UL);
            var rng = new Rng();
            for (int t = 0; t < ticks; t++)
            {
                ev.CurrentTick = s.Tick;
                foreach (int id in persons)
                {
                    var n = s.Population.Find(id);
                    if (n == null || !n.Alive || n.Action.Asleep || Motor.Busy(s, id)) continue;
                    rng.SetToFork(root, arm.Name, id, s.Tick);
                    if (arm.Decide(s, id, rng, out var c)) { c.Actor = id; Motor.Submit(s, ev, in c, arm.Origin); }
                }
                ev.DrainInto(e.Events);
                sim.Step();
                sim.DrainInto(e.Events);
                foreach (int id in persons) { var n = s.Population.Find(id); if (n != null) e.Trace.Add((s.Tick, id, n.Node)); }
            }
            return e;
        }

        /// <summary>Runs every layout with every arm; the episodes in (arm, layout) order.</summary>
        public static List<ContestEpisode> RunAll(IReadOnlyList<IContestArm> arms, IReadOnlyList<ContestLayout> layouts, int ticks)
        {
            var all = new List<ContestEpisode>();
            foreach (var a in arms) foreach (var l in layouts) all.Add(Run(a, l, ticks));
            return all;
        }

        /// <summary>The neighbour direction of <paramref name="from"/> that brings a body nearest to (or, with <paramref name="away"/>, farthest from) <paramref name="goal"/>.</summary>
        public static int DirectionTowards(GodState s, int from, int goal, bool away)
        {
            var g = s.Territory.Grid;
            int best = -1, bd = away ? -1 : int.MaxValue;
            for (int d = 0; d < 6; d++)
            {
                int n = g.Neighbour(from, d);
                if (n < 0 || !Motor.Passable(s, n)) continue;
                int dist = g.Distance(n, goal);
                if (away ? dist > bd : dist < bd) { bd = dist; best = d; }
            }
            return best;
        }

        /// <summary>The control that turns towards direction <paramref name="dir"/>, or steps forward when already facing it.</summary>
        public static PrimitiveControl Move(GodState s, int actor, int dir)
        {
            var u = s.Unification.PersonOf(actor);
            if (dir < 0) return new PrimitiveControl { Control = Prim.Wait };
            if (u.Facing == dir) return new PrimitiveControl { Control = Prim.StepForward };
            int right = (dir - u.Facing + 6) % 6;
            return new PrimitiveControl { Control = right <= 3 ? Prim.TurnRight : Prim.TurnLeft };
        }
    }
}
