using System.Collections.Generic;
using God.Recording;
using God.Sim;
using UnityEngine;

namespace God.Game
{
    /// <summary>
    /// D28 E5: the recorded buildings, sites, settlement areas, roads, water points and forage drawn in the world. Buildings use the
    /// existing P4b building models (<see cref="BuildingModels"/>) chosen by the catalogue name of their design (a cottage for designs
    /// with no model of their own), in the faction style and colour; a site is a plank floor with a block that rises with its labour;
    /// an HQ's development area is a ring on the ground (solid and wider once a city). Each shows only while the recording has it at
    /// the playhead. View only.
    /// </summary>
    public sealed class ReplayStructures
    {
        public const float BuildingScale = 0.55f, HallScale = 0.75f;

        private sealed class Item { public GameObject Go; public bool Active; public TraceBuilding Row; public GameObject Block; public float Base = 1f; }

        private readonly TraceRecording _rec;
        private readonly Transform _root;
        private readonly Dictionary<int, Item> _buildings = new Dictionary<int, Item>();
        private readonly Dictionary<int, Item> _sites = new Dictionary<int, Item>();
        private readonly List<(TraceHq hq, GameObject area, GameObject city)> _hqs = new List<(TraceHq, GameObject, GameObject)>();
        private readonly List<(TraceRoad road, GameObject go)> _roads = new List<(TraceRoad, GameObject)>();
        private readonly System.Func<int, int> _tribeOf;
        private int _frame = -1;
        private readonly HashSet<int> _inFrame = new HashSet<int>();
        private readonly Dictionary<int, TraceSiteState> _siteState = new Dictionary<int, TraceSiteState>();

        public int BuildingsShown { get; private set; }
        public int SitesShown { get; private set; }

        public ReplayStructures(TraceRecording rec, Transform parent, System.Func<int, int> tribeOf)
        {
            _rec = rec; _tribeOf = tribeOf;
            _root = new GameObject("Replay structures").transform;
            _root.SetParent(parent, false);
            BuildStatic();
            Sync();
        }

        private readonly HashSet<int> _hqIds = new HashSet<int>(), _roadIds = new HashSet<int>();

