using System.Collections.Generic;
using God.Sim.Learning;
using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// D14: <c>Brain.Kind = 3</c>, the heuristic reference brain: just another policy behind UN0's <see cref="IPrimitivePolicy"/>
    /// seam. It sees only what every brain sees (the person's Obs v1 percept and its slots, its own <see cref="BrainState"/>
    /// knowledge, and the memory it builds itself in a <see cref="HeuristicMind"/>) and acts only through the twelve primitive controls
    /// (decoded by the body, submitted to <c>Motor.Submit</c> under <c>Motor.Legal</c>). No world query, no path oracle, no
    /// coordinator, no build order, no professions. The only static data it reads is the generated catalogue
    /// (<see cref="CatalogueMeans"/>), the lattice geometry (how nodes neighbour each other: the body's sense of direction), the
    /// clock (day or night) and its own carry strength.
    /// <para>Per decision: judge the previous control's result (refusals become memory), perceive (memory of places, terrain and
    /// passability; own need rates), score candidate intentions by utility from needs, projected needs, possessions, known designs,
    /// perceived opportunities, risk, investment value and opportunity cost, weighted by personality (the current intention keeps a
    /// patience bonus: persistence and interruption), then plan backwards over catalogue data (need or outcome -> object or
    /// building -> design or recipe -> materials and facility -> interaction row) to a next step, and turn that step into one
    /// primitive control. Reference / mechanical evidence: never "learned" or "emergent".</para>
    /// </summary>
    public sealed partial class HeuristicPolicy : BrainPolicy
    {
        public const string KindLabel = "HEURISTIC";
        public override int Kind => BrainKind.Heuristic;
        public override string Label => KindLabel;

        /// <summary>The catalogue's means-ends tables (built once per policy from the generated catalogue).</summary>
        public readonly CatalogueMeans Means = new CatalogueMeans();
        /// <summary>S3 / D16.8: the minds live in the game state (saved, loaded, hashed); a policy without a unified state keeps its own.</summary>
        private readonly UnifiedState _local = new UnifiedState();
        private UnifiedState Minds => State?.Unification ?? _local;
        /// <summary>World-balance findings: every place the planner found an interaction impossible or not worthwhile (text -> times).</summary>
        public readonly SortedDictionary<string, int> Findings = new SortedDictionary<string, int>(System.StringComparer.Ordinal);
        /// <summary>Refused or failed results the brain observed for its own controls ("Use:Full" ...).</summary>
        public readonly SortedDictionary<string, int> Refused = new SortedDictionary<string, int>(System.StringComparer.Ordinal);
        /// <summary>D19 WP3 observer: USE refused Full, by the planned row's effect and the target's design ("Use:Full:Deposit BLD-006").</summary>
        public readonly SortedDictionary<string, int> RefusedFull = new SortedDictionary<string, int>(System.StringComparer.Ordinal);
        /// <summary>USE submissions by the planned row's first effect kind.</summary>
        public readonly int[] UsesByEffect = new int[64];
        public long PlanCalls, PlanExpansions;
        /// <summary>Bounded planning: at most this chain depth and this many candidate expansions per decision.</summary>
        public int MaxDepth = 3, MaxExpansions = 96;
        /// <summary>Decisions a person spends searching for a design's site before it gives the design up for a while (plus patience / 10).</summary>
        public int SearchBudget = 80;

        /// <summary>D18.6: experiment options for every personality seeded from now on (set by the experiment runner; default: none).</summary>
        public PersonalityOptions Personality;

        public HeuristicMind MindOf(int id) => Minds.MindOf(id);
        public IEnumerable<int> MindIds() { var l = new List<int>(); foreach (var x in Minds.HMinds) l.Add(x.Id); return l; }

        // ---- per-decision context ----
        /// <summary>D28 batch 3: the percept being decided on, read in place: the runtime's cell (<see cref="DecideIn"/>) or, for a
        /// caller with its own percept (<see cref="Decide"/>: the mixed policy, tests), a copy in <see cref="_ownCell"/>. Was a copy
        /// per decision (a bulk move with write barriers, about 7% at p1200).</summary>
        private ref readonly Percept _p => ref _pc.P;
        private PerceptCell _pc = new PerceptCell(); // a default percept until the first decision (as the old field)
        private PerceptCell _ownCell;
        private short[] _obs;
        private BrainState _b;
        private HeuristicMind _m;
        private NodeGrid _g;
        private int _expansions, _load, _cap, _used;
        private readonly Ware[] _carryWare = new Ware[ObsSchema.CarrySlots];
        private readonly int[] _carryCount = new int[ObsSchema.CarrySlots];
        private static readonly int ONeeds = ObsSchema.OffsetOf("needs"), OEnt = ObsSchema.OffsetOf("entities"), OCarry = ObsSchema.OffsetOf("carry"),
            OCells = ObsSchema.OffsetOf("cells"), OLast = ObsSchema.OffsetOf("last_result"), OOcc = ObsSchema.OffsetOf("occupying"), OHealth = ObsSchema.OffsetOf("health"),
            OEquipped = ObsSchema.OffsetOf("equipped");

        public override PrimitiveControl Decide(in Percept p, short[] obs, ref BrainState b, in ActMask m, ref Rng rng)
        {
            if (_ownCell == null) _ownCell = new PerceptCell();
            _ownCell.P = p;
            return DecideIn(_ownCell, obs, ref b, in m, ref rng);
        }

        /// <summary>D28 batch 3: <see cref="Decide"/> on the percept in <paramref name="cell"/>, read in place (nothing writes it during
        /// a decision). <see cref="BrainDecider"/> passes the runtime's cell, the very percept it would pass to Decide.</summary>
        public PrimitiveControl DecideIn(PerceptCell cell, short[] obs, ref BrainState b, in ActMask m, ref Rng rng)
        {
            LastMacs = 0;
            CloseScope(); // D28 WP2: no memo survives into another decision (a scope left open by an exception included)
            _pc = cell; _obs = obs; _b = b; _g = State.Territory.Grid;
            _m = Minds.MindOf(_p.Actor);
            if (_m == null)
            {
                _m = new HeuristicMind { Id = _p.Actor, P = HeuristicPersonality.Seed(obs, State.Rng.Fork("heuristic.personality", _p.Actor), Means.RawWares, in Personality) };
                _m.NewMaps(_g.Count); // D28 WP2: sparse; terrain -1, passable 0, visited 0 as before
                Minds.AddMind(_m);
            }
            _m.HashCheck = MemoCrossCheck;
            if (MemoCrossCheck && State != null) { if (State.Population != null) State.Population.LivingCheck = true; if (State.Unification != null) State.Unification.LookupCheck = true; } // D28 W3-1 cross-checks
            ReadCarry();
            Judge(_p.Tick);
            Perceive(_p.Tick);
            PerceivePeople(_p.Tick); // S3
            PerceiveHousing(_p.Tick); // S5
            PerceiveConflict(_p.Tick); // S5
            if (SiteNeeds) PerceiveSites(_p.Tick); // D26.3
            if (FoundOn) PerceiveCrowding(_p.Tick); // S6
            _recipeDesign = 0; _placeDesign = 0;
            var choice = InfantBody(in m) ? InfantChoice(in m, _p.Tick) : Choose(in m, ref rng); // S3: an infant's body only waits, sleeps or cries
            LastChoice = choice;
            var ctl = Body != null ? Body.Decode(State, in _p, in choice) : new PrimitiveControl { Control = (Prim)choice.Control, Actor = _p.Actor };
            PatchGesture(ref ctl); // S4: a gesture names its referents directly (a remote place, a design, a carried lot)
            PatchRecipe(ref ctl); // D25.16: a work USE names its recipe id directly
            PatchPlace(ref ctl); // R126: a placement USE names its design id directly (the design head has 32 options)
            return ctl;
        }

        // ================================================================ sensing (own percept only)

        private void ReadCarry()
        {
            _load = 0; _used = 0; _cap = Unified.CarryStrength(State); // S2b: the unified strength (R95 a)
            for (int k = 0; k < ObsSchema.CarrySlots; k++)
            {
                int o = OCarry + k * ObsSchema.CarryFields, cls = _obs[o];
                _carryWare[k] = cls != 0 ? CatalogueMeans.WareOfClass(cls) : Ware.None;
                _carryCount[k] = cls != 0 ? _obs[o + 1] : 0;
                if (cls != 0) { _used++; _load += _carryCount[k] * CatalogueMeans.Weight(_carryWare[k]); }
            }
        }

        private int CarrySlotOf(Ware w) { for (int k = 0; k < ObsSchema.CarrySlots; k++) if (_carryCount[k] > 0 && _carryWare[k] == w) return k; return -1; }
        private int Carried(Ware w) { int n = 0; for (int k = 0; k < ObsSchema.CarrySlots; k++) if (_carryWare[k] == w) n += _carryCount[k]; return n; }

        /// <summary>Units of <paramref name="w"/> that still fit (its own strength and hands).</summary>
        private int Room(Ware w)
        {
            int wt = CatalogueMeans.Weight(w);
            if (wt <= 0) wt = 1;
            // S2b / R95 (b): an object heavier than its strength is dragged: one, with empty hands
            if (wt > _cap && !Means.LedWares.Contains(w)) return _used == 0 && State.Tuning.Unification.UN5.DragStepPermille > 0 ? 1 : 0;
            if (_used >= ObsSchema.CarrySlots && CarrySlotOf(w) < 0) return 0;
            int free = _cap - _load;
            return free <= 0 ? 0 : free / wt;
        }

        /// <summary>S2b / R95 (d): ticks a store-content sighting is trusted (then the belief has decayed).</summary>
        public int StoreBeliefTicks = 3600;

        /// <summary>S2b: what it sees lying in a store within reach (its own percept), remembered with the tick.</summary>
        private static void SeeStore(ref HMemory x, in Percept p, int e, long tick)
        {
            if (p.EntityShows == null) return;
            int o = e * Percept.StoreShows;
            x.Show0 = p.EntityShows[o]; x.Show1 = p.EntityShows[o + 1]; x.Show2 = p.EntityShows[o + 2];
            x.ShowSeen = tick;
        }

        /// <summary>S2b: the TAKE slot (1-3) of ware <paramref name="w"/> in a store as last seen, while the sighting is fresh; 0 not seen there.</summary>
        private int SeenSlot(in HMemory x, Ware w, long tick)
        {
            if (w == Ware.None || x.ShowSeen <= 0 || !Reference && tick - x.ShowSeen > StoreBeliefTicks) return 0; // D30: a sighting stands until a later one (or a take there) contradicts it
            return x.Show0 == w ? 1 : x.Show1 == w ? 2 : x.Show2 == w ? 3 : 0;
        }

        /// <summary>S2b: the quantity-head option for <paramref name="count"/> units: the largest bucket not above it (0 = the whole lot).</summary>
        private static int QuantityOption(int count)
        {
            if (count <= 0) return 0;
            var q = Percept.QuantityBuckets;
            int best = 0;
            for (int i = 1; i < q.Count; i++) if (q[i] <= count) best = i;
            return best;
        }

        private int Need(NeedChannel c) => _obs[ONeeds + (int)c];

        /// <summary>The previous control's result (its own proprioception): refusals become place memory and physics knowledge.</summary>
        private void Judge(long tick)
        {
            var m = _m;
            if (m.LastControl == Prim.None) return;
            var st = (MotorStatus)_obs[OLast];
            if (Trace != null && st == MotorStatus.Accepted && m.LastControl == Prim.Use && m.LastRow != null && m.LastRow.Effects.Count > 0 && (m.LastEffect == EffectKind.CollectRaw || m.LastEffect == EffectKind.Plant))
                Trace(_p.Actor, "t" + tick + " DONE " + m.LastEffect + " " + (Ware)m.LastRow.Effects[0].A + " " + m.LastTargetKind + "#" + m.LastTargetId); // diagnostics only
            if (Trace != null && st == MotorStatus.Accepted && (m.LastControl == Prim.Take || m.LastControl == Prim.Use && m.LastEffect == EffectKind.Eat)) Trace(_p.Actor, "t" + tick + " DONE " + m.LastControl + " " + m.LastEffect + " src " + m.LastSource + " " + m.LastTargetKind + "#" + m.LastTargetId); // diagnostics only
            if (Reference && st == MotorStatus.Accepted && m.LastControl == Prim.Take && m.LastTargetKind == TargetKind.Building && MadeFood(m.LastSource))
                m.FedFrom[m.LastTargetId] = tick; // D30: made food came back from this store
            if (st != MotorStatus.Accepted)
            {
                m.Refusals++;
                string key = m.LastControl + ":" + st;
                if (Trace != null) Trace(_p.Actor, "t" + tick + " REFUSED " + key + " " + m.LastEffect + " " + m.LastTargetKind + "#" + m.LastTargetId + " src " + m.LastSource + (m.LastRow != null && m.LastRow.Effects.Count > 0 ? " w " + (Ware)m.LastRow.Effects[0].A : "")); // diagnostics only
                Refused[key] = Refused.TryGetValue(key, out int r) ? r + 1 : 1;
                if (m.LastControl == Prim.Use)
                {
                    if (m.LastTargetKind == TargetKind.Placement)
                    {
                        if (m.LastNodeTried >= 0) m.BadPlacement.Add(m.LastNodeTried);
                        if (HqOn && st == MotorStatus.BadSite && m.LastNodeTried >= 0 && (m.LastNodeTried == m.Frontier || RoadRules.EdgeAt(State, m.LastNodeTried) >= 0)) DropCorridorBelief(); // D25 WP2.1 (c)
                        if (HqOn && st == MotorStatus.Occupied && m.LastNodeTried >= 0) RoadOccupied(RoadRules.EdgeAt(State, m.LastNodeTried)); // D25 WP2.1 (c')
                        if (m.LastNodeTried >= 0 && m.LastNodeTried == m.Frontier && HqOn) { Finding("D20 HQ placement refused: " + st); m.FrontierAvoid = m.Frontier; m.Frontier = -1; FoundAbandoned++; } // D20: the vertex is not free after all (an HQ or HQ site it had not seen): choose again
                    }
                    else
                    {
                        int i = m.FindMem(m.LastTargetKind, m.LastTargetId);
                        if (st == MotorStatus.Full)
                        {
                            // D19 WP3 (c) observer: Use:Full split by the effect and the target's design (diagnostics, not state)
                            string fk = "Use:Full:" + m.LastEffect + (i >= 0 && (m.LastTargetKind == TargetKind.Building || m.LastTargetKind == TargetKind.Site) ? " " + CatId.Code((ushort)m.Memory[i].Class) : "");
                            RefusedFull[fk] = RefusedFull.TryGetValue(fk, out int rf) ? rf + 1 : 1;
                            if (StockAware && m.LastEffect == EffectKind.Deposit && m.LastSource != Ware.None) NoteStoreFull(m.LastTargetId, m.LastSource, tick); // (a)
                            if (StockAware && m.LastEffect == EffectKind.CollectRaw && i >= 0) NoteCollectFull(m.Memory[i], tick); // (a): the shelters near it are full
                            if (SiteMemo && m.LastEffect == EffectKind.Labour && m.LastTargetKind == TargetKind.Site) NoteLabourDone(m.LastTargetId, tick); // (d)
                            if (StockAware && HqOn && m.LastEffect == EffectKind.Contribute && m.LastTargetKind == TargetKind.Site && m.LastSource != Ware.None && i >= 0 && (m.Memory[i].Class == RoadRules.RoadDesign || m.Memory[i].Class == HqRules.HallDesign)) NoteStoreFull(-1 - m.LastTargetId, m.LastSource, tick); // D25 WP2.1: this road site holds enough of it (WP2b: an HQ site too)
                        }
                        if (i >= 0)
                        {
                            var e = m.Memory[i];
                            int rest = st == MotorStatus.Full ? 900 : st == MotorStatus.NotEnough ? 400 : st == MotorStatus.Blocked ? 900 : st == MotorStatus.Occupied ? 200
                                : st == MotorStatus.NoRoom ? 300 : st == MotorStatus.OutOfReach ? 0 : 600;
                            if (FieldBinTake && st == MotorStatus.Full && m.LastEffect == EffectKind.Harvest) rest = 0; // D28 batch 3: the remedy is at the field itself (take out of its bin)
                            if (DepositFood && st == MotorStatus.NotEnough && m.LastEffect == EffectKind.CollectRaw && m.LastRow != null && m.LastRow.Effects.Count > 0
                                && DepositFoodPer((ushort)m.LastRow.Effects[0].C) > 0 && !m.DepositHungry.ContainsKey(m.LastTargetId)
                                && !(Reference && i >= 0 && FedSeenNear((Ware)m.LastRow.Effects[0].A, m.Memory[i].Node, tick)))
                            { m.DepositHungry[m.LastTargetId] = tick; rest = 0; } // D28 batch 3 (slice 9): fed first, then collected
                            else if (Reference && st == MotorStatus.NotEnough && m.LastEffect == EffectKind.CollectRaw && m.LastRow != null && m.LastRow.Effects.Count > 0)
                                rest = Max(rest, RegrowTicks((ushort)m.LastRow.Effects[0].C)); // D30: picked bare: back when a unit has regrown, not sooner
                            if (m.LastTargetKind == TargetKind.ForagePlace && st == MotorStatus.NotEnough) { e.Empty = true; rest = BareRestTicks; } // D18.2: picked bare
                            e.AvoidUntil = tick + rest; e.LastRefusal = (byte)st;
                            if (st == MotorStatus.Invalid) m.Memory.RemoveAt(i); else m.Memory[i] = e;
                        }
                    }
                    if (st == MotorStatus.NoRoom && (m.LastEffect == EffectKind.CollectRaw || m.LastEffect == EffectKind.Herd)) Finding("CollectRaw refused NoRoom (the unit does not fit the carry)");
                }
                else if (HqOn && m.LastControl == Prim.Take && m.LastTargetKind == TargetKind.Lot)
                {
                    // D25 WP2b (B2): a ground lot it reached for and did not get: gone (forgotten) or not liftable now (avoided a while)
                    int i = m.FindMem(TargetKind.Lot, m.LastTargetId);
                    if (i >= 0) { if (st == MotorStatus.Invalid) m.Memory.RemoveAt(i); else { var e = m.Memory[i]; e.AvoidUntil = tick + 600; e.LastRefusal = (byte)st; m.Memory[i] = e; } }
                }
                else if (m.LastControl >= Prim.StepForward && m.LastControl <= Prim.StepRight && st == MotorStatus.Blocked && m.LastStepNode >= 0)
                {
                    m.Passable[m.LastStepNode] = 2; m.Path.Clear();
                }
            }
            else if (DepositFood && m.LastControl == Prim.Use && m.LastEffect == EffectKind.Deposit && m.DepositHungry.Count > 0 && Means.Foods.Contains(m.LastSource))
            { m.DepositHungry.Clear(); DepositFeeds++; } // D28 batch 3: a food put in a store while a deposit waited to be fed (collected next)
            else if (m.LastControl == Prim.Use && (m.LastEffect == EffectKind.CollectRaw || m.LastEffect == EffectKind.Herd))
            {
                if (DepositFood && m.DepositHungry.Count > 0) m.DepositHungry.Remove(m.LastTargetId); // D28 batch 3: collected (fed)
                int i = m.FindMem(m.LastTargetKind, m.LastTargetId);
                if (i >= 0) { var w = (int)CatalogueMeans.WareOfClass(m.Memory[i].Class); if (w >= 0 && w < m.CollectedOf.Length) m.CollectedOf[w]++; }
            }
            JudgeCombat(st);
            JudgeFrames(st, tick);
            JudgeCrops(st, tick); // R132
            JudgeSocial(st, tick); // S4
            JudgeHousing(st, tick); // S5
            m.LastControl = Prim.None;
        }

        private void Perceive(long tick)
        {
            var m = _m; var p = _p;
            int here = p.Node;
            if (here >= 0) { m.Passable[here] = 1; m.Visited[here] = tick + 1; }
            // the six cells (egocentric: cell k = direction facing + k)
            for (int k = 0; k < ObsSchema.Cells; k++)
            {
                int n = _g.Neighbour(here, (p.Facing + k) % 6);
                if (n < 0) continue;
                int o = OCells + k * ObsSchema.CellFields;
                if (SiteMemo && m.Terrain[n] < 0) m.TerrainKnown = (m.TerrainKnown + 1) & 0xFFFFF; // D19 WP3 (d)
                m.Terrain[n] = (sbyte)_obs[o + 1];
                if (_obs[o] != 0) m.Passable[n] = 1; else if (m.Passable[n] != 1 || _obs[o + 1] == 0) m.Passable[n] = 2;
            }
            // perceived entities: refresh or add
            int far = 0;
            for (int e = 0; e < p.EntityCount; e++)
            {
                var kind = Percept.TargetKindOf(p.EntityKind[e]);
                if (kind == TargetKind.Npc) continue;
                int cls = _obs[OEnt + e * ObsSchema.EntityFields];
                if (kind == TargetKind.Lot)
                {
                    if (HqOn && SiteMaterialClass(cls)) SeeGroundLot(p.EntityId[e], p.EntityNode[e], cls, tick); // D25 WP2b (B2)
                    continue;
                }
                int d = _obs[OEnt + e * ObsSchema.EntityFields + 2];
                if (d > far) far = d;
                int i = m.FindMem(kind, p.EntityId[e]);
                bool empty = kind == TargetKind.Building && d <= Reach.Store && (_obs[OEnt + e * ObsSchema.EntityFields + 3] & Percept.Bits.StoreHolds) == 0;
                // D18.2: a forage place seen bare is remembered bare and avoided until it may have regrown; seen bearing again, it is not
                bool bare = kind == TargetKind.ForagePlace && (_obs[OEnt + e * ObsSchema.EntityFields + 3] & Percept.Bits.Bare) != 0;
                int fac = p.EntityFaction != null ? p.EntityFaction[e] : 0; // D20: affiliation seen on a building or site
                if (i >= 0) { var x = m.Memory[i]; x.Seen = tick; x.Node = p.EntityNode[e]; x.Class = cls; x.Fac = fac; if (kind == TargetKind.Building && d <= Reach.Store) { x.Empty = empty; SeeStore(ref x, in p, e, tick); } if (kind == TargetKind.ForagePlace) SeeForage(ref x, bare, tick); m.Memory[i] = x; }
                else
                {
                    if (m.Memory.Count >= HeuristicMind.MemoryCap) Forget();
                    var x = new HMemory { Kind = kind, Id = p.EntityId[e], Node = p.EntityNode[e], Class = cls, Seen = tick, Empty = empty, Fac = fac };
                    if (kind == TargetKind.Building && d <= Reach.Store) SeeStore(ref x, in p, e, tick);
                    if (bare) SeeForage(ref x, true, tick);
                    m.Memory.Add(x);
                }
                if (kind == TargetKind.Building || kind == TargetKind.Site) m.Passable[p.EntityNode[e]] = kind == TargetKind.Building ? (byte)2 : m.Passable[p.EntityNode[e]];
            }
            // what should be in view but is not is gone (only while the 16 slots are not crowded)
            bool crowded = p.EntityCount >= ObsSchema.Entities;
            int sight = p.Sight > 0 ? p.Sight : 3;
            for (int i = m.Memory.Count - 1; i >= 0; i--)
            {
                var x = m.Memory[i];
                if (x.Seen == tick) continue;
                int d = _g.Distance(here, x.Node);
                if (d < sight && (!crowded || d < far)) m.Memory.RemoveAt(i);
            }
            // its own need rates (rising pressure per 1000 ticks, smoothed)
            if (m.LastTick >= 0 && tick > m.LastTick)
            {
                long dt = tick - m.LastTick;
                for (int c = 0; c < NeedChannels.Count; c++)
                {
                    int dv = _obs[ONeeds + c] - m.LastNeeds[c];
                    if (dv > 0) { int r = (int)(dv * 1000L / dt); m.Rate[c] = (m.Rate[c] * 7 + r) / 8; }
                }
            }
            for (int c = 0; c < NeedChannels.Count; c++) m.LastNeeds[c] = _obs[ONeeds + c];
            m.LastTick = tick;
        }

        private void Forget()
        {
            // S2: buildings and sites are landmarks (a settlement is known by them): the oldest other place is forgotten first
            var m = _m; int at = -1;
            for (int i = 0; i < m.Memory.Count; i++)
            {
                var k = m.Memory[i].Kind;
                if (k == TargetKind.Building || k == TargetKind.Site) continue;
                if (at < 0 || m.Memory[i].Seen < m.Memory[at].Seen) at = i;
            }
            if (at < 0) { at = 0; for (int i = 1; i < m.Memory.Count; i++) if (m.Memory[i].Seen < m.Memory[at].Seen) at = i; }
            m.Memory.RemoveAt(at);
        }

        private void Finding(string text) { Findings[text] = Findings.TryGetValue(text, out int n) ? n + 1 : 1; }

        // ================================================================ utility: choose an intention

        private struct Cand { public HGoal Goal; public int Arg, Score; }
        private readonly List<Cand> _cands = new List<Cand>();

        private static int ChannelWeight(NeedChannel c, in HeuristicPersonality p)
        {
            switch (c)
            {
                case NeedChannel.Thirst: return 1300;
                case NeedChannel.Hunger: return 1100;
                case NeedChannel.Energy: return 900;
                case NeedChannel.Warmth: return 500 + p.RiskAversion / 2;
                case NeedChannel.Comfort: return 250 + p.Patience / 10;
                // E1b (D16.4): the six needs unmasked; the body's survival needs stay first
                case NeedChannel.Safety: return 400 + p.RiskAversion / 2;
                case NeedChannel.Bladder: return 300;
                case NeedChannel.Social: return 150 + p.Sociability / 10;
                case NeedChannel.Fun: return 150 + p.Curiosity / 10;
                case NeedChannel.Hygiene: return 180;
                case NeedChannel.Room: return 150;
                default: return 250;
            }
        }

        /// <summary>D18 storage (off by default; a runner option): a person keeps processed food that keeps (no forage place: cooked fish,
        /// meat) beyond its hand reserve in a store it knows, and when hungry takes a food it saw lying in a store (its own fresh sighting)
        /// when that is nearer than foraging. Generic: any food, any store; no profession, no oracle.</summary>
        public bool Provision;

        /// <summary>D18 lean foresight (0 = off, today): once the person remembers a forage place it saw or found bare (its own
        /// experience, its memory's Empty mark), it wants this many more portions of a food that keeps (no forage place) than its hand
        /// reserve, counting what it carries and each store where it saw such food lately. Generic over foods; no calendar, no oracle.</summary>
        public int LeanReserve;

        /// <summary>D18: the extra portions it wants kept: <see cref="LeanReserve"/> while it remembers a bare forage place, else 0.</summary>
        private int LeanForesightScan()
        {
            if (LeanReserve <= 0) return 0;
            var mem = _m.Memory;
            for (int i = 0; i < mem.Count; i++) if (mem[i].Kind == TargetKind.ForagePlace && mem[i].Empty) return LeanReserve;
            return 0;
        }

        /// <summary>D18: portions of food that keeps it holds: carried, plus one per store where it saw such food lately.</summary>
        private int KeptFoodScan()
        {
            int n = 0; long tick = _p.Tick;
            foreach (var w in Means.Foods) if (HexTypes.ForageIndex(w) < 0) n += Carried(w);
            var mem = _m.Memory;
            for (int i = 0; i < mem.Count; i++)
            {
                var x = mem[i];
                if (x.Kind != TargetKind.Building) continue;
                foreach (var w in Means.Foods) if (HexTypes.ForageIndex(w) < 0 && SeenSlot(in x, w, tick) > 0) { n++; break; }
            }
            return n;
        }

        /// <summary>D18: the value of one more portion of a food that keeps while the kept food is below the hand reserve plus the
        /// foresight (0 otherwise, and always 0 with <see cref="LeanReserve"/> off).</summary>
        private int LeanValue(Ware w)
        {
            if (LeanReserve <= 0 || HexTypes.ForageIndex(w) >= 0 || !Means.Foods.Contains(w)) return 0;
            int extra = LeanForesight();
            if (extra <= 0) return 0;
            var o = InteractionBook.Default.OfWare(w);
            if (o == null || o.Nutrition <= 0) return 0;
            if (KeptFood() >= 1 + _m.P.RiskAversion / 400 + extra) return 0;
            return o.Nutrition / 2 + FoodBase;
        }

        /// <summary>D18 storage: the nearest store it saw <paramref name="w"/> lying in lately (not missed lately), as a TAKE step.</summary>
        private bool StoredFood(Ware w, out HPlanStep step)
        {
            step = default;
            long tick = _p.Tick; int best = int.MaxValue; bool found = false;
            var mem = _m.Memory;
            for (int i = 0; i < mem.Count; i++)
            {
                var x = mem[i];
                if (x.Kind != TargetKind.Building || x.AvoidUntil > tick) continue;
                int seen = SeenSlot(in x, w, tick);
                if (seen == 0) continue;
                if (_m.TakeMiss.TryGetValue(HeuristicMind.StoreKey(x.Id, w), out long miss) && miss > tick) continue;
                int c = _g.Distance(_p.Node, x.Node) * 7 + 10;
                if (c < best) { best = c; found = true; step = new HPlanStep { Kind = HStep.Take, TargetKind = TargetKind.Building, TargetId = x.Id, Node = x.Node, Mem = i, Source = w, Count = 1, Cost = c, Why = "take " + w + " from a store to eat" }; }
            }
            return found;
        }

        /// <summary>D18.2: how long a forage place seen or found bare is avoided (its own expectation of regrowth; one day). Only a finite
        /// world shows a bare place, so today's world never reads it.</summary>
        public int BareRestTicks = 1200;

        /// <summary>D18.2: a forage place seen bare is marked empty and avoided for <see cref="BareRestTicks"/> (seeing it still bare during
        /// the wait does not extend it; after it, it starts again); seen bearing again, the mark and the wait are dropped.</summary>
        private void SeeForage(ref HMemory x, bool bare, long tick)
        {
            if (bare) { x.Empty = true; if (x.AvoidUntil <= tick) x.AvoidUntil = tick + BareRestTicks; }
            else if (x.Empty) { x.Empty = false; x.AvoidUntil = 0; }
        }

        /// <summary>E1b survival gate (on by default): see <see cref="Choose"/>.</summary>
        public bool AmenityGate = true;
        /// <summary>E1b: the score a gated amenity may reach over the survival urgency (the survival candidate has +50 and each candidate a draw
        /// of up to 20, so 29 keeps it below; 49 let it through at the margin by the draw).</summary>
        public int AmenityBelow = 29;
        /// <summary>E1b: the needs the six unmasked channels added that are neither the body's survival nor its safety or bladder.</summary>
        private static bool Amenity(NeedChannel c) => c == NeedChannel.Social || c == NeedChannel.Fun || c == NeedChannel.Hygiene || c == NeedChannel.Room;
        /// <summary>D18 (0 = off, today): making goods (<see cref="WorkGoal"/>) ranks below thirst or hunger projected at or above this level (permille).</summary>
        public int SurvivalFirst;
        private static bool WorkGoal(HGoal g) => g == HGoal.Make || g == HGoal.Upgrade;
        private static bool Survival(NeedChannel c) => c == NeedChannel.Thirst || c == NeedChannel.Hunger || c == NeedChannel.Energy || c == NeedChannel.Warmth;

        /// <summary>The level from which a need becomes an intention (risk-averse people act earlier).</summary>
        private static int Trigger(NeedChannel c, in HeuristicPersonality p)
        {
            switch (c)
            {
                case NeedChannel.Thirst: return 330 - p.RiskAversion / 6;
                case NeedChannel.Hunger: return 360 - p.RiskAversion / 6;
                case NeedChannel.Energy: return 650 - p.RiskAversion / 10;
                default: return 450 - p.RiskAversion / 5;
            }
        }

        private BrainChoice Choose(in ActMask mask, ref Rng rng)
        {
            var m = _m; var P = m.P; long tick = _p.Tick;
            _cands.Clear();
            OpenScope(); // D28 WP2: scoring reads and does not change what the memoised functions read (HeuristicPolicy.Memo.cs)
            int maxUrg = 0, survUrg = 0, bodyUrg = 0, firstAmenity = _cands.Count;
            bool night = PopulationSystem.TimeOf(SimCalendar.Of(State), tick) == TimeOfDay.Night;
            int health = _obs[OHealth];
            _housing = HousingPressure(tick); // S5
            // ---- needs and projected needs ----
            for (int c = 0; c < NeedChannels.Count; c++)
            {
                var ch = (NeedChannel)c;
                int lv = Need(ch);
                if (lv <= 0 || !AnyMeans(c)) continue;
                int proj = lv + m.Rate[c] * 300 / 1000; // in about 300 ticks
                if (proj > 1000) proj = 1000;
                int trig = Trigger(ch, P);
                if (ch == NeedChannel.Energy && night) trig -= 200;
                if (proj < trig) continue;
                // D30 (reference): not acted on while one use of its means would be mostly wasted (a drink at thirst 1, again every 20
                // ticks, while hunger rose): the projection says it will press, not that relieving it now is worth anything
                if (Reference) { int per = ReliefPerUse(ch); if (per > 0 && lv * 4 < per) continue; }
                // WIP variant B (measured alone, not with the line above): the projection prepares, the felt need relieves; a need
                // under a quarter of its trigger is no intention to relieve it now. Individual 20/45 (+2, tools 3/3); community nut/fwt
                // 1.63 (from 1.87), made% 233 (from 359); settlement 1.56 (from 1.58), made% 78. Not kept: food per work fell.
                // if (Reference && lv * 4 < trig) continue;
                int urg = proj * proj / 1000 * ChannelWeight(ch, P) / 1000;
                if ((ch == NeedChannel.Thirst || ch == NeedChannel.Hunger) && health < 700) urg = urg * 3 / 2;
                // S1: a need is worth acting on as far as a known means relieves it per unit of time (generic over the catalogue rows):
                // sitting on a shelter floor for comfort (30 per 100 ticks) is worth less time than a drink, so it no longer outbids every investment
                int eff = ReliefEfficacy(ch);
                if (eff < 1000) urg = urg * eff / 1000;
                bool amenity = AmenityGate && Amenity(ch);
                if (!amenity && urg > maxUrg) maxUrg = urg;
                if (Survival(ch) && urg > survUrg) survUrg = urg;
                if (SurvivalFirst > 0 && (ch == NeedChannel.Thirst || ch == NeedChannel.Hunger) && proj >= SurvivalFirst && urg > bodyUrg) bodyUrg = urg; // D18 option
                _cands.Add(new Cand { Goal = HGoal.Relieve, Arg = c, Score = urg + 50 });
            }
            // E1b survival gate (D16.4): the amenities (Social, Fun, Hygiene, Room) are motivations of their own, but while a survival need is an
            // intention they rank below it, and they are no opportunity cost of care, company, food stocking or work
            if (AmenityGate)
                for (int i = firstAmenity; i < _cands.Count; i++)
                {
                    var c = _cands[i];
                    if (c.Goal != HGoal.Relieve || !Amenity((NeedChannel)c.Arg)) continue;
                    if (survUrg > 0 && c.Score > survUrg + AmenityBelow) { c.Score = survUrg + AmenityBelow; _cands[i] = c; }
                }
            int opportunity = maxUrg * 8 / 10;
            // ---- future food: a reserve in the hand ----
            if (Need(NeedChannel.Hunger) > 0 || _obs[ONeeds] > 0)
            {
                int food = 0;
                foreach (var w in Means.Foods) food += Carried(w);
                int want = 1 + P.RiskAversion / 400;
                if (KinFood && m.Ward != 0 && m.WardMine) want++; // D18 option: a portion kept for its own infant
                if (food < want) _cands.Add(new Cand { Goal = HGoal.StockFood, Score = 120 + P.RiskAversion / 5 + Need(NeedChannel.Hunger) / 4 - opportunity });
            }
            if (Reference) AddStockDrink(opportunity); // D30: a reserve of drink in a carried vessel
            // ---- D18 storage (off by default): processed food that keeps, beyond the hand reserve, goes to a store ----
            if (Provision)
            {
                int hand = 1 + P.RiskAversion / 400;
                foreach (var w in Means.Foods)
                    if (HexTypes.ForageIndex(w) < 0 && Carried(w) > hand) _cands.Add(new Cand { Goal = HGoal.Collect, Arg = (int)w, Score = 250 + P.RiskAversion / 10 + P.Patience / 20 - opportunity });
            }
            // ---- transport what it carries to a store ----
            foreach (var w in Means.RawWares)
                if (Carried(w) > 0 && !StackNeeds(w) && !KeepInHand(w)) _cands.Add(new Cand { Goal = HGoal.Collect, Arg = (int)w, Score = 300 + P.Patience / 10 - opportunity });
            if (Reference) AddPutAway(opportunity); // D30: a carried good of no use to it goes where food comes back from
            // ---- investment: build a known design ----
            foreach (var d in Means.Designs)
            {
                if (d.PlaceRow == null || !Knowledge.KnowsDesign(_b, d.Design)) continue;
                if (d.Rule == PlacementRule.Settlement) continue; // D20: an HQ is founded (crowding), not an investment
                if (d.Rule == PlacementRule.Road) continue; // D23: road planning is the brain's Slice 3 (a road serves founding, not this score)
                if (m.GaveUpUntil.TryGetValue(d.Design, out long gu) && gu > tick) continue;
                int v = InvestmentValue(d, night);
                if (v <= 0) continue;
                _cands.Add(new Cand { Goal = HGoal.Build, Arg = d.Design, Score = v * (500 + P.Patience) / 1000 - opportunity });
            }
            // ---- opportunity: collect a raw ware where a compatible store is known ----
            foreach (var w in Means.RawWares)
            {
                if (Carried(w) > 0) continue;
                int idx = (int)w;
                int v = 140 + P.PreferenceOf(w, Means.RawWares) / 4 + (idx < m.CollectedOf.Length && m.CollectedOf[idx] == 0 ? P.Curiosity / 5 : 0) + MaterialValue(w)
                    + (idx < m.CollectedOf.Length ? Min(PracticeValueCap, m.CollectedOf[idx] * 2) * (500 + P.Patience) / 1500 : 0); // S4 (H12): what it has done often goes faster (practice), so it is worth more to it
                if (!CollectableKnown(w)) continue;
                if (CollectNotWorth(w)) continue; // D19 WP3 (a): it would rot unused, or no store it knows has room
                _cands.Add(new Cand { Goal = HGoal.Collect, Arg = idx, Score = v - opportunity });
            }
            // ---- exploration (curiosity; necessity when water or food is unknown) ----
            int ex = P.Curiosity / 6;
            if (!KnowsMeans(NeedChannel.Thirst)) ex += 500;
            if (!KnowsMeans(NeedChannel.Hunger)) ex += 350;
            // S1: the search for an unseen source of a known design is an investment: it always pays the opportunity cost
            int search = SearchValue();
            _cands.Add(new Cand { Goal = HGoal.Explore, Score = ex >= 350 ? ex + search : ex + search - opportunity });
            _cands.Add(new Cand { Goal = HGoal.Rest, Score = 20 });
            // ---- P5: strike, take from others, retreat (generic utility over the percept; D15.5) ----
            AddCombat(opportunity);
            // ---- S2: make goods worth making, upgrade buildings (generic over the catalogue's recipes and levels) ----
            AddMake(opportunity, tick);
            // ---- R132: plant, tend and harvest at a known field (crops over days) ----
            AddCrops(opportunity);
            // ---- S5: housing pressure makes new sleeping places worth building ----
            AddHousing(opportunity, tick);
            // ---- S6: crowding makes a new place worth moving to ----
            if (FoundOn) AddFound(opportunity, tick);
            // ---- S3: company and care (sociability, nurturing, kinship) ----
            AddFamily(opportunity, tick);
            // ---- S4: telling, told places, exchange, promises, sharing ----
            AddSocial(opportunity, tick);
            // ---- persistence: the current intention keeps a patience bonus ----
            for (int i = 0; i < _cands.Count; i++)
            {
                var c = _cands[i];
                if (c.Goal == m.Goal && c.Arg == m.GoalArg) { c.Score += 40 + P.Patience / 5; _cands[i] = c; }
                // S2: an interrupted multi-step intention keeps the value of what was already done for it (sunk progress)
                if (m.Stack.Count > 0 && c.Goal == m.StackGoal && c.Arg == m.StackArg) { c = _cands[i]; c.Score += CommitBonus + P.Patience / 4 + (m.Stack.Count > 1 ? 40 : 0); _cands[i] = c; }
                // one exploration draw per candidate (always made, so the stream never shifts): small noise
                c = _cands[i]; c.Score += rng.NextInt(21); _cands[i] = c;
            }
            // D18 option (off by default): making goods ranks below thirst or hunger projected at or above SurvivalFirst (permille),
            // its commitment and persistence bonuses included; the work keeps its stack and resumes once the need is relieved
            if (bodyUrg > 0)
                for (int i = 0; i < _cands.Count; i++)
                {
                    var c = _cands[i];
                    if (!WorkGoal(c.Goal) || c.Score <= bodyUrg + AmenityBelow) continue;
                    c.Score = bodyUrg + AmenityBelow; _cands[i] = c;
                }
            CloseScope(); // D28 WP2: planning changes the stack and memory
            _cands.Sort((a, b) => a.Score != b.Score ? b.Score.CompareTo(a.Score) : a.Goal != b.Goal ? a.Goal.CompareTo(b.Goal) : a.Arg.CompareTo(b.Arg));
            // ---- plan the best feasible intention ----
            _expansions = 0; PlanCalls++;
            for (int i = 0; i < _cands.Count && i < 8; i++)
            {
                var c = _cands[i];
                _stepFrame = -1;
                if (!PlanGoal(c.Goal, c.Arg, out var step)) { if (Trace != null) TraceFail(c, tick); NeedToMake(i); continue; } // D30: making is the means of a need it cannot meet directly
                if (Trace != null) TraceChoice(c, in step, tick);
                m.LastFrame = _stepFrame;
                if (m.Goal != c.Goal || m.GoalArg != c.Arg) { m.Goal = c.Goal; m.GoalArg = c.Arg; m.GoalSince = tick; }
                m.GoalScore = c.Score; m.Step = step;
                if ((int)c.Goal < m.GoalDecisions.Length) m.GoalDecisions[(int)c.Goal]++;
                PlanExpansions += _expansions;
                return Execute(step, in mask, ref rng);
            }
            PlanExpansions += _expansions;
            m.Goal = HGoal.Rest; m.GoalArg = 0;
            return Remember(BrainChoice.Of(ActMask.Allows(mask.Control, (int)Prim.Wait) ? Prim.Wait : Prim.TurnRight));
        }

        /// <summary>Diagnostics only (<see cref="Trace"/> set): a candidate the planner could not plan.</summary>
        private void TraceFail(in Cand c, long tick)
        {
            Trace(_p.Actor, "t" + tick + " NOPLAN " + c.Goal + ":" + c.Arg + " score " + c.Score);
        }

        /// <summary>Diagnostics only (<see cref="Trace"/> set): the chosen intention, the survival needs, the stack and the top candidates.
        /// Reads state only (no Rng, no mutation), so a traced run's hash equals an untraced one's.</summary>
        private void TraceChoice(in Cand c, in HPlanStep step, long tick)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append('t').Append(tick).Append(" CHOOSE ").Append(c.Goal).Append(':').Append(c.Arg).Append(" score ").Append(c.Score)
              .Append(" step ").Append(step.Kind).Append(" n").Append(step.Node).Append(" '").Append(step.Why).Append("'")
              .Append(" | th ").Append(Need(NeedChannel.Thirst)).Append(" hu ").Append(Need(NeedChannel.Hunger)).Append(" en ").Append(Need(NeedChannel.Energy))
              .Append(" hp ").Append(_obs[OHealth]).Append(" node ").Append(_p.Node)
              .Append(" rate th ").Append(_m.Rate[(int)NeedChannel.Thirst]).Append(" eff ").Append(ReliefEfficacy(NeedChannel.Thirst))
              .Append(" stack ").Append(_m.StackGoal).Append(':').Append(_m.StackArg).Append('x').Append(_m.Stack.Count).Append(" |");
            for (int i = 0; i < _cands.Count && i < 6; i++) sb.Append(' ').Append(_cands[i].Goal).Append(':').Append(_cands[i].Arg).Append('=').Append(_cands[i].Score);
            if (step.Kind == HStep.UseEntity)
            {
                int slot = -1, far = 0;
                for (int e = 0; e < _p.EntityCount; e++)
                {
                    int d = _g.Distance(_p.Node, _p.EntityNode[e]); if (d > far) far = d;
                    if (Percept.TargetKindOf(_p.EntityKind[e]) == step.TargetKind && _p.EntityId[e] == step.TargetId) slot = e;
                }
                sb.Append(" | target ").Append(step.TargetKind).Append('#').Append(step.TargetId).Append(" dist ").Append(_g.Distance(_p.Node, step.Node))
                  .Append(" inview ").Append(slot).Append(" ents ").Append(_p.EntityCount).Append(" far ").Append(far).Append(" facing ").Append(_p.Facing).Append(" [");
                for (int e = 0; e < _p.EntityCount; e++) sb.Append(_p.EntityKind[e]).Append('@').Append(_g.Distance(_p.Node, _p.EntityNode[e])).Append(' ');
                sb.Append(']');
            }
            Trace(_p.Actor, sb.ToString());
        }

        /// <summary>E1b: the cost (ticks-equivalent) per person in view of relieving oneself where one stands (plus reciprocity / 10).</summary>
        public int OutdoorCostBase = 20;

        /// <summary>E1b: persons in the percept's entity slots (the people who would be near).</summary>
        private int PersonsInView()
        {
            int n = 0;
            for (int e = 0; e < _p.EntityCount; e++) if (Percept.TargetKindOf(_p.EntityKind[e]) == TargetKind.Npc && _g.Distance(_p.Node, _p.EntityNode[e]) <= 3) n++;
            return n;
        }

        /// <summary>S4 (H12): the most a person's own record of collecting a ware adds to the value of collecting it again (its practice makes it faster).</summary>
        public int PracticeValueCap = 100;
        /// <summary>Relief rate (per 100 ticks of the means' own row) from which a known means counts as fully effective.</summary>
        public int ReliefRateFull = 100;
        /// <summary>Weight (permille) of the value of information for an unseen source of a known design.</summary>
        public int SearchPermille = 0;

        /// <summary>S1: how effective the best known means of a need is, permille (generic over the catalogue rows): relief per 100 ticks
        /// of the row (a one-shot relief over its row ticks, a periodic relief per period), against <see cref="ReliefRateFull"/>. A body
        /// control (sleep) or a need with no known means counts in full (searching for a means is the planner's job).</summary>
        /// <summary>D30: the largest relief one use of a known means of the need gives (0 none known).</summary>
        private int ReliefPerUse(NeedChannel ch)
        {
            int best = 0;
            foreach (var nm in Means.ByNeed[(int)ch])
            {
                if (Off(nm)) continue;
                bool known = nm.Kind == TargetKind.None || nm.Kind == TargetKind.Self ? nm.Source == Ware.None || Carried(nm.Source) > 0 : Known(nm.Kind, nm.Cat) >= 0;
                if (known && nm.Amount > best) best = nm.Amount;
            }
            return best;
        }

        private int ReliefEfficacy(NeedChannel ch)
        {
            int best = -1;
            foreach (var nm in Means.ByNeed[(int)ch])
            {
                if (Off(nm)) continue;
                bool known;
                if (nm.Kind == TargetKind.None) known = true;
                else if (nm.Kind == TargetKind.Self)
                {
                    known = nm.Source == Ware.None || Carried(nm.Source) > 0; // E1b: an empty-hand Self row needs nothing
                    if (!known) foreach (var pr in Means.Producers(nm.Source)) if (Known(pr.Kind, pr.Cat) >= 0) { known = true; break; }
                }
                else known = Known(nm.Kind, nm.Cat) >= 0;
                if (!known) continue;
                int ticks = nm.Row != null && nm.Row.Ticks > 0 ? nm.Row.Ticks : 0;
                long el = ticks == 0 ? 1000 : (long)nm.Amount * 100 * 1000 / ((long)ticks * ReliefRateFull);
                int e = el > 1000 ? 1000 : (int)el;
                if (e > best) best = e;
            }
            return best < 0 ? 1000 : best;
        }

        /// <summary>Investment value of building a design: the need reliefs its occupancy offers the person, the collection it makes possible, minus what is already known to exist.</summary>
        private int InvestmentValue(DesignMeans d, bool night)
        {
            var m = _m;
            // already built or begun nearby (known to this person): continuing a begun site is worth its sunk labour
            bool built = false, site = false;
            foreach (var x in m.Memory)
            {
                if (x.Class != d.Design) continue;
                if (x.Kind == TargetKind.Building && _g.Distance(_p.Node, x.Node) <= 12) built = true;
                if (x.Kind == TargetKind.Site && x.AvoidUntil <= _p.Tick && _g.Distance(_p.Node, x.Node) <= 10) site = true;
            }
            if (built) return 0;
            int v = 0;
            foreach (var o in d.Occupy) if (_obs[ONeeds + (int)o.Channel] > 0 || m.Rate[(int)o.Channel] > 0) v += o.Amount;
            if (d.Collects != Ware.None)
            {
                bool carriable = CatalogueMeans.Weight(d.Collects) <= _cap || Means.LedWares.Contains(d.Collects); // P1: a led animal walks
                if (!carriable) Finding("Build " + CatId.Code(d.Design) + ": its collected ware " + d.Collects + " weighs " + CatalogueMeans.Weight(d.Collects) + ", more than a person carries (" + _cap + "): collection impossible, shelter value only");
                else if (!(StockAware && WouldRot(d.Collects))) v += 120 + m.P.PreferenceOf(d.Collects, Means.RawWares) / 4 + MaterialValue(d.Collects); // D19 WP3 (a): not for a ware that would rot unused
                // a raw node of its ware must be known to place it next to
                if (!RawKnown(d.Collects)) return site ? 200 : 0;
            }
            if (d.Materials.Count > 0) v -= 60 * d.Materials.Count;
            return site ? v + 250 : v;
        }

        /// <summary>
        /// S1: the value of information (generic over the catalogue): a known design that collects a ware whose source this person has
        /// never seen is worth part of its investment value as a reason to look around. The best such design counts, scaled by curiosity.
        /// </summary>
        private int SearchValue()
        {
            int best = 0;
            foreach (var d in Means.Designs)
            {
                if (d.Collects == Ware.None || d.PlaceRow == null || !Knowledge.KnowsDesign(_b, d.Design) || RawKnown(d.Collects)) continue;
                bool carriable = CatalogueMeans.Weight(d.Collects) <= _cap || Means.LedWares.Contains(d.Collects);
                if (!carriable) continue;
                int v = 120 + _m.P.PreferenceOf(d.Collects, Means.RawWares) / 4 + MaterialValue(d.Collects);
                if (v > best) best = v;
            }
            return best * SearchPermille * (200 + _m.P.Curiosity) / 2000000;
        }

        /// <summary>A ware is worth more when a known design asks for it at any level (investment value).</summary>
        private int MaterialValue(Ware w)
        {
            // D28 WP2: the catalogue's (design, levels asking for the ware) pairs, indexed once; the same sum as the scan below
            var pairs = Means.MaterialDesigns(w);
            if (pairs != null)
            {
                int s = 0;
                for (int i = 0; i < pairs.Length; i += 2) if (Knowledge.KnowsDesign(_b, (ushort)pairs[i])) s += 15 * pairs[i + 1];
                s = s > 60 ? 60 : s;
                if (MemoCrossCheck) { MemoChecks++; int u = MaterialValueScan(w); if (u != s) MemoMismatch("MaterialValue " + w + " " + s + " != " + u); }
                return s;
            }
            return MaterialValueScan(w);
        }

        private int MaterialValueScan(Ware w)
        {
            int v = 0;
            foreach (var b in Catalogue.Buildings)
            {
                if (!Knowledge.KnowsDesign(_b, b.CatId)) continue;
                foreach (var l in b.Levels) foreach (var q in l.Materials) if (q.Ware == w) { v += 15; break; }
            }
            return v > 60 ? 60 : v;
        }

        private bool RawKnown(Ware w)
        {
            int cls = CatalogueMeans.ClassOfWare(w);
            foreach (var x in _m.Memory) if (x.Kind == TargetKind.RawNode && x.Class == cls) return true;
            return ToldRaw(w); // S4: a source it was told of counts as known (it goes to see it)
        }

        private bool CollectableKnown(Ware w)
        {
            foreach (var pr in Means.Producers(w))
            {
                if (pr.Effect != EffectKind.CollectRaw) continue;
                foreach (var x in _m.Memory)
                {
                    if (x.Kind != TargetKind.RawNode || x.Class != pr.Cat || x.AvoidUntil > _p.Tick) continue;
                    if (BuildingNear(pr.NeedsBuilding, x.Node, pr.Radius) >= 0) return true;
                }
            }
            return false;
        }

        /// <summary>D26: a means row switched off in this world (the bare-hands rows with <c>D26.BareRows</c> 0) is not a means.</summary>
        private bool Off(NeedMeans nm) => nm.Row != null && PrimitiveRows.Off(State, nm.Row);

        private bool AnyMeans(int c)
        {
            foreach (var nm in Means.ByNeed[c]) if (!Off(nm)) return true;
            return false;
        }

        private bool KnowsMeans(NeedChannel c)
        {
            foreach (var nm in Means.ByNeed[(int)c])
            {
                if (Off(nm)) continue;
                if (nm.Kind == TargetKind.None) return true;
                if (nm.Kind == TargetKind.Self) { if (nm.Source == Ware.None || Carried(nm.Source) > 0) return true; foreach (var pr in Means.Producers(nm.Source)) if (Known(pr.Kind, pr.Cat) >= 0) return true; continue; }
                if (Known(nm.Kind, nm.Cat) >= 0) return true;
            }
            return false;
        }

        /// <summary>The nearest remembered, not avoided entity of a target kind and catalogue id (water: fresh only).</summary>
        private int Known(TargetKind kind, ushort cat)
        {
            int best = -1, bd = int.MaxValue;
            var mem = _m.Memory;
            for (int i = 0; i < mem.Count; i++)
            {
                var x = mem[i];
                if (x.Kind != kind || CatOf(x) != cat || x.AvoidUntil > _p.Tick) continue;
                int d = _g.Distance(_p.Node, x.Node);
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        /// <summary>The catalogue id a remembered entity resolves to (a fresh water point: the Water object; salt water: none).</summary>
        private int CatOf(in HMemory x)
        {
            if (x.Kind == TargetKind.WaterPoint) return x.Class == Percept.ClassFreshWater ? Means.WaterCat : 0;
            return x.Class;
        }

        private int BuildingNear(ushort design, int node, int radius)
        {
            var mem = _m.Memory;
            for (int i = 0; i < mem.Count; i++)
            {
                var x = mem[i];
                if (x.Kind == TargetKind.Building && x.Class == design && x.AvoidUntil <= _p.Tick && _g.Distance(x.Node, node) <= radius) return i;
            }
            return -1;
        }

        // ================================================================ backward planning over catalogue data

        private bool PlanGoal(HGoal goal, int arg, out HPlanStep step)
        {
            step = default;
            switch (goal)
            {
                case HGoal.Relieve: return PlanNeed((NeedChannel)arg, 0, out step);
                case HGoal.StockFood:
                {
                    if (arg > 0) return PlanStockDrink(arg - 1, out step); // D30
                    bool ok = false; var best = default(HPlanStep);
                    foreach (var w in Means.ForageFoods)
                        if (PlanWare(w, 1, out var s) && (!ok || s.Cost < best.Cost)) { ok = true; best = s; }
                    step = best; return ok;
                }
                case HGoal.Build:
                    // E1: a design whose material only a recipe makes (planks) is built through the goal stack, which plans the recipe
                    // (S5 found the one-step build planner cannot); a stack already begun for it continues there
                    if (_m.StackGoal == HGoal.Build && _m.StackArg == arg && _m.Stack.Count > 0) return PlanStack(goal, arg, out step);
                    if (PlanBuild((ushort)arg, -1, 0, out step)) return true;
                    return NeedsMadeMaterial((ushort)arg) && PlanStack(goal, arg, out step);
                case HGoal.Collect:
                {
                    var w = (Ware)arg;
                    if (Carried(w) > 0) return Reference && NoOwnUse(w) ? PlanPutAway(w, out step) : PlanDeposit(w, out step);
                    if (!PlanWare(w, 0, out step)) return false;
                    if (step.Effect == EffectKind.CollectRaw || step.Effect == EffectKind.Herd) return true;
                    // P1 / R90.1: a led animal first needs empty hands (set down, or deposit a carried raw ware)
                    return Means.LedWares.Contains(w) && (step.Kind == HStep.Drop || step.Effect == EffectKind.Deposit);
                }
                case HGoal.Explore: step = new HPlanStep { Kind = HStep.Explore, Node = -1, Why = "explore" }; return true;
                case HGoal.Rest: step = new HPlanStep { Kind = HStep.Wait, Why = "rest" }; return true;
                case HGoal.Strike: case HGoal.TakeStore: case HGoal.TakeCarry: case HGoal.Retreat: return PlanCombat(goal, arg, out step);
                case HGoal.Make: case HGoal.Upgrade: case HGoal.House: return PlanStack(goal, arg, out step);
                case HGoal.Found: return PlanFound(arg, out step);
                case HGoal.Crop: return PlanCrop(arg, out step);
                case HGoal.Accompany: case HGoal.Care: return PlanFamily(goal, arg, out step);
                case HGoal.Tell: case HGoal.Visit: case HGoal.Trade: case HGoal.Fulfil: case HGoal.Share: return PlanSocial(goal, arg, out step);
                case HGoal.Dispute: case HGoal.Defend: return PlanConflict(goal, arg, out step);
            }
            return false;
        }

        /// <summary>E1: a level-1 material of the design has no producer but a recipe (the one-step planner cannot obtain it).</summary>
        private bool NeedsMadeMaterial(ushort design)
        {
            var d = Means.Design(design);
            if (d == null) return false;
            foreach (var q in d.Materials)
            {
                bool made = false, other = false;
                foreach (var pr in Means.Producers(q.Ware)) { if (pr.Effect == EffectKind.RecipeWork) made = true; else other = true; }
                if (made && !other) return true;
            }
            return false;
        }

        /// <summary>Need -> the means rows that relieve it -> (eat: the food ware -> its producers) / (a target: remembered one, else a building design it knows, else search).</summary>
        private bool PlanNeed(NeedChannel ch, int depth, out HPlanStep step)
        {
            step = default;
            int lv = Need(ch);
            bool found = false; long bestScore = long.MinValue;
            var makeW = Ware.None; long makeScore = long.MinValue;
            long madeKey = long.MinValue; var madeStep = default(HPlanStep); // D30: carried made food or drink, used first
            foreach (var nm in Means.ByNeed[(int)ch])
            {
                if (Off(nm)) continue;
                if (++_expansions > MaxExpansions) break;
                HPlanStep s; int gain = nm.Periodic ? Min(lv, nm.Amount * 4) : Min(lv, nm.Amount);
                if (nm.Kind == TargetKind.None)
                {
                    // SLEEP (body control): in a known shelter that relieves Energy when one is near, else where it stands
                    if (_obs[OOcc] == 0)
                    {
                        int sh = ShelterByBond(_p.Tick); // S3: beside its company
                        if (sh < 0 && MateHome > 0 && PopulationSystem.TimeOf(SimCalendar.Of(State), _p.Tick) != TimeOfDay.Day) sh = ShelterByMate(_p.Tick); // D18 option: back to where its company sleeps
                        if (sh < 0) sh = NearestOccupy(NeedChannel.Energy, _m.Ward != 0 && _m.WardMine || PopulationSystem.TimeOf(SimCalendar.Of(State), _p.Tick) != TimeOfDay.Day ? ShelterWalkNight : 6); // S3: with its infant it walks further to a roof
                        if (sh >= 0)
                        {
                            var x = _m.Memory[sh];
                            var row = OccupyRow((ushort)x.Class);
                            s = UseOf(sh, row, Ware.None, _g.Distance(_p.Node, x.Node) * 7 + 20, depth, "go to shelter to sleep");
                            if (Better(gain + 300, s.Cost, ref bestScore)) { step = s; found = true; }
                            continue;
                        }
                    }
                    s = new HPlanStep { Kind = HStep.Sleep, Cost = 1, Depth = depth, Why = "sleep" };
                    if (Better(gain, s.Cost, ref bestScore)) { step = s; found = true; }
                    continue;
                }
                if (nm.Kind == TargetKind.Self && nm.Source == Ware.None)
                {
                    // E1b: a relief needing only the body (relieving oneself outdoors): it costs its time and what the persons in view
                    // would suffer from it, weighed by reciprocity (a latrine it knows is then the better means)
                    // D26: a bare-hands play or rest costs only its time (rest needs soft ground where it stands)
                    bool relieve = nm.Row.Effects[0].Kind == EffectKind.Relieve;
                    if (!relieve && nm.Row.Effects[0].Kind == EffectKind.NeedRelief && !PrimitiveRows.SoftGround(State, _p.Node)) continue;
                    s = new HPlanStep { Kind = HStep.UseSelf, Row = nm.Row, Source = Ware.None, Effect = nm.Row.Effects[0].Kind, Cost = nm.Row.Ticks + (relieve ? PersonsInView() * (OutdoorCostBase + _m.P.Reciprocity / 10) : 0), Depth = depth, Why = "relieve " + ch + " where it stands" };
                    if (Better(gain, s.Cost, ref bestScore)) { step = s; found = true; }
                    continue;
                }
                if (nm.Kind == TargetKind.Self)
                {
                    int slot = CarrySlotOf(nm.Source);
                    if (slot < 0 && depth == 0 && Reusable(nm.Row.Effects[0].Kind) && MakeRoute(nm.Source, out int mc))
                    {
                        // E1b: a good its use leaves in the hand (a toy, an ornament) that the person can make: making it is a means of
                        // the need (the goal stack plans the recipe; afterwards the good relieves the need again and again)
                        long sc = (long)gain * 1000 / (mc + 50);
                        if (sc > makeScore) { makeScore = sc; makeW = nm.Source; }
                        continue;
                    }
                    if (slot >= 0)
                    {
                        s = new HPlanStep { Kind = HStep.UseSelf, Row = nm.Row, Source = nm.Source, Effect = nm.Row.Effects[0].Kind, Cost = nm.Row.Ticks, Depth = depth, Why = "use " + nm.Source + " for " + ch };
                        if (Reference) NoteCarriedMade(nm, lv, s, ref madeKey, ref madeStep);
                    }
                    else if (Provision && ch == NeedChannel.Hunger && StoredFood(nm.Source, out var sf) && (depth >= MaxDepth || !PlanWare(nm.Source, depth + 1, out s) || sf.Cost < s.Cost)) s = sf; // D18: food it saw in a store
                    else if (depth >= MaxDepth || !PlanWare(nm.Source, depth + 1, out s)) continue;
                    if (Better(gain, s.Cost, ref bestScore)) { step = s; found = true; }
                    continue;
                }
                int k = Known(nm.Kind, nm.Cat);
                if (k >= 0)
                {
                    s = UseOf(k, nm.Row, Ware.None, _g.Distance(_p.Node, _m.Memory[k].Node) * 7 + nm.Row.Ticks, depth, "relieve " + ch);
                    if (Better(gain, s.Cost, ref bestScore)) { step = s; found = true; }
                }
                else if (nm.Kind == TargetKind.Building && depth < MaxDepth && Knowledge.KnowsDesign(_b, nm.Cat) && ch != NeedChannel.Thirst && ch != NeedChannel.Hunger)
                {
                    // a building that would relieve it: building one is an investment (scored as Build), not an urgent relief
                    continue;
                }
                else if (ToldFor(nm.Cat) is int tf && tf >= 0)
                {
                    // S4: a place it was told of: go and see it
                    var tp = _m.Told[tf];
                    s = new HPlanStep { Kind = HStep.Explore, Node = tp.Node, Cost = _g.Distance(_p.Node, tp.Node) * 7 + 60, Depth = depth, Why = "go to a told place for " + ch };
                    if (Better(gain / 2, s.Cost, ref bestScore)) { step = s; found = true; }
                }
                else
                {
                    s = new HPlanStep { Kind = HStep.Explore, Node = -1, Cost = 600, Depth = depth, Why = "search for " + ch };
                    if (Better(gain / 3, s.Cost, ref bestScore)) { step = s; found = true; }
                }
            }
            if (Reference) CarriedMadeSide(ch, lv, depth, ref madeKey, ref madeStep);
            if (madeKey != long.MinValue) { step = madeStep; return true; }
            if (makeW != Ware.None && makeScore > bestScore)
            {
                var kept = step;
                if (PlanStack(HGoal.Make, (int)makeW, out step)) return true;
                step = kept;
            }
            return found;
        }

        /// <summary>E1b: a use that leaves its source in the hand (play, a need relief; eating and treating use it up).</summary>
        private static bool Reusable(EffectKind k) => k == EffectKind.Play || k == EffectKind.NeedRelief;

        /// <summary>E1b: the person can make the ware (a stack begun for it, or a known recipe at a reachable station whose inputs it knows
        /// of, not given up lately); <paramref name="cost"/> estimates the work in ticks (the walk, the labour, each input to fetch).</summary>
        private bool MakeRoute(Ware w, out int cost)
        {
            cost = int.MaxValue;
            if (_m.MakeGaveUp.TryGetValue((int)w, out long gu) && gu > _p.Tick) return false;
            if (_m.StackGoal == HGoal.Make && _m.StackArg == (int)w && _m.Stack.Count > 0) { cost = MakeRouteBegun; return true; }
            foreach (var pr in Means.Producers(w))
            {
                if (pr.Effect != EffectKind.RecipeWork || !KnowsRecipe(pr.Recipe) || !StationReachable(pr.Cat) || !InputsKnown(pr.Recipe, 0)) continue;
                int k = Known(TargetKind.Building, pr.Cat);
                int c = (k >= 0 ? _g.Distance(_p.Node, _m.Memory[k].Node) * 7 : MakeRouteBuild) + pr.Recipe.LabourTicks;
                foreach (var q in pr.Recipe.Inputs) { int miss = q.Count - Carried(q.Ware); if (miss > 0) c += miss * MakeRouteInput; }
                if (c < cost) cost = c;
            }
            return cost != int.MaxValue;
        }

        /// <summary>E1b: the estimated ticks of a make route: a begun stack, a station still to build, each input still to fetch.</summary>
        public int MakeRouteBegun = 50, MakeRouteBuild = 1000, MakeRouteInput = 100;

        private static int Min(int a, int b) => a < b ? a : b;

        private static bool Better(int gain, int cost, ref long best)
        {
            long sc = (long)gain * 1000 / (cost + 50);
            if (sc <= best) return false;
            best = sc; return true;
        }

        private int NearestOccupy(NeedChannel ch, int within)
        {
            int best = -1, bd = within + 1;
            var mem = _m.Memory;
            for (int i = 0; i < mem.Count; i++)
            {
                var x = mem[i];
                if (x.Kind != TargetKind.Building || x.AvoidUntil > _p.Tick) continue;
                var row = OccupyRow((ushort)x.Class);
                if (row == null || !Relieves(row, ch)) continue;
                int d = _g.Distance(_p.Node, x.Node) - (ch == NeedChannel.Energy ? HomeBias(x.Node) : 0); // S6: a roof where it lives is nearer
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        private InteractionDef OccupyRow(ushort cat)
        {
            var d = Means.Design(cat);
            return d != null && d.Occupy.Count > 0 ? d.Occupy[0].Row : null;
        }

        private static bool Relieves(InteractionDef row, NeedChannel ch)
        {
            foreach (var e in row.Effects) if (e.Kind == EffectKind.NeedRelief && e.A == (int)ch) return true;
            return false;
        }

        private HPlanStep UseOf(int mem, InteractionDef row, Ware source, int cost, int depth, string why)
        {
            var x = _m.Memory[mem];
            return new HPlanStep { Kind = HStep.UseEntity, Mem = mem, Node = x.Node, TargetKind = x.Kind, TargetId = x.Id, Row = row, Source = source,
                Effect = row != null && row.Effects.Count > 0 ? row.Effects[0].Kind : EffectKind.None, Cost = cost, Depth = depth, Why = why };
        }

        /// <summary>Ware -> producing rows (forage, raw collection, recipe) -> the facility the row needs (a compatible building near the source: a design to build) -> the interaction.</summary>
        private bool PlanWare(Ware w, int depth, out HPlanStep step)
        {
            step = default;
            bool found = false; int bestCost = int.MaxValue;
            foreach (var pr in Means.Producers(w))
            {
                if (++_expansions > MaxExpansions) break;
                if (pr.Effect == EffectKind.RecipeWork) continue; // S2: a recipe is a multi-step intention (the goal stack), not a one-step means
                if (pr.Effect == EffectKind.Fill)
                {
                    // P2-2 (D25.1 minimal step): water is drawn into a carried vessel with room at the nearest remembered fresh point
                    if (Carried(pr.Vessel) <= 0 || Room(w) <= 0 || Carried(w) >= VesselCapacity(w)) continue;
                    int k = Known(pr.Kind, pr.Cat);
                    if (k < 0) continue;
                    int c = _g.Distance(_p.Node, _m.Memory[k].Node) * 7 + pr.Row.Ticks;
                    if (c < bestCost) { step = UseOf(k, pr.Row, pr.Vessel, c, depth, "fill " + pr.Vessel + " with " + w); bestCost = c; found = true; }
                    continue;
                }
                int unitWeight = CatalogueMeans.Weight(w) * pr.Units;
                if (pr.Led)
                {
                    // P1 / R90.1: a led animal needs empty hands, not strength: free them first (deposit a raw ware, else set it down)
                    if (_used > 0)
                    {
                        if (depth < MaxDepth && FreeHands(out var fh) && fh.Cost < bestCost) { step = fh; bestCost = fh.Cost; found = true; }
                        continue;
                    }
                }
                else if (unitWeight > _cap) { Finding(pr.Effect + " " + w + ": one unit weighs " + unitWeight + ", a person carries " + _cap + " (impossible by carrying)"); continue; }
                else if (Room(w) < pr.Units)
                {
                    // make room: a carried raw ware goes to a store first (or is set down)
                    if (depth < MaxDepth && MakeRoom(w, out var mk) && mk.Cost < bestCost) { step = mk; bestCost = mk.Cost; found = true; }
                    continue;
                }
                if (pr.Effect == EffectKind.Forage)
                {
                    int k = Known(pr.Kind, pr.Cat);
                    if (k >= 0)
                    {
                        int c = _g.Distance(_p.Node, _m.Memory[k].Node) * 7 + pr.Row.Ticks;
                        if (c < bestCost) { step = UseOf(k, pr.Row, Ware.None, c, depth, "forage " + w); bestCost = c; found = true; }
                    }
                    else if (ToldFor(pr.Cat) is int tf && tf >= 0)
                    {
                        int c = _g.Distance(_p.Node, _m.Told[tf].Node) * 7 + 120; // S4: a told forage place
                        if (c < bestCost) { step = new HPlanStep { Kind = HStep.Explore, Node = _m.Told[tf].Node, Cost = c, Depth = depth, Why = "go to a told place for " + w }; bestCost = c; found = true; }
                    }
                    continue;
                }
                if (pr.Effect == EffectKind.CollectRaw)
                {
                    var mem = _m.Memory;
                    int rawBest = -1, rawCost = int.MaxValue, anchor = -1, anchorCost = int.MaxValue;
                    for (int i = 0; i < mem.Count; i++)
                    {
                        var x = mem[i];
                        if (x.Kind != TargetKind.RawNode || x.Class != pr.Cat || x.AvoidUntil > _p.Tick) continue;
                        int d = _g.Distance(_p.Node, x.Node);
                        if (BuildingNear(pr.NeedsBuilding, x.Node, pr.Radius) >= 0) { if (d < rawCost) { rawCost = d; rawBest = i; } }
                        else if (d < anchorCost) { anchorCost = d; anchor = i; }
                    }
                    if (rawBest >= 0 && DepositFood && _m.DepositHungry.ContainsKey(mem[rawBest].Id)) // D28 batch 3 (slice 9): feed the deposit first
                    {
                        int bi = BuildingNear(pr.NeedsBuilding, mem[rawBest].Node, pr.Radius);
                        var bdm = bi >= 0 ? Means.Design((ushort)mem[bi].Class) : null;
                        var food = FoodToFeed();
                        bool fedSeen = false; // food already seen in its store: collect (do not fill the store with food)
                        if (bi >= 0) { var bx = mem[bi]; foreach (var fw in Means.Foods) if (SeenSlot(in bx, fw, _p.Tick) > 0) { fedSeen = true; break; } }
                        if (!fedSeen && bdm != null && bdm.DepositRow != null && food != Ware.None)
                        {
                            int c = _g.Distance(_p.Node, mem[bi].Node) * 7 + bdm.DepositRow.Ticks;
                            if (c < bestCost) { step = UseOf(bi, bdm.DepositRow, food, c, depth, "feed the " + w + " deposit with " + food); bestCost = c; found = true; }
                            continue;
                        }
                        if (Reference && !fedSeen && bdm != null && bdm.DepositRow != null && food == Ware.None && depth < MaxDepth && FoodToGather(depth + 1, out var fs))
                        {
                            // D30: nothing to feed it with in hand: gather a food first (then fed, then collected)
                            if (fs.Cost < bestCost) { step = fs; step.Why += " to feed the " + w + " deposit"; bestCost = fs.Cost; found = true; }
                            continue;
                        }
                    }
                    if (rawBest >= 0)
                    {
                        int c = rawCost * 7 + pr.Row.Ticks;
                        // S2: a carried tool that shortens this row is used (the axe on wood)
                        var tr = Means.ToolFor(pr.Kind, pr.Cat, pr.Row.Effects[0].Kind);
                        int tpm = tr != null ? tr.Permille : 1000;
                        if (ToolSelect) { var bt = BestCarriedTool(pr.Kind, pr.Cat, pr.Row.Effects[0].Kind, 0, out int bpm); if (bt != null) { tr = bt; tpm = bpm; } } // D28 slice 5
                        if (tr != null && Carried(tr.Tool) > 0 && Room(w) >= pr.Units)
                        {
                            c = rawCost * 7 + pr.Row.Ticks * tpm / 1000;
                            if (c < bestCost) { step = UseOf(rawBest, tr.Row, tr.Tool, c, depth, "collect " + w + " with " + tr.Tool); bestCost = c; found = true; }
                        }
                        else if (c < bestCost) { step = UseOf(rawBest, pr.Row, Ware.None, c, depth, "collect " + w); bestCost = c; found = true; }
                    }
                    else if (anchor >= 0 && depth < MaxDepth && Knowledge.KnowsDesign(_b, pr.NeedsBuilding))
                    {
                        if (PlanBuild(pr.NeedsBuilding, mem[anchor].Node, depth + 1, out var bs) && bs.Cost < bestCost) { step = bs; bestCost = bs.Cost; found = true; }
                    }
                    if (rawBest < 0 && DepositTold && pr.NeedsBuilding != 0) // D28 batch 3 (slice 9): go and see a told building that works a deposit
                    {
                        int tb = ToldOf(pr.NeedsBuilding);
                        if (tb >= 0)
                        {
                            int c = _g.Distance(_p.Node, _m.Told[tb].Node) * 7 + 120;
                            if (c < bestCost) { step = new HPlanStep { Kind = HStep.Explore, Node = _m.Told[tb].Node, Cost = c, Depth = depth, Why = "go to a told " + CatId.Code(pr.NeedsBuilding) + " for " + w }; bestCost = c; found = true; DepositWalks++; }
                        }
                    }
                }
            }
            return found;
        }

        /// <summary>P2-2: units of <paramref name="w"/> the carried vessels hold (each Fill means: vessels carried x what one holds).</summary>
        private int VesselCapacity(Ware w)
        {
            int cap = 0;
            foreach (var pr in Means.Producers(w)) if (pr.Effect == EffectKind.Fill) cap += Carried(pr.Vessel) * pr.Units;
            return cap;
        }

        /// <summary>
        /// P2-2: a ware drawn into vessels (water) the person could come to hold: a fresh point it remembers, and a vessel it carries or
        /// knows how to come by (<paramref name="vessel"/>: the first such vessel it does not carry, None when it carries one).
        /// </summary>
        private bool FillRoute(Ware w, int depth, out Ware vessel)
        {
            vessel = Ware.None;
            bool any = false;
            foreach (var pr in Means.Producers(w))
            {
                if (pr.Effect != EffectKind.Fill || Known(pr.Kind, pr.Cat) < 0) continue;
                if (Carried(pr.Vessel) > 0) { vessel = Ware.None; return true; }
                if (!any && depth < 2 && WareKnown(pr.Vessel, VesselDepth(depth))) { vessel = pr.Vessel; any = true; } // D28 slice 6: a vessel at the water's depth
            }
            return any;
        }

        /// <summary>P1 / R90.1: empties the hands for a lead: a carried raw ware goes to a store (or is set down), anything else is set down.</summary>
        private bool FreeHands(out HPlanStep step)
        {
            step = default;
            for (int k = 0; k < ObsSchema.CarrySlots; k++)
            {
                var w = _carryWare[k];
                if (w == Ware.None || _carryCount[k] <= 0) continue;
                if (Means.RawWares.Contains(w) && PlanDeposit(w, out step)) return true;
                step = new HPlanStep { Kind = HStep.Drop, Source = w, Cost = 2, Why = "set down " + w + " to lead an animal" };
                return true;
            }
            return false;
        }

        private bool MakeRoom(Ware wanted, out HPlanStep step)
        {
            step = default;
            for (int k = 0; k < ObsSchema.CarrySlots; k++)
            {
                var w = _carryWare[k];
                if (w == Ware.None || w == wanted) continue;
                // D30: room for food may also come from a carried good that is not raw, not food and not needed by the stack
                // (harvested wheat with no route kept a starving person's hands full)
                if (!Means.RawWares.Contains(w) && !(Reference && Means.Foods.Contains(wanted) && !Means.Foods.Contains(w) && !StackNeeds(w))) continue;
                // D25 A0: an animal led for the stack's site (a sheep for the HQ) is set down where it stands, not led back to a store: the
                // part of the walk already done is kept (a ground lot of a site material is picked up again for the site, B2)
                if (HqOn && Means.LedWares.Contains(w) && StackNeeds(w)) { step = new HPlanStep { Kind = HStep.Drop, Source = w, Cost = 2, Why = "set down the led " + w + " (for the site)" }; return true; }
                if (PlanDeposit(w, out step)) return true;
                step = new HPlanStep { Kind = HStep.Drop, Source = w, Cost = 2, Why = "set down " + w };
                return true;
            }
            return false;
        }

        /// <summary>Carried ware -> a remembered building whose Deposit row takes it (its collector first) -> USE with the ware.</summary>
        private bool PlanDeposit(Ware w, out HPlanStep step)
        {
            step = default;
            var mem = _m.Memory;
            int best = -1, bc = int.MaxValue;
            for (int i = 0; i < mem.Count; i++)
            {
                var x = mem[i];
                if (x.Kind != TargetKind.Building || x.AvoidUntil > _p.Tick) continue;
                var d = Means.Design((ushort)x.Class);
                if (d == null || d.DepositRow == null || d.Storage <= 0) continue;
                if (KnownFull(x.Id, w)) continue; // D19 WP3 (a): refused full for this ware lately: another store with room
                int c = _g.Distance(_p.Node, x.Node) * 7 + (d.Collects == w ? 0 : 40) + HidePenalty(in x, w, _p.Tick); // D28 slice 4: where it stays in sight
                if (c < bc) { bc = c; best = i; }
            }
            if (best < 0) return false;
            var dm = Means.Design((ushort)mem[best].Class);
            step = UseOf(best, dm.DepositRow, w, bc, 0, "store " + w);
            return true;
        }

        /// <summary>Design -> a begun site of it (contribute a carried material, else labour) -> else a placement node by the design's rule from its own terrain memory, near the anchor.</summary>
        private bool PlanBuild(ushort design, int anchorNode, int depth, out HPlanStep step)
        {
            step = default;
            var d = Means.Design(design);
            if (d == null || d.PlaceRow == null || !Knowledge.KnowsDesign(_b, design)) return false;
            if ((d.Rule == PlacementRule.Road || d.Rule == PlacementRule.Settlement) && !HqOn) // D25 WP2.1: a road with HqMode 1
            {
                Finding("Build " + CatId.Code(design) + ": placement rule " + d.Rule + " is staged");
                return false;
            }
            var mem = _m.Memory;
            // a begun site (anyone's: construction is physical, not owned)
            int site = -1, sc = int.MaxValue;
            for (int i = 0; i < mem.Count; i++)
            {
                var x = mem[i];
                if (x.Kind != TargetKind.Site || x.Class != design) continue;
                // D25 WP2b (B2): a road or HQ site refused Full is not avoided: that refusal is remembered per ware (StoreFull), and the site
                // still wants its other materials (avoiding the whole site after a Full contribution of one ware starved it of the rest)
                if (x.AvoidUntil > _p.Tick && !(HqOn && x.LastRefusal == (byte)MotorStatus.Full && (d.Rule == PlacementRule.Road || d.Rule == PlacementRule.Settlement))) continue;
                if (anchorNode >= 0 && _g.Distance(x.Node, anchorNode) > (d.Collects != Ware.None ? d.Radius : SettleRadius) + 1) continue;
                if (d.Rule == PlacementRule.Road && anchorNode >= 0 && RoadRules.EdgeAt(State, x.Node) != RoadRules.EdgeAt(State, anchorNode)) continue; // D25 WP2.1: the site on that edge
                int c = _g.Distance(_p.Node, x.Node);
                if (c < sc) { sc = c; site = i; }
            }
            if (site >= 0)
            {
                foreach (var q in d.Materials)
                {
                    int slot = CarrySlotOf(q.Ware);
                    if (slot < 0) continue;
                    if ((d.Rule == PlacementRule.Road || HqOn && d.Rule == PlacementRule.Settlement) && KnownFull(-1 - mem[site].Id, q.Ware)) continue; // D25 WP2.1 (WP2b: an HQ site too)
                    if (SeenSatisfied(mem[site].Id, q.Ware)) continue; // D26.3: seen held in full
                    foreach (var r in d.ContributeRows)
                        if (r.Source == SourceReq.Ware && r.SourceArg == (int)q.Ware) { step = UseOf(site, r, q.Ware, sc * 7 + r.Ticks, depth, "contribute " + q.Ware); return true; }
                }
                if ((mem[site].LastRefusal == (byte)MotorStatus.Full || LabourKnownDone(mem[site].Id)) && d.Materials.Count > 0)
                {
                    // labour is done: the materials are what is missing
                    bool road = d.Rule == PlacementRule.Road || HqOn && d.Rule == PlacementRule.Settlement; int sid = -1 - mem[site].Id; // WP2b: an HQ site as a road site
                    if (road) foreach (var q in d.Materials) if (!KnownFull(sid, q.Ware) && !SeenSatisfied(mem[site].Id, q.Ware) && TakeForSite(q.Ware, q.Count, depth + 1, out var ts)) { step = ts; return true; } // D25 WP2.1: first from a store where it saw the ware (D26.3: not one seen held in full)
                    foreach (var q in d.Materials) if (depth < MaxDepth && !(road && KnownFull(sid, q.Ware)) && !SeenSatisfied(mem[site].Id, q.Ware) && PlanWare(q.Ware, depth + 1, out var ms)) { step = ms; return true; }
                    return false;
                }
                if (d.LabourRow == null) { Finding("Build " + CatId.Code(design) + ": no empty-hand labour row"); return false; }
                if (LabourKnownDone(mem[site].Id)) return false; // D19 WP3 (d): its labour is complete (its own refusal): the materials are missing
                step = LabourStep(site, d, sc, depth);
                return true;
            }
            // a placement node from its own terrain memory
            int anchor = anchorNode;
            int radius = d.Collects != Ware.None ? d.Radius : d.Rule == PlacementRule.InSettlement ? SettleRadius : d.Rule == PlacementRule.Settlement ? 0 : d.Rule == PlacementRule.Road ? RoadGeometry.Steps / 2 : 3;
            int best = -1, bc = int.MaxValue;
            bool memoSkipped = false, searched = false;
            if (anchor < 0 && d.Collects != Ware.None)
            {
                // S1: every remembered source of the ware is a possible anchor (nearest first), not only the nearest one
                int cls = CatalogueMeans.ClassOfWare(d.Collects), bd = int.MaxValue;
                _anchors.Clear();
                foreach (var x in mem) if (x.Kind == TargetKind.RawNode && x.Class == cls && x.AvoidUntil <= _p.Tick && (!HqOn || NearOwnArea(x.Node, d.Radius))) { int dd = _g.Distance(_p.Node, x.Node); _anchors.Add(dd * 100000 + x.Node); if (dd < bd) { bd = dd; anchor = x.Node; } }
                if (anchor < 0) return false;
                _anchors.Sort();
                for (int a = 0; a < _anchors.Count && a < MaxAnchors && best < 0; a++)
                {
                    int an = _anchors[a] % 100000;
                    if (SiteMissFresh(design, an)) { memoSkipped = true; continue; } // D19 WP3 (d)
                    searched = true;
                    best = SiteNear(d, an, radius, ref bc);
                    if (best < 0) NoteSiteMiss(design, an);
                }
            }
            else
            {
                _anchors.Clear();
                if (anchor < 0) anchor = _p.Node;
                if (d.Rule != PlacementRule.Settlement && SiteMissFresh(design, anchor)) memoSkipped = true; // D19 WP3 (d); D20: an HQ vertex is one node, always looked at again
                else { searched = true; best = SiteNear(d, anchor, radius, ref bc); if (best < 0) NoteSiteMiss(design, anchor); }
            }
            if (best < 0)
            {
                if (memoSkipped && !searched) SiteMemoHits++; // D19 WP3 (d): nothing new seen near its anchors: look around without searching again
                else Finding("Build " + CatId.Code(design) + ": no remembered node satisfies its placement rule near the source (searching)");
                int n0 = _m.SiteSearch.TryGetValue(design, out int q) ? q + 1 : 1;
                _m.SiteSearch[design] = n0;
                if (n0 > SearchBudget + _m.P.Patience / 10)
                {
                    _m.SiteSearch[design] = 0; _m.GaveUpUntil[design] = _p.Tick + 3000;
                    Finding("Build " + CatId.Code(design) + ": gave up (no legal site found near any remembered source)");
                    return false;
                }
                // S1: look around the sources themselves: walk to where the ground within the design's radius of a source is still unseen
                int look = UnseenNear(radius);
                step = new HPlanStep { Kind = HStep.Explore, Node = look >= 0 ? look : anchor, Design = look >= 0 ? design : (ushort)0, Cost = 400 + d.Labour, Depth = depth, Why = "look for a site" };
                return true;
            }
            step = new HPlanStep { Kind = HStep.Place, Node = best, Design = design, Row = d.PlaceRow, Effect = EffectKind.PlaceSite, Cost = bc * 7 + d.PlaceRow.Ticks + d.Labour, Depth = depth, Why = "place " + CatId.Code(design) };
            return true;
        }

        /// <summary>D25 WP2.1: a take of a site material from the nearest store where it saw the ware lying (its own fresh sighting), as the
        /// Obtain frame does; false when it knows none or has no room.</summary>
        private bool TakeForSite(Ware w, int count, int depth, out HPlanStep step)
        {
            step = default;
            // D25 WP2b (B2): a led animal (a sheep for the hall) is taken one at a time with empty hands, as PlanWare leads one (P1 / R90.1)
            if (HqOn && Means.LedWares.Contains(w))
            {
                if (_used > 0) return SiteSource(w, 1, depth, out _) && FreeHands(out step);
                return SiteSource(w, 1, depth, out step);
            }
            int room = Room(w);
            // D25 WP2b (B2): hands full of another ware (often one the site refused Full): room is made first when a source is known
            if (room <= 0) return HqOn && SiteSource(w, count, depth, out _) && MakeRoom(w, out step);
            return SiteSource(w, Min(count, room), depth, out step);
        }

        private bool SiteSource(Ware w, int count, int depth, out HPlanStep step)
        {
            step = default;
            int room = count;
            long tick = _p.Tick; int bc = int.MaxValue; var mem = _m.Memory;
            for (int i = 0; i < mem.Count; i++)
            {
                var x = mem[i];
                if (x.Kind != TargetKind.Building || x.Empty || SeenSlot(in x, w, tick) == 0) continue;
                if (_m.TakeMiss.TryGetValue(HeuristicMind.StoreKey(x.Id, w), out long miss) && miss > tick) continue;
                int c = _g.Distance(_p.Node, x.Node) * 7 + 10;
                if (c < bc) { bc = c; step = new HPlanStep { Kind = HStep.Take, TargetKind = TargetKind.Building, TargetId = x.Id, Node = x.Node, Mem = i, Source = w, Count = Min(count, room), Cost = c, Depth = depth, Why = "take " + w + " for a site" }; }
            }
            // D25 WP2b (B2): a ground lot of the ware it saw (spilled from an expired site, or set down) is picked up before new raw is collected
            int cls = HqOn ? CatalogueMeans.ClassOfWare(w) : -1;
            for (int i = 0; i < mem.Count && cls > 0; i++)
            {
                var x = mem[i];
                if (x.Kind != TargetKind.Lot || x.Class != cls || x.AvoidUntil > tick) continue;
                int c = _g.Distance(_p.Node, x.Node) * 7 + 10;
                if (c < bc) { bc = c; step = new HPlanStep { Kind = HStep.Take, TargetKind = TargetKind.Lot, TargetId = x.Id, Node = x.Node, Mem = i, Source = w, Count = Min(count, room), Cost = c, Depth = depth, Why = "pick up " + w + " for a site" }; }
            }
            return bc < int.MaxValue;
        }

        /// <summary>S1: the nearest node (to the person) within <paramref name="radius"/> of a listed anchor whose own ground is unseen
        /// or not known to be water and which has unseen neighbours: standing there shows the ground a site needs (or -1).</summary>
        private int UnseenNear(int radius)
        {
            int best = -1, bd = int.MaxValue;
            for (int a = 0; a < _anchors.Count && a < MaxAnchors; a++)
            {
                int anchor = _anchors[a] % 100000;
                Ring(anchor, radius);
                foreach (int n in _ring)
                {
                    if (_m.Terrain[n] == 0 || _m.Passable[n] == 2 || _m.Visited[n] > 0) continue;
                    bool unseen = _m.Terrain[n] < 0;
                    if (!unseen) for (int k = 0; k < 6 && !unseen; k++) { int nb = _g.Neighbour(n, k); if (nb >= 0 && _m.Terrain[nb] < 0) unseen = true; }
                    if (!unseen) continue;
                    int dd = _g.Distance(_p.Node, n);
                    if (dd < bd || dd == bd && n < best) { bd = dd; best = n; }
                }
            }
            return best;
        }

        private readonly List<int> _ring = new List<int>();

        /// <summary>The nodes within <paramref name="radius"/> lattice steps of <paramref name="centre"/> (breadth first, into <see cref="_ring"/>).</summary>
        private void Ring(int centre, int radius)
        {
            _ring.Clear(); _ring.Add(centre);
            int from = 0;
            for (int r = 0; r < radius; r++)
            {
                int to = _ring.Count;
                for (int i = from; i < to; i++)
                    for (int k = 0; k < 6; k++)
                    {
                        int nb = _g.Neighbour(_ring[i], k);
                        if (nb >= 0 && !_ring.Contains(nb)) _ring.Add(nb);
                    }
                from = to;
            }
        }

        private const int MaxAnchors = 6;
        private readonly List<int> _anchors = new List<int>();

        /// <summary>The nearest remembered node within <paramref name="radius"/> of <paramref name="anchor"/> where the design's rule holds (or -1).</summary>
        private int SiteNear(DesignMeans d, int anchor, int radius, ref int bc)
        {
            int best = -1;
            for (int n = 0; n < _g.Count; n++)
            {
                if (_m.Terrain[n] <= 0 || _m.Passable[n] != 1 && !(d.Rule == PlacementRule.Settlement && _m.Passable[n] == 0) || _m.BadPlacement.Contains(n)) continue; // D20: a vertex seen as land, not yet stood next to, may be chosen
                if (_g.Distance(n, anchor) > radius) continue;
                if (!RuleHolds(d, n, anchor)) continue;
                if (EntityOnOrNext(n)) continue;
                int c = d.Rule == PlacementRule.Road ? _g.Distance(_p.Node, anchor) + _g.Distance(n, anchor) : _g.Distance(_p.Node, n); // D25 WP2.1: a road is placed at its midpoint (where its site will stand, in sight)
                if (c < bc) { bc = c; best = n; }
                if (++_expansions > MaxExpansions * 4) break;
            }
            return best;
        }

        private bool RuleHolds(DesignMeans d, int n, int anchor = -1)
        {
            if (HqOn && d.Rule != PlacementRule.Settlement && d.Rule != PlacementRule.Road && !InDevBelief(n)) return false; // D20.3: inside an own completed HQ area it saw (D23.4: a road needs the network, not the area)
            switch (d.Rule)
            {
                case PlacementRule.Terrain: return _m.Terrain[n] - 1 == d.RuleArg;
                case PlacementRule.Coast:
                    for (int k = 0; k < 6; k++) { int nb = _g.Neighbour(n, k); if (nb < 0 || _m.Terrain[nb] == 0) return true; }
                    return false;
                case PlacementRule.InSettlement: return InSettlementBelief(n);
                case PlacementRule.Settlement: return HqOn && HqVertexBelief(n);
                case PlacementRule.Road: { int e = RoadRules.EdgeAt(State, n); return HqOn && e >= 0 && e == RoadRules.EdgeAt(State, anchor); } // D25 WP2.1: an interior node of the anchor's edge
                default: return true;
            }
        }

        private bool EntityOnOrNext(int n)
        {
            foreach (var x in _m.Memory)
            {
                if (x.Node == n) return true;
                if ((x.Kind == TargetKind.Building || x.Kind == TargetKind.Site) && _g.Distance(x.Node, n) <= 1) return true;
            }
            return false;
        }

        // ================================================================ execution: one primitive control

        private BrainChoice Remember(BrainChoice c, TargetKind kind = TargetKind.None, int id = 0, EffectKind effect = EffectKind.None, int node = -1)
        {
            var m = _m;
            m.LastControl = (Prim)c.Control; m.LastTargetKind = kind; m.LastTargetId = id; m.LastEffect = effect; m.LastNodeTried = node;
            m.LastStepNode = -1;
            if (c.Control >= (int)Prim.StepForward && c.Control <= (int)Prim.StepRight) m.LastStepNode = Motor.StepNode(_g, _p.Node, _p.Facing, (Prim)c.Control);
            if (c.Control == (int)Prim.Use && (int)effect < UsesByEffect.Length) UsesByEffect[(int)effect]++;
            return c;
        }

        private BrainChoice Execute(in HPlanStep s, in ActMask mask, ref Rng rng)
        {
            _m.LastRow = s.Row; _m.LastSource = s.Source; _m.LastSourceCount = s.Source != Ware.None ? Carried(s.Source) : 0;
            switch (s.Kind)
            {
                case HStep.Sleep:
                    if (PopulationSystem.TimeOf(SimCalendar.Of(State), _p.Tick) != TimeOfDay.Day) NoteSleep(_p.Tick); // S5: a night in the open
                    if (ActMask.Allows(mask.Control, (int)Prim.Sleep)) return Remember(BrainChoice.Of(Prim.Sleep));
                    return Remember(BrainChoice.Of(Prim.Wait));
                case HStep.Wait: return Remember(BrainChoice.Of(ActMask.Allows(mask.Control, (int)Prim.Wait) ? Prim.Wait : Prim.TurnRight));
                case HStep.UseSelf:
                {
                    var c = BrainChoice.Of(Prim.Use);
                    c.Target = Motor.TargetSelf; c.Source = s.Source == Ware.None ? Motor.SourceEmpty : CarrySlotOf(s.Source); c.Slot = s.Row.Slot; c.Design = Motor.DesignNone;
                    return Remember(c, TargetKind.Self, 0, s.Effect);
                }
                case HStep.Drop:
                {
                    var c = BrainChoice.Of(Prim.Drop); c.Source = CarrySlotOf(s.Source); c.Quantity = QuantityOption(s.Count);
                    return Remember(c);
                }
                case HStep.UseEntity: return ExecUse(in s, in mask, ref rng);
                case HStep.Place: return ExecPlace(in s, in mask, ref rng);
                case HStep.Take: return ExecTake(in s, in mask, ref rng);
                case HStep.Retreat: return Navigate(s.Node, 0, 0, in mask, ref rng);
                case HStep.Follow: return Navigate(s.Node, 0, 1, in mask, ref rng);
                case HStep.Gesture: return ExecGesture(in s, in mask, ref rng);
                default:
                    // S1: a site search walks to the chosen unseen node itself
                    if (s.Design != 0 && s.Node >= 0) return Navigate(s.Node, 0, _m.Passable[s.Node] == 2 ? 1 : 0, in mask, ref rng);
                    return ExecExplore(s.Node, in mask, ref rng);
            }
        }

        private BrainChoice ExecUse(in HPlanStep s, in ActMask mask, ref Rng rng)
        {
            int slot = -1;
            for (int e = 0; e < _p.EntityCount; e++)
                if (Percept.TargetKindOf(_p.EntityKind[e]) == s.TargetKind && _p.EntityId[e] == s.TargetId) { slot = e; break; }
            int reach = s.Row != null && s.Row.Reach > 0 ? s.Row.Reach : Reach.Touch;
            int dist = _g.Distance(_p.Node, s.Node);
            if (slot >= 0 && dist <= reach)
            {
                var c = BrainChoice.Of(Prim.Use);
                c.Target = slot; c.Source = s.Source == Ware.None ? Motor.SourceEmpty : CarrySlotOf(s.Source); c.Slot = s.Row != null ? s.Row.Slot : 0; c.Design = Motor.DesignNone;
                if (s.Effect == EffectKind.Strike) StrikesTried++;
                _recipeDesign = s.Effect == EffectKind.RecipeWork ? s.Design : (ushort)0;
                return Remember(c, s.TargetKind, s.TargetId, s.Effect);
            }
            bool footprint = s.TargetKind == TargetKind.Building;
            if (dist <= reach)
            {
                // in reach but not in view (16 slots crowded by people): move within reach to see it
                return Reposition(s.Node, footprint ? 1 : 0, reach, s.TargetKind, s.TargetId, in mask, ref rng);
            }
            return Navigate(s.Node, footprint ? 1 : 0, reach, in mask, ref rng);
        }

        private BrainChoice ExecPlace(in HPlanStep s, in ActMask mask, ref Rng rng)
        {
            int P = s.Node, d = _g.Distance(_p.Node, P);
            if (d == 1)
            {
                int dir = -1;
                for (int k = 0; k < 6; k++) if (_g.Neighbour(_p.Node, k) == P) { dir = k; break; }
                if (dir == _p.Facing)
                {
                    var c = BrainChoice.Of(Prim.Use);
                    c.Target = Motor.TargetFacing; c.Source = Motor.SourceEmpty; c.Slot = s.Row.Slot; c.Design = DesignOption(s.Design);
                    _placeDesign = s.Design;
                    return Remember(c, TargetKind.Placement, P, EffectKind.PlaceSite, P);
                }
                return Remember(BrainChoice.Of(TurnToward(dir)));
            }
            if (d == 0) return Remember(Sidestep(in mask, ref rng));
            return Navigate(P, 1, 1, in mask, ref rng);
        }

        // D25.16 (2 Dec): the recipe id a work USE this decision names (0 = none). The Act v1 design head names only known building
        // designs, so like a gesture's referents (PatchGesture) the recipe id is set on the decoded control directly. With no design the
        // motor makes what the bench holds (S2 ByInputs: the first exact match in catalogue order); with it, the named recipe, so
        // recipes of one station that share an input set each produce their own output.
        private ushort _recipeDesign;

        private void PatchRecipe(ref PrimitiveControl c)
        {
            ushort r = _recipeDesign;
            _recipeDesign = 0;
            if (r != 0 && c.Control == Prim.Use && c.Target.Kind == TargetKind.Building) c.Design = r;
        }

        /// <summary>The option of the design head naming <paramref name="design"/>: its rank among the designs the person knows.</summary>
        // R126 (3 Dec): the Act v1 design head names only the first 32 designs the body knows (by row). With more known (catalogue
        // batch B made the road BLD-063 and the hay shelter BLD-053 option 32+), the option decodes to no design and the motor answers
        // NoInteraction, so the site is never placed. Like a work USE's recipe (PatchRecipe), a placement USE names its design id on the
        // decoded control directly; for a design within the first 32 this is the design the option already decoded to (hash-neutral).
        private ushort _placeDesign;

        private void PatchPlace(ref PrimitiveControl c)
        {
            ushort d = _placeDesign;
            _placeDesign = 0;
            if (d == 0 || c.Control != Prim.Use) return;
            if (c.Target.Kind == TargetKind.Facing)
            {
                int node = _g.Neighbour(_p.Node, _p.Facing);
                if (node < 0) return;
                c.Target = new TargetRef(TargetKind.Placement, node);
            }
            if (c.Target.Kind == TargetKind.Placement) c.Design = d;
        }

        private int DesignOption(ushort design)
        {
            int row = CatId.Row(design), i = 0;
            for (int r = 0; r < row; r++) if (Knowledge.Knows(_b, KnowledgeKind.Design, r)) i++;
            return i < 32 ? i : Motor.DesignNone;
        }

        private Prim TurnToward(int dir)
        {
            int diff = (dir - _p.Facing + 6) % 6;
            return diff <= 3 ? Prim.TurnRight : Prim.TurnLeft;
        }

        private BrainChoice Sidestep(in ActMask mask, ref Rng rng)
        {
            var opts = new[] { Prim.StepForward, Prim.StepLeft, Prim.StepRight, Prim.StepBack };
            int start = rng.NextInt(4);
            for (int i = 0; i < 4; i++) { var o = opts[(start + i) % 4]; if (ActMask.Allows(mask.Control, (int)o)) return BrainChoice.Of(o); }
            return BrainChoice.Of(Prim.TurnRight);
        }

        private BrainChoice ExecExplore(int anchor, in ActMask mask, ref Rng rng)
        {
            var m = _m; long tick = _p.Tick;
            if (anchor >= 0 && _g.Distance(_p.Node, anchor) > 2) return Navigate(anchor, 0, 1, in mask, ref rng);
            bool stale = m.ExploreNode < 0 || _g.Distance(_p.Node, m.ExploreNode) <= 1 || tick - m.ExploreSince > 600 || m.Passable[m.ExploreNode] == 2;
            if (stale)
            {
                int best = -1, bs = int.MinValue;
                int range = 4 + m.P.Curiosity / 150;
                for (int t = 0; t < 24; t++)
                {
                    int n = rng.NextInt(_g.Count);
                    if (m.Passable[n] == 2) continue;
                    int d = _g.Distance(_p.Node, n);
                    if (d < 3 || d > range + 4) continue;
                    int unknown = 0;
                    for (int k = 0; k < 6; k++) { int nb = _g.Neighbour(n, k); if (nb >= 0 && m.Terrain[nb] < 0) unknown++; }
                    if (m.Terrain[n] < 0) unknown += 3;
                    if (anchor >= 0) unknown -= _g.Distance(n, anchor);
                    int sc = unknown * 10 - (m.Visited[n] > 0 ? 30 : 0) - (d > range ? d - range : range - d);
                    if (sc > bs) { bs = sc; best = n; }
                }
                m.ExploreNode = best; m.ExploreSince = tick;
            }
            if (m.ExploreNode < 0) return Remember(Sidestep(in mask, ref rng));
            return Navigate(m.ExploreNode, 0, 0, in mask, ref rng);
        }

        // ---- navigation over its own map (remembered passability; unknown is tried) ----
        private int[] _prev = new int[0];
        private int[] _queue = new int[0];
        /// <summary>D28 WP2 (batch 2): a node is reached in the current search when its stamp equals the search's stamp. This
        /// replaces the full clear of _prev to -2 on every search (48k to 99k writes). Exact: _prev is read only for reached nodes.</summary>
        private int[] _reached = new int[0];
        private int _search;

        private void NewSearch(int n)
        {
            if (_prev.Length != n) { _prev = new int[n]; _queue = new int[n]; }
            if (_reached.Length != n) { _reached = new int[n]; _search = 0; }
            if (++_search == int.MaxValue) { System.Array.Clear(_reached, 0, _reached.Length); _search = 1; }
        }

        /// <summary>
        /// One control towards standing within <paramref name="within"/> of <paramref name="goal"/> (at least <paramref name="minDist"/>
        /// away: a building's footprint cannot be entered): a breadth-first search over the nodes its own memory does not know to be
        /// impassable, then turn to the first edge's direction or step forward.
        /// </summary>
        private BrainChoice Navigate(int goal, int minDist, int within, in ActMask mask, ref Rng rng)
        {
            var m = _m;
            int from = _p.Node;
            int next = -1;
            int key = goal * 8 + minDist * 3 + within;
            if (m.PathGoal == key && m.Path.Count > 0)
            {
                if (m.Path[0] == from) m.Path.RemoveAt(0);
                if (m.Path.Count > 0 && _g.Distance(from, m.Path[0]) == 1 && m.Passable[m.Path[0]] != 2) next = m.Path[0];
            }
            if (next < 0)
            {
                var pr = State?.Probe; // D28 WP1: the host's phase probe (null outside the bench)
                pr?.Enter(SimPhase.Path);
                m.Path.Clear(); m.PathGoal = key;
                int n = _g.Count;
                NewSearch(n); // D28 WP2: stamps, not a clear
                int head = 0, tail = 0, found = -1;
                _queue[tail++] = from; _prev[from] = -1; _reached[from] = _search;
                while (head < tail)
                {
                    int v = _queue[head++];
                    int dg = _g.Distance(v, goal);
                    if (dg <= within && dg >= minDist && v != from) { found = v; break; }
                    if (dg <= within && dg >= minDist) { found = v; break; }
                    for (int k = 0; k < 6; k++)
                    {
                        int nb = _g.Neighbour(v, k);
                        if (nb < 0 || _reached[nb] == _search || m.Passable[nb] == 2 || m.Terrain[nb] == 0) continue;
                        _prev[nb] = v; _reached[nb] = _search; _queue[tail++] = nb;
                    }
                }
                pr?.Exit(SimPhase.Path);
                if (found < 0)
                {
                    if (m.ExploreNode == goal) m.ExploreNode = -1;
                    return Remember(Sidestep(in mask, ref rng));
                }
                if (found == from) return Remember(BrainChoice.Of(ActMask.Allows(mask.Control, (int)Prim.Wait) ? Prim.Wait : Prim.TurnRight));
                for (int at = found; at != from; at = _prev[at]) m.Path.Add(at); // D28 WP2: appended backwards, then reversed (was Insert(0): quadratic)
                m.Path.Reverse();
                next = m.Path[0];
            }
            return StepTo(next, in mask, ref rng);
        }

        /// <summary>One control along the path: turn to the edge toward <paramref name="next"/>, or step onto it.</summary>
        private BrainChoice StepTo(int next, in ActMask mask, ref Rng rng)
        {
            var m = _m; int from = _p.Node;
            int dir = -1;
            for (int k = 0; k < 6; k++) if (_g.Neighbour(from, k) == next) { dir = k; break; }
            if (dir < 0) { m.Path.Clear(); return Remember(Sidestep(in mask, ref rng)); }
            if (dir == _p.Facing)
            {
                if (ActMask.Allows(mask.Control, (int)Prim.StepForward)) return Remember(BrainChoice.Of(Prim.StepForward));
                m.Passable[next] = 2; m.Path.Clear();
                return Remember(Sidestep(in mask, ref rng));
            }
            return Remember(BrainChoice.Of(TurnToward(dir)));
        }

        /// <summary>How far (path edges) <see cref="Reposition"/> looks for another node within reach of the target.</summary>
        public int RepositionDepth = 12;
        /// <summary>A node within reach it stood on this recently (ticks) is not tried again; with none left the target is avoided this long.</summary>
        public int RepositionRecent = 240, RepositionAvoid = 600;
        private int[] _depth = new int[0];

        /// <summary>
        /// In reach of a target that is not in view (its 16 entity slots filled by nearer people and lots, so USE has no slot to name):
        /// go to the nearest other node within reach of the target (by path over its own map) that it has not stood on lately; the
        /// path is kept, so the next decisions follow it (<see cref="Navigate"/> with the same goal key). When no such node is left, the
        /// target is avoided for a while (as a refused target is) and it sidesteps, so the planner turns to another means (another water
        /// point, a search). Before (a random sidestep only), a step out of reach was followed by the path back to the same crowded node,
        /// so a person beside a water point at a crowded dwelling could die of thirst there (D18 producer thirst, 30 Nov).
        /// </summary>
        private BrainChoice Reposition(int goal, int minDist, int within, TargetKind kind, int id, in ActMask mask, ref Rng rng)
        {
            var m = _m; long tick = _p.Tick;
            int from = _p.Node, n = _g.Count, key = goal * 8 + minDist * 3 + within;
            if (m.PathGoal == key && m.Path.Count > 0)
            {
                // already on its way to another node within reach: keep going (passing a crowded node within reach on the way)
                if (m.Path[0] == from) m.Path.RemoveAt(0);
                if (m.Path.Count > 0 && _g.Distance(from, m.Path[0]) == 1 && m.Passable[m.Path[0]] != 2)
                {
                    int de = _g.Distance(m.Path[m.Path.Count - 1], goal);
                    if (de <= within && de >= minDist) return StepTo(m.Path[0], in mask, ref rng);
                }
            }
            var pr = State?.Probe; // D28 WP1: the host's phase probe (null outside the bench)
            pr?.Enter(SimPhase.Path);
            NewSearch(n); // D28 WP2: stamps, not a clear
            if (_depth.Length != n) _depth = new int[n];
            int head = 0, tail = 0, best = -1;
            _queue[tail++] = from; _prev[from] = -1; _reached[from] = _search; _depth[from] = 0;
            while (head < tail)
            {
                int v = _queue[head++];
                int dg = _g.Distance(v, goal);
                if (v != from && dg <= within && dg >= minDist && m.Visited[v] <= tick - RepositionRecent) { best = v; break; } // the nearest by path
                if (_depth[v] >= RepositionDepth) continue;
                for (int k = 0; k < 6; k++)
                {
                    int nb = _g.Neighbour(v, k);
                    if (nb < 0 || _reached[nb] == _search || m.Passable[nb] == 2 || m.Terrain[nb] == 0) continue;
                    _prev[nb] = v; _reached[nb] = _search; _depth[nb] = _depth[v] + 1; _queue[tail++] = nb;
                }
            }
            pr?.Exit(SimPhase.Path);
            if (best < 0)
            {
                // every other node within reach was tried lately (or none is known): this target cannot be seen from where it can be
                // used; it is avoided a while like a refused one (Judge), so the planner turns to another means
                int k = m.FindMem(kind, id);
                if (k >= 0) { var x = m.Memory[k]; x.AvoidUntil = tick + RepositionAvoid; m.Memory[k] = x; }
                return Remember(Sidestep(in mask, ref rng));
            }
            m.Path.Clear(); m.PathGoal = key;
            for (int at = best; at != from; at = _prev[at]) m.Path.Add(at); // D28 WP2: appended backwards, then reversed (was Insert(0))
            m.Path.Reverse();
            return StepTo(m.Path[0], in mask, ref rng);
        }
    }
}
