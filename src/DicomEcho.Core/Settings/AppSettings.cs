namespace DicomEcho.Core.Settings;

/// <summary>Значения полей формы, сохраняемые между запусками (в том виде, как их ввёл пользователь).</summary>
public sealed record AppSettings
{
    public const string DefaultTimeoutSeconds = "10";

    public string CallingAe { get; init; } = string.Empty;

    public string CalledAe { get; init; } = string.Empty;

    public string Host { get; init; } = string.Empty;

    public string Port { get; init; } = string.Empty;

    public string TimeoutSeconds { get; init; } = DefaultTimeoutSeconds;

    /// <summary>Заменяет null (например, «"host": null» в файле) значениями по умолчанию.</summary>
    internal AppSettings Normalize() => this with
    {
        CallingAe = CallingAe ?? string.Empty,
        CalledAe = CalledAe ?? string.Empty,
        Host = Host ?? string.Empty,
        Port = Port ?? string.Empty,
        TimeoutSeconds = string.IsNullOrWhiteSpace(TimeoutSeconds) ? DefaultTimeoutSeconds : TimeoutSeconds,
    };
}
