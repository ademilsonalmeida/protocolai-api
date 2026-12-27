using Microsoft.AspNetCore.Mvc;
using Protocolai.Domain.Common;

namespace Protocolai.Api.Http;

/// <summary>Traduz falhas do domínio para ProblemDetails com um <c>code</c> estável para os clientes.</summary>
internal static class ApiProblem
{
    public const string ValidationCode = "VALIDATION_FAILED";

    public static ProblemDetails From(Error error)
    {
        var problem = Create(StatusOf(error.Type), error.Code, error.Message);
        if (error.Field is { } field)
        {
            problem.Extensions["errors"] = new Dictionary<string, string[]> { [field] = [error.Message] };
        }

        return problem;
    }

    public static ProblemDetails Create(int status, string code, string message)
    {
        var problem = new ProblemDetails { Status = status, Title = message };
        problem.Extensions["code"] = code;
        return problem;
    }

    public static ProblemDetails Validation(IDictionary<string, string[]> errors)
    {
        var problem = Create(StatusCodes.Status400BadRequest, ValidationCode, "Verifique os campos informados.");
        problem.Extensions["errors"] = errors;
        return problem;
    }

    public static int StatusOf(ErrorType type) => type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.Unavailable => StatusCodes.Status503ServiceUnavailable,
        ErrorType.UpstreamFailure => StatusCodes.Status502BadGateway,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Tipo de erro sem status HTTP."),
    };
}