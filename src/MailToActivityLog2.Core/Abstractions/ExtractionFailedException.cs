namespace MailToActivityLog2.Core.Abstractions;

public sealed class ExtractionFailedException(string messageId, string? rawOutput, Exception? inner = null)
    : Exception($"Activity extraction failed for mail '{messageId}'.", inner)
{
    public string MessageId { get; } = messageId;
    public string? RawOutput { get; } = rawOutput;   // debug için: model tam olarak ne döndü
}