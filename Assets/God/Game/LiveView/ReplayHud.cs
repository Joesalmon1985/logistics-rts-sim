using System.Collections.Generic;
using System.Text;
using God.Recording;
using God.Sim;
using UnityEngine;

namespace God.Game
{
    /// <summary>
    /// D28 E5: the replay's controls and panels, drawn with the game's own IMGUI style (<see cref="HudStyle"/>, as the god HUD):
    /// a top bar (recording, open another, back to the game), a bottom bar (play or pause, speed, day and time, the timeline
    /// scrubber), the counters (alive, births and deaths so far, buildings, sites, per tribe), a marker legend, the recent events,
    /// and an inspector for the clicked person or building. View only.
    /// </summary>
    public sealed class ReplayHud : MonoBehaviour
    {
        public LivingIslandReplay Replay;
        public bool ShowFiles;
        /// <summary>True while a text field has the keyboard (the camera keys pause).</summary>
        public bool Typing { get; private set; }

        private readonly List<Rect> _rects = new List<Rect>();
        private float _scale = 1f;
        private string _pathField;
        private Vector2 _fileScroll, _inspScroll;
        private GUIStyle _bar, _small, _bold, _title, _row;
        private static readonly string[] NeedNames = { "hunger", "thirst", "energy", "warmth", "comfort", "pain", "health" };

        public float Scale => Mathf.Clamp(Mathf.Min(Screen.height / 900f, Screen.width / 1500f), 0.6f, 3f);

        /// <summary>True when a screen point (pixels, origin bottom-left) is over a panel.</summary>
        public bool IsOver(Vector2 screen)
        {
            var g = new Vector2(screen.x / _scale, (Screen.height - screen.y) / _scale);
            foreach (var r in _rects) if (r.Contains(g)) return true;
            return false;
        }

        private void Styles(HudStyle st)
        {
            if (_bar != null) return;
            _small = new GUIStyle(st.Small) { wordWrap = true };
            _bold = new GUIStyle(st.Label) { fontStyle = FontStyle.Bold, wordWrap = false };
            _title = new GUIStyle(st.Title) { wordWrap = false };
            _row = new GUIStyle(st.Label) { wordWrap = false, clipping = TextClipping.Clip };
            _bar = new GUIStyle(st.Window);
        }

        private void OnGUI()
        {
            if (Replay == null) return;
            var st = HudStyle.Get();
            Styles(st);
            _scale = Scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(_scale, _scale, 1f));
            float vw = Screen.width / _scale, vh = Screen.height / _scale;
            _rects.Clear();
            Typing = GUIUtility.keyboardControl != 0;
            var rec = Replay.Rec;

            // top bar
            var top = new Rect(6, 6, vw - 12, 44); _rects.Add(top);
            GUILayout.BeginArea(top, _bar);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Living island", _title, GUILayout.Width(120));
            string name = System.IO.Path.GetFileName(Replay.FilePath ?? "");
            var live = Replay.Live;
            if (live != null && rec != null) GUILayout.Label("LIVE: " + live.World + ", seed " + live.Seed + ", brain: the hand-written heuristic (Brain.Kind Heuristic, as god-train), " + rec.Meta.Persons + " persons at the start", _row);
            else if (rec != null) GUILayout.Label(name + "   seed " + rec.Meta.Seed + ", brain " + rec.Meta.Brain + ", " + rec.Meta.Persons + " persons, " + rec.Meta.Days + " days" + (rec.Meta.StartTick > 0 ? " from day " + rec.DayOf(rec.Meta.StartTick) : ""), _row);
            else if (Replay.LoadError == null && Replay.Loading)
            {
                float pr = Replay.LoadProgress;
                GUILayout.Label(live != null ? "Starting the live world " + live.World + " (seed " + live.Seed + ") on the sim thread..." : "Loading " + name + (pr >= 0 ? " ... " + (pr * 100f).ToString("0") + "%" : " ..."), _row);
            }
            else GUILayout.Label("Could not load " + name + ": " + Replay.LoadError, _row);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Recordings...", ShowFiles ? st.BtnSel : st.Btn, GUILayout.Width(110), GUILayout.Height(28))) { ShowFiles = !ShowFiles; _pathField = _pathField ?? Replay.FilePath; }
            if (GUILayout.Button("Back to game", st.Btn, GUILayout.Width(110), GUILayout.Height(28))) LivingIslandLaunch.BackToGame();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();

