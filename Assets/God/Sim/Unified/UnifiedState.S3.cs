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
        /// <summary>D19.4 (UN5.Paternity 1): a woman's bonds, up to 4 men (ids and bond ticks), built by company and shared sleeping and
        /// decaying apart; the day they last decayed; her last night's encounter partner and its tick (0 none). A body's history, not a title.</summary>
        public int[] BondId, BondTicks;
        public int BondDay = -1;
        public int EncounterMate;
        public long EncounterTick;

        partial void AddToS3(ref StateHasher h)
        {
            if (CarriedBy == 0 && NightBuilding == 0 && NightTick == 0 && CloseId == null && PrevMate == 0 && PrevMateTicks == 0 && BondId == null && EncounterMate == 0) return;
            h.Add(CarriedBy); h.Add(NightBuilding); h.Add(NightTick); h.Add(CloseDay); h.Add(PrevMate); h.Add(PrevMateTicks);
            if (CloseId != null) for (int i = 0; i < CloseId.Length; i++) { h.Add(CloseId[i]); h.Add(CloseTicks[i]); }
            // D19.4: hashed only when present (UN5.Paternity 0 never sets them, so its hashes are unchanged)
            if (BondId != null) { h.Add(BondDay); for (int i = 0; i < BondId.Length; i++) { h.Add(BondId[i]); h.Add(BondTicks[i]); } }
            if (EncounterMate != 0) { h.Add(EncounterMate); h.Add(EncounterTick); }
        }
    }

    /// <summary>
    /// S3 / D16.8: the heuristic brain's minds are game state (saved, loaded and hashed with the world), sorted by person id. Empty
    /// (and then not hashed) unless a heuristic brain decides.
    /// </summary>
    public sealed partial class UnifiedState
    {
        public List<HeuristicMind> HMinds = new List<HeuristicMind>();

        /// <summary>D19.4 / D19.5 counters (observer evidence: not hashed, not saved): encounters set, conceptions by encounter,
        /// nursing points given to infants and charged to carers (thirst, and a mother's hunger).</summary>
        [Newtonsoft.Json.JsonIgnore] public long Encounters, EncounterConceptions, NurseGiven, NurseChargedThirst, NurseChargedHunger, NurseEvents;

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
        /// <summary>The row at fixed index <paramref name="i"/> (objects' rows, then buildings', then the empty-hand strike), or the index of
        /// <paramref name="find"/> when given (-1 none). No cache: the catalogue is small and this runs only to save, load and hash.</summary>
        private static int Rows(object find, int i, out InteractionDef at)
        {
            at = null; int k = 0;
            foreach (var o in Catalogue.Objects) foreach (var r in o.Interactions) { if (ReferenceEquals(r, find)) return k; if (k == i) { at = r; return k; } k++; }
            foreach (var b in Catalogue.Buildings)
                for (int j = 0; j < b.Interactions.Count; j++)
                {
                    if (Late(b, j)) continue;
                    var r = b.Interactions[j];
                    if (ReferenceEquals(r, find)) return k; if (k == i) { at = r; return k; } k++;
                }
            var x = ConflictRows.EmptyHandStrike;
            if (ReferenceEquals(x, find)) return k;
            if (k == i) { at = x; return k; }
            k++;
            // D20: rows added to a building after the index was frozen are numbered after it, so older saves and mind hashes keep theirs
            foreach (var b in Catalogue.Buildings)
                for (int j = 0; j < b.Interactions.Count; j++)
                {
                    if (!Late(b, j)) continue;
                    var r = b.Interactions[j];
                    if (ReferenceEquals(r, find)) return k; if (k == i) { at = r; return k; } k++;
                }
            return -1;
        }

        /// <summary>D20: the communal hall's construction rows (placement, contributions, labour), after its first five rows.</summary>
        private static bool Late(BuildingDef b, int j) => b.CatId == HallCat && j >= HallFrozenRows || b.CatId == RoadCat; // D23: every road row is late
        private const ushort RoadCat = 2063;
        private const ushort HallCat = 2001;
        private const int HallFrozenRows = 5;

        private static int RecipeIndex(object find)
        {
            var t = Catalogue.Recipes;
            for (int i = 0; i < t.Count; i++) if (ReferenceEquals(t[i], find)) return i;
            return -1;
        }

        public override bool CanConvert(System.Type t) => t == typeof(InteractionDef) || t == typeof(RecipeDef);

        public override void WriteJson(Newtonsoft.Json.JsonWriter w, object value, Newtonsoft.Json.JsonSerializer serializer) => w.WriteValue(IndexOf(value));

        public override object ReadJson(Newtonsoft.Json.JsonReader r, System.Type t, object existing, Newtonsoft.Json.JsonSerializer serializer)
        {
            if (r.TokenType == Newtonsoft.Json.JsonToken.Null) return null;
            int i = System.Convert.ToInt32(r.Value);
            if (i < 0) return null;
            if (t == typeof(RecipeDef)) return i < Catalogue.Recipes.Count ? Catalogue.Recipes[i] : null;
            Rows(null, i, out var row);
            return row;
        }

        /// <summary>The fixed index of a row or recipe (-1 none): what the save and the mind hash use.</summary>
        public static int IndexOf(object x)
        {
            if (x == null) return -1;
            if (x is RecipeDef) return RecipeIndex(x);
            return Rows(x, -1, out _);
        }
    }
}
