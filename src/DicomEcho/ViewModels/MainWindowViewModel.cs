using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DicomEcho.Core;
using DicomEcho.Core.Settings;
using DicomEcho.Core.Validation;
using DicomEcho.Services;

namespace DicomEcho.ViewModels;

public sealed partial class MainWindowViewModel : ViewModelBase
{
    private static readonly string AppVersion =
        typeof(MainWindowViewModel).Assembly.GetName().Version?.ToString(3) ?? "?";

    private readonly IPingService _pingService;
    private readonly IEchoService _echoService;
    private readonly IClipboardService _clipboard;
    private readonly ISettingsStore _settingsStore;

    // Ошибки показываются только для полей, которые пользователь уже редактировал:
    // при первом запуске пустые поля с подсказками не должны «краснеть».
    private readonly HashSet<string> _touched = new(StringComparer.Ordinal);

    private CancellationTokenSource? _cts;
    private bool _canPing;
    private bool _canEcho;
    private int _port;
    private int _timeoutSeconds;
    private string _copyText = string.Empty;
    private bool _loadingSettings;

    public MainWindowViewModel(
        IPingService pingService,
        IEchoService echoService,
        IClipboardService clipboard,
        ISettingsStore settingsStore)
    {
        _pingService = pingService;
        _echoService = echoService;
        _clipboard = clipboard;
        _settingsStore = settingsStore;

        if (settingsStore.Load() is { } settings)
            Apply(settings);

        Validate();
    }

    public string Title { get; } = $"DicomEcho {AppVersion} — {Author}";

    internal const string Author = "(C) Alieksandr Kuznietsov, 2026";

    [ObservableProperty]
    public partial string CallingAe { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CalledAe { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Host { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Port { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TimeoutSeconds { get; set; } = AppSettings.DefaultTimeoutSeconds;

    /// <summary>Выполняемая проверка или null.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBusy), nameof(PingButtonText), nameof(EchoButtonText))]
    [NotifyCanExecuteChangedFor(nameof(PingCommand), nameof(EchoCommand), nameof(CancelCommand))]
    public partial CheckKind? RunningCheck { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStatus))]
    public partial StatusKind StatusKind { get; private set; }

    [ObservableProperty]
    public partial string StatusText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string ElapsedText { get; private set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDetails))]
    [NotifyCanExecuteChangedFor(nameof(CopyCommand))]
    public partial string Details { get; private set; } = string.Empty;

    public bool IsBusy => RunningCheck is not null;

    public bool HasStatus => StatusKind != StatusKind.None;

    public bool HasDetails => Details.Length > 0;

    public string PingButtonText => RunningCheck == CheckKind.Ping ? "Cancel" : "Ping";

    public string EchoButtonText => RunningCheck == CheckKind.Echo ? "Cancel" : "Echo";

    /// <summary>Текущая проверка (для тестов).</summary>
    internal Task CurrentCheck { get; private set; } = Task.CompletedTask;

    partial void OnCallingAeChanged(string value) => Touch(nameof(CallingAe));

    partial void OnCalledAeChanged(string value) => Touch(nameof(CalledAe));

    partial void OnHostChanged(string value) => Touch(nameof(Host));

    partial void OnPortChanged(string value) => Touch(nameof(Port));

    partial void OnTimeoutSecondsChanged(string value) => Touch(nameof(TimeoutSeconds));

    /// <summary>Ping, а во время выполнения Ping — его отмена.</summary>
    /// <summary>Сохраняет значения полей (после проверки и при закрытии окна).</summary>
    public void SaveSettings() => _settingsStore.Save(new AppSettings
    {
        CallingAe = CallingAe,
        CalledAe = CalledAe,
        Host = Host,
        Port = Port,
        TimeoutSeconds = TimeoutSeconds,
    });

    [RelayCommand(CanExecute = nameof(CanPing))]
    private void Ping() => StartOrCancel(CheckKind.Ping);

    /// <summary>Echo, а во время выполнения Echo — его отмена.</summary>
    [RelayCommand(CanExecute = nameof(CanEcho))]
    private void Echo() => StartOrCancel(CheckKind.Echo);

    [RelayCommand(CanExecute = nameof(IsBusy))]
    private void Cancel() => _cts?.Cancel();

    [RelayCommand(CanExecute = nameof(HasDetails))]
    private Task CopyAsync() => _clipboard.SetTextAsync(_copyText);

    private bool CanPing() => RunningCheck == CheckKind.Ping || (RunningCheck is null && _canPing);

    private bool CanEcho() => RunningCheck == CheckKind.Echo || (RunningCheck is null && _canEcho);

    private void StartOrCancel(CheckKind kind)
    {
        if (RunningCheck == kind)
            Cancel();
        else if (RunningCheck is null)
            CurrentCheck = RunCheckAsync(kind);
    }

