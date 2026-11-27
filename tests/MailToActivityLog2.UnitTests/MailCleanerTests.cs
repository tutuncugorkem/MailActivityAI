using MailToActivityLog2.Core.Mail;
using MailToActivityLog2.Infrastructure.Mail;

namespace MailToActivityLog2.UnitTests;

public class MailCleanerTests
{
    private readonly MailCleaner _sut = new();

    private static IncomingMail Mail(string body, MailBodyType type = MailBodyType.Text) =>
        new("id", "a@b.com", "subj", body, DateTimeOffset.UtcNow, type);

    [Fact]
    public void Cuts_quoted_history_after_reply_header()
    {
        var result = _sut.Clean(Mail("""
                                     Yes, Tuesday works for us.

                                     On Mon, 23 Nov 2026 at 10:00, Anna Schmidt wrote:
                                     > Can we meet next week?
                                     """));

        Assert.Equal("Yes, Tuesday works for us.", result.Text);
    }

    [Fact]
    public void Cuts_german_outlook_header()
    {
        var result = _sut.Clean(Mail("""
                                     Bitte senden Sie uns das Angebot.

                                     Von: Max Müller
                                     Gesendet: Montag, 23. November 2026 10:00
                                     An: Vertrieb
                                     Betreff: Anfrage
                                     Alte Nachricht...
                                     """));

        Assert.Equal("Bitte senden Sie uns das Angebot.", result.Text);
    }

    [Fact]
    public void Keeps_signature_because_it_carries_company_name()
    {
        var result = _sut.Clean(Mail("""
                                     Please call me.

                                     Best regards,
                                     Thomas Becker
                                     Müller Logistik GmbH
                                     """));

        Assert.Contains("Müller Logistik GmbH", result.Text);
    }

    [Fact]
    public void Converts_html_and_drops_gmail_quote()
    {
        var result = _sut.Clean(Mail(
            "<div>Hello<br>World</div><div class=\"gmail_quote\">old stuff</div>",
            MailBodyType.Html));

        Assert.Equal("Hello\nWorld", result.Text);
    }

    [Fact]
    public void Truncates_long_mail()
    {
        var result = _sut.Clean(Mail(new string('a', 10_000)));

        Assert.True(result.Truncated);
        Assert.EndsWith("[...truncated]", result.Text);
    }
}