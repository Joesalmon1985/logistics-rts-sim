using System;
using System.Collections.Generic;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;

namespace God.Train.Heuristic
{
    /// <summary>
    /// D18 "prosperity to children" runner-side observer (reads events and state, never changes the sim). It follows the provenance of
    /// food lots (who crafted them, whether they passed through a store bin, who carries them) to every meal a child eats (eaten by itself
    /// or fed by someone), and once a night records where each adult founder sleeps relative to its mate (the other parent of its latest
    /// child; else, for a woman, the man of her conception tally, and for a man, a woman whose tally names him) and, when apart, the
    /// founder's current goal. Truth reads only for measurement; the hashes are unchanged.
    /// </summary>
    public sealed class KinObserver
    {
        readonly GodState _s;
        readonly Dictionary<int, int> _maker = new Dictionary<int, int>();    // lot -> crafter
        readonly Dictionary<int, int> _carrier = new Dictionary<int, int>();  // lot -> person whose carry it last entered
        readonly HashSet<int> _fromStore = new HashSet<int>();                // lots that came out of a store bin (not a workstation's output)
        readonly HashSet<Ware> _foods;
        /// <summary>Per eater (a child of the run): meal counts by "feeder|food|stored".</summary>
        public readonly Dictionary<int, SortedDictionary<string, int>> ChildEats = new Dictionary<int, SortedDictionary<string, int>>();
        /// <summary>Per feeder: meals given to its own children, by "food|stored".</summary>
        public readonly Dictionary<int, SortedDictionary<string, int>> FedOwn = new Dictionary<int, SortedDictionary<string, int>>();
        /// <summary>Per adult founder: nights by where it slept relative to its mate, and its goal on the nights apart.</summary>
        public readonly Dictionary<int, SortedDictionary<string, int>> MateNights = new Dictionary<int, SortedDictionary<string, int>>();

        public KinObserver(GodState s) { _s = s; _foods = new HashSet<Ware>(new CatalogueMeans().Foods); }

        static void Inc(Dictionary<int, SortedDictionary<string, int>> d, int who, string k)
        {
            if (!d.TryGetValue(who, out var m)) d[who] = m = new SortedDictionary<string, int>(StringComparer.Ordinal);
            m[k] = (m.TryGetValue(k, out int v) ? v : 0) + 1;
        }

        bool StoreBin(int bin)
        {
            foreach (var b in _s.Unification.Buildings) { if (b.Storage == bin) return true; if (b.WorkOut == bin || b.WorkIn == bin) return false; }
            return false;
        }

        /// <param name="parents">mother and father of a person born in the run, or (0, 0).</param>
        public void OnEvent(SimEvent e, Func<int, (int mother, int father)> parents)
        {
            switch (e)
            {
                case Produced pr when pr.Lot != 0 && _foods.Contains(pr.Ware):
                    if (pr.Reason == ProduceReason.Crafted) { _maker[pr.Lot] = pr.Npc; if (pr.IntoLot != 0) _maker[pr.IntoLot] = pr.Npc; }
                    break;
                case ItemMoved im when _foods.Contains(im.Ware):
                {
                    int mk = _maker.TryGetValue(im.Lot, out int a) ? a : _maker.TryGetValue(im.ParentLot, out int b) ? b : 0;
                    int into = im.IntoLot != 0 ? im.IntoLot : im.Lot;
                    if (mk != 0) _maker[into] = mk;
                    bool st = _fromStore.Contains(im.Lot) || _fromStore.Contains(im.ParentLot);
                    if (im.FromKind == HolderKind.Bin && im.ToKind == HolderKind.Carry && StoreBin(im.FromId)) st = true;
                    if (st) _fromStore.Add(into);
                    if (im.ToKind == HolderKind.Carry) _carrier[into] = im.ToId;
                    break;
                }
                case Consumed cs when cs.Reason == ConsumeReason.Eaten && _foods.Contains(cs.Ware):
                {
                    var (mo, fa) = parents(cs.Npc);
                    if (mo == 0 && fa == 0) break; // founders: not a child of the run
                    var n = _s.Population.Find(cs.Npc);
                    if (n == null || n.Stage != LifeStage.Child) break;
                    int feeder = cs.Lot != 0 && _carrier.TryGetValue(cs.Lot, out int c) ? c : cs.Npc;
                    string who = feeder == cs.Npc ? "self" : feeder == mo ? "mother" : feeder == fa ? "father" : "other";
                    int mk = cs.Lot != 0 && _maker.TryGetValue(cs.Lot, out int m0) ? m0 : 0;
                    string food = mk != 0 ? (mk == mo || mk == fa ? "made_by_parent" : "made_by_other") : HexTypes.ForageIndex(cs.Ware) >= 0 ? (cs.Lot == 0 ? "forage_at_source" : "forage") : "made_unknown";
                    string st = cs.Lot != 0 && _fromStore.Contains(cs.Lot) ? "stored" : "carried";
                    Inc(ChildEats, cs.Npc, who + "|" + food + "|" + st);
                    if (who == "mother" || who == "father") Inc(FedOwn, feeder, food + "|" + st);
                    break;
                }
            }
        }

        /// <summary>Once a night (runner's night sample): each adult founder alive, where it sleeps relative to its mate.</summary>
        public void Night(List<int> founders, Func<int, bool> adult, Func<int, int> lastChildOtherParent, HeuristicPolicy heur, List<int> ids)
        {
            var un = _s.Unification;
            foreach (int f in founders)
            {
                if (!adult(f)) continue;
                var n = _s.Population.Find(f); var u = un.PersonOf(f);
                if (n == null || !n.Alive || u == null || n.Life == null) continue;
                int mate = lastChildOtherParent(f);
                var mn = mate != 0 ? _s.Population.Find(mate) : null;
                if (mn == null || !mn.Alive) mate = 0;
                if (mate == 0 && n.Life.Sex == 0 && u.PrevMate != 0) mate = u.PrevMate;
                if (mate == 0 && n.Life.Sex != 0) foreach (int w in ids) { var wu = un.PersonOf(w); var wn = _s.Population.Find(w); if (wu != null && wn != null && wn.Alive && wu.PrevMate == f) { mate = w; break; } }
                mn = mate != 0 ? _s.Population.Find(mate) : null;
                if (mn == null || !mn.Alive) { Inc(MateNights, f, "no_mate"); continue; }
                var mu = un.PersonOf(mate);
                int a = u.Occupying, b = mu != null ? mu.Occupying : 0;
                string k = a == 0 && b == 0 ? "both_out" : a == 0 ? "self_out" : b == 0 ? "mate_out" : a == b ? "same" : "different";
                Inc(MateNights, f, k);
                if (k != "same")
                {
                    var mind = heur?.MindOf(f);
                    if (mind != null) Inc(MateNights, f, "apart_goal " + mind.Goal + (mind.StackGoal != HGoal.None && mind.StackGoal != mind.Goal ? "/" + mind.StackGoal : ""));
                    if (!n.Action.Asleep) Inc(MateNights, f, "apart_awake");
                    if (a != 0 && b != 0) { var ba = un.BuildingById(a); var bb = un.BuildingById(b); if (ba != null && bb != null) Inc(MateNights, f, _s.Territory.Grid.Distance(ba.Node, bb.Node) <= 6 ? "different_near" : "different_far"); }
                }
            }
        }
    }
}
