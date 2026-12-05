namespace God.Sim.Unified
{
    /// <summary>
    /// D30 WP2: the reference heuristic policy. One planning mechanism (the goal stack: a goal adopted when its outcome is valued and a
    /// plan is feasible from what the person knows; frames that obtain, make, build, grow; a commitment bonus that resumes it after an
    /// interruption), with the generic rules that make it competent:
    /// <list type="bullet">
    /// <item>a need with no direct means it can plan is met by making what relieves it (the production plan takes the need's urgency);</item>
    /// <item>a recipe route whose input could not be come by is set aside for a while and the frame tries another route (no repeated
    /// failed plan; the goal is given up only when no route is left);</item>
    /// <item>a ware that only comes from recipes is not searched for blindly (no "look for" of an intermediate nobody has made);</item>
    /// <item>the capabilities proven on the D28 fixtures, folded in (<see cref="ReferenceMask"/>).</item>
    /// </list>
    /// <see cref="Reference"/> false with <c>P3Mask = 0xf</c> is the legacy default (byte-identical to dc439fc).
    /// </summary>
    public sealed partial class HeuristicPolicy
    {
        /// <summary>D30: the reference policy's generic rules (true by default); false = the legacy planner (with <c>--p3 0xf</c>, the
        /// default before D30).</summary>
        public bool Reference = true;

        /// <summary>D30: legacy default switches (the D28 <c>--p3</c> mask before D30).</summary>
        public const int LegacyMask = 0xf;
        /// <summary>D30: the reference policy's switches (its field defaults): the D28 capabilities folded in; not in it: CropDemand (4),
        /// GrowFrame (5), StoreVisible (9), ChainOdds (15, an experimental alternative), PartialTake (18, redundant under the motor's
        /// carry-sized TAKE mask, f88ffc8). DepositFood (22) is in it since the crop trace (wild seed at a fed seed plot).</summary>
        public const int ReferenceMask = 0x7b7dcf;

        /// <summary>D30 (R160): the legacy planner, as the default before D30 (byte-identical to dc439fc): <c>--policy legacy</c>.</summary>
        public void UseLegacy() { Reference = false; P3Mask = LegacyMask; }

        /// <summary>D30: recipe routes set aside after their input could not be come by (counter).</summary>
        public long RoutesSetAside;
        /// <summary>D30: Make candidates raised to the urgency of a need they relieve that had no plannable means (counter).</summary>
        public long NeedMakes;

        /// <summary>The <see cref="HeuristicMind.MakeGaveUp"/> key of a recipe route (above every ware id and below no building key).</summary>
        private static int RouteKey(RecipeDef r) => (1 << 24) + r.Id;

        /// <summary>Until when a failed make (or its recipe route) is set aside: <see cref="MakeGiveUpTicks"/> plus patience, but under the
        /// reference policy no later than the ripening of its own crop that feeds it (D30: the bread is back in view when the wheat is ripe).</summary>
        private long GiveUpUntil(Ware made)
        {
            long until = _p.Tick + MakeGiveUpTicks + _m.P.Patience;
            if (!Reference || made == Ware.None) return until;
            long ripe = OwnCropRipeFor(made);
            return ripe > _p.Tick && ripe < until ? ripe : until;
        }

        /// <summary>
        /// D30 (reference): a good the person cannot itself turn into anything it values: an input of some recipe (so someone can use
        /// it), not a food, not a raw ware (those go to a store already), not needed by its stack, not a tool or a kept good, of no food
        /// to it through the recipes it knows at stations it can reach, and of no value to it otherwise.
        /// </summary>
        private bool NoOwnUse(Ware w)
        {
            if (w == Ware.None || Means.Foods.Contains(w) || Means.RawWares.Contains(w) || Means.UsersOf(w) == null) return false;
            if (StackNeeds(w) || Wearing(w) || KeptForUse(w)) return false;
            foreach (var tr in Means.ToolRows) if (tr.Tool == w) return false;
            FoodOf(w, 0, out long nut, out _);
            return nut <= 0 && !Valued(w);
        }

        /// <summary>
        /// D30 (reference): where a good of no use to it goes: the nearest store it remembers taking a made food from (its own evidence
        /// that what goes in comes back as food), not refused full for the ware lately. -1 none (the good is left where it lies: in the
        /// field's bin, not carried about).
        /// </summary>
        private int PutAwayStore(Ware w)
        {
            if (_m.FedFrom.Count == 0) return -1;
            int best = -1, bc = int.MaxValue;
            var mem = _m.Memory;
            for (int i = 0; i < mem.Count; i++)
            {
                var x = mem[i];
                if (x.Kind != TargetKind.Building || x.AvoidUntil > _p.Tick || !_m.FedFrom.ContainsKey(x.Id)) continue;
                var d = Means.Design((ushort)x.Class);
                if (d == null || d.DepositRow == null || d.Storage <= 0 || KnownFull(x.Id, w)) continue;
                int c = _g.Distance(_p.Node, x.Node);
                if (c < bc) { bc = c; best = i; }
            }
            return best;
        }

        private bool PlanPutAway(Ware w, out HPlanStep step)
        {
            step = default;
            int k = PutAwayStore(w);
            if (k < 0) return false;
            var dm = Means.Design((ushort)_m.Memory[k].Class);
            step = UseOf(k, dm.DepositRow, w, _g.Distance(_p.Node, _m.Memory[k].Node) * 7, 0, "put " + w + " where food comes from");
            return true;
        }

        /// <summary>D30 (reference): carried goods of no use to it go to a store food comes back from (the transport candidate's terms).</summary>
        private void AddPutAway(int opportunity)
        {
            for (int k = 0; k < ObsSchema.CarrySlots; k++)
            {
                var c = _carryWare[k];
                if (c == Ware.None || _carryCount[k] <= 0 || !NoOwnUse(c) || PutAwayStore(c) < 0) continue;
                bool dup = false; foreach (var x in _cands) if (x.Goal == HGoal.Collect && x.Arg == (int)c) { dup = true; break; }
                if (!dup) _cands.Add(new Cand { Goal = HGoal.Collect, Arg = (int)c, Score = 300 + _m.P.Patience / 10 - opportunity });
            }
        }

        private bool RouteBlocked(RecipeDef r) => Reference && r != null && _m.MakeGaveUp.TryGetValue(RouteKey(r), out long until) && until > _p.Tick;

        /// <summary>
        /// D30: a frame failed at stack index <paramref name="top"/>. The nearest Make frame below it whose recipe was chosen and on whose
        /// bench nothing lies yet sets that recipe aside (for <see cref="MakeGiveUpTicks"/> plus patience) and chooses again; the frames
        /// above it are dropped. False: no such frame (the goal fails as before).
        /// </summary>
        private bool SetRouteAside(int top)
        {
            if (!Reference) return false;
            var m = _m;
            for (int i = top - 1; i >= 0; i--)
            {
                var p = m.Stack[i];
                if (p.Kind != HFrameKind.Make || p.Recipe == null) continue;
                if (p.Fed0 + p.Fed1 + p.Fed2 + p.Fed3 != 0 || p.Worked) return false;
                m.MakeGaveUp[RouteKey(p.Recipe)] = GiveUpUntil(p.Ware);
                m.Stack.RemoveRange(i + 1, m.Stack.Count - i - 1);
                p.Recipe = null; p.Building = 0; p.Design = 0;
                m.Stack[i] = p;
                RoutesSetAside++;
                return true;
            }
            return false;
        }

        /// <summary>D30: the ware occurs in the world other than as a recipe's output (foraged, collected, drawn, or a building collects it):
        /// worth searching for when no source is known. A ware made only by recipes is not.</summary>
        private bool Searchable(Ware w)
        {
            foreach (var pr in Means.Producers(w)) if (pr.Effect != EffectKind.RecipeWork) return true;
            foreach (var d in Means.Designs) if (d.Collects == w) return true;
            return false;
        }

        /// <summary>D30: does eating or using the ware relieve the need channel (a Self row of the channel with the ware as its source)?</summary>
        private bool Relieves(Ware w, int channel)
        {
            foreach (var nm in Means.ByNeed[channel]) if (nm.Kind == TargetKind.Self && nm.Source == w) return true;
            return false;
        }

        /// <summary>
        /// D30: a carried food or drink a recipe made, whose relief of the planned channel the need takes whole (nothing wasted), is used
        /// before any other means of the need: the work in it is spent and it keeps less long than the ground's food. Among several, the one
        /// that keeps the fewest days, then the one relieving most over all its effects (strong beer relieves Thirst as well as Hunger).
        /// </summary>
        private void NoteCarriedMade(NeedMeans nm, int lv, HPlanStep s, ref long bestKey, ref HPlanStep best)
        {
            if (nm.Amount <= 0 || nm.Amount > lv || !MadeByRecipe(nm.Source)) return;
            long relief = 0;
            foreach (var e in nm.Row.Effects)
            {
                if (e.Kind == EffectKind.Eat) relief += nm.Channel == NeedChannel.Hunger ? nm.Amount : 0;
                else if (e.Kind == EffectKind.NeedRelief && e.A >= 0 && e.A < NeedChannels.Count) relief += Min(Need((NeedChannel)e.A), (int)e.B);
            }
            if (nm.Channel != NeedChannel.Hunger && relief < nm.Amount) relief = nm.Amount;
            int keep = KeepDays(State, nm.Source);
            long key = -(long)(keep < 0 ? 100000 : keep) * 1000000L + relief;
            if (key <= bestKey) return;
            bestKey = key; best = s; best.Why = "use made " + nm.Source + " for " + nm.Channel;
        }

        /// <summary>D30: a carried made food whose row also relieves <paramref name="ch"/> (beer: Thirst beside Hunger), not indexed as a
        /// means of that channel (the catalogue index keeps a row's first effect): offered to <see cref="NoteCarriedMade"/> the same way.</summary>
        private void CarriedMadeSide(NeedChannel ch, int lv, int depth, ref long bestKey, ref HPlanStep best)
        {
            if (ch == NeedChannel.Hunger) return;
            foreach (var w in Means.Foods)
            {
                if (Carried(w) == 0) continue;
                var row = SelfRow(w);
                if (row == null) continue;
                foreach (var e in row.Effects)
                {
                    if (e.Kind != EffectKind.NeedRelief || e.A != (int)ch || e.B <= 0) continue;
                    var nm = new NeedMeans { Channel = ch, Amount = e.B, Kind = TargetKind.Self, Row = row, Source = w };
                    var s = new HPlanStep { Kind = HStep.UseSelf, Row = row, Source = w, Effect = row.Effects[0].Kind, Cost = row.Ticks, Depth = depth };
                    NoteCarriedMade(nm, lv, s, ref bestKey, ref best);
                    break;
                }
            }
        }

        /// <summary>D30: the ware's use on oneself (its Self row with the ware as source), or null.</summary>
        private static InteractionDef SelfRow(Ware w)
        {
            var o = InteractionBook.Default.OfWare(w);
            if (o == null) return null;
            foreach (var r in o.Interactions) if (r.TargetKind == TargetKind.Self && r.Source == SourceReq.Ware && r.SourceArg == (int)w) return r;
            return null;
        }

        /// <summary>
        /// D30: units of a spoiling ware it expects to lose: what it knows it holds (carried and seen in stores) beyond what it will
        /// eat or use (its own eating rate, its stack; uses for <paramref name="besides"/> left out) within the ware's keep days.
        /// 0 for a ware that keeps.
        /// </summary>
        private int AtRisk(Ware w, Ware besides)
        {
            int keep = KeepDaysOf(w);
            if (keep < 0) return 0;
            int ticks = Max(keep * DayTicksI, DayTicksI / 2);
            int r = KnownStock(w) - ExpectedUseBesides(w, ticks, besides);
            return r > 0 ? r : 0;
        }

        /// <summary>
        /// D30: what making one batch of a food that keeps longer than its inputs saves: per input that spoils sooner, the nutrition of
        /// the units at risk it would take (half, the food scale of <see cref="GoodValueCore"/>). A ration from cooked fish that would
        /// rot before it is eaten is worth that fish; with nothing at risk it is worth nothing by this rule (no flat bonus).
        /// </summary>
        private int SpoilSaving(Ware outW)
        {
            if (!Means.Foods.Contains(outW)) return 0;
            int keepOut = KeepDaysOf(outW), best = 0;
            foreach (var pr in Means.Producers(outW))
            {
                if (pr.Effect != EffectKind.RecipeWork || !KnowsRecipe(pr.Recipe)) continue;
                int save = 0;
                foreach (var q in pr.Recipe.Inputs)
                {
                    int keep = KeepDaysOf(q.Ware);
                    if (keep < 0 || keepOut >= 0 && keepOut <= keep) continue;
                    int risk = AtRisk(q.Ware, outW);
                    if (risk <= 0) continue;
                    var o = InteractionBook.Default.OfWare(q.Ware);
                    if (o == null || o.Nutrition <= 0) continue;
                    save += Min(risk, q.Count) * o.Nutrition / 2;
                }
                if (save > best) best = save;
            }
            return best;
        }

        /// <summary>
        /// D30 (hook for the social code, HeuristicPolicy.Social/Conflict): obtaining <paramref name="count"/> of <paramref name="w"/> by
        /// exchange from a holder or stall the person knows is one more route of the dependency resolver (<c>ExpandObtain</c>), after
        /// stores, collecting and foraging and before making it. An implementation offers its step only when cheaper than
        /// <paramref name="bestCost"/> (ticks, the walk included, as the other routes) and then sets <paramref name="step"/>,
        /// <paramref name="bestCost"/> and <paramref name="found"/>. Left unimplemented it compiles away (no effect on any run).
        /// </summary>
        partial void ExchangeRoute(Ware w, int count, ref HPlanStep step, ref int bestCost, ref bool found);

        private bool MadeByRecipe(Ware w)
        {
            foreach (var pr in Means.Producers(w)) if (pr.Effect == EffectKind.RecipeWork) return true;
            return false;
        }

        /// <summary>
        /// D30: a need candidate at <paramref name="i"/> could not be planned: every later Make candidate of a ware that relieves the need
        /// takes the need's score (making it is now the means of the need), and the later candidates are ranked again.
        /// </summary>
        private void NeedToMake(int i)
        {
            var c = _cands[i];
            if (!Reference || c.Goal != HGoal.Relieve) return;
            bool any = false;
            for (int j = i + 1; j < _cands.Count; j++)
            {
                var x = _cands[j];
                if (x.Goal != HGoal.Make || x.Score >= c.Score || !Relieves((Ware)x.Arg, c.Arg)) continue;
                x.Score = c.Score; _cands[j] = x; any = true; NeedMakes++;
            }
            if (any) _cands.Sort(i + 1, _cands.Count - i - 1, CandOrder.Instance);
        }

        /// <summary>D30: purposes followed below a ware (an input of an input of something valued: two steps).</summary>
        public const int PurposeDepth = 2;
        /// <summary>D30 experimental alternative (off): an input is also worth its feasible recipe uses on its own (a standalone Make of the
        /// intermediate). Off: an intermediate is made only as a step of the plan of the product (the goal stack nests it).</summary>
        public bool RecipePurposes;
        private int _purposeOff;

        /// <summary>D30: a ware's value for its own uses only (eaten, worn, used, a tool), without its purposes.</summary>
        private int DirectValue(Ware w)
        {
            _purposeOff++;
            try { return GoodValueCore(w); } finally { _purposeOff--; }
        }

        /// <summary>
        /// D30: what one more unit of the ware is worth as a step of a feasible purpose (0: none): the best of
        /// <list type="bullet">
        /// <item>an input of a recipe the person knows, at a station it can reach, whose other inputs it knows a means of, for an output
        /// it values (its own use, or in turn a purpose, <see cref="PurposeDepth"/> steps): the output's value per unit of the input;</item>
        /// <item>a vessel: what the vessel holds when filled at a point it knows (the held ware's own relief, or its purpose).</item>
        /// </list>
        /// An intermediate is worth something only while such a purpose is feasible, not because it appears in a valued recipe.
        /// </summary>
        private int PurposeValue(Ware w, int depth)
        {
            if (_purposeOff > 0 || depth >= PurposeDepth) return 0;
            int best = 0;
            var users = RecipePurposes ? Means.UsersOf(w) : null;
            if (users != null)
                foreach (var ru in users)
                {
                    if (ru.Made == w) continue;
                    int ov = 0; bool known = false;
                    for (int i = 0; i < ru.Producers.Length; i++)
                    {
                        var r = ru.Producers[i].Recipe;
                        if (!KnowsRecipe(r) || RouteBlocked(r) || !StationReachable(ru.Producers[i].Cat)) continue;
                        bool others = true;
                        foreach (var q in r.Inputs) if (q.Ware != w && !WareKnown(q.Ware, 1)) { others = false; break; }
                        if (!others) continue;
                        if (!known) { ov = Max(DirectValue(ru.Made), PurposeValue(ru.Made, depth + 1)); known = true; }
                        if (ov <= 0) break;
                        int outN = 0;
                        foreach (var q in r.Outputs) if (q.Ware == ru.Made) outN += Means.OutCount(q);
                        int v = (int)((long)ov * Max(outN, 1) / Max(ru.Units[i], 1));
                        if (v > best) best = v;
                        break;
                    }
                }
            foreach (var fr in Means.FillsOf(w))
            {
                if (Known(fr.Kind, fr.Cat) < 0 || VesselCapacity(fr.Ware) > 0) continue; // a point it knows; no vessel for it in hand yet
                int hv = Max(ReliefValue(fr.Ware), PurposeValue(fr.Ware, depth + 1));
                if (hv > best) best = hv;
            }
            return best;
        }

        /// <summary>D30: what using the ware on oneself relieves now and soon (the Self rows with it as their source: drinking water).</summary>
        private int ReliefValue(Ware w)
        {
            _reliefRows.Clear();
            for (int c = 0; c < NeedChannels.Count; c++) foreach (var nm in Means.ByNeed[c]) if (nm.Kind == TargetKind.Self && nm.Source == w) _reliefRows.Add(nm);
            return _reliefRows.Count == 0 ? 0 : PressValue(_reliefRows, 0);
        }
        private readonly System.Collections.Generic.List<NeedMeans> _reliefRows = new System.Collections.Generic.List<NeedMeans>();

        /// <summary>
        /// D30: the hand reserve of food, for drink: a person carrying an empty vessel that a known point fills with something that
        /// relieves thirst wants it filled (the same score as the food reserve, by thirst). Arg: the channel + 1 (0 is the food reserve).
        /// </summary>
        private void AddStockDrink(int opportunity)
        {
            const int ch = (int)NeedChannel.Thirst;
            foreach (var w in Means.FillWares)
            {
                if (!Relieves(w, ch) || Carried(w) > 0) continue;
                bool vessel = false;
                foreach (var pr in Means.Producers(w)) if (pr.Effect == EffectKind.Fill && Carried(pr.Vessel) > 0 && Known(pr.Kind, pr.Cat) >= 0) { vessel = true; break; }
                if (!vessel) continue;
                _cands.Add(new Cand { Goal = HGoal.StockFood, Arg = ch + 1, Score = 120 + _m.P.RiskAversion / 5 + Need(NeedChannel.Thirst) / 4 - opportunity });
                return;
            }
        }

        private bool PlanStockDrink(int channel, out HPlanStep step)
        {
            step = default; bool ok = false;
            foreach (var w in Means.FillWares)
                if (Relieves(w, channel) && PlanWare(w, 1, out var s) && (!ok || s.Cost < step.Cost)) { ok = true; step = s; }
            return ok;
        }

        /// <summary>D30: days ahead over which a person counts the uses a tool would see at its own rate of use.</summary>
        public int ToolHorizonDays = 10;

        /// <summary>D30: a use a tool would have shortened was counted: the first one starts its own rate of use.</summary>
        private void NoteToolUse(HeuristicMind m) { if (Reference && m.ToolSince < 0) m.ToolSince = _p.Tick; }

        /// <summary>D30: the uses of a tool's rows it expects over <see cref="ToolHorizonDays"/> at the rate it has used them (uses counted so
        /// far over the time since the first, at least a day), not the count already past.</summary>
        private int ExpectedUses(Ware w, int uses)
        {
            var m = _m;
            if (uses <= 0) return 0;
            if (m.ToolSince < 0) return uses; // no record of when: its count, not extrapolated
            long day = DayTicksI, elapsed = _p.Tick - m.ToolSince;
            long floor = day * ToolHorizonDays / 2; // a short record is not extrapolated: at least half the horizon is assumed seen
            if (elapsed < floor) elapsed = floor;
            long e = (long)uses * ToolHorizonDays * day / elapsed;
            return e > 1000 ? 1000 : (int)e;
        }

        /// <summary>D30: its own Make of the ware has made it and it waits at the station (the root frame worked, not yet in hand): what
        /// making it used up is spent, so the rest of the goal (taking it) is worth the ware's whole value, not its value net of inputs.</summary>
        private bool MadeWaiting(Ware w)
        {
            var m = _m;
            return Reference && m.StackGoal == HGoal.Make && m.StackArg == (int)w && m.Stack.Count > 0 && m.Stack[0].Kind == HFrameKind.Make && m.Stack[0].Worked && Carried(w) <= m.Stack[0].Count;
        }

        private sealed class CandOrder : System.Collections.Generic.IComparer<Cand>
        {
            public static readonly CandOrder Instance = new CandOrder();
            public int Compare(Cand a, Cand b) => a.Score != b.Score ? b.Score.CompareTo(a.Score) : a.Goal != b.Goal ? a.Goal.CompareTo(b.Goal) : a.Arg.CompareTo(b.Arg);
        }
    }
}
