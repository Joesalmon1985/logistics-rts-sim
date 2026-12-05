using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// D30 WP1 (owner D30, catalogue agent A): ranged combat with physical ammunition, <see cref="EffectKind.Shoot"/> (owner UN8a).
    /// <c>USE</c> of a carried launcher (a bow, a sling) on another living person within the row's reach. Validated at the start: the
    /// target is a living person other than the actor, the launcher is carried, and the carry holds the ammunition (effect A, B units,
    /// 1 if B is 0). At completion: the target must still be in range (the row's reach; it may have moved away:
    /// <see cref="MotorStatus.OutOfReach"/>), then the ammunition leaves the carry and lands on the target's node
    /// (<see cref="MoveReason.Shot"/>: a move, never a destruction, so arrows and sling stones can be picked up again), and the
    /// target takes the blow of <see cref="StrikeHandler.Hit"/>: the launcher's <c>StrikeAttack</c> plus the shooter's strike practice,
    /// less the target's worn armour, the cover of an occupied fortified level and its evasion practice, exactly as a melee blow.
    /// No miss chance (deterministic, no Rng); range and cover are the only rules (provisional). Ammunition that is not carried
    /// refuses with <see cref="MotorStatus.NotEnough"/> before anything starts.
    /// </summary>
    public sealed class ShootHandler : IEffectHandler
    {
        private static int Units(in EffectCall c) => c.Effect.B > 0 ? c.Effect.B : 1;

        /// <summary>The carry slot holding at least <paramref name="units"/> of the ammunition ware, the lowest slot first (-1 none).</summary>
        public static int AmmoSlot(Npc npc, Ware ammo, int units)
        {
            if (npc?.Carry == null) return -1;
            for (int k = 0; k < npc.Carry.Length; k++)
            {
                var l = npc.Carry[k];
                if (!l.Empty && l.Ware == ammo && l.Count >= units) return k;
            }
            return -1;
        }

        /// <summary>The launcher's attack (its catalogue <c>StrikeAttack</c>; 0 when it has none).</summary>
        public static int LauncherAttack(GodState s, Ware launcher) => s.Unification.Book.OfWare(launcher)?.StrikeAttack ?? 0;

        public MotorStatus Validate(GodState s, in EffectCall c)
        {
            var npc = PhysFx.Actor(s, in c);
            if (npc == null) return MotorStatus.Dead;
            if (c.Target.Kind != TargetKind.Npc || c.Target.Id == c.Actor) return MotorStatus.Invalid;
            var t = s.Population.Find(c.Target.Id);
            if (t == null || !Bodies.IsPerson(t)) return MotorStatus.Invalid;
            if (!t.Alive) return MotorStatus.Dead;
            if (c.SourceLot == 0 || !PhysFx.Carried(npc, c.SourceLot, out var launcher)) return MotorStatus.Invalid;
            if (c.Effect.A <= 0 || LauncherAttack(s, launcher.Ware) <= 0) return MotorStatus.NoInteraction;
            if (AmmoSlot(npc, (Ware)c.Effect.A, Units(in c)) < 0) return MotorStatus.NotEnough;
            return MotorStatus.Accepted;
        }

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Validate(s, in c);
            if (st != MotorStatus.Accepted) return st;
            var npc = PhysFx.Actor(s, in c);
            var t = s.Population.Find(c.Target.Id);
            int range = c.Row != null ? c.Row.Reach : 1;
            if (s.Territory.Grid.Distance(npc.Node, t.Node) > range) return MotorStatus.OutOfReach;
            PhysFx.Carried(npc, c.SourceLot, out var launcher);
            int slot = AmmoSlot(npc, (Ware)c.Effect.A, Units(in c));
            var moved = Goods.Move(s, ev, Holder.Carry(npc.Id), npc.Carry[slot].Id, Units(in c), Holder.Ground(t.Node), MoveReason.Shot, npc.Id);
            if (!moved.Ok) return MotorStatus.NotEnough;
            int attack = LauncherAttack(s, launcher.Ware) + TrainHandler.Bonus(s.Unification.PersonOf(npc.Id)?.StrikePractice ?? 0);
            StrikeHandler.Hit(s, ev, npc, t, attack, (short)launcher.Ware, c.Origin);
            return MotorStatus.Accepted;
        }
    }
}
