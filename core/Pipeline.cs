using System.Diagnostics;

namespace Lockpick.Core;

/// <summary>Result of a solve attempt. Port of the dict from src/pipeline.py.</summary>
public sealed class SolveResult
{
    public bool FoundInDb { get; set; }
    public string? Code { get; set; }
    public int[] Pins { get; set; } = Array.Empty<int>();
    public int[][]? Couplings { get; set; }
    public List<Move>? Solution { get; set; }
    public double SolveMs { get; set; }
    public string? Error { get; set; }
}

/// <summary>
/// Pipeline: API lookup → codec → BFS solver. Port of src/pipeline.py.
/// </summary>
public static class Pipeline
{
    public static async Task<SolveResult> SolveFromPinsAsync(
        int[] pins, int[][]? manualCouplings = null)
    {
        var result = new SolveResult { Pins = pins };

        // --- 1. Try API lookup --------------------------------------------
        string? code = await Api.SuggestLockAsync(pins);
        if (code != null)
        {
            var lockData = Codec.DecodeLockCode(code);
            if (lockData != null)
            {
                result.FoundInDb = true;
                result.Code = code;
                result.Couplings = lockData.Couplings;
                // Use the authoritative pins from the database.
                result.Pins = lockData.Pins;
            }
        }

        // --- 2. Fallback: manual couplings --------------------------------
        if (result.Couplings == null)
        {
            if (manualCouplings == null)
            {
                result.Error = "Lock not in DB — enter couplings manually";
                return result;
            }
            result.Couplings = manualCouplings;
        }

        // --- 3. Solve ------------------------------------------------------
        var sw = Stopwatch.StartNew();
        var solution = Solver.SolveBfs(result.Pins, result.Couplings);
        sw.Stop();
        result.SolveMs = sw.Elapsed.TotalMilliseconds;

        if (solution == null)
            result.Error ??= "No solution found";
        else
            result.Solution = solution;

        return result;
    }
}
