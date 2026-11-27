using MailToActivityLog2.Core.Abstractions;
using MailToActivityLog2.Infrastructure.Llm;
using MailToActivityLog2.Infrastructure.Mail;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OllamaSharp;

namespace MailToActivityLog2.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddActivityExtraction(this IServiceCollection services)
    {
        services.AddOptions<LlmOptions>()
            .BindConfiguration(LlmOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddChatClient(sp =>
            {
                var opt = sp.GetRequiredService<IOptions<LlmOptions>>().Value;
                var http = new HttpClient
                {
                    BaseAddress = new Uri(opt.Endpoint),
                    Timeout = TimeSpan.FromSeconds(opt.TimeoutSeconds)
                };
                return new OllamaApiClient(http, opt.Model);
            })
            .Use((inner, sp) =>
            {
                var contextLength = sp.GetRequiredService<IOptions<LlmOptions>>().Value.ContextLength;
                return new ConfigureOptionsChatClient(inner, o =>
                {
                    o.AdditionalProperties ??= [];
                    o.AdditionalProperties["num_ctx"] = contextLength;   // OllamaSharp bunu Ollama'nın options.num_ctx'ine map'liyor
                });
            });

        services.AddSingleton<IActivityExtractor, LlmActivityExtractor>();
        services.AddSingleton<IMailCleaner, MailCleaner>();
        return services;
    }
}