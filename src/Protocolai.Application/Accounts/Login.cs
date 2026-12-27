using Microsoft.Extensions.Logging;
using Protocolai.Application.Abstractions;
using Protocolai.Domain.Common;
using Protocolai.Domain.Users;

namespace Protocolai.Application.Accounts;

public sealed partial class Login(
    IUserRepository users,
    IPasswordHasher passwords,
    IRefreshTokenRepository refreshTokens,
    SessionIssuer sessions,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    ILogger<Login> logger)
{
    public async Task<Result<SessionResponse>> ExecuteAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var user = await users.FindByEmailAsync(User.NormalizeEmail(request.Email), cancellationToken);
        if (user is null)
        {
            passwords.SimulateVerification(request.Password);
            return AccountErrors.InvalidCredentials;
        }

        if (!passwords.Verify(user.PasswordHash, request.Password))
        {
            LogPasswordRejected(user.Id);
            return AccountErrors.InvalidCredentials;
        }

        await refreshTokens.DeleteExpiredAsync(user.Id, clock.GetUtcNow(), cancellationToken);
        var session = sessions.Issue(user);
        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? session : saved.Error;
    }

    [LoggerMessage(LogLevel.Warning, "Password rejected for user {UserId}")]
    private partial void LogPasswordRejected(Guid userId);
}