using Microsoft.EntityFrameworkCore;
using Protocolai.Application.Abstractions;
using Protocolai.Domain.Users;

namespace Protocolai.Infrastructure.Persistence;

internal sealed class UserRepository(ProtocolaiDbContext context) : IUserRepository
{
    public void Add(User user) => context.Users.Add(user);

    public void Remove(User user) => context.Users.Remove(user);

    public Task<User?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        context.Users.FirstOrDefaultAsync(user => user.Id == id, cancellationToken);

    public Task<User?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken) =>
        context.Users.FirstOrDefaultAsync(user => user.Email == normalizedEmail, cancellationToken);

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
        context.Users.AnyAsync(user => user.Id == id, cancellationToken);
}