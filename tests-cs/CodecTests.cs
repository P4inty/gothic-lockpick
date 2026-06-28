using Lockpick.Core;
using Xunit;

namespace Lockpick.Tests;

public class CodecTests
{
    // (code, n, pins, name) — from unlockmyloot KNOWN_LOCKS, mirrors tests/test_codec.py
    public static readonly (string code, int n, int[] pins, string name)[] Known =
    {
        ("aUkAACUBAAJikA", 6, new[] { 5, 6, 2, 2, 1, 1 }, "Дверь Разрушенной башни"),
        ("SojAgCBDQA",     5, new[] { 6, 3, 2, 1, 7 },    "Сундук Скатти"),
        ("LagFFgA",        4, new[] { 7, 7, 6, 1 },       "Сундук Кор Галома"),
        ("IIAKWgA",        4, new[] { 1, 3, 1, 1 },       "Сундук в тронном зале"),
        ("SgjQQDUgCI",     5, new[] { 6, 1, 2, 1, 7 },    "Сундук в ногах Гомеза"),
        ("TbYwABSyBC",     5, new[] { 7, 7, 7, 7, 2 },    "Дверь в комнату Арто"),
    };

    [Fact]
    public void KnownLocks_DecodeCorrectly()
    {
        foreach (var (code, n, pins, name) in Known)
        {
            var r = Codec.DecodeLockCode(code);
            Assert.True(r != null, $"{name}: failed to decode {code}");
            Assert.Equal(n, r!.N);
            Assert.Equal(pins, r.Pins);
            Assert.False(r.Flip, $"{name}: expected flip=false");
        }
    }

    [Fact]
    public void Couplings_HaveValidShape()
    {
        foreach (var (code, _, _, _) in Known)
        {
            var r = Codec.DecodeLockCode(code);
            Assert.NotNull(r);
            int n = r!.N;
            Assert.Equal(n, r.Couplings.Length);
            for (int i = 0; i < n; i++)
            {
                Assert.Equal(n, r.Couplings[i].Length);
                Assert.Equal(0, r.Couplings[i][i]);
                for (int j = 0; j < n; j++)
                    Assert.Contains(r.Couplings[i][j], new[] { -1, 0, 1 });
            }
        }
    }

    [Fact]
    public void InvalidCodes_ReturnNull()
    {
        Assert.Null(Codec.DecodeLockCode(""));
        Assert.Null(Codec.DecodeLockCode("!!!!"));
        Assert.Null(Codec.DecodeLockCode("abc"));            // too short
        Assert.Null(Codec.DecodeLockCode(new string('A', 30))); // too long
        Assert.Null(Codec.DecodeLockCode("#####"));          // invalid chars
    }

    [Fact]
    public void Fingerprint_MatchesKnown()
    {
        foreach (var (_, n, pins, _) in Known)
        {
            string fp = Api.MakeFingerprint(pins);
            Assert.StartsWith($"{n}.", fp);
        }
    }
}
