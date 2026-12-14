namespace DicomEcho.Services;

/// <summary>Буфер обмена (абстракция, чтобы ViewModel не зависела от Avalonia).</summary>
public interface IClipboardService
{
    Task SetTextAsync(string text);
}
