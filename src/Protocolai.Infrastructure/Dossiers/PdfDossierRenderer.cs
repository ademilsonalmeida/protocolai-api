using System.Globalization;
using Protocolai.Application.Dossiers;
using Protocolai.Domain.LegalDeadlines;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Protocolai.Infrastructure.Dossiers;

internal sealed class PdfDossierRenderer : IDossierRenderer
{
    private const string Disclaimer =
        "Documento gerado a partir de informações fornecidas pelo consumidor. Não é petição nem orientação jurídica.";

    private static readonly CultureInfo Brazilian = CultureInfo.GetCultureInfo("pt-BR");

    // Licença comunitária do QuestPDF: declaração do mantenedor, válida para pessoas físicas e projetos abertos.
    static PdfDossierRenderer() => QuestPDF.Settings.License = LicenseType.Community;

    public byte[] Render(DossierContent content) =>
        Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(40);
            page.DefaultTextStyle(style => style.FontSize(10));
            page.Header().PaddingBottom(12).Element(header => ComposeHeader(header, content));
            page.Content().Element(body => ComposeBody(body, content));
            page.Footer().PaddingTop(8).Element(footer => ComposeFooter(footer, content));
        })).GeneratePdf();

    private static void ComposeHeader(IContainer container, DossierContent content) =>
        container.Column(column =>
        {
            column.Item().Text("Dossiê de reclamação").FontSize(18).SemiBold();
            column.Item().Text($"{content.CompanyName}: {content.Subject}").FontColor(Colors.Grey.Darken2);
        });

    private static void ComposeBody(IContainer container, DossierContent content) =>
        container.Column(column =>
        {
            column.Spacing(14);
            column.Item().Element(section => ComposeSummary(section, content));
            column.Item().Element(section => ComposeTimeline(section, content.Timeline));
            column.Item().Element(section => ComposeDeadlines(section, content.Deadlines));
            column.Item().Element(section => ComposeEvidences(section, content.Evidences));
        });

    private static void ComposeSummary(IContainer container, DossierContent content) =>
        container.Column(column =>
        {
            column.Spacing(3);
            column.Item().Text($"Consumidor: {content.ConsumerName}");
            column.Item().Text($"Tipo: {content.Category}");
            column.Item().Text($"Situação: {content.Status}");
            column.Item().PaddingTop(6).Text("Relato").FontSize(13).SemiBold();
            column.Item().Text(content.Description);
        });

    private static void ComposeTimeline(IContainer container, IReadOnlyList<DossierEvent> timeline) =>
        container.Column(column =>
        {
            column.Spacing(6);
            column.Item().Text("Linha do tempo").FontSize(13).SemiBold();
            foreach (var happened in timeline)
            {
                column.Item().Text(text =>
                {
                    text.Span($"{Local(happened.At)}  ").SemiBold();
                    text.Span(happened.Title);
                    foreach (var detail in happened.Details)
                    {
                        text.Span($"\n{detail}").FontColor(Colors.Grey.Darken2);
                    }
                });
            }
        });

    private static void ComposeDeadlines(IContainer container, IReadOnlyList<DossierDeadline> deadlines) =>
        container.Column(column =>
        {
            column.Spacing(6);
            column.Item().Text("Prazos do decreto do SAC").FontSize(13).SemiBold();
            if (deadlines.Count == 0)
            {
                column.Item().Text("Nenhum prazo do decreto do SAC se aplica a esta reclamação.");
                return;
            }

            foreach (var deadline in deadlines)
            {
                column.Item().Text(text =>
                {
                    text.Span($"{deadline.Name}: {deadline.Status}").SemiBold();
                    text.Span($"\nLimite: {Local(deadline.DueAt)}. {deadline.LegalBasis}.");
                });
            }
        });

    private static void ComposeEvidences(IContainer container, IReadOnlyList<DossierEvidence> evidences) =>
        container.Column(column =>
        {
            column.Spacing(6);
            column.Item().Text("Provas").FontSize(13).SemiBold();
            if (evidences.Count == 0)
            {
                column.Item().Text("Nenhum arquivo anexado.");
                return;
            }

            foreach (var evidence in evidences)
            {
                column.Item().Text(text =>
                {
                    text.Span(evidence.FileName).SemiBold();
                    text.Span($", enviado em {Local(evidence.UploadedAt)}");
                    text.Span(evidence.Description is null ? string.Empty : $"\n{evidence.Description}");
                    text.Span($"\nSHA-256: {evidence.Sha256}").FontSize(8);
                });
            }
        });

    private static void ComposeFooter(IContainer container, DossierContent content) =>
        container.Text(text =>
        {
            text.DefaultTextStyle(style => style.FontSize(8).FontColor(Colors.Grey.Darken1));
            text.Span($"{Disclaimer}\nGerado em {Local(content.GeneratedAt)} (horário de Brasília). Página ");
            text.CurrentPageNumber();
            text.Span(" de ");
            text.TotalPages();
        });

    private static string Local(DateTimeOffset instant) =>
        TimeZoneInfo.ConvertTime(instant, BrazilianCalendar.TimeZone).ToString("dd/MM/yyyy HH:mm", Brazilian);
}