using System;
using God.Sim.Learning;
using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// UN8a: the bodily interaction row the catalogue schema has no object for (CATALOG1 report: "the schema has no row for an unarmed
    /// strike; UN8a reads" <see cref="Catalogue.EmptyHandStrikeAttack"/>): <c>USE</c> empty hand on a person, slot 3 (strike), reach 1,
    /// 12 ticks, attack 1, fatigue 100 permille: the same numbers as the stone tools' generated strike rows except the attack.
    /// Added to the default <see cref="InteractionBook"/> (a flagged one-line hunk in <c>Resolver.cs</c>).
    /// </summary>
    public static class ConflictRows
    {
        public const byte StrikeSlot = 3, StrikeReach = 1;
        public const int StrikeTicks = 12;
        public const short StrikeFatiguePermille = 100;

        /// <summary>A new array each call (no mutable static state).</summary>
        public static InteractionDef[] BodyRows() => new[]
        {
            new InteractionDef(TargetKind.Npc, CatId.None, StrikeSlot, SourceReq.EmptyHand, 0, StrikeReach, StrikeTicks,
                new EffectDef(EffectKind.Strike, (short)Catalogue.EmptyHandStrikeAttack, StrikeFatiguePermille, 0)),
        };
    }

    /// <summary>
    /// UN8a: equipping (generic: the defence comes from the lot's <c>ObjectDef.Defence</c>; UA has no armour content, so it is tested
    /// with a test-catalogue row) and treating (<c>USE</c> herbs on an injured person or on self: <c>Bodies.Heal(Injury)</c>, pain
    /// relieved, one unit consumed as <c>ProcessInput</c>). Neither needs a role, a title or the patient's consent: the patient may
    /// simply walk away (the treatment is then interrupted, <see cref="WatchTreatments"/>).
    /// </summary>
    public static class Care
    {
        // ---------------- equip ----------------

        /// <summary>The lot can be worn: carried, and its definition has a defence above 0.</summary>
        public static MotorStatus CanEquip(GodState s, Npc npc, int lot)
        {
            if (lot == 0) return MotorStatus.NoInteraction;
            int slot = Motor.CarrySlotOf(npc, lot);
            if (slot < 0) return MotorStatus.Invalid;
            var o = s.Unification.Book.OfWare(npc.Carry[slot].Ware);
            return o != null && o.Defence > 0 ? MotorStatus.Accepted : MotorStatus.NoInteraction;
        }

        /// <summary>USE of a wearable lot on self: equips it (an equipped lot set aside first); USE of the equipped lot again sets it aside.</summary>
        public static MotorStatus Equip(GodState s, EventBuffer ev, Npc npc, int lot, ControlOrigin origin)
        {
            var st = CanEquip(s, npc, lot);
            if (st != MotorStatus.Accepted) return st;
            var u = s.Unification.PersonOf(npc.Id);
            short ware = (short)Motor.WareOfLot(s, npc, lot);
            if (u.Equipped == lot)
            {
                u.Equipped = 0;
                ev?.Add(new Unequipped { Actor = npc.Id, Lot = lot, Ware = ware, Origin = origin });
                return MotorStatus.Accepted;
            }
            if (u.Equipped != 0)
                ev?.Add(new Unequipped { Actor = npc.Id, Lot = u.Equipped, Ware = (short)Motor.WareOfLot(s, npc, u.Equipped), Origin = origin });
            u.Equipped = lot;
            ev?.Add(new Equipped { Actor = npc.Id, Lot = lot, Ware = ware, Origin = origin });
            return MotorStatus.Accepted;
        }

        // ---------------- treat ----------------

        /// <summary>The patient of a treatment: the target person, or the actor itself.</summary>
        public static Npc PatientOf(GodState s, Npc actor, in TargetRef t)
        {
            if (t.Kind == TargetKind.Self) return actor;
            if (t.Kind != TargetKind.Npc) return null;
            var n = s.Population.Find(t.Id);
            return n != null && Bodies.IsPerson(n) ? n : null;
        }

        /// <summary>
        /// The treatment completed: the patient (still alive and within reach) is healed by <paramref name="steps"/> x
        /// <c>UN8.TreatInjuryStepMicro</c> through <c>Bodies.Heal(Injury)</c> and its pain eased by <paramref name="reliefPermille"/>
        /// (when the channel is Pain); one unit of the source lot is consumed.
        /// </summary>
        public static MotorStatus Treat(GodState s, EventBuffer ev, Npc actor, Npc patient, int sourceLot, int channel, int reliefPermille, int steps, int reach, ControlOrigin origin)
        {
            if (patient == null) return MotorStatus.Invalid;
            if (!patient.Alive) return MotorStatus.Dead;
            if (s.Territory.Grid.Distance(actor.Node, patient.Node) > reach) return MotorStatus.OutOfReach;
            int slot = Motor.CarrySlotOf(actor, sourceLot);
            if (slot < 0) return MotorStatus.NotEnough;
            short ware = (short)actor.Carry[slot].Ware;
            if (!Goods.Consume(s, ev, Holder.Carry(actor.Id), sourceLot, 1, ConsumeReason.ProcessInput, actor.Id)) return MotorStatus.NotEnough;
            int painBefore = patient.Drives[Drive.Pain];
            int injuryBefore = patient.Injury;
            int heal = (int)Math.Min(1000000L, (long)Math.Max(0, steps) * s.Tuning.Unification.UN8.TreatInjuryStepMicro);
            if (heal > 0) Bodies.Heal(s, ev, patient, HealKind.Injury, heal, 0);
            if (channel == (int)NeedChannel.Pain && reliefPermille > 0) patient.PainExtra = Math.Max(0, patient.PainExtra - reliefPermille * 1000);
            patient.Drives[Drive.Pain] = Math.Max(patient.Injury, patient.PainExtra);
            ev?.Add(new RemedyApplied
            {
                Actor = actor.Id, Patient = patient.Id, Ware = ware, Healed = injuryBefore - patient.Injury,
                PainRelieved = Math.Max(0, painBefore - patient.Drives[Drive.Pain]), Origin = origin,
            });
            return MotorStatus.Accepted;
        }

        /// <summary>
        /// A treatment in progress whose patient died or moved out of the row's reach is interrupted (reason
        /// <see cref="InterruptReason.None"/>: the interaction lost its target); nothing is consumed. One pass over the bodies, as the
        /// motor's own tick (O(persons), no pairs).
        /// </summary>
        public static void WatchTreatments(GodState s, EventBuffer ev)
        {
            var w = s.Unification;
            var book = w.Book;
            var g = s.Territory.Grid;
            var people = w.People;
            for (int i = 0; i < people.Count; i++)
            {
                var r = people[i];
                if (r.ActionKind != Prim.Use || r.ActionRow < 0 || r.ActionRow >= book.RowCount || r.ActionTarget.Kind != TargetKind.Npc) continue;
                var row = book.Row(r.ActionRow);
                if (row.Effects.Count == 0 || row.Effects[0].Kind != EffectKind.Treat) continue;
                var healer = s.Population.Find(r.Npc);
                var patient = s.Population.Find(r.ActionTarget.Id);
                if (healer == null || !healer.Alive) continue;
                if (patient == null || !patient.Alive || g.Distance(healer.Node, patient.Node) > row.Reach)
                    Motor.Interrupt(s, ev, r.Npc, InterruptReason.None);
            }
        }
    }
}
