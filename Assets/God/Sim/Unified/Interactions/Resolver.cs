using System.Collections.Generic;
using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// UN2 (contracts 23.5, 23.7, D9.1 b 2, D9.5 N1/E): the USE resolver. <c>USE(source or empty hand, target, slot)</c> matches the
    /// <see cref="InteractionDef"/> rows of the world's <see cref="InteractionBook"/> by target kind and the target's catalogue id (a
    /// row with <c>TargetCat</c> 0 matches any id of its kind, after the rows of the exact id), slot (0 = the first row whose source
    /// requirement the source meets; 1-3 = the row declared with that slot) and source requirement (<see cref="SourceReq"/>); checks the
    /// row's reach; takes the row's ticks (a RecipeWork row with Ticks 0: the selected recipe's labour ticks), then shortens them by the
    /// source lot's best tool multiplier among the row's effects whose target filter admits the target or the recipe (P2-4; minimum 1:
    /// a tool never gates); calls every effect's <c>Validate</c> at the start (a refusal is the submission's result) and its
    /// <c>Apply</c> only at completion (in row order; a refused effect stops the row). An interruption cancels the unfinished application; completed applications persist. No row,
    /// no effect and no output before completion. Unknown designs (a USE on a placement) are <see cref="MotorStatus.NotKnown"/>.
    /// </summary>
    public static class Resolver
    {
        /// <summary>The source classes of <see cref="SourceReq.Class"/> (a default until UN3a's catalogue defines classes; DEV_LOG UN2 record).</summary>
        public static class SourceClass
        {
            public const int Food = 1, Gear = 2, Tool = 3, Strike = 4;
        }

        /// <summary>The resolved target: where it is and its catalogue id (0 when it has none).</summary>
        public struct Resolved
        {
            public int Node;
            public ushort Cat;
        }

        /// <summary>Where a target is and what catalogue id it has; false when it does not exist.</summary>
        public static bool ResolveTarget(GodState s, Npc npc, UnifiedNpc u, in PrimitiveControl c, out Resolved r)
        {
            r = default;
            var book = s.Unification.Book;
            var p = s.Population;
            var w = s.Unification;
            int id = c.Target.Id;
            switch (c.Target.Kind)
            {
                case TargetKind.Self: r.Node = npc.Node; return true;
                case TargetKind.Npc: { var t = p.Find(id); if (t == null || !Bodies.IsPerson(t)) return false; r.Node = t.Node; return true; }
                case TargetKind.Node: if (!s.Territory.Grid.IsValid(id)) return false; r.Node = id; return true;
                case TargetKind.Facing:
                {
                    int n = s.Territory.Grid.Neighbour(npc.Node, u.Facing);
                    if (n < 0) return false;
                    r.Node = n; return true;
                }
                case TargetKind.Placement: if (!s.Territory.Grid.IsValid(id)) return false; r.Node = id; r.Cat = c.Design; return true;
                case TargetKind.Building: { var b = w.BuildingById(id); if (b == null) return false; r.Node = b.Node; r.Cat = b.Cat; return true; }
                case TargetKind.Site: { var x = w.SiteById(id); if (x == null) return false; r.Node = x.Node; r.Cat = x.Design; return true; }
                case TargetKind.ForagePlace: foreach (var x in w.ForagePlaces) if (x.Id == id) { r.Node = x.Node; r.Cat = book.OfWare((Ware)x.Ware)?.CatId ?? 0; return true; } return false;
                case TargetKind.RawNode: foreach (var x in w.RawNodes) if (x.Id == id) { r.Node = x.Node; r.Cat = book.OfWare((Ware)x.Ware)?.CatId ?? 0; return true; } return false;
                case TargetKind.WaterPoint: foreach (var x in w.WaterPoints) if (x.Id == id) { r.Node = x.Node; r.Cat = book.OfWare(Ware.Water)?.CatId ?? 0; return true; } return false; // the catalogue's Water rows (drink, wash); salt is refused by the handler
                case TargetKind.Lot: case TargetKind.Fixture:
                {
                    if (!LocateLot(s, id, out var node, out var ware)) return false;
                    r.Node = node; r.Cat = book.OfWare(ware)?.CatId ?? 0; return true;
                }
                default: return false;
            }
        }

        /// <summary>A lot anywhere (ground, bin, carry): its node and ware.</summary>
        public static bool LocateLot(GodState s, int lot, out int node, out Ware ware)
        {
            node = -1; ware = Ware.None;
            if (lot <= 0) return false;
            var p = s.Population;
            foreach (var g in p.Lots) if (g.Lot.Id == lot && !g.Lot.Empty) { node = g.Node; ware = g.Lot.Ware; return true; }
            foreach (var b in p.Bins) foreach (var l in b.Lots) if (l.Id == lot && !l.Empty) { node = b.Node; ware = l.Ware; return true; }
            // D28 WP2 (W3-1): the living roster. A dead carry is empty (U-C4), and the order among the living is unchanged.
            foreach (var n in p.Living) if (n.Carry != null) foreach (var l in n.Carry) if (!l.Empty && l.Id == lot) { node = n.Node; ware = l.Ware; return true; }
            if (p.LivingCheck) foreach (var n in p.Npcs) if (!n.Alive && n.Carry != null) foreach (var l in n.Carry) if (!l.Empty && l.Id == lot) throw new System.InvalidOperationException("D28: dead " + n.Id + " carries lot " + lot);
            return false;
        }

        /// <summary>True when the source lot (default when 0: the empty hand) meets the row's requirement.</summary>
        public static bool SourceMeets(InteractionBook book, InteractionDef row, int sourceLot, Ware ware)
        {
            switch (row.Source)
            {
                case SourceReq.EmptyHand: return sourceLot == 0;
                case SourceReq.Any: return sourceLot != 0; // UN3b hunk (flagged): "Source Any: any carried lot" (catalogue convention, R88); an empty hand meets only EmptyHand rows
                case SourceReq.Ware: return sourceLot != 0 && (int)ware == row.SourceArg;
                case SourceReq.Tool: return sourceLot != 0 && (book.OfWare(ware)?.CatId ?? 0) == row.SourceArg;
                case SourceReq.Class:
                {
                    if (sourceLot == 0) return false;
                    var o = book.OfWare(ware);
                    switch (row.SourceArg)
                    {
                        case SourceClass.Food: return Wares.IsFood(ware);
                        case SourceClass.Gear: return Wares.IsGear(ware);
                        case SourceClass.Tool: return o != null && o.ToolMultiplier.Count > 0;
                        case SourceClass.Strike: return o != null && o.StrikeAttack > 0;
                        default: return false;
                    }
                }
                default: return false;
            }
        }

        /// <summary>The matching row index of the book (-1 none): exact catalogue id first, then the kind's wildcard rows.</summary>
        public static int Match(InteractionBook book, TargetKind kind, ushort cat, byte slot, int sourceLot, Ware ware, out bool anyRow)
        {
            anyRow = false;
            for (int pass = 0; pass < 2; pass++)
            {
                ushort key = pass == 0 ? cat : (ushort)0;
                if (pass == 1 && cat == 0) break;
                int first = book.RowsOf(kind, key, out int n);
                for (int i = first; i < first + n; i++)
                {
                    var row = book.Row(i);
                    anyRow = true;
                    if (slot != 0 && row.Slot != slot) continue;
                    if (SourceMeets(book, row, sourceLot, ware)) return i;
                }
            }
            return -1;
        }

        /// <summary>P5: rows an injured body still performs at full speed (strike, eat, drink, treat, occupy: the body's own care).</summary>
        private static bool Exempt(InteractionDef row)
        {
            if (row.Effects.Count == 0) return true;
            switch (row.Effects[0].Kind)
            {
                case EffectKind.Strike: case EffectKind.Shoot: case EffectKind.Eat: case EffectKind.DrinkWash: case EffectKind.Treat: case EffectKind.Occupy: case EffectKind.Relieve: return true; // D30: a shot is a blow
                default: return false;
            }
        }

        /// <summary>P5 (D9 physics): injury at or above <c>UN8.InjuryStopsWork</c> refuses work rows.</summary>
        public static bool TooInjured(GodState s, Npc npc, InteractionDef row) =>
            Unified.ConflictOn(s) && npc.Injury / 1000 >= s.Tuning.Unification.UN8.InjuryStopsWork && !Exempt(row);

        /// <summary>P5: work takes proportionally longer between <c>InjurySlowsWork</c> and <c>InjuryStopsWork</c> (x1 to x3).</summary>
        public static int InjuredDuration(GodState s, Npc npc, InteractionDef row, int ticks)
        {
            if (!Unified.ConflictOn(s) || npc.Injury == 0 || Exempt(row)) return ticks;
            var tu = s.Tuning.Unification.UN8;
            int inj = npc.Injury / 1000;
            if (inj <= tu.InjurySlowsWork) return ticks;
            int span = System.Math.Max(1, tu.InjuryStopsWork - tu.InjurySlowsWork);
            long t = (long)ticks * (1000 + 2000L * System.Math.Min(span, inj - tu.InjurySlowsWork) / span) / 1000;
            return (int)System.Math.Min(int.MaxValue, t);
        }

        /// <summary>The row's own duration for this source (no recipe): <see cref="ToolTicks"/> of the row's Ticks with the row's target id, at least 1.</summary>
        public static int Duration(InteractionBook book, InteractionDef row, Ware sourceWare, int sourceLot) =>
            ToolTicks(book, row, sourceWare, sourceLot, row.TargetCat, 0, row.Ticks);

        /// <summary>
        /// P2-4 (P2_TIERS_DESIGN 3.1): the permille the held tool applies to this row (1000: none): the smallest multiplier of the source
        /// object whose effect occurs anywhere in the row and whose target is 0 (any), the resolved target's catalogue id or the selected
        /// recipe id. Pure read of the frozen catalogue.
        /// </summary>
        public static int ToolPermille(InteractionBook book, InteractionDef row, Ware sourceWare, int sourceLot, ushort targetCat, ushort recipe)
        {
            if (sourceLot == 0 || row == null || row.Effects.Count == 0) return 1000;
            var o = book.OfWare(sourceWare);
            if (o == null) return 1000;
            int best = 1000; bool any = false;
            foreach (var m in o.ToolMultiplier)
            {
                if (m.Target != 0 && m.Target != targetCat && (recipe == 0 || m.Target != recipe)) continue;
                bool has = false;
                foreach (var e in row.Effects) if (e.Kind == m.Effect) { has = true; break; }
                if (!has) continue;
                if (!any || m.Permille < best) { best = m.Permille; any = true; }
            }
            return any ? best : 1000;
        }

        /// <summary>P2-4: <paramref name="ticks"/> (the base: row ticks or recipe labour) x the tool's permille, at least 1.</summary>
        public static int ToolTicks(InteractionBook book, InteractionDef row, Ware sourceWare, int sourceLot, ushort targetCat, ushort recipe, int ticks)
        {
            long t = ticks;
            int pm = ToolPermille(book, row, sourceWare, sourceLot, targetCat, recipe);
            if (pm != 1000) t = t * pm / 1000;
            return t < 1 ? 1 : (int)System.Math.Min(int.MaxValue, t);
        }

        private static EffectCall CallOf(int actor, in PrimitiveControl c, ControlOrigin origin, InteractionDef row, int effect, int progress) =>
            new EffectCall
            {
                Actor = actor, Control = c, Origin = origin, Row = row, Effect = row.Effects.Count > effect ? row.Effects[effect] : default,
                Target = c.Target, SourceLot = c.SourceLot, Progress = progress,
            };

        /// <summary>USE: match, reach, validate; with <paramref name="apply"/> the action starts (nothing applies before completion).</summary>
        public static MotorStatus Start(GodState s, EventBuffer ev, Npc npc, UnifiedNpc u, in PrimitiveControl c, ControlOrigin origin, bool apply)
        {
            var book = s.Unification.Book;
            Ware ware = Ware.None;
            if (c.SourceLot != 0)
            {
                int slot = Motor.CarrySlotOf(npc, c.SourceLot);
                if (slot < 0) return MotorStatus.Invalid;
                ware = npc.Carry[slot].Ware;
            }
            if (c.Target.Kind == TargetKind.Placement && !Knowledge.KnowsDesign(u.Brain, c.Design)) return MotorStatus.NotKnown;
            if (!ResolveTarget(s, npc, u, in c, out var r)) return MotorStatus.Invalid;
            int row = Match(book, c.Target.Kind, r.Cat, c.Slot, c.SourceLot, ware, out _);
            if (row < 0) return MotorStatus.NoInteraction;
            var def = book.Row(row);
            if (PrimitiveRows.Off(s, def)) return MotorStatus.Disabled; // D26: the bare-hands rows switched off
            if (s.Territory.Grid.Distance(npc.Node, r.Node) > def.Reach) return MotorStatus.OutOfReach;
            if (TooInjured(s, npc, def)) return MotorStatus.NotEnough; // P5: a badly injured body cannot work (it can still strike, eat and drink)
            var table = s.Unification.Effects;
            for (int e = 0; e < def.Effects.Count; e++)
            {
                var call = CallOf(npc.Id, in c, origin, def, e, 0);
                var st = table.Validate(s, in call);
                if (st != MotorStatus.Accepted) return st;
            }
            if (!apply) return MotorStatus.Accepted;
            int ticks = Workstations.Duration(s, def, in c, def.Ticks); // UN3b hunk (flagged): a RecipeWork row with Ticks 0 runs its recipe's LabourTicks (R88)
            var recipe = Workstations.SelectedRecipe(s, def, in c);
            ticks = ToolTicks(book, def, ware, c.SourceLot, r.Cat, recipe != null ? recipe.Id : (ushort)0, ticks); // P2-4: base -> recipe -> tool -> injury -> practice
            ticks = InjuredDuration(s, npc, def, ticks);
            ticks = Practice.Duration(s, u, def, r.Cat, ticks); // S4 (H12): a practised activity goes faster
            Motor.Start(s, u, Prim.Use, ticks, c.Target, origin, true, c.SourceLot, c.Slot);
            u.ActionDesign = c.Design; u.ActionCat = r.Cat; u.ActionRow = row; u.ActionRowKey = book.FrozenIndex(row);
            var first = CallOf(npc.Id, in c, origin, def, 0, 0);
            UnifiedHooks.OnInteractionStarted(s, ev, in first);
            return MotorStatus.Accepted;
        }

        /// <summary>
        /// P2-4b (D25.19): a completed use wears the held tool by one use when its multiplier applied to the row and the lot has uses
        /// left (lots made at a workstation get their object's <see cref="ObjectDef.Uses"/>; a lot with 0 uses never wears).
        /// </summary>
        private static bool Wears(GodState s, Npc npc, InteractionDef def, in PrimitiveControl c, ushort targetCat)
        {
            if (c.SourceLot == 0) return false;
            int slot = Motor.CarrySlotOf(npc, c.SourceLot);
            if (slot < 0 || npc.Carry[slot].Uses <= 0) return false;
            var book = s.Unification.Book;
            var o = book.OfWare(npc.Carry[slot].Ware);
            if (o == null || o.Uses <= 0) return false;
            var recipe = Workstations.SelectedRecipe(s, def, in c);
            return ToolPermille(book, def, npc.Carry[slot].Ware, c.SourceLot, targetCat, recipe != null ? recipe.Id : (ushort)0) < 1000;
        }

        /// <summary>The USE ran its ticks: every effect applies now, in row order; the first refusal is the result.</summary>
        public static MotorStatus Complete(GodState s, EventBuffer ev, Npc npc, UnifiedNpc u)
        {
            var book = s.Unification.Book;
            if (u.ActionRow < 0 || u.ActionRow >= book.RowCount) return MotorStatus.NoInteraction;
            var def = book.Row(u.ActionRow);
            var c = new PrimitiveControl { Control = Prim.Use, Actor = npc.Id, SourceLot = u.ActionSource, Target = u.ActionTarget, Slot = u.ActionSlot, Design = u.ActionDesign };
            var table = s.Unification.Effects;
            bool wears = Wears(s, npc, def, in c, u.ActionCat); // P2-4b: decided before the effects change the bench
            var result = MotorStatus.Accepted;
            for (int e = 0; e < def.Effects.Count; e++)
            {
                var call = CallOf(npc.Id, in c, u.ActionOrigin, def, e, u.ActionTotal);
                var st = table.Apply(s, ev, in call);
                if (st != MotorStatus.Accepted) { result = st; break; } // a refused effect stops the row: later effects do not apply
            }
            if (wears && result == MotorStatus.Accepted && Goods.Wear(s, ev, Holder.Carry(npc.Id), c.SourceLot, npc.Id)) WornGear.Released(s, npc, c.SourceLot); // worn out
            Practice.Gain(s, u, def, u.ActionCat, result); // S4 (H12): practice from experience
            var done = CallOf(npc.Id, in c, u.ActionOrigin, def, 0, u.ActionTotal);
            UnifiedHooks.OnInteractionCompleted(s, ev, in done, result);
            s.Unification.Index.MarkDirty();
            return result;
        }
    }
}


