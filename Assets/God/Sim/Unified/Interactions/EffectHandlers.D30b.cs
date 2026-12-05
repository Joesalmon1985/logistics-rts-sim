using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// D30 WP2 <see cref="EffectKind.Inscribe"/> (owner UN3b): marking a record on a carried token. A 0 (mark): USE the token on a
    /// node (TargetKind.Node, within the row's reach): the token records the node and the class of what stands there (nothing there:
    /// <see cref="MotorStatus.NoInteraction"/>). A 1 (count): USE the token on a lot (TargetKind.Lot, any lot within reach: on the
    /// ground, in a bin, or held up by a person; not the token itself): it records the lot's node, ware and count. A later mark writes over the earlier one.
    /// </summary>
    public sealed class InscribeHandler : IEffectHandler
    {
        public MotorStatus Validate(GodState s, in EffectCall c)
        {
            var npc = PhysFx.Actor(s, in c);
            if (npc == null) return MotorStatus.Dead;
            if (c.SourceLot == 0 || !PhysFx.Carried(npc, c.SourceLot, out var token) || !Wares.IsUnique(token.Ware)) return MotorStatus.Invalid;
            if (c.Effect.A == Inscription.Place)
            {
                if (c.Target.Kind != TargetKind.Node || !s.Territory.Grid.IsValid(c.Target.Id)) return MotorStatus.Invalid;
                return Inscriptions.ClassAt(s, c.Target.Id) > 0 ? MotorStatus.Accepted : MotorStatus.NoInteraction;
            }
            if (c.Effect.A == Inscription.Count)
            {
                if (c.Target.Kind != TargetKind.Lot || c.Target.Id == c.SourceLot) return MotorStatus.Invalid;
                return Resolver.LocateLot(s, c.Target.Id, out _, out _) ? MotorStatus.Accepted : MotorStatus.Invalid;
            }
            return MotorStatus.NoInteraction;
        }

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Validate(s, in c);
            if (st != MotorStatus.Accepted) return st;
            var x = new Inscription { Lot = c.SourceLot, Kind = (byte)c.Effect.A, Writer = c.Actor, Tick = s.Tick };
            if (c.Effect.A == Inscription.Place) { x.Node = c.Target.Id; x.Class = Inscriptions.ClassAt(s, c.Target.Id); }
            else
            {
                Resolver.LocateLot(s, c.Target.Id, out int node, out var ware);
                x.Node = node; x.Ware = (short)ware; x.Class = Percept.ClassOfWare(s.Unification.Book, ware); int n = CountOf(s, c.Target.Id); x.Amount = (short)(n > short.MaxValue ? short.MaxValue : n);
            }
            Inscriptions.Put(s, x);
            return MotorStatus.Accepted;
        }

        private static int CountOf(GodState s, int lot)
        {
            var p = s.Population;
            foreach (var g in p.Lots) if (g.Lot.Id == lot && !g.Lot.Empty) return g.Lot.Count;
            foreach (var b in p.Bins) foreach (var l in b.Lots) if (l.Id == lot && !l.Empty) return l.Count;
            foreach (var n in p.Living) if (n.Carry != null) foreach (var l in n.Carry) if (!l.Empty && l.Id == lot) return l.Count;
            return 0;
        }
    }

    /// <summary>
    /// D30 WP2 <see cref="EffectKind.ReadRecord"/> (owner UN3b): USE a carried token on oneself: the reader's place memory takes the
    /// token's record (the node and the class written on it, as fresh as the reading). A token with no record:
    /// <see cref="MotorStatus.NotEnough"/>. The count of a tally reaches no memory slot (the brain has none for it); it stays on the token.
    /// </summary>
    public sealed class ReadRecordHandler : IEffectHandler
    {
        public MotorStatus Validate(GodState s, in EffectCall c)
        {
            var npc = PhysFx.Actor(s, in c);
            if (npc == null) return MotorStatus.Dead;
            if (c.SourceLot == 0 || !PhysFx.Carried(npc, c.SourceLot, out _)) return MotorStatus.Invalid;
            if (s.Unification.PersonOf(npc.Id) == null) return MotorStatus.Invalid;
            return Inscriptions.Of(s, c.SourceLot, out _) ? MotorStatus.Accepted : MotorStatus.NotEnough;
        }

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Validate(s, in c);
            if (st != MotorStatus.Accepted) return st;
            Inscriptions.Of(s, c.SourceLot, out var x);
            Inscriptions.Remember(s, c.Actor, x.Node, x.Class);
            return MotorStatus.Accepted;
        }
    }

    /// <summary>
    /// D30 WP2 <see cref="EffectKind.Sound"/> (owner UN3b): a physical alarm (the rattle alarm, shaken by hand where it is
    /// installed). Every other living person within A nodes of it hears it, awake or asleep: a sleeper is woken, each gains B Safety
    /// pressure (when the channel is active) and remembers the alarm's place (its node and the alarm's class). Sound, not sight: no
    /// attention or line rule. A and B provisional.
    /// </summary>
    public sealed class SoundHandler : IEffectHandler
    {
        public MotorStatus Validate(GodState s, in EffectCall c)
        {
            var npc = PhysFx.Actor(s, in c);
            if (npc == null) return MotorStatus.Dead;
            if (c.Effect.A <= 0) return MotorStatus.NoInteraction;
            return Resolver.LocateLot(s, c.Target.Id, out _, out _) ? MotorStatus.Accepted : MotorStatus.Invalid;
        }

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Validate(s, in c);
            if (st != MotorStatus.Accepted) return st;
            Resolver.LocateLot(s, c.Target.Id, out int node, out var ware);
            int cls = Percept.ClassOfWare(s.Unification.Book, ware);
            var g = s.Territory.Grid;
            bool safety = c.Effect.B > 0 && Unified.NeedActive(s, NeedChannel.Safety);
            foreach (var n in s.Population.Living)
            {
                if (n.Id == c.Actor || !Bodies.IsLivingPerson(n) || g.Distance(n.Node, node) > c.Effect.A) continue;
                if (n.Action.Asleep) Motor.Interrupt(s, ev, n.Id, InterruptReason.Alarm);
                if (safety) Needs.Apply(s, n, NeedChannel.Safety, c.Effect.B);
                Inscriptions.Remember(s, n.Id, node, cls);
            }
            return MotorStatus.Accepted;
        }
    }
}
