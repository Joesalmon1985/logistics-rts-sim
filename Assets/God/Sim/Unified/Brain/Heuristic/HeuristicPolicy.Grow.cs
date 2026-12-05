using System.Collections.Generic;

namespace God.Sim.Unified
{
    /// <summary>
    /// D28 WP4 slices 1-3 (design <c>docs/unification/experiments/D28_PHASE3_DESIGN.md</c> sections 1-2). Generic over the catalogue's crop
    /// recipes (DesignMeans.Crop of a Field design) and the person's own memory and crop beliefs; no physical rule changes.
    /// <list type="bullet">
    /// <item><b>CropDemand</b> (slice 1): a crop is worth planting when Hunger stands (R132) or when an output of it is an input of a recipe the
    /// person knows, at a station it can reach, whose output is a food or valued now, and it knows of less of that output than one run needs.</item>
    /// <item><b>GrowFrame</b> (slice 1): planting is a goal-stack frame (<see cref="HFrameKind.Grow"/>): each crop input is laid out on the
    /// field's bench one at a time (fetched as any input, by an Obtain frame), then the crop is planted. Replaces R132 arg 1 and R133 arg 4.</item>
    /// <item><b>CropChains</b> (slice 2): a crop output is a ware it can come by (a field it knows grows it and it knows the crop's inputs);
    /// obtaining one harvests its own ripe crop, gives the intention up while its crop grows, or grows one; a crop output costs its growing.</item>
    /// <item><b>FoodAhead</b> (slice 3): a food that keeps is worth making while the kept food it knows of is below one day of its own eating.</item>
    /// </list>
    /// </summary>
    public sealed partial class HeuristicPolicy
    {
        /// <summary>D28 counters (not state): Grow frames begun, crop obtains that harvested, waited, grew.</summary>
        public long GrowFrames, CropObtainHarvest, CropObtainTend, CropObtainWait, CropObtainGrow; // (none is incremented inside a memoised function)

        // ---------------------------------------------------------------- slice 1: crop demand

        /// <summary>Catalogue-derived (not state): crop output ware -> the recipe-work producers (recipe, station design) that take it.</summary>
        private Dictionary<int, List<WareMeans>> _cropUsers;

        private List<WareMeans> CropUsers(Ware w)
        {
            if (_cropUsers == null)
            {
                _cropUsers = new Dictionary<int, List<WareMeans>>();
                foreach (var d in Means.Designs)
                {
                    if (d.Crop == null) continue;
                    foreach (var o in d.Crop.Outputs)
                    {
                        if (_cropUsers.ContainsKey((int)o.Ware)) continue;
                        var l = new List<WareMeans>();
                        foreach (var mw in Means.Made)
                            foreach (var pr in Means.Producers(mw))
                                if (pr.Effect == EffectKind.RecipeWork && Takes(pr.Recipe, o.Ware) && !l.Contains(pr)) l.Add(pr);
                        _cropUsers[(int)o.Ware] = l;
                    }
                }
            }
            return _cropUsers.TryGetValue((int)w, out var r) ? r : null;
        }

        private static bool IsCropInput(RecipeDef crop, Ware w) { foreach (var q in crop.Inputs) if (q.Ware == w) return true; return false; }

        /// <summary>Slice 1: an output of the crop (not one of its inputs, as the seed) is an input of a recipe it knows at a station it can
        /// reach, whose output is a food or valued now, and it knows of fewer units than one run of that recipe takes.</summary>
        private bool CropWanted(RecipeDef crop)
        {
            if (crop == null) return false;
            foreach (var o in crop.Outputs)
            {
                if (IsCropInput(crop, o.Ware)) continue;
                var users = CropUsers(o.Ware);
                if (users == null) continue;
                int stock = -1;
                foreach (var pr in users)
                {
                    if (!KnowsRecipe(pr.Recipe)) continue;
                    var outW = pr.Recipe.Outputs.Count > 0 ? pr.Recipe.Outputs[0].Ware : Ware.None;
                    if (outW == Ware.None || !(Means.Foods.Contains(outW) || Valued(outW))) continue;
                    if (!StationReachable(pr.Cat)) continue;
                    int need = 0;
                    foreach (var q in pr.Recipe.Inputs) if (q.Ware == o.Ware) need += q.Count;
                    if (stock < 0) stock = KnownStock(o.Ware);
                    if (stock < need) return true;
                }
            }
            return false;
        }

