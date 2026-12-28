using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Protocolai.IntegrationTests.Support;

namespace Protocolai.IntegrationTests;

public class ResponseHeaderTests(ApiFactory factory)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("/health/live", HttpStatusCode.OK)]
    [InlineData("/api/v1/users/me", HttpStatusCode.Unauthorized)]
    [InlineData("/nao-existe", HttpStatusCode.NotFound)]
    public async Task Every_response_forbids_content_sniffing(string path, HttpStatusCode expected)
    {
        var response = await factory.CreateClient().GetAsync(path, Cancellation);

        response.StatusCode.ShouldBe(expected);
        ShouldForbidSniffing(response);
    }

    [Fact]
    public async Task Rate_limited_response_forbids_content_sniffing()
    {
        await using var limited = factory.WithWebHostBuilder(
            builder => builder.UseSetting("RateLimits:AuthenticationPerMinute", "1"));
        var client = limited.CreateClient();
        await RefreshAsync(client);

        var response = await RefreshAsync(client);

        response.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        ShouldForbidSniffing(response);
    }

    [Fact]
    public async Task Unexpected_failure_forbids_content_sniffing()
    {
        await using var failing = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(
            services => services.Replace(ServiceDescriptor.Singleton<TimeProvider>(new BrokenClock()))));

        var response = await RefreshAsync(failing.CreateClient());

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        ShouldForbidSniffing(response);
    }

    [Theory]
    [InlineData("/openapi/v1.json")]
    [InlineData("/scalar/v1")]
    public async Task Interactive_documentation_opens_when_enabled(string path)
    {
        await using var documented = factory.WithWebHostBuilder(builder => builder.UseSetting("OpenApi:Enabled", "true"));

        var response = await documented.CreateClient().GetAsync(path, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        ShouldForbidSniffing(response);
    }

    private static void ShouldForbidSniffing(HttpResponseMessage response) =>
        response.Headers.GetValues("X-Content-Type-Options").ShouldBe(["nosniff"]);

    private static Task<HttpResponseMessage> RefreshAsync(HttpClient client) =>
        client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = "desconhecido" }, Cancellation);

    private sealed class BrokenClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => throw new InvalidOperationException("Relógio indisponível.");
    }
}