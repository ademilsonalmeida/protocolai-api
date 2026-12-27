using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Protocolai.IntegrationTests.Support;

internal static class ApiClient
{
    public const string Password = "senha-de-teste-123";

    public static object NewUser(string? email = null) =>
        new { name = "Ana Teste", email = email ?? $"{Guid.NewGuid():N}@example.com", password = Password };

    /// <summary>Cadastra um usuário novo e devolve um cliente autenticado como ele.</summary>
    public static async Task<HttpClient> CreateUserClientAsync(this ApiFactory factory)
    {
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/v1/users", NewUser(), TestContext.Current.CancellationToken);
        var session = await response.ReadJsonAsync();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", session.GetProperty("accessToken").GetString());
        return client;
    }

    public static async Task<JsonElement> ReadJsonAsync(this HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

    public static async Task<string?> ReadErrorCodeAsync(this HttpResponseMessage response) =>
        (await response.ReadJsonAsync()).GetProperty("code").GetString();
}