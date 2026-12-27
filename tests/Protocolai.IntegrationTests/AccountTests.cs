using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;
using Protocolai.IntegrationTests.Support;

namespace Protocolai.IntegrationTests;

public class AccountTests(ApiFactory factory)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Register_returns_session_and_profile_is_readable()
    {
        var client = await factory.CreateUserClientAsync();

        var profile = await (await client.GetAsync("/api/v1/users/me", Cancellation)).ReadJsonAsync();

        profile.GetProperty("name").GetString().ShouldBe("Ana Teste");
        profile.TryGetProperty("passwordHash", out _).ShouldBeFalse();
    }

    [Fact]
    public async Task Register_refuses_same_email_with_different_case()
    {
        var client = factory.CreateClient();
        var email = $"{Guid.NewGuid():N}@example.com";
        (await PostAsync(client, "users", ApiClient.NewUser(email))).StatusCode.ShouldBe(HttpStatusCode.Created);

        var response = await PostAsync(client, "users", ApiClient.NewUser(email.ToUpperInvariant()));

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await response.ReadErrorCodeAsync()).ShouldBe("EMAIL_ALREADY_REGISTERED");
    }

    [Fact]
    public async Task Simultaneous_registrations_create_only_one_account()
    {
        var client = factory.CreateClient();
        var user = ApiClient.NewUser();

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => PostAsync(client, "users", user)));

        responses.Count(response => response.StatusCode == HttpStatusCode.Created).ShouldBe(1);
        responses.Count(response => response.StatusCode == HttpStatusCode.Conflict).ShouldBe(4);
    }

    [Fact]
    public async Task Register_reports_invalid_fields_in_portuguese()
    {
        var response = await PostAsync(factory.CreateClient(), "users", new { email = "invalido", password = "curta" });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var errors = (await response.ReadJsonAsync()).GetProperty("errors");
        errors.GetProperty("name")[0].GetString()!.ShouldContain("deve ser informado");
        errors.TryGetProperty("email", out _).ShouldBeTrue();
        errors.TryGetProperty("password", out _).ShouldBeTrue();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Login_gives_same_answer_for_wrong_password_and_unknown_email(bool registered)
    {
        var client = factory.CreateClient();
        var email = $"{Guid.NewGuid():N}@example.com";
        if (registered)
        {
            await PostAsync(client, "users", ApiClient.NewUser(email));
        }

        var response = await PostAsync(client, "auth/login", new { email, password = "senha-errada-123" });

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await response.ReadErrorCodeAsync()).ShouldBe("INVALID_CREDENTIALS");
    }

    [Fact]
    public async Task Reused_refresh_token_ends_the_whole_session()
    {
        var client = factory.CreateClient();
        var first = await RefreshTokenOf(await PostAsync(client, "users", ApiClient.NewUser()));
        var second = await RefreshTokenOf(await RefreshAsync(client, first));

        (await RefreshAsync(client, first)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        (await RefreshAsync(client, second)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Simultaneous_refreshes_never_produce_two_sessions()
    {
        var client = factory.CreateClient();
        var token = await RefreshTokenOf(await PostAsync(client, "users", ApiClient.NewUser()));

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => RefreshAsync(client, token)));

        responses.Count(response => response.IsSuccessStatusCode).ShouldBeLessThanOrEqualTo(1);
        responses.ShouldAllBe(response =>
            response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Logout_revokes_the_refresh_token()
    {
        var client = factory.CreateClient();
        var token = await RefreshTokenOf(await PostAsync(client, "users", ApiClient.NewUser()));

        (await PostAsync(client, "auth/logout", new { refreshToken = token })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await RefreshAsync(client, token)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Deleting_the_account_requires_password_and_invalidates_the_access_token()
    {
        var client = await factory.CreateUserClientAsync();
        (await DeleteAccountAsync(client, "senha-errada-123")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        (await DeleteAccountAsync(client, ApiClient.Password)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await client.GetAsync("/api/v1/users/me", Cancellation)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("nao-e-um-jwt")]
    public async Task Protected_routes_refuse_missing_or_malformed_token(string? token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = token is null ? null : new AuthenticationHeaderValue("Bearer", token);

        (await client.GetAsync("/api/v1/users/me", Cancellation)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Eleventh_authentication_call_in_a_minute_is_limited()
    {
        await using var limited = factory.WithWebHostBuilder(
            builder => builder.UseSetting("RateLimits:AuthenticationPerMinute", "10"));
        var client = limited.CreateClient();
        for (var i = 0; i < 10; i++)
        {
            (await RefreshAsync(client, "desconhecido")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        var response = await RefreshAsync(client, "desconhecido");

        response.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        (await response.ReadErrorCodeAsync()).ShouldBe("RATE_LIMITED");
    }

    [Fact]
    public async Task Api_does_not_start_with_a_short_signing_key()
    {
        await using var insecure = factory.WithWebHostBuilder(
            builder => builder.UseSetting("Jwt:SigningKey", new string('a', 31)));

        Should.Throw<OptionsValidationException>(insecure.CreateClient).Message.ShouldContain("Jwt:SigningKey");
    }

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task Health_endpoints_answer(string path) =>
        (await factory.CreateClient().GetAsync(path, Cancellation)).StatusCode.ShouldBe(HttpStatusCode.OK);

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, string path, object body) =>
        client.PostAsJsonAsync($"/api/v1/{path}", body, Cancellation);

    private static Task<HttpResponseMessage> RefreshAsync(HttpClient client, string token) =>
        PostAsync(client, "auth/refresh", new { refreshToken = token });

    private static async Task<string> RefreshTokenOf(HttpResponseMessage response) =>
        (await response.ReadJsonAsync()).GetProperty("refreshToken").GetString()!;

    private static Task<HttpResponseMessage> DeleteAccountAsync(HttpClient client, string password) =>
        client.SendAsync(
            new HttpRequestMessage(HttpMethod.Delete, "/api/v1/users/me") { Content = JsonContent.Create(new { password }) },
            Cancellation);
}