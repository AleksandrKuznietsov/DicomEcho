namespace DicomEcho.Core;

/// <summary>Проверка доступности TCP-порта DICOM-узла.</summary>
public interface IPingService
{
    /// <summary>Устанавливает TCP-соединение с host:port. Не бросает исключений: всё описано в результате.</summary>
    Task<CheckResult> PingAsync(PingRequest request, CancellationToken cancellationToken = default);
}
