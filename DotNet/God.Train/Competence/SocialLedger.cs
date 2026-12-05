using System;
using System.Collections.Generic;
using System.Linq;
using God.Sim;
using God.Sim.Population;
using God.Sim.Population.Households;
using God.Sim.Unified;
using God.Sim.Social;

namespace God.Train.Competence
{
    /// <summary>
    /// D30 WP3: the shared social reporting helper (read-only; it never writes state). It counts goods passing from one person to
    /// another, from the lot moves alone:
    /// <list type="bullet">
    /// <item>direct: a lot handed from one person's carry to another's (<c>HandOver</c> and any carry-to-carry move);</item>
    /// <item>via a store or the ground: a lot taken by one person that another person last put there (deposited, dropped) or made
    /// there (a recipe's or a harvest's output). A merged lot is attributed to its last contributor (an approximation).</item>
    /// </list>
    /// Each transfer is kin or not: a parent, child, sibling (a shared mother or father), a partner, or a member of the same
    /// household when it happened. Also counted: the sim's own social events (gifts, exchanges, a child fed).
    /// Use: construct with the state, call <see cref="OnEvent"/> for every drained event, then read <see cref="Pairs"/> or
    /// <see cref="Summary"/>.
    /// </summary>
    public sealed class SocialLedger
    {
        public sealed class Pair { public int Giver, Receiver; public bool Kin; public string Via; public Ware Ware; public long Units, Times; }

        private readonly GodState _s;
        private readonly Dictionary<int, int> _putBy = new Dictionary<int, int>();
        private readonly Dictionary<(int, int, bool, string, Ware), Pair> _pairs = new Dictionary<(int, int, bool, string, Ware), Pair>();
        public long Gifts, GiftUnits, Exchanges, ExchangeUnits, ChildFed, ChildFedUnits, ChildFedKin;

        public SocialLedger(GodState s) { _s = s; }

        public IEnumerable<Pair> Pairs => _pairs.Values.OrderBy(p => p.Giver).ThenBy(p => p.Receiver).ThenBy(p => p.Via, StringComparer.Ordinal).ThenBy(p => p.Ware);

        /// <summary>Whether the two are kin: parent, child, sibling, partner, or the same household now.</summary>
        public bool Kin(int a, int b)
        {
            var x = _s.Population.Find(a); var y = _s.Population.Find(b);
            if (x?.Life == null || y?.Life == null) return false;
            if (x.Life.Mother == b || x.Life.BioFather == b || y.Life.Mother == a || y.Life.BioFather == a) return true;
            if (x.Life.Mother != 0 && x.Life.Mother == y.Life.Mother || x.Life.BioFather != 0 && x.Life.BioFather == y.Life.BioFather) return true;
            if (x.Household != 0 && x.Household == y.Household) return true;
            return _s.Households != null && Partnerships.Between(_s, a, b) != null;
        }

        private void Add(int giver, int receiver, string via, Ware ware, int units)
        {
            if (giver == 0 || receiver == 0 || giver == receiver || units <= 0) return;
            bool kin = Kin(giver, receiver);
            var k = (giver, receiver, kin, via, ware);
            if (!_pairs.TryGetValue(k, out var p)) _pairs[k] = p = new Pair { Giver = giver, Receiver = receiver, Kin = kin, Via = via, Ware = ware };
            p.Units += units; p.Times++;
        }

        public void OnEvent(SimEvent e)
        {
            switch (e)
            {
                case Produced p when p.Npc != 0 && p.IntoLot != 0 && (p.Reason == ProduceReason.Crafted || p.Reason == ProduceReason.Collected): _putBy[p.IntoLot] = p.Npc; break;
                case ItemMoved m when m.Count > 0:
                    if (m.FromKind == HolderKind.Carry && m.ToKind == HolderKind.Carry) Add(m.FromId, m.ToId, "direct", m.Ware, m.Count);
                    else if (m.FromKind == HolderKind.Carry && m.Actor != 0) _putBy[m.IntoLot] = m.Actor;
                    else if (m.ToKind == HolderKind.Carry && (m.FromKind == HolderKind.Bin || m.FromKind == HolderKind.Ground))
                    {
                        int src = m.ParentLot != 0 && _putBy.TryGetValue(m.ParentLot, out int a) ? a : _putBy.TryGetValue(m.Lot, out int b) ? b : 0;
                        Add(src, m.ToId, m.FromKind == HolderKind.Bin ? "store" : "ground", m.Ware, m.Count);
                    }
                    else if (m.Actor != 0 && m.ToKind != HolderKind.Carry) { int src = _putBy.TryGetValue(m.ParentLot != 0 ? m.ParentLot : m.Lot, out int c) ? c : 0; if (src != 0) _putBy[m.IntoLot] = src; }
                    break;
                case GiftGiven g: Gifts++; GiftUnits += g.Count; break;
                case ExchangeClosed x: Exchanges++; ExchangeUnits += x.AGiven + x.BGiven; break;
                case ChildFed f: ChildFed++; ChildFedUnits += f.Count; if (Kin(f.Feeder, f.Child)) ChildFedKin++; break;
            }
        }

        /// <summary>Totals: units and pairs by route and kin, the distinct givers and receivers.</summary>
        public SortedDictionary<string, long> Summary()
        {
            var d = new SortedDictionary<string, long>(StringComparer.Ordinal);
            void Inc(string k, long v) => d[k] = (d.TryGetValue(k, out long o) ? o : 0) + v;
            foreach (var p in _pairs.Values)
            {
                Inc("units " + p.Via + (p.Kin ? " kin" : " non-kin"), p.Units);
                Inc("units all", p.Units);
                if (p.Kin) Inc("units kin", p.Units);
            }
            d["pairs"] = _pairs.Values.Select(p => (p.Giver, p.Receiver)).Distinct().Count();
            d["givers"] = _pairs.Values.Select(p => p.Giver).Distinct().Count();
            d["receivers"] = _pairs.Values.Select(p => p.Receiver).Distinct().Count();
            d["gifts"] = Gifts; d["gift units"] = GiftUnits; d["exchanges"] = Exchanges; d["exchange units"] = ExchangeUnits;
            d["child fed"] = ChildFed; d["child fed units"] = ChildFedUnits; d["child fed by kin"] = ChildFedKin;
            return d;
        }
    }
}
