using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using DicomEcho.Core;
using DicomEcho.Services;
using DicomEcho.ViewModels;
using DicomEcho.Views;
using Microsoft.Extensions.DependencyInjection;

namespace DicomEcho;

public sealed partial class App : Application
{
    public IServiceProvider Services { get; private set; } = null!;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        Services = ConfigureServices();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = Services.GetRequiredService<MainWindowViewModel>(),
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static Avalonia.Controls.Window? GetMainWindow() =>
        (Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;

    private static ServiceProvider ConfigureServices()
    {
        var services = new ServiceCollection();
        services.AddDicomEchoCore();
        services.AddSingleton<IClipboardService>(_ => new AvaloniaClipboardService(GetMainWindow));
        services.AddTransient<MainWindowViewModel>();
        return services.BuildDicomEchoServiceProvider();
    }
}
