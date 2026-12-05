using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// UN3b (§D9.5 F/G2, manifest fix D): workstations and hearths. Recipes are catalogue rows (<see cref="RecipeDef"/> of the
    /// building's design): a new recipe needs no code. A USE <c>work</c>/<c>cook</c> (the RecipeWork row) names its recipe by the
    /// effect's A, else by the control's design id (the output object's CatId; a second station's id is <c>10000 k + CatId</c>),
    /// else the design's only recipe. It runs the recipe's <c>LabourTicks</c> (catalogue convention: the row's Ticks are 0) and at
    /// completion consumes the inputs (<c>ProcessInput</c>) and produces the outputs (<c>Crafted</c>). Inputs are read from the
    /// WorkInput bin, or from the Storage bin of a building without one (the hall's hearth); outputs go to WorkOutput, else Storage.
    /// <b>No knowledge or consent flag gates a recipe</b>; any able person may work any workstation.
    /// <para>A hearth holds burning time: <c>USE</c> wood on it consumes the wood (<c>ProcessInput</c>) and adds the Fuel row's A ticks;
    /// while lit it burns one tick per tick and every <c>WarmthPeriodTicks</c> relieves Warmth of the persons within its radius.</para>
    /// </summary>
    public static class Workstations
    {
        public static int InputBin(Building b) => b.WorkIn != 0 ? b.WorkIn : b.Storage;
        public static int OutputBin(Building b) => b.WorkOut != 0 ? b.WorkOut : b.Storage;

        /// <summary>The recipe a RecipeWork use selects, or null.</summary>
        public static RecipeDef RecipeOf(GodState s, Building b, short effectA, ushort design)
        {
            var def = Buildings.DefOf(s, b);
            if (def == null) return null;
            // Phase 2: a design that names a recipe id exactly selects that recipe, even when an earlier recipe of the station makes
            // the same output (10000 k + CatId); the brain's work USE names no design (the bench decides), so its runs are unchanged
            if (effectA == 0 && design != 0) foreach (var r in def.Recipes) if (r.Id == design) return r;
            foreach (var r in def.Recipes)
            {
                if (effectA != 0) { if (r.Id == (ushort)effectA) return r; continue; }
                if (design != 0 && (r.Id == design || r.Id % 10000 == design)) return r;
            }
            if (effectA != 0 || design != 0) return null;
            if (def.Recipes.Count == 1) return def.Recipes[0];
            return ByInputs(s, b, def);
        }

        /// <summary>
        /// S2 (lead default): at a station of several recipes, a work USE that names none makes what the laid-out inputs make: the
        /// recipe whose inputs equal the input bin's contents exactly (every ware and count); several such (the same inputs): the first
        /// in catalogue order. Physics, not knowledge: what lies on the bench decides the product. Null when nothing matches.
        /// </summary>
        public static RecipeDef ByInputs(GodState s, Building b, BuildingDef def)
        {
            int bin = InputBin(b);
            var x = bin != 0 ? Goods.BinById(s.Population, bin) : null;
            if (x == null) return null;
            int total = 0;
            foreach (var l in x.Lots) if (!l.Empty) total += l.Count;
            if (total == 0) return null;
            foreach (var r in def.Recipes)
            {
                if (r.MinLevel > b.Level) continue; // P2-3c: an upgrade's recipe needs its level
                int need = 0; bool ok = true;
                foreach (var q in r.Inputs) { need += q.Count; if (CountIn(s, bin, q.Ware) != q.Count) { ok = false; break; } }
                if (ok && need == total) return r;
            }
            return null;
        }

        /// <summary>Units of a ware in a bin.</summary>
        public static int CountIn(GodState s, int bin, Ware w)
        {
            var x = bin != 0 ? Goods.BinById(s.Population, bin) : null;
            if (x == null) return 0;
            int n = 0;
            foreach (var l in x.Lots) if (!l.Empty && l.Ware == w) n += l.Count;
            return n;
        }

        /// <summary>The capacity of an output bin for a recipe's outputs: WorkOutCap minus what lies there, or the storage room plus the inputs the recipe frees.</summary>
        public static int OutputRoom(GodState s, Building b, RecipeDef r)
        {
            if (b.WorkOut != 0) return s.Tuning.Unification.UN3.WorkOutCap - Buildings.Units(s, b.WorkOut);
            if (b.Storage == 0) return 0;
            int freed = 0;
            if (b.WorkIn == 0) foreach (var q in r.Inputs) freed += q.Count;
            return Buildings.Room(s, b) + freed;
        }

        /// <summary>The physical checks of a recipe: operational (<c>Blocked</c>), inputs present (<c>NotEnough</c>), output room (<c>Full</c>).</summary>
        public static MotorStatus CanRun(GodState s, Building b, RecipeDef r)
        {
            if (r.MinLevel > b.Level) return MotorStatus.NoInteraction; // P2-3c: a recipe of a higher level (an upgrade) is not offered here
            if (!Buildings.Operational(s, b)) return MotorStatus.Blocked;
            int bin = InputBin(b);
            foreach (var q in r.Inputs) if (CountIn(s, bin, q.Ware) < q.Count) return MotorStatus.NotEnough;
            int outs = 0;
            foreach (var q in r.Outputs) outs += OutCount(s, q);
            if (OutputRoom(s, b, r) < outs) return MotorStatus.Full;
            return MotorStatus.Accepted;
        }

        /// <summary>D18 / D15.4: the units a recipe output yields: a processed food (edible, no forage place) gives
        /// <c>D18.MadeFoodPortions</c> portions per catalogue unit (1 = today); every other output its catalogue count.</summary>
        public static int OutCount(GodState s, WareQty q)
        {
            if (s.Tuning.Unification.D18.FoodAccounting != 0) return ExplicitOut(q); // D30 WP1: the catalogue's servings, no multiplier
            int k = s.Tuning.Unification.D18.MadeFoodPortions;
            return k > 1 && IsMadeFood(q.Ware) ? q.Count * k : q.Count;
        }

        /// <summary>D30 WP1 (explicit food accounting): a recipe output of a processed food yields its row's stated servings
        /// (<see cref="WareQty.Servings"/>; the static audit requires one on every such output); any other output its count.</summary>
        public static int ExplicitOut(WareQty q) => q.Servings > 0 && IsMadeFood(q.Ware) ? q.Servings : q.Count;

        /// <summary>D18: a processed food: a catalogue food (nutrition) that no forage place yields.</summary>
        public static bool IsMadeFood(Ware w)
        {
            if (HexTypes.ForageIndex(w) >= 0) return false;
            var o = InteractionBook.Default.OfWare(w);
            return o != null && o.Nutrition > 0;
        }

        /// <summary>P2-4b: the uses a made unit of a ware lasts (its object's <see cref="ObjectDef.Uses"/>; 0 never wears).</summary>
        public static int UsesOf(GodState s, Ware w) => s.Unification.Book.OfWare(w)?.Uses ?? 0;

        /// <summary>Runs a recipe now (the caller checked it): inputs consumed exactly, outputs produced; returns the output units.</summary>
        public static int Run(GodState s, EventBuffer ev, Building b, RecipeDef r, int actor)
        {
            // D30 catalogue B (workbook "live animal identity"): a living animal that is both an input and an output of the recipe (the
            // sheep that is shorn) is not consumed and remade: the same lot moves from the bench to the output, keeping its identity
            int outs = KeepLiving(s, ev, b, r, actor);
            ConsumeInputs(s, ev, b, r, actor, true);
            foreach (var q in r.Outputs)
            {
                int n = OutCount(s, q) - Kept(r, q.Ware);
                outs += Produce(s, ev, b, q.Ware, n, actor); // D18: portions of a processed food (catalogue count by default)
            }
            UnifiedLife.RecipeDone(s, ev, actor, r); // S3 (D9.11): watchers nearby may learn the recipe
            return outs;
        }

        /// <summary>Consumes a recipe's inputs exactly from the input bin (<c>ProcessInput</c>; the caller checked they are there).</summary>
        public static void ConsumeInputs(GodState s, EventBuffer ev, Building b, RecipeDef r, int actor) => ConsumeInputs(s, ev, b, r, actor, false);

        /// <summary>D30: the units of a living ware a recipe both takes and gives back (min of its input and output counts; 0 for any other ware).</summary>
        public static int Kept(RecipeDef r, Ware w)
        {
            if (!UnifiedGoods.Led(w)) return 0;
            int i = 0, o = 0;
            foreach (var q in r.Inputs) if (q.Ware == w) i += q.Count;
            foreach (var q in r.Outputs) if (q.Ware == w) o += q.Count;
            return i < o ? i : o;
        }

        /// <summary>D30: moves the kept living units (<see cref="Kept"/>) from the input bin to the output bin as they are
        /// (<c>MoveReason.Returned</c>); returns the units moved.</summary>
        static int KeepLiving(GodState s, EventBuffer ev, Building b, RecipeDef r, int actor)
        {
            int moved = 0, inBin = InputBin(b);
            for (int i = 0; i < r.Inputs.Count; i++)
            {
                var q = r.Inputs[i];
                bool seen = false;
                for (int j = 0; j < i; j++) if (r.Inputs[j].Ware == q.Ware) seen = true;
                if (seen) continue; // a ware listed twice is kept once (Kept sums its lines)
                int left = Kept(r, q.Ware);
                while (left > 0)
                {
                    var x = Goods.BinById(s.Population, inBin);
                    int lot = 0, have = 0;
                    foreach (var l in x.Lots) if (!l.Empty && l.Ware == q.Ware) { lot = l.Id; have = l.Count; break; }
                    if (lot == 0) break;
                    int take = have < left ? have : left;
                    var m = Goods.Move(s, ev, Holder.Bin(inBin), lot, take, Holder.Bin(OutputBin(b)), MoveReason.Returned, actor);
                    if (!m.Ok) break;
                    left -= take; moved += take;
                }
            }
            return moved;
        }

        static void ConsumeInputs(GodState s, EventBuffer ev, Building b, RecipeDef r, int actor, bool keptLiving)
        {
            int inBin = InputBin(b);
            foreach (var q in r.Inputs)
            {
                int left = q.Count - (keptLiving ? Kept(r, q.Ware) : 0);
                while (left > 0)
                {
                    var x = Goods.BinById(s.Population, inBin);
                    int lot = 0, have = 0;
                    foreach (var l in x.Lots) if (!l.Empty && l.Ware == q.Ware) { lot = l.Id; have = l.Count; break; }
                    if (lot == 0) break;
                    int take = have < left ? have : left;
                    Goods.Consume(s, ev, Holder.Bin(inBin), lot, take, ConsumeReason.ProcessInput, actor, b.Id);
                    left -= take;
                }
            }
        }

        /// <summary>Produces <paramref name="n"/> units of an output into the output bin (<c>Crafted</c>, origin the building); returns the units made.</summary>
        public static int Produce(GodState s, EventBuffer ev, Building b, Ware w, int n, int actor)
        {
            if (n <= 0) return 0;
            int lot = Goods.Produce(s, ev, Holder.Bin(OutputBin(b)), w, n, PhysFx.SpoilDayOf(s, w), UsesOf(s, w), Owner.None, ProduceReason.Crafted, actor, b.Id);
            if (lot == 0) return 0;
            UnifiedGoods.SetSource(s, lot, OriginSource.Building, b.Id);
            return n;
        }

        /// <summary>The duration of a RecipeWork (P2-3: or Plant) row whose Ticks are 0: the selected recipe's <c>LabourTicks</c> (else <paramref name="ticks"/>).</summary>
        public static int Duration(GodState s, InteractionDef row, in PrimitiveControl c, int ticks)
        {
            if (row != null && row.Effects.Count > 0 && row.Effects[0].Kind == EffectKind.Transport) return TransportHandler.Duration(s, row, in c, ticks); // D30: a voyage lasts by its route
            if (row == null || row.Ticks != 0 || row.Effects.Count == 0 || (row.Effects[0].Kind != EffectKind.RecipeWork && row.Effects[0].Kind != EffectKind.Plant)) return ticks;
            var r = SelectedRecipe(s, row, in c);
            return r != null && r.LabourTicks > 0 ? r.LabourTicks : ticks;
        }

        /// <summary>P2-4: the recipe a RecipeWork row (first effect) on a building selects for this control now, or null (the tool target filter reads it).
        /// P2-3: a Plant row selects its crop (<see cref="Crops.RecipeOf"/>).</summary>
        public static RecipeDef SelectedRecipe(GodState s, InteractionDef row, in PrimitiveControl c)
        {
            if (row == null || row.Effects.Count == 0) return null;
            var k = row.Effects[0].Kind;
            if (k != EffectKind.RecipeWork && k != EffectKind.Plant) return null;
            if (c.Target.Kind != TargetKind.Building) return null;
            var b = Buildings.ById(s.Unification, c.Target.Id);
            if (b == null) return null;
            return k == EffectKind.Plant ? Crops.RecipeOf(s, b, row.Effects[0].A, c.Design) : RecipeOf(s, b, row.Effects[0].A, c.Design);
        }

        // ---------------- workers in progress (Busy) ----------------

        /// <summary>True when another person is working a recipe at the building now.</summary>
        public static bool BusyFor(GodState s, int building, int actor)
        {
            var u = s.Unification;
            foreach (var w in u.WorkRuns)
                if (w.Building == building && w.Npc != actor && Working(u, w)) return true;
            return false;
        }

        private static bool Working(UnifiedState u, WorkRun w)
        {
            var p = u.PersonOf(w.Npc);
            return p != null && p.ActionKind == Prim.Use && p.ActionTicksLeft > 0 && p.ActionTarget.Kind == TargetKind.Building && p.ActionTarget.Id == w.Building;
        }

        public static void Began(UnifiedState u, int building, int npc)
        {
            int at = 0;
            while (at < u.WorkRuns.Count && (u.WorkRuns[at].Building < building || u.WorkRuns[at].Building == building && u.WorkRuns[at].Npc < npc)) at++;
            if (at < u.WorkRuns.Count && u.WorkRuns[at].Building == building && u.WorkRuns[at].Npc == npc) return;
            u.WorkRuns.Insert(at, new WorkRun { Building = building, Npc = npc });
        }

        public static void Ended(UnifiedState u, int building, int npc)
        {
            for (int i = 0; i < u.WorkRuns.Count; i++) if (u.WorkRuns[i].Building == building && u.WorkRuns[i].Npc == npc) { u.WorkRuns.RemoveAt(i); return; }
        }

        /// <summary>Drops runs whose worker stopped (interrupted, dead): O(runs).</summary>
        public static void Prune(UnifiedState u)
        {
            for (int i = u.WorkRuns.Count - 1; i >= 0; i--) if (!Working(u, u.WorkRuns[i])) u.WorkRuns.RemoveAt(i);
        }

        // ---------------- hearths ----------------

        public static HearthState HearthOf(UnifiedState u, int building)
        {
            var l = u.Hearths; int lo = 0, hi = l.Count - 1;
            while (lo <= hi) { int m = (lo + hi) >> 1; int v = l[m].Building; if (v == building) return l[m]; if (v < building) lo = m + 1; else hi = m - 1; }
            return null;
        }

        /// <summary>A hearth's burning state from its design's Fuel row (A ticks per wood, B radius, C relief per period), else the tuning defaults.</summary>
        internal static void AddHearth(GodState s, Building b, BuildingDef def)
        {
            var t = s.Tuning.Unification.UN3;
            var h = new HearthState { Building = b.Id, TicksPerWood = t.FuelTicksPerWood, Radius = t.WarmthRadius, Relief = t.WarmthRelief };
            foreach (var r in def.Interactions)
                foreach (var e in r.Effects)
                    if (e.Kind == EffectKind.Fuel) { if (e.A > 0) h.TicksPerWood = e.A; if (e.B > 0) h.Radius = e.B; if (e.C > 0) h.Relief = e.C; }
            var u = s.Unification;
            int at = u.Hearths.Count;
            while (at > 0 && u.Hearths[at - 1].Building > b.Id) at--;
            u.Hearths.Insert(at, h);
        }

        /// <summary>The interaction tick over the lit hearths only: burn one tick; every <c>WarmthPeriodTicks</c> warm the persons in radius (spatial index).</summary>
        public static void TickHearths(GodState s, EventBuffer ev)
        {
            var u = s.Unification;
            int period = System.Math.Max(1, s.Tuning.Unification.UN3.WarmthPeriodTicks);
            foreach (var h in u.Hearths)
            {
                if (!h.Lit) continue;
                h.FuelTicks--;
                if (s.Tick % period != 0) continue;
                var b = Buildings.ById(u, h.Building);
                if (b == null || !Buildings.Operational(s, b)) continue;
                var hits = u.Scratch;
                int n = u.Index.Nearest(s, b.Node, h.Radius, SpatialKind.Npc, hits);
                for (int i = 0; i < n; i++)
                {
                    var npc = s.Population.Find(hits[i].Id);
                    if (npc == null || !npc.Alive) continue;
                    if (Needs.Apply(s, npc, NeedChannel.Warmth, -h.Relief))
                        ev?.Add(new NeedRelieved { Actor = npc.Id, Channel = NeedChannel.Warmth, Amount = h.Relief, Source = b.Id, Origin = ControlOrigin.Policy });
                }
            }
        }
    }
}
