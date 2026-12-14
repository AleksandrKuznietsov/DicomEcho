using DicomEcho.Core.Settings;

namespace DicomEcho.Core.Tests;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "DicomEchoTests", Guid.NewGuid().ToString("N"));

    private string FilePath => Path.Combine(_directory, "nested", "settings.json");

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public void Save_ThenLoad_RoundTrips_AndCreatesDirectory()
    {
        var store = new SettingsStore(FilePath);
        var settings = new AppSettings { CallingAe = "ME", CalledAe = "PACS", Host = "pacs.local", Port = "11112", TimeoutSeconds = "30" };

        Assert.True(store.Save(settings));

        Assert.Equal(settings, store.Load());
        Assert.Single(Directory.GetFiles(Path.GetDirectoryName(FilePath)!)); // временный файл не остался
    }

    [Fact]
    public void Save_WritesReadableCamelCaseJson()
    {
        var store = new SettingsStore(FilePath);

        store.Save(new AppSettings { Host = "pacs.local" });

        var json = File.ReadAllText(FilePath);
        Assert.Contains("\"host\": \"pacs.local\"", json, StringComparison.Ordinal);
        Assert.Contains("\"timeoutSeconds\": \"10\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Save_OverwritesExistingFile()
    {
        var store = new SettingsStore(FilePath);
        store.Save(new AppSettings { Host = "old" });

        store.Save(new AppSettings { Host = "new" });

        Assert.Equal("new", store.Load()!.Host);
    }

    [Fact]
    public void Load_MissingFile_ReturnsNull() =>
        Assert.Null(new SettingsStore(FilePath).Load());

    [Theory]
    [InlineData("")]
    [InlineData("{ not json")]
    [InlineData("[1, 2, 3]")]
    [InlineData("{\"host\": 42}")]
    public void Load_CorruptFile_ReturnsNull(string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, content);

        Assert.Null(new SettingsStore(FilePath).Load());
    }

    [Fact]
    public void Load_PartialOrNullValues_UsesDefaults()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, """{ "host": "pacs.local", "calledAe": null, "timeoutSeconds": "", "unknown": true }""");

        var settings = new SettingsStore(FilePath).Load();

        Assert.Equal(new AppSettings { Host = "pacs.local" }, settings);
    }

    [Fact]
    public void Save_ToUnwritableLocation_ReturnsFalse()
    {
        // Каталог на месте файла: записать файл с таким именем нельзя.
        Directory.CreateDirectory(FilePath);

        Assert.False(new SettingsStore(FilePath).Save(new AppSettings()));
    }

    [Fact]
    public void DefaultFilePath_IsInUserConfigDirectory()
    {
        if (Environment.GetEnvironmentVariable(SettingsStore.PathEnvironmentVariable) is { Length: > 0 })
            return; // путь переопределён окружением

        var path = SettingsStore.DefaultFilePath;

        Assert.EndsWith(Path.Combine("DicomEcho", "settings.json"), path, StringComparison.Ordinal);
        Assert.True(Path.IsPathRooted(path));
    }

    [Fact]
    public void DefaultFilePath_UsesEnvironmentOverride()
    {
        var previous = Environment.GetEnvironmentVariable(SettingsStore.PathEnvironmentVariable);
        try
        {
            Environment.SetEnvironmentVariable(SettingsStore.PathEnvironmentVariable, FilePath);

            Assert.Equal(Path.GetFullPath(FilePath), SettingsStore.DefaultFilePath);
        }
        finally
        {
            Environment.SetEnvironmentVariable(SettingsStore.PathEnvironmentVariable, previous);
        }
    }
}
