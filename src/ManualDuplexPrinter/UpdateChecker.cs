using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;

namespace ManualDuplexPrinter;

/// <summary>A newer release. <see cref="Digest"/> is null if GitHub gives none.</summary>
public sealed record Update(Version Version, string DownloadUrl, string FileName, string Digest);

/// <summary>
/// Looks for a newer setup among the GitHub releases and downloads it. The releases are made by
/// installer/build.ps1: tagged v1.2.3, with ManualDuplexPrinter-Setup-1.2.3.exe attached.
/// </summary>
public static class UpdateChecker
{
    private const string LatestRelease = "https://api.github.com/repos/mohamedbadr/ManualDuplexPrinter/releases/latest";
    private const string SetupPrefix = "ManualDuplexPrinter-Setup-";

    // How long GitHub may stay silent before giving up.
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = Patience };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("ManualDuplexPrinter");   // GitHub requires one
        return client;
    }

    /// <summary>
    /// The latest release if it is newer than <paramref name="current"/>, otherwise null.
    /// Throws if GitHub cannot be reached or its answer cannot be read.
    /// </summary>
    public static async Task<Update> FindAsync(Version current)
    {
        using var response = await Http.GetAsync(LatestRelease);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;   // nothing released yet
        response.EnsureSuccessStatusCode();

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var release = json.RootElement;
        if (!Version.TryParse(release.GetProperty("tag_name").GetString()?.TrimStart('v'), out var version)
            || version <= current)
            return null;

        foreach (var asset in release.GetProperty("assets").EnumerateArray())
        {
            string name = asset.GetProperty("name").GetString();
            if (!name.StartsWith(SetupPrefix, StringComparison.OrdinalIgnoreCase)
                || !name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                continue;

            string digest = asset.TryGetProperty("digest", out var value) ? value.GetString() : null;
            return new Update(version, asset.GetProperty("browser_download_url").GetString(),
                Path.GetFileName(name), digest);
        }
        return null;
    }

    /// <summary>
    /// Downloads the setup to the temporary folder and returns its path.
    /// <paramref name="progress"/> gets the percentage done.
    /// </summary>
    public static async Task<string> DownloadAsync(Update update, IProgress<int> progress)
    {
        string folder = Path.Combine(Path.GetTempPath(), "ManualDuplexPrinter-update");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, update.FileName);

        using var stall = new CancellationTokenSource(Patience);
        using var response = await Http.GetAsync(update.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, stall.Token);
        response.EnsureSuccessStatusCode();
        long total = response.Content.Headers.ContentLength ?? 0;

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        await using (var source = await response.Content.ReadAsStreamAsync(stall.Token))
        await using (var target = File.Create(path))
        {
            var buffer = new byte[81920];
            long done = 0;
            int percent = 0, read;
            while ((read = await source.ReadAsync(buffer, stall.Token)) > 0)
            {
                stall.CancelAfter(Patience);   // a slow download is fine, a stopped one is not
                await target.WriteAsync(buffer.AsMemory(0, read), stall.Token);
                hash.AppendData(buffer, 0, read);
                done += read;
                if (total > 0 && done * 100 / total != percent) progress.Report(percent = (int)(done * 100 / total));
            }
        }

        string actual = "sha256:" + Convert.ToHexString(hash.GetHashAndReset());
        if (update.Digest != null && !string.Equals(actual, update.Digest, StringComparison.OrdinalIgnoreCase))
        {
            File.Delete(path);
            throw new InvalidDataException(Strings.DownloadDamaged);
        }
        return path;
    }
}
