using System;
using God.Sim.Learning;
using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// UN8a (contracts 23.10, amendment 5, design D9.1 b 6): the physical strike. A strike is a <c>USE</c> (empty hand, or a held lot
    /// whose <c>ObjectDef.StrikeAttack</c> is above 0) on a reachable person; when the swing completes the blow is queued
    /// (<see cref="Queue"/>) and the conflict tick (<see cref="Resolve"/>, after every body moved this tick) resolves all of this tick's
    /// blows together:
    /// <list type="number">
    /// <item>outcome: <c>Duel.Resolve</c> on <c>SoldierStats</c> built from the bodies (strength, fatigue, injury, held attack,
    /// equipped defence) with a fresh <see cref="Rng"/> keyed by (game seed, "strike", tick, actor, target): no shared stream advances,
    /// so the order of blows cannot change a result; a target that stepped out of reach first is <see cref="StrikeOutcome.Evaded"/>;</item>
    /// <item>impact: <c>Bodies.Damage(..., DamageCause.Violence, actor, 0)</c> (death and the carry spill by the existing path) and
    /// <c>Motor.Interrupt</c> of the victim's action; pain is the existing drive (pain = injury);</item>
    /// <item>perception: the victim perceives the act only when awake and conscious, and names the actor only when it perceived it;
    /// witnesses are found through the spatial index around the victim (alive, awake, conscious, within sight); each perceiver gets fear
    /// (the existing drive) and a separate memory row.</item>
    /// </list>
    /// Identity never enters: no tribe, kin or group is read anywhere here. Nothing is forced: no retaliation, no punishment, no judgement.
    /// </summary>
    public static class Strikes
    {
        // ---------------- stats from the body ----------------

        /// <summary>The keyed strike stream's state: an FNV-1a hash of (game seed, "strike", tick, actor, target), mixed once.</summary>
        public static ulong KeySeed(ulong gameSeed, long tick, int actor, int target)
        {
            unchecked
            {
                ulong h = 14695981039346656037UL;
                foreach (char ch in "strike") { h ^= ch; h *= 1099511628211UL; }
                h = Mix(h, gameSeed); h = Mix(h, (ulong)tick); h = Mix(h, (ulong)(uint)actor); h = Mix(h, (ulong)(uint)target);
                return h;
            }
        }

        private static ulong Mix(ulong h, ulong v)
        {
            unchecked { for (int i = 0; i < 8; i++) { h ^= (v >> (8 * i)) & 0xFF; h *= 1099511628211UL; } }
            return h;
        }

        /// <summary>The world's scratch stream set to the keyed strike stream (no allocation).</summary>
        public static Rng KeyedRng(GodState s, long tick, int actor, int target)
        {
            var r = s.Unification.StrikeRng;
            r.State = KeySeed(s.Seed, tick, actor, target);
            r.State = r.NextULong();
            return r;
        }

        /// <summary>The attack of a held lot (0 = empty hand: <see cref="Catalogue.EmptyHandStrikeAttack"/>); 0 when the lot cannot strike.</summary>
        public static int AttackOf(GodState s, Npc npc, int sourceLot)
        {
            if (sourceLot == 0) return Catalogue.EmptyHandStrikeAttack;
            var w = (Ware)Motor.WareOfLot(s, npc, sourceLot);
            var o = s.Unification.Book.OfWare(w);
            return o != null ? o.StrikeAttack : 0;
        }

        /// <summary>The defence of the body's equipped lot (0 when none, or when the lot is no longer carried).</summary>
        public static int DefenceOf(GodState s, Npc npc, UnifiedNpc u)
        {
            if (u == null || u.Equipped == 0) return 0;
            int slot = Motor.CarrySlotOf(npc, u.Equipped);
            if (slot < 0) return 0;
            var o = s.Unification.Book.OfWare(npc.Carry[slot].Ware);
            return o != null && o.Defence > 0 ? o.Defence : 0;
        }

        private static int StrengthOf(GodState s, Npc n) => n.Life != null ? n.Life.Pheno.Strength : s.Tuning.Unification.UN8.DefaultStrength;

        /// <summary>The striker's stats: one weapon whose damage and hit chance come from the held attack and the body.</summary>
        public static SoldierStats Attacker(GodState s, Npc a, int attack)
        {
            var t = s.Tuning.Unification.UN8;
            int fatigue = a.DriveOf(Drive.Fatigue);
            int hit = Clamp(t.HitPct - t.FatigueHitLossPct * fatigue / 1000, 0, 100);
            long dmg = (long)attack * t.DamagePerAttack * (500 + StrengthOf(s, a)) / 1000;
            int injLoss = Clamp(t.InjuryDamageLossPct * (a.Injury / 1000) / 1000, 0, 100);
            dmg = dmg * (100 - injLoss) / 100;
            if (dmg < 1) dmg = 1;
            var w = new WeaponStats((int)Math.Min(int.MaxValue, dmg), 0, hit, 0, 0, 0, WeaponSpecial.None);
            return new SoldierStats(Ware.None, w, a.HealthPermille, 0, 0, 0, 0, 0, false, false);
        }

        /// <summary>The target's stats: dodge (none while asleep or unconscious, less when tired) and the equipped defence as armour.</summary>
        public static SoldierStats Defender(GodState s, Npc d, UnifiedNpc u)
        {
            var t = s.Tuning.Unification.UN8;
            int dodge = Motor.Incapacitated(s, d) ? 0 : Clamp(t.DodgePct * (1000 - d.DriveOf(Drive.Fatigue)) / 1000, 0, 100);
            return new SoldierStats(Ware.None, default, d.HealthPermille, 0, 0, 0, DefenceOf(s, d, u), dodge, false, false);
        }

        /// <summary>The perception radius now (UN2's <c>SightNodes</c>, else the day or night sight, as the encoder uses).</summary>
        public static int Sight(GodState s)
        {
            int sight = s.Tuning.Unification.UN2.SightNodes;
            if (sight > 0) return sight;
            bool night = PopulationSystem.TimeOf(SimCalendar.Of(s), s.Tick) == TimeOfDay.Night;
            return God.Sim.Comms.CommsRange.Gesture(s.Tuning.Population, night);
        }

        /// <summary>True when the body can perceive at all now: alive, awake and conscious.</summary>
        public static bool Perceives(GodState s, Npc n) => n != null && n.Alive && !Motor.Incapacitated(s, n);

        // ---------------- the swing completed ----------------

        /// <summary>The swing of a strike completed (the effect's Apply): the blow is delivered now and resolved by this tick's conflict pass.</summary>
        public static void Queue(GodState s, EventBuffer ev, Npc actor, int target, int sourceLot, int attack, byte reach, int fatiguePermille, ControlOrigin origin)
        {
            var w = (short)Motor.WareOfLot(s, actor, sourceLot);
            s.Unification.Conflict.Pending.Add(new PendingBlow { Actor = actor.Id, Target = target, Ware = w, Attack = (short)attack, Reach = reach, Origin = origin });
            if (fatiguePermille > 0)
            {
                int v = actor.Drives[Drive.Fatigue] + fatiguePermille * 1000;
                actor.Drives[Drive.Fatigue] = v > 1000000 ? 1000000 : v;
            }
            ev?.Add(new StrikeAttempted { Actor = actor.Id, Target = target, Ware = w, Attack = (short)attack, Origin = origin });
        }

        // ---------------- the conflict pass ----------------

        private struct Blow
        {
            public PendingBlow P;
            public StrikeOutcome Outcome;
            public int Damage;
            public bool Aware, ActorSeen;
            public int Node;
        }

        /// <summary>
        /// Resolves every blow delivered this tick: outcomes first (all from the bodies as they are before any of these impacts), then
        /// every impact, then every perception (from the bodies after the impacts). Blows are taken in (actor, target) order, which
        /// nothing outside the blows themselves decides; with the keyed streams any submission order gives the same result.
        /// </summary>
        public static void Resolve(GodState s, EventBuffer ev)
        {
            var c = s.Unification.Conflict;
            int n = c.Pending.Count;
            if (n == 0) return;
            var pending = c.Pending;
            // stable insertion sort by (actor, target): tiny lists
            for (int i = 1; i < n; i++)
            {
                var x = pending[i]; int j = i - 1;
                while (j >= 0 && (pending[j].Actor > x.Actor || pending[j].Actor == x.Actor && pending[j].Target > x.Target)) { pending[j + 1] = pending[j]; j--; }
                pending[j + 1] = x;
            }
            var blows = new Blow[n];
            var p = s.Population;
            var g = s.Territory.Grid;
            var mil = s.Tuning.Military;
            int sight = Sight(s);
            // 1. outcomes
            for (int i = 0; i < n; i++)
            {
                var b = new Blow { P = pending[i] };
                var a = p.Find(b.P.Actor);
                var t = p.Find(b.P.Target);
                if (t == null || !t.Alive || a == null) { b.Outcome = StrikeOutcome.NoTarget; blows[i] = b; continue; }
                b.Node = t.Node;
                b.Aware = Perceives(s, t);
                b.ActorSeen = b.Aware && g.Distance(t.Node, a.Node) <= sight;
                if (g.Distance(a.Node, t.Node) > b.P.Reach) { b.Outcome = StrikeOutcome.Evaded; blows[i] = b; continue; }
                var sa = Attacker(s, a, b.P.Attack);
                var st = Defender(s, t, s.Unification.PersonOf(t.Id));
                var r = Duel.Resolve(mil, sa, st, KeyedRng(s, s.Tick, a.Id, t.Id));
                switch (r.Outcome)
                {
                    case AttackOutcome.Miss: b.Outcome = StrikeOutcome.Miss; break;
                    case AttackOutcome.Blocked: b.Outcome = StrikeOutcome.Blocked; break;
                    case AttackOutcome.Crit: b.Outcome = StrikeOutcome.Crit; break;
                    default: b.Outcome = StrikeOutcome.Hit; break;
                }
                b.Damage = (int)Math.Min(1000000L, (long)r.Damage * s.Tuning.Unification.UN8.MicroPerPoint);
                blows[i] = b;
            }
            // 2. impacts
            var tu = s.Tuning.Unification.UN8;
            for (int i = 0; i < n; i++)
            {
                ref var b = ref blows[i];
                var t = p.Find(b.P.Target);
                bool killed = false;
                int taken = 0;
                if (b.Damage > 0 && t != null && t.Alive)
                {
                    int before = t.Health;
                    Bodies.Damage(s, ev, t, b.Damage, DamageCause.Violence, b.P.Actor, 0);
                    taken = before - t.Health;
                    killed = !t.Alive;
                    if (t.Alive)
                    {
                        t.Drives[Drive.Pain] = Math.Max(t.Injury, t.PainExtra); // the existing pain rule, felt now
                        if (tu.InterruptOnHit != 0 && taken > 0) Motor.Interrupt(s, ev, t.Id, InterruptReason.Strike);
                    }
                }
                ev?.Add(new StrikeResolved
                {
                    Actor = b.P.Actor, Target = b.P.Target, Outcome = b.Outcome, Damage = taken, Killed = killed,
                    TargetAware = b.Aware, ActorSeen = b.ActorSeen, Origin = b.P.Origin,
                });
                b.Damage = taken;
            }
            // 3. perception: victim, actor and each witness keep their own record
            for (int i = 0; i < n; i++)
            {
                ref var b = ref blows[i];
                if (b.Outcome == StrikeOutcome.NoTarget) continue;
                var a = p.Find(b.P.Actor);
                Remember(s, b.P.Actor, StrikeRole.Actor, b.P.Actor, b.P.Target, b.Outcome, b.Damage);
                if (b.Aware)
                {
                    Remember(s, b.P.Target, StrikeRole.Victim, b.ActorSeen ? b.P.Actor : 0, b.P.Target, b.Outcome, b.Damage);
                    var t = p.Find(b.P.Target);
                    if (t != null && t.Alive) Frighten(s, ev, t, tu.FearVictimPermille, true);
                }
                else if (b.Damage > 0)
                    Remember(s, b.P.Target, StrikeRole.Victim, 0, b.P.Target, b.Outcome, b.Damage); // felt, not seen: an injury, no name
                Witness(s, ev, in b, a, sight);
            }
            pending.Clear();
        }

        private static void Witness(GodState s, EventBuffer ev, in Blow b, Npc actor, int sight)
        {
            var tu = s.Tuning.Unification.UN8;
            var hits = s.Unification.WitnessHits(tu.MaxWitnesses);
            var g = s.Territory.Grid;
            int m = s.Unification.Index.Nearest(s, b.Node, sight, SpatialKind.Npc, hits);
            if (m > tu.MaxWitnesses) m = tu.MaxWitnesses;
            for (int k = 0; k < m; k++)
            {
                int id = hits[k].Id;
                if (id == b.P.Actor || id == b.P.Target) continue;
                var w = s.Population.Find(id);
                if (!Bodies.IsPerson(w) || !Perceives(s, w)) continue;
                if (g.Distance(w.Node, b.Node) > sight) continue;
                bool seesActor = actor != null && g.Distance(w.Node, actor.Node) <= sight;
                ev?.Add(new StrikeWitnessed { Witness = id, Actor = seesActor ? b.P.Actor : 0, Victim = b.P.Target, Outcome = b.Outcome, Distance = (short)g.Distance(w.Node, b.Node) });
                Remember(s, id, StrikeRole.Witness, seesActor ? b.P.Actor : 0, b.P.Target, b.Outcome, b.Damage);
                Frighten(s, ev, w, tu.FearWitnessPermille, false);
            }
        }

        /// <summary>Fear is the existing drive; the body's own fear gain (M4 phenotype, 500-1500 permille) scales it.</summary>
        private static void Frighten(GodState s, EventBuffer ev, Npc n, int permille, bool victim)
        {
            if (permille <= 0) return;
            long add = (long)permille * 1000;
            if (n.Life != null && n.Life.Pheno.FearGain > 0) add = add * n.Life.Pheno.FearGain / 1000;
            long v = n.Drives[Drive.Fear] + add;
            n.Drives[Drive.Fear] = (int)(v > 1000000 ? 1000000 : v);
            ev?.Add(new FearFromViolence { Npc = n.Id, Victim = victim, Added = (int)(add / 1000), Fear = n.DriveOf(Drive.Fear) });
        }

        // ---------------- memory ----------------

        /// <summary>Adds one record for <paramref name="holder"/> (after its range: sorted by holder, then write order); trims to the bound.</summary>
        public static void Remember(GodState s, int holder, StrikeRole role, int actor, int victim, StrikeOutcome outcome, int damage)
        {
            var c = s.Unification.Conflict;
            var tu = s.Tuning.Unification.UN8;
            int first = c.RangeOf(holder, out int count);
            // drop what has expired, then the oldest beyond the bound
            while (count > 0 && s.Tick - c.Memories[first].Tick > tu.MemoryTicks) { c.Memories.RemoveAt(first); count--; }
            while (count > 0 && count >= tu.MemoryPerPerson) { c.Memories.RemoveAt(first); count--; }
            if (tu.MemoryPerPerson <= 0) return;
            c.Memories.Insert(first + count, new StrikeMemory
            {
                Holder = holder, Role = role, Actor = actor, Victim = victim, Tick = s.Tick, Outcome = outcome, Damage = damage, Seq = c.NextSeq++,
            });
        }

        /// <summary>Removes every record older than the window (the conflict tick calls it once a day-fraction; cost O(records)).</summary>
        public static void Expire(GodState s)
        {
            var c = s.Unification.Conflict;
            int window = s.Tuning.Unification.UN8.MemoryTicks;
            c.Memories.RemoveAll(x => s.Tick - x.Tick > window);
        }

        /// <summary>The strike records <paramref name="holder"/> keeps (its own perception only), oldest first, into <paramref name="into"/>.</summary>
        public static int MemoriesOf(GodState s, int holder, StrikeMemory[] into)
        {
            var c = s.Unification?.Conflict;
            if (c == null) return 0;
            int first = c.RangeOf(holder, out int count);
            int k = 0;
            for (int i = 0; i < count && k < into.Length; i++) into[k++] = c.Memories[first + i];
            return k;
        }

        /// <summary>A death: the body holds nothing now (no equipment), and a mind that ended keeps no strike memories. Others' records stay.</summary>
        public static void OnDeath(GodState s, Npc npc)
        {
            var u = s.Unification.PersonOf(npc.Id);
            if (u != null) u.Equipped = 0;
            var c = s.Unification.Conflict;
            int first = c.RangeOf(npc.Id, out int count);
            if (count > 0) c.Memories.RemoveRange(first, count);
        }

        private static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;
    }
}
