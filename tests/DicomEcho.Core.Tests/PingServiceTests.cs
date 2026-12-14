using System.Net;
using System.Net.Sockets;
using DicomEcho.Core.Tests.Infrastructure;

namespace DicomEcho.Core.Tests;

public sealed class PingServiceTests(DicomFixture fixture)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
    private readonly IPingService _ping = fixture.PingService;

    [Fact]
    public async Task Ping_OpenPort_Succeeds()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        var result = await _ping.PingAsync(new PingRequest("127.0.0.1", port, Timeout), TestContext.Current.CancellationToken);

        ResultAssert.Outcome(CheckOutcome.Success, result);
        Assert.Equal($"Port {port} is open", result.Summary);
        Assert.Contains($"Connected to 127.0.0.1:{port}", result.Details);
    }

    [Fact]
    public async Task Ping_Localhost_ResolvesAndConnects()
    {
        using var scp = fixture.StartScp();

        var result = await _ping.PingAsync(new PingRequest("localhost", scp.Port, Timeout), TestContext.Current.CancellationToken);

        ResultAssert.Outcome(CheckOutcome.Success, result);
        Assert.Contains(result.Details, d => d.StartsWith("localhost resolves to", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Ping_ClosedPort_ReportsConnectionRefused()
    {
        var result = await _ping.PingAsync(new PingRequest("127.0.0.1", FreePort.Get(), Timeout), TestContext.Current.CancellationToken);

        ResultAssert.Outcome(CheckOutcome.NetworkError, result);
        Assert.Contains("refused", result.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Ping_UnknownHost_ReportsNetworkError()
    {
        // Домен .invalid зарезервирован (RFC 2606) и никогда не разрешается.
        var result = await _ping.PingAsync(new PingRequest("no-such-host.invalid", 104, Timeout), TestContext.Current.CancellationToken);

        ResultAssert.Outcome(CheckOutcome.NetworkError, result);
    }

    [Fact]
    public async Task Ping_SilentServer_Succeeds()
    {
        using var server = new SilentTcpServer();

        var result = await _ping.PingAsync(new PingRequest("127.0.0.1", server.Port, Timeout), TestContext.Current.CancellationToken);

        ResultAssert.Outcome(CheckOutcome.Success, result);
    }

    [Fact]
    public async Task Ping_AlreadyCancelled_ReportsCancelled()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var result = await _ping.PingAsync(new PingRequest("127.0.0.1", 104, Timeout), cts.Token);

        ResultAssert.Outcome(CheckOutcome.Cancelled, result);
    }
}
