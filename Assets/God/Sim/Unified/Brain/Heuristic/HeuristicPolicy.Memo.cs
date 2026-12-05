namespace God.Sim.Unified
{
    /// <summary>A D28 WP2 memo or index answer differed from the original, uncached computation (cross-check mode only).</summary>
    public sealed class MemoMismatchException : System.InvalidOperationException
    {
        public MemoMismatchException(string what) : base("D28 memo cross-check mismatch: " + what) { }
    }

    /// <summary>
    /// D28 WP2 (batch 1): exact memoisation of the planner's hot path. Nothing here changes a decision: every memo returns the value
    /// the original code would compute at that moment, and <see cref="MemoCrossCheck"/> proves it on a run by recomputing every hit.
    ///
    /// <para><b>The scoring scope.</b> <see cref="Choose"/> scores every candidate intention (needs, stock, building, collecting,
    /// combat, making, crops, housing, founding, family, social) before it plans one. Scoring reads the mind, the percept and the
    /// carry and does not change what the memoised functions read, so each of them is a pure function of its key within one
    /// scoring pass. A scope is opened at the start of the scoring pass and closed before the candidates are sorted and planned
    /// (planning pushes frames, changes the stack and memory); outside a scope every function computes as before. Scope numbers are
    /// never reused, so an entry stamped with an earlier scope is never read.</para>
    ///
    /// <para><b>Invalidation keys</b> (a memo entry is valid only while all of these are unchanged; the scope guarantees it):</para>
    /// <list type="bullet">
    /// <item><see cref="InstallTarget"/>: scope. Reads memory (buildings, fixtures), <c>NoFixtureRoom</c>, <c>LevelBelief</c>, tick, node, catalogue designs.</item>
    /// <item><see cref="StationReachable"/> (design): scope + design. Reads memory, knowledge (<c>BrainState</c> designs), tick, node,
    /// carry, catalogue designs and levels, <see cref="WareKnown"/> at depth 2, the settlement radius.</item>
    /// <item><see cref="WareKnown"/> (ware, depth 0-2): scope + ware + depth. Reads carry, memory (raw, forage, store sightings and their
    /// age), tick, catalogue producers, recipe knowledge, <see cref="StationReachable"/>, the fill route (memory, carry).</item>
    /// <item><see cref="GoodValue"/> (ware): scope + ware. Reads carry, needs and need rates, the worn slot, tool use counts, memory
    /// (install targets, lean foresight, stores), the stack (preserve value), switches. The <see cref="PreserveChosen"/> counter
    /// it may increment is replayed on a hit, so the counter is unchanged too.</item>
    /// <item><see cref="InputCost"/> at depth 1-3 (inputs of inputs): scope + ware + depth. Reads recipe knowledge,
    /// <see cref="StationReachable"/>, the catalogue, and (preserving on) carry and stack. Depth 0 keeps its own older memo.</item>
    /// <item>Store sightings (<see cref="SeenStores"/>, behind <see cref="KnownStock"/> and <see cref="SeenInStore"/>): scope; one pass
    /// over memory (store sightings and their age, tick, <c>TakeMiss</c>, <see cref="StoreBeliefTicks"/>).</item>
    /// <item><see cref="LeanForesight"/>, <see cref="KeptFood"/>: scope (memory, carry, tick, <see cref="LeanReserve"/>).</item>
    /// <item>Not memos but exact indexes (no invalidation beyond the catalogue): <see cref="RecipeUse"/> walks
    /// <see cref="CatalogueMeans.UsersOf"/>; <see cref="MaterialValue"/>, <c>CarriedToolPermille</c> and the tool rows of
    /// <c>GoodValueCore</c> read <see cref="CatalogueMeans"/> indexes (CatalogueMeans.Index.cs).</item>
    /// </list>
    /// <para><b>Rule for new code (Phase 3).</b> A function memoised here stays exact as long as nothing it reads (now or after an
    /// edit) changes inside the scoring pass. Code that changes mind state while scoring (a belief written by an Add* method)
    /// must either do it before <see cref="OpenScope"/> or call <see cref="InvalidateScope"/> after the change. A new diagnostics
    /// counter incremented inside a memoised function counts once per scope and key unless replayed like PreserveChosen.
    /// Run with <see cref="MemoCrossCheck"/> on (<c>--memo-check 1</c>) after any such change: a stale memo throws.</para>
    /// </summary>
    public sealed partial class HeuristicPolicy
    {
        /// <summary>D28 WP2: cross-check mode (runner <c>--memo-check 1</c>; off by default). Every memo hit and every index lookup is
        /// recomputed by the original, uncached code; a difference throws <see cref="MemoMismatchException"/>. Diagnostics only: the
        /// answers are identical, so a run's hash is the same with the check on or off (only slower).</summary>
        public bool MemoCrossCheck { get => _memoCheck; set { _memoCheck = value; Means.CrossCheck = value; } }
        private bool _memoCheck;
        /// <summary>D28 WP2 diagnostics (not state): memo hits, misses and cross-checks made.</summary>
        public long MemoHits, MemoMisses, MemoChecks;

        /// <summary>The open scoring scope (0: none) and the last scope number handed out (never reused).</summary>
        private long _scope, _scopeSeq;
        /// <summary>&gt; 0 while a cross-check recomputes uncached (every memo is bypassed down the call tree).</summary>
        private int _bypass;

        private bool Memo => _scope != 0 && _bypass == 0;

        /// <summary>Opens a scoring scope: from here until <see cref="CloseScope"/> the memoised functions keep their answers.</summary>
        private void OpenScope() { _scope = ++_scopeSeq; }
        /// <summary>Closes the scope: every function computes afresh again.</summary>
        private void CloseScope() { _scope = 0; }
        /// <summary>Drops every memo entry of the open scope (call after changing mind state inside a scoring pass).</summary>
        private void InvalidateScope() { if (_scope != 0) _scope = ++_scopeSeq; }

        private void MemoMismatch(string what) => throw new MemoMismatchException(what + " (actor " + _p.Actor + ", tick " + _p.Tick + ")");

        // ---------------------------------------------------------------- InstallTarget
        private long _itAt; private int _itVal;

        /// <summary>The nearest remembered building that takes a furnishing and is believed to have a free fixture slot (-1 none); memoised per scope.</summary>
        private int InstallTarget()
        {
            if (!Memo) return InstallTargetCore();
            if (_itAt == _scope)
            {
                MemoHits++;
                if (MemoCrossCheck) { MemoChecks++; _bypass++; int u; try { u = InstallTargetCore(); } finally { _bypass--; } if (u != _itVal) MemoMismatch("InstallTarget " + _itVal + " != " + u); }
                return _itVal;
            }
            MemoMisses++;
            int v = InstallTargetCore();
            _itAt = _scope; _itVal = v;
            return v;
        }

        // ---------------------------------------------------------------- StationReachable
        private const int DesignSlots = CatId.BuildingMax - CatId.BuildingBase + 1;
        private readonly long[] _srAt = new long[DesignSlots];
        private readonly bool[] _srVal = new bool[DesignSlots];

        /// <summary>A station of the design is remembered, or the person knows the design and (for a settlement design) a settlement to put it in; memoised per scope and design.</summary>
        private bool StationReachable(ushort design)
        {
            int k = design - CatId.BuildingBase;
            if (!Memo || k < 0 || k >= DesignSlots) return StationReachableCore(design);
            if (_srAt[k] == _scope)
            {
                MemoHits++;
                if (MemoCrossCheck) { MemoChecks++; _bypass++; bool u; try { u = StationReachableCore(design); } finally { _bypass--; } if (u != _srVal[k]) MemoMismatch("StationReachable " + design + " " + _srVal[k] + " != " + u); }
                return _srVal[k];
            }
            MemoMisses++;
            bool v = StationReachableCore(design);
            _srAt[k] = _scope; _srVal[k] = v;
            return v;
        }

        // ---------------------------------------------------------------- WareKnown
        private const int KnownDepths = 3;
        private readonly long[] _wkAt = new long[Wares.IdLimit * KnownDepths];
        private readonly bool[] _wkVal = new bool[Wares.IdLimit * KnownDepths];

        /// <summary>The ware has a means the person knows of (carried, a store of it, a raw or forage source seen, a fill route, or a
        /// recipe within the depth bound); memoised per scope, ware and depth (0-2).</summary>
        private bool WareKnown(Ware w, int depth)
        {
            int wi = (int)w;
            if (!Memo || depth < 0 || depth >= KnownDepths || wi < 0 || wi >= Wares.IdLimit) return WareKnownCore(w, depth);
            int k = wi * KnownDepths + depth;
            if (_wkAt[k] == _scope)
            {
                MemoHits++;
                if (MemoCrossCheck) { MemoChecks++; _bypass++; bool u; try { u = WareKnownCore(w, depth); } finally { _bypass--; } if (u != _wkVal[k]) MemoMismatch("WareKnown " + w + "@" + depth + " " + _wkVal[k] + " != " + u); }
                return _wkVal[k];
            }
            MemoMisses++;
            bool v = WareKnownCore(w, depth);
            _wkAt[k] = _scope; _wkVal[k] = v;
            return v;
        }

        // ---------------------------------------------------------------- InputCost below the top
        private const int CostDepths = 4;
        private readonly long[] _icAt = new long[Wares.IdLimit * CostDepths];
        private readonly int[] _icVal = new int[Wares.IdLimit * CostDepths];

        /// <summary>E1b: the least that making one unit of the ware uses up. Depth 0 keeps its own memo (one actor and tick, in
        /// <see cref="InputCostCore"/>); the nested depths 1-3 (inputs of inputs) are memoised per scope, ware and depth. Key: scope
        /// (recipe knowledge, <see cref="StationReachable"/>, carry and stack for preserving, the switches).</summary>
        private int InputCost(Ware w, int depth)
        {
            int wi = (int)w;
            if (depth <= 0 || depth >= CostDepths || !Memo || wi < 0 || wi >= Wares.IdLimit) return InputCostCore(w, depth);
            int k = wi * CostDepths + depth;
            if (_icAt[k] == _scope)
            {
                MemoHits++;
                if (MemoCrossCheck) { MemoChecks++; _bypass++; int u; try { u = InputCostCore(w, depth); } finally { _bypass--; } if (u != _icVal[k]) MemoMismatch("InputCost " + w + "@" + depth + " " + _icVal[k] + " != " + u); }
                return _icVal[k];
            }
            MemoMisses++;
            int v = InputCostCore(w, depth);
            _icAt[k] = _scope; _icVal[k] = v;
            return v;
        }

        // ---------------------------------------------------------------- store sightings (one pass over memory per scope)
        private long _ssAt; private bool _ssBad;
        private readonly long[] _ssStamp = new long[Wares.IdLimit];
        private readonly int[] _ssCount = new int[Wares.IdLimit];

        /// <summary>Per ware, the remembered buildings where it saw the ware lately (<see cref="SeenSlot"/> &gt; 0 at the decision's
        /// tick) and no take of it missed there lately: one pass over memory per scope. Invalidation key: scope (memory, tick,
        /// <c>TakeMiss</c>, <see cref="StoreBeliefTicks"/>). -1 when not available (no scope, a ware id out of range).</summary>
        private int SeenStores(Ware w)
        {
            int k = (int)w;
            if (!Memo || k < 0 || k >= Wares.IdLimit) return -1;
            if (_ssAt != _scope)
            {
                _ssAt = _scope; _ssBad = false;
                long tick = _p.Tick; var mem = _m.Memory;
                for (int i = 0; i < mem.Count; i++)
                {
                    var x = mem[i];
                    if (x.Kind != TargetKind.Building || x.ShowSeen <= 0 || !Reference && tick - x.ShowSeen > StoreBeliefTicks) continue; // the same age rule as SeenSlot (D30: a sighting stands in the reference policy)
                    SeenAdd(x.Id, x.Show0, tick);
                    if (x.Show1 != x.Show0) SeenAdd(x.Id, x.Show1, tick);
                    if (x.Show2 != x.Show0 && x.Show2 != x.Show1) SeenAdd(x.Id, x.Show2, tick);
                }
            }
            if (_ssBad) return -1;
            return _ssStamp[k] == _scope ? _ssCount[k] : 0;
        }

        private void SeenAdd(int store, Ware w, long tick)
        {
            if (w == Ware.None) return;
            int k = (int)w;
            if (k < 0 || k >= Wares.IdLimit) { _ssBad = true; return; }
            if (_m.TakeMiss.TryGetValue(HeuristicMind.StoreKey(store, w), out long miss) && miss > tick) return;
            if (_ssStamp[k] != _scope) { _ssStamp[k] = _scope; _ssCount[k] = 0; }
            _ssCount[k]++;
        }

        /// <summary>(a) What it knows it holds of a ware: carried, plus <see cref="StockPerSeenStore"/> per store where it saw the ware
        /// lately (not missed there lately). Within a scope from the one-pass sightings (<see cref="SeenStores"/>).</summary>
        private int KnownStock(Ware w)
        {
            int s = SeenStores(w);
            if (s < 0) return KnownStockScan(w);
            int n = Carried(w) + s * StockPerSeenStore;
            if (MemoCrossCheck) { MemoChecks++; int u = KnownStockScan(w); if (u != n) MemoMismatch("KnownStock " + w + " " + n + " != " + u); }
            return n;
        }

        /// <summary>S2b: it saw the ware lying in a store lately (a fresh sighting, no take missed there lately); within a scope (at
        /// the decision's tick) from the one-pass sightings.</summary>
        private bool SeenInStore(Ware w, long tick)
        {
            int s = tick == _p.Tick ? SeenStores(w) : -1;
            if (s < 0) return SeenInStoreScan(w, tick);
            bool r = s > 0;
            if (MemoCrossCheck) { MemoChecks++; bool u = SeenInStoreScan(w, tick); if (u != r) MemoMismatch("SeenInStore " + w + " " + r + " != " + u); }
            return r;
        }

        // ---------------------------------------------------------------- expected use by recipes
        /// <summary>(a) The inputs of recipes it knows whose output is worth making now: per made ware other than <paramref name="w"/>,
        /// the first of its recipes (producer order) that takes <paramref name="w"/>, is known and whose output is valued adds the
        /// units of <paramref name="w"/> it takes. Walks only the recipes that take the ware (<see cref="CatalogueMeans.UsersOf"/>,
        /// a catalogue index); the conditions are tested in the original order, so <see cref="Valued"/> is called exactly as before.</summary>
        private int RecipeUse(Ware w)
        {
            var users = Means.UsersOf(w);
            if (users == null) return RecipeUseScan(w);
            int u = 0;
            foreach (var ru in users)
                for (int i = 0; i < ru.Producers.Length; i++)
                {
                    if (!KnowsRecipe(ru.Producers[i].Recipe) || !Valued(ru.Made)) continue;
                    u += ru.Units[i];
                    break;
                }
            if (MemoCrossCheck)
            {
                // the scan may call Valued for wares the index skipped: its per-decision bits (which outlive the scope into planning)
                // and the PreserveChosen count are restored, so the check leaves no trace in the run
                MemoChecks++; long pc = PreserveChosen, gvAt = _gvAt; int gvActor = _gvActor; ulong gvKnown = _gvKnown, gvPos = _gvPositive;
                int s = RecipeUseScan(w);
                PreserveChosen = pc; _gvAt = gvAt; _gvActor = gvActor; _gvKnown = gvKnown; _gvPositive = gvPos;
                if (s != u) MemoMismatch("RecipeUse " + w + " " + u + " != " + s);
            }
            return u;
        }

        /// <summary>The original scan behind <see cref="RecipeUse"/> (every made ware and every producer).</summary>
        private int RecipeUseScan(Ware w)
        {
            int u = 0;
            foreach (var mw in Means.Made)
            {
                if (mw == w) continue;
                foreach (var pr in Means.Producers(mw))
                {
                    if (pr.Effect != EffectKind.RecipeWork || !Takes(pr.Recipe, w) || !KnowsRecipe(pr.Recipe) || !Valued(mw)) continue;
                    foreach (var q in pr.Recipe.Inputs) if (q.Ware == w) u += q.Count;
                    break;
                }
            }
            return u;
        }

        // ---------------------------------------------------------------- D18 lean foresight and kept food (ware-independent)
        private long _lfAt, _kfAt; private int _lfVal, _kfVal;

        /// <summary>D18: the extra portions it wants kept (memoised per scope: memory, <see cref="LeanReserve"/>).</summary>
        private int LeanForesight()
        {
            if (!Memo) return LeanForesightScan();
            if (_lfAt == _scope)
            {
                MemoHits++;
                if (MemoCrossCheck) { MemoChecks++; int u = LeanForesightScan(); if (u != _lfVal) MemoMismatch("LeanForesight " + _lfVal + " != " + u); }
                return _lfVal;
            }
            MemoMisses++;
            _lfVal = LeanForesightScan(); _lfAt = _scope;
            return _lfVal;
        }

        /// <summary>D18: portions of food that keeps it holds (memoised per scope: carry, memory, tick, store sightings).</summary>
        private int KeptFood()
        {
            if (!Memo) return KeptFoodScan();
            if (_kfAt == _scope)
            {
                MemoHits++;
                if (MemoCrossCheck) { MemoChecks++; int u = KeptFoodScan(); if (u != _kfVal) MemoMismatch("KeptFood " + _kfVal + " != " + u); }
                return _kfVal;
            }
            MemoMisses++;
            _kfVal = KeptFoodScan(); _kfAt = _scope;
            return _kfVal;
        }

        // ---------------------------------------------------------------- GoodValue
        private readonly long[] _gvAtS = new long[Wares.IdLimit];
        private readonly int[] _gvValS = new int[Wares.IdLimit];
        private readonly byte[] _gvPreserveS = new byte[Wares.IdLimit];

        /// <summary>Generic value of holding one more unit of a made ware (0: none now); memoised per scope and ware (the
        /// <see cref="PreserveChosen"/> count of the original computation is replayed on every hit).</summary>
        private int GoodValue(Ware w)
        {
            int k = (int)w;
            if (!Memo || k < 0 || k >= Wares.IdLimit) return GoodValueCore(w);
            if (_gvAtS[k] == _scope)
            {
                MemoHits++;
                int r = _gvValS[k];
                PreserveChosen += _gvPreserveS[k];
                if (MemoCrossCheck)
                {
                    MemoChecks++; long pc = PreserveChosen; int u; _bypass++;
                    try { u = GoodValueCore(w); } finally { _bypass--; }
                    long d = PreserveChosen - pc; PreserveChosen = pc;
                    if (u != r || d != _gvPreserveS[k]) MemoMismatch("GoodValue " + w + " " + r + " != " + u);
                }
                return r;
            }
            MemoMisses++;
            long before = PreserveChosen;
            int v = GoodValueCore(w);
            _gvAtS[k] = _scope; _gvValS[k] = v; _gvPreserveS[k] = (byte)(PreserveChosen - before);
            return v;
        }
    }
}
