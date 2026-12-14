using Avalonia.Data.Converters;
using Avalonia.Media;
using DicomEcho.ViewModels;

namespace DicomEcho.Converters;

public static class StatusConverters
{
    // Цвета подобраны так, чтобы читаться и в светлой, и в тёмной теме.
    private static readonly IBrush Running = new SolidColorBrush(Color.Parse("#2196F3"));
    private static readonly IBrush Success = new SolidColorBrush(Color.Parse("#2E9E44"));
    private static readonly IBrush Warning = new SolidColorBrush(Color.Parse("#E08A00"));
    private static readonly IBrush Error = new SolidColorBrush(Color.Parse("#D93B3B"));
    private static readonly IBrush Neutral = new SolidColorBrush(Color.Parse("#8A8A8A"));

    /// <summary>Цвет индикатора статуса.</summary>
    public static readonly FuncValueConverter<StatusKind, IBrush> ToBrush = new(kind => kind switch
    {
        StatusKind.Running => Running,
        StatusKind.Success => Success,
        StatusKind.Warning => Warning,
        StatusKind.Error => Error,
        _ => Neutral,
    });
}
