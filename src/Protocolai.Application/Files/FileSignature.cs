using System.Text;

namespace Protocolai.Application.Files;

/// <summary>
/// Identifica o tipo de um arquivo pelos primeiros bytes. Nome e cabeçalho HTTP vêm do cliente
/// e não servem como prova do conteúdo.
/// </summary>
/// <example><c>var contentType = await FileSignature.DetectAsync(stream, cancellationToken);</c></example>
public static class FileSignature
{
    public const string Png = "image/png";
    public const string Jpeg = "image/jpeg";
    public const string WebP = "image/webp";
    public const string Pdf = "application/pdf";
    public const string Mp3 = "audio/mpeg";
    public const string M4a = "audio/mp4";
    public const string Ogg = "audio/ogg";

    private const int HeaderSize = 12;

    /// <summary>Devolve o tipo reconhecido ou nulo, e volta o stream ao início.</summary>
    public static async Task<string?> DetectAsync(Stream content, CancellationToken cancellationToken)
    {
        var header = new byte[HeaderSize];
        var length = await content.ReadAtLeastAsync(header, HeaderSize, throwOnEndOfStream: false, cancellationToken);
        content.Position = 0;
        return Detect(header.AsSpan(0, length));
    }

    private static string? Detect(ReadOnlySpan<byte> header)
    {
        if (header.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
        {
            return Png;
        }

        if (header.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]))
        {
            return Jpeg;
        }

        return DetectByText(Encoding.Latin1.GetString(header)) ?? (IsMp3Frame(header) ? Mp3 : null);
    }

    private static string? DetectByText(string header) => header switch
    {
        _ when header.StartsWith("%PDF-", StringComparison.Ordinal) => Pdf,
        _ when header.StartsWith("OggS", StringComparison.Ordinal) => Ogg,
        _ when header.StartsWith("ID3", StringComparison.Ordinal) => Mp3,
        _ when header.StartsWith("RIFF", StringComparison.Ordinal) && header.EndsWith("WEBP", StringComparison.Ordinal) => WebP,
        _ when header.EndsWith("ftypM4A ", StringComparison.Ordinal) => M4a,
        _ => null,
    };

    // Quadro MPEG-1/2 Layer III sem etiqueta ID3.
    private static bool IsMp3Frame(ReadOnlySpan<byte> header) =>
        header.Length > 1 && header[0] == 0xFF && header[1] is 0xFB or 0xFA or 0xF3 or 0xF2;
}