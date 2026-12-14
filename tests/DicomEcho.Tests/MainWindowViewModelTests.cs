using DicomEcho.Core;
using DicomEcho.Core.Settings;
using DicomEcho.ViewModels;

namespace DicomEcho.Tests;

public sealed class MainWindowViewModelTests
{
    private readonly FakeCheckService _service = new();
    private readonly FakeClipboard _clipboard = new();
    private FakeSettingsStore _settings = new();

    private MainWindowViewModel CreateViewModel() => new(_service, _service, _clipboard, _settings);

    private MainWindowViewModel CreateFilled()
    {
        var vm = CreateViewModel();
        vm.CallingAe = "DICOMECHO";
        vm.CalledAe = "PACS";
        vm.Host = "pacs.local";
        vm.Port = "104";
        return vm;
    }

    [Fact]
    public void New_HasEmptyFields_NoVisibleErrors_CommandsDisabled()
    {
        var vm = CreateViewModel();

        Assert.Equal("", vm.Host);
        Assert.Equal("10", vm.TimeoutSeconds);
        Assert.False(vm.HasErrors);
        Assert.False(vm.PingCommand.CanExecute(null));
        Assert.False(vm.EchoCommand.CanExecute(null));
        Assert.False(vm.HasStatus);
        Assert.StartsWith("DicomEcho 2.", vm.Title, StringComparison.Ordinal);
        Assert.EndsWith(" — (C) Alieksandr Kuznietsov, 2026", vm.Title, StringComparison.Ordinal);
    }

    [Fact]
    public void HostAndPort_EnablePingOnly()
    {
        var vm = CreateViewModel();
        vm.Host = "pacs.local";
        vm.Port = "104";

        Assert.True(vm.PingCommand.CanExecute(null));
        Assert.False(vm.EchoCommand.CanExecute(null));
        Assert.False(vm.HasErrors); // AE-поля ещё не редактировались
    }

    [Fact]
    public void AllFields_EnableBothCommands()
    {
        var vm = CreateFilled();

        Assert.True(vm.PingCommand.CanExecute(null));
        Assert.True(vm.EchoCommand.CanExecute(null));
    }

    [Theory]
    [InlineData(nameof(MainWindowViewModel.Port), "0")]
    [InlineData(nameof(MainWindowViewModel.Host), "bad host")]
    [InlineData(nameof(MainWindowViewModel.CalledAe), "BAD\\AE")]
    [InlineData(nameof(MainWindowViewModel.TimeoutSeconds), "500")]
    public void InvalidValue_ShowsErrorAndDisablesEcho(string property, string value)
    {
        var vm = CreateFilled();

        typeof(MainWindowViewModel).GetProperty(property)!.SetValue(vm, value);

        Assert.True(vm.HasErrors);
        Assert.Single(vm.GetErrors(property).Cast<string>());
        Assert.False(vm.EchoCommand.CanExecute(null));
    }

    [Fact]
    public void ClearedField_ShowsRequiredError()
    {
        var vm = CreateFilled();
        vm.Host = "";

        Assert.Equal("Host is required", vm.GetErrors(nameof(vm.Host)).Cast<string>().Single());
    }

    [Fact]
    public async Task Echo_SendsNormalizedRequest()
    {
        var vm = CreateFilled();
        vm.CallingAe = " ME ";
        vm.Host = " [::1] ";
        vm.TimeoutSeconds = "3";

        vm.EchoCommand.Execute(null);
        await vm.CurrentCheck;

        Assert.Equal(new EchoRequest("ME", "PACS", "::1", 104, TimeSpan.FromSeconds(3)), _service.LastEcho);
    }

    [Fact]
    public async Task Ping_SendsHostPortAndTimeout()
    {
        var vm = CreateFilled();

        vm.PingCommand.Execute(null);
        await vm.CurrentCheck;

        Assert.Equal(new PingRequest("pacs.local", 104, TimeSpan.FromSeconds(10)), _service.LastPing);
        Assert.Null(_service.LastEcho);
    }

    [Fact]
    public async Task Echo_Success_ShowsStatusElapsedAndDetails()
    {
        var vm = CreateFilled();

        vm.EchoCommand.Execute(null);
        await vm.CurrentCheck;

        Assert.Equal(StatusKind.Success, vm.StatusKind);
        Assert.Equal("Echo: ok", vm.StatusText);
        Assert.Equal("42 ms", vm.ElapsedText);
        Assert.Equal($"detail 1{Environment.NewLine}detail 2", vm.Details);
        Assert.True(vm.HasDetails);
        Assert.False(vm.IsBusy);
    }

    [Theory]
    [InlineData(CheckOutcome.Success, StatusKind.Success)]
    [InlineData(CheckOutcome.StatusFailure, StatusKind.Warning)]
    [InlineData(CheckOutcome.AssociationRejected, StatusKind.Error)]
    [InlineData(CheckOutcome.AssociationAborted, StatusKind.Error)]
    [InlineData(CheckOutcome.NetworkError, StatusKind.Error)]
    [InlineData(CheckOutcome.Timeout, StatusKind.Error)]
    [InlineData(CheckOutcome.Error, StatusKind.Error)]
    [InlineData(CheckOutcome.Cancelled, StatusKind.Cancelled)]
    public async Task Outcome_MapsToStatusKind(CheckOutcome outcome, StatusKind expected)
    {
        _service.Handler = _ => Task.FromResult(FakeCheckService.Result(outcome));
        var vm = CreateFilled();

        vm.PingCommand.Execute(null);
        await vm.CurrentCheck;

        Assert.Equal(expected, vm.StatusKind);
    }

