using Microsoft.AspNetCore.Identity;
using Protocolai.Application.Abstractions;

namespace Protocolai.Infrastructure.Security;

internal sealed class IdentityPasswordHasher : IPasswordHasher
{
    private static readonly object HashOwner = new();
    private readonly PasswordHasher<object> _hasher = new();
    private readonly string _unknownUserHash;

    public IdentityPasswordHasher() => _unknownUserHash = Hash(Guid.NewGuid().ToString());

    public string Hash(string password) => _hasher.HashPassword(HashOwner, password);

    public bool Verify(string passwordHash, string password) =>
        _hasher.VerifyHashedPassword(HashOwner, passwordHash, password) != PasswordVerificationResult.Failed;

    public void SimulateVerification(string password) => Verify(_unknownUserHash, password);
}