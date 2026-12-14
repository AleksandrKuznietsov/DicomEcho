namespace DicomEcho.Core.Tests.Infrastructure;

public static class ResultAssert
{
    /// <summary>Проверяет итог; при несовпадении показывает краткое описание и подробности.</summary>
    public static void Outcome(CheckOutcome expected, CheckResult result) =>
        Assert.True(result.Outcome == expected,
            $"Expected {expected}, got {result.Outcome}: {result.Summary}{Environment.NewLine}  " +
            string.Join(Environment.NewLine + "  ", result.Details));
}
