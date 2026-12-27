using Protocolai.Application.Files;
using Protocolai.Domain.Common;

namespace Protocolai.Application.Extractions;

public sealed class ExtractPrint(IPrintExtractor extractor)
{
    public const long MaxSizeInBytes = 5 * 1024 * 1024;

    public async Task<Result<PrintExtraction>> ExecuteAsync(Stream image, bool hasConsent, CancellationToken cancellationToken)
    {
        if (!hasConsent)
        {
            return ExtractionErrors.ConsentRequired;
        }

        if (image.Length is 0 or > MaxSizeInBytes)
        {
            return image.Length == 0 ? FileErrors.Empty : FileErrors.TooLarge(MaxSizeInBytes);
        }

        var contentType = await FileSignature.DetectAsync(image, cancellationToken);
        if (contentType is not (FileSignature.Png or FileSignature.Jpeg or FileSignature.WebP))
        {
            return FileErrors.Unsupported("PNG, JPEG ou WebP");
        }

        var content = new byte[image.Length];
        await image.ReadExactlyAsync(content, cancellationToken);
        return await extractor.ExtractAsync(new PrintImage(content, contentType), cancellationToken);
    }
}