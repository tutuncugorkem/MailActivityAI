using MailToActivityLog2.Core.Activities;
using MailToActivityLog2.Core.Mail;

namespace MailToActivityLog2.Core.Abstractions;

public interface IActivityExtractor
{
    Task<ExtractionResult> ExtractAsync(IncomingMail mail, CancellationToken ct = default);
    
}