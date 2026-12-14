using System.Diagnostics;

namespace DicomEcho.Core.Internal;

/// <summary>
/// Накапливает подробности проверки и формирует <see cref="CheckResult"/>.
/// Потокобезопасен: события fo-dicom приходят из его потоков.
/// </summary>
internal sealed class ResultBuilder
{
    private readonly Stopwatch _stopwatch = Stopwatch.StartNew();
    private readonly List<string> _details = [];
    private readonly Lock _lock = new();

    public void Add(string detail)
    {
        lock (_lock)
            _details.Add(detail);
    }

    public CheckResult Build(CheckOutcome outcome, string summary)
    {
        var elapsed = _stopwatch.Elapsed;
        lock (_lock)
            return new CheckResult(outcome, elapsed, summary, _details.ToArray());
    }
}
