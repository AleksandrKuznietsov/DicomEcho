using Avalonia.Controls;
using Avalonia.Input.Platform;

namespace DicomEcho.Services;

/// <summary>Буфер обмена через TopLevel (окно) Avalonia.</summary>
public sealed class AvaloniaClipboardService(Func<TopLevel?> topLevelProvider) : IClipboardService
{
    public async Task SetTextAsync(string text)
    {
        if (topLevelProvider()?.Clipboard is { } clipboard)
            await clipboard.SetTextAsync(text);
    }
}