            if (ShowFiles || (rec == null && !Replay.Loading)) Files(st, vw, vh);
            if (rec == null) return;

            BottomBar(st, rec, vw, vh);
            LeftPanel(st, rec, vh);
            if (Replay.SelectedPerson != 0) PersonPanel(st, rec, vw, vh);
            else if (Replay.SelectedBuilding != 0) BuildingPanel(st, rec, vw, vh);
        }

        // ------------------------------------------------------------------ bars

        private void BottomBar(HudStyle st, TraceRecording rec, float vw, float vh)
        {
            var r = new Rect(6, vh - 62, vw - 12, 56); _rects.Add(r);
            GUILayout.BeginArea(r, _bar);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(Replay.Playing ? "Pause" : "Play", st.BtnSel, GUILayout.Width(70), GUILayout.Height(32))) Replay.TogglePlay();
            if (GUILayout.Button("-", st.Btn, GUILayout.Width(28), GUILayout.Height(32))) Replay.Slower();
            GUILayout.Label(Replay.Speed >= LivingIslandReplay.MaxSpeed ? "max" : Replay.Speed + "x", _bold, GUILayout.Width(44), GUILayout.Height(32));
            if (GUILayout.Button("+", st.Btn, GUILayout.Width(28), GUILayout.Height(32))) Replay.Faster();
            long tick = Replay.Tick;
            double h = rec.HourOf(tick);
            int hh = (int)h, mm = (int)((h - hh) * 60);
            int lastDay = rec.DayOf(System.Math.Max(rec.FirstTick, rec.LastTick - 1)); // the last frame sits on the next day's first tick
            if (Replay.Live != null) GUILayout.Label("Day " + rec.DayOf(tick) + "   " + hh.ToString("00") + ":" + mm.ToString("00") + "   tick " + tick + (Replay.AtEnd || Replay.Playing ? "" : "  (behind: sim at tick " + Replay.Live.SimTick + ")"), _bold, GUILayout.Width(250), GUILayout.Height(32));
            else GUILayout.Label("Day " + rec.DayOf(tick) + " of " + lastDay + "   " + hh.ToString("00") + ":" + mm.ToString("00") + "   tick " + tick, _bold, GUILayout.Width(250), GUILayout.Height(32));
            GUILayout.BeginVertical();
            GUILayout.Space(10);
            float v = GUILayout.HorizontalSlider((float)Replay.Pos, 0f, rec.FrameCount - 1);
            if (Mathf.Abs(v - (float)Replay.Pos) > 1e-4f) Replay.Seek(v);
            GUILayout.EndVertical();
            GUILayout.Label("frame " + (Replay.Frame + 1) + "/" + rec.FrameCount, _small, GUILayout.Width(90), GUILayout.Height(32));
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void LeftPanel(HudStyle st, TraceRecording rec, float vh)
        {
            var r = new Rect(6, 56, 250, vh - 56 - 70); _rects.Add(r);
            GUILayout.BeginArea(r, _bar);
            long tick = Replay.Tick; int fi = Replay.Frame;
            var f = rec.Frames[fi];
            if (Replay.Live != null)
            {
                var lv = Replay.Live;
                GUILayout.Label("Live simulation", _bold);
                Kv("sim day", lv.SimTick / rec.Meta.TicksPerDay + 1 + ", tick " + lv.SimTick);
                Kv("ticks / s", lv.TicksPerSecond.ToString("0") + (Replay.Speed >= LivingIslandReplay.MaxSpeed ? " (max)" : " (target " + (Replay.Speed * LivingIslandReplay.TicksPerSecondAt1x).ToString("0") + ")"));
                Kv("living", lv.LivingNow.ToString());
                GUILayout.Label("The real unified sim (god-train's setup and step) on its own thread; its brain is the hand-written heuristic.", _small);
                foreach (var t in Replay.Toasts) GUILayout.Label(t, _small);
                GUILayout.Space(6);
            }
            GUILayout.Label("Counts", _bold);
            Kv("alive", rec.AliveIn(fi) + " of " + f.People.Length);
            Kv("births so far", rec.BirthsUpTo(tick).ToString());
            Kv("deaths so far", rec.DeathsUpTo(tick).ToString());
            Kv("buildings", Replay.Structures.BuildingsShown.ToString());
            Kv("sites", Replay.Structures.SitesShown.ToString());
            var alive = new int[System.Math.Max(1, rec.Meta.Tribes)];
            foreach (var p in f.People) if (p.Alive && p.Tribe >= 0 && p.Tribe < alive.Length) alive[p.Tribe]++;
            GUILayout.Space(4);
            GUILayout.Label("Alive per tribe", _bold);
            for (int t = 0; t < alive.Length; t++)
            {
                GUILayout.BeginHorizontal();
                Swatch(FactionLook.Colour((Faction)t));
                GUILayout.Label(FactionLook.Name((Faction)t) + ": " + alive[t], _row);
                GUILayout.EndHorizontal();
            }
            GUILayout.Space(4);
            GUILayout.Label("Markers", _bold);
            foreach (var k in new[] { ActivityKind.Working, ActivityKind.Building, ActivityKind.Foraging, ActivityKind.Drinking, ActivityKind.Eating, ActivityKind.Sleeping, ActivityKind.Talking, ActivityKind.Fighting })
            {
                GUILayout.BeginHorizontal();
                Swatch(ReplayPeople.ActivityColour(k));
                GUILayout.Label(k.ToString().ToLowerInvariant() + (k == ActivityKind.Sleeping ? " (lying down)" : ""), _small);
                GUILayout.EndHorizontal();
            }
            GUILayout.Label("a bundle on the head: carrying", _small);
            GUILayout.Space(4);
            GUILayout.Label("Recent events", _bold);
            int n = rec.EventsUpTo(tick), shown = 0;
            for (int i = n - 1; i >= 0 && shown < 7; i--)
            {
                var e = rec.Events[i];
                if (e.Kind == "gesture" || e.Kind == "learned") continue;
                GUILayout.Label("d" + rec.DayOf(e.Tick) + " " + EventText(rec, e), _small);
                shown++;
            }
            GUILayout.FlexibleSpace();
            GUILayout.Label("Click a person or building. Wheel zoom, right-drag pan, middle-drag or Q/E turn, R/F tilt, WASD move, H home, G follow, Space play, +/- speed, , . step.", _small);
            GUILayout.Label("view " + Replay.UpdateMs.ToString("0.0") + " ms, frame " + Replay.FrameMsAvg.ToString("0.0") + " ms", _small);
            GUILayout.EndArea();
        }

