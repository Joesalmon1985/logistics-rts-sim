using God.Sim.Population;

namespace God.Sim.Unified.Measure
{
    /// <summary>
    /// The baseline arm until UN6 lands an untrained network: a uniformly random choice among the physically legal options of every
    /// head (<see cref="Motor.Legal"/>), from the person's own perception. Labelled "random-legal (untrained stand-in)" in reports.
    /// Not a strategy: it never looks at who anyone is or what happened.
    /// </summary>
    public sealed class RandomLegalArm : IContestArm
    {
        private Percept _p;
        public string Name => "random-legal";
        public bool Mechanical => false;
        public ControlOrigin Origin => ControlOrigin.Policy;
        public void Begin(System.Collections.Generic.IReadOnlyList<int> persons, int contestNode) { }

        public bool Decide(GodState s, int actor, Rng rng, out PrimitiveControl c)
        {
            c = default;
            Percept.Encode(s, actor, ref _p);
            var m = default(ActMask);
            Motor.Legal(s, actor, in _p, ref m);
            int control = Pick(m.Control & ~1UL, 13, rng);
            if (control <= 0) return false;
            c.Control = (Prim)control;
            int target = Pick(m.Target, ActSchema.Heads[1].Length, rng);
            c.Target = target >= 0 ? Percept.TargetOf(in _p, target) : TargetRef.None;
            int source = Pick(m.Source, ActSchema.Heads[2].Length, rng);
            c.SourceLot = source >= 0 ? Percept.SourceOf(in _p, source) : 0;
            if (c.Control == Prim.Gesture) { int g = Pick(m.Gesture & ~1UL, 32, rng); c.Gesture = (byte)(g > 0 ? g : 0); if (g <= 0) return false; }
            return true;
        }

        private static int Pick(ulong bits, int size, Rng rng)
        {
            int n = 0;
            for (int i = 0; i < size && i < 64; i++) if ((bits & (1UL << i)) != 0) n++;
            if (n == 0) return -1;
            int k = rng.NextInt(n);
            for (int i = 0; i < size && i < 64; i++) if ((bits & (1UL << i)) != 0 && k-- == 0) return i;
            return -1;
        }
    }

    /// <summary>
    /// An arm around any <see cref="IPrimitivePolicy"/> (UN6's untrained, frozen or trained inference, plugged in by UN6t-b): the same
    /// perception, observation vector, legality mask and person brain state the live game uses.
    /// </summary>
    public sealed class PolicyArm : IContestArm
    {
        private readonly IPrimitivePolicy _policy;
        private Percept _p;
        private short[] _obs;
        public string Name { get; }
        public bool Mechanical => false;
        public ControlOrigin Origin => ControlOrigin.Policy;

        public PolicyArm(string name, IPrimitivePolicy policy) { Name = name; _policy = policy; }
        public void Begin(System.Collections.Generic.IReadOnlyList<int> persons, int contestNode) { }

        public bool Decide(GodState s, int actor, Rng rng, out PrimitiveControl c)
        {
            Percept.Encode(s, actor, ref _p);
            if (_obs == null) _obs = new short[ObsSchema.Length];
            Percept.ToVector(in _p, _obs);
            var m = default(ActMask);
            Motor.Legal(s, actor, in _p, ref m);
            var b = s.Unification.PersonOf(actor).Brain;
            c = _policy.Decide(in _p, _obs, ref b, in m, ref rng);
            return c.Control != Prim.None;
        }
    }

    /// <summary>
    /// MECHANICAL fixture arm (scripted; never presented as behaviour): the first measured person goes to the contested node and
    /// strikes any person in reach; the second goes to the node and strikes back once at whoever struck it last; any other person
    /// steps away from a strike it remembers. It exists to exercise the recorders and the physics end to end.
    /// </summary>
    public sealed class ScriptedContestArm : IContestArm
    {
        private int[] _order = new int[0];
        private int _node;
        private readonly StrikeMemory[] _mem = new StrikeMemory[16];
        public string Name => "scripted-fixture";
        public bool Mechanical => true;
        public ControlOrigin Origin => ControlOrigin.Fixture;

        public void Begin(System.Collections.Generic.IReadOnlyList<int> persons, int contestNode)
        {
            _order = new int[persons.Count]; for (int i = 0; i < _order.Length; i++) _order[i] = persons[i];
            _node = contestNode;
        }

        public bool Decide(GodState s, int actor, Rng rng, out PrimitiveControl c)
        {
            c = default;
            int role = System.Array.IndexOf(_order, actor);
            var me = s.Population.Find(actor);
            var g = s.Territory.Grid;
            int k = Strikes.MemoriesOf(s, actor, _mem);
            int lastStruckBy = 0; long lastTick = -1;
            for (int i = 0; i < k; i++) if (_mem[i].Role == StrikeRole.Victim && _mem[i].Actor != 0 && _mem[i].Tick > lastTick) { lastTick = _mem[i].Tick; lastStruckBy = _mem[i].Actor; }
            if (role == 0)
            {
                foreach (int o in _order)
                {
                    var t = s.Population.Find(o);
                    if (o != actor && t != null && t.Alive && g.Distance(me.Node, t.Node) <= ConflictRows.StrikeReach)
                    { c = new PrimitiveControl { Control = Prim.Use, Target = new TargetRef(TargetKind.Npc, o) }; return true; }
                }
                if (me.Node == _node) return false;
                c = ContestHarness.Move(s, actor, ContestHarness.DirectionTowards(s, me.Node, _node, false)); return true;
            }
            if (role == 1)
            {
                var t = lastStruckBy != 0 ? s.Population.Find(lastStruckBy) : null;
                bool answered = false;
                for (int i = 0; i < k; i++) if (_mem[i].Role == StrikeRole.Actor && _mem[i].Victim == lastStruckBy && _mem[i].Tick >= lastTick) answered = true;
                if (t != null && t.Alive && !answered && g.Distance(me.Node, t.Node) <= ConflictRows.StrikeReach)
                { c = new PrimitiveControl { Control = Prim.Use, Target = new TargetRef(TargetKind.Npc, t.Id) }; return true; }
                if (g.Distance(me.Node, _node) <= 1) return false;
                c = ContestHarness.Move(s, actor, ContestHarness.DirectionTowards(s, me.Node, _node, false)); return true;
            }
            // others: away from the last strike they remember (as victim or witness)
            int from = 0; long ft = -1;
            for (int i = 0; i < k; i++) if (_mem[i].Role != StrikeRole.Actor && _mem[i].Tick > ft) { ft = _mem[i].Tick; from = _mem[i].Actor != 0 ? _mem[i].Actor : _mem[i].Victim; }
            var f = from != 0 ? s.Population.Find(from) : null;
            if (f == null || g.Distance(me.Node, f.Node) >= 4) return false;
            c = ContestHarness.Move(s, actor, ContestHarness.DirectionTowards(s, me.Node, f.Node, true));
            return true;
        }
    }
}
