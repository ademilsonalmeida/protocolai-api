using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Protocolai.IntegrationTests.Support;
using static Protocolai.IntegrationTests.Support.SampleFiles;

namespace Protocolai.IntegrationTests;

public class ExtractionTests(ApiFactory factory)
{
    private const string CompleteReply =
        """
        {"companyName":" Operadora Exemplo ","protocolNumber":"2026122000123","occurredAt":"2026-12-20T14:05",
         "channel":"Chat","summary":"Atendente prometeu estorno."}
        """;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Print_becomes_a_suggestion_in_local_time()
    {
        var client = await factory.CreateUserClientAsync();
        var image = Png();
        factory.Anthropic.Reply(image, CompleteReply);

        var response = await ExtractAsync(client, image);
        var suggestion = await response.ReadJsonAsync();

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        suggestion.GetProperty("companyName").GetString().ShouldBe("Operadora Exemplo");
        suggestion.GetProperty("channel").GetString().ShouldBe("Chat");
        suggestion.GetProperty("occurredAt").GetDateTimeOffset().ShouldBe(new(2026, 12, 20, 14, 5, 0, TimeSpan.FromHours(-3)));
    }

    [Fact]
    public async Task Request_declares_media_type_schema_and_refusal_fallback()
    {
        var client = await factory.CreateUserClientAsync();
        var image = Png();
        factory.Anthropic.Reply(image, CompleteReply);

        await ExtractAsync(client, image);

        var request = factory.Anthropic.RequestFor(image);
        request.GetProperty("model").GetString().ShouldBe("claude-opus-5-6");
        request.GetProperty("fallbacks").GetString().ShouldBe("default");
        request.GetProperty("messages")[0].GetProperty("content")[0].GetProperty("source").GetProperty("media_type")
            .GetString().ShouldBe("image/png");
        var schema = request.GetProperty("output_config").GetProperty("format").GetProperty("schema");
        schema.GetProperty("additionalProperties").GetBoolean().ShouldBeFalse();
        schema.GetProperty("required").GetArrayLength().ShouldBe(5);
    }

    [Fact]
    public async Task Unknown_and_future_values_come_back_as_null()
    {
        var client = await factory.CreateUserClientAsync();
        var image = Png();
        factory.Anthropic.Reply(
            image, """{"companyName":null,"protocolNumber":"  ","occurredAt":"2027-05-01T10:00","channel":null,"summary":null}""");

        var suggestion = await (await ExtractAsync(client, image)).ReadJsonAsync();

        suggestion.EnumerateObject().ShouldAllBe(field => field.Value.ValueKind == JsonValueKind.Null);
    }

    [Theory]
    [InlineData(CompleteReply, "refusal")]
    [InlineData(CompleteReply, "max_tokens")]
    [InlineData(CompleteReply, "schema_enforcement_failed")]
    [InlineData("não é json", "end_turn")]
    [InlineData("""{"channel":"Pombo"}""", "end_turn")]
    public async Task Unusable_reply_is_reported_as_upstream_failure(string text, string stopReason)
    {
        var client = await factory.CreateUserClientAsync();
        var image = Png();
        factory.Anthropic.Reply(image, text, stopReason);

        await ShouldFailAsync(await ExtractAsync(client, image), HttpStatusCode.BadGateway, "EXTRACTION_FAILED");
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task Provider_error_is_reported_as_upstream_failure(HttpStatusCode status)
    {
        var client = await factory.CreateUserClientAsync();
        var image = Png();
        factory.Anthropic.Reply(image, status, """{"type":"error","error":{"type":"api_error","message":"falha"}}""");

        await ShouldFailAsync(await ExtractAsync(client, image), HttpStatusCode.BadGateway, "EXTRACTION_FAILED");
    }

    [Fact]
    public async Task Consent_and_image_type_are_required()
    {
        var client = await factory.CreateUserClientAsync();

        await ShouldFailAsync(await ExtractAsync(client, Png(), consent: false), HttpStatusCode.BadRequest, "CONSENT_REQUIRED");
        await ShouldFailAsync(
            await ExtractAsync(client, Encoding.ASCII.GetBytes("%PDF-1.7 conteudo")),
            HttpStatusCode.BadRequest,
            "UNSUPPORTED_FILE_TYPE");
        await ShouldFailAsync(
            await ExtractAsync(client, Png((5 * 1024 * 1024) + 1)), HttpStatusCode.BadRequest, "FILE_TOO_LARGE");
    }

    [Fact]
    public async Task Requests_are_limited_per_user()
    {
        var limited = await factory.CreateUserClientAsync();
        var other = await factory.CreateUserClientAsync();
        for (var count = 0; count < 3; count++)
        {
            await ExtractAsync(limited, Png(), consent: false);
        }

        await ShouldFailAsync(await ExtractAsync(limited, Png(), consent: false), HttpStatusCode.TooManyRequests, "RATE_LIMITED");
        await ShouldFailAsync(await ExtractAsync(other, Png(), consent: false), HttpStatusCode.BadRequest, "CONSENT_REQUIRED");
    }

    [Fact]
    public async Task Without_a_key_only_extraction_is_unavailable()
    {
        await using var api = factory.WithWebHostBuilder(host =>
        {
            host.UseSetting("PrintExtraction:ApiKey", string.Empty);
            host.UseSetting("Jwt:SigningKey", new string('k', 44));
        });
        var client = api.CreateClient();
        var session = await (await client.PostAsync("users", ApiClient.NewUser())).ReadJsonAsync();
        client.DefaultRequestHeaders.Authorization = new("Bearer", session.GetProperty("accessToken").GetString());

        await ShouldFailAsync(
            await ExtractAsync(client, Png()), HttpStatusCode.ServiceUnavailable, "EXTRACTION_UNAVAILABLE");
        (await client.GetApiAsync("complaints")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private static Task<HttpResponseMessage> ExtractAsync(HttpClient client, byte[] image, bool consent = true)
    {
        var form = Form(image);
        form.Add(new StringContent(consent ? "true" : "false"), "consent");
        return client.PostAsync("/api/v1/extractions", form, Cancellation);
    }

    private static async Task ShouldFailAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        response.StatusCode.ShouldBe(status);
        (await response.ReadErrorCodeAsync()).ShouldBe(code);
    }
}