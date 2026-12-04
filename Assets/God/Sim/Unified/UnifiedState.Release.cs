using System.Collections.Generic;
using Newtonsoft.Json;

namespace God.Sim.Unified
{
    /// <summary>D28 W3-5: what a released heuristic mind leaves behind: the person's personality (read by the research statistics of a
    /// window's newborns who died in it). Sorted by person id in <see cref="UnifiedState.MindTombs"/>.</summary>
    public sealed class MindTomb
    {
        public int Id;
        public HeuristicPersonality P;

        public void AddTo(ref StateHasher h)
        {
            h.Add(Id);
            h.Add(P.Aggression); h.Add(P.RiskAversion); h.Add(P.Reciprocity); h.Add(P.Forgiveness); h.Add(P.Sociability); h.Add(P.Curiosity); h.Add(P.Nurturing); h.Add(P.Patience); h.Add(P.Trust);
            if (P.Preference != null) foreach (int v in P.Preference) h.Add(v);
        }
    }

    /// <summary>
    /// D28 WP2 batch 3 (W3-5, opt-in): the unified side of releasing a dead person (<c>PopulationModule.ReleaseDead</c>), and the
    /// live hash's omission of the long dead. Nothing here runs or is written unless release is on: <see cref="MindTombs"/> stays
    /// null (not written, not hashed) and <see cref="HashOmit"/> is set only inside <c>GodSim.LiveHash</c>.
    /// </summary>
    public sealed partial class UnifiedState
    {
        /// <summary>The personalities of released minds, sorted by id; null until the first release (then saved and hashed).</summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)] public List<MindTomb> MindTombs;

        /// <summary>The ids the live hash leaves out (sorted; null = none): a property, so never saved or hashed.</summary>
        public int[] HashOmit { get; set; }

        private bool Omitted(int id) => HashOmit != null && System.Array.BinarySearch(HashOmit, id) >= 0;

        /// <summary>The personality of a person's mind, or of its released mind; false when it never had one.</summary>
        public bool PersonalityOf(int npc, out HeuristicPersonality p)
        {
            var m = MindOf(npc);
            if (m != null) { p = m.P; return true; }
            if (MindTombs != null)
            {
                int lo = 0, hi = MindTombs.Count - 1;
                while (lo <= hi)
                {
                    int mid = (lo + hi) >> 1; int v = MindTombs[mid].Id;
                    if (v == npc) { p = MindTombs[mid].P; return true; }
                    if (v < npc) lo = mid + 1; else hi = mid - 1;
                }
            }
            p = default;
            return false;
        }

        /// <summary>Releases person <paramref name="npc"/>'s unified working state: its heuristic mind (the personality goes to
        /// <see cref="MindTombs"/>), its brain overlay and its UnifiedNpc's brain state. The UnifiedNpc row itself stays.</summary>
        public static void ReleaseOf(UnifiedState u, int npc)
        {
            if (u == null) return;
            int i = IndexOf(u.HMinds, npc);
            if (i >= 0)
            {
                var m = u.HMinds[i];
                u.HMinds.RemoveAt(i);
                if (u.MindTombs == null) u.MindTombs = new List<MindTomb>();
                int at = u.MindTombs.Count;
                while (at > 0 && u.MindTombs[at - 1].Id > npc) at--;
                u.MindTombs.Insert(at, new MindTomb { Id = npc, P = m.P });
            }
            int lo = 0, hi = u.Overlays.Count - 1;
            while (lo <= hi)
            {
                int mid = (lo + hi) >> 1; int v = u.Overlays[mid].Npc;
                if (v == npc) { u.Overlays.RemoveAt(mid); break; }
                if (v < npc) lo = mid + 1; else hi = mid - 1;
            }
            var person = u.PersonOf(npc);
            if (person != null) person.Brain = null;
        }

        private static int IndexOf(List<HeuristicMind> l, int id)
        {
            int lo = 0, hi = l.Count - 1;
            while (lo <= hi)
            {
                int mid = (lo + hi) >> 1; int v = l[mid].Id;
                if (v == id) return mid;
                if (v < id) lo = mid + 1; else hi = mid - 1;
            }
            return -1;
        }

        /// <summary>The People part of <see cref="AddTo"/>: every row, or under the live hash the rows not omitted (and their count).</summary>
        private void AddPeople(ref StateHasher h)
        {
            if (HashOmit == null) { h.Add(People.Count); foreach (var p in People) p.AddTo(ref h); return; }
            int c = 0; foreach (var p in People) if (!Omitted(p.Npc)) c++;
            h.Add(c); foreach (var p in People) if (!Omitted(p.Npc)) p.AddTo(ref h);
        }

        private void AddMinds(ref StateHasher h)
        {
            if (HashOmit == null)
            {
                if (HMinds.Count > 0) { h.Add(HMinds.Count); foreach (var m in HMinds) m.AddTo(ref h); }
                if (MindTombs != null) { h.Add(0x544F4D42); h.Add(MindTombs.Count); foreach (var t in MindTombs) t.AddTo(ref h); }
                return;
            }
            // the live hash: the minds of people not omitted (the tombs belong to released people, all omitted)
            int c = 0; foreach (var m in HMinds) if (!Omitted(m.Id)) c++;
            if (c == 0) return;
            h.Add(c); foreach (var m in HMinds) if (!Omitted(m.Id)) m.AddTo(ref h);
        }

        private void AddOverlays(ref StateHasher h)
        {
            if (HashOmit == null) { h.Add(Overlays.Count); foreach (var o in Overlays) o.AddTo(ref h); return; }
            int c = 0; foreach (var o in Overlays) if (!Omitted(o.Npc)) c++;
            h.Add(c); foreach (var o in Overlays) if (!Omitted(o.Npc)) o.AddTo(ref h);
        }
    }
}
