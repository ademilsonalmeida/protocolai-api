using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Protocolai.Application.Extractions;
using Protocolai.Domain.Complaints;
using Protocolai.Domain.LegalDeadlines;

namespace Protocolai.Infrastructure.Extraction;

/// <summary>Contrato JSON exigido do modelo e sua conversão para a sugestão.</summary>
internal sealed record PrintExtractionReply(
    string? CompanyName, string? ProtocolNumber, string? OccurredAt, ContactChannel? Channel, string? Summary)
{
    private const string LocalDateFormat = "yyyy-MM-dd'T'HH:mm";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false) },
    };

    public static IReadOnlyDictionary<string, JsonElement> Schema { get; } = new Dictionary<string, JsonElement>
    {
        ["type"] = JsonSerializer.SerializeToElement("object"),
        ["properties"] = JsonSerializer.SerializeToElement(new Dictionary<string, object>
        {
            ["companyName"] = NullableText("Empresa que prestou o atendimento."),
            ["protocolNumber"] = NullableText("Número de protocolo, exatamente como aparece."),
            ["occurredAt"] = NullableText("Data e hora locais do atendimento no formato AAAA-MM-DDTHH:MM."),
            ["channel"] = new
            {
                anyOf = new object[] { new { type = "string", @enum = Enum.GetNames<ContactChannel>() }, new { type = "null" } },
            },
            ["summary"] = NullableText("Resumo factual do atendimento em até duas frases."),
        }),
        ["required"] = JsonSerializer.SerializeToElement(
            new[] { "companyName", "protocolNumber", "occurredAt", "channel", "summary" }),
        ["additionalProperties"] = JsonSerializer.SerializeToElement(false),
    };

    /// <summary>Lê a resposta do modelo; devolve nulo se ela não seguir o contrato.</summary>
    public static PrintExtraction? Parse(string json, DateTimeOffset now)
    {
        try
        {
            return JsonSerializer.Deserialize<PrintExtractionReply>(json, Json)?.ToExtraction(now);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static object NullableText(string description) =>
        new { description, anyOf = new object[] { new { type = "string" }, new { type = "null" } } };

    // Limites iguais aos do cadastro de contato, para que a sugestão possa ser enviada sem ajuste.
    private PrintExtraction ToExtraction(DateTimeOffset now) => new(
        Clean(CompanyName, 160), Clean(ProtocolNumber, 60), ParseLocalDate(now), Channel, Clean(Summary, 4000));

    private static string? Clean(string? text, int maxLength)
    {
        var trimmed = text?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed[..Math.Min(trimmed.Length, maxLength)];
    }

    private DateTimeOffset? ParseLocalDate(DateTimeOffset now)
    {
        if (!DateTime.TryParseExact(OccurredAt, LocalDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var local))
        {
            return null;
        }

        var occurredAt = new DateTimeOffset(local, BrazilianCalendar.TimeZone.GetUtcOffset(local));
        return occurredAt <= now ? occurredAt : null;
    }
}