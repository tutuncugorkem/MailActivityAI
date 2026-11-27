using MailToActivityLog2.Core.Activities;

namespace MailToActivityLog2.UnitTests;

public class ActivityDraftValidatorTests
{
    private const string Source = "RE: Delivery delays\nThe proposed call on Thursday at 14:00 works for us.";

    private static ActivityLogDraft Draft(DateOnly? due = null, string? evidence = null) => new()
    {
        Summary = "s", Type = ActivityType.Call, Priority = Priority.Normal, Confidence = 0.9,
        DueDate = due, DueDateEvidence = evidence
    };

    [Fact]
    public void Valid_when_weekday_matches()
    {
        var errors = ActivityDraftValidator.Validate(Draft(new DateOnly(2026, 11, 26), "Thursday at 14:00"), Source);
        Assert.Empty(errors);
    }

    [Fact]
    public void Catches_weekday_mismatch()   // 5. adımdaki gerçek hata
    {
        var errors = ActivityDraftValidator.Validate(Draft(new DateOnly(2026, 12, 4), "Thursday at 14:00"), Source);
        Assert.Contains(errors, e => e.Contains("is a Friday"));
    }

    [Fact]
    public void Catches_evidence_not_in_mail()
    {
        var errors = ActivityDraftValidator.Validate(Draft(new DateOnly(2026, 11, 27), "by Friday"), Source);
        Assert.Contains(errors, e => e.Contains("does not appear"));
    }

    [Fact]
    public void Catches_date_without_evidence()
    {
        var errors = ActivityDraftValidator.Validate(Draft(new DateOnly(2026, 11, 26)), Source);
        Assert.Contains(errors, e => e.Contains("dueDateEvidence is missing"));
    }

    [Theory]
    [InlineData("Cumartesi günü", 2026, 11, 28)]   // cuma ile karışmamalı
    [InlineData("Cumaya kadar", 2026, 11, 27)]     // Türkçe ek
    [InlineData("am Donnerstag", 2026, 11, 26)]
    public void Recognises_turkish_and_german_weekdays(string evidence, int y, int m, int d)
    {
        var errors = ActivityDraftValidator.Validate(Draft(new DateOnly(y, m, d), evidence), evidence);
        Assert.Empty(errors);
    }
}