using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Protocolai.Infrastructure.Security;

public sealed class JwtOptions : IValidatableObject
{
    public const string SectionName = "Jwt";
    private const int MinimumKeySizeInBytes = 32;

    [Required]
    public string Issuer { get; init; } = "protocolai-api";

    [Required]
    public string Audience { get; init; } = "protocolai-apps";

    public string SigningKey { get; init; } = string.Empty;

    internal SymmetricSecurityKey SecurityKey => new(Encoding.UTF8.GetBytes(SigningKey));

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var size = Encoding.UTF8.GetByteCount(SigningKey);
        if (size < MinimumKeySizeInBytes)
        {
            yield return new ValidationResult(
                $"Jwt:SigningKey tem {size} bytes; o mínimo é {MinimumKeySizeInBytes}. Gere uma com 'openssl rand -base64 48'.",
                [nameof(SigningKey)]);
        }
    }
}