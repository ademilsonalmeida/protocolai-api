using Protocolai.Application.Abstractions;
using Protocolai.Domain.Users;

namespace Protocolai.Application.Accounts;

/// <summary>Cria o par de tokens de uma sessão. Quem chama é responsável por salvar.</summary>
public sealed class SessionIssuer(
    IAccessTokenIssuer accessTokens,
    IOpaqueTokenGenerator refreshTokens,
    IRefreshTokenRepository repository,
    TimeProvider clock)
{
    private static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(30);

    public SessionResponse Issue(User user, Guid? familyId = null)
    {
        var refreshToken = refreshTokens.Generate();
        repository.Add(new RefreshToken(
            user.Id, familyId ?? Guid.CreateVersion7(), refreshToken.Hash, clock.GetUtcNow() + RefreshTokenLifetime));

        var accessToken = accessTokens.Issue(user);
        return new SessionResponse(accessToken.Value, accessToken.ExpiresAt, refreshToken.Value);
    }
}