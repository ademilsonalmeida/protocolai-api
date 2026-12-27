using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Protocolai.Application.Abstractions;

namespace Protocolai.Infrastructure.Security;

internal sealed class OpaqueTokenGenerator : IOpaqueTokenGenerator
{
    private const int TokenSizeInBytes = 32;

    public OpaqueToken Generate()
    {
        var value = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(TokenSizeInBytes));
        return new OpaqueToken(value, Hash(value));
    }

    public string Hash(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}