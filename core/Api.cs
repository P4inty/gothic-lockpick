using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;

namespace Lockpick.Core;

/// <summary>
/// API client for unlockmyloot.com lock database. Checks the local curated
/// cache first, then queries the community API. Port of src/api.py.
/// </summary>
public static class Api
{
    private const string ApiBase = "https://api.unlockmyloot.com";

    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        client.DefaultRequestHeaders.Add("Origin", "https://unlockmyloot.com");
        client.DefaultRequestHeaders.Add("User-Agent", "GothicLockpickOverlay/1.0");
        return client;
    }

    /// <summary>Build unlockmyloot fingerprint: "N.p1p2...".</summary>
    public static string MakeFingerprint(int[] pins)
        => $"{pins.Length}.{string.Concat(pins)}";

    /// <summary>
    /// Look up a lock code for the given pin positions.
    /// Returns the base64url lock code if found, null otherwise.
    /// </summary>
    public static async Task<string?> SuggestLockAsync(int[] pins)
    {
        string fp = MakeFingerprint(pins);

        // 1. Local curated cache
        if (KnownLocks.Locks.TryGetValue(fp, out var cached))
            return cached;

        // 2. Community API
        try
        {
            using var resp = await Http.GetAsync(
                $"{ApiBase}/suggest?pins={Uri.EscapeDataString(fp)}");
            var data = await resp.Content.ReadFromJsonAsync<JsonElement>();
            if (data.ValueKind == JsonValueKind.Object
                && data.TryGetProperty("found", out var found)
                && found.ValueKind == JsonValueKind.True
                && data.TryGetProperty("code", out var code)
                && code.ValueKind == JsonValueKind.String)
            {
                return code.GetString();
            }
        }
        catch
        {
            // Network/parse failure → treat as not found.
        }

        return null;
    }
}
