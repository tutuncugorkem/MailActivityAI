using System.Diagnostics;
using MailToActivityLog2.Core.Abstractions;
using MailToActivityLog2.Core.Activities;
using MailToActivityLog2.Core.Mail;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MailToActivityLog2.Infrastructure.Llm;

internal sealed class LlmActivityExtractor(
    IChatClient chatClient,
    IMailCleaner mailCleaner,
    IOptions<LlmOptions> options,
    ILogger<LlmActivityExtractor> logger) : IActivityExtractor
{
    private const int MaxAttempts = 2;   // 1 deneme + 1 feedback'li retry. Fazlası nadiren işe yarar, maliyeti katlar.

    public async Task<ExtractionResult> ExtractAsync(IncomingMail mail, CancellationToken ct = default)
    {
        var cleaned = mailCleaner.Clean(mail);
        logger.LogInformation(
            "Cleaned {MessageId}: {OriginalChars} → {CleanedChars} chars, truncated: {Truncated}",
            mail.MessageId, cleaned.OriginalLength, cleaned.Text.Length, cleaned.Truncated);

        // Evidence doğrulaması modelin gördüğü metne karşı yapılır: subject + temizlenmiş body
        var sourceText = $"{mail.Subject}\n{cleaned.Text}";

        List<ChatMessage> messages =
        [
            new(ChatRole.System, ExtractionPrompt.System),
            .. ExtractionPrompt.FewShot,
            new(ChatRole.User, ExtractionPrompt.BuildUserMessage(mail, cleaned.Text))
        ];

        ActivityLogDraft? draft = null;
        IReadOnlyList<string> errors = [];

        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            var response = await CallModelAsync(mail, messages, attempt, ct);

            if (response.TryGetResult(out var parsed))
            {
                draft = parsed;
                errors = ActivityDraftValidator.Validate(parsed, sourceText);
                if (errors.Count == 0)
                    return new ExtractionResult(parsed, errors, attempt);
            }
            else
            {
                if (attempt == MaxAttempts)
                    return draft is not null
                        ? new ExtractionResult(draft, errors, attempt)   // önceki denemenin taslağını kaybetme
                        : throw new ExtractionFailedException(mail.MessageId, response.Text);

                errors = ["The response was not valid JSON for the schema."];
            }

            logger.LogWarning(
                "Validation failed for {MessageId} (attempt {Attempt}/{MaxAttempts}): {Errors}",
                mail.MessageId, attempt, MaxAttempts, errors);

            // Girdiyi DEĞİŞTİRİYORUZ: modelin kendi cevabı + somut hata listesi konuşmaya ekleniyor.
            // Temperature 0'da aynı isteği tekrar göndermek aynı hatayı üretirdi.
            messages.Add(new ChatMessage(ChatRole.Assistant, response.Text));
            messages.Add(new ChatMessage(ChatRole.User,
                "Your previous answer has these problems:\n- " + string.Join("\n- ", errors) +
                "\nReturn the corrected JSON only."));
        }

        return new ExtractionResult(draft!, errors, MaxAttempts);
    }

    private async Task<ChatResponse<ActivityLogDraft>> CallModelAsync(
        IncomingMail mail, List<ChatMessage> messages, int attempt, CancellationToken ct)
    {
        var chatOptions = new ChatOptions { Temperature = options.Value.Temperature };
        var sw = Stopwatch.StartNew();

        try
        {
            var response = await chatClient.GetResponseAsync<ActivityLogDraft>(
                messages, chatOptions, cancellationToken: ct);

            logger.LogInformation(
                "Extraction {MessageId} (prompt {PromptVersion}, attempt {Attempt}): {ElapsedMs} ms, tokens in/out {InputTokens}/{OutputTokens}",
                mail.MessageId, ExtractionPrompt.Version, attempt, sw.ElapsedMilliseconds,
                response.Usage?.InputTokenCount, response.Usage?.OutputTokenCount);

            return response;
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            throw new InvalidOperationException(
                $"LLM model '{options.Value.Model}' not found at {options.Value.Endpoint}. " +
                $"Run 'ollama pull {options.Value.Model}' or fix Llm:Model.", ex);
        }
    }
}