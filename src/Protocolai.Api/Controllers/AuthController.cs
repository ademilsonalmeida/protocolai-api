using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Protocolai.Api.Http;
using Protocolai.Application.Accounts;

namespace Protocolai.Api.Controllers;

[Route("api/v1/auth")]
[EnableRateLimiting(RateLimiting.AuthenticationPolicy)]
public sealed class AuthController : ApiControllerBase
{
    [HttpPost("login")]
    public async Task<ActionResult<SessionResponse>> Login(
        LoginRequest request, [FromServices] Login useCase, CancellationToken cancellationToken) =>
        OkOr(await useCase.ExecuteAsync(request, cancellationToken));

    [HttpPost("refresh")]
    public async Task<ActionResult<SessionResponse>> Refresh(
        RefreshSessionRequest request, [FromServices] RefreshSession useCase, CancellationToken cancellationToken) =>
        OkOr(await useCase.ExecuteAsync(request, cancellationToken));

    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult> Logout(
        RefreshSessionRequest request, [FromServices] Logout useCase, CancellationToken cancellationToken)
    {
        await useCase.ExecuteAsync(request, cancellationToken);
        return NoContent();
    }
}