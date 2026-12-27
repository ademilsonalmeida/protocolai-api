using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Protocolai.IntegrationTests.Support;
using static Protocolai.IntegrationTests.Support.SampleFiles;

namespace Protocolai.IntegrationTests;

public class EvidenceTests(ApiFactory factory)
{
    private const int TenMegabytes = 10 * 1024 * 1024;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Uploaded_evidence_is_downloaded_intact_as_attachment()
    {
        var client = await factory.CreateUserClientAsync();
        var complaintId = (await client.OpenComplaintAsync()).Id();
        var content = Png();

        var uploaded = await client.UploadAsync(complaintId, content, "../../etc/fatura.png", "Fatura em dobro");
        var evidence = await uploaded.ReadJsonAsync();
        var download = await client.GetAsync(uploaded.Headers.Location, Cancellation);

        uploaded.StatusCode.ShouldBe(HttpStatusCode.Created);
        evidence.GetProperty("fileName").GetString().ShouldBe("fatura.png");
        evidence.GetProperty("contentType").GetString().ShouldBe("image/png");
        evidence.GetProperty("sha256").GetString().ShouldBe(Convert.ToHexStringLower(SHA256.HashData(content)));
        (await download.Content.ReadAsByteArrayAsync(Cancellation)).ShouldBe(content);
        download.Content.Headers.ContentDisposition!.DispositionType.ShouldBe("attachment");
        download.Headers.GetValues("X-Content-Type-Options").ShouldBe(["nosniff"]);
    }

    [Fact]
    public async Task File_disguised_as_image_is_refused()
    {
        var client = await factory.CreateUserClientAsync();
        var complaintId = (await client.OpenComplaintAsync()).Id();

        var response = await client.UploadAsync(complaintId, Encoding.UTF8.GetBytes("<script>alert(1)</script>"), "foto.png");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.ReadErrorCodeAsync()).ShouldBe("UNSUPPORTED_FILE_TYPE");
        FilesOf(complaintId).ShouldBeEmpty();
    }

    [Fact]
    public async Task Size_limit_accepts_ten_megabytes_and_refuses_one_byte_more()
    {
        var client = await factory.CreateUserClientAsync();
        var complaintId = (await client.OpenComplaintAsync()).Id();

        var accepted = await client.UploadAsync(complaintId, Png(TenMegabytes));
        var refused = await client.UploadAsync(complaintId, Png(TenMegabytes + 1));
        var farAboveLimit = await client.UploadAsync(complaintId, Png(TenMegabytes + (1024 * 1024)));
        var empty = await client.UploadAsync(complaintId, []);

        accepted.StatusCode.ShouldBe(HttpStatusCode.Created);
        (await refused.ReadErrorCodeAsync()).ShouldBe("FILE_TOO_LARGE");
        (await farAboveLimit.ReadErrorCodeAsync()).ShouldBe("FILE_TOO_LARGE");
        (await empty.ReadErrorCodeAsync()).ShouldBe("EMPTY_FILE");
    }

    [Fact]
    public async Task Missing_file_and_long_description_are_refused()
    {
        var client = await factory.CreateUserClientAsync();
        var complaintId = (await client.OpenComplaintAsync()).Id();

        var withoutFile = await client.PostAsync(
            $"/api/v1/complaints/{complaintId}/evidences",
            new MultipartFormDataContent { { new StringContent("x"), "description" } },
            Cancellation);
        var longDescription = await client.UploadAsync(complaintId, Png(), description: new string('x', 501));

        withoutFile.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await longDescription.ReadErrorCodeAsync()).ShouldBe("VALIDATION_FAILED");
    }

    [Fact]
    public async Task Complaint_accepts_at_most_twenty_evidences()
    {
        var client = await factory.CreateUserClientAsync();
        var complaintId = (await client.OpenComplaintAsync()).Id();
        for (var count = 0; count < 20; count++)
        {
            (await client.UploadAsync(complaintId, Png())).StatusCode.ShouldBe(HttpStatusCode.Created);
        }

        var response = await client.UploadAsync(complaintId, Png());

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await response.ReadErrorCodeAsync()).ShouldBe("EVIDENCE_LIMIT_REACHED");
        FilesOf(complaintId).Length.ShouldBe(20);
    }

    [Fact]
    public async Task Another_user_cannot_add_read_or_remove_evidence()
    {
        var owner = await factory.CreateUserClientAsync();
        var other = await factory.CreateUserClientAsync();
        var complaintId = (await owner.OpenComplaintAsync()).Id();
        var evidenceId = (await (await owner.UploadAsync(complaintId, Png())).ReadJsonAsync()).Id();
        var path = $"/api/v1/complaints/{complaintId}/evidences/{evidenceId}";

        HttpResponseMessage[] responses =
        [
            await other.UploadAsync(complaintId, Png()),
            await other.GetAsync($"{path}/content", Cancellation),
            await other.DeleteAsync(path, Cancellation),
        ];

        responses.ShouldAllBe(response => response.StatusCode == HttpStatusCode.NotFound);
        FilesOf(complaintId).Length.ShouldBe(1);
    }

    [Fact]
    public async Task Removing_evidence_or_complaint_deletes_files()
    {
        var client = await factory.CreateUserClientAsync();
        var complaintId = (await client.OpenComplaintAsync()).Id();
        var evidenceId = (await (await client.UploadAsync(complaintId, Png())).ReadJsonAsync()).Id();
        await client.UploadAsync(complaintId, Png());

        await client.DeleteAsync($"/api/v1/complaints/{complaintId}/evidences/{evidenceId}", Cancellation);
        FilesOf(complaintId).Length.ShouldBe(1);

        await client.DeleteAsync($"/api/v1/complaints/{complaintId}", Cancellation);
        FilesOf(complaintId).ShouldBeEmpty();
    }

    [Fact]
    public async Task Deleting_the_account_deletes_its_files()
    {
        var client = await factory.CreateUserClientAsync();
        var complaintId = (await client.OpenComplaintAsync()).Id();
        await client.UploadAsync(complaintId, Png());
        using var request = new HttpRequestMessage(HttpMethod.Delete, "/api/v1/users/me")
        {
            Content = JsonContent.Create(new { password = ApiClient.Password }),
        };

        (await client.SendAsync(request, Cancellation)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        FilesOf(complaintId).ShouldBeEmpty();
    }

    private string[] FilesOf(Guid complaintId) =>
        [.. Directory.GetFiles(factory.EvidenceRoot, "*", SearchOption.AllDirectories)
            .Where(path => path.Contains(complaintId.ToString("N"), StringComparison.Ordinal))];
}