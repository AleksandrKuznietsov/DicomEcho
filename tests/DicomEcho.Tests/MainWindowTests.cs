using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DicomEcho.Core;
using DicomEcho.ViewModels;
using DicomEcho.Views;

namespace DicomEcho.Tests;

public sealed class MainWindowTests
{
    private readonly FakeCheckService _service = new();
    private readonly FakeSettingsStore _settings = new();

    private (MainWindow Window, MainWindowViewModel ViewModel) Open()
    {
        var vm = new MainWindowViewModel(_service, _service, new FakeClipboard(), _settings);
        var window = new MainWindow { DataContext = vm };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, vm);
    }

    private static void Fill(MainWindow window)
    {
        window.FindControl<TextBox>("CallingAeBox")!.Text = "DICOMECHO";
        window.FindControl<TextBox>("CalledAeBox")!.Text = "PACS";
        window.FindControl<TextBox>("HostBox")!.Text = "pacs.local";
        window.FindControl<TextBox>("PortBox")!.Text = "104";
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Opens_WithTitle_AndFocusOnFirstEmptyField()
    {
        var (window, _) = Open();

        Assert.True(window.IsVisible);
        Assert.StartsWith("DicomEcho 2.", window.Title, StringComparison.Ordinal);
        Assert.True(window.FindControl<TextBox>("CallingAeBox")!.IsFocused);
        Assert.False(window.FindControl<Button>("EchoButton")!.IsEffectivelyEnabled);
    }

    [AvaloniaFact]
    public void TypedValues_ReachViewModel_AndEnableButtons()
    {
        var (window, vm) = Open();

        Fill(window);

        Assert.Equal("pacs.local", vm.Host);
        Assert.True(window.FindControl<Button>("PingButton")!.IsEffectivelyEnabled);
        Assert.True(window.FindControl<Button>("EchoButton")!.IsEffectivelyEnabled);
    }

    [AvaloniaFact]
    public void InvalidPort_ShowsValidationErrorOnTextBox()
    {
        var (window, _) = Open();
        var port = window.FindControl<TextBox>("PortBox")!;

        port.Text = "99999";
        Dispatcher.UIThread.RunJobs();

        Assert.True(DataValidationErrors.GetHasErrors(port));
    }

    [AvaloniaFact]
    public async Task Enter_RunsEcho_AndShowsResult()
    {
        _service.Handler = _ => Task.FromResult(FakeCheckService.Result(CheckOutcome.Success, "C-ECHO succeeded", "Association accepted"));
        var (window, vm) = Open();
        Fill(window);
        window.FindControl<TextBox>("PortBox")!.Focus();

        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        await vm.CurrentCheck;
        Dispatcher.UIThread.RunJobs();

        Assert.NotNull(_service.LastEcho);
        Assert.Equal("Echo: C-ECHO succeeded", window.FindControl<SelectableTextBlock>("StatusTextBlock")!.Text);
        Assert.Equal("Association accepted", window.FindControl<SelectableTextBlock>("DetailsTextBlock")!.Text);
    }

    [AvaloniaFact]
    public async Task Escape_CancelsRunningCheck()
    {
        _service.Handler = FakeCheckService.WaitForCancellation;
        var (window, vm) = Open();
        Fill(window);

        window.FindControl<Button>("PingButton")!.Command!.Execute(null);
        Assert.Equal("Cancel", window.FindControl<Button>("PingButton")!.Content);

        window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        await vm.CurrentCheck;

        Assert.Equal(StatusKind.Cancelled, vm.StatusKind);
    }

    [AvaloniaFact]
    public void Closing_SavesSettings()
    {
        var (window, _) = Open();
        window.FindControl<TextBox>("HostBox")!.Text = "pacs.local";
        Dispatcher.UIThread.RunJobs();

        window.Close();

        Assert.Equal("pacs.local", _settings.Saved?.Host);
    }

    /// <summary>
    /// Снимки окна в PNG для визуальной проверки: задайте DICOMECHO_SCREENSHOT_DIR.
    /// Без переменной тест проверяет только, что кадр отрисовывается.
    /// </summary>
    [AvaloniaFact]
    public async Task RendersFrames()
    {
        var directory = Environment.GetEnvironmentVariable("DICOMECHO_SCREENSHOT_DIR");
        var (window, vm) = Open();

        Save(window, directory, "1-empty.png");

        Fill(window);
        _service.Handler = _ => Task.FromResult(new CheckResult(CheckOutcome.Success, TimeSpan.FromMilliseconds(84), "C-ECHO succeeded",
        [
            "pacs.local resolves to 192.168.1.20",
            "Sending C-ECHO from DICOMECHO to PACS at pacs.local:104",
            "Association accepted, max PDU length 16384",
            "Remote implementation: OFFIS_DCMTK_369 1.2.276.0.7230010.3.0.3.6.9",
            "Transfer syntax: Implicit VR Little Endian: Default Transfer Syntax for DICOM",
            "C-ECHO-RSP status: Success (0x0000)",
        ]));
        vm.EchoCommand.Execute(null);
        await vm.CurrentCheck;
        window.GetVisualDescendants().OfType<Expander>().Single().IsExpanded = true;
        Dispatcher.UIThread.RunJobs();
        Save(window, directory, "2-success.png");

        _service.Handler = _ => Task.FromResult(new CheckResult(CheckOutcome.AssociationRejected, TimeSpan.FromMilliseconds(31),
            "Association rejected: called AE title not recognized",
            ["A-ASSOCIATE-RJ: result Permanent, source ServiceUser, reason CalledAENotRecognized"]));
        window.FindControl<TextBox>("PortBox")!.Text = "0";
        window.FindControl<TextBox>("PortBox")!.Text = "104";
        window.FindControl<TextBox>("CalledAeBox")!.Text = "";
        Dispatcher.UIThread.RunJobs();
        Save(window, directory, "3-validation.png");

        window.FindControl<TextBox>("CalledAeBox")!.Text = "WRONG";
        vm.EchoCommand.Execute(null);
        await vm.CurrentCheck;
        Dispatcher.UIThread.RunJobs();
        Save(window, directory, "4-rejected.png");
    }

    private static void Save(MainWindow window, string? directory, string name)
    {
        var frame = window.CaptureRenderedFrame();
        Assert.NotNull(frame);
        if (directory is null)
            return;

        Directory.CreateDirectory(directory);
        frame.Save(Path.Combine(directory, name), PngBitmapEncoderOptions.Default);
    }
}
