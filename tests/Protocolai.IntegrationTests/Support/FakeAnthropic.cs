using System.Net;
using System.Text;
using System.Text.Json;

namespace Protocolai.IntegrationTests.Support;

/// <summary>
/// Responde no lugar da API da Anthropic. A resposta é escolhida pelos bytes da imagem enviada,
/// para que testes paralelos não interfiram uns nos outros.
/// </summary>
internal sealed class FakeAnthropic : HttpMessageHandler
{
    public const string ApiKey = "chave-de-teste";

    private readonly Dictionary<string, (HttpStatusCode Status, string Body)> _replies = [];
    private readonly Dictionary<string, JsonElement> _requests = [];
    private readonly Lock _lock = new();

    /// <summary>Programa a resposta para uma imagem com texto e motivo de parada.</summary>
    public void Reply(byte[] image, string text, string stopReason = "end_turn") =>
        Reply(image, HttpStatusCode.OK, JsonSerializer.Serialize(new
        {
            id = "msg_teste",
            type = "message",
            role = "assistant",
            model = "claude-opus-5-6",
            content = new[] { new { type = "text", text } },
            stop_reason = stopReason,
            stop_sequence = (string?)null,
            usage = new { input_tokens = 1, output_tokens = 1 },
        }));

    public void Reply(byte[] image, HttpStatusCode status, string body)
    {
        lock (_lock)
        {
            _replies[Convert.ToBase64String(image)] = (status, body);
        }
    }

    public JsonElement RequestFor(byte[] image)
    {
        lock (_lock)
        {
            return _requests[Convert.ToBase64String(image)];
        }
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = JsonSerializer.Deserialize<JsonElement>(await request.Content!.ReadAsStringAsync(cancellationToken));
        var image = body.GetProperty("messages")[0].GetProperty("content")[0].GetProperty("source").GetProperty("data").GetString()!;
        lock (_lock)
        {
            _requests[image] = body;
            var (status, reply) = _replies[image];
            return new HttpResponseMessage(status) { Content = new StringContent(reply, Encoding.UTF8, "application/json") };
        }
    }
}