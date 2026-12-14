using System.Net.Sockets;
using FellowOakDicom.Network;

namespace DicomEcho.Core.Internal;

/// <summary>Превращает исключение сети или fo-dicom в итог проверки.</summary>
internal static class FailureClassifier
{
    public static CheckResult Classify(
        Exception exception,
        ResultBuilder result,
        TimeSpan timeout,
        CancellationToken userToken,
        CancellationToken timeoutToken)
    {
        // Отмена и таймаут проверяем первыми: прерванная операция может завершиться любым исключением.
        if (userToken.IsCancellationRequested)
            return result.Build(CheckOutcome.Cancelled, "Cancelled");
        if (timeoutToken.IsCancellationRequested || exception is OperationCanceledException or TimeoutException)
            return result.Build(CheckOutcome.Timeout, $"No response within {timeout.TotalSeconds:0} s");

        switch (exception)
        {
            case DicomAssociationRejectedException rejected:
                result.Add($"A-ASSOCIATE-RJ: result {rejected.RejectResult}, source {rejected.RejectSource}, reason {rejected.RejectReason}");
                return result.Build(CheckOutcome.AssociationRejected, $"Association rejected: {DescribeRejectReason(rejected)}");

            case DicomAssociationAbortedException aborted:
                result.Add($"A-ABORT: source {aborted.AbortSource}, reason {aborted.AbortReason}");
                return result.Build(CheckOutcome.AssociationAborted, "Association aborted by the server");

            case DicomAssociationRequestTimedOutException or DicomRequestTimedOutException:
                return result.Build(CheckOutcome.Timeout, $"No response within {timeout.TotalSeconds:0} s");

            case ConnectionClosedPrematurelyException:
                return result.Build(CheckOutcome.AssociationAborted, "Connection closed by the server");
        }

        if (FindInner<SocketException>(exception) is { } socketException)
        {
            result.Add(socketException.Message);
            return socketException.SocketErrorCode == SocketError.TimedOut
                ? result.Build(CheckOutcome.Timeout, "Connection timed out")
                : result.Build(CheckOutcome.NetworkError, DescribeSocketError(socketException.SocketErrorCode));
        }

        if (FindInner<IOException>(exception) is { } ioException)
        {
            result.Add(ioException.Message);
            return result.Build(CheckOutcome.NetworkError, "Connection lost");
        }

        result.Add($"{exception.GetType().Name}: {exception.Message}");
        return result.Build(CheckOutcome.Error, exception.Message);
    }

    public static string DescribeSocketError(SocketError error) => error switch
    {
        SocketError.HostNotFound or SocketError.NoData => "Host not found",
        SocketError.TryAgain => "Host name lookup failed (DNS temporarily unavailable)",
        SocketError.ConnectionRefused => "Connection refused (port is closed)",
        SocketError.ConnectionReset or SocketError.ConnectionAborted => "Connection reset by the server",
        SocketError.NetworkUnreachable or SocketError.NetworkDown => "Network unreachable",
        SocketError.HostUnreachable or SocketError.HostDown => "Host unreachable",
        SocketError.AddressNotAvailable => "Address not available",
        _ => $"Network error: {error}",
    };

    /// <summary>Расшифровка причины A-ASSOCIATE-RJ (PS3.8 §9.3.4).</summary>
    /// <remarks>fo-dicom кодирует причину как (источник &lt;&lt; 4) | код, поэтому имена значений уникальны.</remarks>
    private static string DescribeRejectReason(DicomAssociationRejectedException rejected)
    {
        var text = rejected.RejectReason switch
        {
            DicomRejectReason.NoReasonGiven or DicomRejectReason.NoReasonGiven_ => "no reason given",
            DicomRejectReason.ApplicationContextNotSupported => "application context name not supported",
            DicomRejectReason.CallingAENotRecognized => "calling AE title not recognized",
            DicomRejectReason.CalledAENotRecognized => "called AE title not recognized",
            DicomRejectReason.ProtocolVersionNotSupported => "protocol version not supported",
            DicomRejectReason.TemporaryCongestion => "temporary congestion",
            DicomRejectReason.LocalLimitExceeded => "local limit exceeded",
            _ => $"reason code {(int)rejected.RejectReason & 0x0F}",
        };

        return rejected.RejectResult == DicomRejectResult.Transient ? $"{text} (transient)" : text;
    }

    private static T? FindInner<T>(Exception exception) where T : Exception
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is T match)
                return match;
            if (current is AggregateException aggregate && aggregate.InnerExceptions.Count > 0)
                return aggregate.InnerExceptions.Select(FindInner<T>).FirstOrDefault(e => e is not null);
        }

        return null;
    }
}
