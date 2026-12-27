using Microsoft.Extensions.Logging;
using Protocolai.Application.Abstractions;
using Protocolai.Domain.Common;
using Protocolai.Domain.Users;

namespace Protocolai.Application.Accounts;

public sealed partial class RegisterUser(
    IUserRepository users,
    IPasswordHasher passwords,
    SessionIssuer sessions,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    ILogger<RegisterUser> logger)
{
    public async Task<Result<SessionResponse>> ExecuteAsync(RegisterUserRequest request, CancellationToken cancellationToken)
    {
        if (await users.FindByEmailAsync(User.NormalizeEmail(request.Email), cancellationToken) is not null)
        {
            return AccountErrors.EmailAlreadyRegistered;
        }

        var user = new User(
            Guid.CreateVersion7(), request.Name.Trim(), request.Email, passwords.Hash(request.Password), clock.GetUtcNow());
        users.Add(user);
        var session = sessions.Issue(user);

        // Dois cadastros simultâneos passam pela consulta; o índice único decide.
        if (await unitOfWork.SaveChangesAsync(cancellationToken) is { IsFailure: true })
        {
            return AccountErrors.EmailAlreadyRegistered;
        }

        LogUserRegistered(user.Id);
        return session;
    }

    [LoggerMessage(LogLevel.Information, "User registered {UserId}")]
    private partial void LogUserRegistered(Guid userId);
}