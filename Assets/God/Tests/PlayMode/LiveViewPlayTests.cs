using System.Collections;
using System.IO;
using God.Recording;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace God.Game.Tests
{
    /// <summary>
    /// D28 E5: the "Watch the living island" replay in the Main scene: the shipped sample loads, people and buildings are drawn, the
    /// playhead moves, selection works, and leaving goes back to the normal game. <see cref="Screenshots"/> (explicit) writes the
    /// report pictures and a frame-time line; it reads LocalData/liveview_shots.txt (line 1 the output folder, further lines large
    /// recordings to show), so no machine path is committed.
    /// </summary>
    public class LiveViewPlayTests
    {
        private const string Scene = "Assets/God/Scenes/Main.unity";

        private static IEnumerator LoadReplay(string path)
        {
            LivingIslandLaunch.PendingPath = path;
            yield return SceneManager.LoadSceneAsync(Scene, new LoadSceneParameters(LoadSceneMode.Single));
            for (int i = 0; i < 3; i++) yield return null;
        }

        [TearDown]
        public void TearDown() { LivingIslandLaunch.PendingPath = null; }

        [UnityTest]
        public IEnumerator SampleReplayDrawsPeopleAndBuildings()
        {
            yield return LoadReplay(LivingIslandLaunch.DefaultSample);
            var r = LivingIslandReplay.Instance;
            Assert.IsNotNull(r, "the replay took the scene over");
            Assert.IsNull(GodBootstrap.Instance, "no game was dealt");
            Assert.IsNull(r.LoadError);
            Assert.Greater(r.Rec.FrameCount, 2);
            Assert.Greater(r.People.Drawn, 100);
            Assert.Greater(r.Structures.BuildingsShown, 50);
            Assert.IsNotNull(r.Island);
            r.Playing = false;
            r.Seek(r.Rec.FrameCount - 1);
            yield return null;
            Assert.AreEqual(r.Rec.LastTick, r.Tick);
            Assert.AreEqual(r.Rec.AliveIn(r.Rec.FrameCount - 1), r.People.Drawn);
            r.Seek(0.5);
            r.Playing = true; r.SpeedIndex = LivingIslandReplay.Speeds.Length - 1;
            double before = r.Pos;
            for (int i = 0; i < 5; i++) yield return null;
            Assert.Greater(r.Pos, before, "playing moves the playhead");
            // click a drawn person through the camera
            int id = r.Rec.Frames[r.Frame].People[0].Id;
            Assert.IsTrue(r.People.TryPosition(id, out var at));
            var sp = r.Cam.WorldToScreenPoint(at + Vector3.up * r.FigureScale);
            r.Playing = false;
            r.Click(new Vector2(sp.x, sp.y));
            Assert.AreNotEqual(0, r.SelectedPerson);
            yield return null;
        }

        [UnityTest]
        public IEnumerator BadPathShowsAnErrorNotAGame()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return LoadReplay(Path.Combine(Application.temporaryCachePath, "no_such_recording.json"));
            var r = LivingIslandReplay.Instance;
            Assert.IsNotNull(r);
            Assert.IsNull(r.Rec);
            Assert.IsNotNull(r.LoadError);
            LogAssert.ignoreFailingMessages = false;
        }

        [UnityTest]
        public IEnumerator BackToGameDealsTheNormalGame()
        {
            yield return LoadReplay(LivingIslandLaunch.DefaultSample);
            Assert.IsNotNull(LivingIslandReplay.Instance);
            LivingIslandLaunch.BackToGame();
            for (int i = 0; i < 4; i++) yield return null;
            Assert.IsNotNull(GodBootstrap.Instance);
            Assert.IsNotNull(GodBootstrap.Instance.Sim);
            Assert.IsNull(LivingIslandReplay.Instance);
        }

        // ------------------------------------------------------------------ report pictures

        private static string _dir;

        private static IEnumerator Shot(string name)
        {
            for (int i = 0; i < 6; i++) yield return null;
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(_dir, name), tex.EncodeToPNG());
            Debug.Log("LIVEVIEW screenshot " + Path.Combine(_dir, name) + " " + tex.width + "x" + tex.height);
            Object.Destroy(tex);
        }

        private static void Midday(LivingIslandReplay r, int day)
        {
            var rec = r.Rec;
            long t = (long)(day - 1) * rec.Meta.TicksPerDay + rec.Meta.TicksPerDay / 2;
            t = System.Math.Max(rec.FirstTick, System.Math.Min(rec.LastTick, t));
            r.Playing = false;
            r.Seek(rec.PosOfTick(t));
        }

        /// <summary>The living person with the most living neighbours within 20 m (the busiest place).</summary>
        private static Vector3 Busiest(LivingIslandReplay r)
        {
            var f = r.Rec.Frames[r.Frame];
            Vector3 best = Vector3.zero; int bn = -1;
            foreach (var a in f.People)
            {
                if (!a.Alive) continue;
                int n = 0;
                foreach (var p in f.People) if (p.Alive && (p.X - a.X) * (p.X - a.X) + (p.Z - a.Z) * (p.Z - a.Z) < 400f) n++;
                if (n > bn) { bn = n; best = new Vector3(a.X, 0, a.Z); }
            }
            return best;
        }

        private static IEnumerator Measure(LivingIslandReplay r, string label, StringWriter log)
        {
            r.Playing = true; r.SpeedIndex = 4; // 16x
            float t0 = Time.realtimeSinceStartup; int frames = 0; float worst = 0f; double upd = 0;
            while (Time.realtimeSinceStartup - t0 < 4f)
            {
                yield return null;
                frames++; worst = Mathf.Max(worst, Time.unscaledDeltaTime); upd += r.UpdateMs;
            }
            float avg = (Time.realtimeSinceStartup - t0) / frames * 1000f;
            string line = "LIVEVIEW FRAMETIME " + label + ": " + frames + " frames in 4 s, avg " + avg.ToString("0.0") + " ms (" + (1000f / avg).ToString("0") + " fps), worst " + (worst * 1000f).ToString("0.0")
                + " ms, view update avg " + (upd / frames).ToString("0.00") + " ms, people drawn " + r.People.Drawn + ", buildings " + r.Structures.BuildingsShown + ", screen " + Screen.width + "x" + Screen.height + " (editor play mode)";
            Debug.Log(line); log.WriteLine(line);
            r.Playing = false;
        }

        [UnityTest, Explicit("writes report pictures; run by name")]
        public IEnumerator Screenshots()
        {
            string cfg = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "LocalData", "liveview_shots.txt"));
            var lines = File.Exists(cfg) ? File.ReadAllLines(cfg) : new string[0];
            _dir = lines.Length > 0 && lines[0].Trim().Length > 0 ? lines[0].Trim() : Path.GetFullPath(Path.Combine(Application.dataPath, "..", "LocalData", "d28_unity"));
            Directory.CreateDirectory(_dir);
            var log = new StringWriter();

            // the shipped sample: overview, close view, inspector on a person and on a building
            yield return LoadReplay(LivingIslandLaunch.DefaultSample);
            var r = LivingIslandReplay.Instance;
            Midday(r, 1);
            r.Director.Home(true);
            yield return Shot("liveview_sample_overview.png");
            var c = Busiest(r);
            r.Director.SetOrbit(25f, 38f);
            r.Director.FocusOn(c, 45f, true);
            yield return Shot("liveview_sample_close.png");
            int pick = 0; float bd = float.MaxValue;
            foreach (var p in r.Rec.Frames[r.Frame].People)
            {
                if (!p.Alive) continue;
                float d = (p.X - c.x) * (p.X - c.x) + (p.Z - c.z) * (p.Z - c.z);
                if (d < bd && p.Carried != null) { bd = d; pick = p.Id; }
            }
            if (pick == 0) pick = r.Rec.Frames[r.Frame].People[0].Id;
            r.SelectPerson(pick);
            yield return Shot("liveview_sample_inspect_person.png");
            int bid = 0; bd = float.MaxValue;
            foreach (var b in r.Rec.Frames[r.Frame].Buildings)
            {
                var row = r.Rec.BuildingRow(b.Id); if (row == null) continue;
                float d = (row.X - c.x) * (row.X - c.x) + (row.Z - c.z) * (row.Z - c.z);
                if (d < bd) { bd = d; bid = b.Id; }
            }
            r.SelectedPerson = 0; r.SelectedBuilding = bid;
            yield return Shot("liveview_sample_inspect_building.png");
            r.SelectedBuilding = 0;
            Midday(r, 1); r.Seek(r.Rec.PosOfTick(r.Rec.Meta.TicksPerDay / 8)); // night: people asleep
            r.Director.FocusOn(c, 70f, true);
            yield return Shot("liveview_sample_night.png");
            r.Director.Home(true);
            yield return Measure(r, Path.GetFileName(r.FilePath), log);
            r.Hud.ShowFiles = true;
            yield return Shot("liveview_sample_recordings_list.png");
            r.Hud.ShowFiles = false;

            // large recordings
            for (int k = 1; k < lines.Length; k++)
            {
                string path = lines[k].Trim();
                if (path.Length == 0 || !File.Exists(path)) continue;
                string stem = Path.GetFileNameWithoutExtension(path);
                yield return LoadReplay(path);
                r = LivingIslandReplay.Instance;
                if (r == null || r.Rec == null) { log.WriteLine("could not load " + path); continue; }
                log.WriteLine("loaded " + path + " in " + r.LoadSeconds.ToString("0.00") + " s: " + r.Rec.FrameCount + " frames, " + r.Rec.Meta.Persons + " persons");
                int lastDay = r.Rec.DayOf(r.Rec.LastTick);
                Midday(r, System.Math.Max(1, lastDay - 1));
                r.Director.Home(true);
                yield return Shot("liveview_" + stem + "_overview.png");
                c = Busiest(r);
                r.Director.SetOrbit(-30f, 42f);
                r.Director.FocusOn(c, 60f, true);
                yield return Shot("liveview_" + stem + "_close.png");
                pick = 0; bd = float.MaxValue;
                foreach (var p in r.Rec.Frames[r.Frame].People)
                {
                    if (!p.Alive) continue;
                    float d = (p.X - c.x) * (p.X - c.x) + (p.Z - c.z) * (p.Z - c.z);
                    if (d < bd) { bd = d; pick = p.Id; }
                }
                r.SelectPerson(pick);
                yield return Shot("liveview_" + stem + "_inspect.png");
                r.SelectedPerson = 0;
                r.Director.Home(true);
                yield return Measure(r, stem, log);
            }
            File.WriteAllText(Path.Combine(_dir, "liveview_frametimes.txt"), log.ToString());
        }
    }
}
