using System;
using God.Sim.Learning;
using God.Sim.Policy;
using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// P5 minimal combat (UN8a subset; D9 physics only, D15.5): the <see cref="EffectKind.Strike"/> handler. <c>USE</c> of a held lot
    /// whose row strikes (stone hammer, axe: attack 2), or of the empty hand (<see cref="Catalogue.EmptyHandStrikeAttack"/>), on another
    /// living person within the row's reach. Validated when the swing starts; at completion the target must still be in reach (it may
    /// have stepped away: <see cref="MotorStatus.OutOfReach"/>). The blow removes attack x <c>UN8.DamagePerAttack</c> micro health and
    /// adds as much injury (pain = max(injury, extra), the legacy body); health 0 is death with cause <see cref="DeathCause.Wound"/>.
    /// The struck body remembers who struck it and when; pain above <c>UN8.PainBreaksOff</c> breaks off its action (the body). Equip
    /// and Treat stay unregistered (Disabled). Deterministic integers; no Rng.
    /// </summary>
    public static partial class EffectRegistry
    {
        static partial void RegisterUN8a(EffectRegistrar r)
        {
            r.Register(EffectKind.Strike, new StrikeHandler());
            r.Register(EffectKind.Equip, new EquipHandler());   // E1 (D17.1, D17.4): worn goods
            r.Register(EffectKind.Treat, new TreatHandler());   // E1: medicine heals injury and pain
            r.Register(EffectKind.Train, new TrainHandler());   // D27 batch C: practice at a training camp, arena or stone
            r.Register(EffectKind.Shoot, new ShootHandler());   // D30 WP1: ranged shot with carried ammunition (EffectHandlers.D30.cs)
        }
    }

    /// <summary>
    /// D27 batch C: <see cref="EffectKind.Train"/>, practice at a training camp, battle arena or training stone. A 0 strike practice, 1
    /// evasion practice; B practice points one session gives (to <see cref="Cap"/>); C the Energy pressure it costs. Every
    /// <see cref="PerPoint"/> points add one attack point to the person's blows (strike) or take one off the blows it takes (evasion).
    /// A person who never trains fights as before (practice 0, hashed only when set).
    /// </summary>
    public sealed class TrainHandler : IEffectHandler
    {
        public const int Strike = 0, Evade = 1, Cap = 300, PerPoint = 100;

        public static int Bonus(int practice) => practice <= 0 ? 0 : Math.Min(practice, Cap) / PerPoint;

        public MotorStatus Validate(GodState s, in EffectCall c)
        {
            var npc = PhysFx.Actor(s, in c);
            if (npc == null) return MotorStatus.Dead;
            if (c.Effect.A < Strike || c.Effect.A > Evade || c.Effect.B <= 0) return MotorStatus.NoInteraction;
            if (s.Unification.PersonOf(npc.Id) == null) return MotorStatus.Invalid;
            if (c.SourceLot != 0 && !PhysFx.Carried(npc, c.SourceLot, out _)) return MotorStatus.Invalid;
            return MotorStatus.Accepted;
        }

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Validate(s, in c);
            if (st != MotorStatus.Accepted) return st;
            var npc = PhysFx.Actor(s, in c);
            var p = s.Unification.PersonOf(npc.Id);
            if (c.Effect.A == Strike) p.StrikePractice = Math.Min(Cap, p.StrikePractice + c.Effect.B);
            else p.EvadePractice = Math.Min(Cap, p.EvadePractice + c.Effect.B);
            if (c.Effect.C > 0) Needs.Apply(s, npc, NeedChannel.Energy, c.Effect.C); // the session tires
            return MotorStatus.Accepted;
        }
    }

    /// <summary>The empty-hand strike row (the catalogue carries only held-object strike rows): Npc, any id, slot 3, reach 1, 12 ticks.</summary>
    public static class ConflictRows
    {
        public static readonly InteractionDef EmptyHandStrike = new InteractionDef(TargetKind.Npc, 0, 3, SourceReq.EmptyHand, 0, 1, 12,
            new EffectDef(EffectKind.Strike, (short)0, (short)0, (short)0));
    }

    public sealed class StrikeHandler : IEffectHandler
    {
        /// <summary>The attack of the blow: the effect's A, else the held lot's <c>StrikeAttack</c>, else (empty hand) the armed weapon's (P2-4), else the empty hand's.</summary>
        public static int AttackOf(GodState s, Npc npc, in EffectCall c)
        {
            if (c.Effect.A > 0) return c.Effect.A;
            if (c.SourceLot == 0) { int armed = EquipHandler.ArmedAttack(s, npc); return armed > 0 ? armed : Catalogue.EmptyHandStrikeAttack; }
            int slot = Motor.CarrySlotOf(npc, c.SourceLot);
            if (slot < 0) return 0;
            return s.Unification.Book.OfWare(npc.Carry[slot].Ware)?.StrikeAttack ?? 0;
        }

        public MotorStatus Validate(GodState s, in EffectCall c)
        {
            var npc = s.Population.Find(c.Actor);
            if (npc == null || !npc.Alive) return MotorStatus.Dead;
            if (c.Target.Kind != TargetKind.Npc || c.Target.Id == c.Actor) return MotorStatus.Invalid;
            var t = s.Population.Find(c.Target.Id);
            if (t == null || !Bodies.IsPerson(t)) return MotorStatus.Invalid;
            if (!t.Alive) return MotorStatus.Dead;
            if (AttackOf(s, npc, in c) <= 0) return MotorStatus.NoInteraction;
            return MotorStatus.Accepted;
        }

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Validate(s, in c);
            if (st != MotorStatus.Accepted) return st;
            var npc = s.Population.Find(c.Actor);
            var t = s.Population.Find(c.Target.Id);
            int reach = c.Row != null ? c.Row.Reach : 1;
            if (s.Territory.Grid.Distance(npc.Node, t.Node) > reach) return MotorStatus.OutOfReach;
            int attack = AttackOf(s, npc, in c) + TrainHandler.Bonus(s.Unification.PersonOf(npc.Id)?.StrikePractice ?? 0); // D27 batch C: practised strikers hit harder
            Hit(s, ev, npc, t, attack, WareOf(npc, c.SourceLot), c.Origin);
            return MotorStatus.Accepted;
        }

        /// <summary>D30 WP4: the permille of a full blow the striker's body delivers (<see cref="UN8Tuning.BlowByBody"/>): life stage and health.
        /// 1000 when the rule is off.</summary>
        public static int BodyPermille(GodState s, Npc npc)
        {
            var tu = s.Tuning.Unification.UN8;
            if (tu.BlowByBody == 0) return 1000;
            int p = npc.Stage == LifeStage.Child ? tu.ChildBlowPermille : npc.Stage == LifeStage.Elder ? tu.ElderBlowPermille : 1000;
            if (npc.HealthPermille < tu.WeakBelowHealthPermille) p = p * tu.WeakBlowPermille / 1000;
            return p;
        }

        private static short WareOf(Npc npc, int lot)
        {
            int slot = Motor.CarrySlotOf(npc, lot);
            return slot < 0 ? (short)0 : (short)npc.Carry[slot].Ware;
        }

        /// <summary>
        /// E1b: a blow frightens those who see it: every other living, awake person within sight of the struck body (the percept's
        /// sight radius, through the spatial index) gains <paramref name="fear"/> Safety pressure. Physical presence only; who struck
        /// whom is not told to anyone.
        /// </summary>
        private static void SeenBlow(GodState s, Npc actor, Npc t, int fear)
        {
            var u = s.Unification;
            int sight = s.Tuning.Unification.UN2.SightNodes;
            if (sight <= 0) sight = Percept.CommsSight(s);
            var hits = new SpatialHit[64];
            int n = u.Index.Nearest(s, t.Node, sight, SpatialKind.Npc, hits);
            for (int i = 0; i < n; i++)
            {
                if (hits[i].Id == actor.Id || hits[i].Id == t.Id) continue;
                var w = s.Population.Find(hits[i].Id);
                if (w == null || !Bodies.IsLivingPerson(w) || w.Action.Asleep) continue;
                Needs.Apply(s, w, NeedChannel.Safety, fear);
            }
        }

        /// <summary>The physical blow (also the test seam): damage, injury, memory, break-off, death by wound.</summary>
        public static void Hit(GodState s, EventBuffer ev, Npc actor, Npc t, int attack, short ware, ControlOrigin origin)
        {
            var tu = s.Tuning.Unification.UN8;
            int def = EquipHandler.WornDefence(s, t); // E1: worn armour takes its defence off the attack (at least 1 lands)
            int cover = Occupancy.LevelOccupied(s, t)?.Defence ?? 0; // D27 batch C: an occupant of a fortified level takes its cover off the blow too
            def += cover;
            def += TrainHandler.Bonus(s.Unification.PersonOf(t.Id)?.EvadePractice ?? 0); // D27 batch C: practised evasion turns part of the blow
            if (def > 0) attack = Math.Max(1, attack - def);
            int bodyPermille = BodyPermille(s, actor); // D30 WP4: every blow, struck or shot, by the striker's body (1000 when UN8.BlowByBody is 0: the historical blow)
            int dmg = (int)Math.Min(1000000L, (long)attack * tu.DamagePerAttack * bodyPermille / 1000);
            bool handled = false;
            Divinity.DivinityHooks.Damage(s, ev, t, ref dmg, DamageCause.Violence, actor.Id, 0, ref handled);
            var ua = s.Unification.PersonOf(actor.Id);
            var ut = s.Unification.PersonOf(t.Id);
            if (ua != null) { ua.StrikesDealt++; ua.StrikeTarget = t.Id; ua.StrikeTick = s.Tick; } // S5: a visible act
            if (ut != null) { ut.StruckBy = actor.Id; ut.StruckTick = s.Tick; ut.StrikesTaken++; }
            if (!handled && dmg > 0 && Bodies.IsPerson(t))
            {
                t.Injury = Math.Min(1000000, t.Injury + dmg);
                t.Health = Math.Max(0, t.Health - dmg);
                t.Drives[Drive.Pain] = Math.Max(t.Injury, t.PainExtra);
                if (tu.FearPerBlow > 0) Needs.Apply(s, t, NeedChannel.Safety, tu.FearPerBlow); // E1b: a blow frightens (inactive channel: no change)
            }
            if (tu.FearPerSeenBlow > 0 && Bodies.IsPerson(t) && Unified.NeedActive(s, NeedChannel.Safety)) SeenBlow(s, actor, t, tu.FearPerSeenBlow); // E1b: a blow on a person seen
            bool killed = t.Health <= 0 && t.Alive;
            ev?.Add(new Struck { Actor = actor.Id, Target = t.Id, Ware = ware, Attack = (short)attack, Damage = handled ? 0 : dmg, HealthAfter = t.Health, Killed = killed, Origin = origin });
            if (killed)
            {
                Motor.Interrupt(s, ev, t.Id, InterruptReason.Death);
                PopulationModule.Kill(s, ev, t, DeathCause.Wound);
            }
            else if (t.DriveOf(Drive.Pain) >= tu.PainBreaksOff) Motor.Interrupt(s, ev, t.Id, InterruptReason.Strike);
            s.Unification.Index.MarkDirty();
        }
    }
}
