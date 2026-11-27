using MailToActivityLog2.Core.Activities;

namespace MailToActivityLog2.Core.Abstractions;

public sealed record ExtractionResult(
    ActivityLogDraft Draft,
    IReadOnlyList<string> ValidationErrors,
    int Attempts)
{
    public bool IsValid => ValidationErrors.Count == 0;
}