namespace God.Sim.Unified
{
    /// <summary>
    /// UN2 (contracts 23.7): the resolver's immutable view of the catalogue: object and building definitions by <see cref="CatId"/>,
    /// objects by ware, and every <see cref="InteractionDef"/> row of every definition in one table sorted by (target kind, target
    /// catalogue id), declaration order kept within a key (objects by CatId, then buildings by CatId, then extra rows). Lookups are
    /// binary searches over sorted arrays; nothing is a dictionary. <see cref="Default"/> is the generated <see cref="Catalogue"/>
    /// (empty until UN3a); tests build their own from code-defined rows.
    /// </summary>
    public sealed class InteractionBook
    {
        public static readonly InteractionBook Default = new InteractionBook(Catalogue.Objects, Catalogue.Buildings, ConflictRows.EmptyHandStrike, PrimitiveRows.BarePlay, PrimitiveRows.BareRest); // P5: the empty hand strikes (manifest fix E); D26: bare-hands play and rest (late rows)

        private readonly ReadOnlyArray<ObjectDef> _objects;   // by CatId
        private readonly ReadOnlyArray<ObjectDef> _byWare;    // by ware (first CatId of a ware wins)
        private readonly ReadOnlyArray<BuildingDef> _buildings; // by CatId
        private readonly ReadOnlyArray<InteractionDef> _rows;  // by (kind, cat), stable
        private readonly ReadOnlyArray<int> _keys;             // kind << 16 | cat, parallel to _rows

