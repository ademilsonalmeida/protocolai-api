using System.Net.Http.Json;
using System.Text.Json;

namespace Protocolai.IntegrationTests.Support;

internal static class ComplaintScenario
{
    public static object NewComplaint(
        Guid? id = null, string registeredAt = "2026-12-20T10:00:00-03:00", string category = "UndueCharge") => new
        {
            id,
            companyName = "Operadora Exemplo",
            sector = "FederallyRegulated",
            category,
            subject = "Cobrança em dobro",
            description = "Fatura de dezembro cobrada duas vezes.",
            registeredAt,
        };

    public static object NewContact(Guid? id = null, string occurredAt = "2026-12-20T10:00:00-03:00") => new
    {
        id,
        channel = "Phone",
        occurredAt,
        protocolNumber = "2026122000123",
        attendantName = "Carlos",
        notes = "Prometeu estorno.",
    };

    public static async Task<JsonElement> OpenComplaintAsync(this HttpClient client, object? complaint = null)
    {
        var response = await client.PostAsync("complaints", complaint ?? NewComplaint());
        response.EnsureSuccessStatusCode();
        return await response.ReadJsonAsync();
    }

    public static Task<HttpResponseMessage> PostAsync(this HttpClient client, string path, object? body = null) =>
        client.PostAsJsonAsync($"/api/v1/{path}", body ?? new { }, TestContext.Current.CancellationToken);

    public static Task<HttpResponseMessage> GetApiAsync(this HttpClient client, string path) =>
        client.GetAsync($"/api/v1/{path}", TestContext.Current.CancellationToken);

    public static Guid Id(this JsonElement resource) => resource.GetProperty("id").GetGuid();

    public static JsonElement Deadline(this JsonElement complaint, string kind) =>
        complaint.GetProperty("deadlines").EnumerateArray()
            .Single(deadline => deadline.GetProperty("kind").GetString() == kind);
}