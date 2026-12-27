using System.Net;
using Protocolai.IntegrationTests.Support;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;
using static Protocolai.IntegrationTests.Support.ComplaintScenario;

namespace Protocolai.IntegrationTests;

public class DossierTests(ApiFactory factory)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Dossier_presents_facts_deadlines_and_evidence_hashes()
    {
        var client = await factory.CreateUserClientAsync();
        var id = (await client.OpenComplaintAsync()).Id();
        await client.PostAsync($"complaints/{id}/contacts", NewContact(occurredAt: "2026-12-21T01:30:00Z"));
        var evidence = await (await client.UploadAsync(id, SampleFiles.Png(), "fatura-dezembro.png")).ReadJsonAsync();

        var response = await client.GetApiAsync($"complaints/{id}/dossier");
        var text = await ReadPdfAsync(response);

        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/pdf");
        text.ShouldContain("Consumidor: Ana Teste");
        text.ShouldContain("Tipo: Cobrança indevida");
        text.ShouldContain("Fatura de dezembro cobrada duas vezes.");
        text.ShouldContain("Protocolo: 2026122000123");
        text.ShouldContain("20/12/2026 22:30"); // 01:30 UTC do dia 21 no horário de Brasília
        text.ShouldContain("Decreto 13.135/2026, art. 21");
        text.ShouldContain("Suspensão da cobrança ou do serviço: Vencido");
        text.ShouldContain("fatura-dezembro.png");
        text.ShouldContain(evidence.GetProperty("sha256").GetString()!);
        text.ShouldContain("Não é petição nem orientação jurídica.");
        text.ShouldContain("Página 1 de");
    }

    [Fact]
    public async Task Timeline_is_in_ascending_order()
    {
        var client = await factory.CreateUserClientAsync();
        var id = (await client.OpenComplaintAsync()).Id();
        await client.PostAsync(
            $"complaints/{id}/answer", new { answeredAt = "2026-12-23T09:00:00-03:00", summary = "Sem acordo." });
        await client.PostAsync($"complaints/{id}/history-request", new { occurredAt = "2026-12-22T09:00:00-03:00" });

        var text = await ReadPdfAsync(await client.GetApiAsync($"complaints/{id}/dossier"));

        string[] expectedOrder = ["Demanda registrada na empresa", "Histórico solicitado", "Resposta da empresa"];
        var positions = expectedOrder.Select(title => text.IndexOf(title, StringComparison.Ordinal)).ToArray();
        positions.ShouldAllBe(position => position >= 0);
        positions.ShouldBeInOrder();
    }

    [Fact]
    public async Task Complaint_outside_the_decree_says_no_deadline_applies()
    {
        var client = await factory.CreateUserClientAsync();
        var id = (await client.OpenComplaintAsync(new
        {
            companyName = "Loja Exemplo",
            sector = "Other",
            category = "General",
            subject = "Troca recusada",
            description = "A loja recusou a troca.",
            registeredAt = "2026-12-20T10:00:00-03:00",
        })).Id();

        var text = await ReadPdfAsync(await client.GetApiAsync($"complaints/{id}/dossier"));

        text.ShouldContain("Nenhum prazo do decreto do SAC se aplica a esta reclamação.");
        text.ShouldContain("Nenhum arquivo anexado.");
    }

    [Fact]
    public async Task Another_user_cannot_generate_the_dossier()
    {
        var owner = await factory.CreateUserClientAsync();
        var other = await factory.CreateUserClientAsync();
        var id = (await owner.OpenComplaintAsync()).Id();

        (await other.GetApiAsync($"complaints/{id}/dossier")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private static async Task<string> ReadPdfAsync(HttpResponseMessage response)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var document = PdfDocument.Open(await response.Content.ReadAsByteArrayAsync(Cancellation));
        return string.Join('\n', document.GetPages().Select(page => ContentOrderTextExtractor.GetText(page)));
    }
}