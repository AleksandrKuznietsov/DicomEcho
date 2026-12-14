using DicomEcho.Core.Internal;
using DicomEcho.Core.Validation;
using FellowOakDicom;
using FellowOakDicom.Network;
using FellowOakDicom.Network.Client;

namespace DicomEcho.Core;

/// <summary>Проверка DICOM-узла запросом C-ECHO через fo-dicom.</summary>
public sealed class EchoService(IDicomClientFactory clientFactory) : IEchoService
{
    public async Task<CheckResult> EchoAsync(EchoRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var result = new ResultBuilder();
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(request.Timeout);

        try
        {
            var host = InputValidator.NormalizeHost(request.Host);
            var callingAe = request.CallingAe.Trim(' ');
            var calledAe = request.CalledAe.Trim(' ');

            // Отдельное разрешение имени: понятная ошибка DNS и адреса в подробностях.
            await HostResolver.ResolveAsync(host, result, timeoutCts.Token).ConfigureAwait(false);

            var client = clientFactory.Create(host, request.Port, false, callingAe, calledAe);
            var timeoutMs = (int)Math.Clamp(request.Timeout.TotalMilliseconds, 1, int.MaxValue);
            client.ClientOptions.ConnectionTimeoutInMs = timeoutMs;
            client.ClientOptions.AssociationRequestTimeoutInMs = timeoutMs;
            client.ClientOptions.AssociationReleaseTimeoutInMs = Math.Min(timeoutMs, 5000);
            client.ClientOptions.AssociationLingerTimeoutInMs = 0;

            var verificationRejected = false;
            client.AssociationAccepted += (_, e) => verificationRejected = !DescribeAssociation(e.Association, result);

            DicomStatus? status = null;
            await client.AddRequestAsync(new DicomCEchoRequest
            {
                OnResponseReceived = (_, response) => status = response.Status,
            }).ConfigureAwait(false);

            result.Add($"Sending C-ECHO from {callingAe} to {calledAe} at {host}:{request.Port}");
            var send = client.SendAsync(timeoutCts.Token, DicomClientCancellationMode.ImmediatelyAbortAssociation);
            try
            {
                // Гарантированный выход по таймауту, даже если fo-dicom не реагирует на отмену.
                await send.WaitAsync(timeoutCts.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                ObserveExceptions(send);
                throw;
            }

            if (status is null)
            {
                timeoutCts.Token.ThrowIfCancellationRequested();
                return verificationRejected
                    ? result.Build(CheckOutcome.StatusFailure, "Verification service is not supported by the server")
                    : result.Build(CheckOutcome.Error, "No C-ECHO response received");
            }

            result.Add($"C-ECHO-RSP status: {status} (0x{status.Code:X4})");
            return status == DicomStatus.Success
                ? result.Build(CheckOutcome.Success, "C-ECHO succeeded")
                : result.Build(CheckOutcome.StatusFailure, $"C-ECHO failed: {status.Description}");
        }
        catch (Exception ex)
        {
            return FailureClassifier.Classify(ex, result, request.Timeout, cancellationToken, timeoutCts.Token);
        }
    }

    /// <summary>Добавляет параметры принятой ассоциации; возвращает false, если Verification не принят.</summary>
    private static bool DescribeAssociation(DicomAssociation association, ResultBuilder result)
    {
        result.Add($"Association accepted, max PDU length {association.MaximumPDULength}");

        if (!string.IsNullOrWhiteSpace(association.RemoteImplementationVersion) || association.RemoteImplementationClassUID is not null)
            result.Add($"Remote implementation: {association.RemoteImplementationVersion?.Trim()} {association.RemoteImplementationClassUID?.UID}".TrimEnd());

        var verification = association.PresentationContexts
            .FirstOrDefault(pc => pc.AbstractSyntax == DicomUID.Verification);

        if (verification is null || verification.Result != DicomPresentationContextResult.Accept)
        {
            result.Add($"Verification SOP Class not accepted: {verification?.GetResultDescription() ?? "no presentation context"}");
            return false;
        }

        result.Add($"Transfer syntax: {verification.AcceptedTransferSyntax?.UID.Name}");
        return true;
    }

    private static void ObserveExceptions(Task task) =>
        _ = task.ContinueWith(static t => _ = t.Exception, CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
}
