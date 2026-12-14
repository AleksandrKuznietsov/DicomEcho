using System.Runtime.InteropServices;
using Avalonia;
using DicomEcho.Native;

namespace DicomEcho;

internal static partial class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        // До первого обращения к Avalonia/SkiaSharp.
        EmbeddedNativeLibraries.Initialize();

        if (args.Length > 0 && args[0] == "--self-test")
        {
            // WinExe не имеет своей консоли: подключаемся к консоли родительского процесса,
            // чтобы вывод был виден при запуске из терминала (при перенаправлении вывода не нужно).
            if (OperatingSystem.IsWindows() && !Console.IsOutputRedirected)
                AttachConsole(AttachParentProcess);

            return SelfTest.Run(args[1..], Console.Out);
        }

        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    // Используется также визуальным дизайнером и headless-тестами.
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();

    private const int AttachParentProcess = -1;

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AttachConsole(int processId);
}
