using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// UN2 (contracts 23.5, 23.9, EP-01 executor half): TAKE and DROP through the one <c>Goods.Move</c> with <c>Reach.Of(why)</c>.
    /// TAKE sources: a ground lot (<c>PickUp</c>), a lot in any bin, storage, workstation output or container (<c>Withdraw</c>), a
    /// person's held-out lot (<c>HandOver</c>, through <c>UnifiedHooks.HeldOutLookup</c>), and the carry of a person who is asleep,
    /// unconscious or dead (<c>Grab</c>). From an awake person's ordinary carry a TAKE is <see cref="MotorStatus.Resisted"/>: nothing
    /// moves and the holder perceives the attempt. No bin, lot or person is ever asked who it "belongs" to: the only refusals are
    /// reach, room, weight, count and existence.
    /// <para>Targets: <c>Lot</c> (any lot within reach, wherever it lies), <c>Npc</c> (that person's held-out lot for the actor if
    /// any, else the lot named by referent 1, else its first carried lot), <c>Building</c> (the first lot of its workstation output,
    /// else of its storage). <see cref="PrimitiveControl.Quantity"/> 0 takes the whole lot, else that many units.</para>
    /// </summary>
    public static partial class Motor
    {
        private struct TakeFrom
        {
            public Holder From;
            public int Lot, Count, Holder;
            /// <summary>D30 WP3: the person displaying a held-out stall lot (the giver of a hand-over from a bin; 0 otherwise).</summary>
            public int Giver;
            public Ware Ware;
            public MoveReason Why;
            public bool Resisted;
        }

        private static MotorStatus Take(GodState s, EventBuffer ev, Npc npc, UnifiedNpc u, in PrimitiveControl c, ControlOrigin origin, bool apply, out Ware taken)
        {
            taken = Ware.None;
            var st = ResolveTake(s, npc, in c, out var t);
            if (st != MotorStatus.Accepted) return st;
            taken = t.Ware;
            if (t.Resisted)
            {
                if (apply)
                {
                    var h = s.Unification.PersonOf(t.Holder);
                    if (h != null) { h.ResistedBy = npc.Id; h.ResistedTick = s.Tick; }
                    UnifiedHooks.OnTakeResisted(s, ev, npc.Id, t.Holder, t.Lot, origin);
                }
                return MotorStatus.Resisted;
            }
            st = DryMove(s, npc, t.From, t.Lot, t.Count, Holder.Carry(npc.Id), t.Why, t.Ware);
            if (st != MotorStatus.Accepted || !apply) return st;
            var r = Goods.Move(s, ev, t.From, t.Lot, t.Count, Holder.Carry(npc.Id), t.Why, npc.Id);
            if (!r.Ok) return StatusOf(r.Status);
            if (t.Giver != 0) // D30 WP3: observed as the hand-over it is (Goods reports carry-to-carry hand-overs only)
                God.Sim.Social.SocialHooks.OnHandOver(s, ev, new HandOver { Giver = t.Giver, Receiver = npc.Id, Ware = t.Ware, Count = t.Count, Lot = r.IntoLot, Reason = MoveReason.HandOver, FromOwner = r.Before, ToOwner = r.After });
            if (t.Holder != 0)
            {
                var h = s.Unification.PersonOf(t.Holder);
                WornGear.Released(h, s.Population.Find(t.Holder), t.Lot); // P2-4: either worn slot
                if (t.Why == MoveReason.Grab) UnifiedHooks.OnGrabbed(s, ev, npc.Id, t.Holder, r.IntoLot, t.Count, origin);
                if (t.Why == MoveReason.Grab && h != null) { h.GrabbedBy = npc.Id; h.GrabbedTick = s.Tick; } // S5: the body finds its loss (and who was at it)
            }
            s.Unification.Index.MarkDirty();
            return Start(s, u, Prim.Take, s.Tuning.Unification.UN2.TakeTicks, c.Target, origin, true);
        }

        private static MotorStatus ResolveTake(GodState s, Npc npc, in PrimitiveControl c, out TakeFrom t)
        {
            t = default;
            var p = s.Population;
            switch (c.Target.Kind)
            {
                case TargetKind.Lot:
                {
                    int lot = c.Target.Id;
                    if (lot <= 0) return MotorStatus.Invalid;
                    if (CarrySlotOf(npc, lot) >= 0) return MotorStatus.Invalid; // already in hand
                    if (FindGround(p, lot, out int node, out var gl)) { t.From = Holder.Ground(node); t.Lot = lot; t.Ware = gl.Ware; t.Why = MoveReason.PickUp; return Count(in c, gl.Count, ref t); }
                    foreach (var b in p.Bins)
                        if (FindInBin(b, lot, out var bl))
                        {
                            if (Buildings.BinRuined(s, b.Id)) return MotorStatus.Blocked; /* UN3b hunk (flagged): a ruined building's stores are Blocked */
                            t.From = Holder.Bin(b.Id); t.Lot = lot; t.Ware = bl.Ware; t.Why = MoveReason.Withdraw;
                            // D30 WP3: a stall lot held out to the taker by the person displaying it is a hand-over from that person
                            if (s.Unification.HoldOuts.Count > 0 && HeldOut(s, lot, out var sho) && sho.Npc != npc.Id && (sho.To == 0 || sho.To == npc.Id)
                                && Stalls.Displayed(s, p.Find(sho.Npc), lot)) { t.Why = MoveReason.HandOver; t.Giver = sho.Npc; }
                            return Count(in c, bl.Count, ref t);
                        }
                    // in someone's carry: only bodies within reach can be touched
                    var holder = CarrierNear(s, npc, lot);
                    if (holder == null) return MotorStatus.Invalid;
                    return FromPerson(s, npc, holder, lot, in c, ref t);
                }
                case TargetKind.Npc:
                {
                    var holder = p.Find(c.Target.Id);
                    if (holder == null || holder.Id == npc.Id || !Bodies.IsPerson(holder)) return MotorStatus.Invalid;
                    int lot = 0;
                    if (holder.Carry != null)
                    {
                        foreach (var l in holder.Carry)
                            if (!l.Empty && HeldOut(s, l.Id, out var ho) && (ho.To == 0 || ho.To == npc.Id)) { lot = l.Id; break; }
                        if (lot == 0 && c.R1.Kind == ReferentKind.Lot && CarrySlotOf(holder, c.R1.Id) >= 0) lot = c.R1.Id;
                        if (lot == 0) foreach (var l in holder.Carry) if (!l.Empty) { lot = l.Id; break; }
                    }
                    if (lot == 0) return MotorStatus.NotEnough;
                    return FromPerson(s, npc, holder, lot, in c, ref t);
                }
                case TargetKind.Building:
                {
                    var b = s.Unification.BuildingById(c.Target.Id);
                    if (b == null) return MotorStatus.Invalid;
                    if (!Buildings.Operational(s, b)) return MotorStatus.Blocked; // UN3b hunk (flagged): a ruined building's stores are Blocked
                    // S2: then the workstation's laid-out inputs (a person may take back what lies on the bench)
                    // S2b: the first lot the taker can hold (what it cannot lift is passed over); when none fits, the first lot (NoRoom).
                    // Slot k (1-3) reaches for the k-th ware seen there (StoreWares order, as the percept shows it); slot 0 any ware.
                    bool any = false; TakeFrom first = default;
                    var only = Ware.None;
                    if (c.Slot > 0)
                    {
                        only = NthStoreWare(s, b, c.Slot - 1);
                        if (only == Ware.None) return MotorStatus.NotEnough;
                    }
                    for (int bi = 0; bi < 3; bi++)
                    {
                        int binId = bi == 0 ? b.WorkOut : bi == 1 ? b.Storage : b.WorkIn;
                        var bin = binId != 0 ? Goods.BinById(p, binId) : null;
                        if (bin == null) continue;
                        foreach (var l in bin.Lots)
                            if (!l.Empty && (only == Ware.None || l.Ware == only))
                            {
                                var x = new TakeFrom { From = Holder.Bin(bin.Id), Lot = l.Id, Ware = l.Ware, Why = MoveReason.Withdraw };
                                // S2: from a store, a count above the lot's takes the whole lot (the taker cannot see how much lies there)
                                x.Count = c.Quantity > 0 && c.Quantity < l.Count ? c.Quantity : l.Count;
                                if (!any) { first = x; any = true; }
                                if (CarryFits(s, npc, x.Ware, x.Count, l)) { t = x; return MotorStatus.Accepted; }
                            }
                    }
                    if (any) { t = first; return MotorStatus.Accepted; }
                    return MotorStatus.NotEnough;
                }
                default: return MotorStatus.Invalid;
            }
        }

        /// <summary>
        /// S2b / R95 (d): the distinct wares a building's bins show, in the order a TAKE reaches them (workstation output, storage,
        /// laid-out inputs; lots in id order), written to <paramref name="into"/> from <paramref name="at"/>, at most <paramref name="max"/>.
        /// Returns how many. What a person standing within store reach sees there; TAKE slot k names the k-th.
        /// </summary>
        public static int StoreWares(GodState s, Building b, Ware[] into, int at, int max)
        {
            int n = 0;
            for (int k = 0; k < max; k++) { var w = NthStoreWare(s, b, k); if (w == Ware.None) break; into[at + k] = w; n++; }
            return n;
        }

        /// <summary>The <paramref name="k"/>-th distinct ware (0-based) in a building's bins in TAKE order, or <c>Ware.None</c>.</summary>
        public static Ware NthStoreWare(GodState s, Building b, int k)
        {
            var p = s.Population;
            int seen = 0;
            for (int bi = 0; bi < 3; bi++)
            {
                int binId = bi == 0 ? b.WorkOut : bi == 1 ? b.Storage : b.WorkIn;
                var bin = binId != 0 ? Goods.BinById(p, binId) : null;
                if (bin == null) continue;
                for (int i = 0; i < bin.Lots.Count; i++)
                {
                    var l = bin.Lots[i];
                    if (l.Empty || EarlierWare(p, b, bi, i, l.Ware)) continue;
                    if (seen == k) return l.Ware;
                    seen++;
                }
            }
            return Ware.None;
        }

        /// <summary>True when ware <paramref name="w"/> already showed before lot <paramref name="li"/> of bin <paramref name="bi"/>.</summary>
        private static bool EarlierWare(PopulationState p, Building b, int bi, int li, Ware w)
        {
            for (int bj = 0; bj <= bi; bj++)
            {
                int binId = bj == 0 ? b.WorkOut : bj == 1 ? b.Storage : b.WorkIn;
                var bin = binId != 0 ? Goods.BinById(p, binId) : null;
                if (bin == null) continue;
                int end = bj == bi ? li : bin.Lots.Count;
                for (int i = 0; i < end; i++) if (!bin.Lots[i].Empty && bin.Lots[i].Ware == w) return true;
            }
            return false;
        }

        private static MotorStatus FromPerson(GodState s, Npc npc, Npc holder, int lot, in PrimitiveControl c, ref TakeFrom t)
        {
            int slot = CarrySlotOf(holder, lot);
            if (slot < 0) return MotorStatus.Invalid;
            var l = holder.Carry[slot];
            t.From = Holder.Carry(holder.Id); t.Lot = lot; t.Ware = l.Ware; t.Holder = holder.Id;
            if (HeldOut(s, lot, out var ho) && ho.Npc == holder.Id && (ho.To == 0 || ho.To == npc.Id)) t.Why = MoveReason.HandOver;
            else if (Incapacitated(s, holder)) t.Why = MoveReason.Grab;
            else
            {
                // an awake person keeps hold: perceived only when the taker could actually touch the carry
                if (s.Territory.Grid.Distance(npc.Node, holder.Node) > Reach.Touch) return MotorStatus.OutOfReach;
                t.Resisted = true;
                return Count(in c, l.Count, ref t);
            }
            return Count(in c, l.Count, ref t);
        }

        /// <summary>
        /// The hold-out of a lot: UN7's <c>UnifiedHooks.HeldOutLookup</c> when it answers; otherwise the live (unexpired) record in
        /// <see cref="UnifiedState.HoldOuts"/> (the UN0 shape UN7 writes; fixtures write it directly until UN7 lands).
        /// </summary>
        public static bool HeldOut(GodState s, int lot, out HoldOut h)
        {
            if (UnifiedHooks.HeldOutLookup(s, lot, out h)) return true;
            foreach (var x in s.Unification.HoldOuts) if (x.Lot == lot && x.Expires >= s.Tick) { h = x; return true; }
            h = default; return false;
        }

        /// <summary>Asleep, unconscious (health at or below <c>UN2.UnconsciousHealthPermille</c>) or dead: the body cannot resist.</summary>
        public static bool Incapacitated(GodState s, Npc n) =>
            !n.Alive || n.Action.Asleep || n.HealthPermille <= s.Tuning.Unification.UN2.UnconsciousHealthPermille;

        private static MotorStatus Count(in PrimitiveControl c, int have, ref TakeFrom t)
        {
            int want = c.Quantity > 0 ? c.Quantity : have;
            if (want > have || want <= 0) return MotorStatus.NotEnough;
            t.Count = want;
            return MotorStatus.Accepted;
        }

        private static bool FindGround(PopulationState p, int lot, out int node, out ItemLot l)
        {
            var a = p.Lots;
            int lo = 0, hi = a.Count - 1;
            while (lo <= hi)
            {
                int mid = (lo + hi) >> 1;
                int v = a[mid].Lot.Id;
                if (v == lot) { node = a[mid].Node; l = a[mid].Lot; return !l.Empty; }
                if (v < lot) lo = mid + 1; else hi = mid - 1;
            }
            node = -1; l = default; return false;
        }

        private static bool FindInBin(LotBin b, int lot, out ItemLot l)
        {
            var a = b.Lots;
            int lo = 0, hi = a.Count - 1;
            while (lo <= hi)
            {
                int mid = (lo + hi) >> 1;
                int v = a[mid].Id;
                if (v == lot) { l = a[mid]; return !l.Empty; }
                if (v < lot) lo = mid + 1; else hi = mid - 1;
            }
            l = default; return false;
        }

        /// <summary>The person within touch reach of the actor (spatial index) whose carry holds <paramref name="lot"/>, or null.</summary>
        private static Npc CarrierNear(GodState s, Npc npc, int lot)
        {
            var ix = s.Unification.Index;
            var g = s.Territory.Grid;
            var p = s.Population;
            for (int dir = -1; dir < 6; dir++)
            {
                int node = dir < 0 ? npc.Node : g.Neighbour(npc.Node, dir);
                if (node < 0) continue;
                int n = ix.At(s, node, SpatialKind.Npc, s.Unification.Scratch);
                for (int i = 0; i < n; i++)
                {
                    var h = p.Find(s.Unification.Scratch[i].Id);
                    if (h != null && h.Id != npc.Id && h.Node == node && CarrySlotOf(h, lot) >= 0) return h;
                }
            }
            // The dead are not entities of the index (it holds living persons only). This used to scan every dead holder on the
            // touched nodes, which never matched: Kill spills the whole carry, and Goods fits nothing into a dead carry. D28 WP2
            // (W3-1, audit T7) drops the scan. The invariant U-C4 checks the premise, and the roster cross-check repeats the old scan.
            if (p.LivingCheck)
                foreach (var h in p.Npcs)
                    if (h.Id != npc.Id && Bodies.IsPerson(h) && !Bodies.IsLivingPerson(h) && g.Distance(h.Node, npc.Node) <= Reach.Touch && CarrySlotOf(h, lot) >= 0)
                        throw new System.InvalidOperationException("D28: dead holder " + h.Id + " carries lot " + lot);
            return null;
        }

        // ---------------- DROP ----------------

        /// <summary>DROP the source lot (or <see cref="PrimitiveControl.Quantity"/> units of it) on the ground at the actor's node.</summary>
        private static MotorStatus Drop(GodState s, EventBuffer ev, Npc npc, UnifiedNpc u, in PrimitiveControl c, ControlOrigin origin, bool apply)
        {
            int slot = CarrySlotOf(npc, c.SourceLot);
            if (slot < 0) return MotorStatus.Invalid;
            var l = npc.Carry[slot];
            int count = c.Quantity > 0 ? c.Quantity : l.Count;
            if (count > l.Count) return MotorStatus.NotEnough;
            var to = Holder.Ground(npc.Node);
            var st = DryMove(s, npc, Holder.Carry(npc.Id), c.SourceLot, count, to, MoveReason.Drop, l.Ware);
            if (st != MotorStatus.Accepted || !apply) return st;
            var r = Goods.Move(s, ev, Holder.Carry(npc.Id), c.SourceLot, count, to, MoveReason.Drop, npc.Id);
            if (!r.Ok) return StatusOf(r.Status);
            WornGear.Released(u, npc, c.SourceLot); // P2-4: either worn slot
            s.Unification.Index.MarkDirty();
            return Start(s, u, Prim.Drop, s.Tuning.Unification.UN2.DropTicks, new TargetRef(TargetKind.Node, npc.Node), origin, true, c.SourceLot);
        }

        // ---------------- the dry run of Goods.Move (no effect) ----------------

        /// <summary>The refusal <c>Goods.Move</c> would give (reach of <c>Reach.Of(why)</c>, room and weight), without moving anything.</summary>
        private static MotorStatus DryMove(GodState s, Npc npc, Holder from, int lot, int count, Holder to, MoveReason why, Ware w)
        {
            int reach = Reach.Of(why);
            if (reach >= 0 && (!Goods.InReach(s, npc.Id, from, reach) || !Goods.InReach(s, npc.Id, to, reach))) return MotorStatus.OutOfReach;
            switch (to.Kind)
            {
                case HolderKind.Carry:
                {
                    var t = s.Population.Find(to.Id);
                    if (t == null || !t.Alive) return MotorStatus.Invalid;
                    return CarryFits(s, t, w, count, ProbeOf(s, from, lot)) ? MotorStatus.Accepted : MotorStatus.NoRoom;
                }
                case HolderKind.Ground: return to.Id >= 0 && to.Id < s.Territory.Grid.Count ? MotorStatus.Accepted : MotorStatus.Invalid;
                case HolderKind.Bin:
                {
                    var b = Goods.BinById(s.Population, to.Id);
                    if (b == null) return MotorStatus.Invalid;
                    return b.WeightCap == 0 || b.Weight + PopulationModule.Weight(w) * count <= b.WeightCap ? MotorStatus.Accepted : MotorStatus.Full;
                }
            }
            return MotorStatus.Invalid;
        }

        /// <summary>The carry room rule of <c>Goods.Fits</c> (weight against the strength and a free or mergeable slot; a led or dragged
        /// ware needs empty hands, one at a time), without moving anything.</summary>
        private static bool CarryFits(GodState s, Npc t, Ware w, int count, in ItemLot probe)
        {
            if (UnifiedGoods.Hauled(s, w)) return UnifiedGoods.HaulFits(t, count); // S2b: led or dragged
            if (w == Ware.Water && count > Vessels.Room(s, t)) return false; // P2-2: water only in a carried vessel's free capacity
            int free = Unified.CarryStrength(s) - PopulationModule.CarryWeight(t);
            int wt = PopulationModule.Weight(w);
            if (free / (wt > 1 ? wt : 1) < count) return false;
            foreach (var l in t.Carry) if (l.Empty || UnifiedGoods.Mergeable(l, probe)) return true;
            return false;
        }

        private static ItemLot ProbeOf(GodState s, Holder from, int lot)
        {
            var p = s.Population;
            switch (from.Kind)
            {
                case HolderKind.Ground: return FindGround(p, lot, out _, out var g) ? g : default;
                case HolderKind.Bin: { var b = Goods.BinById(p, from.Id); return b != null && FindInBin(b, lot, out var l) ? l : default; }
                case HolderKind.Carry: { var n = p.Find(from.Id); int i = n != null ? CarrySlotOf(n, lot) : -1; return i >= 0 ? n.Carry[i] : default; }
            }
            return default;
        }

        private static MotorStatus StatusOf(MoveStatus m)
        {
            switch (m)
            {
                case MoveStatus.Ok: return MotorStatus.Accepted;
                case MoveStatus.NotEnough: return MotorStatus.NotEnough;
                case MoveStatus.NoRoom: return MotorStatus.NoRoom;
                case MoveStatus.OutOfReach: return MotorStatus.OutOfReach;
                default: return MotorStatus.Invalid;
            }
        }
    }
}
