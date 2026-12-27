using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Protocolai.Api.Http;
using Protocolai.Application.Accounts;

namespace Protocolai.Api.Controllers;

[Route("api/v1/users")]
public sealed class UsersController : ApiControllerBase
{
    [HttpPost]
    [EnableRateLimiting(RateLimiting.AuthenticationPolicy)]
    [ProducesResponseType<SessionResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<SessionResponse>> Register(
        RegisterUserRequest request, [FromServices] RegisterUser useCase, CancellationToken cancellationToken)
    {
        var result = await useCase.ExecuteAsync(request, cancellationToken);
        return result.IsSuccess ? CreatedAtAction(nameof(GetProfile), result.Value) : Failure(result.Error);
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<UserResponse>> GetProfile(
        [FromServices] GetProfile useCase, CancellationToken cancellationToken) =>
        OkOr(await useCase.ExecuteAsync(UserId, cancellationToken));

    /// <summary>Exclui a conta e todos os dados do usuário. Não pode ser desfeito.</summary>
    [HttpDelete("me")]
    [Authorize]
    [EnableRateLimiting(RateLimiting.AuthenticationPolicy)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult> Delete(
        [FromBody] DeleteAccountRequest request, [FromServices] DeleteAccount useCase, CancellationToken cancellationToken) =>
        NoContentOr(await useCase.ExecuteAsync(UserId, request, cancellationToken));
}