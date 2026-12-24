using NasControl.Models;

namespace NasControl.Services;

public enum ShutdownResult
{
    Confirmed,    // the station confirmed the command
    Unconfirmed,  // sent, but the connection dropped before the answer
    Cancelled,    // the user did not enter the one-time code
}

/// <summary>
/// Shuts a station down through its own system. Everything specific to one manufacturer stays behind
/// this interface; power on and state detection work with any device.
/// </summary>
public interface IStationShutdown
{
    /// <param name="askOneTimeCode">Called when the account needs a 2-step verification code; null = cancelled.</param>
    Task<ShutdownResult> ShutdownAsync(NasStation station, string password, Func<string?> askOneTimeCode, CancellationToken ct);

    /// <summary>User-facing description of an error thrown by <see cref="ShutdownAsync"/>.</summary>
    string Describe(Exception error, NasStation station);
}
