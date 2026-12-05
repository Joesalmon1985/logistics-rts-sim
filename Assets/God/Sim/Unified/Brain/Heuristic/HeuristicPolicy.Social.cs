using God.Sim.Comms;
using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// S4 (D9.5, D14.4 items 7-10 and 14, R97 point 7): communication, exchange, promises and sharing as five more intentions scored
    /// by the same utility, read only from the person's own percept (what it sees and the gestures it hears) and its own memory.
    /// <list type="bullet">
    /// <item><b>Tell</b>: near another person, it tells what it knows: a design or recipe (TEACH; whether the listener learns is the
    /// body's chance) or a place it saw (REPORT with the place and the kind of thing there). Sociability weights it, nurturing more so
    /// for children and kin.</item>
    /// <item><b>Hear</b>: a told place becomes a belief with its source (<see cref="HTold"/>), trusted as far as the speaker is; it
    /// decays, and seeing the place confirms it (the memory keeps who told it) or proves it wrong (less trust in the teller).</item>
    /// <item><b>Visit</b>: curiosity and need make a told place worth going to see; the planner also walks to a told place when it
    /// knows no other means of a need or ware.</item>
    /// <item><b>Trade</b>: it offers a carried ware it values little for one it values much (each side values goods by its own needs and
    /// plans), holding the offered lot out; the addressee accepts (holding out its own), promises to bring it later, or refuses; each
    /// side takes what is held out to it. A promise is remembered by both; when it is not kept by its deadline after the promiser took
    /// the offered goods, the other lowers its trust, remembers the broken promise, accuses the promiser when it sees it and refuses its
    /// offers from then on. Nothing is enforced and nothing moves unless a body takes it.</item>
    /// <item><b>Fulfil</b>: a promise it made is an intention weighted by its reciprocity, competing with its needs (so promises are
    /// kept, delayed or broken by utility, never by rule).</item>
    /// <item><b>Share</b>: a hungry person asks (NEEDFOOD); a listener who carries food and knows the asker (familiar, its company or kin)
    /// may feed it (the catalogue's feed row), by nurturing and sociability against its own hunger.</item>
    /// </list>
    /// Reference / mechanical evidence (scripted reasoning), never learned.
    /// </summary>
    public sealed partial class HeuristicPolicy
    {
        /// <summary>Lead defaults (owner questions): tell base and cooldown per listener; told beliefs decay; visit base; offer wait and
        /// cooldown; promise deadline; share base; hunger from which a person asks for food.</summary>
        public int TellBase = 140, TellCooldown = 240, ToldTicks = 6000, VisitBase = 80, DealWait = 40, OfferCooldown = 600, PromiseTicks = 2400, ShareBase = 120, AskFoodFrom = 420;
        public long TellsTeach, TellsPlace, HeardPlaces, ToldConfirmed, ToldWrong, ToldUsed, VisitsChosen;
        /// <summary>D30 WP4 counters: food shares planned to a person it believes related, and to anyone else.</summary>
        public long SharesToKin, SharesToOther;
        public long OffersMade, OffersAccepted, OffersPromised, OffersRefused, RefusedForBroken, ExchangesDone, PromisesKept, PromisesBroken, PromisesDropped, Accusations, SharesPlanned, FoodAsked, HandOversTaken;

        // ---- the gesture patch (an S4 control names its referents directly) ----
        private bool _gp;
        private Referent _gR1, _gR2;
        private short _gQ;
        private uint _gCorr;
        // ---- steps found while scoring (planned again from them this decision) ----
        private HPlanStep _tellStep, _visitStep, _tradeStep, _shareStep;

        private void PatchGesture(ref PrimitiveControl c)
        {
            if (!_gp) return;
            _gp = false;
            if (c.Control != Prim.Gesture) return;
            c.R1 = _gR1; c.R2 = _gR2; c.Quantity = _gQ; c.Corr = _gCorr;
        }

        private int TrustOf(int id)
        {
            int t = _m.Trust.TryGetValue(id, out int v) ? v : 0;
            return t + (_m.P.Trust - 500) / 5;
        }

        private void AddTrust(int id, int by)
        {
            int t = _m.Trust.TryGetValue(id, out int v) ? v : 0;
            t += by; if (t > 1000) t = 1000; if (t < -1000) t = -1000;
            _m.Trust[id] = t;
        }

        private int NpcSlot(int id) { for (int e = 0; e < _p.EntityCount; e++) if (_p.EntityKind[e] == SpatialKind.Npc && _p.EntityId[e] == id) return e; return -1; }
        private int Look(int e) => _p.EntityLook != null ? _p.EntityLook[e] : 0;

        // ================================================================ hearing (its own inbox)

        private void Hear(long tick)
        {
            var m = _m; var p = _p;
            if (p.Heard == null) return;
            int newest = m.LastHeard;
            for (int i = p.HeardCount - 1; i >= 0; i--)
            {
                var h = p.Heard[i];
                if (h.Message <= m.LastHeard) continue;
                if (h.Message > newest) newest = h.Message;
                if (h.Speaker <= 0 || h.Speaker == p.Actor) continue;
                switch ((GestureAct)h.Act)
                {
                    case GestureAct.Report: if (h.R1.Kind == ReferentKind.Place && h.R2.Kind == ReferentKind.Class) HearPlace(in h, tick); break;
                    case GestureAct.Offer: if (h.ToMe && h.Corr != 0) HearOffer(in h, tick); break;
                    case GestureAct.Accept: case GestureAct.Promise: case GestureAct.Refuse: if (h.ToMe && h.Corr != 0) { HearAnswer(in h, tick); if (h.Act == (byte)GestureAct.Refuse) HearConflict(in h, tick); } break;
                    case GestureAct.NeedFood: if (h.ToMe) { m.ShareTo = h.Speaker; m.ShareNode = h.SpeakerNode; m.ShareSeen = tick; } break;
                    case GestureAct.Threaten: case GestureAct.Surrender: HearConflict(in h, tick); break; // S5
                }
            }
            m.LastHeard = newest;
            // told places decay; seeing the place confirms or refutes them
            int sight = p.Sight > 0 ? p.Sight : 3;
            for (int i = m.Told.Count - 1; i >= 0; i--)
            {
                var t = m.Told[i];
                if (tick - t.Tick > ToldTicks) { m.Told.RemoveAt(i); continue; }
                if (_g.Distance(p.Node, t.Node) > sight - 2) continue;
                int k = -1;
                for (int j = 0; j < m.Memory.Count; j++) if (m.Memory[j].Class == t.Class && _g.Distance(m.Memory[j].Node, t.Node) <= 1) { k = j; break; }
                if (k >= 0)
                {
                    var x = m.Memory[k]; if (x.Told == 0) x.Told = t.From; m.Memory[k] = x;
                    ToldConfirmed++; AddTrust(t.From, 30);
                }
                else if (p.EntityCount < ObsSchema.Entities && _g.Distance(p.Node, t.Node) <= 1) { ToldWrong++; AddTrust(t.From, -100); } // standing there, nothing of the kind in an uncrowded view: wrong or stale
                else continue;
                m.Told.RemoveAt(i);
            }
            // where its partners in exchange are
            for (int i = 0; i < m.Deals.Count; i++)
            {
                var d = m.Deals[i];
                int e = NpcSlot(d.Partner);
                if (e >= 0) { d.PartnerNode = p.EntityNode[e]; m.Deals[i] = d; }
            }
        }

        private void HearPlace(in HeardMsg h, long tick)
        {
            var m = _m;
            if (TrustOf(h.Speaker) < -300) return;
            int node = h.R1.Id, cls = h.R2.Id;
            if (!_g.IsValid(node) || cls == 0) return;
            for (int j = 0; j < m.Memory.Count; j++) if (m.Memory[j].Class == cls && _g.Distance(m.Memory[j].Node, node) <= 1) return; // it knows it already
            for (int j = 0; j < m.Told.Count; j++)
                if (m.Told[j].Class == cls && m.Told[j].Node == node) { var t = m.Told[j]; t.Tick = tick; t.From = h.Speaker; m.Told[j] = t; return; }
            if (m.Told.Count >= HeuristicMind.ToldCap)
            {
                int old = 0;
                for (int j = 1; j < m.Told.Count; j++) if (m.Told[j].Tick < m.Told[old].Tick) old = j;
                m.Told.RemoveAt(old);
            }
            m.Told.Add(new HTold { Node = node, Class = cls, Ware = (Ware)h.R2.Ware, From = h.Speaker, Tick = tick });
            HeardPlaces++;
        }

        private int DealOf(uint corr) { for (int i = 0; i < _m.Deals.Count; i++) if (_m.Deals[i].Corr == corr) return i; return -1; }

        private void AddDeal(in HDeal d)
        {
            var m = _m;
            if (m.Deals.Count >= HeuristicMind.DealCap)
            {
                int drop = -1;
                for (int i = 0; i < m.Deals.Count; i++) if (m.Deals[i].Stage == 3) { drop = i; break; }
                if (drop < 0) drop = 0;
                m.Deals.RemoveAt(drop);
            }
            m.Deals.Add(d);
        }

        private void HearOffer(in HeardMsg h, long tick)
        {
            int i = DealOf(h.Corr);
            if (i >= 0)
            {
                // the promiser brings what it promised: it is held out now
                var d = _m.Deals[i];
                if (d.Role == 1 && d.Stage == 2) { d.Stage = 1; d.Deadline = tick + DealWait * 2; d.PartnerNode = h.SpeakerNode; _m.Deals[i] = d; }
                return;
            }
            if (h.R1.Kind != ReferentKind.Lot) return;
            AddDeal(new HDeal { Corr = h.Corr, Partner = h.Speaker, PartnerNode = h.SpeakerNode, Role = 2, Stage = 0, Give = (Ware)h.R1.Ware, Get = (Ware)h.R2.Ware, Since = tick });
        }

        private void HearAnswer(in HeardMsg h, long tick)
        {
            int i = DealOf(h.Corr);
            if (i < 0) return;
            var d = _m.Deals[i];
            if (d.Role != 1 || d.Stage != 0) return;
            if (h.Act == (byte)GestureAct.Accept) { d.Stage = 1; d.Deadline = tick + DealWait * 2; OffersAccepted++; }
            else if (h.Act == (byte)GestureAct.Promise) { d.Stage = 2; d.WasPromised = true; d.Deadline = tick + PromiseTicks; OffersPromised++; }
            else { d.Stage = 3; OffersRefused++; }
            d.PartnerNode = h.SpeakerNode;
            _m.Deals[i] = d;
        }

        /// <summary>The previous control was a TAKE from a person, accepted: what was held out to it arrived (its own proprioception).</summary>
        private void JudgeSocial(MotorStatus st, long tick)
        {
            var m = _m;
            if (m.LastControl == Prim.Take && m.LastTargetKind == TargetKind.Npc && st == MotorStatus.Accepted)
            {
                for (int i = 0; i < m.Deals.Count; i++)
                {
                    var d = m.Deals[i];
                    if (d.Partner != m.LastTargetId || d.Received || d.Stage == 0 || d.Stage == 3) continue;
                    d.Received = true; HandOversTaken++;
                    if (SocialWP4) Bump(m.Helped, d.Partner, 1); // D30 WP4: what this person gave it (reciprocity)
                    if (d.Role == 1) AddTrust(d.Partner, 60);
                    m.Deals[i] = d;
                    break;
                }
            }
            // an accepted USE of a place it was told of: told knowledge used
            if (m.LastControl == Prim.Use && st == MotorStatus.Accepted && m.LastTargetKind != TargetKind.Npc && m.LastTargetKind != TargetKind.Placement)
            {
                int k = m.FindMem(m.LastTargetKind, m.LastTargetId);
                if (k >= 0 && m.Memory[k].Told != 0) { ToldUsed++; m.ToldUses++; }
            }
        }

        // ================================================================ deal book-keeping (each decision)

        private void TendDeals(long tick)
        {
            var m = _m;
            for (int i = 0; i < m.Deals.Count; i++)
            {
                var d = m.Deals[i];
                if (d.Stage == 3) continue;
                if (d.Role == 1)
                {
                    // both hand-overs happened: the exchange is complete
                    if (d.Received && !d.Delivered && Carried(d.Give) < d.GiveHad)
                    {
                        d.Delivered = true; ExchangesDone++; m.Exchanges++;
                        if (d.WasPromised) { PromisesKept++; AddTrust(d.Partner, 100); }
                        d.Stage = 3;
                    }
                    else if (d.Stage == 0 && tick - d.Since > DealWait) d.Stage = 3; // no answer
                    else if (d.Stage == 1 && !d.Received && tick > d.Deadline) d.Stage = 3;
                    else if (d.Stage == 2 && tick > d.Deadline && !d.Received)
                    {
                        if (Carried(d.Give) < d.GiveHad)
                        {
                            // the promiser took what it was offered and did not bring what it promised: a broken promise
                            PromisesBroken++; AddTrust(d.Partner, -500);
                            m.Broken[d.Partner] = (m.Broken.TryGetValue(d.Partner, out int b) ? b : 0) + 1;
                        }
                        d.Stage = 3;
                    }
                    else if (d.Received && d.Delivered) d.Stage = 3;
                }
                else
                {
                    if (d.Stage == 0 && tick - d.Since > DealWait) d.Stage = 3; // it never answered
                    else if (d.Stage == 1 && (d.Received || tick - d.Since > DealWait * 2)) d.Stage = 3;
                    else if (d.Stage == 2 && !d.Received && tick - d.Since > DealWait * 2) d.Stage = 3; // it never took the goods: nothing owed
                    else if (d.Stage == 2 && d.Received && !d.Delivered && tick > d.Deadline) { d.Stage = 3; PromisesDropped++; m.BrokeOwn++; }
                    else if (d.Stage == 2 && d.Delivered) { d.Stage = 3; m.Kept++; }
                }
                m.Deals[i] = d;
            }
        }

        // ================================================================ values (its own needs and plans)

        /// <summary>What a unit of a ware is worth to this person now (needs, plans, tools, surplus).</summary>
        private int ValueOf(Ware w)
        {
            if (w == Ware.None) return 0;
            int carried = Carried(w);
            int v = 100;
            if (Means.Foods.Contains(w)) v = carried >= 2 ? 60 : 150 + Need(NeedChannel.Hunger) / 2;
            else if (Means.RawWares.Contains(w)) v = 90 + MaterialValue(w) + _m.P.PreferenceOf(w, Means.RawWares) / 10;
            if (StackNeeds(w)) v += 400;
            if (carried == 0 && _m.ToolableUses.TryGetValue((int)w, out int u) && u > 0) v += 150;
            if (TradeValueByNeeds && !Means.Foods.Contains(w) && Means.Made.Contains(w)) { int gv = GoodValue(w); if (gv > 0 && 100 + gv > v) v = 100 + gv; } // D18.3 option: a made good is worth what it would relieve for the person
            return v;
        }

        // ================================================================ candidates

        private void AddSocial(int opportunity, long tick)
        {
            var m = _m; var P = m.P;
            Hear(tick);
            TendDeals(tick);
            var self = State.Population.Find(_p.Actor);
            if (self == null) return;
            bool child = self.Stage == LifeStage.Child;
            // ---- deals in progress first ----
            if (DealAction(opportunity, tick, out var ds, out int dsc)) { _tradeStep = ds; _cands.Add(new Cand { Goal = HGoal.Trade, Arg = 0, Score = dsc }); }
            else if (!child && OfferAction(opportunity, tick, out var os, out int osc)) { _tradeStep = os; _cands.Add(new Cand { Goal = HGoal.Trade, Arg = 0, Score = osc }); }
            // ---- a promise it made ----
            for (int i = 0; i < m.Deals.Count; i++)
            {
                var d = m.Deals[i];
                if (d.Role != 2 || d.Stage != 2 || !d.Received || d.Delivered) continue;
                int v = 160 + P.Reciprocity / 2 + TrustOf(d.Partner) / 10 - opportunity;
                _cands.Add(new Cand { Goal = HGoal.Fulfil, Arg = (int)(d.Corr & 0x7FFFFFFF), Score = v });
                break;
            }
            // ---- ask for food / share food ----
            if (ShareAction(opportunity, tick, out var ss, out int ssc)) { _shareStep = ss; _cands.Add(new Cand { Goal = HGoal.Share, Arg = 0, Score = ssc }); }
            // ---- tell ----
            if (TellAction(opportunity, tick, out var ts, out int tsc)) { _tellStep = ts; _cands.Add(new Cand { Goal = HGoal.Tell, Arg = ts.TargetId, Score = tsc }); }
            // ---- visit a told place ----
            if (VisitAction(opportunity, tick, out var vs, out int vsc)) { _visitStep = vs; _cands.Add(new Cand { Goal = HGoal.Visit, Arg = vs.Node, Score = vsc }); }
        }

        private bool PlanSocial(HGoal goal, int arg, out HPlanStep step)
        {
            step = default;
            switch (goal)
            {
                case HGoal.Tell: step = _tellStep; TellChosen(); return true;
                case HGoal.Visit: step = _visitStep; VisitsChosen++; return true;
                case HGoal.Trade: step = _tradeStep; return true;
                case HGoal.Share:
                    step = _shareStep;
                    if (step.Kind == HStep.UseEntity) { if (KinData.RHat(State.Population.Find(_p.Actor)?.Mind, step.TargetId) > 0) SharesToKin++; else SharesToOther++; } // D30 WP4 counters (observer only)
                    return true;
                case HGoal.Fulfil: return PlanFulfil(arg, out step);
            }
            return false;
        }

        private void TellChosen()
        {
            if (_tellStep.R1.Kind == ReferentKind.Place) TellsPlace++; else TellsTeach++;
            _m.ToldTo[_tellStep.TargetId] = _p.Tick;
            _m.TellNext++;
        }

        private HPlanStep GestureStep(GestureAct act, int partner, int node, Referent r1, Referent r2, int quantity, uint corr, int within, string why) =>
            new HPlanStep { Kind = HStep.Gesture, Act = (byte)act, TargetKind = TargetKind.Npc, TargetId = partner, Node = node, R1 = r1, R2 = r2, Quantity = (short)quantity, Corr = corr, Count = within, Mem = -1, Cost = 1, Why = why };

        private Referent LotRef(Ware w)
        {
            int k = CarrySlotOf(w);
            int lot = k >= 0 && _p.CarryLot != null ? _p.CarryLot[k] : 0;
            return new Referent { Kind = ReferentKind.Lot, Id = lot, Ware = (short)w };
        }

        private uint NewCorr() { _m.DealSeq++; return (uint)(((_p.Actor & 0xFFFFF) << 12) | (_m.DealSeq & 0xFFF)); }

        // ---- telling ----

        private bool TellAction(int opportunity, long tick, out HPlanStep step, out int score)
        {
            step = default; score = 0;
            var m = _m; var P = m.P;
            int best = -1, bd = 99;
            for (int e = 0; e < _p.EntityCount; e++)
            {
                if (_p.EntityKind[e] != SpatialKind.Npc) continue;
                int id = _p.EntityId[e], look = Look(e), d = _g.Distance(_p.Node, _p.EntityNode[e]);
                if ((look & Percept.Look.Infant) != 0 || !Awake(e) || d > State.Tuning.Unification.UN5.TellRange) continue;
                if (m.ToldTo.TryGetValue(id, out long last) && tick - last < TellCooldown) continue;
                if (d < bd) { bd = d; best = e; }
            }
            if (best < 0) return false;
            int lk = Look(best);
            bool young = (lk & Percept.Look.StageMask) == 2, kin = (lk & (Percept.Look.Kin | Percept.Look.MyChild)) != 0;
            // what it can tell: designs, recipes, then the places it knows (one per kind of thing, nearest)
            _topics.Clear();
            if (++_topicCall == int.MaxValue) { System.Array.Clear(_topicStamp, 0, _topicStamp.Length); _topicCall = 1; }
            foreach (var d in Means.Designs) if (d.PlaceRow != null && Knowledge.KnowsDesign(_b, d.Design)) _topics.Add(-(int)d.Design);
            for (int r = 0; r < Catalogue.Recipes.Count && r < BrainState.RecipeBits; r++) if (Knowledge.Knows(_b, KnowledgeKind.Recipe, r)) _topics.Add(-100000 - r);
            int k0 = _topics.Count;
            for (int i = 0; i < m.Memory.Count; i++)
            {
                var x = m.Memory[i];
                if (x.AvoidUntil > tick || x.Class == 0 || x.Class == Percept.ClassSaltWater) continue;
                if (x.Kind != TargetKind.WaterPoint && x.Kind != TargetKind.RawNode && x.Kind != TargetKind.ForagePlace && x.Kind != TargetKind.Building) continue;
                // D28 WP2 (batch 2): the topic already held for this class, found by a per-call class slot. A place topic is
                // added only when its class has none, so the slot names the one entry the old scan of _topics would find.
                int cls = x.Class;
                if (cls >= 0 && cls < TopicClassSlots)
                {
                    if (_topicStamp[cls] == _topicCall)
                    {
                        int j = _topicAt[cls], t = _topics[j];
                        if (_g.Distance(_p.Node, x.Node) < _g.Distance(_p.Node, m.Memory[t].Node)) _topics[j] = i;
                    }
                    else { _topicStamp[cls] = _topicCall; _topicAt[cls] = _topics.Count; _topics.Add(i); }
                    continue;
                }
                bool dup = false;
                for (int j = 0; j < _topics.Count; j++) { int t = _topics[j]; if (t >= 0 && m.Memory[t].Class == x.Class) { dup = true; if (_g.Distance(_p.Node, x.Node) < _g.Distance(_p.Node, m.Memory[t].Node)) _topics[j] = i; break; } }
                if (!dup) _topics.Add(i);
            }
            if (MemoCrossCheck) { MemoChecks++; TopicsCheck(k0, tick); }
            if (_topics.Count == 0) return false;
            int teachable = 0;
            foreach (int t in _topics) if (t < 0) teachable++;
            int pick = young && teachable > 0 ? _topics[(m.TellNext & 0x7FFFFFFF) % teachable] : _topics[(m.TellNext & 0x7FFFFFFF) % _topics.Count]; // the teachable topics come first in the list
            Referent r1, r2 = default; GestureAct act;
            if (pick <= -100000) { act = GestureAct.Teach; r1 = new Referent { Kind = ReferentKind.Recipe, Id = -pick - 100000 }; }
            else if (pick < 0) { act = GestureAct.Teach; r1 = new Referent { Kind = ReferentKind.Design, Id = -pick }; }
            else
            {
                var x = m.Memory[pick];
                act = GestureAct.Report;
                r1 = new Referent { Kind = ReferentKind.Place, Id = x.Node };
                var w = x.Kind == TargetKind.Building ? (SeenSlot(in x, x.Show0, tick) > 0 ? x.Show0 : Ware.None) : CatalogueMeans.WareOfClass(x.Class);
                r2 = new Referent { Kind = ReferentKind.Class, Id = x.Class, Ware = (short)w };
            }
            int v = TellBase + P.Sociability / 5 + (young || kin ? P.Nurturing / 2 : 0);
            score = v - opportunity / 2;
            if (score <= 0) return false;
            step = GestureStep(act, _p.EntityId[best], _p.EntityNode[best], r1, r2, 0, 0, State.Tuning.Unification.UN5.TellRange, act == GestureAct.Teach ? "teach" : "tell a place");
            return true;
        }

        /// <summary>D30 (station location knowledge): the listener is seen carrying a made good (not a raw ware, not a food); the teller
        /// remembers a station whose recipe takes it, or takes what that recipe makes (two steps: the mill and the bakery for wheat).
        /// Returns that station's memory index (rotating over the ones it knows), or -1. Only what the teller sees and remembers.</summary>
        private int StationForShown(int e)
        {
            if (_p.EntityShows == null || _g.Distance(_p.Node, _p.EntityNode[e]) > 2) return -1;
            _shownStations.Clear();
            for (int k = 0; k < Percept.StoreShows; k++)
            {
                var w = _p.EntityShows[e * Percept.StoreShows + k];
                if (w == Ware.None || Means.RawWares.Contains(w) || Means.Foods.Contains(w)) continue;
                foreach (var r in Catalogue.Recipes)
                {
                    if (r.GrowTicks > 0 || !Takes(r, w)) continue;
                    AddShownStation(r.Station);
                    foreach (var o in r.Outputs)
                        if (o.Ware != w)
                            foreach (var r2 in Catalogue.Recipes) if (r2.GrowTicks == 0 && Takes(r2, o.Ware)) AddShownStation(r2.Station);
                }
            }
            if (_shownStations.Count == 0) return -1;
            return _shownStations[(_m.TellNext & 0x7FFFFFFF) % _shownStations.Count];
        }

        private void AddShownStation(ushort design)
        {
            int k = Known(TargetKind.Building, design);
            if (k >= 0 && _m.Memory[k].AvoidUntil <= _p.Tick && !_shownStations.Contains(k)) _shownStations.Add(k);
        }

        private readonly System.Collections.Generic.List<int> _shownStations = new System.Collections.Generic.List<int>();

        private readonly System.Collections.Generic.List<int> _topics = new System.Collections.Generic.List<int>();
        /// <summary>D28 WP2: per perceived class (catalogue ids and 3000 + ware fit below 8192), the call that last added a place
        /// topic for it and that topic's index (a scratch, never state).</summary>
        private const int TopicClassSlots = 8192;

        /// <summary>D28 WP2 cross-check: the place topics as the original scan of the topic list makes them.</summary>
        private void TopicsCheck(int k0, long tick)
        {
            var m = _m;
            var l = new System.Collections.Generic.List<int>();
            for (int k = 0; k < k0; k++) l.Add(_topics[k]);
            for (int i = 0; i < m.Memory.Count; i++)
            {
                var x = m.Memory[i];
                if (x.AvoidUntil > tick || x.Class == 0 || x.Class == Percept.ClassSaltWater) continue;
                if (x.Kind != TargetKind.WaterPoint && x.Kind != TargetKind.RawNode && x.Kind != TargetKind.ForagePlace && x.Kind != TargetKind.Building) continue;
                bool dup = false;
                for (int j = 0; j < l.Count; j++) { int t = l[j]; if (t >= 0 && m.Memory[t].Class == x.Class) { dup = true; if (_g.Distance(_p.Node, x.Node) < _g.Distance(_p.Node, m.Memory[t].Node)) l[j] = i; break; } }
                if (!dup) l.Add(i);
            }
            if (l.Count != _topics.Count) MemoMismatch("TellAction topics count " + _topics.Count + " != " + l.Count);
            for (int k = 0; k < l.Count; k++) if (l[k] != _topics[k]) MemoMismatch("TellAction topic " + k + " " + _topics[k] + " != " + l[k]);
        }
        private readonly int[] _topicStamp = new int[TopicClassSlots], _topicAt = new int[TopicClassSlots];
        private int _topicCall;

        // ---- visiting a told place ----

        private bool VisitAction(int opportunity, long tick, out HPlanStep step, out int score)
        {
            step = default; score = 0;
            var m = _m; var P = m.P;
            int best = -1, bs = 0;
            for (int i = 0; i < m.Told.Count; i++)
            {
                var t = m.Told[i];
                bool known = false;
                foreach (var x in m.Memory) if (x.Class == t.Class && x.AvoidUntil <= tick) { known = true; break; }
                if (known) continue;
                int v = VisitBase + P.Curiosity / 8 + TrustOf(t.From) / 10;
                if (t.Class == Percept.ClassFreshWater) v += Need(NeedChannel.Thirst) / 2;
                else if (t.Ware != Ware.None && Means.Foods.Contains(t.Ware)) v += Need(NeedChannel.Hunger) / 2;
                else if (t.Ware != Ware.None && Means.RawWares.Contains(t.Ware)) v += MaterialValue(t.Ware) + (DesignCollects(t.Ware) ? 120 : 0);
                v -= _g.Distance(_p.Node, t.Node) * 4;
                if (v > bs) { bs = v; best = i; }
            }
            if (best < 0) return Reference && SearchStation(opportunity, tick, out step, out score);
            score = bs - opportunity;
            if (score <= 0) return false;
            var tb = m.Told[best];
            step = new HPlanStep { Kind = HStep.Explore, Node = tb.Node, Mem = -1, Cost = _g.Distance(_p.Node, tb.Node) * 7, Why = "see a told place" };
            return true;
        }

        /// <summary>D30 (station location knowledge, search): it carries a made good (not raw, not food) that a recipe it knows takes,
        /// and it knows no station of any such recipe (neither seen nor told): it goes to look among the buildings it remembers, the one
        /// it saw longest ago first (seeing a station there makes it a memory). Its own memory and sight only.</summary>
        private bool SearchStation(int opportunity, long tick, out HPlanStep step, out int score)
        {
            step = default; score = 0;
            var m = _m;
            bool want = false;
            for (int s = 0; s < ObsSchema.CarrySlots && !want; s++)
            {
                var w = _carryWare[s];
                if (_carryCount[s] <= 0 || w == Ware.None || Means.RawWares.Contains(w) || Means.Foods.Contains(w)) continue;
                // a known recipe takes it and its station is unknown, or (two steps) the station is known but none of the stations that
                // take what it makes is (the mill is known, the bakery not); and no known route uses it already
                bool missing = false, usable = false;
                foreach (var r in Catalogue.Recipes)
                {
                    if (r.GrowTicks > 0 || !Takes(r, w) || !KnowsRecipe(r)) continue;
                    if (!StationKnown(r.Station)) { missing = true; continue; }
                    foreach (var o in r.Outputs)
                    {
                        if (o.Ware == w) continue;
                        if (Means.Foods.Contains(o.Ware)) { usable = true; continue; }
                        foreach (var r2 in Catalogue.Recipes)
                            if (r2.GrowTicks == 0 && Takes(r2, o.Ware) && KnowsRecipe(r2)) { if (StationKnown(r2.Station)) usable = true; else missing = true; }
                    }
                }
                want = missing && !usable;
            }
            if (!want) return false;
            int best = -1; long oldest = long.MaxValue;
            for (int i = 0; i < m.Memory.Count; i++)
            {
                var x = m.Memory[i];
                if (x.Kind != TargetKind.Building || x.AvoidUntil > tick || _g.Distance(_p.Node, x.Node) < 4) continue;
                if (x.Seen < oldest) { oldest = x.Seen; best = i; }
            }
            if (best < 0) return false;
            var tb = m.Memory[best];
            score = VisitBase + m.P.Curiosity / 8 + 120 - _g.Distance(_p.Node, tb.Node) * 4 - opportunity;
            if (score <= 0) return false;
            StationSearches++;
            step = new HPlanStep { Kind = HStep.Explore, Node = tb.Node, Mem = -1, Cost = _g.Distance(_p.Node, tb.Node) * 7, Why = "look for a station" };
            return true;
        }
        public long StationSearches;
        private bool StationKnown(ushort design) => Known(TargetKind.Building, design) >= 0 || ToldOf(design) >= 0;

        private bool DesignCollects(Ware w)
        {
            foreach (var d in Means.Designs) if (d.Collects == w && Knowledge.KnowsDesign(_b, d.Design)) return true;
            return false;
        }

        /// <summary>A told place of a catalogue id (water: the fresh-water class), for the planner's searches; -1 none.</summary>
        private int ToldFor(int cat)
        {
            var m = _m; int best = -1, bd = int.MaxValue;
            for (int i = 0; i < m.Told.Count; i++)
            {
                var t = m.Told[i];
                int c = t.Class == Percept.ClassFreshWater ? Means.WaterCat : t.Class;
                if (c != cat) continue;
                int d = _g.Distance(_p.Node, t.Node);
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        private bool ToldRaw(Ware w)
        {
            int cls = CatalogueMeans.ClassOfWare(w);
            foreach (var t in _m.Told) if (t.Class == cls) return true;
            return false;
        }

        // ---- exchange ----

        private bool DealAction(int opportunity, long tick, out HPlanStep step, out int score)
        {
            step = default; score = 0;
            var m = _m; var P = m.P;
            for (int i = 0; i < m.Deals.Count; i++)
            {
                var d = m.Deals[i];
                if (d.Stage == 3) continue;
                int e = NpcSlot(d.Partner);
                if (d.Role == 2 && d.Stage == 0)
                {
                    // an offer heard: answer it by its own valuation and its trust in the offerer
                    if (e < 0) continue;
                    var node = _p.EntityNode[e];
                    bool broken = m.Broken.TryGetValue(d.Partner, out int bk) && bk > 0;
                    int trust = TrustOf(d.Partner);
                    int gain = ValueOf(d.Give) - ValueOf(d.Get) + (P.Reciprocity - 500) / 8 + trust / 8;
                    bool has = d.Get != Ware.None && Carried(d.Get) > 0;
                    if (broken || trust < -300 || gain <= 0 || d.Get == Ware.None)
                    {
                        Audit(broken ? 10 : trust < -300 ? 11 : d.Get == Ware.None ? 14 : StackNeeds(d.Get) ? 13 : 12);
                        if (broken) RefusedForBroken++;
                        step = GestureStep(GestureAct.Refuse, d.Partner, node, default, new Referent { Kind = ReferentKind.Ware, Ware = (short)d.Get }, 0, d.Corr, 3, "refuse an offer");
                    }
                    else if (has) { Audit(15); step = GestureStep(GestureAct.Accept, d.Partner, node, LotRef(d.Get), new Referent { Kind = ReferentKind.Ware, Ware = (short)d.Give }, 1, d.Corr, 1, "accept an offer"); }
                    else if (CanGet(d.Get) && P.Reciprocity + P.Trust > 600)
                    { Audit(16); step = GestureStep(GestureAct.Promise, d.Partner, node, new Referent { Kind = ReferentKind.Ware, Ware = (short)d.Get }, new Referent { Kind = ReferentKind.Ware, Ware = (short)d.Give }, 1, d.Corr, 1, "promise"); }
                    else { Audit(14); step = GestureStep(GestureAct.Refuse, d.Partner, node, default, new Referent { Kind = ReferentKind.Ware, Ware = (short)d.Get }, 0, d.Corr, 3, "refuse an offer"); }
                    score = 520; return true;
                }
                if (!d.Received && (d.Stage == 1 || d.Stage == 2 && d.Role == 2) && e >= 0 && (EntField(e, FBits) & Percept.Bits.HeldOutToMe) != 0)
                {
                    step = new HPlanStep { Kind = HStep.Take, TargetKind = TargetKind.Npc, TargetId = d.Partner, Node = _p.EntityNode[e], Mem = -1, Why = "take what is held out" };
                    score = 500; return true;
                }
                if (d.Role == 1 && d.Stage == 0 && e >= 0)
                {
                    step = new HPlanStep { Kind = HStep.Wait, Why = "wait for an answer" };
                    score = 300 + P.Patience / 10; return true;
                }
                if (d.Role == 1 && d.Stage == 1 && !d.Received && e >= 0)
                {
                    step = new HPlanStep { Kind = HStep.Follow, Node = _p.EntityNode[e], Mem = -1, Why = "go to take" };
                    score = 300; return true;
                }
                if (d.Role == 2 && d.Stage != 0 && !d.Received && e >= 0 && tick - d.Since < DealWait)
                {
                    step = new HPlanStep { Kind = HStep.Wait, Why = "wait for the goods" };
                    score = 260; return true;
                }
            }
            // a broken promise: the promiser is accused when seen (once)
            for (int i = 0; i < m.Deals.Count; i++)
            {
                var d = m.Deals[i];
                if (d.Role != 1 || d.Accused || !m.Broken.ContainsKey(d.Partner) || d.Received) continue;
                int e = NpcSlot(d.Partner);
                if (e < 0 || !Awake(e)) continue;
                step = GestureStep(GestureAct.Accuse, d.Partner, _p.EntityNode[e], new Referent { Kind = ReferentKind.Person, Id = d.Partner }, new Referent { Kind = ReferentKind.Ware, Ware = (short)d.Get }, 0, d.Corr, 3, "accuse");
                score = 150 + P.Aggression / 5 - opportunity / 2;
                if (score > 0) return true;
            }
            return false;
        }

        /// <summary>A ware it could bring (carried, or a known means to forage or collect it: the planner finds a step).</summary>
        private bool CanGet(Ware w)
        {
            if (Carried(w) > 0) return true;
            int save = _expansions;
            bool ok = PlanWare(w, 1, out _);
            _expansions = save;
            return ok;
        }

        /// <summary>D18.3 audit (counters only, no behaviour): why an offer was or was not made at a decision, and why an offer heard was
        /// answered as it was. Indexes: see <see cref="TradeAuditNames"/>.</summary>
        public readonly long[] TradeAudit = new long[TradeAuditNames.Length];
        public static readonly ReadOnlyArray<string> TradeAuditNames = new ReadOnlyArray<string>(
            "offer_no_want", "offer_no_want_with_made_surplus", "offer_no_give", "offer_give_too_dear", "offer_no_partner_near", "offer_score_low", "offer_candidate", "offer_candidate_partner_shows_want", "offer_candidate_for_food", "offer_candidate_give_made_good",
            "answer_refuse_broken", "answer_refuse_distrust", "answer_refuse_no_gain", "answer_refuse_no_gain_get_needed", "answer_refuse_cannot_bring", "answer_accept", "answer_promise",
            "offer_partner_too_far", "offer_surplus_made"
        );
        private void Audit(int i) { TradeAudit[i]++; }

        /// <summary>D18.3 (off by default; runner <c>--surplus-offers 1</c>): a person carrying a surplus of a good it made (two or more of a
        /// made ware its plans do not need, or food that keeps beyond its hand reserve) wants an input of a recipe it knows for that good
        /// (to make it again), so it may offer the surplus for that input. Generic over recipes; no profession, no oracle.</summary>
        public bool SurplusOffers;
        /// <summary>D18.3 (off by default): a made good is valued in exchange by what it would relieve for the valuer (its own needs,
        /// as when deciding to make it: <c>GoodValue</c>), not at the flat 100.</summary>
        public bool TradeValueByNeeds;
        /// <summary>D18.3: how far (edges) a person looks for a partner to offer to (4 = today).</summary>
        public int TradeReach = 4;

        private bool SurplusWant(out Ware want, out int value)
        {
            want = Ware.None; value = 0;
            int hand = 1 + _m.P.RiskAversion / 400;
            for (int k = 0; k < ObsSchema.CarrySlots; k++)
            {
                var w = _carryWare[k];
                if (w == Ware.None || !Means.Made.Contains(w) || StackNeeds(w)) continue;
                int n = Carried(w);
                bool surplus = Means.Foods.Contains(w) ? n > hand : n >= 2;
                if (!surplus) continue;
                foreach (var pr in Means.Producers(w))
                {
                    if (pr.Effect != EffectKind.RecipeWork || !KnowsRecipe(pr.Recipe)) continue;
                    foreach (var q in pr.Recipe.Inputs)
                    {
                        if (q.Ware == w || Carried(q.Ware) > 0 || !Means.RawWares.Contains(q.Ware)) continue;
                        want = q.Ware; value = 350; return true;
                    }
                }
            }
            return false;
        }

        private bool OfferAction(int opportunity, long tick, out HPlanStep step, out int score)
        {
            step = default; score = 0;
            var m = _m; var P = m.P;
            for (int i = 0; i < m.Deals.Count; i++) if (m.Deals[i].Stage != 3) return false;
            // what it wants: a ware its plans need, or food when hungry with none in hand
            Ware want = Ware.None; int vw = 0;
            foreach (var w in Means.RawWares) { if (Carried(w) > 0 || !StackNeeds(w)) continue; int v = ValueOf(w); if (v > vw) { vw = v; want = w; } }
            int foodHeld = 0; foreach (var f in Means.Foods) foodHeld += Carried(f);
            if (foodHeld == 0 && Need(NeedChannel.Hunger) >= 450)
                foreach (var f in Means.Foods) { int v = ValueOf(f); if (v > vw) { vw = v; want = f; } }
            if (SurplusOffers && (want == Ware.None || vw < 350) && SurplusWant(out var sw, out int sv)) { want = sw; vw = sv; Audit(18); } // D18.3 option
            if (want == Ware.None || vw < 350)
            {
                Audit(0);
                for (int k = 0; k < ObsSchema.CarrySlots; k++) if (_carryWare[k] != Ware.None && _carryCount[k] > 1 && Means.Made.Contains(_carryWare[k])) { Audit(1); break; }
                return false;
            }
            // what it can spare: the carried ware it values least
            Ware give = Ware.None; int vg = int.MaxValue;
            for (int k = 0; k < ObsSchema.CarrySlots; k++)
            {
                var w = _carryWare[k];
                if (w == Ware.None || _carryCount[k] <= 0 || w == want || StackNeeds(w)) continue;
                int v = ValueOf(w);
                if (v < vg) { vg = v; give = w; }
            }
            if (give == Ware.None) { Audit(2); return false; }
            if (vg + 100 > vw) { Audit(3); return false; }
            // to whom: the nearest awake person it trusts enough who is seen carrying what it wants (else carrying anything: it may promise)
            int best = -1, bd = 99; bool seen = false, far = false;
            for (int e = 0; e < _p.EntityCount; e++)
            {
                if (_p.EntityKind[e] != SpatialKind.Npc || !Awake(e) || (EntField(e, FBits) & Percept.Bits.Carrying) == 0) continue;
                int id = _p.EntityId[e], look = Look(e);
                if ((look & Percept.Look.Infant) != 0 || (look & Percept.Look.StageMask) == 2) continue;
                if (m.Broken.ContainsKey(id) || TrustOf(id) < -100) continue;
                if (m.OfferedTo.TryGetValue(id, out long last) && tick - last < OfferCooldown) continue;
                int d = _g.Distance(_p.Node, _p.EntityNode[e]);
                if (d > TradeReach) { far = true; continue; }
                bool shows = false;
                if (_p.EntityShows != null) for (int k = 0; k < Percept.StoreShows; k++) if (_p.EntityShows[e * Percept.StoreShows + k] == want) shows = true;
                if (shows && !seen || shows == seen && d < bd) { bd = d; best = e; seen = shows; }
            }
            if (best < 0) { Audit(far ? 17 : 4); return false; }
            score = (vw - vg) / 3 + P.Reciprocity / 10 + P.Sociability / 10 + (seen ? 150 : -50) - opportunity;
            if (score <= 0) { Audit(5); return false; }
            Audit(6); if (seen) Audit(7); if (Means.Foods.Contains(want)) Audit(8); if (Means.Made.Contains(give)) Audit(9);
            step = GestureStep(GestureAct.Offer, _p.EntityId[best], _p.EntityNode[best], LotRef(give), new Referent { Kind = ReferentKind.Ware, Ware = (short)want }, 1, 0, 1, "offer " + give + " for " + want);
            step.Source = give;
            return true;
        }

        private bool PlanFulfil(int arg, out HPlanStep step)
        {
            step = default;
            var m = _m;
            int i = -1;
            for (int k = 0; k < m.Deals.Count; k++) if ((int)(m.Deals[k].Corr & 0x7FFFFFFF) == arg) { i = k; break; }
            if (i < 0) return false;
            var d = m.Deals[i];
            if (Carried(d.Get) > 0)
            {
                if (d.PartnerNode < 0) return false;
                step = GestureStep(GestureAct.Offer, d.Partner, d.PartnerNode, LotRef(d.Get), new Referent { Kind = ReferentKind.Ware, Ware = (short)d.Give }, 1, d.Corr, 1, "bring what it promised");
                return true;
            }
            return PlanWare(d.Get, 1, out step);
        }

        // ---- sharing food ----

        private bool ShareAction(int opportunity, long tick, out HPlanStep step, out int score)
        {
            step = default; score = 0;
            var m = _m; var P = m.P;
            int foodHeld = 0; Ware food = Ware.None;
            foreach (var f in Means.Foods) { int c = Carried(f); if (c > 0 && food == Ware.None && Means.FeedRows.ContainsKey((int)f)) food = f; foodHeld += c; }
            // ask: hungry, nothing to eat in hand, someone it knows near
            if (foodHeld == 0 && Need(NeedChannel.Hunger) >= AskFoodFrom && tick - m.AskedFood > 600)
            {
                int best = -1, bd = 99;
                for (int e = 0; e < _p.EntityCount; e++)
                {
                    if (_p.EntityKind[e] != SpatialKind.Npc || !Awake(e)) continue;
                    int id = _p.EntityId[e], look = Look(e);
                    if ((look & Percept.Look.Infant) != 0) continue;
                    bool knows = id == m.Bond || (look & Percept.Look.Kin) != 0 || m.Familiar.TryGetValue(id, out int f) && f >= 30;
                    int d = _g.Distance(_p.Node, _p.EntityNode[e]);
                    if (!knows || d > 3 || (EntField(e, FBits) & Percept.Bits.Carrying) == 0) continue;
                    bool shows = false;
                    if (_p.EntityShows != null) for (int k = 0; k < Percept.StoreShows; k++) { var sw = _p.EntityShows[e * Percept.StoreShows + k]; if (sw != Ware.None && Means.Foods.Contains(sw)) shows = true; }
                    int rank = d - (shows ? 10 : 0);
                    if (rank < bd) { bd = rank; best = e; }
                }
                if (best >= 0)
                {
                    step = GestureStep(GestureAct.NeedFood, _p.EntityId[best], _p.EntityNode[best], new Referent { Kind = ReferentKind.Ware, Ware = (short)(Means.Foods.Count > 0 ? Means.Foods[0] : Ware.None) }, default, 1, 0, 3, "ask for food");
                    score = 200 + Need(NeedChannel.Hunger) / 3;
                    return true;
                }
            }
            // share: a person it knows asked, and it has food to spare
            if (m.ShareTo != 0 && food != Ware.None && tick - m.ShareSeen < 300)
            {
                int e = NpcSlot(m.ShareTo);
                if (e < 0) return false;
                int look = Look(e);
                int bond = m.ShareTo == m.Bond ? 150 : 0, kin = (look & Percept.Look.Kin) != 0 ? 150 : 0;
                int fam = m.Familiar.TryGetValue(m.ShareTo, out int fv) ? (fv > 300 ? 100 : fv / 3) : 0;
                if (SocialWP4)
                {
                    // D30 WP4: help by its own belief of relatedness (r-hat, by nurturing), by what that person gave it before (by
                    // reciprocity), and by its trust (a coercer it saw is helped less)
                    kin = Related(m.ShareTo) * (500 + P.Nurturing) / 1000;
                    int back = Get(m.Helped, m.ShareTo) * 40; if (back > 200) back = 200;
                    kin += back * P.Reciprocity / 1000 + TrustOf(m.ShareTo) / 5 - Get(m.Coercer, m.ShareTo) * 30;
                    if (Related(m.ShareTo) > 0) Wp4KinShares++;
                }
                score = ShareBase + P.Nurturing / 4 + P.Sociability / 5 + bond + kin + fam - Need(NeedChannel.Hunger) * 2 / 3 - (foodHeld <= 1 ? 120 : 0) - opportunity;
                if (score <= 0) return false;
                var row = Means.FeedRows[(int)food];
                step = new HPlanStep { Kind = HStep.UseEntity, Mem = -1, Node = _p.EntityNode[e], TargetKind = TargetKind.Npc, TargetId = m.ShareTo, Row = row, Source = food, Effect = EffectKind.Eat,
                    Cost = _g.Distance(_p.Node, _p.EntityNode[e]) * 7 + row.Ticks, Why = "share food" };
                return true;
            }
            return false;
        }

        // ================================================================ execution: GESTURE

        private BrainChoice ExecGesture(in HPlanStep s, in ActMask mask, ref Rng rng)
        {
            int e = NpcSlot(s.TargetId);
            int within = s.Count > 0 ? s.Count : 2;
            int node = e >= 0 ? _p.EntityNode[e] : s.Node;
            int d = _g.Distance(_p.Node, node);
            if (e >= 0 && d <= within && ActMask.Allows(mask.Control, (int)Prim.Gesture) && ActMask.Allows(mask.Gesture, s.Act))
            {
                var c = BrainChoice.Of(Prim.Gesture); c.Gesture = s.Act; c.Target = e;
                var r1 = s.R1;
                uint corr = s.Corr;
                var m = _m; long tick = _p.Tick;
                if (s.Act == (byte)GestureAct.Offer && corr == 0)
                {
                    // a new offer: the lot is named at the moment it is held out
                    corr = NewCorr();
                    AddDeal(new HDeal { Corr = corr, Partner = s.TargetId, PartnerNode = node, Role = 1, Stage = 0, Give = s.Source, Get = (Ware)s.R2.Ware, GiveHad = Carried(s.Source), Since = tick });
                    m.OfferedTo[s.TargetId] = tick; OffersMade++;
                }
                else if (corr != 0)
                {
                    int i = DealOf(corr);
                    if (i >= 0)
                    {
                        var dl = m.Deals[i];
                        if (s.Act == (byte)GestureAct.Accept && dl.Role == 2) { dl.Stage = 1; dl.GiveHad = Carried(dl.Get); }
                        else if (s.Act == (byte)GestureAct.Promise && dl.Role == 2) { dl.Stage = 2; dl.Deadline = tick + PromiseTicks; }
                        else if (s.Act == (byte)GestureAct.Refuse && dl.Role == 2) dl.Stage = 3;
                        else if (s.Act == (byte)GestureAct.Offer && dl.Role == 2) dl.Delivered = true; // it brings what it promised
                        else if (s.Act == (byte)GestureAct.Accuse) { dl.Accused = true; Accusations++; }
                        m.Deals[i] = dl;
                    }
                }
                if (s.Act == (byte)GestureAct.NeedFood) { m.AskedFood = tick; FoodAsked++; }
                if (s.Act == (byte)GestureAct.Report || s.Act == (byte)GestureAct.Teach) { } // counted when chosen
                _gp = true; _gR1 = r1; _gR2 = s.R2; _gQ = s.Quantity; _gCorr = corr;
                return Remember(c, TargetKind.Npc, s.TargetId);
            }
            if (e >= 0 && d <= within) return Remember(BrainChoice.Of(ActMask.Allows(mask.Control, (int)Prim.Wait) ? Prim.Wait : Prim.TurnRight));
            return Navigate(node, 0, within, in mask, ref rng);
        }
    }
}
