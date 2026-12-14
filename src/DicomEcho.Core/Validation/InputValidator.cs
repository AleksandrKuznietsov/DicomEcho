using System.Globalization;
using System.Net;

namespace DicomEcho.Core.Validation;

/// <summary>
/// Проверка полей ввода. Методы возвращают текст ошибки (на английском, для UI) или null.
/// </summary>
public static class InputValidator
{
    public const int MaxAeTitleLength = 16;
    public const int MinTimeoutSeconds = 1;
    public const int MaxTimeoutSeconds = 120;

    private const int MaxHostLength = 253;

    /// <summary>
    /// AE Title (VR AE, PS3.5 §6.2): до 16 символов базового набора (печатные ASCII) без «\»;
    /// ведущие и замыкающие пробелы незначимы, значение из одних пробелов недопустимо.
    /// </summary>
    public static string? ValidateAeTitle(string? value)
    {
        var trimmed = value?.Trim(' ') ?? string.Empty;
        if (trimmed.Length == 0)
            return "AE Title is required";
        if (trimmed.Length > MaxAeTitleLength)
            return $"AE Title must be at most {MaxAeTitleLength} characters";

        foreach (var c in trimmed)
        {
            if (c is < ' ' or > '~')
                return "AE Title may contain only printable ASCII characters";
            if (c == '\\')
                return "AE Title must not contain a backslash";
        }

        return null;
    }

    /// <summary>Имя хоста или IP-адрес (IPv4, IPv6, в том числе в квадратных скобках).</summary>
    public static string? ValidateHost(string? value)
    {
        var host = NormalizeHost(value);
        if (host.Length == 0)
            return "Host is required";
        if (host.Any(char.IsWhiteSpace))
            return "Host must not contain spaces";
        if (IPAddress.TryParse(host, out _))
            return null;
        if (host.Length > MaxHostLength || Uri.CheckHostName(host) != UriHostNameType.Dns)
            return "Enter a valid hostname or IP address";

        return null;
    }

    /// <summary>TCP-порт 1–65535.</summary>
    public static string? ValidatePort(string? value, out int port) =>
        ValidateInteger(value, 1, 65535, "Port", out port);

    /// <summary>Таймаут в секундах.</summary>
    public static string? ValidateTimeout(string? value, out int seconds) =>
        ValidateInteger(value, MinTimeoutSeconds, MaxTimeoutSeconds, "Timeout", out seconds);

    /// <summary>Убирает пробелы и квадратные скобки вокруг IPv6-адреса.</summary>
    public static string NormalizeHost(string? value)
    {
        var host = value?.Trim() ?? string.Empty;
        if (host.Length > 2 && host[0] == '[' && host[^1] == ']')
            host = host[1..^1];
        return host;
    }

    private static string? ValidateInteger(string? value, int min, int max, string name, out int result)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            result = 0;
            return $"{name} is required";
        }

        if (!int.TryParse(value.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out result) || result < min || result > max)
            return $"{name} must be a number from {min} to {max}";

        return null;
    }
}
