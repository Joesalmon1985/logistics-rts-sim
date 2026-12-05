using God.Sim.Comms;
using God.Sim.Learning;
using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// S5 (D9.7, D15.5, H11): competition, disputes, retaliation, kin protection and collective defence as intentions of the heuristic
    /// brain, scored by the same utility and read only from the body's own percept and inbox. Nothing here assigns a side, a role or a
    /// strategy: Hawk, Dove, Bully or Retaliator are patterns an observer may count, never classes.
    /// <list type="bullet">
    /// <item><b>Dispute</b>: a person who wants a good another visibly carries (by its own needs) and does not trust that person first
    /// threatens (a THREATEN gesture naming the ware). The threatened person weighs keeping it (its own need, its odds, aggression)
    /// against yielding (the risk to its body, kin and trust): it yields by SURRENDER holding the lot out (a hand-over the threatener
    /// takes) or refuses. A refusal or no answer is weighed again by the threatener: it backs off (most disputes) or escalates to a strike.</item>
    /// <item><b>Retaliation</b>: a blow felt or a take from its carry while it could not hold on is a grudge against that person
    /// (reciprocity weights it, forgiveness fades it); a blow seen struck on its kin is a smaller grudge.</item>
    /// <item><b>Kin protection and collective defence</b>: a person seen striking someone near (kin: more; anyone it knows or another
    /// person of its own group by sight: less) is a reason to step in and strike the attacker, weighed by the odds it perceives
    /// (others nearby who may join), its courage (risk aversion) and its nurturing or sociability. Several people come to the same
    /// conclusion from their own percepts: no one calls them.</item>
    /// </list>
    /// Integers only (Brain_Budget).
    /// </summary>
    public sealed partial class HeuristicPolicy
    {
        /// <summary>Lead defaults (S5-B): how long a threat waits for an answer, the threat cooldown per person, how long a seen blow calls
        /// for help, the grudge weights (permille) of a take and of a blow on kin, the value of defending kin and of defending another.</summary>
        public int DisputeWait = 60, ThreatCooldown = 2400, DefendTicks = 240, TheftGrudge = 600, KinGrudge = 500, DefendKinBase = 520, DefendOtherBase = 260, EscalateBar = 160;
        /// <summary>S5 counters (policy side): threats, yields, refusals, back-offs, escalations, hand-overs after a yield, defences and
        /// retaliations chosen, strikes submitted by reason (index = <see cref="StrikeWhy"/>).</summary>
        public long Threats, ThreatsHeard, Yields, Refusals5, BackOffs, Escalations, YieldTakes, DefendsChosen, KinDefendsChosen, RetaliationsChosen, RetreatEpisodes;
        public readonly long[] StrikesByWhy = new long[8];
        /// <summary>E1b diagnostics (observer only): disputes started and escalated by ware (index = ware), and disputes started by the
        /// reason the disputer wanted the good (index = its stack goal x 16 + the relieved channel for a Relieve stack; 0 = food while hungry
        /// with no stack need).</summary>
        public readonly long[] DisputeStartsByWare = new long[Wares.PersonalCount], EscalationsByWare = new long[Wares.PersonalCount], DisputeStartsByGoal = new long[32 * 16];

        /// <summary>Why a strike was chosen: 1 retaliation for a blow felt, 2 for a take from its carry, 3 for a blow on kin (seen), 4 kin
        /// defence (stepping in), 5 defence of another, 6 an escalated dispute, 7 gain without a dispute (none: kept for the record).</summary>
        public static class StrikeWhy { public const int Blow = 1, Theft = 2, KinBlow = 3, KinDefence = 4, Defence = 5, Dispute = 6; }

        // ================================================================ perception

        /// <summary>Blows seen and takes found (its own percept): grudges with their reason, a call to defend.</summary>
        private void PerceiveConflict(long tick)
        {
            var m = _m; var p = _p;
            if (SocialWP4) { SelfMind(); SeeMyDepositsWp4(); HarmDayWp4(tick); } // D30 WP4
            if (p.EntityStruck == null) return;
            for (int e = 0; e < p.EntityCount; e++)
            {
                if (!IsNpc(e)) continue;
                int id = p.EntityId[e];
                int took = p.EntityTookMine[e];
                if (SocialWP4 && took >= FreshTake) RecordHarmWp4(id, StoreTheftGrudge, tick); // D30 WP4: goods taken from its hands
                if (took > 0)
                {
                    int g = took * TheftGrudge / 1000;
                    int old = m.Grudge.TryGetValue(id, out int gv) ? gv : 0;
                    if (g > old) { m.Grudge[id] = g; m.GrudgeWhy[id] = StrikeWhy.Theft; }
                }
                int victim = p.EntityStruck[e];
                if (SocialWP4 && victim != 0 && victim != id)
                {
                    if (victim == p.Actor) RecordHarmWp4(id, DefendHarm, tick); // D30 WP4: a blow felt
                    else if (m.Harm.ContainsKey(victim) && !m.ResistedAt.ContainsKey(victim)) m.ResistedAt[victim] = tick; // one it remembers harming was resisted
                }
                if (victim == 0 || victim == p.Actor || victim == id) continue;
                // who was struck: kin (by sight, or its company, its infant), else another it knows or a person of its own group by sight
                int ve = NpcSlot(victim);
                bool vkin = victim == m.Bond || victim == m.Ward || ve >= 0 && (EntField(ve, FKin) != 0 || (Look(ve) & (Percept.Look.Kin | Percept.Look.MyChild)) != 0);
                bool akin = EntField(e, FKin) != 0;
                if (SocialWP4)
                {
                    // D30 WP4: kin is its own belief of relatedness (and its company, its ward); its group is one tie among others
                    bool vgroup = ve >= 0 && EntField(ve, FKin) != 0;
                    vkin = victim == m.Bond || victim == m.Ward || Related(victim) >= 125;
                    akin = Tied(id) || akin && !vgroup; // an attacker of its group on an outsider: not its quarrel
                }
                int fam = m.Familiar.TryGetValue(victim, out int fv) ? fv : 0;
                bool known = false;
                if (SocialWP4 && !Tied(id))
                {
                    // D30 WP4: a blow seen on one who is not striking back is remembered as coercion (capped), and as harm by how much the
                    // one struck matters to it; a stranger struck by one it remembers harming it or its own is its quarrel too (deterrence)
                    if (ve >= 0 && p.EntityStruck[ve] != id && Get(m.Coercer, id) < 3) { Bump(m.Coercer, id, 1); Wp4BlowsWitnessed++; }
                    int care = DefendCareWp4(victim);
                    if (care > 0) RecordHarmWp4(id, DefendHarm * care / 1000, tick);
                    known = Get(m.Harm, id) > 0 && ve >= 0 && p.EntityStruck[ve] != id;
                }
                if (akin && !vkin) continue; // its own kin struck an outsider: not its quarrel
                if (!vkin && fam < 50 && (ve < 0 || EntField(ve, FKin) == 0) && !known) continue; // a stranger struck a stranger
                if (known && !vkin && fam < 50) Wp4BullyDefends++;
                if (vkin)
                {
                    int g = KinGrudge * (500 + m.P.Nurturing / 2) / 1000;
                    int old = m.Grudge.TryGetValue(id, out int gv) ? gv : 0;
                    if (g > old) { m.Grudge[id] = g; m.GrudgeWhy[id] = StrikeWhy.KinBlow; }
                }
                if (m.DefendAgainst == id && tick - m.DefendSeen < DefendTicks) { m.DefendSeen = tick; continue; }
                if (m.DefendAgainst == 0 || tick - m.DefendSeen >= DefendTicks || vkin && !m.DefendKin)
                {
                    m.DefendAgainst = id; m.DefendVictim = victim; m.DefendSeen = tick; m.DefendKin = vkin;
                }
            }
            if (m.DefendAgainst != 0 && tick - m.DefendSeen >= DefendTicks) m.DefendAgainst = 0;
        }

        // ================================================================ hearing

        private void HearConflict(in HeardMsg h, long tick)
        {
            var m = _m;
            if (SocialWP4 && !h.ToMe && h.Act == (byte)GestureAct.Threaten) { HearThreatWp4(in h, tick); return; } // D30 WP4: a witness
            if (!h.ToMe) return;
            switch ((GestureAct)h.Act)
            {
                case GestureAct.Threaten:
                    ThreatsHeard++;
                    m.ThreatBy = h.Speaker; m.ThreatNode = h.SpeakerNode; m.ThreatWare = (Ware)h.R2.Ware; m.ThreatAt = tick; m.ThreatCorr = h.Corr; m.ThreatAnswered = false;
                    break;
                case GestureAct.Surrender:
                    if (m.DispWith == h.Speaker && h.Corr != 0 && h.Corr == m.DispCorr) { m.DispStage = 2; m.DispSince = tick; if (SocialWP4) Bump(m.Yielded, h.Speaker, 1); }
                    break;
                case GestureAct.Refuse:
                    if (m.DispWith == h.Speaker && h.Corr != 0 && h.Corr == m.DispCorr && m.DispStage == 1) { m.DispStage = 3; m.DispSince = tick; }
                    break;
            }
        }

        // ================================================================ candidates

        /// <summary>The ware it wants that the perceived person visibly carries (by its own valuation), or None; <paramref name="value"/>
        /// is what a quarrel over it could gain (<see cref="DisputeGain"/>).</summary>
        private Ware WantedFrom(int e, out int value)
        {
            value = 0; var best = Ware.None;
            if (_p.EntityShows == null) return best;
            for (int k = 0; k < Percept.StoreShows; k++)
            {
                var w = _p.EntityShows[e * Percept.StoreShows + k];
                if (w == Ware.None) continue;
                bool food = Means.Foods.Contains(w);
                if (food && Need(NeedChannel.Hunger) < 300 && !(SocialWP4 && FoodInHand() < 1 + _m.P.RiskAversion / 400)) continue; // not hungry: no food is worth a quarrel (WP4: unless its hand reserve is short)
                if (!food && StackShortfall(w) <= 0) continue;       // a material only when a plan of its own needs more than it carries
                if (Room(w) <= 0) continue;
                if (ValueOf(w) <= value) continue;                   // the gain is never above the value
                int v = DisputeGain(w);
                if (v > value) { value = v; best = w; }
            }
            return best;
        }

        /// <summary>E1b: a dispute over a carried good weighs what the good is worth net of what getting it by its own means would use up
        /// (on by default; off = the S5 rule, the good's whole value).</summary>
        public bool DisputeNetOfOwnCost = true;

        /// <summary>E1b: what having a unit of the ware without getting it oneself is worth to this person: its value (<see cref="ValueOf"/>),
        /// but never more than what its own cheapest known means would use up (<see cref="OwnCost"/>): a good it can collect or make
        /// cheaply is not worth a quarrel, a scarce one it has no means to get keeps its whole value.</summary>
        private int DisputeGain(Ware w)
        {
            int v = ValueOf(w);
            if (!DisputeNetOfOwnCost) return v;
            int own = OwnCost(w);
            return own >= 0 && own < v ? own : v;
        }

        /// <summary>E1b: the value points getting one unit by its own known means uses up (-1: it knows none): a store seen holding it (the
        /// walk), a remembered forage or raw source (the walk, the work and <see cref="RawInputCost"/>), or making it (the inputs used up,
        /// <see cref="InputCost"/>, and the route's work; a frame of its stack already making it: <see cref="MakeRouteBegun"/>). Ticks count by <see cref="LabourPerValue"/>. Its own memory only.</summary>
        private int OwnCost(Ware w)
        {
            long tick = _p.Tick; int lpv = LabourPerValue > 0 ? LabourPerValue : 1;
            int best = int.MaxValue;
            var mem = _m.Memory;
            for (int i = 0; i < mem.Count; i++)
            {
                var x = mem[i];
                if (x.Kind != TargetKind.Building || SeenSlot(in x, w, tick) <= 0) continue;
                if (_m.TakeMiss.TryGetValue(HeuristicMind.StoreKey(x.Id, w), out long mi) && mi > tick) continue;
                int c = _g.Distance(_p.Node, x.Node) * 7 / lpv;
                if (c < best) best = c;
            }
            foreach (var pr in Means.Producers(w))
            {
                if (pr.Effect == EffectKind.Forage)
                {
                    int k = Known(pr.Kind, pr.Cat);
                    if (k >= 0 && SocialWP4 && mem[k].AvoidUntil > tick) k = -1; // D30 WP4: a place it found bare (or refused) is no cheap means now
                    if (k >= 0) { int c = RawInputCost + (_g.Distance(_p.Node, mem[k].Node) * 7 + pr.Row.Ticks) / lpv; if (c < best) best = c; }
                }
                else if (pr.Effect == EffectKind.CollectRaw)
                {
                    for (int i = 0; i < mem.Count; i++)
                    {
                        var x = mem[i];
                        if (x.Kind != TargetKind.RawNode || x.Class != pr.Cat || x.AvoidUntil > tick) continue;
                        if (BuildingNear(pr.NeedsBuilding, x.Node, pr.Radius) < 0) continue;
                        int c = RawInputCost + (_g.Distance(_p.Node, x.Node) * 7 + pr.Row.Ticks) / lpv;
                        if (c < best) best = c;
                    }
                }
            }
            if (MakeRoute(w, out int ticks)) { long c = (long)InputCost(w, 0) + ticks / lpv; if (c < best) best = (int)c; }
            else foreach (var f in _m.Stack)
                if (f.Kind == HFrameKind.Make && f.Ware == w) { int c = InputCost(w, 0) + MakeRouteBegun / lpv; if (c < best) best = c; break; } // a frame of its own stack is making it
            return best == int.MaxValue ? -1 : best;
        }

        /// <summary>S5: the conflict intentions: answer a threat, carry on a dispute, defend someone struck near, start a dispute.</summary>
        private void AddConflict(int opportunity, long tick, int myAttack, int injury, int aggr)
        {
            var m = _m; var P = m.P;
            if (SocialWP4) SelfMind(); // D30 WP4: relatedness from its own kin beliefs
            // ---- answer a threat addressed to it (keep or yield) ----
            if (m.ThreatBy != 0 && !m.ThreatAnswered && tick - m.ThreatAt <= DisputeWait && NpcSlot(m.ThreatBy) >= 0)
                _cands.Add(new Cand { Goal = HGoal.Dispute, Arg = -m.ThreatBy, Score = 600 + P.Patience / 10 });
            // ---- its own dispute: wait for the answer, take what was yielded, or decide ----
            if (m.DispWith != 0)
            {
                bool seen = NpcSlot(m.DispWith) >= 0;
                if (!seen || tick - m.DispSince > DisputeWait * 3) EndDispute(false);
                else _cands.Add(new Cand { Goal = HGoal.Dispute, Arg = m.DispWith, Score = 500 + P.Patience / 10 });
            }
            // ---- step in: a person seen striking kin or someone it knows ----
            if (m.DefendAgainst != 0 && tick - m.DefendSeen < DefendTicks)
            {
                int e = NpcSlot(m.DefendAgainst);
                if (e >= 0 && Awake(e))
                {
                    // the odds as it sees them: those of its side near the attacker (who may join) against the attacker's side
                    Count(_p.EntityNode[e], 3, m.DefendAgainst, out int kinNear, out int othersNear);
                    bool akin = EntField(e, FKin) != 0;
                    int allies = akin ? othersNear : kinNear, foes = akin ? kinNear : othersNear;
                    int odds = SocialWP4 ? DefendOddsWp4(e, myAttack) : Odds(allies, myAttack, foes + 1);
                    int baseV = m.DefendKin ? DefendKinBase + P.Nurturing / 2 : DefendOtherBase + P.Sociability / 3 + (m.Familiar.TryGetValue(m.DefendVictim, out int fv) ? (fv > 400 ? 200 : fv / 2) : 0);
                    int risk = (1000 - odds) / 2 + injury / 2;
                    int v = baseV * odds / 1000 * (700 + P.Aggression / 2) / 1000 - risk * P.RiskAversion / 1000 - EntField(e, FDist) * 15;
                    if (SocialWP4)
                    {
                        // D30 WP4: the blow it may avert now, as much as the victim matters to it (a blow to itself is DefendHarm), by its
                        // odds; plus deterrence: the losses it expects from this attacker over its horizon (its own memory of the attacker's
                        // harm to it and its own), as far as it expects resistance to stop it; less its own risk and the walk
                        baseV = DefendCareWp4(m.DefendVictim);
                        int deter = DeterWp4(m.DefendAgainst, odds, out int loss, out int pStop);
                        v = DefendHarm * baseV / 1000 * odds / 1000 + deter - risk * P.RiskAversion / 1000 - EntField(e, FDist) * 15;
                        if (Trace != null) Trace(_p.Actor, "WP4 deter? defend " + m.DefendAgainst + " harm " + Get(m.Harm, m.DefendAgainst) + " loss " + loss + " pStop " + pStop + " deter " + deter);
                    }
                    if (v > 0) _cands.Add(new Cand { Goal = HGoal.Defend, Arg = m.DefendAgainst, Score = v }); else if (SocialWP4) Wp4DefendNotWorth++;
                    if (SocialWP4 && Trace != null) Trace(_p.Actor, "WP4 defend? " + m.DefendAgainst + " kin " + m.DefendKin + " base " + baseV + " odds " + odds + " risk " + risk + " dist " + EntField(e, FDist) + " aggr " + P.Aggression + " ra " + P.RiskAversion + " v " + v);
                }
            }
            if (SocialWP4) AddStandByWp4(opportunity, tick, myAttack, injury); // D30 WP4
            // ---- start a dispute over a good another visibly carries ----
            if (m.DispWith != 0 || Need(NeedChannel.Pain) >= State.Tuning.Unification.UN8.PainBreaksOff) return;
            if (SocialWP4) { AddDemandWp4(opportunity, tick, myAttack, injury, aggr); return; } // D30 WP4
            int bestId = 0, bestScore = 0; var bestWare = Ware.None;
            for (int e = 0; e < _p.EntityCount; e++)
            {
                if (!IsNpc(e) || !Awake(e) || EntField(e, FDist) > 2) continue;
                int id = _p.EntityId[e];
                if ((Look(e) & Percept.Look.Infant) != 0 || (Look(e) & Percept.Look.StageMask) == 2) continue; // not a child or an infant
                if (m.ThreatenedAt.TryGetValue(id, out long last) && tick - last < ThreatCooldown) continue;
                bool kin = EntField(e, FKin) != 0;
                if (kin || id == m.Bond) continue; // kin ask or share (S4), they do not threaten
                var w = WantedFrom(e, out int value);
                if (w == Ware.None) continue;
                Count(_p.EntityNode[e], 2, id, out int allies, out int defenders);
                int odds = Odds(allies, myAttack, defenders + 1);
                int trust = TrustOf(id);
                // a quarrel is worth what the good is worth to it, as far as it expects to win, by its aggression; less what it trusts the
                // other and its own sense of fairness (reciprocity); the cost of the time it takes
                int score = value * odds / 1000 * aggr / 1000 - (trust > 0 ? trust / 2 : 0) - P.Reciprocity / 4 - opportunity / 2;
                if (DisputeNetOfOwnCost)
                {
                    // E1b: and the blow it may take (the odds of losing, its injury, by its risk aversion) and the familiarity it would spend
                    int fam = m.Familiar.TryGetValue(id, out int fv) ? (fv > TakeFamiliarCap ? TakeFamiliarCap : fv) : 0;
                    score -= ((1000 - odds) / 2 + injury / 2) * P.RiskAversion / 1000 + fam / 4 * (500 + P.Sociability) / 1000;
                }
                if (score > bestScore) { bestScore = score; bestId = id; bestWare = w; }
            }
            if (bestId != 0) { _disputeWare = bestWare; _cands.Add(new Cand { Goal = HGoal.Dispute, Arg = bestId, Score = bestScore }); }
        }

        private Ware _disputeWare;

        private void EndDispute(bool yielded)
        {
            var m = _m;
            if (m.DispWith == 0) return;
            if (!yielded && m.DispStage >= 1) BackOffs++;
            m.DispWith = 0; m.DispStage = 0; m.DispCorr = 0; m.DispWare = Ware.None;
        }

        // ================================================================ planning

        private bool PlanConflict(HGoal goal, int arg, out HPlanStep step)
        {
            step = default;
            var m = _m; var P = m.P; long tick = _p.Tick;
            if (goal == HGoal.Defend && arg < 0)
            {
                // D30 WP4: stand by a person threatened
                int ve = NpcSlot(-arg);
                int node = ve >= 0 ? _p.EntityNode[ve] : m.StandNode - 1;
                if (node < 0) return false;
                Wp4StandBys++;
                step = new HPlanStep { Kind = HStep.Follow, Node = node, Mem = -1, Cost = _g.Distance(_p.Node, node) * 7, Why = "stand by a person threatened" };
                return true;
            }
            if (goal == HGoal.Defend)
            {
                int e = NpcSlot(arg);
                if (e < 0) return false;
                if (!StrikeAt(arg, e, out step)) return false;
                bool kin = m.DefendKin;
                if (kin) KinDefendsChosen++; else DefendsChosen++;
                SetWhy(arg, kin ? StrikeWhy.KinDefence : StrikeWhy.Defence);
                step.Why = kin ? "defend kin" : "defend another";
                return true;
            }
            if (arg < 0)
            {
                // ---- it was threatened: yield (hold the lot out) or refuse, by its own weighing ----
                int by = -arg, e = NpcSlot(by);
                if (e < 0) return false;
                if (SocialWP4) return AnswerThreatWp4(by, e, out step); // D30 WP4
                var w = m.ThreatWare;
                int slot = CarrySlotOf(w);
                Count(_p.Node, 2, by, out int kinNear, out int othersNear);
                bool tkin = EntField(e, FKin) != 0;
                int allies = tkin ? othersNear : kinNear, foes = tkin ? kinNear : othersNear;
                int odds = Odds(allies, BestStrike(out _), foes + 1);
                int keep = (slot >= 0 ? DisputeGain(w) + 100 : 0) * odds / 1000 + P.Aggression / 4 - (tkin ? 200 : 0) - TrustOf(by) / 4;
                int yield = (1000 - odds) * (300 + P.RiskAversion) / 1000 + (tkin ? 200 : 0) + P.Nurturing / 8 + _obs[OInjury] / 2;
                m.ThreatAnswered = true;
                if (slot >= 0 && yield > keep)
                {
                    Yields++;
                    step = GestureStep(GestureAct.Surrender, by, _p.EntityNode[e], LotRef(w), new Referent { Kind = ReferentKind.Ware, Ware = (short)w }, Carried(w), m.ThreatCorr, 2, "yield " + w);
                    AddTrust(by, -200);
                }
                else
                {
                    Refusals5++;
                    step = GestureStep(GestureAct.Refuse, by, _p.EntityNode[e], default, new Referent { Kind = ReferentKind.Ware, Ware = (short)w }, 0, m.ThreatCorr, 3, "refuse a threat");
                    AddTrust(by, -300);
                }
                return true;
            }
            // ---- its own dispute ----
            int te = NpcSlot(arg);
            if (te < 0) { EndDispute(false); return false; }
            if (m.DispWith != arg)
            {
                // a new dispute: threaten, naming the ware
                m.DispWith = arg; m.DispWare = _disputeWare; m.DispStage = 1; m.DispSince = tick; m.DispCorr = NewCorr();
                m.ThreatenedAt[arg] = tick;
                Threats++; m.ThreatsMade++;
                if (SocialWP4) { Wp4Demands++; if (EntField(te, FKin) != 0) Wp4DemandsInGroup++; m.ArmsUse++; } // D30 WP4
                DisputeStartsByWare[(int)m.DispWare]++;
                DisputeStartsByGoal[StackNeeds(m.DispWare) ? ((int)m.StackGoal & 31) * 16 + (m.StackGoal == HGoal.Relieve ? m.StackArg & 15 : 0) : 0]++;
                step = GestureStep(GestureAct.Threaten, arg, _p.EntityNode[te], new Referent { Kind = ReferentKind.Person, Id = arg }, new Referent { Kind = ReferentKind.Ware, Ware = (short)m.DispWare }, 0, m.DispCorr, 2, "threaten for " + m.DispWare);
                return true;
            }
            if (m.DispStage == 2)
            {
                // the lot is held out to it: take it (a hand-over), or the dispute ends when the lot is in hand
                if (Carried(m.DispWare) > m.DispHad && tick - m.DispSince > 0) { YieldTakes++; EndDispute(true); return false; }
                if (tick - m.DispSince > DisputeWait) { EndDispute(false); return false; }
                step = new HPlanStep { Kind = HStep.Take, TargetKind = TargetKind.Npc, TargetId = arg, Node = _p.EntityNode[te], Mem = -1, Source = m.DispWare, Why = "take what was yielded" };
                m.DispHad = Carried(m.DispWare);
                return true;
            }
            if (m.DispStage == 1 && tick - m.DispSince <= DisputeWait)
            {
                step = new HPlanStep { Kind = HStep.Wait, Why = "wait for an answer" };
                return true;
            }
            // refused, or no answer: back off or escalate, weighed again from what it sees now
            if (SocialWP4) return EscalateWp4(arg, te, out step); // D30 WP4
            Count(_p.EntityNode[te], 2, arg, out int al, out int df);
            int od = Odds(al, BestStrike(out _), df + 1);
            int value = DisputeGain(m.DispWare);
            int risk = (1000 - od) / 2 + _obs[OInjury] / 2;
            int esc = value * od / 1000 * (600 + 2 * P.Aggression) / 1000 - risk * P.RiskAversion / 1000 - P.Forgiveness / 5 - P.Reciprocity / 5;
            if (esc <= EscalateBar) { EndDispute(false); return false; }
            if (!StrikeAt(arg, te, out step)) { EndDispute(false); return false; }
            Escalations++;
            EscalationsByWare[(int)m.DispWare]++;
            SetWhy(arg, StrikeWhy.Dispute);
            m.Grudge[arg] = (m.Grudge.TryGetValue(arg, out int g0) ? g0 : 0) + 200; m.GrudgeWhy[arg] = StrikeWhy.Dispute; // the quarrel turned into a fight
            m.DispWith = 0; m.DispStage = 0; m.DispCorr = 0;
            step.Why = "escalate a dispute";
            return true;
        }

        private bool StrikeAt(int id, int e, out HPlanStep step)
        {
            step = default;
            BestStrike(out var w);
            var row = StrikeRow(w);
            if (row == null) return false;
            step = new HPlanStep { Kind = HStep.UseEntity, TargetKind = TargetKind.Npc, TargetId = id, Node = _p.EntityNode[e], Row = row, Source = w, Effect = EffectKind.Strike, Mem = -1, Why = "strike" };
            return true;
        }

        private void SetWhy(int target, int why) { _m.StrikeWhyTarget = target; _m.StrikeWhyCode = why; }

        // ================================================================ D30 WP4: social and economic opportunism (SocialWP4)

        /// <summary>
        /// D30 WP4 (one policy option, off by default while it is developed; the reference policy includes it): the person's social choices
        /// become estimates of material gain and risk from what it knows, and kinship is its own belief of relatedness (r-hat from its kin
        /// beliefs), not membership of a faction. Off: every path below is skipped and the run is byte-identical.
        /// <list type="bullet">
        /// <item><b>Demand</b> (THREATEN naming a good another carries): worth trying when the good's worth to it (net of getting it itself),
        /// weighted by the chance the other yields, exceeds the expected cost: a fight if it refuses (the odds from the arms it sees and the
        /// people near who would take either side), the trust and familiarity it spends, and its standing with those who see it. The chance of
        /// a yield comes from those odds and from how this person answered it before. Anyone not related to it may be the target, of its own
        /// group or not; its own group near counts on its side only against an outsider.</item>
        /// <item><b>Answer</b>: yield (hold the good out), refuse, or refuse and walk away, by what each is expected to cost: yielding loses the
        /// good (less to a relative), refusing risks the good and a wound as far as the demander is likely to strike (its odds, and how often
        /// it was seen to coerce). A yield leaves a grudge by the person's forgiveness and reciprocity.</item>
        /// <item><b>Witnesses</b>: a threat overheard lowers trust in the one who made it and is remembered; a person tied to the one threatened
        /// (relatives, company, a familiar) may go and stand by them, so the demander's odds fall; a blow then calls for the existing defence.</item>
        /// <item><b>Takes</b> from a sleeper's carry: any unrelated sleeper, with the cost of trust, familiarity and those awake who see it.</item>
        /// <item><b>Arms</b>: a weapon better than the one it holds is worth as much as its own experience of conflict (threats made or met,
        /// blows dealt or felt) and its aggression make it (<see cref="ArmsValue"/>, read by the goods valuation).</item>
        /// </list>
        /// Integers only (Brain_Budget). Personality weights these estimates; nothing is scripted.
        /// </summary>
        public bool SocialWP4;
        /// <summary>WP4 weights (lead defaults): the standing a witness costs a demander, the chance of a yield per remembered answer,
        /// the base value of standing by a person threatened, the trust a witnessed threat costs, how far a witness counts.</summary>
        public int WitnessCost = 40, YieldMemory = 120, StandByBase = 220, WitnessTrust = 60, WitnessRange = 4;
        /// <summary>WP4 counters (policy side).</summary>
        public long Wp4DemandNear, Wp4DemandWanted, Wp4DemandPositive, Wp4Demands, Wp4DemandsInGroup, Wp4Flees, Wp4StandBys, Wp4ThreatsWitnessed, Wp4YieldGrudges, Wp4InGroupTakes, Wp4KinShares, Wp4StandSet, Wp4StandGone, Wp4StandAdjacent, Wp4StandNotWorth, Wp4BlowsWitnessed, Wp4BullyDefends, Wp4DefendNotWorth;
        /// <summary>WP4: coercions seen (threats, thefts, blows not returned) after which a person is a danger to strangers too.</summary>
        /// <summary>WP4 batch 4 (deterrence): a take is counted as harm while it is this fresh (permille of the struck memory); harm by one person
        /// is counted once per <see cref="HarmGap"/> ticks; the share of remembered harm kept each day (900: about ten days); resistance judged
        /// after <see cref="CheckTicks"/> (kept away: it worked).</summary>
        public int FreshTake = 960, HarmGap = 120, HarmKeep = 900, CheckTicks = 1200, HarmCap = 20000;
        public long Wp4HarmRecorded, Wp4Checks, Wp4CheckFails, Wp4DeterFlees;
        /// <summary>WP4: a blow averted from itself, in the units of its needs (defence weighs a blow to another by how much it matters to it).</summary>
        public int DefendHarm = 1000;

        private God.Sim.Cognition.NpcMind _selfMind;
        private void SelfMind() { var self = State.Population.Find(_p.Actor); _selfMind = self?.Mind; }

        /// <summary>Its own belief of relatedness to a person (0..500: parent, child, full sibling 500 ... cousin 125), from its kin beliefs.</summary>
        private int Related(int id) => id == 0 ? 0 : KinData.RHat(_selfMind, id);
        private bool Tied(int id) => id == _m.Bond || Related(id) >= 125;

        private static void Bump(System.Collections.Generic.Dictionary<int, int> d, int id, int by)
        {
            if (id == 0) return;
            if (d.TryGetValue(id, out int v)) { v += by; d[id] = v < -20 ? -20 : v > 20 ? 20 : v; return; }
            if (d.Count >= HeuristicMind.SocialCap)
            {
                int low = 0, lv = int.MaxValue;
                foreach (var kv in d) { int a = kv.Value < 0 ? -kv.Value : kv.Value; if (a < lv || a == lv && kv.Key > low) { lv = a; low = kv.Key; } } // weakest, then highest id (order-free)
                d.Remove(low);
            }
            d[id] = by < -20 ? -20 : by > 20 ? 20 : by;
        }
        private static int Get(System.Collections.Generic.Dictionary<int, int> d, int id) => d.TryGetValue(id, out int v) ? v : 0;

        /// <summary>The best strike a perceived person visibly holds (its carried wares in sight, within 2); the empty hand otherwise.</summary>
        private int VisibleAttack(int e)
        {
            int best = Catalogue.EmptyHandStrikeAttack;
            if (_p.EntityShows == null) return best;
            var book = InteractionBook.Default;
            for (int k = 0; k < Percept.StoreShows; k++)
            {
                var w = _p.EntityShows[e * Percept.StoreShows + k];
                if (w == Ware.None) continue;
                var o = book.OfWare(w);
                if (o != null && o.StrikeAttack > best && ArmsRow(w)) best = o.StrikeAttack; // any row that harms a person (strike or shot)
            }
            return best;
        }

        /// <summary>Its odds (permille) in a quarrel with the person in slot <paramref name="e"/>: its own strike and those near the other
        /// who are on its side (its relatives and company; its own group against an outsider) against the other's visible arms and those near
        /// it who would side with it (its own group, or, inside one group, half of the unrelated bystanders). Witnesses: awake people within
        /// <see cref="WitnessRange"/> of the other, not tied to it.</summary>
        /// <summary>WP4: its odds stepping in against attacker <paramref name="e"/>: itself, the victim and those tied to it near the attacker,
        /// against the attacker and those of the attacker's group by sight; strangers it cannot place are not counted on either side.
        /// Arms and bodies as visible (the same terms as <see cref="QuarrelOdds"/>).</summary>
        /// <summary>WP4: how much a blow to <paramref name="victim"/> by <paramref name="attacker"/> matters to it, permille of a blow to
        /// itself (capped at 1000).</summary>
        private int DefendCareWp4(int victim)
        {
            var m = _m; var P = m.P;
            int care = Related(victim) * (500 + P.Nurturing) / 1000;
            if (victim == m.Bond || victim == m.Ward) care += 250 * (500 + P.Nurturing) / 1000;
            int fam = m.Familiar.TryGetValue(victim, out int fv) ? (fv > 400 ? 200 : fv / 2) : 0;
            care += fam * (500 + P.Sociability) / 1000;
            return care > 1000 ? 1000 : care;
        }

        private int DefendOddsWp4(int e, int myAttack)
        {
            var m = _m;
            int node = _p.EntityNode[e];
            bool attackerGroup = EntField(e, FKin) != 0;
            long ours = (long)myAttack * OwnBody(), theirs = (long)VisibleAttack(e) * VisibleBody(e);
            for (int f = 0; f < _p.EntityCount; f++)
            {
                if (!IsNpc(f) || !Awake(f) || f == e) continue;
                if ((Look(f) & Percept.Look.Infant) != 0) continue;
                int fid = _p.EntityId[f];
                if (_g.Distance(node, _p.EntityNode[f]) > 2) continue;
                int a = VisibleAttack(f) * VisibleBody(f);
                if (fid == m.DefendVictim || Tied(fid)) ours += a;
                else if (attackerGroup && EntField(f, FKin) != 0) theirs += a;
            }
            return (int)(ours * 1000 / (ours + theirs));
        }

        private int QuarrelOdds(int e, int myAttack, out int witnesses)
        {
            witnesses = 0;
            int id = _p.EntityId[e], node = _p.EntityNode[e];
            bool outsider = EntField(e, FKin) == 0;
            long ours = (long)myAttack * OwnBody(), theirs = (long)VisibleAttack(e) * VisibleBody(e); // D30 WP4: by body (own stage and health; the other's visible stage)
            for (int f = 0; f < _p.EntityCount; f++)
            {
                if (!IsNpc(f) || !Awake(f) || f == e) continue;
                if ((Look(f) & Percept.Look.Infant) != 0) continue;
                int fid = _p.EntityId[f], d = _g.Distance(node, _p.EntityNode[f]);
                if (d > WitnessRange) continue;
                bool mine = Tied(fid);
                if (!mine) witnesses++;
                if (d > 2) continue;
                int a = VisibleAttack(f) * VisibleBody(f);
                bool group = EntField(f, FKin) != 0;
                if (mine || outsider && group) ours += a;
                else if (!outsider && group) theirs += a / 2;
                else theirs += a;
            }
            return (int)(ours * 1000 / (ours + theirs));
        }

        /// <summary>WP4: whether a ware has an interaction row that harms a person (its first person-targeted row strikes or shoots), read from
        /// the catalogue generically, so a ranged weapon counts in the odds as a held weapon does.</summary>
        private static bool ArmsRow(Ware w)
        {
            var book = InteractionBook.Default;
            int r = Resolver.Match(book, TargetKind.Npc, 0, 0, w == Ware.None ? 0 : 1, w, out _);
            if (r < 0) return false;
            var row = book.Row(r);
            return row.Effects.Count > 0 && (row.Effects[0].Kind == EffectKind.Strike || row.Effects[0].Kind == EffectKind.Shoot);
        }

        /// <summary>WP4: the permille of a full blow its own body gives (its own life stage and health: self-knowledge), 1000 when blows do not
        /// depend on the body (<c>UN8.BlowByBody</c> 0).</summary>
        private int OwnBody()
        {
            var me = State.Population.Find(_p.Actor);
            return me == null ? 1000 : StrikeHandler.BodyPermille(State, me);
        }

        /// <summary>WP4: the same for a perceived person, from what is visible: its life stage only (another's health is not perceived).</summary>
        private int VisibleBody(int e)
        {
            var tu = State.Tuning.Unification.UN8;
            if (tu.BlowByBody == 0) return 1000;
            int st = Look(e) & Percept.Look.StageMask;
            return st == 2 ? tu.ChildBlowPermille : st == 3 ? tu.ElderBlowPermille : 1000;
        }

        /// <summary>WP4: the chance (permille) that the person yields, as it estimates it: its odds, moved by how this person answered it before.</summary>
        private int YieldChance(int id, int odds)
        {
            int p = odds + Get(_m.Yielded, id) * YieldMemory;
            return p < 50 ? 50 : p > 950 ? 950 : p;
        }

        private int FoodInHand() { int n = 0; foreach (var f in Means.Foods) n += Carried(f); return n; }

        /// <summary>WP4: start a demand over a good another visibly carries (see <see cref="SocialWP4"/>).</summary>
        private void AddDemandWp4(int opportunity, long tick, int myAttack, int injury, int aggr)
        {
            var m = _m; var P = m.P;
            int bestId = 0, bestScore = 0; var bestWare = Ware.None;
            for (int e = 0; e < _p.EntityCount; e++)
            {
                if (!IsNpc(e) || !Awake(e) || EntField(e, FDist) > 2) continue;
                int id = _p.EntityId[e];
                if ((Look(e) & Percept.Look.Infant) != 0 || Tied(id)) continue; // its relatives and company are asked (S4), not threatened
                if (m.ThreatenedAt.TryGetValue(id, out long last) && tick - last < ThreatCooldown) continue;
                Wp4DemandNear++;
                var w = WantedFrom(e, out int value);
                if (w == Ware.None) continue;
                Wp4DemandWanted++;
                int odds = QuarrelOdds(e, myAttack, out int witnesses);
                int py = YieldChance(id, odds);
                int trust = TrustOf(id);
                int fam = m.Familiar.TryGetValue(id, out int fv) ? (fv > TakeFamiliarCap ? TakeFamiliarCap : fv) : 0;
                // expected gain: the good, as far as it expects a yield, by its aggression; expected cost: a fight if refused (lost odds, a
                // wound), the cooperation it would lose with this person (what that person gave it, its trust, a little for familiarity),
                // its standing with those who see it, its own sense of fairness
                int gain = value * py / 1000 * aggr / 1000;
                int fight = (1000 - py) * ((1000 - odds) / 2 + injury / 2) / 1000 * P.RiskAversion / 1000;
                int coop = (Get(m.Helped, id) * 60 + (trust > 0 ? trust / 2 : 0) + fam / 16) * (500 + P.Sociability) / 1000;
                int cost = fight + coop + witnesses * WitnessCost * (500 + P.Sociability) / 1000 + P.Reciprocity / 4;
                int score = gain - cost - opportunity / 2;
                if (score > 0) Wp4DemandPositive++;
                if (Trace != null) Trace(_p.Actor, "t" + tick + " WP4 demand " + id + " " + w + " value " + value + " odds " + odds + " py " + py + " gain " + gain + " fight " + fight + " coop " + coop + " wit " + witnesses + " opp " + opportunity + " score " + score);
                if (score > bestScore) { bestScore = score; bestId = id; bestWare = w; }
            }
            if (bestId != 0) { _disputeWare = bestWare; _cands.Add(new Cand { Goal = HGoal.Dispute, Arg = bestId, Score = bestScore }); }
        }

        /// <summary>WP4: stand by a person tied to it who was threatened (the demander's odds fall when it is near).</summary>
        private void AddStandByWp4(int opportunity, long tick, int myAttack, int injury)
        {
            var m = _m; var P = m.P;
            if (m.StandAgainst == 0) return;
            if (tick - m.StandSeen >= DefendTicks) { m.StandAgainst = 0; m.StandVictim = 0; m.StandNode = 0; return; }
            int ve = NpcSlot(m.StandVictim), ae = NpcSlot(m.StandAgainst);
            int dist, odds;
            if (ve < 0 || ae < 0)
            {
                // out of sight: go to where the threat was heard (its memory of the place, not a sighting); the odds it expects are
                // its own against one demander
                if (m.StandNode == 0 || m.StandNode - 1 == _p.Node) { Wp4StandGone++; return; }
                dist = _g.Distance(_p.Node, m.StandNode - 1);
                odds = Odds(1, myAttack, 1);
            }
            else
            {
                if (EntField(ve, FDist) <= 1) { Wp4StandAdjacent++; return; }
                dist = EntField(ve, FDist);
                odds = QuarrelOdds(ae, myAttack, out _);
            }
            int r = Related(m.StandVictim), fam = m.Familiar.TryGetValue(m.StandVictim, out int fv) ? (fv > 400 ? 200 : fv / 2) : 0;
            int tie = r + (m.StandVictim == m.Bond ? 250 : 0) + fam;
            int v = (StandByBase + tie) * (500 + P.Nurturing / 2 + P.Reciprocity / 2) / 1000 - ((1000 - odds) / 2 + injury / 2) * P.RiskAversion / 1000 - dist * 15;
            v -= opportunity / 2;
            if (v > 0) _cands.Add(new Cand { Goal = HGoal.Defend, Arg = -m.StandVictim, Score = v }); else Wp4StandNotWorth++;
        }

        /// <summary>WP4: a threat overheard (not addressed to it): less trust in the one who made it, remembered; stand by one tied to it.</summary>
        private void HearThreatWp4(in HeardMsg h, long tick)
        {
            var m = _m;
            int victim = h.R1.Kind == ReferentKind.Person ? h.R1.Id : 0;
            if (victim == 0 || victim == _p.Actor || h.Speaker == victim) return;
            Wp4ThreatsWitnessed++;
            if (!Tied(h.Speaker)) { AddTrust(h.Speaker, -WitnessTrust); Bump(m.Coercer, h.Speaker, 1); }
            bool tied = Tied(victim) || m.Familiar.TryGetValue(victim, out int fv) && fv >= 50;
            if (tied && !Tied(h.Speaker)) { m.StandAgainst = h.Speaker; m.StandVictim = victim; m.StandSeen = tick; m.StandNode = h.SpeakerNode + 1; Wp4StandSet++; }
        }

        /// <summary>WP4: the answer to a threat (yield, refuse, or refuse and walk away), by the expected cost of each.</summary>
        private bool AnswerThreatWp4(int by, int e, out HPlanStep step)
        {
            var m = _m; var P = m.P;
            var w = m.ThreatWare;
            int slot = CarrySlotOf(w);
            int my = BestStrike(out _);
            // its odds against the demander: QuarrelOdds sees the quarrel from its own side
            int odds = QuarrelOdds(e, my, out _);
            int keep = slot >= 0 ? DisputeGain(w) + 100 : 0;
            // how likely the demander strikes if refused: its own odds, and how often it was seen or felt to coerce
            int pEsc = (1000 - odds) * 7 / 10 + Get(m.Coercer, by) * 60;
            if (pEsc > 950) pEsc = 950;
            int wound = ((1000 - odds) / 2 + _obs[OInjury] / 2) * (300 + P.RiskAversion) / 1000;
            int refuseCost = pEsc * ((1000 - odds) * keep / 1000 + wound) / 1000 - TrustOf(by) / 8;
            int r = Related(by);
            // a yield loses the good (less so to a relative: it still feeds its kin), and invites the next demand (reciprocity weighs that)
            int yieldCost = keep * (1000 - r) / 1000 + keep * P.Reciprocity / 2000 + P.Aggression / 8;
            m.ThreatAnswered = true;
            Bump(m.Coercer, by, 1); m.ArmsUse++;
            if (slot >= 0 && yieldCost < refuseCost)
            {
                Yields++;
                AddHarmWp4(by, keep, _p.Tick); // batch 4: what it gives up is harm by the demander
                step = GestureStep(GestureAct.Surrender, by, _p.EntityNode[e], LotRef(w), new Referent { Kind = ReferentKind.Ware, Ware = (short)w }, Carried(w), m.ThreatCorr, 2, "yield " + w);
                AddTrust(by, -200);
                if (r < 125)
                {
                    // the grudge a yield leaves, by its own forgiveness and reciprocity
                    int g = (200 + keep / 2) * (1000 - P.Forgiveness) / 1000 * (400 + P.Reciprocity) / 1000;
                    int old = m.Grudge.TryGetValue(by, out int gv) ? gv : 0;
                    if (g > old) { m.Grudge[by] = g; m.GrudgeWhy[by] = StrikeWhy.Theft; Wp4YieldGrudges++; }
                }
                return true;
            }
            Refusals5++;
            step = GestureStep(GestureAct.Refuse, by, _p.EntityNode[e], default, new Referent { Kind = ReferentKind.Ware, Ware = (short)w }, 0, m.ThreatCorr, 3, "refuse a threat");
            AddTrust(by, -300);
            if (odds < 500 && slot >= 0)
            {
                // refuse and walk away: keep away from the demander for a while (the retreat intention)
                m.RetreatFrom = by; m.RetreatUntil = _p.Tick + RetreatTicks; Wp4Flees++;
            }
            return true;
        }

        /// <summary>WP4: after a refusal (or no answer), escalate or back off, weighed again from what it sees now (bystanders included).</summary>
        private bool EscalateWp4(int arg, int te, out HPlanStep step)
        {
            step = default;
            var m = _m; var P = m.P;
            int od = QuarrelOdds(te, BestStrike(out _), out int witnesses);
            int value = DisputeGain(m.DispWare);
            int risk = (1000 - od) / 2 + _obs[OInjury] / 2;
            // a refusal is remembered (the next demand weighs it); escalating also shows the bystanders what it is
            if (m.DispStage == 3) Bump(m.Yielded, arg, -1);
            int esc = value * od / 1000 * (600 + 2 * P.Aggression) / 1000 - risk * P.RiskAversion / 1000 - P.Forgiveness / 5 - P.Reciprocity / 5 - witnesses * WitnessCost / 2;
            if (Trace != null) Trace(_p.Actor, "WP4 escalate? " + arg + " value " + value + " odds " + od + " risk " + risk + " wit " + witnesses + " esc " + esc + " bar " + EscalateBar);
            if (esc <= EscalateBar) { EndDispute(false); return false; }
            if (!StrikeAt(arg, te, out step)) { EndDispute(false); return false; }
            Escalations++;
            EscalationsByWare[(int)m.DispWare]++;
            SetWhy(arg, StrikeWhy.Dispute);
            m.Grudge[arg] = (m.Grudge.TryGetValue(arg, out int g0) ? g0 : 0) + 200; m.GrudgeWhy[arg] = StrikeWhy.Dispute;
            m.DispWith = 0; m.DispStage = 0; m.DispCorr = 0;
            m.ArmsUse++;
            step.Why = "escalate a dispute";
            return true;
        }

        /// <summary>D30 WP4 batch 2: grudge (before forgiveness) toward a person it finds at a store where what it put there has gone.</summary>
        public int StoreTheftGrudge = 400;
        public long Wp4DepositsGone, Wp4DepositThievesBlamed;

        /// <summary>WP4: possession by memory. A deposit it made into a building is remembered (the ware); taking from that building itself
        /// forgets it (it took its own back, or used it).</summary>
        private void DepositMemoryWp4(MotorStatus st)
        {
            var m = _m;
            if (st != MotorStatus.Accepted || m.LastTargetKind != TargetKind.Building) return;
            if (m.LastControl == Prim.Use && m.LastEffect == EffectKind.Deposit && m.LastSource != Ware.None)
            {
                if (!m.Deposited.ContainsKey(m.LastTargetId) && m.Deposited.Count >= HeuristicMind.SocialCap)
                {
                    int lo = int.MaxValue; foreach (var k in m.Deposited.Keys) if (k < lo) lo = k; // forget the oldest-numbered building (order-free)
                    m.Deposited.Remove(lo);
                }
                m.Deposited[m.LastTargetId] = (int)m.LastSource;
            }
            else if (m.LastControl == Prim.Take) m.Deposited.Remove(m.LastTargetId);
        }

        /// <summary>WP4: a store it put something in, seen close (its shown wares, fewer than the shown maximum so the list is whole), no
        /// longer shows that ware: it is gone. An awake person it is not tied to standing at the store is taken for the taker: a grudge (as aftera theft from its hands), less trust, coercion remembered. The memory is dropped either way.</summary>
        private void SeeMyDepositsWp4()
        {
            var m = _m;
            if (m.Deposited.Count == 0 || _p.EntityShows == null) return;
            for (int e = 0; e < _p.EntityCount; e++)
            {
                if (_p.EntityKind[e] != SpatialKind.Building) continue;
                int b = _p.EntityId[e];
                if (!m.Deposited.TryGetValue(b, out int ware) || _g.Distance(_p.Node, _p.EntityNode[e]) > 2) continue;
                int shown = 0; bool there = false;
                for (int k = 0; k < Percept.StoreShows; k++) { var w = _p.EntityShows[e * Percept.StoreShows + k]; if (w == Ware.None) continue; shown++; if ((int)w == ware) there = true; }
                if (there || shown >= Percept.StoreShows) continue;
                m.Deposited.Remove(b); Wp4DepositsGone++;
                int thief = 0, td = 99;
                for (int f = 0; f < _p.EntityCount; f++)
                {
                    if (!IsNpc(f) || !Awake(f)) continue;
                    int id = _p.EntityId[f], d = _g.Distance(_p.EntityNode[f], _p.EntityNode[e]);
                    if (d > 1 || Tied(id) || (Look(f) & Percept.Look.Infant) != 0) continue;
                    if (d < td || d == td && id < thief) { td = d; thief = id; }
                }
                if (thief == 0) continue;
                Wp4DepositThievesBlamed++;
                int g = StoreTheftGrudge * (1000 - m.P.Forgiveness / 2) / 1000;
                int old = m.Grudge.TryGetValue(thief, out int gv) ? gv : 0;
                if (g > old) { m.Grudge[thief] = g; m.GrudgeWhy[thief] = StrikeWhy.Theft; }
                AddTrust(thief, -WitnessTrust); Bump(m.Coercer, thief, 1);
                AddHarmWp4(thief, StoreTheftGrudge, _p.Tick); // batch 4
            }
        }

        /// <summary>WP4 batch 4: harm by <paramref name="id"/> as it perceives it (once per <see cref="HarmGap"/>); harm again soon after it was
        /// resisted means resistance did not stop it.</summary>
        private void RecordHarmWp4(int id, int amount, long tick)
        {
            var m = _m;
            if (id == 0 || amount <= 0) return;
            if (m.HarmAt.TryGetValue(id, out long at) && tick - at < HarmGap) return;
            AddHarmWp4(id, amount, tick);
        }

        private void AddHarmWp4(int id, int amount, long tick)
        {
            var m = _m;
            if (id == 0 || amount <= 0) return;
            Wp4HarmRecorded++;
            if (Trace != null) Trace(_p.Actor, "WP4 harm " + id + " +" + amount + " why " + (m.GrudgeWhy.TryGetValue(id, out int gw) ? gw : 0));
            if (m.ResistedAt.TryGetValue(id, out long r)) { m.ResistedAt.Remove(id); if (tick - r < CheckTicks) { Bump(m.Checked, id, -1); Wp4CheckFails++; } else { Bump(m.Checked, id, 1); Wp4Checks++; } }
            if (!m.Harm.ContainsKey(id) && m.Harm.Count >= HeuristicMind.SocialCap)
            {
                int low = 0, lv = int.MaxValue;
                foreach (var kv in m.Harm) if (kv.Value < lv || kv.Value == lv && kv.Key > low) { lv = kv.Value; low = kv.Key; } // order-free
                m.Harm.Remove(low); m.HarmAt.Remove(low); m.ResistedAt.Remove(low);
            }
            int h = Get(m.Harm, id) + amount;
            m.Harm[id] = h > HarmCap ? HarmCap : h;
            m.HarmAt[id] = tick;
        }

        /// <summary>WP4 batch 4: once a day remembered harm fades (<see cref="HarmKeep"/>); resistance not followed by harm within
        /// <see cref="CheckTicks"/> counts as having stopped the person.</summary>
        private void HarmDayWp4(long tick)
        {
            var m = _m;
            if (m.ResistedAt.Count > 0)
            {
                _keys.Clear(); _keys.AddRange(m.ResistedAt.Keys); _keys.Sort();
                foreach (int k in _keys) if (tick - m.ResistedAt[k] >= CheckTicks) { m.ResistedAt.Remove(k); Bump(m.Checked, k, 1); Wp4Checks++; }
            }
            long day = tick / State.Setup.TicksPerDay;
            if (m.HarmDay == 0) { m.HarmDay = day + 1; return; }
            long days = day + 1 - m.HarmDay;
            if (days <= 0 || m.Harm.Count == 0) { if (days > 0) m.HarmDay = day + 1; return; }
            m.HarmDay = day + 1;
            if (days > 30) days = 30;
            _keys.Clear(); _keys.AddRange(m.Harm.Keys); _keys.Sort();
            foreach (int k in _keys)
            {
                long h = m.Harm[k];
                for (long d = 0; d < days && h > 0; d++) h = h * HarmKeep / 1000;
                if (h <= 0) { m.Harm.Remove(k); m.HarmAt.Remove(k); } else m.Harm[k] = (int)h;
            }
        }

        /// <summary>WP4 batch 4: what resisting <paramref name="id"/> is worth to it: the losses it expects from this person over its horizon
        /// (remembered harm is about ten days' worth at <see cref="HarmKeep"/> 900, so a day's rate is its tenth; the horizon is 3 + patience / 100
        /// days), times its estimate that resistance stops the person: how this person answered resistance it saw (+150 / -150 each) and how
        /// often it yielded to it (+50 each), from 500, scaled by its odds now (even odds: as remembered).</summary>
        private int DeterWp4(int id, int odds, out int loss, out int pStop)
        {
            var m = _m;
            int harm = Get(m.Harm, id);
            int horizon = 3 + m.P.Patience / 100;
            loss = (int)((long)harm * (1000 - HarmKeep) / 1000 * horizon);
            int prior = 500 + 150 * Get(m.Checked, id) + 50 * Get(m.Yielded, id);
            prior = prior < 100 ? 100 : prior > 900 ? 900 : prior;
            pStop = prior * odds / 500;
            pStop = pStop < 50 ? 50 : pStop > 950 ? 950 : pStop;
            return (int)((long)loss * pStop / 1000);
        }

        /// <summary>D30 WP4 batch 2: weight of a witness to its answering a blow (others see it does not take blows quietly).</summary>
        public int WitnessDeter = 30;
        public long Wp4RetaliateDeclined;
        /// <summary>Diagnostics only (set by <c>god-train social</c> arm 2, never by a run spec): SocialWP4 with the retaliation rule of batch 1 (the
        /// S5 rule), to show the quarrel lengths before and after.</summary>
        public bool Wp4BatchOneRetaliation;

        /// <summary>WP4: retaliation as an estimate. Answering a blow is worth its deterrence (this person, and the untied people who see it, strike
        /// it less), by its grudge and reciprocity; a quarrel it has already answered with its own blows is worth less answering again (2 / (2 +
        /// blows dealt since it last forgave), so a chain ends), and less to a forgiving person. Against that: the chance of losing the exchange (a
        /// wound), and the cooperation it would spend (help received, trust, familiarity, believed relatedness). Plus any visible gain.</summary>
        private int RetaliateScoreWp4(int e, int id, int grudge, int gain, int myAttack, int injury, int aggr)
        {
            var m = _m; var P = m.P;
            int odds = QuarrelOdds(e, myAttack, out int witnesses);
            int blows = Get(m.Blows, id);
            // deterrence: the losses it expects from this person over its horizon, as far as answering stops it (batch 4; was the grudge);
            // a quarrel it has already answered is worth less answering again, and less to a forgiving person
            int deter = DeterWp4(id, odds, out int loss, out int pStop) * 2 / (2 + blows) * (1000 - P.Forgiveness / 2) / 1000;
            deter += witnesses * WitnessDeter * P.Reciprocity / 1000 / (1 + blows);
            int risk = (1000 - odds) / 2 + injury / 2;
            int fam = m.Familiar.TryGetValue(id, out int fv) ? fv : 0, trust = TrustOf(id);
            int coop = (Get(m.Helped, id) * 60 + (trust > 0 ? trust / 2 : 0) + fam / 16) * (500 + P.Sociability) / 1000 + Related(id) * (500 + P.Nurturing) / 2000;
            int score = (gain * odds / 1000 + deter) * aggr / 1000 - risk * P.RiskAversion / 1000 - coop - EntField(e, FDist) * 20;
            if (score <= 0) Wp4RetaliateDeclined++;
            if (Trace != null) Trace(_p.Actor, "WP4 retaliate? " + id + " grudge " + grudge + " blows " + blows + " loss " + loss + " pStop " + pStop + " deter " + deter + " odds " + odds + " wit " + witnesses + " coop " + coop + " score " + score);
            return score;
        }

        /// <summary>WP4: what a weapon better than the one it holds is worth to it (0 when the option is off, it holds one as good, or it has
        /// no experience of conflict): its conflicts so far, by its aggression, as far as the weapon adds to its strike.</summary>
        private int ArmsValue(Ware w)
        {
            if (!SocialWP4 || _m == null || _m.ArmsUse <= 0) return 0;
            var o = InteractionBook.Default.OfWare(w);
            if (o == null || o.StrikeAttack <= 0 || StrikeRow(w) == null) return 0;
            int my = BestStrike(out _);
            if (o.StrikeAttack <= my) return 0;
            int use = _m.ArmsUse > 20 ? 20 : _m.ArmsUse;
            return use * 20 * (o.StrikeAttack - my) / o.StrikeAttack * (500 + _m.P.Aggression) / 1000;
        }
    }
}
