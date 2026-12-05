using System.Collections.Generic;

namespace God.Sim.Unified
{
    /// <summary>
    /// D28 WP2 (batch 1): exact indexes over the catalogue tables the planner scans on every decision. Each is a pure function of the
    /// generated catalogue (immutable after its static initialiser) and of this instance's lists, which are filled once in the
    /// constructor. <b>Invalidation key</b> of the instance indexes: the counts of <see cref="Designs"/>, <see cref="ToolRows"/> and
    /// <see cref="Catalogue.Buildings"/> (an index is rebuilt when one changes; nothing else they read is ever written). Every answer equals
    /// the original linear scan (<see cref="DesignLinear"/>, <see cref="ClassOfWareLinear"/> and the loops they replace), which
    /// <see cref="CrossCheck"/> (set by <c>HeuristicPolicy.MemoCrossCheck</c>) and the D28 tests verify.
    /// </summary>
    public sealed partial class CatalogueMeans
    {
        /// <summary>D28 WP2 cross-check: every indexed answer is compared with the linear scan; a difference throws.</summary>
        public bool CrossCheck;

        // ---------------------------------------------------------------- Design
        private const int DesignSlots = CatId.BuildingMax - CatId.BuildingBase + 1;
        private DesignMeans[] _designAt; private int _designAtCount = -1;

        /// <summary>The means of a design (null when the catalogue has none); indexed by catalogue id, the first of the list as before.</summary>
        public DesignMeans Design(ushort design)
        {
            int k = design - CatId.BuildingBase;
            if (k < 0 || k >= DesignSlots) return DesignLinear(design);
            if (_designAtCount != Designs.Count)
            {
                var a = new DesignMeans[DesignSlots];
                for (int i = Designs.Count - 1; i >= 0; i--) { int j = Designs[i].Design - CatId.BuildingBase; if (j >= 0 && j < DesignSlots) a[j] = Designs[i]; } // backwards: the first wins
                _designAt = a; _designAtCount = Designs.Count;
            }
            var r = _designAt[k];
            if (CrossCheck && !ReferenceEquals(r, DesignLinear(design))) throw new MemoMismatchException("CatalogueMeans.Design " + design);
            return r;
        }

        // ---------------------------------------------------------------- ClassOfWare
        private static readonly ReadOnlyArray<int> ClassTable = BuildClassTable();

        private static ReadOnlyArray<int> BuildClassTable()
        {
            var t = new int[Wares.IdLimit];
            for (int w = 0; w < t.Length; w++) t[w] = ClassOfWareLinear((Ware)w);
            return new ReadOnlyArray<int>(t);
        }

        /// <summary>The perceived class of a ware (its catalogue id, else 3000 + ware): a table built once from the catalogue
        /// (D28 WP2; equal to <see cref="ClassOfWareLinear"/> for every ware id, see the D28 tests).</summary>
        public static int ClassOfWare(Ware w)
        {
            int k = (int)w;
            return k >= 0 && k < ClassTable.Count ? ClassTable[k] : ClassOfWareLinear(w);
        }

        // ---------------------------------------------------------------- tool rows
        private ToolRow[][] _toolsOf; private Dictionary<ToolRow, ToolRow[]> _peers; private int _toolsCount = -1;

        private void BuildTools()
        {
            var by = new List<ToolRow>[Wares.IdLimit];
            var peers = new Dictionary<ToolRow, ToolRow[]>();
            foreach (var tr in ToolRows)
            {
                int k = (int)tr.Tool;
                if (k >= 0 && k < by.Length) (by[k] ?? (by[k] = new List<ToolRow>())).Add(tr);
                if (peers.ContainsKey(tr)) continue;
                var l = new List<ToolRow>();
                foreach (var t in ToolRows) if (t.Kind == tr.Kind && t.Cat == tr.Cat && t.Effect == tr.Effect && t.Tool != tr.Tool) l.Add(t);
                peers[tr] = l.ToArray();
            }
            var a = new ToolRow[Wares.IdLimit][];
            for (int k = 0; k < a.Length; k++) a[k] = by[k] != null ? by[k].ToArray() : System.Array.Empty<ToolRow>();
            _toolsOf = a; _peers = peers; _toolsCount = ToolRows.Count;
        }

