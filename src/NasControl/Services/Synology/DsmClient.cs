using System.Net.Security;
using System.Text.Json;
using NasControl.Localization;
using NasControl.Models;

namespace NasControl.Services.Synology;

/// <summary>DSM returned success=false. Message is a user-facing localized text.</summary>
public sealed class DsmException : Exception
{
    public int? Code { get; }

    public DsmException(int? code, string message) : base(message) => Code = code;
}

/// <summary>Minimal Synology DSM Web API client: login, shutdown, logout.</summary>
public sealed class DsmClient : IDisposable
{
    private readonly HttpClient _http;
    private string _authPath = "entry.cgi";
    private string _systemPath = "entry.cgi";
    private bool _apiInfoLoaded;

    public Uri BaseUri { get; }

    public DsmClient(NasStation station)
    {
        var handler = new SocketsHttpHandler
        {
            ConnectTimeout = TimeSpan.FromSeconds(5),
            SslOptions = new SslClientAuthenticationOptions
            {
                // DSM ships with a self-signed certificate; accept it.
                RemoteCertificateValidationCallback = (_, _, _, _) => true,
            },
        };
        _http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(20) };
        BaseUri = new Uri(UrlOf(station), "webapi/");
    }

    public static Uri UrlOf(NasStation station)
    {
        var host = station.Host.Contains(':') && !station.Host.StartsWith('[') ? $"[{station.Host}]" : station.Host;
        return new Uri($"{(station.UseHttps ? "https" : "http")}://{host}:{station.Port}/");
    }

    public void Dispose() => _http.Dispose();

    /// <summary>SYNO.API.Auth login, version 3. Returns the session id.</summary>
    public async Task<string> LoginAsync(string account, string password, string? otpCode, CancellationToken ct = default)
    {
        await LoadApiInfoAsync(ct);

        var form = new Dictionary<string, string>
        {
            ["api"] = "SYNO.API.Auth",
            ["version"] = "3",
            ["method"] = "login",
            ["account"] = account,
            ["passwd"] = password,
            ["session"] = "NasControl",
            ["format"] = "sid",
        };
        if (!string.IsNullOrWhiteSpace(otpCode))
            form["otp_code"] = otpCode;

        var root = await CallAsync(_authPath, form, ct);
        if (!IsSuccess(root))
        {
            var code = ErrorCode(root);
            throw new DsmException(code, L.DsmLoginError(code));
        }

        if (root.TryGetProperty("data", out var data) &&
            data.TryGetProperty("sid", out var sid) &&
            sid.GetString() is { Length: > 0 } s)
            return s;

        throw new DsmException(null, L.DsmNoSid);
    }

    /// <summary>
    /// SYNO.Core.System shutdown, version 1, via entry.cgi.
    /// Returns true when DSM confirmed, false when the connection dropped
    /// (DSM often goes down before it answers, which almost always means success).
    /// </summary>
    public async Task<bool> ShutdownAsync(string sid, CancellationToken ct = default)
    {
        JsonElement root;
        try
        {
            root = await CallAsync(_systemPath, new Dictionary<string, string>
            {
                ["api"] = "SYNO.Core.System",
                ["version"] = "1",
                ["method"] = "shutdown",
                ["_sid"] = sid,
            }, ct);
        }
        catch (HttpRequestException ex) when (ex.StatusCode is null)
        {
            return false;
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            return false;
        }

        if (IsSuccess(root))
            return true;

        var code = ErrorCode(root);
        await TryLogoutAsync(sid);
        throw new DsmException(code, L.DsmShutdownError(code));
    }

    public async Task TryLogoutAsync(string sid)
    {
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await CallAsync(_authPath, new Dictionary<string, string>
            {
                ["api"] = "SYNO.API.Auth",
                ["version"] = "3",
                ["method"] = "logout",
                ["session"] = "NasControl",
                ["_sid"] = sid,
            }, cts.Token);
        }
        catch
        {
            // Best effort only.
        }
    }

    /// <summary>
    /// Asks SYNO.API.Info where Auth and Core.System live (auth.cgi on older DSM, entry.cgi on DSM 7).
    /// Falls back to entry.cgi when the query fails with an HTTP or format error.
    /// Connection errors propagate so the user sees one clear message, not two timeouts.
    /// </summary>
    private async Task LoadApiInfoAsync(CancellationToken ct)
    {
        if (_apiInfoLoaded)
            return;

        try
        {
            var root = await CallAsync("query.cgi", new Dictionary<string, string>
            {
                ["api"] = "SYNO.API.Info",
                ["version"] = "1",
                ["method"] = "query",
                ["query"] = "SYNO.API.Auth,SYNO.Core.System",
            }, ct);

            if (IsSuccess(root) && root.TryGetProperty("data", out var data))
            {
                _authPath = PathOf(data, "SYNO.API.Auth") ?? _authPath;
                _systemPath = PathOf(data, "SYNO.Core.System") ?? _systemPath;
            }
        }
        catch (Exception ex) when (ex is InvalidDataException or HttpRequestException { StatusCode: not null })
        {
            // keep defaults
        }

        _apiInfoLoaded = true;
    }

    private static string? PathOf(JsonElement data, string api) =>
        data.TryGetProperty(api, out var info) &&
        info.TryGetProperty("path", out var path) &&
        path.GetString() is { Length: > 0 } p
            ? p
            : null;

    /// <summary>POST form-encoded (keeps the password out of URLs and server access logs).</summary>
    private async Task<JsonElement> CallAsync(string path, Dictionary<string, string> form, CancellationToken ct)
    {
        using var content = new FormUrlEncodedContent(form);
        using var response = await _http.PostAsync(new Uri(BaseUri, path), content, ct);
        response.EnsureSuccessStatusCode();
        var text = await response.Content.ReadAsStringAsync(ct);
        try
        {
            using var doc = JsonDocument.Parse(text);
            return doc.RootElement.Clone();
        }
        catch (JsonException)
        {
            throw new InvalidDataException(L.DsmNotDsm);
        }
    }

    private static bool IsSuccess(JsonElement root) =>
        root.TryGetProperty("success", out var s) && s.ValueKind == JsonValueKind.True;

    private static int? ErrorCode(JsonElement root) =>
        root.TryGetProperty("error", out var e) &&
        e.TryGetProperty("code", out var c) &&
        c.TryGetInt32(out var v)
            ? v
            : null;
}
