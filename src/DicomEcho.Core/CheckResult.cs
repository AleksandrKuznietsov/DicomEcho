namespace DicomEcho.Core;

/// <summary>Результат проверки: итог, длительность, краткое описание и подробности.</summary>
/// <param name="Outcome">Итог проверки.</param>
/// <param name="Elapsed">Время от начала проверки до результата.</param>
/// <param name="Summary">Короткое описание для строки статуса (без времени).</param>
/// <param name="Details">Подробности: разрешённые адреса, параметры ассоциации, причины ошибки.</param>
public sealed record CheckResult(
    CheckOutcome Outcome,
    TimeSpan Elapsed,
    string Summary,
    IReadOnlyList<string> Details)
{
    public bool IsSuccess => Outcome == CheckOutcome.Success;
}
