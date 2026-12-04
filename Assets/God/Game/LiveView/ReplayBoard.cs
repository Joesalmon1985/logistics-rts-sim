using God.Recording;
using God.Sim;
using UnityEngine;
using Terrain = God.Sim.Terrain;

namespace God.Game
{
    /// <summary>
    /// D28 E5: the view-only <see cref="Board"/> a recording's island is dressed from. The trace stores every hex centre and kind
    /// (sea included); the organic island look (<see cref="IslandView"/>) wants only the land hexes, so this finds the board topology
    /// whose hexes are exactly the recording's land hexes (the unified 61-hex disc keeps the 30-hex six-player island as land) and
    /// copies the terrain across by position. The production numbers are not recorded; a fixed pattern stands in (they only set the
    /// dressing density). Nothing here touches a sim.
    /// </summary>
    public static class ReplayBoard
    {
        public static Terrain TerrainOfKind(int kind)
        {
            switch (kind)
            {
                case 1: return Terrain.Forest;
                case 2: return Terrain.Mountain;
                case 3: return Terrain.Hills;   // wetland (clay)
                case 4: return Terrain.Pasture;
                case 5: return Terrain.Fields;
                case 6: return Terrain.Desert;
                default: return Terrain.Meadow; // sea
            }
        }

        private static readonly int[] Numbers = { 6, 5, 9, 4, 10, 8, 3, 11, 5, 9, 6, 8, 4, 10 };

        /// <summary>The land board of a recording; null when no topology matches (then the caller falls back to the whole disc).</summary>
        public static Board FromRecording(TraceRecording rec)
        {
            var hx = rec.Static.Hexes;
            int land = 0;
            foreach (var h in hx) if (!h.Sea) land++;
            if (land == 0) return null;
            foreach (var shape in new[] { BoardShape.SixPlayer, BoardShape.Hexagon })
                for (int r = 1; r <= 8; r++)
                {
                    BoardTopology topo;
                    try { topo = BoardTopology.Get(r, shape); } catch (System.Exception) { continue; }
                    if (topo == null || topo.HexCount != land) continue;
                    var b = new Board { Radius = r, Shape = shape, HexTerrain = new Terrain[topo.HexCount], HexNumber = new int[topo.HexCount] };
                    bool ok = true;
                    for (int h = 0; h < topo.HexCount && ok; h++)
                    {
                        int match = Nearest(hx, (float)topo.HexX(h), (float)topo.HexZ(h), out float d2);
                        if (match < 0 || d2 > 1f || hx[match].Sea) { ok = false; break; }
                        b.HexTerrain[h] = TerrainOfKind(hx[match].Kind);
                        b.HexNumber[h] = b.HexTerrain[h] == Terrain.Desert ? 0 : Numbers[h % Numbers.Length];
                    }
                    if (ok) return b;
                }
            return null;
        }

        /// <summary>Fallback: every hex of the smallest hexagon covering the recording, typed by the nearest recorded hex.</summary>
        public static Board Covering(TraceRecording rec)
        {
            var hx = rec.Static.Hexes;
            for (int r = 1; r <= 10; r++)
            {
                var topo = BoardTopology.Get(r, BoardShape.Hexagon);
                if (topo.HexCount < hx.Length) continue;
                var b = new Board { Radius = r, Shape = BoardShape.Hexagon, HexTerrain = new Terrain[topo.HexCount], HexNumber = new int[topo.HexCount] };
                for (int h = 0; h < topo.HexCount; h++)
                {
                    int m = Nearest(hx, (float)topo.HexX(h), (float)topo.HexZ(h), out _);
                    b.HexTerrain[h] = m < 0 ? Terrain.Pasture : TerrainOfKind(hx[m].Sea ? 4 : hx[m].Kind);
                    b.HexNumber[h] = 6;
                }
                return b;
            }
            return null;
        }

        private static int Nearest(TraceHex[] hx, float x, float z, out float d2)
        {
            int best = -1; d2 = float.MaxValue;
            for (int i = 0; i < hx.Length; i++)
            {
                float dx = hx[i].X - x, dz = hx[i].Z - z, d = dx * dx + dz * dz;
                if (d < d2) { d2 = d; best = i; }
            }
            return best;
        }

        /// <summary>Centre and radius (m) of the land, for the camera's home view.</summary>
        public static void Bounds(TraceRecording rec, out Vector3 centre, out float radius)
        {
            float x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f, e = rec.Static.HexEdge;
            foreach (var h in rec.Static.Hexes)
            {
                if (h.Sea) continue;
                x0 = Mathf.Min(x0, h.X - e); x1 = Mathf.Max(x1, h.X + e); z0 = Mathf.Min(z0, h.Z - e); z1 = Mathf.Max(z1, h.Z + e);
            }
            if (x0 > x1) { centre = Vector3.zero; radius = 300f; return; }
            centre = new Vector3((x0 + x1) * 0.5f, 0f, (z0 + z1) * 0.5f);
            radius = Mathf.Max(x1 - x0, z1 - z0) * 0.5f;
        }
    }
}
