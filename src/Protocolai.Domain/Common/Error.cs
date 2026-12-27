namespace Protocolai.Domain.Common;

public enum ErrorType
{
    Validation,
    Unauthorized,
    NotFound,
    Conflict,
    Unavailable,
    UpstreamFailure,
}

/// <summary>Falha esperada. <paramref name="Field"/> identifica o campo de entrada, quando houver.</summary>
/// <example><c>new Error("COMPLAINT_NOT_FOUND", "Reclamação não encontrada.", ErrorType.NotFound)</c></example>
public sealed record Error(string Code, string Message, ErrorType Type, string? Field = null);