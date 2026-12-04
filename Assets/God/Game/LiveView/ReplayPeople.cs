using System.Collections.Generic;
using God.Recording;
using God.Sim;
using UnityEngine;

namespace God.Game
{
    /// <summary>
    /// D28 E5: the recorded people drawn in the world: one small villager per person (the P4b figure, <see cref="PeopleModels.Worker"/>,
    /// in the faction colour), moving smoothly between recorded positions, turned the way they walk (or face), lying down while
    /// asleep, a bundle on the head while carrying and a small coloured marker over the head for what they are doing. Figures
    /// grow as the camera backs off so a crowd still reads from the whole-island view. Dead people are not drawn. View only.
    /// </summary>
    public sealed class ReplayPeople
    {
        public static Color ActivityColour(ActivityKind k)
        {
            switch (k)
            {
                case ActivityKind.Working: return new Color(1f, 0.58f, 0.15f);
                case ActivityKind.Building: return new Color(1f, 0.88f, 0.20f);
                case ActivityKind.Drinking: return new Color(0.30f, 0.70f, 1f);
                case ActivityKind.Foraging: return new Color(0.42f, 0.90f, 0.30f);
                case ActivityKind.Eating: return new Color(0.92f, 0.74f, 0.45f);
                case ActivityKind.Sleeping: return new Color(0.70f, 0.62f, 1f);
                case ActivityKind.Talking: return new Color(1f, 1f, 1f);
                case ActivityKind.Fighting: return new Color(1f, 0.12f, 0.10f);
                default: return Color.clear;
            }
        }

        private sealed class Figure
        {
            public GameObject Root, Body, Load, Marker;
            public int Tribe = -1;
            public ActivityKind Shown = (ActivityKind)(-1);
            public bool Active, Lying, Carrying;
            public Vector3 Last; public float Yaw; public bool HasLast;
        }

        private readonly Transform _root;
        private readonly TraceRecording _rec;
        private readonly Dictionary<int, Figure> _figs = new Dictionary<int, Figure>();
        private readonly Mesh _marker, _load;
        private readonly HashSet<int> _fighting = new HashSet<int>();
        private GameObject _ring;

        public int Drawn { get; private set; }

        public ReplayPeople(TraceRecording rec, Transform parent)
        {
            _rec = rec;
            _root = new GameObject("Replay people").transform;
            _root.SetParent(parent, false);
            _marker = ModelKit.Cached("replay/marker", mb =>
            {
                mb.Cone(new Vector3(0, 0.28f, 0), 0.26f, 0.32f, 4, Color.white);
                mb.Cone(new Vector3(0, 0.28f, 0), 0.26f, -0.28f, 4, Color.white);
            });
            _load = ModelKit.Cached("replay/load", mb =>
            {
                mb.Box(new Vector3(0, 2.25f, 0), new Vector3(0.55f, 0.36f, 0.5f), new Color(0.66f, 0.48f, 0.26f));
                mb.Box(new Vector3(0, 2.45f, 0), new Vector3(0.6f, 0.06f, 0.56f), new Color(0.50f, 0.36f, 0.20f));
            });
        }

        private static Mesh BodyMesh(int tribe)
        {
            var f = (Faction)Mathf.Clamp(tribe, 0, FactionInfo.Max - 1);
            return ModelKit.Cached("replay/person/" + (int)f, mb =>
            {
                var c = FactionLook.Colour(f);
                PeopleModels.Worker(mb, c, ModelKit.Accent(c) * 0.8f, ToolKind.None);
            });
        }

        private Figure Make(int id, int tribe)
        {
            var fg = new Figure { Tribe = tribe };
            fg.Root = new GameObject("Person " + id);
            fg.Root.transform.SetParent(_root, false);
            fg.Body = ModelKit.Part("Body", fg.Root.transform, BodyMesh(tribe));
            fg.Load = ModelKit.Part("Load", fg.Root.transform, _load);
            fg.Load.SetActive(false);
            fg.Marker = ModelKit.Part("Marker", fg.Root.transform, _marker, MaterialFactory.SharedUnlit(Color.white));
            fg.Marker.transform.localPosition = new Vector3(0, 2.9f, 0);
            fg.Marker.SetActive(false);
            _figs[id] = fg;
            return fg;
        }

        private static float Ground(float x, float z)
        {
            var iv = IslandView.Instance;
            return iv != null ? Mathf.Max(0f, iv.HeightAt(new Vector3(x, 0f, z))) : 0f;
        }

        /// <summary>Strikes landed recently (by either side) mark both people as fighting.</summary>
        private void CollectFighting(long tick, long window)
        {
            _fighting.Clear();
            int n = _rec.EventsUpTo(tick);
            for (int i = n - 1; i >= 0; i--)
            {
                var e = _rec.Events[i];
                if (e.Tick < tick - window) break;
                if (e.Kind == "strike") { _fighting.Add(e.Actor); _fighting.Add((int)e.Num(1)); }
            }
        }

