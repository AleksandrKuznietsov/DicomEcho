using System.Text.Json;
using System.Text.Json.Serialization;

namespace DicomEcho.Core.Settings;

/// <summary>Хранение настроек в JSON-файле.</summary>
public sealed class SettingsStore(string filePath) : ISettingsStore
{
    /// <summary>Переменная окружения с путём к файлу настроек (для отладки и тестов).</summary>
    public const string PathEnvironmentVariable = "DICOMECHO_SETTINGS";

    /// <summary>
    /// Путь из <see cref="PathEnvironmentVariable"/>, если задан; иначе
    /// Windows: %APPDATA%\DicomEcho\settings.json; Linux: $XDG_CONFIG_HOME/DicomEcho/settings.json
    /// (по умолчанию ~/.config/DicomEcho/settings.json).
    /// </summary>
    public static string DefaultFilePath =>
        Environment.GetEnvironmentVariable(PathEnvironmentVariable) is { Length: > 0 } customPath
            ? Path.GetFullPath(customPath)
            : Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify),
                "DicomEcho",
                "settings.json");

    public string FilePath => filePath;

    public AppSettings? Load()
    {
        try
        {
            if (!File.Exists(filePath))
                return null;

            using var stream = File.OpenRead(filePath);
            return JsonSerializer.Deserialize(stream, SettingsJsonContext.Default.AppSettings)?.Normalize();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return null; // повреждённый или недоступный файл: начинаем с пустой формы
        }
    }

    public bool Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var tempPath = $"{filePath}.{Guid.NewGuid():N}.tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(filePath))!);

            // Временный файл + переименование: при сбое старый файл остаётся целым.
            using (var stream = File.Create(tempPath))
                JsonSerializer.Serialize(stream, settings, SettingsJsonContext.Default.AppSettings);

            File.Move(tempPath, filePath, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            TryDelete(tempPath);
            return false;
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }
}

[JsonSourceGenerationOptions(WriteIndented = true, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(AppSettings))]
internal sealed partial class SettingsJsonContext : JsonSerializerContext;
