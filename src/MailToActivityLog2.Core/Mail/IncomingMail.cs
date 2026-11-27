namespace MailToActivityLog2.Core.Mail;

public sealed record IncomingMail(
    string MessageId,
    string From,
    string Subject,
    string Body,
    DateTimeOffset ReceivedAt,
    MailBodyType BodyType = MailBodyType.Text);