        /// <summary>The tool rows whose tool is <paramref name="w"/>, in <see cref="ToolRows"/> order (D28 WP2 index).</summary>
        public ToolRow[] ToolRowsOf(Ware w)
        {
            if (_toolsCount != ToolRows.Count) BuildTools();
            int k = (int)w;
            if (k < 0 || k >= _toolsOf.Length)
            {
                var l = new List<ToolRow>(); foreach (var t in ToolRows) if (t.Tool == w) l.Add(t);
                return l.ToArray();
            }
            var r = _toolsOf[k];
            if (CrossCheck)
            {
                int j = 0;
                foreach (var t in ToolRows) if (t.Tool == w && (j >= r.Length || !ReferenceEquals(r[j++], t))) throw new MemoMismatchException("CatalogueMeans.ToolRowsOf " + w);
                if (j != r.Length) throw new MemoMismatchException("CatalogueMeans.ToolRowsOf " + w + " count");
            }
            return r;
        }

        /// <summary>The other tools' rows that shorten the same row as <paramref name="tr"/> (same target kind, catalogue id and
        /// effect, another tool), in <see cref="ToolRows"/> order (D28 WP2 index).</summary>
        public ToolRow[] ToolPeers(ToolRow tr)
        {
            if (_toolsCount != ToolRows.Count) BuildTools();
            if (_peers.TryGetValue(tr, out var p)) return p;
            var l = new List<ToolRow>();
            foreach (var t in ToolRows) if (t.Kind == tr.Kind && t.Cat == tr.Cat && t.Effect == tr.Effect && t.Tool != tr.Tool) l.Add(t);
            return l.ToArray();
        }

        // ---------------------------------------------------------------- recipe users of a ware
        /// <summary>One made ware whose recipes take a given input: its producers (RecipeWork, in producer order) that take the
        /// input, and the units of the input each takes (the sum over its input rows).</summary>
        public sealed class RecipeUser
        {
            public Ware Made;
            public WareMeans[] Producers;
            public int[] Units;
        }

        private RecipeUser[][] _usersOf; private int _usersMade = -1;

        // ---------------------------------------------------------------- fill rows of a vessel
        private Dictionary<int, List<WareMeans>> _fills;
        /// <summary>D30: the Fill rows (water drawn at a point) that need the vessel ware (catalogue order; built once).</summary>
        public List<WareMeans> FillsOf(Ware vessel)
        {
            if (_fills == null)
            {
                var d = new Dictionary<int, List<WareMeans>>();
                var keys = new List<int>(ByWare.Keys); keys.Sort();
                foreach (int key in keys)
                    foreach (var pr in ByWare[key])
                        if (pr.Effect == EffectKind.Fill && pr.Vessel != Ware.None)
                        {
                            if (!d.TryGetValue((int)pr.Vessel, out var l)) d[(int)pr.Vessel] = l = new List<WareMeans>();
                            l.Add(pr);
                        }
                _fills = d;
            }
            return _fills.TryGetValue((int)vessel, out var r) ? r : Empty;
        }

        private List<Ware> _fillWares;
        /// <summary>D30: the wares a Fill row draws (water), in ware order; built once.</summary>
        public List<Ware> FillWares
        {
            get
            {
                if (_fillWares != null) return _fillWares;
                var keys = new List<int>(ByWare.Keys); keys.Sort();
                var l = new List<Ware>();
                foreach (int key in keys) foreach (var pr in ByWare[key]) if (pr.Effect == EffectKind.Fill) { l.Add((Ware)key); break; }
                return _fillWares = l;
            }
        }

