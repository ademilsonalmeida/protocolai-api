using Protocolai.Application.Abstractions;

namespace Protocolai.Application.Accounts;

public sealed class Logout(
    IRefreshTokenRepository refreshTokens, IOpaqueTokenGenerator tokenGenerator, TimeProvider clock)
{
    /// <summary>Encerra a sessão do token. Token desconhecido é ignorado: o efeito desejado já existe.</summary>
    public async Task ExecuteAsync(RefreshSessionRequest request, CancellationToken cancellationToken)
    {
        var token = await refreshTokens.FindByHashAsync(tokenGenerator.Hash(request.RefreshToken), cancellationToken);
        if (token is not null)
        {
            await refreshTokens.RevokeFamilyAsync(token.FamilyId, clock.GetUtcNow(), cancellationToken);
        }
    }
}