using System.Collections.Generic;
using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// UN1 (design 4.6, spec 5.6): the environment books as invariants, called from <see cref="UnifiedInvariants.Check"/> through the UN1
    /// slot. <c>Geo-1</c> per hex <c>IssuedEver = Pending + Wasted + MaterialisedEver</c>; <c>Geo-2</c> <c>Σ MaterialisedEver = Σ Stock + Σ CollectedEver</c>;
    /// <c>Geo-3</c> stocks within 0..Cap and pending within 0..AllowanceCap x k (D25.8's factor of the hex, from the current HQs); <c>Geo-4</c> no raw ware is ever produced as Foraged (UN3b's collection is the only raw producer; UN0's goods fixtures place raws by other reasons)
    /// (only UN3b's collection makes a raw lot); <c>Geo-5</c> (determinism) is a test; P2-1 <c>Geo-6</c> per secondary deposit <c>SuppliedEver = Stock + TakenEver</c> (a finite one supplied
    /// exactly its Cap), deposits being outside Geo-2. Also: no legacy source in a unified world, seaweed
    /// only on coast nodes.
    /// </summary>
    public static partial class UnifiedHooks
    {
        static partial void CheckUN1(GodState s, List<string> bad)
        {
            var u = s.Unification;
            if (!Unified.WorldOn(s)) return;
            var t = s.Tuning.Unification.UN1;
            long mat = 0, stock = 0, taken = 0;
            var k = AllowanceRules.FactorsOrNull(s); // D25.8: the Pending cap is AllowanceCap x k (k 1 with HqMode 0, so unchanged there)
            foreach (var h in u.Supply)
            {
                if (h.IssuedEver != h.Pending + h.Wasted + h.MaterialisedEver) bad.Add("Geo-1: hex " + h.Hex + " issued " + h.IssuedEver + " != pending " + h.Pending + " + wasted " + h.Wasted + " + materialised " + h.MaterialisedEver);
                int cap = t.AllowanceCap * AllowanceRules.FactorOf(k, h.Hex); // caveat: k is read from the HQs now; if a completed HQ is ever lost or demoted, Pending granted under the old, larger k may lawfully exceed this until it materialises (no per-hex record of the k a grant used exists to make it exact)
                if (h.Pending < 0 || h.Pending > cap) bad.Add("Geo-3: hex " + h.Hex + " pending " + h.Pending + " outside 0.." + cap);
                mat += h.MaterialisedEver; taken += h.CollectedEver;
            }
            foreach (var r in u.RawNodes)
            {
                if (r.Kind == 0) stock += r.Stock; // P2-1: Geo-2 counts the dice books' (primary) nodes only
                else if (r.SuppliedEver != r.Stock + r.TakenEver || (r.Kind == (byte)DepositKind.Finite && r.SuppliedEver != r.Cap))
                    bad.Add("Geo-6: deposit " + r.Id + " supplied " + r.SuppliedEver + " != stock " + r.Stock + " + taken " + r.TakenEver + (r.Kind == (byte)DepositKind.Finite ? " (finite, cap " + r.Cap + ")" : ""));
                if (r.Stock < 0 || r.Stock > r.Cap) bad.Add("Geo-3: raw node " + r.Id + " stock " + r.Stock + " outside 0.." + r.Cap);
            }
            if (mat != stock + taken) bad.Add("Geo-2: materialised " + mat + " != stock " + stock + " + collected " + taken);
            var l = s.Population.Ledger;
            Ware[] raws = { Ware.Log, Ware.Clay, Ware.Stone, Ware.Fish, Ware.Hay, Ware.Sheep };
            foreach (var w in raws)
            {
                if (l.ProducedBy(ProduceReason.Foraged, w) != 0) bad.Add("Geo-4: raw ware " + w + " produced as Foraged");
            }
            if (s.Population.Sources.Count != 0) bad.Add("Unif-2: a legacy resource source exists in a unified world");
            var g = s.Territory.Grid;
            foreach (var f in u.ForagePlaces)
                if (f.Ware == (short)Ware.Seaweed && !UnifiedBoard.IsCoast(g, f.Node)) bad.Add("G1: seaweed place " + f.Id + " is not on a coast node");
            foreach (var r in u.RawNodes)
                if (r.Ware == (short)Ware.Fish && !UnifiedBoard.IsCoast(g, r.Node)) bad.Add("G1: fish node " + r.Id + " is not on a coast node");
        }
    }
}
