using DicomEcho.Core.Tests.Infrastructure;
using FellowOakDicom.Network;

namespace DicomEcho.Core.Tests;

public sealed class EchoServiceTests(DicomFixture fixture)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    private readonly IEchoService _echo = fixture.EchoService;

    private static EchoRequest Request(int port, string calledAe = "TESTSCP", TimeSpan? timeout = null, string host = "127.0.0.1") =>
        new("DICOMECHO", calledAe, host, port, timeout ?? Timeout);

    [Fact]
    public async Task Echo_AcceptingScp_Succeeds()
    {
        using var scp = fixture.StartScp();

        var result = await _echo.EchoAsync(Request(scp.Port), TestContext.Current.CancellationToken);

        ResultAssert.Outcome(CheckOutcome.Success, result);
        Assert.Equal("C-ECHO succeeded", result.Summary);
        Assert.Contains(result.Details, d => d.StartsWith("Association accepted", StringComparison.Ordinal));
        Assert.Contains(result.Details, d => d.StartsWith("Transfer syntax: ", StringComparison.Ordinal));
        Assert.True(result.Elapsed > TimeSpan.Zero);
    }

    [Fact]
    public async Task Echo_AeTitlesWithPadding_AreTrimmed()
    {
        using var scp = fixture.StartScp(new TestScpBehavior { AcceptedCalledAe = "TESTSCP" });

        var result = await _echo.EchoAsync(Request(scp.Port, calledAe: "  TESTSCP "), TestContext.Current.CancellationToken);

        ResultAssert.Outcome(CheckOutcome.Success, result);
    }

    [Fact]
    public async Task Echo_WrongCalledAe_ReportsRejection()
    {
        using var scp = fixture.StartScp(new TestScpBehavior { AcceptedCalledAe = "RIGHTAE" });

        var result = await _echo.EchoAsync(Request(scp.Port, calledAe: "WRONGAE"), TestContext.Current.CancellationToken);

        ResultAssert.Outcome(CheckOutcome.AssociationRejected, result);
        Assert.Equal("Association rejected: called AE title not recognized", result.Summary);
    }

    [Fact]
    public async Task Echo_ScpAborts_ReportsAborted()
    {
        using var scp = fixture.StartScp(new TestScpBehavior { AbortOnAssociation = true });

        var result = await _echo.EchoAsync(Request(scp.Port), TestContext.Current.CancellationToken);

        ResultAssert.Outcome(CheckOutcome.AssociationAborted, result);
    }

    [Fact]
    public async Task Echo_FailureStatus_ReportsStatusFailure()
    {
        using var scp = fixture.StartScp(new TestScpBehavior { EchoStatus = DicomStatus.ProcessingFailure });

        var result = await _echo.EchoAsync(Request(scp.Port), TestContext.Current.CancellationToken);

        ResultAssert.Outcome(CheckOutcome.StatusFailure, result);
        Assert.Contains(result.Details, d => d.Contains("0x0110", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Echo_VerificationNotSupported_ReportsStatusFailure()
    {
        using var scp = fixture.StartScp(new TestScpBehavior { RejectVerification = true });

        var result = await _echo.EchoAsync(Request(scp.Port), TestContext.Current.CancellationToken);

        ResultAssert.Outcome(CheckOutcome.StatusFailure, result);
        Assert.Contains("not supported", result.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Echo_ClosedPort_ReportsNetworkError()
    {
        var result = await _echo.EchoAsync(Request(FreePort.Get()), TestContext.Current.CancellationToken);

        ResultAssert.Outcome(CheckOutcome.NetworkError, result);
    }

    [Fact]
    public async Task Echo_UnknownHost_ReportsNetworkError()
    {
        var result = await _echo.EchoAsync(Request(104, host: "no-such-host.invalid"), TestContext.Current.CancellationToken);

        ResultAssert.Outcome(CheckOutcome.NetworkError, result);
    }

    [Fact]
    public async Task Echo_SilentServer_TimesOutOnTime()
    {
        using var server = new SilentTcpServer();

        var result = await _echo.EchoAsync(Request(server.Port, timeout: TimeSpan.FromSeconds(1)), TestContext.Current.CancellationToken);

        ResultAssert.Outcome(CheckOutcome.Timeout, result);
        Assert.InRange(result.Elapsed, TimeSpan.FromSeconds(0.9), TimeSpan.FromSeconds(3));
    }

    [Fact]
    public async Task Echo_CancelledByUser_ReportsCancelledQuickly()
    {
        using var server = new SilentTcpServer();
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));

        var result = await _echo.EchoAsync(Request(server.Port), cts.Token);

        ResultAssert.Outcome(CheckOutcome.Cancelled, result);
        Assert.True(result.Elapsed < TimeSpan.FromSeconds(3), $"Elapsed {result.Elapsed}");
    }

    [Fact]
    public async Task Echo_SequentialRequests_DoNotShareState()
    {
        // В старой версии результат хранился в статическом поле и «протекал» между запросами.
        using var good = fixture.StartScp();
        using var bad = fixture.StartScp(new TestScpBehavior { EchoStatus = DicomStatus.ProcessingFailure });

        var first = await _echo.EchoAsync(Request(good.Port), TestContext.Current.CancellationToken);
        var second = await _echo.EchoAsync(Request(bad.Port), TestContext.Current.CancellationToken);
        var third = await _echo.EchoAsync(Request(FreePort.Get()), TestContext.Current.CancellationToken);

        ResultAssert.Outcome(CheckOutcome.Success, first);
        ResultAssert.Outcome(CheckOutcome.StatusFailure, second);
        ResultAssert.Outcome(CheckOutcome.NetworkError, third);
    }
}
