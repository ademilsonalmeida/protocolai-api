namespace Protocolai.Application.Dossiers;

public sealed record DossierEvent(DateTimeOffset At, string Title, IReadOnlyList<string> Details);

public sealed record DossierDeadline(string Name, string LegalBasis, DateTimeOffset DueAt, string Status);

public sealed record DossierEvidence(string FileName, string? Description, DateTimeOffset UploadedAt, string Sha256);

/// <summary>Conteúdo do dossiê já em português e na ordem de exibição, independente do formato de saída.</summary>
public sealed record DossierContent(
    string ConsumerName,
    string CompanyName,
    string Subject,
    string Category,
    string Status,
    string Description,
    IReadOnlyList<DossierEvent> Timeline,
    IReadOnlyList<DossierDeadline> Deadlines,
    IReadOnlyList<DossierEvidence> Evidences,
    DateTimeOffset GeneratedAt);

public interface IDossierRenderer
{
    byte[] Render(DossierContent content);
}