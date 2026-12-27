using Microsoft.Extensions.Logging;
using Protocolai.Application.Abstractions;
using Protocolai.Domain.Common;
using Protocolai.Domain.Users;

namespace Protocolai.Application.Accounts;

public sealed partial class DeleteAccount(
    IUserRepository users,
    IPasswordHasher passwords,
    IEvidenceStorage storage,
    IUnitOfWork unitOfWork,
    ILogger<DeleteAccount> logger)
{
    public async Task<Result> ExecuteAsync(Guid userId, DeleteAccountRequest request, CancellationToken cancellationToken)
    {
        if (await users.FindAsync(userId, cancellationToken) is not { } user)
        {
            return AccountErrors.NotFound;
        }

        if (!passwords.Verify(user.PasswordHash, request.Password))
        {
            return AccountErrors.InvalidCredentials;
        }

        users.Remove(user);
        if (await unitOfWork.SaveChangesAsync(cancellationToken) is { IsFailure: true } failure)
        {
            return failure;
        }

        storage.DeleteOwner(userId);
        LogAccountDeleted(userId);
        return Result.Success();
    }

    [LoggerMessage(LogLevel.Information, "Account deleted {UserId}")]
    private partial void LogAccountDeleted(Guid userId);
}