namespace DicomEcho.ViewModels;

/// <summary>Состояние строки статуса (определяет цвет индикатора).</summary>
public enum StatusKind
{
    None,
    Running,
    Success,
    Warning,
    Error,
    Cancelled,
}

/// <summary>Вид проверки.</summary>
public enum CheckKind
{
    Ping,
    Echo,
}
