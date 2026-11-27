using MailToActivityLog2.Core.Mail;

namespace MailToActivityLog2.Core.Abstractions;

public interface IMailCleaner
{
    CleanedMail Clean(IncomingMail mail);
}

public sealed record CleanedMail(string Text, int OriginalLength, bool Truncated);