        /// <summary>Per input ware: every made ware other than it (in <see cref="Made"/> order) with a recipe that takes it (D28 WP2
        /// index for the expected use of a ware; null for a ware id out of range). Key: the count of <see cref="Made"/> (the producer
        /// lists and recipes are fixed after construction).</summary>
        public RecipeUser[] UsersOf(Ware w)
        {
            if (_usersMade != Made.Count)
            {
                var by = new List<RecipeUser>[Wares.IdLimit];
                var prs = new Dictionary<int, List<WareMeans>>(); var units = new Dictionary<int, List<int>>(); var order = new List<int>();
                foreach (var mw in Made) // Made order, so each input's list is in Made order
                {
                    prs.Clear(); units.Clear(); order.Clear();
                    foreach (var pr in Producers(mw)) // producer order within one made ware
                    {
                        if (pr.Effect != EffectKind.RecipeWork || pr.Recipe == null) continue;
                        foreach (var q0 in pr.Recipe.Inputs)
                        {
                            int k = (int)q0.Ware;
                            if (q0.Ware == mw || k < 0 || k >= by.Length) continue;
                            if (!prs.TryGetValue(k, out var pl)) { prs[k] = pl = new List<WareMeans>(); units[k] = new List<int>(); order.Add(k); }
                            if (pl.Count > 0 && ReferenceEquals(pl[pl.Count - 1], pr)) continue; // an input named twice: counted once below
                            int n = 0; foreach (var q in pr.Recipe.Inputs) if (q.Ware == q0.Ware) n += q.Count;
                            pl.Add(pr); units[k].Add(n);
                        }
                    }
                    foreach (int k in order) (by[k] ?? (by[k] = new List<RecipeUser>())).Add(new RecipeUser { Made = mw, Producers = prs[k].ToArray(), Units = units[k].ToArray() });
                }
                var a = new RecipeUser[Wares.IdLimit][];
                for (int k = 0; k < a.Length; k++) a[k] = by[k] != null ? by[k].ToArray() : System.Array.Empty<RecipeUser>();
                _usersOf = a; _usersMade = Made.Count;
            }
            int wi = (int)w;
            return wi >= 0 && wi < _usersOf.Length ? _usersOf[wi] : null;
        }

        // ---------------------------------------------------------------- material designs
        private int[][] _materialOf; private int _materialCount = -1;

        /// <summary>Per ware: the catalogue buildings asking for it, as pairs (catalogue id, number of its levels whose materials name
        /// the ware), in catalogue order (D28 WP2 index for the planner's material value).</summary>
        public int[] MaterialDesigns(Ware w)
        {
            if (_materialCount != Catalogue.Buildings.Count)
            {
                var by = new List<int>[Wares.IdLimit];
                foreach (var b in Catalogue.Buildings)
                {
                    var levels = new Dictionary<int, int>();
                    var order = new List<int>();
                    foreach (var l in b.Levels)
                    {
                        var seen = new HashSet<int>();
                        foreach (var q in l.Materials)
                        {
                            int k = (int)q.Ware;
                            if (!seen.Add(k)) continue; // one count per level (the original loop breaks at the first match)
                            if (!levels.ContainsKey(k)) { levels[k] = 0; order.Add(k); }
                            levels[k]++;
                        }
                    }
                    foreach (int k in order)
                    {
                        if (k < 0 || k >= by.Length) continue;
                        var l = by[k] ?? (by[k] = new List<int>());
                        l.Add(b.CatId); l.Add(levels[k]);
                    }
                }
                var a = new int[Wares.IdLimit][];
                for (int k = 0; k < a.Length; k++) a[k] = by[k] != null ? by[k].ToArray() : System.Array.Empty<int>();
                _materialOf = a; _materialCount = Catalogue.Buildings.Count;
            }
            int wi = (int)w;
            return wi >= 0 && wi < _materialOf.Length ? _materialOf[wi] : null;
        }
    }
}
