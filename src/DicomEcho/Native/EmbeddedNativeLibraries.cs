using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace DicomEcho.Native;

/// <summary>
/// Распаковывает нативные библиотеки (сжатые gzip), встроенные в исполняемый файл при AOT-публикации
/// (см. build/EmbedNativeLibraries.targets), и подключает их до первого обращения к Avalonia.
/// </summary>
/// <remarks>
/// Библиотеки распаковываются в кэш пользователя, в каталог, имя которого — хэш их содержимого:
/// повторные запуски той же версии ничего не пишут, разные версии приложения не мешают друг другу.
/// В обычной (не AOT) сборке ресурсов нет, и метод ничего не делает.
/// </remarks>
internal static partial class EmbeddedNativeLibraries
{
    private const string ResourcePrefix = "native/";
    private const string ResourceSuffix = ".gz";

    // Имя библиотеки без расширения (как в DllImport/LibraryImport) -> дескриптор загруженной библиотеки.
    private static readonly Dictionary<string, IntPtr> s_handles = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Каталог, куда распакованы библиотеки, или null, если встроенных библиотек нет.</summary>
    public static string? ExtractionDirectory { get; private set; }

    public static void Initialize()
    {
        var assembly = typeof(EmbeddedNativeLibraries).Assembly;
        var resources = assembly.GetManifestResourceNames()
            .Where(n => n.StartsWith(ResourcePrefix, StringComparison.Ordinal) && n.EndsWith(ResourceSuffix, StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .ToArray();

        if (resources.Length == 0)
            return;

        var directory = Path.Combine(GetCacheRoot(), "DicomEcho", "native", ComputeContentHash(assembly, resources));
        Directory.CreateDirectory(directory);

        var paths = resources.Select(r => ExtractIfMissing(assembly, r, directory)).ToArray();

        if (OperatingSystem.IsWindows())
        {
            // Библиотеки, которые грузятся по имени через LoadLibrary (ANGLE в Avalonia.Win32),
            // найдутся в этом каталоге.
            SetDllDirectory(directory);
        }

        foreach (var path in paths.Where(IsNativeLibrary))
            s_handles[Path.GetFileNameWithoutExtension(path)] = NativeLibrary.Load(path);

        RegisterResolver(typeof(SkiaSharp.SKObject).Assembly);
        RegisterResolver(typeof(HarfBuzzSharp.Blob).Assembly);

        ExtractionDirectory = directory;
        DeleteOtherVersions(directory);
    }

    private static bool IsNativeLibrary(string path) =>
        Path.GetExtension(path).ToLowerInvariant() is ".dll" or ".so" or ".dylib";

    private static void RegisterResolver(Assembly assembly)
    {
        try
        {
            NativeLibrary.SetDllImportResolver(assembly, Resolve);
        }
        catch (InvalidOperationException)
        {
            // У сборки уже есть свой resolver. Библиотеки предзагружены, этого обычно достаточно.
        }
    }

    private static IntPtr Resolve(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
    {
        if (s_handles.TryGetValue(libraryName, out var handle) ||
            s_handles.TryGetValue(Path.GetFileNameWithoutExtension(libraryName), out handle))
        {
            return handle;
        }

        return IntPtr.Zero; // стандартный поиск
    }

    private static string GetCacheRoot()
    {
        if (OperatingSystem.IsWindows())
            return Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        var xdgCache = Environment.GetEnvironmentVariable("XDG_CACHE_HOME");
        if (!string.IsNullOrEmpty(xdgCache) && Path.IsPathRooted(xdgCache))
            return xdgCache;

        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".cache");
    }

    private static string ComputeContentHash(Assembly assembly, string[] resources)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[81920];

        foreach (var name in resources)
        {
            hash.AppendData(System.Text.Encoding.UTF8.GetBytes(name));
            using var stream = OpenResource(assembly, name);
            int read;
            while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
                hash.AppendData(buffer, 0, read);
        }

        return Convert.ToHexStringLower(hash.GetHashAndReset())[..16];
    }

    private static string ExtractIfMissing(Assembly assembly, string resourceName, string directory)
    {
        var path = Path.Combine(directory, resourceName[ResourcePrefix.Length..^ResourceSuffix.Length]);
        if (File.Exists(path))
            return path; // каталог адресуется хэшем, а файл появляется атомарно (см. ниже)

        // Пишем во временный файл и переименовываем: параллельный запуск не увидит недописанный файл.
        var tempPath = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };
            if (!OperatingSystem.IsWindows())
                options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

            using (var source = new GZipStream(OpenResource(assembly, resourceName), CompressionMode.Decompress))
            using (var target = new FileStream(tempPath, options))
            {
                source.CopyTo(target);
            }

            File.Move(tempPath, path, overwrite: false);
        }
        catch (IOException) when (File.Exists(path))
        {
            // Другой экземпляр приложения успел распаковать тот же файл.
        }
        finally
        {
            File.Delete(tempPath);
        }

        return path;
    }

    private static Stream OpenResource(Assembly assembly, string name) =>
        assembly.GetManifestResourceStream(name)
        ?? throw new InvalidOperationException($"Embedded resource '{name}' not found.");

    private static void DeleteOtherVersions(string currentDirectory)
    {
        var parent = Path.GetDirectoryName(currentDirectory);
        if (parent is null)
            return;

        foreach (var directory in Directory.EnumerateDirectories(parent))
        {
            if (string.Equals(directory, currentDirectory, StringComparison.OrdinalIgnoreCase))
                continue;

            try
            {
                Directory.Delete(directory, recursive: true);
            }
            catch (IOException) { } // библиотеки заняты другим запущенным экземпляром старой версии
            catch (UnauthorizedAccessException) { }
        }
    }

    [LibraryImport("kernel32.dll", EntryPoint = "SetDllDirectoryW", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetDllDirectory(string path);
}
