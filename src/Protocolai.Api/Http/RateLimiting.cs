using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Protocolai.Api.Http;

public sealed class RateLimitOptions
{
    public const string SectionName = "RateLimits";

    public int AuthenticationPerMinute { get; init; } = 10;

    public int ExtractionsPerMinute { get; init; } = 10;
}

internal static class RateLimiting
{
    public const string AuthenticationPolicy = "authentication";
    public const string ExtractionPolicy = "extraction";

    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RateLimitOptions>(configuration.GetSection(RateLimitOptions.SectionName));
        return services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.OnRejected = WriteProblemAsync;
            limiter.AddPolicy(AuthenticationPolicy, context =>
                PerMinute(context.Connection.RemoteIpAddress?.ToString(), LimitsOf(context).AuthenticationPerMinute));
            limiter.AddPolicy(ExtractionPolicy, context =>
                PerMinute(
                    context.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, LimitsOf(context).ExtractionsPerMinute));
        });
    }

    private static RateLimitOptions LimitsOf(HttpContext context) =>
        context.RequestServices.GetRequiredService<IOptions<RateLimitOptions>>().Value;

    private static RateLimitPartition<string> PerMinute(string? key, int permits) =>
        RateLimitPartition.GetFixedWindowLimiter(
            key ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = permits, Window = TimeSpan.FromMinutes(1) });

    private static async ValueTask WriteProblemAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var problem = ApiProblem.Create(
            StatusCodes.Status429TooManyRequests, "RATE_LIMITED", "Muitas tentativas. Aguarde um minuto.");
        await context.HttpContext.Response.WriteAsJsonAsync(
            problem, options: null, contentType: "application/problem+json", cancellationToken);
    }
}