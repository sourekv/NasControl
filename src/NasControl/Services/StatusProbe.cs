using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using NasControl.Models;

namespace NasControl.Services;

public enum NasState
{
    Unknown,
    Running,       // DSM TCP port accepts connections
    Transitional,  // answers ping, DSM port closed: booting or shutting down
    Off,           // neither
}

public sealed record ProbeResult(NasState State, bool NameNotResolved = false);

/// <summary>Determines station state without blocking the UI thread.</summary>
public static class StatusProbe
{
    private static readonly TimeSpan DnsTimeout = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan TcpTimeout = TimeSpan.FromSeconds(2);
    private const int PingTimeoutMs = 1500;

    public static async Task<ProbeResult> ProbeAsync(NasStation station, CancellationToken ct)
    {
        IPAddress? address;
        try
        {
            address = await ResolveAsync(station.Host, ct).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is SocketException or TimeoutException)
        {
            address = null;
        }

        if (address is null)
            return new ProbeResult(NasState.Off, NameNotResolved: true);

        if (await IsTcpOpenAsync(address, station.Port, ct).ConfigureAwait(false))
            return new ProbeResult(NasState.Running);

        if (await PingAsync(address).ConfigureAwait(false))
            return new ProbeResult(NasState.Transitional);

        return new ProbeResult(NasState.Off);
    }

    private static async Task<IPAddress?> ResolveAsync(string host, CancellationToken ct)
    {
        if (IPAddress.TryParse(host.Trim('[', ']'), out var ip))
            return ip;

        var all = await Dns.GetHostAddressesAsync(host, ct).WaitAsync(DnsTimeout, ct).ConfigureAwait(false);
        return all.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork) ?? all.FirstOrDefault();
    }

    private static async Task<bool> IsTcpOpenAsync(IPAddress address, int port, CancellationToken ct)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TcpTimeout);
        using var tcp = new TcpClient(address.AddressFamily);
        try
        {
            await tcp.ConnectAsync(address, port, cts.Token).ConfigureAwait(false);
            return true;
        }
        catch (Exception ex) when (ex is SocketException or OperationCanceledException)
        {
            ct.ThrowIfCancellationRequested();
            return false;
        }
    }

    private static async Task<bool> PingAsync(IPAddress address)
    {
        using var ping = new Ping();
        try
        {
            var reply = await ping.SendPingAsync(address, PingTimeoutMs).ConfigureAwait(false);
            return reply.Status == IPStatus.Success;
        }
        catch (PingException)
        {
            return false;
        }
    }
}
