using System;
using Newtonsoft.Json;

namespace God.Sim.Unified
{
    /// <summary>
    /// D28 WP2 batch 2 (W3-2): one value per lattice node, stored sparsely. The nodes are split into pages of
    /// <see cref="PageSize"/>, and a page is allocated only when a value other than <see cref="Default"/> is first written into it.
    /// Reading an absent page gives the default. Reads, writes and out-of-range errors behave exactly like the dense array this
    /// replaces (<c>new T[count]</c> filled with the default), so the mind's maps (terrain, passable, visited) keep their meaning.
    /// The state hash still emits every node in order (<see cref="HeuristicMind.AddTo"/>, which fast-forwards the default runs
    /// exactly). The save keeps the dense JSON shape through <see cref="NodeMapConverter"/>.
    /// </summary>
    public sealed class NodeMap<T> where T : unmanaged, IEquatable<T>
    {
        public const int PageShift = 6, PageSize = 1 << PageShift, PageMask = PageSize - 1;

        private readonly T[][] _pages;
        public readonly int Count;
        public readonly T Default;

        public NodeMap(int count, T dflt)
        {
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            Count = count; Default = dflt;
            _pages = new T[(count + PageMask) >> PageShift][];
        }

        /// <summary>The number of nodes (as the array's Length was).</summary>
        public int Length => Count;
        public int PageCount => _pages.Length;
        /// <summary>The page holding nodes [p * PageSize, ...), or null when every one of them is the default.</summary>
        public T[] Page(int p) => _pages[p];

        public T this[int n]
        {
            get
            {
                if ((uint)n >= (uint)Count) throw new IndexOutOfRangeException();
                var pg = _pages[n >> PageShift];
                return pg == null ? Default : pg[n & PageMask];
            }
            set
            {
                if ((uint)n >= (uint)Count) throw new IndexOutOfRangeException();
                var pg = _pages[n >> PageShift];
                if (pg == null)
                {
                    if (value.Equals(Default)) return; // nothing to store
                    pg = new T[PageSize];
                    if (!Default.Equals(default(T))) for (int i = 0; i < pg.Length; i++) pg[i] = Default;
                    _pages[n >> PageShift] = pg;
                }
                pg[n & PageMask] = value;
            }
        }

        /// <summary>Pages allocated (a memory measure).</summary>
        public int PagesUsed { get { int k = 0; foreach (var p in _pages) if (p != null) k++; return k; } }
    }

    /// <summary>
    /// Writes and reads a <see cref="NodeMap{T}"/> in the JSON shape of the dense array it replaced, so saves are unchanged:
    /// <c>sbyte</c> and <c>long</c> maps as arrays of integers, <c>byte</c> maps as a base64 string (Newtonsoft's form for byte[]).
    /// </summary>
    public sealed class NodeMapConverter : JsonConverter
    {
        public override bool CanConvert(Type t) => t == typeof(NodeMap<sbyte>) || t == typeof(NodeMap<byte>) || t == typeof(NodeMap<long>);

        public override void WriteJson(JsonWriter w, object value, JsonSerializer serializer)
        {
            switch (value)
            {
                case null: w.WriteNull(); return;
                case NodeMap<sbyte> s:
                    w.WriteStartArray(); for (int i = 0; i < s.Count; i++) w.WriteValue((long)s[i]); w.WriteEndArray(); return;
                case NodeMap<long> l:
                    w.WriteStartArray(); for (int i = 0; i < l.Count; i++) w.WriteValue(l[i]); w.WriteEndArray(); return;
                case NodeMap<byte> b:
                    var a = new byte[b.Count]; for (int i = 0; i < a.Length; i++) a[i] = b[i];
                    w.WriteValue(a); return;
                default: throw new JsonSerializationException("NodeMapConverter: " + value.GetType());
            }
        }

        public override object ReadJson(JsonReader r, Type t, object existing, JsonSerializer serializer)
        {
            if (r.TokenType == JsonToken.Null) return null;
            if (t == typeof(NodeMap<byte>))
            {
                var a = serializer.Deserialize<byte[]>(r);
                if (a == null) return null;
                var m = new NodeMap<byte>(a.Length, 0);
                for (int i = 0; i < a.Length; i++) if (a[i] != 0) m[i] = a[i];
                return m;
            }
            if (t == typeof(NodeMap<sbyte>))
            {
                var a = serializer.Deserialize<sbyte[]>(r);
                if (a == null) return null;
                var m = new NodeMap<sbyte>(a.Length, -1);
                for (int i = 0; i < a.Length; i++) if (a[i] != -1) m[i] = a[i];
                return m;
            }
            if (t == typeof(NodeMap<long>))
            {
                var a = serializer.Deserialize<long[]>(r);
                if (a == null) return null;
                var m = new NodeMap<long>(a.Length, 0);
                for (int i = 0; i < a.Length; i++) if (a[i] != 0) m[i] = a[i];
                return m;
            }
            throw new JsonSerializationException("NodeMapConverter: " + t);
        }
    }
}
