using God.Sim.Divinity;
using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// UN9 (contracts 23.15, UN9 spec 5.7): the labelled goal driver of a compelled body in a unified game. A divine compulsion names
    /// an act and a target (<see cref="ControlEntry"/>); the driver turns it, one decision at a time, into one of the twelve primitive
    /// controls and submits it through the one executor (<see cref="Motor.Submit"/>) with origin <see cref="ControlOrigin.Compelled"/>,
    /// exactly as a policy, a possessed body or a fixture would. It never moves a body itself and never paths: each step is the
    /// locally best lattice neighbour toward (or away from) the goal node, which a person standing there perceives; a step the motor
    /// refused (<see cref="MotorStatus.Blocked"/>) is avoided on the next decision. No <c>NodePather</c>, no truth query, no title.
    /// <para>Acts with a physical meaning the primitives express directly: <c>MoveTo</c>, <c>Approach</c>, <c>Inspect</c> (step toward
    /// <c>Target.Node</c> until within <c>Target.Radius</c>), <c>Retreat</c> (step away), <c>Sleep</c> (SLEEP), <c>Drop</c> (DROP the
    /// first carried lot). Every other act (gather, take, give, eat, work, construct, trade, attack ...) needs a chosen interaction
    /// that only a brain makes: the compelled body WAITs (recorded as a UN9 default; no scripted economic act is added).</para>
    /// <para>Facing convention (an assumption UN2 confirms or adapts here only): facing sector <c>f</c> is the bearing of the lattice
    /// neighbour in <see cref="NodeGrid.DI"/>/<see cref="NodeGrid.DJ"/> direction <c>f</c>, which is the F1 heading convention (sector 0
    /// north = board +Z, then clockwise in 60 degree steps); <c>TurnRight</c> is <c>f + 1</c>, <c>TurnLeft</c> <c>f - 1</c>. Integer only,
    /// O(1) per compelled person per decision, no allocation.</para>
    /// </summary>
    public static class CompulsionDriver
    {
        /// <summary>True when the driver decides for this body this tick (a unified game, a compelled body): UN6 skips its decision then.</summary>
        public static bool Drives(GodState s, Npc npc) =>
            Unified.On(s) && s.Divinity != null && npc != null && npc.Alive && Control.EntryOf(s, npc.Id).Kind == ControlKind.Compelled;

        /// <summary>The person tick slot (UnifiedHooks.PersonTickUN9): one submission when the body is idle.</summary>
        internal static void Tick(GodState s, EventBuffer ev, Npc npc)
        {
            if (s.Tuning.Unification.UN9.Driver == 0 || !Drives(s, npc)) return;
            if (npc.Action.Asleep || Motor.Busy(s, npc.Id)) return;
            var e = Control.EntryOf(s, npc.Id);
            var c = Plan(s, npc, e.Act, e.Target);
            if (c.Control == Prim.None) return;
            Motor.Submit(s, ev, in c, ControlOrigin.Compelled);
        }

        /// <summary>
        /// The next primitive for a compelled act (pure: reads the body, its unified record and the lattice around it).
        /// <see cref="Prim.None"/> only for a body without a unified record.
        /// </summary>
        public static PrimitiveControl Plan(GodState s, Npc npc, DivineAct act, DivineTarget target)
        {
            var c = new PrimitiveControl { Actor = npc.Id, Target = new TargetRef { Kind = TargetKind.Self, Id = npc.Id } };
            var u = s.Unification?.PersonOf(npc.Id);
            if (u == null) return default;
            switch (act)
            {
                case DivineAct.MoveTo:
                case DivineAct.Approach:
                case DivineAct.Inspect:
                    return Step(s, npc, u, target.Node, target.Radius, toward: true, c);
                case DivineAct.Retreat:
                    return Step(s, npc, u, target.Node, 0, toward: false, c);
                case DivineAct.Sleep:
                    c.Control = Prim.Sleep; return c;
                case DivineAct.Drop:
                    for (int i = 0; i < npc.Carry.Length; i++)
                        if (!npc.Carry[i].Empty) { c.Control = Prim.Drop; c.SourceLot = npc.Carry[i].Id; c.Quantity = (short)System.Math.Min(999, npc.Carry[i].Count); c.Target = new TargetRef { Kind = TargetKind.Node, Id = npc.Node }; return c; }
                    c.Control = Prim.Wait; return c;
                default:
                    c.Control = Prim.Wait; return c;
            }
        }

        private static PrimitiveControl Step(GodState s, Npc npc, UnifiedNpc u, int goal, int radius, bool toward, PrimitiveControl c)
        {
            var g = s.Territory.Grid;
            if (!g.IsValid(goal)) { c.Control = Prim.Wait; return c; }
            int here = g.Distance(npc.Node, goal);
            if (toward && here <= radius) { c.Control = Prim.Wait; return c; }
            // the forward step the motor refused last time is not tried again from the same place
            int avoid = u.LastResult == MotorStatus.Blocked ? u.Facing : -1;
            int best = -1, bestDist = 0, bestNode = 0;
            for (int d = 0; d < 6; d++)
            {
                if (d == avoid) continue;
                int n = g.Neighbour(npc.Node, d);
                if (n < 0 || !g.IsLand(n)) continue;          // sea and off-board: perceived, never stepped on
                int dist = g.Distance(n, goal);
                if (toward ? dist >= here : dist <= here) continue; // only a step that gains
                bool better = best < 0 || (toward ? dist < bestDist : dist > bestDist) || dist == bestDist && n < bestNode;
                if (better) { best = d; bestDist = dist; bestNode = n; }
            }
            if (best < 0) { c.Control = Prim.Wait; return c; }
            int turn = (best - u.Facing + 6) % 6;
            c.Control = turn == 0 ? Prim.StepForward : turn <= 3 ? Prim.TurnRight : Prim.TurnLeft;
            if (turn == 0) c.Target = new TargetRef { Kind = TargetKind.Node, Id = bestNode };
            return c;
        }
    }
}
