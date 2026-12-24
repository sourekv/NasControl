using System.Net.Sockets;
using NasControl.Localization;
using NasControl.Models;

namespace NasControl.Services.Synology;

/// <summary>Shutdown of a Synology NAS through the DSM Web API.</summary>
public sealed class SynologyShutdown : IStationShutdown
{
    private const int OneTimeCodeRequired = 403;

    public async Task<ShutdownResult> ShutdownAsync(NasStation station, string password, Func<string?> askOneTimeCode, CancellationToken ct)
    {
        using var dsm = new DsmClient(station);
        string sid;
        try
        {
            sid = await dsm.LoginAsync(station.UserName, password, null, ct);
        }
        catch (DsmException ex) when (ex.Code == OneTimeCodeRequired)
        {
            if (askOneTimeCode() is not { } code)
                return ShutdownResult.Cancelled;
            sid = await dsm.LoginAsync(station.UserName, password, code.Trim(), ct);
        }
        return await dsm.ShutdownAsync(sid, ct) ? ShutdownResult.Confirmed : ShutdownResult.Unconfirmed;
    }

    public string Describe(Exception error, NasStation station)
    {
        var server = DsmClient.UrlOf(station).GetLeftPart(UriPartial.Authority);
        return error switch
        {
            DsmException d => d.Message,
            InvalidDataException d => d.Message,
            HttpRequestException { StatusCode: { } code } => L.HttpStatus(server, (int)code),
            HttpRequestException { InnerException: SocketException { SocketErrorCode: SocketError.ConnectionRefused } } =>
                L.DsmRefused(server),
            HttpRequestException h => L.CannotConnect(server, h.InnerException?.Message ?? h.Message),
            TaskCanceledException => L.Timeout(server),
            _ => error.Message,
        };
    }
}
