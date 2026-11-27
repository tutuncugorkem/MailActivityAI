using System.ComponentModel;

namespace MailToActivityLog2.Core.Activities;

[Description("CRM activity record extracted from a single e-mail")]
public sealed record ActivityLogDraft
{
    [Description("Neutral 1-2 sentence summary in English. Do not add information not in the e-mail.")]
    public required string Summary { get; init; }

    public required ActivityType Type { get; init; }

    [Description("Sender's company as written in the e-mail text or signature. Null if not stated.")]
    public string? CompanyName { get; init; }

    [Description("Full name of the sender or contact person. Null if unknown.")]
    public string? ContactPerson { get; init; }

    [Description("Exact phrase copied word-for-word from the e-mail that states the date or day, e.g. \"Thursday at 14:00\". Null if no date is mentioned.")]
    public string? DueDateEvidence { get; init; }

    [Description("Deadline or appointment date (yyyy-MM-dd), looked up in the provided calendar. Null if no date is mentioned.")]
    public DateOnly? DueDate { get; init; }

    public required Priority Priority { get; init; }

    [Description("Concrete tasks for OUR side (the recipient). Empty list if none.")]
    public IReadOnlyList<string> ActionItems { get; init; } = [];

    [Description("Confidence in the classification, 0.0 to 1.0")]
    public required double Confidence { get; init; }
}