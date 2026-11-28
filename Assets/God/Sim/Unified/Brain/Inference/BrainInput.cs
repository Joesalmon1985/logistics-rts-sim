namespace God.Sim.Unified
{
    /// <summary>
    /// The network's input map (slice 1): how an <c>Obs v1</c> value becomes a network input, per vector index. Obs v1 keeps several
    /// fields as small raw integers (relative sectors 0-6, lattice distances, last-result and control codes, the small classes
    /// person 1 / fresh water 2 / salt water 3, the entity state bit field), while the network reads every input on the permille
    /// scale (<c>value / 1000</c>): such fields were below the network's resolution (a sector of 3 is an input of 0.003). Map 1
    /// rescales them to permille without changing the observation (UN2's percept, its schema and hash, and every reader of the
    /// raw vector stay as they are). Map 0 is the raw vector (artifacts written before the map existed name no map and run raw).
    /// <para>Map 1: a relative sector becomes a signed turn (0 ahead 0; 1, 2, 3 right +333, +667, +1000; 5, 4 left -333, -667;
    /// 6 same node 0); a distance x100; a small class (1-99) x300; the entity bits become kind x100 plus 1000 when in reach;
    /// control x80, last result x60, age band x300, terrain x100, carried count x100, gesture codes x60. Integer, deterministic,
    /// the same table for the game's <see cref="BrainNet"/> and the trainer's networks.</para>
    /// </summary>
    public static class BrainInput
    {
        public const int MapRaw = 0, MapV1 = 1, MapV2 = 2, MapV3 = 3, Current = MapV3;
        /// <summary>Map 2's derived inputs after the 284 observation values (a network of map 2 has In = 284 + Derived).</summary>
        public const int Derived = 14;
        /// <summary>
        /// Map 3 (slice 2): map 2 plus 14 construction and collection inputs. Twelve of them <b>replace</b> observation values that
        /// carry nothing in the unified world of slices 1-2 (the four claim counts, the four recipe-knowledge words, the four divine
        /// inputs: no claims, recipes or divinity exist there yet) and two are appended, so a map-3 network has In = 284 + 14 + 2 =
        /// 300 and stays within the 20,000-MAC decision budget. Every value is a pure function of the observation and the static catalogue.
        /// </summary>
        public const int DerivedV3 = Derived + 2;

        /// <summary>The network input width a map implies (raw and map 1: the observation; map 2: + 14; map 3: + 16).</summary>
        public static int InputsOf(int map) => map == MapV3 ? ObsSchema.Length + DerivedV3 : map == MapV2 ? ObsSchema.Length + Derived : ObsSchema.Length;

        private const byte Raw = 0, Turn = 1, Dist = 2, Small = 3, Bits = 4, X100 = 5, X300 = 6, X80 = 7, X60 = 8;
        private static readonly ReadOnlyArray<byte> Kind = new ReadOnlyArray<byte>(Build());

        private static byte[] Build()
        {
            var k = new byte[ObsSchema.Length];
            k[ObsSchema.OffsetOf("control")] = X80;
            k[ObsSchema.OffsetOf("last_result")] = X60;
            k[ObsSchema.OffsetOf("age_band")] = X300;
            int carry = ObsSchema.OffsetOf("carry");
            for (int i = 0; i < ObsSchema.CarrySlots; i++) k[carry + i * ObsSchema.CarryFields + 1] = X100;
            int cells = ObsSchema.OffsetOf("cells");
            for (int i = 0; i < ObsSchema.Cells; i++) { int o = cells + i * ObsSchema.CellFields; k[o + 1] = X100; k[o + 2] = Small; }
            int ent = ObsSchema.OffsetOf("entities");
            for (int i = 0; i < ObsSchema.Entities; i++) { int o = ent + i * ObsSchema.EntityFields; k[o] = Small; k[o + 1] = Turn; k[o + 2] = Dist; k[o + 3] = Bits; }
            int ges = ObsSchema.OffsetOf("gestures");
            for (int i = 0; i < ObsSchema.Gestures; i++) { int o = ges + i * ObsSchema.GestureFields; k[o] = X60; k[o + 1] = X60; k[o + 2] = Small; }
            int pl = ObsSchema.OffsetOf("places");
            for (int i = 0; i < ObsSchema.Places; i++) { int o = pl + i * ObsSchema.PlaceFields; k[o] = Small; k[o + 1] = Turn; k[o + 2] = Dist; }
            return k;
        }

        /// <summary>The network input of value <paramref name="v"/> at vector index <paramref name="i"/> under <paramref name="map"/>, clamped to +-<paramref name="clamp"/>.</summary>
        public static int Apply(int map, int i, int v, int clamp)
        {
            if (map >= MapV1 && i < Kind.Count)
            {
                switch (Kind[i])
                {
                    case Turn: v = v == 1 ? 333 : v == 2 ? 667 : v == 3 ? 1000 : v == 4 ? -667 : v == 5 ? -333 : 0; break;
                    case Dist: v = v * 100; break;
                    case Small: if (v > 0 && v < 100) v *= 300; break;
                    case Bits: v = ((v & 512) != 0 ? 1000 : 0) + (v & 15) * 100; break;
                    case X100: v *= 100; break;
                    case X300: v *= 300; break;
                    case X80: v *= 80; break;
                    case X60: v *= 60; break;
                }
            }
            return v < -clamp ? -clamp : v > clamp ? clamp : v;
        }

        /// <summary>
        /// The <paramref name="n"/> network inputs of one observation into <paramref name="x"/>: the mapped observation values, then
        /// (map 2) the derived inputs: for fresh water, then for an edible forage place, the nearest one the body perceives (else
        /// the nearest it remembers): present, ahead, to the right, to the left (1000 or 0), distance x100, in reach (1000 or 0),
        /// and the perceived entity slot (slot + 1) x60 (0 when only remembered). A pure function of the observation and the
        /// catalogue (which classes are food); no world query, no allocation.
        /// </summary>
        public static void Fill(int map, short[] obs, int[] x, int n, int clamp)
        {
            int m = n < obs.Length ? n : obs.Length;
            for (int i = 0; i < m; i++) x[i] = Apply(map, i, obs[i], clamp);
            for (int i = m; i < n; i++) x[i] = 0;
            if (map == MapV3 && n >= obs.Length + DerivedV3)
            {
                Nearest(obs, true, x, obs.Length);
                Nearest(obs, false, x, obs.Length + 7);
                Construction(obs, x, obs.Length + Derived);
                return;
            }
            if (map != MapV2 || n < obs.Length + Derived) return;
            Nearest(obs, true, x, obs.Length);
            Nearest(obs, false, x, obs.Length + 7);
        }

        private static readonly int OClaims = ObsSchema.OffsetOf("claims"), ORecipes = ObsSchema.OffsetOf("know_recipes"), ODivine = ObsSchema.OffsetOf("divine"),
            ODesigns = ObsSchema.OffsetOf("know_designs"), OCells = ObsSchema.OffsetOf("cells"), OCarry = ObsSchema.OffsetOf("carry");

        /// <summary>The 14 map-3 input positions: claims 0-3, recipes 0-3, divine 0-3, then the two appended inputs.</summary>
        public static int V3Slot(int k, int appendedAt) => k < 4 ? OClaims + k : k < 8 ? ORecipes + k - 4 : k < 12 ? ODivine + k - 8 : appendedAt + k - 12;

        private static int TurnOf(int sector) => sector == 1 ? 333 : sector == 2 ? 667 : sector == 3 ? 1000 : sector == 4 ? -667 : sector == 5 ? -333 : 0;

        /// <summary>
        /// Map 3's construction and collection inputs, from the observation alone: the nearest perceived level-1 collection
        /// building (present, signed turn, distance x100, in reach), the nearest perceived construction site (present, signed turn,
        /// in reach), the nearest perceived raw-material node (present, signed turn, distance x100, in reach), whether a carried lot
        /// is a raw ware, the known design whose placement rule the facing cell's terrain satisfies (option + 1, x150; 0 none; see
        /// <see cref="PlaceableAhead"/>), and whether the nearest raw node's ware is collected by the nearest perceived building's design.
        /// </summary>
        private static void Construction(short[] obs, int[] x, int appendedAt)
        {
            int bE = -1, sE = -1, rE = -1;
            for (int e = 0; e < ObsSchema.Entities; e++)
            {
                int o = OEnt + e * ObsSchema.EntityFields, cls = obs[o];
                if (cls == 0) break;
                int kind = obs[o + 3] & 15;
                if (kind == 3 && bE < 0 && IsCollectionShelter(cls)) bE = e;
                else if (kind == 4 && sE < 0) sE = e;
                else if (kind == 5 && rE < 0) rE = e;
            }
            for (int k = 0; k < 14; k++) x[V3Slot(k, appendedAt)] = 0;
            int touch = God.Sim.Population.Reach.Touch;
            if (bE >= 0) { int o = OEnt + bE * ObsSchema.EntityFields; Put(x, 0, appendedAt, 1000); Put(x, 1, appendedAt, TurnOf(obs[o + 1])); Put(x, 2, appendedAt, (obs[o + 2] >= 10 ? 1000 : obs[o + 2] * 100)); Put(x, 3, appendedAt, obs[o + 2] <= touch ? 1000 : 0); }
            if (sE >= 0) { int o = OEnt + sE * ObsSchema.EntityFields; Put(x, 4, appendedAt, 1000); Put(x, 5, appendedAt, TurnOf(obs[o + 1])); Put(x, 6, appendedAt, obs[o + 2] <= touch ? 1000 : 0); }
            if (rE >= 0) { int o = OEnt + rE * ObsSchema.EntityFields; Put(x, 7, appendedAt, 1000); Put(x, 8, appendedAt, TurnOf(obs[o + 1])); Put(x, 9, appendedAt, (obs[o + 2] >= 10 ? 1000 : obs[o + 2] * 100)); Put(x, 10, appendedAt, obs[o + 2] <= touch ? 1000 : 0); }
            for (int k = 0; k < ObsSchema.CarrySlots; k++) if (IsRawClass(obs[OCarry + k * ObsSchema.CarryFields])) { Put(x, 11, appendedAt, 1000); break; }
            int opt = PlaceableAhead(obs, out _);
            if (opt >= 0) Put(x, 12, appendedAt, (opt + 1) * 150);
            if (bE >= 0 && rE >= 0 && CollectorOf(obs[OEnt + rE * ObsSchema.EntityFields]) == obs[OEnt + bE * ObsSchema.EntityFields]) Put(x, 13, appendedAt, 1000);
        }

        private static void Put(int[] x, int k, int appendedAt, int v) => x[V3Slot(k, appendedAt)] = v;

        /// <summary>A class that is a level-1 collection shelter design (catalogue: level 1 has a collected ware).</summary>
        public static bool IsCollectionShelter(int cls)
        {
            if (cls <= 0 || cls > ushort.MaxValue || !CatId.IsBuilding((ushort)cls)) return false;
            var d = Catalogue.Building((ushort)cls);
            return d != null && d.Levels.Count > 0 && d.Levels[0].CollectWare != Ware.None;
        }

        /// <summary>The collection design (the CollectRaw row's C) of a raw object's class, 0 when it is not one.</summary>
        public static int CollectorOf(int cls)
        {
            if (cls <= 0 || cls > ushort.MaxValue || !CatId.IsObject((ushort)cls)) return 0;
            var o = Catalogue.Object((ushort)cls);
            if (o == null) return 0;
            for (int i = 0; i < o.Interactions.Count; i++)
            {
                var r = o.Interactions[i];
                if (r.TargetKind == TargetKind.RawNode && r.Effects.Count > 0 && (r.Effects[0].Kind == EffectKind.CollectRaw || r.Effects[0].Kind == EffectKind.Herd)) return r.Effects[0].C;
            }
            return 0;
        }

        public static bool IsRawClass(int cls) => CollectorOf(cls) != 0;

        /// <summary>
        /// The design option (the i-th known design by row, the Act v1 design head) whose placement rule the facing cell satisfies
        /// as far as the body perceives it: the cell ahead is passable and holds no water or forage, its terrain is the design's
        /// terrain (coast rules are not perceivable in Obs v1 and are skipped), no perceived building or site lies within 2 and no
        /// perceived raw node lies on the cell ahead; a design whose raw ware is perceived within 2 is preferred. -1 when none;
        /// <paramref name="design"/> is its catalogue id. A percept-only estimate: the motor's placement rule decides.
        /// </summary>
        public static int PlaceableAhead(short[] obs, out ushort design)
        {
            design = 0;
            int c0 = OCells;
            if (obs[c0] == 0 || obs[c0 + 2] != 0 || obs[c0 + 3] != 0) return -1;
            int terrain = obs[c0 + 1] - 1;
            if (terrain < 0) return -1;
            int nearRaw = 0;
            for (int e = 0; e < ObsSchema.Entities; e++)
            {
                int o = OEnt + e * ObsSchema.EntityFields, cls = obs[o];
                if (cls == 0) break;
                int kind = obs[o + 3] & 15;
                if ((kind == 3 || kind == 4) && obs[o + 2] <= 2) return -1;
                if (kind == 5 && obs[o + 2] == 1 && obs[o + 1] == 0) return -1;
                if (kind == 5 && obs[o + 2] <= 2 && nearRaw == 0) nearRaw = CollectorOf(cls);
            }
            int option = 0, best = -1;
            for (int row = 0; row < BrainState.DesignBits && option < 32; row++)
            {
                int k = row >> 4;
                if (k >= 5) break;
                if (((ushort)obs[ODesigns + k] & (1 << (row & 15))) == 0) continue;
                ushort id = CatId.Building(row);
                var d = Catalogue.Building(id);
                if (d != null && d.Placement == PlacementRule.Terrain && d.PlacementArg == terrain && (best < 0 || id == nearRaw)) { best = option; design = id; }
                option++;
            }
            return best;
        }

        private static readonly int OEnt = ObsSchema.OffsetOf("entities"), OPl = ObsSchema.OffsetOf("places");

        private static void Nearest(short[] obs, bool water, int[] x, int at)
        {
            int best = -1, bestD = int.MaxValue, sector = 0; bool remembered = false;
            for (int e = 0; e < ObsSchema.Entities; e++)
            {
                int o = OEnt + e * ObsSchema.EntityFields, cls = obs[o];
                if (cls == 0) break;
                bool hit = water ? cls == Percept.ClassFreshWater : (obs[o + 3] & 15) == 6 && Edible(cls); // kind code 6 = ForagePlace
                if (hit && obs[o + 2] < bestD) { best = e; bestD = obs[o + 2]; sector = obs[o + 1]; }
            }
            if (best < 0)
                for (int k = 0; k < ObsSchema.Places; k++)
                {
                    int o = OPl + k * ObsSchema.PlaceFields, cls = obs[o];
                    if (cls == 0) continue;
                    bool hit = water ? cls == Percept.ClassFreshWater : Edible(cls);
                    if (hit && obs[o + 2] < bestD) { bestD = obs[o + 2]; sector = obs[o + 1]; remembered = true; best = 99; }
                }
            if (best < 0) return;
            x[at] = 1000;
            x[at + 1] = sector == 0 ? 1000 : 0;
            x[at + 2] = sector >= 1 && sector <= 3 ? 1000 : 0;
            x[at + 3] = sector == 4 || sector == 5 ? 1000 : 0;
            int d = bestD * 100; x[at + 4] = d > 1000 ? 1000 : d;
            x[at + 5] = bestD <= God.Sim.Population.Reach.Touch ? 1000 : 0;
            x[at + 6] = remembered ? 0 : (best + 1) * 60;
        }

        /// <summary>A class that is an edible forage food (a catalogue object foraged from a place, with nutrition).</summary>
        private static bool Edible(int cls)
        {
            if (cls <= 0 || cls > ushort.MaxValue) return false;
            var o = Catalogue.Object((ushort)cls);
            if (o == null || o.Nutrition <= 0) return false;
            for (int i = 0; i < o.Interactions.Count; i++) if (o.Interactions[i].TargetKind == TargetKind.ForagePlace) return true;
            return false;
        }
    }
}
