using System.ComponentModel.DataAnnotations;

namespace MailToActivityLog2.Infrastructure.Llm;

public sealed class LlmOptions
{
    public const string SectionName = "Llm";

    [Required] public string Model { get; init; } = default!;
    [Required, Url] public string Endpoint { get; init; } = "http://localhost:11434";

    [Range(0, 1)] public float Temperature { get; init; } = 0f;
    [Range(1, 300)] public int TimeoutSeconds { get; init; } = 120;
    
    [Range(2048, 32768)] public int ContextLength { get; init; } = 6144;
}