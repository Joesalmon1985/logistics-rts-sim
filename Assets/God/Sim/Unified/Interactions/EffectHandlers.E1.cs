using God.Sim.Learning;
using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// E1 (D17.1, D17.4; the UN8a kinds Treat and Equip, registered by <c>RegisterUN8a</c>): physical medicine and worn goods.
    /// <para><b>Treat (18)</b>: USE of a carried remedy on oneself (Self row) or on another living person within reach (Npc row)
    /// consumes one unit (<see cref="ConsumeReason.Treatment"/>), heals C x <c>UN8.TreatInjuryStep</c> micro of injury and lowers the
    /// extra pain by B permille of its range; pain stays max(injury, extra), the legacy body. Refused (NoInteraction) when the body has
    /// neither injury nor pain to treat.</para>
    /// <para><b>Equip (17)</b>: USE of a carried lot on oneself puts it on. P2-4 (D25.15): two worn slots, one item each: the
    /// defensive slot (<c>Equipped</c>: an object with defence or a protected channel) and the offensive slot (<c>Armed</c>: an object
    /// with a strike attack and neither); a second item of the same slot replaces the first (<see cref="SlotOf"/>).
    /// A: the need channel the worn good protects (Warmth: night cold in the open rises B permille slower, <see cref="WornPermille"/>),
    /// B the permille. A worn good stays in the carry (its weight and slot count) and is taken off by dropping, storing or losing it
    /// (<see cref="WornGear.Released"/>).</para>
    /// Stateless handlers; integers only; no owner, permission or claim is read.
    /// </summary>
    public sealed class TreatHandler : IEffectHandler
    {
        private static MotorStatus Check(GodState s, in EffectCall c, out Npc npc, out Npc patient, out ItemLot l)
        {
            npc = PhysFx.Actor(s, in c); patient = null; l = default;
            if (npc == null) return MotorStatus.Dead;
            if (!PhysFx.Carried(npc, c.SourceLot, out l)) return MotorStatus.Invalid;
            if (c.Target.Kind == TargetKind.Npc)
            {
                patient = s.Population.Find(c.Target.Id);
                if (patient == null || !Bodies.IsPerson(patient) || patient.Id == npc.Id) return MotorStatus.Invalid;
                if (!patient.Alive) return MotorStatus.Dead;
                int reach = c.Row != null ? c.Row.Reach : 1;
                if (s.Territory.Grid.Distance(npc.Node, patient.Node) > reach) return MotorStatus.OutOfReach;
            }
            else patient = npc;
            if (patient.Injury <= 0 && patient.PainExtra <= 0) return MotorStatus.NoInteraction;
            return MotorStatus.Accepted;
        }

        public MotorStatus Validate(GodState s, in EffectCall c) => Check(s, in c, out _, out _, out _);

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Check(s, in c, out var npc, out var patient, out var l);
            if (st != MotorStatus.Accepted) return st;
            if (!Goods.Consume(s, ev, Holder.Carry(npc.Id), l.Id, 1, ConsumeReason.Treatment, patient.Id)) return MotorStatus.NotEnough;
            var u = s.Unification.PersonOf(npc.Id);
            WornGear.Released(u, npc, l.Id); // P2-4: either worn slot
            int before = patient.Drives[Drive.Pain];
            long heal = (long)(c.Effect.C > 0 ? c.Effect.C : 0) * s.Tuning.Unification.UN8.TreatInjuryStep;
            patient.Injury = (int)(patient.Injury - heal < 0 ? 0 : patient.Injury - heal);
            long extra = patient.PainExtra - (long)(c.Effect.B > 0 ? c.Effect.B : 0) * 1000;
            patient.PainExtra = (int)(extra < 0 ? 0 : extra);
            patient.Drives[Drive.Pain] = patient.Injury > patient.PainExtra ? patient.Injury : patient.PainExtra;
            int relief = (before - patient.Drives[Drive.Pain]) / 1000;
            if (relief > 0) ev?.Add(new NeedRelieved { Actor = patient.Id, Channel = NeedChannel.Pain, Amount = relief, Source = s.Unification.Book.OfWare(l.Ware)?.CatId ?? 0, Origin = c.Origin });
            return MotorStatus.Accepted;
        }
    }

    /// <summary>P2-4 (D25.15): the two worn slots.</summary>
    public enum WornSlot : byte { Defensive = 0, Offensive = 1 }

    /// <summary>P2-4: releasing a worn lot that left the carry (dropped, stored, consumed, handed over, worn out): either slot.</summary>
    public static class WornGear
    {
        public static void Released(UnifiedNpc u, Npc npc, int lot)
        {
            if (u == null || npc == null || lot == 0 || Motor.CarrySlotOf(npc, lot) >= 0) return;
            if (u.Equipped == lot) u.Equipped = 0;
            if (u.Armed == lot) u.Armed = 0;
        }

        public static void Released(GodState s, Npc npc, int lot) => Released(npc != null ? s.Unification?.PersonOf(npc.Id) : null, npc, lot);
    }

    public sealed class EquipHandler : IEffectHandler
    {
        /// <summary>
        /// P2-4 (D25.15): the slot an object is worn in: offensive when it has a strike attack, no defence and no Equip row protecting a
        /// channel (B &gt; 0); every other wearable is defensive (shield, armour, helmet, clothing: as before P2-4).
        /// </summary>
        public static WornSlot SlotOf(InteractionBook book, Ware w)
        {
            var o = book.OfWare(w);
            if (o == null || o.Defence > 0 || o.StrikeAttack <= 0) return WornSlot.Defensive;
            foreach (var r in o.Interactions)
                foreach (var e in r.Effects)
                    if (e.Kind == EffectKind.Equip && e.B > 0) return WornSlot.Defensive;
            return WornSlot.Offensive;
        }

        public MotorStatus Validate(GodState s, in EffectCall c)
        {
            var npc = PhysFx.Actor(s, in c);
            if (npc == null) return MotorStatus.Dead;
            if (c.Target.Kind != TargetKind.Self) return MotorStatus.Invalid;
            if (!PhysFx.Carried(npc, c.SourceLot, out var l)) return MotorStatus.Invalid;
            var u = s.Unification.PersonOf(npc.Id);
            if (u == null) return MotorStatus.Invalid;
            int worn = SlotOf(s.Unification.Book, l.Ware) == WornSlot.Offensive ? u.Armed : u.Equipped;
            if (worn == c.SourceLot) return MotorStatus.NoInteraction; // already worn
            return MotorStatus.Accepted;
        }

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Validate(s, in c);
            if (st != MotorStatus.Accepted) return st;
            var npc = PhysFx.Actor(s, in c);
            var u = s.Unification.PersonOf(npc.Id);
            PhysFx.Carried(npc, c.SourceLot, out var l);
            if (SlotOf(s.Unification.Book, l.Ware) == WornSlot.Offensive) u.Armed = l.Id; // replaces a weapon worn before (one per slot)
            else u.Equipped = l.Id;
            ev?.Add(new Equipped { Actor = npc.Id, Lot = l.Id, Ware = (short)l.Ware, Origin = c.Origin });
            return MotorStatus.Accepted;
        }

        /// <summary>P2-4: the attack of the person's armed lot still in the carry (0 none): what an empty-hand blow strikes with.</summary>
        public static int ArmedAttack(GodState s, Npc npc)
        {
            var u = s.Unification?.PersonOf(npc.Id);
            if (u == null || u.Armed == 0) return 0;
            int slot = Motor.CarrySlotOf(npc, u.Armed);
            if (slot < 0) return 0;
            return s.Unification.Book.OfWare(npc.Carry[slot].Ware)?.StrikeAttack ?? 0;
        }

        /// <summary>
        /// The permille by which the person's worn good slows the rise of a need channel (0 none): the Equip row of the equipped lot's
        /// object whose A names the channel. A pure read of the frozen catalogue and the person's carry.
        /// </summary>
        public static int WornPermille(GodState s, Npc npc, NeedChannel ch)
        {
            var u = s.Unification?.PersonOf(npc.Id);
            if (u == null || u.Equipped == 0) return 0;
            int slot = Motor.CarrySlotOf(npc, u.Equipped);
            if (slot < 0) return 0;
            var o = s.Unification.Book.OfWare(npc.Carry[slot].Ware);
            if (o == null) return 0;
            foreach (var r in o.Interactions)
                foreach (var e in r.Effects)
                    if (e.Kind == EffectKind.Equip && e.A == (int)ch && e.B > 0) return e.B > 1000 ? 1000 : e.B;
            return 0;
        }

        /// <summary>The defence of the person's equipped lot (0 none): it takes as many points off each blow's attack (at least 1 lands).</summary>
        public static int WornDefence(GodState s, Npc npc)
        {
            var u = s.Unification?.PersonOf(npc.Id);
            if (u == null || u.Equipped == 0) return 0;
            int slot = Motor.CarrySlotOf(npc, u.Equipped);
            if (slot < 0) return 0;
            var o = s.Unification.Book.OfWare(npc.Carry[slot].Ware);
            return o != null ? o.Defence : 0;
        }
    }
}
