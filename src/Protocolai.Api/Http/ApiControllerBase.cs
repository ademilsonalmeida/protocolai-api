using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using Protocolai.Domain.Common;

namespace Protocolai.Api.Http;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>Usuário do token já validado pela autenticação.</summary>
    protected Guid UserId => Guid.Parse(User.FindFirst(JwtRegisteredClaimNames.Sub)!.Value);

    protected ActionResult Failure(Error error) => new ObjectResult(ApiProblem.From(error))
    {
        StatusCode = ApiProblem.StatusOf(error.Type),
        ContentTypes = { "application/problem+json" },
    };

    protected ActionResult NoContentOr(Result result) => result.IsSuccess ? NoContent() : Failure(result.Error);

    protected ActionResult<T> OkOr<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : Failure(result.Error);
}