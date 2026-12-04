namespace God.Sim
{
    /// <summary>
    /// D28 WP2 batch 2: exact shortcuts for long runs of one byte in the FNV-1a fold of <see cref="StateHasher"/>.
    /// <para>One FNV-1a byte step is <c>h' = (h ^ b) * P</c>. Since <c>h ^ b = h + d</c>, where <c>d = (l ^ b) - l</c> depends only
    /// on the low byte <c>l</c> of h, the step is <c>h' = h * P + d * P</c>. The low byte of h' depends only on l. So any run of m
    /// equal bytes maps h to <c>h * P^m + A(l)</c>, and the low byte to <c>L(l)</c>, both functions of l alone. The tables below hold
    /// A and L for runs of 2^j bytes of 0xFF (all arithmetic mod 2^64). A run of any length composes them by the binary digits
    /// of m. Zero bytes are simpler still: each only multiplies by P.</para>
    /// <para>The tables are built once from constants and never change (static audit: <see cref="ReadOnlyArray{T}"/>).
    /// The D28 tests compare them with the plain byte loop.</para>
    /// </summary>
    public static class FnvRun
    {
        public const ulong Prime = 1099511628211UL;
        private const int Levels = 48;

        /// <summary>P^(2^j).</summary>
        private static readonly ReadOnlyArray<ulong> PrimePow2 = BuildPow2();
        /// <summary>[j * 256 + l]: the additive term A and the low byte L after 2^j bytes of 0xFF from low byte l.</summary>
        private static readonly ReadOnlyArray<ulong> OnesAdd;
        private static readonly ReadOnlyArray<byte> OnesLow;

        static FnvRun()
        {
            var add = new ulong[Levels * 256];
            var low = new byte[Levels * 256];
            unchecked
            {
                for (int l = 0; l < 256; l++)
                {
                    ulong d = (ulong)((l ^ 0xFF) - l);
                    add[l] = d * Prime;
                    low[l] = (byte)((ulong)l * Prime + add[l]);
                }
                for (int j = 1; j < Levels; j++)
                {
                    ulong pj = PrimePow2[j - 1];
                    for (int l = 0; l < 256; l++)
                    {
                        int k = (j - 1) * 256;
                        ulong a1 = add[k + l];
                        int l1 = low[k + l];
                        ulong a = a1 * pj + add[k + l1];
                        add[j * 256 + l] = a;
                        low[j * 256 + l] = low[k + l1];
                    }
                }
            }
            OnesAdd = new ReadOnlyArray<ulong>(add);
            OnesLow = new ReadOnlyArray<byte>(low);
        }

        private static ReadOnlyArray<ulong> BuildPow2()
        {
            var p = new ulong[Levels];
            p[0] = Prime;
            unchecked { for (int j = 1; j < Levels; j++) p[j] = p[j - 1] * p[j - 1]; }
            return new ReadOnlyArray<ulong>(p);
        }

        /// <summary>P^e mod 2^64.</summary>
        public static ulong PrimePow(long e)
        {
            ulong r = 1;
            unchecked { for (int j = 0; e != 0 && j < Levels; j++, e >>= 1) if ((e & 1) != 0) r *= PrimePow2[j]; }
            if (e != 0) throw new System.ArgumentOutOfRangeException(nameof(e));
            return r;
        }

        /// <summary>The FNV-1a state after <paramref name="bytes"/> bytes of 0xFF from <paramref name="h"/>.</summary>
        public static ulong OnesRun(ulong h, long bytes)
        {
            unchecked
            {
                for (int j = 0; bytes != 0; j++, bytes >>= 1)
                {
                    if (j >= Levels) throw new System.ArgumentOutOfRangeException(nameof(bytes));
                    if ((bytes & 1) != 0) h = h * PrimePow2[j] + OnesAdd[j * 256 + (int)(h & 0xFF)];
                }
            }
            return h;
        }
    }
}