        public InteractionBook(IEnumerable<ObjectDef> objects, IEnumerable<BuildingDef> buildings, params InteractionDef[] extraRows)
        {
            var o = new List<ObjectDef>(); if (objects != null) foreach (var x in objects) if (x != null) o.Add(x);
            var b = new List<BuildingDef>(); if (buildings != null) foreach (var x in buildings) if (x != null) b.Add(x);
            o.Sort((x, y) => x.CatId.CompareTo(y.CatId));
            b.Sort((x, y) => x.CatId.CompareTo(y.CatId));
            var w = new List<ObjectDef>(o);
            Stable(w, (x, y) => ((int)x.Ware).CompareTo((int)y.Ware));
            var rows = new List<InteractionDef>();
            foreach (var x in o) foreach (var r in x.Interactions) rows.Add(r);
            foreach (var x in b) foreach (var r in x.Interactions) rows.Add(r);
            if (extraRows != null) foreach (var r in extraRows) if (r != null) rows.Add(r);
            Stable(rows, (x, y) => Key(x.TargetKind, x.TargetCat).CompareTo(Key(y.TargetKind, y.TargetCat)));
            var keys = new int[rows.Count];
            for (int i = 0; i < keys.Length; i++) keys[i] = Key(rows[i].TargetKind, rows[i].TargetCat);
            _objects = new ReadOnlyArray<ObjectDef>(o); _byWare = new ReadOnlyArray<ObjectDef>(w); _buildings = new ReadOnlyArray<BuildingDef>(b);
            _rows = new ReadOnlyArray<InteractionDef>(rows); _keys = new ReadOnlyArray<int>(keys);
            // D20: rows added after the index was frozen (the communal hall's construction rows) get frozen numbers after every other row
            // D26: the primitive rows come after those (a second tier), so adding them moves no existing row's frozen number
            var frozen = new int[rows.Count]; int late = 0, later = 0;
            foreach (var r in rows) if (PrimitiveRows.Is(r)) later++; else if (LateRow(r)) late++;
            int early = 0, lateK = 0, laterK = 0;
            for (int i = 0; i < rows.Count; i++)
                frozen[i] = PrimitiveRows.Is(rows[i]) ? rows.Count - later + laterK++ : LateRow(rows[i]) ? rows.Count - later - late + lateK++ : early++;
            _frozen = new ReadOnlyArray<int>(frozen);
        }

