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

        /// <summary>Why a strike was chosen: 1 retaliation for a blow felt, 2 for a take from its carry, 3 for a blow on kin (seen), 4 kin
        /// defence (stepping in), 5 defence of another, 6 an escalated dispute, 7 gain without a dispute (none: kept for the record).</summary>
        public static class StrikeWhy { public const int Blow = 1, Theft = 2, KinBlow = 3, KinDefence = 4, Defence = 5, Dispute = 6; }

        // ================================================================ perception

        /// <summary>Blows seen and takes found (its own percept): grudges with their reason, a call to defend.</summary>
        private void PerceiveConflict(long tick)
        {
            var m = _m; var p = _p;
            if (p.EntityStruck == null) return;
            for (int e = 0; e < p.EntityCount; e++)
            {
                if (!IsNpc(e)) continue;
                int id = p.EntityId[e];
                int took = p.EntityTookMine[e];
                if (took > 0)
                {
                    int g = took * TheftGrudge / 1000;
                    int old = m.Grudge.TryGetValue(id, out int gv) ? gv : 0;
                    if (g > old) { m.Grudge[id] = g; m.GrudgeWhy[id] = StrikeWhy.Theft; }
                }
                int victim = p.EntityStruck[e];
                if (victim == 0 || victim == p.Actor || victim == id) continue;
                // who was struck: kin (by sight, or its company, its infant), else another it knows or a person of its own group by sight
                int ve = NpcSlot(victim);
                bool vkin = victim == m.Bond || victim == m.Ward || ve >= 0 && (EntField(ve, FKin) != 0 || (Look(ve) & (Percept.Look.Kin | Percept.Look.MyChild)) != 0);
                bool akin = EntField(e, FKin) != 0;
                int fam = m.Familiar.TryGetValue(victim, out int fv) ? fv : 0;
                if (akin && !vkin) continue; // its own kin struck an outsider: not its quarrel
                if (!vkin && fam < 50 && (ve < 0 || EntField(ve, FKin) == 0)) continue; // a stranger struck a stranger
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
            if (!h.ToMe) return;
            switch ((GestureAct)h.Act)
            {
                case GestureAct.Threaten:
                    ThreatsHeard++;
                    m.ThreatBy = h.Speaker; m.ThreatNode = h.SpeakerNode; m.ThreatWare = (Ware)h.R2.Ware; m.ThreatAt = tick; m.ThreatCorr = h.Corr; m.ThreatAnswered = false;
                    break;
                case GestureAct.Surrender:
                    if (m.DispWith == h.Speaker && h.Corr != 0 && h.Corr == m.DispCorr) { m.DispStage = 2; m.DispSince = tick; }
                    break;
                case GestureAct.Refuse:
                    if (m.DispWith == h.Speaker && h.Corr != 0 && h.Corr == m.DispCorr && m.DispStage == 1) { m.DispStage = 3; m.DispSince = tick; }
                    break;
            }
        }

        // ================================================================ candidates

        /// <summary>The ware it wants that the perceived person visibly carries (by its own valuation), or None.</summary>
        private Ware WantedFrom(int e, out int value)
        {
            value = 0; var best = Ware.None;
            if (_p.EntityShows == null) return best;
            for (int k = 0; k < Percept.StoreShows; k++)
            {
                var w = _p.EntityShows[e * Percept.StoreShows + k];
                if (w == Ware.None) continue;
                bool food = Means.Foods.Contains(w);
                if (food && Need(NeedChannel.Hunger) < 300) continue; // not hungry: no food is worth a quarrel
                if (!food && !StackNeeds(w)) continue;               // a material only when a plan of its own needs it
                if (Room(w) <= 0) continue;
                int v = ValueOf(w);
                if (v > value) { value = v; best = w; }
            }
            return best;
        }

        /// <summary>S5: the conflict intentions: answer a threat, carry on a dispute, defend someone struck near, start a dispute.</summary>
        private void AddConflict(int opportunity, long tick, int myAttack, int injury, int aggr)
        {
            var m = _m; var P = m.P;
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
                    int odds = Odds(allies, myAttack, foes + 1);
                    int baseV = m.DefendKin ? DefendKinBase + P.Nurturing / 2 : DefendOtherBase + P.Sociability / 3 + (m.Familiar.TryGetValue(m.DefendVictim, out int fv) ? (fv > 400 ? 200 : fv / 2) : 0);
                    int risk = (1000 - odds) / 2 + injury / 2;
                    int v = baseV * odds / 1000 * (700 + P.Aggression / 2) / 1000 - risk * P.RiskAversion / 1000 - EntField(e, FDist) * 15;
                    if (v > 0) _cands.Add(new Cand { Goal = HGoal.Defend, Arg = m.DefendAgainst, Score = v });
                }
            }
            // ---- start a dispute over a good another visibly carries ----
            if (m.DispWith != 0 || Need(NeedChannel.Pain) >= State.Tuning.Unification.UN8.PainBreaksOff) return;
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
                var w = m.ThreatWare;
                int slot = CarrySlotOf(w);
                Count(_p.Node, 2, by, out int kinNear, out int othersNear);
                bool tkin = EntField(e, FKin) != 0;
                int allies = tkin ? othersNear : kinNear, foes = tkin ? kinNear : othersNear;
                int odds = Odds(allies, BestStrike(out _), foes + 1);
                int keep = (slot >= 0 ? ValueOf(w) + 100 : 0) * odds / 1000 + P.Aggression / 4 - (tkin ? 200 : 0) - TrustOf(by) / 4;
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
                Threats++;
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
            Count(_p.EntityNode[te], 2, arg, out int al, out int df);
            int od = Odds(al, BestStrike(out _), df + 1);
            int value = ValueOf(m.DispWare);
            int risk = (1000 - od) / 2 + _obs[OInjury] / 2;
            int esc = value * od / 1000 * (600 + 2 * P.Aggression) / 1000 - risk * P.RiskAversion / 1000 - P.Forgiveness / 5 - P.Reciprocity / 5;
            if (esc <= EscalateBar) { EndDispute(false); return false; }
            if (!StrikeAt(arg, te, out step)) { EndDispute(false); return false; }
            Escalations++;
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
    }
}
