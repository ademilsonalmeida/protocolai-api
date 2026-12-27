using Protocolai.Domain.Users;

namespace Protocolai.Application.Abstractions;

public interface IUserRepository
{
    void Add(User user);

    void Remove(User user);

    Task<User?> FindAsync(Guid id, CancellationToken cancellationToken);

    Task<User?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken);

    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken);
}