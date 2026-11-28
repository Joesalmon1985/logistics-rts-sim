using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// UN8a (contracts 23.7, 23.10): the handlers of <see cref="EffectKind.Strike"/>, <see cref="EffectKind.Equip"/> and
    /// <see cref="EffectKind.Treat"/>. Stateless; they refuse only for physical reasons. Effect arguments (UN3a's conventions, R88):
    /// Strike A attack of the held object (0 = the lot's <c>StrikeAttack</c>, or the empty hand's), B fatigue permille; Treat A channel
    /// (Pain), B relief permille, C injury steps healed; Equip has none (the defence is the lot's <c>ObjectDef.Defence</c>).
    /// </summary>
    public static partial class EffectRegistry
    {
        static partial void RegisterUN8a(EffectRegistrar r)
        {
            r.Register(EffectKind.Strike, new StrikeHandler());
            r.Register(EffectKind.Equip, new EquipHandler());
            r.Register(EffectKind.Treat, new TreatHandler());
        }
    }

    /// <summary>Strike: <c>USE</c> empty hand or a strike-capable held lot on another living person; the blow is resolved by the conflict tick.</summary>
    public sealed class StrikeHandler : IEffectHandler
    {
        private static int Attack(GodState s, Npc npc, in EffectCall c) =>
            c.Effect.A > 0 ? c.Effect.A : Strikes.AttackOf(s, npc, c.SourceLot);

        public MotorStatus Validate(GodState s, in EffectCall c)
        {
            var npc = s.Population.Find(c.Actor);
            if (npc == null || !npc.Alive) return MotorStatus.Dead;
            if (c.Target.Kind != TargetKind.Npc || c.Target.Id == c.Actor) return MotorStatus.Invalid;
            var t = s.Population.Find(c.Target.Id);
            if (t == null || !Bodies.IsPerson(t)) return MotorStatus.Invalid;
            if (!t.Alive) return MotorStatus.Dead;
            if (Attack(s, npc, in c) <= 0) return MotorStatus.NoInteraction;
            return MotorStatus.Accepted;
        }

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var npc = s.Population.Find(c.Actor);
            if (npc == null || !npc.Alive) return MotorStatus.Dead;
            if (c.Target.Kind != TargetKind.Npc || c.Target.Id == c.Actor) return MotorStatus.Invalid;
            int attack = Attack(s, npc, in c);
            if (attack <= 0) return MotorStatus.NoInteraction;
            byte reach = c.Row != null ? c.Row.Reach : ConflictRows.StrikeReach;
            Strikes.Queue(s, ev, npc, c.Target.Id, c.SourceLot, attack, reach, c.Effect.B, c.Origin);
            return MotorStatus.Accepted;
        }
    }

    /// <summary>Equip: <c>USE</c> of a wearable carried lot on self equips it; the same on the equipped lot sets it aside.</summary>
    public sealed class EquipHandler : IEffectHandler
    {
        public MotorStatus Validate(GodState s, in EffectCall c)
        {
            var npc = s.Population.Find(c.Actor);
            if (npc == null || !npc.Alive) return MotorStatus.Dead;
            if (c.Target.Kind != TargetKind.Self) return MotorStatus.Invalid;
            return Care.CanEquip(s, npc, c.SourceLot);
        }

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Validate(s, in c);
            if (st != MotorStatus.Accepted) return st;
            return Care.Equip(s, ev, s.Population.Find(c.Actor), c.SourceLot, c.Origin);
        }
    }

    /// <summary>Treat: <c>USE</c> herbs (a carried lot) on an injured person or on self.</summary>
    public sealed class TreatHandler : IEffectHandler
    {
        public MotorStatus Validate(GodState s, in EffectCall c)
        {
            var npc = s.Population.Find(c.Actor);
            if (npc == null || !npc.Alive) return MotorStatus.Dead;
            if (c.SourceLot == 0) return MotorStatus.NoInteraction;
            if (Motor.CarrySlotOf(npc, c.SourceLot) < 0) return MotorStatus.Invalid;
            var p = Care.PatientOf(s, npc, in c.Target);
            if (p == null) return MotorStatus.Invalid;
            return p.Alive ? MotorStatus.Accepted : MotorStatus.Dead;
        }

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Validate(s, in c);
            if (st != MotorStatus.Accepted) return st;
            var npc = s.Population.Find(c.Actor);
            var p = Care.PatientOf(s, npc, in c.Target);
            int reach = c.Row != null ? c.Row.Reach : 1;
            return Care.Treat(s, ev, npc, p, c.SourceLot, c.Effect.A, c.Effect.B, c.Effect.C, reach, c.Origin);
        }
    }
}