        private readonly ReadOnlyArray<int> _frozen;
        private static bool LateRow(InteractionDef r) => (r.TargetCat == 2001 || r.TargetCat == 2063) && (r.TargetKind == TargetKind.Placement || r.TargetKind == TargetKind.Site) // D23: + the road's rows
            || r.TargetCat == 2001 && r.TargetKind == TargetKind.Building && HasPlaceSite(r); // D25.7: the hall's upgrade-l2 row (city)

        private static bool HasPlaceSite(InteractionDef r)
        {
            if (r.Effects == null) return false;
            foreach (var e in r.Effects) if (e.Kind == EffectKind.PlaceSite) return true;
            return false;
        }

        /// <summary>D20: the row's number in the index as it was before rows were added to existing designs (what the state hash records), -1 none.</summary>
        public int FrozenIndex(int row) => row >= 0 && row < _frozen.Count ? _frozen[row] : row;

        private static int Key(TargetKind k, ushort cat) => ((int)k << 16) | cat;

        /// <summary>A stable insertion sort (List.Sort is not stable).</summary>
        private static void Stable<T>(List<T> a, System.Comparison<T> cmp)
        {
            for (int i = 1; i < a.Count; i++)
            {
                var x = a[i]; int j = i - 1;
                while (j >= 0 && cmp(a[j], x) > 0) { a[j + 1] = a[j]; j--; }
                a[j + 1] = x;
            }
        }

