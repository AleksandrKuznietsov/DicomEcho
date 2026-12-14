using Avalonia;
using Avalonia.Headless;

[assembly: AvaloniaTestApplication(typeof(DicomEcho.Tests.TestAppBuilder))]

namespace DicomEcho.Tests;

public static class TestAppBuilder
{
    // Отрисовка через Skia: можно снимать кадры окна (CaptureRenderedFrame).
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UseSkia()
            .WithInterFont()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}
