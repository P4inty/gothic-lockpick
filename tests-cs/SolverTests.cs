using Lockpick.Core;
using Xunit;

namespace Lockpick.Tests;

public class SolverTests
{
    [Fact]
    public void AlreadySolved_ReturnsEmpty()
    {
        var result = Solver.SolveBfs(
            new[] { 4, 4, 4 },
            new[] { new[] { 0, 0, 0 }, new[] { 0, 0, 0 }, new[] { 0, 0, 0 } });
        Assert.NotNull(result);
        Assert.Empty(result!);
    }

    [Fact]
    public void SimpleNoCouplings_OneMoveR()
    {
        var couplings = new[] { new[] { 0, 0 }, new[] { 0, 0 } };
        var result = Solver.SolveBfs(new[] { 5, 4 }, couplings);
        Assert.NotNull(result);
        Assert.Equal(new List<Move> { new Move(0, 'R') }, result);
    }

    [Fact]
    public void OneDisk_From1_NeedsThreeL()
    {
        var result = Solver.SolveBfs(new[] { 1 }, new[] { new[] { 0 } });
        Assert.NotNull(result);
        Assert.Equal(3, result!.Count);
        Assert.All(result, m => Assert.True(m.Disk == 0 && m.Dir == 'L'));
    }

    [Fact]
    public void CoupledSameDirection_Solves()
    {
        var couplings = new[] { new[] { 0, 1 }, new[] { 0, 0 } };
        var result = Solver.SolveBfs(new[] { 5, 4 }, couplings);
        Assert.NotNull(result);
        Assert.True(result!.Count >= 2);
    }

    [Fact]
    public void CoupledOpposite_Solves()
    {
        var couplings = new[] { new[] { 0, -1 }, new[] { 0, 0 } };
        var result = Solver.SolveBfs(new[] { 5, 3 }, couplings);
        Assert.NotNull(result);
    }

    [Fact]
    public void KnownLockMatrix_Solves()
    {
        var data = Codec.DecodeLockCode("LagFFgA");
        Assert.NotNull(data);
        var result = Solver.SolveBfs(data!.Pins, data.Couplings);
        Assert.NotNull(result);
    }

    [Fact]
    public void SolutionReachesTarget()
    {
        var pins = new[] { 5, 2, 7, 1, 4 };
        var couplings = Enumerable.Range(0, 5).Select(_ => new[] { 0, 0, 0, 0, 0 }).ToArray();
        var result = Solver.SolveBfs(pins, couplings);
        Assert.NotNull(result);

        var state = (int[])pins.Clone();
        foreach (var (disk, dir) in result!.Select(m => (m.Disk, m.Dir)))
        {
            int delta = dir == 'L' ? 1 : -1;
            state[disk] += delta;
            for (int other = 0; other < pins.Length; other++)
            {
                if (other == disk) continue;
                int c = couplings[disk][other];
                if (c == 1) state[other] += delta;
                else if (c == -1) state[other] -= delta;
            }
        }
        Assert.Equal(new[] { 4, 4, 4, 4, 4 }, state);
    }

    [Fact]
    public void MaxStatesLimit_Aborts()
    {
        var result = Solver.SolveBfs(
            Enumerable.Repeat(1, 8).ToArray(),
            Enumerable.Range(0, 8).Select(_ => new int[8]).ToArray(),
            maxStates: 100);
        Assert.Null(result);
    }
}
