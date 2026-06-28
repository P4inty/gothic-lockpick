using Lockpick.Core;
using Xunit;

namespace Lockpick.Tests;

/// <summary>
/// Cross-checks the C# solver against the Python reference implementation.
/// The expected sequence below was produced by `python -m src.cli 6 3 2 1 7`
/// (lock "Сундук Скатти", code SojAgCBDQA). Identical BFS expansion order in
/// both implementations must yield the identical shortest solution.
/// </summary>
public class ParityTests
{
    [Fact]
    public void SkattiLock_MatchesPythonReference()
    {
        var data = Codec.DecodeLockCode("SojAgCBDQA");
        Assert.NotNull(data);
        Assert.Equal(new[] { 6, 3, 2, 1, 7 }, data!.Pins);

        var result = Solver.SolveBfs(data.Pins, data.Couplings);
        Assert.NotNull(result);

        // Python output, converted: plate (1-based) → disk (0-based).
        var expected = new List<Move>
        {
            new(2,'L'), new(2,'L'), new(2,'L'), new(2,'L'), new(2,'L'),
            new(3,'L'), new(4,'L'), new(2,'L'), new(4,'L'), new(3,'L'),
            new(4,'L'), new(2,'L'), new(4,'L'), new(3,'L'), new(4,'L'),
            new(3,'L'), new(4,'L'), new(4,'L'), new(4,'L'), new(4,'L'),
            new(4,'L'), new(4,'L'), new(0,'R'), new(0,'R'), new(1,'R'),
            new(3,'L'), new(4,'L'), new(4,'L'), new(1,'R'), new(1,'R'),
            new(1,'R'),
        };

        Assert.Equal(expected, result);
    }
}