        /// <summary>Places every figure for a playhead. <paramref name="scale"/> grows the figures (zoomed out).</summary>
        public void Update(double pos, float scale, int selected)
        {
            int fi = _rec.FrameAt(pos);
            var frame = _rec.Frames[fi];
            long tick = _rec.TickAt(pos);
            long window = Mathf.Max(60, _rec.Meta.Every * 2);
            CollectFighting(tick, window);
            int drawn = 0;
            var seen = HashSetPool;
            seen.Clear();
            var dirs = _rec.Static.Dirs;
            for (int i = 0; i < frame.People.Length; i++)
            {
                var p = frame.People[i];
                seen.Add(p.Id);
                _figs.TryGetValue(p.Id, out var fg);
                if (!p.Alive)
                {
                    if (fg != null && fg.Active) { fg.Root.SetActive(false); fg.Active = false; }
                    continue;
                }
                if (fg == null) fg = Make(p.Id, p.Tribe);
                if (!fg.Active) { fg.Root.SetActive(true); fg.Active = true; fg.HasLast = false; }
                _rec.TryPosition(fi, i, pos, out float x, out float z);
                var at = new Vector3(x, Ground(x, z), z);
                // facing: the way they move, else the recorded facing
                var mv = fg.HasLast ? at - fg.Last : Vector3.zero; mv.y = 0f;
                if (mv.sqrMagnitude > 0.0004f) fg.Yaw = Mathf.Atan2(mv.x, mv.z) * Mathf.Rad2Deg;
                else if (!fg.HasLast || mv.sqrMagnitude == 0f) { int d = ((p.Face % 6) + 6) % 6; fg.Yaw = Mathf.Atan2(dirs[d, 0], dirs[d, 1]) * Mathf.Rad2Deg; }
                fg.Last = at; fg.HasLast = true;

                var kind = TraceActivity.Kind(p, _fighting.Contains(p.Id));
                bool lying = kind == ActivityKind.Sleeping;
                var tr = fg.Root.transform;
                tr.localScale = Vector3.one * scale;
                if (lying) tr.SetPositionAndRotation(at + Vector3.up * 0.25f * scale, Quaternion.Euler(0f, fg.Yaw, 0f) * Quaternion.Euler(-90f, 0f, 0f));
                else tr.SetPositionAndRotation(at, Quaternion.Euler(0f, fg.Yaw, 0f));

                bool carrying = TraceActivity.CarriedUnits(p) > 0;
                if (carrying != fg.Carrying) { fg.Carrying = carrying; fg.Load.SetActive(carrying && !lying); }
                if (lying != fg.Lying) { fg.Lying = lying; fg.Load.SetActive(fg.Carrying && !lying); }
                if (kind != fg.Shown)
                {
                    fg.Shown = kind;
                    var col = ActivityColour(kind);
                    bool show = col.a > 0f;
                    fg.Marker.SetActive(show);
                    if (show) fg.Marker.GetComponent<MeshRenderer>().sharedMaterial = MaterialFactory.SharedUnlit(col);
                }
                // the marker stays upright over the head, also when lying
                if (fg.Marker.activeSelf) { fg.Marker.transform.rotation = Quaternion.identity; fg.Marker.transform.position = at + Vector3.up * (lying ? 1.2f : 2.9f) * scale; }
                drawn++;
            }
            // people not in this frame at all (born later, scrubbed back): hide
            foreach (var kv in _figs) if (kv.Value.Active && !seen.Contains(kv.Key)) { kv.Value.Root.SetActive(false); kv.Value.Active = false; }
            Drawn = drawn;
            UpdateRing(selected, scale);
        }

        private static readonly HashSet<int> HashSetPool = new HashSet<int>();

        private void UpdateRing(int selected, float scale)
        {
            if (_ring == null)
            {
                var mesh = ModelKit.Cached("replay/selring", mb => TerrainBuilder.Ring(mb, new Vector3(0, 0.15f, 0), 1.1f, 0.25f, 24, Color.white));
                _ring = ModelKit.Part("Selection ring", _root, mesh, MaterialFactory.SharedUnlit(HudStyle.Gold));
            }
            bool on = selected != 0 && _figs.TryGetValue(selected, out var fg) && fg.Active;
            _ring.SetActive(on);
            if (on)
            {
                var p = _figs[selected].Last;
                _ring.transform.SetPositionAndRotation(p, Quaternion.identity);
                _ring.transform.localScale = Vector3.one * scale;
            }
        }

        /// <summary>The drawn position of a person (false when not drawn).</summary>
        public bool TryPosition(int id, out Vector3 world)
        {
            if (_figs.TryGetValue(id, out var fg) && fg.Active) { world = fg.Last; return true; }
            world = default; return false;
        }

        /// <summary>The drawn person nearest a screen point within <paramref name="maxPixels"/>; 0 when none.</summary>
        public int Pick(Camera cam, Vector2 screen, float maxPixels, float scale)
        {
            int best = 0; float bd = maxPixels * maxPixels;
            foreach (var kv in _figs)
            {
                if (!kv.Value.Active) continue;
                var sp = cam.WorldToScreenPoint(kv.Value.Last + Vector3.up * 1.0f * scale);
                if (sp.z <= 0f) continue;
                float dx = sp.x - screen.x, dy = sp.y - screen.y, d = dx * dx + dy * dy;
                if (d < bd) { bd = d; best = kv.Key; }
            }
            return best;
        }
    }
}
