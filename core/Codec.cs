namespace Lockpick.Core;

/// <summary>Decoded lock data from an unlockmyloot.com lock code.</summary>
public sealed record LockData(int N, bool Flip, int[] Pins, int[][] Couplings);

/// <summary>
/// UnlockMyLoot lock code decoder. Converts base64url lock codes to
/// (pins, couplings). Port of src/codec.py.
/// </summary>
public static class Codec
{
    private const string CodeAbc =
        "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_";

    /// <summary>
    /// Decode an unlockmyloot.com lock code (bit-packed decodeConfigV2 format).
    /// Returns null on any decode failure.
    /// </summary>
    public static LockData? DecodeLockCode(string code)
    {
        if (code.Length < 5 || code.Length > 24)
            return null;

        // --- extract bitstream ---------------------------------------------
        var bits = new List<int>(code.Length * 6);
        foreach (char ch in code)
        {
            int v = CodeAbc.IndexOf(ch);
            if (v < 0)
                return null;
            for (int b = 5; b >= 0; b--)
                bits.Add((v >> b) & 1);
        }

        int pos = 0;

        int Read(int w)
        {
            int v = 0;
            for (int i = 0; i < w; i++)
            {
                v = (v << 1) | bits[pos];
                pos++;
            }
            return v;
        }

        // --- header --------------------------------------------------------
        int n = Read(3) + 3;
        if (n < 3 || n > 8)
            return null;

        int expectedBits = 4 + n * 3 + n * (n - 1) * 2;
        if (bits.Count < expectedBits)
            return null;

        bool flip = Read(1) == 1;

        // --- pins ----------------------------------------------------------
        var pins = new int[n];
        for (int i = 0; i < n; i++)
        {
            int p = Read(3);
            if (p > 6)
                return null;
            pins[i] = p + 1;
        }

        // --- coupling matrix ----------------------------------------------
        var couplings = new int[n][];
        for (int i = 0; i < n; i++)
            couplings[i] = new int[n];

        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++)
            {
                if (i == j) continue;
                int t = Read(2);
                if (t > 2)
                    return null;
                couplings[i][j] = t switch { 0 => 0, 1 => 1, 2 => -1, _ => 0 };
            }
        }

        return new LockData(n, flip, pins, couplings);
    }
}