        private void Kv(string k, string v)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(k, _row, GUILayout.Width(110));
            GUILayout.Label(v, _bold);
            GUILayout.EndHorizontal();
        }

        private static void Swatch(Color c)
        {
            var r = GUILayoutUtility.GetRect(14, 14, GUILayout.Width(14), GUILayout.Height(16));
            if (Event.current.type == EventType.Repaint) GUI.DrawTexture(new Rect(r.x, r.y + 3, 11, 11), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, 5);
        }

        private void Bar(string label, int v, bool good)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, _row, GUILayout.Width(64));
            var r = GUILayoutUtility.GetRect(140, 14, GUILayout.Width(150), GUILayout.Height(16));
            if (Event.current.type == EventType.Repaint)
            {
                float k = Mathf.Clamp01(v / 1000f);
                var col = good ? HudStyle.Good : (v > 800 ? HudStyle.Bad : v > 500 ? new Color(0.9f, 0.6f, 0.2f) : new Color(0.45f, 0.55f, 0.75f));
                GUI.DrawTexture(new Rect(r.x, r.y + 4, r.width, 8), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(0, 0, 0, 0.15f), 0, 3);
                GUI.DrawTexture(new Rect(r.x, r.y + 4, r.width * k, 8), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, col, 0, 3);
            }
            GUILayout.Label(v.ToString(), _small, GUILayout.Width(40));
            GUILayout.EndHorizontal();
        }

        // ------------------------------------------------------------------ inspector

        private Rect InspectorRect(float vw, float vh) => new Rect(vw - 346, 56, 340, Mathf.Min(vh - 56 - 70, 640));

        private void PersonPanel(HudStyle st, TraceRecording rec, float vw, float vh)
        {
            int id = Replay.SelectedPerson, fi = Replay.Frame;
            var f = rec.Frames[fi];
            int ix = f.IndexOf(id, -1);
            var r = InspectorRect(vw, vh); _rects.Add(r);
            GUILayout.BeginArea(r, _bar);
            _inspScroll = GUILayout.BeginScrollView(_inspScroll);
            if (ix < 0) { GUILayout.Label("Person #" + id + " is not in the recording yet at this time.", _row); Close(st); GUILayout.EndScrollView(); GUILayout.EndArea(); return; }
            var p = f.People[ix];
            GUILayout.BeginHorizontal();
            Swatch(FactionLook.Colour((Faction)Mathf.Clamp(p.Tribe, 0, FactionInfo.Max - 1)));
            GUILayout.Label("Person #" + p.Id + ", " + FactionLook.Name((Faction)Mathf.Clamp(p.Tribe, 0, FactionInfo.Max - 1)) + " tribe", _title);
            GUILayout.EndHorizontal();
            if (rec.Late.TryGetValue(id, out var late))
                GUILayout.Label("born day " + rec.DayOf(late[1]) + " (age " + ((Replay.Tick - late[1]) / (double)rec.Meta.TicksPerDay).ToString("0.0") + " days), mother #" + late[2] + ", generation " + late[3], _small);
            else GUILayout.Label("present at the start of the recording (age and life stage are not recorded)", _small);
            GUILayout.Label(p.Alive ? "doing: " + TraceActivity.Describe(p) + (p.TargetKind > 0 && p.TargetId != 0 ? " (" + TargetText(rec, p) + ")" : "") : "dead" + DeathCause(rec, id), _bold);
            if (p.Alive)
            {
                GUILayout.Label("Needs (0 = satisfied, 1000 = desperate; health 1000 = well)", _small);
                int[] nv = { p.Hunger, p.Thirst, p.Energy, p.Warmth, p.Comfort, p.Pain, p.Health };
                for (int i = 0; i < nv.Length; i++) Bar(NeedNames[i], nv[i], i == 6);
                var sb = new StringBuilder();
                if (p.Carried != null) for (int i = 0; i + 1 < p.Carried.Length; i += 2) { if (sb.Length > 0) sb.Append(", "); sb.Append(p.Carried[i + 1]).Append(' ').Append(rec.WareName(p.Carried[i])); }
                GUILayout.Label("carrying: " + (sb.Length > 0 ? sb.ToString() : "nothing") + (p.Held != 0 ? "; in hand: " + rec.WareName(p.Held) : ""), _row);
            }
            if (rec.Personality.TryGetValue(id, out var ps))
                GUILayout.Label("personality" + (rec.Archetype.TryGetValue(id, out var arch) ? " (" + arch + ")" : "") + ": aggression " + ps[0] + ", risk aversion " + ps[1] + ", reciprocity " + ps[2] + ", forgiveness " + ps[3] + ", trust " + ps[4], _small);
            GUILayout.Space(4);
            GUILayout.Label("Recent actions", _bold);
            string prev = null; int outN = 0;
            for (int k = fi; k >= 0 && outN < 7 && fi - k < 400; k--)
            {
                int j = rec.Frames[k].IndexOf(id, ix);
                if (j < 0) break;
                string d = TraceActivity.Describe(rec.Frames[k].People[j]);
                if (d != prev) { GUILayout.Label("d" + rec.DayOf(rec.Frames[k].Tick) + " " + HourText(rec, rec.Frames[k].Tick) + "  " + d, _small); prev = d; outN++; }
            }
            GUILayout.Space(4);
            GUILayout.Label("Recent events", _bold);
            int n = rec.EventsUpTo(Replay.Tick), shown = 0;
            for (int i = n - 1; i >= 0 && shown < 8; i--)
            {
                var e = rec.Events[i];
                if (e.Actor != id && !(e.Kind == "strike" && e.Num(1) == id) && !(e.Kind == "born" && e.Num(1) == id)) continue;
                GUILayout.Label("d" + rec.DayOf(e.Tick) + " " + HourText(rec, e.Tick) + "  " + EventText(rec, e), _small); shown++;
            }
            if (shown == 0) GUILayout.Label("none so far", _small);
            GUILayout.EndScrollView();
            GUILayout.BeginHorizontal();
            if (p.Alive && GUILayout.Button(Replay.Director.Following && Replay.Director.FollowId == id ? "Following" : "Follow (G)", st.Btn, GUILayout.Height(26))) Replay.FollowSelected();
            Close(st);
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void Close(HudStyle st)
        {
            if (GUILayout.Button("Close", st.Btn, GUILayout.Height(26))) { Replay.SelectedPerson = 0; Replay.SelectedBuilding = 0; Replay.Director.Unfollow(); }
        }

        private void BuildingPanel(HudStyle st, TraceRecording rec, float vw, float vh)
        {
            int sel = Replay.SelectedBuilding;
            bool site = sel < 0;
            var row = site ? rec.SiteRow(-sel) : rec.BuildingRow(sel);
            var r = InspectorRect(vw, vh); r.height = Mathf.Min(r.height, 420); _rects.Add(r);
            GUILayout.BeginArea(r, _bar);
            if (row == null) { GUILayout.Label("unknown", _row); Close(st); GUILayout.EndArea(); return; }
            int fac = row.Faction >= 0 ? row.Faction : (row.Founder > 0 ? Replay.TribeOf(row.Founder) : -1);
            GUILayout.BeginHorizontal();
            if (fac >= 0) Swatch(FactionLook.Colour((Faction)Mathf.Clamp(fac, 0, FactionInfo.Max - 1)));
            GUILayout.Label(rec.DesignName(row.Design) + (site ? " (site)" : ""), _title);
            GUILayout.EndHorizontal();
            Kv("id", (site ? "site " : "building ") + row.Id + ", design " + row.Design);
            Kv("level", row.Level.ToString());
            Kv("faction", fac >= 0 ? FactionLook.Name((Faction)Mathf.Clamp(fac, 0, FactionInfo.Max - 1)) : "none");
            if (row.Founder > 0) { GUILayout.BeginHorizontal(); GUILayout.Label("founder", _row, GUILayout.Width(110)); if (GUILayout.Button("#" + row.Founder, st.Btn, GUILayout.Height(22))) Replay.SelectPerson(row.Founder); GUILayout.EndHorizontal(); }
            Kv("placed", "day " + rec.DayOf(row.Placed) + " " + HourText(rec, row.Placed));
            var f = rec.Frames[Replay.Frame];
            if (site)
            {
                foreach (var s in f.Sites) if (s.Id == row.Id) Kv("labour", s.Done + " of " + s.Need);
            }
            else
            {
                if (row.Done >= 0) Kv("completed", "day " + rec.DayOf(row.Done) + " " + HourText(rec, row.Done));
                foreach (var b in f.Buildings)
                {
                    if (b.Id != row.Id) continue;
                    Kv("condition", (b.Condition / 10f).ToString("0") + "%");
                    GUILayout.BeginHorizontal();
                    GUILayout.Label("inside now", _row, GUILayout.Width(110));
                    if (b.Occupants.Length == 0) GUILayout.Label("nobody", _row);
                    foreach (int o in b.Occupants) if (GUILayout.Button("#" + o, st.Btn, GUILayout.Height(22))) Replay.SelectPerson(o);
                    GUILayout.EndHorizontal();
                }
                var dep = rec.DepositedInto(row.Id, Replay.Tick);
                var sb = new StringBuilder();
                foreach (var kv in dep) if (kv.Value != 0) { if (sb.Length > 0) sb.Append(", "); sb.Append(kv.Value).Append(' ').Append(rec.WareName(kv.Key)); }
                GUILayout.Label("Deposited minus taken so far (the recording has no store contents): " + (sb.Length > 0 ? sb.ToString() : "nothing"), _small);
            }
            GUILayout.FlexibleSpace();
            Close(st);
            GUILayout.EndArea();
        }

        // ------------------------------------------------------------------ files

        private void Files(HudStyle st, float vw, float vh)
        {
            var r = new Rect((vw - 560) * 0.5f, 60, 560, Mathf.Min(520, vh - 140)); _rects.Add(r);
            GUILayout.BeginArea(r, _bar);
            GUILayout.Label("Recordings (god-train trace / research-replay JSON)", _title);
            _fileScroll = GUILayout.BeginScrollView(_fileScroll);
            foreach (var dir in LivingIslandLaunch.Folders(Replay.FilePath))
            {
                GUILayout.Label(dir, _small);
                var files = LivingIslandLaunch.Files(dir);
                if (files.Count == 0) GUILayout.Label("  (no .json files)", _small);
                foreach (var fi in files)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(fi.Name, _row);
                    GUILayout.Label((fi.Length / 1048576.0).ToString("0.0") + " MB", _small, GUILayout.Width(60));
                    if (GUILayout.Button("Play", st.Btn, GUILayout.Width(60), GUILayout.Height(24))) LivingIslandLaunch.Launch(fi.FullName);
                    GUILayout.EndHorizontal();
                }
            }
            GUILayout.EndScrollView();
            GUILayout.Label("Or a path:", _small);
            GUILayout.BeginHorizontal();
            _pathField = GUILayout.TextField(_pathField ?? "", st.Row, GUILayout.Height(26));
            if (GUILayout.Button("Open", st.BtnSel, GUILayout.Width(70), GUILayout.Height(26)) && System.IO.File.Exists(_pathField)) LivingIslandLaunch.Launch(_pathField);
            if (Replay.Rec != null && GUILayout.Button("Close", st.Btn, GUILayout.Width(70), GUILayout.Height(26))) { ShowFiles = false; GUIUtility.keyboardControl = 0; }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        // ------------------------------------------------------------------ text

        private static string HourText(TraceRecording rec, long tick)
        {
            double h = rec.HourOf(tick); int hh = (int)h, mm = (int)((h - hh) * 60);
            return hh.ToString("00") + ":" + mm.ToString("00");
        }

        private static string DeathCause(TraceRecording rec, int id)
        {
            foreach (var e in rec.Events) if (e.Kind == "death" && e.Actor == id) return " (" + (e.Str(4) ?? "?") + ", day " + rec.DayOf(e.Tick) + ")";
            return "";
        }

        private static string TargetText(TraceRecording rec, in TracePerson p)
        {
            string k = p.TargetKind >= 0 && p.TargetKind < TraceActivity.TargetKind.Length ? TraceActivity.TargetKind[p.TargetKind] : "target";
            if (p.TargetKind == 6) { var b = rec.BuildingRow(p.TargetId); if (b != null) return rec.DesignName(b.Design) + " " + p.TargetId; }
            if (p.TargetKind == 7) { var b = rec.SiteRow(p.TargetId); if (b != null) return rec.DesignName(b.Design) + " site " + p.TargetId; }
            if (p.TargetKind == 2) return "person #" + p.TargetId;
            return k + " " + p.TargetId;
        }

        /// <summary>One line for an event (the web viewer's wording, shortened).</summary>
        public static string EventText(TraceRecording rec, TraceEvent e)
        {
            string a = "#" + e.Actor;
            switch (e.Kind)
            {
                case "born": return a + " was born to #" + e.Num(1);
                case "death": return a + " died (" + (e.Str(4) ?? "?") + ")";
                case "place": return a + " placed a " + rec.DesignName((int)e.Num(2)) + " site";
                case "done": return a + " completed a " + rec.DesignName((int)e.Num(2));
                case "upg": return a + " upgraded " + rec.DesignName((int)e.Num(2)) + " to L" + e.Num(3);
                case "deposit": return a + " stored " + e.Num(3) + " " + rec.WareName((int)e.Num(2));
                case "collect": return a + " collected " + e.Num(2) + " " + rec.WareName((int)e.Num(1));
                case "eat": return a + " ate " + rec.WareName((int)e.Num(1));
                case "drink": return a + " drank";
                case "forage": return a + " foraged " + rec.WareName((int)e.Num(1));
                case "made": return a + " made " + rec.WareName((int)e.Num(1)) + (e.Num(2) > 1 ? " x" + e.Num(2) : "");
                case "used": return a + " used " + rec.WareName((int)e.Num(1));
                case "strike": return a + " struck #" + e.Num(1) + (e.Num(3) != 0 ? ", killed" : "");
                case "take": return a + " took " + rec.WareName((int)e.Num(3)) + (e.Num(1) == 1 ? " from building " + e.Num(2) : " from #" + e.Num(2));
                case "handover": return a + " handed " + (e.Str(2) ?? "goods") + " to #" + e.Num(1);
                case "gesture": return a + " " + (e.Str(1) ?? "gestured") + (e.Num(2) != 0 ? " #" + e.Num(2) : "");
                case "hq": return "an HQ was completed (" + TraceActivity.TribeName((int)e.Num(2)) + ")";
                case "hq_site": return "an HQ site was placed (" + TraceActivity.TribeName((int)e.Num(2)) + ")";
                case "city": return "an HQ became a city (" + TraceActivity.TribeName((int)e.Num(2)) + ")";
                case "road": return "a road was completed (" + TraceActivity.TribeName((int)e.Num(2)) + ")";
                case "settlement_founded": return "a new settlement was founded";
                default: return a + " " + e.Kind;
            }
        }
    }
}