        public int RowCount => _rows.Count;
        public InteractionDef Row(int i) => _rows[i];

        /// <summary>The first row index of (kind, cat), and how many rows share that key (0 when none).</summary>
        public int RowsOf(TargetKind kind, ushort cat, out int count)
        {
            int key = Key(kind, cat);
            int lo = 0, hi = _keys.Count;
            while (lo < hi) { int mid = (lo + hi) >> 1; if (_keys[mid] < key) lo = mid + 1; else hi = mid; }
            int end = lo;
            while (end < _keys.Count && _keys[end] == key) end++;
            count = end - lo;
            return lo;
        }

        public ObjectDef Object(ushort id)
        {
            int lo = 0, hi = _objects.Count - 1;
            while (lo <= hi) { int mid = (lo + hi) >> 1; var v = _objects[mid].CatId; if (v == id) return _objects[mid]; if (v < id) lo = mid + 1; else hi = mid - 1; }
            return null;
        }

        public BuildingDef Building(ushort id)
        {
            int lo = 0, hi = _buildings.Count - 1;
            while (lo <= hi) { int mid = (lo + hi) >> 1; var v = _buildings[mid].CatId; if (v == id) return _buildings[mid]; if (v < id) lo = mid + 1; else hi = mid - 1; }
            return null;
        }

        /// <summary>The object definition of a ware (the lowest CatId of that ware), or null.</summary>
        public ObjectDef OfWare(Ware w)
        {
            int lo = 0, hi = _byWare.Count;
            while (lo < hi) { int mid = (lo + hi) >> 1; if ((int)_byWare[mid].Ware < (int)w) lo = mid + 1; else hi = mid; }
            return lo < _byWare.Count && _byWare[lo].Ware == w ? _byWare[lo] : null;
        }
    }
}
