// Moved from DotNet/God.Train/Trace/TraceExporter.cs (its Frame body; D28 E5 stage 3): one frame of the replay trace, shared by the
// exporter and the Unity live view. Reads state only.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using God.Sim;
using God.Sim.Unified;
using God.Train.Env;

namespace God.Train.Trace
{
    public static class TraceFrames
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>A coordinate as the trace writes it (one decimal).</summary>
        public static string F(double v) => Math.Round(v, 1).ToString("0.#", Inv);

        /// <summary>Writes one frame <c>{"t":tick,"p":[person rows],"s":[site rows],"b":[building rows]}</c> of persons <paramref name="ids"/>
        /// into <paramref name="fr"/> (cleared first). <paramref name="compact"/> writes dead persons as short rows. Reads state only.</summary>
        public static void Write(StringBuilder fr, GodState s, long tick, IReadOnlyList<int> ids, bool compact, BodyReading body)
        {
            var g = s.Territory.Grid;
            fr.Clear();
            fr.Append("{\"t\":").Append(tick).Append(",\"p\":[");
            for (int i = 0; i < ids.Count; i++)
            {
                if (i > 0) fr.Append(',');
                int id = ids[i];
                var n = s.Population.Find(id); var u = s.Unification.PersonOf(id);
                if (compact && !n.Alive) { fr.Append('[').Append(id).Append(',').Append(((int)n.Faction).ToString(Inv)).Append(',').Append(F(g.X(n.Node))).Append(',').Append(F(g.Z(n.Node))).Append(',').Append(u.Facing).Append(",0]"); continue; }
                BodyReader.Read(s, id, body);
                int held = 0;
                var carry = new StringBuilder("[");
                if (n.Carry != null)
                {
                    bool first = true;
                    foreach (var lot in n.Carry)
                    {
                        if (lot.Id == 0 || lot.Count <= 0) continue;
                        if (!first) carry.Append(','); first = false;
                        carry.Append((int)lot.Ware).Append(',').Append(lot.Count);
                        if (held == 0 || lot.Id == u.Equipped) held = (int)lot.Ware;
                    }
                }
                carry.Append(']');
                var nd = body.Needs;
                fr.Append('[').Append(id).Append(',').Append(((int)n.Faction).ToString(Inv)).Append(',').Append(F(g.X(n.Node))).Append(',').Append(F(g.Z(n.Node))).Append(',')
                  .Append(u.Facing).Append(',').Append(n.Alive ? 1 : 0).Append(',').Append(held).Append(',')
                  .Append((int)u.ActionKind).Append(',').Append((int)u.ActionTarget.Kind).Append(',').Append(u.ActionTarget.Id).Append(',')
                  .Append(nd[(int)NeedChannel.Hunger]).Append(',').Append(nd[(int)NeedChannel.Thirst]).Append(',').Append(nd[(int)NeedChannel.Energy]).Append(',')
                  .Append(nd[(int)NeedChannel.Warmth]).Append(',').Append(nd[(int)NeedChannel.Comfort]).Append(',').Append(nd[(int)NeedChannel.Pain]).Append(',')
                  .Append(body.Health).Append(',').Append(carry).Append(']');
            }
            fr.Append("],\"s\":[");
            bool f1 = true;
            foreach (var x in s.Unification.Sites) { if (!f1) fr.Append(','); f1 = false; fr.Append('[').Append(x.Id).Append(',').Append(x.LabourDone).Append(',').Append(x.LabourNeed).Append(']'); }
            fr.Append("],\"b\":[");
            f1 = true;
            foreach (var b in s.Unification.Buildings)
            {
                if (!f1) fr.Append(','); f1 = false;
                fr.Append('[').Append(b.Id).Append(',').Append(b.Condition);
                foreach (int oc in b.Occupants) fr.Append(',').Append(oc);
                fr.Append(']');
            }
            fr.Append("]}");
        }
    }
}