        /// <summary>Slice 1: planting at this field is worth it now (Hunger stands, or with <see cref="CropDemand"/> a recipe wants its output).</summary>
        private bool CropTrigger(bool hungerStanding, DesignMeans d) => hungerStanding || CropDemand && CropWanted(d.Crop) || Reference && CropPays(d);

        /// <summary>D30 (reference policy): the share (permille) of a crop's food a person counts on, for the growing time and the risk
        /// that it fails: 1000 less half its risk aversion.</summary>
        private int CropOdds => 1000 - _m.P.RiskAversion / 2;

        /// <summary>
        /// D30 (reference policy): planting at this field pays, on the person's own knowledge: the food its crop becomes (eaten as it is,
        /// or through recipes it knows at stations it can reach, at most two steps: wheat to flour to bread) per tick of all the work
        /// (planting, tending once, harvesting, the walk there and back, the recipe labour), counted at <see cref="CropOdds"/>, is more
        /// than foraging gives per tick of work at the best forage place it remembers (its ticks and the walk). Not a switch: planting
        /// competes with foraging on the same terms whether or not a need presses.
        /// </summary>
        private bool CropPays(DesignMeans d)
        {
            var crop = d.Crop;
            if (crop == null || d.PlantRow == null) return false;
            long cropNut = 0, cropLab = (d.PlantRow?.Ticks ?? 0) + (d.HarvestRow?.Ticks ?? 0) + (d.TendRow?.Ticks ?? 0) + crop.LabourTicks;
            // judged at the field (forage walked to and back from it): measured from where it happens to stand, the comparison
            // flipped as it walked (at the seed plot, beside a forage place, the crop no longer paid and the walk was abandoned)
            int k = Known(TargetKind.Building, d.Design);
            if (k < 0) return false;
            int from = _m.Memory[k].Node;
            foreach (var o in crop.Outputs)
            {
                int n = o.Count;
                foreach (var q in crop.Inputs) if (q.Ware == o.Ware) n -= q.Count; // the seed kept back
                if (n <= 0) continue;
                FoodOf(o.Ware, 0, out long nut, out long lab);
                if (nut <= 0) continue;
                cropNut += nut * n; cropLab += lab * n;
            }
            if (cropNut <= 0 || cropLab <= 0) return false;
            long forNut = 0, forLab = 1;
            foreach (var w in Means.ForageFoods)
            {
                var o = InteractionBook.Default.OfWare(w);
                if (o == null || o.Nutrition <= 0) continue;
                foreach (var pr in Means.Producers(w))
                {
                    if (pr.Effect != EffectKind.Forage || pr.Row == null) continue;
                    int fk = Known(pr.Kind, pr.Cat);
                    if (fk < 0) continue;
                    long nut = (long)o.Nutrition * pr.Units, lab = pr.Row.Ticks + 2L * _g.Distance(from, _m.Memory[fk].Node) * 7;
                    if (lab <= 0) lab = 1;
                    if (nut * forLab > forNut * lab) { forNut = nut; forLab = lab; }
                }
            }
            // crop nutrition per tick at its odds against forage nutrition per tick (cross-multiplied, integers)
            return cropNut * CropOdds / 1000 * forLab > forNut * cropLab;
        }

