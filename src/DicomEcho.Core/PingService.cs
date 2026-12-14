using System.Net;
using System.Net.Sockets;
using DicomEcho.Core.Internal;
using DicomEcho.Core.Validation;

namespace DicomEcho.Core;

/// <summary>Проверка TCP-порта: разрешение имени и установка соединения (без DICOM).</summary>
public sealed class PingService : IPingService
{
    public async Task<CheckResult> PingAsync(PingRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var result = new ResultBuilder();
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(request.Timeout);

        try
        {
            var host = InputValidator.NormalizeHost(request.Host);
            var addresses = await HostResolver.ResolveAsync(host, result, timeoutCts.Token).ConfigureAwait(false);

            // Сокет в режиме dual-mode: подходит и для IPv4, и для IPv6; адреса перебираются по порядку.
            using var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            await socket.ConnectAsync(addresses, request.Port, timeoutCts.Token).ConfigureAwait(false);

            var remote = HostResolver.Format((IPEndPoint)socket.RemoteEndPoint!);
            result.Add($"Connected to {remote}");
            return result.Build(CheckOutcome.Success, $"Port {request.Port} is open");
        }
        catch (Exception ex)
        {
            return FailureClassifier.Classify(ex, result, request.Timeout, cancellationToken, timeoutCts.Token);
        }
    }
}