    private async Task RunCheckAsync(CheckKind kind)
    {
        var host = InputValidator.NormalizeHost(Host);
        var callingAe = CallingAe.Trim();
        var calledAe = CalledAe.Trim();
        var timeout = TimeSpan.FromSeconds(_timeoutSeconds);

        using var cts = new CancellationTokenSource();
        _cts = cts;
        RunningCheck = kind;
        StatusKind = StatusKind.Running;
        StatusText = kind == CheckKind.Ping
            ? $"Connecting to {host}:{_port}…"
            : $"Sending C-ECHO to {calledAe} at {host}:{_port}…";
        ElapsedText = string.Empty;
        Details = string.Empty;

        CheckResult result;
        try
        {
            result = kind == CheckKind.Ping
                ? await _pingService.PingAsync(new PingRequest(host, _port, timeout), cts.Token)
                : await _echoService.EchoAsync(new EchoRequest(callingAe, calledAe, host, _port, timeout), cts.Token);
        }
        catch (Exception ex)
        {
            // Сервисы не бросают исключений; это страховка от непредвиденного.
            result = new CheckResult(CheckOutcome.Error, TimeSpan.Zero, ex.Message, [ex.ToString()]);
        }
        finally
        {
            _cts = null;
            RunningCheck = null;
        }

        StatusKind = ToStatusKind(result.Outcome);
        StatusText = $"{kind}: {result.Summary}";
        ElapsedText = result.Outcome == CheckOutcome.Cancelled ? string.Empty : FormatElapsed(result.Elapsed);
        _copyText = BuildReport(kind, callingAe, calledAe, host, result);
        Details = string.Join(Environment.NewLine, result.Details);

        SaveSettings();
    }

    /// <summary>
    /// Подставляет сохранённые значения. Непустые поля считаются отредактированными:
    /// если в файле окажется недопустимое значение, ошибка будет видна сразу.
    /// </summary>
    private void Apply(AppSettings settings)
    {
        _loadingSettings = true;
        try
        {
            CallingAe = settings.CallingAe;
            CalledAe = settings.CalledAe;
            Host = settings.Host;
            Port = settings.Port;
            TimeoutSeconds = settings.TimeoutSeconds;
        }
        finally
        {
            _loadingSettings = false;
        }

        foreach (var (name, value) in new[]
        {
            (nameof(CallingAe), CallingAe), (nameof(CalledAe), CalledAe), (nameof(Host), Host),
            (nameof(Port), Port), (nameof(TimeoutSeconds), TimeoutSeconds),
        })
        {
            if (!string.IsNullOrEmpty(value))
                _touched.Add(name);
        }
    }

    private void Touch(string propertyName)
    {
        if (_loadingSettings)
            return;

        _touched.Add(propertyName);
        Validate();
    }

    private void Validate()
    {
        var callingError = InputValidator.ValidateAeTitle(CallingAe);
        var calledError = InputValidator.ValidateAeTitle(CalledAe);
        var hostError = InputValidator.ValidateHost(Host);
        var portError = InputValidator.ValidatePort(Port, out _port);
        var timeoutError = InputValidator.ValidateTimeout(TimeoutSeconds, out _timeoutSeconds);

        Publish(nameof(CallingAe), callingError);
        Publish(nameof(CalledAe), calledError);
        Publish(nameof(Host), hostError);
        Publish(nameof(Port), portError);
        Publish(nameof(TimeoutSeconds), timeoutError);

        _canPing = hostError is null && portError is null && timeoutError is null;
        _canEcho = _canPing && callingError is null && calledError is null;
        PingCommand.NotifyCanExecuteChanged();
        EchoCommand.NotifyCanExecuteChanged();
    }

    private void Publish(string propertyName, string? error) =>
        SetError(propertyName, _touched.Contains(propertyName) ? error : null);

    private static StatusKind ToStatusKind(CheckOutcome outcome) => outcome switch
    {
        CheckOutcome.Success => StatusKind.Success,
        CheckOutcome.StatusFailure => StatusKind.Warning,
        CheckOutcome.Cancelled => StatusKind.Cancelled,
        _ => StatusKind.Error,
    };

    internal static string FormatElapsed(TimeSpan elapsed) =>
        elapsed < TimeSpan.FromSeconds(1)
            ? $"{elapsed.TotalMilliseconds:0} ms"
            : string.Create(CultureInfo.InvariantCulture, $"{elapsed.TotalSeconds:0.0} s");

    private string BuildReport(CheckKind kind, string callingAe, string calledAe, string host, CheckResult result)
    {
        var report = new StringBuilder()
            .AppendLine(CultureInfo.InvariantCulture, $"DicomEcho {AppVersion}: {kind}")
            .AppendLine(CultureInfo.InvariantCulture, $"Time:       {DateTime.Now:yyyy-MM-dd HH:mm:ss}");

        if (kind == CheckKind.Echo)
        {
            report.AppendLine(CultureInfo.InvariantCulture, $"Calling AE: {callingAe}")
                  .AppendLine(CultureInfo.InvariantCulture, $"Called AE:  {calledAe}");
        }

        report.AppendLine(CultureInfo.InvariantCulture, $"Host:       {host}:{_port}")
              .AppendLine(CultureInfo.InvariantCulture, $"Result:     {result.Outcome}: {result.Summary} ({FormatElapsed(result.Elapsed)})");

        foreach (var detail in result.Details)
            report.AppendLine(CultureInfo.InvariantCulture, $"  {detail}");

        return report.ToString();
    }
}
