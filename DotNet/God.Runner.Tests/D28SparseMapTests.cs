using System;
using God.Sim;
using God.Sim.Unified;
using Newtonsoft.Json;
using NUnit.Framework;

namespace God.Runner.Tests
{
    /// <summary>
    /// D28 WP2 batch 2 (W3-2): the sparse mind maps are exact. The run-folding hash equals the plain FNV loop. A
    /// <see cref="NodeMap{T}"/> reads and writes like the dense array. The saved JSON is the dense array's JSON, and old (dense)
    /// JSON loads into an equal map.
    /// </summary>
    public class D28SparseMapTests
    {
        [Test]
        public void D28_AddRepeat_EqualsLoop()
        {
            var r = new Random(7);
            foreach (long v in new long[] { 0, -1, 1, 5, -2, long.MaxValue })
                foreach (long n in new long[] { 0, 1, 2, 3, 7, 8, 63, 64, 65, 1000, 47961, 99225 })
                    for (int t = 0; t < 4; t++)
                    {
                        var a = new StateHasher(); var b = new StateHasher();
                        int pre = r.Next(3);
                        for (int i = 0; i < pre; i++) { long x = r.Next() * 7919L - 3; a.Add(x); b.Add(x); }
                        for (long i = 0; i < n; i++) a.Add(v);
                        b.AddRepeat(v, n);
                        Assert.AreEqual(a.Value, b.Value, "v " + v + " n " + n + " pre " + pre);
                        a.Add(42); b.Add(42);
                        Assert.AreEqual(a.Value, b.Value, "after, v " + v + " n " + n);
                    }
        }

        [Test]
        public void D28_NodeMap_ActsLikeArray_AndHashesNodeByNode()
        {
            var r = new Random(11);
            foreach (int count in new[] { 0, 1, 63, 64, 65, 1000, 4097 })
            {
                var m = new HeuristicMind { Id = 3, P = new HeuristicPersonality() };
                m.NewMaps(count);
                var t = new sbyte[count]; for (int i = 0; i < count; i++) t[i] = -1;
                var p = new byte[count]; var v = new long[count];
                for (int k = 0; k < count * 2; k++)
                {
                    int n = r.Next(Math.Max(1, count)); if (count == 0) break;
                    switch (r.Next(4))
                    {
                        case 0: t[n] = (sbyte)(r.Next(9) - 1); m.Terrain[n] = t[n]; break;
                        case 1: p[n] = (byte)r.Next(3); m.Passable[n] = p[n]; break;
                        case 2: v[n] = r.Next(3) == 0 ? 0 : r.Next(1, 100000); m.Visited[n] = v[n]; break;
                        default: Assert.AreEqual(t[n], m.Terrain[n]); Assert.AreEqual(p[n], m.Passable[n]); Assert.AreEqual(v[n], m.Visited[n]); break;
                    }
                }
                for (int i = 0; i < count; i++) { Assert.AreEqual(t[i], m.Terrain[i]); Assert.AreEqual(p[i], m.Passable[i]); Assert.AreEqual(v[i], m.Visited[i]); }
                Assert.Throws<IndexOutOfRangeException>(() => { var _ = m.Terrain[count]; });
                Assert.Throws<IndexOutOfRangeException>(() => { var _ = m.Passable[-1]; });
                Assert.Throws<IndexOutOfRangeException>(() => m.Visited[count] = 1);
                // the hash: the dense definition
                var dense = new StateHasher(); dense.Add(1);
                foreach (var x in t) dense.Add(x); foreach (var x in p) dense.Add(x); foreach (var x in v) dense.Add(x);
                var fast = new StateHasher(); fast.Add(1); m.AddMaps(ref fast);
                var slow = new StateHasher(); slow.Add(1); m.AddMapsNodeByNode(ref slow);
                Assert.AreEqual(dense.Value, slow.Value, "node by node, count " + count);
                Assert.AreEqual(dense.Value, fast.Value, "folded, count " + count);
                // the save: the dense JSON, and dense JSON loads back equal
                var conv = new NodeMapConverter();
                Assert.AreEqual(JsonConvert.SerializeObject(t, SaveFile.Settings), JsonConvert.SerializeObject(m.Terrain, conv));
                Assert.AreEqual(JsonConvert.SerializeObject(p, SaveFile.Settings), JsonConvert.SerializeObject(m.Passable, conv));
                Assert.AreEqual(JsonConvert.SerializeObject(v, SaveFile.Settings), JsonConvert.SerializeObject(m.Visited, conv));
                var json = JsonConvert.SerializeObject(m, SaveFile.Settings);
                StringAssert.Contains("\"Terrain\":" + JsonConvert.SerializeObject(t, SaveFile.Settings), json);
                StringAssert.Contains("\"Passable\":" + JsonConvert.SerializeObject(p, SaveFile.Settings), json);
                StringAssert.Contains("\"Visited\":" + JsonConvert.SerializeObject(v, SaveFile.Settings), json);
                var back = JsonConvert.DeserializeObject<HeuristicMind>(json, SaveFile.Settings);
                var h1 = new StateHasher(); m.AddTo(ref h1); var h2 = new StateHasher(); back.AddTo(ref h2);
                Assert.AreEqual(h1.Value, h2.Value, "round trip, count " + count);
                Assert.AreEqual(json, JsonConvert.SerializeObject(back, SaveFile.Settings));
            }
        }

        [Test]
        public void D28_NodeMap_NullMapsStayNull()
        {
            var m = new HeuristicMind { Id = 4, P = new HeuristicPersonality() };
            var json = JsonConvert.SerializeObject(m, SaveFile.Settings);
            StringAssert.Contains("\"Terrain\":null", json);
            var back = JsonConvert.DeserializeObject<HeuristicMind>(json, SaveFile.Settings);
            Assert.IsNull(back.Terrain); Assert.IsNull(back.Passable); Assert.IsNull(back.Visited);
        }
    }
}
