using System.Text;
using FellowOakDicom;
using FellowOakDicom.Network;
using Microsoft.Extensions.Logging;

namespace DicomEcho.Core.Tests.Infrastructure;

/// <summary>Поведение тестового SCP (передаётся через userState сервера).</summary>
public sealed record TestScpBehavior
{
    /// <summary>Если задан, ассоциации с другим Called AE отклоняются (called AE title not recognized).</summary>
    public string? AcceptedCalledAe { get; init; }

    /// <summary>Отвечать на запрос ассоциации A-ABORT.</summary>
    public bool AbortOnAssociation { get; init; }

    /// <summary>Принять ассоциацию, но отклонить presentation context Verification.</summary>
    public bool RejectVerification { get; init; }

    /// <summary>Статус в ответе C-ECHO.</summary>
    public DicomStatus EchoStatus { get; init; } = DicomStatus.Success;
}

/// <summary>Настраиваемый SCP Verification для интеграционных тестов.</summary>
public sealed class TestScp(INetworkStream stream, Encoding fallbackEncoding, ILogger log, DicomServiceDependencies dependencies)
    : DicomService(stream, fallbackEncoding, log, dependencies), IDicomServiceProvider, IDicomCEchoProvider
{
    private TestScpBehavior Behavior => (TestScpBehavior)UserState!;

    public async Task OnReceiveAssociationRequestAsync(DicomAssociation association)
    {
        var behavior = Behavior;

        if (behavior.AbortOnAssociation)
        {
            await SendAbortAsync(DicomAbortSource.ServiceProvider, DicomAbortReason.NotSpecified);
            return;
        }

        if (behavior.AcceptedCalledAe is not null && association.CalledAE != behavior.AcceptedCalledAe)
        {
            await SendAssociationRejectAsync(DicomRejectResult.Permanent, DicomRejectSource.ServiceUser, DicomRejectReason.CalledAENotRecognized);
            return;
        }

        foreach (var context in association.PresentationContexts)
        {
            if (behavior.RejectVerification)
                context.SetResult(DicomPresentationContextResult.RejectAbstractSyntaxNotSupported);
            else
                context.AcceptTransferSyntaxes(DicomTransferSyntax.ExplicitVRLittleEndian, DicomTransferSyntax.ImplicitVRLittleEndian);
        }

        await SendAssociationAcceptAsync(association);
    }

    public Task OnReceiveAssociationReleaseRequestAsync() => SendAssociationReleaseResponseAsync();

    public void OnReceiveAbort(DicomAbortSource source, DicomAbortReason reason)
    {
    }

    public void OnConnectionClosed(Exception exception)
    {
    }

    public Task<DicomCEchoResponse> OnCEchoRequestAsync(DicomCEchoRequest request) =>
        Task.FromResult(new DicomCEchoResponse(request, Behavior.EchoStatus));
}
