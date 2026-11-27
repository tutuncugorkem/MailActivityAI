using System.Globalization;
using System.Text.RegularExpressions;

namespace MailToActivityLog2.Core.Activities;

public static partial class ActivityDraftValidator
{
    // Hata mesajları İngilizce: retry'da doğrudan modele gönderilecekler.
    // Somut ve aksiyon alınabilir olmalılar: "yanlış" değil, "neden yanlış ve ne yapmalı".
    public static IReadOnlyList<string> Validate(ActivityLogDraft d, string sourceText)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(d.Summary))
            errors.Add("summary is empty.");

        if (d.Confidence is < 0 or > 1)
            errors.Add($"confidence {d.Confidence} must be between 0.0 and 1.0.");

        if (d.DueDate is not null && string.IsNullOrWhiteSpace(d.DueDateEvidence))
            errors.Add("dueDate is set but dueDateEvidence is missing. Quote the phrase that states the date, or set dueDate to null.");

        if (d.DueDateEvidence is { } evidence)
        {
            if (!Normalize(sourceText).Contains(Normalize(evidence), StringComparison.OrdinalIgnoreCase))
                errors.Add($"dueDateEvidence \"{evidence}\" does not appear in the e-mail. Copy the phrase word-for-word.");

            if (d.DueDate is { } date)
            {
                var mentioned = MentionedWeekdays(evidence);
                if (mentioned.Count > 0 && !mentioned.Contains(date.DayOfWeek))
                    errors.Add(
                        $"dueDate {date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)} is a {date.DayOfWeek}, " +
                        $"but dueDateEvidence mentions {string.Join("/", mentioned)}. Look up the correct date in the calendar.");
            }
        }

        return errors;
    }

    private static readonly (string Name, DayOfWeek Day)[] WeekdayNames =
    [
        ("monday", DayOfWeek.Monday), ("tuesday", DayOfWeek.Tuesday), ("wednesday", DayOfWeek.Wednesday),
        ("thursday", DayOfWeek.Thursday), ("friday", DayOfWeek.Friday), ("saturday", DayOfWeek.Saturday),
        ("sunday", DayOfWeek.Sunday),

        ("montag", DayOfWeek.Monday), ("dienstag", DayOfWeek.Tuesday), ("mittwoch", DayOfWeek.Wednesday),
        ("donnerstag", DayOfWeek.Thursday), ("freitag", DayOfWeek.Friday), ("samstag", DayOfWeek.Saturday),
        ("sonnabend", DayOfWeek.Saturday), ("sonntag", DayOfWeek.Sunday),

        ("pazartesi", DayOfWeek.Monday), ("salı", DayOfWeek.Tuesday), ("çarşamba", DayOfWeek.Wednesday),
        ("perşembe", DayOfWeek.Thursday), ("cuma", DayOfWeek.Friday), ("cumartesi", DayOfWeek.Saturday),
        ("pazar", DayOfWeek.Sunday),
    ];

    // Her kelime için "kelimenin başladığı EN UZUN gün adı" eşleşmesi:
    //   "cumartesi" → cumartesi (cuma değil),  "pazartesi" → pazartesi (pazar değil)
    //   "cumaya" / "perşembeye" → cuma / perşembe (Türkçe ekler)
    //   "donnerstags" → donnerstag
    private static HashSet<DayOfWeek> MentionedWeekdays(string text) =>
        WordRegex().Matches(text.ToLowerInvariant())
            .Select(m => WeekdayNames
                .Where(w => m.Value.StartsWith(w.Name, StringComparison.Ordinal))
                .OrderByDescending(w => w.Name.Length)
                .Select(w => (DayOfWeek?)w.Day)
                .FirstOrDefault())
            .OfType<DayOfWeek>()
            .ToHashSet();

    private static string Normalize(string s) => WhitespaceRegex().Replace(s, " ").Trim();

    [GeneratedRegex(@"\p{L}+")]
    private static partial Regex WordRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}