    [Fact]
    public async Task WhileRunning_ButtonBecomesCancel_AndSecondClickCancels()
    {
        _service.Handler = FakeCheckService.WaitForCancellation;
        var vm = CreateFilled();

        vm.EchoCommand.Execute(null);

        Assert.True(vm.IsBusy);
        Assert.Equal(StatusKind.Running, vm.StatusKind);
        Assert.Equal("Cancel", vm.EchoButtonText);
        Assert.Equal("Ping", vm.PingButtonText);
        Assert.True(vm.EchoCommand.CanExecute(null));   // кнопка активна: это «Cancel»
        Assert.False(vm.PingCommand.CanExecute(null));  // вторая проверка заблокирована

        vm.EchoCommand.Execute(null);
        await vm.CurrentCheck;

        Assert.False(vm.IsBusy);
        Assert.Equal(StatusKind.Cancelled, vm.StatusKind);
        Assert.Equal("Echo", vm.EchoButtonText);
        Assert.Equal("", vm.ElapsedText);
        Assert.Equal(1, _service.Calls);
    }

    [Fact]
    public async Task CancelCommand_CancelsRunningCheck()
    {
        _service.Handler = FakeCheckService.WaitForCancellation;
        var vm = CreateFilled();
        Assert.False(vm.CancelCommand.CanExecute(null));

        vm.PingCommand.Execute(null);
        Assert.True(vm.CancelCommand.CanExecute(null));
        vm.CancelCommand.Execute(null);
        await vm.CurrentCheck;

        Assert.Equal(StatusKind.Cancelled, vm.StatusKind);
    }

    [Fact]
    public async Task ServiceThrows_ShowsError()
    {
        _service.Handler = _ => throw new InvalidOperationException("boom");
        var vm = CreateFilled();

        vm.EchoCommand.Execute(null);
        await vm.CurrentCheck;

        Assert.Equal(StatusKind.Error, vm.StatusKind);
        Assert.Equal("Echo: boom", vm.StatusText);
        Assert.False(vm.IsBusy);
    }

    [Fact]
    public async Task Copy_PutsReportOnClipboard()
    {
        var vm = CreateFilled();
        Assert.False(vm.CopyCommand.CanExecute(null));

        vm.EchoCommand.Execute(null);
        await vm.CurrentCheck;
        await vm.CopyCommand.ExecuteAsync(null);

        Assert.NotNull(_clipboard.Text);
        Assert.Contains("Echo", _clipboard.Text, StringComparison.Ordinal);
        Assert.Contains("Calling AE: DICOMECHO", _clipboard.Text, StringComparison.Ordinal);
        Assert.Contains("Called AE:  PACS", _clipboard.Text, StringComparison.Ordinal);
        Assert.Contains("Host:       pacs.local:104", _clipboard.Text, StringComparison.Ordinal);
        Assert.Contains("Result:     Success: ok (42 ms)", _clipboard.Text, StringComparison.Ordinal);
        Assert.Contains("  detail 2", _clipboard.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PingReport_OmitsAeTitles()
    {
        var vm = CreateFilled();

        vm.PingCommand.Execute(null);
        await vm.CurrentCheck;
        await vm.CopyCommand.ExecuteAsync(null);

        Assert.DoesNotContain("Calling AE", _clipboard.Text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(5, "5 ms")]
    [InlineData(999, "999 ms")]
    [InlineData(1000, "1.0 s")]
    [InlineData(12345, "12.3 s")]
    public void FormatElapsed(int milliseconds, string expected) =>
        Assert.Equal(expected, MainWindowViewModel.FormatElapsed(TimeSpan.FromMilliseconds(milliseconds)));

    [Fact]
    public void SavedSettings_AreLoaded_WithoutErrorsForEmptyFields()
    {
        _settings = new FakeSettingsStore(new AppSettings { CallingAe = "ME", Host = "pacs.local", Port = "104", TimeoutSeconds = "20" });

        var vm = CreateViewModel();

        Assert.Equal("ME", vm.CallingAe);
        Assert.Equal("", vm.CalledAe);
        Assert.Equal("pacs.local", vm.Host);
        Assert.Equal("104", vm.Port);
        Assert.Equal("20", vm.TimeoutSeconds);
        Assert.False(vm.HasErrors); // пустой Called AE не подсвечивается
        Assert.True(vm.PingCommand.CanExecute(null));
        Assert.False(vm.EchoCommand.CanExecute(null));
    }

    [Fact]
    public void InvalidSavedValue_IsShownAsError()
    {
        _settings = new FakeSettingsStore(new AppSettings { Host = "pacs.local", Port = "70000" });

        var vm = CreateViewModel();

        Assert.Single(vm.GetErrors(nameof(vm.Port)).Cast<string>());
        Assert.False(vm.PingCommand.CanExecute(null));
    }

    [Fact]
    public async Task CompletedCheck_SavesSettings()
    {
        var vm = CreateFilled();
        Assert.Equal(0, _settings.SaveCount);

        vm.PingCommand.Execute(null);
        await vm.CurrentCheck;

        Assert.Equal(1, _settings.SaveCount);
        Assert.Equal(new AppSettings { CallingAe = "DICOMECHO", CalledAe = "PACS", Host = "pacs.local", Port = "104", TimeoutSeconds = "10" }, _settings.Saved);
    }

    [Fact]
    public void SaveSettings_SavesValuesAsTyped()
    {
        var vm = CreateViewModel();
        vm.Host = " pacs ";
        vm.Port = "abc";

        vm.SaveSettings();

        Assert.Equal(" pacs ", _settings.Saved!.Host);
        Assert.Equal("abc", _settings.Saved.Port);
    }
}
