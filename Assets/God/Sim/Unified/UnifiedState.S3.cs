using System.Collections.Generic;

namespace God.Sim.Unified
{
    /// <summary>
    /// S3 (D15.3): the body's part of families. Who holds an infant (it moves with that person), where the body slept last (a building
    /// place, for the conception rule) and whom it spent time within touch reach of (a woman's bounded tally of the day). Physical
    /// records only: no partnership, no title. Hashed only when non-zero, so a world without S3 activity keeps its hash.
    /// </summary>
    public sealed partial class UnifiedNpc
    {
        /// <summary>The person holding this infant (0 none: it lies where it is).</summary>
        public int CarriedBy;
        /// <summary>The building whose place it last slept in, and the tick (0 none).</summary>
        public int NightBuilding;
        public long NightTick;
        /// <summary>The day being tallied, up to 4 men within touch reach that day (ids and ticks), and yesterday's closest (id, ticks).</summary>
        public int CloseDay = -1;
        public int[] CloseId, CloseTicks;
        public int PrevMate, PrevMateTicks;

        partial void AddToS3(ref StateHasher h)
        {
            if (CarriedBy == 0 && NightBuilding == 0 && NightTick == 0 && CloseId == null && PrevMate == 0 && PrevMateTicks == 0) return;
            h.Add(CarriedBy); h.Add(NightBuilding); h.Add(NightTick); h.Add(CloseDay); h.Add(PrevMate); h.Add(PrevMateTicks);
            if (CloseId != null) for (int i = 0; i < CloseId.Length; i++) { h.Add(CloseId[i]); h.Add(CloseTicks[i]); }
        }
    }

    /// <summary>
    /// S3 / D16.8: the heuristic brain's minds are game state (saved, loaded and hashed with the world), sorted by person id. Empty
    /// (and then not hashed) unless a heuristic brain decides.
    /// </summary>
    public sealed partial class UnifiedState
    {
        public List<HeuristicMind> HMinds = new List<HeuristicMind>();

        public HeuristicMind MindOf(int npc)
        {
            int lo = 0, hi = HMinds.Count - 1;
            while (lo <= hi)
            {
                int mid = (lo + hi) >> 1;
                int v = HMinds[mid].Id;
                if (v == npc) return HMinds[mid];
                if (v < npc) lo = mid + 1; else hi = mid - 1;
            }
            return null;
        }

        public void AddMind(HeuristicMind m)
        {
            int at = HMinds.Count;
            while (at > 0 && HMinds[at - 1].Id > m.Id) at--;
            HMinds.Insert(at, m);
        }

        partial void AddToS3(ref StateHasher h)
        {
            if (HMinds.Count == 0) return;
            h.Add(HMinds.Count);
            foreach (var m in HMinds) m.AddTo(ref h);
        }
    }

    /// <summary>
    /// S3 / D16.8: a mind refers to catalogue rows and recipes (fixed data). Saved as their index in the catalogue's fixed order and
    /// restored to the same instance, so a loaded mind plans with the same rows.
    /// </summary>
    public sealed class CatalogueRefConverter : Newtonsoft.Json.JsonConverter
    {
        private static List<InteractionDef> _rows;
        private static List<RecipeDef> _recipes;
        private static Dictionary<object, int> _index;

        private static void Build()
        {
            if (_index != null) return;
            var rows = new List<InteractionDef>(); var recipes = new List<RecipeDef>();
            var index = new Dictionary<object, int>(ReferenceComparer.Instance);
            void Row(InteractionDef r) { if (r != null && !index.ContainsKey(r)) { index[r] = rows.Count; rows.Add(r); } }
            foreach (var o in Catalogue.Objects) foreach (var r in o.Interactions) Row(r);
            foreach (var b in Catalogue.Buildings)
            {
                foreach (var r in b.Interactions) Row(r);
                foreach (var rc in b.Recipes) if (!index.ContainsKey(rc)) { index[rc] = recipes.Count; recipes.Add(rc); }
            }
            foreach (var rc in Catalogue.Recipes) if (!index.ContainsKey(rc)) { index[rc] = recipes.Count; recipes.Add(rc); }
            Row(ConflictRows.EmptyHandStrike);
            _rows = rows; _recipes = recipes; _index = index;
        }

        public override bool CanConvert(System.Type t) => t == typeof(InteractionDef) || t == typeof(RecipeDef);

        public override void WriteJson(Newtonsoft.Json.JsonWriter w, object value, Newtonsoft.Json.JsonSerializer serializer)
        {
            Build();
            if (value == null || !_index.TryGetValue(value, out int i)) { w.WriteValue(-1); return; }
            w.WriteValue(i);
        }

        public override object ReadJson(Newtonsoft.Json.JsonReader r, System.Type t, object existing, Newtonsoft.Json.JsonSerializer serializer)
        {
            Build();
            if (r.TokenType == Newtonsoft.Json.JsonToken.Null) return null;
            int i = System.Convert.ToInt32(r.Value);
            if (i < 0) return null;
            if (t == typeof(RecipeDef)) return i < _recipes.Count ? _recipes[i] : null;
            return i < _rows.Count ? _rows[i] : null;
        }

        /// <summary>The fixed index of a row or recipe (-1 none): what the mind hash uses.</summary>
        public static int IndexOf(object x) { Build(); return x != null && _index.TryGetValue(x, out int i) ? i : -1; }

        private sealed class ReferenceComparer : IEqualityComparer<object>
        {
            public static readonly ReferenceComparer Instance = new ReferenceComparer();
            public new bool Equals(object a, object b) => ReferenceEquals(a, b);
            public int GetHashCode(object o) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o);
        }
    }
}
