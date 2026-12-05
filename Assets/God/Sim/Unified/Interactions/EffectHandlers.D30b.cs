using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// D30 WP2 <see cref="EffectKind.Inscribe"/> (owner UN3b): marking a record on a carried token. A 0 (mark): USE the token on a
    /// node (TargetKind.Node, within the row's reach): the token records the node and the class of what stands there (nothing there:
    /// <see cref="MotorStatus.NoInteraction"/>). A 1 (count): USE the token on a lot (TargetKind.Lot, any lot within reach: on the
    /// ground, in a bin, or held up by a person; not the token itself): it records the lot's node, ware and count. A later mark writes over the earlier one.
    /// <para>A 2 (name, the memorial stone): USE with an empty hand on an installed fixture (TargetKind.Fixture): the fixture records
    /// one dead person the writer knows, from the writer's own memory (kin beliefs and social memory; never the pedigree): the one
    /// believed most related, then any believed kin, then the most familiar, then the lowest id; with the writer's believed kin role.
    /// No dead person known: <see cref="MotorStatus.NotEnough"/>. The record lives on the stone's lot.</para>
    /// </summary>
    public sealed class InscribeHandler : IEffectHandler
    {
        public MotorStatus Validate(GodState s, in EffectCall c)
        {
            var npc = PhysFx.Actor(s, in c);
            if (npc == null) return MotorStatus.Dead;
            if (c.Effect.A == Inscription.Identity)
            {
                if (c.SourceLot != 0 || c.Target.Kind != TargetKind.Fixture || Fixtures.HolderOf(s, c.Target.Id, out var stone) == null || !Wares.IsUnique(stone.Ware)) return MotorStatus.Invalid;
                return DeadKnown(s, npc, out _) > 0 ? MotorStatus.Accepted : MotorStatus.NotEnough;
            }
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
            if (c.Effect.A == Inscription.Identity)
            {
                var b = Fixtures.HolderOf(s, c.Target.Id, out var stone);
                x.Lot = c.Target.Id; x.Node = b.Node; x.Class = Percept.ClassOfWare(s.Unification.Book, stone.Ware);
                x.Person = DeadKnown(s, PhysFx.Actor(s, in c), out x.Role);
            }
            else if (c.Effect.A == Inscription.Place) { x.Node = c.Target.Id; x.Class = Inscriptions.ClassAt(s, c.Target.Id); }
            else
            {
                Resolver.LocateLot(s, c.Target.Id, out int node, out var ware);
                x.Node = node; x.Ware = (short)ware; x.Class = Percept.ClassOfWare(s.Unification.Book, ware); int n = CountOf(s, c.Target.Id); x.Amount = (short)(n > short.MaxValue ? short.MaxValue : n);
            }
            Inscriptions.Put(s, x);
            return MotorStatus.Accepted;
        }

        /// <summary>The dead person the writer knows best (0 none): believed relatedness, then believed kin, then familiarity, then the lowest id.</summary>
        internal static int DeadKnown(GodState s, Npc npc, out byte role)
        {
            role = 0;
            var mind = npc?.Mind;
            if (mind == null) return 0;
            int best = 0; long bestKey = -1;
            if (mind.Kin != null) foreach (var b in mind.Kin.Beliefs) Consider(s, mind, b.Other, ref best, ref bestKey);
            var m = mind.Social;
            if (m != null) for (int i = 0; i < m.RelCount; i++) Consider(s, mind, m.Rel[i].Other, ref best, ref bestKey);
            if (best > 0) role = (byte)KinData.RoleOf(mind, best);
            return best;
        }

        private static void Consider(GodState s, God.Sim.Cognition.NpcMind mind, int other, ref int best, ref long bestKey)
        {
            if (other <= 0) return;
            var o = s.Population.Find(other);
            if (o != null && o.Alive) return; // the living are not named on a memorial
            long key = (long)KinData.RHat(mind, other) * 4096 + (KinData.RoleOf(mind, other) != KinRole.None ? 2048 : 0) + God.Sim.Social.SocialView.Familiarity(mind, other);
            if (key > bestKey || key == bestKey && other < best) { bestKey = key; best = other; }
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
    /// <para>An installed fixture (the memorial stone) is read with an empty hand on it (TargetKind.Fixture; nothing written: nothing
    /// read, accepted, so the stone's remember row works as before). A name on it: the reader
    /// also keeps the named dead person in its social memory (a relation made as any first contact, familiarity
    /// + <see cref="NameFamiliarity"/>, provisional). The writer's kin role stays on the record: the reader's kin beliefs are M4's
    /// alone and are not written here.</para>
    /// </summary>
    public sealed class ReadRecordHandler : IEffectHandler
    {
        /// <summary>Familiarity a reader gains with the person named on a memorial (provisional).</summary>
        public const int NameFamiliarity = 100;

        private static int LotOf(in EffectCall c) => c.SourceLot != 0 ? c.SourceLot : c.Target.Kind == TargetKind.Fixture ? c.Target.Id : 0;

        public MotorStatus Validate(GodState s, in EffectCall c)
        {
            var npc = PhysFx.Actor(s, in c);
            if (npc == null) return MotorStatus.Dead;
            if (c.SourceLot != 0) { if (!PhysFx.Carried(npc, c.SourceLot, out _)) return MotorStatus.Invalid; }
            else if (c.Target.Kind != TargetKind.Fixture || Fixtures.HolderOf(s, c.Target.Id, out _) == null) return MotorStatus.Invalid;
            if (s.Unification.PersonOf(npc.Id) == null) return MotorStatus.Invalid;
            if (c.SourceLot == 0) return MotorStatus.Accepted; // a fixture with nothing written on it reads nothing (the memorial's remember row still relieves)
            return Inscriptions.Of(s, LotOf(in c), out _) ? MotorStatus.Accepted : MotorStatus.NotEnough;
        }

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Validate(s, in c);
            if (st != MotorStatus.Accepted) return st;
            if (!Inscriptions.Of(s, LotOf(in c), out var x)) return MotorStatus.Accepted;
            Inscriptions.Remember(s, c.Actor, x.Node, x.Class);
            if (x.Kind == Inscription.Identity && x.Person > 0)
                God.Sim.Social.SocialHooks.OnMemorialRead(s, ev, PhysFx.Actor(s, in c), x.Person, NameFamiliarity);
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
