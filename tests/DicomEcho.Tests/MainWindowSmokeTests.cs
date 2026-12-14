using Avalonia.Headless.XUnit;
using DicomEcho.ViewModels;
using DicomEcho.Views;

namespace DicomEcho.Tests;

public sealed class MainWindowSmokeTests
{
    [AvaloniaFact]
    public void MainWindow_Opens_WithVersionInTitle()
    {
        var window = new MainWindow { DataContext = new MainWindowViewModel() };

        window.Show();

        Assert.True(window.IsVisible);
        Assert.StartsWith("DicomEcho 2.", window.Title, StringComparison.Ordinal);
    }
}
