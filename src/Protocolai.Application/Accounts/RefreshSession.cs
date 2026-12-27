using Microsoft.Extensions.Logging;
using Protocolai.Application.Abstractions;
using Protocolai.Domain.Common;
using Protocolai.Domain.Users;

namespace Protocolai.Application.Accounts;

public sealed partial class RefreshSession(
    IRefreshTokenRepository refreshTokens,
    IOpaqueTokenGenerator tokenGenerator,
    IUserRepository users,
    SessionIssuer sessions,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    ILogger<RefreshSession> logger)
{
    public async Task<Result<SessionResponse>> ExecuteAsync(RefreshSessionRequest request, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var token = await refreshTokens.FindByHashAsync(tokenGenerator.Hash(request.RefreshToken), cancellationToken);
        if (token is null || token.IsExpired(now))
        {
            return AccountErrors.InvalidRefreshToken;
        }

        if (token.IsRevoked)
        {
            LogRevokedTokenReused(token.UserId, token.FamilyId);
            await refreshTokens.RevokeFamilyAsync(token.FamilyId, now, cancellationToken);
            return AccountErrors.InvalidRefreshToken;
        }

        return await RotateAsync(token, now, cancellationToken);
    }

    private async Task<Result<SessionResponse>> RotateAsync(
        RefreshToken token, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (await users.FindAsync(token.UserId, cancellationToken) is not { } user)
        {
            return AccountErrors.InvalidRefreshToken;
        }

        token.Revoke(now);
        var session = sessions.Issue(user, token.FamilyId);

        // Falha aqui significa que outra chamada já consumiu este token.
        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? session : AccountErrors.InvalidRefreshToken;
    }

    [LoggerMessage(LogLevel.Warning, "Revoked refresh token reused by user {UserId}; revoking family {FamilyId}")]
    private partial void LogRevokedTokenReused(Guid userId, Guid familyId);
}