        /// <summary>Takes in the recording's static rows not seen yet (the live view adds buildings, sites, HQs and roads as the sim
        /// makes them) and forces the next <see cref="Update"/> to redraw.</summary>
        public void Sync()
        {
            var rec = _rec;
            _frame = -1;
            foreach (var b in rec.Static.Buildings) if (!_buildings.ContainsKey(b.Id)) _buildings[b.Id] = new Item { Row = b };
            foreach (var s in rec.Static.Sites) if (!_sites.ContainsKey(s.Id)) _sites[s.Id] = new Item { Row = s };
            foreach (var h in rec.Static.Hqs)
            {
                if (!_hqIds.Add(h.Id)) continue;
                var col = FactionLook.Colour((Faction)Mathf.Clamp(h.Faction, 0, FactionInfo.Max - 1));
                var area = GroundRing("HQ area " + h.Id, h.X, h.Z, h.Radius, 0.9f, col);
                var city = GroundRing("City area " + h.Id, h.X, h.Z, h.CityRadius > 0 ? h.CityRadius : h.Radius * 1.6f, 2.2f, col);
                area.SetActive(false); city.SetActive(false);
                _hqs.Add((h, area, city));
            }
            foreach (var r in rec.Static.Roads)
            {
                if (!_roadIds.Add(r.Id)) continue;
                var mb = new MeshBuilder();
                var a = new Vector3(r.X1, 0, r.Z1); var b = new Vector3(r.X2, 0, r.Z2);
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 3f));
                for (int k = 0; k < n; k++)
                {
                    var p = Vector3.Lerp(a, b, k / (float)n); var q = Vector3.Lerp(a, b, (k + 1) / (float)n);
                    p.y = Ground(p.x, p.z) + 0.12f; q.y = Ground(q.x, q.z) + 0.12f;
                    mb.Strip(p, q, 2.2f, new Color(0.62f, 0.50f, 0.34f));
                }
                var go = mb.ToObject("Road " + r.Id, _root, ModelKit.Lit);
                go.SetActive(false);
                _roads.Add((r, go));
            }
        }

        private static float Ground(float x, float z)
        {
            var iv = IslandView.Instance;
            return iv != null ? Mathf.Max(0f, iv.HeightAt(new Vector3(x, 0f, z))) : 0f;
        }

        private GameObject GroundRing(string name, float cx, float cz, float r, float w, Color col)
        {
            var mb = new MeshBuilder();
            int seg = Mathf.Clamp(Mathf.CeilToInt(r * 0.6f), 24, 96);
            for (int k = 0; k < seg; k++)
            {
                float a0 = k * Mathf.PI * 2f / seg, a1 = (k + 1) * Mathf.PI * 2f / seg;
                Vector3 P(float a, float rr) { float x = cx + Mathf.Cos(a) * rr, z = cz + Mathf.Sin(a) * rr; return new Vector3(x, Ground(x, z) + 0.3f, z); }
                mb.Quad(P(a0, r - w / 2), P(a0, r + w / 2), P(a1, r + w / 2), P(a1, r - w / 2), col);
            }
            var go = mb.ToObject(name, _root, ModelKit.Unlit);
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        private GameObject _water;
        /// <summary>Distance below which the water points show: there are thousands (every wetland and shore node), so from afar they would draw the hex grid.</summary>
        public const float WaterDetailDistance = 130f;

        /// <summary>Level of detail by camera distance (view only).</summary>
        public void SetDetail(float cameraDistance)
        {
            bool on = cameraDistance < WaterDetailDistance;
            if (_water != null && _water.activeSelf != on) _water.SetActive(on);
            // Buildings grow with distance like people do, so the settlements stay readable at whole-island zoom.
            float k = Mathf.Clamp(cameraDistance / 150f, 1f, 3.5f);
            if (Mathf.Abs(k - _far) < 0.05f * _far) return;
            _far = k;
            foreach (var it in _buildings.Values) if (it.Go != null) it.Go.transform.localScale = Vector3.one * it.Base * _far;
            foreach (var it in _sites.Values) if (it.Go != null) it.Go.transform.localScale = Vector3.one * it.Base * _far;
        }

        /// <summary>The distance scale applied to buildings and sites (1 close up).</summary>
        private float _far = 1f;

        /// <summary>Water points (small pools, shown only close up) and forage places (bushes) never move: one mesh each.</summary>
        private void BuildStatic()
        {
            var mb = new MeshBuilder();
            foreach (var w in _rec.Static.Water)
            {
                var c = new Vector3(w.X, Ground(w.X, w.Z) + 0.06f, w.Z);
                TerrainBuilder.Disc(mb, c, 0.8f, 8, w.Value != 0 ? new Color(0.30f, 0.55f, 0.75f) : new Color(0.42f, 0.52f, 0.58f));
            }
            if (mb.VertexCount > 0) { _water = mb.ToObject("Water points", _root, ModelKit.Lit); _water.SetActive(false); }
            mb = new MeshBuilder();
            foreach (var f in _rec.Static.Forage)
            {
                var c = new Vector3(f.X, Ground(f.X, f.Z), f.Z);
                mb.Cone(c, 0.9f, 1.1f, 6, new Color(0.30f, 0.55f, 0.20f));
                mb.Box(c + new Vector3(0.2f, 0.75f, 0.1f), new Vector3(0.22f, 0.22f, 0.22f), new Color(0.80f, 0.15f, 0.22f));
            }
            if (mb.VertexCount > 0) mb.ToObject("Forage places", _root, ModelKit.Lit);
        }

        /// <summary>The P4b model kind for a catalogue design name (null: the default cottage).</summary>
        public static string KindOf(string name)
        {
            string n = (name ?? "").ToLowerInvariant();
            if (n.Contains("citadel")) return BuildingModels.CitadelKind;
            if (n.Contains("communal hall") || n == "settlement" || n.Contains("warehouse")) return TerritoryTuning.HqKind;
            if (n.Contains("woodcutter")) return BuildingKinds.Woodcutter;
            if (n.Contains("clay")) return BuildingKinds.ClayPit;
            if (n.Contains("stonecutter") || n.Contains("granite") || n.Contains("stone workshop")) return BuildingKinds.Quarry;
            if (n.Contains("mine")) return BuildingKinds.Mine;
            if (n.Contains("farm") || n.Contains("seed plot") || n.Contains("hay")) return BuildingKinds.Farm;
            if (n.Contains("carpenter") || n.Contains("wood hardener") || n.Contains("reed yard")) return BuildingKinds.Sawmill;
            if (n.Contains("kiln") || n.Contains("hearth")) return BuildingKinds.Kiln;
            if (n.Contains("smelting") || n.Contains("primitive forge")) return BuildingKinds.Smelter;
            if (n.Contains("barracks") || n.Contains("training") || n.Contains("arena") || n.Contains("fortress") || n.Contains("tower") || n.Contains("sentry")) return BuildingKinds.Barracks;
            if (n.Contains("bakery")) return BuildingKinds.Bakery;
            if (n.Contains("pottery")) return BuildingKinds.Pottery;
            if (n.Contains("tannery")) return BuildingKinds.Tannery;
            if (n.Contains("weaving")) return BuildingKinds.Weaver;
            if (n.Contains("metal workshop") || n.Contains("smithy") || n.Contains("ax workshop") || n.Contains("war mill")) return BuildingKinds.Forge;
            return null;
        }

        private int FactionOf(TraceBuilding row)
        {
            int f = row.Faction;
            if (f < 0 && row.Founder > 0) f = _tribeOf(row.Founder);
            return f;
        }

        private static float YawOf(int id) => ((id * 2654435761u) % 6u) * 60f + 30f;

        private GameObject MakeBuilding(TraceBuilding row)
        {
            int f = FactionOf(row);
            var fac = (Faction)Mathf.Clamp(f < 0 ? 0 : f, 0, FactionInfo.Max - 1);
            string kind = KindOf(_rec.DesignName(row.Design));
            var go = new GameObject("Building " + row.Id + " " + _rec.DesignName(row.Design));
            go.transform.SetParent(_root, false);
            var body = ModelKit.Part("Model", go.transform, BuildingModels.MeshOf(kind, fac));
            body.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            float s = kind == TerritoryTuning.HqKind || kind == BuildingModels.CitadelKind ? HallScale : BuildingScale;
            go.transform.SetPositionAndRotation(new Vector3(row.X, Ground(row.X, row.Z), row.Z), Quaternion.Euler(0f, YawOf(row.Id), 0f));
            _buildings[row.Id].Base = s;
            go.transform.localScale = Vector3.one * s * _far;
            if (f >= 0)
            {
                var flag = ModelKit.Part("Flag", go.transform, ModelKit.Cached("replay/flag", mb =>
                {
                    mb.Cylinder(Vector3.zero, 0.08f, 0.06f, 6f, 5, ModelKit.Wood);
                    mb.Box(new Vector3(0.8f, 5.3f, 0f), new Vector3(1.5f, 0.9f, 0.06f), Color.white);
                }), MaterialFactory.SharedUnlit(FactionLook.Colour(fac)));
                flag.transform.localPosition = new Vector3(-3.5f, 0f, -3.5f);
            }
            return go;
        }

        private GameObject MakeSite(TraceBuilding row, out GameObject block)
        {
            int f = FactionOf(row);
            var col = f >= 0 ? FactionLook.Colour((Faction)Mathf.Clamp(f, 0, FactionInfo.Max - 1)) : Color.gray;
            var go = new GameObject("Site " + row.Id + " " + _rec.DesignName(row.Design));
            go.transform.SetParent(_root, false);
            ModelKit.Part("Floor", go.transform, ModelKit.Cached("replay/sitefloor", mb =>
            {
                mb.Box(new Vector3(0, 0.1f, 0), new Vector3(4.4f, 0.2f, 4.4f), ModelKit.Plank);
                foreach (float x in new[] { -2f, 2f }) foreach (float z in new[] { -2f, 2f })
                    mb.Box(new Vector3(x, 1.6f, z), new Vector3(0.16f, 3.2f, 0.16f), ModelKit.Wood);
            }));
            block = ModelKit.Part("Progress", go.transform, ModelKit.Cached("replay/siteblock", mb => mb.Box(new Vector3(0, 0.5f, 0), new Vector3(3.4f, 1f, 3.4f), Color.white)),
                MaterialFactory.SharedUnlit(Color.Lerp(col, Color.white, 0.35f)));
            go.transform.SetPositionAndRotation(new Vector3(row.X, Ground(row.X, row.Z), row.Z), Quaternion.Euler(0f, YawOf(row.Id), 0f));
            _sites[row.Id].Base = BuildingScale * 1.2f;
            go.transform.localScale = Vector3.one * BuildingScale * 1.2f * _far;
            return go;
        }

        public void Update(double pos)
        {
            int fi = _rec.FrameAt(pos);
            long tick = _rec.TickAt(pos);
            var frame = _rec.Frames[fi];
            if (fi != _frame)
            {
                _frame = fi;
                _inFrame.Clear();
                foreach (var b in frame.Buildings) _inFrame.Add(b.Id);
                int shown = 0;
                foreach (var kv in _buildings)
                {
                    var it = kv.Value;
                    bool on = _inFrame.Contains(kv.Key);
                    if (on && it.Go == null) it.Go = MakeBuilding(it.Row);
                    if (it.Go != null && on != it.Active) it.Go.SetActive(on);
                    it.Active = on;
                    if (on) shown++;
                }
                BuildingsShown = shown;
                _siteState.Clear();
                foreach (var s in frame.Sites) _siteState[s.Id] = s;
                int sites = 0;
                foreach (var kv in _sites)
                {
                    var it = kv.Value;
                    bool on = _siteState.TryGetValue(kv.Key, out var st);
                    if (on && it.Go == null) it.Go = MakeSite(it.Row, out it.Block);
                    if (it.Go != null && on != it.Active) it.Go.SetActive(on);
                    it.Active = on;
                    if (on)
                    {
                        sites++;
                        float pr = st.Need > 0 ? Mathf.Clamp01(st.Done / (float)st.Need) : 0f;
                        it.Block.transform.localScale = new Vector3(1f, 0.05f + 3.2f * pr, 1f);
                    }
                }
                SitesShown = sites;
            }
            foreach (var (hq, area, city) in _hqs)
            {
                bool done = hq.DoneTick >= 0 && hq.DoneTick <= tick;
                bool isCity = done && hq.CityTick >= 0 && hq.CityTick <= tick;
                if (area.activeSelf != (done && !isCity)) area.SetActive(done && !isCity);
                if (city.activeSelf != isCity) city.SetActive(isCity);
            }
            foreach (var (road, go) in _roads)
            {
                bool on = road.Tick <= tick;
                if (go.activeSelf != on) go.SetActive(on);
            }
        }

        /// <summary>The shown building or site nearest a screen point within <paramref name="maxPixels"/>; id (sites negative), 0 when none.</summary>
        public int Pick(Camera cam, Vector2 screen, float maxPixels)
        {
            int best = 0; float bd = maxPixels * maxPixels;
            void Try(Dictionary<int, Item> d, int sign)
            {
                foreach (var kv in d)
                {
                    if (!kv.Value.Active) continue;
                    var r = kv.Value.Row;
                    var sp = cam.WorldToScreenPoint(new Vector3(r.X, Ground(r.X, r.Z) + 2f, r.Z));
                    if (sp.z <= 0f) continue;
                    float dx = sp.x - screen.x, dy = sp.y - screen.y, dd = dx * dx + dy * dy;
                    if (dd < bd) { bd = dd; best = kv.Key * sign; }
                }
            }
            Try(_buildings, 1); Try(_sites, -1);
            return best;
        }
    }
}
