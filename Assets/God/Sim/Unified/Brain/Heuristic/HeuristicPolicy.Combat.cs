using God.Sim.Learning;
using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// P5 minimal combat (D9, D14, D15.5): three more intentions of the heuristic brain, scored by the same generic utility as the
    /// others and read only from the body's own percept: strike a person, take from others (a store it never stocked, or the carry
    /// of a person who cannot resist), and retreat when its own pain is high. No raid, no tribe script, no per-object code: the score
    /// is expected gain (the target is seen carrying, or a store is seen holding goods, valued by the person's hunger and thirst)
    /// times the odds of winning (perceived kin allies against perceived non-kin defenders, weighted by its own best strike value;
    /// other people's arms are not in the percept, so they count as an empty hand), plus retaliation (grudges from blows it felt,
    /// and a fading hostility to outsiders), minus injury risk weighted by risk aversion, scaled by aggression.
    /// </summary>
    public sealed partial class HeuristicPolicy
    {
        /// <summary>P5 counters: strike and take submissions, retreats chosen.</summary>
        public long StrikesTried, TakesTried, RetreatsChosen, StrikeCandidates, TakeCandidates, OutsidersSeen;
        /// <summary>S6 (priority 4): takes from sleepers and stores weigh trust, familiarity and the risk of a blow back (on by default).</summary>
        public bool TakeCostOn = true;
        public int TakeTrustWeight = 500, TakeFamiliarCap = 1200, TakeRetaliation = 250, TakeWitness = 120;
        public long TakesDeclinedByCost;

        private int TakeCost(int id, bool sleeper, int defenders)
        {
            var m = _m; var P = m.P;
            int trust = id != 0 && m.Trust.TryGetValue(id, out int tv) && tv > 0 ? tv : 0;
            int fam = id != 0 && m.Familiar.TryGetValue(id, out int fv) ? (fv > TakeFamiliarCap ? TakeFamiliarCap : fv) : 0;
            int c = trust * TakeTrustWeight / 1000 * (500 + P.Reciprocity) / 1000 + fam / 4 * (500 + P.Sociability) / 1000;
            if (SocialWP4) c = trust * TakeTrustWeight / 1000 * (500 + P.Reciprocity) / 1000 + (Get(m.Helped, id) * 60 + fam / 16) * (500 + P.Sociability) / 1000; // D30 WP4: the cooperation it would lose (as a demand weighs it)
            int back = (sleeper ? TakeRetaliation : 0) + defenders * TakeWitness;
            c += back * (400 + P.RiskAversion) / 1000;
            if (id != 0 && m.Grudge.TryGetValue(id, out int gv) && gv > 0) c /= 2; // it took or struck first
            return c;
        }
        /// <summary>S5: a retreat is kept for this many ticks (until 4 away from the threat).</summary>
        public int RetreatTicks = 240;
        /// <summary>S5: grudge points one blow dealt in return takes away (plus forgiveness / 2).</summary>
        public int RevengeSatisfies = 300;

        private const int FKin = 4, FAggr = 7, FBits = 3, FDist = 2;
        private static readonly int OInjury = ObsSchema.OffsetOf("injury");
        private readonly System.Collections.Generic.List<int> _keys = new System.Collections.Generic.List<int>();

        private int EntField(int e, int f) => _obs[OEnt + e * ObsSchema.EntityFields + f];
        private bool IsNpc(int e) => _p.EntityKind[e] == SpatialKind.Npc;
        private bool Awake(int e) => (EntField(e, FBits) & Percept.Bits.Asleep) == 0;

        /// <summary>The best strike it can deal with what it holds (the empty hand is the floor); the ware is None for the hand.</summary>
        private int BestStrike(out Ware ware)
        {
            ware = Ware.None; int best = Catalogue.EmptyHandStrikeAttack;
            var book = InteractionBook.Default;
            for (int k = 0; k < ObsSchema.CarrySlots; k++)
            {
                if (_carryCount[k] <= 0) continue;
                var o = book.OfWare(_carryWare[k]);
                if (o != null && o.StrikeAttack > best && StrikeRow(_carryWare[k]) != null) { best = o.StrikeAttack; ware = _carryWare[k]; }
            }
            return best;
        }

        private static InteractionDef StrikeRow(Ware w)
        {
            var book = InteractionBook.Default;
            int r = Resolver.Match(book, TargetKind.Npc, 0, 0, w == Ware.None ? 0 : 1, w, out _);
            if (r < 0) return null;
            var row = book.Row(r);
            return row.Effects.Count > 0 && row.Effects[0].Kind == EffectKind.Strike ? row : null;
        }

        /// <summary>Awake kin and awake non-kin perceived within <paramref name="radius"/> of <paramref name="node"/> (one id excluded).</summary>
        private void Count(int node, int radius, int except, out int kin, out int others)
        {
            kin = 0; others = 0;
            for (int e = 0; e < _p.EntityCount; e++)
            {
                if (!IsNpc(e) || _p.EntityId[e] == except || !Awake(e)) continue;
                if (_g.Distance(node, _p.EntityNode[e]) > radius) continue;
                if (EntField(e, FKin) != 0) kin++; else others++;
            }
        }

        private int GoodsValue() => 150 + Need(NeedChannel.Hunger) / 2 + Need(NeedChannel.Thirst) / 4;

        /// <summary>Odds of winning (permille): its own strike plus its allies' (empty hands) against the defenders' (empty hands).</summary>
        private static int Odds(int allies, int myAttack, int defenders)
        {
            long ours = myAttack + (long)allies * Catalogue.EmptyHandStrikeAttack;
            long theirs = (long)defenders * Catalogue.EmptyHandStrikeAttack;
            return theirs <= 0 ? 1000 : (int)(ours * 1000 / (ours + theirs));
        }

        /// <summary>D30 WP4 batch 4: when resisting a person it remembers harming it does not pay (its deterrence less its risk is not positive),
        /// keeping away is the remaining answer: worth a day's expected loss from that person (a horizon's loss / horizon) by its risk aversion,
        /// less what leaving costs (half the opportunity). Only within 3; one retreat at a time.</summary>
        private void FleeWp4(int e, int id, int myAttack, int injury, int opportunity, long tick)
        {
            var m = _m; var P = m.P;
            if (Get(m.Harm, id) <= 0 || EntField(e, FDist) > 3 || m.RetreatFrom != 0 && m.RetreatFrom != id && tick <= m.RetreatUntil) return;
            int odds = QuarrelOdds(e, myAttack, out _);
            int deter = DeterWp4(id, odds, out int loss, out int pStop);
            int risk = (1000 - odds) / 2 + injury / 2;
            if (deter - risk * P.RiskAversion / 1000 > 0) return;
            int horizon = 3 + P.Patience / 100;
            int v = loss / horizon * (500 + P.RiskAversion) / 1000 - opportunity / 2;
            if (Trace != null) Trace(_p.Actor, "WP4 flee? " + id + " loss " + loss + " pStop " + pStop + " deter " + deter + " risk " + risk + " opp " + opportunity + " v " + v);
            if (v <= 0) return;
            if (m.RetreatFrom != id || tick > m.RetreatUntil) { m.RetreatFrom = id; m.RetreatUntil = tick + RetreatTicks; Wp4DeterFlees++; }
            _cands.Add(new Cand { Goal = HGoal.Retreat, Arg = id, Score = v });
        }

        private void JudgeCombat(MotorStatus st)
        {
            var m = _m;
            if (st == MotorStatus.Accepted && m.LastControl == Prim.Use && m.LastEffect == EffectKind.Deposit && m.LastTargetKind == TargetKind.Building)
                m.MyStores.Add(m.LastTargetId);
            if (SocialWP4) DepositMemoryWp4(st); // D30 WP4: what it put where (its own memory; no ownership)
            // S5: a blow dealt in return satisfies part of the grudge (revenge is not endless; forgiveness shortens it)
            if (st == MotorStatus.Accepted && m.LastControl == Prim.Use && m.LastEffect == EffectKind.Strike && m.LastTargetKind == TargetKind.Npc && m.Grudge.TryGetValue(m.LastTargetId, out int g))
            {
                if (SocialWP4) { Bump(m.Blows, m.LastTargetId, 1); if (m.Harm.ContainsKey(m.LastTargetId) && !m.ResistedAt.ContainsKey(m.LastTargetId)) m.ResistedAt[m.LastTargetId] = _p.Tick; } // D30 WP4: this quarrel has been answered once more (batch 4: resistance, to be judged)
                g -= RevengeSatisfies + m.P.Forgiveness / 2;
                if (g <= 0) { m.Grudge.Remove(m.LastTargetId); m.GrudgeWhy.Remove(m.LastTargetId); } else m.Grudge[m.LastTargetId] = g;
            }
        }

        private void AddCombat(int opportunity)
        {
            var m = _m; var P = m.P;
            int pain = Need(NeedChannel.Pain);
            int injury = _obs[OInjury];
            // grudges fade with forgiveness (sorted keys: a deterministic order)
            if (m.Grudge.Count > 0)
            {
                _keys.Clear(); _keys.AddRange(m.Grudge.Keys); _keys.Sort();
                foreach (var k in _keys) { int g = m.Grudge[k] - 1 - P.Forgiveness / 250; if (g <= 0) { m.Grudge.Remove(k); m.GrudgeWhy.Remove(k); if (SocialWP4) m.Blows.Remove(k); } else m.Grudge[k] = g; }
            }
            if (m.OutsiderHostility > 0) m.OutsiderHostility -= 1 + P.Forgiveness / 250;
            if (m.OutsiderHostility < 0) m.OutsiderHostility = 0;
            int nearThreat = -1, threatDist = 99;
            for (int e = 0; e < _p.EntityCount; e++)
            {
                if (!IsNpc(e)) continue;
                int ag = EntField(e, FAggr), id = _p.EntityId[e];
                if (ag > 0)
                {
                    int g = m.Grudge.TryGetValue(id, out int old) ? old : 0;
                    if (SocialWP4 && ag >= FreshTake) RecordHarmWp4(id, DefendHarm, _p.Tick); // D30 WP4 batch 4: a blow felt (fresh)
                    if (ag > g) { m.Grudge[id] = ag; m.GrudgeWhy[id] = StrikeWhy.Blow; if (SocialWP4 && g == 0) m.ArmsUse++; } // S5: the reason is remembered (D30 WP4: a blow felt is conflict experienced)
                    if (EntField(e, FKin) == 0 && ag / 2 > m.OutsiderHostility) m.OutsiderHostility = ag / 2;
                }
                int d = EntField(e, FDist);
                if (Awake(e) && (EntField(e, FKin) == 0 || ag > 0) && d < threatDist) { threatDist = d; nearThreat = e; }
            }
            // ---- retreat: pain above the band with a threat near (S5: one retreat is kept until it is 4 away or the window ends: no oscillation)
            int band = State.Tuning.Unification.UN8.PainBreaksOff;
            long tick = _p.Tick;
            if (pain >= band && nearThreat >= 0 && threatDist <= 2)
            {
                int from = _p.EntityId[nearThreat];
                if (m.RetreatFrom != from || tick > m.RetreatUntil) { m.RetreatFrom = from; m.RetreatUntil = tick + RetreatTicks; RetreatEpisodes++; }
            }
            if (m.RetreatFrom != 0 && tick <= m.RetreatUntil)
            {
                int re = NpcSlot(m.RetreatFrom);
                if (re >= 0 && EntField(re, FDist) < 4) _cands.Add(new Cand { Goal = HGoal.Retreat, Arg = m.RetreatFrom, Score = (pain > band ? pain : band) * (500 + P.RiskAversion) / 1000 + 150 });
                else m.RetreatFrom = 0;
            }
            int myAttack = BestStrike(out _);
            int value = GoodsValue();
            int aggr = 600 + 2 * P.Aggression; // permille scale of every combat score
            AddConflict(opportunity, tick, myAttack, injury, aggr); // S5: answer threats, disputes, defence
            if (pain >= band) return; // a body in that much pain does not start a fight
            // ---- strike a perceived person
            for (int e = 0; e < _p.EntityCount; e++)
            {
                if (!IsNpc(e) || !Awake(e)) continue;
                int id = _p.EntityId[e];
                bool kin = EntField(e, FKin) != 0;
                int grudge = m.Grudge.TryGetValue(id, out int gv) ? gv : 0;
                if (!kin) OutsidersSeen++;
                if (grudge == 0) { if (SocialWP4 && Get(m.Harm, id) > 0) FleeWp4(e, id, myAttack, injury, opportunity, tick); continue; } // S5: a gain is sought by a dispute first (a threat), never by an unannounced blow
                bool carrying = (EntField(e, FBits) & Percept.Bits.Carrying) != 0;
                Count(_p.EntityNode[e], 2, id, out int allies, out int defenders);
                if (kin) { int t = allies; allies = defenders; defenders = t; } // a quarrel with kin: the kin around are not on its side
                int odds = Odds(allies, myAttack, defenders + 1);
                int gain = carrying ? value : 0;
                int retaliation = grudge * (400 + P.Reciprocity) / 1000 + (kin ? 0 : m.OutsiderHostility * P.Reciprocity / 1000);
                int baseValue = gain * odds / 1000 + retaliation;
                if (baseValue <= 0) continue;
                int risk = (1000 - odds) / 2 + injury / 2; // the chance of losing the exchange, half of it a wound
                // retaliation is immediate (a blow just felt outweighs routine work); gain-driven strikes pay the opportunity cost
                int score = baseValue * aggr / 1000 - risk * P.RiskAversion / 1000 - (grudge > 0 ? 0 : opportunity / 2) - EntField(e, FDist) * 20;
                if (SocialWP4 && !Wp4BatchOneRetaliation) score = RetaliateScoreWp4(e, id, grudge, gain, myAttack, injury, aggr);
                if (SocialWP4 && !Wp4BatchOneRetaliation && score <= 0) FleeWp4(e, id, myAttack, injury, opportunity, tick); // batch 4: resisting does not pay
                if (score > 0) { StrikeCandidates++; _cands.Add(new Cand { Goal = HGoal.Strike, Arg = id, Score = score }); }
            }
            // ---- take: a sleeping outsider's carry (it cannot resist) or a store it never stocked
            if (_used >= ObsSchema.CarrySlots) return;
            for (int e = 0; e < _p.EntityCount; e++)
            {
                int bits = EntField(e, FBits), id = _p.EntityId[e];
                bool sleeperCarry = IsNpc(e) && !Awake(e) && (bits & Percept.Bits.Carrying) != 0 && (SocialWP4 ? !Tied(id) && (Look(e) & Percept.Look.Infant) == 0 : EntField(e, FKin) == 0); // D30 WP4: any unrelated sleeper
                bool store = _p.EntityKind[e] == SpatialKind.Building && (bits & Percept.Bits.StoreHolds) != 0 && !m.MyStores.Contains(id);
                if (!sleeperCarry && !store) continue;
                Count(_p.EntityNode[e], 2, IsNpc(e) ? id : 0, out int allies, out int defenders);
                if (SocialWP4 && sleeperCarry && EntField(e, FKin) != 0) { int t = allies; allies = 0; defenders += t; } // D30 WP4: inside its group, the awake around are witnesses, not allies
                if (store && defenders == 0) continue; // a store no outsider stands by is taken to be its own people's (or no one's)
                int odds = Odds(allies, myAttack, defenders);
                int risk = (1000 - odds) / 2 + injury / 2;
                int tv = value;
                if (SocialWP4)
                {
                    // D30 WP4: what it sees there is worth to it, net of getting it by its own means (as a demand weighs it)
                    tv = 0;
                    if (_p.EntityShows != null)
                        for (int k = 0; k < Percept.StoreShows; k++)
                        {
                            var sw = _p.EntityShows[e * Percept.StoreShows + k];
                            if (sw == Ware.None || Room(sw) <= 0) continue;
                            if (Means.Foods.Contains(sw) && Need(NeedChannel.Hunger) < 300 && FoodInHand() >= 1 + P.RiskAversion / 400) continue;
                            if (!Means.Foods.Contains(sw) && StackShortfall(sw) <= 0) continue;
                            int g = DisputeGain(sw); if (g > tv) tv = g;
                        }
                    if (tv <= 0) continue;
                }
                int score = tv * odds / 1000 * aggr / 1000 - risk * P.RiskAversion / 1000 - opportunity / 2 - EntField(e, FDist) * 20;
                if (TakeCostOn && score > 0)
                {
                    // S6: what a take costs it, by its own beliefs: the trust and familiarity it would spend, and the blow it may get back
                    // (a sleeper finds who took from it on waking; those standing by see it). A person who took from it first costs less.
                    int cost = TakeCost(id, sleeperCarry, defenders);
                    if (score - cost <= 0) TakesDeclinedByCost++;
                    score -= cost;
                }
                if (SocialWP4 && score > 0) score -= SeenTakeCostWp4(_p.EntityNode[e], sleeperCarry ? id : 0); // D30 WP4 batch 5: being seen (watchers, the carrier)
                if (score > 0) TakeCandidates++;
                if (score > 0 && SocialWP4 && sleeperCarry && EntField(e, FKin) != 0) Wp4InGroupTakes++;
                if (score > 0) _cands.Add(new Cand { Goal = sleeperCarry ? HGoal.TakeCarry : HGoal.TakeStore, Arg = id, Score = score });
            }
        }

        private int EntityOf(TargetKind kind, int id)
        {
            for (int e = 0; e < _p.EntityCount; e++) if (Percept.TargetKindOf(_p.EntityKind[e]) == kind && _p.EntityId[e] == id) return e;
            return -1;
        }

        private bool PlanCombat(HGoal goal, int arg, out HPlanStep step)
        {
            step = default;
            switch (goal)
            {
                case HGoal.Strike:
                {
                    int e = EntityOf(TargetKind.Npc, arg);
                    if (e < 0) return false;
                    if (!StrikeAt(arg, e, out step)) return false;
                    RetaliationsChosen++;
                    SetWhy(arg, _m.GrudgeWhy.TryGetValue(arg, out int why) ? why : StrikeWhy.Blow); // S5: retaliation, by the grudge's reason
                    step.Why = "retaliate";
                    return true;
                }
                case HGoal.TakeStore: case HGoal.TakeCarry:
                {
                    var kind = goal == HGoal.TakeStore ? TargetKind.Building : TargetKind.Npc;
                    int e = EntityOf(kind, arg);
                    if (e < 0) return false;
                    step = new HPlanStep { Kind = HStep.Take, TargetKind = kind, TargetId = arg, Node = _p.EntityNode[e], Mem = -1, Why = "take" };
                    return true;
                }
                case HGoal.Retreat:
                {
                    int e = EntityOf(TargetKind.Npc, arg);
                    if (e < 0) return false;
                    int from = _p.EntityNode[e], best = -1, bd = -1;
                    for (int k = 0; k < 6; k++)
                    {
                        int n = _g.Neighbour(_p.Node, k);
                        if (n < 0 || _m.Passable[n] == 2) continue;
                        int d = _g.Distance(n, from);
                        if (d > bd) { bd = d; best = n; }
                    }
                    if (best < 0) return false;
                    RetreatsChosen++;
                    step = new HPlanStep { Kind = HStep.Retreat, Node = best, Mem = -1, Why = "retreat" };
                    return true;
                }
            }
            return false;
        }

        private BrainChoice ExecTake(in HPlanStep s, in ActMask mask, ref Rng rng)
        {
            int e = EntityOf(s.TargetKind, s.TargetId);
            int dist = _g.Distance(_p.Node, s.Node);
            int reach = s.TargetKind == TargetKind.Building ? Reach.Store : Reach.Touch;
            // D28 batch 3 (PartialTake): the legality mask probes a whole-lot TAKE; a part of a lot too heavy whole is still a TAKE the
            // motor accepts, so a store take with a count is submitted and the motor decides (a refusal is learned from as any)
            bool partial = PartialTake && s.TargetKind == TargetKind.Building && s.Count > 0 && s.Count < 1000;
            if (e >= 0 && dist <= reach && (ActMask.Allows(mask.Control, (int)Prim.Take) || partial))
            {
                var c = BrainChoice.Of(Prim.Take); c.Target = e; c.Quantity = QuantityOption(s.Count); // S2b: the largest bucket not above the count (a count above 6 once took the whole lot)
                // S2b / R95 (d): reach for the wanted ware where it is seen lying in the store (TAKE slot = its place among the wares seen)
                if (s.TargetKind == TargetKind.Building && s.Source != Ware.None && _p.EntityShows != null)
                    for (int k = 0; k < Percept.StoreShows; k++) if (_p.EntityShows[e * Percept.StoreShows + k] == s.Source) { c.Slot = k + 1; break; }
                TakesTried++;
                return Remember(c, s.TargetKind, s.TargetId);
            }
            if (dist <= reach) return Reposition(s.Node, s.TargetKind == TargetKind.Building ? 1 : 0, reach, s.TargetKind, s.TargetId, in mask, ref rng); // in reach, not in view: another node within reach
            return Navigate(s.Node, s.TargetKind == TargetKind.Building ? 1 : 0, reach, in mask, ref rng);
        }
    }
}
