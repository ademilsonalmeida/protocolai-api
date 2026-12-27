namespace Protocolai.Infrastructure.Extraction;

public sealed class PrintExtractionOptions
{
    public const string SectionName = "PrintExtraction";

    /// <summary>Chave da API da Anthropic. Vazia desativa a extração, e só ela.</summary>
    public string ApiKey { get; init; } = string.Empty;

    public string Model { get; init; } = "claude-opus-5-6";
}