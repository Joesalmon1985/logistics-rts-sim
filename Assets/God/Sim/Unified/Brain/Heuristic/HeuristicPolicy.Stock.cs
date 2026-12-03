using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// D19 WP3 (checklist D19-3): a stock-aware economy. Every mechanism sits behind its own policy field, off by default in this
    /// package (the unified default pin is unchanged; WP4 flips the defaults and re-pins once):
    /// <list type="bullet">
    /// <item><see cref="StockAware"/> (a): collecting is worth it net of the person's known stock and expected use before the ware
    /// spoils (spoil times from <c>PhysFx.KeepDays</c>), and deposits refused as full are remembered per store and ware, so it
    /// prefers a store with room and does not collect a ware it knows no room for.</item>
    /// <item><see cref="BinFlow"/> (c): a make takes the recipe's joint outputs along and stores (or sets down) them, a recipe refused
    /// Full clears the output bin before working again, and an output already in stock beyond known demand is worth half.</item>
    /// <item><see cref="SiteMemo"/> (d): a failed site search near an anchor is remembered and not repeated until the person has
    /// seen enough new ground.</item>
    /// <item><see cref="PreserveSpoiling"/> (b): a recipe whose output keeps longer than an input it holds a surplus of is worth the
    /// food it preserves.</item>
    /// </list>
    /// Generic over the catalogue (no recipe or ware is named); its own percept and memory only; integers only (Brain_Budget).
    /// </summary>
    public sealed partial class HeuristicPolicy
    {
        /// <summary>D19 WP3 (a): stock- and room-aware collection (off by default until WP4).</summary>
        public bool StockAware;
        /// <summary>D19 WP3 (c): output-bin flow (off by default until WP4).</summary>
        public bool BinFlow;
        /// <summary>D19 WP3 (d): the siting memo (off by default until WP4).</summary>
        public bool SiteMemo;
        /// <summary>D19 WP3 (b): preserving value (an option).</summary>
        public bool PreserveSpoiling;

        /// <summary>(a) Units it assumes lie in a store where it saw the ware lately.</summary>
        public int StockPerSeenStore = 2;
        /// <summary>(a) Ticks a deposit refused Full keeps that store off its list for that ware.</summary>
        public int StoreFullTicks = 2400;
        /// <summary>(c) Make-frame decisions within which an output bin refused Full is cleared (after that: today's behaviour).</summary>
        public int ClearOutSteps = 80;
        /// <summary>(c) The share (permille) of a made ware's value when its known stock exceeds a day's known demand.</summary>
        public int StockDiscountPermille = 500;
        /// <summary>(d) A failed site search near an anchor is not repeated within this many ticks unless it has seen this many new nodes.</summary>
        public int SiteMissTicks = 2400, SiteMissNewNodes = 6;

        /// <summary>Counters (not state): collections skipped for stock or room, joint outputs taken along, output bins cleared,
        /// site searches skipped by the memo, preserving values that counted.</summary>
        public long StockSkips, RoomSkips, JointTaken, OutBinsCleared, SiteMemoHits, PreserveChosen;


        private int DayTicksI => (int)DayTicks;

        /// <summary>(a) Days a ware keeps once collected or made (-1: it keeps).</summary>
        private int KeepDaysOf(Ware w) => PhysFx.KeepDays(State, w, false);
        /// <summary>(a) Public view of the physics' keep days of a collected or made ware (tests, observers).</summary>
        public static int KeepDays(GodState s, Ware w) => PhysFx.KeepDays(s, w, false);

        /// <summary>(a) What it knows it holds of a ware: carried, plus <see cref="StockPerSeenStore"/> per store where it saw the ware
        /// lately (not missed there lately).</summary>
        private int KnownStock(Ware w)
        {
            int n = Carried(w); long tick = _p.Tick;
            var mem = _m.Memory;
            for (int i = 0; i < mem.Count; i++)
            {
                var x = mem[i];
                if (x.Kind != TargetKind.Building || SeenSlot(in x, w, tick) == 0) continue;
                if (_m.TakeMiss.TryGetValue(HeuristicMind.StoreKey(x.Id, w), out long miss) && miss > tick) continue;
                n += StockPerSeenStore;
            }
            return n;
        }

        private long _gvAt = -1; private int _gvActor = -1; private ulong _gvKnown, _gvPositive;

        /// <summary>GoodValue(w) &gt; 0, memoised per decision (a ware index below 64; others are computed each time).</summary>
        private bool Valued(Ware w)
        {
            int k = (int)w;
            if (k < 0 || k >= 64) return GoodValue(w) > 0;
            if (_gvAt != _p.Tick || _gvActor != _p.Actor) { _gvAt = _p.Tick; _gvActor = _p.Actor; _gvKnown = 0; _gvPositive = 0; }
            ulong bit = 1UL << k;
            if ((_gvKnown & bit) == 0) { _gvKnown |= bit; if (GoodValue(w) > 0) _gvPositive |= bit; }
            return (_gvPositive & bit) != 0;
        }

        /// <summary>(a) Units of the ware it expects to use within <paramref name="ticks"/>: its own meals of it at its hunger rate (a food),
        /// what its goal stack still needs, the inputs of recipes it knows whose output is worth making now, and one for its infant.</summary>
        private int ExpectedUse(Ware w, int ticks, bool recipes = true)
        {
            int u = 0;
            var o = InteractionBook.Default.OfWare(w);
            bool food = o != null && o.Nutrition > 0 && Means.Foods.Contains(w);
            if (food) u += (int)((long)_m.Rate[(int)NeedChannel.Hunger] * ticks / 1000 / o.Nutrition);
            int sf = StackShortfall(w);
            if (sf > 0) u += sf;
            if (recipes) foreach (var mw in Means.Made)
            {
                if (mw == w) continue;
                foreach (var pr in Means.Producers(mw))
                {
                    if (pr.Effect != EffectKind.RecipeWork || !Takes(pr.Recipe, w) || !KnowsRecipe(pr.Recipe) || !Valued(mw)) continue;
                    foreach (var q in pr.Recipe.Inputs) if (q.Ware == w) u += q.Count;
                    break;
                }
            }
            if (food && _m.Ward != 0 && _m.WardMine) u++;
            return u;
        }

        /// <summary>(a) A ware that spoils and of which it already knows enough for its expected use before it spoils: collecting more
        /// would rot unused.</summary>
        private bool WouldRot(Ware w)
        {
            int keep = KeepDaysOf(w);
            if (keep < 0) return false;
            int ticks = keep * DayTicksI;
            if (ticks <= 0) ticks = DayTicksI / 2;
            // the make stack obtains a recipe's inputs itself (and keeps them in hand): collecting for a store serves only its own
            // meals, its stack and its infant (a perishable input carried to a store rots there: the D19 dev:3 evidence)
            return KnownStock(w) >= ExpectedUse(w, ticks, false);
        }

        /// <summary>(a) A carried ware that spoils and that it expects to use before it spoils stays in its hand (into a store it would
        /// rot unused); with <see cref="StockAware"/> off, never.</summary>
        private bool KeepInHand(Ware w)
        {
            if (!StockAware) return false;
            int keep = KeepDaysOf(w);
            if (keep < 0) return false;
            int ticks = keep * DayTicksI;
            if (ticks <= 0) ticks = DayTicksI / 2;
            return ExpectedUse(w, ticks) >= Carried(w);
        }

        /// <summary>(a) A deposit of <paramref name="w"/> was refused Full at <paramref name="store"/> lately (its own experience).</summary>
        private bool KnownFull(int store, Ware w) => StockAware && _m.StoreFull.TryGetValue(HeuristicMind.StoreKey(store, w), out long until) && until > _p.Tick;

        /// <summary>(a) Remembers a deposit refused Full (and forgets expired ones).</summary>
        private void NoteStoreFull(int store, Ware w, long tick)
        {
            var sf = _m.StoreFull;
            if (sf.Count > 16)
            {
                _expiredL.Clear();
                foreach (var kv in sf) if (kv.Value <= tick) _expiredL.Add(kv.Key);
                foreach (long k in _expiredL) sf.Remove(k);
            }
            sf[HeuristicMind.StoreKey(store, w)] = tick + StoreFullTicks;
        }

        private readonly System.Collections.Generic.List<int> _expired = new System.Collections.Generic.List<int>();

        /// <summary>(a) A collection refused Full: every remembered store collecting that ware within reach of the source is full for it.</summary>
        private void NoteCollectFull(in HMemory node, long tick)
        {
            var w = CatalogueMeans.WareOfClass(node.Class);
            if (w == Ware.None) return;
            var mem = _m.Memory;
            for (int i = 0; i < mem.Count; i++)
            {
                var x = mem[i];
                if (x.Kind != TargetKind.Building) continue;
                var d = Means.Design((ushort)x.Class);
                if (d == null || d.Collects != w || _g.Distance(x.Node, node.Node) > d.Radius + 1) continue;
                NoteStoreFull(x.Id, w, tick);
            }
        }

        /// <summary>(a) A remembered source of the ware with a collection store near it that it does not know to be full.</summary>
        private bool CollectRoomKnown(Ware w)
        {
            foreach (var pr in Means.Producers(w))
            {
                if (pr.Effect != EffectKind.CollectRaw) continue;
                var mem = _m.Memory;
                for (int i = 0; i < mem.Count; i++)
                {
                    var x = mem[i];
                    if (x.Kind != TargetKind.RawNode || x.Class != pr.Cat || x.AvoidUntil > _p.Tick) continue;
                    for (int j = 0; j < mem.Count; j++)
                    {
                        var b = mem[j];
                        if (b.Kind == TargetKind.Building && b.Class == pr.NeedsBuilding && b.AvoidUntil <= _p.Tick && _g.Distance(b.Node, x.Node) <= pr.Radius && !KnownFull(b.Id, w)) return true;
                    }
                }
            }
            return false;
        }

        // ---- D26.3: what it sees a site still needs ----
        /// <summary>D26.3: read the outstanding needs of sites in sight from its own percept (<see cref="Percept.SiteSeen"/>), remember them
        /// (<see cref="HeuristicMind.SitesSeen"/>) and stop bringing a ware a site was seen to have in full. Off by default (the runner's
        /// <c>--site-needs 1</c>); off, nothing is read or remembered and the run is unchanged.</summary>
        public bool SiteNeeds;

        private void PerceiveSites(long tick)
        {
            var p = _p; var l = _m.SitesSeen;
            if (p.SiteSeen == null) return;
            for (int e = 0; e < p.EntityCount; e++)
            {
                if (!p.SiteSeen[e]) continue;
                var x = new HSiteSeen { Site = p.EntityId[e], Node = p.EntityNode[e], Tick = tick, LabourLeft = p.SiteLabourLeft(e) };
                int b = e * Percept.SiteMats;
                x.W0 = p.SiteWare[b]; x.O0 = (short)p.SiteOutstanding(e, 0);
                x.W1 = p.SiteWare[b + 1]; x.O1 = (short)p.SiteOutstanding(e, 1);
                x.W2 = p.SiteWare[b + 2]; x.O2 = (short)p.SiteOutstanding(e, 2);
                x.W3 = p.SiteWare[b + 3]; x.O3 = (short)p.SiteOutstanding(e, 3);
                int at = -1, old = -1;
                for (int i = 0; i < l.Count; i++)
                {
                    if (l[i].Site == x.Site) { at = i; break; }
                    if (old < 0 || l[i].Tick < l[old].Tick || l[i].Tick == l[old].Tick && l[i].Site < l[old].Site) old = i;
                }
                if (at >= 0) l[at] = x;
                else if (l.Count < HeuristicMind.SitesSeenCap) l.Add(x);
                else l[old] = x;
            }
        }

        /// <summary>D26.3: it saw lately (<see cref="StoreBeliefTicks"/>) that site <paramref name="site"/> holds all the <paramref name="w"/> it requires.</summary>
        private bool SeenSatisfied(int site, Ware w)
        {
            if (!SiteNeeds) return false;
            foreach (var x in _m.SitesSeen)
                if (x.Site == site) return _p.Tick - x.Tick <= StoreBeliefTicks && x.Outstanding(w) == 0;
            return false;
        }

        // ---- (d) a site's labour found complete ----
        /// <summary>(d) Ticks it trusts its finding that a site's labour is complete (the site keeps it until it completes).</summary>
        public int LabourFullTicks = 6000;

        private bool LabourKnownDone(int site) => SiteMemo && _m.LabourFull.TryGetValue(site, out long at) && _p.Tick - at < LabourFullTicks;

        private void NoteLabourDone(int site, long tick)
        {
            var lf = _m.LabourFull;
            if (lf.Count > 16)
            {
                _expired.Clear();
                foreach (var kv in lf) if (tick - kv.Value >= LabourFullTicks) _expired.Add(kv.Key);
                foreach (int k in _expired) lf.Remove(k);
            }
            lf[site] = tick;
        }

        /// <summary>(a) The opportunity to collect <paramref name="w"/> for a store is not worth it: it would rot unused, or no store it
        /// knows has room for it.</summary>
        private bool CollectNotWorth(Ware w)
        {
            if (!StockAware) return false;
            if (WouldRot(w)) { StockSkips++; return true; }
            if (!PlanDeposit(w, out _) || !CollectRoomKnown(w)) { RoomSkips++; return true; }
            return false;
        }

        // ================================================================ (c) output-bin flow

        /// <summary>(c) The k-th ware the station shows (it stands within store reach and sees it now), else None.</summary>
        private Ware StationShows(int building, int k)
        {
            if (_p.EntityShows == null) return Ware.None;
            int e = EntityOf(TargetKind.Building, building);
            if (e < 0 || _g.Distance(_p.Node, _p.EntityNode[e]) > Reach.Store) return Ware.None;
            return _p.EntityShows[e * Percept.StoreShows + k];
        }

        /// <summary>(c) A joint output of the frame's recipe (not its product) lying at the station it stands at, else None.</summary>
        private Ware JointOutputShown(in HFrame f)
        {
            if (f.Recipe == null || f.Recipe.Outputs.Count < 2) return Ware.None;
            for (int k = 0; k < Percept.StoreShows; k++)
            {
                var x = StationShows(f.Building, k);
                if (x == Ware.None || x == f.Ware || Takes(f.Recipe, x)) continue;
                foreach (var q in f.Recipe.Outputs) if (q.Ware == x) return x;
            }
            return Ware.None;
        }

        /// <summary>(c) What the station made that lies in its output (made by one of its recipes, not an input of this one), preferring a
        /// ware other than the product; None when it shows none (or it does not stand there).</summary>
        private Ware OutputShown(in HFrame f)
        {
            var product = Ware.None;
            for (int k = 0; k < Percept.StoreShows; k++)
            {
                var x = StationShows(f.Building, k);
                if (x == Ware.None || Takes(f.Recipe, x) || !StationMakes(f.Design, x)) continue;
                if (x == f.Ware) { product = x; continue; }
                return x;
            }
            return product;
        }

        /// <summary>(c) A carried by-product: into a store that takes it and was not refused full for it, else set down.</summary>
        private void StoreOrDrop(Ware x, out HPlanStep step)
        {
            if (PlanDeposit(x, out step)) { step.Why = "store the by-product " + x; return; }
            step = new HPlanStep { Kind = HStep.Drop, Source = x, Count = Carried(x), Cost = 2, Why = "set down the by-product " + x };
        }

        // ================================================================ (b) preserving value

        /// <summary>(b) A recipe making <paramref name="outW"/> from an input that spoils sooner, of which it knows more than it will use
        /// before it spoils: the output is worth the food it saves (the surplus it would turn, at the input's forgone value) plus
        /// <see cref="FoodBase"/>. 0 otherwise or with <see cref="PreserveSpoiling"/> off.</summary>
        private int PreserveValue(Ware outW)
        {
            if (!PreserveSpoiling) return 0;
            int keepOut = KeepDaysOf(outW), best = 0;
            foreach (var pr in Means.Producers(outW))
            {
                if (pr.Effect != EffectKind.RecipeWork || !KnowsRecipe(pr.Recipe)) continue;
                foreach (var q in pr.Recipe.Inputs)
                {
                    int keep = KeepDaysOf(q.Ware);
                    if (keep < 0 || keepOut >= 0 && keepOut <= keep) continue;
                    int ticks = keep * DayTicksI; if (ticks <= 0) ticks = DayTicksI / 2;
                    int surplus = Carried(q.Ware) - ExpectedUseBesides(q.Ware, ticks, outW);
                    if (surplus <= 0) continue;
                    int v = Min(surplus, q.Count) * ForgoneValue(q.Ware, 1) + FoodBase;
                    if (v > best) best = v;
                }
            }
            return best;
        }

        /// <summary>(b) Expected use of a ware besides its use for <paramref name="outW"/> (own meals and its stack only).</summary>
        private int ExpectedUseBesides(Ware w, int ticks, Ware outW)
        {
            int u = 0;
            var o = InteractionBook.Default.OfWare(w);
            if (o != null && o.Nutrition > 0 && Means.Foods.Contains(w)) u += (int)((long)_m.Rate[(int)NeedChannel.Hunger] * ticks / 1000 / o.Nutrition);
            int sf = StackShortfall(w);
            if (sf > 0) u += sf;
            return u;
        }

        // ================================================================ (d) the siting memo

        private static long SiteKey(ushort design, int anchor) => ((long)design << 20) + anchor;

        /// <summary>(d) A search for the design's site near the anchor failed lately and it has seen too little new ground since.</summary>
        private bool SiteMissFresh(ushort design, int anchor)
        {
            if (!SiteMemo || !_m.SiteMiss.TryGetValue(SiteKey(design, anchor), out long v)) return false;
            long at = v >> 20; int known = (int)(v & 0xFFFFF);
            return _p.Tick - at < SiteMissTicks && ((_m.TerrainKnown - known) & 0xFFFFF) < SiteMissNewNodes;
        }

        private void NoteSiteMiss(ushort design, int anchor)
        {
            if (!SiteMemo) return;
            var sm = _m.SiteMiss;
            if (sm.Count > 32)
            {
                _expiredL.Clear();
                foreach (var kv in sm) if (_p.Tick - (kv.Value >> 20) >= SiteMissTicks) _expiredL.Add(kv.Key);
                foreach (long k in _expiredL) sm.Remove(k);
            }
            sm[SiteKey(design, anchor)] = (_p.Tick << 20) | (_m.TerrainKnown & 0xFFFFF);
        }

        private readonly System.Collections.Generic.List<long> _expiredL = new System.Collections.Generic.List<long>();
    }
}
