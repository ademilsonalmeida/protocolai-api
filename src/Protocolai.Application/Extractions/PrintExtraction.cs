using Protocolai.Domain.Common;
using Protocolai.Domain.Complaints;

namespace Protocolai.Application.Extractions;

/// <summary>Sugestão lida de um print. Campo não encontrado é nulo; nada é salvo sem confirmação do usuário.</summary>
public sealed record PrintExtraction(
    string? CompanyName, string? ProtocolNumber, DateTimeOffset? OccurredAt, ContactChannel? Channel, string? Summary);

public sealed record PrintImage(ReadOnlyMemory<byte> Content, string ContentType);

public interface IPrintExtractor
{
    /// <summary>
    /// Devolve <see cref="ExtractionErrors.Unavailable"/> sem provedor configurado e
    /// <see cref="ExtractionErrors.Failed"/> quando o provedor não entrega uma resposta utilizável.
    /// </summary>
    Task<Result<PrintExtraction>> ExtractAsync(PrintImage image, CancellationToken cancellationToken);
}

public static class ExtractionErrors
{
    public static readonly Error ConsentRequired = new(
        "CONSENT_REQUIRED",
        "Confirme o envio da imagem a um serviço externo de inteligência artificial.",
        ErrorType.Validation,
        "consent");

    public static readonly Error Unavailable = new(
        "EXTRACTION_UNAVAILABLE", "A leitura automática não está disponível. Preencha os dados manualmente.", ErrorType.Unavailable);

    public static readonly Error Failed = new(
        "EXTRACTION_FAILED", "Não foi possível ler a imagem. Tente outra ou preencha manualmente.", ErrorType.UpstreamFailure);
}