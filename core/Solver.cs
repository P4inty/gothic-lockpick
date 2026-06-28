namespace Lockpick.Core;

/// <summary>
/// A single solver move: rotate <see cref="Disk"/> in direction
/// 'L' (+1) or 'R' (-1).
/// </summary>
public readonly record struct Move(int Disk, char Dir);

/// <summary>
/// BFS solver for Gothic Remake lockpick puzzles.
/// Target state: every pin at position 4.
/// Port of src/solver.py.
/// </summary>
public static class Solver
{
    /// <summary>
    /// Find the shortest sequence of moves to reach the all-4 target.
    /// </summary>
    /// <param name="pins">Starting pin positions (1..7), one per disk.</param>
    /// <param name="couplings">
    /// n×n matrix. couplings[i][j]: 1 = j moves same direction as i,
    /// -1 = j moves opposite direction, 0 = no coupling.
    /// </param>
    /// <param name="maxStates">Abort if visited exceeds this (avoid runaway).</param>
    /// <returns>List of moves, or null if unsolvable.</returns>
    public static List<Move>? SolveBfs(int[] pins, int[][] couplings, int maxStates = 200_000)
    {
        int n = pins.Length;
        var target = new int[n];
        for (int i = 0; i < n; i++) target[i] = 4;

        var start = (int[])pins.Clone();

        if (StateEquals(start, target))
            return new List<Move>();

        var visited = new HashSet<string> { Key(start) };
        var queue = new Queue<(int[] state, List<Move> path)>();
        queue.Enqueue((start, new List<Move>()));

        // (direction, delta) pairs, matching Python order: L then R.
        var dirs = new (char dir, int delta)[] { ('L', 1), ('R', -1) };

        while (queue.Count > 0)
        {
            if (visited.Count > maxStates)
                return null;

            var (state, path) = queue.Dequeue();

            foreach (var (dir, delta) in dirs)
            {
                for (int disk = 0; disk < n; disk++)
                {
                    var next = (int[])state.Clone();
                    bool valid = true;

                    // Selected disk
                    int npVal = state[disk] + delta;
                    if (npVal < 1 || npVal > 7)
                        continue;
                    next[disk] = npVal;

                    // Coupled disks
                    for (int other = 0; other < n; other++)
                    {
                        if (other == disk) continue;
                        int c = couplings[disk][other];
                        if (c != 0)
                        {
                            int coupledDelta = c == 1 ? delta : -delta;
                            int noVal = state[other] + coupledDelta;
                            if (noVal < 1 || noVal > 7)
                            {
                                valid = false;
                                break;
                            }
                            next[other] = noVal;
                        }
                    }

                    if (!valid)
                        continue;

                    if (StateEquals(next, target))
                    {
                        var solved = new List<Move>(path) { new Move(disk, dir) };
                        return solved;
                    }

                    string key = Key(next);
                    if (visited.Add(key))
                    {
                        var newPath = new List<Move>(path) { new Move(disk, dir) };
                        queue.Enqueue((next, newPath));
                    }
                }
            }
        }

        return null;
    }

    private static bool StateEquals(int[] a, int[] b)
    {
        for (int i = 0; i < a.Length; i++)
            if (a[i] != b[i]) return false;
        return true;
    }

    private static string Key(int[] state) => string.Join(',', state);
}
