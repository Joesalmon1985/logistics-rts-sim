using System.Collections.Generic;
using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// P2-3 (owner: wheat grows over days; design docs/unification/catalogue/P2_TIERS_DESIGN.md 5.1): crops at a
    /// <see cref="Capabilities.Field"/> building. A recipe with <see cref="RecipeDef.GrowTicks"/> &gt; 0 is a crop: <c>Plant</c> spends its
    /// inputs from the field's input bin (the recipe's labour) and puts a <see cref="CropRec"/> on a free plot (the level's
    /// <see cref="BuildingLevelDef.Plots"/>); it ripens after GrowTicks of elapsed time with nobody working (no per-tick work);
    /// <c>Tend</c> adds one tend a day to a growing crop; <c>Harvest</c> takes the ripe crop with the lowest ripeness tick and produces
    /// its outputs into the output bin. An output that is also an input (the seed handed back) comes out in full; every other output
    /// is scaled by the tends: <c>count x (1 + min(tends, need)) / (1 + need)</c>, at least 1 (integer yield never creates seed). A ripe
    /// crop left past <c>P23.CropRotTicks</c> rots (removed, <see cref="CropRotted"/>). Pure functions of the state and the frozen book.
    /// </summary>
    public static class Crops
    {
        /// <summary>The index of the first crop of <paramref name="building"/> in the (Building, Plot)-sorted list (or where it would be).</summary>
        private static int First(UnifiedState u, int building)
        {
            var l = u.Crops; int lo = 0, hi = l.Count;
            while (lo < hi) { int m = (lo + hi) >> 1; if (l[m].Building < building) lo = m + 1; else hi = m; }
            return lo;
        }

        /// <summary>The crops growing (or ripe) at a building now.</summary>
        public static int CountAt(UnifiedState u, int building)
        {
            int n = 0;
            for (int i = First(u, building); i < u.Crops.Count && u.Crops[i].Building == building; i++) n++;
            return n;
        }

        /// <summary>The plots the building's level offers (0: not a field).</summary>
        public static int PlotsOf(GodState s, Building b) => Buildings.Has(s, b, Capabilities.Field) ? Buildings.LevelOf(s, b)?.Plots ?? 0 : 0;

        /// <summary>The lowest free plot of a field, or -1 when every plot carries a crop.</summary>
        public static int FreePlot(GodState s, Building b)
        {
            var u = s.Unification;
            int plots = PlotsOf(s, b), i = First(u, b.Id);
            for (int p = 0; p < plots; p++)
            {
                if (i < u.Crops.Count && u.Crops[i].Building == b.Id && u.Crops[i].Plot == p) { i++; continue; }
                return p;
            }
            return -1;
        }

        /// <summary>
        /// The crop a Plant use selects: by the row's A or the control's design (as <see cref="Workstations.RecipeOf"/>; it must be a crop),
        /// else the first crop recipe of the field (catalogue order, level allowing) whose inputs lie in the input bin, else the first
        /// crop recipe (so a refusal says <c>NotEnough</c>). Null when the field grows no such crop.
        /// </summary>
        public static RecipeDef RecipeOf(GodState s, Building b, short effectA, ushort design)
        {
            if (effectA != 0 || design != 0)
            {
                var r = Workstations.RecipeOf(s, b, effectA, design);
                return r != null && r.Crop ? r : null;
            }
            var def = Buildings.DefOf(s, b);
            if (def == null) return null;
            RecipeDef first = null;
            foreach (var r in def.Recipes)
            {
                if (!r.Crop || r.MinLevel > b.Level) continue;
                if (first == null) first = r;
                if (HasInputs(s, b, r)) return r;
            }
            return first;
        }

        public static bool HasInputs(GodState s, Building b, RecipeDef r)
        {
            int bin = Workstations.InputBin(b);
            foreach (var q in r.Inputs) if (Workstations.CountIn(s, bin, q.Ware) < q.Count) return false;
            return true;
        }

        /// <summary>The recipe of a planted crop (its field's design), or null.</summary>
        public static RecipeDef RecipeById(GodState s, Building b, ushort id)
        {
            var def = Buildings.DefOf(s, b);
            if (def == null) return null;
            foreach (var r in def.Recipes) if (r.Id == id) return r;
            return null;
        }

        /// <summary>
        /// The units an output yields after <paramref name="tends"/> tends of the <paramref name="need"/> a full yield takes: in full when
        /// the ware is also an input (the seed handed back, never scaled up) or no tending is asked; else count x (1 + min(tends, need)) /
        /// (1 + need), at least 1. Then the D18 portions of a processed food (<see cref="Workstations.OutCount"/>).
        /// </summary>
        public static int Yield(GodState s, RecipeDef r, WareQty q, int tends, int need)
        {
            int n = q.Count;
            bool seed = false;
            foreach (var i in r.Inputs) if (i.Ware == q.Ware) { seed = true; break; }
            if (!seed && need > 0)
            {
                int t = tends < need ? tends : need;
                n = q.Count * (1 + t) / (1 + need);
                if (n < 1) n = 1;
            }
            return Workstations.OutCount(s, new WareQty(q.Ware, (short)n));
        }

        /// <summary>The units a crop yields in full (the rot record).</summary>
        public static int FullYield(GodState s, RecipeDef r)
        {
            int n = 0;
            if (r != null) foreach (var q in r.Outputs) n += Workstations.OutCount(s, q);
            return n;
        }

        /// <summary>Inserts a crop at its (Building, Plot) place.</summary>
        public static void Add(UnifiedState u, CropRec c)
        {
            int at = First(u, c.Building);
            while (at < u.Crops.Count && u.Crops[at].Building == c.Building && u.Crops[at].Plot < c.Plot) at++;
            u.Crops.Insert(at, c);
        }

        /// <summary>The ripe crop of a building to harvest first (lowest ripeness tick, then lowest plot), or null; <paramref name="growing"/> says whether any unripe crop is there.</summary>
        public static CropRec RipeAt(GodState s, int building, out bool growing)
        {
            var u = s.Unification; growing = false;
            CropRec best = null;
            for (int i = First(u, building); i < u.Crops.Count && u.Crops[i].Building == building; i++)
            {
                var c = u.Crops[i];
                if (s.Tick < c.Ripe) { growing = true; continue; }
                if (best == null || c.Ripe < best.Ripe) best = c;
            }
            return best;
        }

        /// <summary>The crop a tend goes to: unripe, fewer than <paramref name="need"/> tends, last tended a day or more ago; the fewest tends, then the lowest plot. Null for none.</summary>
        public static CropRec ToTend(GodState s, int building, int need)
        {
            var u = s.Unification;
            int day = SimCalendar.Of(s).TicksPerDay;
            CropRec best = null;
            for (int i = First(u, building); i < u.Crops.Count && u.Crops[i].Building == building; i++)
            {
                var c = u.Crops[i];
                if (s.Tick >= c.Ripe || c.Tends >= need || s.Tick - c.LastTend < day) continue;
                if (best == null || c.Tends < best.Tends) best = c;
            }
            return best;
        }

        /// <summary>The interaction tick (only while a crop exists): a ripe crop left past <c>P23.CropRotTicks</c> rots. Ascending (Building, Plot).</summary>
        public static void Tick(GodState s, EventBuffer ev)
        {
            var u = s.Unification;
            int rot = s.Tuning.Unification.P23.CropRotTicks;
            if (rot <= 0) return;
            for (int i = 0; i < u.Crops.Count;)
            {
                var c = u.Crops[i];
                if (s.Tick > c.Ripe + rot) { u.Crops.RemoveAt(i); Rotted(s, ev, c); }
                else i++;
            }
        }

        /// <summary>A removed field's crops are lost.</summary>
        public static void Lose(GodState s, EventBuffer ev, int building)
        {
            var u = s.Unification;
            int i = First(u, building);
            while (i < u.Crops.Count && u.Crops[i].Building == building) { var c = u.Crops[i]; u.Crops.RemoveAt(i); Rotted(s, ev, c); }
        }

        private static void Rotted(GodState s, EventBuffer ev, CropRec c)
        {
            if (ev == null) return;
            var b = Buildings.ById(s.Unification, c.Building);
            ev.Add(new CropRotted { Building = c.Building, Plot = c.Plot, Recipe = c.Recipe, Units = b != null ? FullYield(s, RecipeById(s, b, c.Recipe)) : 0 });
        }

        /// <summary>Crop-1: crops sorted by (Building, Plot) without repeats, each on a plot its operational-or-not Field building's level offers, of a crop recipe of that building.</summary>
        public static void Check(GodState s, List<string> bad)
        {
            var u = s.Unification;
            for (int i = 0; i < u.Crops.Count; i++)
            {
                var c = u.Crops[i];
                if (i > 0 && (u.Crops[i - 1].Building > c.Building || u.Crops[i - 1].Building == c.Building && u.Crops[i - 1].Plot >= c.Plot)) bad.Add("Crop-1: crops out of (building, plot) order at " + i);
                var b = Buildings.ById(u, c.Building);
                if (b == null) { bad.Add("Crop-1: crop at unknown building " + c.Building); continue; }
                if (c.Plot >= PlotsOf(s, b)) bad.Add("Crop-1: crop on plot " + c.Plot + " of building " + b.Id + " which has " + PlotsOf(s, b));
                var r = RecipeById(s, b, c.Recipe);
                if (r == null || !r.Crop) bad.Add("Crop-1: crop of recipe " + c.Recipe + " is no crop of building " + b.Id);
                if (c.Ripe < c.Planted) bad.Add("Crop-1: crop ripe before it was planted at building " + b.Id);
            }
        }

        /// <summary>The field a crop use targets: a Field building (<c>Invalid</c>, <c>NoInteraction</c>, <c>Blocked</c>).</summary>
        internal static MotorStatus FieldOf(GodState s, in EffectCall c, out Building b)
        {
            b = null;
            if (PhysFx.Actor(s, in c) == null) return MotorStatus.Dead;
            if (c.Target.Kind != TargetKind.Building) return MotorStatus.Invalid;
            b = Buildings.ById(s.Unification, c.Target.Id);
            if (b == null) return MotorStatus.Invalid;
            if (!Buildings.Has(s, b, Capabilities.Field)) return MotorStatus.NoInteraction;
            if (!Buildings.Operational(s, b)) return MotorStatus.Blocked;
            return MotorStatus.Accepted;
        }
    }

    /// <summary>
    /// Plant (23): A the crop recipe id (0 = by the control's design, else the first crop whose inputs lie on the bench). <c>NoInteraction</c>
    /// (no such crop here, or its level is not reached), <c>Blocked</c>, <c>NotEnough</c> (inputs), <c>Full</c> (no free plot). At
    /// completion the inputs are spent (<c>ProcessInput</c>) and the crop is put on the lowest free plot, ripe GrowTicks later.
    /// </summary>
    public sealed class PlantHandler : IEffectHandler
    {
        private static MotorStatus Check(GodState s, in EffectCall c, out Building b, out RecipeDef r, out int plot)
        {
            r = null; plot = -1;
            var st = Crops.FieldOf(s, in c, out b);
            if (st != MotorStatus.Accepted) return st;
            r = Crops.RecipeOf(s, b, c.Effect.A, c.Control.Design);
            if (r == null || r.MinLevel > b.Level) return MotorStatus.NoInteraction;
            if (!Crops.HasInputs(s, b, r)) return MotorStatus.NotEnough;
            plot = Crops.FreePlot(s, b);
            return plot < 0 ? MotorStatus.Full : MotorStatus.Accepted;
        }

        public MotorStatus Validate(GodState s, in EffectCall c) => Check(s, in c, out _, out _, out _);

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Check(s, in c, out var b, out var r, out int plot);
            if (st != MotorStatus.Accepted) return st;
            Workstations.ConsumeInputs(s, ev, b, r, c.Actor);
            var crop = new CropRec { Building = b.Id, Plot = (byte)plot, Recipe = r.Id, Planted = s.Tick, Ripe = s.Tick + r.GrowTicks, LastTend = s.Tick };
            Crops.Add(s.Unification, crop);
            ev?.Add(new CropPlanted { Building = b.Id, Actor = c.Actor, Plot = crop.Plot, Recipe = r.Id, Ripe = crop.Ripe, Origin = c.Origin });
            UnifiedLife.RecipeDone(s, ev, c.Actor, r); // S3 (D9.11): watchers nearby may learn the crop
            return MotorStatus.Accepted;
        }
    }

    /// <summary>
    /// Tend (24): A the tends a full yield takes. One tend goes to the growing crop of the field with the fewest tends (then the lowest plot)
    /// that has fewer than A and was last tended (or planted) a day or more ago; none: <c>NoInteraction</c>.
    /// </summary>
    public sealed class TendHandler : IEffectHandler
    {
        public MotorStatus Validate(GodState s, in EffectCall c)
        {
            var st = Crops.FieldOf(s, in c, out var b);
            if (st != MotorStatus.Accepted) return st;
            return Crops.ToTend(s, b.Id, c.Effect.A) != null ? MotorStatus.Accepted : MotorStatus.NoInteraction;
        }

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Crops.FieldOf(s, in c, out var b);
            if (st != MotorStatus.Accepted) return st;
            var crop = Crops.ToTend(s, b.Id, c.Effect.A);
            if (crop == null) return MotorStatus.NoInteraction;
            crop.Tends++;
            crop.LastTend = s.Tick;
            return MotorStatus.Accepted;
        }
    }

    /// <summary>
    /// Harvest (25): A the tends a full yield takes (0 = always full). The ripe crop with the lowest ripeness tick is taken: its outputs go to
    /// the output bin (<c>Crafted</c>, origin the field), scaled by its tends (<see cref="Crops.Yield"/>), and the plot is free again.
    /// <c>NotEnough</c> while every crop still grows, <c>NoInteraction</c> with no crop, <c>Full</c> without room for the yield.
    /// </summary>
    public sealed class HarvestHandler : IEffectHandler
    {
        private static MotorStatus Check(GodState s, in EffectCall c, out Building b, out CropRec crop, out RecipeDef r)
        {
            crop = null; r = null;
            var st = Crops.FieldOf(s, in c, out b);
            if (st != MotorStatus.Accepted) return st;
            crop = Crops.RipeAt(s, b.Id, out bool growing);
            if (crop == null) return growing ? MotorStatus.NotEnough : MotorStatus.NoInteraction;
            r = Crops.RecipeById(s, b, crop.Recipe);
            if (r == null) return MotorStatus.Invalid;
            int outs = 0;
            foreach (var q in r.Outputs) outs += Crops.Yield(s, r, q, crop.Tends, c.Effect.A);
            return Workstations.OutputRoom(s, b, r) < outs ? MotorStatus.Full : MotorStatus.Accepted;
        }

        public MotorStatus Validate(GodState s, in EffectCall c) => Check(s, in c, out _, out _, out _);

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Check(s, in c, out var b, out var crop, out var r);
            if (st != MotorStatus.Accepted) return st;
            s.Unification.Crops.Remove(crop);
            int outs = 0;
            foreach (var q in r.Outputs) outs += Workstations.Produce(s, ev, b, q.Ware, Crops.Yield(s, r, q, crop.Tends, c.Effect.A), c.Actor);
            ev?.Add(new CropHarvested { Building = b.Id, Actor = c.Actor, Plot = crop.Plot, Recipe = r.Id, Tends = crop.Tends, Outputs = outs, Origin = c.Origin });
            return MotorStatus.Accepted;
        }
    }
}
