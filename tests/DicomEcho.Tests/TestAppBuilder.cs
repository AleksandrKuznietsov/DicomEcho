using Avalonia;
using Avalonia.Headless;

[assembly: AvaloniaTestApplication(typeof(DicomEcho.Tests.TestAppBuilder))]

namespace DicomEcho.Tests;

public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
}
