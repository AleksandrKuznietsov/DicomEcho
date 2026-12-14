using DicomEcho.Core;
using DicomEcho.Core.Settings;
using DicomEcho.Services;

namespace DicomEcho.Tests;

/// <summary>Управляемая подделка Ping/Echo: результат задаётся обработчиком.</summary>
internal sealed class FakeCheckService : IPingService, IEchoService
{
    public static CheckResult Result(CheckOutcome outcome, string summary = "summary", params string[] details) =>
        new(outcome, TimeSpan.FromMilliseconds(42), summary, details);

    public Func<CancellationToken, Task<CheckResult>> Handler { get; set; } =
        _ => Task.FromResult(Result(CheckOutcome.Success, "ok", "detail 1", "detail 2"));

    public PingRequest? LastPing { get; private set; }

    public EchoRequest? LastEcho { get; private set; }

    public int Calls { get; private set; }

    /// <summary>Обработчик, который ждёт отмены и возвращает Cancelled (как настоящие сервисы).</summary>
    public static async Task<CheckResult> WaitForCancellation(CancellationToken token)
    {
        try
        {
            await Task.Delay(Timeout.Infinite, token);
        }
        catch (OperationCanceledException)
        {
        }

        return Result(CheckOutcome.Cancelled, "Cancelled");
    }

    public Task<CheckResult> PingAsync(PingRequest request, CancellationToken cancellationToken = default)
    {
        LastPing = request;
        Calls++;
        return Handler(cancellationToken);
    }

    public Task<CheckResult> EchoAsync(EchoRequest request, CancellationToken cancellationToken = default)
    {
        LastEcho = request;
        Calls++;
        return Handler(cancellationToken);
    }
}

internal sealed class FakeClipboard : IClipboardService
{
    public string? Text { get; private set; }

    public Task SetTextAsync(string text)
    {
        Text = text;
        return Task.CompletedTask;
    }
}

internal sealed class FakeSettingsStore(AppSettings? initial = null) : ISettingsStore
{
    public AppSettings? Saved { get; private set; }

    public int SaveCount { get; private set; }

    public AppSettings? Load() => initial;

    public bool Save(AppSettings settings)
    {
        Saved = settings;
        SaveCount++;
        return true;
    }
}
