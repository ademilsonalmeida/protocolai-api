using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Protocolai.Api.Http;

/// <summary>
/// Exige o deslocamento na data (<c>2026-11-02T10:00:00-03:00</c>). Sem ele, o .NET usaria o fuso
/// do servidor e poderia mudar o dia em que um prazo legal começa.
/// </summary>
internal sealed partial class OffsetRequiredDateTimeConverter : JsonConverter<DateTimeOffset>
{
    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String
            && EndsWithOffset().IsMatch(reader.GetString()!)
            && reader.TryGetDateTimeOffset(out var value))
        {
            return value;
        }

        throw new JsonException("Use data ISO 8601 com deslocamento, por exemplo 2026-11-02T10:00:00-03:00.");
    }

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value);

    [GeneratedRegex(@"(Z|[+-]\d{2}:\d{2})$")]
    private static partial Regex EndsWithOffset();
}