using System;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
namespace GTA5RageCoopLauncher.Services;
public static class ReleaseChecker
{
    public const string ReleasesPage = "https://github.com/kotpers67-spec/gta5-ragecoop-launcher/releases";
    private const string Api = "https://api.github.com/repos/kotpers67-spec/gta5-ragecoop-launcher/releases/latest";
    public static string? ReadNewerVersion(string json, string current)
    {
        using var doc = JsonDocument.Parse(json); var item = doc.RootElement;
        if (!item.TryGetProperty("draft", out var draft) || draft.ValueKind != JsonValueKind.False || !item.TryGetProperty("prerelease", out var prerelease) || prerelease.ValueKind != JsonValueKind.False) return null;
        if (!item.TryGetProperty("tag_name", out var value) || value.ValueKind != JsonValueKind.String) return null;
        static Version? Parse(string? s) { if (s == null || !Regex.IsMatch(s, @"^[vV]?[0-9]+\.[0-9]+\.[0-9]+$")) return null; return Version.TryParse(s.TrimStart('v','V'), out var x) ? x : null; }
        var latest = Parse(value.GetString()); var local = Parse(current);
        return latest != null && local != null && latest > local ? latest.ToString(3) : null;
    }
    public static async Task<string?> CheckAsync(string current)
    {
        try {
            using var handler = new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false, UseDefaultCredentials = false };
            using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(8) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("GTA5RageCoopLauncher/" + current);
            using var response = await client.GetAsync(Api); if (!response.IsSuccessStatusCode) return null;
            if (response.Content.Headers.ContentLength > 1024 * 1024) return null;
            return ReadNewerVersion(await response.Content.ReadAsStringAsync(), current);
        } catch { return null; }
    }
}