        /// <summary>D30: the nutrition one unit of the ware gives as food the person can make of it (eaten as it is, or the best of the
        /// recipes it knows at a reachable station, at most <c>2 - depth</c> steps on), and the recipe labour per unit on the way.</summary>
        private void FoodOf(Ware w, int depth, out long nut, out long lab)
        {
            nut = 0; lab = 0;
            var ob = InteractionBook.Default.OfWare(w);
            if (ob != null && ob.Nutrition > 0) nut = ob.Nutrition;
            if (depth >= 2) return;
            var users = Means.UsersOf(w);
            if (users == null) return;
            foreach (var ru in users)
                for (int i = 0; i < ru.Producers.Length; i++)
                {
                    var r = ru.Producers[i].Recipe;
                    if (r == null || !KnowsRecipe(r) || !StationReachable(ru.Producers[i].Cat)) continue;
                    int outN = 0;
                    foreach (var q in r.Outputs) if (q.Ware == ru.Made) outN += Means.OutCount(q);
                    int need = ru.Units[i] > 0 ? ru.Units[i] : 1;
                    if (outN <= 0) continue;
                    FoodOf(ru.Made, depth + 1, out long n2, out long l2);
                    if (n2 <= 0) continue;
                    long per = n2 * outN / need, perLab = (l2 * outN + r.LabourTicks) / need;
                    // the better food per unit of labour (nutrition over its labour, cross-multiplied)
                    if (nut == 0 || per * (lab + 1) > nut * (perLab + 1)) { nut = per; lab = perLab; }
                }
        }

        /// <summary>
        /// D30 (reference): the share (permille) of a further crop's food the person still needs, on its own knowledge. Its own eating
        /// over the time a new crop takes to become food (the crop's growing ticks and a day) less the food it knows is already on the
        /// way: the crop's outputs and what its recipes make of them (flour) carried or seen in stores, and the crops it has standing, as a
        /// share of that eating. 1000: nothing known covers it; 0: what it knows of covers its eating until a new crop would be ready
        /// (finish that first).
        /// </summary>
        private int CropUncovered(DesignMeans d)
        {
            var crop = d.Crop;
            if (crop == null) return 1000;
            long per = 0, supply = 0; // the food of one planting, and the food known to be on the way
            foreach (var o in crop.Outputs)
            {
                int n = o.Count;
                foreach (var q in crop.Inputs) if (q.Ware == o.Ware) n -= q.Count; // the seed kept back
                if (n <= 0) continue;
                FoodOf(o.Ware, 0, out long nut, out _);
                if (nut <= 0) continue;
                per += nut * n;
                supply += nut * KnownStock(o.Ware);
                var users = Means.UsersOf(o.Ware);
                if (users != null)
                    foreach (var ru in users)
                    {
                        if (ru.Made == o.Ware || Means.Foods.Contains(ru.Made)) continue; // made foods count in the eating, not here
                        FoodOf(ru.Made, 1, out long n2, out _);
                        if (n2 > 0) supply += n2 * KnownStock(ru.Made);
                    }
            }
            if (per <= 0)
            {
                // no food it can make of the crop: a further one is worth growing only where its output has a route: a purpose it knows,
                // or a store it took made food from (what goes in comes back as food); grain with neither covers nothing (D30, settlement "one")
                foreach (var o in crop.Outputs)
                    if (YieldsNotInput(crop, o.Ware) && (Valued(o.Ware) || PutAwayStore(o.Ware) >= 0)) return 1000;
                return 0;
            }
            int standing = 0;
            foreach (var kv in _m.Crop) if ((kv.Key & 3) == 2 && kv.Value > _p.Tick) standing++; // its own crops not yet ripe
            supply += per * standing;
            long horizon = crop.GrowTicks + DayTicks;
            long eat = (long)_m.Rate[(int)NeedChannel.Hunger] * horizon / 1000;
            long left = eat - supply;
            if (Trace != null && _p.Tick % 300 == 0) Trace(_p.Actor, "t" + _p.Tick + " COVER per " + per + " supply " + supply + " standing " + standing + " eat " + eat); // diagnostics only
            if (eat <= 0) return 1000; // no eating rate felt yet: nothing to weigh the known supply against
            if (left <= 0) return 0;
            return (int)(left * 1000 / eat); // the share of its eating still uncovered (one planting more than covers it)
        }

