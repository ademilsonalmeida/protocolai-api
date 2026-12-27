using Protocolai.Domain.Users;

namespace Protocolai.Application.Abstractions;

public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string passwordHash, string password);

    /// <summary>Gasta o mesmo tempo de uma verificação real, para não revelar que o e-mail não existe.</summary>
    void SimulateVerification(string password);
}

public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);

public interface IAccessTokenIssuer
{
    AccessToken Issue(User user);
}

public sealed record OpaqueToken(string Value, string Hash);

public interface IOpaqueTokenGenerator
{
    OpaqueToken Generate();

    string Hash(string token);
}