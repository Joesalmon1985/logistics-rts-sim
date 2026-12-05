namespace God.Sim.Unified
{
    /// <summary>
    /// R132 (D27.5 narrow fix, D25.1 minimal step for P2-3 crops): a person who knows a field building plants a seed it carries there
    /// while Hunger is a standing concern (lays the seed on the field's bench, then plants), tends a crop it planted when it is at the
    /// field, and harvests a crop it planted once it believes it ripe. Crop state is not in the percept: the beliefs are its own
    /// (what it planted and when, what the field refused), kept in <see cref="HeuristicMind.Crop"/>. No other planning changes.
    /// </summary>
    public sealed partial class HeuristicPolicy
    {
        /// <summary>R132: the crop route is on (false: the planner never plants, tends or harvests, as before R132).</summary>
        public bool CropRoute = true;
        /// <summary>R132: Hunger level from which planting is worth it (a standing concern), and the farthest field it walks to.</summary>
        public int CropHunger = 250, CropRange = 12;
        public long CropsPlanted, CropsHarvested, CropsTended;

        private long CropAt(int building, int k) => _m.Crop.TryGetValue(building * 4 + k, out long t) ? t : -1;

        /// <summary>The nearest remembered field (Building memory with a crop recipe) passing the test, within <see cref="CropRange"/>.</summary>
        private int CropField(System.Func<int, DesignMeans, bool> ok, out DesignMeans dm, int range = 0)
        {
            if (range <= 0) range = CropRange;
            int best = -1, bd = int.MaxValue; dm = null;
            var mem = _m.Memory;
            for (int i = 0; i < mem.Count; i++)
            {
                var x = mem[i];
                if (x.Kind != TargetKind.Building || x.AvoidUntil > _p.Tick) continue;
                var d = Means.Design((ushort)x.Class);
                if (d == null || d.Crop == null || d.PlantRow == null || d.WorkInputRow == null) continue;
                int dist = _g.Distance(_p.Node, x.Node);
                if (dist > range || dist >= bd || !ok(i, d)) continue;
                bd = dist; best = i; dm = d;
            }
            return best;
        }

        private bool CarriesCropInputs(RecipeDef r) { foreach (var q in r.Inputs) if (Carried(q.Ware) < q.Count) return false; return true; }

        /// <summary>R132: Hunger is a standing concern: it presses (<see cref="CropHunger"/>) or the food it carries is below what it
        /// wants to hold (the same want as <see cref="GoodValue"/>'s food).</summary>
        private bool HungerStanding(int hunger)
        {
            if (hunger >= CropHunger) return true;
            int food = 0;
            foreach (var f in Means.Foods) food += Carried(f);
            return food < 1 + _m.P.RiskAversion / 400;
        }

        private void AddCrops(int opportunity)
        {
            if (!CropRoute || ForageOnlyFood || Means.Designs.Count == 0) return; // D28 arm F: no crops
            long tick = _p.Tick;
            int hunger = Need(NeedChannel.Hunger);
            // on the Make scale (a food worth making): the crop's worth follows Hunger (capped), the work begun keeps a bonus
            int pat = 500 + _m.P.Patience, v = FoodBase + (hunger < 500 ? hunger : 500);
            int go = (v + 300) * MakePermille / 1000 * pat / 1000;
            // harvest a crop it planted that it believes ripe (the most pressing: the crop rots)
            int h = CropField((i, d) => d.HarvestRow != null && CropAt(_m.Memory[i].Id, 2) >= 0 && CropAt(_m.Memory[i].Id, 2) <= tick, out _, 2 * CropRange); // its own crop: worth a longer walk
            if (h >= 0) _cands.Add(new Cand { Goal = HGoal.Crop, Arg = 2, Score = go - opportunity / 2 });
            // D30 (reference): a further crop (seed fetched, laid out, a Grow frame, tending) is worth only the food its eating still
            // needs beyond what it knows is on the way (harvested, unprocessed, standing): finishing that comes first
            int goNew = go;
            if (Reference && CropField((i, d) => true, out var near, int.MaxValue / 2) >= 0) // any field it knows (tending walks 2 x CropRange)
                goNew = go * CropUncovered(near) / 1000;
            bool further = goNew > 0;
            // plant: a seed laid out goes in at once; else a carried seed is laid out while Hunger is a standing concern
            int p = CropField((i, d) => CropAt(_m.Memory[i].Id, 0) >= 0, out _);
            bool hs = HungerStanding(hunger);
            if (p >= 0) _cands.Add(new Cand { Goal = HGoal.Crop, Arg = 0, Score = go - opportunity / 2 });
            // D28 slice 1: a Grow frame lays out every crop input (fetched as any input) and plants; demand from a known recipe too
            else if (GrowFrame)
            {
                if (Growing || CropField((i, d) => CropAt(_m.Memory[i].Id, 3) <= tick && CropTrigger(hs, d) && InputsKnown(d.Crop, 1), out _) >= 0)
                    _cands.Add(new Cand { Goal = HGoal.Crop, Arg = 5, Score = (ChainOdds ? ChainScaled(goNew, -1, _m.StackGoal == HGoal.Crop && _m.Stack.Count > 0) : goNew) - opportunity });
            }
            else if (further && CropField((i, d) => CarriesCropInputs(d.Crop) && CropAt(_m.Memory[i].Id, 3) <= tick && CropTrigger(hs, d), out _) >= 0)
                _cands.Add(new Cand { Goal = HGoal.Crop, Arg = 1, Score = goNew - opportunity });
            // R133: no seed in hand: fetch one first (an ordinary withdrawal from a store it may use, or wild seed at a seed plot)
            else if (further && SeedFetch && CropField((i, d) => CropAt(_m.Memory[i].Id, 3) <= tick && CropTrigger(hs, d), out var fd) >= 0 && SeedStep(fd.Crop, out _))
                _cands.Add(new Cand { Goal = HGoal.Crop, Arg = 4, Score = goNew - opportunity });
            // tend: only when cheap (at the field already) and it has a crop growing there
            int t = CropField((i, d) => d.TendRow != null && CropAt(_m.Memory[i].Id, 2) > tick && CropAt(_m.Memory[i].Id, 1) <= tick && (_g.Distance(_p.Node, _m.Memory[i].Node) <= 1 || TendWorth && TendWorthIt(i, d)), out _, TendWorth ? 2 * CropRange : 0); // D28 TendWorth: or worth the walk
            if (t >= 0 && further) _cands.Add(new Cand { Goal = HGoal.Crop, Arg = 3, Score = goNew - opportunity / 2 });
        }

        private bool PlanCrop(int arg, out HPlanStep step)
        {
            step = default;
            long tick = _p.Tick;
            DesignMeans d; int k;
            switch (arg)
            {
                case 2:
                    k = CropField((i, dd) => dd.HarvestRow != null && CropAt(_m.Memory[i].Id, 2) >= 0 && CropAt(_m.Memory[i].Id, 2) <= tick, out d, 2 * CropRange);
                    if (k < 0) return false;
                    if (FieldBinTake && _m.FieldFull.ContainsKey(_m.Memory[k].Id))
                    {
                        // D28 batch 3: its harvest there was refused Full: first take the crop's outputs out of the field's bin
                        var ow = CropOutput(d.Crop);
                        if (Reference && NoOwnUse(ow) && PutAwayStore(ow) < 0) return false; // D30: of no use to it and nowhere to put it: left in the field's bin
                        if (ow != Ware.None && Room(ow) > 0)
                        {
                            step = new HPlanStep { Kind = HStep.Take, TargetKind = TargetKind.Building, TargetId = _m.Memory[k].Id, Node = _m.Memory[k].Node, Mem = k, Source = ow,
                                Count = Room(ow), Cost = _g.Distance(_p.Node, _m.Memory[k].Node) * 7 + 10, Depth = 1, Why = "take " + ow + " out of a full field bin" };
                            return true;
                        }
                        _m.FieldFull.Remove(_m.Memory[k].Id); // no room: harvest as before
                    }
                    step = ToolUse(k, d.HarvestRow, d.Design, d.Crop != null ? d.Crop.Id : (ushort)0, _g.Distance(_p.Node, _m.Memory[k].Node) * 7, d.HarvestRow.Ticks, 1, "harvest " + CatId.Code(d.Design));
                    return true;
                case 0:
                    k = CropField((i, dd) => CropAt(_m.Memory[i].Id, 0) >= 0, out d);
                    if (k < 0) return false;
                    step = ToolUse(k, d.PlantRow, d.Design, d.Crop.Id, _g.Distance(_p.Node, _m.Memory[k].Node) * 7, d.Crop.LabourTicks, 1, "plant " + CatId.Code(d.Design));
                    return true;
                case 1:
                    k = CropField((i, dd) => CarriesCropInputs(dd.Crop) && CropAt(_m.Memory[i].Id, 3) <= tick, out d);
                    if (k < 0) return false;
                    var seed = d.Crop.Inputs[0].Ware;
                    step = UseOf(k, d.WorkInputRow, seed, _g.Distance(_p.Node, _m.Memory[k].Node) * 7 + d.WorkInputRow.Ticks, 1, "lay out " + seed + " to plant");
                    return true;
                case 4:
                    k = CropField((i, dd) => CropAt(_m.Memory[i].Id, 3) <= tick, out d);
                    if (k < 0 || !SeedStep(d.Crop, out step)) return false;
                    if (step.Kind == HStep.Take) _lastCropSeed = step.Source;
                    return true;
                case 5: return PlanStack(HGoal.Crop, 5, out step); // D28 slice 1: the Grow frame
                case 3:
                    k = CropField((i, dd) => dd.TendRow != null && CropAt(_m.Memory[i].Id, 2) > tick && CropAt(_m.Memory[i].Id, 1) <= tick && (_g.Distance(_p.Node, _m.Memory[i].Node) <= 1 || TendWorth && TendWorthIt(i, dd)), out d, TendWorth ? 2 * CropRange : 0);
                    if (k < 0) return false;
                    step = UseOf(k, d.TendRow, Ware.None, (TendWorth ? _g.Distance(_p.Node, _m.Memory[k].Node) * 7 : 0) + d.TendRow.Ticks, 1, "tend " + CatId.Code(d.Design)); // the walk is costed only with TendWorth (off: the step cost as before a9c0824, hashed in the plan step)
                    return true;
            }
            return false;
        }

        /// <summary>R133 (D27.5): with no seed in hand, the crop route first fetches one (off: as R132, only a carried seed is planted).</summary>
        public bool SeedFetch = true;
        public long SeedsFetched;
        private Ware _lastCropSeed; // the seed its last crop step went to take (judged on the next decision)

        /// <summary>
        /// R133: a step that brings the crop's first input (the seed) into the hand: a TAKE from the nearest remembered store it may use
        /// (unaffiliated or its own faction's, as seen) where it saw the seed lately or that collects it, not missed lately; else wild
        /// seed collected at a raw node beside its collecting building (the ordinary CollectRaw means). Never a build or a search.
        /// </summary>
        private bool SeedStep(RecipeDef crop, out HPlanStep step)
        {
            step = default;
            if (crop == null || crop.Inputs.Count == 0) return false;
            var w = crop.Inputs[0].Ware;
            int have = Carried(w), need = crop.Inputs[0].Count - have, room = Room(w);
            if (need <= 0 || room <= 0) return false;
            long tick = _p.Tick; int best = int.MaxValue, own = OwnFac; bool found = false;
            var mem = _m.Memory;
            for (int i = 0; i < mem.Count; i++)
            {
                var x = mem[i];
                if (x.Kind != TargetKind.Building || x.Empty || x.AvoidUntil > tick || x.Fac != 0 && x.Fac != own) continue;
                int seen = SeenSlot(in x, w, tick);
                var d = Means.Design((ushort)x.Class);
                if (seen == 0 && (d == null || d.Collects != w || d.Storage <= 0)) continue;
                if (seen == 0 && x.ShowSeen > 0 && tick - x.ShowSeen <= StoreBeliefTicks) continue; // seen lately without it
                if (_m.TakeMiss.TryGetValue(HeuristicMind.StoreKey(x.Id, w), out long miss) && miss > tick) continue;
                int c = _g.Distance(_p.Node, x.Node) * 7 + 10 - (seen > 0 ? 5 : 0);
                if (c < best)
                {
                    best = c; found = true;
                    step = new HPlanStep { Kind = HStep.Take, TargetKind = TargetKind.Building, TargetId = x.Id, Node = x.Node, Mem = i, Source = w,
                        Count = Min(need, room), Cost = c, Why = "take " + w + " from a store to plant" };
                }
            }
            if (PlanWare(w, 1, out var s) && s.Kind == HStep.UseEntity && s.Effect == EffectKind.CollectRaw && s.Cost < best) { step = s; step.Why = "collect " + w + " to plant"; found = true; }
            else if (Reference && DepositFood && _m.DepositHungry.Count > 0 && s.Kind == HStep.UseEntity && (s.Effect == EffectKind.Deposit && FeedStep(in s) || s.Effect == EffectKind.Forage) && s.Cost < best)
            { step = s; step.Why += " to plant"; found = true; } // D30: a fed seed plot is fed first (a food gathered for it if none is in hand)
            return found;
        }

        /// <summary>D28 batch 3: a crop recipe's first output that is not one of its inputs (the seed handed back), or None.</summary>
        private static Ware CropOutput(RecipeDef crop)
        {
            if (crop == null) return Ware.None;
            foreach (var o in crop.Outputs)
            {
                bool input = false;
                foreach (var i in crop.Inputs) if (i.Ware == o.Ware) { input = true; break; }
                if (!input) return o.Ware;
            }
            return Ware.None;
        }

        /// <summary>R132: the field's answer to its last crop use updates its own crop beliefs.</summary>
        private void JudgeCrops(MotorStatus st, long tick)
        {
            var m = _m;
            if (SeedFetch && m.LastControl == Prim.Take && m.LastTargetKind == TargetKind.Building && m.StackGoal != HGoal.Make && _lastCropSeed != Ware.None)
            {
                // R133: a seed take that brought nothing is not retried at that store for a while (as an obtain frame's miss)
                if (st == MotorStatus.Accepted && Carried(_lastCropSeed) > m.LastSourceCount) SeedsFetched++;
                else if (st != MotorStatus.Busy) m.TakeMiss[HeuristicMind.StoreKey(m.LastTargetId, _lastCropSeed)] = tick + 1500;
            }
            _lastCropSeed = Ware.None;
            if (FieldBinTake && m.LastControl == Prim.Take && m.LastTargetKind == TargetKind.Building && st != MotorStatus.Busy && m.FieldFull.Remove(m.LastTargetId) && st == MotorStatus.Accepted) FieldBinTakes++; // D28 batch 3
            if (!(CropRoute || CropChains || GrowFrame) || m.LastControl != Prim.Use || m.LastTargetKind != TargetKind.Building || m.LastRow == null || m.LastRow.Effects.Count == 0) return;
            var eff = m.LastRow.Effects[0].Kind;
            if (eff != EffectKind.WorkInput && eff != EffectKind.Plant && eff != EffectKind.Tend && eff != EffectKind.Harvest) return;
            int i = m.FindMem(TargetKind.Building, m.LastTargetId);
            if (i < 0) return;
            var d = Means.Design((ushort)m.Memory[i].Class);
            if (d == null || d.Crop == null) return;
            int b = m.LastTargetId * 4;
            if (st != MotorStatus.Accepted) NoteCropRefused(eff, st); // D28 diagnostics (not state)
            long day = DayTicksI;
            switch (eff)
            {
                case EffectKind.WorkInput:
                    if (st == MotorStatus.Accepted && m.LastSource == d.Crop.Inputs[0].Ware && !(GrowFrame && GrowAt(m.LastTargetId))) m.Crop[b] = tick; // D28: a Grow frame plants itself
                    else if (st != MotorStatus.Accepted && st != MotorStatus.Busy) m.Crop[b + 3] = tick + day / 2;
                    break;
                case EffectKind.Plant:
                    m.Crop.Remove(b);
                    if (st == MotorStatus.Accepted)
                    {
                        CropsPlanted++;
                        long ripe = tick + d.Crop.GrowTicks;
                        if (CropAt(m.LastTargetId, 2) < 0 || CropAt(m.LastTargetId, 2) > ripe) m.Crop[b + 2] = ripe;
                        m.Crop[b + 1] = tick + day; // the field takes at most one tend a day, the first a day after planting
                    }
                    else if (PlotOccupied && st == MotorStatus.Full) m.Crop[b + 3] = tick + d.Crop.GrowTicks; // D28 (R133 fix): its plots hold others' crops: not before a growing time (or its own harvest there)
                    else m.Crop[b + 3] = tick + day / 2; // full or refused: not before half a day
                    break;
                case EffectKind.Tend:
                    if (st == MotorStatus.Accepted) CropsTended++;
                    m.Crop[b + 1] = tick + (st == MotorStatus.Accepted ? day : day / 4);
                    break;
                case EffectKind.Harvest:
                    if (st == MotorStatus.Accepted)
                    {
                        CropsHarvested++;
                        HarvestSeen(i, d.Crop, tick); // D28 slice 4: its outputs lie in the field's output bin (what it did, remembered)
                        if (PlotOccupied) m.Crop.Remove(b + 3); // a plot it emptied: the field is no longer believed full
                        if (RipeCleared) { m.Crop.Remove(b + 2); m.Crop.Remove(b + 1); } // D28 (R132 fix): the crop it believed ripe is taken
                        break; // (off: keeps the belief: another plot may be ripe too)
                    }
                    if (FieldBinTake && st == MotorStatus.Full) { m.FieldFull[m.LastTargetId] = tick; m.Crop[b + 2] = tick; break; } // D28 batch 3: the bin is full: empty it, then harvest
                    if (st == MotorStatus.NotEnough) m.Crop[b + 2] = tick + day / 4; // still growing
                    else { m.Crop.Remove(b + 2); m.Crop.Remove(b + 1); } // no crop there (taken or rotted)
                    break;
            }
        }
    }
}
