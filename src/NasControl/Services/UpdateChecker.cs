using System.Text.Json;

namespace NasControl.Services;

/// <summary>
/// Compares the running version with the latest GitHub release. Runs only when the user asks for it;
/// nothing is downloaded or installed, and the request carries no data about the user or the stations.
/// </summary>
public static class UpdateChecker
{
    /// <summary>Page with the latest release, opened in the browser.</summary>
    public const string ReleasePage = "https://github.com/sourekv/NasControl/releases/latest";

    private const string LatestReleaseApi = "https://api.github.com/repos/sourekv/NasControl/releases/latest";

    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);

    /// <summary>Version of the running application (major.minor.patch).</summary>
    public static Version CurrentVersion { get; } =
        Normalize(typeof(UpdateChecker).Assembly.GetName().Version ?? new Version(0, 0, 0));

    /// <summary>Version of the latest published release (GitHub leaves out drafts and pre-releases).</summary>
    public static async Task<Version> GetLatestVersionAsync(CancellationToken cancel)
    {
        using var http = new HttpClient { Timeout = RequestTimeout };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("NasControl"); // GitHub refuses requests without one
        http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return ParseRelease(await http.GetStringAsync(LatestReleaseApi, cancel));
    }

    /// <summary>Reads the version from the GitHub release JSON (tag_name, e.g. "v1.7.1").</summary>
    /// <exception cref="FormatException">The answer is not a release with a version tag.</exception>
    public static Version ParseRelease(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("tag_name", out var tag)
                && tag.ValueKind == JsonValueKind.String
                && Version.TryParse(tag.GetString()!.TrimStart('v', 'V'), out var version))
                return Normalize(version);
        }
        catch (JsonException)
        {
            // reported below
        }
        throw new FormatException("No version tag in the GitHub answer.");
    }

    /// <summary>Always three parts, so that 1.8 equals 1.8.0 and the assembly version 1.8.0.0.</summary>
    private static Version Normalize(Version v) => new(v.Major, v.Minor, Math.Max(v.Build, 0));
}
