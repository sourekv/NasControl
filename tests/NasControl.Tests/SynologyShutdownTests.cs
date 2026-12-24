using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using NasControl.Localization;
using NasControl.Models;
using NasControl.Services;
using NasControl.Services.Synology;
using Xunit;

namespace NasControl.Tests;

/// <summary>Synology shutdown against a local imitation of the DSM Web API.</summary>
public sealed class SynologyShutdownTests : IDisposable
{
    private readonly HttpListener _server = new();
    private readonly NasStation _station;
    private readonly List<string> _requests = new();

    public SynologyShutdownTests()
    {
        var port = FreePort();
        _station = new NasStation { Name = "nas", Host = "127.0.0.1", Port = port, UseHttps = false, UserName = "tester" };
        _server.Prefixes.Add($"http://127.0.0.1:{port}/");
        _server.Start();
    }

    public void Dispose() => _server.Close();

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    /// <summary>Answers every request with <paramref name="answer"/>(request body).</summary>
    private void Serve(Func<string, string> answer) => _ = Task.Run(async () =>
    {
        while (_server.IsListening)
        {
            HttpListenerContext context;
            try
            {
                context = await _server.GetContextAsync();
            }
            catch (Exception)
            {
                return; // the test has ended
            }
            using var reader = new StreamReader(context.Request.InputStream);
            var body = await reader.ReadToEndAsync();
            lock (_requests)
                _requests.Add(body);
            var bytes = Encoding.UTF8.GetBytes(answer(body));
            context.Response.OutputStream.Write(bytes);
            context.Response.Close();
        }
    });

    private Task<ShutdownResult> Shutdown(Func<string?>? askCode = null) => new SynologyShutdown().ShutdownAsync(
        _station, "secret", askCode ?? (() => throw new InvalidOperationException("no code expected")), CancellationToken.None);

    private static string Dsm(string body) => body.Contains("method=login") ? """{"success":true,"data":{"sid":"s1"}}""" : """{"success":true}""";

    [Fact]
    public async Task LogsInAndShutsDown()
    {
        Serve(Dsm);
        Assert.Equal(ShutdownResult.Confirmed, await Shutdown());
        Assert.Contains(_requests, r => r.Contains("SYNO.Core.System") && r.Contains("method=shutdown") && r.Contains("_sid=s1"));
    }

    [Fact]
    public async Task AsksForTheOneTimeCode()
    {
        Serve(body => body.Contains("method=login") && !body.Contains("otp_code=123456")
            ? """{"success":false,"error":{"code":403}}"""
            : Dsm(body));
        Assert.Equal(ShutdownResult.Confirmed, await Shutdown(() => " 123456 "));
    }

    [Fact]
    public async Task CancelledCode_SendsNoShutdown()
    {
        Serve(_ => """{"success":false,"error":{"code":403}}""");
        Assert.Equal(ShutdownResult.Cancelled, await Shutdown(() => null));
        Assert.DoesNotContain(_requests, r => r.Contains("method=shutdown"));
    }

    [Fact]
    public async Task WrongPassword_IsDescribed()
    {
        Serve(_ => """{"success":false,"error":{"code":400}}""");
        var error = await Assert.ThrowsAsync<DsmException>(() => Shutdown());
        Assert.Equal(L.DsmLoginError(400), new SynologyShutdown().Describe(error, _station));
    }

    [Fact]
    public async Task AnotherServer_IsDescribedAsNotDsm()
    {
        Serve(_ => "<html></html>");
        var error = await Assert.ThrowsAnyAsync<Exception>(() => Shutdown());
        Assert.Equal(L.DsmNotDsm, new SynologyShutdown().Describe(error, _station));
    }
}
