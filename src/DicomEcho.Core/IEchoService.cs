namespace DicomEcho.Core;

/// <summary>Проверка DICOM-узла запросом C-ECHO (Verification SOP Class).</summary>
public interface IEchoService
{
    /// <summary>Выполняет C-ECHO. Не бросает исключений: всё описано в результате.</summary>
    Task<CheckResult> EchoAsync(EchoRequest request, CancellationToken cancellationToken = default);
}
