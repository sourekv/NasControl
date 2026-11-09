using System.Net.Security;
using System.Text.Json;
using NasControl.Models;

namespace NasControl.Services;

/// <summary>DSM returned success=false. Message is a user-facing Czech text.</summary>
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
        BaseUri = new Uri(new Uri(station.DsmUrl), "webapi/");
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
            throw new DsmException(code, DsmErrors.ForLogin(code));
        }

        if (root.TryGetProperty("data", out var data) &&
            data.TryGetProperty("sid", out var sid) &&
            sid.GetString() is { Length: > 0 } s)
            return s;

        throw new DsmException(null, "DSM potvrdil přihlášení, ale nevrátil ID relace.");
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
        throw new DsmException(code, DsmErrors.ForShutdown(code));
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
            throw new InvalidDataException("Server neodpověděl jako DSM Web API (zkontrolujte adresu, port a HTTPS).");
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

/// <summary>DSM error codes translated to Czech user-facing texts.</summary>
public static class DsmErrors
{
    public static string ForLogin(int? code) => code switch
    {
        400 => "Nesprávné uživatelské jméno nebo heslo.",
        401 => "Účet je zakázaný.",
        402 => "Účet nemá oprávnění k přihlášení.",
        403 => "Účet má zapnuté dvoufázové ověření – je potřeba ověřovací kód.",
        404 => "Ověřovací kód dvoufázového ověření nebyl přijat (neplatný nebo prošlý kód).",
        406 => "Účet musí mít nastavené dvoufázové ověření. Nastavte ho v DSM.",
        407 => "IP adresa tohoto počítače je na NAS zablokovaná (automatické blokování po neúspěšných přihlášeních).",
        408 or 409 or 410 => "Platnost hesla vypršela nebo je nutné heslo změnit. Přihlaste se do DSM v prohlížeči a heslo změňte.",
        _ => Common(code),
    };

    public static string ForShutdown(int? code) => code switch
    {
        105 => "Účet nemá oprávnění vypnout NAS. Vypnout může jen člen skupiny administrators.",
        _ => Common(code),
    };

    public static string Common(int? code) => code switch
    {
        null => "DSM vrátil chybu bez kódu.",
        100 => "Neznámá chyba DSM (kód 100).",
        101 => "DSM odmítl požadavek: neplatný parametr (kód 101).",
        102 => "Požadované API na tomto NAS neexistuje (kód 102).",
        103 => "Požadovaná metoda API neexistuje (kód 103).",
        104 => "Tato verze API není na NAS podporovaná (kód 104).",
        105 => "Účet nemá oprávnění k této operaci (kód 105).",
        106 => "Relace vypršela (kód 106). Zkuste to znovu.",
        107 => "Relace byla přerušena jiným přihlášením (kód 107).",
        119 => "Neplatné ID relace (kód 119). Zkuste to znovu.",
        _ => $"DSM vrátil chybu s kódem {code}.",
    };
}
