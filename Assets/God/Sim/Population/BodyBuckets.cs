using System.Collections.Generic;

namespace God.Sim.Population
{
    /// <summary>
    /// D28 WP2 batch 3: the living persons bucketed by node, for "who is within sight, nearest first" (social contacts). A cache
    /// (never saved or hashed) held by <see cref="PopulationState"/>. It is rebuilt whenever anything it reflects may have changed:
    /// a new tick, any body move (every write of an Npc's node bumps <see cref="PopulationState.BodyMoves"/>), any birth or new
    /// record (the count of <see cref="PopulationState.Npcs"/>) and any rebuild of the living roster. Deaths need no rebuild: a query
    /// skips anyone no longer a living person. Within a node the ids are ascending (built from the roster, which is in id order).
    /// </summary>
    public sealed class BodyBuckets
    {
        private int[] _stamp = new int[0], _begin = new int[0], _end = new int[0];
        private int[] _occupied = new int[64], _ids = new int[64], _tmpNode = new int[64], _tmpId = new int[64], _ring = new int[64];
        private int _cur, _entries;
        private long _tick = long.MinValue;
        private int _moves = -1, _count = -1;
        private List<Npc> _of;

        /// <summary>Rebuilds when the tick, a body's node, the records or the roster changed since the last build.</summary>
        private void Ensure(GodState s)
        {
            var p = s.Population;
            var living = p.Living;
            if (_tick == s.Tick && _moves == p.BodyMoves && _count == p.Npcs.Count && ReferenceEquals(_of, living)) return;
            _tick = s.Tick; _moves = p.BodyMoves; _count = p.Npcs.Count; _of = living;
            int nodes = s.Territory.Grid.Count;
            if (_stamp.Length < nodes) { _stamp = new int[nodes]; _begin = new int[nodes]; _end = new int[nodes]; }
            if (++_cur == 0) { System.Array.Clear(_stamp, 0, _stamp.Length); _cur = 1; }
            _entries = 0;
            int occ = 0;
            foreach (var n in living)
            {
                if (!Bodies.IsLivingPerson(n) || n.Node < 0 || n.Node >= nodes) continue;
                if (_entries == _tmpId.Length) { System.Array.Resize(ref _tmpId, _entries * 2); System.Array.Resize(ref _tmpNode, _entries * 2); }
                _tmpId[_entries] = n.Id; _tmpNode[_entries] = n.Node; _entries++;
                if (_stamp[n.Node] != _cur) { _stamp[n.Node] = _cur; _end[n.Node] = 0; if (occ == _occupied.Length) System.Array.Resize(ref _occupied, occ * 2); _occupied[occ++] = n.Node; }
                _end[n.Node]++;
            }
            int at = 0;
            for (int k = 0; k < occ; k++) { int nd = _occupied[k]; _begin[nd] = at; at += _end[nd]; _end[nd] = _begin[nd]; }
            if (_ids.Length < _entries) _ids = new int[_tmpId.Length];
            for (int e = 0; e < _entries; e++) _ids[_end[_tmpNode[e]]++] = _tmpId[e]; // stable: ascending id within a node
        }

        /// <summary>
        /// The first <paramref name="max"/> living persons other than <paramref name="selfId"/> within <paramref name="radius"/> of
        /// <paramref name="node"/>, ordered by distance then id, written to <paramref name="near"/> as (distance, id) pairs; returns how
        /// many. The same list as scanning every living person by grid distance and keeping the first <paramref name="max"/> by
        /// (distance, id), as hex ring <c>d</c> holds exactly the nodes at grid distance <c>d</c>.
        /// </summary>
        public int Near(GodState s, int node, int radius, int selfId, int max, int[] near)
        {
            Ensure(s);
            var g = s.Territory.Grid;
            if (!g.IsValid(node) || max <= 0) return 0;
            int n = 0;
            int ci = g.I(node), cj = g.J(node);
            for (int d = 0; d <= radius && n < max; d++)
            {
                int r = 0;
                if (d == 0) r = Collect(s, node, selfId, r);
                else
                {
                    int i = ci + NodeGrid.DI[4] * d, j = cj + NodeGrid.DJ[4] * d;
                    for (int side = 0; side < 6; side++)
                        for (int q = 0; q < d; q++)
                        {
                            int id = g.Id(i, j);
                            if (id >= 0) r = Collect(s, id, selfId, r);
                            i += NodeGrid.DI[side]; j += NodeGrid.DJ[side];
                        }
                }
                for (int a = 1; a < r; a++) { int x = _ring[a], b = a - 1; while (b >= 0 && _ring[b] > x) { _ring[b + 1] = _ring[b]; b--; } _ring[b + 1] = x; }
                for (int a = 0; a < r && n < max; a++) { near[2 * n] = d; near[2 * n + 1] = _ring[a]; n++; }
            }
            return n;
        }

        private int Collect(GodState s, int cell, int selfId, int r)
        {
            if (cell < 0 || cell >= _stamp.Length || _stamp[cell] != _cur) return r;
            for (int e = _begin[cell]; e < _end[cell]; e++)
            {
                int id = _ids[e];
                if (id == selfId) continue;
                var o = s.Population.Find(id);
                if (o == null || !Bodies.IsLivingPerson(o)) continue; // died since the build
                if (r == _ring.Length) System.Array.Resize(ref _ring, r * 2);
                _ring[r++] = id;
            }
            return r;
        }
    }
}