        /// <summary>D30: the earliest tick a crop it planted ripens whose output goes into the made ware within two recipe steps (wheat
        /// into bread, or through flour), by its own belief (<see cref="HeuristicMind.Crop"/>); -1 none growing.</summary>
        private long OwnCropRipeFor(Ware made)
        {
            long best = -1;
            var mem = _m.Memory;
            for (int i = 0; i < mem.Count; i++)
            {
                var x = mem[i];
                if (x.Kind != TargetKind.Building) continue;
                var d = Means.Design((ushort)x.Class);
                if (d == null || d.Crop == null) continue;
                long r = CropAt(x.Id, 2);
                if (r <= _p.Tick || best >= 0 && r >= best) continue;
                bool feeds = false;
                foreach (var o in d.Crop.Outputs) if (YieldsNotInput(d.Crop, o.Ware) && GoesInto(o.Ware, made, 2)) { feeds = true; break; }
                if (feeds) best = r;
            }
            return best;
        }

        /// <summary>D30: the ware is an input of a known recipe of <paramref name="made"/>, or of one of its inputs (to <paramref name="depth"/> steps).</summary>
        private bool GoesInto(Ware w, Ware made, int depth)
        {
            if (depth <= 0) return false;
            foreach (var pr in Means.Producers(made))
            {
                if (pr.Effect != EffectKind.RecipeWork || pr.Recipe == null || !KnowsRecipe(pr.Recipe)) continue;
                foreach (var q in pr.Recipe.Inputs)
                    if (q.Ware == w || q.Ware != made && GoesInto(w, q.Ware, depth - 1)) return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- slice 1: the Grow frame

        /// <summary>The root Grow frame of a Crop:5 intention: the nearest remembered field worth planting whose crop inputs it knows.</summary>
        private bool GrowRoot(out HFrame f)
        {
            f = default;
            long tick = _p.Tick;
            bool hs = HungerStanding(Need(NeedChannel.Hunger));
            int k = CropField((i, d) => CropAt(_m.Memory[i].Id, 3) <= tick && CropTrigger(hs, d) && InputsKnown(d.Crop, 1), out var dm);
            if (k < 0) return false;
            f = NewGrow(k, dm, tick);
            return true;
        }

        private HFrame NewGrow(int mem, DesignMeans d, long tick)
        {
            GrowFrames++;
            return new HFrame { Kind = HFrameKind.Grow, Building = _m.Memory[mem].Id, Design = d.Design, Recipe = d.Crop, Ware = d.Crop.Outputs.Count > 0 ? d.Crop.Outputs[0].Ware : Ware.None, Since = tick };
        }

        /// <summary>Slice 1: lay out each crop input (surplus set down first, a missing one obtained), then plant; done once planted.</summary>
        private Ex ExpandGrow(ref HFrame f, int index, out HPlanStep step)
        {
            step = default;
            if (f.Worked) return Ex.Done;
            if (f.Clear || f.Recipe == null) return Ex.Failed;
            long tick = _p.Tick;
            int sm = f.Building != 0 ? _m.FindMem(TargetKind.Building, f.Building) : -1;
            if (sm >= 0 && _m.Memory[sm].AvoidUntil > tick) sm = -1;
            if (sm < 0)
            {
                // the field was left (its bench full of others' work): another remembered field growing the same crop
                f.ResetFed();
                var r0 = f.Recipe;
                sm = CropField((i, d) => d.Crop == r0 && CropAt(_m.Memory[i].Id, 3) <= tick, out var nd);
                if (sm < 0) return Ex.Failed;
                f.Building = _m.Memory[sm].Id; f.Design = nd.Design;
            }
            var dm = Means.Design(f.Design);
            if (dm == null || dm.PlantRow == null || dm.WorkInputRow == null) return Ex.Failed;
            int dist = _g.Distance(_p.Node, _m.Memory[sm].Node);
            var r = f.Recipe;
            for (int i = 0; i < r.Inputs.Count && i < 4; i++)
            {
                var q = r.Inputs[i];
                int need = q.Count - f.Fed(i);
                if (need <= 0) continue;
                int have = Carried(q.Ware);
                if (have > need)
                {
                    step = new HPlanStep { Kind = HStep.Drop, Source = q.Ware, Count = have - need, Cost = 2, Why = "set down surplus " + q.Ware };
                    return Ex.Step;
                }
                if (have > 0)
                {
                    step = UseOf(sm, dm.WorkInputRow, q.Ware, dist * 7 + dm.WorkInputRow.Ticks, index, "lay out " + q.Ware + " to plant");
                    return Ex.Step;
                }
                if (f.Steps > MaxGrowSteps) return Ex.Failed;
                return Push(new HFrame { Kind = HFrameKind.Obtain, Ware = q.Ware, Count = need });
            }
            step = ToolUse(sm, dm.PlantRow, dm.Design, r.Id, dist * 7, r.LabourTicks, index, "plant " + CatId.Code(dm.Design));
            return Ex.Step;
        }

        /// <summary>Decisions within which a Grow frame must have its inputs (a bound like an obtain search).</summary>
        public int MaxGrowSteps = 120;

        /// <summary>A Crop:5 intention failed: the field it was growing at is not tried for half a day (as a refused plant).</summary>
        private void GrowFailed()
        {
            var m = _m;
            if (m.Stack.Count == 0) return;
            int b = m.Stack[0].Building;
            if (b != 0) { long until = _p.Tick + DayTicksI / 2; if (!m.Crop.TryGetValue(b * 4 + 3, out long was) || was < until) m.Crop[b * 4 + 3] = until; } // a longer belief (PlotOccupied) stands
        }

        /// <summary>The Crop:5 intention is planned by the goal stack (frame <see cref="HFrameKind.Grow"/>).</summary>
        private bool Growing => _m.StackGoal == HGoal.Crop && _m.StackArg == 5 && _m.Stack.Count > 0;

        /// <summary>A Grow frame of its stack plants at this building.</summary>
        private bool GrowAt(int building) { foreach (var f in _m.Stack) if (f.Kind == HFrameKind.Grow && f.Building == building) return true; return false; }

        // ---------------------------------------------------------------- slice 2: crop outputs in chains

        /// <summary>The nearest remembered field whose crop yields <paramref name="w"/> (not as one of its inputs) and passes the test.</summary>
        private int CropFieldFor(Ware w, System.Func<int, DesignMeans, bool> ok, out DesignMeans dm, int range = 0)
            => CropField((i, d) => YieldsNotInput(d.Crop, w) && ok(i, d), out dm, range);

        /// <summary>Slice 2: how far its own crop is walked to when obtaining (FieldReach: as far as a field counts for planning).</summary>
        private int ObtainRange => FieldReach && FieldReachRange > 2 * CropRange ? FieldReachRange : 2 * CropRange;

        private static bool YieldsNotInput(RecipeDef crop, Ware w)
        {
            if (crop == null || IsCropInput(crop, w)) return false;
            foreach (var o in crop.Outputs) if (o.Ware == w) return true;
            return false;
        }

        /// <summary>Slice 2: a field it knows grows the ware, and it knows the crop's inputs (or a crop of its own grows there).</summary>
        private bool CropKnown(Ware w, int depth)
            => CropFieldFor(w, (i, d) => CropAt(_m.Memory[i].Id, 2) >= 0 || InputsKnown(d.Crop, depth + 1), out _, FieldReach ? FieldReachRange : 0) >= 0; // D28 FieldReach: a remembered field farther off

        /// <summary>Slice 2: obtain a crop output: harvest its own crop believed ripe; tend its growing crop when a tend is due; wait (give the intention up for a while) while its
        /// crop grows; else grow one (with <see cref="GrowFrame"/>). False: none of these applies (the ordinary obtain goes on).</summary>
        private bool CropObtain(ref HFrame f, out HPlanStep step, out Ex ex)
        {
            step = default; ex = Ex.Failed;
            var w = f.Ware; long tick = _p.Tick;
            int k = CropFieldFor(w, (i, d) => d.HarvestRow != null && CropAt(_m.Memory[i].Id, 2) >= 0 && CropAt(_m.Memory[i].Id, 2) <= tick, out var hd, ObtainRange);
            if (k >= 0)
            {
                CropObtainHarvest++;
                step = ToolUse(k, hd.HarvestRow, hd.Design, hd.Crop != null ? hd.Crop.Id : (ushort)0, _g.Distance(_p.Node, _m.Memory[k].Node) * 7, hd.HarvestRow.Ticks, 1, "harvest " + CatId.Code(hd.Design) + " for " + w);
                ex = Ex.Step; return true;
            }
            // its crop grows: tend it when a tend is due (the yield follows the tends), else give the intention up for a while
            k = CropFieldFor(w, (i, d) => d.TendRow != null && CropAt(_m.Memory[i].Id, 2) > tick && CropAt(_m.Memory[i].Id, 1) <= tick, out var td, ObtainRange);
            if (k >= 0)
            {
                CropObtainTend++;
                step = UseOf(k, td.TendRow, Ware.None, _g.Distance(_p.Node, _m.Memory[k].Node) * 7 + td.TendRow.Ticks, 1, "tend " + CatId.Code(td.Design) + " for " + w);
                ex = Ex.Step; return true;
            }
            if (CropFieldFor(w, (i, d) => CropAt(_m.Memory[i].Id, 2) > tick, out _, ObtainRange) >= 0) { CropObtainWait++; ex = Ex.Failed; return true; }
            if (!GrowFrame) return false;
            k = CropFieldFor(w, (i, d) => CropAt(_m.Memory[i].Id, 3) <= tick && InputsKnown(d.Crop, 1), out var gd, FieldReach ? FieldReachRange : 0);
            if (k < 0) return false;
            CropObtainGrow++;
            _push = NewGrow(k, gd, tick); ex = Ex.Pushed;
            return true;
        }

        /// <summary>Slice 2: what one unit of a crop output uses up: the crop's labour, plant and harvest, and its other inputs' fetching,
        /// over the units it yields net of its inputs (0: no crop yields it).</summary>
        private int CropCost(Ware x)
        {
            foreach (var d in Means.Designs)
            {
                if (!YieldsNotInput(d.Crop, x)) continue;
                int net = 0;
                foreach (var o in d.Crop.Outputs) if (o.Ware == x) net += o.Count;
                if (net <= 0) continue;
                long c = (d.Crop.LabourTicks + (d.HarvestRow != null ? d.HarvestRow.Ticks : 0)) / (LabourPerValue > 0 ? LabourPerValue : 1);
                foreach (var q in d.Crop.Inputs)
                {
                    int back = 0;
                    foreach (var o in d.Crop.Outputs) if (o.Ware == q.Ware) back += o.Count;
                    if (q.Count > back) c += (long)(q.Count - back) * RawInputCost;
                }
                int v = (int)(c / net);
                return v > 0 ? v : 1;
            }
            return 0;
        }

        // ---------------------------------------------------------------- slice 3: food ahead

        private long _faAt = -1; private int _faActor = -1; private bool _faShort;

        /// <summary>Slice 3: the food is made (not foraged) and keeps, and the kept made food it knows of (carried and seen in stores) gives less than one day of its own
        /// eating at its learned Hunger rate (memoised per decision).</summary>
        private bool FoodShortAhead(Ware w)
        {
            if (!MadeFood(w) || KeepDaysOf(w) >= 0) return false; // a forage food spoils once foraged (its lot's own spoil day)
            if (_faAt != _p.Tick || _faActor != _p.Actor)
            {
                _faAt = _p.Tick; _faActor = _p.Actor;
                long day = (long)_m.Rate[(int)NeedChannel.Hunger] * DayTicksI / 1000, have = 0;
                foreach (var fw in Means.Foods)
                {
                    if (!MadeFood(fw) || KeepDaysOf(fw) >= 0) continue;
                    var o = InteractionBook.Default.OfWare(fw);
                    if (o == null || o.Nutrition <= 0) continue;
                    int n = KnownStock(fw);
                    if (n > 0) have += (long)n * o.Nutrition;
                }
                _faShort = day > 0 && have < day;
            }
            return _faShort;
        }
    }
}
