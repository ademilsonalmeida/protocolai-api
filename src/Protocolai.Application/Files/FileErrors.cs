using Protocolai.Domain.Common;

namespace Protocolai.Application.Files;

public static class FileErrors
{
    public static readonly Error Empty = new("EMPTY_FILE", "O arquivo está vazio.", ErrorType.Validation, "file");

    public static Error TooLarge(long limitInBytes) => new(
        "FILE_TOO_LARGE", $"O arquivo excede o limite de {limitInBytes / (1024 * 1024)} MB.", ErrorType.Validation, "file");

    public static Error Unsupported(string acceptedTypes) => new(
        "UNSUPPORTED_FILE_TYPE", $"O conteúdo do arquivo não é de um tipo aceito: {acceptedTypes}.", ErrorType.Validation, "file");
}