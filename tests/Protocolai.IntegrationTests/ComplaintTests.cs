using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Protocolai.IntegrationTests.Support;
using static Protocolai.IntegrationTests.Support.ComplaintScenario;

namespace Protocolai.IntegrationTests;

public class ComplaintTests(ApiFactory factory)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Opened_complaint_shows_deadlines_with_legal_basis()
    {
        var client = await factory.CreateUserClientAsync();

        var opened = await client.OpenComplaintAsync();
        var complaint = await (await client.GetApiAsync($"complaints/{opened.Id()}")).ReadJsonAsync();

        complaint.GetProperty("isCoveredByDecree").GetBoolean().ShouldBeTrue();
        var response = complaint.Deadline("ProviderResponse");
        response.GetProperty("legalBasis").GetString().ShouldBe("Decreto 13.135/2026, art. 21");
        response.GetProperty("dueAt").GetDateTimeOffset().ShouldBe(new(2026, 12, 27, 23, 59, 59, TimeSpan.FromHours(-3)));
        complaint.Deadline("ChargeSuspension").GetProperty("status").GetString().ShouldBe("Overdue");
    }

    [Fact]
    public async Task Resending_the_same_complaint_does_not_duplicate_it()
    {
        var client = await factory.CreateUserClientAsync();
        var complaint = NewComplaint(Guid.NewGuid());

        (await client.PostAsync("complaints", complaint)).StatusCode.ShouldBe(HttpStatusCode.Created);
        (await client.PostAsync("complaints", complaint)).StatusCode.ShouldBe(HttpStatusCode.OK);

        (await TotalAsync(client)).ShouldBe(1);
    }

    [Fact]
    public async Task Simultaneous_resends_create_a_single_complaint_and_contact()
    {
        var client = await factory.CreateUserClientAsync();
        var complaintId = Guid.NewGuid();
        var opened = await SendTogetherAsync(client, "complaints", NewComplaint(complaintId));
        var added = await SendTogetherAsync(client, $"complaints/{complaintId}/contacts", NewContact(Guid.NewGuid()));

        opened.Count(status => status == HttpStatusCode.Created).ShouldBe(1);
        opened.Count(status => status == HttpStatusCode.OK).ShouldBe(4);
        added.Count(status => status == HttpStatusCode.Created).ShouldBe(1);
        added.Count(status => status == HttpStatusCode.OK).ShouldBe(4);
    }

    [Fact]
    public async Task Identifier_of_another_user_is_refused_without_exposing_data()
    {
        var owner = await factory.CreateUserClientAsync();
        var other = await factory.CreateUserClientAsync();
        var complaint = NewComplaint(Guid.NewGuid());
        await owner.OpenComplaintAsync(complaint);

        var response = await other.PostAsync("complaints", complaint);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await response.ReadErrorCodeAsync()).ShouldBe("ID_ALREADY_IN_USE");
    }

    [Fact]
    public async Task Another_user_receives_not_found_on_every_route()
    {
        var owner = await factory.CreateUserClientAsync();
        var other = await factory.CreateUserClientAsync();
        var id = (await owner.OpenComplaintAsync()).Id();
        var contactId = (await (await owner.PostAsync($"complaints/{id}/contacts", NewContact())).ReadJsonAsync()).Id();
        var occurrence = new { occurredAt = ApiFactory.Now };

        HttpResponseMessage[] responses =
        [
            await other.GetApiAsync($"complaints/{id}"),
            await other.PutAsJsonAsync($"/api/v1/complaints/{id}", NewComplaint(), Cancellation),
            await other.DeleteAsync($"/api/v1/complaints/{id}", Cancellation),
            await other.PostAsync($"complaints/{id}/answer", new { answeredAt = ApiFactory.Now, summary = "x" }),
            await other.PostAsync($"complaints/{id}/charge-suspension", occurrence),
            await other.PostAsync($"complaints/{id}/history-request", occurrence),
            await other.PostAsync($"complaints/{id}/history-receipt", occurrence),
            await other.PostAsync($"complaints/{id}/resolve"),
            await other.PostAsync($"complaints/{id}/reopen"),
            await other.PostAsync($"complaints/{id}/contacts", NewContact()),
            await other.PostAsync($"complaints/{id}/contacts/{contactId}/recording-request", occurrence),
            await other.DeleteAsync($"/api/v1/complaints/{id}/contacts/{contactId}", Cancellation),
        ];

        responses.ShouldAllBe(response => response.StatusCode == HttpStatusCode.NotFound);
        (await TotalAsync(other)).ShouldBe(0);
        (await owner.GetApiAsync($"complaints/{id}")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Lifecycle_fulfills_deadlines_and_blocks_changes_after_resolution()
    {
        var client = await factory.CreateUserClientAsync();
        var id = (await client.OpenComplaintAsync()).Id();
        var contact = await (await client.PostAsync($"complaints/{id}/contacts", NewContact())).ReadJsonAsync();
        var occurrence = new { occurredAt = "2026-12-21T09:00:00-03:00" };

        await client.PostAsync($"complaints/{id}/charge-suspension", occurrence);
        await client.PostAsync($"complaints/{id}/history-request", occurrence);
        await client.PostAsync($"complaints/{id}/history-receipt", occurrence);
        await client.PostAsync($"complaints/{id}/contacts/{contact.Id()}/recording-request", occurrence);
        var answered = await (await client.PostAsync(
            $"complaints/{id}/answer", new { answeredAt = "2026-12-22T09:00:00-03:00", summary = "Estornado." })).ReadJsonAsync();

        answered.GetProperty("status").GetString().ShouldBe("Answered");
        answered.GetProperty("deadlines").EnumerateArray().Select(d => d.GetProperty("status").GetString())
            .ShouldBe(["Fulfilled", "Fulfilled", "Fulfilled", "Fulfilled"]);

        (await client.PostAsync($"complaints/{id}/resolve")).StatusCode.ShouldBe(HttpStatusCode.OK);
        var refused = await client.PostAsync($"complaints/{id}/contacts", NewContact());
        (await refused.ReadErrorCodeAsync()).ShouldBe("COMPLAINT_RESOLVED");
        (await client.PostAsync($"complaints/{id}/reopen")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Agenda_lists_pending_deadlines_in_order_and_skips_resolved_complaints()
    {
        var client = await factory.CreateUserClientAsync();
        var open = (await client.OpenComplaintAsync()).Id();
        var resolved = (await client.OpenComplaintAsync()).Id();
        await client.PostAsync($"complaints/{resolved}/resolve");
        await client.PostAsync($"complaints/{open}/contacts", NewContact());

        var week = await (await client.GetApiAsync("deadlines")).ReadJsonAsync();
        var quarter = await (await client.GetApiAsync("deadlines?withinDays=90")).ReadJsonAsync();

        KindsOf(week).ShouldBe(["ChargeSuspension", "ProviderResponse"]);
        KindsOf(quarter).ShouldBe(["ChargeSuspension", "ProviderResponse", "RecordingRetention"]);
        quarter.EnumerateArray().ShouldAllBe(item => item.GetProperty("complaintId").GetGuid() == open);
    }

    [Fact]
    public async Task Agenda_hides_recordings_the_company_may_have_deleted()
    {
        var client = await factory.CreateUserClientAsync();
        const string LongAgo = "2026-09-01T10:00:00-03:00";
        var id = (await client.OpenComplaintAsync(NewComplaint(registeredAt: LongAgo, category: "General"))).Id();
        await client.PostAsync($"complaints/{id}/contacts", NewContact(occurredAt: LongAgo));

        KindsOf(await (await client.GetApiAsync("deadlines")).ReadJsonAsync()).ShouldBe(["ProviderResponse"]);
    }

    [Fact]
    public async Task List_is_paged_filtered_and_ordered_by_registration()
    {
        var client = await factory.CreateUserClientAsync();
        await client.OpenComplaintAsync(NewComplaint(registeredAt: "2026-12-01T10:00:00-03:00"));
        var newest = (await client.OpenComplaintAsync(NewComplaint(registeredAt: "2026-12-03T10:00:00-03:00"))).Id();
        var resolved = (await client.OpenComplaintAsync(NewComplaint(registeredAt: "2026-12-02T10:00:00-03:00"))).Id();
        await client.PostAsync($"complaints/{resolved}/resolve");

        var firstPage = await (await client.GetApiAsync("complaints?pageSize=2")).ReadJsonAsync();
        var onlyResolved = await (await client.GetApiAsync("complaints?status=Resolved")).ReadJsonAsync();

        firstPage.GetProperty("totalItems").GetInt32().ShouldBe(3);
        firstPage.GetProperty("items").EnumerateArray().Select(item => item.Id()).ShouldBe([newest, resolved]);
        onlyResolved.GetProperty("items").EnumerateArray().Select(item => item.Id()).ShouldBe([resolved]);
    }

    [Theory]
    [InlineData("2027-01-01T10:00:00-03:00")] // futuro
    [InlineData("2026-12-20T10:00:00")] // sem deslocamento
    public async Task Invalid_registration_date_identifies_the_field(string registeredAt)
    {
        var client = await factory.CreateUserClientAsync();

        var response = await client.PostAsync("complaints", NewComplaint(registeredAt: registeredAt));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.ReadJsonAsync()).GetProperty("errors").TryGetProperty("registeredAt", out _).ShouldBeTrue();
    }

    [Theory]
    [InlineData("complaints?pageSize=101")]
    [InlineData("complaints?page=0")]
    [InlineData("complaints?status=Desconhecido")]
    [InlineData("deadlines?withinDays=91")]
    public async Task Invalid_query_is_refused(string path)
    {
        var client = await factory.CreateUserClientAsync();

        (await client.GetApiAsync(path)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Update_replaces_details_and_delete_removes_the_complaint()
    {
        var client = await factory.CreateUserClientAsync();
        var id = (await client.OpenComplaintAsync()).Id();

        var updated = await client.PutAsJsonAsync(
            $"/api/v1/complaints/{id}", NewComplaint(category: "General"), Cancellation);
        (await updated.ReadJsonAsync()).GetProperty("category").GetString().ShouldBe("General");

        (await client.DeleteAsync($"/api/v1/complaints/{id}", Cancellation)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await client.GetApiAsync($"complaints/{id}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private static async Task<int> TotalAsync(HttpClient client) =>
        (await (await client.GetApiAsync("complaints")).ReadJsonAsync()).GetProperty("totalItems").GetInt32();

    private static async Task<HttpStatusCode[]> SendTogetherAsync(HttpClient client, string path, object body)
    {
        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => client.PostAsync(path, body)));
        return [.. responses.Select(response => response.StatusCode)];
    }

    private static string?[] KindsOf(JsonElement agenda) =>
        [.. agenda.EnumerateArray().Select(item => item.GetProperty("deadline").GetProperty("kind").GetString())];
}