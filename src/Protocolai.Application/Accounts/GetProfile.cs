using Protocolai.Application.Abstractions;
using Protocolai.Domain.Common;
using Protocolai.Domain.Users;

namespace Protocolai.Application.Accounts;

public sealed class GetProfile(IUserRepository users)
{
    public async Task<Result<UserResponse>> ExecuteAsync(Guid userId, CancellationToken cancellationToken) =>
        await users.FindAsync(userId, cancellationToken) is { } user
            ? new UserResponse(user.Id, user.Name, user.Email, user.CreatedAt)
            : AccountErrors.NotFound;
}